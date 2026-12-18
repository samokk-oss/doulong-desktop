import {validInvite,parsePose,parseHostFrame} from './protocol.mjs';
import {DeskVisitLedger,parseVisitCommand,parseVisitState} from './desk-visits.mjs';
const delay=ms=>new Promise(r=>setTimeout(r,ms));
function gather(pc,signal){
 if(signal.aborted)return Promise.reject(Error('stopped'));
 if(pc.iceGatheringState==='complete')return Promise.resolve();
 return new Promise((resolve,reject)=>{
  const done=(error)=>{clearTimeout(timer);pc.removeEventListener('icegatheringstatechange',check);signal.removeEventListener('abort',stop);error?reject(error):resolve();};
  const check=()=>{if(pc.iceGatheringState==='complete')done();};
  const stop=()=>done(Error('stopped'));
  const timer=setTimeout(()=>done(Error('ice-timeout')),12000);
  signal.addEventListener('abort',stop,{once:true});pc.addEventListener('icegatheringstatechange',check);check();
 });
}
export class VisitRoom extends EventTarget {
 #controller=new AbortController();#peers=new Map();#room='';#token='';#slot=0;#host=false;#started=false; #ice;#members=[];#poses=new Map();#localSeq=-1;
 #desk=new DeskVisitLedger();#deskTimer=null;#deskState=null;#deskViews=new Map();
 get deskVisit(){return this.#deskState?{...this.#deskState}:null;}
 get members(){return this.#members.slice();}
 get playerId(){return this.#host?0:this.#slot||null;}
 get invite(){return this.#room;}
 get connected(){return [...this.#peers.values()].filter(p=>p.channel?.readyState==='open').length;}
 #emit(type,detail){this.dispatchEvent(new CustomEvent(type,{detail}));}
 async #api(path,body){
  const headers={};if(this.#token)headers.Authorization='Bearer '+this.#token;if(body!==undefined)headers['Content-Type']='application/json';
  const r=await fetch(path,{method:body===undefined?'GET':'POST',headers,body:body===undefined?undefined:JSON.stringify(body),signal:this.#controller.signal,cache:'no-store'});
  const data=await r.json();if(!r.ok)throw new Error(data.error??'signal-unavailable');return data;
 }
 async #begin(){
  if(this.#started||this.#controller.signal.aborted)throw Error('session-not-reusable');
  this.#started=true;const c=await this.#api('/config');if(c.version!==3)throw Error('incompatible-version');this.#ice=c.iceServers;
 }
 #new(id){
  const p={pc:new RTCPeerConnection({iceServers:this.#ice}),channel:null,last:-1,lastTime:-Infinity,visitWindow:0,visitCount:0,open:false};
  this.#peers.set(id,p);
  p.pc.onconnectionstatechange=()=>{
   const state=p.pc.connectionState;
   if(state==='failed'||state==='closed')this.#drop(id);
   if(state==='disconnected')setTimeout(()=>{if(p.pc.connectionState==='disconnected')this.#drop(id);},6000);
  };
  return p;
 }
 #wire(id,p,channel){
  if(p.channel||channel.label!=='doulong-visit-v1'){channel.close();return;}
  p.channel=channel;
  channel.onopen=()=>{
   p.open=true;
   if(this.#host){
    this.#publishRoster();
    for(const [actor,pose] of this.#poses)if(actor!==id&&this.#members.includes(actor))this.#post(p,{v:2,type:'pose',actor,pose});
   }
   this.#emit('peer-open',{id});
  };
  channel.onclose=()=>this.#drop(id);
  channel.onmessage=e=>{
   if(this.#host){
    const command=parseVisitCommand(e.data);
    if(command){
     const now=performance.now();
     if(now-p.visitWindow>=1000){p.visitWindow=now;p.visitCount=0;}
     if(p.open&&++p.visitCount<=12)this.#handleVisit(id,command);
     return;
    }
    const m=parsePose(e.data),now=performance.now();
    if(!p.open||!m||m.seq<=p.last||now-p.lastTime<30)return;
    p.last=m.seq;p.lastTime=now;this.#poses.set(id,m);
    this.#broadcast({v:2,type:'pose',actor:id,pose:m},id);
    this.#emit('pose',{id,pose:m});
   }else{
    const desk=parseVisitState(e.data);
    if(desk){
     if(!desk.visit||(desk.visit.peer!==this.#slot&&this.#members.includes(desk.visit.peer)))this.#setDesk(desk.visit);
     return;
    }
    const frame=parseHostFrame(e.data);
    if(!frame||!this.#slot)return;
    if(frame.type==='roster'){
     if(frame.members.includes(this.#slot))this.#setRoster(frame.members);
     return;
    }
    if(frame.actor===this.#slot||!this.#members.includes(frame.actor))return;
    if((this.#poses.get(frame.actor)?.seq??-1)>=frame.pose.seq)return;
    this.#poses.set(frame.actor,frame.pose);this.#emit('pose',{id:frame.actor,pose:frame.pose});
   }
  };
 }
 #setDesk(next){
  if(JSON.stringify(this.#deskState)===JSON.stringify(next))return;
  this.#deskState=next;this.#emit('desk-visit',{visit:this.deskVisit});
 }
 #syncDesks(){
  this.#desk.prune(this.#members,performance.now());
  for(const id of this.#deskViews.keys())if(!this.#members.includes(id))this.#deskViews.delete(id);
  const own=this.#members.includes(0)?this.#desk.view(0):null;
  for(const [id,p] of this.#peers){
   if(!p.open||!this.#members.includes(id))continue;
   const visit=this.#desk.view(id), formatted=JSON.stringify(visit);
   if(this.#deskViews.get(id)!==formatted&&this.#post(p,{v:2,type:'visit-state',visit}))this.#deskViews.set(id,formatted);
  }
  this.#setDesk(own);
 }
 #handleVisit(actor,command){
  const applied=this.#desk.apply(actor,command,this.#members,performance.now());
  this.#syncDesks();return applied;
 }
 // UI must only accept after it can show a visitor overlay; an accepted state is
 // the source-side signal to hide the local pet and put down its wooden sign.
 sendVisit(op,arg){
  if(this.#controller.signal.aborted)return false;
  const frame=op==='request'?{v:2,type:'visit',op,peer:arg}:{v:2,type:'visit',op,id:arg};
  const cmd=parseVisitCommand(JSON.stringify(frame));
  if(!cmd)return false;
  if(this.#host)return this.#handleVisit(0,cmd);
  const p=this.#peers.get(0);return !!p&&this.#post(p,frame);
 }
 #post(p,data){
  if(p.channel?.readyState!=='open')return false;
  const control=data.type!=='pose';
  if(p.channel.bufferedAmount>(control?65536:16384)){
   if(control)queueMicrotask(()=>p.pc.close());
   return false;
  }
  try{p.channel.send(JSON.stringify(data));return true;}catch{return false;}
 }
 #broadcast(data,except){
  let count=0;for(const [id,p] of this.#peers)if(id!==except&&this.#post(p,data))count++;return count;
 }
 #setRoster(next){
  if(next.length===this.#members.length&&next.every((id,i)=>id===this.#members[i]))return;
  const previous=this.#members;this.#members=next;
  if(this.#host)this.#syncDesks();
  else if(this.#deskState&&(!next.includes(this.#slot)||!next.includes(this.#deskState.peer)))this.#setDesk(null);
  this.#emit('roster',{members:next.slice()});
  for(const id of previous)if(!next.includes(id)){this.#poses.delete(id);this.#emit('member-leave',{id});}
  for(const id of next)if(!previous.includes(id))this.#emit('member-join',{id});
 }
 #publishRoster(){
  const members=[0,...[...this.#peers].filter(([,p])=>p.open).map(([id])=>id).sort((a,b)=>a-b)];
  this.#broadcast({v:2,type:'roster',members});
  this.#setRoster(members);
 }
 #drop(id){
  const p=this.#peers.get(id);if(!p)return;
  this.#peers.delete(id); p.channel?.close();p.pc.close();
  if(p.open){
   this.#emit('peer-close',{id});
   if(this.#host&&!this.#controller.signal.aborted)this.#publishRoster();
   if(!this.#host){
    this.#setRoster([]);
    if(!this.#controller.signal.aborted){
     this.#emit('room-closed',{reason:'host-disconnected'});void this.close();
    }
   }
  }
 }
 async host(){
  try{
   await this.#begin();this.#host=true;
   const {room,token,expires}=await this.#api('/rooms',{});
   this.#room=room;this.#token=token;
   this.#setRoster([0]);
   this.#deskTimer=setInterval(()=>this.#syncDesks(),700);
   void this.#hostPoll(expires);return room;
  }catch(e){await this.close();throw e;}
 }
 async #hostPoll(expires){
  const attempted=new Set();
  while(!this.#controller.signal.aborted&&Date.now()<expires){
   try{
    const data=await this.#api('/rooms/'+this.#room+'/peers');
    const current=new Set(data.peers.map(p=>p.id));
    for(const id of this.#peers.keys())if(!current.has(id)&&!this.#peers.get(id).open)this.#drop(id);
    for(const peer of data.peers){
     if(peer.answered||attempted.has(peer.id))continue;
     attempted.add(peer.id);void this.#answer(peer);
    }
   }catch(e){if(!this.#controller.signal.aborted)this.#emit('signal-error',{reason:e.message});return;}
   await delay(600);
  }
 }
 async #answer(peer){
  const p=this.#new(peer.id);
  const timeout=setTimeout(()=>{if(!p.open)this.#drop(peer.id);},35000);
  try{
   p.pc.ondatachannel=e=>this.#wire(peer.id,p,e.channel);
   await p.pc.setRemoteDescription(peer.offer);
   await p.pc.setLocalDescription(await p.pc.createAnswer());
   await gather(p.pc,this.#controller.signal);
   const {type,sdp}=p.pc.localDescription;
   await this.#api('/rooms/'+this.#room+'/peers/'+peer.id,{type,sdp});
  }catch(e){clearTimeout(timeout);this.#drop(peer.id);if(!this.#controller.signal.aborted)this.#emit('signal-error',{reason:e.message});}
 }
 async join(invite){
  try{
   if(!validInvite(invite))throw Error('invalid-invite');
   await this.#begin();this.#room=invite;
   const p=this.#new(0);
   // The guest is the offerer, so it creates the data channel before gathering.
   this.#wire(0,p,p.pc.createDataChannel('doulong-visit-v1'));
   await p.pc.setLocalDescription(await p.pc.createOffer());
   await gather(p.pc,this.#controller.signal);
   const {type,sdp}=p.pc.localDescription;
   const joined=await this.#api('/rooms/'+invite+'/join',{type,sdp});
   this.#slot=joined.id;this.#token=joined.token;
   const end=performance.now()+25000;
   while(!this.#controller.signal.aborted&&performance.now()<end){
    const {answer}=await this.#api('/rooms/'+invite+'/peers/'+this.#slot);
    if(answer){await p.pc.setRemoteDescription(answer);if(p.channel.readyState!=='open')await new Promise((resolve,reject)=>{
     const stop=()=>finish(Error('stopped')), timer=setTimeout(()=>finish(Error('direct-connection-failed')),12000);
     const opened=()=>finish();function finish(e){clearTimeout(timer);p.channel.removeEventListener('open',opened);signal.removeEventListener('abort',stop);e?reject(e):resolve();}
     const signal=this.#controller.signal;signal.addEventListener('abort',stop,{once:true});p.channel.addEventListener('open',opened,{once:true});if(signal.aborted)stop();
    });return;}
    await delay(600);
   }
   throw Error('invite-handshake-timeout');
  }catch(e){await this.close();throw e;}
 }
 sendPose(pose){
  const m=parsePose(JSON.stringify(pose));if(!m||m.seq<=this.#localSeq||this.#controller.signal.aborted)return 0;
  this.#localSeq=m.seq;
  if(!this.#host){const p=this.#peers.get(0);return p&&this.#post(p,m)?1:0;}
  this.#poses.set(0,m);return this.#broadcast({v:2,type:'pose',actor:0,pose:m});
 }
 async close(){
  if(this.#controller.signal.aborted)return;
  const path=this.#room&&this.#token?'/rooms/'+this.#room+'/leave'+(this.#host?'':'/'+this.#slot):null;
  this.#controller.abort();
  clearInterval(this.#deskTimer);
  this.#setDesk(null);
  for(const id of this.#peers.keys())this.#drop(id);
  this.#setRoster([]);
  if(path)try{await fetch(path,{method:'POST',headers:{Authorization:'Bearer '+this.#token},keepalive:true,signal:AbortSignal.timeout(2000)});}catch{}
  this.#token='';
 }
}
