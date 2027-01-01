"""Private identity candidate. No listener, no integration with email or game.
Production outbound requests are separately disabled; tests use synthetic RSA
keys and fake OAuth transport. Native Yandex LoginSDK bearer/JWT is not accepted.
"""
from __future__ import annotations
import base64,hashlib,hmac,json,os,re,secrets,sqlite3,ssl,stat,threading,time
import urllib.parse,urllib.request,urllib.error
from dataclasses import dataclass
from pathlib import Path
from typing import Callable,Protocol
import jwt

HEX64=re.compile(r"^[0-9a-f]{64}$")
SAFE64=re.compile(r"^[A-Za-z0-9_-]{43}$")
GOOGLE_ID=re.compile(r"^[A-Za-z0-9_-]{5,160}\.apps\.googleusercontent\.com$")
YANDEX_ID=re.compile(r"^[A-Za-z0-9_-]{16,128}$")
GOOGLE_JWKS="https://www.googleapis.com/oauth2/v3/certs"
YANDEX_AUTHORIZE="https://oauth.yandex.ru/authorize"
YANDEX_TOKEN="https://oauth.yandex.ru/token"
YANDEX_USERINFO="https://login.yandex.ru/info?format=json"
CHALLENGE_TTL=300
SESSION_TTL=30*24*3600
MAX_PROOF=8192
MAX_ACCOUNTS=256

class Refused(ValueError):pass
class Disabled(Refused):pass
class Pending(Refused):pass

def sha(s):return hashlib.sha256(s.encode("ascii")).hexdigest()
def b64(data):return base64.urlsafe_b64encode(data).rstrip(b"=").decode("ascii")
def pkce_challenge(verifier):return b64(hashlib.sha256(verifier.encode("ascii")).digest())
def valid_string(v,limit=255):return type(v) is str and 0<len(v)<=limit and all(32<=ord(c)<127 for c in v)
def safe64(v):return isinstance(v,str) and SAFE64.fullmatch(v) is not None
def valid_int(v):return type(v) is int
def uniq_json(raw):
    def pairs(xs):
        result={}
        for k,v in xs:
            if k in result:raise Refused("duplicate field")
            result[k]=v
        return result
    return json.loads(raw,object_pairs_hook=pairs)

class NoRedirect(urllib.request.HTTPRedirectHandler):
    def redirect_request(self,*_):raise Refused("redirect not allowed")

def fixed_https_json(endpoint,*,body=None,headers=None):
    """Fixed official provider endpoints, verified TLS, no redirects.
    Never called in the synthetic tests. No token in URL.
    """
    if endpoint not in (GOOGLE_JWKS,YANDEX_TOKEN,YANDEX_USERINFO):raise Refused("endpoint")
    req=urllib.request.Request(endpoint,data=body,headers=dict(headers or {}),method="POST" if body is not None else "GET")
    opener=urllib.request.build_opener(urllib.request.ProxyHandler({}),NoRedirect(),urllib.request.HTTPSHandler(context=ssl.create_default_context()))
    try:
        with opener.open(req,timeout=4) as response:
            if response.status!=200 or response.headers.get_content_type()!="application/json":raise Refused("provider response")
            raw=response.read(65537)
            if len(raw)>65536:raise Refused("response budget")
            data=uniq_json(raw)
            if type(data) is not dict:raise Refused("provider response")
            return data,dict(response.headers)
    except (OSError,ValueError,TypeError,urllib.error.URLError):raise Refused("provider unavailable") from None

class GoogleHTTPSKeys:
    def __init__(self,enabled=False):self.enabled=enabled is True
    def __call__(self):
        if not self.enabled:raise Disabled("Google network disabled")
        data,h=fixed_https_json(GOOGLE_JWKS)
        m=re.search(r"(?:^|,)\s*max-age=(\d+)",h.get("Cache-Control",h.get("cache-control","")))
        return data,int(m.group(1)) if m else 60

