using System;
using UnityEngine;
namespace SealUnity.Editor
{
    // Native editor regression: the real cast fills its entire 64-entry
    // buffer, while an actual opaque obstruction must still be considered.
    public static class RealmCameraCollisionSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Camera dense-cast smoke: "+message);}
        static BoxCollider Box(Transform root,string name,float z,float thickness)
        {
            var n=new GameObject(name);n.transform.SetParent(root,false);n.transform.localPosition=new Vector3(0,0,z);
            var col=n.AddComponent<BoxCollider>();col.size=new Vector3(.20f,.20f,thickness);return col;
        }
        public static void Verify()
        {
            var root=new GameObject("Isolated camera dense contacts");root.transform.position=new Vector3(17500,30,17500);
            var cutaway=new RealmTacticalOcclusion();
            try{
                var hero=new GameObject("Hero collider hierarchy");hero.transform.SetParent(root.transform,false);
                var wall=Box(root.transform,"Opaque camera obstacle",1.20f,.12f);
                wall.size=new Vector3(2f,2f,.12f);
                // Renderer separate from the collision node, like authored
                // scenery with no recognized cutaway association.
                var visible=GameObject.CreatePrimitive(PrimitiveType.Cube);visible.name="Opaque wall visual";
                visible.transform.SetParent(root.transform,false);visible.transform.localPosition=new Vector3(0,0,1.20f);
                visible.transform.localScale=new Vector3(2f,2f,.12f);
                visible.GetComponent<Collider>().enabled=false;
                for(int i=0;i<70;i++)Box(hero.transform,"Ignored hero child",2.0f+i*.095f,.04f);
                Physics.SyncTransforms();
                var focus=root.transform.position;const float distance=10;
                var buffer=new RaycastHit[RealmCameraCast.Capacity];
                int bounded=Physics.SphereCastNonAlloc(focus,.22f,Vector3.forward,buffer,distance,~0,QueryTriggerInteraction.Ignore);
                var all=Physics.SphereCastAll(focus,.22f,Vector3.forward,distance,~0,QueryTriggerInteraction.Ignore);
                Check(bounded==RealmCameraCast.Capacity&&all.Length>bounded,"physical cast really saturates");
                float expected=distance;bool sawWall=false;
                foreach(var hit in all)if(hit.collider==wall){sawWall=true;expected=Mathf.Min(expected,Mathf.Max(.30f,hit.distance-.12f));}
                Check(sawWall&&expected<2,"actual opaque wall is nearest relevant hit");
                cutaway.Begin();
                float resolved=new RealmCameraCast().Resolve(focus,Vector3.forward,distance,hero.transform,cutaway);
                cutaway.End(.016f);
                Check(Mathf.Abs(resolved-expected)<.001f&&wall.enabled&&visible.GetComponent<Renderer>().enabled,"full collision distance preserved, no geometry removed");
                wall.enabled=false;Physics.SyncTransforms();cutaway.Begin();
                resolved=new RealmCameraCast().Resolve(focus,Vector3.forward,distance,hero.transform,cutaway);cutaway.End(.016f);
                Check(Mathf.Abs(resolved-distance)<.001f,"over 64 ignored children alone do not shrink view");
            }finally{cutaway.Reset();UnityEngine.Object.DestroyImmediate(root);Physics.SyncTransforms();}
            Debug.Log("Native tactical camera smoke: saturated real sphere cast respects opaque wall; self hits and physical collision remain unchanged.");
        }
    }
}
