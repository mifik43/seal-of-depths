/** Production-style self-host entry point; never use the synthetic preview as an Internet server. */
import http from 'node:http';
import {mkdirSync,lstatSync,chmodSync} from 'node:fs';
import {resolve,join} from 'node:path';
import {openSQLite} from './sqlite-store.mjs';
import {localAuth} from './local-auth.mjs';
import {createGateway} from './gateway.mjs';
import worker from '../dist/server/index.js';
process.umask(0o077);
const origin=process.env.PUBLIC_ORIGIN;if(!origin)throw Error('Set PUBLIC_ORIGIN to your HTTPS origin');
const config=new URL(origin),port=Number(process.env.PORT||8000),dev=process.env.ALLOW_LOOPBACK_HTTP==='1';
if(!Number.isInteger(port)||port<1024||port>65535)throw Error('Invalid PORT');
if(config.protocol!=='https:'&&!(dev&&config.origin==='http://127.0.0.1:'+port))throw Error('HTTPS required; explicit local dev is permitted.');
if(!process.env.SEAL_DATA_DIR)throw Error('Set SEAL_DATA_DIR to a protected persistent directory outside Git');
const dir=resolve(process.env.SEAL_DATA_DIR);mkdirSync(dir,{recursive:true,mode:0o700});const st=lstatSync(dir);if(!st.isDirectory()||st.isSymbolicLink()||(st.mode&0o077)!==0)throw Error('SEAL_DATA_DIR must be a private real directory (0700)');
const file=join(dir,'seal.sqlite3'),db=openSQLite(file);chmodSync(file,0o600);const auth=localAuth(db.raw),gateway=createGateway({worker,db,auth,origin,allowLoopbackHttp:dev});
const server=http.createServer({requestTimeout:12000,headersTimeout:10000,maxHeaderSize:16384},async(req,res)=>{
 try{
  // Bind exclusively to loopback; HTTPS proxy must set this header itself, not trust external forwarding headers.
  if(req.headers.host!==config.host||config.protocol==='https:'&&req.headers['x-forwarded-proto']!=='https'){res.writeHead(421);res.end();return}
  if(!req.url?.startsWith('/')||req.url.startsWith('//')){res.writeHead(400);res.end();return}
  const limit=req.url.startsWith('/account/')?4096:230000,n=Number(req.headers['content-length']||0);if(!Number.isFinite(n)||n>limit){res.writeHead(413);res.end();return}
  const chunks=[];let size=0;for await(const part of req){size+=part.length;if(size>limit){res.writeHead(413);res.end();return}chunks.push(part)}
  const headers=new Headers();for(const [k,v] of Object.entries(req.headers))if(v!==undefined)headers.set(k,Array.isArray(v)?v.join(', '):v);
  const method=req.method||'GET',r=await gateway(new Request(new URL(req.url,config),{method,headers,...(['GET','HEAD'].includes(method)?{}:{body:Buffer.concat(chunks)})}),req.socket.remoteAddress||'unknown');
  res.writeHead(r.status,Object.fromEntries(r.headers));res.end(Buffer.from(await r.arrayBuffer()));
 }catch{if(!res.headersSent)res.writeHead(500);res.end('Server error')}
});
server.listen(port,'127.0.0.1',()=>console.log('Standalone game listening on loopback; PUBLIC_ORIGIN='+config.origin));
for(const signal of ['SIGINT','SIGTERM'])process.on(signal,()=>server.close(()=>{db.close();process.exit(0)}));