class GoogleKeys:
    """Fixed trusted fetcher, bounded cache. No token-controlled key source."""
    def __init__(self,fetch,clock=time.monotonic):
        self.fetch=fetch;self.clock=clock;self.cache={};self.expiry=0.;self.last_attempt=-1e30;self.lock=threading.Lock()
    def get(self,kid):
        with self.lock:
            now=self.clock()
            if now<self.expiry and kid in self.cache:return self.cache[kid]
            if now-self.last_attempt<30:raise Refused("key unavailable")
            self.last_attempt=now
            payload,age=self.fetch()
            if type(payload)!=dict or type(payload.get("keys"))!=list or not 1<=len(payload["keys"])<=16 or not valid_int(age) or age<0:raise Refused("key response")
            keys={}
            for item in payload["keys"]:
                if type(item)!=dict or item.get("kty")!="RSA" or item.get("alg","RS256")!="RS256" or item.get("use","sig")!="sig" or not valid_string(item.get("kid"),128):raise Refused("key response")
                if item["kid"] in keys:raise Refused("duplicate key")
                try:key=jwt.algorithms.RSAAlgorithm.from_jwk(item)
                except (ValueError,TypeError,jwt.PyJWTError):raise Refused("invalid key") from None
                if key.key_size<2048:raise Refused("weak key")
                keys[item["kid"]]=key
            self.cache=keys;self.expiry=now+min(age,3600)
            if kid not in keys:raise Refused("key unavailable")
            return keys[kid]

@dataclass(frozen=True)
class _Verified:
    provider:str
    audience:str
    subject:str
    proof_key:str
    nonce:str|None=None

class GoogleVerifier:
    def __init__(self,web_client_id,allowed_android_clients,keys,*,enabled=False,clock=time.time):
        self.enabled=enabled is True
        if not isinstance(web_client_id,str) or not GOOGLE_ID.fullmatch(web_client_id) or not allowed_android_clients or any(not isinstance(x,str) or not GOOGLE_ID.fullmatch(x) for x in allowed_android_clients):raise Refused("configured Google web and Android OAuth IDs required")
        self.audience=web_client_id;self.azp=set(allowed_android_clients);self.keys=keys;self.clock=clock
    def verify(self,token,created):
        if not self.enabled:raise Disabled("Google disabled")
        if not valid_string(token,MAX_PROOF) or token.count(".")!=2:raise Refused("proof")
        try:
            headpart,payloadpart,sigpart=token.split(".")
            def decode(segment):
                if not re.fullmatch(r"[A-Za-z0-9_-]+",segment):raise Refused("compact JWT")
                return base64.urlsafe_b64decode(segment+"="*(-len(segment)%4))
            header=uniq_json(decode(headpart))
            if type(header) is not dict or set(header)-{"kid","alg","typ"} or header.get("alg")!="RS256" or header.get("typ","JWT")!="JWT" or not valid_string(header.get("kid"),128):raise Refused("header")
            if type(uniq_json(decode(payloadpart))) is not dict:raise Refused("claims")
            key=self.keys.get(header["kid"])
            claims=jwt.decode(token,key,algorithms=["RS256"],audience=self.audience,issuer=["accounts.google.com","https://accounts.google.com"],options={"require":["exp","iat","aud","iss","sub","nonce"],"strict_aud":True})
        except (ValueError,TypeError,KeyError,UnicodeError,jwt.PyJWTError):raise Refused("invalid Google ID token") from None
        now=int(self.clock())
        if claims.get("aud")!=self.audience or claims.get("iss") not in ("accounts.google.com","https://accounts.google.com"):raise Refused("audience")
        if "azp" in claims and (type(claims["azp"]) is not str or claims["azp"] not in (self.azp|{self.audience})):raise Refused("presenter")
        if not valid_int(claims["iat"]) or not valid_int(claims["exp"]) or not created-30<=claims["iat"]<=now or not now<claims["exp"]<=claims["iat"]+7200:raise Refused("freshness")
        if "nbf" in claims and (not valid_int(claims["nbf"]) or claims["nbf"]>now):raise Refused("freshness")
        if not valid_string(claims["sub"],255) or not safe64(claims["nonce"]):raise Refused("subject/nonce")
        # No email, display name, image, account ID, or email_verified identity mapping.
        return _Verified("google",self.audience,claims["sub"],sha(token),claims["nonce"])

class YandexTransport(Protocol):
    def exchange(self,code,client_id,verifier)->dict:...
    def userinfo(self,access_token)->dict:...

