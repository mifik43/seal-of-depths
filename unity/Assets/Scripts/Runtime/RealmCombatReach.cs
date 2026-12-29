using System;
namespace SealUnity
{
    // Geometry independent of view camera, visual mesh and frame rate.
    public static class RealmCombatReach
    {
        public const float Melee=2.9f, Bow=10f, Magic=9f, Acquire=12f;
        public static float SurfaceDistance(float horizontal,float vertical,float radius,float height){
            if(float.IsNaN(horizontal)||float.IsNaN(vertical)||radius<=0||height<=0)return float.MaxValue;
            float line=Math.Max(0,height*.5f-radius);
            float dy=Math.Max(0,Math.Abs(vertical)-line);
            return Math.Max(0,(float)Math.Sqrt(horizontal*horizontal+dy*dy)-radius);
        }
        public static bool Facing(float dot,bool tactical,bool touch,bool deliberate){
            if(tactical||touch&&deliberate)return true;
            return dot>=(touch?.15f:.66f);
        }
        public static float AttackRange(RealmClass cls,bool magic)=>cls==RealmClass.Archer?Bow:magic?Magic:Melee;
        public static bool ApproachAllowed(bool mobile,bool safe,bool manual,bool vertical,bool visible,float distance,float reach)
            =>mobile&&!safe&&!manual&&!vertical&&visible&&distance>reach&&distance<=Acquire;
    }
}
