import {readdir,readFile,writeFile,mkdir,rm,cp} from 'node:fs/promises';
import {resolve} from 'node:path';import {build} from 'esbuild';
const root=new URL('../',import.meta.url).pathname;
let assets={};for(const name of (await readdir(resolve(root,'web'))).sort()){if(!/^[a-zA-Z0-9_-]+\.(html|mjs|css|svg|webp)$/.test(name))throw Error('Unexpected public asset: '+name);assets['/'+name]=name.endsWith('.webp')?{binary:(await readFile(resolve(root,'web',name))).toString('base64')}:await readFile(resolve(root,'web',name),'utf8')}
await writeFile(resolve(root,'worker/assets.generated.mjs'),'export const ASSETS = '+JSON.stringify(assets)+';\n');
await rm(resolve(root,'dist'),{recursive:true,force:true});await mkdir(resolve(root,'dist/server'),{recursive:true});await mkdir(resolve(root,'dist/.openai'),{recursive:true});
await build({entryPoints:[resolve(root,'worker/index.mjs')],outfile:resolve(root,'dist/server/index.js'),bundle:true,format:'esm',platform:'browser',target:'es2022',legalComments:'none',minify:false});
try{await cp(resolve(root,'.openai/hosting.json'),resolve(root,'dist/.openai/hosting.json'))}catch(error){if(error.code!=='ENOENT')throw error;console.log('Portable build: no Sites project manifest.')}
await cp(resolve(root,'drizzle'),resolve(root,'dist/.openai/drizzle'),{recursive:true});
const worker=await import(new URL('../dist/server/index.js',import.meta.url));if(typeof worker.default?.fetch!=='function')throw Error('Invalid artifact');
for(const [path,asset] of Object.entries(assets))if(typeof asset!=='string'){const response=await worker.default.fetch(new Request('https://build-check.example'+path),{});if(response.status!==200||response.headers.get('Content-Type')!=='image/webp'||!Buffer.from(await response.arrayBuffer()).equals(Buffer.from(asset.binary,'base64')))throw Error('Binary asset failed: '+path)}
console.log('Build and ESM artifact verified. Public assets:',Object.keys(assets).length);
