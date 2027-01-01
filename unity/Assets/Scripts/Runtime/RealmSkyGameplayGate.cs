using System;
using UnityEngine;
namespace SealUnity {
 // No receipt is included. Only the exact native CI + full gameplay/Android
 // acceptance may produce a build-generated V2 receipt and immutable proof.
 internal static class RealmSkyGameplayGate {
  [Serializable] sealed class Receipt {
   public string schema,world,manifestSha256,structuralProxySha256,structuralSafetyReportSha256,nativeReviewTree,gameplayTree;
   public int revision,buildings,paths,floorRays,npcBodies,gameplayAnchors,structuralRouteSamples,structuralRouteClear,structuralGuardTests,structuralGuardClear,structuralAscendingRoutes,structuralStepLaneTests,structuralStepLaneClear,structuralArrivalCaps,structuralArrivalCapsClear,structuralLandingsConnected,structuralEntriesConnected,structuralNpcClear,structuralActionClear,structuralHostReviewSites;
   public bool scenePhysics,structuralCollision,structuralNativePhysicsPass,saveMigration,androidPlayer;
  }
  static bool Hex(string s,int n){if(s==null||s.Length!=n)return false;foreach(char c in s)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;return true;}
  static bool ApprovedStructuralCatalog(){
   var c=RealmSkyStructuralProxy.Read();
   foreach(var e in c.entries)if(!e.approved||e.hostBlockers==null||e.hostBlockers.Length!=0||e.boxes==null||e.boxes.Length<1||e.boxes.Length>48)return false;
   return c.entries.Length==76;
  }
  internal static bool Verified(){
#if SEAL_SKY_0596_STAGED && SEAL_SKY_0596_NPC_STAGE && SEAL_SKY_0596_GAMEPLAY_RECEIPT
   var resource=Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt");
   var manifest=Resources.Load<TextAsset>(RealmSkyAssetPlacement.ManifestPath);
   var proxy=Resources.Load<TextAsset>(RealmSkyStructuralProxy.CatalogPath);if(!resource||!manifest||!proxy)return false;
   try{
    var r=JsonUtility.FromJson<Receipt>(resource.text);
    string Digest(TextAsset a){using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(a.bytes)).Replace("-","").ToLowerInvariant();}
    string digest=Digest(manifest);
    return r!=null&&r.schema=="sky0596-gameplay-native-v3"&&r.world==RealmSkyPresence.World&&r.revision==RealmSkyPresence.Revision&&
      Hex(r.manifestSha256,64)&&r.manifestSha256==digest&&Hex(r.nativeReviewTree,40)&&Hex(r.gameplayTree,40)&&r.nativeReviewTree==RealmSkyGameplayBuildProof.NativeTree&&r.gameplayTree==RealmSkyGameplayBuildProof.GameplayTree&&r.manifestSha256==RealmSkyGameplayBuildProof.ManifestSha256&&r.structuralProxySha256==Digest(proxy)&&r.structuralProxySha256==RealmSkyGameplayBuildProof.StructuralProxySha256&&
      Hex(r.structuralSafetyReportSha256,64)&&r.structuralSafetyReportSha256==RealmSkyGameplayBuildProof.StructuralSafetyReportSha256&&ApprovedStructuralCatalog()&&
      r.structuralNativePhysicsPass&&r.structuralRouteSamples==124030&&r.structuralRouteSamples==r.structuralRouteClear&&r.structuralGuardTests==41786&&r.structuralGuardTests==r.structuralGuardClear&&r.structuralAscendingRoutes==24&&r.structuralStepLaneTests==120&&r.structuralStepLaneClear==120&&r.structuralArrivalCaps==3&&r.structuralArrivalCapsClear==3&&r.structuralLandingsConnected==185&&r.structuralEntriesConnected==76&&r.structuralNpcClear==22&&r.structuralActionClear==34&&r.structuralHostReviewSites==0&&
      r.buildings==76&&r.paths==94&&r.floorRays==18800&&r.npcBodies==22&&r.gameplayAnchors==34&&r.scenePhysics&&r.structuralCollision&&r.saveMigration&&r.androidPlayer;
   }catch{return false;}
#else
   return false;
#endif
  }
 }
}