class YandexHTTPS:
    def __init__(self,enabled=False):self.enabled=enabled is True
    def exchange(self,code,client_id,verifier):
        if not self.enabled:raise Disabled("Yandex network disabled")
        data=urllib.parse.urlencode({"grant_type":"authorization_code","code":code,"client_id":client_id,"code_verifier":verifier}).encode("ascii")
        content,_=fixed_https_json(YANDEX_TOKEN,body=data,headers={"Content-Type":"application/x-www-form-urlencoded","Accept":"application/json"})
        return content
    def userinfo(self,access_token):
        if not self.enabled:raise Disabled("Yandex network disabled")
        if not valid_string(access_token,MAX_PROOF):raise Refused("token")
        content,_=fixed_https_json(YANDEX_USERINFO,headers={"Authorization":"OAuth "+access_token,"Accept":"application/json"})
        return content

class YandexCodeVerifier:
    """Official browser authorization-code callback + state + PKCE, not LoginSDK."""
    def __init__(self,client_id,redirect_uri,transport,*,enabled=False):
        if not isinstance(client_id,str) or not YANDEX_ID.fullmatch(client_id):raise Refused("configured Yandex OAuth client ID required")
        url=urllib.parse.urlsplit(redirect_uri)
        if url.scheme!="https" or not url.netloc or not url.path.startswith("/") or url.username or url.password or url.fragment or url.query:raise Refused("exact HTTPS callback required")
        self.audience=client_id;self.redirect=redirect_uri;self.transport=transport;self.enabled=enabled is True
    def authorization_url(self,state,verifier):
        if not self.enabled:raise Disabled("Yandex code flow disabled")
        return YANDEX_AUTHORIZE+"?"+urllib.parse.urlencode({"response_type":"code","client_id":self.audience,"redirect_uri":self.redirect,"state":state,"code_challenge":pkce_challenge(verifier),"code_challenge_method":"S256","force_confirm":"yes"})
    def verify_code(self,code,verifier):
        if not self.enabled:raise Disabled("Yandex code flow disabled")
        if not valid_string(code,512) or not re.fullmatch(r"[A-Za-z0-9._~-]+",code) or not re.fullmatch(r"[A-Za-z0-9_-]{43,128}",verifier):raise Refused("code/verifier")
        response=self.transport.exchange(code,self.audience,verifier)
        if type(response) is not dict or type(response.get("token_type")) is not str or response["token_type"].lower()!="bearer" or not valid_string(response.get("access_token"),MAX_PROOF) or not valid_int(response.get("expires_in")) or response["expires_in"]<=0:raise Refused("code exchange")
        info=self.transport.userinfo(response["access_token"])
        if type(info) is not dict or info.get("client_id")!=self.audience:raise Refused("Yandex client-id mismatch")
        if not valid_string(info.get("id"),255) or not valid_string(info.get("psuid"),255):raise Refused("Yandex subject")
        return _Verified("yandex",self.audience,info["psuid"],sha(code))
    @staticmethod
    def verify_native_sdk(_token):
        raise Disabled("Yandex native SDK bearer/JWT cannot prove server nonce")

