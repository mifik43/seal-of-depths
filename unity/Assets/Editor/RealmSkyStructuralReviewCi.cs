using System;
using System.IO;
using System.Security.Cryptography;
using UnityEditor;
using UnityEngine;
namespace SealUnity.Editor {
 // Stage-off licensed native test only. No BuildPipeline, Android build,
 // registration, save I/O, network, signing or production receipt.
 public static class RealmSkyStructuralReviewCi {
  const string BaseCompletion="Sky0596 native-review completed; architecture=76; routes=94; floor-rays=18800; arrivals=3; npc-bodies=22; wingwrap-binaries=22; activation=off";
  [Serializable] sealed class Evidence {
   public string schema="sky0596-structural-candidate-ci-v2",reportSha256,manifestSha256,structuralProxySha256;
   public int structuralBoxes,routeSamples,guardTests,hostReviewSites,ascendingRoutes,stepLaneTests,stepLaneClear,stepTransitionContacts;
   public bool nativePhysicsPass,productionEligible,activation;
  }
  static void Require(bool b,string detail){if(!b)throw new InvalidOperationException("Structural CI: "+detail);}
  static string Sha(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
  public static void Run(){
   string dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","Sky0596-native-review");
   Directory.CreateDirectory(dir);
   string marker=Path.Combine(dir,".structural-scene.success"),reportPath=Path.Combine(dir,"structural-safety-report.json"),evidencePath=Path.Combine(dir,"structural-native-review.json");
   foreach(string p in new[]{marker,reportPath,reportPath+".tmp",evidencePath,evidencePath+".tmp"})if(File.Exists(p))File.Delete(p);
   Require(!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"stage must remain off");
   Require(!Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt"),"no gameplay receipt");
   // Same tested base entrypoint imports actual architecture/NPC resources
   // and validates its 94 paths +22 bodies; no new player build.
   RealmSkyNativeReviewCi.Run();
   string baseMarker=Path.Combine(dir,".native-scene.success");
   Require(File.Exists(baseMarker)&&File.ReadAllText(baseMarker).Trim()==BaseCompletion,"base native test missing");
   RealmSkyStructuralAcceptance.Run();
   Require(File.Exists(reportPath),"expanded native report missing");
   var report=JsonUtility.FromJson<RealmSkyStructuralAcceptance.Report>(File.ReadAllText(reportPath));
   var manifest=Resources.Load<TextAsset>(RealmSkyAssetPlacement.ManifestPath);
   var proxy=Resources.Load<TextAsset>(RealmSkyStructuralProxy.CatalogPath);
   Require(manifest&&proxy,"report exact asset inputs");
   var catalog=RealmSkyStructuralProxy.Read();int boxes=0,flags=0;
   foreach(var e in catalog.entries){
    Require(e.boxes!=null&&e.boxes.Length>=1&&e.boxes.Length<=48,"budget "+e.id);
    boxes+=e.boxes.Length;if(e.hostBlockers!=null&&e.hostBlockers.Length>0)flags++;
   }
   Require(report!=null&&report.schema=="sky0596-structural-native-acceptance-v3"&&report.nativePhysicsPass&&!report.activation&&!report.releaseEligible&&report.failures==0,"native structural candidate failed");
   Require(report.manifestSha256==Sha(manifest.bytes)&&report.structuralProxySha256==Sha(proxy.bytes)&&report.structuralBoxes==boxes&&boxes==1608&&report.hostReviewSites==flags,"structural report asset/flags identity");
   Require(report.sites==76&&report.paths==94&&report.routeSamples==124030&&report.routeSamples==report.routeClear&&report.guardTests==41786&&report.guardTests==report.guardClear&&report.ascendingRoutes==24&&report.stepLaneTests==120&&report.stepLaneClear==120&&report.arrivalCapTests==3&&report.arrivalCapClear==3&&report.arrivals==3&&report.arrivalClear==3&&report.landingTargets==185&&report.landingConnected==185&&report.entryApproaches==76&&report.entryConnected==76&&report.npc==22&&report.npcClear==22&&report.actions==34&&report.actionClear==34,"coverage counters");
   Require(report.siteReports!=null&&report.siteReports.Length==76&&report.routeReports!=null&&report.routeReports.Length==94&&report.stepReports!=null&&report.stepReports.Length==120&&report.routeDiagnostics!=null,"per-site, route and dynamic step evidence");
   foreach(var step in report.stepReports)Require(step.passed&&step.grounded&&step.actualRise>0&&step.actualRise<=.35f&&step.contactCount>0,"actual step evidence");
   foreach(var d in report.routeDiagnostics)Require(d.verifiedTransition,"unresolved route diagnostic");
   Require(report.routeDiagnostics.Length==report.stepTransitionContacts,"transition diagnostic count");
   Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"no activation after QA");
   var evidence=new Evidence{reportSha256=Sha(File.ReadAllBytes(reportPath)),manifestSha256=report.manifestSha256,structuralProxySha256=report.structuralProxySha256,structuralBoxes=boxes,routeSamples=report.routeSamples,guardTests=report.guardTests,hostReviewSites=flags,ascendingRoutes=report.ascendingRoutes,stepLaneTests=report.stepLaneTests,stepLaneClear=report.stepLaneClear,stepTransitionContacts=report.stepTransitionContacts,nativePhysicsPass=true,productionEligible=false,activation=false};
   File.WriteAllText(evidencePath+".tmp",JsonUtility.ToJson(evidence,true));File.Move(evidencePath+".tmp",evidencePath);
   File.WriteAllText(marker,"Sky0596 structural native candidate review completed; actual-step-120=pass; activation=off; receipt=absent\n");
   Debug.Log("Sky0596 structural native candidate review completed; no player build, no production approval.");
  }
 }
}
