import {VisitRoom} from './peer.mjs';
const host=new VisitRoom(), guests=Array.from({length:3},()=>new VisitRoom());
const r=document.getElementById('result');
const state=(x,ms)=>new Promise((resolve,reject)=>{const deadline=performance.now()+ms;const t=setInterval(()=>{if(x()){clearInterval(t);resolve();}else if(performance.now()>deadline){clearInterval(t);reject(Error('unexpected peer count'));}},50);});
const once=(x,kind)=>new Promise((resolve,reject)=>{const to=setTimeout(()=>reject(Error('missing '+kind)),12000);x.addEventListener(kind,e=>{clearTimeout(to);resolve(e.detail);},{once:true});});
try{
 const invite=await host.host();
 await Promise.all(guests.map(g=>g.join(invite)));
 await state(()=>host.connected===3&&guests.every(g=>g.connected===1),8000);
 const deliveries=guests.map(g=>once(g,'pose'));
 if(host.sendPose({v:1,type:'pose',seq:1,x:440,action:'wave',outfit:'sailor'})!==3)throw Error('missing broadcast routes');
 if((await Promise.all(deliveries)).some(x=>x.pose.x!==440||x.pose.action!=='wave'))throw Error('wrong pose');
 const inbound=once(host,'pose');
 if(guests[0].sendPose({v:1,type:'pose',seq:1,x:210,action:'walk',outfit:'wizard'})!==1)throw Error('missing reverse route');
 if((await inbound).pose.x!==210)throw Error('wrong inbound pose');
 const leave=once(host,'peer-close');await guests[0].close();await leave;
 await state(()=>host.connected===2,6000);
 r.textContent='PASS: host + three guests; P2P poses both ways; guest exit independently.';
}catch(e){r.textContent='FAIL: '+e.message;}finally{await Promise.all([host.close(),...guests.map(g=>g.close())]);}
