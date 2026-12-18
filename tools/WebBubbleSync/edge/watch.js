(()=>{
if(globalThis.__doulongWatchLoaded)return;globalThis.__doulongWatchLoaded=true;
function dotRoom(raw){try{const u=new URL(raw);if(u.origin!=='https://chatgpt.com'||u.username||u.password||u.hash)return null;const path=u.pathname.replace(/\/$/,'');const id=path==='/dots'&&u.searchParams.getAll('id').length===1?u.searchParams.get('id'):path.startsWith('/dots/')&&!u.searchParams.has('id')?decodeURIComponent(path.slice(6)):null;return id&&/^[A-Za-z0-9_~-]{6,180}$/.test(id)?id:null;}catch{return null;}}

const sel='div[data-message-id]';
const id=r=>r.getAttribute('data-message-id');
const rows=()=>{
 const lists=document.querySelectorAll('.conversation-viewport .messages-scroll .message-list');
 return lists.length===1?[...lists[0].querySelectorAll(sel)].filter(r=>!r.parentElement?.closest(sel)):null;
};
function ownership(row){
 const chain=['message-content','message-content-stack','message-content-line','message-bubble-content','message-bubble-wrap','message-row'];
 let n=row, line;
 for(const className of chain){
  n=n.parentElement;
  if(!n?.classList.contains(className))return 'unknown';
  if(n.classList.contains('self'))return 'self';
  if(className==='message-content-line')line=n;
 }
 if(n.querySelectorAll(sel).length!==1||n.querySelector(sel)!==row)return 'unknown';
 const l=getComputedStyle(line), r=getComputedStyle(n);
 if(l.justifyContent!=='normal'||r.justifyContent!=='normal'||l.flexDirection!=='row'||r.flexDirection!=='row')return 'unknown';
 return 'assistant';
}
function result(row){
 const s=getComputedStyle(row);
 if(!row.classList.contains('message-body')||s.justifyContent!=='normal'||s.flexDirection!=='column')return null;
 if(row.closest('[aria-busy=true],[data-state=streaming],[data-is-streaming=true]')||row.querySelector('[aria-busy=true],[data-state=streaming],[data-is-streaming=true]'))return null;
 const scope=row.closest('.message-content');
 if(!scope||scope.querySelectorAll(sel).length!==1)return null;
 const texts=row.querySelectorAll('.message-surface.message-bubble-surface > .message-bubble .message-text');
 if(texts.length>1||(texts[0]&&(texts[0].closest(sel)!==row||texts[0].closest('.message-surface')?.parentElement!==row)))return null;
 const body=(texts[0]?.innerText?.trim()||'').slice(0,20000);
 const attachments=[];
 function addFile(v){
   const clean=(v||'').trim().replace(/[\u0000-\u001f\u007f\u202a-\u202e\u2066-\u2069]/g,'').split(/[\\/]/).at(-1)?.trim();
   if(clean&&clean.length<=120&&/\.[a-z0-9]{1,10}$/i.test(clean)&&!attachments.includes(clean)&&attachments.length<8)attachments.push(clean);
 }
 for(const item of scope.querySelectorAll('a[download],[data-attachment-id],[data-testid="file-attachment"],[data-testid="attachment-card"]')){
   addFile(item.getAttribute('download')||item.getAttribute('title')||item.getAttribute('aria-label')||item.innerText);
 }
 const images=Array.from(scope.querySelectorAll('.message-bubble img,[data-attachment-id] img,[data-testid="image-attachment"] img')).filter(img=>{
   const r=img.getBoundingClientRect();return !img.closest('[aria-hidden=true]')&&r.width>=48&&r.height>=48;
 });
 if(images.some(i=>!i.complete))return null;
 if(!body&&!images.length&&!attachments.length)return null;
 return {body,attachments,images,sig:JSON.stringify([body,attachments,images.map(i=>[i.currentSrc,i.naturalWidth,i.naturalHeight])])};
}
function makePreview(img){
 if(!img||img.naturalWidth<1||img.naturalHeight<1)return '';
 for(const limit of [540,400,280,180]){
   const factor=Math.min(1,limit/Math.max(img.naturalWidth,img.naturalHeight));
   const canvas=document.createElement('canvas');
   canvas.width=Math.max(1,Math.round(img.naturalWidth*factor));
   canvas.height=Math.max(1,Math.round(img.naturalHeight*factor));
   try{
    const ctx=canvas.getContext('2d',{alpha:true});
    if(!ctx)return '';
    ctx.drawImage(img,0,0,canvas.width,canvas.height);
    const uri=canvas.toDataURL('image/png');
    if(uri.startsWith('data:image/png;base64,')&&uri.length<=320000+22)return uri.slice(22);
   }catch{return '';} finally{canvas.width=0;canvas.height=0;}
 }
 return '';
}
function readingState(){
 const list=document.querySelectorAll('.conversation-viewport .messages-scroll .message-list');
 if(list.length!==1)return false;
 const items=list[0].querySelectorAll(':scope > .typing-indicator[role="status"]');
 if(items.length!==1)return false;
 const el=items[0],css=getComputedStyle(el);
 if(el.closest('[aria-hidden="true"],[hidden],.message-text,[data-message-id]')||css.display==='none'||css.visibility!=='visible')return false;
 const bounds=el.getBoundingClientRect();
 return bounds.width>0&&bounds.height>0;
}
let controller, inProbe=false, path='', nextProbe=0, grant, phase='loaded';
function begin(token,original){
 const initial=rows(); if(!initial)return; const anchor=initial.at(-1); if(anchor&&!id(anchor))return;
 const seen=new Set(initial.map(id));const pending=new Map();
 let running=true,tick=0,inflight=false, indicatorObserver=null, indicatorResize=null, indicatorFrame=0;
 let signalPending=false, remoteMayBeThinking=false, sentActiveAt=0;
 let observed=readingState(), transitionAt=performance.now();
 const signal=(active)=>chrome.runtime.sendMessage({type:'signal',token,id:crypto.randomUUID(),created:Date.now(),active}).then(r=>r?.status==='signal-ok').catch(()=>false);
 function clearThinking(){
  if(signalPending||!remoteMayBeThinking)return;
  signalPending=true;
  signal(false).then(ok=>{if(ok)remoteMayBeThinking=false;}).finally(()=>{signalPending=false;});
 }
 function observeSignal(){
  const v=readingState(), now=performance.now();
  if(v!==observed){observed=v;transitionAt=now;}
  if(!v){clearThinking();return;}
  if(signalPending||now-transitionAt<250||(sentActiveAt>0&&now-sentActiveAt<1600))return;
  signalPending=true;remoteMayBeThinking=true;sentActiveAt=now;
  signal(true).finally(()=>{
   signalPending=false;
   if(!running||!readingState())clearThinking();
  });
 }
 function stop(){if(!running)return;running=false;clearThinking();clearInterval(tick);indicatorObserver?.disconnect();indicatorResize?.disconnect();if(indicatorFrame)cancelAnimationFrame(indicatorFrame);pending.clear();controller=null;}
 async function scan(){
  if(!running)return;
  if(location.href!==original||!dotRoom(original)){stop();return;}
  observeSignal();if(inflight)return;
  const current=rows();if(!current)return;const last=anchor?current.findIndex(r=>id(r)===id(anchor)):-1;if(anchor&&last<0)return;
  const fresh=new Map();
  const now=Date.now();
  for(const row of current.slice(last+1)){
   const key=id(row);
   if(!key||seen.has(key)||!/^[A-Za-z0-9_~-]{1,128}$/.test(key)||fresh.has(key))continue;
   fresh.set(key,row);
   if(!pending.has(key))pending.set(key,{created:now,text:null,changed:now,next:0});
  }
  for(const [key,p] of pending){
   if(!fresh.has(key)||now-p.created>89000){pending.delete(key);seen.add(key);continue;}
   const row=fresh.get(key), owner=ownership(row);
   if(owner==='self'){pending.delete(key);seen.add(key);continue;}
   const v=owner==='assistant'?result(row):null;
   const sig=v?.sig??null;
   if(sig!==p.sig||row!==p.row){p.sig=sig;p.row=row;p.changed=now;p.preview=undefined;}
   if(!v||now-p.changed<2000||now<p.next)continue;
   p.next=now+2500;inflight=true;
   if(p.preview===undefined)p.preview=makePreview(v.images[0]);
   let r;
   try{r=(await chrome.runtime.sendMessage({type:'notice',token,id:key,body:v.body,image:p.preview,hasImage:v.images.length>0,attachments:v.attachments,created:p.created}))?.status;}catch{}
   finally{inflight=false;}
   if(!running||location.href!==original)return;
   if(r==='displayed'||r==='duplicate'){
    seen.add(key);pending.delete(key);
   }else if(r==='paused'||r==='rejected'){seen.add(key);pending.delete(key);}

   break;
  }
 }
 const region=document.querySelector('.conversation-viewport');
 if(region){
  const update=()=>{
   if(indicatorFrame||!running)return;
   indicatorFrame=requestAnimationFrame(()=>{
    indicatorFrame=0;
    if(!running||location.href!==original)return;
    indicatorResize?.disconnect();
    const indicator=region.querySelector('.messages-scroll .message-list > .typing-indicator[role="status"]');
    if(indicator&&indicatorResize)indicatorResize.observe(indicator);
    observeSignal();
   });
  };
  indicatorObserver=new MutationObserver(update);
  indicatorObserver.observe(region,{subtree:true,childList:true,attributes:true,attributeFilter:['class','style','hidden','aria-hidden','role']});
  if(typeof ResizeObserver==='function')indicatorResize=new ResizeObserver(()=>{if(running&&location.href===original)observeSignal();});
  update();
 }
 controller={token,stop};tick=setInterval(scan,220);
}
chrome.runtime.onMessage.addListener((m,s,reply)=>{
 if(s.id!==chrome.runtime.id)return;
 if(m?.type==='panel-health'&&s.url===chrome.runtime.getURL('panel.html')){
  reply({phase:dotRoom(location.href)?phase:'not-dot'});return;
 }
 if(m?.type==='control-stop'&&controller?.token===m.token)controller.stop();
});
async function detect(){
 const current=location.href;
 if(path!==current){
  const old=grant;grant=undefined;
  controller?.stop();
  path=current;nextProbe=0;phase='loaded';
  if(old)chrome.runtime.sendMessage({type:'detach',token:old}).catch(()=>{});
 }
 if(!dotRoom(current)||inProbe||Date.now()<nextProbe)return;
 inProbe=true;phase='probing';
 try{
  const r=await chrome.runtime.sendMessage({type:'probe',url:current});
  if(location.href!==current)return;
  if(r?.status==='authorized'&&typeof r.token==='string'){
   grant=r.token;
   if(controller?.token!==r.token){
    controller?.stop();begin(r.token,current);
    chrome.runtime.sendMessage({type:'layout',token:r.token,ready:!!controller}).catch(()=>{});
   }
   phase=controller?'watching':'layout-missing';
   nextProbe=Date.now()+(controller?12000:1000);
  }else{controller?.stop();phase=['paused','busy','waiting','rejected','failed'].includes(r?.status)?r.status:'worker-no-reply';nextProbe=Date.now()+4000;}
 }catch{controller?.stop();phase='worker-no-reply';nextProbe=Date.now()+4000;}
 finally{inProbe=false;}
}
setInterval(detect,500);
addEventListener('pageshow',()=>{nextProbe=0;detect();});
addEventListener('pagehide',()=>{const token=grant;grant=undefined;controller?.stop();if(token)chrome.runtime.sendMessage({type:'detach',token}).catch(()=>{});});
detect();
})();