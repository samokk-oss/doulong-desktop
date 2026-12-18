function dotRoom(raw){try{const u=new URL(raw);if(u.origin!=='https://chatgpt.com'||u.username||u.password||u.hash)return null;const path=u.pathname.replace(/\/$/,'');const id=path==='/dots'&&u.searchParams.getAll('id').length===1?u.searchParams.get('id'):path.startsWith('/dots/')&&!u.searchParams.has('id')?decodeURIComponent(path.slice(6)):null;return id&&/^[A-Za-z0-9_~-]{6,180}$/.test(id)?id:null;}catch{return null;}}

const allowed = new Set(['displayed','duplicate','offline','paused','rejected','busy','signal-ok']);
const get = async()=> (await chrome.storage.session.get('arm')).arm;
let chain=Promise.resolve();
chrome.runtime.onMessage.addListener((m,s,reply)=>{
 if(s.id!==chrome.runtime.id||!m||!['start','stop','notice','signal'].includes(m.type))return;
 const next=async()=>{
  if(m.type==='start'||m.type==='stop'){
   if(s.url!==chrome.runtime.getURL('panel.html')||!Number.isInteger(m.tabId))return 'wrong';
   const arm=await get();
   if(arm&&arm.tab!==m.tabId)return 'wrong';
   if(m.type==='stop'){
    await chrome.storage.session.remove('arm');
    try{await chrome.tabs.sendMessage(m.tabId,{type:'control-stop'});}catch{}
    return 'stopped';
   }
   const tab=await chrome.tabs.get(m.tabId);
   const room=dotRoom(tab.url);if(!room)return 'wrong';
   if(arm?.tab===tab.id)return 'alreadystarted';
   await chrome.scripting.executeScript({target:{tabId:tab.id},files:['watch.js']});
   const token=crypto.randomUUID();
   await chrome.storage.session.set({arm:{tab:tab.id,url:tab.url,token,room},thinkingDiag:{}});
   try{const r=await chrome.tabs.sendMessage(tab.id,{type:'control-start',token});if(r?.status==='started')return 'started';await chrome.storage.session.remove('arm');return r?.status||'failed';}
   catch{await chrome.storage.session.remove('arm');return 'failed';}
  }
  const arm=await get();
  if(!arm||s.frameId!==0||s.tab?.id!==arm.tab||s.url!==arm.url||dotRoom(s.url)!==arm.room||m.token!==arm.token)return 'rejected';
  if(m.type==='signal'){
    if(typeof m.active!=='boolean'||typeof m.id!=='string'||!/^[A-Za-z0-9_~-]{1,128}$/.test(m.id)||!Number.isSafeInteger(m.created)||Date.now()-m.created>(m.active?2200:8000)||m.created-Date.now()>3000)return 'rejected';
    const tab=await chrome.tabs.get(arm.tab);
    if(tab.url!==arm.url||(m.active&&Date.now()-m.created>2200))return 'rejected';
    let reply;
    try{reply=await chrome.runtime.sendNativeMessage('com.doulong.community_bubble',{Room:arm.room,Id:m.id,Body:'',Created:m.created,Role:'assistant',Completed:false,StatusSignal:m.active?'thinking':'idle'});}catch{}
    const saved=(await chrome.storage.session.get('thinkingDiag')).thinkingDiag||{};
    const channelState=reply?.Status==='signal-ok'?'accepted':reply?.Status==='paused'?'paused':reply?.Status==='rejected'?'rejected':'offline';
    const event=m.active?'start':'stop';
    saved[event]={state:channelState,at:Date.now()};await chrome.storage.session.set({thinkingDiag:saved});
    return channelState==='accepted'?'signal-ok':channelState;
  }
  const now=Date.now();
  if(typeof m.id!=='string'||!/^[A-Za-z0-9_~-]{1,128}$/.test(m.id)||typeof m.body!=='string'||m.body.length>20000||m.body.includes('\0')||!Number.isSafeInteger(m.created)||m.created>now+3000||m.created<now-90000)return 'rejected';
  if(typeof m.hasImage!=='boolean'||typeof m.image!=='string'||m.image.length>320000||!Array.isArray(m.attachments)||m.attachments.length>8||m.attachments.some(v=>typeof v!=='string'||v.length>120)||(!m.body.trim()&&!m.hasImage&&!m.attachments.length)||(!m.hasImage&&m.image))return 'rejected';
  const tab=await chrome.tabs.get(arm.tab);
  if(tab.url!==arm.url)return 'rejected';
  const r=await chrome.runtime.sendNativeMessage('com.doulong.community_bubble',{Room:arm.room,Id:m.id,Body:m.body,ImagePng:m.image,HasImage:m.hasImage,Attachments:m.attachments,Created:m.created,Role:'assistant',Completed:true});
  return allowed.has(r?.Status)?r.Status:'offline';
 };
 chain=chain.catch(()=>{}).then(async()=>{try{reply({status:await next()});}catch{reply({status:(m.type==='notice'||m.type==='signal')?'offline':'failed'});}});
 return true;
});
const end=(tabId,url)=>{chain=chain.catch(()=>{}).then(async()=>{const arm=await get();if(arm?.tab===tabId&&url!==arm.url){await chrome.storage.session.remove('arm');try{await chrome.tabs.sendMessage(tabId,{type:'control-stop'});}catch{}}});};
chrome.tabs.onRemoved.addListener(tabId=>end(tabId,''));
chrome.tabs.onUpdated.addListener((id,c)=>{if(c.url!==undefined||c.status==='loading')end(id,c.status==='loading'?'':c.url);});
