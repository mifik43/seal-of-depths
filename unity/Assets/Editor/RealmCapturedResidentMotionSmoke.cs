using System;using System.Linq;using System.Collections.Generic;using UnityEngine;
namespace SealUnity.Editor
{
    // Shared CPU/native checks execute the exact loader and public production
    // resident motion entry, not an independent hand-written animation.
    public static class RealmCapturedResidentMotionSmoke
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidOperationException("Captured resident smoke: "+what);}
        public static string Verify(DemoPalette palette)
        {
            var root=new GameObject("Captured resident motion test");var baked=new Mesh();int contacts=0,poses=0;
            try{
                foreach(var variant in new[]{RealmAuthoredHuman.Variant.Smith,RealmAuthoredHuman.Variant.Guard,RealmAuthoredHuman.Variant.Fisherwoman,RealmAuthoredHuman.Variant.Ivor,RealmAuthoredHuman.Variant.Yaromir,RealmAuthoredHuman.Variant.Ruta,RealmAuthoredHuman.Variant.Marta}){
                    bool fish=variant==RealmAuthoredHuman.Variant.Fisherwoman,ivor=variant==RealmAuthoredHuman.Variant.Ivor,yaromir=variant==RealmAuthoredHuman.Variant.Yaromir,ruta=variant==RealmAuthoredHuman.Variant.Ruta,marta=variant==RealmAuthoredHuman.Variant.Marta,smith=variant==RealmAuthoredHuman.Variant.Smith;bool female=RealmAuthoredHuman.FemaleVariant(variant);uint identity=87;var style=female?RealmVisualAvatar.Style.Veteran:RealmVisualAvatar.Style.Artisan;
                    var a=RealmVisualAvatar.Build(root.transform,palette,!fish&&!ivor&&!yaromir&&!ruta&&!marta,style,variant);Check(a.UsesAuthoredHuman&&a.UsesCapturedWalk&&a.AuthoredVariant==variant,"actual individually authored resident asset selection");Check(RealmAuthoredHuman.TryGet(variant,palette,out var asset),"exact new resources loaded");
                    int[] triangles=marta?new[]{33772,19074,10472}:ruta?new[]{33707,18983,10372}:yaromir?new[]{27189,15126,8197}:fish?new[]{31584,17626,9178}:ivor?new[]{29403,16205,8745}:female?new[]{32936,19518,11165}:new[]{33518,19624,11095};var bones=a.BodyRenderer.bones;var lods=a.gameObject.GetComponentsInChildren<LODGroup>().Single().GetLODs();Check(lods.Length==3,"one real three-tier LOD");
                    for(int l=0;l<3;l++){
                        var skin=a.AuthoredRenderers[l];var mesh=skin.sharedMesh;Check(asset.Lods[l].Triangles==triangles[l]&&mesh.bindposes.Length==18&&skin.bones.SequenceEqual(bones)&&lods[l].renderers.Length==1&&lods[l].renderers[0]==skin,"same rig and exclusive LOD mesh budget");Check(mesh.subMeshCount==(fish||ruta||marta?15:female?13:14)&&mesh.uv.Length==mesh.vertexCount&&mesh.normals.Length==mesh.vertexCount&&mesh.blendShapeCount==(l==0?1:0)+(smith?1:0),"materials, normals, UV and near-only morph");
                        var v=mesh.vertices;var w=mesh.boneWeights;var soles=new List<int>[] {new List<int>(),new List<int>()};for(int k=0;k<v.Length;k++){Check(Mathf.Abs(w[k].weight0+w[k].weight1+w[k].weight2+w[k].weight3-1)<.0001f,"valid skin weights");if(v[k].y<.065f&&w[k].weight0>.95f){if(w[k].boneIndex0==12)soles[0].Add(k);if(w[k].boneIndex0==15)soles[1].Add(k);}}
                        Check(soles[0].Count>=30&&soles[1].Count>=30,"native sole geometry");var priorSupport=new Vector3[2];var plantedPrior=new bool[2];
                        for(int f=0;f<=120;f++){
                            float u=f/60f,phase=u*Mathf.PI*2,t=u*RealmCapturedWalk.Stride(female)/.85f;
                            a.PoseResident(t,identity,phase,.18f,RealmMotion.Activity.Idle,0,.85f,0,1/60f);skin.BakeMesh(baked);poses++;
                            var points=baked.vertices;
                            for(int side=0;side<2;side++){
                                float q=(u+.5f*side)%1,low=soles[side].Min(k=>points[k].y);Check(low>=-.002f,"no real boot tunnels");bool planted=q<RealmCapturedWalk.Stance(female);if(planted){contacts++;Check(low<=.014f,"actual planted sole stays low");}
                                var target=RealmCapturedWalk.Foot(phase,female,side,1,out float lane);var rp=asset.RollPivots[side];var pivot=new Vector3(0,rp.y,target.Pitch<0?rp.x:rp.z);var bk=bones[side==0?12:15];var point=a.transform.InverseTransformPoint(bk.TransformPoint(pivot));var support=point-pivot+Vector3.forward*(u*RealmCapturedWalk.Stride(female));
                                if(planted&&plantedPrior[side]){var diff=support-priorSupport[side];diff.y=0;Check(diff.magnitude<.002f,"actual captured rolling pivot remains planted");}priorSupport[side]=support;plantedPrior[side]=planted;
                            }
                        }
                    }
                    float cycle=a.AdvanceResidentLocomotion(0,RealmCapturedWalk.Stride(female)*.25f,.85f);Check(Mathf.Abs(cycle-.5f*Mathf.PI)<.00001f,"public resident phase follows exact captured distance");
                    a.PoseLocomotion(0,0,0,false,0,false,false,0);a.UpdatePortrait(0,identity);a.BodyRenderer.BakeMesh(baked);var before=baked.vertices;float peak=-1;
                    for(int i=1;i<480;i++)if(RealmMotion.Blink(i*.01f,identity)>.999f){peak=i*.01f;break;}Check(peak>0,"reachable blinking");a.UpdatePortrait(peak,identity);a.BodyRenderer.BakeMesh(baked);var after=baked.vertices;int changed=before.Zip(after,(x,y)=>Vector3.Distance(x,y)).Count(v=>v>.00001f);Check(changed>200&&changed<1000&&a.BodyRenderer.GetBlendShapeWeight(0)>99,"actual localized eyelids and lashes");
                    if(ivor||yaromir||ruta||marta)Check(!a.EnableSmithHammerGrip()&&!a.HammerGripSocket,"wood specialist has no hammer grip or socket");
                    if(smith){
                        var socket=a.EnableSmithHammerGrip();Check(socket&&socket.parent==a.RightHand&&Vector3.Distance(socket.localPosition,RealmVisualAvatar.SmithGripCenter)<.00001f,"anatomical socket is in palm, not wrist");
                        foreach(var skin in a.AuthoredRenderers){
                            var mesh=skin.sharedMesh;int grip=mesh.GetBlendShapeIndex("HammerGrip");Check(grip>=0&&skin.GetBlendShapeWeight(grip)>99,"same real grip in each skinned LOD");
                            skin.SetBlendShapeWeight(grip,0);skin.BakeMesh(baked);var neutral=baked.vertices;skin.SetBlendShapeWeight(grip,100);skin.BakeMesh(baked);var clenched=baked.vertices;var bw=mesh.boneWeights;int moved=0;
                            for(int k=0;k<clenched.Length;k++)if(Vector3.Distance(neutral[k],clenched[k])>.00001f){var z=bw[k];float hand=(z.boneIndex0==9?z.weight0:0)+(z.boneIndex1==9?z.weight1:0)+(z.boneIndex2==9?z.weight2:0)+(z.boneIndex3==9?z.weight3:0);Check(hand>.44f,"only actual fingers move, no face or clothing");moved++;}Check(moved>300,"localized actual grasp geometry, all LODs");
                        }
                        foreach(var mode in new[]{RealmMotion.Activity.Idle,RealmMotion.Activity.Talk,RealmMotion.Activity.Forge})foreach(float speed in new[]{0f,.85f})foreach(float yaw in new[]{0f,35f}){
                            a.PoseResident(2,identity,1.3f,speed>0?.18f:0,mode,.75f,speed,yaw,1/30f);Check(Vector3.Distance(a.RightHand.InverseTransformPoint(socket.position),RealmVisualAvatar.SmithGripCenter)<.00001f,"grip follows animated wrist and turn, not world");
                            foreach(var skin in a.AuthoredRenderers){var mesh=skin.sharedMesh;Check(skin.GetBlendShapeWeight(mesh.GetBlendShapeIndex("HammerGrip"))>99,"grip persists through work, walk and LOD");skin.BakeMesh(baked);var pts=baked.vertices;var bw=mesh.boneWeights;int contactsNear=0;
                                for(int k=0;k<pts.Length;k++)if(bw[k].boneIndex0==9&&bw[k].weight0>.95f){var d=a.RightHand.InverseTransformPoint(skin.transform.TransformPoint(pts[k]))-RealmVisualAvatar.SmithGripCenter;float lengthAlong=d.x*RealmVisualAvatar.SmithGripAxis.x+d.y*RealmVisualAvatar.SmithGripAxis.y+d.z*RealmVisualAvatar.SmithGripAxis.z;if(Mathf.Abs(lengthAlong)>.049f)continue;float radius=(d-RealmVisualAvatar.SmithGripAxis*lengthAlong).magnitude;Check(radius>.015f,"real clenched surface never penetrates deep into shaft");if(radius<.024f)contactsNear++;}Check(contactsNear>8,"actual fingers remain close around grip in each pose");
                            }
                        }
                    }
                }
                foreach(var old in new[]{RealmAuthoredHuman.Variant.Male,RealmAuthoredHuman.Variant.Female}){var a=RealmVisualAvatar.Build(root.transform,palette,false,RealmVisualAvatar.Style.Artisan,old);Check(a.UsesAuthoredHuman&&!a.UsesCapturedWalk,"Savely and Marfa untouched");}
                var legacy=RealmVisualAvatar.Build(root.transform,palette,true,RealmVisualAvatar.Style.Veteran);Check(!legacy.UsesCapturedWalk&&!legacy.UsesAuthoredHuman&&legacy.BodyTriangleCount==4884,"unchanged legacy armored fallback");
                return poses+" actual captured LOD poses, "+contacts+" planted sole checks, selected actor mesh and blink regression";
            }finally{UnityEngine.Object.DestroyImmediate(baked);UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
