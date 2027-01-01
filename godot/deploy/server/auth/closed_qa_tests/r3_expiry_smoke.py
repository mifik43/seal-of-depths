#!/usr/bin/env python3
"""Four independent synthetic e-mail registrations and actual game TLS WSS."""
import asyncio, hashlib, json, os, secrets, socket, ssl, subprocess, sys, tempfile, threading, time, urllib.request, urllib.error
from pathlib import Path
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

from contextlib import ExitStack
OLD='unity-0592'; SKY='unity-0596-sky-r2'

def coords(x,z,area=4,y=.12):
    return dict(area=area,x=x,y=y,z=z,yaw=0,wings=0,run=False,fly=False,swim=False)
def joined(ws,name,st,probe=True):
    msg=dict(type='join_roam',version=6,room='ZLATO',name=name,origin=0,**{'class':0},world=OLD,**st)
    if probe:msg['sky_revision']=2
    send(ws,msg)
    return recv(ws,'roam_welcome',10)
def movement(ws,st): send(ws,dict(type='roam_position',world=OLD,**st))
def roster(ws,expected,positions=None,timeout=10):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        m=recv(ws,'roam_snapshot',max(.02,end-time.monotonic()))
        rows={r['id']:r for r in m['players']}
        assert m['world']==OLD and set(m)=={'type','world','players'}
        if set(rows)!=set(expected):continue
        if positions and any(abs(rows[i]['x']-s['x'])>.001 or abs(rows[i]['z']-s['z'])>.001 or rows[i]['area']!=s['area'] for i,s in positions.items()):continue
        return rows
    raise AssertionError('roster mismatch')

def secure_http(port,path,fields,ctx,secret,src):
    # Local TLS terminates at the fixture scoped WSGI server; synthetic trusted
    # headers model what the reviewed Caddy edge must insert. No Caddy live test.
    req=urllib.request.Request('https://127.0.0.1:'+str(port)+path,json.dumps(fields).encode(),{'Content-Type':'application/json','X-Seal-Proxy':secret,'X-Seal-Source-IP':src})
    opener=urllib.request.build_opener(urllib.request.ProxyHandler({}),urllib.request.HTTPSHandler(context=ctx))
    try:
        with opener.open(req,timeout=8) as res:return res.status,json.load(res)
    except urllib.error.HTTPError as ex:return ex.code,json.load(ex)

import sqlite3
with tempfile.TemporaryDirectory(prefix='r3-expiry-fixture-') as name:
    tmp=Path(name);identdir=tmp/'id';identdir.mkdir(mode=0o700)
    store=IdentityStore(identdir/'identity.sqlite',secrets.token_bytes(32));codes={}
    def sink(email,code):assert email.endswith('.invalid');codes[email]=code
    proxy_secret=secrets.token_hex(32);internal_secret=secrets.token_hex(32)
    app=AuthApplication(store,sink,internal_secret);public=make_scoped_server(app,'public',0,proxy_secret);private=make_scoped_server(app,'internal',0)
    cert=tmp/'cert.pem';tlskey=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost,IP:127.0.0.1','-keyout',str(tlskey),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    sslserver=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);sslserver.load_cert_chain(cert,tlskey);public.socket=sslserver.wrap_socket(public.socket,server_side=True)
    tls=ssl.create_default_context(cafile=str(cert))
    for service in (public,private):threading.Thread(target=service.serve_forever,daemon=True).start()
    pub=public.server_port;internal=private.server_port
    email='expiry@fixture.invalid';src='192.0.2.1'
    st,c=secure_http(pub,'/v1/email/start',{'email':email},tls,proxy_secret,src);assert st==202
    st,v=secure_http(pub,'/v1/email/verify',{'challenge':c['challenge'],'code':codes[email]},tls,proxy_secret,src);assert st==200;token=v['token']
    aid=store.authenticate(token);assert aid
    # Synthetic test only: set the test token to an expired timestamp, exercising
    # production authenticate path unchanged without waiting 30 days or touching real records.
    with sqlite3.connect(store.path) as con:assert con.execute('UPDATE sessions SET expires=? WHERE digest=?',(int(time.time())-1,digest(token))).rowcount==1
    check(store.authenticate(token) is None,'expired synthetic identity token refused by private identity store')
    db=tmp/'accounts.json';db.write_text('{"schema":1,"accounts":{}}');db.chmod(0o600)
    secret_file=tmp/'internal.secret';secret_file.write_text(internal_secret);secret_file.chmod(0o600)
    env={k:v for k,v in os.environ.items() if not k.startswith('SEAL_')}
    env.update(SEAL_ACCOUNT_STORE=str(db),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_AUTH_INTERNAL_SECRET_FILE=str(secret_file),SEAL_CLOSED_PRESENCE_REVISION='3',XDG_DATA_HOME=str(tmp/'data'),XDG_CONFIG_HOME=str(tmp/'conf'),XDG_CACHE_HOME=str(tmp/'cache'))
    port=freeport();log=(tmp/'godot.log').open('w+');proc=None;wss=None
    try:
        proc=subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/server.gd','--','--port',str(port)],env=env,stdout=log,stderr=log)
        ready='NETWORK LAB: listening on ws://127.0.0.1:%d'%port
        for _ in range(600):
            if proc.poll() is not None:raise AssertionError('host exited before readiness')
            if ready in (tmp/'godot.log').read_text():break
            time.sleep(.1)
        else:raise AssertionError('missing host readiness')
        wss=WssFixture(port,cert,tlskey)
        with connect_before_auth('wss://127.0.0.1:'+str(wss.port)+'/rpg',tls) as ws:
            send(ws,{'type':'login_session','version':6,'token':token});assert recv(ws,'notice',10)['text']
        check(True,'expired synthetic token refused by actual enabled R3 Godot WSS login')
        assert json.loads(db.read_text())['accounts']=={}
        check(True,'expired token allocated no game account or save slots')
    finally:
        if wss:wss.close()
        if proc and proc.poll() is None:proc.terminate();proc.wait(timeout=10)
        log.seek(0);logs=log.read();log.close()
        if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:raise AssertionError('Godot script error')
        public.shutdown();private.shutdown();public.server_close();private.server_close()
print('R3 EXPIRED TOKEN FOCUS:',count,'checks passed')
