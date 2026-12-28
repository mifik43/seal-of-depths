import test from 'node:test';
import assert from 'node:assert/strict';
import {createHash} from 'node:crypto';
import {godotAPI,GODOT_ORIGIN} from '../worker/godot-account.mjs';
import {makeDB} from './d1-adapter.mjs';
const PREFIX='https://seal-of-depths-rpg.maroonstoat4096.chatgpt.site/api/godot/v1';
const code=(name='Тестер',extra={})=>{
 const d={version:7,hero_name:name,level:3,race:'human',class:'warrior',region:'highlands',inventory:{potion:2},training:{atk:1},enemy_hp:{},hp:40,mp:10,...extra};
 const raw=Buffer.from(JSON.stringify(d));
 return 'SEAL-GODOT-1:'+raw.toString('base64')+':'+createHash('sha256').update(raw).digest('hex');
};
async function call(db,path,method='GET',data,token,origin=GODOT_ORIGIN,now=1700000000000){
 const h={};if(origin!==null)h.Origin=origin;if(token)h['X-Seal-Session']=token;if(data!==undefined)h['Content-Type']='application/json';
 const r=await godotAPI(new Request(PREFIX+path,{method,headers:h,...(data!==undefined?{body:JSON.stringify(data)}:{})}),{DB:db},()=>now);
 return {status:r.status,headers:r.headers,...r.status===204?{}:await r.json()};
}
const register=(db,name='Тестер')=>call(db,'/register','POST',{displayName:name});
test('register returns unique recovery key, stores hashes only, independent users',async()=>{
 const db=makeDB(),a=await register(db),b=await register(db);
 assert.equal(a.status,201);assert.notEqual(a.key,b.key);assert.notEqual(a.account.id,b.account.id);
 assert.match(a.key,/^SEAL3D-[a-f0-9]{64}$/);assert.match(a.token,/^SEAL3D-S-[a-f0-9]{64}$/);
 assert.equal(db.raw.prepare('SELECT key_hash FROM godot_accounts WHERE id=?').get(a.account.id).key_hash.length,64);
 assert.equal(db.raw.prepare('SELECT token_hash FROM godot_sessions LIMIT 1').get().token_hash.length,64);
 assert(!JSON.stringify(db.raw.prepare('SELECT * FROM godot_accounts').all()).includes(a.key));
 assert(!JSON.stringify(db.raw.prepare('SELECT * FROM godot_sessions').all()).includes(a.token));
 assert.equal((await call(db,'/me','GET',undefined,a.token)).slots.length,4);
 assert.equal((await call(db,'/me')).status,401);
});
test('login by key across devices and logout only current device',async()=>{
 const db=makeDB(),a=await register(db),b=await call(db,'/login','POST',{key:a.key},undefined,null);
 assert.equal(b.status,200);assert.equal(b.account.id,a.account.id);assert.notEqual(b.token,a.token);assert.equal(b.key,undefined);
 assert.equal((await call(db,'/logout','POST',{},a.token)).status,200);
 assert.equal((await call(db,'/me','GET',undefined,a.token)).status,401);
 assert.equal((await call(db,'/me','GET',undefined,b.token)).status,200);
 assert.equal((await call(db,'/login','POST',{key:'SEAL3D-'+'a'.repeat(64)})).status,401);
 assert.equal((await call(db,'/me','GET',undefined,b.token,GODOT_ORIGIN,1700000000000+8*86400000)).status,401);
});
test('CORS exact origin; native no-origin; no credentials; preflight',async()=>{
 const db=makeDB(),p=await call(db,'/me','OPTIONS');
 assert.equal(p.status,204);assert.equal(p.headers.get('Access-Control-Allow-Origin'),GODOT_ORIGIN);assert.equal(p.headers.get('Access-Control-Allow-Credentials'),null);
 const bad=await call(db,'/register','POST',{displayName:'bad'},undefined,'https://evil.example');
 assert.equal(bad.status,403);assert.equal(bad.headers.get('Access-Control-Allow-Origin'),null);
 assert.equal((await call(db,'/register','POST',{displayName:'native'},undefined,null)).status,201);
});
test('solo slot CAS, account isolation and separate old tables',async()=>{
 const db=makeDB(),a=await register(db,'A'),b=await register(db,'B'),c=code();
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:c},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','GET',undefined,b.token)).code,null);
 assert.equal((await call(db,'/slots/2','GET',undefined,a.token)).code,c);
 assert.equal((await call(db,'/slots/2','PUT',{revision:1,code:c},b.token)).status,409);
 const rs=await Promise.all([call(db,'/slots/2','PUT',{revision:1,code:code('Один')},a.token),call(db,'/slots/2','PUT',{revision:1,code:code('Два')},a.token)]);
 assert.deepEqual(rs.map(x=>x.status).sort(),[200,409]);
 assert.equal(db.raw.prepare('SELECT COUNT(*) AS n FROM solo_saves').get().n,0);
 assert.equal(db.raw.prepare('SELECT COUNT(*) AS n FROM premium_wallets').get().n,0);
 assert.equal((await call(db,'/slots/5','GET',undefined,a.token)).status,404);
});
test('invalid/corrupt/oversized save; metadata from payload, not arbitrary supplied identity',async()=>{
 const db=makeDB(),a=await register(db);
 for(const val of ['abc',code().slice(0,-1)+'!',code('bad',{level:100}),code('x',{version:999}),code('x',{region:'evil'}),'a'.repeat(350001)]){
  const r=await call(db,'/slots/1','PUT',{revision:0,code:val},a.token);assert([400,413].includes(r.status));
 }
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code(),accountId:'other'},a.token)).status,400);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).revision,0);
});
test('delete requires same account recovery key, all sessions and backups revoked',async()=>{
 const db=makeDB(),a=await register(db),b=await register(db);
 await call(db,'/slots/1','PUT',{revision:0,code:code()},a.token);
 assert.equal((await call(db,'/delete-account','POST',{key:b.key,confirm:true},a.token)).status,403);
 assert.equal((await call(db,'/delete-account','POST',{key:a.key,confirm:false},a.token)).status,400);
 assert.equal((await call(db,'/delete-account','POST',{key:a.key,confirm:true},a.token)).status,200);
 assert.equal((await call(db,'/login','POST',{key:a.key})).status,401);
 assert.equal((await call(db,'/me','GET',undefined,a.token)).status,401);
 assert.equal(db.raw.prepare('SELECT COUNT(*) AS n FROM godot_slots').get().n,0);
 assert.equal((await call(db,'/me','GET',undefined,b.token)).status,200);
});
test('atomic registration cap and bounded sessions',async()=>{
 const db=makeDB(),a=await register(db);for(let i=0;i<10;i++)assert.equal((await call(db,'/login','POST',{key:a.key},undefined,null,1700000000000+i+1)).status,200);
 assert.equal(db.raw.prepare('SELECT COUNT(*) AS n FROM godot_sessions WHERE account_id=?').get(a.account.id).n,8);
 db.raw.prepare('UPDATE godot_rate SET hits=200 WHERE scope=?').run('register');
 assert.equal((await register(db)).status,429);
});