class ProviderStore:
    """Private provider tables; stable subject map, no email matching. Shared database integration checks ID/session namespace collisions."""
    def __init__(self,path,key,clock=time.time):
        if type(key) is not bytes or len(key)<32:raise Refused("private HMAC material")
        self.path=Path(path);self.key=key;self.clock=clock
        self.path.parent.mkdir(parents=True,exist_ok=True,mode=0o700)
        info=self.path.parent.lstat()
        if not stat.S_ISDIR(info.st_mode) or info.st_mode&0o077:raise Refused("private database directory")
        try:fd=os.open(self.path,os.O_WRONLY|os.O_CREAT|os.O_EXCL|os.O_NOFOLLOW,0o600);os.close(fd)
        except FileExistsError:pass
        info=self.path.lstat()
        if not stat.S_ISREG(info.st_mode) or info.st_mode&0o077:raise Refused("private database file")
        with self._connect() as con:
            con.executescript("""
            CREATE TABLE IF NOT EXISTS provider_challenges(id TEXT PRIMARY KEY,provider TEXT NOT NULL,proof TEXT NOT NULL,binding TEXT NOT NULL,verifier TEXT NOT NULL,created INTEGER NOT NULL,expires INTEGER NOT NULL,used INTEGER NOT NULL DEFAULT 0);
            CREATE TABLE IF NOT EXISTS provider_callbacks(challenge TEXT PRIMARY KEY REFERENCES provider_challenges(id) ON DELETE CASCADE,code TEXT NOT NULL,received INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS provider_limits(source TEXT NOT NULL,created INTEGER NOT NULL);
            CREATE INDEX IF NOT EXISTS provider_limit_time ON provider_limits(created);
            CREATE TABLE IF NOT EXISTS provider_accounts(id TEXT PRIMARY KEY,provider TEXT NOT NULL,audience_key TEXT NOT NULL,subject_key TEXT NOT NULL,created INTEGER NOT NULL,UNIQUE(provider,audience_key,subject_key));
            CREATE TABLE IF NOT EXISTS provider_proofs(digest TEXT PRIMARY KEY,expires INTEGER NOT NULL);
            CREATE TABLE IF NOT EXISTS provider_sessions(digest TEXT PRIMARY KEY,account_id TEXT NOT NULL REFERENCES provider_accounts(id),expires INTEGER NOT NULL);
            """)
        self.prune()
    def _connect(self):
        con=sqlite3.connect(self.path,timeout=5,isolation_level=None)
        con.execute("PRAGMA foreign_keys=ON");con.execute("PRAGMA busy_timeout=5000");con.execute("PRAGMA secure_delete=ON")
        return con
    def _h(self,*values):return hmac.new(self.key,"\0".join(values).encode("utf-8"),hashlib.sha256).hexdigest()
    def prune(self):
        now=int(self.clock())
        with self._connect() as con:
            con.execute("DELETE FROM provider_limits WHERE created<=?",(now-600,))
            con.execute("DELETE FROM provider_challenges WHERE expires<=?",(now,))
            con.execute("DELETE FROM provider_proofs WHERE expires<=?",(now,))
            con.execute("DELETE FROM provider_sessions WHERE expires<=?",(now,))
    def issue(self,provider,source,proof,binding,verifier=""):
        if provider not in ("google","yandex") or not valid_string(source,128) or not safe64(proof) or not safe64(binding):raise Refused("challenge")
        now=int(self.clock());challenge=secrets.token_urlsafe(32);source_key=self._h("source",source)
        with self._connect() as con:
            con.execute("BEGIN IMMEDIATE")
            con.execute("DELETE FROM provider_limits WHERE created<=?",(now-600,))
            con.execute("DELETE FROM provider_challenges WHERE expires<=?",(now,))
            con.execute("DELETE FROM provider_proofs WHERE expires<=?",(now,))
            con.execute("DELETE FROM provider_sessions WHERE expires<=?",(now,))
            if con.execute("SELECT COUNT(*) FROM provider_limits WHERE source=?",(source_key,)).fetchone()[0]>=8 or con.execute("SELECT COUNT(*) FROM provider_limits WHERE created>?",(now-60,)).fetchone()[0]>=30:
                con.rollback();raise Refused("challenge budget")
            con.execute("INSERT INTO provider_limits VALUES(?,?)",(source_key,now))
            con.execute("INSERT INTO provider_challenges VALUES(?,?,?,?,?,?,?,0)",(challenge,provider,self._h("proof",proof),self._h("binding",binding),verifier,now,now+CHALLENGE_TTL))
            con.commit()
        return challenge
    def capture_yandex(self,state,code):
        if not safe64(state) or not valid_string(code,512) or not re.fullmatch(r"[A-Za-z0-9._~-]+",code):raise Refused("callback")
        now=int(self.clock())
        with self._connect() as con:
            con.execute("BEGIN IMMEDIATE")
            row=con.execute("SELECT id FROM provider_challenges WHERE provider='yandex' AND proof=? AND expires>? AND used=0",(self._h("proof",state),now)).fetchone()
            if not row or con.execute("SELECT 1 FROM provider_callbacks WHERE challenge=?",(row[0],)).fetchone():
                con.rollback();raise Refused("state or callback replay")
            con.execute("INSERT INTO provider_callbacks VALUES(?,?,?)",(row[0],code,now));con.commit()
    def consume(self,provider,challenge,binding):
        if not safe64(challenge) or not safe64(binding):raise Refused("challenge")
        now=int(self.clock())
        with self._connect() as con:
            con.execute("BEGIN IMMEDIATE")
            row=con.execute("SELECT provider,proof,binding,verifier,created,expires,used FROM provider_challenges WHERE id=?",(challenge,)).fetchone()
            if not row or row[0]!=provider or row[5]<=now or row[6] or not hmac.compare_digest(row[2],self._h("binding",binding)):
                con.rollback();raise Refused("challenge")
            code=""
            if provider=="yandex":
                callback=con.execute("SELECT code FROM provider_callbacks WHERE challenge=?",(challenge,)).fetchone()
                if not callback:con.rollback();raise Pending("awaiting provider callback")
                code=callback[0];con.execute("DELETE FROM provider_callbacks WHERE challenge=?",(challenge,))
            con.execute("UPDATE provider_challenges SET used=1,verifier='' WHERE id=?",(challenge,));con.commit()
            return row[1],row[3],row[4],code
    def match_nonce(self,proof_hash,nonce):return safe64(nonce) and hmac.compare_digest(proof_hash,self._h("proof",nonce))
    def _complete(self,p):
        if p.provider not in ("google","yandex") or not valid_string(p.audience,255) or not valid_string(p.subject,255) or not HEX64.fullmatch(p.proof_key):raise Refused("provider proof")
        aud=self._h("audience",p.provider,p.audience);subject=self._h("subject",p.provider,p.audience,p.subject);proof=self._h("used",p.provider,p.proof_key)
        now=int(self.clock());token=secrets.token_hex(32)
        with self._connect() as con:
            con.execute("BEGIN IMMEDIATE")
            if con.execute("SELECT 1 FROM provider_proofs WHERE digest=?",(proof,)).fetchone():con.rollback();raise Refused("provider proof replay")
            con.execute("INSERT INTO provider_proofs VALUES(?,?)",(proof,now+7200))
            row=con.execute("SELECT id FROM provider_accounts WHERE provider=? AND audience_key=? AND subject_key=?",(p.provider,aud,subject)).fetchone()
            has_email=con.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='identities'").fetchone()
            if has_email and con.execute("SELECT 1 FROM sessions WHERE digest=?",(sha(token),)).fetchone():
                con.commit();raise Refused("session collision")
            if row:
                aid=row[0]
                if has_email and con.execute("SELECT 1 FROM identities WHERE id=?",(aid,)).fetchone():
                    con.commit();raise Refused("ID collision")
            else:
                if con.execute("SELECT COUNT(*) FROM provider_accounts").fetchone()[0]>=MAX_ACCOUNTS:con.commit();raise Refused("account budget")
                aid=secrets.token_hex(32)
                if con.execute("SELECT 1 FROM provider_accounts WHERE id=?",(aid,)).fetchone() or (has_email and con.execute("SELECT 1 FROM identities WHERE id=?",(aid,)).fetchone()):con.commit();raise Refused("ID collision")
                con.execute("INSERT INTO provider_accounts VALUES(?,?,?,?,?)",(aid,p.provider,aud,subject,now))
            con.execute("INSERT INTO provider_sessions VALUES(?,?,?)",(sha(token),aid,now+SESSION_TTL));con.commit()
        return aid,token
    def introspect_detail(self,token):
        if not isinstance(token,str) or not HEX64.fullmatch(token):return None
        with self._connect() as con:
            row=con.execute("SELECT provider_sessions.account_id,provider_accounts.provider FROM provider_sessions JOIN provider_accounts ON provider_accounts.id=provider_sessions.account_id WHERE provider_sessions.digest=? AND provider_sessions.expires>?",(sha(token),int(self.clock()))).fetchone()
            has_email=con.execute("SELECT 1 FROM sqlite_master WHERE type='table' AND name='identities'").fetchone()
            if row and has_email:
                if con.execute("SELECT 1 FROM identities WHERE id=?",(row[0],)).fetchone():return None
                if con.execute("SELECT 1 FROM sessions WHERE digest=?",(sha(token),)).fetchone():return None
        return tuple(row) if row else None
    def introspect(self,token):
        row=self.introspect_detail(token)
        return (row[0],"provider") if row else None
    def logout(self,token):
        if isinstance(token,str) and HEX64.fullmatch(token):
            with self._connect() as con:con.execute("DELETE FROM provider_sessions WHERE digest=?",(sha(token),))

