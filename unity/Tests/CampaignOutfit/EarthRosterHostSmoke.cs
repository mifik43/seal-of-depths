using System;using System.Linq;using System.Collections.Generic;using SealUnity;using UnityEngine;
static class EarthRosterHostSmoke
{
    static int checks;
    static void Check(bool v,string message){if(!v)throw new Exception(message);checks++;}
    public static void Verify(DemoPalette palette,string ids)
    {
        var requested=ids.Split(',').Where(x=>x.Length>0).ToArray();
        var selected=RealmEarthNpcRoster.Entries.Where(e=>requested.Contains(e.Id)).ToArray();
        Check(selected.Length==requested.Length&&selected.Select(x=>x.Id).Distinct().Count()==selected.Length,"exact identity roster subset");
        var captures=new List<object>();var baked=new Mesh();
        foreach(var entry in selected){
            var root=new GameObject("NPC body "+entry.Id);
            var a=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,entry.Variant);
            Check(a.UsesAuthoredHuman&&a.UsesCapturedWalk&&a.AuthoredRenderers.Length==3,"loaded actual authored "+entry.Id);
            Check(RealmAuthoredHuman.TryGet(entry.Variant,palette,out var asset),"exact binary source "+entry.Id);
            Check(asset.Lods[0].Triangles>asset.Lods[1].Triangles&&asset.Lods[1].Triangles>asset.Lods[2].Triangles,"strict decreasing LOD budget");
            var high=a.BodyRenderer;Check(high.sharedMesh.blendShapeCount==1&&a.PortraitBlinkIndex==0,"authored anatomical blink");
            for(int i=0;i<3;i++)Check(a.AuthoredRenderers[i].bones.Length==18,"18 shared motion nodes");
            a.PoseResident(0,87,0,0,RealmMotion.Activity.Idle,0,0,0,1f/30);a.UpdatePortrait(0,87);high.BakeMesh(baked);var before=baked.vertices;
            float peak=Enumerable.Range(1,479).Select(i=>i*.01f).First(t=>RealmMotion.Blink(t,87)>.999f);a.UpdatePortrait(peak,87);high.BakeMesh(baked);
            Check(before.Zip(baked.vertices,(x,y)=>Vector3.Distance(x,y)).Count(v=>v>.00001f)>200,"real eyelid surface");
            var state=new RealmAuthoredNpcMotion();state.Reset(Vector3.zero,Quaternion.identity);
            float phase=0,clock=RealmMotion.Offset(87)*2,blend=0;var mode=RealmMotion.Activity.Idle;var controller=Vector3.zero;float yaw=0;
            var frames=new List<object>();
            for(int f=0;f<=150;f++){
                float t=f/30f,dt=1f/30;bool walking=(t>=.60f&&t<2.1f)||(t>=3.25f&&t<4.15f),talk=t>=2.1f&&t<3.25f;clock+=dt;
                if(walking){controller+=(t<2.1f?Vector3.forward:Vector3.right)*.85f*dt;yaw=t<2.1f?0:45;}
                var vis=state.Track(controller,Quaternion.Euler(0,yaw,0),dt);phase=a.AdvanceResidentLocomotion(phase,vis.Distance,state.VisualSpeed);
                RealmMotion.AdvanceResidentActivity(ref mode,ref blend,talk?RealmMotion.Activity.Talk:RealmMotion.Activity.Idle,dt);
                a.PoseResident(clock,87,phase,state.InputWeight,mode,blend,state.VisualSpeed,vis.LocalYaw,dt);
                high.BakeMesh(baked);
                foreach(var v in baked.vertices)Check(float.IsFinite(v.x)&&float.IsFinite(v.y)&&float.IsFinite(v.z),"finite exact render vertex");
                frames.Add(new {t,bones=high.bones.Select(b=>{var p=a.transform.InverseTransformPoint(b.position);var q=b.localRotation.q;return new {p=new[]{p.x,p.y,p.z},rotation=new[]{q.X,q.Y,q.Z,q.W}};}).ToArray()});
            }
            captures.Add(new {variant=entry.Id,fps=30,frames});
            Console.WriteLine("EARTH NPC "+entry.Id+" "+string.Join("/",asset.Lods.Select(l=>l.Triangles))+" 151 poses verified (CPU double)");
        }
        var path=Environment.GetEnvironmentVariable("SOD_EARTH_ROSTER_POSES");
        if(!string.IsNullOrEmpty(path))System.IO.File.WriteAllText(path,System.Text.Json.JsonSerializer.Serialize(captures));
        Console.WriteLine("EARTH ROSTER "+selected.Length+" identity assets; "+checks+" checks; host simulation, NOT native Unity.");
    }
}
