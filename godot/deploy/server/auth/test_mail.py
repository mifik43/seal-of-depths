import os,tempfile,unittest
from pathlib import Path
from mail_sender import VerificationMailer
class Sink:
 def __init__(self,host,port,**kw):
  assert port==465 and kw['context'].check_hostname
  self.host=host; self.kw=kw
 def __enter__(self):return self
 def __exit__(self,*args):pass
 def login(self,username,password):self.username=username
 def send_message(self,msg):Sink.message=msg
class Tests(unittest.TestCase):
 def setUp(self):
  self.tmp=tempfile.TemporaryDirectory();self.p=Path(self.tmp.name)/"secret";self.p.write_text("synthetic-local-only");self.p.chmod(0o600)
 def tearDown(self):self.tmp.cleanup()
 def test_fixed_sender_and_tls(self):
  mail=VerificationMailer('smtp.test','owner@example.org',self.p,'owner@example.org',smtp_factory=Sink)
  mail('tester@example.org','12345678')
  self.assertEqual(Sink.message['From'],'owner@example.org');self.assertEqual(Sink.message['To'],'tester@example.org')
  self.assertIn('12345678',Sink.message.get_content())
 def test_permissions_and_sender(self):
  with self.assertRaises(ValueError):VerificationMailer('smtp.test','owner@example.org',self.p,'other@example.org',smtp_factory=Sink)
  mail=VerificationMailer('smtp.test','owner@example.org',self.p,'owner@example.org',smtp_factory=Sink)
  self.p.chmod(0o644)
  with self.assertRaises(ValueError):mail('tester@example.org','12345678')
if __name__=='__main__':unittest.main()
