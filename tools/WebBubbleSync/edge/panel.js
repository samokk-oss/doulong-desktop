const out=document.querySelector('output'), toggle=document.querySelector('#toggle');
const label={watching:'已匹配绑定私聊，等待新回复。',waiting:'等待已绑定的私聊网页。',paused:'已暂停自动同步。'};
function render(r){
 const status=r?.status;
 out.textContent=label[status]||'暂时无法确认同步状态。';
 toggle.hidden=!label[status];
 toggle.dataset.next=status==='paused'?'resume':'pause';
 toggle.textContent=status==='paused'?'恢复自动同步':'暂停自动同步';
}
async function show(type){
 try{render(await chrome.runtime.sendMessage({type}));}catch{render(null);}
}
toggle.onclick=()=>show(toggle.dataset.next);
show('status');
chrome.storage.session.get('thinkingDiag').then(x=>{
 const e=document.querySelector('#diag'),d=x.thinkingDiag||{};
 const label=(i)=>!i?'未检测到':({accepted:'桌宠已接收',paused:'桌宠已暂停',offline:'桌宠未连接',rejected:'验证未通过'})[i.state]||'未知';
 e.textContent='回应开始：'+label(d.start)+'；结束：'+label(d.stop);
}).catch(()=>{});
const roomLabels={
 'document-inactive':'私聊页面还没激活。',
 'url-mismatch':'未识别到绑定的私聊地址。',
 'another-tab':'同一条私聊已经在其他标签页同步。',
 'binding-mismatch':'当前私聊和桌宠里的绑定不一致。',
 'host-unavailable':'扩展暂时联系不到桌宠的本机接收端。',
 matched:'已核对本机绑定，正在检测网页。',
 watching:'已找到网页对话区，等待新回复。',
 'layout-missing':'已经匹配私聊，但没找到网页对话区。',
 delivered:'有一条新回复已送达本机。',
 paused:'桌宠暂停接收。',
 'delivery-pending':'检测到新回复，但桌宠还没确认收到。'
};
function renderRoom(state){
 document.querySelector('#room').textContent=roomLabels[state?.state]||'还没检测到私聊页面。';
}
chrome.storage.session.get('roomDiag').then(x=>renderRoom(x.roomDiag)).catch(()=>{});
chrome.storage.onChanged.addListener((changes,area)=>{
 if(area==='session'&&changes.roomDiag)renderRoom(changes.roomDiag.newValue);
});
const pageLabels={
 loaded:'这页已经载入监听程序，等待检测。',
 probing:'正在核对当前页的本机绑定。',
 watching:'当前私聊正在自动同步。',
 'not-dot':'当前标签页不是可识别的 Dot 私聊。',
 'layout-missing':'当前页已绑定，但暂时找不到对话区。',
 'worker-no-reply':'当前页的监听程序已载入，但扩展后台没有回应。',
 waiting:'当前页已载入监听程序，等待本机绑定。',
 rejected:'当前页已载入监听程序，但未通过扩展验证。',
 failed:'当前页已载入监听程序，但连接检查失败。',
 busy:'同一条私聊可能正在另一标签页同步。',
 paused:'当前页的自动同步已暂停。'
};
async function showPage(){
 let label='当前标签页未加载监听。若这是 Dot 私聊，请刷新网页并检查扩展在此网站的访问权限。';
 try{
  const [tab]=await chrome.tabs.query({active:true,currentWindow:true});
  if(Number.isInteger(tab?.id)){
   const state=await chrome.tabs.sendMessage(tab.id,{type:'panel-health'},{frameId:0});
   label=pageLabels[state?.phase]||label;
  }
 }catch{}
 document.querySelector('#page').textContent=label;
}
showPage();