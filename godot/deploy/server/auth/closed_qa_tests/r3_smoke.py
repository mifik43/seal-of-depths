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

R3E='unity-0596-earth-r3';R3S='unity-0596-sky-r3';R2S='unity-0596-sky-r2'

def r3_join(ws,name,st,world=R3E,revision=3):
    send(ws,dict(type='join_roam',version=6,room='ZLATO',name=name,origin=0,**{'class':0},world=world,sky_revision=revision,**st))
def r3_move(ws,st,world):
    if world==OLD:movement(ws,st)
    else:send(ws,dict(type='roam_position',world=world,sky_revision=3 if world in (R3E,R3S) else 2,**st))
def r3_switch(ws,fr,to,seq,st):send(ws,dict(type='roam_switch',version=6,from_world=fr,world=to,sky_revision=3,transition=seq,**st))
def scope_rows(ws,world,expected,positions=None,timeout=12):
    end=time.monotonic()+timeout
    while time.monotonic()<end:
        m=recv(ws,'roam_snapshot',max(.02,end-time.monotonic()));rows={r['id']:r for r in m['players']}
        assert m['world']==world
        keys={'type','world','players'} if world==OLD else {'type','world','players','sky_revision','capacity'} if world in (R3E,R3S) else {'type','world','players','sky_revision'}
        assert set(m)==keys
        if world in (R3E,R3S):assert m['sky_revision']==3 and m['capacity']==8
        if world==R2S:assert m['sky_revision']==2
        assert all((r['area']==26) if world in (R2S,R3S) else (0<=r['area']<=25) for r in rows.values())
        if set(rows)!=set(expected):continue
        if positions and any(abs(rows[i]['x']-s['x'])>.001 or abs(rows[i]['z']-s['z'])>.001 or rows[i]['area']!=s['area'] for i,s in positions.items()):continue
        return rows
    raise AssertionError('scope roster mismatch')
def closes(ws):
    end=time.monotonic()+8
    while time.monotonic()<end:
        try:ws.recv(timeout=max(.02,end-time.monotonic()))
        except ConnectionClosed:return True
    return False

