import test from 'node:test';
import assert from 'node:assert/strict';
import {api} from '../worker/api.mjs';
import {recordTrustedLedgerEvent} from '../worker/premium-ledger.mjs';
import {makeDB} from './d1-adapter.mjs';
import {createHero} from '../web/engine.mjs';
const origin='https://seal-of-depths-rpg.maroonstoat4096.chatgpt.site';
async function call(db,path,{user='synthetic-a',method='GET',data,source=origin}={}){
 let h=user?{'oai-authenticated-user-id':user}:{};
 if(data!==undefined)Object.assign(h,{'Content-Type':'application/json','Origin':source,'Sec-Fetch-Site':'same-origin'});
 const r=await api(new Request(origin+path,{method,headers:h,...(data!==undefined?{body:JSON.stringify(data)}:{})}),{DB:db});
 return {status:r.status,...await r.json()};
}
const hero=name=>createHero({name,race:'human',classId:'warrior',talent:'fury',seed:42});
const put=(db,path,data,extra={})=>call(db,path,{method:'PUT',data,...extra});
const slot=n=>'/api/account/slots/'+n;
test('legacy save is exactly slot one, other slots private and independent',async()=>{
 const db=makeDB(),a=hero('Старый герой'),b=hero('Второй герой');
 assert.equal((await put(db,'/api/save',{revision:0,save:a})).status,200);
 assert.equal((await call(db,slot(1))).save.name,a.name);
 assert.equal((await put(db,slot(2),{revision:0,save:b})).status,200);
 assert.equal((await call(db,'/api/save')).save.name,a.name);
 const all=await call(db,'/api/account');assert.deepEqual(all.slots.map(s=>s.revision),[1,1,0,0]);assert.equal(all.history.length,2);
 assert.equal((await call(db,slot(2),{user:'synthetic-b'})).save,null);
 assert.equal((await put(db,slot(2),{revision:1,save:a},{user:'synthetic-b'})).status,409);
 assert.equal((await call(db,'/api/account',{user:'synthetic-b'})).slots.every(s=>s.revision===0),true);
 assert.equal((await put(db,slot(1),{revision:1,save:b})).status,200);
 assert.equal((await call(db,'/api/save')).save.name,b.name);
 assert.equal((await put(db,'/api/save',{revision:1,save:a})).status,409);
 assert.equal((await call(db,slot(5))).status,404);
 assert.equal((await put(db,slot(3),{revision:0,save:a,userId:'synthetic-b'})).status,400);
});
test('CAS uses same legacy revision and simultaneous writes have exactly one winner',async()=>{
 const db=makeDB(),a=hero('А'),b=hero('Б');
 await put(db,slot(3),{revision:0,save:a});
 let r=await Promise.all([put(db,slot(3),{revision:1,save:a}),put(db,slot(3),{revision:1,save:b})]);assert.deepEqual(r.map(x=>x.status).sort(),[200,409]);
 await put(db,'/api/save',{revision:0,save:a});r=await Promise.all([put(db,slot(1),{revision:1,save:b}),put(db,'/api/save',{revision:1,save:a})]);assert.deepEqual(r.map(x=>x.status).sort(),[200,409]);
});
test('profile validation, private settings and CAS; no raw identity in projection',async()=>{
 const db=makeDB(),body={revision:0,displayName:'Капитан',settings:{compact:true,showHistory:false}};
 assert.equal((await call(db,'/api/account',{user:null})).status,401);
 assert.equal((await put(db,'/api/account/profile',body,{source:'https://example.com'})).status,403);
 assert.equal((await put(db,'/api/account/profile',{...body,displayName:'x\u202e'})).status,400);
 assert.equal((await put(db,'/api/account/profile',{...body,settings:{...body.settings,email:'x'}})).status,400);
 assert.equal((await put(db,'/api/account/profile',body)).status,200);
 assert.equal((await put(db,'/api/account/profile',body)).status,409);
 let a=await call(db,'/api/account'),b=await call(db,'/api/account',{user:'synthetic-b'});
 assert.equal(a.profile.displayName,'Капитан');assert.equal(a.profile.settings.compact,true);assert.equal(a.history[0].kind,'profile');assert.equal(b.profile.revision,0);assert.ok(!JSON.stringify(a).includes('synthetic-a'));
});
test('catalog disabled, wallet private, no checkout nor client-supplied credit / items',async()=>{
 const db=makeDB(),cat=await call(db,'/api/account/shop');assert.equal(cat.enabled,false);assert.equal(cat.catalog.length,6);
 for(const path of ['/api/account/shop/checkout','/api/account/shop/redeem'])assert.equal((await call(db,path,{method:'POST',data:{sku:'crystals_100',balance:100,verified:true}})).status,503);
 assert.equal((await put(db,'/api/account/wallet',{balance:100})).status,404);
 assert.equal((await call(db,'/api/account/wallet')).wallet.balance,0);
 assert.equal(db.raw.prepare('SELECT count(*) n FROM premium_wallets').get().n,0);
 let s=hero('Локальный редактор');s.gold=999999;s.premiumBalance=100000;s.premiumItems=['portrait_amber'];await put(db,slot(4),{revision:0,save:s});
 assert.equal((await call(db,'/api/account/wallet')).wallet.balance,0);assert.deepEqual((await call(db,'/api/account/wallet')).wallet.items,[]);
});
const event=(id,rev,kind,sku,receiptKey)=>({operationId:id.repeat(32),expectedRevision:rev,kind,sku,receiptKey});
test('offline synthetic internal ledger: exact rollback, idempotency, globally unique receipt, CAS and entitlement',async()=>{
 const db=makeDB(),id='synthetic-a',credit=event('a',0,'verified_credit','crystals_100','1'.repeat(64));
 assert.equal((await recordTrustedLedgerEvent(db,id,credit)).replayed,false);
 assert.equal((await recordTrustedLedgerEvent(db,id,credit)).replayed,true);
 await assert.rejects(recordTrustedLedgerEvent(db,id,{...credit,sku:'crystals_300'}),{code:'operation_conflict'});
 await assert.rejects(recordTrustedLedgerEvent(db,'synthetic-b',credit),{code:'ledger_conflict'}); // Same receipt, different account; wallet insert rolled back.
 assert.equal(db.raw.prepare('SELECT count(*) n FROM premium_wallets').get().n,1);
 await assert.rejects(recordTrustedLedgerEvent(db,id,event('b',1,'redeem','portrait_moon',null)),{code:'ledger_conflict'}); // insufficient
 await assert.rejects(recordTrustedLedgerEvent(db,id,event('b',0,'redeem','portrait_amber',null)),{code:'ledger_conflict'}); // stale
 let a=await recordTrustedLedgerEvent(db,id,event('b',1,'redeem','portrait_amber',null));assert.equal(a.revision,2);
 let [first,second]=await Promise.all([recordTrustedLedgerEvent(db,id,event('c',2,'verified_credit','crystals_300','2'.repeat(64))),recordTrustedLedgerEvent(db,id,event('d',2,'verified_credit','crystals_100','3'.repeat(64)))].map(p=>p.catch(e=>e.code)));
 assert.equal([first,second].filter(x=>x==='ledger_conflict').length,1);
 let w=(await call(db,'/api/account/wallet')).wallet;assert.ok([100,300].includes(w.balance));assert.equal(w.transactions.length,3);assert.deepEqual(w.items,['portrait_amber']);
 assert.equal(w.revision,3);assert.ok(!JSON.stringify(w).includes('synthetic-a'));assert.ok(!JSON.stringify(w).includes('1'.repeat(64)));
 await assert.rejects(recordTrustedLedgerEvent(db,id,event('e',3,'redeem','portrait_amber',null)),{code:'ledger_conflict'});
 assert.equal((await call(db,'/api/account/wallet',{user:'synthetic-b'})).wallet.balance,0);
 assert.throws(()=>db.raw.exec("UPDATE premium_ledger SET delta=1"),/immutable_ledger/);
 await assert.rejects(recordTrustedLedgerEvent(db,id,{...credit,amount:9000}),{code:'invalid_ledger_event'});
});
test('upgrade migration does not copy, replace or reset preexisting legacy cloud data',async()=>{
 const {DatabaseSync}=await import('node:sqlite'),{readFileSync}=await import('node:fs');
 const raw=new DatabaseSync(':memory:'),old=readFileSync(new URL('../drizzle/0000_accounts_rooms.sql',import.meta.url),'utf8'),upgrade=readFileSync(new URL('../drizzle/0001_account.sql',import.meta.url),'utf8');
 raw.exec('PRAGMA foreign_keys=ON');raw.exec(old);
 const json=JSON.stringify(hero('Архив до миграции'));
 raw.prepare('INSERT INTO solo_saves(user_id,revision,state_json,updated_at) VALUES(?,?,?,?)').run('synthetic-a',17,json,1234567);
 const before=raw.prepare('SELECT * FROM solo_saves').get();
 raw.exec(upgrade);raw.exec(upgrade);
 assert.deepEqual(raw.prepare('SELECT * FROM solo_saves').get(),before);
 assert.equal(raw.prepare('SELECT count(*) n FROM account_saves').get().n,0);
 assert.equal(raw.prepare('SELECT count(*) n FROM premium_wallets').get().n,0);
 raw.close();
});
test('new rare cosmetic outfit entitlement is server-side and charged exactly once',async()=>{
 const db=makeDB(),account='cosmetic-fixture',hex=n=>String(n).repeat(64),operation=(id,rev,kind,sku,receiptKey)=>({operationId:hex(id),expectedRevision:rev,kind,sku,receiptKey});
 await recordTrustedLedgerEvent(db,account,operation(1,0,'verified_credit','crystals_300',hex(9)));
 const e=operation(2,1,'redeem','skin_iron_warden',null);await recordTrustedLedgerEvent(db,account,e);await recordTrustedLedgerEvent(db,account,e);
 const wallet=await call(db,'/api/account/wallet',{user:account});assert.equal(wallet.wallet.balance,100);assert.deepEqual(wallet.wallet.items,['skin_iron_warden']);assert.equal(wallet.wallet.transactions.length,2);
});
