import test from 'node:test';
import assert from 'node:assert/strict';
import {readFile,readdir} from 'node:fs/promises';
import {runInNewContext} from 'node:vm';
import {generatePWA,publicShellPath} from '../scripts/pwa-build.mjs';

const root=new URL('../',import.meta.url);
const assets={};
for(const name of (await readdir(new URL('web/',root))).sort()){
  const data=await readFile(new URL('web/'+name,root));
  assets['/'+name]=/\.(webp|png)$/.test(name)?{binary:data.toString('base64')}:data.toString('utf8');
}
const template=await readFile(new URL('scripts/sw-template.js',root),'utf8');
const workerSource=await readFile(new URL('worker/index.mjs',root),'utf8');
const pwa=generatePWA(assets,template,workerSource);
const origin='https://seal-pwa.test';
const name='seal-depths-public-shell-'+pwa.version;

function testRuntime(options={}){
  const events=new Map(),storage=new Map(),network=[];
  const caches={
    async open(key){
      if(!storage.has(key))storage.set(key,new Map());
      const map=storage.get(key);
      return {
        async put(req,response){map.set(req.url,response.clone())},
        async match(req){return map.get(req.url)?.clone()}
      };
    },
    async keys(){return [...storage.keys()]},
    async delete(key){return storage.delete(key)}
  };
  let online=true,claims=0;
  const self={location:{origin},clients:{async claim(){claims++}},addEventListener(type,listener){events.set(type,listener)}};
  async function fetch(req){
    network.push({url:req.url,credentials:req.credentials,cache:req.cache,redirect:req.redirect});
    if(!online)throw Error('offline');
    const path=new URL(req.url).pathname;
    const value=assets[path];
    if(!value)throw Error('not found');
    return new Response(typeof value==='string'?value:Buffer.from(value.binary,'base64'),{headers:{'X-Seal-Public-Shell':
      options.wrongVersion===path?'mismatch':pwa.version}});
  }
  runInNewContext(pwa.serviceWorker,{self,caches,fetch,URL,Request,Response,Set,Object,Error});
  return {
    storage,network,caches,offline(){online=false},online(){online=true},claims:()=>claims,
    async lifecycle(type){let pending;events.get(type)({waitUntil(p){pending=p}});assert.ok(pending);return pending;},
    async request(path,init={}){let result;events.get('fetch')({request:new Request(new URL(path,origin),init),respondWith(p){result=p}});return result?await result:null;}
  };
}

