using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SealUnity.RealmSkyAssetPlacement;
namespace SealUnity.Editor {
 // Native Unity only. Separate local physics scene, never old world/save.
 public static class RealmSkyArchitectureSmoke {
  static readonly string[] Cities={"Белогорье","Ветровая пристань","Облачные сады"};
  internal static PhysicsScene RequireIsolatedPreview(Scene scene){
   Require(scene.IsValid()&&EditorSceneManager.IsPreviewScene(scene),"valid editor preview scene");
   var physics=scene.GetPhysicsScene();Require(physics.IsValid()&&!physics.Equals(Physics.defaultPhysicsScene),"distinct local 3D physics scene");
   GameObject sentinel=null;try{
    sentinel=new GameObject("Local preview physics isolation sentinel");SceneManager.MoveGameObjectToScene(sentinel,scene);sentinel.transform.position=new Vector3(0,10000,0);var box=sentinel.AddComponent<BoxCollider>();Physics.SyncTransforms();var ray=sentinel.transform.position+Vector3.up*2;
    Require(physics.Raycast(ray,Vector3.down,out var hit,4f)&&hit.collider==box,"preview sentinel positive ray");Require(!Physics.defaultPhysicsScene.Raycast(ray,Vector3.down,out _,4f),"preview sentinel absent from default physics");
   }finally{if(sentinel)UnityEngine.Object.DestroyImmediate(sentinel);Physics.SyncTransforms();}
   return physics;
  }
  [MenuItem("Seal of Depths/Private 0.59.6/Test staged Sky ground")]
  public static void Run(){
   var m=ReadManifest();var scene=EditorSceneManager.NewPreviewScene();GameObject root=null;int checkedSites=0;
   try{var physics=RequireIsolatedPreview(scene);root=new GameObject("Isolated smoke root");SceneManager.MoveGameObjectToScene(root,scene);for(int ci=0;ci<Cities.Length;ci++){var stage=BuildCity(root.transform,ci);Require(!stage.gameObject.activeSelf,"private stage disabled");stage.gameObject.SetActive(true);Physics.SyncTransforms();int local=0;foreach(var e in m.entries){if(e.city!=Cities[ci])continue;local++;checkedSites++;var site=stage.Find("Sky island "+e.id+" "+e.label);Require(site,"native site");Require(Vector3.Distance(site.localPosition,V(e.position))<.0001f,"unchanged center");var expected=stage.TransformPoint(V(e.position));Transform floor=null;int floorMatches=0;foreach(Transform child in site){if(child.name=="Island ground collision/visible deck"){floor=child;floorMatches++;}}Require(floorMatches==1&&floor,"unique direct physical deck "+e.id);var meshCollider=floor.GetComponent<MeshCollider>();var meshRenderer=floor.GetComponent<MeshRenderer>();var meshFilter=floor.GetComponent<MeshFilter>();Require(meshCollider&&meshRenderer&&meshFilter&&meshFilter.sharedMesh&&meshCollider.sharedMesh==meshFilter.sharedMesh,"visible physical deck "+e.id);var at=expected+Vector3.right*(.93f*e.radius)+Vector3.up*3;Require(physics.Raycast(at,Vector3.down,out var hit,4f),"deck edge ray "+e.id);Require(hit.collider.transform==floor&&Mathf.Abs(hit.point.y-expected.y)<.015f,"ground height "+e.id);at=expected+Vector3.right*(e.radius+.55f)+Vector3.up*3;Require(!physics.Raycast(at,Vector3.down,out _,4f),"no invisible outside ground "+e.id);int active=0;foreach(var c in site.GetComponentsInChildren<Collider>(true))if(c.enabled&&c.gameObject.activeInHierarchy)active++;Require(active==1,"only visible physical disk enabled");Require(!e.activationApproved,"still private");}Require(stage.childCount==local,"city islands");UnityEngine.Object.DestroyImmediate(stage.gameObject);}Require(checkedSites==76,"all grounds");Debug.Log("Sky0596 NATIVE isolated ground smoke passed; buildings/bridges/navigation/Android separate gates.");}
   finally{if(root)UnityEngine.Object.DestroyImmediate(root);EditorSceneManager.ClosePreviewScene(scene);}
  }
 }
}
