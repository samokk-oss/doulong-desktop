import {test} from 'node:test';
import assert from 'node:assert/strict';
import {createSignalServer} from './server.mjs';
import {parsePose,validInvite,parseHostFrame} from './protocol.mjs';

test('pose admits only allowlisted game state',()=>{
 const p={v:1,type:'pose',x:220,seq:7,outfit:'wizard',action:'wave'};
 assert.deepEqual(parsePose(JSON.stringify(p)),p);
 for(const x of [{...p,coins:5},{...p,chat:'hello'},{...p,x:2000},{...p,seq:-1},{...p,outfit:'other'},{...p,action:'send'}])
  assert.equal(parsePose(JSON.stringify(x)),null);
 assert.equal(parsePose('x'.repeat(257)),null);
});
test('invite room is private, four seats, independent guests, expiry',async t=>{
 let n=1700000000000;
 const s=createSignalServer({clock:()=>n,lifetime:10000});
 await new Promise(r=>s.listen(0,'127.0.0.1',r));
 t.after(()=>new Promise(r=>s.close(r)));
 const base='http://127.0.0.1:'+s.address().port;
 const req=async(path,body,token,origin=base)=>{
  const headers={};if(body!==undefined){headers.Origin=origin;headers['Content-Type']='application/json';} if(token)headers.Authorization='Bearer '+token;
  const r=await fetch(base+path,{method:body===undefined?'GET':'POST',headers,body:body===undefined?undefined:JSON.stringify(body)});
  return {status:r.status,data:await r.json()};
 };
 const offer={type:'offer',sdp:'v=0\r\nm=application 9 UDP/DTLS/SCTP webrtc-datachannel\r\n'};
 const answer={...offer,type:'answer'};
 assert.equal((await req('/rooms',{},null,'http://other.invalid')).status,403);
 const first=await req('/rooms',{});
 assert.equal(first.status,201);assert.equal(first.data.capacity,4);assert.ok(validInvite(first.data.room));
 const path='/rooms/'+first.data.room,token=first.data.token;
 assert.equal((await req(path+'/peers')).status,403);
 assert.equal((await req(path+'/join',answer)).status,400);
 const guests=await Promise.all(Array.from({length:4},()=>req(path+'/join',offer)));
 assert.equal(guests.filter(g=>g.status===201).length,3);
 assert.equal(guests.filter(g=>g.status===409).length,1);
 const [g1,g2,g3]=guests.filter(g=>g.status===201).map(g=>g.data);
 assert.equal((await req(path+'/peers',undefined,g1.token)).status,403);
 assert.equal((await req(path+'/peers/'+g2.id,undefined,g1.token)).status,403);
 assert.equal((await req(path+'/peers/'+g1.id,answer,g1.token)).status,404);
 assert.equal((await req(path+'/peers/'+g1.id,answer,token)).status,200);
 assert.equal((await req(path+'/peers/'+g1.id,answer,token)).status,409);
 assert.deepEqual((await req(path+'/peers/'+g1.id,undefined,g1.token)).data.answer,answer);
 assert.equal((await req(path+'/peers/'+g2.id,undefined,g2.token)).data.answer,null);
 assert.equal((await req(path+'/leave/'+g1.id,{},g1.token)).status,200);
 assert.equal((await req(path+'/peers',undefined,token)).data.peers.length,2);
 assert.ok((await req(path+'/peers',undefined,token)).data.peers.some(x=>x.id===g3.id));
 assert.equal((await req(path+'/join',offer)).status,201);
 n+=10001;assert.equal((await req(path+'/peers',undefined,token)).status,404);
});

test('host envelopes reject spoofable/malformed actor and membership data',()=>{
 const r={v:2,type:'roster',members:[0,5,6,123]};
 assert.deepEqual(parseHostFrame(JSON.stringify(r)),{type:'roster',members:r.members});
 for(const members of [[1,2],[0,0,1],[0,2,1],[0,1,2,3,4],[0,-1],[0,1.5]])assert.equal(parseHostFrame(JSON.stringify({...r,members})),null);
 const pose={v:1,type:'pose',x:220,seq:7,outfit:'wizard',action:'wave'};
 const packet={v:2,type:'pose',actor:123,pose};
 assert.equal(parseHostFrame(JSON.stringify(packet)).actor,123);
 assert.equal(parseHostFrame(JSON.stringify({...packet,actor:-1})),null);
 assert.equal(parseHostFrame(JSON.stringify({...packet,pose:{...pose,save:'x'}})),null);
 assert.equal(parsePose(JSON.stringify(packet)),null);
 assert.equal(parseHostFrame('x'.repeat(513)),null);
});

