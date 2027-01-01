"""Isolated synthetic-only active-device QA identity service.
Not used by production/container entrypoint. No SMTP/provider adapter, no real mail.
"""
from __future__ import annotations
import hmac,io,json,os,re,secrets,stat,threading,urllib.parse
from pathlib import Path
from auth_service import make_scoped_server
from auth_wsgi import AuthApplication,ROUTES
from email_identity import IdentityStore,normalize_email

MODE='isolated-synthetic-v1'
INSTANCE=re.compile(r'[0-9a-f]{32}\Z')
PUBLIC='/v1/closed-qa'
ALLOWED={PUBLIC,'/v1/email/start','/v1/email/verify','/v1/logout','/internal/session'}

def valid_origin(origin):
    if not isinstance(origin,str) or len(origin)>253:return False
    try:u=urllib.parse.urlsplit(origin)
    except ValueError:return False
    if u.scheme!='https' or not u.hostname or u.username or u.password or u.path or u.query or u.fragment:return False
    if not re.fullmatch(r'[a-z0-9-]+(?:\.[a-z0-9-]+)+',u.hostname):return False
    if not u.hostname.endswith(('.test','.invalid')):return False
    if any(not label or len(label)>63 or label.startswith('-') or label.endswith('-') for label in u.hostname.split('.')):return False
    try:port=u.port
    except ValueError:return False
    return (port is None or 1024<=port<=65535 or port==443) and origin==f'https://{u.hostname}'+(':'+str(port) if port is not None else '')

def private_dir(path):
    q=Path(path);s=q.lstat()
    if not stat.S_ISDIR(s.st_mode) or stat.S_IMODE(s.st_mode)!=0o700 or s.st_uid!=os.getuid() or q.resolve()!=q:raise ValueError('private canonical QA directory required')
    return q

def private_file(path,max_bytes=4096):
    q=Path(path);fd=os.open(q,os.O_RDONLY|os.O_NOFOLLOW)
    try:
        s=os.fstat(fd)
        if not stat.S_ISREG(s.st_mode) or stat.S_IMODE(s.st_mode)!=0o600 or s.st_uid!=os.getuid() or s.st_size>max_bytes:raise ValueError('private QA file required')
        data=os.read(fd,max_bytes+1)
        if len(data)>max_bytes:raise ValueError('QA file budget')
        return data
    finally:os.close(fd)

def exclusive(path,data):
    fd=os.open(path,os.O_WRONLY|os.O_CREAT|os.O_EXCL|os.O_NOFOLLOW,0o600)
    try:
        with os.fdopen(fd,'wb',closefd=False) as f:f.write(data);f.flush();os.fsync(f.fileno())
    finally:os.close(fd)

def forbidden_root(path):
    return any(path==Path(x) or Path(x) in path.parents for x in ('/srv/seal-coop','/data','/var/lib','/home/mif'))

def init_root(parent,origin):
    """Fresh root only; no import/copy of existing accounts or credentials."""
    parent=Path(parent)
    if not parent.is_absolute() or parent.resolve()!=parent or not parent.is_dir() or forbidden_root(parent) or not valid_origin(origin):raise ValueError('isolated parent/origin')
    instance=secrets.token_hex(16);root=parent/('seal-qa-'+instance);root.mkdir(mode=0o700)
    for child in ('auth','game','xdg'):(root/child).mkdir(mode=0o700)
    exclusive(root/'qa-marker.json',json.dumps({'mode':'isolated','instance':instance,'origin':origin},separators=(',',':')).encode())
    for name in ('internal.secret','proxy.secret','identity.secret'):exclusive(root/'auth'/name,secrets.token_hex(32).encode())
    exclusive(root/'auth'/'otp-sink.json',b'{}')
    exclusive(root/'game'/'accounts.json',b'{"schema":1,"accounts":{}}')
    return root,instance

class QaContext:
    def __init__(self,root,instance,origin):
        q=Path(root)
        if not q.is_absolute() or not isinstance(instance,str) or not INSTANCE.fullmatch(instance) or q.name!='seal-qa-'+instance or forbidden_root(q) or not valid_origin(origin):raise ValueError('isolated QA root/instance/origin')
        self.root=private_dir(q);self.instance=instance;self.origin=origin
        if json.loads(private_file(q/'qa-marker.json'))!={'mode':'isolated','instance':instance,'origin':origin}:raise ValueError('QA marker mismatch')
        self.auth=private_dir(q/'auth');self.game=private_dir(q/'game');private_dir(q/'xdg')
        self.credentials=[private_file(self.auth/n,128).decode('ascii') for n in ('internal.secret','proxy.secret','identity.secret')]
        if any(not re.fullmatch(r'[0-9a-f]{64}',v) for v in self.credentials) or len(set(self.credentials))!=3:raise ValueError('separate QA credentials required')
        # Never inspect actual accounts: this exact isolated store must be private and already created by init_root.
        private_file(self.game/'accounts.json',8*1024*1024)
        private_file(self.auth/'otp-sink.json',128*1024)
        self.db=self.auth/'identity.sqlite'
        if self.db.exists() or self.db.is_symlink():
            info=self.db.lstat()
            if not stat.S_ISREG(info.st_mode) or stat.S_IMODE(info.st_mode)!=0o600 or info.st_uid!=os.getuid():raise ValueError('private QA DB required')
        # SQLite sidecars cannot point outside the sandbox.
        for suffix in ('-wal','-shm','-journal'):
            side=Path(str(self.db)+suffix)
            if side.exists() or side.is_symlink():
                i=side.lstat()
                if not stat.S_ISREG(i.st_mode) or i.st_mode&0o077 or i.st_uid!=os.getuid():raise ValueError('private QA DB sidecar')
        self.store=IdentityStore(self.db,bytes.fromhex(self.credentials[2]))
        self.lock=threading.Lock()
    def public_data(self):return {'mode':'isolated','instance':self.instance,'world_revision':3,'capacity':8,'synthetic_mail':True}
    @staticmethod
    def synthetic(email):
        try:normal=normalize_email(email)
        except (ValueError,TypeError):return False
        return isinstance(normal,str) and normal.rsplit('@',1)[-1].endswith('.invalid')
    def mail(self,email,code):
        if not self.synthetic(email):raise ValueError('synthetic mail only')
        # Local test operator may read this 0600 file; never returned over HTTP or logged.
        with self.lock:
            target=self.auth/'otp-sink.json';rows=json.loads(private_file(target,128*1024));rows[email]=code
            data=json.dumps(rows,separators=(',',':')).encode()
            if len(data)>128*1024:raise ValueError('QA sink full')
            temp=self.auth/('otp-'+secrets.token_hex(8)+'.tmp');exclusive(temp,data);os.replace(temp,target)

