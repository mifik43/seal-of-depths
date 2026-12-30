using System;
using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmSightSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("LOS smoke: "+message);}
        static GameObject Group(Transform parent,string name)
        {
            var obj=new GameObject(name);obj.transform.SetParent(parent,false);return obj;
        }
        static BoxCollider Box(Transform parent,float z,bool trigger=false)
        {
            var obj=Group(parent,"Physical LOS probe");
            obj.transform.localPosition=new Vector3(0,0,z);
            var col=obj.AddComponent<BoxCollider>();col.size=new Vector3(.3f,.3f,.08f);col.isTrigger=trigger;
            return col;
        }
        static bool Legacy(Vector3 from,Vector3 to,Transform source,Transform target)
        {
            var diff=to-from;var hits=Physics.RaycastAll(from,diff.normalized,diff.magnitude,~0,QueryTriggerInteraction.Ignore);
            Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
            foreach(var h in hits){
                var t=h.collider.transform;
                if(t.IsChildOf(source))continue;
                return t.IsChildOf(target);
            }
            return true;
        }
        public static void Verify()
        {
            var root=new GameObject("Isolated physical LOS smoke");root.transform.position=new Vector3(17000,24,17000);
            var gameObject=new GameObject("Inactive LOS smoke bootstrap");gameObject.SetActive(false);
            var game=gameObject.AddComponent<DemoBootstrap>();
            try{
                var source=Group(root.transform,"Source parent");var target=Group(root.transform,"Target parent");
                var from=root.transform.position;var to=from+Vector3.forward*8;
                var crowded=new RealmSightQuery(2);
                void CheckBoth(bool expected,string message){
                    Physics.SyncTransforms();
                    Check(Legacy(from,to,source.transform,target.transform)==expected,message+" legacy");
                    Check(game.ClearSight(from,to,source.transform,target.transform)==expected,message+" actual gameplay entry point");
                    Check(crowded.Clear(from,to,source.transform,target.transform)==expected,message+" saturated fallback");
                }
                CheckBoth(true,"empty scene");
                Box(source.transform,.50f);Box(root.transform,1.0f,true);var goal=Box(target.transform,3.0f);
                CheckBoth(true,"source children and triggers ignored");
                var behind=Box(root.transform,4f);CheckBoth(true,"target before wall");
                var blocker=Box(root.transform,2f);CheckBoth(false,"wall before target");
                blocker.enabled=false;CheckBoth(true,"disabled wall");
                goal.enabled=false;CheckBoth(false,"far wall is first relevant collider");
                behind.enabled=false;CheckBoth(true,"only ignored source and trigger");
                goal.enabled=true;
                // Two exact-distance target children: no reliance on engine
                // tie order for the assertion, while exercising the fallback.
                Box(target.transform,3f);CheckBoth(true,"equal-distance target geometry");
                for(int i=0;i<38;i++)Box(source.transform,.62f+i*.055f);
                blocker.enabled=true;CheckBoth(false,"over 32 source hits plus actual blocker");
                blocker.enabled=false;CheckBoth(true,"over 32 source hits plus target");
            }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(gameObject);Physics.SyncTransforms();}
            Debug.Log("Native LOS smoke: real source/target children, trigger, opaque wall, disabled collider, ties and saturated full-query fallback.");
        }
    }
}
