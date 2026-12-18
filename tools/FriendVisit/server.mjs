import http from 'node:http';
import {randomBytes, randomInt, timingSafeEqual, createHash} from 'node:crypto';
import {readFileSync} from 'node:fs';
import {pathToFileURL} from 'node:url';

const alphabet='23456789ABCDEFGHJKLMNPQRSTUVWXYZ', capacity=4;
const key=()=>randomBytes(24).toString('base64url');
const digest=x=>createHash('sha256').update(x).digest();
const code=()=>Array.from({length:10},()=>alphabet[randomInt(alphabet.length)]).join('');
const validIce=x=>x===''||/^stuns?:[a-z0-9.-]{1,253}(?::[0-9]{1,5})?$/i.test(x);
const assets=new Map(['peer.mjs','protocol.mjs','desk-visits.mjs','desktop.html','desktop.mjs','selftest.html','selftest.mjs'].map(name=>[name,readFileSync(new URL(name,import.meta.url))]));
const fail=(status,reason)=>Object.assign(new Error(reason),{status});
function description(x,type) {
  if (!x || Object.keys(x).length!==2 || x.type!==type || typeof x.sdp!=='string' ||
      x.sdp.length>16384 || !x.sdp.startsWith('v=0') || !/^m=application /m.test(x.sdp)) throw fail(400,'invalid-description');
  return {type,sdp:x.sdp};
}
async function json(req){
 if(req.headers['content-type']?.split(';')[0]!=='application/json')throw fail(415,'json-required');
 const chunks=[];let size=0;
 for await(const b of req){size+=b.length;if(size>24576)throw fail(413,'too-large');chunks.push(b);}
 let value;try{value=JSON.parse(Buffer.concat(chunks));}catch{throw fail(400,'invalid-json');}
 if(!value||typeof value!=='object'||Array.isArray(value))throw fail(400,'invalid-json');return value;
}
export function createSignalServer({clock=Date.now,lifetime=600000,stun='',maxRooms=100,selftest=false,publicOrigin=''}={}) {
 if(!validIce(stun))throw new TypeError('Expected one explicit STUN URL, or empty.');
 let publicUrl=null;
 if(publicOrigin){
  const u=new URL(publicOrigin);
  if(u.protocol!=='https:'||u.origin!==publicOrigin||u.username||u.password||u.hostname==='localhost'||u.hostname==='127.0.0.1'||selftest||!stun)
   throw TypeError('Public beta requires one HTTPS origin, explicit STUN, and no self-test route.');
  publicUrl=u;
 }
 const rooms=new Map(),rl=new Map();
 const matches=(req,want)=>{
  const v=req.headers.authorization;
  return !!want&&typeof v==='string'&&/^Bearer [A-Za-z0-9_-]{32}$/.test(v)&&timingSafeEqual(digest(v.slice(7)),want);
 };
 const originAllowed=(req,writes)=>!req.headers.origin ? !writes : publicUrl ? req.headers.origin===publicUrl.origin : ['http://','https://'].some(u=>req.headers.origin===u+req.headers.host);
 const server=http.createServer(async(req,res)=>{
  res.setHeader('Cache-Control','no-store');
  res.setHeader('X-Content-Type-Options','nosniff');
  res.setHeader('Referrer-Policy','no-referrer');
  res.setHeader('Content-Security-Policy',"default-src 'none'; script-src 'self'; connect-src 'self'; frame-ancestors 'none'; base-uri 'none'");
  const reply=(status,body)=>{res.writeHead(status,{'content-type':'application/json; charset=utf-8'});res.end(JSON.stringify(body));};
  try{
   if(publicUrl&&req.headers.host!==publicUrl.host)throw fail(400,'unexpected-host');
   const method=req.method, path=new URL(req.url,'http://local').pathname;
   if(method==='GET'&&path==='/health')return reply(200,{ok:true,version:3});
   if(method==='GET'&&path==='/config')return reply(200,{version:3,capacity,iceServers:stun?[{urls:stun}]:[]});
   if(method==='GET'&&['/peer.mjs','/protocol.mjs','/desk-visits.mjs','/desktop.html','/desktop.mjs',...(selftest?['/selftest.html','/selftest.mjs']:[])].includes(path)){
    res.writeHead(200,{'content-type':path.endsWith('.html')?'text/html; charset=utf-8':'text/javascript; charset=utf-8'});return res.end(assets.get(path.slice(1)));
   }
   if(!originAllowed(req,method!=='GET'))throw fail(403,'invalid-origin');
   const now=clock();
   for(const [k,v] of rooms)if(v.expires<=now)rooms.delete(k);
   for(const [k,v] of rl)if(v.until<=now)rl.delete(k);
   // A reverse proxy must apply a client-IP quota before forwarding; do not trust arbitrary forwarded headers here.
   if(method==='POST'&&(path==='/rooms'||path.endsWith('/join'))){
    const ip=req.socket.remoteAddress;
    if(rl.size>=4096&&!rl.has(ip))throw fail(429,'too-many-requests');
    let rate=rl.get(ip);if(!rate){rate={until:now+60000,uses:0};rl.set(ip,rate);}
    if(++rate.uses>30)throw fail(429,'too-many-requests');
   }
   if(method==='POST'&&path==='/rooms'){
    if(rooms.size>=maxRooms)throw fail(503,'rooms-full');
    let id;do{id=code()}while(rooms.has(id));
    const host=key(),expires=now+lifetime;
    rooms.set(id,{host:digest(host),expires,slots:new Map(),nextSlot:1});
    return reply(201,{room:id,token:host,expires,capacity});
   }
   const match=/^\/rooms\/([23456789ABCDEFGHJKLMNPQRSTUVWXYZ]{10})(?:\/(join|peers|leave)(?:\/([1-9][0-9]{0,8}))?)?$/.exec(path);
   if(!match)throw fail(404,'not-found');
   const [,room,op,num]=match,r=rooms.get(room),slot=num?Number(num):0;
   if(!r)throw fail(404,'not-found');
   if(method==='POST'&&op==='join'&&!slot){
    const offer=description(await json(req),'offer');
    if(r!==rooms.get(room)||r.expires<=clock())throw fail(404,'not-found');
    if(r.slots.size>=capacity-1)throw fail(409,'room-full');
    const guest=key(),id=r.nextSlot++;
    r.slots.set(id,{guest:digest(guest),offer,answer:null});
    return reply(201,{id,token:guest,expires:r.expires});
   }
   const asHost=matches(req,r.host),member=r.slots.get(slot),asGuest=matches(req,member?.guest);
   if(!(asHost||asGuest))throw fail(403,'unauthorized');
   if(op==='peers'&&!slot&&method==='GET')return reply(200,{peers:[...r.slots].map(([id,p])=>({id,offer:p.offer,answered:!!p.answer}))});
   if(op==='peers'&&slot&&method==='GET'&&asGuest)return reply(200,{answer:member.answer});
   if(op==='peers'&&slot&&member&&method==='POST'&&asHost){
    const answer=description(await json(req),'answer');
    if(r!==rooms.get(room)||r.slots.get(slot)!==member||r.expires<=clock())throw fail(404,'not-found');
    if(member.answer)throw fail(409,'already-answered');
    member.answer=answer;return reply(200,{ok:true});
   }
   if(op==='leave'&&method==='POST'){
    if(asHost&&!slot)rooms.delete(room);
    else if(asGuest&&slot)r.slots.delete(slot);
    else throw fail(403,'unauthorized');
    return reply(200,{ok:true});
   }
   throw fail(404,'not-found');
  }catch(e){if(!res.headersSent&&!res.destroyed)reply(e.status??500,{error:e.status?e.message:'server-error'});}
 });
 server.requestTimeout=15000;server.headersTimeout=8000;server.keepAliveTimeout=2500;
 return server;
}
if(process.argv[1]&&pathToFileURL(process.argv[1]).href===import.meta.url){
 const port=Number(process.env.PORT??8787);
 const server=createSignalServer({stun:process.env.DOULONG_STUN??'',selftest:process.env.DOULONG_SELFTEST==='1',publicOrigin:process.env.DOULONG_PUBLIC_ORIGIN??''});
 server.listen(port,'127.0.0.1',()=>console.log('Doulong signaling ready: '+server.address().port));
}
