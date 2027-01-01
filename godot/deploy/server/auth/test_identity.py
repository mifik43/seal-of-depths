import os,sqlite3,tempfile,unittest
from pathlib import Path
from email_identity import IdentityStore,TTL,SESSION_TTL
class Tests(unittest.TestCase):
 def setUp(self):
  self.tmp=tempfile.TemporaryDirectory(); self.now=1000000;self.mail=[]
  self.store=IdentityStore(Path(self.tmp.name)/"identity.sqlite",b'K'*32,lambda:self.now)
 def tearDown(self): self.tmp.cleanup()
 def request(self,email='test@example.org',ip='local-a'):
  rid=self.store.request_code(email,ip,lambda addr,code:self.mail.append((addr,code)))
  return rid,self.mail[-1][1] if rid else None
 def test_confirm_replay_logout(self):
  rid,code=self.request();a,token=self.store.redeem(rid,code);self.assertEqual(a,self.store.authenticate(token))
  self.assertIsNone(self.store.redeem(rid,code));self.store.logout(token);self.assertIsNone(self.store.authenticate(token))
 def test_no_account_before_email(self):
  rid,code=self.request()
  with sqlite3.connect(self.store.path) as c:
   self.assertEqual(c.execute("select count(*) from identities").fetchone()[0],0)
   self.assertNotEqual(c.execute("select digest from challenges").fetchone()[0],code)
 def test_tries_and_expiry(self):
  rid,code=self.request();wrong='00000000' if code!='00000000' else '11111111'
  for _ in range(5): self.assertIsNone(self.store.redeem(rid,wrong))
  self.assertIsNone(self.store.redeem(rid,code))
  rid,code=self.request();self.now+=TTL+1;self.assertIsNone(self.store.redeem(rid,code))
 def test_newest_and_rate(self):
  old,code=self.request();new,nextcode=self.request();self.assertIsNone(self.store.redeem(old,code));self.assertIsNotNone(self.store.redeem(new,nextcode))
  self.assertIsNotNone(self.request()[0]);self.assertIsNone(self.request()[0])
 def test_separate_accounts_and_relogin(self):
  r,c=self.request('a@example.org');a,t=self.store.redeem(r,c)
  r,c=self.request('b@example.org');b,u=self.store.redeem(r,c)
  r,c=self.request('a@example.org');a2,v=self.store.redeem(r,c)
  self.assertNotEqual(a,b);self.assertEqual(a,a2);self.assertEqual(self.store.authenticate(u),b)
  self.assertEqual(self.store.authenticate(v),a);self.store.logout(t);self.assertEqual(self.store.authenticate(v),a)
  self.now+=SESSION_TTL+1;self.assertIsNone(self.store.authenticate(v))
 def test_link_existing_and_conflicts(self):
  legacy='a'*64;r,c=self.request();a,t=self.store.redeem(r,c,existing_verified_account_id=legacy);self.assertEqual(a,legacy)
  r,c=self.request();self.assertIsNone(self.store.redeem(r,c,existing_verified_account_id='b'*64))
  r,c=self.request('another@example.org');self.assertIsNone(self.store.redeem(r,c,existing_verified_account_id=legacy))
  self.assertEqual(self.store.authenticate(t),legacy)
 def test_mail_fail_and_bad_email(self):
  def fail(*args):raise OSError()
  self.assertIsNone(self.store.request_code('a@example.org','local',fail))
  with self.assertRaises(ValueError):self.store.request_code('a@example.org\nBcc: other@example.org','local',fail)
 def test_session_hash_permissions(self):
  r,c=self.request();a,t=self.store.redeem(r,c)
  with sqlite3.connect(self.store.path) as con:self.assertNotEqual(con.execute('select digest from sessions').fetchone()[0],t)
  self.assertEqual(os.stat(self.store.path).st_mode & 0o777,0o600)
if __name__=='__main__':unittest.main()
