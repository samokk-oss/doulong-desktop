import {VisitRoom} from './peer.mjs';
import {validActor,validInvite} from './protocol.mjs';
const w=window.chrome?.webview;
if(w){
 const tell=(type,rest={})=>w.postMessage({type,...rest});
 let current=null, seq=0, busy=false;
 function bind(){
  current=new VisitRoom();seq=0;
  current.addEventListener('roster',e=>tell('roster',e.detail));
  current.addEventListener('desk-visit',e=>tell('visit',e.detail));
  current.addEventListener('pose',e=>tell('pose',e.detail));
  current.addEventListener('room-closed',()=>tell('room-closed'));
  current.addEventListener('signal-error',()=>tell('error',{reason:'signal'}));
 }
 w.addEventListener('message',async({data:m})=>{
  if(!m||typeof m!=='object')return;
  try{
   if((m.op==='host'||m.op==='join')&&!busy&&!current){
    busy=true;bind();
    try{
     let invite;
     if(m.op==='host')invite=await current.host();
     else{if(!validInvite(m.invite))throw Error('invalid-invite');await current.join(m.invite);invite=m.invite;}
     tell('joined',{invite,actor:current.playerId});
    }catch(e){
     await current?.close();current=null;tell('error',{reason:['room-full','invalid-invite','not-found','direct-connection-failed'].includes(e.message)?e.message:'signal'});
    }finally{busy=false;}
   }else if(m.op==='leave'&&current){
    await current.close();current=null;tell('room-closed');
   }else if(m.op==='visit'&&current&&typeof m.action==='string'&&validActor(m.arg)){
    if(!current.sendVisit(m.action,m.arg))tell('error',{reason:'visit'});
   }else if(m.op==='pose'&&current&&Number.isInteger(m.x)&&['idle','walk','wave'].includes(m.action)){
    current.sendPose({v:1,type:'pose',seq:++seq,x:m.x,action:m.action,outfit:'classic'});
   }
  }catch{tell('error',{reason:'signal'});}
 });
 tell('ready');
}
