import {validActor} from './protocol.mjs';
const isId=id=>Number.isInteger(id)&&id>0&&id<=2147483647;
const phases=new Set(['asking','invited','away','hosting']);
const commands=new Set(['accept','decline','cancel','return','dismiss']);
function object(raw,max=256){
 if(typeof raw!=='string'||raw.length>max)return null;
 try{const m=JSON.parse(raw);return m&&typeof m==='object'&&!Array.isArray(m)?m:null;}catch{return null;}
}
export function parseVisitCommand(raw){
 const m=object(raw);
 if(!m||Object.keys(m).length!==4||m.v!==2||m.type!=='visit')return null;
 if(m.op==='request'&&validActor(m.peer))return {op:m.op,peer:m.peer};
 if(commands.has(m.op)&&isId(m.id))return {op:m.op,id:m.id};
 return null;
}
export function parseVisitState(raw){
 const m=object(raw);
 if(!m||Object.keys(m).length!==3||m.v!==2||m.type!=='visit-state')return null;
 if(m.visit===null)return {visit:null};
 const x=m.visit;
 if(!x||Object.keys(x).length!==3||!isId(x.id)||!validActor(x.peer)||!phases.has(x.phase))return null;
 return {visit:{id:x.id,peer:x.peer,phase:x.phase}};
}
// Pure in-memory authority. Never receives desktop pixels, folders or save-game data.
export class DeskVisitLedger{
 #rows=new Map();#next=0;
 prune(members,now){
  for(const [id,x] of this.#rows){
   if(!members.includes(x.from)||!members.includes(x.to)||(!x.active&&now>=x.until))this.#rows.delete(id);
  }
 }
 view(actor){
  for(const [id,x] of this.#rows){
   if(x.from===actor)return {id,peer:x.to,phase:x.active?'away':'asking'};
   if(x.to===actor)return {id,peer:x.from,phase:x.active?'hosting':'invited'};
  }
  return null;
 }
 apply(actor,cmd,members,now){
  this.prune(members,now);
  if(!cmd||!members.includes(actor))return false;
  if(cmd.op==='request'){
   if(actor===cmd.peer||!members.includes(cmd.peer)||this.view(actor)||this.view(cmd.peer)||this.#next>=2147483647)return false;
   this.#rows.set(++this.#next,{from:actor,to:cmd.peer,until:now+25000,active:false});return true;
  }
  const v=this.#rows.get(cmd.id);if(!v)return false;
  if(cmd.op==='accept'&&!v.active&&actor===v.to){v.active=true;return true;}
  if((cmd.op==='decline'&&!v.active&&actor===v.to)||(cmd.op==='cancel'&&!v.active&&actor===v.from)||
     (cmd.op==='return'&&v.active&&actor===v.from)||(cmd.op==='dismiss'&&v.active&&actor===v.to)){
   this.#rows.delete(cmd.id);return true;
  }
  return false;
 }
}
