using System;
namespace UnityEngine
{
    // Deliberately narrow host doubles. Native physics is verified separately
    // by RealmSightSmoke; this measures the real managed selection algorithm.
    public struct Vector3
    {
        public float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
        public static Vector3 operator -(Vector3 a,Vector3 b)=>new Vector3(a.x-b.x,a.y-b.y,a.z-b.z);
        public float magnitude=>MathF.Sqrt(x*x+y*y+z*z);
        public Vector3 normalized=>magnitude<=.00001f?new Vector3():new Vector3(x/magnitude,y/magnitude,z/magnitude);
    }
    public sealed class Transform
    {
        public readonly Transform parent;
        public Transform(Transform parent=null){this.parent=parent;}
        public bool IsChildOf(Transform ancestor){for(var t=this;t!=null;t=t.parent)if(ReferenceEquals(t,ancestor))return true;return false;}
    }
    public sealed class Collider {public readonly Transform transform;public Collider(Transform t){transform=t;}}
    public struct RaycastHit {public Collider collider;public float distance;public RaycastHit(Collider c,float d){collider=c;distance=d;}}
    public enum QueryTriggerInteraction {UseGlobal,Ignore,Collide}
    public static class Physics
    {
        static RaycastHit[] scene=Array.Empty<RaycastHit>();
        public static int FullCalls,BufferedCalls;
        public static void Set(RaycastHit[] data){scene=data;FullCalls=BufferedCalls=0;}
        static void Check(Vector3 from,Vector3 direction,float distance,int mask,QueryTriggerInteraction query)
        {
            if(from.x!=1||from.y!=2||from.z!=3||direction.x!=0||direction.y!=0||direction.z!=1||
                distance!=10||mask!=~0||query!=QueryTriggerInteraction.Ignore)throw new Exception("Physics ray parameters changed");
        }
        public static RaycastHit[] RaycastAll(Vector3 from,Vector3 direction,float distance,int mask,QueryTriggerInteraction query)
        {
            Check(from,direction,distance,mask,query);FullCalls++;return (RaycastHit[])scene.Clone();
        }
        public static int RaycastNonAlloc(Vector3 from,Vector3 direction,RaycastHit[] buffer,float distance,int mask,QueryTriggerInteraction query)
        {
            Check(from,direction,distance,mask,query);BufferedCalls++;
            // Neither ordering nor the nearest subset is guaranteed. Reverse
            // and truncate deliberately to try to break the fallback logic.
            int n=Math.Min(buffer.Length,scene.Length);
            for(int i=0;i<n;i++)buffer[i]=scene[scene.Length-1-i];
            return n;
        }
    }
}