class ProviderFlow:
    """Only these methods may be exposed by a future reviewed HTTPS adapter.
    No listeners or routes here; default all provider paths disabled.
    """
    def __init__(self,store,google=None,yandex=None):
        self.store=store;self.google=google;self.yandex=yandex
    def begin_google(self,source):
        if not self.google or not self.google.enabled:raise Disabled("Google disabled")
        nonce=secrets.token_urlsafe(32);binding=secrets.token_urlsafe(32)
        challenge=self.store.issue("google",source,nonce,binding)
        return {"challenge":challenge,"nonce":nonce,"binding":binding}
    def finish_google(self,challenge,binding,id_token):
        if not self.google or not self.google.enabled:raise Disabled("Google disabled")
        ph,_,created,_=self.store.consume("google",challenge,binding)
        p=self.google.verify(id_token,created)
        if p.provider!="google" or p.audience!=self.google.audience or p.nonce is None or not self.store.match_nonce(ph,p.nonce):raise Refused("nonce")
        return self.store._complete(p)
    def begin_yandex(self,source):
        if not self.yandex or not self.yandex.enabled:raise Disabled("Yandex code flow disabled")
        state=secrets.token_urlsafe(32);binding=secrets.token_urlsafe(32);verifier=secrets.token_urlsafe(64)
        challenge=self.store.issue("yandex",source,state,binding,verifier)
        return {"challenge":challenge,"binding":binding,"authorization_url":self.yandex.authorization_url(state,verifier)}
    def capture_yandex_callback(self,state,code):
        # Future exact HTTPS callback route receives these from provider redirect.
        # It never returns a game token or stores provider access/refresh tokens.
        if not self.yandex or not self.yandex.enabled:raise Disabled("Yandex code flow disabled")
        self.store.capture_yandex(state,code)
    def finish_yandex(self,challenge,binding):
        # Device uses app-only binding. It receives no callback code.
        if not self.yandex or not self.yandex.enabled:raise Disabled("Yandex code flow disabled")
        _,verifier,_,code=self.store.consume("yandex",challenge,binding)
        p=self.yandex.verify_code(code,verifier)
        if p.provider!="yandex" or p.audience!=self.yandex.audience:raise Refused("audience")
        return self.store._complete(p)