with tempfile.TemporaryDirectory(prefix='r3-fixture-') as name:
    tmp=Path(name);identdir=tmp/'id';identdir.mkdir(mode=0o700)
    store=IdentityStore(identdir/'identity.sqlite',secrets.token_bytes(32));codes={}
    def sink(email,code):assert email.endswith('.invalid');codes[email]=code
    proxy_secret=secrets.token_hex(32);internal_secret=secrets.token_hex(32)
    app=AuthApplication(store,sink,internal_secret)
    public=make_scoped_server(app,'public',0,proxy_secret);private=make_scoped_server(app,'internal',0)
    cert=tmp/'cert.pem';tlskey=tmp/'tls.key'
    subprocess.run(['openssl','req','-x509','-newkey','rsa:2048','-sha256','-nodes','-days','1','-subj','/CN=localhost','-addext','subjectAltName=DNS:localhost,IP:127.0.0.1','-keyout',str(tlskey),'-out',str(cert)],stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL,check=True)
    tlsserver=ssl.SSLContext(ssl.PROTOCOL_TLS_SERVER);tlsserver.load_cert_chain(cert,tlskey);public.socket=tlsserver.wrap_socket(public.socket,server_side=True)
    tls=ssl.create_default_context(cafile=str(cert))
    for service in (public,private):threading.Thread(target=service.serve_forever,daemon=True).start()
    pub=public.server_port;internal=private.server_port
    tokens=[]
    for i in range(9):
        email=f'closed{i}@fixture.invalid';src='192.0.2.1' if i<5 else '192.0.2.2'
        st,c=secure_http(pub,'/v1/email/start',{'email':email},tls,proxy_secret,src);assert st==202 and email in codes
        st,v=secure_http(pub,'/v1/email/verify',{'challenge':c['challenge'],'code':codes[email]},tls,proxy_secret,src);assert st==200
        tokens.append(v['token'])
    check(len(set(tokens))==9,'nine verified synthetic email identities; production per-NAT mail limit unchanged')
    legacy_keys=[secrets.token_hex(32) for i in range(5)];legacy_ids=[digest(k) for k in legacy_keys]
    db=tmp/'accounts.json';db.write_text(json.dumps({'schema':1,'accounts':{k:[None]*4 for k in legacy_ids}}));db.chmod(0o600)
    secret_file=tmp/'internal.secret';secret_file.write_text(internal_secret);secret_file.chmod(0o600)
    log=(tmp/'godot.log').open('w+');proc=None;wss=None
    env={k:v for k,v in os.environ.items() if not k.startswith('SEAL_')}
    env.update(SEAL_ACCOUNT_STORE=str(db),SEAL_PUBLIC_MODE='1',SEAL_EMAIL_AUTH_ENABLED='1',SEAL_EMAIL_AUTH_INTERNAL_PORT=str(internal),SEAL_AUTH_INTERNAL_SECRET_FILE=str(secret_file),SEAL_CHAT_ENABLED='1',XDG_DATA_HOME=str(tmp/'data'),XDG_CONFIG_HOME=str(tmp/'conf'),XDG_CACHE_HOME=str(tmp/'cache'))
    def start(closed=False,sky=False):
        global proc,wss
        godot=freeport();e=dict(env)
        if closed:e['SEAL_CLOSED_PRESENCE_REVISION']='3'
        if sky:e['SEAL_SKY_PRESENCE_REVISION']='2'
        proc=subprocess.Popen(['godot','--headless','--path',str(ROOT),'--script','res://network/server.gd','--','--port',str(godot)],env=e,stdout=log,stderr=log)
        ready='NETWORK LAB: listening on ws://127.0.0.1:%d'%godot
        for _ in range(600):
            if proc.poll() is not None:raise AssertionError('host exited before readiness')
            if ready in (tmp/'godot.log').read_text():break
            time.sleep(.1)
        else:raise AssertionError('missing host readiness')
        wss=WssFixture(godot,cert,tlskey)
    def stop():
        global proc,wss
        if wss:wss.close();wss=None
        if proc and proc.poll() is None:proc.terminate();proc.wait(timeout=10)
        proc=None
    def link():return connect_before_auth('wss://127.0.0.1:'+str(wss.port)+'/rpg',tls)
    def token_login(ws,token):
        send(ws,{'type':'login_session','version':6,'token':token});return recv(ws,'profile',10)
    def legacy_login(ws,i):
        send(ws,{'type':'login','version':6,'key':legacy_keys[i]});p=recv(ws,'profile',10);assert p['account_id']==legacy_ids[i];return p
    def earth(i):return coords(4000+i*.6,i*.7)
    def skypos(i):return coords(5500+i*.6,-37+i*.7,area=26)
    def wake(conns,states,worlds):
        for ws,st,world in zip(conns,states,worlds):r3_move(ws,st,world)
    try:
        start()
        with link() as a:
            firstid=token_login(a,tokens[0])['account_id'];r3_join(a,'R3 disabled',earth(0));assert closes(a)
        check(True,'R3 gate defaults off; authenticated request denied')
        stop();start(closed=True,sky=False)
        with link() as a:
            assert token_login(a,tokens[0])['account_id']==firstid;r3_join(a,'Sky disabled',skypos(0),R3S);assert closes(a)
        check(True,'R3 Earth enabled does not enable new Sky while travel gate off')
        time.sleep(.5)
        with link() as a:
            assert token_login(a,tokens[0])['account_id']==firstid;r3_join(a,'Earth only',earth(0));w=recv(a,'roam_welcome',10)
            assert w['world']==R3E and w['capacity']==8 and w['sky_revision']==3 and w['sky_travel']==False
            scope_rows(a,R3E,[w['id']]);
        check(True,'R3 Earth welcome cap8, Sky capability explicitly false')
        stop();start(closed=True,sky=True)
        with ExitStack() as stack:
            conns=[];ids=[];accountids=[];states=[];worlds=[]
            for i in range(8):
                ws=stack.enter_context(link());conns.append(ws);accountids.append(token_login(ws,tokens[i])['account_id'])
                st=earth(i);states.append(st);worlds.append(R3E);r3_join(ws,f'Closed {i}',st);w=recv(ws,'roam_welcome',10)
                assert w['world']==R3E and w['capacity']==8 and w['sky_revision']==3 and w['sky_travel']==True;ids.append(w['id']);wake(conns,states,worlds)
            check(len(set(accountids))==8 and accountids[0]==firstid,'eight distinct verified session accounts on R3 Earth')
            for ws in conns:
                rows=scope_rows(ws,R3E,ids,dict(zip(ids,states)));assert len(rows)==8
            check(True,'eight Earth clients receive all seven remote peers (56 directed relationships)')
            states=[coords(4003+i*.7,-2+i*.5) for i in range(8)];wake(conns,states,worlds)
            for ws in conns:scope_rows(ws,R3E,ids,dict(zip(ids,states)))
            check(True,'eight Earth clients receive every updated position in same area')
            # Preserve the server's 8 auth starts/sec budget. Production limits unchanged.
            time.sleep(1.15);wake(conns,states,worlds)
            with link() as ninth:
                ninthaccount=token_login(ninth,tokens[8])['account_id'];assert ninthaccount not in accountids;r3_join(ninth,'Ninth',earth(0));n=recv(ninth,'notice',10);assert n.get('reason')=='room_full'
            wake(conns,states,worlds)
            check(True,'ninth account denied R3 Earth with bounded explicit room_full result')
            # Four original clients concurrently share the old scope, no new rows.
            olds=[];oldids=[];oldst=[]
            for i in range(4):
                ws=stack.enter_context(link());olds.append(ws);legacy_login(ws,i);q=earth(i);oldst.append(q);w=joined(ws,f'Legacy {i}',q,False);assert set(w)=={'type','world','version','id','chat_version'};oldids.append(w['id']);wake(conns,states,worlds);wake(olds,oldst,[OLD]*len(olds))
            for ws in olds:scope_rows(ws,OLD,oldids)
            for ws in conns:scope_rows(ws,R3E,ids)
            check(True,'eight R3 + four legacy coexist on one host with completely partitioned snapshots')
            with link() as fifth:
                legacy_login(fifth,4);send(fifth,dict(type='join_roam',version=6,room='ZLATO',name='Legacy fifth',origin=0,**{'class':0},world=OLD,**earth(0)));n=recv(fifth,'notice',10);assert set(n)=={'type','text'}
            check(True,'legacy fifth still rejected, exact legacy full notice shape')
            wake(conns,states,worlds);wake(olds,oldst,[OLD]*4)
            # Each R3 client changes realm over the same authenticated socket and peer ID.
            for i,ws in enumerate(conns):
                st=skypos(i);r3_switch(ws,R3E,R3S,1,st);a=recv(ws,'roam_switch_ack',10);assert a['id']==ids[i] and a['world']==R3S and a['capacity']==8 and a['sky_revision']==3
                states[i]=st;worlds[i]=R3S;wake(conns,states,worlds);wake(olds,oldst,[OLD]*4)
            for ws in conns:scope_rows(ws,R3S,ids,dict(zip(ids,states)))
            for ws in olds:scope_rows(ws,OLD,oldids)
            check(True,'eight same authenticated R3 peers transfer Earth to Sky atomically, legacy remains unchanged')
            for i in range(8):states[i]=coords(6280+i*.6,i*.3,area=26,y=6)
            wake(conns,states,worlds)
            for ws in conns:scope_rows(ws,R3S,ids,dict(zip(ids,states)))
            check(True,'eight R3 Sky bridge positions visible only to new Sky clients')
            time.sleep(1.15);wake(conns,states,worlds);wake(olds,oldst,[OLD]*4)
            with link() as e:
                assert token_login(e,tokens[8])['account_id']==ninthaccount;r3_join(e,'Ninth',earth(0));w=recv(e,'roam_welcome',10);eid=w['id'];r3_switch(e,R3E,R3S,1,skypos(0));n=recv(e,'roam_switch_rejected',10)
                assert n['id']==eid and n['world']==R3E and n['target']==R3S and n['capacity']==8 and n['reason']=='room_full';scope_rows(e,R3E,[eid])
                for ws in conns:scope_rows(ws,R3S,ids)
                check(True,'full Sky switch rejects without moving or disconnecting ninth Earth peer')
            # Keep old r2 scope available at its own cap and independent of r3 Sky.
            olds[0].close();oldids.pop(0);olds.pop(0);oldst.pop(0);time.sleep(.4)
            with link() as r2:
                legacy_login(r2,0);r3_join(r2,'R2 sky',skypos(0),R2S,2);w=recv(r2,'roam_welcome',10);assert w['world']==R2S and w['sky_revision']==2 and 'capacity' not in w
                scope_rows(r2,R2S,[w['id']]);wake(conns,states,worlds)
                for ws in conns:scope_rows(ws,R3S,ids)
                check(True,'existing R2 Sky welcome/snapshot shape remains separate from R3 Sky')
        # Renew an existing token after orderly disconnect without creating another ID.
        time.sleep(1.15)
        with link() as restored:
            p=token_login(restored,tokens[0]);assert p['account_id']==accountids[0] and p['slots']==[None]*4
            with link() as duplicate:
                send(duplicate,{'type':'login_session','version':6,'token':tokens[0]});assert recv(duplicate,'notice',10)['text']
        check(True,'stable R3 email account reconnect and duplicate concurrent session denied')
        st,_=secure_http(pub,'/v1/logout',{'token':tokens[0]},tls,proxy_secret,'192.0.2.1');assert st==200
        with link() as revoked:
            send(revoked,{'type':'login_session','version':6,'token':tokens[0]});assert recv(revoked,'notice',10)['text']
        check(True,'R3 identity logout revokes future game login')
        saved=json.loads(db.read_text());assert set(saved['accounts'])==set(accountids+[ninthaccount]+legacy_ids);assert set(saved['email_accounts'])==set(accountids+[ninthaccount]);assert all(slots==[None]*4 for slots in saved['accounts'].values())
        check(True,'all original and new identity slots unchanged by R3 presence')
    except Exception:
        log.seek(0);print('FIXTURE HOST LOG',log.read()[-6000:],flush=True);raise
    finally:
        stop();log.seek(0);logs=log.read();log.close()
        if 'SCRIPT ERROR' in logs or 'Parse Error' in logs:raise AssertionError('Godot script error')
        public.shutdown();private.shutdown();public.server_close();private.server_close()
print('R3 FULL GODOT + LOCAL HTTPS/WSS:',count,'checks passed')
