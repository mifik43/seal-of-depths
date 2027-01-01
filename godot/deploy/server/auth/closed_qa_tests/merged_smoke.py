#!/usr/bin/env python3
"""Synthetic Google/Yandex + email identity service and actual game TLS WSS."""
import asyncio, hashlib, json, os, secrets, socket, ssl, subprocess, sys, tempfile, threading, time, urllib.request, urllib.error
from pathlib import Path
from contextlib import ExitStack
from websockets.sync.client import connect
from websockets.exceptions import ConnectionClosed, InvalidMessage
sys.path.insert(0,str(Path(sys.argv[1]).resolve()/"deploy/server/auth"))
from auth_wsgi import AuthApplication
from auth_service import make_scoped_server
from email_identity import IdentityStore,SESSION_TTL,TTL

ROOT=Path(sys.argv[1]).resolve(); count=0
sys.path.insert(0,str(ROOT/"deploy/server/auth"))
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
        self.target=target;self.port=0;self.loop=asyncio.new_event_loop();self.ready=threading.Event();self.failure=None
        self.ssl=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);self.ssl.load_cert_chain(cert,key)
        self.thread=threading.Thread(target=self._serve,daemon=True);self.thread.start()
        if not self.ready.wait(10) or self.failure is not None:raise AssertionError("local TLS relay did not bind")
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
        try:
            self.server=self.loop.run_until_complete(asyncio.start_server(self.proxy,'127.0.0.1',0,ssl=self.ssl))
            self.port=self.server.sockets[0].getsockname()[1]
        except Exception as exc:
            self.failure=exc;self.ready.set();return
        self.ready.set();self.loop.run_forever()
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

def connect_before_auth(url,tls):
    for attempt in range(3):
        try:return connect(url,ssl=tls,proxy=None,open_timeout=20,close_timeout=2)
        except (InvalidMessage,TimeoutError,ConnectionRefusedError,ConnectionResetError):
            if attempt==2:raise
            print("FIXTURE pre-auth websocket upgrade retry",attempt+1,flush=True)
            time.sleep(.25*(attempt+1))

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

"""Merged source smoke: actual full Godot project + synthetic Google/email
identity backend, legacy invitation and two presence revisions. No real network."""
OLD='unity-0592'; SKY='unity-0596-sky-r2'
def state(area,x,y=0,z=0):return dict(area=area,x=x,y=y,z=z,yaw=0,wings=0,run=False,fly=False,swim=False)
def join(world,st,probe=False):
    m=dict(type='join_roam',version=6,room='ZLATO',name='Synthetic tester',origin=0,**{'class':0},world=world,**st)
    if probe:m['sky_revision']=2
    return m
def switch(fr,to,st,t):return dict(type='roam_switch',version=6,from_world=fr,world=to,sky_revision=2,transition=t,**st)
def position(world,st,revision=False):
    m=dict(type='roam_position',world=world,**st)
    if revision:m['sky_revision']=2
    return m
def snapshot(ws,world,ids,timeout=10):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        m=recv(ws,'roam_snapshot',max(.02,end-time.monotonic()))
        assert m['world']==world
        assert set(m)==({'type','world','players'} if world==OLD else {'type','world','players','sky_revision'})
        if world==SKY:assert m['sky_revision']==2
        for row in m['players']:
            if world==OLD:assert 0<=row['area']<=25 and row['x']<5380
            else:assert row['area']==26 and 5380<=row['x']<=6620
        if {p['id'] for p in m['players']}==set(ids):return m
    raise AssertionError("snapshot roster mismatch")
def closed(ws):
    end=time.monotonic()+12
    while time.monotonic()<end:
        try:ws.recv(timeout=max(.02,end-time.monotonic()))
        except ConnectionClosed:return True
    return False

