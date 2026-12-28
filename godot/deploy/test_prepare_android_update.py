#!/usr/bin/env python3
"""Packaging regression tests use mock verifier output; actual export must pass
the real apksigner and aapt executable checks in prepare_android_update."""
import hashlib
import tempfile
import unittest
import zipfile
from pathlib import Path
from unittest.mock import patch, Mock

from test_repair_android_provider import fixture as provider_fixture

from prepare_android_update import (
    PACKAGE, PREVIEW_CERT_SHA256, MANIFEST_NAME, package_update, verify_metadata,
)


class AndroidPackageTests(unittest.TestCase):
    def setUp(self):
        self.temp=tempfile.TemporaryDirectory()
        self.root=Path(self.temp.name)
        self.apk=self.root/"preview.apk"
        self.data=b"PK\x03\x04"+b"preview_fixture"*5
        self.apk.write_bytes(self.data)
        self.dest=self.root/"site"
        self.dest.mkdir()

    def tearDown(self):
        self.temp.cleanup()

    def signer(self, fingerprint=PREVIEW_CERT_SHA256):
        return Mock(stdout="Verified using v2 scheme (APK Signature Scheme v2): true\n"
                           "Signer #1 certificate SHA-256 digest: "+fingerprint+"\n")

    def badging(self, package=PACKAGE, version="20", version_name="0.20.0"):
        return Mock(stdout=f"package: name='{package}' versionCode='{version}' versionName='{version_name}'\n")

    def test_exact_package(self):
        self.native_apk()
        self.data=self.apk.read_bytes()
        permissions=Mock(stdout="uses-permission: name='android.permission.INTERNET'\nuses-permission: name='android.permission.REQUEST_INSTALL_PACKAGES'\n")
        # Existing old delivery is preserved byte for byte beside the new line.
        (self.dest/"update.json").write_bytes(b"legacy-manifest")
        (self.dest/"android-v19-part-01.bin").write_bytes(b"legacy-apk-part")
        with patch("prepare_android_update.subprocess.run", side_effect=[self.signer(),self.badging(),permissions]):
            manifest=package_update(self.apk,self.dest,20,"0.20.0","apksigner","aapt")
        self.assertEqual((self.dest/"update.json").read_bytes(),b"legacy-manifest")
        self.assertEqual((self.dest/"android-v19-part-01.bin").read_bytes(),b"legacy-apk-part")
        self.assertEqual(manifest["size"],len(self.data))
        self.assertEqual(manifest["sha256"],hashlib.sha256(self.data).hexdigest())
        self.assertEqual(b"".join((self.dest/p["path"][1:]).read_bytes() for p in manifest["chunks"]),self.data)
        self.assertTrue((self.dest/MANIFEST_NAME).is_file())

    def test_reject_wrong_signer(self):
        with patch("prepare_android_update.subprocess.run", return_value=self.signer("0"*64)):
            with self.assertRaises(ValueError):
                verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")

    def test_reject_wrong_package_version(self):
        with patch("prepare_android_update.subprocess.run",side_effect=[self.signer(),self.badging(version="19")]):
            with self.assertRaises(ValueError):
                verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")

    def native_apk(self, suffix=".androidx-startup"):
        with zipfile.ZipFile(self.apk,"w") as archive:
            archive.writestr("AndroidManifest.xml",provider_fixture(startup_suffix=suffix))

    def test_native_authorities_and_permissions(self):
        self.native_apk()
        permissions=Mock(stdout="uses-permission: name='android.permission.INTERNET'\nuses-permission: name='android.permission.REQUEST_INSTALL_PACKAGES'\n")
        with patch("prepare_android_update.subprocess.run",side_effect=[self.signer(),self.badging(version="20",version_name="0.20.0"),permissions]):
            verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")

    def test_native_duplicate_authority_rejected(self):
        self.native_apk(".fileprovider")
        with patch("prepare_android_update.subprocess.run",side_effect=[self.signer(),self.badging(version="20",version_name="0.20.0")]):
            with self.assertRaises(ValueError):
                verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")

    def test_native_privileged_permissions_rejected(self):
        self.native_apk()
        for name in ["INSTALL_PACKAGES","MANAGE_EXTERNAL_STORAGE"]:
            permissions=Mock(stdout="uses-permission: name='android.permission.INTERNET'\nuses-permission: name='android.permission.REQUEST_INSTALL_PACKAGES'\nuses-permission: name='android.permission."+name+"'\n")
            with patch("prepare_android_update.subprocess.run",side_effect=[self.signer(),self.badging(version="20",version_name="0.20.0"),permissions]):
                with self.assertRaises(ValueError):
                    verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")

    def test_native_missing_permission_rejected(self):
        self.native_apk()
        permissions=Mock(stdout="uses-permission: name='android.permission.INTERNET'\n")
        with patch("prepare_android_update.subprocess.run",side_effect=[self.signer(),self.badging(version="20",version_name="0.20.0"),permissions]):
            with self.assertRaises(ValueError):
                verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")

    def test_legacy_package_and_signer_rejected(self):
        for fingerprint in ("5413f754662235c0a215b1e38ac5dc007085365bee1abb517431246e5e88e901",):
            with patch("prepare_android_update.subprocess.run", return_value=self.signer(fingerprint)):
                with self.assertRaises(ValueError):
                    verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")
        with patch("prepare_android_update.subprocess.run", side_effect=[self.signer(),self.badging(package="org.sealofdepths.game.preview10")]):
            with self.assertRaises(ValueError):
                verify_metadata(self.apk,20,"0.20.0","apksigner","aapt")
        with self.assertRaises(ValueError):
            package_update(self.apk,self.dest,19,"0.19.0","apksigner","aapt")

    def test_stale_new_chunk_rejected(self):
        (self.dest/"android-v20-part-01.bin").write_bytes(b"old-new-line")
        with self.assertRaises(FileExistsError):
            package_update(self.apk,self.dest,21,"0.21.0","apksigner","aapt")

    def test_retirement_marker_is_preserved(self):
        self.native_apk()
        retired=b'{"retired":true,"package":"org.sealofdepths.game.preview10","last_version_code":19}\n'
        (self.dest/"update.json").write_bytes(retired)
        permissions=Mock(stdout="uses-permission: name='android.permission.INTERNET'\nuses-permission: name='android.permission.REQUEST_INSTALL_PACKAGES'\n")
        with patch("prepare_android_update.subprocess.run", side_effect=[self.signer(),self.badging(),permissions]):
            package_update(self.apk,self.dest,20,"0.20.0","apksigner","aapt")
        self.assertEqual((self.dest/"update.json").read_bytes(),retired)
        self.assertTrue((self.dest/MANIFEST_NAME).is_file())

    def test_reject_stale_assets(self):
        (self.dest/MANIFEST_NAME).write_text("{}")
        with patch("prepare_android_update.subprocess.run",side_effect=[self.signer(),self.badging()]):
            with self.assertRaises(FileExistsError):
                package_update(self.apk,self.dest,20,"0.20.0","apksigner","aapt")
        self.assertEqual((self.dest/MANIFEST_NAME).read_text(),"{}")

if __name__=="__main__":
    unittest.main()
