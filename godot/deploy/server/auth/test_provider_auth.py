"""No actual OAuth accounts, network, or provider credentials. All RSA keys fake."""
import json,secrets,tempfile,time,unittest,sqlite3,urllib.parse,threading,concurrent.futures
from pathlib import Path
from unittest.mock import patch
import jwt
from cryptography.hazmat.primitives.asymmetric import rsa
from provider_auth import *

WEB="111111-web.apps.googleusercontent.com"
ANDROID="111111-android.apps.googleusercontent.com"
OTHER="999999-other.apps.googleusercontent.com"
YANDEX="a"*32
CALLBACK="https://game-fixture.invalid/auth/yandex/callback"

class FakeYandex:
    def __init__(self):self.codes={};self.tokens={};self.calls=0
    def issue(self,url,subject="same-subject",client_id=None):
        u=urllib.parse.urlsplit(url);q=urllib.parse.parse_qs(u.query)
        assert f"{u.scheme}://{u.netloc}{u.path}"==YANDEX_AUTHORIZE
        assert q["response_type"]==["code"] and q["client_id"]==[YANDEX] and q["redirect_uri"]==[CALLBACK]
        assert q["code_challenge_method"]==["S256"] and q["force_confirm"]==["yes"]
        assert "code_verifier" not in q and "binding" not in q
        code=secrets.token_urlsafe(16)
        self.codes[code]=(q["code_challenge"][0],subject,client_id or YANDEX)
        return q["state"][0],code
    def exchange(self,code,client_id,verifier):
        self.calls+=1
        row=self.codes.pop(code,None)
        if not row or client_id!=YANDEX or row[0]!=pkce_challenge(verifier):raise Refused("fake PKCE")
        token=secrets.token_urlsafe(32);self.tokens[token]={"id":"1234","psuid":row[1],"client_id":row[2],"default_email":"same@fixture.invalid"}
        return {"token_type":"bearer","access_token":token,"expires_in":900,"refresh_token":"never-store-fixture"}
    def userinfo(self,access_token):return self.tokens[access_token]