with patch("provider_auth.fixed_https_json",side_effect=AssertionError("real provider network disabled")):
 with tempfile.TemporaryDirectory(prefix="merged-smoke-") as name:
    tmp=Path(name);identitydir=tmp/'id';identitydir.mkdir(mode=0o700)
    store=IdentityStore(identitydir/'identity.sqlite',secrets.token_bytes(32))
    provider_store=ProviderStore(store.path,secrets.token_bytes(32))
    google_key=rsa.generate_private_key(public_exponent=65537,key_size=2048)
    jwk=json.loads(jwt.algorithms.RSAAlgorithm.to_jwk(google_key.public_key()));jwk.update(kid="fixture-kid",alg="RS256",use="sig")
    google=GoogleVerifier(WEB,(ANDROID,),GoogleKeys(lambda:({"keys":[jwk]},120)),enabled=True)
    flow=ProviderFlow(provider_store,google,None)
    mail_codes={}
    def mail_sink(email,code):
        assert email.endswith('.invalid');mail_codes[email]=code
    proxy_secret=secrets.token_hex(32);internal_secret=secrets.token_hex(32)
    app=ProviderApplication(store,mail_sink,internal_secret,flow,allowed_origin=ORIGIN)
    public=make_scoped_server(app,'public',0,proxy_secret);private=make_scoped_server(app,'internal',0)
    for service in (public,private):threading.Thread(target=service.serve_forever,daemon=True).start()
    pub=public.server_port;internal=private.server_port
    ph={'X-Seal-Proxy':proxy_secret,'X-Seal-Source-IP':'192.0.2.1','Origin':ORIGIN};ih={'X-Seal-Internal':internal_secret}
    def j(path,body):return jcall(pub,path,body,ph)
    st,c=j('/v1/email/start',{'email':'smoke@fixture.invalid'});check(st==202,'email challenge requests synthetic mail')
    st,c2=j('/v1/email/verify',{'challenge':c['challenge'],'code':mail_codes['smoke@fixture.invalid']});check(st==200,'email challenge proof yields token')
    email_token=c2['token'];st,ed=jcall(internal,'/internal/session',{'token':email_token},ih);check(st==200 and ed['account_kind']=='email','email trusted introspection')
    st,g=j(GOOGLE_START,{});check(st==202,'Google proof-bound challenge available in configured fixture')
    now=int(time.time())
    proof=jwt.encode({'iss':'https://accounts.google.com','aud':WEB,'azp':ANDROID,'sub':'merged-synthetic-provider','iat':now,'exp':now+300,'nonce':g['nonce'],'email':'smoke@fixture.invalid','email_verified':True},google_key,algorithm='RS256',headers={'kid':'fixture-kid'})
    st,p=j(GOOGLE_FINISH,{'challenge':g['challenge'],'binding':g['binding'],'id_token':proof});check(st==200,'synthetic Google signed proof yields token')
    provider_token=p['token'];st,pd=jcall(internal,'/internal/session',{'token':provider_token},ih);check(st==200 and pd['account_kind']=='provider' and pd['account_id']!=ed['account_id'],'provider and email same address remain distinct')
    legacy_key=secrets.token_hex(32);legacy_id=digest(legacy_key)
    db=tmp/'accounts.json'
    db.write_text(json.dumps({'schema':1,'accounts':{legacy_id:[None]*4}}));db.chmod(0o600)
    secret_file=tmp/'internal.secret';secret_file.write_text(internal_secret);secret_file.chmod(0o600)
    cert=tmp/'tls.pem';tlskey=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost,IP:127.0.0.1','-keyout',str(tlskey),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    tls=ssl.create_default_context(cafile=str(cert));godot=freeport();log=(tmp/'godot.log').open('w+');proc=None;wss=None
    env={k:v for k,v in os.environ.items() if not k.startswith('SEAL_')}
    env.update(SEAL_ACCOUNT_STORE=str(db),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_AUTH_INTERNAL_SECRET_FILE=str(secret_file),SEAL_CHAT_ENABLED='1',XDG_DATA_HOME=str(tmp/'data'),XDG_CONFIG_HOME=str(tmp/'conf'),XDG_CACHE_HOME=str(tmp/'cache'))
    def start(enabled=False):
        global proc,wss,godot
        godot=freeport()
        e=dict(env)
        if enabled:e['SEAL_SKY_PRESENCE_REVISION']='2'
        proc=subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/server.gd','--','--port',str(godot)],env=e,stdout=log,stderr=log)
        ready="NETWORK LAB: listening on ws://127.0.0.1:%d"%godot
        for _ in range(600):
            if proc.poll() is not None:raise AssertionError("Godot exited before readiness")
            with open(tmp/'godot.log') as f:
                if ready in f.read():break
            time.sleep(.1)
        else:raise AssertionError("Godot ready log missing")
        wss=WssFixture(godot,cert,tlskey)
        time.sleep(.25)
    def stop():
        global proc,wss
        if wss:wss.close();wss=None
        if proc and proc.poll() is None:proc.terminate();proc.wait(timeout=10)
        proc=None
    def connect_ws():return connect_before_auth('wss://127.0.0.1:'+str(wss.port)+'/rpg',tls)
    def token_login(ws,token):
        send(ws,{'type':'login_session','version':6,'token':token});return recv(ws,'profile',10)
    def legacy_login(ws):
        send(ws,{'type':'login','version':6,'key':legacy_key});return recv(ws,'profile',10)
    def make_hero(ws,name):
        send(ws,{'type':'create_hero','slot':0,'name':name,'role':'warrior'});return recv(ws,'profile',10)['slots']
    old=state(4,4000,.12,0);new=state(26,5500,.12,-37.2)
    try:
        # Exact default off: no sky env, same identity backend, old clients work.
        start(False)
        with ExitStack() as stack:
            a=stack.enter_context(connect_ws());pa=legacy_login(a);check(pa['account_id']==legacy_id and pa['slots']==[None]*4,'default-off legacy invitation profile unchanged')
            aslots=make_hero(a,'Merged Legacy')
            b=stack.enter_context(connect_ws());pb=token_login(b,email_token);check(pb['account_id']==ed['account_id'] and pb['slots']==[None]*4,'default-off email login_session profile')
            bslots=make_hero(b,'Merged Email')
            send(a,join(OLD,old));aw=recv(a,'roam_welcome',10)
            send(b,join(OLD,old,True));bw=recv(b,'roam_welcome',10)
            check(set(aw)=={'type','world','version','id','chat_version'} and aw['world']==OLD and aw['version']==6,'old client welcome exact legacy fields')
            check(bw['sky_revision']==0 and bw['world']==OLD,'revision probe default off acknowledged 0')
            snapshot(a,OLD,[aw['id'],bw['id']]);snapshot(b,OLD,[aw['id'],bw['id']]);check(True,'default-off legacy/verified email presence shares legacy scope')
            with connect_ws() as c:
                pc=token_login(c,provider_token);check(pc['account_id']==pd['account_id'] and pc['slots']==[None]*4,'provider login_session verified while Sky disabled')
                send(c,join(SKY,new,True));check(closed(c),'default off direct new Sky join denied')
            send(b,switch(OLD,SKY,new,1));check(closed(b),'default off scope switch rejected')
            snapshot(a,OLD,[aw['id']]);check(True,'legacy peer survives rejected Sky switch')
        data=json.loads(db.read_text());check(set(data['email_accounts'])=={ed['account_id']} and set(data['provider_accounts'])=={pd['account_id']},'private account markers distinct after default-off fixture')
        stop()
        # Explicit opt-in enabled, same accounts/SQLite and same tokens.
        start(True)
        with ExitStack() as stack:
            a=stack.enter_context(connect_ws());pa=legacy_login(a);check(pa['slots']==aslots and pa['account_id']==legacy_id,'legacy slot survives exact server restart')
            b=stack.enter_context(connect_ws());pb=token_login(b,email_token);check(pb['slots']==bslots and pb['account_id']==ed['account_id'],'email slots persist exact restart')
            c=stack.enter_context(connect_ws());pc=token_login(c,provider_token);check(pc['account_id']==pd['account_id'] and pc['slots']==[None]*4,'provider profile survives restart')
            cslots=make_hero(c,'Merged Provider')
            send(a,join(OLD,old));aw=recv(a,'roam_welcome',10)
            send(b,join(OLD,old,True));bw=recv(b,'roam_welcome',10)
            send(c,join(SKY,new,True));cw=recv(c,'roam_welcome',10)
            aid,bid,cid=aw['id'],bw['id'],cw['id']
            check(aw['world']==OLD and 'sky_revision' not in aw,'old welcome remains unchanged with Sky enabled')
            check(bw['world']==OLD and bw['sky_revision']==2,'email login_session detects server Sky revision 2')
            check(cw['world']==SKY and cw['sky_revision']==2,'provider login_session direct Sky joins revision 2')
            snapshot(a,OLD,[aid,bid]);snapshot(c,SKY,[cid]);check(True,'old/new snapshots partition actual full project')
            send(b,switch(OLD,SKY,new,1));ack=recv(b,'roam_switch_ack',10)
            check(ack['world']==SKY and ack['target']==SKY and ack['id']==bid and ack['transition']==1 and ack['sky_revision']==2,'same authenticated email WSS switches Sky with same peer ID')
            snapshot(a,OLD,[aid]);snapshot(c,SKY,[bid,cid]);check(True,'atomic scope switch removes member from legacy partition')
            bridge=state(26,6280.736,6,0);send(b,position(SKY,bridge,True))
            for _ in range(20):
                m=snapshot(c,SKY,[bid,cid])
                if any(r['id']==bid and abs(r['x']-bridge['x'])<.01 for r in m['players']):break
            check(any(r['id']==bid and abs(r['x']-bridge['x'])<.01 for r in m['players']),'physical bridge position visible solely in new scope')
            snapshot(a,OLD,[aid])
            send(a,{'type':'chat_hello'});recv(a,'chat_roster',10)
            send(b,{'type':'chat_hello'});recv(b,'chat_roster',10)
            send(a,{'type':'chat_send','nonce':secrets.token_hex(16),'channel':'common','target':'','text':'Synthetic cross-realm chat'})
            cm=recv(b,'chat_message',10);ck=recv(a,'chat_ack',10)
            check(cm['text']=='Synthetic cross-realm chat' and ck['status']=='accepted' and not set(cm)&{'x','y','z','yaw','area','world'},'existing legacy chat works across authorized realms, no position leak')
            with connect_ws() as dup:
                send(dup,{'type':'login_session','version':6,'token':provider_token})
                check(recv(dup,'notice',10)['text']!='','same provider account concurrent session rejected')
            send(b,switch(SKY,OLD,old,2));ack=recv(b,'roam_switch_ack',10)
            check(ack['world']==OLD and ack['transition']==2 and ack['id']==bid,'return legacy realm on same authorized session')
            snapshot(a,OLD,[aid,bid]);snapshot(c,SKY,[cid]);check(True,'return partitions exact, provider remains Sky')
        time.sleep(.25)
        with connect_ws() as b:
            pb=token_login(b,email_token);check(pb['account_id']==ed['account_id'] and pb['slots']==bslots,'session reconnect after realm switches preserves same authenticated profile')
        with connect_ws() as c:
            pc=token_login(c,provider_token);check(pc['account_id']==pd['account_id'] and pc['slots']==cslots,'provider reconnect preserves its independent slots')
        data=json.loads(db.read_text());check(set(data['accounts'])=={legacy_id,ed['account_id'],pd['account_id']} and set(data['email_accounts'])=={ed['account_id']} and set(data['provider_accounts'])=={pd['account_id']},'exactly three stable accounts, separate identity namespace markers')
    except Exception:
        log.seek(0);print("FIXTURE HOST LOG:",log.read(),flush=True)
        raise
    finally:
        stop()
        log.seek(0)
        logs=log.read()
        if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:print(logs);raise AssertionError('Godot script error')
        log.close();public.shutdown();private.shutdown();public.server_close();private.server_close()
print('MERGED FULL GODOT + LOCAL TLS WSS:',count,'checks passed')
