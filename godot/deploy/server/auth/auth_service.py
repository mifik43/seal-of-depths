"""Loopback-only identity service. Public and private requests use separate ports."""
from __future__ import annotations
import hmac,ipaddress,os,stat,threading
from pathlib import Path
from socketserver import ThreadingMixIn
from wsgiref.simple_server import WSGIServer,WSGIRequestHandler,make_server
from auth_wsgi import AuthApplication,ROUTES
from email_identity import IdentityStore,HEX64
from mail_sender import VerificationMailer

def private_secret(path:Path)->str:
    path=Path(path)
    fd=os.open(path,os.O_RDONLY|os.O_NOFOLLOW)
    try:
        info=os.fstat(fd)
        if not stat.S_ISREG(info.st_mode) or info.st_mode&0o077:raise ValueError("private secret file required")
        data=os.read(fd,256).decode("ascii").strip()
        if not HEX64.fullmatch(data):raise ValueError("256-bit secret required")
        return data
    finally:os.close(fd)

class ScopedApplication:
    def __init__(self,application:AuthApplication,scope:str,proxy_secret:str=""):
        if scope not in ("public","internal"):raise ValueError("scope")
        if scope=="public" and (not HEX64.fullmatch(proxy_secret) or proxy_secret==application.internal_secret):raise ValueError("distinct proxy secret required")
        self.app=application;self.scope=scope;self.proxy=proxy_secret
    def __call__(self,env,start):
        path=env.get('PATH_INFO','')
        local=env.get('REMOTE_ADDR','')=="127.0.0.1"
        allowed=self.app.route_available(path) and path.startswith('/internal/')==(self.scope=='internal')
        if not local or not allowed:return self.app._response(start,'404 Not Found',{'status':'not_found'})
        if self.scope=='public':
            # Authenticated local proxy overwrites both header values; arbitrary
            # X-Forwarded-For and incoming client headers are never trusted.
            supplied=env.get('HTTP_X_SEAL_PROXY','')
            if not isinstance(supplied,str) or not HEX64.fullmatch(supplied) or not hmac.compare_digest(supplied,self.proxy):
                return self.app._response(start,'404 Not Found',{'status':'not_found'})
            try:source=str(ipaddress.ip_address(env.get('HTTP_X_SEAL_SOURCE_IP','')))
            except ValueError:return self.app._response(start,'400 Bad Request',{'status':'invalid'})
            env=dict(env,REMOTE_ADDR=source)
            env.pop("HTTP_X_SEAL_INTERNAL",None)
        return self.app(env,start)

class NullLog:
    def write(self,_text):return None
    def flush(self):return None

class QuietHandler(WSGIRequestHandler):
    def log_message(self,*_):pass
    def log_request(self,*_):pass
    def get_stderr(self):
        # Don't allow a request body/secret to end up in the HTTP error stream.
        return NullLog()
    def setup(self):
        self.request.settimeout(4.0)
        super().setup()

class BoundedServer(ThreadingMixIn,WSGIServer):
    daemon_threads=True
    request_queue_size=8
    block_on_close=False
    def __init__(self,*args,**kwargs):
        self.slots=threading.BoundedSemaphore(8)
        super().__init__(*args,**kwargs)
    def process_request(self,request,address):
        if not self.slots.acquire(False):
            try:request.close()
            finally:return
        try:super().process_request(request,address)
        except Exception:
            self.slots.release();self.shutdown_request(request)
            raise
    def process_request_thread(self,request,address):
        try:super().process_request_thread(request,address)
        finally:self.slots.release()
    def handle_error(self,*_):pass

def make_scoped_server(app,scope,port,proxy_secret=""):
    if not isinstance(port,int) or not 0<=port<=65535:raise ValueError("port")
    return make_server('127.0.0.1',port,ScopedApplication(app,scope,proxy_secret),server_class=BoundedServer,handler_class=QuietHandler)

def main():
    if os.environ.get("SEAL_EMAIL_AUTH_ENABLED","0")!="1":
        raise RuntimeError("identity remains disabled; explicit opt-in required")
    internal=private_secret(Path(os.environ["SEAL_AUTH_INTERNAL_SECRET_FILE"]))
    proxy=private_secret(Path(os.environ["SEAL_AUTH_PROXY_SECRET_FILE"]))
    hmac_key=private_secret(Path(os.environ["SEAL_AUTH_HMAC_SECRET_FILE"]))
    if len({internal,proxy,hmac_key})!=3:raise ValueError("three distinct secrets required")
    public_port=int(os.environ.get("SEAL_AUTH_PUBLIC_PORT","19091"))
    internal_port=int(os.environ.get("SEAL_EMAIL_AUTH_INTERNAL_PORT","19092"))
    if public_port==internal_port or not all(1024<=x<=65535 for x in (public_port,internal_port)):raise ValueError("distinct nonprivileged ports")
    store=IdentityStore(Path(os.environ["SEAL_AUTH_DB"]),bytes.fromhex(hmac_key))
    from_email=os.environ["SEAL_SMTP_FROM"]
    mail=VerificationMailer(os.environ["SEAL_SMTP_HOST"],from_email,Path(os.environ["SEAL_SMTP_PASSWORD_FILE"]),from_email)
    flags={name:os.environ.get(name,"0") for name in ("SEAL_GOOGLE_AUTH_ENABLED","SEAL_YANDEX_BROWSER_CODE_ENABLED","SEAL_YANDEX_NATIVE_SDK_ENABLED","SEAL_PROVIDER_ALLOW_OUTBOUND")}
    if any(v not in ("0","1") for v in flags.values()) or flags["SEAL_YANDEX_NATIVE_SDK_ENABLED"]!="0":
        raise RuntimeError("invalid or unsupported provider gate")
    provider_store=None
    if flags["SEAL_GOOGLE_AUTH_ENABLED"]=="1" or flags["SEAL_YANDEX_BROWSER_CODE_ENABLED"]=="1":
        if flags["SEAL_PROVIDER_ALLOW_OUTBOUND"]!="1":raise RuntimeError("provider outbound approval gate required")
        from provider_auth import ProviderStore,build_reviewed_production_flow
        from provider_wsgi import ProviderApplication
        provider_key=private_secret(Path(os.environ["SEAL_PROVIDER_HMAC_SECRET_FILE"]))
        if provider_key in (internal,proxy,hmac_key):raise ValueError("distinct provider HMAC secret required")
        provider_store=ProviderStore(store.path,bytes.fromhex(provider_key))
        flow=build_reviewed_production_flow(provider_store,os.environ)
        app=ProviderApplication(store,mail,internal,flow,allowed_origin=os.environ["SEAL_PROVIDER_ALLOWED_ORIGIN"])
    else:
        app=AuthApplication(store,mail,internal)
    public=make_scoped_server(app,'public',public_port,proxy)
    private=make_scoped_server(app,'internal',internal_port)
    # Private service is deliberately within same container network namespace.
    # No ports are bound to 0.0.0.0.
    import signal
    t=threading.Thread(target=private.serve_forever,daemon=True);t.start()
    if provider_store is not None:
        def maintain():
            import time
            while True:
                time.sleep(60)
                try:provider_store.prune()
                except Exception:pass # private DB safety: no personal request data logged
        threading.Thread(target=maintain,daemon=True).start()
    try:public.serve_forever()
    finally:private.shutdown();private.server_close();public.server_close()
if __name__=="__main__":main()
