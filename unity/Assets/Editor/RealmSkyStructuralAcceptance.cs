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
  const float Radius=.33f,Margin=.05f,Height=1.80f,FootLift=.045f,GridStep=.4f,GridInset=.45f;
  static Vector3 V(Point p)=>new Vector3(p.X,p.Y,p.Z);
  [Serializable] public sealed class SiteResult {
   public int id,city,proxyBoxes,landingTargets,landingConnected,npcTargets,npcConnected,actionTargets,actionConnected,freeCells,reachedCells,gridSamples;
   public bool entryApproachConnected,hostReviewRequired;
   public string[] hostFlags;
  }
  [Serializable] public sealed class RouteResult {
   public int nodeA,nodeB,samples,clear,guards,guardsClear;public bool arrival,rainbow,capClear;
  }
  [Serializable] public sealed class Report {
   public string schema="sky0596-structural-native-acceptance-v2",scope="isolated candidate physics; no gameplay or release receipt",error,manifestSha256,structuralProxySha256;
   public bool nativePhysicsPass,activation,releaseEligible;
   public int sites,structuralBoxes,paths,routeSamples,routeClear,guardTests,guardClear,arrivalCapTests,arrivalCapClear,arrivals,arrivalClear,npc,npcClear,actions,actionClear,landingTargets,landingConnected,entryApproaches,entryConnected,gridSamples,floorRays,capsuleTests,failures,hostReviewSites;
   public int[] cityProxyBoxes;
   public SiteResult[] siteReports;public RouteResult[] routeReports;
   public string[] issues;
  }
  sealed class Review {
   readonly PhysicsScene physics;readonly Transform root;readonly Report report;
   readonly Collider[] hits=new Collider[128];
   public Review(PhysicsScene p,Transform t,Report r){physics=p;root=t;report=r;}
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
  }
  static void Require(bool b,string s){if(!b)throw new InvalidOperationException("Structural QA: "+s);}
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
  static string ReportPath()=>System.IO.Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","Sky0596-native-review","structural-safety-report.json");
  [MenuItem("Seal of Depths/Private 0.59.6/Review structural route and island reachability")]
  public static void Run(){
   string destination=ReportPath();if(File.Exists(destination))File.Delete(destination); // never trust a stale pass
   Require(!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"never use live stage");
   var report=new Report{cityProxyBoxes=new int[3]};var issues=new List<string>();var sites=new List<SiteResult>();var routes=new List<RouteResult>();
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
    var review=new Review(phy,stage.Root,report);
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
     foreach(float r in runs){
      var at=V(p.At(r,p.FloorAt(r)));
      foreach(float lateral in new[]{-outer,-inner,0f,inner,outer}){
       report.routeSamples++;rr.samples++;if(review.Stand(V(p.At(r,p.FloorAt(r),lateral)),Radius+Margin,false,true)){report.routeClear++;rr.clear++;}
       else Fail("route "+p.NodeA+"-"+p.NodeB+" run "+r.ToString("F3",System.Globalization.CultureInfo.InvariantCulture)+" lane "+lateral);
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
    Require(report.sites==76&&report.paths==94&&report.routeSamples>=94*201*5&&report.guardTests>=94*2&&report.arrivalCapTests==3&&report.arrivals==3&&report.landingTargets==185&&report.entryApproaches==76&&report.npc==22&&report.actions==34,"coverage counts");
    int catalogBoxes=0;foreach(var e in catalog.entries)catalogBoxes+=e.boxes.Length;
    Require(report.structuralBoxes==catalogBoxes&&report.structuralBoxes>0,"exact structural count");
    report.nativePhysicsPass=report.failures==0&&report.routeClear==report.routeSamples&&report.guardClear==report.guardTests&&report.arrivalCapClear==3&&report.arrivalClear==3&&report.landingConnected==185&&report.entryConnected==76&&report.npcClear==22&&report.actionClear==34;
   }catch(Exception e){report.nativePhysicsPass=false;report.error=e.GetType().Name+": "+e.Message;Fail(report.error);}
   finally{
    try{if(stage)stage.Clear();}catch(Exception e){report.nativePhysicsPass=false;Fail("stage cleanup "+e.Message);}
    try{if(owner)UnityEngine.Object.DestroyImmediate(owner);}catch(Exception e){report.nativePhysicsPass=false;Fail("owner cleanup "+e.Message);}
    try{if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);}catch(Exception e){report.nativePhysicsPass=false;Fail("scene cleanup "+e.Message);}
    report.activation=RealmSkyTravelRuntime.StageCompileEnabled||RealmSkyNpcR2.Active;
    if(report.activation){report.nativePhysicsPass=false;Fail("stage activation changed during private fixture");}
    report.releaseEligible=false;report.issues=issues.ToArray();report.siteReports=sites.ToArray();report.routeReports=routes.ToArray();
    string path=ReportPath();Directory.CreateDirectory(System.IO.Path.GetDirectoryName(path));File.WriteAllText(path+".tmp",JsonUtility.ToJson(report,true));File.Move(path+".tmp",path);
   }
   Require(report.nativePhysicsPass,"expanded structural review FAILED; "+report.failures+" issues, report "+ReportPath());
   Debug.Log("Sky0596 isolated expanded structural physics pass, NOT production acceptance; preserved host flags "+report.hostReviewSites+", no receipt or activation.");
  }
 }
}

