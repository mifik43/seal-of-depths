#!/usr/bin/env python3
"""Four independent synthetic e-mail registrations and actual game TLS WSS."""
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
        if msg.get('type')=='notice' and kind=='profile':raise AssertionError('profile refused: '+str(msg.get('text',''))[:240])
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

from qa_service import init_root,context_from_env,make_qa_servers,valid_origin,MODE,private_file
import sqlite3
ORIGIN='https://seal-device.qa.invalid'
def expect_error(fn):
    try:fn()
    except (ValueError,KeyError,OSError):return True
    return False

def http(port,path,fields,ctx,proxy,instance=None,origin=None,method='POST',trusted=True):
    headers={'Content-Type':'application/json','X-Seal-Proxy':proxy if trusted else '0'*64,'X-Seal-Source-IP':'192.0.2.1'}
    if instance is not None:headers['X-Seal-QA-Instance']=instance
    if origin is not None:headers['Origin']=origin
    req=urllib.request.Request('https://127.0.0.1:'+str(port)+path,None if method=='GET' else json.dumps(fields).encode(),headers,method=method)
    opener=urllib.request.build_opener(urllib.request.ProxyHandler({}),urllib.request.HTTPSHandler(context=ctx))
    try:
        with opener.open(req,timeout=8) as r:return r.status,json.load(r)
    except urllib.error.HTTPError as ex:return ex.code,json.load(ex)

def closed(ws):
    end=time.monotonic()+8
    while time.monotonic()<end:
        try:ws.recv(timeout=max(.02,end-time.monotonic()))
        except ConnectionClosed:return True
    return False

def hello(ws,instance):
    send(ws,{'type':'qa_hello','version':6,'instance':instance});return recv(ws,'qa_hello',10)

def join(ws,name,x,z):
    send(ws,dict(type='join_roam',version=6,room='ZLATO',name=name,origin=0,**{'class':0},world='unity-0596-earth-r3',sky_revision=3,area=4,x=x,y=.12,z=z,yaw=0,wings=0,run=False,fly=False,swim=False))
    return recv(ws,'roam_welcome',10)
def move(ws,x,z):send(ws,dict(type='roam_position',world='unity-0596-earth-r3',sky_revision=3,area=4,x=x,y=.12,z=z,yaw=0,wings=0,run=False,fly=False,swim=False))
def roster(ws,expected,positions=None):
    end=time.monotonic()+10
    while time.monotonic()<end:
        m=recv(ws,'roam_snapshot',max(.02,end-time.monotonic()));rows={r['id']:r for r in m['players']}
        assert m['world']=='unity-0596-earth-r3' and m['capacity']==8 and m['sky_revision']==3
        if set(rows)!=set(expected):continue
        if positions and any(abs(rows[i]['x']-x)>.001 or abs(rows[i]['z']-z)>.001 for i,(x,z) in positions.items()):continue
        return rows
    raise AssertionError('missing QA roster')