test('current v8 resource saves accepted, older v7 still valid',async()=>{const db=makeDB(),a=await register(db);assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code('Тестер',{version:8,resource_ready:{herbs:600}})},a.token)).status,200);assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code()},a.token)).status,200);});
test('v9 living world save and older v8 are accepted without overwriting other slots',async()=>{
 const db=makeDB(),a=await register(db);
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code('Тестер',{version:9,npc_sim:{schema:1,turn:5}})},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:8})},a.token)).status,200);
});
test('v10 professions and accessory save accepted while prior v9 remains readable',async()=>{
 const db=makeDB(),a=await register(db);
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code('Тестер',{version:10,accessory:'copper_band',crafting:{schema:1}})},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:9})},a.token)).status,200);
});

test('v11 companion roster saves accepted; prior v10 and future invalid version',async()=>{
 const db=makeDB(),a=await register(db);
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code('Тестер',{version:11,ally_roster:{schema:1}})},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:10})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21})},a.token)).status,200);
});

test('v12 guild quests accepted while v11 remains readable',async()=>{
 const db=makeDB(),a=await register(db);
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code('Тестер',{version:12,guilds:{}})},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:11})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21})},a.token)).status,200);
});
test('v12 cloud slots recognize new Moonwood and Obsidian regions',async()=>{
 const db=makeDB(),a=await register(db);
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:code('Тестер',{version:12,region:'moonwood'})},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:12,region:'obsidian'})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:12,region:'unknown'})},a.token)).status,200);
});

test('v13 waystone save roundtrips exactly while v12 remains readable and v16 rejected',async()=>{
 const db=makeDB(),a=await register(db);
 const v13=code('Путник',{version:13,region:'moonwood',class:'ranger',waystones:{harbour:true,moonwood:true},crafting:{schema:2}});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:v13},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,v13);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:12})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21})},a.token)).status,200);
});

