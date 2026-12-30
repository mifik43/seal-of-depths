using System;
namespace UnityEngine
{
    // Deliberately adversarial legal order/truncation for the real production
    // camera solver. Native CI separately exercises real physical colliders.
    public class Object{public static implicit operator bool(Object obj)=>obj!=null;}
    public sealed class Transform:Object
    {
        readonly Transform parent;
        public Transform(Transform parent=null){this.parent=parent;}
        public bool IsChildOf(Transform ancestor){for(var t=this;t!=null;t=t.parent)if(ReferenceEquals(t,ancestor))return true;return false;}
    }
    public struct Vector3
    {
        public readonly float x,y,z;
        public Vector3(float x,float y,float z){this.x=x;this.y=y;this.z=z;}
    }
    public sealed class Collider:Object
    {
        public readonly Transform transform;public bool Actor,Interaction,Cutaway;
        readonly SealUnity.DemoEnemy enemy=new SealUnity.DemoEnemy();readonly SealUnity.DemoInteractable item=new SealUnity.DemoInteractable();
        public Collider(Transform t){transform=t;}
        public T GetComponentInParent<T>() where T:class=>Actor?enemy as T:Interaction?item as T:null;
    }
    public struct RaycastHit
    {
        public readonly Collider collider;public readonly float distance;
        public RaycastHit(Collider collider,float distance){this.collider=collider;this.distance=distance;}
    }
    public enum QueryTriggerInteraction{UseGlobal,Ignore,Collide}
    public static class Mathf{public static float Min(float a,float b)=>Math.Min(a,b);public static float Max(float a,float b)=>Math.Max(a,b);}
    public static class Physics
    {
        static RaycastHit[] scene=Array.Empty<RaycastHit>();public static int NonAllocCalls,FullCalls;
        public static void Set(RaycastHit[] data){scene=data;NonAllocCalls=FullCalls=0;}
        static void Parameters(Vector3 focus,float radius,Vector3 direction,float distance,int mask,QueryTriggerInteraction query)
        {
            if(focus.x!=1||focus.y!=2||focus.z!=3||radius!=.22f||direction.x!=0||direction.y!=0||direction.z!=1||
                distance!=10||mask!=~0||query!=QueryTriggerInteraction.Ignore)throw new Exception("Camera cast parameters changed");
        }
        public static int SphereCastNonAlloc(Vector3 focus,float radius,Vector3 direction,RaycastHit[] results,float distance,int mask,QueryTriggerInteraction query)
        {
            Parameters(focus,radius,direction,distance,mask,query);NonAllocCalls++;
            // NonAlloc is not sorted and may return any subset when full.
            // Keep the last hits, deliberately omitting early opaque walls.
            int n=Math.Min(results.Length,scene.Length);
            for(int i=0;i<n;i++)results[i]=scene[scene.Length-1-i];
            return n;
        }
        public static RaycastHit[] SphereCastAll(Vector3 focus,float radius,Vector3 direction,float distance,int mask,QueryTriggerInteraction query)
        {Parameters(focus,radius,direction,distance,mask,query);FullCalls++;return (RaycastHit[])scene.Clone();}
    }
}
namespace SealUnity
{
    public sealed class DemoEnemy:UnityEngine.Object{}
    public sealed class DemoInteractable:UnityEngine.Object{}
    public sealed class RealmTacticalOcclusion
    {
        public int Calls;
        public bool Handle(UnityEngine.Collider col){Calls++;return col.Cutaway;}
    }
}
