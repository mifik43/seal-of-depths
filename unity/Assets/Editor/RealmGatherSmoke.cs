using System;
using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmGatherSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Gather smoke: "+message);}
        public static void Verify()
        {
            RealmSightSmoke.Verify();
            var a=new object();var b=new object();var map=new RealmGatherTapMap<object>();
            var portrait=new Rect(0,0,320,568);var landscape=new Rect(0,0,568,320);
            map.Begin(portrait);Check(map.Add(a,"first")&&map.Add(b,"second")&&!map.Add(new object(),"third"),"at most two painted resources");map.Finish();
            Check(!map.TryTake(0,landscape,out _,out _),"rotation rejects captured buttons");
            Check(map.TryTake(1,portrait,out var item,out var id)&&ReferenceEquals(item,b)&&id=="second","exact second painted identity consumed");
            Check(!map.TryTake(0,portrait,out _,out _)&&!map.Ready&&map.Count==2,"no replay, old rows remain blocked");
            map.Begin(landscape);Check(map.Add(b,"second")&&!map.Add(a,"second"),"repeated resource id rejected");map.Finish();map.Invalidate();
            Check(!map.TryTake(0,landscape,out _,out _),"closing overlay invalidates painted buttons");
            var inactiveGame=new GameObject("Inactive gather smoke game");inactiveGame.SetActive(false);
            var game=inactiveGame.AddComponent<DemoBootstrap>();
            var root=new GameObject("Physical gather reach smoke");root.transform.position=new Vector3(15000,20,15000);
            try{
                var hero=new GameObject("Reach source");hero.transform.SetParent(root.transform,false);
                var plant=new GameObject("Herb");plant.transform.SetParent(root.transform,false);plant.transform.localPosition=new Vector3(0,0,2);
                var node=DemoInteractable.Bind(plant,DemoInteraction.Resource,"Herb",new Vector3(0,.55f,0),new Vector3(1.05f,1.10f,1.05f));
                node.resourceId="smoke-herb";node.materialId="herbs";
                var aim=hero.transform.position+Vector3.up*1.50f;Physics.SyncTransforms();
                Check(RealmGatherReach.TryDistance(game,hero.transform,aim,node,out var distance)&&distance<=RealmGatherReach.Reach,"real trigger closest point reachable");
                var wall=GameObject.CreatePrimitive(PrimitiveType.Cube);wall.transform.SetParent(root.transform,false);wall.transform.localPosition=new Vector3(0,1.2f,1);wall.transform.localScale=new Vector3(2,2,.3f);Physics.SyncTransforms();
                Check(!RealmGatherReach.TryDistance(game,hero.transform,aim,node,out _),"opaque physical wall blocks gathering");
                wall.GetComponent<Collider>().enabled=false;Physics.SyncTransforms();
                Check(RealmGatherReach.TryDistance(game,hero.transform,aim,node,out _),"removing wall restores reach");
                plant.transform.localPosition=new Vector3(0,0,5);Physics.SyncTransforms();
                Check(!RealmGatherReach.TryDistance(game,hero.transform,aim,node,out _),"out-of-range resource denied");
                plant.transform.localPosition=new Vector3(0,0,2);node.action=DemoInteraction.Chest;Physics.SyncTransforms();
                Check(!RealmGatherReach.TryDistance(game,hero.transform,aim,node,out _),"non-resource denied");
                node.action=DemoInteraction.Resource;plant.SetActive(false);Physics.SyncTransforms();
                Check(!RealmGatherReach.TryDistance(game,hero.transform,aim,node,out _),"expired inactive node denied");
            }finally{UnityEngine.Object.DestroyImmediate(root);UnityEngine.Object.DestroyImmediate(inactiveGame);}
            Debug.Log("Native gather smoke: exact painted identity, rotation/close/single-use, real resource volume, wall occlusion and distance.");
        }
    }
}
