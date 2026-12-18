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
test('no permanent website access, no website status overlay',()=>{
 const m=JSON.parse(readFileSync(join(root,'manifest.json'),'utf8'));
 assert.equal(m.host_permissions,undefined);
 assert.equal(m.content_scripts,undefined);
 assert.ok(m.permissions.includes('activeTab'));
 assert.ok(!watcher.includes('2147483647'));
 assert.ok(!background.includes('fetch('));
});

test('only the actual status bubble can drive the browser animation',()=>{
 const start=watcher.indexOf('function readingState()');
 const finish=watcher.indexOf('let controller;',start);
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
