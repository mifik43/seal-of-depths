"""Verify CLOSED real-email tester APK identity. Does not publish or approve release."""
import argparse,hashlib,json,re,subprocess
from pathlib import Path
PACKAGE="com.sealofdepths.closedtester"
VERSION="0.59.6-test1"
CODE="59602"
def require(x,label):
 if not x:raise SystemExit("closed QA APK rejected: "+label)
def main():
 p=argparse.ArgumentParser()
 p.add_argument("--root",type=Path,default=Path("unity/Builds/ClosedTester"))
 p.add_argument("--expected-tree",required=True)
 p.add_argument("--aapt",required=True)
 p.add_argument("--apksigner",required=True)
 a=p.parse_args()
 require(re.fullmatch(r"[a-f0-9]{40}",a.expected_tree),"exact reviewed source tree")
 root=a.root.resolve();apk=root/"SealOfDepths-Unity-0.59.6-closed-tester.apk"
 require(apk.is_file(),"exact distinct QA artifact")
 data=json.loads((root/"closed-tester-build-candidate.json").read_bytes())
 require(data.get("schema")=="sky0596-closed-real-tester-android-candidate-v1" and data.get("package")==PACKAGE and data.get("version")==VERSION and data.get("versionCode")==int(CODE) and data.get("buildTree")==a.expected_tree,"QA build identity")
 require(all(data.get(k) is False for k in ("productionEligible","receiptGenerated","deviceGameplayPassed","realEmailTestersReady")) and data.get("syntheticOnly") is False and data.get("realEmailMode") is True,"real-email mode, no production or device proof")
 require(data.get("deviceStatus")=="PENDING_ACTUAL_ANDROID_GAMEPLAY" and data.get("saveRestoreStatus")=="PENDING_ACTUAL_FRESH_PROCESS_QA","explicit actual device pending")
 require(data.get("flightTree")=="0f11401588f31e24db10503bd16fd83fbe360d4a" and data.get("flightArtifactSha256")=="4b44d192845387562c72bea1fbebeadb1b7df45a84b2da5f537d4cdc229b7c5d","exact green R6 official flight archive")
 for k in ("manifestSha256","structuralProxySha256","structuralReportSha256","visualReportSha256","flightReportSha256","flightComparisonSha256","flightPhaseSha256","freshStructuralReportSha256"):
  require(re.fullmatch(r"[a-f0-9]{64}",data.get(k,"")),"evidence hash "+k)
 h=hashlib.sha256()
 with apk.open("rb") as f:
  for b in iter(lambda:f.read(1024*1024),b""):h.update(b)
 require(h.hexdigest()==data.get("apkSha256") and apk.stat().st_size==data.get("apkBytes"),"actual APK bytes")
 badging=subprocess.check_output([a.aapt,"dump","badging",str(apk)],text=True)
 require(re.search(r"^package: name='com\.sealofdepths\.closedtester' versionCode='59602' versionName='0\.59\.6-test1'",badging,re.M),"actual distinct package/version")
 require("application-debuggable" in badging,"development QA APK")
 require("native-code: 'arm64-v8a'" in badging,"actual Android arm64")
 signer=subprocess.check_output([a.apksigner,"verify","--verbose","--print-certs",str(apk)],text=True,stderr=subprocess.STDOUT)
 require(re.search(r"Signer #1 certificate DN: .*CN=Android Debug(?:,|$)",signer,re.M),"debug signer only; no production keystore")
 require(not re.search(r"Signer #(?:[2-9]|[1-9][0-9]) certificate DN:",signer),"one debug signer")
 print(json.dumps({"package":PACKAGE,"version":VERSION,"apkSha256":h.hexdigest(),"actualIdentityChecked":True,"debugSigner":True,"actualDeviceGameplay":"PENDING","productionEligible":False,"receiptGenerated":False},sort_keys=True))
if __name__=="__main__":main()