def build_reviewed_production_flow(store,config=None):
    """Optional future assembly: no provider enabled by default, no implicit
    network use. This function merely constructs validators; it does not fetch
    keys, authorize accounts, register clients or call external providers.
    """
    cfg={} if config is None else dict(config)
    def flag(name):
        value=cfg.get(name,"0")
        if value not in ("0","1"):raise Refused("invalid feature gate")
        return value=="1"
    if flag("SEAL_YANDEX_NATIVE_SDK_ENABLED"):
        raise Disabled("Yandex native SDK direct proof not allowed")
    google_on=flag("SEAL_GOOGLE_AUTH_ENABLED")
    yandex_on=flag("SEAL_YANDEX_BROWSER_CODE_ENABLED")
    outbound=flag("SEAL_PROVIDER_ALLOW_OUTBOUND")
    if (google_on or yandex_on) and not outbound:
        raise Disabled("explicit outbound review gate required")
    g=y=None
    if google_on:
        web=cfg.get("SEAL_GOOGLE_WEB_CLIENT_ID","")
        android=tuple(sorted(set(filter(None,cfg.get("SEAL_GOOGLE_ANDROID_CLIENT_IDS","").split(",")))))
        if web in android:raise Refused("web and Android clients must be separately configured")
        g=GoogleVerifier(web,android,GoogleKeys(GoogleHTTPSKeys(enabled=True)),enabled=True)
    if yandex_on:
        y=YandexCodeVerifier(cfg.get("SEAL_YANDEX_CLIENT_ID",""),cfg.get("SEAL_YANDEX_HTTPS_CALLBACK",""),YandexHTTPS(enabled=True),enabled=True)
    return ProviderFlow(store,g,y)
