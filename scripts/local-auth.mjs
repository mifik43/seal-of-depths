/** Standalone identity provider. No platform headers are trusted from the network. */
import {randomBytes,createHash,scrypt as scryptCallback,timingSafeEqual} from 'node:crypto';
import {promisify} from 'node:util';
const scrypt=promisify(scryptCallback),ttl=24*60*60*1000;
const digest=s=>createHash('sha256').update(s).digest('hex'),id=()=>randomBytes(24).toString('hex');
const username=s=>typeof s==='string'&&/^[a-zA-Z0-9._-]{3,32}$/.test(s)?s.toLowerCase():null;
const validPassword=s=>typeof s==='string'&&Buffer.byteLength(s,'utf8')>=12&&Buffer.byteLength(s,'utf8')<=128;
const safeName=s=>typeof s==='string'?s.replace(/[\u0000-\u001f\u007f]/g,'').trim().slice(0,40):'';
const dummySalt='8e9c442a1fba9adeb78257c7c97afcc4';
const hash=async(p,s)=>Buffer.from(await scrypt(p,s,32,{N:32768,r:8,p:1,maxmem:64*1024*1024})).toString('hex');
function equal(a,b){return /^[a-f0-9]{64}$/.test(a)&&/^[a-f0-9]{64}$/.test(b)&&timingSafeEqual(Buffer.from(a,'hex'),Buffer.from(b,'hex'))}
export function localAuth(db,{now=()=>Date.now()}={}){
 db.exec(`CREATE TABLE IF NOT EXISTS local_auth_users(id TEXT PRIMARY KEY, username TEXT NOT NULL UNIQUE, name TEXT NOT NULL, salt TEXT NOT NULL, passhash TEXT NOT NULL, created_at INTEGER NOT NULL);
 CREATE TABLE IF NOT EXISTS local_auth_sessions(token_hash TEXT PRIMARY KEY, user_id TEXT NOT NULL REFERENCES local_auth_users(id) ON DELETE CASCADE, expires_at INTEGER NOT NULL);
 CREATE INDEX IF NOT EXISTS local_auth_session_user ON local_auth_sessions(user_id,expires_at);`);
 let pending=0;const rate=new Map();
 function permit(bucket,limit,windowMs){const t=now();if(rate.size>=4096){for(const [k,v] of rate)if(v.until<=t)rate.delete(k);if(rate.size>=4096&&!rate.has(bucket))return false}
  let v=rate.get(bucket);if(!v||v.until<=t){v={n:0,until:t+windowMs};rate.set(bucket,v)}if(v.n>=limit)return false;v.n++;return true}
 const issue=user=>{const token=id()+randomBytes(8).toString('hex'),t=now(),expires=t+ttl;db.exec('BEGIN IMMEDIATE');try{db.prepare('DELETE FROM local_auth_sessions WHERE expires_at<=?').run(t);db.prepare('DELETE FROM local_auth_sessions WHERE user_id=? AND token_hash NOT IN (SELECT token_hash FROM local_auth_sessions WHERE user_id=? ORDER BY expires_at DESC LIMIT 7)').run(user.id,user.id);db.prepare('INSERT INTO local_auth_sessions VALUES(?,?,?)').run(digest(token),user.id,expires);db.exec('COMMIT')}catch(e){db.exec('ROLLBACK');throw e}return {token,user:{id:user.id,name:user.name},expires}}
 async function withHash(fn){if(pending>=4)return {error:'busy'};pending++;try{return await fn()}finally{pending--}}
 async function register(login,password,display,peer='local'){
  const name=username(login),label=safeName(display)||name;if(!name||!validPassword(password))return {error:'invalid_fields'};
  if(!permit('register:'+digest(peer),6,600000)||!permit('register-global',30,600000))return {error:'rate_limit'};
  return withHash(async()=>{const salt=randomBytes(16).toString('hex'),passhash=await hash(password,salt),user={id:'local-'+id(),name:label};
    try{db.prepare('INSERT INTO local_auth_users VALUES(?,?,?,?,?,?)').run(user.id,name,label,salt,passhash,now())}catch(e){if(String(e.message).includes('UNIQUE'))return {error:'invalid_fields'};throw e}return issue(user)})
 }
 async function login(login,password,peer='local'){
  const name=username(login);if(!name||!validPassword(password))return {error:'invalid_login'};
  if(!permit('login:'+digest(peer),24,60000)||!permit('login-user:'+digest(name),6,300000)||!permit('login-global',120,60000))return {error:'rate_limit'};
  return withHash(async()=>{const user=db.prepare('SELECT * FROM local_auth_users WHERE username=?').get(name);const calculated=await hash(password,user?.salt||dummySalt);if(!equal(calculated,user?.passhash||'0'.repeat(64))||!user)return {error:'invalid_login'};
   // Do not issue a session if a concurrent password change happened.
   const fresh=db.prepare('SELECT passhash FROM local_auth_users WHERE id=?').get(user.id);if(fresh?.passhash!==user.passhash)return {error:'invalid_login'};return issue(user)})
 }
 function session(token){if(typeof token!=='string'||!/^[a-f0-9]{64}$/.test(token))return null;const res=db.prepare('SELECT u.id,u.name FROM local_auth_sessions s JOIN local_auth_users u ON u.id=s.user_id WHERE s.token_hash=? AND s.expires_at>?').get(digest(token),now());return res?{id:res.id,name:res.name}:null}
 function logout(token){if(typeof token==='string'&&/^[a-f0-9]{64}$/.test(token))db.prepare('DELETE FROM local_auth_sessions WHERE token_hash=?').run(digest(token))}
 async function changePassword(token,oldPassword,newPassword,peer='local'){
  const u=session(token);if(!u||!validPassword(oldPassword)||!validPassword(newPassword)||oldPassword===newPassword)return {error:'invalid_fields'};
  if(!permit('change:'+digest(u.id),5,300000)||!permit('change-peer:'+digest(peer),20,60000))return {error:'rate_limit'};
  return withHash(async()=>{const user=db.prepare('SELECT * FROM local_auth_users WHERE id=?').get(u.id);if(!user||!equal(await hash(oldPassword,user.salt),user.passhash))return {error:'invalid_login'};const salt=randomBytes(16).toString('hex'),passhash=await hash(newPassword,salt);
   db.exec('BEGIN IMMEDIATE');try{const r=db.prepare('UPDATE local_auth_users SET salt=?,passhash=? WHERE id=? AND passhash=?').run(salt,passhash,u.id,user.passhash);if(!r.changes){db.exec('ROLLBACK');return {error:'invalid_login'}}db.prepare('DELETE FROM local_auth_sessions WHERE user_id=?').run(u.id);db.exec('COMMIT')}catch(e){db.exec('ROLLBACK');throw e}return issue(u)})
 }
 return {register,login,session,logout,changePassword};
}
