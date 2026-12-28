#!/usr/bin/env python3
"""Verify the signed Android preview and package bounded public update assets.

Only run after the APK export was signed with the established preview key;
this helper never reads or publishes keystores. A changed signing certificate
must not silently replace an installed preview.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import shutil
import subprocess
import tempfile
import zipfile
from pathlib import Path
from repair_android_provider import repair_manifest

PACKAGE = "org.sealofdepths.game.preview20"
PREVIEW_CERT_SHA256 = "97804ac1113647b870eecd75968cf78afe81d5245cf736f25646085140131267"
CHUNK_SIZE = 20 * 1024 * 1024
MAX_APK_SIZE = 256 * 1024 * 1024
MIN_VERSION_CODE = 20
MAX_VERSION_CODE = 2100000000
MANIFEST_NAME = "update-v20.json"
VERSION_PATTERN = re.compile(r"(?:0|[1-9][0-9]{0,9})\.(?:0|[1-9][0-9]{0,9})\.(?:0|[1-9][0-9]{0,9})\Z")


def verify_metadata(apk: Path, version_code: int, version_name: str, apksigner: str, aapt: str) -> None:
    signer = subprocess.run(
        [apksigner, "verify", "--verbose", "--print-certs", str(apk)],
        check=True, capture_output=True, text=True, timeout=180,
    ).stdout
    certs = re.findall(r"^Signer #[0-9]+ certificate SHA-256 digest: ([0-9a-fA-F]{64})\s*$", signer, re.MULTILINE)
    if [v.lower() for v in certs] != [PREVIEW_CERT_SHA256]:
        raise ValueError("APK must have the single established preview signing certificate")
    if not any(f"Verified using {scheme} scheme" in signer and re.search(
            rf"^Verified using {scheme} scheme.*:\s*true\s*$", signer, re.MULTILINE
        ) for scheme in ("v2", "v3", "v3.1")):
        raise ValueError("Expected APK v2 or v3 signature verification")
    package = subprocess.run([aapt, "dump", "badging", str(apk)],check=True,capture_output=True,text=True,timeout=60).stdout
    matches = re.findall(r"^package: name='([^']+)' versionCode='([^']+)' versionName='([^']+)'",package,re.MULTILINE)
    if matches != [(PACKAGE,str(version_code),version_name)]:
        raise ValueError("APK package/version metadata differs from release manifest")
    if version_code >= 15:
        # The in-app installer relies on unique provider authorities and
        # only REQUEST_INSTALL_PACKAGES, not privileged INSTALL_PACKAGES.
        with zipfile.ZipFile(apk) as archive:
            if repair_manifest(archive.read("AndroidManifest.xml"))[1]:
                raise ValueError("Duplicate provider authorities; repair before signing")
        permissions = subprocess.run([aapt, "dump", "permissions", str(apk)],check=True,capture_output=True,text=True,timeout=60).stdout
        granted = set(re.findall(r"^uses-permission: name='([^']+)'",permissions,re.MULTILINE))
        if not {"android.permission.INTERNET","android.permission.REQUEST_INSTALL_PACKAGES"} <= granted:
            raise ValueError("APK lacks network or standard installer permission")
        if granted & {"android.permission.INSTALL_PACKAGES","android.permission.MANAGE_EXTERNAL_STORAGE","android.permission.WRITE_EXTERNAL_STORAGE","android.permission.READ_EXTERNAL_STORAGE"}:
            raise ValueError("Unnecessary privileged or broad storage permissions")



def package_update(apk: Path, dest: Path, version_code: int, version_name: str, apksigner: str, aapt: str) -> dict:
    apk, dest = apk.resolve(), dest.resolve()
    if not apk.is_file() or apk.suffix.lower()!=".apk":
        raise ValueError("A signed APK is required")
    if not isinstance(version_code, int) or isinstance(version_code,bool) or not MIN_VERSION_CODE<=version_code<=MAX_VERSION_CODE or not isinstance(version_name,str) or len(version_name)>32 or not VERSION_PATTERN.fullmatch(version_name):
        raise ValueError("Invalid version metadata")
    size = apk.stat().st_size
    if not 4<=size<=MAX_APK_SIZE:
        raise ValueError("APK size exceeds update limits")
    with apk.open("rb") as src:
        if src.read(4)!=b"PK\x03\x04":
            raise ValueError("APK is not a ZIP package")
    dest.mkdir(parents=True,exist_ok=True)
    # A fresh release directory is expected; never leave stale chunk assets
    # or overwrite a previously prepared manifest by accident.
    # Retain the old preview10 endpoint and old-version chunks unchanged.
    # Refuse stale new-line assets; the only coexisting files are legacy.
    new_chunks = [p for p in dest.glob("android-v*-part-*.bin")
                  if (m := re.fullmatch(r"android-v(\d+)-part-\d+\.bin", p.name))
                  and int(m.group(1)) >= MIN_VERSION_CODE]
    if (dest/MANIFEST_NAME).exists() or new_chunks:
        raise FileExistsError("Update assets already exist; prepare into a fresh release directory")
    chunks=[]
    digest=hashlib.sha256()
    total=0
    with tempfile.TemporaryDirectory(prefix="android-update-",dir=dest.parent) as tmp:
        stage=Path(tmp)
        # Verify the exact immutable staging copy that will be split. A
        # concurrent replacement of the original path after verification
        # cannot introduce unsigned bytes into the release.
        staged_apk=stage/"candidate.apk"
        shutil.copyfile(apk,staged_apk)
        if staged_apk.stat().st_size!=size:
            raise ValueError("APK changed while preparing verification")
        verify_metadata(staged_apk,version_code,version_name,apksigner,aapt)
        with staged_apk.open("rb") as src:
            while data:=src.read(CHUNK_SIZE):
                total+=len(data)
                if total>MAX_APK_SIZE:
                    raise ValueError("APK changed while packaging")
                digest.update(data)
                name=f"android-v{version_code}-part-{len(chunks)+1:02d}.bin"
                (stage/name).write_bytes(data)
                chunks.append({"path":"/"+name,"size":len(data)})
        if total!=size:
            raise ValueError("APK changed while packaging")
        # Verify the original digest once more immediately after splitting;
        # the update contains the actual signed bytes, not a modified APK.
        with apk.open("rb") as src:
            if hashlib.file_digest(src,"sha256").hexdigest()!=digest.hexdigest():
                raise ValueError("APK changed while packaging")
        manifest={
            "package":PACKAGE,"version_code":version_code,"version_name":version_name,
            "sha256":digest.hexdigest(),"size":total,"chunks":chunks,
        }
        manifest_path=stage/MANIFEST_NAME
        manifest_path.write_text(json.dumps(manifest,ensure_ascii=True,separators=(",",":"))+"\n",encoding="utf-8")
        if manifest_path.stat().st_size>8192:
            raise ValueError("Manifest exceeds update limits")
        copied=[]
        try:
            for chunk in chunks:
                name=chunk["path"][1:]
                shutil.move(str(stage/name),dest/name)
                copied.append(dest/name)
            # Publish the manifest last. If anything fails, remove the
            # just-created chunks; no prior release was touched.
            shutil.move(str(manifest_path),dest/MANIFEST_NAME)
        except Exception:
            for p in copied:
                p.unlink(missing_ok=True)
            raise
    print(f"Android update {version_name} (code {version_code}): {total} bytes, {len(chunks)} chunks, SHA256 {manifest['sha256']}")
    return manifest


def main():
    parser=argparse.ArgumentParser(description=__doc__)
    parser.add_argument("apk",type=Path)
    parser.add_argument("dest",type=Path,help="Existing Web static build directory")
    parser.add_argument("--version-code",type=int,required=True)
    parser.add_argument("--version-name",required=True)
    parser.add_argument("--apksigner",default="apksigner")
    parser.add_argument("--aapt",default="aapt")
    args=parser.parse_args()
    package_update(args.apk,args.dest,args.version_code,args.version_name,args.apksigner,args.aapt)


if __name__=="__main__":
    main()
