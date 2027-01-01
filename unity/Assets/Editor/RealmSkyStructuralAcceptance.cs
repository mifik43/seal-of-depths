using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using static SealUnity.RealmSkyTravelLayout;
using G=SealUnity.Editor.RealmSkyStructuralConnectivity;
namespace SealUnity.Editor {
 // Private additional structural native candidate acceptance. No gameplay,
 // no registration, no approval bits, no release receipt.
 public static class RealmSkyStructuralAcceptance {
  const float Radius=.33f,Margin=.05f,Height=1.80f,FootLift=.045f,GridStep=.4f,GridInset=.45f,HeroStep=.35f,HeroCenter=.91f,HeroSkin=.035f;
  static Vector3 V(Point p)=>new Vector3(p.X,p.Y,p.Z);
  [Serializable] public sealed class SiteResult {
   public int id,city,proxyBoxes,landingTargets,landingConnected,npcTargets,npcConnected,actionTargets,actionConnected,freeCells,reachedCells,gridSamples;
   public bool entryApproachConnected,hostReviewRequired;
   public string[] hostFlags;
  }
  [Serializable] public sealed class RouteResult {
   public int nodeA,nodeB,samples,clear,guards,guardsClear,stepLaneTests,stepLaneClear,stepTransitionContacts;public bool arrival,rainbow,capClear;
  }
  [Serializable] public sealed class Report {
   public string schema="sky0596-structural-native-acceptance-v3",scope="isolated candidate physics; no gameplay or release receipt",error,manifestSha256,structuralProxySha256;
   public bool nativePhysicsPass,activation,releaseEligible;
   public int sites,structuralBoxes,paths,routeSamples,routeClear,guardTests,guardClear,arrivalCapTests,arrivalCapClear,arrivals,arrivalClear,npc,npcClear,actions,actionClear,landingTargets,landingConnected,entryApproaches,entryConnected,gridSamples,floorRays,capsuleTests,failures,hostReviewSites,ascendingRoutes,stepLaneTests,stepLaneClear,stepTransitionContacts;
   public int[] cityProxyBoxes;
   public SiteResult[] siteReports;public RouteResult[] routeReports;public RouteDiagnostic[] routeDiagnostics;public StepResult[] stepReports;
   public string[] issues;
  }
  [Serializable] public sealed class RouteDiagnostic {
   public int nodeA,nodeB,supportId;public float run,lane,expectedY,supportY;
   public string support,reason;public string[] blockers;public bool verifiedTransition;
  }
  [Serializable] public sealed class StepTrace {
   public int tick,flags;public float run,lane,y;public bool grounded;
  }
  [Serializable] public sealed class StepResult {
   public int nodeA,nodeB,routeColliderId,lowerDeckId,contactCount;public float lane,analyticRise,actualRise,riserRun,initialRun,goalRun,finalRun,finalFootY,finalFloorY,finalGroundContactY,fourthTreadStart,fourthTreadEnd,fourthTreadY;
   public string routeCollider,lowerDeck,riserCollider,initialSupport,finalSupport,reason;public bool passed,grounded;
   public StepTrace[] moves;public RealmSkyStructuralProbeContact.HitRecord[] contacts;
  }
  sealed class StepProbe {
   public Collider route,lowerDeck;public float lowerY;public StepResult result;
  }
  sealed class Review {
   readonly PhysicsScene physics;readonly Transform root;readonly Report report;readonly Transform[] cities;
   readonly Collider[] hits=new Collider[128];
   public Review(PhysicsScene p,Transform t,Transform[] c,Report r){physics=p;root=t;cities=c;report=r;}
   public bool Guard(Vector3 at,Vector3 direction,float expected){
    if(!physics.Raycast(at+Vector3.up*.60f,direction,out var hit,expected+.14f,~0,QueryTriggerInteraction.Ignore))return false;
    return hit.collider&&hit.collider.transform.IsChildOf(root)&&
      (hit.collider.name=="Protective handrail collision"||hit.collider.name=="Protective collision rails")&&Mathf.Abs(hit.distance-expected)<=.09f;
   }
   public bool Stand(Vector3 floorHint,float radius,bool flat,bool exactSupport){
    report.floorRays++;
    float raise=flat?.22f:.24f,fall=flat?.44f:.48f;
    if(!physics.Raycast(floorHint+Vector3.up*raise,Vector3.down,out var hit,fall,~0,QueryTriggerInteraction.Ignore))return false;
    float y=hit.point.y;
    if(!hit.collider||!hit.collider.transform.IsChildOf(root)||Mathf.Abs(y-floorHint.y)>(flat?.075f:.21f)||hit.normal.y<Mathf.Cos(50*Mathf.Deg2Rad))return false;
    if(exactSupport&&hit.collider.GetComponentInParent<RealmSkyStructuralProxy>())return false;
    var at=new Vector3(floorHint.x,y,floorHint.z);
    // Actual player controller height/radius; radius can be expanded for
    // action footprint. Test physical colliders, ignore triggers only.
    report.capsuleTests++;
    int n=physics.OverlapCapsule(at+Vector3.up*(radius+FootLift),at+Vector3.up*(Height-radius+FootLift),radius,hits,~0,QueryTriggerInteraction.Ignore);
    if(n==hits.Length)throw new InvalidOperationException("Overlap result truncated");
    for(int i=0;i<n;i++){
     var c=hits[i];if(!c)continue;
     if(!c.transform.IsChildOf(root))return false;
     if(c.GetComponentInParent<RealmSkyStructuralProxy>())return false;
     // Supporting collider and a coplanar deck overlap are not side walls.
     // A shared stair deck can be hit at the next riser: tested separately
     // by floor profile and actual CharacterController step limit.
     if(c==hit.collider||c.bounds.max.y<=y+FootLift+.005f)continue;
     return false;
    }
    return true;
   }
   static string Label(Collider c)=>c?RealmSkyStructuralProbeContact.Label(c):"(no collider)";
   bool GroundRay(RealmSkyTravelLayout.Path path,float run,float lane,out RaycastHit hit){
    report.floorRays++;var at=V(path.At(run,path.FloorAt(run),lane));
    return physics.Raycast(at+Vector3.up*.24f,Vector3.down,out hit,.48f,~0,QueryTriggerInteraction.Ignore)&&hit.collider&&hit.collider.transform.IsChildOf(root)&&hit.normal.y>=Mathf.Cos(50*Mathf.Deg2Rad)&&Mathf.Abs(hit.point.y-at.y)<=.035f;
   }
   bool LowerSupport(Collider c,StepProbe p)=>c&&(c==p.route||c==p.lowerDeck);
   public StepProbe ProbeFirstStep(RealmSkyTravelLayout.Path path,float lane){
    var r=new StepResult{nodeA=path.NodeA,nodeB=path.NodeB,lane=lane,initialRun=.32f,reason="unverified"};
    var probe=new StepProbe{result=r};var traces=new List<StepTrace>();GameObject go=null;
    RealmSkyStructuralProbeContact record=null;
    void Bad(string reason){if(r.reason=="unverified")r.reason=reason;}
    try{
     var local=ExactDirectChild(cities[path.CityA],"Sky local pedestrian routes and arrival pad");
     var floor=ExactDirectChild(local,"Walkable floor collision");
     var island=ExactDirectChild(Site(cities[path.CityA],path.NodeA),"Island ground collision/visible deck");
     probe.route=ExactPhysicalMesh(floor,root);
     probe.lowerDeck=ExactPhysicalMesh(island,root);
     Require(probe.route!=probe.lowerDeck,"route floor and island deck must be distinct");
     r.routeCollider=Label(probe.route);r.lowerDeck=Label(probe.lowerDeck);
     r.routeColliderId=probe.route.GetInstanceID();r.lowerDeckId=probe.lowerDeck.GetInstanceID();
     const float before=LandingOverlap-.06f,after=LandingOverlap+.08f;
     r.analyticRise=path.FloorAt(after)-path.FloorAt(before);
     if(r.analyticRise<=0||r.analyticRise>StairMaxRise+.001f||r.analyticRise>HeroStep){Bad("invalid analytic first riser");return probe;}
     if(!GroundRay(path,before,lane,out var low)||!LowerSupport(low.collider,probe)){Bad("lower landing floor mismatch");return probe;}
     probe.lowerY=low.point.y;
     if(!GroundRay(path,after,lane,out var high)||high.collider!=probe.route){Bad("first tread does not use exact route floor");return probe;}
     r.actualRise=high.point.y-low.point.y;
     if(r.actualRise<=0||r.actualRise>HeroStep||Mathf.Abs(r.actualRise-r.analyticRise)>.02f){Bad("actual first riser exceeds controller step or differs from profile");return probe;}
     report.floorRays++;
     var face=V(path.At(LandingOverlap-.18f,probe.lowerY+r.actualRise*.5f,lane));
     if(!physics.Raycast(face,V(path.Direction),out var riser,.36f,~0,QueryTriggerInteraction.Ignore)){Bad("first actual riser face not found");return probe;}
     r.riserCollider=Label(riser.collider);r.riserRun=LandingOverlap-.18f+riser.distance;
     if(riser.collider!=probe.route||Mathf.Abs(r.riserRun-LandingOverlap)>.035f){Bad("riser belongs to another collider or different run");return probe;}
     if(!GroundRay(path,r.initialRun,lane,out var initial)||!LowerSupport(initial.collider,probe)){Bad("initial floor mismatch");return probe;}
     r.initialSupport=Label(initial.collider);
     // Derive the fourth actual flat from the same immutable profile that built
     // the native collider; do not independently round the number of stairs.
     if(path.Profile.Count<=10){Bad("insufficient authored fourth tread");return probe;}
     var fourth=path.Profile[8];var fourthEnd=path.Profile[9];var fifth=path.Profile[10];
     r.fourthTreadStart=fourth.Run;r.fourthTreadEnd=fourthEnd.Run;r.fourthTreadY=fourth.Height;
     if(Mathf.Abs(fourth.Height-fourthEnd.Height)>.001f||Mathf.Abs(fourthEnd.Run-fifth.Run)>.001f||
       fifth.Height<=fourth.Height||fifth.Height-fourth.Height>StairMaxRise+.001f||
       fourth.Run<=LandingOverlap||fourthEnd.Run>=path.Length-LandingOverlap||
       Mathf.Abs(fourth.Height-(path.Start.Y+4*r.analyticRise))>.035f||
       !FourthTreadTarget(fourth.Run,fourthEnd.Run,Radius,out r.goalRun)){
      Bad("no safe authored fourth-tread endpoint");return probe;
     }
     if(Mathf.Abs(path.FloorAt(r.goalRun)-r.fourthTreadY)>.001f){Bad("fourth-tread target profile mismatch");return probe;}
     // Initial placement only. All subsequent position change is CC.Move.
     go=new GameObject("QA isolated controller "+path.NodeA+"-"+path.NodeB);
     SceneManager.MoveGameObjectToScene(go,root.gameObject.scene);
     var spawn=V(path.At(r.initialRun,initial.point.y,lane));go.transform.position=spawn+Vector3.up*.08f;
     record=go.AddComponent<RealmSkyStructuralProbeContact>();
     var cc=go.AddComponent<CharacterController>();cc.height=Height;cc.radius=Radius;cc.center=new Vector3(0,HeroCenter,0);cc.stepOffset=HeroStep;cc.slopeLimit=50;cc.skinWidth=HeroSkin;cc.detectCollisions=true;
     Physics.SyncTransforms();
     record.Tick=0;var flags=cc.Move(Vector3.down*.16f);Physics.SyncTransforms();
     if(!cc.isGrounded&&(flags&CollisionFlags.Below)==0){Bad("controller did not ground");return probe;}
     float previousRun=r.initialRun,previousY=go.transform.position.y;
     for(int tick=1;tick<=100;tick++){
      if(!path.Project(go.transform.position.x,go.transform.position.z,out float run,out float side)){Bad("controller left route");return probe;}
      if(run>=r.goalRun-.001f)break;
      float amount=Mathf.Min(.055f,r.goalRun-run);record.Tick=tick;
      flags=cc.Move(V(path.Direction)*amount+Vector3.down*.03f);Physics.SyncTransforms();
      if(!path.Project(go.transform.position.x,go.transform.position.z,out float next,out float lateral)){Bad("controller left route while moving");return probe;}
      traces.Add(new StepTrace{tick=tick,flags=(int)flags,run=next,lane=lateral,y=go.transform.position.y,grounded=cc.isGrounded});
      if(next<previousRun-.015f||Mathf.Abs(lateral-lane)>.06f||go.transform.position.y-previousY>HeroStep+.035f){Bad("controller motion exceeded supported step or drifted");return probe;}
      previousRun=next;previousY=go.transform.position.y;
     }
     record.Tick=101;flags=cc.Move(Vector3.down*.04f);Physics.SyncTransforms();
     r.grounded=cc.isGrounded||(flags&CollisionFlags.Below)!=0;
     if(!path.Project(go.transform.position.x,go.transform.position.z,out r.finalRun,out float finalLane)||
       !FourthTreadSettled(r.fourthTreadStart,r.fourthTreadEnd,Radius,r.goalRun,r.finalRun)||
       Mathf.Abs(finalLane-lane)>.06f||!r.grounded){Bad("controller did not settle at safe fourth-tread endpoint");return probe;}
     r.finalFootY=go.transform.position.y+HeroCenter-Height*.5f;
     if(!GroundRay(path,r.finalRun,finalLane,out var last)||last.collider!=probe.route){Bad("final actual route support mismatch");return probe;}
     r.finalFloorY=last.point.y;r.finalSupport=Label(last.collider);
     if(Mathf.Abs(r.finalFloorY-r.fourthTreadY)>.035f){Bad("final ray is not the authored fourth tread");return probe;}
     if(r.finalFootY<r.finalFloorY-.06f||r.finalFootY>r.finalFloorY+StairMaxRise+.08f){Bad("controller feet not supported by measured tread");return probe;}
     bool routeContact=false,finalContact=false;
     foreach(var hit in record.Hits){
      if(hit.colliderId!=r.routeColliderId&&hit.colliderId!=r.lowerDeckId){Bad("unexpected controller contact "+hit.collider);return probe;}
      if(hit.colliderId==r.routeColliderId){routeContact=true;
       if(hit.tick==101&&hit.normalY>=Mathf.Cos(50*Mathf.Deg2Rad)&&Mathf.Abs(hit.pointY-r.finalFootY)<=.10f&&Mathf.Abs(hit.pointY-r.finalFloorY)<=.035f){finalContact=true;r.finalGroundContactY=hit.pointY;}
      }
     }
     if(!routeContact||!finalContact){Bad("missing actual route or final upward contact evidence");return probe;}
     r.reason="passed actual CharacterController.Move";r.passed=true;
     return probe;
    }catch(Exception e){Bad("controller probe exception "+e.GetType().Name+": "+e.Message);return probe;}
    finally{
     if(record){r.contacts=record.Hits.ToArray();r.contactCount=r.contacts.Length;}
     else r.contacts=new RealmSkyStructuralProbeContact.HitRecord[0];
     r.moves=traces.ToArray();
     if(go)UnityEngine.Object.DestroyImmediate(go);
    }
   }
   public bool StandRoute(RealmSkyTravelLayout.Path path,float run,float lane,StepProbe step,out RouteDiagnostic diagnostic){
    diagnostic=null;var hint=V(path.At(run,path.FloorAt(run),lane));
    var d=new RouteDiagnostic{nodeA=path.NodeA,nodeB=path.NodeB,run=run,lane=lane,expectedY=hint.y,support="(no collider)",reason="floor ray missing",blockers=new string[0]};
    report.floorRays++;
    if(!physics.Raycast(hint+Vector3.up*.24f,Vector3.down,out var hit,.48f,~0,QueryTriggerInteraction.Ignore)){diagnostic=d;return false;}
    d.support=Label(hit.collider);d.supportId=hit.collider?hit.collider.GetInstanceID():0;d.supportY=hit.point.y;
    if(!hit.collider||!hit.collider.transform.IsChildOf(root)||Mathf.Abs(hit.point.y-hint.y)>.21f||hit.normal.y<Mathf.Cos(50*Mathf.Deg2Rad)||hit.collider.GetComponentInParent<RealmSkyStructuralProxy>()){
     d.reason="invalid actual floor support";diagnostic=d;return false;
    }
    var at=new Vector3(hint.x,hit.point.y,hint.z);float radius=Radius+Margin;
    report.capsuleTests++;
    int n=physics.OverlapCapsule(at+Vector3.up*(radius+FootLift),at+Vector3.up*(Height-radius+FootLift),radius,hits,~0,QueryTriggerInteraction.Ignore);
    if(n==hits.Length){d.reason="actual overlap result truncated";diagnostic=d;return false;}
    var blockers=new List<string>();bool onlyRoute=true;
    for(int i=0;i<n;i++){
     var c=hits[i];if(!c)continue;
     if(!c.transform.IsChildOf(root)||c.GetComponentInParent<RealmSkyStructuralProxy>()||c.name=="Protective handrail collision"||c.name=="Protective collision rails"){
      blockers.Add(Label(c));onlyRoute=false;continue;
     }
     if(c==hit.collider||c.bounds.max.y<=hit.point.y+FootLift+.005f)continue;
     blockers.Add(Label(c));if(step==null||c!=step.route)onlyRoute=false;
    }
    if(blockers.Count==0)return true;
    d.blockers=blockers.ToArray();d.reason="non-support actual collider overlap"+(onlyRoute&&step!=null&&!step.result.passed?"; actual controller probe failed: "+step.result.reason:"");
    // Only the exact first intended riser, ONLY after the real controller
    // moved over that exact first riser in the same lane. Nothing else.
    if(step!=null&&RealmSkyFirstRiserPolicy.Permit(step.result.passed,onlyRoute,LowerSupport(hit.collider,step),
      run,radius,hit.point.y,step.lowerY,step.result.actualRise,HeroStep,step.result.riserRun,LandingOverlap)){
     d.verifiedTransition=true;d.reason="verified intended riser contact; actual controller traversed same lane";diagnostic=d;return true;
    }
    diagnostic=d;return false;
   }
  }
  static void Require(bool b,string s){if(!b)throw new InvalidOperationException("Structural QA: "+s);}
  // Target on the same fourth tread, as far from the next riser as possible
  // with a bounded 2 mm movement tolerance inside the authored flat.
  static bool FourthTreadTarget(float start,float end,float radius,out float goal){
   goal=0;
   if(!RealmSkyTravelLayout.Finite(start)||!RealmSkyTravelLayout.Finite(end)||!RealmSkyTravelLayout.Finite(radius)||start<0||radius<=0)return false;
   float window=end-start-radius;
   if(window<.008f)return false;
   goal=start+Mathf.Min(.04f,window*.5f);
   return FourthTreadSettled(start,end,radius,goal,goal);
  }
  static bool FourthTreadSettled(float start,float end,float radius,float goal,float actual){
   return RealmSkyTravelLayout.Finite(start)&&RealmSkyTravelLayout.Finite(end)&&RealmSkyTravelLayout.Finite(radius)&&
    RealmSkyTravelLayout.Finite(goal)&&RealmSkyTravelLayout.Finite(actual)&&radius>0&&start>=0&&end-start-radius>=.008f&&
    actual>=start+.002f&&actual<=end-radius-.002f&&Mathf.Abs(actual-goal)<=.002f;
  }
  // GameObject names may literally contain '/'; Transform.Find interprets it
  // as a hierarchy separator. Only the exact immediate child is admissible.
  static Transform ExactDirectChild(Transform parent,string literal){
   Require(parent,"missing literal parent "+literal);
   Transform found=null;
   foreach(Transform child in parent)if(string.Equals(child.name,literal,StringComparison.Ordinal)){
    Require(!found,"duplicate literal child "+literal);found=child;
   }
   Require(found,"missing literal child "+literal);
   return found;
  }
  static MeshCollider ExactPhysicalMesh(Transform node,Transform root){
   Require(node&&node.IsChildOf(root)&&node.gameObject.activeInHierarchy,"inactive or foreign physical mesh node");
   var colliders=node.GetComponents<Collider>();
   Require(colliders.Length==1,"expected one direct collider "+node.name);
   var mesh=colliders[0] as MeshCollider;
   Require(mesh&&mesh.enabled&&!mesh.isTrigger&&!mesh.convex&&mesh.sharedMesh,"invalid exact physical mesh "+node.name);
   return mesh;
  }
  static Transform Site(Transform city,int id){
   Transform found=null;foreach(var t in city.GetComponentsInChildren<Transform>(true))
    if(t.name.StartsWith("Sky island "+id+" ",StringComparison.Ordinal)){Require(!found,"duplicate island "+id);found=t;}
   Require(found,"missing island "+id);return found;
  }
  static G.P Local(Point center,Point target)=>new G.P(target.X-center.X,target.Z-center.Z);
  static G.P ActualEntry(Transform site,RealmSkyAssetPlacement.Entry entry){
   Transform lod=null;foreach(Transform child in site){var q=child.Find("LOD0");if(q){Require(!lod,"ambiguous building LOD0");lod=q;}}
   Require(lod,"missing actual normalized building LOD0");
   Vector3 M(string key)=>site.InverseTransformPoint(RealmSkyAssetPlacement.Marker(lod,key).position);
   var x=M("ru_axis_x")-M("ru_axis_origin");
   Require(Mathf.Abs(Mathf.Abs(x.x)-1)<.015f,"entry marker reflection");
   return new G.P(entry.entry[0]*Mathf.Sign(x.x),entry.entry[1]);
  }
  // Separate Editor-only read-only witness; same actual native grid predicate,
  // dimensions, path order and exterior entry transform as the R6 fixture.
  public static G.Grid VisualGrid(PhysicsScene physics,RealmSkyTravelStage stage,RealmSkyTravelLayout layout,int cityIndex,int id,out Vector3 entry,out Vector3[] landings,out int mirror){
   Require(stage&&stage.Root&&stage.Root.gameObject.activeInHierarchy&&!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"isolated visual grid");
   var city=layout.Cities[cityIndex];var node=city.Get(id);var world=city.World(node);
   var site=Site(stage.Cities[cityIndex],id);
   var manifest=Array.Find(RealmSkyAssetPlacement.ReadManifest().entries,e=>e.id==id);Require(manifest!=null,"visual manifest");
   var actual=ActualEntry(site,manifest);float len=(float)Math.Sqrt(actual.X*actual.X+actual.Z*actual.Z);
   if(len<.1f)actual=new G.P(0,-manifest.levels[0].footprintRadius);
   entry=new Vector3(actual.X,0,actual.Z);
   Transform lod=null;foreach(Transform child in site){var q=child.Find("LOD0");if(q){Require(!lod,"ambiguous visual LOD0");lod=q;}}
   Require(lod,"visual building LOD0");var marker0=RealmSkyAssetPlacement.Marker(lod,"ru_axis_origin");
   var markerX=RealmSkyAssetPlacement.Marker(lod,"ru_axis_x");
   var axis=site.InverseTransformPoint(markerX.position)-site.InverseTransformPoint(marker0.position);
   Require(Mathf.Abs(Mathf.Abs(axis.x)-1)<.015f,"visual source reflection");mirror=axis.x<0?-1:1;
   var center=V(world);var points=new List<Vector3>();
   foreach(var p in layout.AllPaths()){
    if(p.CityA==cityIndex&&p.NodeA==id)points.Add(V(p.Start)-center);
    if(!p.Arrival&&p.CityB==cityIndex&&p.NodeB==id)points.Add(V(p.End)-center);
   }
   Require(points.Count>0,"visual landing list");landings=points.ToArray();
   var review=new Review(physics,stage.Root,stage.Cities,new Report());
   bool Clear(G.P p)=>review.Stand(center+new Vector3(p.X,0,p.Z),Radius+Margin,true,true);
   var grid=new G.Grid(node.Radius-GridInset,GridStep,Clear);
   Require(grid.Start(new G.P(points[0].x,points[0].z)),"visual first landing");return grid;
  }
  static string ReportPath()=>System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","Sky0596-native-review","structural-safety-report.json");
  [MenuItem("Seal of Depths/Private 0.59.6/Review structural route and island reachability")]
  public static void Run(){
   string destination=ReportPath();if(File.Exists(destination))File.Delete(destination); // never trust a stale pass
   Require(!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"never use live stage");
   var report=new Report{cityProxyBoxes=new int[3]};var issues=new List<string>();var sites=new List<SiteResult>();var routes=new List<RouteResult>();var diagnostics=new List<RouteDiagnostic>();var steps=new List<StepResult>();
   void Fail(string detail){report.failures++;if(issues.Count<250)issues.Add(detail);}
   var layout=new RealmSkyTravelLayout(true);
   UnityEngine.SceneManagement.Scene scene=default;GameObject owner=null;RealmSkyTravelStage stage=null;
   try{
    // Reject stale receipt, even if a developer manually invoked private QA.
    Require(!Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt"),"native acceptance must not run with a gameplay receipt");
    string Digest(TextAsset a){Require(a,"review digest input");using(var sha=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(sha.ComputeHash(a.bytes)).Replace("-","").ToLowerInvariant();}
    report.manifestSha256=Digest(Resources.Load<TextAsset>(RealmSkyAssetPlacement.ManifestPath));
    report.structuralProxySha256=Digest(Resources.Load<TextAsset>(RealmSkyStructuralProxy.CatalogPath));
    var catalog=RealmSkyStructuralProxy.Read();
    var manifests=RealmSkyAssetPlacement.ReadManifest();
    scene=EditorSceneManager.NewPreviewScene();var phy=RealmSkyArchitectureSmoke.RequireIsolatedPreview(scene);
    owner=new GameObject("Isolated structural acceptance");SceneManager.MoveGameObjectToScene(owner,scene);
    stage=owner.AddComponent<RealmSkyTravelStage>();
    stage.Build(layout,RealmSkyAssetPlacement.BuildNativeGameplayReviewCity,Resources.Load<Material>("Sky0596/Materials/b_path"),Resources.Load<Material>("Sky0596/Materials/b_wood"));
    Require(stage.Root&&!stage.Root.gameObject.activeSelf,"transaction root was active before isolation");
    SceneManager.MoveGameObjectToScene(stage.Root.gameObject,scene);
    foreach(var c in stage.Cities)Require(c&&!c.gameObject.activeSelf,"stage child unexpectedly active");
    foreach(var c in stage.Cities)c.gameObject.SetActive(true);
    stage.Causeways.gameObject.SetActive(true);stage.Root.gameObject.SetActive(true);
    Require(stage.Root.gameObject.scene==scene,"wrong physics scene");
    Physics.SyncTransforms();phy.Simulate(.02f);
    var review=new Review(phy,stage.Root,stage.Cities,report);
    var landing=new Dictionary<int,List<G.P>>();
    void AddLanding(int c,int id,Point at){
     if(!landing.TryGetValue(id,out var list)){list=new List<G.P>();landing.Add(id,list);}
     list.Add(Local(layout.Cities[c].World(layout.Cities[c].Get(id)),at));report.landingTargets++;
    }
    foreach(var p in layout.AllPaths()){
     report.paths++;
     AddLanding(p.CityA,p.NodeA,p.Start);if(!p.Arrival)AddLanding(p.CityB,p.NodeB,p.End);
     var rr=new RouteResult{nodeA=p.NodeA,nodeB=p.NodeB,arrival=p.Arrival,rainbow=p.Rainbow};routes.Add(rr);
     // Two checkpoint-safe edges and two guard-clear edges. Guard's inner
     // face is width/2-.13; capsule .38 leaves .04m additional safety
     // at lateral width/2-.55. Arrival outer cap is CLOSED deliberately:
     // reachable last run leaves cap thickness + capsule + safety.
     float last=p.Arrival?p.Length-.56f:p.Length;
     Require(last>1.0f,"path cap geometry");
     int n=Math.Max(200,Mathf.CeilToInt(last/.25f));
     var runs=new SortedSet<float>();for(int i=0;i<=n;i++)runs.Add(last*i/n);
     foreach(var q in p.Profile){runs.Add(Mathf.Clamp(q.Run,0,last));runs.Add(Mathf.Clamp(q.Run-.02f,0,last));runs.Add(Mathf.Clamp(q.Run+.02f,0,last));}
     float inner=Math.Max(0,p.Width*.5f-.63f),outer=Math.Max(0,p.Width*.5f-.55f);
     var lanes=new[]{-outer,-inner,0f,inner,outer};var laneSteps=new StepProbe[lanes.Length];
     if(!p.Arrival&&!p.Rainbow&&p.End.Y>p.Start.Y+.001f){
      report.ascendingRoutes++;
      for(int lane=0;lane<lanes.Length;lane++){
       var probe=review.ProbeFirstStep(p,lanes[lane]);laneSteps[lane]=probe;
       steps.Add(probe.result);report.stepLaneTests++;rr.stepLaneTests++;
       if(probe.result.passed){report.stepLaneClear++;rr.stepLaneClear++;}
       else Fail("actual controller first-step "+p.NodeA+"-"+p.NodeB+" lane "+lanes[lane]+": "+probe.result.reason);
      }
     }
     foreach(float r in runs){
      var at=V(p.At(r,p.FloorAt(r)));
      for(int lane=0;lane<lanes.Length;lane++){
       float lateral=lanes[lane];report.routeSamples++;rr.samples++;
       bool clear=review.StandRoute(p,r,lateral,laneSteps[lane],out var diagnostic);
       if(diagnostic!=null){
        diagnostics.Add(diagnostic);
        if(diagnostic.verifiedTransition){report.stepTransitionContacts++;rr.stepTransitionContacts++;}
       }
       if(clear){report.routeClear++;rr.clear++;}
       else Fail("route "+p.NodeA+"-"+p.NodeB+" run "+r.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" lane "+lateral+": "+diagnostic?.reason);
      }
      // Guard ray tests in the span between landing overlaps. Require the
      // actual protective mesh, not a random solid or decorative renderer.
      if(r>=LandingOverlap+.05f&&r<=last-LandingOverlap-.05f)foreach(float sign in new[]{-1f,1f}){
       report.guardTests++;rr.guards++;
       if(review.Guard(at,V(p.Side)*sign,p.Width*.5f-GuardThickness)){report.guardClear++;rr.guardsClear++;}
       else Fail("protective guard "+p.NodeA+"-"+p.NodeB+" at "+r+" side "+sign);
      }
     }
     if(p.Arrival){
      report.arrivalCapTests++;rr.capClear=review.Guard(V(p.At(last,p.FloorAt(last))),V(p.Direction),.56f-.12f);
      if(rr.capClear)report.arrivalCapClear++;else Fail("arrival end cap "+p.NodeA);
     }
     Require(rr.guards>=2,"guard coverage on path "+p.NodeA+"-"+p.NodeB);
    }
    foreach(var c in layout.Cities){
     report.arrivals++;
     if(review.Stand(V(layout.Arrival(c.Area))-Vector3.up*.12f,Radius+Margin,true,true))report.arrivalClear++;
     else Fail("arrival "+c.Area);
    }
    foreach(var c in layout.Cities)foreach(var n in c.Nodes){
     var site=Site(stage.Cities[c.Index],n.Id);var world=c.World(n);
     var manifest=Array.Find(manifests.entries,e=>e.id==n.Id);
     var proxy=Array.Find(catalog.entries,e=>e.id==n.Id);
     Require(manifest!=null&&proxy!=null&&(!proxy.approved||proxy.hostBlockers!=null&&proxy.hostBlockers.Length==0&&proxy.boxes.Length<=48),"candidate catalog identity "+n.Id);
     var sr=new SiteResult{id=n.Id,city=c.Index,proxyBoxes=proxy.boxes.Length,hostFlags=proxy.hostBlockers??new string[0],hostReviewRequired=proxy.hostBlockers!=null&&proxy.hostBlockers.Length>0};
     report.sites++;report.structuralBoxes+=sr.proxyBoxes;report.cityProxyBoxes[c.Index]+=sr.proxyBoxes;sites.Add(sr);
     if(sr.hostReviewRequired)report.hostReviewSites++;
     var groups=site.GetComponentsInChildren<RealmSkyStructuralProxy>(true);
     Require(groups.Length==1,"one collision proxy group at "+n.Id);
     var boxes=groups[0].GetComponentsInChildren<BoxCollider>(true);
     Require(boxes.Length==sr.proxyBoxes,"proxy box count "+n.Id);
     foreach(var box in boxes)Require(box.enabled&&box.gameObject.activeInHierarchy,"inactive native structural box");
     int active=0,deckCount=0;foreach(var col in site.GetComponentsInChildren<Collider>(true))if(col.enabled&&col.gameObject.activeInHierarchy){
      active++;if(col.name=="Island ground collision/visible deck"){deckCount++;Require(Mathf.Abs(col.bounds.max.y-world.Y)<.025f,"deck plane changed "+n.Id);}
     }
     Require(active==sr.proxyBoxes+1&&deckCount==1,"unexpected physical collider or missing deck at "+n.Id);
     bool Clear(G.P p)=>review.Stand(V(world)+new Vector3(p.X,0,p.Z),Radius+Margin,true,true);
     var grid=new G.Grid(n.Radius-GridInset,GridStep,Clear);
     Require(landing.TryGetValue(n.Id,out var landings)&&landings.Count>0,"site without route "+n.Id);
     sr.landingTargets=landings.Count;
     if(!grid.Start(landings[0]))Fail("island "+n.Id+" first landing unreachable");
     for(int i=0;i<landings.Count;i++){
      if(grid.Reachable(landings[i])){sr.landingConnected++;report.landingConnected++;}
      else Fail("island "+n.Id+" landing "+i+" not connected around actual structure");
     }
     // Entrance metadata is an exterior approach, not a promise of an
     // implemented interior. Require a clear standing point within 1.2m
     // outside that actual mirrored source marker.
     var entry=ActualEntry(site,manifest);float len=(float)Math.Sqrt(entry.X*entry.X+entry.Z*entry.Z);
     if(len<.1f){entry=new G.P(0,-manifest.levels[0].footprintRadius);len=Mathf.Abs(entry.Z);}
     report.entryApproaches++;
     if(len>.1f)foreach(float off in new[]{0f,.45f,.8f,1.2f}){
      var at=new G.P(entry.X*(1+off/len),entry.Z*(1+off/len));
      if(G.P.Distance(at,new G.P(0,0))<=n.Radius-GridInset&&grid.Reachable(at)){sr.entryApproachConnected=true;report.entryConnected++;break;}
     }
     if(!sr.entryApproachConnected)Fail("island "+n.Id+" exterior entry has no reachable standing point");
     foreach(var row in RealmSkyNpcR2.Rows){
      Require(RealmSkyNpcR2Placement.Get(row.Id,out var p),"missing NPC placement");
      if(p.Node!=n.Id)continue;Require(p.City==c.Index&&RealmSkyNpcR2Placement.SiteMatches(p,n.Local.X,n.Local.Y,n.Local.Z),"NPC site mismatch");
      sr.npcTargets++;report.npc++;
      if(Mathf.Abs(p.Y)<.01f&&review.Stand(V(world)+new Vector3(p.X,p.Y,p.Z),.35f,true,true)&&grid.Reachable(new G.P(p.X,p.Z))){sr.npcConnected++;report.npcClear++;}
      else Fail("NPC "+p.Id+" anchor inaccessible");
     }
     foreach(var p in RealmSkyGameplayPlan.ReviewAnchors)if(p.Node==n.Id){
      sr.actionTargets++;report.actions++;
      if(review.Stand(V(world)+new Vector3(p.X,0,p.Z),.65f,true,true)&&grid.Reachable(new G.P(p.X,p.Z))){sr.actionConnected++;report.actionClear++;}
      else Fail("action "+p.Id+" anchor inaccessible");
     }
     sr.freeCells=grid.FreeCount;sr.reachedCells=grid.ReachedCount;sr.gridSamples=grid.Samples;report.gridSamples+=sr.gridSamples;
    }
    Require(report.sites==76&&report.paths==94&&report.routeSamples==124030&&report.guardTests==41786&&report.ascendingRoutes==24&&report.stepLaneTests==120&&report.arrivalCapTests==3&&report.arrivals==3&&report.landingTargets==185&&report.entryApproaches==76&&report.npc==22&&report.actions==34,"coverage counts");
    int catalogBoxes=0;foreach(var e in catalog.entries)catalogBoxes+=e.boxes.Length;
    Require(report.structuralBoxes==catalogBoxes&&report.structuralBoxes>0,"exact structural count");
    report.nativePhysicsPass=report.failures==0&&report.routeClear==report.routeSamples&&report.stepLaneClear==120&&report.guardClear==report.guardTests&&report.arrivalCapClear==3&&report.arrivalClear==3&&report.landingConnected==185&&report.entryConnected==76&&report.npcClear==22&&report.actionClear==34;
   }catch(Exception e){report.nativePhysicsPass=false;report.error=e.GetType().Name+": "+e.Message;Fail(report.error);}
   finally{
    try{if(stage)stage.Clear();}catch(Exception e){report.nativePhysicsPass=false;Fail("stage cleanup "+e.Message);}
    try{if(owner)UnityEngine.Object.DestroyImmediate(owner);}catch(Exception e){report.nativePhysicsPass=false;Fail("owner cleanup "+e.Message);}
    try{if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}catch(Exception e){report.nativePhysicsPass=false;Fail("scene cleanup "+e.Message);}
    report.activation=RealmSkyTravelRuntime.StageCompileEnabled||RealmSkyNpcR2.Active;
    if(report.activation){report.nativePhysicsPass=false;Fail("stage activation changed during private fixture");}
    report.releaseEligible=false;report.issues=issues.ToArray();report.siteReports=sites.ToArray();report.routeReports=routes.ToArray();report.routeDiagnostics=diagnostics.ToArray();report.stepReports=steps.ToArray();
    string path=ReportPath();Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));File.WriteAllText(path+".tmp",JsonUtility.ToJson(report,true));File.Move(path+".tmp",path);
   }
   Require(report.nativePhysicsPass,"expanded structural review FAILED; "+report.failures+" issues, report "+ReportPath());
   Debug.Log("Sky0596 isolated expanded structural physics pass, NOT production acceptance; preserved host flags "+report.hostReviewSites+", no receipt or activation.");
  }
 }
}

