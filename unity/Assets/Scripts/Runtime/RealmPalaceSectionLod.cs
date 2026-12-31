using UnityEngine;
namespace SealUnity
{
    public sealed class RealmPalaceSectionLod:MonoBehaviour
    {
        RealmRussianArchitecture.Building[] parts;
        readonly float[] distances=new float[RealmPalaceBudget.Sections];
        readonly int[] active={2,2,2,2,2,2},desired=new int[RealmPalaceBudget.Sections];
        float next;
        internal void Bind(RealmRussianArchitecture.Building[] source){
            parts=source;
            for(int i=0;i<parts.Length;i++)parts[i].Lod.ForceLOD(2);
        }
        void OnEnable(){next=0;}
        void LateUpdate(){
            if(parts==null||Time.unscaledTime<next)return;next=Time.unscaledTime+.15f;
            var camera=Camera.main;if(camera)RefreshForCamera(camera.transform.position);
        }
        public int TierAt(int section)=>active[section];
        public int ActiveTriangles=>RealmPalaceBudget.TriangleCount(active);
        public void RefreshForCamera(Vector3 eye){
            if(parts==null)return;
            for(int i=0;i<parts.Length;i++){
                var b=parts[i];var q=b.Root.transform.InverseTransformPoint(eye);var lo=b.LocalBounds.min;var hi=b.LocalBounds.max;
                float x=Mathf.Max(0,Mathf.Max(lo.x-q.x,q.x-hi.x)),y=Mathf.Max(0,Mathf.Max(lo.y-q.y,q.y-hi.y)),z=Mathf.Max(0,Mathf.Max(lo.z-q.z,q.z-hi.z));
                distances[i]=Mathf.Sqrt(x*x+y*y+z*z);
            }
            RealmPalaceBudget.Choose(distances,active,desired);
            // Release old near/middle tiers before promoting new ones so
            // no transient budget spike exists even during a camera jump.
            for(int pass=0;pass<2;pass++)for(int i=0;i<parts.Length;i++){
                if(active[i]==desired[i]||(pass==0?desired[i]<active[i]:desired[i]>active[i]))continue;
                parts[i].Lod.ForceLOD(desired[i]);active[i]=desired[i];
            }
        }
    }
}
