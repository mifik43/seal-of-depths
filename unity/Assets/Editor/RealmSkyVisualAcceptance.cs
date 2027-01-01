using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using G=SealUnity.Editor.RealmSkyStructuralConnectivity;
namespace SealUnity.Editor {
 // Dedicated acceptance evidence, isolated stage-off only. No gameplay actor,
 // registration, save/online/flight simulation, approval, BuildPipeline or release.
 public static class RealmSkyVisualAcceptance {
  const int Width=1024,Height=768,Count=130;
  const string Pending="PENDING_MANUAL";
  const string RuntimePending="PENDING_REAL_GAMEPLAY_STAGE_OFF";
  [Serializable] public sealed class GridPixelWitness {
   public string classification;public Vector3 local;
   public int pixelX,pixelY,matchingPixels;
  }
  [Serializable] public sealed class Frame {
   public string file,sha256,kind,status,reason,renderMethod;
   public int site,other,sourceMirrorCase,nativeMirror,width,height,colors,changedPixels,visibleSiteRenderers;
   public bool proxyOverlay,cutaway,orthographic;
   public float fieldOfView,orthographicSize,lane;
   public Vector3 position,target;
   public string[] npcFrustum;
   public GridPixelWitness[] gridPixelWitnesses;
   public int goldOutlinePixels;
  }
  [Serializable] public sealed class ProxyBounds {
   public Vector3 localCenter,localSize,worldCenter,worldSize;
   public Quaternion rotation;
  }
  [Serializable] public sealed class Site {
   public int id,city,proxyBoxes,freeCells,reachedCells,nativeMirror;
   public string label,visualStatus=Pending,flightStatus=RuntimePending,respawnStatus=RuntimePending;
   public string[] hostFlags,npcIds,actionIds;
   public Vector3 entry,center;
   public Vector3[] landings,npcAnchors,actionAnchors;
   public Frame[] frames;
   public ProxyBounds[] nativeProxyBounds;
   public bool approved;
  }
  [Serializable] public sealed class Pocket {
   public int site,free,reached,disconnected,nativeMirror,blocked,sampled;
   public float gridStep=.4f,gridRadius;
   public Vector3 center,entry;
   public Vector3[] landings,freeLocal,reachedLocal,disconnectedLocal,blockedLocal,npcAnchors;
   public string status=Pending;
  }
  [Serializable] public sealed class Report {
   public string schema="sky0596-visual-capture-v1",scope="actual isolated Unity asset capture; no live NPC, gameplay or release proof",error="",graphicsDevice="",graphicsType="",pipeline="",pipelineSource="",pipelineBuilderGit="4a4c37aabfb41bfae4b0050ed2dd77f3754a3df8",manifestSha256,structuralProxySha256,structuralReportSha256,pocketSha256;
   public string flightStatus=RuntimePending,respawnStatus=RuntimePending,wingPoseStatus="PENDING_ACTUAL_RUNTIME_WING_VISUAL";
   public string runtimeReason="Actual FirstPersonHero flight/return/respawn hooks require live game/bootstrap state; authored preview bodies are not gameplay actors. No substitute movement or teleport is counted.";
   public int hostReviewSites,sites,plannedFrames=Count,capturedFrames,nativeBodies,physicalBands,budgetViews,pocketViews;
   public bool structuralPass,captureEvidenceComplete,activation,productionEligible,receiptGenerated,manualApproved,pipelineRestored;
   public Site[] siteReports;
   public Frame[] frames;
  }
  sealed class Case {
   public readonly int Site,Other,Mirror;
   public Case(int site,int other,int mirror){Site=site;Other=other;Mirror=mirror;}
  }
  static readonly Case[] Bands={
   new Case(41,41,-1),new Case(41,41,1),new Case(42,54,-1),new Case(45,46,-1),new Case(45,50,1),
   new Case(47,51,-1),new Case(48,24,1),new Case(66,25,1),new Case(66,25,-1),new Case(66,66,-1),new Case(66,66,1)
  };
  static string Output=>Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","Sky0596-native-review","acceptance");
  static Vector3 V(RealmSkyTravelLayout.Point p)=>new Vector3(p.X,p.Y,p.Z);
  static Vector3 V(G.P p)=>new Vector3(p.X,0,p.Z);
  static void Require(bool ok,string detail){if(!ok)throw new InvalidOperationException("Sky visual review: "+detail);}
  static void StageOff(){Require(!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active&&!Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt"),"stage-off, no receipt");}
  static string Sha(byte[] b){using(var h=SHA256.Create())return BitConverter.ToString(h.ComputeHash(b)).Replace("-","").ToLowerInvariant();}
  static void Write(string file,object data){string p=Path.Combine(Output,file);File.WriteAllText(p+".tmp",JsonUtility.ToJson(data,true));if(File.Exists(p))File.Delete(p);File.Move(p+".tmp",p);}
  static Transform FindSite(Transform city,int id){
   var matches=city.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Sky island "+id+" ",StringComparison.Ordinal)).ToArray();
   Require(matches.Length==1,"native site identity "+id);return matches[0];
  }
  static GameObject InScene(Scene scene,string name){var go=new GameObject(name);SceneManager.MoveGameObjectToScene(go,scene);return go;}
  static Dictionary<string,Renderer> AddBodies(RealmSkyTravelStage stage,Report report,DemoPalette palette){
   var parse=typeof(RealmAuthoredHuman).GetMethod("TryGetR2ForQa",BindingFlags.Static|BindingFlags.NonPublic);
   Require(parse!=null,"same native authored parser");var result=new Dictionary<string,Renderer>(StringComparer.Ordinal);
   foreach(var row in RealmSkyNpcR2.Rows){
    Require(RealmSkyNpcR2Placement.Get(row.Id,out var p)&&p.Node==row.Node&&p.City==row.City,"approved NPC identity "+row.Id);
    var args=new object[]{(RealmAuthoredHuman.Variant)row.Variant,palette,null};
    Require((bool)parse.Invoke(null,args),"actual native body "+row.Id);
    var asset=args[2] as RealmAuthoredHuman.Asset;
    Require(asset!=null&&asset.SourceRoot==RealmSkyNpcR2.ResourceRoot&&asset.Lods.Length==3,"native resource identity "+row.Id);
    var lod=asset.Lods[0];Require(lod.Mesh&&lod.Mesh.vertexCount>0&&lod.Triangles>0&&lod.Materials.Length==lod.Mesh.subMeshCount,"actual bind-pose resource");
    var go=new GameObject("QA native bind-pose body "+row.Id);
    go.transform.SetParent(FindSite(stage.Cities[p.City],p.Node),false);go.transform.localPosition=new Vector3(p.X,p.Y,p.Z);
    go.AddComponent<MeshFilter>().sharedMesh=lod.Mesh;
    var renderer=go.AddComponent<MeshRenderer>();renderer.sharedMaterials=lod.Materials;
    Require(!go.GetComponent<Collider>()&&!go.GetComponent<MonoBehaviour>(),"static visual only");
    result.Add(row.Id,renderer);report.nativeBodies++;
   }
   Require(report.nativeBodies==22,"all native authored body resources");return result;
  }
  static RealmSkyTravelLayout.Path FindBand(RealmSkyTravelLayout layout,int site,int other){
   var a=layout.AllPaths().Where(p=>p.NodeA==site&&p.NodeB==other||p.NodeB==site&&p.NodeA==other).ToArray();
   Require(a.Length==1,"exact authored case "+site+"/"+other);return a[0];
  }
  static float GuestFacingScore(Vector3 p,Vector3 ideal)=> (p-ideal).sqrMagnitude;
  static Vector3 Guest(G.Grid grid,Vector3 entry,float radius){
   var radial=entry.sqrMagnitude>.01f?entry.normalized:Vector3.back;
   var ideal=radial*Mathf.Min(radius-.55f,Mathf.Max(entry.magnitude+2f,radius*.80f));
   var reached=grid.FreeCoordinates(true);
   Require(reached.Length>0,"native connected guest grid");
   var best=V(reached.OrderBy(p=>GuestFacingScore(V(p),ideal)).ThenBy(p=>p.X).ThenBy(p=>p.Z).First());
   Require(grid.Reachable(new G.P(best.x,best.z)),"native guest camera standing point");return best;
  }
  static BoxCollider[] Boxes(Transform site)=>site.GetComponentsInChildren<BoxCollider>(true).Where(c=>c.enabled&&c.gameObject.activeInHierarchy&&c.GetComponentInParent<RealmSkyStructuralProxy>()).ToArray();
  static Material DiagnosticMaterial(Color vapor){
   var shader=Shader.Find("Universal Render Pipeline/Unlit");Require(shader,"URP diagnostic line shader");
   var m=new Material(shader){name="QA evidence overlay only"};m.SetColor("_BaseColor",vapor);return m;
  }
  static GameObject Overlay(Scene scene,BoxCollider[] boxes,Material line,Vector3[] reached=null,Vector3[] disconnected=null,Vector3 center=default,Material good=null,Material isolated=null,Vector3[] blocked=null,Material obstructed=null){
   var go=InScene(scene,"VISUAL QA overlay only");
   foreach(var box in boxes){
    var points=new Vector3[8];for(int i=0;i<8;i++)points[i]=box.transform.TransformPoint(box.center+Vector3.Scale(box.size*.5f,new Vector3((i&1)==0?-1:1,(i&2)==0?-1:1,(i&4)==0?-1:1)));
    for(int i=0;i<8;i++)for(int b=0;b<3;b++)if((i&(1<<b))==0){
     var edge=new GameObject("native box outline");edge.transform.SetParent(go.transform,false);
     var lr=edge.AddComponent<LineRenderer>();lr.sharedMaterial=line;lr.useWorldSpace=true;lr.positionCount=2;lr.SetPosition(0,points[i]);lr.SetPosition(1,points[i|(1<<b)]);lr.startWidth=lr.endWidth=.035f;lr.shadowCastingMode=ShadowCastingMode.Off;lr.receiveShadows=false;
    }
   }
   if(reached!=null)Dots(reached,good);
   if(disconnected!=null)Dots(disconnected,isolated);
   if(blocked!=null)Dots(blocked,obstructed);
   void Dots(Vector3[] local,Material mat){
    var vertices=new List<Vector3>();var indices=new List<int>();const float d=.077f;
    foreach(var q in local){
     int i=vertices.Count;var p=center+q+Vector3.up*.075f;
     vertices.Add(p+new Vector3(-d,0,-d));vertices.Add(p+new Vector3(-d,0,d));vertices.Add(p+new Vector3(d,0,d));vertices.Add(p+new Vector3(d,0,-d));
     indices.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
    }
    var obj=new GameObject("native sampled floor points");obj.transform.SetParent(go.transform,false);
    var mesh=new Mesh{name="QA captured grid markers"};mesh.vertices=vertices.ToArray();mesh.triangles=indices.ToArray();mesh.RecalculateNormals();mesh.RecalculateBounds();
    obj.AddComponent<MeshFilter>().sharedMesh=mesh;obj.AddComponent<MeshRenderer>().sharedMaterial=mat;
   }
   return go;
  }
  static void DestroyOverlay(GameObject go){
   if(!go)return;
   foreach(var f in go.GetComponentsInChildren<MeshFilter>(true))if(f.sharedMesh)UnityEngine.Object.DestroyImmediate(f.sharedMesh);
   UnityEngine.Object.DestroyImmediate(go);
  }
  // The cutaway is intentionally flat-coded. Instead of weakening the generic
  // image diversity test, prove every semantic marker against actual RGB readback.
  static bool GridColor(string kind,Color32 c){
   int r=c.r,g=c.g,b=c.b;
   switch(kind){
    case "reached":return g>=100&&g>=r+35&&g>=b+25;
    case "disconnected":return r>=120&&r>=g+40&&r>=b+35;
    case "blocked":return b>=100&&b>=g+35&&r>=g+25&&b>=r-20;
    case "deck":return Math.Min(r,Math.Min(g,b))>=180&&Math.Max(r,Math.Max(g,b))-Math.Min(r,Math.Min(g,b))<=60;
    case "sky":return b>=r+20&&g>=r+10&&b>=g+15;
    case "gold-outline":return r>=150&&g>=110&&g>=b+55&&r>=g-20;
    default:return false;
   }
  }
  static int GridNeighborhood(Color32[] pixels,int x,int y,string kind){
   Require(x>=3&&x<Width-3&&y>=3&&y<Height-3,"grid projected marker outside image");
   int count=0;for(int yy=y-3;yy<=y+3;yy++)for(int xx=x-3;xx<=x+3;xx++)if(GridColor(kind,pixels[yy*Width+xx]))count++;
   return count;
  }
  static void ValidateGridPixels(Camera camera,Color32[] pixels,Pocket pocket,Frame frame){
   Require(pocket!=null&&frame.cutaway&&frame.orthographic&&frame.site==48&&frame.kind=="native-grid-cutaway","exact diagnostic identity");
   Require(pocket.sampled==717&&pocket.free==599&&pocket.reached==578&&pocket.disconnected==21&&pocket.blocked==118,"exact native lattice partition");
   var witnesses=new List<GridPixelWitness>();var occupied=new HashSet<Vector2Int>();
   void Sample(string kind,Vector3 local){
    var uv=camera.WorldToViewportPoint(pocket.center+local+Vector3.up*.075f);
    Require(uv.z>0&&uv.x>=0&&uv.x<1&&uv.y>=0&&uv.y<1,"native diagnostic projection");
    int x=Mathf.FloorToInt(uv.x*Width),y=Mathf.FloorToInt(uv.y*Height);
    Require(occupied.Add(new Vector2Int(x,y)),"duplicate projected grid witness");
    witnesses.Add(new GridPixelWitness{classification=kind,local=local,pixelX=x,pixelY=y,matchingPixels=GridNeighborhood(pixels,x,y,kind)});
   }
   foreach(var q in pocket.reachedLocal)Sample("reached",q);
   foreach(var q in pocket.disconnectedLocal)Sample("disconnected",q);
   foreach(var q in pocket.blockedLocal)Sample("blocked",q);
   // North is the unbridged exterior at #48, beyond the tested grid and
   // inside the actual radius6.5 deck; further north is the clear sky.
   Sample("deck",new Vector3(0,0,6.25f));Sample("sky",new Vector3(0,0,7.2f));
   frame.gridPixelWitnesses=witnesses.ToArray();
   frame.goldOutlinePixels=pixels.Count(c=>GridColor("gold-outline",c));
   Require(witnesses.Count==719&&occupied.Count==719&&frame.goldOutlinePixels>=20,"actual grid or proxy outlines missing");
   var failures=witnesses.Where(w=>w.matchingPixels<6).ToArray();
   Require(failures.Length==0,"actual semantic marker mismatch "+failures.Length+" of 719");
  }
  static Frame Capture(Camera camera,Transform site,Dictionary<string,Renderer> bodies,Report report,string kind,string basename,int id,int other,int sourceMirror,int nativeMirror,Vector3 pos,Vector3 target,bool ortho,float size,float lane=0,bool overlay=false,bool cutaway=false,Pocket pocket=null){
   var frame=new Frame{site=id,other=other,sourceMirrorCase=sourceMirror,nativeMirror=nativeMirror,kind=kind,file="frames/"+basename+".png",status="PENDING",reason="",renderMethod="Unity URP SingleCameraRequest",position=pos,target=target,orthographic=ortho,orthographicSize=size,fieldOfView=64f,width=Width,height=Height,lane=lane,proxyOverlay=overlay,cutaway=cutaway,npcFrustum=new string[0]};
   RenderTexture rt=null;Texture2D tex=null;var previous=RenderTexture.active;
   try{
    Require(SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null&&SystemInfo.supportsRenderTextures,"graphics device unavailable; no synthetic image");
    Require(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset,"actual URP graphics pipeline");
    camera.transform.position=pos;camera.transform.rotation=Quaternion.LookRotation(target-pos,ortho?Vector3.forward:Vector3.up);
    camera.orthographic=ortho;camera.orthographicSize=size;camera.fieldOfView=64;camera.aspect=(float)Width/Height;
    var planes=GeometryUtility.CalculateFrustumPlanes(camera);
    frame.visibleSiteRenderers=site.GetComponentsInChildren<Renderer>(true).Count(r=>r.enabled&&r.gameObject.activeInHierarchy&&GeometryUtility.TestPlanesAABB(planes,r.bounds));
    Require(frame.visibleSiteRenderers>0,"site has no native renderer in camera frustum");
    frame.npcFrustum=bodies.Where(kv=>kv.Value.enabled&&kv.Value.gameObject.activeInHierarchy&&GeometryUtility.TestPlanesAABB(planes,kv.Value.bounds)).Select(kv=>kv.Key).OrderBy(x=>x,StringComparer.Ordinal).ToArray();
    rt=new RenderTexture(Width,Height,24,RenderTextureFormat.ARGB32){name="QA real camera frame",antiAliasing=1};Require(rt.Create(),"native render target");
    var request=new UniversalRenderPipeline.SingleCameraRequest{destination=rt};
    Require(RenderPipeline.SupportsRenderRequest(camera,request),"URP camera render unsupported");
    RenderPipeline.SubmitRenderRequest(camera,request);
    RenderTexture.active=rt;tex=new Texture2D(Width,Height,TextureFormat.RGB24,false);tex.ReadPixels(new Rect(0,0,Width,Height),0,0,false);tex.Apply(false);
    var px=tex.GetPixels32();Require(px.Length==Width*Height,"actual image dimensions");
    var colors=new HashSet<int>();int changed=0;var basePixel=px[0];
    foreach(var c in px){colors.Add(c.r<<16|c.g<<8|c.b);if(Math.Abs(c.r-basePixel.r)+Math.Abs(c.g-basePixel.g)+Math.Abs(c.b-basePixel.b)>18)changed++;}
    frame.colors=colors.Count;frame.changedPixels=changed;
    Require(changed>=Width*Height/100,"blank native image rejected");
    if(cutaway)ValidateGridPixels(camera,px,pocket,frame);
    else Require(frame.colors>=64,"flat native image rejected");
    var png=tex.EncodeToPNG();Require(png!=null&&png.Length>1024,"native PNG encoding");
    var path=Path.Combine(Output,frame.file);File.WriteAllBytes(path+".tmp",png);File.Move(path+".tmp",path);
    frame.sha256=Sha(png);frame.status="CAPTURED_MANUAL_PENDING";report.capturedFrames++;
   }catch(Exception e){frame.status="FAILED_CAPTURE";frame.reason=e.GetType().Name+": "+e.Message;}
   finally{RenderTexture.active=previous;if(tex)UnityEngine.Object.DestroyImmediate(tex);if(rt){rt.Release();UnityEngine.Object.DestroyImmediate(rt);}}
   return frame;
  }
  // Same public URP17.3 forward setup as exact DemoProjectBuilder.CreatePipeline.
  // Never create/save an asset or mutate an existing pipeline instance.
  static void ConfigureProjectPipeline(Report report,out UniversalRendererData transientRenderer,out UniversalRenderPipelineAsset transientPipeline){
   transientRenderer=null;transientPipeline=null;
   const string exactAsset="Assets/Resources/Generated/SealURP.asset";
   var pipeline=AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(exactAsset);
   if(pipeline){report.pipelineSource="EXACT_PROJECT_GENERATED_ASSET";}
   else{
    transientRenderer=ScriptableObject.CreateInstance<UniversalRendererData>();transientRenderer.name="Seal Forward Renderer (temporary QA)";
    transientRenderer.hideFlags=HideFlags.HideAndDontSave;
    transientPipeline=UniversalRenderPipelineAsset.Create(transientRenderer);Require(transientPipeline,"actual project URP creation");
    pipeline=transientPipeline;pipeline.name="Seal URP Forward (temporary QA)";pipeline.hideFlags=HideFlags.HideAndDontSave;
    pipeline.renderScale=1f;pipeline.msaaSampleCount=4;pipeline.shadowDistance=65f;
    SetBool(pipeline,"m_MainLightShadowsSupported",true);SetBool(pipeline,"m_AdditionalLightShadowsSupported",false);
    SetBool(pipeline,"m_SoftShadowsSupported",true);SetBool(pipeline,"m_UseSRPBatcher",true);
    SetInt(pipeline,"m_MainLightShadowmapResolution",4096);SetInt(pipeline,"m_AdditionalLightsPerObjectLimit",4);SetInt(pipeline,"m_ShadowCascadeCount",4);
    report.pipelineSource="EXACT_PROJECT_BUILDER_TRANSIENT";
   }
   GraphicsSettings.defaultRenderPipeline=pipeline;QualitySettings.renderPipeline=pipeline;
   Require(GraphicsSettings.currentRenderPipeline==pipeline,"actual project URP pipeline selected");
   report.pipeline=pipeline.name;
  }
  static void SetBool(UnityEngine.Object asset,string field,bool value){
   var so=new SerializedObject(asset);var prop=so.FindProperty(field);
   if(prop!=null&&prop.propertyType==SerializedPropertyType.Boolean){prop.boolValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
  }
  static void SetInt(UnityEngine.Object asset,string field,int value){
   var so=new SerializedObject(asset);var prop=so.FindProperty(field);
   if(prop!=null&&(prop.propertyType==SerializedPropertyType.Integer||prop.propertyType==SerializedPropertyType.Enum)){prop.intValue=value;so.ApplyModifiedPropertiesWithoutUndo();}
  }
  public static void RunCi(){StageOff();RealmSkyStructuralReviewCi.Run();Run();}
  [MenuItem("Seal of Depths/Private 0.59.6/Review native visual evidence only")]
  public static void Run(){
   StageOff();
   if(Directory.Exists(Output))Directory.Delete(Output,true);Directory.CreateDirectory(Path.Combine(Output,"frames"));
   var report=new Report{graphicsDevice=SystemInfo.graphicsDeviceName,graphicsType=SystemInfo.graphicsDeviceType.ToString(),pipeline=GraphicsSettings.currentRenderPipeline?GraphicsSettings.currentRenderPipeline.name:"none"};
   var sites=new List<Site>();var frames=new List<Frame>();Scene scene=default;GameObject owner=null;RealmSkyTravelStage stage=null;DemoPalette palette=null;
   Material border=null,good=null,isolated=null,obstructed=null;GameObject overlay=null;
   var priorGraphics=GraphicsSettings.defaultRenderPipeline;var priorQuality=QualitySettings.renderPipeline;
   UniversalRendererData transientRenderer=null;UniversalRenderPipelineAsset transientPipeline=null;
   try{
    string dir=Directory.GetParent(Output).FullName;
    var baseMarker=Path.Combine(dir,".structural-scene.success");
    Require(File.Exists(baseMarker)&&File.ReadAllText(baseMarker).Trim()=="Sky0596 structural native candidate review completed; actual-step-120=pass; activation=off; receipt=absent","actual structural success marker");
    var bytes=File.ReadAllBytes(Path.Combine(dir,"structural-safety-report.json"));var structural=JsonUtility.FromJson<RealmSkyStructuralAcceptance.Report>(System.Text.Encoding.UTF8.GetString(bytes));
    Require(structural!=null&&structural.nativePhysicsPass&&!structural.activation&&!structural.releaseEligible&&structural.failures==0&&structural.hostReviewSites==58&&structural.stepLaneClear==120&&structural.routeClear==124030&&structural.guardClear==41786,"actual structural R6 coverage");
    report.structuralReportSha256=Sha(bytes);report.manifestSha256=Sha(Resources.Load<TextAsset>(RealmSkyAssetPlacement.ManifestPath).bytes);report.structuralProxySha256=Sha(Resources.Load<TextAsset>(RealmSkyStructuralProxy.CatalogPath).bytes);
    Require(report.manifestSha256==structural.manifestSha256&&report.structuralProxySha256==structural.structuralProxySha256,"exact native source identity");report.structuralPass=true;
    var catalog=RealmSkyStructuralProxy.Read();var flags=catalog.entries.Where(e=>e.hostBlockers!=null&&e.hostBlockers.Length>0).OrderBy(e=>e.id).ToArray();
    Require(flags.Length==58&&catalog.entries.All(e=>!e.approved),"preserve all candidate approvals off");report.hostReviewSites=flags.Length;
    ConfigureProjectPipeline(report,out transientRenderer,out transientPipeline);
    var layout=new RealmSkyTravelLayout(true);
    scene=EditorSceneManager.NewPreviewScene();var physics=RealmSkyArchitectureSmoke.RequireIsolatedPreview(scene);
    owner=InScene(scene,"Isolated visual acceptance");stage=owner.AddComponent<RealmSkyTravelStage>();
    stage.Build(layout,RealmSkyAssetPlacement.BuildNativeGameplayReviewCity,Resources.Load<Material>("Sky0596/Materials/b_path"),Resources.Load<Material>("Sky0596/Materials/b_wood"));
    Require(stage.Root&&!stage.Root.gameObject.activeSelf,"transaction inactive");SceneManager.MoveGameObjectToScene(stage.Root.gameObject,scene);
    foreach(var c in stage.Cities){Require(c&&!c.gameObject.activeSelf,"stage child inactive");c.gameObject.SetActive(true);}
    stage.Causeways.gameObject.SetActive(true);stage.Root.gameObject.SetActive(true);Physics.SyncTransforms();physics.Simulate(.02f);
    palette=ScriptableObject.CreateInstance<DemoPalette>();palette.uniformBlue=Resources.Load<Material>("Sky0596/Materials/b_path");Require(palette.uniformBlue,"actual palette");
    var bodies=AddBodies(stage,report,palette);
    var camera=InScene(scene,"Actual URP evidence camera").AddComponent<Camera>();camera.scene=scene;camera.enabled=false;camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=new Color(.55f,.70f,.83f,1);camera.nearClipPlane=.08f;camera.farClipPlane=650;camera.allowHDR=false;camera.allowMSAA=false;
    var light=InScene(scene,"Visual QA daylight").AddComponent<Light>();light.type=LightType.Directional;light.color=new Color(1,.93f,.83f);light.intensity=2.2f;light.transform.rotation=Quaternion.Euler(43,-35,0);
    var fill=InScene(scene,"Visual QA fill").AddComponent<Light>();fill.type=LightType.Directional;fill.color=new Color(.82f,.9f,1);fill.intensity=.8f;fill.transform.rotation=Quaternion.Euler(30,145,0);
    border=DiagnosticMaterial(new Color(1,.75f,.08f));good=DiagnosticMaterial(new Color(.1f,.9f,.3f));isolated=DiagnosticMaterial(new Color(1,.12f,.1f));obstructed=DiagnosticMaterial(new Color(.60f,.18f,.85f));
    foreach(var f in flags){
     StageOff();int id=f.id;var old=Array.Find(structural.siteReports,x=>x.id==id);Require(old!=null&&old.hostReviewRequired&&old.hostFlags.SequenceEqual(f.hostBlockers),"same site flags "+id);
     var city=layout.Cities[old.city];var node=city.Get(id);var site=FindSite(stage.Cities[old.city],id);var center=V(city.World(node));
     var grid=RealmSkyStructuralAcceptance.VisualGrid(physics,stage,layout,old.city,id,out var entry,out var landings,out int mirror);
     Require(grid.FreeCount==old.freeCells&&grid.ReachedCount==old.reachedCells&&landings.Length==old.landingTargets,"same native grid counts "+id);
     var box=Boxes(site);Require(box.Length==old.proxyBoxes&&box.Length<=48,"same active structural boxes "+id);
     var npc=RealmSkyNpcR2.Rows.Where(x=>x.Node==id).OrderBy(x=>x.Id,StringComparer.Ordinal).Select(x=>x.Id).ToArray();
     var act=RealmSkyGameplayPlan.ReviewAnchors.Where(x=>x.Node==id).ToArray();
     Require(npc.Length==old.npcTargets&&act.Length==old.actionTargets,"exact required anchors "+id);
     var sr=new Site{id=id,city=old.city,label=site.name,proxyBoxes=box.Length,freeCells=grid.FreeCount,reachedCells=grid.ReachedCount,nativeMirror=mirror,hostFlags=f.hostBlockers,center=center,entry=entry,landings=landings,npcIds=npc,npcAnchors=npc.Select(x=>bodies[x].transform.localPosition).ToArray(),actionIds=act.Select(x=>x.Id).ToArray(),actionAnchors=act.Select(x=>new Vector3(x.X,0,x.Z)).ToArray(),nativeProxyBounds=box.Select(x=>new ProxyBounds{localCenter=x.center,localSize=x.size,worldCenter=x.bounds.center,worldSize=x.bounds.size,rotation=x.transform.rotation}).ToArray()};
     sites.Add(sr);report.sites++;
     var sf=new List<Frame>();void Add(Frame frame){sf.Add(frame);frames.Add(frame);}
     string key="site"+id.ToString("D2");var guest=Guest(grid,entry,node.Radius);
     Add(Capture(camera,site,bodies,report,"guest",key+"-guest",id,0,0,mirror,center+guest+Vector3.up*1.62f,center+entry*.45f+Vector3.up*2.15f,false,0));
     float roof=site.GetComponentsInChildren<Renderer>(true).Where(x=>x.gameObject.activeInHierarchy).Max(x=>x.bounds.max.y);
     var top=center+Vector3.up*Mathf.Max(Mathf.Max(25,node.Radius*3.1f),roof-center.y+node.Radius*1.5f);
     overlay=Overlay(scene,box,border);try{Add(Capture(camera,site,bodies,report,"top",key+"-top",id,0,0,mirror,top,center,true,node.Radius*1.28f,overlay:true));}finally{DestroyOverlay(overlay);overlay=null;}
     foreach(var c in Bands.Where(x=>x.Site==id)){
      var route=FindBand(layout,c.Site,c.Other);float run=route.NodeA==id?0:route.Length;
      float lane=c.Mirror*(route.Width*.5f-.63f);var at=V(route.At(run,route.FloorAt(run),lane));
      string name=key+"-band-"+(c.Mirror<0?"M":"P")+"-"+c.Other.ToString("D2");
      Add(Capture(camera,site,bodies,report,"physical-band",name,id,c.Other,c.Mirror,mirror,at+Vector3.up*1.62f,center+Vector3.up*1.62f,false,0,lane));report.physicalBands++;
     }
     if(id==13||id==31){
      overlay=Overlay(scene,box,border);try{Add(Capture(camera,site,bodies,report,"budget-proxy",key+"-budget",id,0,0,mirror,top,center,true,node.Radius*1.2f,overlay:true));report.budgetViews++;}finally{DestroyOverlay(overlay);overlay=null;}
     }
     if(id==48){
      var free=grid.FreeCoordinates(false).Select(V).ToArray();var reached=grid.FreeCoordinates(true).Select(V).ToArray();
      var set=new HashSet<Vector3>(reached);var disconnected=free.Where(x=>!set.Contains(x)).ToArray();
      var blocked=grid.BlockedCoordinates().Select(V).ToArray();
      Require(free.Length==599&&reached.Length==578&&disconnected.Length==21&&blocked.Length==118&&free.Length+blocked.Length==717,"native site48 exact grid; never infer coordinates");
      Require(!new HashSet<Vector3>(free).Overlaps(blocked)&&new HashSet<Vector3>(blocked).Count==blocked.Length,"native sampled blocked partition");
      var pocket=new Pocket{site=id,free=free.Length,reached=reached.Length,disconnected=disconnected.Length,blocked=blocked.Length,sampled=free.Length+blocked.Length,gridRadius=node.Radius-.45f,nativeMirror=mirror,center=center,entry=entry,landings=landings,freeLocal=free,reachedLocal=reached,disconnectedLocal=disconnected,blockedLocal=blocked,npcAnchors=sr.npcAnchors};
      Write("site48-grid.json",pocket);report.pocketSha256=Sha(File.ReadAllBytes(Path.Combine(Output,"site48-grid.json")));
      // Diagnostic cutaway ONLY: temporarily hide physical site's decorative
      // renderers, not colliders; show native sampled ground and box outlines.
      var hidden=site.GetComponentsInChildren<Renderer>(true).Where(x=>x.enabled&&x.name!="Island ground collision/visible deck").ToArray();
      foreach(var rr in hidden)rr.enabled=false;
      try{overlay=Overlay(scene,box,border,reached,disconnected,center,good,isolated,blocked,obstructed);Add(Capture(camera,site,bodies,report,"native-grid-cutaway",key+"-grid",id,0,0,mirror,top,center,true,node.Radius*1.15f,overlay:true,cutaway:true,pocket:pocket));report.pocketViews++;}
      finally{DestroyOverlay(overlay);overlay=null;foreach(var rr in hidden)rr.enabled=true;}
     }
     sr.frames=sf.ToArray();
     report.siteReports=sites.ToArray();report.frames=frames.ToArray();Write("visual-review.json",report);
    }
    Require(report.sites==58&&report.nativeBodies==22&&report.physicalBands==11&&report.budgetViews==2&&report.pocketViews==1&&frames.Count==Count,"exact visual capture coverage");
    Require(report.capturedFrames==Count&&frames.All(f=>f.status=="CAPTURED_MANUAL_PENDING"),"one or more actual native render frames failed");
    report.captureEvidenceComplete=true;
   }catch(Exception e){report.error=e.GetType().Name+": "+e.Message;report.captureEvidenceComplete=false;}
   finally{
    try{DestroyOverlay(overlay);if(stage)stage.Clear();if(owner)UnityEngine.Object.DestroyImmediate(owner);if(scene.IsValid())EditorSceneManager.ClosePreviewScene(scene);
     foreach(var m in new[]{border,good,isolated,obstructed})if(m)UnityEngine.Object.DestroyImmediate(m);if(palette)UnityEngine.Object.DestroyImmediate(palette);
     StageOff();
    }catch(Exception e){report.error+=" cleanup: "+e.Message;report.captureEvidenceComplete=false;}
    try{
     GraphicsSettings.defaultRenderPipeline=priorGraphics;QualitySettings.renderPipeline=priorQuality;
     Require(GraphicsSettings.defaultRenderPipeline==priorGraphics&&QualitySettings.renderPipeline==priorQuality,"restored project pipeline references");
     report.pipelineRestored=true;
     if(transientPipeline)UnityEngine.Object.DestroyImmediate(transientPipeline);
     if(transientRenderer)UnityEngine.Object.DestroyImmediate(transientRenderer);
    }catch(Exception e){report.error+=" pipeline restore: "+e.Message;report.captureEvidenceComplete=false;}
    report.activation=RealmSkyTravelRuntime.StageCompileEnabled||RealmSkyNpcR2.Active;
    if(report.activation)report.captureEvidenceComplete=false;
    report.siteReports=sites.ToArray();report.frames=frames.ToArray();Write("visual-review.json",report);
   }
   Require(report.captureEvidenceComplete&&report.pipelineRestored&&!report.activation&&!report.productionEligible&&!report.manualApproved&&!report.receiptGenerated,"actual visual capture incomplete: "+report.error);
   File.WriteAllText(Path.Combine(Output,".visual-capture.success"),"Sky0596 actual native visual captures=130; sites=58; manual-review=pending; flight-respawn=pending; activation=off; receipt=absent\n");
  }
 }
}
