const out=document.querySelector('output');for(const b of document.querySelectorAll('button'))b.onclick=async()=>{b.disabled=true;try{const [tab]=await chrome.tabs.query({active:true,currentWindow:true});const r=await chrome.runtime.sendMessage({type:b.id,tabId:tab.id});out.textContent=({started:'同步已开启。只同步从现在起的新回复。',stopped:'同步已关闭，排队的消息已取消。',alreadystarted:'已经在同步。',wrong:'请切回已选中的豆龙私聊；正在同步的另一页不会被替换。',empty:'没找到当前会话的消息列表，未开始。',failed:'未能启动同步，没发送消息。'})[r?.status]||'未开启。';}catch{out.textContent='未能连接当前标签页。';}finally{b.disabled=false;}};

chrome.storage.session.get('thinkingDiag').then(x=>{
 const e=document.querySelector('#diag'),d=x.thinkingDiag||{};
 const label=(i)=>!i?'未检测到':({accepted:'桌宠已接收',paused:'桌宠已暂停',offline:'桌宠未连接',rejected:'验证未通过'})[i.state]||'未知';
 e.textContent='思考开始：'+label(d.start)+'；结束：'+label(d.stop);
}).catch(()=>{});