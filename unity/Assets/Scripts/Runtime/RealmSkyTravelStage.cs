using System;
using UnityEngine;
namespace SealUnity {
 // Bridge/asset staging contract. No automatic registration. Asset factory
 // is expected to be RealmSkyAssetPlacement.BuildCity from independent
 // importer candidate, returning an INACTIVE child with exact disk radius.
 public sealed class RealmSkyTravelStage:MonoBehaviour{
  public Transform[] Cities{get;private set;} public Transform Causeways{get;private set;}
  public Transform Root{get;private set;} public RealmSkyTravelLayout Layout{get;private set;}
  Material[] rainbow;
  public void Build(RealmSkyTravelLayout layout,Func<Transform,int,Transform> assetFactory,Material deck,Material rail){
   if(Root||layout==null||assetFactory==null||!deck||!rail)throw new InvalidOperationException("Staged builder requires verified input");
   Layout=layout;Root=new GameObject("STAGED SKY — NOT ACTIVATED").transform;Root.position=Vector3.zero;
   Root.gameObject.SetActive(false);Cities=new Transform[3];
   try{
    foreach(var c in layout.Cities){
     var city=new GameObject("Staged city "+c.Area).transform;city.SetParent(Root,false);city.localPosition=new Vector3(c.OriginX,0,0);city.gameObject.SetActive(false);Cities[c.Index]=city;
     var placed=assetFactory(city,c.Index);if(!placed||!placed.IsChildOf(city)||placed.gameObject.activeSelf)throw new InvalidOperationException("Asset adapter must return inactive stage");
     // Parent remains inactive; no live activation or old world mutation.
     placed.gameObject.SetActive(true);RealmSkyTravelGeometry.BuildCity(city,layout,c.Index,deck,rail);
    }
    rainbow=RealmSkyTravelGeometry.RainbowMaterials(deck);Causeways=RealmSkyTravelGeometry.BuildIntercity(Root,layout,rainbow,rail);Causeways.gameObject.SetActive(false);
   }catch{Clear();throw;}
  }
  bool registered;
  internal bool TryRegister(DemoBootstrap game,bool resumeClosedQa=false){
#if SEAL_SKY_0596_CLOSED_QA
   if(!game||!RealmSkyClosedQaPermit.SessionReady||!RealmCoopMode.SkyCapabilityReady(game))return false;
   registered=resumeClosedQa?game.TryRegisterClosedQaResume(Cities,Causeways,Layout):
    game.TryRegisterSkyTravel(Cities,Causeways,Layout,RealmSkyClosedQaPermit.Ready,RealmCoopMode.SkyCapabilityReady(game));return registered;
#else
   if(resumeClosedQa||!game||!RealmSkyGameplayGate.Verified()||!RealmCoopMode.SkyCapabilityReady(game))return false;
   registered=game.TryRegisterSkyTravel(Cities,Causeways,Layout,RealmSkyGameplayGate.Verified(),RealmCoopMode.SkyCapabilityReady(game));return registered;
#endif
  }
  public void Clear(){
   if(Root){if(Application.isPlaying)Destroy(Root.gameObject);else DestroyImmediate(Root.gameObject);Root=null;}
   if(rainbow!=null)foreach(var m in rainbow)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}
   rainbow=null;Cities=null;Causeways=null;Layout=null;
  }
  void OnDestroy(){if(registered)RealmSkyNpcR2.Deactivate();Clear();}
 }
}
