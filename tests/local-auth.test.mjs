import test from 'node:test';import assert from 'node:assert/strict';import {DatabaseSync} from 'node:sqlite';import {localAuth} from '../scripts/local-auth.mjs';import {createGateway} from '../scripts/gateway.mjs';import {openSQLite} from '../scripts/sqlite-store.mjs';import {mkdtempSync,rmSync} from 'node:fs';import {tmpdir} from 'node:os';import {join} from 'node:path';
const PASS='synthetic only password 4321',NEW='new synthetic password 1234',origin='https://game.example';
test('standalone account creation, secure hash, distinct identities, expiry, logout and rotation',async()=>{
 const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');let now=100;const auth=localAuth(db,{now:()=>now});
 let a=await auth.register('alpha',PASS,'Альфа','peer-a'),b=await auth.register('beta',PASS,'Бета','peer-b');
 assert.ok(a.token&&b.token);assert.notEqual(a.user.id,b.user.id);assert.notEqual(a.token,b.token);
 const rows=db.prepare('SELECT * FROM local_auth_users').all();assert.equal(rows.length,2);assert.notEqual(rows[0].passhash,rows[1].passhash);assert.ok(!JSON.stringify(rows).includes(PASS));
 const sessions=db.prepare('SELECT token_hash FROM local_auth_sessions').all();assert.ok(!JSON.stringify(sessions).includes(a.token));
 assert.equal((await auth.login('alpha','incorrect password 000','peer-a')).error,'invalid_login');
 let a2=await auth.login('ALPHA',PASS,'peer-a');assert.ok(a2.token);let changed=await auth.changePassword(a.token,PASS,NEW,'peer-a');assert.ok(changed.token);assert.equal(auth.session(a.token),null);assert.equal(auth.session(a2.token),null);assert.equal(auth.session(changed.token).id,a.user.id);assert.equal(auth.session(b.token).id,b.user.id);
 auth.logout(changed.token);assert.equal(auth.session(changed.token),null);now=b.expires+1;assert.equal(auth.session(b.token),null);db.close();
});
test('gateway strips forged identity, authenticates only valid cookie, rejects cross-origin writes, no GET logout',async()=>{
 const db=new DatabaseSync(':memory:');db.exec('PRAGMA foreign_keys=ON');const auth=localAuth(db);const seen=[];const worker={fetch(req){const user=req.headers.get('oai-authenticated-user-id');seen.push(user);return new Response(JSON.stringify({user}),{headers:{'Content-Type':'application/json','Cache-Control':'public,max-age=500'}})}};
 const gateway=createGateway({worker,db,auth,origin});const u=await auth.register('alpha',PASS,'Альфа');
 const req=(path,init={})=>new Request(origin+path,init);const bad=await gateway(req('/api/me',{headers:{'oai-authenticated-user-id':'forged'}}));assert.equal((await bad.json()).user,null);assert.equal(bad.headers.get('Cache-Control'),'private, no-store');
 const cookie='__Host-seal_session='+u.token;const good=await gateway(req('/api/me',{headers:{Cookie:cookie,'oai-authenticated-user-id':'forged'}}));assert.equal((await good.json()).user,u.user.id);assert.equal(seen.at(-1),u.user.id);assert.equal(good.headers.get('Strict-Transport-Security'),'max-age=31536000');
 let denied=await gateway(req('/api/save',{method:'PUT',headers:{Cookie:cookie,Origin:'https://evil.example','Content-Type':'application/json'},body:'{}'}));assert.equal(denied.status,403);
 assert.equal((await gateway(req('/signout-with-chatgpt'))).headers.get('Location'),'/account/logout');assert.ok(auth.session(u.token));
 assert.equal((await gateway(req('/account/logout',{headers:{Cookie:cookie}}))).status,200);assert.ok(auth.session(u.token));const logged=await gateway(req('/account/logout',{method:'POST',headers:{Cookie:cookie,Origin:origin,'Content-Type':'application/x-www-form-urlencoded'},body:''}));assert.equal(logged.status,303);assert.equal(auth.session(u.token),null);
 assert.match(logged.headers.get('Set-Cookie'),/HttpOnly; SameSite=Strict; Secure/);db.close()
});
test('persistent migration ledger and D1-compatible atomic batches',async()=>{
 const dir=mkdtempSync(join(tmpdir(),'seal-test-')),path=join(dir,'test.sqlite3');try{let db=openSQLite(path);const rows=db.raw.prepare('SELECT name FROM local_migrations ORDER BY name').all();assert.ok(rows.some(x=>x.name==='0000_accounts_rooms.sql'));assert.ok(db.raw.prepare("SELECT 1 FROM sqlite_master WHERE name='solo_saves'").get());
  await db.prepare('INSERT INTO solo_saves VALUES(?,?,?,?)').bind('a',1,'{}',1).run();try{await db.batch([db.prepare('INSERT INTO solo_saves VALUES(?,?,?,?)').bind('b',1,'{}',1),db.prepare('INSERT INTO solo_saves VALUES(?,?,?,?)').bind('a',1,'{}',1)]);assert.fail('expected batch failure')}catch{}assert.equal(await db.prepare('SELECT * FROM solo_saves WHERE user_id=?').bind('b').first(),null);db.close();
  db=openSQLite(path);assert.ok(await db.prepare('SELECT * FROM solo_saves WHERE user_id=?').bind('a').first());assert.equal(db.raw.prepare('SELECT COUNT(*) AS n FROM local_migrations').get().n,rows.length);db.close();
 }finally{rmSync(dir,{recursive:true,force:true})}
});
test('standalone verified session reaches actual account API with private four-slot scope',async()=>{
 const {api}=await import('../worker/api.mjs'),{makeDB}=await import('./d1-adapter.mjs'),db=makeDB(),auth=localAuth(db.raw),gateway=createGateway({worker:{fetch:api},db,auth,origin});
 const a=await auth.register('alpha',PASS,'Альфа'),b=await auth.register('beta',PASS,'Бета');const cookie=t=>'__Host-seal_session='+t;
 const get=async(t,path)=>gateway(new Request(origin+path,{headers:{Cookie:cookie(t),'oai-authenticated-user-id':'forged-other'}}));
 const profile=await (await get(a.token,'/api/account')).json();assert.equal(profile.profile.displayName,'Альфа');assert.equal(profile.slots.length,4);assert.equal((await (await get(b.token,'/api/account')).json()).profile.displayName,'Бета');
 const wallet=await (await get(a.token,'/api/account/wallet')).json();assert.equal(wallet.wallet.balance,0);
 const forbidden=await gateway(new Request(origin+'/api/account/shop/checkout',{method:'POST',headers:{Cookie:cookie(a.token),Origin:origin,'Content-Type':'application/json'},body:'{}'}));assert.equal(forbidden.status,503);
 const unauth=await gateway(new Request(origin+'/api/account',{headers:{'oai-authenticated-user-id':a.user.id}}));assert.equal(unauth.status,401);db.raw.close();
});
