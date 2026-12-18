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