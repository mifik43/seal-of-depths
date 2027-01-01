from io import BytesIO
import tempfile,unittest,json
from pathlib import Path
from email_identity import IdentityStore
from auth_wsgi import AuthApplication
class Tests(unittest.TestCase):
 def setUp(self):
  self.tmp=tempfile.TemporaryDirectory();self.mail=[]
  self.store=IdentityStore(Path(self.tmp.name)/'identity.sqlite',b'k'*32)
  self.app=AuthApplication(self.store,lambda email,code:self.mail.append((email,code)), 'a'*64)
 def tearDown(self):self.tmp.cleanup()
 def call(self,path,data,secret=False,method='POST',query='',source='127.0.0.1'):
  body=json.dumps(data).encode()
  env={'PATH_INFO':path,'REQUEST_METHOD':method,'CONTENT_LENGTH':str(len(body)),'CONTENT_TYPE':'application/json','wsgi.input':BytesIO(body),'QUERY_STRING':query,'REMOTE_ADDR':source}
  if secret:env['HTTP_X_SEAL_INTERNAL']='a'*64
  observed={}
  def start(status,headers):observed['status']=int(status.split()[0]);observed['headers']=dict(headers)
  observed['body']=json.loads(b''.join(self.app(env,start)))
  self.assertEqual(observed['headers']['Cache-Control'],'no-store')
  return observed
 def login(self,email):
  r=self.call('/v1/email/start',{'email':email});self.assertEqual(r['status'],202)
  challenge=r['body']['challenge'];code=self.mail[-1][1]
  r=self.call('/v1/email/verify',{'challenge':challenge,'code':code});self.assertEqual(r['status'],200)
  self.assertNotIn('account_id',r['body'])
  return r['body']['token']
 def test_full_flow(self):
  t=self.login('tester@example.org');self.assertEqual(self.call('/internal/session',{'token':t})['status'],404)
  self.assertEqual(self.call('/internal/session',{'token':t},secret=True)['status'],200)
  self.assertEqual(self.call('/v1/logout',{'token':t})['status'],200)
  self.assertEqual(self.call('/internal/session',{'token':t},secret=True)['status'],401)
 def test_same_email_id_and_separate_accounts(self):
  tokens=[self.login(e) for e in ('a@example.org','b@example.org','a@example.org')]
  ids=[self.call('/internal/session',{'token':t},secret=True)['body']['account_id'] for t in tokens]
  self.assertEqual(ids[0],ids[2]);self.assertNotEqual(ids[0],ids[1])
 def test_no_client_identity_trusting(self):
  self.assertEqual(self.call('/v1/email/verify',{'account_id':'a'*64,'challenge':'x','code':'12345678'})['status'],400)
  self.assertEqual(self.call('/internal/link',{'account_id':'a'*64,'challenge':'x','code':'12345678'})['status'],404)
 def test_legacy_link_and_conflict(self):
  r=self.call('/v1/email/start',{'email':'a@example.org'})
  data={'account_id':'b'*64,'challenge':r['body']['challenge'],'code':self.mail[-1][1]}
  r=self.call('/internal/link',data,secret=True);self.assertEqual(r['body']['account_id'],'b'*64)
  self.assertEqual(self.call('/internal/link',data,secret=True)['status'],401)
 def test_method_query_bad_body(self):
  self.assertEqual(self.call('/v1/email/start',{'email':'a@example.org'},method='GET')['status'],405)
  self.assertEqual(self.call('/v1/email/start',{'email':'a@example.org'},query='token=secret')['status'],400)
  self.assertEqual(self.call('/v1/email/start',{'email':'x'*5000})['status'],400)
 def test_generic_rate(self):
  results=[self.call('/v1/email/start',{'email':'a@example.org'}) for _ in range(4)]
  self.assertEqual(len(self.mail),3)
  for r in results:
   self.assertEqual(r['status'],202);self.assertEqual(set(r['body']),{'status','challenge'});self.assertEqual(len(r['body']['challenge']),32)
if __name__=='__main__':unittest.main()
