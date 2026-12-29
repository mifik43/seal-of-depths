"""Publish only a verified stable-signed APK; then atomically update public feed.

Runs on trusted GitHub Actions branch with contents:write. No credentials in
manifest, no release replacement, no downgrade. GH_TOKEN stays in environment.
"""
import base64, hashlib, json, os, re, subprocess, sys, tempfile
from pathlib import Path
REPO="mifik43/seal-of-depths"
BRANCH="engine/unity"
PKG="com.sealofdepths.unitydemo"
MANIFEST="unity/mobile-update.json"
def gh(*args,input=None,optional=False):
    p=subprocess.run(["gh",*args],input=input,text=True,capture_output=True)
    if p.returncode:
        if optional and ("404" in p.stderr or "not found" in p.stderr.lower()):return None
        raise RuntimeError("GitHub operation failed: "+p.stderr[:500])
    return p.stdout
def sha(p):return hashlib.sha256(Path(p).read_bytes()).hexdigest()
def get_feed():
    val=gh("api",f"repos/{REPO}/contents/{MANIFEST}?ref={BRANCH}",optional=True)
    if not val:return None,None
    obj=json.loads(val)
    return json.loads(base64.b64decode(obj["content"])),obj["sha"]
def main():
    if len(sys.argv)!=3:raise SystemExit("usage: publish_mobile_release.py apk manifest.json")
    apk=Path(sys.argv[1]);m=json.loads(Path(sys.argv[2]).read_text())
    code=m["versionCode"];version=m["versionName"];digest=m["sha256"]
    assert isinstance(code,int) and code>0 and re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+",version)
    assert m["packageName"]==PKG and sha(apk)==digest and apk.stat().st_size==m["sizeBytes"]
    tag=f"mobile-v{code}";name=f"SealOfDepths-Unity-{version}.apk"
    assert apk.name==name and m["apkUrl"]==f"https://github.com/{REPO}/releases/download/{tag}/{name}"
    assert re.fullmatch(r"[0-9a-f]{64}",m["certSha256"])
    old,oldsha=get_feed()
    if old:
        if old.get("certSha256")!=m["certSha256"]:raise RuntimeError("Refusing to change stable signing certificate")
        if old["versionCode"]>code:print("Newer release already active; skipped");return
        if old["versionCode"]==code:
            if old["sha256"]==digest:print("Same verified release already active");return
            # Rebuilding a version may produce different bytes even with the same
            # code. Do not overwrite or replace an immutable published version.
            print("Version code already released; increment it for next delivery.");return
    existing=gh("release","view",tag,"--repo",REPO,"--json","tagName,assets,targetCommitish,isDraft",optional=True)
    if existing:
        details=json.loads(existing)
        if details["isDraft"] or details["targetCommitish"]!=m["commit"]:raise RuntimeError("Conflicting existing release")
        with tempfile.TemporaryDirectory() as dest:
            gh("release","download",tag,"--repo",REPO,"--pattern",name,"--dir",dest)
            if sha(Path(dest)/name)!=digest:raise RuntimeError("Immutable release asset differs")
    else:
        gh("release","create",tag,str(apk),"--repo",REPO,"--target",m["commit"],"--title",f"Печать Четырёх Царств {version}","--notes","Verified Android ARM64 signed build. Install via Android system installer.","--latest=false")
    # Verify the exact bytes that are now available to the public updater.
    with tempfile.TemporaryDirectory() as dest:
        gh("release","download",tag,"--repo",REPO,"--pattern",name,"--dir",dest)
        if sha(Path(dest)/name)!=digest:raise RuntimeError("Uploaded asset hash mismatch")
    body={"message":f"Publish immutable Android update {version}","branch":BRANCH,
          "content":base64.b64encode((json.dumps(m,ensure_ascii=False,indent=2)+"\n").encode()).decode()}
    if oldsha:body["sha"]=oldsha
    gh("api","--method","PUT",f"repos/{REPO}/contents/{MANIFEST}","--input","-",input=json.dumps(body))
    saved,_=get_feed()
    if saved!=m:raise RuntimeError("Feed readback mismatch")
    print("Signed update feed verified:",version,code)
if __name__=="__main__":main()
