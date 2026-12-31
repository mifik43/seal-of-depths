import copy
import hashlib
import json
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch
from stage_home_android_test import BASE, CERT, PKG, promote, inspect

def manifest(code, data):
    return {"versionCode": code, "versionName": f"0.59.{code-60}",
        "packageName": PKG, "apkUrl": f"https://github.com/mifik43/seal-of-depths/releases/download/mobile-v{code}/SealOfDepths-Unity-0.59.{code-60}.apk",
        "sha256": hashlib.sha256(data).hexdigest(), "sizeBytes": len(data), "certSha256": CERT, "commit": "a"*40}

class PromotionTest(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.root = Path(self.temp.name)/"public"; self.root.mkdir()
        self.stage = Path(self.temp.name)/"stage"; self.stage.mkdir(mode=0o700)
        self.apk = Path(self.temp.name)/"input.apk"; self.apk.write_bytes(b"synthetic-A")
        self.rel = manifest(64,self.apk.read_bytes()); self.stable=manifest(63,b"prior")
        self.checks=[]
    def tearDown(self): self.temp.cleanup()
    def promote(self, release=None, stable=None, inspector=None):
        def fake(path,metadata):
            self.checks.append(path.read_bytes()); self.assertTrue(path.is_file())
        return promote(self.root,self.apk,release or self.rel,stable or self.stable,self.stage,inspector or fake)
    def test_promote_idempotent_and_version_advance(self):
        m=self.promote()
        self.assertEqual(m["apkUrl"], BASE+"mobile-v64/SealOfDepths-Unity-0.59.4.apk")
        self.assertEqual(json.loads((self.root/"mobile-update.json").read_text()),m)
        self.assertEqual((self.root/"mobile-v64/SealOfDepths-Unity-0.59.4.apk").read_bytes(),b"synthetic-A")
        self.assertEqual(self.promote(),m)
        self.rel = manifest(65,b"synthetic-A"); self.assertEqual(self.promote()["versionCode"],65)
        self.rel = manifest(64,b"synthetic-A")
        with self.assertRaises(ValueError): self.promote()
        self.assertTrue((self.root/"mobile-v64/SealOfDepths-Unity-0.59.4.apk").is_file())
    def test_same_code_conflict_does_not_replace(self):
        self.promote(); before=(self.root/"mobile-update.json").read_bytes()
        self.apk.write_bytes(b"synthetic-B")
        with self.assertRaises(ValueError): self.promote(manifest(64,b"synthetic-B"))
        self.assertEqual((self.root/"mobile-update.json").read_bytes(),before)
    def test_rejects_bad_metadata(self):
        for key,val in (("certSha256","f"*64),("packageName","wrong"),("sha256","f"*64),("sizeBytes",1),("apkUrl","https://example.invalid/x"),("versionCode",True),("commit","invalid")):
            m=copy.deepcopy(self.rel);m[key]=val
            with self.subTest(key=key),self.assertRaises(ValueError): self.promote(m)
        self.assertFalse((self.root/"mobile-update.json").exists())
    def test_rejects_old_stable(self):
        with self.assertRaises(ValueError): self.promote(stable=manifest(64,b"prior"))
    def test_signature_failure_keeps_previous(self):
        self.promote(); before=(self.root/"mobile-update.json").read_bytes()
        def bad(*_): raise ValueError("APK rejected")
        with self.assertRaises(ValueError): self.promote(manifest(65,b"synthetic-A"),inspector=bad)
        self.assertEqual((self.root/"mobile-update.json").read_bytes(),before)
        self.assertFalse((self.root/"mobile-v65").exists())
    def test_private_stage_and_symlink(self):
        self.stage.chmod(0o755)
        with self.assertRaises(ValueError): self.promote()
        self.stage.chmod(0o700)
        (self.root/"mobile-v64").symlink_to(self.stage, target_is_directory=True)
        with self.assertRaises(ValueError): self.promote()
    def test_unrecognized_fields_not_copied(self):
        m=dict(self.rel,secret_unexpected="synthetic")
        self.assertNotIn("secret_unexpected", self.promote(m))
    def test_real_inspector_parses_external_tool_result(self):
        correct="Signer #1 certificate SHA-256 digest: "+CERT+"\n"
        badging="package: name='"+PKG+"' versionCode='64' versionName='0.59.4'\nnative-code: 'arm64-v8a'\n"
        for sig,meta,passed in ((correct,badging,True),(correct+"Signer #2 certificate SHA-256 digest: "+CERT+"\n",badging,False),(correct,badging+"application-debuggable\n",False),(correct,badging.replace("arm64-v8a","x86"),False),(correct,badging.replace("64' versionName","65' versionName"),False)):
            with self.subTest(meta=meta,sig=sig),patch("subprocess.check_output",side_effect=[sig,meta]):
                if passed: inspect(self.apk,self.rel)
                else:
                    with self.assertRaises(ValueError): inspect(self.apk,self.rel)

if __name__=="__main__": unittest.main()
