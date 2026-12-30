using UnityEngine;
using UnityEditor;
using System;
using System.Collections.Generic;
using System.Linq;

namespace SealUnity.Editor
{
    public static class RealmAuthoredHumanSmoke
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidOperationException("Authored human smoke: "+what);}
        static float Cycle(float phase){float u=phase/(2*Mathf.PI);return u-(float)Math.Floor(u);}
        static void VerifyFramePacing()
        {
            // Exactly the same continuous controller target sampled at three
            // uniform frame rates and a 16.7/50ms alternating schedule.
            // Only the visual trajectory may lag; common timestamps agree.
            var positions=new Vector3[11];var rotations=new Quaternion[11];
            foreach(int schedule in new[]{60,30,20,99}){
                var state=new RealmAuthoredNpcMotion();state.Reset(Vector3.zero,Quaternion.Euler(0,170,0));int tick=0,frame=0;
                while(tick<120){
                    int count=schedule==99?(frame++%2==0?1:3):60/schedule;tick+=count;float dt=count/60f,t=tick/60f;
                    Vector3 target=Vector3.forward*(.85f*Mathf.Min(t,1.6f));var orientation=Quaternion.Euler(0,170+60*t,0);var vis=state.Track(target,orientation,dt);
                    Check(Vector3.Distance(vis.Position,target)<.12f,"bounded real visual pose offset under uneven frame timing");
                    if(tick%12!=0)continue;int index=tick/12;
                    if(schedule==60){positions[index]=vis.Position;rotations[index]=vis.Rotation;}
                    else Check(Vector3.Distance(positions[index],vis.Position)<.00001f&&Quaternion.Angle(rotations[index],vis.Rotation)<.1f,"native continuous visual target is independent of frame duration");
                }
            }
        }
        public static void Verify()
        {
            VerifyFramePacing();
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(palette,"existing palette");
            // Every texture remains readable through native imported assets;
            // source maps are not silently replaced by the old generic cloth.
            foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/Resources/AuthoredHumans"})){
                string path=AssetDatabase.GUIDToAssetPath(guid);var imp=AssetImporter.GetAtPath(path)as TextureImporter;
                var tex=AssetDatabase.LoadAssetAtPath<Texture2D>(path);bool normal=path.EndsWith("_normal.png",StringComparison.Ordinal);
                Check(imp!=null&&tex!=null&&imp.sRGBTexture!=normal&&imp.mipmapEnabled&&imp.npotScale==TextureImporterNPOTScale.None&&imp.maxTextureSize==2048,"actual texture import "+path);
                Check(imp.textureType==(normal?TextureImporterType.NormalMap:TextureImporterType.Default),"normal vs color map "+path);
                var android=imp.GetPlatformTextureSettings("Android");Check(android.overridden&&android.format==TextureImporterFormat.ASTC_6x6&&android.maxTextureSize==2048,"actual Android texture setting "+path);
            }
            var root=new GameObject("Authored human native asset probe");var baked=new Mesh();int contacts=0,poses=0;
            try{
                int[][] triangles={new[]{29408,17473,9905},new[]{33682,19980,11349}};
                foreach(var variant in new[]{RealmAuthoredHuman.Variant.Male,RealmAuthoredHuman.Variant.Female}){
                    Check(RealmAuthoredHuman.TryGet(variant,palette,out var asset),"exact authored assets "+variant);
                    var a=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,variant);
                    Check(a.UsesAuthoredHuman&&a.UsesNaturalMotion&&a.AuthoredRenderers.Length==3,"new actual asset path");
                    var lodGroup=a.GetComponentInChildren<LODGroup>();var lods=lodGroup.GetLODs();Check(lods.Length==3&&lodGroup.fadeMode==LODFadeMode.None&&lodGroup.size>0,"one real stable LOD group");
                    var high=a.BodyRenderer;var bones=high.bones;var originalPosition=a.transform.position;
                    for(int i=0;i<3;i++){
                        var skin=a.AuthoredRenderers[i];var mesh=skin.sharedMesh;
                        Check(asset.Lods[i].Triangles==triangles[(int)variant-1][i]&&mesh.bindposes.Length==18&&mesh.boneWeights.Length==mesh.vertexCount,"actual triangle budget and skin rig");
                        Check(lods[i].renderers.Length==1&&lods[i].renderers[0]==skin,"exclusive LOD selection");
                        Check(skin.bones.SequenceEqual(bones)&&skin.quality==SkinQuality.Bone4&&skin.rootBone==a.transform,"shared exact eighteen bone rig");
                        Check(mesh.uv.Length==mesh.vertexCount&&mesh.normals.Length==mesh.vertexCount&&mesh.subMeshCount==skin.sharedMaterials.Length&&skin.sharedMaterials.All(m=>m&&m.shader.name.Contains("Universal Render Pipeline/Lit")),"UV, normal and native URP materials");
                        int aligned=0,allFaces=0;var windingVertices=mesh.vertices;var normal=mesh.normals;
                        for(int sub=0;sub<mesh.subMeshCount;sub++){
                            var row=mesh.GetTriangles(sub);for(int k=0;k<row.Length;k+=3){int x=row[k],y=row[k+1],z=row[k+2];var cross=Vector3.Cross(windingVertices[y]-windingVertices[x],windingVertices[z]-windingVertices[x]);if(Vector3.Dot(cross,normal[x]+normal[y]+normal[z])>0)aligned++;allFaces++;}
                        }
                        Check(aligned>allFaces*.94f,"actual Unity outward triangle orientation agrees with source normals");
                        foreach(var material in skin.sharedMaterials)if(material.GetFloat("_AlphaClip")<.5f&&material.GetFloat("_Surface")<.5f)Check(material.GetFloat("_Cull")==2,"opaque surfaces retain Back culling, never double-sided workaround");
                        int cut=0,blend=0;foreach(var m in skin.sharedMaterials){if(m.GetFloat("_AlphaClip")>.5f){cut++;Check(m.GetTexture("_BaseMap")&&m.IsKeywordEnabled("_ALPHATEST_ON"),"actual hair/eye cutout");}if(m.GetFloat("_Surface")>.5f){blend++;Check(m.GetTexture("_BaseMap")&&m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT"),"fine brow/lash opacity");}}Check(cut==2&&blend==2,"four exact authored alpha materials");
                        Check(mesh.blendShapeCount==(i==0?1:0),"face morph only on near model");
                        // A different LOD cannot change skeleton or controller.
                        lodGroup.ForceLOD(i);var v=mesh.vertices;var w=mesh.boneWeights;var soles=new List<int>[2]{new List<int>(),new List<int>()};
                        for(int k=0;k<v.Length;k++){var x=w[k];Check(Mathf.Abs(x.weight0+x.weight1+x.weight2+x.weight3-1)<.0001f,"real normalized weights");if(v[k].y<.065f&&x.weight0>.95f){if(x.boneIndex0==12)soles[0].Add(k);if(x.boneIndex0==15)soles[1].Add(k);}}
                        Check(soles[0].Count>=30&&soles[1].Count>=30,"actual per-LOD boot support");
                        foreach(float speed in new[]{.85f,1.5f,3.3f})foreach(float direction in new[]{-1f,1f})foreach(float yaw in new[]{0f,35f}){
                            float walk=Mathf.Clamp01(speed/3.3f);var gait=new RealmMotion.Gait(speed,walk,false,true);
                            for(int frame=0;frame<=24;frame++){
                                float phase=frame*Mathf.PI/12; a.PoseLocomotion(frame*.08f,phase,walk,false,0,false,false,speed,yaw,direction);skin.BakeMesh(baked);var points=baked.vertices;poses++;
                                for(int side=0;side<2;side++){
                                    float low=soles[side].Min(k=>points[k].y);Check(low>-.002f,"no real boot tunnels "+variant+" LOD"+i);
                                    if(Cycle(phase+side*Mathf.PI)<gait.Stance){Check(low>=.001f&&low<=.012f,"real planted foot close to ground "+variant+" LOD"+i);contacts++;}
                                }
                                Check(Vector3.Distance(a.transform.position,originalPosition)<.000001f,"visual never moves controller");
                            }
                        }
                    }
                    lodGroup.ForceLOD(0);a.PoseLocomotion(0,0,0,false,0,false,false,0);Check(a.PortraitBlinkIndex==0&&high.sharedMesh.GetBlendShapeName(0)=="Blink","actual anatomical eyelid morph linked");
                    a.UpdatePortrait(0,87);high.BakeMesh(baked);var before=baked.vertices;float peak=-1;
                    for(int i=1;i<480;i++)if(RealmMotion.Blink(i*.01f,87)>.999f){peak=i*.01f;break;}
                    Check(peak>0,"reachable deterministic blink");a.UpdatePortrait(peak,87);Check(high.GetBlendShapeWeight(0)>99,"real face renderer receives blink");high.BakeMesh(baked);var after=baked.vertices;int changed=0;
                    for(int i=0;i<before.Length;i++)if(Vector3.Distance(before[i],after[i])>.00001f)changed++;Check(changed>200&&changed<1000,"actual localized eyelids/lashes moved, not whole head");a.UpdatePortrait(0,87);Check(high.GetBlendShapeWeight(0)<.01f,"reopen eyelids");
                    // Reproduce actual town walking input on starting and
                    // stopping around a talk interaction. The old 0.50
                    // instantaneous speed jump moved a boot ~23cm/frame.
                    var motion=new RealmAuthoredNpcMotion();float phaseClock=0,activityBlend=0,transitionYaw=0;var mode=RealmMotion.Activity.Idle;Vector3 controller=Vector3.zero;motion.Reset(controller,Quaternion.identity);
                    var prior=new Vector3[2];var priorRot=new Quaternion[18];float worstStep=0,worstTurn=0,maxLag=0,maxRootAccel=0;Vector3 previousRoot=Vector3.zero,previousSpeed=Vector3.zero;
                    for(int f=0;f<=150;f++){
                        const float dt=1/30f;float time=f*dt;bool walking=(time>=.60f&&time<2.10f)||(time>=3.25f&&time<4.15f),talking=time>=2.10f&&time<3.25f;
                        float distance=walking?.85f*dt:0;if(walking){controller+=(time<2.10f?Vector3.forward:Vector3.right)*distance;transitionYaw=Mathf.MoveTowardsAngle(transitionYaw,time<2.10f?0:90,240*dt);}else transitionYaw=Mathf.MoveTowardsAngle(transitionYaw,talking?90:0,(talking?180:100)*dt);
                        var visual=motion.Track(controller,Quaternion.Euler(0,transitionYaw,0),dt);float next=a.AdvanceLocomotion(phaseClock,visual.Distance,RealmAuthoredNpcMotion.MeasuredGait(visual.Speed));Check(visual.Distance>.000001f||Mathf.Abs(next-phaseClock)<.001f,"zero displayed travel keeps phase");phaseClock=next;
                        RealmMotion.AdvanceResidentActivity(ref mode,ref activityBlend,talking?RealmMotion.Activity.Talk:RealmMotion.Activity.Idle,dt);a.PoseResident(time,87,phaseClock,motion.InputWeight,mode,activityBlend,motion.VisualSpeed,visual.LocalYaw,dt);
                        bool transition=new[]{.60f,2.10f,3.25f,4.15f}.Any(t=>time>=t&&time<t+.32f);
                        for(int side=0;side<2;side++){var pos=a.transform.InverseTransformPoint(bones[side==0?12:15].position);if(f>0&&transition)worstStep=Mathf.Max(worstStep,Vector3.Distance(pos,prior[side]));prior[side]=pos;}
                        for(int j=0;j<18;j++){var rot=bones[j].localRotation;if(f>0&&transition)worstTurn=Mathf.Max(worstTurn,Quaternion.Angle(rot,priorRot[j]));priorRot[j]=rot;}
                        maxLag=Mathf.Max(maxLag,Vector3.Distance(visual.Position,controller));if(f>0){var v=(visual.Position-previousRoot)/dt;if(f>1)maxRootAccel=Mathf.Max(maxRootAccel,(v-previousSpeed).magnitude/dt);previousSpeed=v;}previousRoot=visual.Position;
                        Check(Vector3.Distance(a.transform.position,originalPosition)<.000001f,"transition visual root unchanged");
                    }
                    Check(worstStep<.085f&&worstTurn<12&&maxLag<.12f&&maxRootAccel<8,"real native skeletal start/stop/turn transition bounded");
                    lodGroup.ForceLOD(-1);
                }
                var legacy=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Adventurer);
                Check(!legacy.UsesAuthoredHuman&&legacy.BodyTriangleCount==4394,"player and old residents stay exact");
                Check(RealmAuthoredHuman.MarketPilot("earth_market")==RealmAuthoredHuman.Variant.Male&&RealmAuthoredHuman.MarketPilot("marfa")==RealmAuthoredHuman.Variant.Female&&RealmAuthoredHuman.MarketPilot("sky_market")==RealmAuthoredHuman.Variant.Legacy,"only two named exemplars");
            }finally{UnityEngine.Object.DestroyImmediate(baked);UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native authored human smoke: "+poses+" actual LOD poses, "+contacts+" planted feet, real localized eyelid closure; two pilot NPCs.");
        }
    }
}
