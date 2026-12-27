import {decodeSave} from '../web/engine.mjs';

// Prices in crystals only, not a quotation or actual payment offer. No purchase routes enabled.
export const CATALOG = Object.freeze([
 Object.freeze({sku:'crystals_100',kind:'currency',name:'100 кристаллов',crystals:100}),
 Object.freeze({sku:'crystals_300',kind:'currency',name:'300 кристаллов',crystals:300}),
 Object.freeze({sku:'portrait_amber',kind:'cosmetic',name:'Янтарный портрет',cost:100}),
 Object.freeze({sku:'portrait_moon',kind:'cosmetic',name:'Лунный портрет',cost:150}),
 Object.freeze({sku:'skin_iron_warden',kind:'cosmetic',name:'Редкий облик доспеха «Страж Перевала»',cost:200}),
 Object.freeze({sku:'skin_moonmantle',kind:'cosmetic',name:'Редкий облик плаща «Серебряная ночь»',cost:250})
]);
const properties=(v,keys)=>v&&typeof v==='object'&&!Array.isArray(v)&&Object.keys(v).length===keys.length&&keys.every(k=>Object.hasOwn(v,k));
const rev=n=>Number.isSafeInteger(n)&&n>=0&&n<Number.MAX_SAFE_INTEGER;
const saveQ=slot=>slot===1?'solo_saves':'account_saves';
const filter=slot=>slot===1?'user_id=?':'user_id=? AND slot=?';
const args=(id,slot)=>slot===1?[id]:[id,slot];
function saveMeta(row,slot){
 if(!row)return {slot,revision:0,hero:null};
 const s=decodeSave(row.state_json);
 return {slot,revision:row.revision,updatedAt:row.updated_at,hero:s?{name:s.name,level:s.level,depth:s.depth,race:s.race,classId:s.classId}:null,...(!s?{unreadable:true}:{})};
}
async function getSlot(db,id,slot){return db.prepare('SELECT revision,state_json,updated_at FROM '+saveQ(slot)+' WHERE '+filter(slot)).bind(...args(id,slot)).first()}
async function getProfile(db,user){
 const p=await db.prepare('SELECT revision,display_name,compact,show_history,updated_at FROM account_profiles WHERE user_id=?').bind(user.id).first();
 return {revision:p?.revision||0,displayName:p?.display_name||user.name.replace(/[\p{Cc}\p{Cf}\p{Cs}]/gu,'').trim().slice(0,40)||'Путник',settings:{compact:!!p?.compact,showHistory:p?!!p.show_history:true},...(p?{updatedAt:p.updated_at}:{})};
}
async function getWallet(db,id){
 // Read one SQLite snapshot for the balance and bounded public history.
 const rows=await db.prepare(`SELECT w.balance,w.revision,
  (SELECT json_group_array(json_object('kind',kind,'sku',sku,'delta',delta,'createdAt',created_at,'revision',expected_revision+1)) FROM
   (SELECT kind,sku,delta,created_at,expected_revision FROM premium_ledger WHERE user_id=w.user_id ORDER BY expected_revision DESC LIMIT 20)) AS ledger,
  (SELECT json_group_array(sku) FROM premium_entitlements WHERE user_id=w.user_id) AS items
  FROM premium_wallets w WHERE w.user_id=?`).bind(id).first();
 return {balance:rows?.balance||0,revision:rows?.revision||0,transactions:rows?JSON.parse(rows.ledger):[],items:rows?JSON.parse(rows.items):[],enabled:false};
}
export async function accountService({path,method,db,user,req,body,json,fail}){
 if(!path.startsWith('/api/account'))return null;
 if(path==='/api/account'&&method==='GET'){
  const [profile,old,extra]=await Promise.all([getProfile(db,user),getSlot(db,user.id,1),db.prepare('SELECT slot,revision,state_json,updated_at FROM account_saves WHERE user_id=?').bind(user.id).all()]);
  const slots=[saveMeta(old,1),...Array.from({length:3},(_,i)=>saveMeta(extra.results.find(r=>r.slot===i+2),i+2))];
  const history=slots.filter(s=>s.revision).map(s=>({kind:'save',slot:s.slot,at:s.updatedAt,revision:s.revision}));
  if(profile.revision)history.push({kind:'profile',at:profile.updatedAt,revision:profile.revision});
  // Account history is intentionally a bounded summary, never activity/identity/IP tracking.
  return json({ok:true,profile,slots,history:history.sort((a,b)=>b.at-a.at)});
 }
 if(path==='/api/account/profile'&&method==='PUT'){
  const b=await body(req,4096);
  if(!properties(b,['revision','displayName','settings'])||!rev(b.revision)||typeof b.displayName!=='string'||!properties(b.settings,['compact','showHistory'])||typeof b.settings.compact!=='boolean'||typeof b.settings.showHistory!=='boolean')return fail('invalid_profile');
  const name=b.displayName.normalize('NFC').trim();
  if(name.length<1||name.length>40||/[\p{Cc}\p{Cf}\p{Cs}]/u.test(name))return fail('invalid_profile');
  const values=[name,Number(b.settings.compact),Number(b.settings.showHistory),Date.now()];
  const result=b.revision===0?await db.prepare('INSERT INTO account_profiles(user_id,revision,display_name,compact,show_history,updated_at) VALUES(?,1,?,?,?,?) ON CONFLICT(user_id) DO NOTHING').bind(user.id,...values).run():
    await db.prepare('UPDATE account_profiles SET revision=revision+1,display_name=?,compact=?,show_history=?,updated_at=? WHERE user_id=? AND revision=?').bind(...values,user.id,b.revision).run();
  if(!result.meta?.changes)return fail('stale_profile',409);
  return json({ok:true,profile:await getProfile(db,user)});
 }
 let m=path.match(/^\/api\/account\/slots\/([1-4])$/);
 if(m){
  const slot=+m[1];
  if(method==='GET'){let row=await getSlot(db,user.id,slot);if(!row)return json({ok:true,slot,save:null,revision:0});let s=decodeSave(row.state_json);if(!s)return fail('save_unreadable',409);return json({ok:true,slot,save:s,revision:row.revision,updatedAt:row.updated_at})}
  if(method!=='PUT')return fail('method',405);
  const b=await body(req,220000);
  if(!properties(b,['revision','save'])||!rev(b.revision)||!b.save||typeof b.save!=='object')return fail('invalid_save');
  let s=decodeSave(JSON.stringify(b.save));if(!s)return fail('invalid_save');const val=JSON.stringify(s);if(val.length>200000)return fail('invalid_save');
  const now=Date.now();
  let r;
  if(b.revision===0)r=slot===1?await db.prepare('INSERT INTO solo_saves(user_id,revision,state_json,updated_at) VALUES(?,1,?,?) ON CONFLICT(user_id) DO NOTHING').bind(user.id,val,now).run():
   await db.prepare('INSERT INTO account_saves(user_id,slot,revision,state_json,updated_at) VALUES(?,?,1,?,?) ON CONFLICT(user_id,slot) DO NOTHING').bind(user.id,slot,val,now).run();
  else r=await db.prepare('UPDATE '+saveQ(slot)+' SET revision=revision+1,state_json=?,updated_at=? WHERE '+filter(slot)+' AND revision=?').bind(val,now,...args(user.id,slot),b.revision).run();
  if(!r.meta?.changes)return fail('stale_save',409);
  return json({ok:true,slot,revision:b.revision+1,updatedAt:now,hero:{name:s.name,level:s.level,depth:s.depth,race:s.race,classId:s.classId}});
 }
 if(path==='/api/account/shop'&&method==='GET')return json({ok:true,enabled:false,catalog:CATALOG,note:'Платежи не подключены. Каталог предварительный. Покупки и выдача отключены.'});
 if(path==='/api/account/wallet'&&method==='GET')return json({ok:true,wallet:await getWallet(db,user.id)});
 if(path==='/api/account/shop/checkout'||path==='/api/account/shop/redeem')return fail('payments_disabled',503);
 return fail('not_found',404);
}
