// Actual production loader, binding, 0.48 pose and LOD mesh deformation through
// numeric Unity API double. Resource bytes are the actual Android candidate.
using System;
using System.Linq;
using System.Collections.Generic;
using SealUnity;
using UnityEngine;
static class AuthoredHumanHostSmoke
{
    static int checks;
    static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException("Authored human host "+s);checks++;}
    static float Cycle(float p){var u=p/(2*Mathf.PI);return u-MathF.Floor(u);}
    public static void Verify(DemoPalette palette)
    {
        var root=new GameObject("Authored human host");var baked=new Mesh();int contacts=0,poses=0;
        foreach(var variant in new[]{RealmAuthoredHuman.Variant.Male,RealmAuthoredHuman.Variant.Female}){
            var a=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,variant);
            Check(a.UsesAuthoredHuman&&a.UsesNaturalMotion&&a.AuthoredRenderers.Length==3,"actual resource path");
            Check(RealmAuthoredHuman.TryGet(variant,palette,out var asset),"exact shared asset loaded");
            var high=a.BodyRenderer;Check(a.PortraitBlinkIndex==0&&high.sharedMesh.blendShapeCount==1,"near-only actual morph");
            a.PoseLocomotion(0,0,0,false,0,false,false,0);a.UpdatePortrait(0,87);high.BakeMesh(baked);var before=baked.vertices;
            float peak=Enumerable.Range(1,479).Select(i=>i*.01f).First(t=>RealmMotion.Blink(t,87)>.999f);a.UpdatePortrait(peak,87);high.BakeMesh(baked);var after=baked.vertices;
            int changed=before.Zip(after,(x,y)=>Vector3.Distance(x,y)).Count(v=>v>.00001f);Check(changed>200&&changed<1000&&high.GetBlendShapeWeight(0)>99,"actual lid/lash geometry localized");a.UpdatePortrait(0,87);Check(high.GetBlendShapeWeight(0)<.01f,"reopen eyelids");
            var bones=high.bones;var originalPosition=a.transform.position;
            var lods=a.gameObject.GetComponentsInChildren<LODGroup>().Single().GetLODs();Check(lods.Length==3,"one LOD group");
            for(int i=0;i<3;i++){
                var skin=a.AuthoredRenderers[i];var mesh=skin.sharedMesh;Check(lods[i].renderers.Length==1&&lods[i].renderers[0]==skin,"exclusive LOD selection");Check(skin.bones.SequenceEqual(bones)&&mesh.bindposes.Length==18,"identical joint array across LOD");
                Check(mesh.uv.Length==mesh.vertexCount&&mesh.normals.Length==mesh.vertexCount&&skin.sharedMaterials.Length==13,"actual UV & PBR material slots");
                int clips=skin.sharedMaterials.Count(m=>m.floats.TryGetValue("_AlphaClip",out var v)&&v>.5f);int blends=skin.sharedMaterials.Count(m=>m.floats.TryGetValue("_Surface",out var v)&&v>.5f);Check(clips==2&&blends==2,"actual eye/hair cutout and fine brow/lash opacity");
                Check(mesh.blendShapeCount==(i==0?1:0),"no far facial morph allocations");var vtx=mesh.vertices;var w=mesh.boneWeights;var soles=new List<int>[2]{new List<int>(),new List<int>()};
                for(int k=0;k<vtx.Length;k++)if(vtx[k].y<.065f&&w[k].weight0>.95f){if(w[k].boneIndex0==12)soles[0].Add(k);if(w[k].boneIndex0==15)soles[1].Add(k);}Check(soles[0].Count>=30&&soles[1].Count>=30,"actual per-LOD geometry supports");
                foreach(float speed in new[]{.85f,1.5f,3.3f})foreach(float direction in new[]{-1f,1f})foreach(float yaw in new[]{0f,35f}){
                    float walk=Mathf.Clamp01(speed/3.3f);var gait=new RealmMotion.Gait(speed,walk,false,true);
                    for(int f=0;f<=24;f++){
                        float phase=f*Mathf.PI/12;a.PoseLocomotion(f*.08f,phase,walk,false,0,false,false,speed,yaw,direction);skin.BakeMesh(baked);poses++;
                        for(int side=0;side<2;side++){
                            float low=soles[side].Min(k=>baked.vertices[k].y);Check(low>-.002f,"no actual boot tunnels");if(Cycle(phase+side*Mathf.PI)<gait.Stance){Check(low>=.001f&&low<=.012f,"real planted foot close to ground");contacts++;}
                            var target=RealmMotion.NaturalFoot(phase+side*Mathf.PI,gait,direction);var r=asset.RollPivots[side];var pivot=new Vector3(0,r.y,target.Pitch<0?r.x:r.z);var bk=bones[side==0?12:15];var actualPivot=a.transform.InverseTransformPoint(bk.TransformPoint(pivot));var ankle=a.transform.InverseTransformPoint(bk.position);var actual=ankle+(actualPivot-Quaternion.Euler(0,yaw,0)*pivot-ankle)*target.RollWeight;float lane=asset.Lane-.025f*target.RollWeight*gait.Weight;var expected=Quaternion.Euler(0,yaw,0)*new Vector3(side==0?-lane:lane,actual.y,.010f+target.Forward+(side==0?-.021f:.028f)*(1-gait.Weight));Check(Vector3.Distance(actual,expected)<.0015f,"actual rolling contact follows same authored motion");
                        }
                        Check(Vector3.Distance(a.transform.position,originalPosition)<.000001f,"visual never moves parent/controller");
                    }
                }
            }
        }
        Check(RealmAuthoredHuman.MarketPilot("earth_market")==RealmAuthoredHuman.Variant.Male&&RealmAuthoredHuman.MarketPilot("marfa")==RealmAuthoredHuman.Variant.Female&&RealmAuthoredHuman.MarketPilot("sky_market")==RealmAuthoredHuman.Variant.Legacy,"only 2 explicit existing actors");
        Console.WriteLine("Authored human host: "+checks+" checks, "+poses+" actual LOD poses, "+contacts+" planted supports, near eyelid target; native Unity not executed.");
    }
}