class QaApplication(AuthApplication):
    def __init__(self,ctx):
        self.ctx=ctx;super().__init__(ctx.store,ctx.mail,ctx.credentials[0])
    def route_available(self,path):return path in ALLOWED
    def __call__(self,env,start):
        path=env.get('PATH_INFO','')
        if path not in ALLOWED:return self._response(start,'404 Not Found',{'status':'not_found'})
        if path.startswith('/internal/'):return super().__call__(env,start)
        origin=env.get('HTTP_ORIGIN','')
        if origin and origin!=self.ctx.origin:return self._response(start,'404 Not Found',{'status':'not_found'})
        if path==PUBLIC:
            if env.get('REQUEST_METHOD')!='GET' or env.get('QUERY_STRING',''):return self._response(start,'404 Not Found',{'status':'not_found'})
            return self._response(start,'200 OK',self.ctx.public_data())
        instance=env.get('HTTP_X_SEAL_QA_INSTANCE','')
        if not isinstance(instance,str) or not hmac.compare_digest(instance,self.ctx.instance):return self._response(start,'404 Not Found',{'status':'not_found'})
        if path=='/v1/email/start':
            if env.get('REQUEST_METHOD')!='POST' or env.get('QUERY_STRING',''):return self._response(start,'404 Not Found',{'status':'not_found'})
            try:d=self._input(env,ROUTES[path])
            except (ValueError,TypeError,KeyError,UnicodeError):return self._response(start,'400 Bad Request',{'status':'invalid'})
            if not self.ctx.synthetic(d['email']):return self._response(start,'400 Bad Request',{'status':'synthetic_email_only'})
            raw=json.dumps(d,separators=(',',':')).encode();env=dict(env,CONTENT_LENGTH=str(len(raw)),**{'wsgi.input':io.BytesIO(raw)})
        return super().__call__(env,start)

def context_from_env(env):
    if env.get('SEAL_QA_MODE')!=MODE:raise ValueError('explicit isolated synthetic QA mode required')
    # Never allow a QA process to inherit working mail/provider configuration.
    if any(k.startswith(('SEAL_SMTP_','SEAL_GOOGLE_','SEAL_YANDEX_','SEAL_PROVIDER_')) and bool(v) for k,v in env.items()):raise ValueError('production auth configuration forbidden in QA')
    ctx=QaContext(env['SEAL_QA_SANDBOX'],env['SEAL_QA_INSTANCE'],env['SEAL_QA_ORIGIN'])
    for key,path in {'SEAL_AUTH_DB':ctx.db,'SEAL_ACCOUNT_STORE':ctx.game/'accounts.json','SEAL_AUTH_INTERNAL_SECRET_FILE':ctx.auth/'internal.secret','SEAL_AUTH_PROXY_SECRET_FILE':ctx.auth/'proxy.secret','SEAL_AUTH_HMAC_SECRET_FILE':ctx.auth/'identity.secret'}.items():
        if env.get(key) and env[key]!=str(path):raise ValueError('conflicting QA path')
    return ctx

def make_qa_servers(ctx,public_port=0,private_port=0):
    app=QaApplication(ctx)
    public=make_scoped_server(app,'public',public_port,ctx.credentials[1]);private=make_scoped_server(app,'internal',private_port)
    ready={'mode':'isolated','instance':ctx.instance,'public_port':public.server_port,'internal_port':private.server_port}
    temp=ctx.auth/('ready-'+secrets.token_hex(8)+'.tmp');exclusive(temp,json.dumps(ready,separators=(',',':')).encode());os.replace(temp,ctx.auth/'service-ready.json')
    return public,private

def main():
    ctx=context_from_env(os.environ)
    public_port=int(os.environ['SEAL_QA_PUBLIC_PORT']);private_port=int(os.environ['SEAL_QA_INTERNAL_PORT'])
    if public_port==private_port or not all(1024<=p<=65535 for p in (public_port,private_port)):raise ValueError('explicit distinct local QA ports')
    public,private=make_qa_servers(ctx,public_port,private_port)
    threading.Thread(target=private.serve_forever,daemon=True).start()
    try:public.serve_forever()
    finally:private.shutdown();private.server_close();public.server_close()
if __name__=='__main__':main()
