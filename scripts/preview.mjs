/* Explicit local-only test preview with simulated identities and an in-memory SQLite/D1 adapter.
 * Never included in the deployed Worker. Does not read real account data. */
import http from 'node:http';import {makeDB} from '../tests/d1-adapter.mjs';
import worker from '../dist/server/index.js';
const arg=(key)=>{const i=process.argv.indexOf(key);return i>=0?process.argv[i+1]:undefined};const db=makeDB(),port=Number(arg('--port')||process.env.PORT||4173);
const server=http.createServer(async(req,res)=>{try{
 const origin='http://'+(req.headers.host||'127.0.0.1:'+port),u=new URL(req.url,origin),headers=new Headers();
 for(const [k,v] of Object.entries(req.headers))if(v!==undefined&&!k.startsWith('oai-authenticated-'))headers.set(k,Array.isArray(v)?v.join(', '):v);
 // Synthetic actor only; public deployed worker never contains this code.
 let actor=req.headers.cookie?.includes('preview_actor=b')?'b':'a';const switchTo=u.searchParams.get('preview_actor');if(['a','b'].includes(switchTo)&&u.pathname==='/online.html'){res.writeHead(303,{'Location':'/online.html','Set-Cookie':'preview_actor='+switchTo+'; Path=/; HttpOnly; SameSite=Lax'});res.end();return}
 headers.set('oai-authenticated-user-id','local-preview-'+actor);headers.set('oai-authenticated-user-full-name',encodeURIComponent('Локальный тестовый игрок '+actor.toUpperCase()));headers.set('oai-authenticated-user-full-name-encoding','percent-encoded-utf-8');
 if(u.pathname==='/signin-with-chatgpt'){res.writeHead(302,{Location:'/online.html'});res.end();return}
 let parts=[],size=0;for await(let chunk of req){size+=chunk.length;if(size>300000){res.writeHead(413);res.end();return}parts.push(chunk)}
 let method=req.method||'GET',r=await worker.fetch(new Request(u,{method,headers,...(method==='GET'||method==='HEAD'?{}:{body:Buffer.concat(parts)})}),{DB:db});
 res.writeHead(r.status,Object.fromEntries(r.headers));res.end(Buffer.from(await r.arrayBuffer()));
 }catch{res.writeHead(500);res.end('Local preview error');}});
server.listen(port,'127.0.0.1',()=>console.log('Local synthetic preview ready at http://127.0.0.1:'+port));
