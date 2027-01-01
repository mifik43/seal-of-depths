import os,tempfile,unittest,io,json,secrets
from pathlib import Path
from auth_wsgi import AuthApplication
from auth_service import ScopedApplication,private_secret
from email_identity import IdentityStore,TTL

class ScopeTests(unittest.TestCase):
 def setUp(self):
  self.tmp=tempfile.TemporaryDirectory();self.root=Path(self.tmp.name)
  self.key=secrets.token_hex(32);self.proxy=secrets.token_hex(32)
  self.clock=[1000];self.store=IdentityStore(self.root/'identity.db',secrets.token_bytes(32),clock=lambda:self.clock[0]);self.out={}
  self.app=AuthApplication(self.store,self.out.__setitem__,self.key)
  self.pub=ScopedApplication(self.app,'public',self.proxy);self.private=ScopedApplication(self.app,'internal')
 def tearDown(self):self.tmp.cleanup()
 def call(self,application,path,payload,**kwargs):
  body=payload if isinstance(payload,bytes) else json.dumps(payload).encode();status=[]
  env=dict(PATH_INFO=path,REQUEST_METHOD='POST',QUERY_STRING='',REMOTE_ADDR='127.0.0.1',CONTENT_TYPE='application/json',CONTENT_LENGTH=str(len(body)),**{'wsgi.input':io.BytesIO(body)})
  env.update(kwargs)
  resp=application(env,lambda code,headers:status.append(code))
  return status[0],json.loads(b''.join(resp))
 def test_scoped_absence(self):
  self.assertTrue(self.call(self.pub,'/internal/link',{},HTTP_X_SEAL_PROXY=self.proxy,HTTP_X_SEAL_INTERNAL=self.key)[0].startswith('404'))
  self.assertTrue(self.call(self.private,'/v1/email/start',{},HTTP_X_SEAL_INTERNAL=self.key)[0].startswith('404'))
 def test_proxy_proof(self):
  payload={'email':'source@fixture.invalid'}
  self.assertTrue(self.call(self.pub,'/v1/email/start',payload,HTTP_X_SEAL_SOURCE_IP='192.0.2.1')[0].startswith('404'))
  self.assertTrue(self.call(self.pub,'/v1/email/start',payload,REMOTE_ADDR='192.0.2.99',HTTP_X_SEAL_PROXY=self.proxy,HTTP_X_SEAL_SOURCE_IP='192.0.2.1')[0].startswith('404'))
  self.assertTrue(self.call(self.pub,'/v1/email/start',payload,HTTP_X_SEAL_PROXY=self.proxy,HTTP_X_SEAL_SOURCE_IP='bad')[0].startswith('400'))
 def test_forwarded_header_not_used(self):
  for i in range(6):
   email=f'test{i}@fixture.invalid'
   self.assertTrue(self.call(self.pub,'/v1/email/start',{'email':email},HTTP_X_SEAL_PROXY=self.proxy,HTTP_X_SEAL_SOURCE_IP='192.0.2.1',HTTP_X_FORWARDED_FOR=f'198.51.100.{i}')[0].startswith('202'))
  self.assertEqual(len(self.out),5)
 def test_duplicate_field(self):
  result=self.call(self.pub,'/v1/email/start',b'{"email":"one@fixture.invalid","email":"two@fixture.invalid"}',HTTP_X_SEAL_PROXY=self.proxy,HTTP_X_SEAL_SOURCE_IP='192.0.2.1')
  self.assertTrue(result[0].startswith('400'));self.assertFalse(self.out)
 def test_secret_permissions_and_distinction(self):
  p=self.root/'secret';p.write_text(self.key);p.chmod(0o644)
  with self.assertRaises(ValueError):private_secret(p)
  p.chmod(0o600);self.assertEqual(private_secret(p),self.key)
  q=self.root/'link';q.symlink_to(p)
  with self.assertRaises(OSError):private_secret(q)
  with self.assertRaises(ValueError):ScopedApplication(self.app,'public',self.key)
 def test_identity_kind_and_dedup(self):
  em='old@fixture.invalid';rid=self.store.request_code(em,'test',self.out.__setitem__);a=secrets.token_hex(32)
  aid,token=self.store.redeem(rid,self.out[em],existing_verified_account_id=a)
  self.assertEqual(aid,a);self.assertEqual(self.store.introspect(token),(a,'legacy'))
  em='new@fixture.invalid';rid=self.store.request_code(em,'other',self.out.__setitem__);aid,token=self.store.redeem(rid,self.out[em])
  self.assertEqual(self.store.introspect(token),(aid,'email'))
  self.assertNotEqual(aid,a)
  rid=self.store.request_code(em,'other',self.out.__setitem__)
  self.assertIsNone(self.store.redeem(rid,self.out[em],existing_verified_account_id=aid))
if __name__=='__main__':unittest.main()
