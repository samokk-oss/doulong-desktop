const { readFileSync } = require('node:fs');
const { test } = require('node:test');
const assert = require('node:assert/strict');
const { runInNewContext } = require('node:vm');
const { join } = require('node:path');
const root = join(__dirname, 'edge');
const background = readFileSync(join(root,'local.js'),'utf8');
const watcher = readFileSync(join(root,'watch.js'),'utf8');
const prefix = background.slice(0,background.indexOf('const allowed'));
const parse = runInNewContext(prefix+';dotRoom',{URL});
const origin='https://chatgpt.com';
const id='example-conversation';
const sel='div[data-message-id]';

test('supports canonical and legacy Dot addresses only',()=>{
 assert.equal(parse(origin+'/dots/'+id),id);
 assert.equal(parse(origin+'/dots?id='+id),id);
 for(const raw of [
  origin+'/c/'+id, origin+'/dots/'+id+'?id=someoneelse', origin+'/dots?id='+id+'&%69d=extra',
  origin+'/dots/id%2Fchild', origin+'/dots/'+id+'#x', 'https://chatgpt.com.example/dots/'+id,
  'http://chatgpt.com/dots/'+id, 'https://visitor@chatgpt.com/dots/'+id
 ]) assert.equal(parse(raw),null,raw);
});

function chain({self=false, align='normal', missing=false, duplicate=false}={}){
 const make=(name,style={})=>({
  classList:{contains(v){return name.split(' ').includes(v)}},style:{justifyContent:'normal',flexDirection:'row',...style}
 });
 const body=make('message-body');
 const names=['message-content','message-content-stack',missing?'missing':'message-content-line','message-bubble-content','message-bubble-wrap',self?'message-row self':'message-row'];
 let prev=body;
 for(const [i,n] of names.entries()){let p=make(n,i===2?{justifyContent:align}:{});prev.parentElement=p;prev=p;}
 prev.querySelectorAll=q=>q===sel?(duplicate?[body,body]:[body]):[];
 prev.querySelector=q=>q===sel?body:null;
 return body;
}
const start=watcher.indexOf('function ownership'), end=watcher.indexOf('function result');
const ownership=runInNewContext(watcher.slice(start,end)+';ownership',{sel,getComputedStyle:r=>r.style});
test('filters self rows and fails closed on ambiguous structure',()=>{
 assert.equal(ownership(chain()),'assistant');
 assert.equal(ownership(chain({self:true})),'self');
 for (const x of [{align:'flex-end'},{duplicate:true},{missing:true}]) assert.equal(ownership(chain(x)),'unknown');
 assert.equal(ownership(chain({self:true,align:'normal'})),'self');
});
test('auto-run only on ChatGPT and no status overlay or network forwarding',()=>{
 const m=JSON.parse(readFileSync(join(root,'manifest.json'),'utf8'));
 assert.equal(m.host_permissions,undefined);
 assert.deepEqual(m.content_scripts[0].matches,['https://chatgpt.com/*']);
 assert.equal(m.content_scripts[0].all_frames,undefined);
 assert.deepEqual(m.permissions,['nativeMessaging','storage']);
 assert.equal(m.commands,undefined);
 assert.ok(!watcher.includes('2147483647'));
 assert.ok(!background.includes('fetch('));
});
test('only the actual status bubble can drive the browser animation',()=>{
 const start=watcher.indexOf('function readingState()');
 const finish=watcher.indexOf('let controller,',start);
 const root='.conversation-viewport .messages-scroll .message-list';
 const scope=':scope > .typing-indicator[role="status"]';
 const box=(w,h,isHidden=false,visibility='visible')=>({closest:()=>isHidden,getBoundingClientRect:()=>({width:w,height:h}),visibility});
 const run=(nodes,roots=1)=>{
  const list={querySelectorAll:s=>{assert.equal(s,scope);return nodes;}};
  const document={querySelectorAll:s=>{assert.equal(s,root);return Array(roots).fill(list);}};
  return runInNewContext(watcher.slice(start,finish)+';readingState()',{document,getComputedStyle:el=>({display:'block',visibility:el.visibility})});
 };
 assert.equal(run([box(78,37)]),true);
 for(const markers of [[],[box(0,37)],[box(78,0)],[box(78,37,true)],[box(78,37,false,'hidden')],[box(78,37),box(78,37)]])
  assert.equal(run(markers),false);
 assert.equal(run([box(78,37)],2),false);
});
test('paths from message attachments are never fetched by the browser bridge',()=>{
 assert.ok(!watcher.includes('fetch('));
 assert.ok(!watcher.includes('chrome.downloads'));
 assert.ok(watcher.includes("toDataURL('image/png')"));
});

