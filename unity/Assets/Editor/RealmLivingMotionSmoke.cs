using UnityEngine;
using System;
namespace SealUnity.Editor
{
    /// Narrow native smoke for the exact animated in-game rig and skinned mesh.
    public static class RealmLivingMotionSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Living motion: "+message);}
        static bool BoundTo(BoneWeight w,int bone)=>(w.boneIndex0==bone&&w.weight0>.001f)||(w.boneIndex1==bone&&w.weight1>.001f)||(w.boneIndex2==bone&&w.weight2>.001f)||(w.boneIndex3==bone&&w.weight3>.001f);
        static void VerifyAnatomy(RealmVisualAvatar a)
        {
            var mesh=a.BodyRenderer.sharedMesh;var vertices=mesh.vertices;var weights=mesh.boneWeights;
            Check(a.BodyTriangleCount<4900,"mobile avatar anatomy budget");
            Check(vertices.Length==weights.Length&&mesh.bindposes.Length==18,"rig and weight count unchanged");
            int rightHandFaces=0;
            foreach(var w in weights){
                Check(w.boneIndex0>=0&&w.boneIndex0<18&&w.boneIndex1>=0&&w.boneIndex1<18,"valid weighted bones");
                Check(Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)<.0001f,"normalized skin weights");
            }
            for(int sub=0;sub<mesh.subMeshCount;sub++){
                var triangles=mesh.GetTriangles(sub);
                for(int n=0;n<triangles.Length;n+=3){int i=triangles[n],j=triangles[n+1],k=triangles[n+2];
                    float area=Vector3.Cross(vertices[j]-vertices[i],vertices[k]-vertices[i]).sqrMagnitude;
                    Check(!float.IsNaN(area)&&!float.IsInfinity(area)&&area>1e-14f,"finite nondegenerate anatomy surface");
                    if((sub==2||sub==6)&&BoundTo(weights[i],9)&&BoundTo(weights[j],9)&&BoundTo(weights[k],9))rightHandFaces++;
                }
            }
            Check(rightHandFaces>=500,"sculpted palm/digits are present on existing wrist bone");
        }
        static void VerifyQuadruped(Transform root,DemoPalette palette,bool ram,Mesh before,Mesh after)
        {
            string species=ram?"ram":"wolf";var rig=RealmFaunaArt.Build(root,species,ram?palette.ramPrefab:palette.wolfPrefab,ram?palette.ramSkin:palette.wolfSkin);
            Check(rig!=null&&rig.Valid&&rig.Skin.bones.Length==17,"real "+species+" rig and existing skeleton");
            var mesh=rig.Skin.sharedMesh;uint indices=0;for(int sub=0;sub<mesh.subMeshCount;sub++)indices+=mesh.GetIndexCount(sub);
            Check(indices/3==(ram?19936:19462),"original "+species+" mobile triangle count");
            string[] names={"front_left_foot","front_right_foot","rear_left_foot","rear_right_foot"};var feet=new Transform[4];
            for(int i=0;i<4;i++){feet[i]=Array.Find(rig.Skin.bones,b=>b.name==names[i]);Check(feet[i]!=null,"native foot bone "+names[i]);}
            var at=rig.Root.position;rig.Skin.BakeMesh(before);
            foreach(float speed in new[]{.7f,2.5f}){
                var gait=new RealmQuadrupedMotion.Stride(ram,speed,1,1);float phase=.25f;var c=new RealmMotion.Combat(0,0,0,0);
                Check(rig.AdvanceStride(phase,0,speed,1)==phase,"blocked "+species+" stride frozen");
                float next=rig.AdvanceStride(phase,.015f,speed,1);
                rig.PoseLiving(1,1,phase,c,speed);var old=new Vector3[4];
                for(int i=0;i<4;i++)old[i]=rig.Root.InverseTransformPoint(feet[i].position);
                rig.PoseLiving(1+.015f/speed,1,next,c,speed);int planted=0;
                for(int i=0;i<4;i++)if(RealmQuadrupedMotion.Sample(phase,i,gait).Planted&&RealmQuadrupedMotion.Sample(next,i,gait).Planted){
                    var now=rig.Root.InverseTransformPoint(feet[i].position);
                    Check(Mathf.Abs(old[i].z-now.z-.015f)<.025f&&Mathf.Abs(now.y-old[i].y)<.025f,"native planted foot cancels measured travel: "+species);planted++;
                }
                Check(planted>0,"native stance contacts "+species);
            }
            rig.PoseLiving(0,0,0,new RealmMotion.Combat(1,0,0,1),0);rig.Skin.BakeMesh(after);
            var verts=after.vertices;var previous=before.vertices;Check(verts.Length==previous.Length,"native skin topology unchanged");
            var minY=float.PositiveInfinity;int changed=0;for(int n=0;n<verts.Length;n++){var v=rig.Root.InverseTransformPoint(rig.Skin.transform.TransformPoint(verts[n]));minY=Mathf.Min(minY,v.y);if((verts[n]-previous[n]).sqrMagnitude>.000025f)changed++;}
            Check(changed>100,"native skin really deforms during crouch "+species);
            Check(minY>-.025f,"corrected sole skin stays above floor during crouch "+species+" (min "+minY+")");
            Check(Vector3.Distance(at,rig.Root.position)<.00001f,"visual gait leaves controller root unchanged");
        }
        public static void Verify()
        {
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");
            Check(p!=null,"palette");var root=new GameObject("Living motion native probe");
            var before=new Mesh();var after=new Mesh();
            try{
                // Distance/stance contract: linear contact cancels travel in
                // the visual sagittal plane, independent of frame duration.
                foreach(float speed in new[]{.7f,1.5f,3.3f,6f}){
                    var gait=new RealmMotion.Gait(speed,1,speed>4);float phase=.4f;
                    Check(RealmMotion.Advance(phase,0,gait)==phase,"blocked actor cannot advance stride phase");
                    float next=RealmMotion.Advance(phase,.03f,gait);
                    var a=RealmMotion.GroundFoot(phase,gait,RealmMotion.GroundBob(phase,gait,0));
                    var b=RealmMotion.GroundFoot(next,gait,RealmMotion.GroundBob(next,gait,0));
                    Check(Mathf.Abs((a.Forward-b.Forward)-.03f)<.0002f,"planted foot cancels measured travel");
                    Check(a.Lift==0&&b.Lift==0,"stance foot is not airborne");
                }
                foreach(RealmClass cls in Enum.GetValues(typeof(RealmClass))){
                    var hero=RealmVisualAvatar.Build(root.transform,p,true);
                    hero.PoseLocomotion(1,0,0,false,0,false,false);var resting=hero.RightHand.position;
                    hero.PoseClassAttack(cls,.24f,false,false);var draw=hero.RightHand.position;
                    hero.PoseLocomotion(1,0,0,false,0,false,false);hero.PoseClassAttack(cls,.48f,false,false);
                    Check(Vector3.Distance(draw,hero.RightHand.position)>.025f,"draw and release differ: "+cls);
                    hero.PoseLocomotion(1,0,0,false,0,false,false);hero.PoseClassAttack(cls,1,false,false);
                    Check(Vector3.Distance(resting,hero.RightHand.position)<.001f,"class restores ordinary stance: "+cls);
                }
                float previous=0;
                foreach(var style in new[]{RealmVisualAvatar.Style.Scholar,RealmVisualAvatar.Style.Adventurer,RealmVisualAvatar.Style.Veteran,RealmVisualAvatar.Style.Artisan}){
                    var a=RealmVisualAvatar.Build(root.transform,p,false,style);
                    Check(a.BodyRenderer.bones.Length==18,"18 bone skeleton");VerifyAnatomy(a);
                    var armored=RealmVisualAvatar.Build(root.transform,p,true,style);VerifyAnatomy(armored);
                    float width=Vector3.Distance(a.LeftArm.position,a.RightArm.position);Check(width>previous,"style-specific shoulder width");previous=width;
                    a.PoseResident(0,123,0,0,RealmMotion.Activity.Idle,0);a.BodyRenderer.BakeMesh(before);var wrist=a.RightHand.position;
                    a.PoseResident(1.37f,123,0,0,RealmMotion.Activity.Forge,1);a.BodyRenderer.BakeMesh(after);
                    Check(Vector3.Distance(wrist,a.RightHand.position)>.025f,"working hand bends");
                    var av=before.vertices;var bv=after.vertices;Check(av.Length==bv.Length,"mesh topology preserved");int changed=0;
                    for(int i=0;i<av.Length;i++)if((av[i]-bv[i]).sqrMagnitude>.000025f)changed++;
                    Check(changed>80,"native weighted vertices move");
                    a.PoseLocomotion(1,.4f,.82f,true,0,false,false);var old=a.LeftLeg.localRotation;
                    a.PoseLocomotion(1,2.4f,.82f,true,0,false,false);Check(Quaternion.Angle(old,a.LeftLeg.localRotation)>2,"gait changes hip");
                }
                foreach(var kind in new[]{"sentinel","moon","ember","tide"}){
                    var rig=RealmMonsterArt.Build(root.transform,p,kind);Check(rig!=null,"guardian rig "+kind);
                    rig.PoseLiving(2,1.3f,.6f,-95,RealmMotion.Enemy(.05f,.80f,0,0,0,true));
                    rig.PoseLiving(3,1.3f,0,60,RealmMotion.Enemy(0,.80f,1.14f,1.15f,.12f,true));
                }
                VerifyQuadruped(root.transform,p,false,before,after);VerifyQuadruped(root.transform,p,true,before,after);
                Debug.Log("Native living motion smoke: four anatomically distinct humanoids with weighted gesture/gait + four guardian anticipations and recoil.");
            }finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