test('desk visit requires recipient agreement and clears on return, expiry or disconnect',async()=>{
 const {DeskVisitLedger,parseVisitCommand,parseVisitState}=await import('./desk-visits.mjs');
 const desk=new DeskVisitLedger(), all=[0,1,2,3];
 assert.equal(desk.apply(1,{op:'request',peer:1},all,0),false);
 assert.equal(desk.apply(1,{op:'request',peer:2},all,0),true);
 const invite=desk.view(2);
 assert.equal(desk.view(1).phase,'asking');assert.equal(invite.phase,'invited');assert.equal(desk.view(3),null);
 assert.equal(desk.apply(0,{op:'request',peer:1},all,0),false);
 assert.equal(desk.apply(0,{op:'request',peer:3},all,0),true);
 assert.equal(desk.apply(1,{op:'accept',id:invite.id},all,1),false);
 assert.equal(desk.apply(3,{op:'accept',id:invite.id},all,1),false);
 assert.equal(desk.apply(2,{op:'accept',id:invite.id},all,2),true);
 assert.equal(desk.view(1).phase,'away');assert.equal(desk.view(2).phase,'hosting');
 assert.equal(desk.apply(1,{op:'return',id:invite.id},all,3),true);
 assert.equal(desk.view(1),null);assert.equal(desk.view(2),null);
 desk.prune(all,26000);assert.equal(desk.view(3),null);
 assert.equal(desk.apply(1,{op:'request',peer:2},all,30000),true);
 const id=desk.view(1).id;
 assert.notEqual(id,invite.id);
 assert.equal(desk.apply(2,{op:'accept',id:invite.id},all,30001),false);
 assert.equal(desk.apply(2,{op:'accept',id},all,30001),true);
 desk.prune([0,1,3],30002);assert.equal(desk.view(1),null);
 assert.equal(parseVisitCommand(JSON.stringify({v:2,type:'visit',op:'request',peer:0})).peer,0);
 assert.equal(parseVisitCommand(JSON.stringify({v:2,type:'visit',op:'accept',id,actor:2})),null);
 assert.equal(parseVisitState(JSON.stringify({v:2,type:'visit-state',visit:{id,phase:'hosting',peer:0}})).visit.phase,'hosting');
 assert.equal(parseVisitState(JSON.stringify({v:2,type:'visit-state',visit:{id,phase:'hosting',peer:0,screen:'no'}})),null);
});
test('public signal mode requires exact host and origin; hides test tools',async t=>{
 assert.throws(()=>createSignalServer({publicOrigin:'http://example.invalid',stun:'stun:stun.example.invalid'}));
 assert.throws(()=>createSignalServer({publicOrigin:'https://example.invalid'}));
 assert.throws(()=>createSignalServer({publicOrigin:'https://example.invalid',stun:'stun:stun.example.invalid',selftest:true}));
 const s=createSignalServer({publicOrigin:'https://visit.example.invalid',stun:'stun:stun.example.invalid'});
 await new Promise(r=>s.listen(0,'127.0.0.1',r));
 t.after(()=>new Promise(r=>s.close(r)));
 const here='http://127.0.0.1:'+s.address().port;
 assert.equal((await fetch(here+'/health')).status,400);
 const {request}=await import('node:http');
 const call=(path,headers,method='GET')=>new Promise((resolve,reject)=>{
   const req=request(here+path,{method,headers},res=>{res.resume();resolve(res.statusCode);});
   req.on('error',reject);req.end(method==='POST'?'{}':undefined);
 });
 const host={Host:'visit.example.invalid'};
 assert.equal(await call('/health',host),200);
 assert.equal(await call('/selftest.html',host),404);
 const headers={...host,'content-type':'application/json',origin:'https://unexpected.invalid'};
 assert.equal(await call('/rooms',headers,'POST'),403);
 headers.origin='https://visit.example.invalid';
 assert.equal(await call('/rooms',headers,'POST'),201);
});
