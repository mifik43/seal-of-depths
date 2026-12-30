using UnityEngine;

namespace SealUnity
{
    // One instance per hero. A saturated NonAlloc sphere cast does not
    // guarantee the nearest hits: dropping an opaque wall can place the
    // camera behind it. Preserve the existing fast path and hit policy, but
    // obtain the complete hit list before processing a saturated query.
    public sealed class RealmCameraCast
    {
        public const int Capacity=64;
        readonly RaycastHit[] buffer=new RaycastHit[Capacity];

        public float Resolve(Vector3 focus,Vector3 direction,float distance,Transform hero,RealmTacticalOcclusion cutaway)
        {
            var hits=buffer;
            int count=Physics.SphereCastNonAlloc(focus,.22f,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
            if(count>=hits.Length){
                hits=Physics.SphereCastAll(focus,.22f,direction,distance,~0,QueryTriggerInteraction.Ignore);
                count=hits.Length;
            }
            // Same self/actor/cutaway classification and near-wall clearance
            // as FirstPersonHero's original tactical camera loop.
            for(int i=0;i<count;i++){
                var hit=hits[i];
                if(hit.collider.transform.IsChildOf(hero)||hit.collider.GetComponentInParent<DemoEnemy>()||hit.collider.GetComponentInParent<DemoInteractable>())continue;
                if(cutaway.Handle(hit.collider))continue;
                distance=Mathf.Min(distance,Mathf.Max(.30f,hit.distance-.12f));
            }
            return distance;
        }
    }
}
