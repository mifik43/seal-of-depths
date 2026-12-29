using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    /// The two actual gameplay attachment holders, not the inventory preview.
    /// Rebuild only when the held shape or its rig parent changes. Disabled old
    /// holders cannot render during Unity's deferred destruction frame.
    public sealed class RealmHeldWeapon
    {
        GameObject body,view;
        public GameObject BodyModel=>body;
        public GameObject ViewModel=>view;
        public Renderer[] ViewRenderers{get;private set;}=System.Array.Empty<Renderer>();
        public string Key{get;private set;}
        public int BuildSerial{get;private set;}

        static void Remove(GameObject obj){
            if(!obj)return;
            obj.SetActive(false);
            if(Application.isPlaying)UnityEngine.Object.Destroy(obj);
            else UnityEngine.Object.DestroyImmediate(obj);
        }

        public void Clear(){
            Remove(body);Remove(view);body=view=null;
            ViewRenderers=System.Array.Empty<Renderer>();Key=null;
        }

        public bool Sync(Transform hand,Transform viewRoot,DemoPalette palette,RealmClass cls,string equipped)
        {
            if(!hand||!viewRoot||!palette)return false;
            string wanted=RealmWeaponLook.Key(cls,equipped);
            if(body&&view&&Key==wanted&&body.transform.parent==hand&&view.transform.parent==viewRoot)return false;
            Clear();
            // The authored saber grip was the only one needing a quarter-turn;
            // other assets keep their native palm origin in the avatar hand.
            body=RealmForgeArt.Build(wanted,hand,new Vector3(0,0,.05f),palette,1,
                wanted=="saber"?Quaternion.Euler(90,0,0):Quaternion.identity);
            view=RealmForgeArt.Build(wanted,viewRoot,Vector3.zero,palette,.70f);
            RealmForgeArt.ViewGrip(view.transform,palette);
            foreach(var tr in view.GetComponentsInChildren<Transform>(true))tr.gameObject.layer=0;
            ViewRenderers=view.GetComponentsInChildren<Renderer>(true);
            foreach(var r in ViewRenderers){r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;}
            Key=wanted;BuildSerial++;return true;
        }
    }
}