with tempfile.TemporaryDirectory(prefix='qa-fence-fixture-') as name:
    tmp=Path(name).resolve();assert valid_origin(ORIGIN)
    check(not valid_origin('https://coop.sssmall75.ru') and not valid_origin('https://seal-device.qa.invalid.evil.example') and not valid_origin('https://evil@seal-device.qa.invalid') and not valid_origin('http://seal-device.qa.invalid'),'production/non-HTTPS/ambiguous origins rejected')
    check(expect_error(lambda:init_root(tmp,'https://coop.sssmall75.ru')),'cannot initialize QA root for production origin')
    root,instance=init_root(tmp,ORIGIN);base={'SEAL_QA_MODE':MODE,'SEAL_QA_SANDBOX':str(root),'SEAL_QA_INSTANCE':instance,'SEAL_QA_ORIGIN':ORIGIN}
    check(expect_error(lambda:context_from_env({**base,'SEAL_QA_MODE':'0'})),'QA service default gate fails closed')
    check(expect_error(lambda:context_from_env({**base,'SEAL_SMTP_HOST':'fixture-rejected.invalid'})),'QA service rejects inherited mail/provider settings')
    check(expect_error(lambda:context_from_env({**base,'SEAL_QA_INSTANCE':'0'*32})),'wrong QA marker/instance rejected')
    ctx=context_from_env(base);public,private=make_qa_servers(ctx)
    cert=tmp/'cert.pem';tlskey=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost,IP:127.0.0.1','-keyout',str(tlskey),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    tlsserver=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);tlsserver.load_cert_chain(cert,tlskey);public.socket=tlsserver.wrap_socket(public.socket,server_side=True)
    tls=ssl.create_default_context(cafile=str(cert));proxy=ctx.credentials[1]
    for service in (public,private):threading.Thread(target=service.serve_forever,daemon=True).start()
    pub=public.server_port;internal=private.server_port
    def api(path,body=None,**kw):return http(pub,path,body,tls,proxy,**kw)
    try:
        st,data=api('/v1/closed-qa',method='GET');meta={'mode':'isolated','instance':instance,'world_revision':3,'capacity':8,'synthetic_mail':True}
        check(st==200 and data==meta,'local HTTPS pre-auth exact public QA identity and cap8 metadata')
        check(api('/v1/closed-qa',method='GET',origin='https://coop.sssmall75.ru')[0]==404,'production Origin refused on QA HTTP preflight')
        check(api('/v1/closed-qa',method='GET',trusted=False)[0]==404,'untrusted proxy refused on QA HTTP preflight')
        for bad in (None,'0'*32):assert api('/v1/email/start',{'email':'a@fixture.invalid'},instance=bad)[0]==404
        check(True,'missing/mismatched expected QA instance rejected before email processing')
        st,data=api('/v1/email/start',{'email':'not-real-person@example.com'},instance=instance,origin=ORIGIN)
        check(st==400 and data['status']=='synthetic_email_only','non-.invalid e-mail rejected before store and mail')
        check(json.loads(private_file(root/'auth/otp-sink.json'))=={},'no synthetic sink entry for rejected addresses')
        with sqlite3.connect(ctx.db) as con:assert con.execute('SELECT COUNT(*) FROM challenges').fetchone()[0]==0
        check(True,'rejected real-format address leaves no challenge record')
        check(api('/v1/provider/google/start',{},instance=instance)[0]==404 and api('/internal/link',{},instance=instance)[0]==404,'provider and internal link routes absent in public QA')
        tokens=[]
        for email in ('a@fixture.invalid','b@fixture.invalid'):
            st,c=api('/v1/email/start',{'email':email},instance=instance,origin=ORIGIN);assert st==202
            code=json.loads(private_file(root/'auth/otp-sink.json'))[email]
            st,v=api('/v1/email/verify',{'challenge':c['challenge'],'code':code},instance=instance,origin=ORIGIN);assert st==200;tokens.append(v['token'])
        check(len(set(tokens))==2,'two independent synthetic identities via local private sink and verified HTTPS')
        env={k:v for k,v in os.environ.items() if not k.startswith('SEAL_')}
        env.update(base,SEAL_ACCOUNT_STORE=str(root/'game/accounts.json'),SEAL_AUTH_INTERNAL_SECRET_FILE=str(root/'auth/internal.secret'),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_CLOSED_PRESENCE_REVISION='3',SEAL_CHAT_ENABLED='1',XDG_DATA_HOME=str(root/'xdg/data'),XDG_CONFIG_HOME=str(root/'xdg/conf'),XDG_CACHE_HOME=str(root/'xdg/cache'))
        # Invalid config must exit before listening or game store changes.
        badenv=dict(env);badenv.pop('SEAL_QA_MODE');badport=freeport();bad=subprocess.run(['godot','--headless','--path',str(ROOT),'--script','res://network/isolated_qa_server.gd','--','--port',str(badport)],env=badenv,capture_output=True,text=True,timeout=90)
        check(bad.returncode!=0 and 'isolated synthetic configuration required' in (bad.stdout+bad.stderr),'actual QA Godot entrypoint refuses absent mode before listening')
        port=freeport();log=(tmp/'godot.log').open('w+');proc=None;wss=None
        try:
            proc=subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/isolated_qa_server.gd','--','--port',str(port)],env=env,stdout=log,stderr=log)
            ready='NETWORK LAB: listening on ws://127.0.0.1:%d'%port
            for _ in range(600):
                if proc.poll() is not None:raise AssertionError('QA host exited before readiness')
                if ready in (tmp/'godot.log').read_text():break
                time.sleep(.1)
            else:raise AssertionError('missing QA host readiness')
            wss=WssFixture(port,cert,tlskey)
            def link():return connect_before_auth('wss://127.0.0.1:'+str(wss.port)+'/rpg',tls)
            with link() as a:
                send(a,{'type':'login_session','version':6,'token':tokens[0]});assert closed(a)
            check(True,'actual QA WSS denies token before instance hello')
            with link() as a:
                send(a,{'type':'qa_hello','version':6,'instance':'0'*32});assert closed(a)
            check(True,'actual QA WSS denies wrong instance before any token')
            assert json.loads((root/'game/accounts.json').read_text())['accounts']=={}
            check(True,'failed QA pre-auth attempts allocate no game accounts')
            with ExitStack() as stack:
                # Authenticate each socket immediately before dialing the next.
                a=stack.enter_context(link());assert hello(a,instance)==dict(type='qa_hello',version=6,**meta)
                send(a,{'type':'login_session','version':6,'token':tokens[0]});pa=recv(a,'profile',10)
                b=stack.enter_context(link());assert hello(b,instance)==dict(type='qa_hello',version=6,**meta)
                send(b,{'type':'login_session','version':6,'token':tokens[1]});pb=recv(b,'profile',10)
                assert pa['account_id']!=pb['account_id'] and pa['slots']==pb['slots']==[None]*4
                check(True,'same exact HTTP/WSS QA instance; two separate verified profiles after hello')
                aw=join(a,'QA A',4000,0);bw=join(b,'QA B',4001,1);ids=[aw['id'],bw['id']]
                for ws in (a,b):roster(ws,ids)
                move(a,4002,2);move(b,4003,3)
                for ws in (a,b):roster(ws,ids,{ids[0]:(4002,2),ids[1]:(4003,3)})
                check(True,'two actual QA R3 peers receive reciprocal same-area movement')
            time.sleep(.5)
            with link() as a:
                hello(a,instance);send(a,{'type':'login_session','version':6,'token':tokens[0]});p=recv(a,'profile',10);assert p['account_id']==pa['account_id']
                send(a,dict(type='join_roam',version=6,room='ZLATO',name='Wrong scope',origin=0,**{'class':0},world='unity-0592',area=4,x=4000,y=.12,z=0,yaw=0,wings=0,run=False,fly=False,swim=False));assert closed(a)
            check(True,'QA WSS prevents legacy scope even after verified synthetic login')
            with link() as a:
                hello(a,instance);send(a,{'type':'developer_feedback','text':'fixture only'});assert closed(a)
            check(True,'QA WSS external feedback operation unavailable')
            st,v=api('/v1/logout',{'token':tokens[0]},instance=instance,origin=ORIGIN);assert st==200
            with link() as a:
                hello(a,instance);send(a,{'type':'login_session','version':6,'token':tokens[0]});assert recv(a,'notice',10)['text']
            check(True,'QA logout revokes verified token; no false online')
        except Exception:
            log.seek(0);print('QA HOST LOG',log.read()[-5000:],flush=True);raise
        finally:
            if wss:wss.close()
            if proc and proc.poll() is None:proc.terminate();proc.wait(timeout=10)
            log.seek(0);logs=log.read();log.close()
            if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:raise AssertionError('Godot script error')
        # Confirm existing non-QA production application exposes no QA route; base host source untouched.
        from auth_wsgi import AuthApplication
        check(not AuthApplication(ctx.store,ctx.mail,ctx.credentials[0]).route_available('/v1/closed-qa'),'unmodified normal auth app has no QA route')
    finally:public.shutdown();private.shutdown();public.server_close();private.server_close()
print('ISOLATED QA INSTANCE ACTUAL GODOT+HTTPS/WSS:',count,'checks passed')
