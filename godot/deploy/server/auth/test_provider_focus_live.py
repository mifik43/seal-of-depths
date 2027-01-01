#!/usr/bin/env python3
"""Synthetic Google/Yandex + email identity service and actual game TLS WSS."""
import asyncio, hashlib, json, os, secrets, socket, ssl, subprocess, sys, tempfile, threading, time, urllib.request, urllib.error
from pathlib import Path
from websockets.sync.client import connect
from websockets.exceptions import ConnectionClosed
from auth_wsgi import AuthApplication
from auth_service import make_scoped_server
from email_identity import IdentityStore,SESSION_TTL,TTL

ROOT=Path(sys.argv[1]).resolve(); count=0
def check(ok,why):
    global count
    assert ok,why
    count+=1
    print("PASS",why,flush=True)
def digest(k):return hashlib.sha256(k.encode()).hexdigest()
def send(ws,p):ws.send(json.dumps(p))
def recv(ws,kind,timeout=10):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        msg=json.loads(ws.recv(timeout=max(.01,end-time.monotonic())))
        if msg.get('type')==kind:return msg
    raise AssertionError('missing '+kind)
def freeport():
    with socket.socket() as s:s.bind(('127.0.0.1',0));return s.getsockname()[1]
def wait_socket(port,proc=None):
    for _ in range(600):
        try:
            with socket.create_connection(('127.0.0.1',port),.15):pass
            return
        except OSError:
            if proc and proc.poll() is not None:raise AssertionError('host exited')
            time.sleep(.1)
    raise AssertionError('host did not start')
class WssFixture:
    """Loopback-only real TLS termination and transparent TCP stream relay."""
    def __init__(self,target,cert,key):
        self.target=target;self.port=freeport();self.loop=asyncio.new_event_loop()
        self.ssl=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);self.ssl.load_cert_chain(cert,key)
        self.thread=threading.Thread(target=self._serve,daemon=True);self.thread.start();wait_socket(self.port)
    async def proxy(self,reader,writer):
        try:
            target_r,target_w=await asyncio.open_connection('127.0.0.1',self.target)
            async def pipe(r,w):
                try:
                    while chunk:=await r.read(65536):
                        w.write(chunk);await w.drain()
                except Exception:pass
                finally:w.close()
            workers=[asyncio.create_task(pipe(reader,target_w)),asyncio.create_task(pipe(target_r,writer))]
            done,pending=await asyncio.wait(workers,return_when=asyncio.FIRST_COMPLETED)
            for task in pending:task.cancel()
            await asyncio.gather(*workers,return_exceptions=True)
            target_w.close();writer.close()
        except Exception:writer.close()
    def _serve(self):
        asyncio.set_event_loop(self.loop)
        self.server=self.loop.run_until_complete(asyncio.start_server(self.proxy,'127.0.0.1',self.port,ssl=self.ssl))
        self.loop.run_forever()
    def close(self):
        async def shutdown():
            self.server.close();await self.server.wait_closed()
            await asyncio.sleep(.05)
            tasks=[task for task in asyncio.all_tasks() if task is not asyncio.current_task()]
            for task in tasks:task.cancel()
            await asyncio.gather(*tasks,return_exceptions=True)
        asyncio.run_coroutine_threadsafe(shutdown(),self.loop).result(timeout=4)
        self.loop.call_soon_threadsafe(self.loop.stop)
        self.thread.join(timeout=3)
        self.loop.close()

def call(port,path,fields,headers=None):
    req=urllib.request.Request('http://127.0.0.1:'+str(port)+path,json.dumps(fields).encode(),{'Content-Type':'application/json',**(headers or {})})
    # Never use an inherited system HTTP proxy for synthetic local requests.
    opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
    try:
        with opener.open(req,timeout=6) as res:return res.status,json.load(res)
    except urllib.error.HTTPError as ex:return ex.code,json.load(ex)

