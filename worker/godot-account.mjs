// Passwordless standalone Godot accounts. An issued 256-bit recovery key is the
// login credential; only its SHA-256 digest is retained. Bearer sessions are
// independent, expiring, and revocable. Solo backup state is untrusted player data.
export const GODOT_ORIGIN='https://seal-of-depths-3d.maroonstoat4096.chatgpt.site';
const API_ORIGIN='https://seal-of-depths-rpg.maroonstoat4096.chatgpt.site';
const PREFIX='/api/godot/v1';
const KEY=/^SEAL3D-[a-f0-9]{64}$/;
const SESSION=/^SEAL3D-S-[a-f0-9]{64}$/;
const SESSION_TTL=7*86400000;
const MAX_CODE=350000, MAX_RAW=256*1024;
const NAME=/^[^\p{Cc}\p{Cf}\p{Cs}]{1,32}$/u;
const object=v=>v!==null&&typeof v==='object'&&!Array.isArray(v);
const exact=(v,ks)=>object(v)&&Object.keys(v).length===ks.length&&ks.every(k=>Object.hasOwn(v,k));
const number=(n,a,b)=>Number.isSafeInteger(n)&&n>=a&&n<=b;
const hex=b=>Array.from(b,x=>x.toString(16).padStart(2,'0')).join('');
const random=n=>hex(crypto.getRandomValues(new Uint8Array(n)));
async function digest(value){return hex(new Uint8Array(await crypto.subtle.digest('SHA-256',typeof value==='string'?new TextEncoder().encode(value):value)))}
const keyHash=key=>digest('seal3d-account-v1:'+key);
const sessionHash=token=>digest('seal3d-session-v1:'+token);
const nameValue=v=>typeof v==='string'?v.normalize('NFC').trim():'';
function headers(origin){
 const h={'Content-Type':'application/json; charset=utf-8','Cache-Control':'private, no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer','Vary':'Origin'};
 if(origin===GODOT_ORIGIN||origin===API_ORIGIN)Object.assign(h,{'Access-Control-Allow-Origin':origin,'Access-Control-Allow-Methods':'GET, POST, PUT, DELETE, OPTIONS','Access-Control-Allow-Headers':'X-Seal-Session, Content-Type','Access-Control-Max-Age':'600'});
 return h;
}
async function readJSON(req,limit){
 const len=req.headers.get('Content-Length');
 if(len!==null&&(!/^\d+$/.test(len)||Number(len)>limit))throw Error('too_large');
 const reader=req.body?.getReader();
 if(!reader)throw Error('invalid_json');
 let parts=[],size=0;
 try{
  for(;;){const {done,value}=await reader.read();if(done)break;size+=value.byteLength;if(size>limit){await reader.cancel();throw Error('too_large')}parts.push(value)}
  const data=new Uint8Array(size);let offset=0;for(const p of parts){data.set(p,offset);offset+=p.byteLength}
  return JSON.parse(new TextDecoder('utf-8',{fatal:true}).decode(data));
 }catch(e){if(e.message==='too_large')throw e;throw Error('invalid_json')}
}
async function quota(db,scope,max,now){
 const window=Math.floor(now/3600000);
 // Atomic quota, cross-device anonymous; old hourly rows do not accumulate.
 await db.prepare('DELETE FROM godot_rate WHERE window<?').bind(window-1).run();
 const r=await db.prepare(`INSERT INTO godot_rate(scope,window,hits) VALUES(?,?,1)
 ON CONFLICT(scope,window) DO UPDATE SET hits=hits+1 WHERE hits<?`).bind(scope,window,max).run();
 return !!r.meta?.changes;
}
async function sessionData(db,req,now){
 const token=req.headers.get('X-Seal-Session')||'';
 if(!SESSION.test(token))return null;
 const hash=await sessionHash(token);
 const row=await db.prepare('SELECT s.token_hash,s.expires_at,a.id,a.display_name FROM godot_sessions s JOIN godot_accounts a ON a.id=s.account_id WHERE s.token_hash=? AND s.expires_at>?').bind(hash,now).first();
 return row;
}
async function createSession(db,id,now){
 const token='SEAL3D-S-'+random(32),hash=await sessionHash(token),expiresAt=now+SESSION_TTL;
 // Eight simultaneous devices. Cleanup and bound rows atomically.
 await db.batch([
  db.prepare('DELETE FROM godot_sessions WHERE expires_at<=?').bind(now),
  db.prepare('DELETE FROM godot_sessions WHERE account_id=? AND token_hash IN (SELECT token_hash FROM godot_sessions WHERE account_id=? ORDER BY created_at DESC,token_hash DESC LIMIT -1 OFFSET 7)').bind(id,id),
  db.prepare('INSERT INTO godot_sessions(token_hash,account_id,created_at,expires_at) VALUES(?,?,?,?)').bind(hash,id,now,expiresAt)
 ]);
 return {token,expiresAt};
}
function slotMeta(r,slot){return r?{slot,revision:r.revision,updatedAt:r.updated_at,hero:{name:r.hero_name,level:r.hero_level,region:r.region}}:{slot,revision:0,hero:null}}
async function slots(db,id){const {results=[]}=await db.prepare('SELECT slot,revision,hero_name,hero_level,region,updated_at FROM godot_slots WHERE account_id=?').bind(id).all();return [1,2,3,4].map(n=>slotMeta(results.find(x=>x.slot===n),n))}
export async function inspectCode(code){
 if(typeof code!=='string'||code.length>MAX_CODE)return null;
 const m=/^SEAL-GODOT-1:([A-Za-z0-9+/]+={0,2}):([a-f0-9]{64})$/.exec(code.trim());
 if(!m||m[1].length%4!==0)return null;
 try{
  const binary=atob(m[1]);if(binary.length>MAX_RAW||btoa(binary)!==m[1])return null;
  const bytes=Uint8Array.from(binary,c=>c.charCodeAt(0));
  if(await digest(bytes)!==m[2])return null;
  const s=JSON.parse(new TextDecoder('utf-8',{fatal:true}).decode(bytes));
  if(!object(s)||!number(s.version,1,20)||typeof s.hero_name!=='string'||s.hero_name.trim()!==s.hero_name||s.hero_name.length<1||s.hero_name.length>24||!NAME.test(s.hero_name)||!number(s.level,1,20)||!['human','elf','dwarf','orc'].includes(s.race)||!['warrior','mage','ranger','cleric'].includes(s.class))return null;
  const region=s.region??'dungeon';
  if(!(s.version>=20?['dungeon','frontier','crypt','wilds','highlands','moonwood','obsidian','undersea','skyrealm','underworld','seal_temple','legion_fort','interior']:s.version>=19?['dungeon','frontier','crypt','wilds','highlands','moonwood','obsidian','undersea','skyrealm','underworld','seal_temple','legion_fort']:s.version>=17?['dungeon','frontier','crypt','wilds','highlands','moonwood','obsidian','undersea','skyrealm','underworld']:s.version>=16?['dungeon','frontier','crypt','wilds','highlands','moonwood','obsidian','undersea','skyrealm']:['dungeon','frontier','crypt','wilds','highlands','moonwood','obsidian']).includes(region)||!object(s.inventory)||!object(s.training)||!object(s.enemy_hp)||!number(s.hp,1,500)||!number(s.mp,0,300))return null;
  // This is a private backup, not authoritative gameplay or premium currency.
  // Native ExpeditionState.load_data performs full semantic validation before import.
  return {code:code.trim(),name:s.hero_name,level:s.level,region};
 }catch{return null}
}
export async function godotAPI(req,env,clock=()=>Date.now()){
 const origin=req.headers.get('Origin');
 const json=(v,status=200)=>new Response(JSON.stringify(v),{status,headers:headers(origin)});
 const fail=(error,status=400)=>json({ok:false,error},status);
 if(origin!==null&&origin!==GODOT_ORIGIN&&origin!==API_ORIGIN)return fail('origin_denied',403);
 const path=new URL(req.url).pathname,method=req.method;
 if(method==='OPTIONS')return new Response(null,{status:204,headers:headers(origin)});
 if(!env.DB)return fail('database_unavailable',503);
 const db=env.DB,now=clock();
 if(!['GET','POST','PUT','DELETE'].includes(method))return fail('method',405);
 if(!['GET','DELETE'].includes(method)&&!/^application\/json(?:\s*;|$)/i.test(req.headers.get('Content-Type')||''))return fail('content_type',415);
 try{
  if(path===PREFIX+'/health'&&method==='GET')return json({ok:true,version:1,account:'recovery-key',soloOnly:true});
  if(path===PREFIX+'/register'&&method==='POST'){
   const b=await readJSON(req,2048),displayName=nameValue(b?.displayName);
   if(!exact(b,['displayName'])||!NAME.test(displayName))return fail('invalid_name');
   if(!await quota(db,'register',200,now))return fail('rate_limited',429);
   const id=random(16),key='SEAL3D-'+random(32),kh=await keyHash(key);
   const token='SEAL3D-S-'+random(32),th=await sessionHash(token),expiresAt=now+SESSION_TTL;
   await db.batch([
    db.prepare('INSERT INTO godot_accounts(id,key_hash,display_name,created_at) VALUES(?,?,?,?)').bind(id,kh,displayName,now),
    db.prepare('INSERT INTO godot_sessions(token_hash,account_id,created_at,expires_at) VALUES(?,?,?,?)').bind(th,id,now,expiresAt)
   ]);
   return json({ok:true,account:{id,displayName},key,token,expiresAt},201);
  }
  if(path===PREFIX+'/login'&&method==='POST'){
   const b=await readJSON(req,2048);
   if(!exact(b,['key'])||typeof b.key!=='string'||!KEY.test(b.key.trim()))return fail('invalid_key',401);
   if(!await quota(db,'login',600,now))return fail('rate_limited',429);
   const row=await db.prepare('SELECT id,display_name FROM godot_accounts WHERE key_hash=?').bind(await keyHash(b.key.trim())).first();
   if(!row)return fail('invalid_key',401);
   return json({ok:true,account:{id:row.id,displayName:row.display_name},...await createSession(db,row.id,now)});
  }
  const user=await sessionData(db,req,now);
  if(!user)return fail('sign_in_required',401);
  if(path===PREFIX+'/me'&&method==='GET')return json({ok:true,account:{id:user.id,displayName:user.display_name},expiresAt:user.expires_at,slots:await slots(db,user.id)});
  if(path===PREFIX+'/logout'&&method==='POST'){
   await db.prepare('DELETE FROM godot_sessions WHERE token_hash=? AND account_id=?').bind(user.token_hash,user.id).run();
   return json({ok:true});
  }
  if(path===PREFIX+'/delete-account'&&method==='POST'){
   const b=await readJSON(req,2048);
   if(!exact(b,['key','confirm'])||b.confirm!==true||typeof b.key!=='string'||!KEY.test(b.key.trim()))return fail('confirmation_required',400);
   const check=await db.prepare('SELECT id FROM godot_accounts WHERE id=? AND key_hash=?').bind(user.id,await keyHash(b.key.trim())).first();
   if(!check)return fail('invalid_key',403);
   await db.batch([db.prepare('DELETE FROM godot_slots WHERE account_id=?').bind(user.id),db.prepare('DELETE FROM godot_sessions WHERE account_id=?').bind(user.id),db.prepare('DELETE FROM godot_accounts WHERE id=?').bind(user.id)]);
   return json({ok:true});
  }
  const m=path.match(/^\/api\/godot\/v1\/slots\/([1-4])$/);
  if(m){
   const slot=+m[1];
   if(method==='GET'){
    const row=await db.prepare('SELECT slot,revision,code,hero_name,hero_level,region,updated_at FROM godot_slots WHERE account_id=? AND slot=?').bind(user.id,slot).first();
    return json({ok:true,...slotMeta(row,slot),code:row?.code??null});
   }
   if(method!=='PUT')return fail('method',405);
   const b=await readJSON(req,MAX_CODE+128);
   if(!exact(b,['revision','code'])||!number(b.revision,0,Number.MAX_SAFE_INTEGER-1))return fail('invalid_save');
   const data=await inspectCode(b.code);
   if(!data)return fail('invalid_save');
   const values=[data.code,data.name,data.level,data.region,now];
   let r;
   // Check the still-live session within the mutation itself; a revoked session cannot commit later.
   if(b.revision===0)r=await db.prepare(`INSERT INTO godot_slots(account_id,slot,revision,code,hero_name,hero_level,region,updated_at)
      SELECT ?,?,1,?,?,?,?,? WHERE EXISTS(SELECT 1 FROM godot_sessions WHERE token_hash=? AND account_id=? AND expires_at>?) ON CONFLICT(account_id,slot) DO NOTHING`).bind(user.id,slot,...values,user.token_hash,user.id,now).run();
   else r=await db.prepare(`UPDATE godot_slots SET revision=revision+1,code=?,hero_name=?,hero_level=?,region=?,updated_at=?
      WHERE account_id=? AND slot=? AND revision=? AND EXISTS(SELECT 1 FROM godot_sessions WHERE token_hash=? AND account_id=? AND expires_at>?)`).bind(...values,user.id,slot,b.revision,user.token_hash,user.id,now).run();
   if(!r.meta?.changes)return fail('stale_save',409);
   return json({ok:true,slot,revision:b.revision+1,updatedAt:now,hero:{name:data.name,level:data.level,region:data.region}});
  }
  return fail('not_found',404);
 }catch(e){
  if(e?.message==='too_large')return fail('too_large',413);
  if(e?.message==='invalid_json')return fail('invalid_json',400);
  return fail('server_error',503);
 }
}
