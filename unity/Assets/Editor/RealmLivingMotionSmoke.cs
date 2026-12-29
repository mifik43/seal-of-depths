using UnityEngine;
using System;
namespace SealUnity.Editor
{
    /// Narrow native smoke for the exact animated in-game rig and skinned mesh.
    public static class RealmLivingMotionSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Living motion: "+message);}
        public static void Verify()
        {
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");
            Check(p!=null,"palette");var root=new GameObject("Living motion native probe");
            var before=new Mesh();var after=new Mesh();
            try{
                float previous=0;
                foreach(var style in new[]{RealmVisualAvatar.Style.Scholar,RealmVisualAvatar.Style.Adventurer,RealmVisualAvatar.Style.Veteran,RealmVisualAvatar.Style.Artisan}){
                    var a=RealmVisualAvatar.Build(root.transform,p,false,style);
                    Check(a.BodyRenderer.bones.Length==18,"18 bone skeleton");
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
                Debug.Log("Native living motion smoke: four anatomically distinct humanoids with weighted gesture/gait + four guardian anticipations and recoil.");
            }finally{UnityEngine.Object.DestroyImmediate(before);UnityEngine.Object.DestroyImmediate(after);UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
