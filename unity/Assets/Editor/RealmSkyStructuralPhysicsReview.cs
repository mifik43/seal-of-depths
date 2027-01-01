using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SealUnity.RealmSkyTravelLayout;
namespace SealUnity.Editor {
 public static class RealmSkyStructuralPhysicsReview {
  static Vector3 V(Point p)=>new Vector3(p.X,p.Y,p.Z);
  static void Require(bool b,string s){if(!b)throw new InvalidOperationException("Structural QA: "+s);}
  static bool BodyHits(PhysicsScene physics,Vector3 at,float radius){
   var hits=new Collider[128];int n=physics.OverlapCapsule(at+Vector3.up*.39f,at+Vector3.up*1.41f,radius,hits,~0,QueryTriggerInteraction.Ignore);
   if(n==hits.Length)throw new InvalidOperationException("Structural QA overlap truncated");
   for(int i=0;i<n;i++)if(hits[i]&&hits[i].GetComponentInParent<RealmSkyStructuralProxy>())return true;return false;
  }
  [MenuItem("Seal of Depths/Private 0.59.6/Test structural collision candidate")]
  public static void Run(){
   Require(!RealmSkyTravelRuntime.StageCompileEnabled,"never use live stage");
   var layout=new RealmSkyTravelLayout(true);
   var scene=EditorSceneManager.NewPreviewScene();GameObject owner=null;RealmSkyTravelStage stage=null;
   try{
    var phy=RealmSkyArchitectureSmoke.RequireIsolatedPreview(scene);owner=new GameObject("Isolated structural review");SceneManager.MoveGameObjectToScene(owner,scene);stage=owner.AddComponent<RealmSkyTravelStage>();
    stage.Build(layout,RealmSkyAssetPlacement.BuildNativeGameplayReviewCity,Resources.Load<Material>("Sky0596/Materials/b_path"),Resources.Load<Material>("Sky0596/Materials/b_wood"));
    SceneManager.MoveGameObjectToScene(stage.Root.gameObject,scene);
    foreach(var c in stage.Cities)c.gameObject.SetActive(true);stage.Causeways.gameObject.SetActive(true);stage.Root.gameObject.SetActive(true);
    Physics.SyncTransforms();phy.Simulate(.02f);
    int sites=stage.Root.GetComponentsInChildren<RealmSkyStructuralProxy>().Length,paths=0,rays=0,blocked=0,arrivals=0;
    foreach(var p in layout.AllPaths()){
     paths++;
     for(int i=1;i<=200;i++){
      float run=p.Length*i/201f;float y=p.FloorAt(run);var at=V(p.At(run,y));
      Require(phy.Raycast(at+Vector3.up*.14f,Vector3.down,out var hit,.4f,~0,QueryTriggerInteraction.Ignore),"floor missing");
      if(Math.Abs(hit.point.y-y)>.21f||BodyHits(phy,at,.29f))blocked++;
      rays++;
     }
    }
    foreach(var c in layout.Cities){if(BodyHits(phy,V(layout.Arrival(c.Area))-Vector3.up*.12f,.29f))blocked++;arrivals++;}
    int npc=0;foreach(var row in RealmSkyNpcR2.Rows){
     Require(RealmSkyNpcR2Placement.Get(row.Id,out var p),"NPC placement");
     var at=new Vector3(layout.Cities[p.City].OriginX+p.SiteX+p.X,p.SiteY+p.Y,p.SiteZ+p.Z);if(BodyHits(phy,at,.35f))blocked++;npc++;
    }
    int actions=0;foreach(var p in RealmSkyGameplayPlan.ReviewAnchors){
     var c=layout.Cities[p.Node<=40?0:p.Node<=58?1:2];var n=c.Get(p.Node);var at=V(c.World(n))+new Vector3(p.X,0,p.Z);
     if(BodyHits(phy,at,.65f))blocked++;actions++;
    }
    Require(sites==76&&paths==94&&rays==18800&&arrivals==3&&npc==22&&actions==34,"coverage counts");
    Require(blocked==0,"proxy obstructs "+blocked+" sampled body positions; candidate NOT approved");
    Debug.Log("Sky0596 structural review geometry pass: 76 sites, 94 paths, 18800 floor/body samples, 3 arrivals, 22 NPC anchors, 34 action anchors. Actual action props, roof-flight and manual host flags separate; no receipt/approval generated.");
   }finally{if(stage)stage.Clear();if(owner)UnityEngine.Object.DestroyImmediate(owner);EditorSceneManager.ClosePreviewScene(scene);}
  }
 }
}
