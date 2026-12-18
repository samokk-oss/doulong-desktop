function dotRoom(raw){try{const u=new URL(raw);if(u.origin!=='https://chatgpt.com'||u.username||u.password||u.hash)return null;const path=u.pathname.replace(/\/$/,'');const id=path==='/dots'&&u.searchParams.getAll('id').length===1?u.searchParams.get('id'):path.startsWith('/dots/')&&!u.searchParams.has('id')?decodeURIComponent(path.slice(6)):null;return id&&/^[A-Za-z0-9_~-]{6,180}$/.test(id)?id:null;}catch{return null;}}

const allowed = new Set(['displayed','duplicate','offline','paused','rejected','busy','signal-ok']);
const get = async()=> (await chrome.storage.session.get('arm')).arm;
const roomDiag = state=>chrome.storage.session.set({roomDiag:{state,at:Date.now()}});
const native = msg=>chrome.runtime.sendNativeMessage('com.doulong.community_bubble',msg);
const owns = (arm,s)=>arm&&s.frameId===0&&Number.isInteger(s.tab?.id)&&
  s.tab.id===arm.tab&&(s.documentId??null)===arm.document&&s.url===arm.url;
async function release(arm){
 await chrome.storage.session.remove('arm');
 if(arm)try{await chrome.tabs.sendMessage(arm.tab,{type:'control-stop',token:arm.token},arm.document?{documentId:arm.document}:{frameId:0});}catch{}
}
let chain=Promise.resolve();
chrome.runtime.onMessage.addListener((m,s,reply)=>{
 if(s.id!==chrome.runtime.id||!m||!['probe','detach','pause','resume','status','notice','signal','layout'].includes(m.type))return;
 const next=async()=>{
  const arm=await get();
  const paused=(await chrome.storage.local.get('paused')).paused===true;
  if(['pause','resume','status'].includes(m.type)){
   if(s.url!==chrome.runtime.getURL('panel.html'))return 'rejected';
   if(m.type==='status')return paused?'paused':arm?'watching':'waiting';
   await chrome.storage.local.set({paused:m.type==='pause'});
   if(m.type==='pause'){await release(arm);return 'paused';}
   return 'waiting';
  }
  if(s.frameId!==0||!Number.isInteger(s.tab?.id)||(s.documentLifecycle!==undefined&&s.documentLifecycle!=='active')){
   if(m.type==='probe'&&s.frameId===0&&dotRoom(s.url))await roomDiag('document-inactive');
   return 'rejected';
  }
  if(m.type==='detach'){
   if(arm?.tab===s.tab.id&&arm.document===(s.documentId??null)&&m.token===arm.token)await release(arm);
   return 'stopped';
  }
  if(paused)return 'paused';
  if(m.type==='probe'){
   const room=dotRoom(s.url);
   if(!room||m.url!==s.url){await roomDiag('url-mismatch');return 'rejected';}
   if(arm&&!owns(arm,s)){
    if(arm.expires>Date.now()&&arm.tab!==s.tab.id){await roomDiag('another-tab');return 'busy';}
    await release(arm);
   }
   let answer;
   try{answer=await native({Room:room,Id:'probe',Role:'extension',Body:'',Created:0,Completed:false,StatusSignal:'binding-check'});}catch{}
   if(answer?.Status!=='binding-match'){
    await roomDiag(answer?.Status==='rejected'?'binding-mismatch':'host-unavailable');
    if(owns(arm,s))await release(arm);
    return 'waiting';
   }
   const token=owns(arm,s)?arm.token:crypto.randomUUID();
   await chrome.storage.session.set({arm:{tab:s.tab.id,document:s.documentId??null,url:s.url,token,room,expires:Date.now()+45000},
     ...(!owns(arm,s)?{thinkingDiag:{}}:{})});
   if(!owns(arm,s))await roomDiag('matched');
   return {status:'authorized',token};
  }
  if(!owns(arm,s)||dotRoom(s.url)!==arm.room||m.token!==arm.token||arm.expires<Date.now())return 'rejected';
  if(m.type==='layout'){await roomDiag(m.ready===true?'watching':'layout-missing');return 'recorded';}
  if(m.type==='signal'){
    if(typeof m.active!=='boolean'||typeof m.id!=='string'||!/^[A-Za-z0-9_~-]{1,128}$/.test(m.id)||!Number.isSafeInteger(m.created)||Date.now()-m.created>(m.active?2200:8000)||m.created-Date.now()>3000)return 'rejected';

    let reply;
    try{reply=await native({Room:arm.room,Id:m.id,Body:'',Created:m.created,Role:'assistant',Completed:false,StatusSignal:m.active?'thinking':'idle'});}catch{}
    const saved=(await chrome.storage.session.get('thinkingDiag')).thinkingDiag||{};
    const channelState=reply?.Status==='signal-ok'?'accepted':reply?.Status==='paused'?'paused':reply?.Status==='rejected'?'rejected':'offline';
    const event=m.active?'start':'stop';
    saved[event]={state:channelState,at:Date.now()};await chrome.storage.session.set({thinkingDiag:saved});
    return channelState==='accepted'?'signal-ok':channelState;
  }
  const now=Date.now();
  if(typeof m.id!=='string'||!/^[A-Za-z0-9_~-]{1,128}$/.test(m.id)||typeof m.body!=='string'||m.body.length>20000||m.body.includes('\0')||!Number.isSafeInteger(m.created)||m.created>now+3000||m.created<now-90000)return 'rejected';
  if(typeof m.hasImage!=='boolean'||typeof m.image!=='string'||m.image.length>320000||!Array.isArray(m.attachments)||m.attachments.length>8||m.attachments.some(v=>typeof v!=='string'||v.length>120)||(!m.body.trim()&&!m.hasImage&&!m.attachments.length)||(!m.hasImage&&m.image))return 'rejected';

  const r=await native({Room:arm.room,Id:m.id,Body:m.body,ImagePng:m.image,HasImage:m.hasImage,Attachments:m.attachments,Created:m.created,Role:'assistant',Completed:true});
  await roomDiag(r?.Status==='displayed'||r?.Status==='duplicate'?'delivered':r?.Status==='paused'?'paused':'delivery-pending');
  return allowed.has(r?.Status)?r.Status:'offline';
 };
 chain=chain.catch(()=>{}).then(async()=>{try{const value=await next();reply(typeof value==='string'?{status:value}:value);}catch{reply({status:(m.type==='notice'||m.type==='signal')?'offline':'failed'});}});
 return true;
});
const end=(tabId,url)=>{chain=chain.catch(()=>{}).then(async()=>{const arm=await get();if(arm?.tab===tabId&&url!==arm.url)await release(arm);});};
chrome.tabs.onRemoved.addListener(tabId=>end(tabId,''));
chrome.tabs.onUpdated.addListener((id,c)=>{if(c.url!==undefined||c.status==='loading')end(id,c.status==='loading'?'':c.url);});