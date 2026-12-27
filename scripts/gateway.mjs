/** Only this standalone gateway may construct platform identity headers for its bundled Worker. */
const links={login:'/account/login',register:'/account/register',logout:'/account/logout',security:'/account/security'};
const security={'Cache-Control':'private, no-store','X-Content-Type-Options':'nosniff','Referrer-Policy':'no-referrer','X-Frame-Options':'DENY','Content-Security-Policy':"default-src 'none'; style-src 'self'; img-src 'self'; form-action 'self'; base-uri 'none'; frame-ancestors 'none'"};
const response=(body,status=200,headers={})=>new Response(body,{status,headers:{...security,...headers}});
const esc=str=>String(str).replace(/[&<>"']/g,v=>({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[v]));
const errText={invalid_fields:'Проверь данные: логин 3–32 латинских символа, пароль 12–128 байт.',invalid_login:'Неверный логин или пароль.',rate_limit:'Слишком много попыток. Попробуй позже.',busy:'Сервер занят, повтори позже.'};
const password=(name='password',label='Пароль',auto='current-password')=>`<label>${label}<input required type="password" name="${name}" autocomplete="${auto}" minlength="12" maxlength="128"></label>`;
function page(kind,error='',user=null){let title,form;
 if(kind==='register'){title='Создать аккаунт';form=`<label>Логин<input name="login" required pattern="[A-Za-z0-9._-]{3,32}" autocomplete="username"></label><label>Имя в игре<input name="display" maxlength="40" autocomplete="nickname"></label>${password('password','Пароль','new-password')}<button>Зарегистрироваться</button>`;}
 else if(kind==='security'){title='Безопасность аккаунта';form=`<p>Игрок: ${esc(user?.name||'')}</p>${password('oldPassword','Текущий пароль')}${password('newPassword','Новый пароль','new-password')}<p>После смены все старые сеансы будут отозваны.</p><button>Изменить пароль</button>`;}
 else if(kind==='logout'){title='Выход из аккаунта';form='<p>Только текущий сеанс завершится. Сохранения остаются.</p><button>Выйти</button>';}
 else{title='Войти в кабинет';form=`<label>Логин<input name="login" required autocomplete="username" maxlength="32"></label>${password()}<button>Войти</button>`;}
 return response(`<!doctype html><html lang="ru"><head><meta charset="utf-8"><meta name="viewport" content="width=device-width,initial-scale=1"><title>${title} · Печать глубин</title><link rel="stylesheet" href="/auth.css"></head><body><main><p class="brand">✦ ПЕЧАТЬ ГЛУБИН</p><h1>${title}</h1>${error?`<p role="alert" class="error">${esc(errText[error]||'Действие недоступно.')}</p>`:''}<form method="post" action="${links[kind]}">${form}</form><nav><a href="/account/login">Вход</a><a href="/account/register">Регистрация</a><a href="/account/security">Безопасность</a><a href="/online.html">Кабинет</a><a href="/">Игра</a></nav><p class="note">Самостоятельный сервер. Не используй пароль от ChatGPT. Восстановление пароля по email пока не подключено.</p></main></body></html>`,error?400:200,{'Content-Type':'text/html; charset=utf-8'});
}
function readCookie(header,name){const all=(header||'').split(';').map(v=>v.trim()).filter(v=>v.startsWith(name+'='));return all.length===1?all[0].slice(name.length+1):null}
async function smallForm(req){if(!/^application\/x-www-form-urlencoded(?:;|$)/i.test(req.headers.get('Content-Type')||''))return null;const b=await req.text();if(Buffer.byteLength(b)>4096)return null;const v=new URLSearchParams(b);if(new Set(v.keys()).size!==[...v.keys()].length)return null;return v;}
export function createGateway({worker,db,auth,origin,allowLoopbackHttp=false}){
 const url=new URL(origin),secure=url.protocol==='https:',canonical=url.origin;if(url.href!==canonical+'/'||!secure&&(!allowLoopbackHttp||url.protocol!=='http:'||url.hostname!=='127.0.0.1'))throw Error('PUBLIC_ORIGIN must be HTTPS, or explicit loopback development');
 const cookieName=secure?'__Host-seal_session':'seal_local_session';
 const cookie=(token,max=86400)=>`${cookieName}=${token||''}; Path=/; Max-Age=${max}; HttpOnly; SameSite=Strict${secure?'; Secure':''}`;
 const redirect=(where,set=null)=>response(null,303,{Location:where,...(set?{'Set-Cookie':set}:{})});
 return async(req,peer='local')=>{
  try{
   const u=new URL(req.url);if(u.origin!==canonical)return response('Bad origin',421);
   const p=u.pathname,token=readCookie(req.headers.get('Cookie'),cookieName),user=auth.session(token),method=req.method;
   if(method!=='GET'&&method!=='HEAD'&&(req.headers.get('Origin')!==canonical||!['same-origin',null].includes(req.headers.get('Sec-Fetch-Site'))))return response('Forbidden',403);
   if(p==='/account/host'&&method==='GET')return response(JSON.stringify({standalone:true}),200,{'Content-Type':'application/json; charset=utf-8'});
   if(p==='/signin-with-chatgpt')return redirect(user?'/online.html':links.login);
   if(p==='/signout-with-chatgpt')return redirect(links.logout);
   const kind=Object.keys(links).find(k=>links[k]===p);
   if(kind){
    if(['security','logout'].includes(kind)&&!user)return redirect(links.login);
    if(method==='GET')return page(kind,'',user);
    if(method!=='POST')return response('Method not allowed',405);
    const f=await smallForm(req);if(!f)return page(kind,'invalid_fields',user);
    if(kind==='logout'){auth.logout(token);return redirect('/',cookie('',0))}
    let r;if(kind==='register')r=await auth.register(f.get('login'),f.get('password'),f.get('display'),peer);else if(kind==='login')r=await auth.login(f.get('login'),f.get('password'),peer);else r=await auth.changePassword(token,f.get('oldPassword'),f.get('newPassword'),peer);
    if(r.error)return page(kind,r.error,user);return redirect('/online.html',cookie(r.token));
   }
   const headers=new Headers(req.headers);
   for(const k of [...headers.keys()])if(k.toLowerCase().startsWith('oai-authenticated-')||['cookie','authorization','x-forwarded-user','x-remote-user'].includes(k.toLowerCase()))headers.delete(k);
   if(user){headers.set('oai-authenticated-user-id',user.id);headers.set('oai-authenticated-user-full-name',encodeURIComponent(user.name));headers.set('oai-authenticated-user-full-name-encoding','percent-encoded-utf-8')}
   const payload=method==='GET'||method==='HEAD'?{}:{body:await req.arrayBuffer()};
   const out=await worker.fetch(new Request(u,{method,headers,...payload}),{DB:db}),h=new Headers(out.headers);h.set('X-Frame-Options','DENY');h.set('Referrer-Policy','no-referrer');if(secure)h.set('Strict-Transport-Security','max-age=31536000');
   // Public assets may use the PWA's explicit static marker; authenticated API is never cacheable.
   if(p.startsWith('/api/'))h.set('Cache-Control','private, no-store');return new Response(out.body,{status:out.status,headers:h});
  }catch{return response('Server error',500)}
 };
}
