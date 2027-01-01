using System;
using UnityEngine;
namespace SealUnity {
 public sealed class RealmSkyStructuralProxy:MonoBehaviour {
  public const string CatalogPath="Sky0596/structural_proxy_candidates";
  [Serializable] public sealed class Catalog {public string schema;public Entry[] entries;}
  [Serializable] public sealed class Entry {public int id;public bool approved;public string nativeSha256,sourceGLBsha256;public ProxyBox[] boxes;public string[] hostBlockers;}
  [Serializable] public sealed class ProxyBox {public string role,sourceGroup;public float[] center,size;}
  static Catalog catalog;
  public static Catalog Read(){
   if(catalog!=null)return catalog;
   var text=Resources.Load<TextAsset>(CatalogPath);RealmSkyAssetPlacement.Require(text,"structural catalog");
   var c=JsonUtility.FromJson<Catalog>(text.text);RealmSkyAssetPlacement.Require(c!=null&&c.schema=="sky0596-structural-proxy-review-v1"&&c.entries!=null&&c.entries.Length==76,"structural catalog identity");
   var ids=new System.Collections.Generic.HashSet<int>();foreach(var e in c.entries)RealmSkyAssetPlacement.Require(e.id>=1&&e.id<=76&&ids.Add(e.id)&&e.boxes!=null&&e.boxes.Length>0,"structural entry "+e.id);
   return catalog=c;
  }
  public static Transform Build(Transform site,Transform building,RealmSkyAssetPlacement.Entry manifest,bool isolatedReview,bool closedQa=false){
   var e=Array.Find(Read().entries,x=>x.id==manifest.id);
   RealmSkyAssetPlacement.Require(e!=null&&e.sourceGLBsha256==manifest.levels[0].sha256,"proxy source identity "+manifest.id);
   if(closedQa){
#if SEAL_SKY_0596_CLOSED_QA
    RealmSkyAssetPlacement.Require(!isolatedReview&&RealmSkyClosedQaPermit.SessionReady&&!site.gameObject.activeInHierarchy&&!e.approved&&e.hostBlockers!=null&&e.boxes.Length<=48,"closed QA native candidate only "+manifest.id);
#else
    throw new InvalidOperationException("closed QA is not compiled");
#endif
   }else{
    RealmSkyAssetPlacement.Require(isolatedReview||e.approved&&e.hostBlockers!=null&&e.hostBlockers.Length==0&&e.boxes.Length<=48,"structural review incomplete "+manifest.id);
    if(isolatedReview)RealmSkyAssetPlacement.Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!site.gameObject.activeInHierarchy,"isolated inactive QA only");
   }
   var lod=building.Find("LOD0");RealmSkyAssetPlacement.Require(lod,"normalized LOD0");
   Vector3 Marker(string n)=>site.InverseTransformPoint(RealmSkyAssetPlacement.Marker(lod,n).position);
   var o=Marker("ru_axis_origin");var x=Marker("ru_axis_x")-o;var y=o-Marker("ru_axis_front");var z=Marker("ru_axis_up")-o;
   RealmSkyAssetPlacement.Require(o.magnitude<.03f&&Mathf.Abs(Mathf.Abs(x.x)-1)<.015f&&Vector3.Distance(y,Vector3.forward)<.015f&&Vector3.Distance(z,Vector3.up)<.015f,"proxy frame");
   var group=new GameObject("Structure proxy "+manifest.id).transform;group.SetParent(site,false);group.gameObject.AddComponent<RealmSkyStructuralProxy>();
   foreach(var b in e.boxes){
    var c=RealmSkyAssetPlacement.V(b.center);var a=RealmSkyAssetPlacement.V(b.size);
    RealmSkyAssetPlacement.Require(a.x>=.0249f&&a.y>=.0249f&&a.z>=.0449f&&c.z-a.z*.5f>=-.002f,"proxy size/metres "+manifest.id);
    var child=new GameObject("Structural "+b.role).transform;child.SetParent(group,false);child.localPosition=o+x*c.x+y*c.y+z*c.z;
    var box=child.gameObject.AddComponent<BoxCollider>();box.size=new Vector3(a.x,a.z,a.y);
   }
   return group;
  }
 }
}