class Tests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.key=rsa.generate_private_key(public_exponent=65537,key_size=2048)
        cls.badkey=rsa.generate_private_key(public_exponent=65537,key_size=2048)
        cls.jwk=json.loads(jwt.algorithms.RSAAlgorithm.to_jwk(cls.key.public_key()));cls.jwk.update(kid="fixture-kid",alg="RS256",use="sig")
    def setUp(self):
        guard=patch("provider_auth.urllib.request.build_opener",side_effect=AssertionError("real provider network disabled in tests"))
        guard.start();self.addCleanup(guard.stop)
        self.d=tempfile.TemporaryDirectory();self.root=Path(self.d.name)
        self.clock=[int(time.time())];self.secret=secrets.token_bytes(32)
        self.store=ProviderStore(self.root/"provider.sqlite",self.secret,clock=lambda:self.clock[0])
        self.keys=GoogleKeys(lambda:({"keys":[self.jwk]},120))
        self.google=GoogleVerifier(WEB,(ANDROID,),self.keys,enabled=True,clock=lambda:self.clock[0])
        self.fake=FakeYandex();self.yandex=YandexCodeVerifier(YANDEX,CALLBACK,self.fake,enabled=True)
        self.flow=ProviderFlow(self.store,self.google,self.yandex)
        self.count=0
    def tearDown(self):self.d.cleanup()
    def google_challenge(self):
        self.count+=1
        return self.flow.begin_google("fixture-source-"+str(self.count))
    def token(self,c,subject="same-subject",**claims):
        now=int(time.time())
        p={"iss":"https://accounts.google.com","aud":WEB,"azp":ANDROID,"sub":subject,"iat":now,"exp":now+300,"nonce":c["nonce"],"email":"same@fixture.invalid","email_verified":True}
        p.update(claims)
        return jwt.encode(p,self.key,algorithm="RS256",headers={"kid":"fixture-kid"})
    def finish(self,c,t=None):return self.flow.finish_google(c["challenge"],c["binding"],t or self.token(c))
    def yandex_begin(self):
        self.count+=1
        return self.flow.begin_yandex("fixture-source-"+str(self.count))
    def yandex_login(self,subject="same-subject",client_id=None):
        c=self.yandex_begin();state,code=self.fake.issue(c["authorization_url"],subject,client_id)
        self.flow.capture_yandex_callback(state,code)
        return c,self.flow.finish_yandex(c["challenge"],c["binding"])
    def db_rows(self,table):
        with sqlite3.connect(self.store.path) as con:return con.execute("SELECT COUNT(*) FROM "+table).fetchone()[0]
    def test_default_disabled_and_network_gates(self):
        f=ProviderFlow(self.store)
        with self.assertRaises(Disabled):f.begin_google("fixture")
        with self.assertRaises(Disabled):f.begin_yandex("fixture")
        with self.assertRaises(Disabled):GoogleHTTPSKeys()()
        with self.assertRaises(Disabled):YandexHTTPS().exchange("code",YANDEX,"x")
        with self.assertRaises(Disabled):YandexHTTPS().userinfo("token")
        with self.assertRaises(Disabled):YandexCodeVerifier.verify_native_sdk("jwt-or-bearer")
        g=GoogleVerifier(WEB,(ANDROID,),self.keys)
        with self.assertRaises(Disabled):ProviderFlow(self.store,g).begin_google("fixture")
        y=YandexCodeVerifier(YANDEX,CALLBACK,self.fake)
        with self.assertRaises(Disabled):ProviderFlow(self.store,None,y).begin_yandex("fixture")
    def test_reviewed_production_assembly_gates(self):
        f=build_reviewed_production_flow(self.store)
        with self.assertRaises(Disabled):f.begin_google("fixture")
        with self.assertRaises(Disabled):f.begin_yandex("fixture")
        with self.assertRaises(Disabled):build_reviewed_production_flow(self.store,{"SEAL_GOOGLE_AUTH_ENABLED":"1"})
        with self.assertRaises(Disabled):build_reviewed_production_flow(self.store,{"SEAL_YANDEX_NATIVE_SDK_ENABLED":"1","SEAL_PROVIDER_ALLOW_OUTBOUND":"1"})
        with self.assertRaises(Refused):build_reviewed_production_flow(self.store,{"SEAL_GOOGLE_AUTH_ENABLED":"1","SEAL_PROVIDER_ALLOW_OUTBOUND":"1","SEAL_GOOGLE_WEB_CLIENT_ID":WEB,"SEAL_GOOGLE_ANDROID_CLIENT_IDS":WEB})
        f=build_reviewed_production_flow(self.store,{"SEAL_GOOGLE_AUTH_ENABLED":"1","SEAL_PROVIDER_ALLOW_OUTBOUND":"1","SEAL_GOOGLE_WEB_CLIENT_ID":WEB,"SEAL_GOOGLE_ANDROID_CLIENT_IDS":ANDROID,"SEAL_YANDEX_BROWSER_CODE_ENABLED":"1","SEAL_YANDEX_CLIENT_ID":YANDEX,"SEAL_YANDEX_HTTPS_CALLBACK":CALLBACK})
        # Construction and challenge issuance do not perform actual network.
        self.assertIn("nonce",f.begin_google("fixture"))
        self.assertIn("authorization_url",f.begin_yandex("fixture"))
    def test_google_signed_stable_subject(self):
        c=self.google_challenge();aid,token=self.finish(c)
        self.assertEqual(self.store.introspect(token),(aid,"provider"))
        c2=self.google_challenge();aid2,t2=self.finish(c2,self.token(c2,email="changed-email@fixture.invalid",iss="accounts.google.com"))
        self.assertEqual(aid,aid2);self.assertNotEqual(token,t2);self.assertEqual(self.db_rows("provider_accounts"),1)
    def test_google_no_email_merge(self):
        c=self.google_challenge();aid,t=self.finish(c)
        c=self.google_challenge();aid2,t2=self.finish(c,self.token(c,subject="other-subject"))
        self.assertNotEqual(aid,aid2)
        _,(yid,yt)=self.yandex_login()
        self.assertNotIn(yid,(aid,aid2));self.assertEqual(self.db_rows("provider_accounts"),3)
    def test_wrong_audience_issuer_presenter(self):
        for fields in ({"aud":OTHER},{"aud":[WEB,OTHER]},{"iss":"https://accounts.fixture.invalid"},{"azp":OTHER},{"azp":[ANDROID]}):
            c=self.google_challenge()
            with self.assertRaises(Refused):self.finish(c,self.token(c,**fields))
        self.assertEqual(self.db_rows("provider_accounts"),0)
    def test_wrong_signature_and_header(self):
        for kind in ("key","algorithm","header","kid"):
            c=self.google_challenge();p=jwt.decode(self.token(c),options={"verify_signature":False})
            if kind=="key":t=jwt.encode(p,self.badkey,algorithm="RS256",headers={"kid":"fixture-kid"})
            elif kind=="algorithm":t=jwt.encode(p,"x"*32,algorithm="HS256",headers={"kid":"fixture-kid"})
            elif kind=="header":t=jwt.encode(p,self.key,algorithm="RS256",headers={"kid":"fixture-kid","jku":"https://fixture.invalid/jwks"})
            else:t=jwt.encode(p,self.key,algorithm="RS256",headers={"kid":"other-kid"})
            with self.assertRaises(Refused):self.finish(c,t)
        self.assertEqual(self.db_rows("provider_accounts"),0)
    def test_freshness_and_required_claims(self):
        now=int(time.time())
        for fields in ({"exp":now-1},{"iat":now+120},{"iat":now-120},{"exp":now+9000},{"nbf":now+100},{"sub":""},{"nonce":None}):
            c=self.google_challenge()
            with self.assertRaises(Refused):self.finish(c,self.token(c,**fields))
        c=self.google_challenge();p=jwt.decode(self.token(c),options={"verify_signature":False});p.pop("nonce")
        with self.assertRaises(Refused):self.finish(c,jwt.encode(p,self.key,algorithm="RS256",headers={"kid":"fixture-kid"}))
    def test_nonce_binding_and_replay(self):
        c=self.google_challenge();t=self.token(c)
        with self.assertRaises(Refused):self.flow.finish_google(c["challenge"],secrets.token_urlsafe(32),t)
        aid,_=self.finish(c,t)
        with self.assertRaises(Refused):self.finish(c,t)
        c2=self.google_challenge()
        with self.assertRaises(Refused):self.finish(c2,t)
        self.assertEqual(self.db_rows("provider_accounts"),1)
        self.assertEqual(self.db_rows("provider_sessions"),1)
    def test_challenge_expiry_and_logout(self):
        c=self.google_challenge();self.clock[0]+=CHALLENGE_TTL
        with self.assertRaises(Refused):self.finish(c)
        self.clock[0]-=CHALLENGE_TTL
        c=self.google_challenge();aid,t=self.finish(c)
        self.store.logout(t);self.assertIsNone(self.store.introspect(t))
        c=self.google_challenge();aid2,t2=self.finish(c);self.assertEqual(aid,aid2)
        self.clock[0]+=SESSION_TTL;self.assertIsNone(self.store.introspect(t2))
    def test_concurrent_replay_once(self):
        c=self.google_challenge();t=self.token(c)
        def attempt(_):
            try:return self.finish(c,t)
            except Refused:return None
        with concurrent.futures.ThreadPoolExecutor(max_workers=2) as pool:out=list(pool.map(attempt,range(2)))
        self.assertEqual(sum(x is not None for x in out),1)
    def test_yandex_state_pkce_binding_and_stable_subject(self):
        c=self.yandex_begin();state,code=self.fake.issue(c["authorization_url"])
        self.assertNotIn(c["binding"],c["authorization_url"])
        with self.assertRaises(Pending):self.flow.finish_yandex(c["challenge"],c["binding"])
        with self.assertRaises(Refused):self.flow.capture_yandex_callback(secrets.token_urlsafe(32),code)
        self.flow.capture_yandex_callback(state,code)
        with self.assertRaises(Refused):self.flow.capture_yandex_callback(state,code)
        with self.assertRaises(Refused):self.flow.finish_yandex(c["challenge"],secrets.token_urlsafe(32))
        self.assertEqual(self.fake.calls,0)
        aid,t=self.flow.finish_yandex(c["challenge"],c["binding"])
        self.assertEqual(self.store.introspect(t),(aid,"provider"));self.assertEqual(self.fake.calls,1)
        with self.assertRaises(Refused):self.flow.finish_yandex(c["challenge"],c["binding"])
        with self.assertRaises(Refused):self.flow.capture_yandex_callback(state,code)
        _,(aid2,t2)=self.yandex_login();self.assertEqual(aid,aid2);self.assertNotEqual(t,t2)
    def test_yandex_wrong_client_and_cross_transaction(self):
        c=self.yandex_begin();state,code=self.fake.issue(c["authorization_url"],client_id="b"*32)
        self.flow.capture_yandex_callback(state,code)
        with self.assertRaises(Refused):self.flow.finish_yandex(c["challenge"],c["binding"])
        c1=self.yandex_begin();c2=self.yandex_begin();s1,code1=self.fake.issue(c1["authorization_url"]);s2,code2=self.fake.issue(c2["authorization_url"])
        # Backend state of transaction 1 submitted with code from transaction 2;
        # fake OAuth server rejects exchange because server-held verifier differs.
        self.flow.capture_yandex_callback(s1,code2)
        with self.assertRaises(Refused):self.flow.finish_yandex(c1["challenge"],c1["binding"])
        self.assertEqual(self.db_rows("provider_accounts"),0)
    def test_yandex_callback_expiry(self):
        c=self.yandex_begin();state,code=self.fake.issue(c["authorization_url"])
        self.clock[0]+=CHALLENGE_TTL
        with self.assertRaises(Refused):self.flow.capture_yandex_callback(state,code)
        with self.assertRaises(Refused):self.flow.finish_yandex(c["challenge"],c["binding"])
    def test_callback_code_pruned(self):
        c=self.yandex_begin();state,code=self.fake.issue(c["authorization_url"])
        self.flow.capture_yandex_callback(state,code)
        self.assertIn(code.encode(),self.store.path.read_bytes())
        self.clock[0]+=CHALLENGE_TTL;self.store.prune()
        self.assertEqual(self.db_rows("provider_callbacks"),0)
        self.assertNotIn(code.encode(),self.store.path.read_bytes())
    def test_no_client_account_id_field(self):
        c=self.google_challenge()
        with self.assertRaises(TypeError):self.flow.finish_google(c["challenge"],c["binding"],self.token(c),account_id="a"*64)
        self.assertEqual(self.db_rows("provider_accounts"),0)
    def test_provider_separation(self):
        c=self.google_challenge();y=self.yandex_begin()
        with self.assertRaises(Refused):self.flow.finish_yandex(c["challenge"],c["binding"])
        with self.assertRaises(Refused):self.flow.finish_google(y["challenge"],y["binding"],self.token(c))
        self.assertEqual(self.db_rows("provider_accounts"),0)
    def test_rate_and_no_account_before_proof(self):
        for i in range(8):self.flow.begin_google("same-fixture-source")
        with self.assertRaises(Refused):self.flow.begin_google("same-fixture-source")
        self.assertEqual(self.db_rows("provider_accounts"),0)
    def test_private_db_no_raw_subject_email_token(self):
        c=self.google_challenge();aid,t=self.finish(c)
        _,(yid,yt)=self.yandex_login("sensitive-fake-subject")
        raw=self.store.path.read_bytes()
        for v in ("same-subject","same@fixture.invalid","sensitive-fake-subject",t,yt,"never-store-fixture"):
            self.assertNotIn(v.encode(),raw)
        self.assertEqual(self.store.path.stat().st_mode&0o777,0o600)
        # Reopen using same private key: subject mapping remains stable.
        self.store=ProviderStore(self.store.path,self.secret)
        self.flow=ProviderFlow(self.store,self.google,self.yandex)
        c=self.google_challenge();aid2,_=self.finish(c);self.assertEqual(aid,aid2)
    def test_jwk_cache_wrong_endpoint_and_duplicates(self):
        with self.assertRaises(Refused):fixed_https_json("https://fixture.invalid")
        keys=GoogleKeys(lambda:({"keys":[self.jwk,self.jwk]},120))
        with self.assertRaises(Refused):keys.get("fixture-kid")
        clock=[100.];count=[0]
        def fetch():count[0]+=1;return {"keys":[self.jwk]},60
        keys=GoogleKeys(fetch,clock=lambda:clock[0]);keys.get("fixture-kid");keys.get("fixture-kid")
        self.assertEqual(count[0],1)
        with self.assertRaises(Refused):keys.get("unknown")
        self.assertEqual(count[0],1);clock[0]+=61;keys.get("fixture-kid");self.assertEqual(count[0],2)

if __name__=="__main__":unittest.main()