test('manifest, actual PNG sizes, identity-free allowlist and solo dependency graph',()=>{
  const manifest=JSON.parse(assets['/manifest.webmanifest']);
  assert.equal(manifest.id,'/');assert.equal(manifest.start_url,'/');assert.equal(manifest.scope,'/');
  assert.equal(manifest.display,'standalone');assert.equal(manifest.orientation,'any');
  const promised=[...manifest.icons.filter(v=>v.type==='image/png'),{src:'/seal-apple-touch-180.png',sizes:'180x180'}];
  for(const item of promised){
    const data=Buffer.from(assets[item.src].binary,'base64'),[w,h]=item.sizes.split('x').map(Number);
    assert.deepEqual([...data.subarray(0,8)],[137,80,78,71,13,10,26,10]);
    assert.equal(data.readUInt32BE(16),w);assert.equal(data.readUInt32BE(20),h);
    assert.equal(data[25],2,'opaque RGB icon');
    assert.ok(pwa.paths.includes(item.src));
  }
  assert.ok(manifest.icons.some(v=>v.purpose==='maskable'));
  for(const path of ['/online.html','/online.mjs','/online.css','/api/me','/api/save','/signin-with-chatgpt','/sw.js','/account.mjs'])assert.equal(publicShellPath(path),false,path);
  assert.ok(pwa.paths.includes('/index.html')&&pwa.paths.includes('/pwa.mjs')&&pwa.paths.includes('/pwa.css'));
  for(const path of pwa.paths.filter(p=>p.endsWith('.mjs'))){
    const code=assets[path];
    for(const found of code.matchAll(/\bfrom\s+['"]\.\/([a-z0-9-]+\.mjs)['"]/g)){
      assert.ok(pwa.paths.includes('/'+found[1]),path+' depends on '+found[1]);
    }
  }
  for(const image of Object.keys(assets).filter(path=>/\.(?:webp|png)$/.test(path)))assert.ok(pwa.paths.includes(image),image);
});

test('same-origin manifest, public worker and CSS directives; no broad CSP allowances',()=>{
  const html=assets['/index.html'];
  assert.match(html,/rel="manifest" href="\/manifest.webmanifest"/);
  assert.match(html,/rel="apple-touch-icon".*\/seal-apple-touch-180.png/);
  assert.match(html,/viewport-fit=cover/);
  assert.match(html,/worker-src 'self'; manifest-src 'self'/);
  assert.match(workerSource,/worker-src 'self'; manifest-src 'self'/);
  assert.doesNotMatch(html,/<script(?![^>]*\bsrc=)[^>]*>/);
  assert.doesNotMatch(workerSource,/unsafe-inline|unsafe-eval/);
  assert.match(assets['/pwa.css'],/safe-area-inset-bottom/);
  assert.match(assets['/pwa.css'],/\.pwa-touch #scene/);
  assert.match(html,/id="pwa-touch"/);
  assert.match(html,/id="pwa-sprint"/);
  assert.match(assets['/pwa.mjs'],/releaseSprint/);
});

test('hash rotates on solo shell or policy update, not account files',()=>{
  assert.equal(generatePWA({...assets,'/online.mjs':'changed private page'},template,workerSource).version,pwa.version);
  assert.notEqual(generatePWA({...assets,'/style.css':assets['/style.css']+'\n/* changed */'},template,workerSource).version,pwa.version);
  assert.notEqual(generatePWA(assets,template+'\n// changed',workerSource).version,pwa.version);
  assert.notEqual(generatePWA(assets,template,workerSource+'\n// policy changed').version,pwa.version);
  assert.doesNotMatch(pwa.serviceWorker,/skipWaiting\s*\(/);
});

test('precache uses only exact anonymous URLs; offline serves shell and assets, never API/auth/account',async()=>{
  const r=testRuntime();
  await r.lifecycle('install');
  assert.equal(r.storage.get(name).size,pwa.paths.length);
  assert.deepEqual(r.network.map(n=>new URL(n.url).pathname),pwa.paths);
  assert.ok(r.network.every(n=>n.credentials==='omit'&&n.cache==='reload'&&n.redirect==='error'));
  r.offline();
  assert.equal((await r.request('/')).status,200);
  assert.equal(await (await r.request('/index.html')).text(),assets['/index.html']);
  assert.equal(await (await r.request('/engine.mjs')).text(),assets['/engine.mjs']);
  assert.deepEqual(Buffer.from(await (await r.request('/seal-icon-512.png')).arrayBuffer()),Buffer.from(assets['/seal-icon-512.png'].binary,'base64'));
  for(const path of ['/api/me','/api/save','/api/rooms','/online.html','/online.mjs','/signin-with-chatgpt','/sw.js','/?code=private','/engine.mjs?rev=1','https://foreign.test/engine.mjs']){
    assert.equal(await r.request(path),null,path);
  }
  assert.equal(await r.request('/api/save',{method:'PUT',body:'private'}),null);
  assert.equal(await r.request('/index.html',{method:'POST',body:'private'}),null);
  assert.equal(await r.request('/index.html',{method:'HEAD'}),null);
  assert.equal(await r.request('/engine.mjs',{headers:{Authorization:'Bearer synthetic'}}),null);
  assert.equal(await r.request('/engine.mjs',{headers:{Range:'bytes=0-8'}}),null);
  assert.equal(r.network.length,pwa.paths.length);
});

test('mixed version/failed install is rejected and old cache retained; activate removes only obsolete public game caches',async()=>{
  const failed=testRuntime({wrongVersion:'/index.html'});
  await failed.caches.open('seal-depths-public-shell-older');
  await failed.caches.open('another-app');
  await assert.rejects(failed.lifecycle('install'),/verification failed/);
  assert.ok(!failed.storage.has(name));
  assert.ok(failed.storage.has('seal-depths-public-shell-older'));
  assert.ok(failed.storage.has('another-app'));
  const r=testRuntime();
  await r.caches.open('seal-depths-public-shell-older');
  await r.caches.open('other-cache');
  await r.lifecycle('install');
  assert.ok(r.storage.has('seal-depths-public-shell-older'),'old cache survives until activation');
  await r.lifecycle('activate');
  assert.deepEqual([...r.storage.keys()].sort(),[name,'other-cache'].sort());
  assert.equal(r.claims(),0,'do not take over an already loaded uncontrolled tab');
});

test('eviction recovers only same-version public bytes; unavailable fallback is not an account page',async()=>{
  const r=testRuntime();
  await r.lifecycle('install');
  r.storage.get(name).delete(origin+'/engine.mjs');
  assert.equal((await r.request('/engine.mjs')).status,200);
  r.offline();
  const unavailable=await r.request('/engine.mjs');
  assert.equal(unavailable.status,503);
  assert.match(await unavailable.text(),/Подключитесь к сети/);
  assert.equal(await r.request('/online.html'),null);
});
