using System;using System.Linq;using System.Collections.Generic;using SealUnity;using UnityEngine;
static class NewResidentsHostSmoke{
 static int n;
 static void Check(bool yes,string s){if(!yes)throw new Exception(s);n++;}
 static float[] V(Vector3 v)=>new[]{v.x,v.y,v.z};
 static float[] Q(Quaternion v)=>new[]{v.q.X,v.q.Y,v.q.Z,v.q.W};
 public static void Verify(DemoPalette p){
  var root=new GameObject("resident test");var baked=new Mesh();var capture=new List<object>();
  foreach(var variant in new[]{RealmAuthoredHuman.Variant.PortWorker,RealmAuthoredHuman.Variant.Stablekeeper,RealmAuthoredHuman.Variant.Pharmacist,RealmAuthoredHuman.Variant.Bathkeeper}){
   var a=RealmVisualAvatar.Build(root.transform,p,false,RealmVisualAvatar.Style.Artisan,variant);
   Check(a.UsesAuthoredHuman&&a.UsesCapturedWalk&&a.AuthoredRenderers.Length==3,"actual individual resident model loaded");
   Check(RealmAuthoredHuman.TryGet(variant,p,out var asset),"actual runtime data");
   var high=a.BodyRenderer;Check(high.sharedMesh.blendShapeCount==1&&a.PortraitBlinkIndex==0,"actual eyelid morph");
   var expected=variant==RealmAuthoredHuman.Variant.PortWorker?new[]{26336,15259,8568}:variant==RealmAuthoredHuman.Variant.Stablekeeper?new[]{25990,15791,9088}:variant==RealmAuthoredHuman.Variant.Pharmacist?new[]{33436,20035,10802}:new[]{33606,18305,9115};
   for(int i=0;i<3;i++){Check(asset.Lods[i].Triangles==expected[i]&&a.AuthoredRenderers[i].bones.Length==18,"exact native-format geometry and shared rig");}
   a.PoseResident(0,87,0,0,RealmMotion.Activity.Idle,0,0,0,1f/30);a.UpdatePortrait(0,87);high.BakeMesh(baked);var before=baked.vertices;
   float peak=Enumerable.Range(1,479).Select(i=>i*.01f).First(t=>RealmMotion.Blink(t,87)>.999f);a.UpdatePortrait(peak,87);high.BakeMesh(baked);Check(before.Zip(baked.vertices,(x,y)=>Vector3.Distance(x,y)).Count(v=>v>.00001f)>200,"real face morph");
   var state=new RealmAuthoredNpcMotion();state.Reset(Vector3.zero,Quaternion.identity);
   float phase=0,clock=RealmMotion.Offset(87)*2,blend=0;var mode=RealmMotion.Activity.Idle;var controller=Vector3.zero;float yaw=0;
   var frames=new List<object>();
   for(int f=0;f<=150;f++){
    float t=f/30f,dt=1f/30;bool walking=(t>=.60f&&t<2.1f)||(t>=3.25f&&t<4.15f),talk=t>=2.1f&&t<3.25f;clock+=dt;
    if(walking){controller+=(t<2.1f?Vector3.forward:Vector3.right)*.85f*dt;yaw=t<2.1f?0:45;}
    var vis=state.Track(controller,Quaternion.Euler(0,yaw,0),dt);phase=a.AdvanceResidentLocomotion(phase,vis.Distance,state.VisualSpeed);RealmMotion.AdvanceResidentActivity(ref mode,ref blend,talk?RealmMotion.Activity.Talk:RealmMotion.Activity.Idle,dt);
    a.PoseResident(clock,87,phase,state.InputWeight,mode,blend,state.VisualSpeed,vis.LocalYaw,dt);
    high.BakeMesh(baked);
    for(int k=0;k<18;k++){var pos=a.transform.InverseTransformPoint(high.bones[k].position);Check(float.IsFinite(pos.x)&&float.IsFinite(pos.y)&&float.IsFinite(pos.z),"finite actual pose");}
    foreach(var v in baked.vertices)Check(float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z),"finite actual deformed surface");
    if(variant==RealmAuthoredHuman.Variant.Pharmacist||variant==RealmAuthoredHuman.Variant.Bathkeeper)
       frames.Add(new { t, bones=high.bones.Select(b=>new { p=V(a.transform.InverseTransformPoint(b.position)),rotation=Q(b.localRotation) }).ToArray() });

   }
   if(frames.Count>0)capture.Add(new {variant=variant.ToString(),fps=30,frames});
  }
  var path=Environment.GetEnvironmentVariable("SOD_NEW_RESIDENT_POSES");
  if(!string.IsNullOrEmpty(path))System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(capture));
  Console.WriteLine("Resident host exact geometry, blink and 604 captured poses: "+n+" checks passed; not actual Unity.");
 }
}
