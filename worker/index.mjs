import {api} from './api.mjs';
import {ASSETS} from './assets.generated.mjs';
const types={html:'text/html; charset=utf-8',mjs:'text/javascript; charset=utf-8',css:'text/css; charset=utf-8',svg:'image/svg+xml',webp:'image/webp'};
const SECURITY={
 'X-Content-Type-Options':'nosniff',
 'Referrer-Policy':'no-referrer',
 'Permissions-Policy':'camera=(), microphone=(), geolocation=(), payment=()',
 'Content-Security-Policy':"default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; font-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'self' https://chatgpt.com"
};
export default {async fetch(req,env){let p=new URL(req.url).pathname;
 if(p.startsWith('/api/'))return api(req,env);
 if(p==='/')p='/index.html';
 if(!['GET','HEAD'].includes(req.method))return new Response('Method not allowed',{status:405,headers:SECURITY});
 if(!Object.hasOwn(ASSETS,p))return new Response('Not found',{status:404,headers:SECURITY});
 const asset=ASSETS[p],data=typeof asset==='string'?asset:Uint8Array.from(atob(asset.binary),c=>c.charCodeAt(0));
 return new Response(req.method==='HEAD'?null:data,{headers:{...SECURITY,'Content-Type':types[p.split('.').at(-1)]||'text/plain; charset=utf-8','Cache-Control':'private, no-store'}})
}};