from provider_auth import ProviderStore,ProviderFlow,GoogleVerifier,GoogleKeys,YandexCodeVerifier,pkce_challenge,CHALLENGE_TTL,SESSION_TTL,Refused
from provider_wsgi import ProviderApplication,GOOGLE_START,GOOGLE_FINISH,YANDEX_START,YANDEX_CALLBACK,YANDEX_FINISH
from unittest.mock import patch
from cryptography.hazmat.primitives.asymmetric import rsa
import jwt,urllib.parse,sqlite3
from test_provider_auth import WEB,ANDROID,YANDEX,FakeYandex

ORIGIN='https://game-fixture.invalid'
CALLBACK=ORIGIN+'/auth/v1/provider/yandex/callback'
class FakeCallbackYandex(FakeYandex):
    def issue(self,url,subject="same-subject",client_id=None):
        u=urllib.parse.urlsplit(url);q=urllib.parse.parse_qs(u.query)
        assert f"{u.scheme}://{u.netloc}{u.path}"=="https://oauth.yandex.ru/authorize"
        assert q["response_type"]==["code"] and q["client_id"]==[YANDEX] and q["redirect_uri"]==[CALLBACK]
        assert q["code_challenge_method"]==["S256"] and q["force_confirm"]==["yes"]
        assert "code_verifier" not in q and "binding" not in q
        code=secrets.token_urlsafe(16);self.codes[code]=(q["code_challenge"][0],subject,client_id or YANDEX)
        return q["state"][0],code

def http(port,path,fields=None,headers=None,method="POST"):
    req=urllib.request.Request('http://127.0.0.1:'+str(port)+path,None if method=="GET" else json.dumps(fields).encode(),{'Content-Type':'application/json',**(headers or {})},method=method)
    opener=urllib.request.build_opener(urllib.request.ProxyHandler({}))
    try:
        with opener.open(req,timeout=8) as res:return res.status,dict(res.headers),res.read()
    except urllib.error.HTTPError as ex:return ex.code,dict(ex.headers),ex.read()

def jcall(port,path,fields,headers=None):
    status,h,b=http(port,path,fields,headers)
    return status,json.loads(b)

