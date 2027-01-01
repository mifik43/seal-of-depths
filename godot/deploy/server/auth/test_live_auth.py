#!/usr/bin/env python3
"""All accounts and addresses synthetic, local TLS proxy and isolated account files."""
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
def recv(ws,kind,timeout=5):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        msg=json.loads(ws.recv(timeout=max(.01,end-time.monotonic())))
        if msg.get('type')==kind:return msg
    raise AssertionError('missing '+kind)
def freeport():
    with socket.socket() as s:s.bind(('127.0.0.1',0));return s.getsockname()[1]
def wait_socket(port,proc=None):
    for _ in range(120):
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
            await asyncio.gather(pipe(reader,target_w),pipe(target_r,writer),return_exceptions=True)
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

with tempfile.TemporaryDirectory(prefix='seal-email-fixture-') as name:
    tmp=Path(name);identitydir=tmp/'id';identitydir.mkdir(mode=0o700)
    now=[int(time.time())];store=IdentityStore(identitydir/'identity.sqlite',secrets.token_bytes(32),clock=lambda:now[0])
    email_codes={};lock=threading.Lock()
    def mail_sink(email,code):
        assert email.endswith('.invalid')
        with lock:email_codes[email]=code
    proxy_secret=secrets.token_hex(32);internal_secret=secrets.token_hex(32)
    class SlowApp(AuthApplication):
        def __call__(self,env,start):
            if env.get('PATH_INFO')=='/internal/session' and slow[0]:time.sleep(slow[0])
            return super().__call__(env,start)
    slow=[0.0];app=SlowApp(store,mail_sink,internal_secret)
    public=make_scoped_server(app,'public',0,proxy_secret)
    private=make_scoped_server(app,'internal',0)
    for service in (public,private):threading.Thread(target=service.serve_forever,daemon=True).start()
    pub=public.server_port;internal=private.server_port
    ph={'X-Seal-Proxy':proxy_secret,'X-Seal-Source-IP':'192.0.2.1','X-Forwarded-For':'198.51.100.10'}
    ih={'X-Seal-Internal':internal_secret}
    def start(email,ip='192.0.2.1'):
        st,data=call(pub,'/v1/email/start',{'email':email},dict(ph,**{'X-Seal-Source-IP':ip}))
        check(st==202 and data['status']=='requested','generic challenge request')
        return data['challenge']
    def verify(email,ip='192.0.2.1'):
        c=start(email,ip)
        st,body=call(pub,'/v1/email/verify',{'challenge':c,'code':email_codes[email]},ph)
        check(st==200 and len(body['token'])==64,'valid mail code issues opaque token')
        return body['token']
    def login(ws,token):
        time.sleep(.12);send(ws,{'type':'login_session','version':6,'token':token})
    cert=tmp/'tls.pem';key=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost','-keyout',str(key),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    tls=ssl.create_default_context(cafile=str(cert))
    secret_path=tmp/'internal.secret';secret_path.write_text(internal_secret);secret_path.chmod(0o600)
    key_a,key_b,key_c=[secrets.token_hex(32) for _ in range(3)]
    legacy_a,legacy_b,legacy_c=map(digest,(key_a,key_b,key_c))
    db=tmp/'accounts.json'
    db.write_text(json.dumps({'schema':1,'accounts':{legacy_a:[None]*4,legacy_b:[None]*4,legacy_c:[None]*4}}));db.chmod(0o600)
    env=dict(os.environ,SEAL_ACCOUNT_STORE=str(db),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_AUTH_INTERNAL_SECRET_FILE=str(secret_path),XDG_DATA_HOME=str(tmp/'data'),XDG_CONFIG_HOME=str(tmp/'conf'),XDG_CACHE_HOME=str(tmp/'cache'))
    godot=freeport();log=(tmp/'godot.log').open('w+')
    def start_godot(enabled=True):
        e=dict(env,SEAL_EMAIL_AUTH_ENABLED='1' if enabled else '0')
        return subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/server.gd','--','--port',str(godot)],env=e,stdout=log,stderr=log)
    proc=start_godot();wss=None
    def connect_ws():
        return connect('wss://localhost:'+str(wss.port)+'/rpg',ssl=tls,proxy=None,open_timeout=8,close_timeout=1.0)
    try:
        wait_socket(godot,proc);wss=WssFixture(godot,cert,key)
        check(call(pub,'/internal/session',{'token':'0'*64},{**ph,**ih})[0]==404,'internal introspection absent from public listener')
        check(call(internal,'/v1/email/start',{'email':'x@fixture.invalid'},ih)[0]==404,'public route absent from internal listener')
        check(call(pub,'/v1/email/start',{'email':'x@fixture.invalid'},{'X-Seal-Source-IP':'192.0.2.1'})[0]==404,'untrusted proxy source rejected')
        check(call(internal,'/internal/session',{'token':'0'*64},{})[0]==404,'internal secret mandatory')
        check(call(pub,'/v1/email/start',{'email':'x@fixture.invalid','account_id':legacy_a},ph)[0]==400,'public account ID injection rejected')
        token=verify('new@fixture.invalid');kind=call(internal,'/internal/session',{'token':token},ih)[1]
        account=kind['account_id']
        check(kind['account_kind']=='email' and account not in json.loads(db.read_text())['accounts'],'validated identity distinct, no character record before game login')
        with connect_ws() as a:
            login(a,token)
            profile=recv(a,'profile')
            check(profile['account_id']==account and profile['slots']==[None]*4 and 'key' not in profile,'email profile four empty slots, no invitation')
            send(a,{'type':'create_hero','slot':0,'name':'Тест А','role':'warrior'})
            profile=recv(a,'profile')
            check(profile['slots'][0]['name']=='Тест А','email account hero saved')
            with connect_ws() as dup:
                login(dup,token);check(recv(dup,'notice')['text']!='','duplicate concurrent session denied')
        with connect_ws() as a:
            send(a,{'type':'login_session','version':6,'token':token})
            check(recv(a,'profile')['slots'][0]['name']=='Тест А','immediate preflight reconnect preserves character')
        time.sleep(.25)
        with connect_ws() as malformed:
            send(malformed,{'type':'login_session','version':6,'token':token,'account_id':legacy_a})
            try:malformed.recv(timeout=3);raise AssertionError('malformed received profile')
            except ConnectionClosed:check(True,'malformed game ID injection closes')
        time.sleep(.15)
        for malformed_fields in ({'version':5,'token':token}, {'version':6,'token':{'account_id':account}}):
            with connect_ws() as malformed:
                send(malformed,dict(type='login_session',**malformed_fields))
                try:malformed.recv(timeout=3);raise AssertionError('malformed received profile')
                except ConnectionClosed:check(True,'wrong-version or invalid token type rejected')
            time.sleep(.15)
        with connect_ws() as old:
            send(old,{'type':'login','version':6,'key':key_a})
            profile=recv(old,'profile');check(profile['account_id']==legacy_a,'legacy protocol6 still works')
            send(old,{'type':'create_hero','slot':0,'name':'Старый герой','role':'warrior'})
            orig=recv(old,'profile')['slots']
            rid=start('link@fixture.invalid','192.0.2.2')
            time.sleep(.15)
            send(old,{'type':'link_email','version':6,'challenge':rid,'code':email_codes['link@fixture.invalid']})
            link=recv(old,'email_link')
            check(link['status']=='verified' and len(link['token'])==64,'verified challenge plus old authenticated session links')
            link_token=link['token']
            time.sleep(1.05);send(old,{'type':'link_email','version':6,'challenge':rid,'code':email_codes['link@fixture.invalid']})
            check(recv(old,'email_link')['status']=='unavailable','link challenge replay denied')
        time.sleep(.25)
        with connect_ws() as new_old:
            login(new_old,link_token);prof=recv(new_old,'profile')
            check(prof['account_id']==legacy_a and prof['slots']==orig,'linked email preserves prior account ID and all slots')
            rid=start('linkother@fixture.invalid','192.0.2.3')
            time.sleep(1.05)
            send(new_old,{'type':'link_email','version':6,'challenge':rid,'code':email_codes['linkother@fixture.invalid']})
            check(recv(new_old,'email_link')['status']=='unavailable','email-only authenticated session cannot link another identity')
        with connect_ws() as legacy_other:
            send(legacy_other,{'type':'login','version':6,'key':key_b});recv(legacy_other,'profile')
            rid=start('link@fixture.invalid','192.0.2.4')
            time.sleep(.15);send(legacy_other,{'type':'link_email','version':6,'challenge':rid,'code':email_codes['link@fixture.invalid']})
            check(recv(legacy_other,'email_link')['status']=='unavailable','same email cannot be bound to another account')
        rid=start('expired@fixture.invalid','192.0.2.5');now[0]+=TTL
        check(call(pub,'/v1/email/verify',{'challenge':rid,'code':email_codes['expired@fixture.invalid']},ph)[0]==401,'code expiration boundary rejects')
        now[0]-=TTL
        token2=verify('disconnect@fixture.invalid','192.0.2.6');acct2=store.introspect(token2)[0]
        slow[0]=1.5
        with connect_ws() as gone:
            login(gone,token2)
            time.sleep(.12)
        time.sleep(1.8);slow[0]=0
        check(acct2 not in json.loads(db.read_text())['accounts'],'disconnect during pending auth cannot allocate account')
        slow[0]=5
        with connect_ws() as timeout:
            login(timeout,token2)
            check(recv(timeout,'notice',6)['text']!='','slow service times out without profile')
        slow[0]=0
        time.sleep(.25)
        check(acct2 not in json.loads(db.read_text())['accounts'],'timeout cannot allocate account')
        token3=verify('collision@fixture.invalid','192.0.2.7')
        acct3=store.introspect(token3)[0]
        # Synthetically create a conflicting legacy game digest using the same random ID,
        # only with game stopped; re-start to verify safe namespace behavior.
        wss.close();wss=None;proc.terminate();proc.wait(timeout=10)
        state=json.loads(db.read_text());state['accounts'][acct3]=[None]*4;db.write_text(json.dumps(state));db.chmod(0o600)
        proc=start_godot();wait_socket(godot,proc);wss=WssFixture(godot,cert,key)
        with connect_ws() as collision:
            login(collision,token3);check(recv(collision,'notice')['text']!='','trusted identity collision with unmarked legacy digest rejected')
        with connect_ws() as restart:
            login(restart,token);check(recv(restart,'profile')['slots'][0]['name']=='Тест А','email account marker survives exact JSON restart')
            check(call(pub,'/v1/logout',{'token':token},ph)[0]==200,'logout revokes identity token')
            try:restart.recv(timeout=39);raise AssertionError('revoked connection received packet')
            except ConnectionClosed:check(True,'active WSS logout closes at bounded revalidation')
        with connect_ws() as revoked:
            login(revoked,token);check(recv(revoked,'notice')['text']!='','revoked session cannot reenter')
        now[0]+=SESSION_TTL
        with connect_ws() as expired:
            login(expired,link_token);check(recv(expired,'notice')['text']!='','expired email token denied')
        wss.close();wss=None;proc.terminate();proc.wait(timeout=10)
        proc=start_godot(False);wait_socket(godot,proc);wss=WssFixture(godot,cert,key)
        with connect_ws() as disabled:
            login(disabled,token2);check(recv(disabled,'notice')['text']!='','disabled default denies email token')
        with connect_ws() as old:
            send(old,{'type':'login','version':6,'key':key_a});check(recv(old,'profile')['slots']==orig,'disabled email service preserves four legacy slots and login')
        check(json.loads(db.read_text())['email_accounts'].get(account)==True,'new email namespace explicitly persisted')
        check(acct3 not in json.loads(db.read_text())['email_accounts'],'collision did not mark or overwrite legacy entry')
    finally:
        if wss:wss.close()
        if proc.poll() is None:proc.terminate();proc.wait(timeout=10)
        log.seek(0);logs=log.read()
        if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:
            print(logs);raise AssertionError('Godot script error')
        log.close();public.shutdown();private.shutdown();public.server_close();private.server_close()
print('LIVE EMAIL + TLS WSS:',count,'checks passed')
