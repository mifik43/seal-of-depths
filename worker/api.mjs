import {accountService} from './account.mjs';
import {decodeSave,RACES,CLASSES} from '../web/engine.mjs';
import {createRoom,joinRoom,applyAction,publicRoom} from './coop.mjs';
const APP_ORIGIN='https://seal-of-depths-rpg.maroonstoat4096.chatgpt.site';
const json=(data,status=200)=>new Response(JSON.stringify(data),{status,headers:{'Content-Type':'application/json; charset=utf-8','Cache-Control':'private, no-store','X-Content-Type-Options':'nosniff'}});
const fail=(code,status=400)=>json({ok:false,error:code},status);
const safeId=(id)=>typeof id==='string'&&/^[a-zA-Z0-9._~:@/-]{1,256}$/.test(id);
function identity(req){const id=req.headers.get('oai-authenticated-user-id');if(!safeId(id))return null;let name=req.headers.get('oai-authenticated-user-full-name')||'';if(req.headers.get('oai-authenticated-user-full-name-encoding')==='percent-encoded-utf-8'){try{name=decodeURIComponent(name)}catch{name=''}}return {id,name:name.replace(/[\u0000-\u001f\u007f]/g,'').trim().slice(0,60)||'Путник'}}
function validWrite(req){const origin=req.headers.get('Origin'),fetchSite=req.headers.get('Sec-Fetch-Site'),url=new URL(req.url);return !!origin&&(origin===APP_ORIGIN||origin===url.origin)&&(!fetchSite||fetchSite==='same-origin')&&/^application\/json(?:\s*;|$)/i.test(req.headers.get('Content-Type')||'')}
async function body(req,limit){let length=req.headers.get('Content-Length');if(length!==null&&(!/^\d+$/.test(length)||Number(length)>limit))throw Error('too_large');const reader=req.body?.getReader();if(!reader)throw Error('invalid_json');let chunks=[],size=0;try{for(;;){let {done,value}=await reader.read();if(done)break;size+=value.byteLength;if(size>limit){await reader.cancel();throw Error('too_large')}chunks.push(value)}let bytes=new Uint8Array(size),offset=0;for(let chunk of chunks){bytes.set(chunk,offset);offset+=chunk.byteLength}return JSON.parse(new TextDecoder('utf-8',{fatal:true}).decode(bytes))}catch(e){if(e.message==='too_large')throw e;throw Error('invalid_json')}}
function props(obj,keys){return obj!==null&&typeof obj==='object'&&!Array.isArray(obj)&&Object.keys(obj).every(k=>keys.includes(k))}
function validRevision(n){return Number.isSafeInteger(n)&&n>=0&&n<=Number.MAX_SAFE_INTEGER-1}
function playerInput(b){if(!props(b,['name','race','classId','code'])||typeof b.name!=='string'||b.name.trim().length<1||b.name.length>24||/[\u0000-\u001f\u007f]/.test(b.name)||!Object.hasOwn(RACES,b.race)||!Object.hasOwn(CLASSES,b.classId))return null;return {name:b.name.trim(),race:b.race,classId:b.classId}}
function randomHex(bytes=16){return Array.from(crypto.getRandomValues(new Uint8Array(bytes)),x=>x.toString(16).padStart(2,'0')).join('')}
function diceRandom(){// 32-bit uniform source, unavailable to the client.
 const n=crypto.getRandomValues(new Uint32Array(1))[0];return n/4294967296;
}
const ts=()=>Date.now();
function serialize(s){let str=JSON.stringify(s);if(str.length>180000)throw Error('state_limit');return str}
function roomState(row){return JSON.parse(row.state_json)}
function memberIds(row){return JSON.parse(row.members_json)}
async function rowById(db,id){return db.prepare('SELECT * FROM coop_rooms WHERE id=?').bind(id).first()}
async function rowByInvite(db,code){return db.prepare('SELECT * FROM coop_rooms WHERE invite=?').bind(code).first()}
function viewRoom(row,user){if(!memberIds(row).includes(user.id))return null;let state=roomState(row),view=publicRoom(state,user.id);return {id:row.id,revision:row.revision,closed:!!row.closed,updatedAt:row.updated_at,invite:row.owner_id===user.id&&!row.closed?row.invite:undefined,room:view}}
function engineError(e){const code=typeof e?.code==='string'?e.code:typeof e?.message==='string'?e.message:'';const safe=/^[a-z][a-z0-9_]{0,50}$/i.test(code)?code:'invalid_action';return fail(safe,409)}
const actions=new Set(['start','attack','skill','guard','heal','advance','pass','check','cautious','aid']);
async function service(req,env){const url=new URL(req.url),path=url.pathname,method=req.method,user=identity(req);if(!user)return fail('sign_in_required',401);if(!env.DB)return fail('database_unavailable',503);let db=env.DB;
 if(!['GET','POST','PUT'].includes(method))return fail('method',405);
 if(method!=='GET'&&!validWrite(req))return fail('origin_or_type',403);
 if(path.startsWith('/api/account'))return accountService({path,method,db,user,req,body,json,fail});
 if(path==='/api/me'&&method==='GET'){
  const row=await db.prepare('SELECT revision,updated_at FROM solo_saves WHERE user_id=?').bind(user.id).first();
  return json({ok:true,profile:{name:user.name},save:row?{revision:row.revision,updatedAt:row.updated_at}:null});
 }
 if(path==='/api/save'){
  if(method==='GET'){let row=await db.prepare('SELECT revision,state_json,updated_at FROM solo_saves WHERE user_id=?').bind(user.id).first();if(!row)return json({ok:true,save:null,revision:0});let save=decodeSave(row.state_json);if(!save)return fail('save_unreadable',409);return json({ok:true,revision:row.revision,updatedAt:row.updated_at,save})}
  if(method!=='PUT')return fail('method',405);
  let b=await body(req,220000);if(!props(b,['revision','save'])||!validRevision(b.revision)||!b.save||typeof b.save!=='object')return fail('invalid_save');
  let s=decodeSave(JSON.stringify(b.save));if(!s)return fail('invalid_save');let state=JSON.stringify(s);if(state.length>200000)return fail('invalid_save');let now=ts();
  let result=b.revision===0?await db.prepare('INSERT INTO solo_saves(user_id,revision,state_json,updated_at) VALUES(?,1,?,?) ON CONFLICT(user_id) DO NOTHING').bind(user.id,state,now).run():await db.prepare('UPDATE solo_saves SET revision=revision+1,state_json=?,updated_at=? WHERE user_id=? AND revision=?').bind(state,now,user.id,b.revision).run();
  if(!result.meta?.changes)return fail('stale_save',409);
  return json({ok:true,revision:b.revision+1,updatedAt:now});
 }
 if(path==='/api/rooms'&&method==='GET'){
  let rows=await db.prepare('SELECT r.* FROM coop_members m JOIN coop_rooms r ON r.id=m.room_id WHERE m.user_id=? ORDER BY r.updated_at DESC LIMIT 20').bind(user.id).all();
  return json({ok:true,rooms:(rows.results||[]).map(r=>{let v=viewRoom(r,user);if(!v)return null;return {...v,invite:undefined}}).filter(Boolean)});
 }
 if(path==='/api/rooms'&&method==='POST'){
  let b=await body(req,4096),p=playerInput(b);if(!p||b.code!==undefined)return fail('invalid_player');
  const id=randomHex(),invite=randomHex(12).toUpperCase(),now=ts();let state;
  try{state=createRoom({ownerId:user.id,...p},diceRandom)}catch(e){return engineError(e)}
  let results=await db.batch([
    db.prepare(`INSERT INTO coop_rooms(id,invite,owner_id,revision,state_json,members_json,closed,created_at,updated_at)
      SELECT ?,?,?,1,?,?,0,?,? WHERE (SELECT COUNT(*) FROM coop_rooms WHERE owner_id=? AND closed=0)<5
      AND (SELECT COUNT(*) FROM coop_rooms WHERE owner_id=? AND created_at>=?)<12`).bind(id,invite,user.id,serialize(state),JSON.stringify([user.id]),now,now,user.id,user.id,now-86400000),
    db.prepare('INSERT OR IGNORE INTO coop_members(room_id,user_id) SELECT id,? FROM coop_rooms WHERE id=? AND owner_id=?').bind(user.id,id,user.id)
  ]);
  if(!results[0]?.meta?.changes)return fail('room_limit',429);
  return json({ok:true,...viewRoom(await rowById(db,id),user)},201);
 }
 if(path==='/api/rooms/join'&&method==='POST'){
  let b=await body(req,4096),p=playerInput(b);if(!p||typeof b.code!=='string'||!/^[A-Fa-f0-9]{24}$/.test(b.code.trim()))return fail('invalid_invite');
  const row=await rowByInvite(db,b.code.trim().toUpperCase());if(!row||row.closed)return fail('room_not_found',404);
  const members=memberIds(row);if(members.includes(user.id))return json({ok:true,...viewRoom(row,user)});
  let state;try{state=joinRoom(roomState(row),{userId:user.id,...p})}catch(e){return engineError(e)}
  if(members.length>=4)return fail('room_full',409);
  let nextMembers=JSON.stringify([...members,user.id]);
  let results=await db.batch([
    db.prepare('UPDATE coop_rooms SET state_json=?,members_json=?,revision=revision+1,updated_at=? WHERE id=? AND revision=? AND closed=0').bind(serialize(state),nextMembers,ts(),row.id,row.revision),
    db.prepare(`INSERT OR IGNORE INTO coop_members(room_id,user_id)
    SELECT r.id,? FROM coop_rooms r WHERE r.id=? AND EXISTS (SELECT 1 FROM json_each(r.members_json) WHERE value=?)`).bind(user.id,row.id,user.id)
  ]);
  if(!results[0]?.meta?.changes)return fail('stale_room',409);
  return json({ok:true,...viewRoom(await rowById(db,row.id),user)});
 }
 let m=path.match(/^\/api\/rooms\/([a-f0-9]{32})(\/action|\/close)?$/);
 if(m){let row=await rowById(db,m[1]);if(!row||!memberIds(row).includes(user.id))return fail('room_not_found',404);
  if(!m[2]&&method==='GET')return json({ok:true,...viewRoom(row,user)});
  if(method!=='POST'||!m[2])return fail('method',405);
  if(row.closed)return fail('room_closed',409);
  let b=await body(req,4096);if(!props(b,m[2]==='/close'?['revision']:['revision','action'])||!validRevision(b.revision)||b.revision!==row.revision)return fail('stale_room',409);
  if(m[2]==='/close'){
    if(row.owner_id!==user.id)return fail('owner_only',403);
    let r=await db.prepare('UPDATE coop_rooms SET closed=1,revision=revision+1,updated_at=? WHERE id=? AND revision=? AND closed=0 AND owner_id=?').bind(ts(),row.id,row.revision,user.id).run();
    if(!r.meta?.changes)return fail('stale_room',409);return json({ok:true,...viewRoom(await rowById(db,row.id),user)});
  }
  if(!props(b.action,['type','targetSlot'])||!actions.has(b.action.type)||Object.entries(b.action).some(([k,v])=>k!=='type'&&!(Number.isInteger(v)&&v>=0&&v<=4)))return fail('invalid_action');
  let next;try{next=applyAction(roomState(row),user.id,b.action,diceRandom)}catch(e){return engineError(e)}
  let r=await db.prepare('UPDATE coop_rooms SET state_json=?,revision=revision+1,updated_at=? WHERE id=? AND revision=? AND closed=0').bind(serialize(next),ts(),row.id,row.revision).run();
  if(!r.meta?.changes)return fail('stale_room',409);
  return json({ok:true,...viewRoom(await rowById(db,row.id),user)});
 }
 return fail('not_found',404);
}
export async function api(req,env){try{return await service(req,env)}catch(e){if(e?.message==='too_large')return fail('too_large',413);if(e?.message==='invalid_json')return fail('invalid_json');if(e?.message==='state_limit')return fail('state_limit',409);return fail('server_error',503)}}
