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

with patch("provider_auth.fixed_https_json",side_effect=AssertionError("real provider network disabled")):
 with tempfile.TemporaryDirectory(prefix="provider-live-fixture-") as name:
    tmp=Path(name);identitydir=tmp/'id';identitydir.mkdir(mode=0o700)
    now=[int(time.time())];store=IdentityStore(identitydir/'identity.sqlite',secrets.token_bytes(32),clock=lambda:now[0])
    pstore=ProviderStore(store.path,secrets.token_bytes(32),clock=lambda:now[0])
    mail_codes={}
    def mail_sink(email,code):
        assert email.endswith('.invalid');mail_codes[email]=code
    key=rsa.generate_private_key(public_exponent=65537,key_size=2048)
    jwk=json.loads(jwt.algorithms.RSAAlgorithm.to_jwk(key.public_key()));jwk.update(kid="fixture-kid",alg="RS256",use="sig")
    google=GoogleVerifier(WEB,(ANDROID,),GoogleKeys(lambda:({"keys":[jwk]},120)),enabled=True,clock=lambda:now[0])
    fake=FakeCallbackYandex();yandex=YandexCodeVerifier(YANDEX,CALLBACK,fake,enabled=True)
    flow=ProviderFlow(pstore,google,yandex)
    proxy_secret=secrets.token_hex(32);internal_secret=secrets.token_hex(32)
    ph={'X-Seal-Proxy':proxy_secret,'X-Seal-Source-IP':'192.0.2.1','Origin':ORIGIN}
    ih={'X-Seal-Internal':internal_secret}
    def wrappers(app):
        pub=make_scoped_server(app,'public',0,proxy_secret)
        priv=make_scoped_server(app,'internal',0)
        for service in (pub,priv):threading.Thread(target=service.serve_forever,daemon=True).start()
        return pub,priv
    def close_wrappers(pub,priv):
        for service in (pub,priv):service.shutdown();service.server_close()
    # Actual default-disabled route listener.
    dpub,dint=wrappers(AuthApplication(store,mail_sink,internal_secret))
    for path in (GOOGLE_START,GOOGLE_FINISH,YANDEX_START,YANDEX_FINISH):
        check(jcall(dpub.server_port,path,{},ph)[0]==404,'default disabled provider POST route hidden')
    check(http(dpub.server_port,YANDEX_CALLBACK+'?state=x&code=y',headers=ph,method="GET")[0]==404,'default disabled callback hidden')
    close_wrappers(dpub,dint)
    app=ProviderApplication(store,mail_sink,internal_secret,flow,allowed_origin=ORIGIN)
    public,private=wrappers(app);pub=public.server_port;internal=private.server_port
    def sj(path,body,headers=ph):return jcall(pub,path,body,headers)
    def start_g(subject="same-subject",ip='192.0.2.2'):
        h=dict(ph,**{'X-Seal-Source-IP':ip})
        st,c=sj(GOOGLE_START,{},h);check(st==202 and set(c)=={"status","challenge","nonce","binding"},"Google start exact proof-bound challenge")
        nowi=now[0]
        token=jwt.encode({"iss":"https://accounts.google.com","aud":WEB,"azp":ANDROID,"sub":subject,"iat":nowi,"exp":nowi+300,"nonce":c["nonce"],"email":"same@fixture.invalid","email_verified":True},key,algorithm="RS256",headers={"kid":"fixture-kid"})
        return c,token,h
    def gfinish(c,proof,h=ph):
        return sj(GOOGLE_FINISH,{"challenge":c["challenge"],"binding":c["binding"],"id_token":proof},h)
    def gmail(subject="same-subject",ip='192.0.2.2'):
        c,proof,h=start_g(subject,ip);st,data=gfinish(c,proof,h)
        check(st==200 and set(data)=={"status","token"} and len(data["token"])==64,"Google local fake verified exchange returns only opaque game token")
        return data["token"],c,proof,h
    def identity(token):
        st,data=jcall(internal,'/internal/session',{'token':token},ih);check(st==200 and data["account_kind"]=="provider","trusted game introspection identifies provider type")
        return data["account_id"]
    def callback(state,code,extra="",origin='https://oauth.yandex.ru'):
        h=dict(ph,Origin=origin)
        return http(pub,YANDEX_CALLBACK+'?'+urllib.parse.urlencode({"state":state,"code":code})+extra,headers=h,method="GET")
    def start_y(subject="same-subject",client_id=None):
        st,c=sj(YANDEX_START,{},dict(ph,**{'X-Seal-Source-IP':'192.0.2.3'}))
        check(st==202 and set(c)=={"status","challenge","binding","authorization_url"} and c["binding"] not in c["authorization_url"],"Yandex start app binding not in browser URL")
        state,code=fake.issue(c["authorization_url"],subject,client_id)
        return c,state,code
    check(sj(GOOGLE_START,{},dict(ph,Origin='https://foreign-fixture.invalid'))[0]==403,'foreign browser Origin denied')
    check(sj(GOOGLE_START,{'account_id':'a'*64})[0]==400,'arbitrary account ID rejected at public provider route')
    check(sj(GOOGLE_START,{}, {'X-Seal-Source-IP':'192.0.2.1'})[0]==404,'private proxy proof mandatory')
    check(jcall(internal,GOOGLE_START,{},ih)[0]==404,'provider public routes absent on private listener')
    check(sj('/internal/session',{'token':'0'*64})[0]==404,'internal introspection absent on public listener')
    check(http(pub,YANDEX_CALLBACK,{},ph)[0]==405,'callback accepts only GET')
    check(http(pub,YANDEX_CALLBACK+'/unexpected?state=a&code=b',headers=ph,method="GET")[0]==404,'callback path exact not prefix')
    # Explicitly disabled individual provider route inside enabled application.
    yandex.enabled=False
    check(sj(YANDEX_START,{})[0]==404,'Yandex individually disabled while Google configured')
    check(http(pub,YANDEX_CALLBACK+'?state=a&code=b',headers=ph,method="GET")[0]==404,'disabled individual callback hidden')
    yandex.enabled=True
    # Verified google proof. Email matches later email and Yandex fixture deliberately.
    gt,c,proof,gh=gmail();gid=identity(gt)
    check(gfinish(c,proof,gh)[0]==401,'Google challenge replay denied')
    stale,bad,hh=start_g("other-subject",'192.0.2.4')
    check(gfinish(stale,proof,hh)[0]==401,'old Google token rejected against fresh nonce')
    # Invalid binding must not spend legitimate challenge.
    c,proof,h=start_g("other-subject",'192.0.2.4')
    check(sj(GOOGLE_FINISH,{"challenge":c["challenge"],"binding":secrets.token_urlsafe(32),"id_token":proof},h)[0]==401,'Google app binding required')
    check(gfinish(c,proof,h)[0]==200,'correct binding remains usable')
    # Email OTP on same asserted email remains independent.
    st,e=sj('/v1/email/start',{'email':'same@fixture.invalid'})
    check(st==202,'prior email route unchanged')
    st,ep=sj('/v1/email/verify',{'challenge':e['challenge'],'code':mail_codes['same@fixture.invalid']})
    check(st==200,'prior email proof unchanged')
    et=ep['token'];st,ed=jcall(internal,'/internal/session',{'token':et},ih);eid=ed["account_id"]
    check(st==200 and ed['account_kind']=='email' and eid!=gid,'same email not merged with Google')
    # Browser callback broker. App can poll before provider redirect.
    yc,state,code=start_y()
    ybody={"challenge":yc["challenge"],"binding":yc["binding"]}
    check(sj(YANDEX_FINISH,ybody)[0]==202,'Yandex poll pending until callback')
    check(callback(state,code,origin='https://foreign-fixture.invalid')[0]==403,'foreign callback Origin rejected')
    check(callback(state,code,'&state='+state)[0]==400,'duplicate callback parameter rejected')
    check(callback(secrets.token_urlsafe(32),code)[0]==400,'wrong callback state rejected')
    st,h,body=callback(state,code)
    check(st==200 and 'Печать'.encode('utf-8') in body,'static callback success browser page')
    check(all(v.encode() not in body for v in (state,code,yc["binding"],"same@fixture.invalid")) and h["Cache-Control"]=="no-store" and h["Referrer-Policy"]=="no-referrer","callback neither discloses code/state/token nor permits cache/referrer")
    check(callback(state,code)[0]==400,'callback replay rejected')
    check(sj(YANDEX_FINISH,{"challenge":yc["challenge"],"binding":secrets.token_urlsafe(32)})[0]==401,'callback alone not enough without app-only binding')
    st,yresult=sj(YANDEX_FINISH,ybody)
    check(st==200 and set(yresult)=={"status","token"},"app-bound poll alone returns session")
    yt=yresult["token"];yid=identity(yt)
    check(yid not in (gid,eid),'same claimed external subject/email across providers remains distinct')
    check(sj(YANDEX_FINISH,ybody)[0]==401,'Yandex poll replay denied')
    badc,bads,badcode=start_y("wrong-client","b"*32)
    check(callback(bads,badcode)[0]==200,'callback broker accepts syntactic valid state')
    check(sj(YANDEX_FINISH,{"challenge":badc["challenge"],"binding":badc["binding"]})[0]==401,'provider userinfo wrong client ID denied')
    exp,state,code=start_y("expired");now[0]+=CHALLENGE_TTL
    check(callback(state,code)[0]==400,'expired provider callback denied')
    now[0]-=CHALLENGE_TTL
    # Create synthetic collision with existing unmarked game legacy digest.
    collision,_,_,_=gmail("collision",'192.0.2.5');collision_id=identity(collision)
    legacy_key=secrets.token_hex(32);legacy_id=digest(legacy_key)
    db=tmp/'accounts.json'
    db.write_text(json.dumps({'schema':1,'accounts':{legacy_id:[None]*4,collision_id:[None]*4}}));db.chmod(0o600)
    secret_file=tmp/'internal.secret';secret_file.write_text(internal_secret);secret_file.chmod(0o600)
    cert=tmp/'tls.pem';tlskey=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost,IP:127.0.0.1','-keyout',str(tlskey),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    tls=ssl.create_default_context(cafile=str(cert));godot=freeport();log=(tmp/'godot.log').open('w+')
    env=dict(os.environ,SEAL_ACCOUNT_STORE=str(db),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_AUTH_INTERNAL_SECRET_FILE=str(secret_file),XDG_DATA_HOME=str(tmp/'data'),XDG_CONFIG_HOME=str(tmp/'conf'),XDG_CACHE_HOME=str(tmp/'cache'))
    def start_godot():
        return subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/server.gd','--','--port',str(godot)],env=env,stdout=log,stderr=log)
    proc=start_godot();wss=None
    def connect_ws():return connect('wss://127.0.0.1:'+str(wss.port)+'/rpg',ssl=tls,proxy=None,open_timeout=20,close_timeout=2)
    def login(ws,token):
        send(ws,{'type':'login_session','version':6,'token':token})
    def create(ws,name,slot=0):
        send(ws,{'type':'create_hero','slot':slot,'name':name,'role':'warrior'});return recv(ws,'profile')
    try:
        wait_socket(godot,proc);wss=WssFixture(godot,cert,tlskey)
        with connect_ws() as fail:
            login(fail,collision);check(recv(fail,'notice')['text']!='','provider stable ID collision with unmarked game record denied')
        with connect_ws() as a:
            login(a,gt);p=recv(a,'profile')
            check(p['account_id']==gid and p['slots']==[None]*4 and 'key' not in p,'Google token actual WSS creates four private empty slots')
            p=create(a,'Google Герой',0);p=create(a,'Google Второй',3);slots=p['slots']
            check(slots[0]['name']=='Google Герой' and slots[3]['name']=='Google Второй' and slots[1:3]==[None,None],'provider four-slot persistence works')
            with connect_ws() as dup:
                login(dup,gt);check(recv(dup,'notice')['text']!='','provider concurrent WSS session denied')
            send(a,{'type':'link_email','version':6,'challenge':'x'*32,'code':'00000000'})
            check(recv(a,'email_link')['status']=='unavailable','provider account not allowed to assert email link through legacy route')
        with connect_ws() as again:
            login(again,gt);check(recv(again,'profile')['slots']==slots,'provider immediate preflight reconnect preserves same slots')
        time.sleep(.2)
        gt2,_,_,_=gmail();check(identity(gt2)==gid,'fresh Google transaction stable sub maps same game ID')
        with connect_ws() as again:
            login(again,gt2);check(recv(again,'profile')['slots']==slots,'fresh Google token reloads same slots')
        with connect_ws() as y:
            login(y,yt);p=recv(y,'profile')
            check(p['account_id']==yid and p['slots']==[None]*4,'Yandex token actual WSS creates distinct profile')
            yslots=create(y,'Yandex Герой')['slots']
        yc,state,code=start_y();check(callback(state,code)[0]==200,'second Yandex authorization callback')
        st,yd=sj(YANDEX_FINISH,{'challenge':yc['challenge'],'binding':yc['binding']})
        check(st==200 and identity(yd['token'])==yid,'fresh Yandex transaction stable PSUID maps same game ID')
        with connect_ws() as y:
            login(y,yd['token']);check(recv(y,'profile')['slots']==yslots,'fresh Yandex token reloads existing slots')
        with connect_ws() as e:
            login(e,et);p=recv(e,'profile');check(p['account_id']==eid and p['slots']==[None]*4,'same-address email profile remains independent')
            eslots=create(e,'Email Герой')['slots']
        with connect_ws() as old:
            send(old,{'type':'login','version':6,'key':legacy_key});p=recv(old,'profile');check(p['account_id']==legacy_id and p['slots']==[None]*4,'old protocol6 invitation account unaffected')
            oldslots=create(old,'Legacy Герой')['slots']
        data=json.loads(db.read_text())
        check(set(data['provider_accounts'])=={gid,yid} and set(data['email_accounts'])=={eid} and collision_id not in data['provider_accounts'],'provider/email/legacy game namespace markers disjoint')
        wss.close();wss=None;proc.terminate();proc.wait(timeout=10)
        proc=start_godot();wait_socket(godot,proc);wss=WssFixture(godot,cert,tlskey)
        for token,expected in ((gt2,slots),(yt,yslots),(et,eslots)):
            with connect_ws() as a:
                login(a,token);check(recv(a,'profile')['slots']==expected,'exact JSON restart keeps provider/email character data')
        with connect_ws() as old:
            send(old,{'type':'login','version':6,'key':legacy_key});check(recv(old,'profile')['slots']==oldslots,'exact JSON restart keeps legacy character data')
        # Disable only one configured provider and preserve email + other provider.
        google.enabled=False
        check(sj(GOOGLE_START,{})[0]==404,'Google route hidden after config disabled')
        check(jcall(internal,'/internal/session',{'token':gt2},ih)[0]==401,'disabled Google token introspection denied')
        check(jcall(internal,'/internal/session',{'token':yt},ih)[0]==200,'enabled Yandex token still available')
        check(jcall(internal,'/internal/session',{'token':et},ih)[0]==200,'email login still available when provider disabled')
        check(sj('/v1/logout',{'token':gt2})[0]==200,'shared logout even for disabled provider')
        google.enabled=True
        check(jcall(internal,'/internal/session',{'token':gt2},ih)[0]==401,'re-enable cannot revive logged-out provider token')
        with connect_ws() as y:
            login(y,yt);recv(y,'profile')
            check(sj('/v1/logout',{'token':yt})[0]==200,'Yandex logout revokes provider session')
            try:y.recv(timeout=39);raise AssertionError('revoked provider received data')
            except ConnectionClosed:check(True,'active provider WSS logout closes at bounded revalidation')
        with connect_ws() as expired:
            now[0]+=SESSION_TTL
            login(expired,gt);check(recv(expired,'notice')['text']!='','expired provider session cannot enter WSS')
            now[0]-=SESSION_TTL
        # Artificial DB-level duplicate identity proves cross-namespace introspection denies both.
        with sqlite3.connect(store.path) as con:
            con.execute("INSERT INTO identities VALUES(?,?,?,?)",(gid,"collision@fixture.invalid",now[0],"email"));con.commit()
        check(jcall(internal,'/internal/session',{'token':gt},ih)[0]==401,'DB-level provider identity collision fails closed')
    finally:
        if wss:wss.close()
        if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
        log.seek(0);logs=log.read()
        if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:print(logs);raise AssertionError('Godot script error')
        log.close();close_wrappers(public,private)
print("LIVE PROVIDER + EMAIL + TLS WSS:",count,"checks passed")
