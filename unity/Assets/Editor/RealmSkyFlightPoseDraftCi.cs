using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
namespace SealUnity.Editor {
 // PROPOSED isolated native visual/controller smoke. The batch-only prep may
 // create the ordinary generated Editor scene; it never enters PlayMode,
 // registers a world, executes DemoBootstrap gameplay, reads player saves or contacts a server.
 public static class RealmSkyFlightPoseDraftCi {
  [Serializable] sealed class VariantResult {
   public string id,resource,resourceGitBlob;public int hz,paired,airTicks,wingGroups;public float minLeft=90,minRight=90,maxLeft=-90,maxRight=-90,initialPhase,groundY,finalY,maxHeight,forwardTravel,sideTravel,upTravel,downTravel;
   public bool groundedStart,groundedEnd,opened,folded,negativeStageGate;
  }
  [Serializable] sealed class Evidence {
   public string schema="sky0596-native-flight-pose-draft-v1",activeFlightControls="PENDING_REAL_GAMEPLAY_STAGE_OFF",activeRecoveryRespawn="PENDING_REAL_GAMEPLAY_STAGE_OFF",onlineAndSaves="PENDING_ISOLATED_GAMEPLAY_QA",visualScreenshots="PENDING_NATIVE_RENDER";
   public bool activation=false,productionEligible=false,receiptGenerated=false;public int fixtures,paired,airTicks;public VariantResult[] variants;
  }
  static readonly System.Collections.Generic.Dictionary<string,string> WingBlobs=new System.Collections.Generic.Dictionary<string,string>(StringComparer.Ordinal){
   {"AuthoredHumans/wing_generic_0_0_0_wingwrap","213dda4d3c1eb4ae9272ef0b22eade20f9479746"},
   {"AuthoredHumans/wing_generic_0_0_1_wingwrap","0a4253d90b3b18250a0f88b67a2ca7fbb51f7034"},
   {"AuthoredHumans/wing_generic_0_1_0_wingwrap","26f9447adea72954278d738f665079626f9cc056"},
   {"AuthoredHumans/wing_generic_0_1_1_wingwrap","be1af0f3c61f6b6074aad04ac69b40f80d7f3fd6"},
   {"AuthoredHumans/wing_generic_1_0_0_wingwrap","5f9857d559b7cbf82719f7ccca01fdea4aad6404"},
   {"AuthoredHumans/wing_generic_1_0_1_wingwrap","bdae18003488e4dfa097cea28c168110e5e0aafb"},
   {"AuthoredHumans/wing_generic_1_1_0_wingwrap","337f858e1ddd13019585206b2cfa2676149428e3"},
   {"AuthoredHumans/wing_generic_1_1_1_wingwrap","fc2810ebfc4d45b1a740bf87a1e7196554bea69d"},
   {"AuthoredHumans/wing_generic_2_0_0_wingwrap","811831b9e8fc557ee4e417fa4219585f8a048ea4"},
   {"AuthoredHumans/wing_generic_2_0_1_wingwrap","f72d84e5f132577e85c90dc927e71849c06e522c"},
   {"AuthoredHumans/wing_generic_2_1_0_wingwrap","254b378c362c17c40e23c851064424ed4c1c40af"},
   {"AuthoredHumans/wing_generic_2_1_1_wingwrap","ded155cded6fe5711725544ccecc62eaf24652ef"},
   {"AuthoredHumans/wing_generic_3_0_0_wingwrap","aaacb78207a7d4558a033151780b002707711e7e"},
   {"AuthoredHumans/wing_generic_3_0_1_wingwrap","935f384151e10ccf759176d080e5f10b751612f2"},
   {"AuthoredHumans/wing_generic_3_1_0_wingwrap","4feeb7e1675e4ac6bad0b88e7d65df02000dcd61"},
   {"AuthoredHumans/wing_generic_3_1_1_wingwrap","48618f849c7a183c61e5c2bebe5395d8c2d76d9e"},
  };
  static string GitBlob(byte[] data){var prefix=System.Text.Encoding.ASCII.GetBytes("blob "+data.Length.ToString(System.Globalization.CultureInfo.InvariantCulture)+"\0");var bytes=new byte[prefix.Length+data.Length];System.Buffer.BlockCopy(prefix,0,bytes,0,prefix.Length);System.Buffer.BlockCopy(data,0,bytes,prefix.Length,data.Length);using(var sha=System.Security.Cryptography.SHA1.Create())return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
  static void Require(bool q,string label){if(!q)throw new InvalidOperationException("Native flight pose draft: "+label);}
  static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
  static float Smooth(float x){x=Mathf.Clamp01(x);return x*x*(3-2*x);}
  // Exact host-tested trajectory shape. Controller.Move, not transforms, realizes it.
  static float Height(float t){if(t<.35f)return 0;if(t<1.10f)return 1.30f*Smooth((t-.35f)/.75f);if(t<2.70f)return 1.30f;if(t<3.65f)return 1.30f*(1-Smooth((t-2.70f)/.95f));return 0;}
  static float Forward(float t){if(t<.85f)return 0;if(t<1.65f)return 4.8f*Smooth((t-.85f)/.8f);if(t<2.45f)return 4.8f;if(t<3.25f)return 4.8f*(1-Smooth((t-2.45f)/.8f));return 0;}
  static float Yaw(float t)=>42*Smooth((t-1.65f)/.9f);
  static float Right(float t)=>t<1.65f||t>2.65f?0:1.55f*Mathf.Sin(Mathf.PI*(t-1.65f));
  static float SignedKnee(RealmVisualAvatar a,int hip,int knee,int foot){
   var b=a.BodyRenderer.bones;Require(b.Length>=16,"actual canonical body bones");var pelvis=b[0];
   var h=pelvis.InverseTransformPoint(b[hip].position);var k=pelvis.InverseTransformPoint(b[knee].position);var f=pelvis.InverseTransformPoint(b[foot].position);
   var u=k-h;var v=f-k;
   return (float)(Math.Atan2(u.y*v.z-u.z*v.y,u.y*v.y+u.z*v.z)*180/Math.PI);
  }
  // Exactly the previous host paired format FLV1, but native Unity BakeMesh.
  // Destroy each temporary mesh in finally; native samples remain compressed.
  static void MeshData(BinaryWriter f,SkinnedMeshRenderer r,Transform reference){
   Require(r&&r.sharedMesh,"actual renderer mesh");var bake=new Mesh();
   try{
    r.BakeMesh(bake);var v=bake.vertices;var faces=Enumerable.Range(0,r.sharedMesh.subMeshCount).SelectMany(i=>r.sharedMesh.GetTriangles(i)).ToArray();
    Require(v.Length>0&&v.Length==r.sharedMesh.vertexCount&&faces.Length>0&&faces.Length%3==0,"actual baked topology");
    f.Write(v.Length);f.Write(faces.Length);
    foreach(var p in v){var q=reference.InverseTransformPoint(r.transform.TransformPoint(p));Require(Finite(q.x)&&Finite(q.y)&&Finite(q.z),"finite native baked vertex");f.Write(q.x);f.Write(q.y);f.Write(q.z);}
    foreach(var i in faces){Require(i>=0&&i<v.Length,"actual triangle index");f.Write(i);}
   }finally{UnityEngine.Object.DestroyImmediate(bake);}
  }
  static void Capture(BinaryWriter f,SkinnedMeshRenderer[] rs,Transform reference){Require(rs.Length==9,"one body and eight actual wing groups");f.Write(rs.Length);foreach(var r in rs)MeshData(f,r,reference);}
  // Diagnostic evidence only: targeted samples retain the strict ordinary capture.
  // Temporary bone hypotheses are restored, never installed in runtime code.
  static bool DiagnosticTick(string id,int tick){
   if(id=="generic_0_0_1__30Hz")return (tick>=33&&tick<=109);
   return id.EndsWith("_1_1__60Hz",StringComparison.Ordinal)&&tick>=195&&tick<=218;
  }
  static void DescribeTriangles(string id,SkinnedMeshRenderer body,int[] triIds){
   var mesh=body.sharedMesh;var tris=Enumerable.Range(0,mesh.subMeshCount).SelectMany(i=>mesh.GetTriangles(i)).ToArray();var weights=mesh.boneWeights;var verts=mesh.vertices;
   foreach(int t in triIds){
    if(t<0||t*3+2>=tris.Length)continue;
    var ids=new[]{tris[t*3],tris[t*3+1],tris[t*3+2]};
    var details=ids.Select(i=>{
     var b=weights[i];var v=verts[i];return $"v{i} ({v.x:F3},{v.y:F3},{v.z:F3}) {body.bones[b.boneIndex0].name}:{b.weight0:F2},{body.bones[b.boneIndex1].name}:{b.weight1:F2}";
    });
    Debug.Log("Sky flight diagnostic "+id+" body triangle "+t+" "+string.Join(" | ",details));
   }
  }
  static void DiagnosticCandidates(string id,int tick,RealmVisualAvatar a,SkinnedMeshRenderer[] rs,string output){
   var bones=a.BodyRenderer.bones;var rotation=bones.Select(x=>x.localRotation).ToArray();var position=bones.Select(x=>x.localPosition).ToArray();
   string dir=Path.Combine(Directory.GetParent(output).FullName,"diagnostic-paired");Directory.CreateDirectory(dir);
   try{
    // Neutral relative head avoids sweeping shoulder coverts; trial forward
    // thigh angles retain actual candidate knees/feet and the wing phase.
    foreach(int hip in new[]{0,-12,-20,-28,-36}){
     for(int i=0;i<bones.Length;i++){bones[i].localRotation=rotation[i];bones[i].localPosition=position[i];}
     bones[3].localRotation=Quaternion.identity;
     if(hip!=0){bones[10].localRotation=Quaternion.Euler(hip,0,-1);bones[13].localRotation=Quaternion.Euler(hip+2,0,1);}
     float l=SignedKnee(a,10,11,12),r=SignedKnee(a,13,14,15);Require(l>5&&r>5&&l<50&&r<50,"diagnostic signed knee "+id);
     string file=Path.Combine(dir,id+"__trajectory__"+tick.ToString("D4")+"__hip_"+hip+".bin.gz");
     using(var stream=File.Create(file))using(var gz=new GZipStream(stream,System.IO.Compression.CompressionLevel.Fastest))using(var writer=new BinaryWriter(gz)){
      writer.Write(0x31564c46);Capture(writer,rs,a.UpperBackBone);a.Pose(0,0,false,true);Capture(writer,rs,a.UpperBackBone);
     }
    }
   }finally{for(int i=0;i<bones.Length;i++){bones[i].localRotation=rotation[i];bones[i].localPosition=position[i];}}
  }
  static void NegativeGate(CharacterController body,VariantResult row){
   var x=body.transform.position;var runtime=body.gameObject.AddComponent<RealmSkyTravelRuntime>();
   try{
    Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active&&!runtime.Prepared&&!runtime.Active,"stage-off invariant");
    Require(!runtime.Begin(5)&&!runtime.TryRecovery(body,out _)&&!runtime.TryArrival(body,out _)&&!runtime.TryRestore(body,0,new RealmSkyTravelLayout.Point(0,0,0),out _)&&!runtime.TryPersistence(body,x,out _),"inactive recovery/arrival/persistence denied");
    Require((x-body.transform.position).sqrMagnitude<1e-10f&&body.enabled&&!runtime.Active&&!runtime.Prepared,"no gate-side movement or save");row.negativeStageGate=true;
   }finally{UnityEngine.Object.DestroyImmediate(runtime);}
  }
  static bool Support(PhysicsScene physics,CharacterController body,Collider floor){
   bool enabled=body.enabled;var at=body.transform.position;
   try{body.enabled=false;Physics.SyncTransforms();
    return physics.Raycast(at+Vector3.up*.25f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore)&&hit.collider==floor&&Mathf.Abs(hit.point.y)<.01f&&physics.OverlapCapsule(at+Vector3.up*.39f,at+Vector3.up*1.41f,.29f,new Collider[32],~0,QueryTriggerInteraction.Ignore)==0;
   }finally{body.enabled=enabled;Physics.SyncTransforms();}
  }
  static VariantResult Verify(Scene scene,PhysicsScene physics,BoxCollider floor,DemoPalette palette,RealmVisualAvatar.Style style,bool armored,bool powerful,int hz,string output){
   var id="generic_"+(int)style+"_"+(armored?1:0)+"_"+(powerful?1:0)+"__"+hz+"Hz";
   var row=new VariantResult{id=id,hz=hz};GameObject root=null;
   try{
    root=new GameObject(id);SceneManager.MoveGameObjectToScene(root,scene);root.transform.position=new Vector3(0,.15f,0);
    var body=root.AddComponent<CharacterController>();body.height=1.80f;body.radius=.33f;body.center=new Vector3(0,.91f,0);body.stepOffset=.35f;body.slopeLimit=50;body.skinWidth=.035f;
    Physics.SyncTransforms();body.Move(Vector3.down*.5f);body.Move(Vector3.down*.04f);Require(body.isGrounded&&Support(physics,body,floor),"actual test platform controller grounding "+id);row.groundedStart=true;row.groundY=root.transform.position.y;
    var a=RealmVisualAvatar.Build(root.transform,palette,armored,style,RealmAuthoredHuman.Variant.Legacy);Require(a&&!a.UsesAuthoredHuman&&a.BodyRenderer,"actual generic body "+id);
    row.resource=RealmAuthoredHuman.ResourceRoot+a.WingGenericKey(powerful)+"_wingwrap";
    var source=Resources.Load<TextAsset>(row.resource);Require(source&&source.bytes.Length==260422&&WingBlobs.ContainsKey(row.resource),"exact existing signed wing-wrap binary "+row.resource);row.resourceGitBlob=GitBlob(source.bytes);Require(row.resourceGitBlob==WingBlobs[row.resource],"exact Unity TextAsset bytes "+row.resource);
    using(var reader=new BinaryReader(new MemoryStream(source.bytes,false)))Require(reader.ReadUInt32()==0x32505757&&reader.ReadByte()==8&&reader.ReadByte()==5,"actual WWP2 five wrap stages");
    var w=RealmWings.Create(root.transform,palette,powerful);var feathers=w.GetComponentsInChildren<SkinnedMeshRenderer>(true);Require(feathers.Length==8&&feathers.All(r=>r.sharedMesh&&r.sharedMesh.blendShapeCount>=6),"actual eight fitted wrap groups "+id);row.wingGroups=8;
    var rs=new[]{a.BodyRenderer}.Concat(feathers).ToArray();
    for(int i=0;i<80;i++){a.PoseLocomotion(i*.02f,0,0,false,0,false,false,0);w.AdvancePose(.02f);}
    // Vary 60Hz starting phase through real grounded AdvancePose, not reflection.
    if(hz==60)w.AdvancePose(.13f*((int)style+1));row.initialPhase=w.FlightVisualPhase;
    var samples=hz==30?Enumerable.Range(11,99).Concat(new[]{0,110,114,132}).ToArray():Enumerable.Range(21,198).Concat(new[]{0,219,228,264}).ToArray();
    float dt=1f/hz;int ticks=hz==30?132:264;
    for(int tick=0;tick<=ticks;tick++){
     float t=tick*dt,yaw=Yaw(t);bool flying=t>=.35f&&t<3.65f;
     root.transform.rotation=Quaternion.Euler(0,yaw,0);
     var before=root.transform.position;
     var delta=root.transform.rotation*new Vector3(Right(t),0,Forward(t))*dt;
     delta.y=flying?row.groundY+Height(t)-before.y:-.04f;
     body.Move(delta);
     var measured=root.transform.position-before;var local=root.transform.InverseTransformDirection(measured)/dt;
     Require(Finite(local.x)&&Finite(local.y)&&Finite(local.z),"finite actual controller displacement "+id);
     row.maxHeight=Mathf.Max(row.maxHeight,root.transform.position.y-row.groundY);if(flying){row.forwardTravel+=Mathf.Max(0,local.z)*dt;row.sideTravel+=Mathf.Abs(local.x)*dt;row.upTravel+=Mathf.Max(0,measured.y);row.downTravel+=Mathf.Max(0,-measured.y);}
     w.Flying=flying;RealmFlightVisual.Input? input=flying?new RealmFlightVisual.Input(local.x,local.z,measured.y/dt,yaw,dt,false,w.FlightVisualFullyOpen,w.FlightVisualPhase,w.FlightVisualSpread):null;
     a.PoseLocomotion(t,0,0,false,0,false,flying,new Vector2(local.x,local.z).magnitude,0,1,input);
     w.AdvancePose(dt);row.opened|=w.FlightVisualFullyOpen;
     if(flying){float l=SignedKnee(a,10,11,12),r=SignedKnee(a,13,14,15);Require(l>5&&r>5&&l<50&&r<50,"actual native signed knee "+id+" tick "+tick+": "+l+"/"+r);row.minLeft=Mathf.Min(row.minLeft,l);row.minRight=Mathf.Min(row.minRight,r);row.maxLeft=Mathf.Max(row.maxLeft,l);row.maxRight=Mathf.Max(row.maxRight,r);row.airTicks++;}
     if(!samples.Contains(tick))continue;
     if(flying&&DiagnosticTick(id,tick)){
      if((hz==30&&tick==33)||(hz==60&&tick==195))DescribeTriangles(id,a.BodyRenderer,new[]{1520,1545,3104,3105,3249,4341,4343,4348,4351,4364,4365,4367,4372,4374,4375});
      DiagnosticCandidates(id,tick,a,rs,output);
     }
     string file=Path.Combine(output,id+"__trajectory__"+tick.ToString("D4")+".bin.gz");
     using(var stream=File.Create(file))using(var gz=new GZipStream(stream,System.IO.Compression.CompressionLevel.Fastest))using(var writer=new BinaryWriter(gz)){
      writer.Write(0x31564c46);Capture(writer,rs,a.UpperBackBone);
      // Exact paired old visual baseline, same actual world motion and wing phase.
      // No new geometry policy; this changes only temporary test pose, not physics.
      if(flying)a.Pose(0,0,false,true);else a.PoseLocomotion(t,0,0,false,0,false,false,0);
      Capture(writer,rs,a.UpperBackBone);
     }
     row.paired++;
    }
    // Ensure actual landing and full resting fold after the sampled trajectory.
    for(int i=0;i<80;i++){body.Move(Vector3.down*.04f);a.PoseLocomotion(4.5f+i*.02f,0,0,false,0,false,false,0);w.Flying=false;w.AdvancePose(.02f);}
    row.finalY=root.transform.position.y;row.groundedEnd=body.isGrounded&&Support(physics,body,floor);row.folded=!w.FlightVisualFullyOpen&&w.FlightVisualSpread<.001f;
    Require(row.paired==samples.Length&&row.airTicks==(hz==30?99:198)&&row.opened&&row.folded&&row.groundedEnd&&row.maxHeight>=1.20f&&row.maxHeight<=1.40f&&row.forwardTravel>2f&&row.sideTravel>.40f&&row.upTravel>=1.20f&&row.downTravel>=1.15f&&Mathf.Abs(row.finalY-row.groundY)<.10f,"native trajectory coverage/grounding "+id);
    NegativeGate(body,row);return row;
   }finally{try{if(root)UnityEngine.Object.DestroyImmediate(root);}finally{Physics.SyncTransforms();}}
  }
  // Explicit batch-only entry for an already isolated disposable CI checkout.
  // GenerateDemo writes ONLY project assets/scene settings in that disposable checkout; no PlayMode.
  public static void RunCi(){
   Require(Application.isBatchMode&&!EditorApplication.isPlayingOrWillChangePlaymode&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"fresh batch editor only");
   string previous=Directory.GetCurrentDirectory();string project=Directory.GetParent(Application.dataPath).FullName;
   try{
    Directory.SetCurrentDirectory(project);
    Require(!File.Exists("Assets/Resources/Generated/DemoPalette.asset")&&!File.Exists(DemoProjectBuilder.ScenePath),"fresh disposable checkout without generated scene/palette");
    DemoProjectBuilder.GenerateDemo();
    Require(!Application.isPlaying&&!EditorApplication.isPlayingOrWillChangePlaymode,"never run generated gameplay scene");
    Run();
   }finally{Directory.SetCurrentDirectory(previous);}
  }
  public static void Run(){
   Require(Application.isBatchMode&&!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"editor stage remains off");
   // Exact generated project material asset must be prepared separately in a
   // disposable checkout using the existing editor-only DemoProjectBuilder.
   // Do not create real bootstrap, persist project settings or synthesize palette here.
   var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");Require(palette&&AssetDatabase.LoadAssetAtPath<DemoPalette>("Assets/Resources/Generated/DemoPalette.asset")==palette,"actual generated project palette resource identity");
   string dir=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","Sky0596-flight-pose-draft");Require(!Directory.Exists(dir),"fresh isolated flight evidence directory required");Directory.CreateDirectory(dir);
   string captures=Path.Combine(dir,"paired");Directory.CreateDirectory(captures);var scene=EditorSceneManager.NewPreviewScene();GameObject platform=null;
   var e=new Evidence();var rows=new System.Collections.Generic.List<VariantResult>();
   try{
    var physics=RealmSkyArchitectureSmoke.RequireIsolatedPreview(scene);
    // Explicit isolated controller test platform, NOT a Sky world/guest route.
    platform=new GameObject("Disposable controller test platform");SceneManager.MoveGameObjectToScene(platform,scene);platform.transform.position=new Vector3(0,-.5f,0);var floor=platform.AddComponent<BoxCollider>();floor.size=new Vector3(80,1,80);Physics.SyncTransforms();physics.Simulate(.02f);
    foreach(RealmVisualAvatar.Style style in Enum.GetValues(typeof(RealmVisualAvatar.Style))){
     foreach(bool armored in new[]{false,true})foreach(bool powerful in new[]{false,true})rows.Add(Verify(scene,physics,floor,palette,style,armored,powerful,30,captures));
     rows.Add(Verify(scene,physics,floor,palette,style,true,true,60,captures));
    }
    e.variants=rows.ToArray();e.fixtures=rows.Count;e.paired=rows.Sum(x=>x.paired);e.airTicks=rows.Sum(x=>x.airTicks);
    Require(e.fixtures==20&&e.paired==2456&&e.airTicks==2376,"exact native coverage");
    Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"still stage off");
   }finally{try{if(platform)UnityEngine.Object.DestroyImmediate(platform);}finally{EditorSceneManager.ClosePreviewScene(scene);}}
   // No success marker or gameplay receipt. Independent Blender BVH must verify
   // every exact pair first; actual control/registration/respawn/auth remain pending.
   File.WriteAllText(Path.Combine(dir,"native-flight-pose-report.json"),JsonUtility.ToJson(e,true));
  }
 }
}