test('v14 school and weapon enchantments roundtrip byte-for-byte; future version rejected',async()=>{
 const db=makeDB(),a=await register(db);
 const v14=code('Путник',{version:14,region:'moonwood',class:'ranger',waystones:{harbour:true},magic_studies:{fire:true},weapon_enchant:{weapon:'shortbow',school:'fire'}});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:v14},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,v14);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:13})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21})},a.token)).status,200);
});

test('v15 travel stories roundtrip byte-for-byte; v14 retained and v20 rejected',async()=>{
 const db=makeDB(),a=await register(db);
 const v15=code('Путник',{version:15,region:'wilds',class:'ranger',travel_stories:{broken_caravan:{choice:'repair',roll:0,bonus:0,success:true}},magic_studies:{ember:true},weapon_enchant:{weapon:'shortbow',school:'ember'}});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:v15},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,v15);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:14})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21})},a.token)).status,200);
});

test('v16 realm save backs up byte-for-byte, legacy cannot claim new realm',async()=>{
 const db=makeDB(),a=await register(db);
 const progress={skyrealm:{stage:2,hunt:1,kills:2,boss:false,sites:{sky_observatory:true}},undersea:{stage:0,hunt:0,kills:0,boss:false,sites:{}}};
 const sky=code('Путник',{version:16,region:'skyrealm',accessory:'sky_wings',inventory:{sky_wings:1},realm_progress:progress});
 const sea=code('Путник',{version:16,region:'undersea',accessory:'breath_pearl',inventory:{breath_pearl:1},realm_progress:progress});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:sky},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,sky);
 assert.equal((await call(db,'/slots/2','PUT',{revision:0,code:sea},a.token)).status,200);
 assert.equal((await call(db,'/slots/2','GET',undefined,a.token)).code,sea);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:15,region:'skyrealm'})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21,region:'undersea'})},a.token)).status,200);
});

test('v17 faction and underworld saves roundtrip; earlier versions cannot claim underworld',async()=>{
 const db=makeDB(),a=await register(db);
 const v17=code('Путник',{version:17,region:'underworld',kingdom_id:'underworld',kingdom_order:{kills:0,claimed:false},attribute_training:{strength:0,dexterity:0,intelligence:0,perception:0},inventory:{cinder_seal:1},accessory:'cinder_seal'});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:v17},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,v17);
 assert.notEqual((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:16,region:'underworld'})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21,region:'underworld'})},a.token)).status,200);
});

test('v18 adventure journal backed up and restored byte-for-byte',async()=>{
 const db=makeDB(),a=await register(db);
 const v18=code('Путник',{version:18,region:'underworld',kingdom_id:'underworld',adventures:{version:1,cycle:1,active:{},claimed:[],totals:{combat:0,gather:0,craft:0,explore:0,support:0,variety:0},history:[]}});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:v18},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,v18);
 assert.notEqual((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:21})},a.token)).status,200);
});

test('v19 raid regions and state backed up byte-for-byte, legacy cannot enter',async()=>{
 const db=makeDB(),a=await register(db);
 const temple=code('Путник',{version:19,region:'seal_temple',temple_record:{version:1,progress:2,mistakes:1,guard:true,boss:false,claimed:false}});
 const fort=code('Путник',{version:19,region:'legion_fort',legion_run:{schema:1,wave:2,phase:'active',defeated:{},platforms:{shield:true},ward:2,boss_turn:0,pending:{},reward:''}});
 for(const [slot,save] of [[1,temple],[2,fort]]){
   assert.equal((await call(db,'/slots/'+slot,'PUT',{revision:0,code:save},a.token)).status,200);
   assert.equal((await call(db,'/slots/'+slot,'GET',undefined,a.token)).code,save);
 }
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:18,region:'legion_fort'})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/4','PUT',{revision:0,code:code('Тестер',{version:21,region:'seal_temple'})},a.token)).status,200);
});


test('v20 indoor saves are restored byte-for-byte; older and future formats are rejected',async()=>{
 const db=makeDB(),a=await register(db);
 const inn=code('Путник',{version:20,region:'interior',interior_origin:'frontier',interior_kind:'inn'});
 assert.equal((await call(db,'/slots/1','PUT',{revision:0,code:inn},a.token)).status,200);
 assert.equal((await call(db,'/slots/1','GET',undefined,a.token)).code,inn);
 assert.notEqual((await call(db,'/slots/2','PUT',{revision:0,code:code('Тестер',{version:19,region:'interior'})},a.token)).status,200);
 assert.notEqual((await call(db,'/slots/3','PUT',{revision:0,code:code('Тестер',{version:21,region:'interior'})},a.token)).status,200);
});