function makeWorker() {
 const api={}, calls=[], stops=[], storage=(values={})=>({
  get:async (key)=>({[key]:values[key]}),set:async (v)=>Object.assign(values,v),remove:async (key)=>delete values[key]
 });
 const chrome={storage:{local:storage(),session:storage()},runtime:{
  id:'fixture',getURL:p=>'chrome-extension://fixture/'+p,
  onMessage:{addListener:f=>api.message=f},sendNativeMessage:async (_name,message)=>{
   calls.push(message);
   return {Status:message.StatusSignal==='binding-check'?(message.Room===id?'binding-match':'rejected'):'displayed'};
  }
 },tabs:{sendMessage:async (...a)=>stops.push(a),onRemoved:{addListener:f=>api.close=f},onUpdated:{addListener:f=>api.update=f}}};
 let token=0;
 runInNewContext(background,{URL,chrome,crypto:{randomUUID:()=>String(++token)}});
 return {api,calls,stops,send:(m,s)=>new Promise((resolve)=>api.message(m,s,resolve))};
}
const roomUrl=origin+'/dots/'+id;
const sender=(url=roomUrl,tab=4,documentId='first')=>({id:'fixture',url,tab:{id:tab},frameId:0,documentId,documentLifecycle:'active'});
const popup={id:'fixture',url:'chrome-extension://fixture/panel.html'};
const probe=url=>({type:'probe',url});
test('opens bound room automatically; navigation and refresh establish a new lease',async()=>{
 const w=makeWorker();
 assert.equal((await w.send(probe(roomUrl),sender())).status,'authorized');
 const old=(await w.send(probe(roomUrl),sender())).token;
 assert.equal((await w.send(probe(roomUrl),sender(roomUrl,8,'second'))).status,'busy');
 w.api.update(4,{status:'loading'});
 const refreshed=await w.send(probe(roomUrl),sender(roomUrl,4,'reload'));
 assert.equal(refreshed.status,'authorized');
 assert.notEqual(refreshed.token,old);
 assert.equal((await w.send({type:'notice',token:old},sender())).status,'rejected');
 assert.equal((await w.send({type:'notice',token:refreshed.token,id:'msg',body:'example',image:'',hasImage:false,attachments:[],created:Date.now()},sender(roomUrl,4,'reload'))).status,'displayed');
});
test('wrong, unbound, paused and child-frame pages cannot start scanning',async()=>{
 const w=makeWorker(), different=origin+'/dots/not-my-room';
 assert.equal((await w.send(probe(roomUrl),sender(different))).status,'rejected');
 assert.equal((await w.send(probe(roomUrl),{...sender(),frameId:1})).status,'rejected');
 assert.equal((await w.send(probe(roomUrl),{...sender(),documentLifecycle:'prerender'})).status,'rejected');
 assert.equal(w.calls.length,0);
 assert.equal((await w.send(probe(different),sender(different))).status,'waiting');
 assert.equal(w.calls[0].Body,'');
 assert.equal((await w.send({type:'pause'},sender())).status,'rejected');
 assert.equal((await w.send({type:'pause'},popup)).status,'paused');
 assert.equal((await w.send(probe(roomUrl),sender())).status,'paused');
 assert.equal(w.calls.length,1);
 await w.send({type:'resume'},popup);
 assert.equal((await w.send(probe(roomUrl),sender())).status,'authorized');
});
test('watch script does not touch message DOM before its binding is accepted',async()=>{
 let queries=0, wake, healthListener, auth=false, posted=[];
 const location={href:origin+'/c/synthetic'};
 const document={querySelectorAll:()=>{queries++;return [];}};
 const chrome={runtime:{id:'fixture',getURL:p=>'chrome-extension://fixture/'+p,onMessage:{addListener(f){healthListener=f;}},sendMessage:async m=>{posted.push(m);return auth?{status:'authorized',token:'t'}:{status:'waiting'};}}};
 const ctx={URL,location,document,chrome,setInterval:f=>{wake=f;},addEventListener(){},Date:{now:()=>0}};
 runInNewContext(watcher,ctx);
 assert.equal(posted.length,0);
 let page;
 healthListener({type:'panel-health'},{id:'fixture',url:'chrome-extension://fixture/panel.html'},r=>page=r);
 assert.equal(page.phase,'not-dot');
 assert.equal(queries,0);
 location.href=origin+'/dots/not-my-room';
 await wake();
 assert.equal(posted.length,1);
 assert.equal(queries,0);
 location.href=roomUrl;auth=true;
 await wake();
 assert.equal(queries,1); // Existing rows establish the initial watermark; no messages are sent.
 assert.ok(posted.every(m=>m.type==='probe'||(m.type==='layout'&&m.ready===false)));
});

test('browser with optional lifecycle and document metadata omitted still needs the exact bound tab token',async()=>{
 const w=makeWorker(), s={...sender(),documentId:undefined,documentLifecycle:undefined};
 const r=await w.send(probe(roomUrl),s);
 assert.equal(r.status,'authorized');
 assert.equal((await w.send({type:'layout',token:r.token,ready:true},s)).status,'recorded');
 assert.equal((await w.send({type:'layout',token:'incorrect',ready:true},s)).status,'rejected');
});