"""Focused last three assertions after cloud interruptions. Single Godot host.
All provider HTTP is synthetic and hard-disabled from outbound calls."""
with patch("provider_auth.fixed_https_json",side_effect=AssertionError("real provider network disabled")):
 with tempfile.TemporaryDirectory(prefix="provider-focus-fixture-") as name:
    tmp=Path(name);identitydir=tmp/'id';identitydir.mkdir(mode=0o700)
    now=[int(time.time())];store=IdentityStore(identitydir/'identity.sqlite',secrets.token_bytes(32),clock=lambda:now[0])
    pstore=ProviderStore(store.path,secrets.token_bytes(32),clock=lambda:now[0])
    fake=FakeCallbackYandex();yandex=YandexCodeVerifier(YANDEX,CALLBACK,fake,enabled=True)
    flow=ProviderFlow(pstore,None,yandex);proxy_secret=secrets.token_hex(32);internal_secret=secrets.token_hex(32)
    app=ProviderApplication(store,lambda *_:None,internal_secret,flow,allowed_origin=ORIGIN)
    public=make_scoped_server(app,'public',0,proxy_secret);private=make_scoped_server(app,'internal',0)
    for service in (public,private):threading.Thread(target=service.serve_forever,daemon=True).start()
    pub=public.server_port;internal=private.server_port
    ph={'X-Seal-Proxy':proxy_secret,'X-Seal-Source-IP':'192.0.2.1','Origin':ORIGIN};ih={'X-Seal-Internal':internal_secret}
    def ytoken(sub):
        st,c=jcall(pub,YANDEX_START,{},ph);check(st==202,'focused synthetic browser auth start')
        state,code=fake.issue(c['authorization_url'],sub)
        status,h,body=http(pub,YANDEX_CALLBACK+'?'+urllib.parse.urlencode({"state":state,"code":code}),headers=dict(ph,Origin="https://oauth.yandex.ru"),method="GET")
        check(status==200,'focused synthetic callback captured')
        st,p=jcall(pub,YANDEX_FINISH,{'challenge':c['challenge'],'binding':c['binding']},ph)
        check(st==200,'focused app-only poll obtains game session token')
        token=p['token'];st,q=jcall(internal,'/internal/session',{'token':token},ih)
        check(st==200 and q['account_kind']=='provider','focused trusted provider introspection')
        return token,q['account_id']
    exp,expid=ytoken('expiry-focus');collision,cid=ytoken('collision-focus');logout,loid=ytoken('logout-focus')
    # Artificial collision in isolated SQLite, not actual accounts.
    with sqlite3.connect(store.path) as con:
        con.execute("INSERT INTO identities VALUES(?,?,?,?)",(cid,"collision@fixture.invalid",now[0],"email"))
        colliding_email_token=secrets.token_hex(32)
        con.execute("INSERT INTO sessions VALUES(?,?,?)",(digest(colliding_email_token),cid,now[0]+SESSION_TTL));con.commit()
    check(jcall(internal,'/internal/session',{'token':collision},ih)[0]==401,'DB-level provider identity collision fails closed')
    check(jcall(internal,'/internal/session',{'token':colliding_email_token},ih)[0]==401,'DB-level email identity collision also fails closed')
    db=tmp/'accounts.json';db.write_text('{"schema":1,"accounts":{}}');db.chmod(0o600)
    secret_file=tmp/'internal.secret';secret_file.write_text(internal_secret);secret_file.chmod(0o600)
    cert=tmp/'tls.pem';tlskey=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost,IP:127.0.0.1','-keyout',str(tlskey),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    tls=ssl.create_default_context(cafile=str(cert));godot=freeport();log=(tmp/'godot.log').open('w+')
    env=dict(os.environ,SEAL_ACCOUNT_STORE=str(db),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_AUTH_INTERNAL_SECRET_FILE=str(secret_file),XDG_DATA_HOME=str(tmp/'data'),XDG_CONFIG_HOME=str(tmp/'conf'),XDG_CACHE_HOME=str(tmp/'cache'))
    proc=subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/server.gd','--','--port',str(godot)],env=env,stdout=log,stderr=log);wss=None
    def connect_ws():return connect('wss://127.0.0.1:'+str(wss.port)+'/rpg',ssl=tls,proxy=None,open_timeout=20,close_timeout=2)
    def login(ws,token):send(ws,{'type':'login_session','version':6,'token':token})
    try:
        wait_socket(godot,proc);wss=WssFixture(godot,cert,tlskey)
        with connect_ws() as a:
            now[0]+=SESSION_TTL
            login(a,exp);check(recv(a,'notice')['text']!='','expired provider token cannot enter actual TLS WSS')
            now[0]-=SESSION_TTL
        time.sleep(.2)
        with connect_ws() as a:
            login(a,collision);check(recv(a,'notice')['text']!='','DB-colliding provider token cannot allocate game profile')
        time.sleep(.2)
        with connect_ws() as a:
            login(a,logout);p=recv(a,'profile');check(p['account_id']==loid and p['slots']==[None]*4,'actual Yandex WSS session initially authenticated')
            start=time.monotonic()
            check(jcall(pub,'/v1/logout',{'token':logout},ph)[0]==200,'provider logout issued via common public route')
            try:a.recv(timeout=42);raise AssertionError('revoked provider received data')
            except ConnectionClosed:
                elapsed=time.monotonic()-start
                check(elapsed<=40,'active provider WSS logout closes at bounded revalidation')
                print('Observed active closure seconds:',round(elapsed,2),flush=True)
        check(jcall(internal,'/internal/session',{'token':logout},ih)[0]==401,'revoked token denied by internal auth')
        with connect_ws() as a:
            login(a,logout);check(recv(a,'notice')['text']!='','revoked provider token fails new WSS')
        data=json.loads(db.read_text());check(set(data['provider_accounts'])=={loid} and expid not in data['accounts'] and cid not in data['accounts'],'expired/colliding/revoked reentry did not allocate another account')
    finally:
        if wss:wss.close()
        if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
        log.seek(0);logs=log.read()
        if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:print(logs);raise AssertionError('Godot script error')
        log.close();public.shutdown();private.shutdown();public.server_close();private.server_close()
print("FOCUSED PROVIDER + TLS WSS:",count,"checks passed")
