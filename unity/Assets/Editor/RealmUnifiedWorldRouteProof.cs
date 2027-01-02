using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SealUnity.Editor {
 // Isolated physical feasibility proof. Not a game world, not a save/load
 // implementation, no network/portal gameplay, no activation or APK.
 public static class RealmUnifiedWorldRouteProof {
  const float Start=3.75f, Tread=.65f, Width=3.20f, End=20.0f;
  const int Steps=20;
  const float Height=1.80f, Radius=.30f, Step=.30f, Skin=.03f;
  [Serializable] sealed class Leg {
   public string route; public int ticks, supportedTicks; public float targetRun,finalRun,initialFootY,finalFootY,expectedFootY,maxVerticalStep,maxLateral;
  }
  [Serializable] sealed class Result {
   public string scope="isolated_preview_physics_only",actualGameplay="PENDING",streaming="PENDING",monsters="PENDING",guardCombat="PENDING";
   public int physicalSpokes,returnTrips,controllerInitialPlacement=1,mandatoryTeleports;
   public bool activation=false,productionEligible=false,receiptGenerated=false;
   public Leg[] legs;
  }
  readonly struct Route {
   public readonly string Name; public readonly Vector3 Dir; public readonly float Rise; public readonly bool Covered;
   public Route(string name,Vector3 direction,float rise,bool covered){Name=name;Dir=direction;Rise=rise;Covered=covered;}
   public Vector3 Side=>new Vector3(-Dir.z,0,Dir.x);
   public float Run(Vector3 p)=>Vector3.Dot(p,Dir);
   public float FootY=>Steps*Rise;
  }
  static Route[] Routes=>new[]{new Route("Earth flat road",Vector3.left,0,false),new Route("Sky pedestrian stairs",Vector3.forward,.18f,false),new Route("Ocean protected descent",Vector3.right,-.15f,true),new Route("Underground descending passage",Vector3.back,-.18f,true)};
  static void Require(bool good,string label){if(!good)throw new InvalidOperationException("Unified world route proof: "+label);}
  static GameObject Box(Scene scene,string name,Vector3 center,Vector3 size){
   var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
   SceneManager.MoveGameObjectToScene(o,scene);o.name=name;o.layer=0;o.transform.position=center;o.transform.localScale=size;
   Require(o.GetComponent<BoxCollider>()!=null,"real primitive collider "+name);
   return o;
  }
  static Vector3 Size(Route r,float length,float height,float width)=>Mathf.Abs(r.Dir.x)>.5f?new Vector3(length,height,width):new Vector3(width,height,length);
  static void Floor(Scene scene,Route r,float run,float length,float y){
   Box(scene,r.Name+" tread "+run,r.Dir*run+Vector3.up*(y-.25f),Size(r,length,.5f,Width));
  }
  static void Build(Scene scene,Route r){
   for(int i=0;i<Steps;i++){
    float run=Start+(i+.5f)*Tread;float y=(i+1)*r.Rise;
    Floor(scene,r,run,Tread+.016f,y);
    if(r.Covered && i>=6){
     Box(scene,r.Name+" roof "+i,r.Dir*run+Vector3.up*(y+2.65f),Size(r,Tread+.02f,.22f,Width+.38f));
     foreach(int side in new[]{-1,1})
      Box(scene,r.Name+" sidewall "+i,r.Dir*run+r.Side*side*(Width*.5f+.09f)+Vector3.up*(y+1.25f),Size(r,Tread+.02f,2.7f,.18f));
    }
   }
   float landingStart=Start+Steps*Tread;
   Floor(scene,r,landingStart+2.5f,5.02f,r.FootY);
   Require(End>landingStart+.5f&&End<landingStart+4.5f,"safe landing target");
  }
  static void Sync()=>Physics.SyncTransforms();
  static Leg Walk(PhysicsScene physics,CharacterController cc,Route r,float target,float expectedY){
   var row=new Leg{route=r.Name+(target==0?" return":" outward"),targetRun=target,expectedFootY=expectedY,initialFootY=cc.transform.position.y};
   for(int k=0;k<1100;k++){
    Vector3 before=cc.transform.position;float run=r.Run(before);float remain=target-run;
    if(Mathf.Abs(remain)<.012f)break;
    float amount=Mathf.Min(.055f,Mathf.Abs(remain))*Mathf.Sign(remain);
    cc.Move(r.Dir*amount+Vector3.down*.038f);Sync();
    Vector3 after=cc.transform.position;row.ticks++;
    float dy=Mathf.Abs(after.y-before.y),lateral=Mathf.Abs(Vector3.Dot(after,r.Side));
    row.maxVerticalStep=Mathf.Max(row.maxVerticalStep,dy);row.maxLateral=Mathf.Max(row.maxLateral,lateral);
    Require(dy<=Step+.055f&&lateral<.10f,row.route+" unexpected positional step/drift tick "+k);
    Require(Vector3.Dot(after-before,r.Dir)*Mathf.Sign(remain)>=-.015f,row.route+" backwards movement");
    if(physics.Raycast(after+Vector3.up*.45f,Vector3.down,out var floor,1.1f,1,QueryTriggerInteraction.Ignore)){
     float gap=after.y-floor.point.y;
     if(gap>=-.08f&&gap<=.28f)row.supportedTicks++;
     else Require(false,row.route+" foot clearance "+gap+" tick "+k);
    }else Require(false,row.route+" ground not found tick "+k);
   }
   var flags=cc.Move(Vector3.down*.12f);Sync();
   row.finalRun=r.Run(cc.transform.position);row.finalFootY=cc.transform.position.y;
   Require((cc.isGrounded||(flags&CollisionFlags.Below)!=0)&&row.ticks>0&&row.supportedTicks==row.ticks,row.route+" continuous support");
   Require(Mathf.Abs(row.finalRun-target)<.09f&&Mathf.Abs(row.finalFootY-expectedY)<.09f,row.route+" did not reach actual landing; run="+row.finalRun+" y="+row.finalFootY);
   Debug.Log("Unified world route physical: "+row.route+" ticks="+row.ticks+" run="+row.finalRun+" ground="+row.finalFootY);
   return row;
  }
  public static void RunCi(){
   Require(Application.isBatchMode&&!Application.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode,"batch editor only; no gameplay");
   Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"closed sky stage stays off");
   var scene=EditorSceneManager.NewPreviewScene();
   var result=new Result();var rows=new List<Leg>();GameObject actor=null;
   try{
    var physics=RealmSkyArchitectureSmoke.RequireIsolatedPreview(scene);
    Box(scene,"Crossroads shared floor",Vector3.down*.25f,new Vector3(8,.5f,8));
    foreach(var route in Routes)Build(scene,route);
    // Single placement at the crossroads for all outward and return legs.
    actor=new GameObject("One isolated walking controller");
    SceneManager.MoveGameObjectToScene(actor,scene);actor.layer=2;
    actor.transform.position=Vector3.up*.08f;
    var cc=actor.AddComponent<CharacterController>();cc.height=Height;cc.radius=Radius;cc.center=Vector3.up*(Height/2);cc.stepOffset=Step;cc.slopeLimit=50;cc.skinWidth=Skin;cc.detectCollisions=true;
    Sync();physics.Simulate(.02f);
    var initial=cc.Move(Vector3.down*.16f);Sync();
    Require(cc.isGrounded||(initial&CollisionFlags.Below)!=0,"initial grounding");
    foreach(var r in Routes){
     Require(new Vector2(actor.transform.position.x,actor.transform.position.z).magnitude<.10f&&Mathf.Abs(actor.transform.position.y)<.09f,"returned to same crossroads");
     rows.Add(Walk(physics,cc,r,End,r.FootY));result.physicalSpokes++;
     rows.Add(Walk(physics,cc,r,0,0));result.returnTrips++;
    }
    Require(result.physicalSpokes==4&&result.returnTrips==4&&rows.Count==8,"all eight physical traversals");
    result.legs=rows.ToArray();
   }finally{if(actor)UnityEngine.Object.DestroyImmediate(actor);EditorSceneManager.ClosePreviewScene(scene);}
   string dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","UnifiedWorldRouteProof");
   Require(!Directory.Exists(dir),"fresh evidence only");Directory.CreateDirectory(dir);
   File.WriteAllText(Path.Combine(dir,"route-proof.json"),JsonUtility.ToJson(result,true));
   File.WriteAllText(Path.Combine(dir,"native-route-proof.ok"),"physical-spokes=4;return-trips=4;initial-placement=1;mandatory-teleports=0\n");
  }
 }
}
