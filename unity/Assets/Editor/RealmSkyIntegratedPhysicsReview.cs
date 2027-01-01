using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SealUnity.RealmSkyTravelLayout;
namespace SealUnity.Editor {
 // Editor-only private QA. A successful ray test is not a gameplay activation credential.
 public static class RealmSkyIntegratedPhysicsReview {
  static void Require(bool ok,string detail){if(!ok)throw new InvalidOperationException("Sky0596 integrated review: "+detail);}
  static Vector3 V(Point p)=>new Vector3(p.X,p.Y,p.Z);
  [MenuItem("Seal of Depths/Private 0.59.6/Test integrated B travel physics")]
  public static void Run(){
   Require(!RealmSkyTravelRuntime.StageCompileEnabled,"never run with gameplay stage enabled");
   // Actual imported prefabs, serialized materials, and original disk ground required.
   var deck=Resources.Load<Material>("Sky0596/Materials/b_path");
   var rail=Resources.Load<Material>("Sky0596/Materials/b_wood");
   Require(deck&&rail,"build native materials before smoke");
   var layout=new RealmSkyTravelLayout(true);
   var m=RealmSkyAssetPlacement.ReadManifest();
   foreach(var city in layout.Cities)foreach(var n in city.Nodes){
    var e=Array.Find(m.entries,x=>x.id==n.Id);
    Require(e!=null&&!e.activationApproved,"manifest review-only node "+n.Id);
    Require(Mathf.Abs(e.radius-n.Radius)<.001f&&Vector3.Distance(RealmSkyAssetPlacement.V(e.position),V(n.Local))<.001f,"QA radius/origin "+n.Id);
   }
   var scene=SceneManager.CreateScene("Private integrated Sky "+Guid.NewGuid().ToString("N"),new CreateSceneParameters(LocalPhysicsMode.Physics3D));
   var owner=new GameObject("Isolated stage owner");SceneManager.MoveGameObjectToScene(owner,scene);
   var stage=owner.AddComponent<RealmSkyTravelStage>();int paths=0,rays=0,arrivals=0;
   try{
    stage.Build(layout,RealmSkyAssetPlacement.BuildCityWithCosmetics,deck,rail);
    Require(stage.Root&&!stage.Root.gameObject.activeSelf,"inactive transaction root");
    SceneManager.MoveGameObjectToScene(stage.Root.gameObject,scene);
    foreach(var city in stage.Cities)Require(city&&!city.gameObject.activeSelf,"inactive city");
    Require(stage.Causeways&&!stage.Causeways.gameObject.activeSelf,"inactive intercity routes");
    // This local PhysicsScene alone is activated, never DemoBootstrap or global physics.
    foreach(var city in stage.Cities)city.gameObject.SetActive(true);
    stage.Causeways.gameObject.SetActive(true);stage.Root.gameObject.SetActive(true);
    Physics.SyncTransforms();
    var physics=scene.GetPhysicsScene();Require(physics.IsValid(),"isolated physics scene");
    physics.Simulate(.02f);
    foreach(var p in layout.AllPaths()){
     paths++;
     for(int i=1;i<=200;i++){
      float run=p.Length*i/201f;float y=p.FloorAt(run);var loc=V(p.At(run,y+.14f));
      Require(physics.Raycast(loc,Vector3.down,out var hit,.4f,~0,QueryTriggerInteraction.Ignore)&&
        hit.collider.transform.IsChildOf(stage.Root)&&Math.Abs(hit.point.y-y)<.21f,"walkable floor "+p.NodeA+"-"+p.NodeB+" run "+run);
      rays++;
     }
    }
    foreach(var city in layout.Cities){
     var at=V(layout.Arrival(city.Area));
     Require(physics.Raycast(at+Vector3.up*.25f,Vector3.down,out var h,.8f,~0,QueryTriggerInteraction.Ignore)&&
        h.collider.transform.IsChildOf(stage.Root)&&Math.Abs(h.point.y-(at.y-.12f))<.26f,"arrival floor "+city.Area);
     var hits=new Collider[32];
     Require(physics.OverlapCapsule(at+Vector3.up*.39f,at+Vector3.up*1.41f,.29f,hits,~0,QueryTriggerInteraction.Ignore)==0,"arrival standing capsule "+city.Area);
     arrivals++;
    }
    Require(paths==94&&rays==18800&&arrivals==3,"full QA coverage");
    Debug.Log("Sky0596 NATIVE isolated B + travel physics PASS: "+paths+" paths, "+rays+" floor rays, "+arrivals+" arrival capsules. NOT gameplay activation approval.");
   }finally{
    if(stage)stage.Clear();if(owner)UnityEngine.Object.DestroyImmediate(owner);
    EditorSceneManager.CloseScene(scene,true);
   }
  }
 }
}
