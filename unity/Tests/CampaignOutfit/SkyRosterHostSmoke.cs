using System;using System.Linq;using System.Collections.Generic;using SealUnity;using UnityEngine;
static class SkyRosterHostSmoke
{
    static int checks;
    static void Check(bool v,string message){if(!v)throw new Exception(message);checks++;}
    static object DumpMesh(SkinnedMeshRenderer renderer,Vector3[] points,Transform avatar=null){
        var mesh=renderer.sharedMesh;
        float[][] basis=null;
        if(avatar!=null)basis=new[]{Vector3.zero,Vector3.right,Vector3.up,Vector3.forward}.Select(v=>avatar.InverseTransformPoint(renderer.transform.TransformPoint(v))).Select(v=>new[]{v.x,v.y,v.z}).ToArray();
        return new{vertices=points.Select(v=>new[]{v.x,v.y,v.z}).ToArray(),uv=mesh.uv.Select(v=>new[]{v.x,v.y}).ToArray(),faces=Enumerable.Range(0,mesh.subMeshCount).Select(mesh.GetTriangles).ToArray(),materials=renderer.sharedMaterials.Select(m=>{var c=m.GetColor("_BaseColor");return new{name=m.name,color=new[]{c.r,c.g,c.b},tex=m.GetTexture("_BaseMap")?.name};}).ToArray(),basis};
    }
    public static void ExportGeneric(DemoPalette palette,string directory){
        System.IO.Directory.CreateDirectory(directory);
        foreach(RealmVisualAvatar.Style style in Enum.GetValues(typeof(RealmVisualAvatar.Style)))foreach(bool armored in new[]{false,true})foreach(bool powerful in new[]{false,true}){
            var root=new GameObject("Wing fit generic actor");var a=RealmVisualAvatar.Build(root.transform,palette,armored,style);
            var wings=RealmWings.Create(root.transform,palette,powerful);
            var sk=wings.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true);var baked=new Mesh();var sample=new List<object>();
            a.BodyRenderer.BakeMesh(baked);var points=baked.vertices.Select(v=>a.transform.InverseTransformPoint(a.BodyRenderer.transform.TransformPoint(v))).ToArray();var body=DumpMesh(a.BodyRenderer,points);
            var torsoMask=a.BodyRenderer.sharedMesh.boneWeights.Select(w=>{
                int[] ids={w.boneIndex0,w.boneIndex1,w.boneIndex2,w.boneIndex3};float[] weights={w.weight0,w.weight1,w.weight2,w.weight3};float arm=0;
                for(int i=0;i<4;i++)if(ids[i]>=4&&ids[i]<=9)arm+=weights[i];return arm<.12f;
            }).ToArray();
            foreach(var m in sk){m.BakeMesh(baked);sample.Add(DumpMesh(m,baked.vertices.Select(v=>a.transform.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray(),a.transform));}
            var name="wing_generic_"+(int)style+"_"+(armored?1:0)+"_"+(powerful?1:0);
            System.IO.File.WriteAllText(System.IO.Path.Combine(directory,name+".json"),System.Text.Json.JsonSerializer.Serialize(new{body,torsoMask,frames=new[]{new{frame=0,meshes=sample}}}));
            Console.WriteLine("Generic wing frame "+name);
        }
    }
    public static void VerifyGeneric(DemoPalette palette){
        int count=0;
        foreach(RealmVisualAvatar.Style style in Enum.GetValues(typeof(RealmVisualAvatar.Style)))foreach(bool armored in new[]{false,true})foreach(bool powerful in new[]{false,true}){
            var root=new GameObject("Wing verification generic actor");var a=RealmVisualAvatar.Build(root.transform,palette,armored,style);
            var wings=RealmWings.Create(root.transform,palette,powerful);var parts=wings.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true);var baked=new Mesh();
            Check(parts.Length==8&&parts.All(m=>m.sharedMesh.blendShapeCount==6&&m.sharedMesh.GetBlendShapeName(5)=="Embrace100"),"generic wing style has full wrap");
            float folded=0,flight=0;string dump=Environment.GetEnvironmentVariable("SOD_GENERIC_WING_DUMP");var captures=new List<object>();
            void Capture(int frame){
                if(string.IsNullOrEmpty(dump))return;
                a.BodyRenderer.BakeMesh(baked);var body=DumpMesh(a.BodyRenderer,baked.vertices.Select(v=>a.transform.InverseTransformPoint(a.BodyRenderer.transform.TransformPoint(v))).ToArray());
                var sample=new List<object>();foreach(var m in parts){m.BakeMesh(baked);sample.Add(DumpMesh(m,baked.vertices.Select(v=>a.transform.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray()));}
                captures.Add(new {frame,body,meshes=sample});
            }
            for(int f=0;f<90;f++){
                wings.Flying=f>=25&&f<65;wings.AdvancePose(1f/30);if(f!=0&&f!=26&&f!=30&&f!=35&&f!=45&&f!=75&&f!=80&&f!=89)continue;
                float min=0,max=0;foreach(var m in parts){m.BakeMesh(baked);foreach(var v in baked.vertices){var q=a.transform.InverseTransformPoint(m.transform.TransformPoint(v));Check(float.IsFinite(q.x)&&float.IsFinite(q.y)&&float.IsFinite(q.z),"generic actual baked feather");min=Mathf.Min(min,q.x);max=Mathf.Max(max,q.x);}}
                if(f==0||f==89){folded=Mathf.Max(folded,max-min);Check(max-min<1.15f&&parts.All(m=>m.GetBlendShapeWeight(5)>99.9f),"generic folded silhouette");Capture(f);}
                if(f==45){flight=max-min;Check(parts.All(m=>Enumerable.Range(0,6).All(k=>m.GetBlendShapeWeight(k)<.1f)),"generic fully open flight");}
            }
            Check(flight>folded*3.1f,"generic flight span preserved");
            for(int f=0;f<=120;f++){bool walking=f>=20&&f<65;float attack=f>=80&&f<100?(f-80)/20f:0;a.PoseLocomotion(f/30f,f*.22f,walking?.75f:0,false,attack,false,false,walking?1.5f:0);wings.AdvancePose(1f/30f);if(f==0||f==15||f==45||f==90||f==120)Capture(100+f);}
            if(!string.IsNullOrEmpty(dump))System.IO.File.WriteAllText(System.IO.Path.Combine(dump,a.WingGenericKey(powerful)+"-motion.json"),System.Text.Json.JsonSerializer.Serialize(captures));
            Console.WriteLine("GENERIC WING "+a.WingGenericKey(powerful)+" folded "+folded.ToString("F3")+" flight "+flight.ToString("F3"));count++;
        }
        Check(count==16,"all four player styles and both armor/power states");Console.WriteLine("GENERIC WINGS "+count+" models; "+checks+" host checks; NOT native Unity.");
    }
    public static void Verify(DemoPalette palette,string ids)
    {
        var requested=ids.Split(',').Where(x=>x.Length>0).ToArray();
        var selected=RealmSkyNpcRoster.Entries.Where(e=>requested.Contains(e.Id)).ToArray();
        Check(selected.Length==requested.Length&&selected.Select(x=>x.Id).Distinct().Count()==selected.Length,"exact identity roster subset");
        var captures=new List<object>();var baked=new Mesh();
        foreach(var entry in selected){
            var root=new GameObject("NPC body "+entry.Id);
            var a=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,entry.Variant);
            Check(a.UsesAuthoredHuman&&a.UsesCapturedWalk&&a.AuthoredRenderers.Length==3,"loaded actual authored "+entry.Id);
            Check(RealmAuthoredHuman.TryGet(entry.Variant,palette,out var asset),"exact binary source "+entry.Id);
            Check(asset.Lods[0].Triangles>asset.Lods[1].Triangles&&asset.Lods[1].Triangles>asset.Lods[2].Triangles,"strict decreasing LOD budget");
            var mount=a.WingMountLocal(entry.Powerful)+asset.Joints[1];var l=asset.Joints[4];var r=asset.Joints[7];
            float expectedY=(l.y+r.y)*.5f-.065f;float back=asset.Lods[0].Mesh.vertices.Where(v=>Mathf.Abs(v.x)<.16f&&Mathf.Abs(v.y-expectedY)<.065f).Min(v=>v.z);
            Check(Mathf.Abs(mount.y-expectedY)<.00001f&&Mathf.Abs(mount.z-back+.012f)<.00001f,"anatomical wing root "+entry.Id);
            Check(a.WingShoulderHalfWidth(entry.Powerful)>=.115f&&a.WingShoulderHalfWidth(entry.Powerful)<=.18f,"measured shoulder lane");
            var wings=RealmWings.Create(root.transform,palette,entry.Powerful);
            Check(wings.transform.parent==a.UpperBackBone&&wings.Powerful==entry.Powerful,"real production wing attachment");
            var meshes=wings.gameObject.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Check(meshes.Length==8&&meshes.All(m=>m.sharedMesh.vertexCount>0&&m.sharedMesh.blendShapeCount==6&&m.sharedMesh.GetBlendShapeName(0)=="Fold"&&m.sharedMesh.GetBlendShapeName(1)=="BackClearance"&&m.sharedMesh.GetBlendShapeName(5)=="Embrace100"),"8 real foldable feather mesh groups");
            var update=typeof(RealmWings).GetMethod("Update",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
            var wingDumps=new List<object>();var wingBake=new Mesh();float groundSpan=0,flightSpan=0;
            string dump=Environment.GetEnvironmentVariable("SOD_WING_DUMP");
            a.BodyRenderer.BakeMesh(baked);var restBody=baked.vertices.Select(v=>a.transform.InverseTransformPoint(a.BodyRenderer.transform.TransformPoint(v))).ToArray();
            if(Environment.GetEnvironmentVariable("SOD_WING_WRAP_CAPTURE")=="1"&&!string.IsNullOrEmpty(dump)){
                var sample=new List<object>();foreach(var m in meshes){m.BakeMesh(wingBake);sample.Add(DumpMesh(m,wingBake.vertices.Select(v=>a.transform.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray(),a.transform));}
                System.IO.File.WriteAllText(System.IO.Path.Combine(dump,entry.Id+".json"),System.Text.Json.JsonSerializer.Serialize(new{body=DumpMesh(a.BodyRenderer,restBody),frames=new[]{new{frame=0,meshes=sample}}}));continue;
            }
            if(Environment.GetEnvironmentVariable("SOD_WING_FIT_ONLY")=="1"&&!string.IsNullOrEmpty(dump)){
                var fitField=typeof(RealmWings).GetField("backClearance",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                var pose=typeof(RealmWings).GetMethod("ApplyPose",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.NonPublic);
                float original=(float)fitField.GetValue(wings);
                foreach(float fit in new[]{0f,.16f}){
                    fitField.SetValue(wings,fit);pose.Invoke(wings,new object[]{0f});
                    var sample=new List<object>();foreach(var m in meshes){m.BakeMesh(wingBake);sample.Add(DumpMesh(m,wingBake.vertices.Select(v=>a.transform.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray()));}
                    wingDumps.Add(new {fit,meshes=sample});
                }
                System.IO.File.WriteAllText(System.IO.Path.Combine(dump,entry.Id+".json"),System.Text.Json.JsonSerializer.Serialize(new{body=DumpMesh(a.BodyRenderer,restBody),original,frames=wingDumps}));
                continue;
            }
            for(int wframe=0;wframe<90;wframe++){
                wings.Flying=wframe>=25&&wframe<65;update.Invoke(wings,null);
                float left=0,right=0,front=float.NegativeInfinity,wingBack=float.PositiveInfinity,low=float.PositiveInfinity,top=float.NegativeInfinity;
                var dumpFrame=new List<object>();
                foreach(var m in meshes){m.BakeMesh(wingBake);var points=wingBake.vertices.Select(v=>a.transform.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray();
                    foreach(var point in points){
                        Check(float.IsFinite(point.x)&&float.IsFinite(point.y)&&float.IsFinite(point.z),"finite actual wing vertex");
                        left=Mathf.Min(left,point.x);right=Mathf.Max(right,point.x);front=Mathf.Max(front,point.z);wingBack=Mathf.Min(wingBack,point.z);low=Mathf.Min(low,point.y);top=Mathf.Max(top,point.y);
                    }
                    if(!string.IsNullOrEmpty(dump)&&(wframe==0||wframe==26||wframe==28||wframe==30||wframe==35||wframe==45||wframe==75||wframe==80||wframe==89))dumpFrame.Add(DumpMesh(m,points));
                }
                Check(right-left<6&&right>0&&left<0,"bounded bilateral articulated wing span");
                if(wframe<25||wframe==89){
                    groundSpan=Mathf.Max(groundSpan,right-left);
                    Check(right-left<1.15f&&front-wingBack<.85f&&low>.05f&&top<1.9f,"compact body-following folded wing envelope "+entry.Id+" "+(right-left)+"/"+(front-wingBack)+"/"+low+"/"+top);
                    Check(meshes.All(m=>m.GetBlendShapeWeight(0)>99.9f&&m.GetBlendShapeWeight(5)>99.9f),"landed feather wrap fully engaged");
                }
                if(wframe>=42&&wframe<65){flightSpan=Mathf.Max(flightSpan,right-left);Check(meshes.All(m=>Enumerable.Range(0,6).All(k=>m.GetBlendShapeWeight(k)<.1f)),"flight feathers fully released");}
                if(dumpFrame.Count>0)wingDumps.Add(new {frame=wframe,meshes=dumpFrame});
            }
            Check(flightSpan>groundSpan*3.1f,"full flight span retained "+entry.Id+" "+groundSpan+" "+flightSpan);
            Console.WriteLine("WING "+entry.Id+" folded="+groundSpan.ToString("F3")+"m, flying="+flightSpan.ToString("F3")+"m");
            if(!string.IsNullOrEmpty(dump))System.IO.File.WriteAllText(System.IO.Path.Combine(dump,entry.Id+".json"),System.Text.Json.JsonSerializer.Serialize(new{body=DumpMesh(a.BodyRenderer,restBody),frames=wingDumps}));
            var high=a.BodyRenderer;Check(high.sharedMesh.blendShapeCount==1&&a.PortraitBlinkIndex==0,"authored anatomical blink");
            for(int i=0;i<3;i++)Check(a.AuthoredRenderers[i].bones.Length==18,"18 shared motion nodes");
            a.PoseResident(0,87,0,0,RealmMotion.Activity.Idle,0,0,0,1f/30);a.UpdatePortrait(0,87);high.BakeMesh(baked);var before=baked.vertices;
            float peak=Enumerable.Range(1,479).Select(i=>i*.01f).First(t=>RealmMotion.Blink(t,87)>.999f);a.UpdatePortrait(peak,87);high.BakeMesh(baked);
            Check(before.Zip(baked.vertices,(x,y)=>Vector3.Distance(x,y)).Count(v=>v>.00001f)>200,"real eyelid surface");
            var state=new RealmAuthoredNpcMotion();state.Reset(Vector3.zero,Quaternion.identity);
            float phase=0,clock=RealmMotion.Offset(87)*2,blend=0;var mode=RealmMotion.Activity.Idle;var controller=Vector3.zero;float yaw=0;
            var frames=new List<object>();var motionDumps=new List<object>();
            for(int f=0;f<=150;f++){
                float t=f/30f,dt=1f/30;bool walking=(t>=.60f&&t<2.1f)||(t>=3.25f&&t<4.15f),talk=t>=2.1f&&t<3.25f;clock+=dt;
                if(walking){controller+=(t<2.1f?Vector3.forward:Vector3.right)*.85f*dt;yaw=t<2.1f?0:45;}
                var vis=state.Track(controller,Quaternion.Euler(0,yaw,0),dt);phase=a.AdvanceResidentLocomotion(phase,vis.Distance,state.VisualSpeed);
                RealmMotion.AdvanceResidentActivity(ref mode,ref blend,talk?RealmMotion.Activity.Talk:RealmMotion.Activity.Idle,dt);
                a.PoseResident(clock,87,phase,state.InputWeight,mode,blend,state.VisualSpeed,vis.LocalYaw,dt);
                update.Invoke(wings,null);
                high.BakeMesh(baked);
                foreach(var v in baked.vertices)Check(float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z),"finite exact render vertex");
                if(!string.IsNullOrEmpty(dump)&&Environment.GetEnvironmentVariable("SOD_WING_BODY_POSES")=="1"&&(f==0||f==15||f==45||f==75||f==105||f==145)){
                    var data=DumpMesh(high,baked.vertices.Select(v=>a.transform.InverseTransformPoint(high.transform.TransformPoint(v))).ToArray());
                    var parts=new List<object>();foreach(var m in meshes){m.BakeMesh(wingBake);parts.Add(DumpMesh(m,wingBake.vertices.Select(v=>a.transform.InverseTransformPoint(m.transform.TransformPoint(v))).ToArray()));}
                    motionDumps.Add(new {frame=f,body=data,meshes=parts});
                }
                frames.Add(new {t,bones=high.bones.Select(b=>{var p=a.transform.InverseTransformPoint(b.position);var q=b.localRotation.q;return new {p=new[]{p.x,p.y,p.z},rotation=new[]{q.X,q.Y,q.Z,q.W}};}).ToArray()});
            }
            captures.Add(new {variant=entry.Id,fps=30,frames});
            if(motionDumps.Count>0)System.IO.File.WriteAllText(System.IO.Path.Combine(dump,entry.Id+"-motion.json"),System.Text.Json.JsonSerializer.Serialize(motionDumps));
            Console.WriteLine("SKY NPC "+entry.Id+" "+string.Join("/",asset.Lods.Select(l=>l.Triangles))+" 151 poses verified (CPU double)");
        }
        var path=Environment.GetEnvironmentVariable("SOD_SKY_ROSTER_POSES");
        if(!string.IsNullOrEmpty(path))System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(captures));
        Console.WriteLine("SKY ROSTER "+selected.Length+" identity assets; "+checks+" checks; host simulation, NOT native Unity.");
    }
}
