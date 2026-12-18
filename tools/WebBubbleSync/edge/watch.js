(()=>{
if(globalThis.__doulongWatchLoaded)return;globalThis.__doulongWatchLoaded=true;
function dotRoom(raw){try{const u=new URL(raw);if(u.origin!=='https://chatgpt.com'||u.username||u.password||u.hash)return null;const path=u.pathname.replace(/\/$/,'');const id=path==='/dots'&&u.searchParams.getAll('id').length===1?u.searchParams.get('id'):path.startsWith('/dots/')&&!u.searchParams.has('id')?decodeURIComponent(path.slice(6)):null;return id&&/^[A-Za-z0-9_~-]{6,180}$/.test(id)?id:null;}catch{return null;}}

const sel='div[data-message-id]';
const id=r=>r.getAttribute('data-message-id');
const rows=()=>[...document.querySelectorAll(sel)].filter(r=>!r.parentElement?.closest(sel));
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
 const texts=row.querySelectorAll('.message-surface.message-bubble-surface > .message-bubble .message-text');
 if(texts.length!==1||texts[0].closest(sel)!==row||texts[0].closest('.message-surface')?.parentElement!==row)return null;
 if(texts[0].querySelector('img,video,audio,canvas,iframe,svg,input,textarea,[role=button]'))return null;
 const v=texts[0].innerText?.trim();
 return v&&v.length<=1800?v:null;
}
let controller;
chrome.runtime.onMessage.addListener((m,s,respond)=>{
 if(s.id!==chrome.runtime.id)return;
 if(m?.type==='control-stop'){controller?.stop();respond({status:'stopped'});return;}
 if(m?.type!=='control-start'||typeof m.token!=='string'||!dotRoom(location.href))return;
 if(controller){respond({status:'started'});return;}
 const initial=rows(); const anchor=initial.at(-1); if(!anchor||!id(anchor)){respond({status:'empty'});return;}
 const seen=new Set(initial.map(id));const pending=new Map(); const original=location.href;
 let running=true,tick=0,inflight=false;
 function stop(){running=false;clearInterval(tick);pending.clear();controller=null;}
 async function scan(){
  if(!running||inflight)return;
  if(location.href!==original||!dotRoom(original)){stop();return;}
  const current=rows();const last=current.findIndex(r=>id(r)===id(anchor));if(last<0)return;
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
   if(v!==p.text||row!==p.row){p.text=v;p.row=row;p.changed=now;}
   if(!v||now-p.changed<2000||now<p.next)continue;
   p.next=now+2500;inflight=true;
   let r;
   try{r=(await chrome.runtime.sendMessage({type:'notice',token:m.token,id:key,body:v,created:p.created}))?.status;}catch{}
   finally{inflight=false;}
   if(!running||location.href!==original)return;
   if(r==='displayed'||r==='duplicate'){
    seen.add(key);pending.delete(key);
   }else if(r==='paused'||r==='rejected'){seen.add(key);pending.delete(key);}

   break;
  }
 }
 controller={stop};tick=setInterval(scan,350);respond({status:'started'});
});
})();
