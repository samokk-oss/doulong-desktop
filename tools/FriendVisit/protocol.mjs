// Closed wire vocabulary. No chat, files, commands, identifiers, or save-game fields.
const outfits=new Set(['classic','sleep','sailor','wizard','postman']);
const actions=new Set(['idle','walk','wave']);
export const validInvite=s=>typeof s==='string'&&/^[23456789ABCDEFGHJKLMNPQRSTUVWXYZ]{10}$/.test(s);
export function parsePose(data){
 if(typeof data!=='string'||data.length>256)return null;
 try{
  const m=JSON.parse(data);
  if(!m||Object.keys(m).length!==6||m.v!==1||m.type!=='pose'||!Number.isInteger(m.x)||m.x<0||m.x>1000||
     !Number.isInteger(m.seq)||m.seq<0||m.seq>2147483647||!outfits.has(m.outfit)||!actions.has(m.action))return null;
  return {v:1,type:'pose',seq:m.seq,x:m.x,action:m.action,outfit:m.outfit};
 }catch{return null;}
}

// Only the host may emit these envelopes; guest clients cannot set their own actor ID.
export const validActor=id=>Number.isInteger(id)&&id>=0&&id<=999999999;
export function parseHostFrame(raw){
 if(typeof raw!=='string'||raw.length>512)return null;
 try{
  const m=JSON.parse(raw);
  if(!m||m.v!==2)return null;
  if(m.type==='roster'&&Object.keys(m).length===3&&Array.isArray(m.members)&&m.members.length>=1&&
     m.members.length<=4&&m.members[0]===0&&m.members.every((id,i)=>validActor(id)&&(!i||id>m.members[i-1])))
   return {type:'roster',members:m.members.slice()};
  if(m.type==='pose'&&Object.keys(m).length===4&&validActor(m.actor)){
   const pose=parsePose(JSON.stringify(m.pose));if(pose)return {type:'pose',actor:m.actor,pose};
  }
 }catch{}
 return null;
}
