import {api} from './api.mjs';
import {godotAPI} from './godot-account.mjs';
import {ASSETS, PWA_SHELL_VERSION, PWA_PUBLIC_PATHS} from './assets.generated.mjs';
const types={html:'text/html; charset=utf-8',mjs:'text/javascript; charset=utf-8',js:'text/javascript; charset=utf-8',css:'text/css; charset=utf-8',svg:'image/svg+xml',webp:'image/webp',png:'image/png',webmanifest:'application/manifest+json; charset=utf-8'};
const publicShell=new Set(PWA_PUBLIC_PATHS);
const SECURITY={
 'X-Content-Type-Options':'nosniff',
 'Referrer-Policy':'no-referrer',
 'Permissions-Policy':'camera=(), microphone=(), geolocation=(), payment=()',
 'Content-Security-Policy':"default-src 'none'; script-src 'self'; style-src 'self'; img-src 'self' data:; connect-src 'self'; font-src 'self'; worker-src 'self'; manifest-src 'self'; object-src 'none'; base-uri 'none'; form-action 'self'; frame-ancestors 'self' https://chatgpt.com"
};
export default {async fetch(req,env){const url=new URL(req.url);let p=url.pathname;
 if(p==='/api/godot/v1'||p.startsWith('/api/godot/v1/'))return godotAPI(req,env);
 if(p.startsWith('/api/'))return api(req,env);
 if(p==='/')p='/index.html';
 if(!['GET','HEAD'].includes(req.method))return new Response('Method not allowed',{status:405,headers:SECURITY});
 if(!Object.hasOwn(ASSETS,p))return new Response('Not found',{status:404,headers:SECURITY});
 const asset=ASSETS[p],data=typeof asset==='string'?asset:Uint8Array.from(atob(asset.binary),c=>c.charCodeAt(0));
 // Marker is emitted only for exact, static, identity-independent shell URLs.
 // A query string never gets the marker or a public HTTP cache directive.
 const headers={...SECURITY,'Content-Type':types[p.split('.').at(-1)]||'text/plain; charset=utf-8','Cache-Control':'private, no-store'};
 if(!url.search&&!url.hash&&publicShell.has(p)){
   headers['Cache-Control']='public, max-age=0, must-revalidate';
   headers['X-Seal-Public-Shell']=PWA_SHELL_VERSION;
 }
 if(p==='/sw.js')headers['Service-Worker-Allowed']='/';
 return new Response(req.method==='HEAD'?null:data,{headers})
}};
