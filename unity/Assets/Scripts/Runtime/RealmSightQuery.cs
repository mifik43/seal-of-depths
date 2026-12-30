using System;
using UnityEngine;

namespace SealUnity
{
    // One instance belongs to the scene bootstrap on Unity's main thread.
    // Typical visibility checks neither allocate a result array nor sort it.
    // Physics.RaycastNonAlloc returns unordered hits and may truncate a full
    // buffer; saturated or tied nearest hits must use the exact legacy query.
    public sealed class RealmSightQuery
    {
        public const int DefaultCapacity=32;
        readonly RaycastHit[] hits;
        static readonly Comparison<RaycastHit> Nearer=(a,b)=>a.distance.CompareTo(b.distance);
        public RealmSightQuery(int capacity=DefaultCapacity){hits=new RaycastHit[Math.Max(1,capacity)];}

        public bool Clear(Vector3 from,Vector3 to,Transform source,Transform target)
        {
            var diff=to-from;
            var direction=diff.normalized;float distance=diff.magnitude;
            int count=Physics.RaycastNonAlloc(from,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length)return Legacy(from,direction,distance,source,target);
            bool found=false,tie=false;
            float closest=0;Transform nearest=null;
            for(int i=0;i<count;i++){
                var hit=hits[i];var t=hit.collider.transform;
                if(t.IsChildOf(source))continue;
                int order=found?hit.distance.CompareTo(closest):-1;
                if(order<0){found=true;tie=false;closest=hit.distance;nearest=t;}
                else if(order==0)tie=true;
            }
            // Array.Sort's tie order is intentionally not replaced by a new
            // preference for a target or wall at exactly the same distance.
            if(tie)return Legacy(from,direction,distance,source,target);
            return !found||nearest.IsChildOf(target);
        }

        static bool Legacy(Vector3 from,Vector3 direction,float distance,Transform source,Transform target)
        {
            var all=Physics.RaycastAll(from,direction,distance,~0,QueryTriggerInteraction.Ignore);
            Array.Sort(all,Nearer);
            foreach(var h in all){
                var t=h.collider.transform;
                if(t.IsChildOf(source))continue;
                if(t.IsChildOf(target))return true;
                return false;
            }
            return true;
        }
    }
}
