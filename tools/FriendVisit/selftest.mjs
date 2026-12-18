import {VisitRoom} from './peer.mjs';
const host=new VisitRoom(), guests=Array.from({length:4},()=>new VisitRoom());
const r=document.getElementById('result');
const state=(x,ms)=>new Promise((resolve,reject)=>{const deadline=performance.now()+ms;const t=setInterval(()=>{if(x()){clearInterval(t);resolve();}else if(performance.now()>deadline){clearInterval(t);reject(Error('unexpected room state'));}},50);});
const once=(x,kind,filter=()=>true)=>new Promise((resolve,reject)=>{
 const finish=e=>{clearTimeout(to);x.removeEventListener(kind,listener);e?reject(e):resolve(value);};
 let value;const listener=e=>{if(filter(e.detail)){value=e.detail;finish();}};
 const to=setTimeout(()=>finish(Error('missing '+kind)),15000);x.addEventListener(kind,listener);
});
const sameMembers=(...xs)=>xs.every(g=>g.members.length===host.members.length&&g.members.every((id,i)=>id===host.members[i]));
let senderEcho=0;
try{
 const invite=await host.host();
 const [a,b,c,d]=guests;
 await Promise.all([a,b,c].map(g=>g.join(invite)));
 await state(()=>host.connected===3&&host.members.length===4&&sameMembers(a,b,c),8000);
 const deliveries=[a,b,c].map(g=>once(g,'pose',x=>x.id===0));
 if(host.sendPose({v:1,type:'pose',seq:1,x:440,action:'wave',outfit:'sailor'})!==3)throw Error('missing broadcast routes');
 if((await Promise.all(deliveries)).some(x=>x.pose.x!==440||x.pose.action!=='wave'))throw Error('wrong host pose');
 a.addEventListener('pose',e=>{if(e.detail.id===a.playerId)senderEcho++;});
 const inbound=[host,b,c].map(g=>once(g,'pose',x=>x.id===a.playerId));
 if(a.sendPose({v:1,type:'pose',seq:1,x:210,action:'walk',outfit:'wizard'})!==1)throw Error('missing guest route');
 if((await Promise.all(inbound)).some(x=>x.pose.x!==210)||senderEcho)throw Error('wrong guest fanout');
 if(a.sendPose({v:1,type:'pose',seq:1,x:222,action:'walk',outfit:'wizard'})!==0)throw Error('duplicate sequence was sent');
 // A visits B (both guests) without involving C. A remains home during the invitation.
 const invitation=once(b,'desk-visit',x=>x.visit?.phase==='invited');
 if(!a.sendVisit('request',b.playerId))throw Error('could not request desk visit');
 const {visit}=await invitation;
 await state(()=>a.deskVisit?.phase==='asking'&&c.deskVisit===null&&host.deskVisit===null,4000);
 const arrival=once(a,'desk-visit',x=>x.visit?.phase==='away');
 if(!b.sendVisit('accept',visit.id))throw Error('could not accept visit');
 await arrival;await state(()=>b.deskVisit?.phase==='hosting'&&a.deskVisit?.peer===b.playerId,4000);
 const back=once(a,'desk-visit',x=>x.visit===null);
 if(!a.sendVisit('return',visit.id))throw Error('could not return');
 await back;await state(()=>b.deskVisit===null,4000);

 // Visit C, then C disconnects. The source must immediately clear its away sign state.
 const inviteC=once(c,'desk-visit',x=>x.visit?.phase==='invited');
 if(!a.sendVisit('request',c.playerId))throw Error('could not request second visit');
 const packet=await inviteC;
 const awayC=once(a,'desk-visit',x=>x.visit?.phase==='away');
 if(!c.sendVisit('accept',packet.visit.id))throw Error('could not accept second visit');
 await awayC;
 const autoHome=once(a,'desk-visit',x=>x.visit===null);

 const leaving=c.playerId;
 const left=once(b,'member-leave',x=>x.id===leaving);
 await c.close();await Promise.all([left,autoHome]);await state(()=>host.connected===2&&!host.members.includes(leaving)&&sameMembers(a,b),6000);
 const snap=once(d,'pose',x=>x.id===a.playerId);
 await d.join(invite);
 if((await snap).pose.x!==210)throw Error('new guest did not receive existing pose');
 await state(()=>host.connected===3&&sameMembers(a,b,d)&&!d.members.includes(leaving),6000);
 const closed=[a,b,d].map(g=>once(g,'room-closed'));
 await host.close();await Promise.all(closed);
 await state(()=>[a,b,d].every(g=>g.members.length===0&&g.connected===0),6000);
 r.textContent='PASS: four peers; guest fanout; desk invitation and consent; return and disconnect clear away state; late join; host shutdown.';
}catch(e){r.textContent='FAIL: '+e.message;}finally{await Promise.all([host.close(),...guests.map(g=>g.close())]);}
