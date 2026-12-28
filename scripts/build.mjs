import {readdir,readFile,writeFile,mkdir,rm,cp} from 'node:fs/promises';
import {resolve} from 'node:path';import {build} from 'esbuild';
import {generatePWA} from './pwa-build.mjs';
const root=new URL('../',import.meta.url).pathname;
// The worker serves browser modules as raw assets, so its successful build
// alone is not proof that the client parses. Validate every browser module
// and the entire reachable import graph without replacing deployed sources.
const browserModules=(await readdir(resolve(root,'web'))).filter(name=>name.endsWith('.mjs'));
await build({entryPoints:browserModules.map(name=>resolve(root,'web',name)),outdir:resolve(root,'dist/browser-check'),bundle:true,write:false,platform:'browser',format:'esm',target:'es2022',logLevel:'warning'});
console.log('Browser module syntax and import graph verified:',browserModules.length);

let assets={};for(const name of (await readdir(resolve(root,'web'))).sort()){if(!/^[a-zA-Z0-9_-]+\.(html|mjs|css|svg|webp|png|webmanifest)$/.test(name))throw Error('Unexpected public asset: '+name);assets['/'+name]=/\.(webp|png)$/.test(name)?{binary:(await readFile(resolve(root,'web',name))).toString('base64')}:await readFile(resolve(root,'web',name),'utf8')}
const pwa=generatePWA(assets,await readFile(resolve(root,'scripts/sw-template.js'),'utf8'),await readFile(resolve(root,'worker/index.mjs'),'utf8'));
assets['/sw.js']=pwa.serviceWorker;
await writeFile(resolve(root,'worker/assets.generated.mjs'),'export const ASSETS = '+JSON.stringify(assets)+';\nexport const PWA_SHELL_VERSION = '+JSON.stringify(pwa.version)+';\nexport const PWA_PUBLIC_PATHS = '+JSON.stringify(pwa.paths)+';\n');
await rm(resolve(root,'dist'),{recursive:true,force:true});await mkdir(resolve(root,'dist/server'),{recursive:true});await mkdir(resolve(root,'dist/.openai'),{recursive:true});
await build({entryPoints:[resolve(root,'worker/index.mjs')],outfile:resolve(root,'dist/server/index.js'),bundle:true,format:'esm',platform:'browser',target:'es2022',legalComments:'none',minify:false});
try{await cp(resolve(root,'.openai/hosting.json'),resolve(root,'dist/.openai/hosting.json'))}catch(error){if(error.code!=='ENOENT')throw error;console.log('Portable build: no Sites project manifest.')}
await cp(resolve(root,'drizzle'),resolve(root,'dist/.openai/drizzle'),{recursive:true});
const worker=await import(new URL('../dist/server/index.js',import.meta.url));if(typeof worker.default?.fetch!=='function')throw Error('Invalid artifact');
for(const [path,asset] of Object.entries(assets))if(typeof asset!=='string'){const response=await worker.default.fetch(new Request('https://build-check.example'+path),{});if(response.status!==200||response.headers.get('Content-Type')!==(path.endsWith('.png')?'image/png':'image/webp')||!Buffer.from(await response.arrayBuffer()).equals(Buffer.from(asset.binary,'base64')))throw Error('Binary asset failed: '+path)}
const staticResponse=path=>worker.default.fetch(new Request('https://build-check.example'+path),{});
for(const path of pwa.paths){
 const res=await staticResponse(path);
 if(res.status!==200||res.headers.get('X-Seal-Public-Shell')!==pwa.version||!res.headers.get('Cache-Control')?.startsWith('public,'))throw Error('Missing verified public marker: '+path);
}
for(const path of ['/online.html','/online.mjs','/online.css','/index.html?token=synthetic','/api/me']){
 const res=await staticResponse(path);
 if(res.headers.has('X-Seal-Public-Shell')||!res.headers.get('Cache-Control')?.includes('no-store'))throw Error('Private or query route unexpectedly cacheable: '+path);
}
const shell=await staticResponse('/'),manifest=await staticResponse('/manifest.webmanifest'),serviceWorker=await staticResponse('/sw.js');
if(shell.headers.get('X-Seal-Public-Shell')!==pwa.version||!shell.headers.get('Content-Security-Policy')?.includes("worker-src 'self'; manifest-src 'self'"))throw Error('Root shell security policy missing');
if(!manifest.headers.get('Content-Type')?.startsWith('application/manifest+json')||(await manifest.json()).display!=='standalone')throw Error('Invalid manifest response');
if(!serviceWorker.headers.get('Content-Type')?.startsWith('text/javascript')||serviceWorker.headers.get('Service-Worker-Allowed')!=='/'||!serviceWorker.headers.get('Cache-Control')?.includes('no-store')||serviceWorker.headers.has('X-Seal-Public-Shell'))throw Error('Invalid service worker response');
console.log('Build and ESM artifact verified. Public assets:',Object.keys(assets).length,'; offline shell:',pwa.version,pwa.paths.length);
