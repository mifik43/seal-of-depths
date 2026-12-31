"""Promote an already signed APK; no signing or network."""
import argparse
import fcntl
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

PKG = "com.sealofdepths.unitydemo"
CERT = "7235f2348af8a7fbd778e397799122cb0bd6f857d0d4c2283133aaa642c28b7e"
BASE = "https://coop.sssmall75.ru/updates/android-test/"
MAX_SIZE = 512 * 1024 * 1024

def require(condition, message):
    if not condition: raise ValueError(message)

def sha(path):
    with path.open("rb") as f: return hashlib.file_digest(f, "sha256").hexdigest()

def validate(m, channel):
    require(type(m["versionCode"]) is int and 0 < m["versionCode"] <= 2100000000, "Invalid versionCode")
    require(isinstance(m["versionName"], str) and re.fullmatch(r"[0-9]{1,6}(\.[0-9]{1,6}){1,3}", m["versionName"]), "Invalid versionName")
    require(type(m["sizeBytes"]) is int and 0 < m["sizeBytes"] <= MAX_SIZE, "Invalid APK size")
    require(m["packageName"] == PKG and m["certSha256"] == CERT, "Wrong package/signing certificate")
    require(isinstance(m["sha256"], str) and re.fullmatch("[0-9a-f]{64}", m["sha256"]), "Invalid hash")
    require(isinstance(m["commit"], str) and re.fullmatch("[0-9a-f]{40}", m["commit"]), "Invalid source commit")
    name = f"mobile-v{m['versionCode']}/SealOfDepths-Unity-{m['versionName']}.apk"
    prefix = BASE if channel == "home" else "https://github.com/mifik43/seal-of-depths/releases/download/"
    require(m["apkUrl"] == prefix + name, "Wrong channel URL")
    return name

def inspect(apk, m):
    require(apk.stat().st_size == m["sizeBytes"] and sha(apk) == m["sha256"], "APK bytes mismatch")
    verify = subprocess.check_output(["apksigner", "verify", "--verbose", "--print-certs", str(apk)], text=True)
    require(re.findall(r"^Signer #[0-9]+ certificate SHA-256 digest: ([0-9a-f]{64})$", verify, re.M) == [CERT], "Unexpected APK signer set")
    badging = subprocess.check_output(["aapt", "dump", "badging", str(apk)], text=True)
    match = re.search(r"^package: name='([^']+)' versionCode='([^']+)' versionName='([^']+)'", badging, re.M)
    require(match and match.groups() == (PKG, str(m["versionCode"]), m["versionName"]), "APK package/version mismatch")
    require(not re.search(r"^application-debuggable", badging, re.M), "Debuggable APK rejected")
    require(re.search(r"^native-code:.*'arm64-v8a'", badging, re.M), "ARM64 required")

def syncdir(path):
    fd = os.open(path, os.O_RDONLY | os.O_DIRECTORY)
    try: os.fsync(fd)
    finally: os.close(fd)

def write_feed(path, data, stage):
    fd, tmp = tempfile.mkstemp(prefix="feed-", dir=stage)
    try:
        with os.fdopen(fd, "w") as f:
            json.dump(data, f, ensure_ascii=False, indent=2)
            f.write("\n")
            f.flush()
            os.fchmod(f.fileno(), 0o644)
            os.fsync(f.fileno())
        os.replace(tmp, path)
        syncdir(path.parent)
        syncdir(stage)
    finally:
        if os.path.exists(tmp): os.unlink(tmp)

def promote(root, apk, release, stable, stage, inspector=inspect):
    root, stage, apk = map(Path, (root, stage, apk))
    require(root.is_dir() and stage.is_dir() and not root.is_symlink() and not stage.is_symlink(), "Use existing ordinary directories")
    require(root.resolve() != stage.resolve() and root.resolve() not in stage.resolve().parents and stage.resolve() not in root.resolve().parents, "Stage and served root must be separate")
    require(root.stat().st_dev == stage.stat().st_dev and stage.stat().st_mode & 0o077 == 0, "Private same-filesystem staging required")
    require(apk.is_file() and not apk.is_symlink(), "APK must be an ordinary file")
    name = validate(release, "stable")
    validate(stable, "stable")
    require(release["versionCode"] > stable["versionCode"], "Reserve a new version above current stable")
    home = {k: release[k] for k in ("versionCode", "versionName", "packageName", "sha256", "sizeBytes", "certSha256", "commit")}
    home["apkUrl"] = BASE + name
    require(apk.stat().st_size == release["sizeBytes"], "APK bytes mismatch")
    validate(home, "home")
    feed = root / "mobile-update.json"
    with (stage / ".promotion.lock").open("a") as lock:
        fcntl.flock(lock, fcntl.LOCK_EX)
        require(not feed.is_symlink(), "Refusing feed symlink")
        if feed.exists():
            previous = json.loads(feed.read_text())
            validate(previous, "home")
            require(home["versionCode"] >= previous["versionCode"], "Test channel downgrade rejected")
            if home["versionCode"] == previous["versionCode"]:
                require(home == previous, "Immutable versionCode conflict")
        target = root / name
        require(not target.parent.is_symlink() and not target.is_symlink(), "Refusing symlink target")
        with tempfile.TemporaryDirectory(dir=stage) as tmp:
            candidate = Path(tmp) / "signed.apk"
            with apk.open("rb") as src, candidate.open("wb") as dst:
                remaining = release["sizeBytes"]
                while remaining:
                    chunk = src.read(min(remaining, 1024 * 1024))
                    require(bool(chunk), "Truncated source APK")
                    dst.write(chunk)
                    remaining -= len(chunk)
                require(not src.read(1), "Source APK grew during copy")
                dst.flush()
                os.fchmod(dst.fileno(), 0o644)
                os.fsync(dst.fileno())
            require(sha(candidate) == release["sha256"], "APK bytes mismatch")
            inspector(candidate, release)
            target.parent.mkdir(mode=0o755, exist_ok=True)
            if target.exists():
                require(target.is_file() and target.stat().st_size == home["sizeBytes"] and sha(target) == home["sha256"], "Immutable APK conflict")
            else:
                os.link(candidate, target)
                syncdir(target.parent)
                syncdir(root)
            if not feed.exists() or json.loads(feed.read_text()) != home:
                write_feed(feed, home, stage)
    return home

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--root", required=True, type=Path)
    parser.add_argument("--staging", required=True, type=Path)
    parser.add_argument("--apk", required=True, type=Path)
    parser.add_argument("--release", required=True, type=Path, help="Manifest from trusted signing workflow")
    parser.add_argument("--stable", required=True, type=Path, help="Fresh stable manifest from trusted release channel")
    args = parser.parse_args()
    promoted = promote(args.root, args.apk, json.loads(args.release.read_text()), json.loads(args.stable.read_text()), args.staging)
    print("Verified test feed:", promoted["versionName"], promoted["versionCode"])

if __name__ == "__main__":
    main()
