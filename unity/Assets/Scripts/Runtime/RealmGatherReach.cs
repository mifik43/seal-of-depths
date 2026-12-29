using UnityEngine;
namespace SealUnity
{
    // One reach policy for the painted choices and the actual gather click.
    // The trigger is the authored resource volume; opaque colliders block
    // the ray even when the tactical camera is cutting them away visually.
    public static class RealmGatherReach
    {
        public const float Reach=3.1f;
        public const float RootReach=4.4f;
        public static bool TryDistance(DemoBootstrap game,Transform source,Vector3 aim,DemoInteractable item,out float distance)
        {
            distance=float.MaxValue;
            if(!game||!source||!item||!item.gameObject.activeInHierarchy||item.action!=DemoInteraction.Resource||
                string.IsNullOrEmpty(item.resourceId)||string.IsNullOrEmpty(item.materialId)||Vector3.Distance(aim,item.transform.position)>RootReach)return false;
            var trigger=item.GetComponent<BoxCollider>();
            if(!trigger||!trigger.enabled||!trigger.isTrigger)return false;
            distance=Vector3.Distance(aim,trigger.ClosestPoint(aim));
            return distance<=Reach&&game.ClearSight(aim,trigger.bounds.center,source,item.transform);
        }
    }
}
