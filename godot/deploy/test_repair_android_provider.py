#!/usr/bin/env python3
"""Binary Android manifest repair regressions; no signing material."""
import struct
import tempfile
import unittest
import zipfile
from pathlib import Path

from repair_android_provider import (
    ANDROID_NS, ATTR, CHUNK, FILE_PROVIDER, NO_INDEX, PACKAGE, START_PROVIDER,
    STRING, repair_apk, repair_manifest, write_strings,
)

def fixture(package=PACKAGE, startup_suffix=".fileprovider", exported=0):
    strings = ["manifest", "package", package, "provider", ANDROID_NS,
               "name", FILE_PROVIDER, START_PROVIDER, "authorities",
               package + ".fileprovider", package + startup_suffix, "exported",
               "grantUriPermissions"]
    def idx(s):
        return strings.index(s) if s is not None else NO_INDEX
    def attr(name, value, ns=ANDROID_NS):
        boolean = isinstance(value, int)
        val = value if boolean else idx(value)
        return ATTR.pack(idx(ns), idx(name), NO_INDEX if boolean else val, 8, 0,
                         0x12 if boolean else STRING, val)
    def element(name, attrs):
        ext = struct.pack("<II6H", NO_INDEX, idx(name), 20, 20, len(attrs), 0, 0, 0)
        return CHUNK.pack(0x102, 16, 36 + len(attrs)*20) + struct.pack("<II", 0, NO_INDEX) + ext + b"".join(attrs)
    rest = (element("manifest", [attr("package", package, None)])
            + element("provider", [attr("name", FILE_PROVIDER), attr("authorities", package+".fileprovider"),
                                    attr("exported", 0), attr("grantUriPermissions", 0xFFFFFFFF)])
            + element("provider", [attr("name", START_PROVIDER), attr("authorities", package+startup_suffix),
                                    attr("exported", exported)]))
    pool = write_strings(strings)
    return CHUNK.pack(3, 8, 8+len(pool)+len(rest)) + pool + rest


class AndroidProviderTests(unittest.TestCase):
    def test_duplicate_repaired_and_idempotent(self):
        old = fixture()
        new, changed = repair_manifest(old)
        self.assertTrue(changed)
        self.assertNotEqual(new, old)
        self.assertFalse(repair_manifest(new)[1])
        self.assertIn((PACKAGE + ".androidx-startup").encode("utf-16le"), new)
        self.assertIn((PACKAGE + ".fileprovider").encode("utf-16le"), new)

    def test_already_fixed(self):
        good = fixture(startup_suffix=".androidx-startup")
        self.assertEqual(repair_manifest(good), (good, False))

    def test_wrong_package_unknown_provider_or_exported_rejected(self):
        for bad in [fixture(package="other.app"), fixture(package="org.sealofdepths.game.preview10"), fixture(startup_suffix=".unknown"), fixture(exported=0xFFFFFFFF)]:
            with self.assertRaises(ValueError):
                repair_manifest(bad)

    def test_truncated_manifest_rejected(self):
        with self.assertRaises(ValueError):
            repair_manifest(fixture()[:-1])

    def test_zip_original_preserved_payload_and_signatures_removed(self):
        with tempfile.TemporaryDirectory() as tmp:
            src, dst = Path(tmp)/"source.apk", Path(tmp)/"output.apk"
            with zipfile.ZipFile(src, "w") as archive:
                archive.writestr("AndroidManifest.xml", fixture())
                archive.writestr("lib/arm64-v8a/libgodot_android.so", b"TEST")
                archive.writestr("META-INF/OLD.RSA", b"signature")
            old = src.read_bytes()
            self.assertTrue(repair_apk(src, dst))
            self.assertEqual(src.read_bytes(), old)
            with zipfile.ZipFile(dst) as archive:
                self.assertEqual(archive.read("lib/arm64-v8a/libgodot_android.so"), b"TEST")
                self.assertNotIn("META-INF/OLD.RSA", archive.namelist())
                self.assertFalse(repair_manifest(archive.read("AndroidManifest.xml"))[1])
            with self.assertRaises(ValueError):
                repair_apk(src, dst)


if __name__ == "__main__":
    unittest.main()
