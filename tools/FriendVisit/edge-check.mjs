import {createSignalServer} from './server.mjs';
import {spawn} from 'node:child_process';
import {mkdtemp,readFile} from 'node:fs/promises';
import {join} from 'node:path';
import {tmpdir} from 'node:os';
const edge=process.argv[2];if(!edge)throw Error('Supply the path to msedge.exe.');
const pause=ms=>new Promise(r=>setTimeout(r,ms));
const server=createSignalServer({selftest:true});
await new Promise(r=>server.listen(0,'127.0.0.1',r));
const profile=await mkdtemp(join(tmpdir(),'Doulong-P2P-Edge-'));
const base='http://127.0.0.1:'+server.address().port;
const proc=spawn(edge,['--headless=new','--no-first-run','--no-default-browser-check','--remote-debugging-address=127.0.0.1','--remote-debugging-port=0','--user-data-dir='+profile,base+'/selftest.html'],{windowsHide:true,stdio:'ignore'});
let ws=null, childError;
proc.on('error',e=>{childError=e;});
try{
 const until=Date.now()+25000;let pages;
 while(Date.now()<until&&!pages){
  if(childError)throw childError;
  try{
   const port=(await readFile(join(profile,'DevToolsActivePort'),'utf8')).split(/\r?\n/)[0];
   const p=await fetch('http://127.0.0.1:'+port+'/json/list',{signal:AbortSignal.timeout(1200)}).then(r=>r.json());
   pages=p.find(x=>x.url===base+'/selftest.html');
  }catch{}
  if(!pages)await pause(250);
 }
 if(!pages)throw Error('Headless Edge did not open the local test page.');
 ws=new WebSocket(pages.webSocketDebuggerUrl);
 await new Promise((resolve,reject)=>{ws.addEventListener('open',resolve,{once:true});ws.addEventListener('error',reject,{once:true});});
 let id=0;
 function rpc(method,params={}){
  return new Promise((resolve,reject)=>{
   const n=++id, timer=setTimeout(()=>{ws.removeEventListener('message',onMessage);reject(Error('CDP timeout'));},6000);
   const onMessage=e=>{const o=JSON.parse(e.data);if(o.id!==n)return;clearTimeout(timer);ws.removeEventListener('message',onMessage);o.error?reject(Error(o.error.message)):resolve(o.result);};
   ws.addEventListener('message',onMessage);ws.send(JSON.stringify({id:n,method,params}));
  });
 }
 let line='pending';
 const end=Date.now()+65000;
 while(Date.now()<end&&line==='pending'){
  const result=await rpc('Runtime.evaluate',{expression:"document.getElementById('result')?.textContent || 'pending'",returnByValue:true});
  line=result.result.value??'pending';if(line==='pending')await pause(250);
 }
 console.log(line);if(!line.startsWith('PASS:'))process.exitCode=1;
 ws.send(JSON.stringify({id:++id,method:'Browser.close'}));await pause(700);
}finally{
 if(ws&&ws.readyState<2)ws.close();
 if(proc.exitCode===null)proc.kill();
 await new Promise(r=>server.close(r));
}
