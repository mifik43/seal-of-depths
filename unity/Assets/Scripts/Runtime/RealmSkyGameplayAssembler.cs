using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity {
 internal static class RealmSkyGameplayAssembler {
  internal static bool TryRegister(DemoBootstrap game,DemoPalette palette,bool resumeClosedQa=false){
#if SEAL_SKY_0596_CLOSED_QA
   if(!game||!RealmSkyClosedQaPermit.SessionReady||!RealmCoopMode.SkyCapabilityReady(game))return false;
#else
   if(resumeClosedQa||!game||!RealmSkyGameplayGate.Verified()||!RealmCoopMode.SkyCapabilityReady(game))return false;
#endif
   var owner=new GameObject("Sky gameplay transaction");owner.transform.SetParent(game.transform,false);
   var stage=owner.AddComponent<RealmSkyTravelStage>();bool registered=false;
   try{
    var layout=new RealmSkyTravelLayout(true);
    int paths=0;foreach(var path in layout.AllPaths())paths++;
    RealmSkyAssetPlacement.Require(paths==94,"playable route count");
    var manifest=RealmSkyAssetPlacement.ReadManifest();
    foreach(var c in layout.Cities)foreach(var n in c.Nodes){
     var e=Array.Find(manifest.entries,x=>x.id==n.Id);
     RealmSkyAssetPlacement.Require(e!=null&&Mathf.Abs(e.radius-n.Radius)<.001f&&Vector3.Distance(RealmSkyAssetPlacement.V(e.position),new Vector3(n.Local.X,n.Local.Y,n.Local.Z))<.001f,"playable site identity "+n.Id);
    }
    var deck=Resources.Load<Material>("Sky0596/Materials/b_path");var rail=Resources.Load<Material>("Sky0596/Materials/b_wood");
#if SEAL_SKY_0596_CLOSED_QA
    stage.Build(layout,RealmSkyAssetPlacement.BuildClosedQaCity,deck,rail);
#else
    stage.Build(layout,RealmSkyAssetPlacement.BuildPlayableCity,deck,rail);
#endif
    // Keep parent inactive while role claims and action anchors are built.
    stage.Root.SetParent(owner.transform,true);
    bool Node(int city,int id){try{return RealmSkyGameplayPlan.Island(stage.Cities[city],id);}catch{return false;}}
#if SEAL_SKY_0596_CLOSED_QA
    if(!RealmSkyNpcR2.TryActivateClosedQa(r=>Resources.Load<TextAsset>(r),Node))throw new InvalidOperationException("closed QA R2 resource validation");
#else
    if(!RealmSkyNpcR2.TryActivate(RealmSkyGameplayGate.Verified(),RealmSkyGameplayGate.Verified(),r=>Resources.Load<TextAsset>(r),Node))throw new InvalidOperationException("R2 resource validation");
#endif
    game.SceneWorld.BuildSkyGameplay(game,palette,stage.Cities);
    int authored=0,sites=0,decks=0;
    foreach(var city in stage.Cities){
     foreach(var avatar in city.GetComponentsInChildren<RealmVisualAvatar>(true))if(avatar.AuthoredRenderers!=null&&avatar.AuthoredRenderers.Length>0)authored++;
     foreach(var t in city.GetComponentsInChildren<Transform>(true)){
      if(t.name.StartsWith("Sky island ",StringComparison.Ordinal))sites++;
      if(t.name=="Island ground collision/visible deck"&&t.GetComponent<MeshCollider>()&&t.GetComponent<MeshCollider>().sharedMesh)decks++;
     }
    }
    RealmSkyAssetPlacement.Require(authored==22&&sites==76&&decks==76,"all playable native roles/sites/decks");
    stage.Root.gameObject.SetActive(true); // Each of its three city children and routes still inactive.
    registered=stage.TryRegister(game,resumeClosedQa);
    return registered;
   }catch(Exception e){Debug.LogWarning("Sky gameplay fallback; stage rejected: "+e.Message);return false;}
   finally{if(!registered){RealmSkyNpcR2.Deactivate();stage.Clear();UnityEngine.Object.Destroy(owner);}}
  }
 }
}
