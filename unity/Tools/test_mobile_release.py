import base64, json, os, sys, tempfile, unittest
from pathlib import Path
from unittest.mock import patch
import publish_mobile_release as pub

class PublishTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.root=Path(self.temp.name)
        self.apk=self.root/"SealOfDepths-Unity-0.8.0.apk"
        self.apk.write_bytes(b"synthetic release bytes")
        self.feed={"versionCode":8,"versionName":"0.8.0","packageName":pub.PKG,
                   "apkUrl":"https://github.com/mifik43/seal-of-depths/releases/download/mobile-v8/SealOfDepths-Unity-0.8.0.apk",
                   "sha256":pub.sha(self.apk),"sizeBytes":self.apk.stat().st_size,"certSha256":"a"*64,"commit":"b"*40}
        self.manifest=self.root/"feed.json"
        self.manifest.write_text(json.dumps(self.feed))
        self.current=None
        self.existing=False
        self.created=0
        self.writes=0
        self.bad_download=False
    def tearDown(self):self.temp.cleanup()
    def fake_gh(self,*args,input=None,optional=False):
        if args[0]=="api" and "GET" not in args and "--method" not in args:
            return None if self.current is None else json.dumps({"content":base64.b64encode(json.dumps(self.current).encode()).decode(),"sha":"old"})
        if args[0]=="release" and args[1]=="view":
            return json.dumps({"isDraft":False,"targetCommitish":self.feed["commit"]}) if self.existing else None
        if args[0]=="release" and args[1]=="create":
            self.created+=1;self.existing=True;return ""
        if args[0]=="release" and args[1]=="download":
            target=Path(args[args.index("--dir")+1])/self.apk.name
            target.write_bytes(b"tampered" if self.bad_download else self.apk.read_bytes());return ""
        if args[0]=="api" and "--method" in args:
            body=json.loads(input);self.current=json.loads(base64.b64decode(body["content"]));self.writes+=1;return "{}"
        raise AssertionError(args)
    def run_publish(self):
        with patch.object(pub,"gh",self.fake_gh),patch.object(sys,"argv",["publish",str(self.apk),str(self.manifest)]):
            pub.main()
    def test_create_and_verify_then_update_feed(self):
        self.run_publish();self.assertEqual(self.created,1);self.assertEqual(self.writes,1);self.assertEqual(self.current,self.feed)
    def test_cert_rotation_refused(self):
        self.current=dict(self.feed,certSha256="c"*64,versionCode=7)
        with self.assertRaises(RuntimeError):self.run_publish()
        self.assertEqual(self.writes,0)
    def test_stale_version_never_downgrades(self):
        self.current=dict(self.feed,versionCode=9)
        self.run_publish();self.assertEqual(self.created,0);self.assertEqual(self.writes,0)
    def test_same_version_never_overwrites(self):
        self.current=dict(self.feed,sha256="0"*64)
        self.run_publish();self.assertEqual(self.writes,0);self.assertEqual(self.created,0)
    def test_tampered_asset_never_updates(self):
        self.bad_download=True
        with self.assertRaises(RuntimeError):self.run_publish()
        self.assertEqual(self.writes,0)
    def test_existing_identical_release_recovers_manifest(self):
        self.existing=True;self.run_publish();self.assertEqual(self.created,0);self.assertEqual(self.writes,1)

if __name__=="__main__":unittest.main()
