using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
namespace SealUnity.Editor {
 // Separate real-email closed tester Android builder. No production receipt, no
 // production signer, no feed publishing, no server deployment.
 internal static class RealmSkyClosedQaBuild {
  const string Resource="Assets/Resources/Sky0596/closed-tester-native-permit.json";
  internal static readonly string[] PlayerDefines={"SEAL_SKY_0596_CLOSED_QA","SEAL_SKY_0596_CLOSED_TESTER","SEAL_SKY_0596_STAGED","SEAL_SKY_0596_NPC_STAGE","SEAL_CLOSED_PRESENCE_R3"};
  static bool ownsPermit;
  static string prevId,prevVersion,prevName;
  static int prevCode;
  static bool prevKeystore,prevBundle;
  static bool ownsSettings;
  static RealmSkyClosedQaPermit.Data permit;
  [Serializable] sealed class Visual {
   public string schema,structuralReportSha256,manifestSha256,structuralProxySha256;
   public int sites,capturedFrames,hostReviewSites,nativeBodies;
   public bool structuralPass,captureEvidenceComplete,activation,productionEligible,manualApproved,receiptGenerated;
  }
  [Serializable] sealed class Flight {
   public string schema,activeFlightControls,activeRecoveryRespawn;
   public int fixtures,paired,airTicks,phaseSweepFixtures,phaseSweepPaired,phaseSweepAirTicks;
   public bool activation,productionEligible,receiptGenerated;
  }
  [Serializable] sealed class FlightComparison {public FlightSummary summary;}
  [Serializable] sealed class FlightSummary {
   public int nativeCapturePairs,bodyWingGroupComparisons,rawAdded,rawRemoved,meaningfulAdded,groupsWithMeaningful;
   public float maxNumericEnvelopeM;
   public bool activation,productionEligible;
   public string activeFlightControls,activeRecoveryRespawn;
  }
  [Serializable] sealed class BuildEvidence {
   public string schema="sky0596-closed-real-tester-android-candidate-v1",package,version,apkSha256,buildTree,manifestSha256,structuralProxySha256,structuralReportSha256,visualReportSha256,flightTree,flightArtifactSha256,flightReportSha256,flightComparisonSha256,flightPhaseSha256,freshStructuralReportSha256;
   public long apkBytes;public int versionCode;
   public bool productionEligible,receiptGenerated,deviceGameplayPassed,realEmailTestersReady,syntheticOnly=false,realEmailMode=true;
   public string deviceStatus="PENDING_ACTUAL_ANDROID_GAMEPLAY",saveRestoreStatus="PENDING_ACTUAL_FRESH_PROCESS_QA";
  }
  static void Require(bool ok,string detail){if(!ok)throw new InvalidOperationException("Closed tester build: "+detail);}
  static string Hash(byte[] bytes){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
  static string Env(string key)=>Environment.GetEnvironmentVariable(key)??"";
  static byte[] Read(string path){Require(File.Exists(path),"missing approved evidence file "+Path.GetFileName(path));return File.ReadAllBytes(path);}
  static string GitBlob(byte[] bytes){
   var header=System.Text.Encoding.ASCII.GetBytes("blob "+bytes.Length+"\0");
   var combined=new byte[header.Length+bytes.Length];Buffer.BlockCopy(header,0,combined,0,header.Length);Buffer.BlockCopy(bytes,0,combined,header.Length,bytes.Length);
   using(var h=SHA1.Create())return BitConverter.ToString(h.ComputeHash(combined)).Replace("-","").ToLowerInvariant();
  }
  static byte[] ReportEntry(ZipArchive zip,string name){
   var matches=zip.Entries.Where(x=>x.Name==name).ToArray();
   Require(matches.Length==1&&matches[0].Length>0&&matches[0].Length<=32*1024*1024,"exact bounded flight report "+name);
   using(var source=matches[0].Open())using(var dest=new MemoryStream()){source.CopyTo(dest);Require(dest.Length==matches[0].Length,"complete exact report "+name);return dest.ToArray();}
  }
  static T Parse<T>(byte[] bytes)=>JsonUtility.FromJson<T>(System.Text.Encoding.UTF8.GetString(bytes));
  static string EvidenceDir(string projectRoot,string name)=>Path.Combine(projectRoot,"Builds","ClosedQA-input",name);
  static void StageOff(){Require(!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active&&!Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt")&&!Resources.Load<TextAsset>("Sky0596/closed-qa-native-permit")&&!Resources.Load<TextAsset>(RealmSkyClosedQaPolicy.PermitPath),"editor proof must remain stage-off; no production or other tester permit");}
  internal static void ValidateEnvironment(){
   Require(Application.isBatchMode&&Env("SEAL_CLOSED_TESTER_BUILD")=="1"&&EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android,"explicit isolated batch Android build only");
   StageOff();
   Require(RealmSkyClosedQaPolicy.OriginValid(Env("SEAL_TESTER_ORIGIN"))&&RealmSkyClosedQaPolicy.Hex(Env("SEAL_TESTER_BUILD_TREE"),40)&&Env("SEAL_TESTER_STAGE_CONFIRMED")=="1","owner-confirmed isolated real-email stage origin, configured server allowlist and reviewed source tree required; no synthetic or production endpoint");
   Require(Env("SEAL_QA_FLIGHT_TREE")==RealmSkyClosedQaPolicy.FlightTree&&RealmSkyClosedQaPolicy.Hex(Env("SEAL_QA_FLIGHT_REPORT_SHA256"),64)&&RealmSkyClosedQaPolicy.Hex(Env("SEAL_QA_FLIGHT_COMPARISON_SHA256"),64)&&RealmSkyClosedQaPolicy.Hex(Env("SEAL_QA_FLIGHT_PHASE_SHA256"),64),"exact R6 three native flight report digests required");
  }
  static void VerifyBuildTree(string projectRoot,string expected){
   var info=new System.Diagnostics.ProcessStartInfo("git","rev-parse HEAD^{tree}"){WorkingDirectory=projectRoot,UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
   using(var process=System.Diagnostics.Process.Start(info)){
    Require(process!=null,"git source tree verification process");
    string actual=process.StandardOutput.ReadToEnd().Trim();
    if(!process.WaitForExit(10000)){process.Kill();throw new InvalidOperationException("Closed QA source tree verification timeout.");}
    Require(process.ExitCode==0&&actual==expected,"exact reviewed build source tree");
   }
  }
  internal static void Prepare(string projectRoot){
   ValidateEnvironment();
   string origin=Env("SEAL_TESTER_ORIGIN"),tree=Env("SEAL_TESTER_BUILD_TREE");
   VerifyBuildTree(projectRoot,tree);
   var existing=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
   Require(!existing.Any(x=>PlayerDefines.Contains(x)||x=="SEAL_SKY_0596_GAMEPLAY_RECEIPT"),"no persistent QA/stage/receipt compile symbols");
   // Exact independently published R3 client prerequisites; the transport
   // postimage is the separate QA overlay upon that R3 source.
   Require(Hash(Read(Path.Combine(projectRoot,"Assets/Scripts/Runtime/RealmSkyPresence.cs")))=="21bd1b591ff90f86e1bfec89463d38fc7e577e8c40f67be0fdda3d80534cf2fd","exact reviewed R3 presence source prerequisite");
   Require(Hash(Read(Path.Combine(projectRoot,"Assets/Scripts/Runtime/RealmCoopMode.cs")))=="e1e2c29a9f6bb9a4e0fc7ecee04d4d3e62301ffb048010bd1feae99c4e277d0d","exact reviewed R3 mode source prerequisite");
   var originProof=EvidenceDir(projectRoot,"visual");
   // These raw files come from the verified official green V2 artifact, not
   // newly manufactured JSON. Immutable exact SHA256 for underlying evidence.
   var oldStructural=Read(Path.Combine(originProof,"structural-safety-report.json"));
   var oldVisual=Read(Path.Combine(originProof,"acceptance","visual-review.json"));
   Require(Hash(oldStructural)==RealmSkyClosedQaPolicy.StructuralReportSha256&&Hash(oldVisual)==RealmSkyClosedQaPolicy.VisualReportSha256,"exact official native evidence digests");
   Require(File.ReadAllText(Path.Combine(originProof,"acceptance",".visual-capture.success")).Trim()=="Sky0596 actual native visual captures=130; sites=58; manual-review=pending; flight-respawn=pending; activation=off; receipt=absent","actual visual marker");
   var vr=Parse<Visual>(oldVisual);
   Require(vr!=null&&vr.schema=="sky0596-visual-capture-v1"&&vr.structuralPass&&vr.captureEvidenceComplete&&!vr.activation&&!vr.productionEligible&&!vr.manualApproved&&!vr.receiptGenerated&&vr.sites==58&&vr.hostReviewSites==58&&vr.capturedFrames==130&&vr.nativeBodies==22&&vr.structuralReportSha256==RealmSkyClosedQaPolicy.StructuralReportSha256&&vr.manifestSha256==RealmSkyClosedQaPolicy.ManifestSha256&&vr.structuralProxySha256==RealmSkyClosedQaPolicy.ProxySha256,"actual visual capture only");
   // Exact independently green R6 archive, not user-created JSON. Both
   // sole ordinary and additional eight-phase validators remain strict;
   // these are stage-off rig/contact controls, never gameplay approval.
   string flightTree=Env("SEAL_QA_FLIGHT_TREE"),flightHash=Env("SEAL_QA_FLIGHT_REPORT_SHA256"),comparisonHash=Env("SEAL_QA_FLIGHT_COMPARISON_SHA256"),phaseHash=Env("SEAL_QA_FLIGHT_PHASE_SHA256");
   Require(flightTree==RealmSkyClosedQaPolicy.FlightTree&&RealmSkyClosedQaPolicy.Hex(flightHash,64)&&RealmSkyClosedQaPolicy.Hex(comparisonHash,64)&&RealmSkyClosedQaPolicy.Hex(phaseHash,64),"exact R6 three report digests");
   Require(GitBlob(Read(Path.Combine(projectRoot,"Assets/Scripts/Runtime/RealmFlightVisual.cs")))=="d9f90414df19f1178e6c3fb4e4c7e9976fb6a6d4","exact green R6 flight runtime");
   var flightDir=EvidenceDir(projectRoot,"flight");
   byte[] official=Read(Path.Combine(flightDir,"official-r6-artifact.zip"));
   Require(official.Length==323710&&Hash(official)==RealmSkyClosedQaPolicy.FlightArtifactSha256,"exact official R6 artifact bytes");
   byte[] flightRaw,comparisonRaw,phaseRaw;
   using(var zip=new ZipArchive(new MemoryStream(official,false),ZipArchiveMode.Read)){
    Require(zip.Entries.Count==3,"exact official flight evidence files only");
    flightRaw=ReportEntry(zip,"native-flight-pose-report.json");comparisonRaw=ReportEntry(zip,"comparative-bvh-report.json");phaseRaw=ReportEntry(zip,"phase-sweep-bvh-report.json");
   }
   Require(Hash(flightRaw)==flightHash&&Hash(comparisonRaw)==comparisonHash&&Hash(phaseRaw)==phaseHash,"exact reviewed flight artifact entry digests");
   var fr=Parse<Flight>(flightRaw);var cmp=Parse<FlightComparison>(comparisonRaw);var phase=Parse<FlightComparison>(phaseRaw);
   Require(fr!=null&&fr.schema=="sky0596-native-flight-pose-draft-v1"&&fr.fixtures==20&&fr.paired==2456&&fr.airTicks==2376&&fr.phaseSweepFixtures==40&&fr.phaseSweepPaired==1384&&fr.phaseSweepAirTicks==7128&&!fr.activation&&!fr.productionEligible&&!fr.receiptGenerated&&fr.activeFlightControls=="PENDING_REAL_GAMEPLAY_STAGE_OFF"&&fr.activeRecoveryRespawn=="PENDING_REAL_GAMEPLAY_STAGE_OFF","actual native stage-off flight report 20+40 fixtures");
   Require(cmp!=null&&cmp.summary!=null&&cmp.summary.nativeCapturePairs==2456&&cmp.summary.bodyWingGroupComparisons==19648&&cmp.summary.rawAdded==39&&cmp.summary.rawRemoved==143632&&cmp.summary.meaningfulAdded==0&&cmp.summary.groupsWithMeaningful==0&&cmp.summary.maxNumericEnvelopeM>=0&&cmp.summary.maxNumericEnvelopeM<=1e-5f&&!cmp.summary.activation&&!cmp.summary.productionEligible&&cmp.summary.activeFlightControls=="PENDING_REAL_GAMEPLAY_STAGE_OFF"&&cmp.summary.activeRecoveryRespawn=="PENDING_REAL_GAMEPLAY_STAGE_OFF","actual independent ordinary stage-off geometry comparison");
   Require(phase!=null&&phase.summary!=null&&phase.summary.nativeCapturePairs==1384&&phase.summary.bodyWingGroupComparisons==11072&&phase.summary.rawAdded==41&&phase.summary.rawRemoved==111372&&phase.summary.meaningfulAdded==0&&phase.summary.groupsWithMeaningful==0&&phase.summary.maxNumericEnvelopeM>=0&&phase.summary.maxNumericEnvelopeM<=1e-5f&&!phase.summary.activation&&!phase.summary.productionEligible,"actual independent eight-phase stage-off geometry comparison");
   // Rerun the exact complete stage-off native structural suite in the actual
   // player-build checkout before enabling player-only symbols. No fake pass.
   RealmSkyStructuralReviewCi.Run();StageOff();
   var current=Read(Path.Combine(projectRoot,"Builds","Sky0596-native-review","structural-safety-report.json"));
   // Native instance IDs may differ across editor runs. Keep prior immutable
   // green artifact hash and the newly verified report hash separately.
   string freshHash=Hash(current);
   var sr=Parse<RealmSkyStructuralAcceptance.Report>(current);
   Require(sr!=null&&sr.manifestSha256==RealmSkyClosedQaPolicy.ManifestSha256&&sr.structuralProxySha256==RealmSkyClosedQaPolicy.ProxySha256&&sr.nativePhysicsPass&&!sr.activation&&!sr.releaseEligible&&sr.failures==0&&sr.structuralBoxes==1608&&sr.hostReviewSites==58&&sr.routeClear==124030&&sr.guardClear==41786&&sr.stepLaneClear==120&&sr.stepTransitionContacts==108&&sr.landingConnected==185&&sr.entryConnected==76&&sr.npcClear==22&&sr.actionClear==34,"actual current checkout structural coverage");
   var manifest=Resources.Load<TextAsset>(RealmSkyAssetPlacement.ManifestPath);var proxy=Resources.Load<TextAsset>(RealmSkyStructuralProxy.CatalogPath);
   Require(manifest&&proxy&&Hash(manifest.bytes)==RealmSkyClosedQaPolicy.ManifestSha256&&Hash(proxy.bytes)==RealmSkyClosedQaPolicy.ProxySha256,"exact unchanged candidate assets");
   Require(!File.Exists(Resource)&&!File.Exists(Resource+".meta"),"never overwrite an existing permit/resource");
   permit=new RealmSkyClosedQaPermit.Data{schema=RealmSkyClosedQaPolicy.Schema,package=RealmSkyClosedQaPolicy.Package,version=RealmSkyClosedQaPolicy.Version,origin=origin,reviewTree=RealmSkyClosedQaPolicy.ReviewTree,
    manifestSha256=RealmSkyClosedQaPolicy.ManifestSha256,structuralProxySha256=RealmSkyClosedQaPolicy.ProxySha256,structuralReportSha256=RealmSkyClosedQaPolicy.StructuralReportSha256,visualReportSha256=RealmSkyClosedQaPolicy.VisualReportSha256,
    flightTree=flightTree,flightArtifactSha256=RealmSkyClosedQaPolicy.FlightArtifactSha256,flightReportSha256=flightHash,flightComparisonSha256=comparisonHash,flightPhaseSha256=phaseHash,flightFixtures=20,flightPairs=2456,flightAirTicks=2376,phaseFixtures=40,phasePairs=1384,phaseAirTicks=7128,buildTree=tree,freshStructuralReportSha256=freshHash,sites=76,structuralBoxes=1608,paths=94,standing=124030,guards=41786,landings=185,entries=76,npcBodies=22,actions=34,stepLanes=120,visualFrames=130,manualFlags=58,
    structuralNativePass=true,visualNativePass=true,flightStageOffPass=true,syntheticOnly=false,realEmailMode=true,activeQaOnly=true,productionEligible=false,manualApproved=false,receiptGenerated=false};
   Require(RealmSkyClosedQaPermit.ValidData(permit),"QA-only permit schema");
   ownsPermit=true;File.WriteAllText(Resource,JsonUtility.ToJson(permit,true));AssetDatabase.ImportAsset(Resource,ImportAssetOptions.ForceSynchronousImport);
   Require(Resources.Load<TextAsset>(RealmSkyClosedQaPolicy.PermitPath),"imported QA-only permit");
   prevId=PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);prevVersion=PlayerSettings.bundleVersion;prevCode=PlayerSettings.Android.bundleVersionCode;prevName=PlayerSettings.productName;prevKeystore=PlayerSettings.Android.useCustomKeystore;prevBundle=EditorUserBuildSettings.buildAppBundle;ownsSettings=true;
   PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,RealmSkyClosedQaPolicy.Package);
   PlayerSettings.bundleVersion=RealmSkyClosedQaPolicy.Version;PlayerSettings.Android.bundleVersionCode=RealmSkyClosedQaPolicy.VersionCode;PlayerSettings.productName="Seal of Depths — CLOSED TESTER 0.59.6";
   PlayerSettings.Android.useCustomKeystore=false;EditorUserBuildSettings.buildAppBundle=false;
  }
  internal static string ExactOutput(string projectRoot,string requested){
   string expected=Path.GetFullPath(Path.Combine(projectRoot,"Builds","ClosedTester","SealOfDepths-Unity-0.59.6-closed-tester.apk"));
   Require(Path.GetFullPath(requested)==expected,"QA output must use distinct exact artifact path");return expected;
  }
  internal static void Complete(string projectRoot,string output,BuildReport report){
   Require(ownsSettings&&permit!=null&&report.summary.result==BuildResult.Succeeded&&File.Exists(output)&&PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android)==RealmSkyClosedQaPolicy.Package&&PlayerSettings.bundleVersion==RealmSkyClosedQaPolicy.Version&&PlayerSettings.Android.bundleVersionCode==RealmSkyClosedQaPolicy.VersionCode&&!PlayerSettings.Android.useCustomKeystore,"isolated Android build identity");
   string dir=Path.Combine(projectRoot,"Builds","ClosedTester");Directory.CreateDirectory(dir);
   string sha;using(var stream=File.OpenRead(output))using(var h=SHA256.Create())sha=BitConverter.ToString(h.ComputeHash(stream)).Replace("-","").ToLowerInvariant();
   var e=new BuildEvidence{package=RealmSkyClosedQaPolicy.Package,version=RealmSkyClosedQaPolicy.Version,versionCode=RealmSkyClosedQaPolicy.VersionCode,apkBytes=new FileInfo(output).Length,apkSha256=sha,buildTree=permit.buildTree,manifestSha256=permit.manifestSha256,structuralProxySha256=permit.structuralProxySha256,structuralReportSha256=permit.structuralReportSha256,visualReportSha256=permit.visualReportSha256,flightTree=permit.flightTree,flightArtifactSha256=permit.flightArtifactSha256,flightReportSha256=permit.flightReportSha256,flightComparisonSha256=permit.flightComparisonSha256,flightPhaseSha256=permit.flightPhaseSha256,freshStructuralReportSha256=permit.freshStructuralReportSha256};
   File.WriteAllText(Path.Combine(dir,"closed-tester-build-candidate.json"),JsonUtility.ToJson(e,true));
   // No production build marker, no release/signing/feed action.
  }
  internal static void Cleanup(){
   try{
    if(ownsSettings){
     PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android,prevId);PlayerSettings.bundleVersion=prevVersion;PlayerSettings.Android.bundleVersionCode=prevCode;PlayerSettings.productName=prevName;
     PlayerSettings.Android.useCustomKeystore=prevKeystore;EditorUserBuildSettings.buildAppBundle=prevBundle;
    }
   }finally{
    if(ownsPermit){AssetDatabase.DeleteAsset(Resource);if(File.Exists(Resource))File.Delete(Resource);if(File.Exists(Resource+".meta"))File.Delete(Resource+".meta");}
    ownsSettings=ownsPermit=false;permit=null;
   }
  }
 }
}
