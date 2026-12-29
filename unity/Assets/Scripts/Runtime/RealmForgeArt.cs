using UnityEngine;
using UnityEngine.Rendering;
using System.Collections.Generic;

namespace SealUnity
{
    /// Original authored equipment, rig attachment only. No physics, input,
    /// damage, inventory, save or economy state. One mesh for each tool.
    public static class RealmForgeArt
    {
        static readonly Dictionary<int,Material> edge=new Dictionary<int,Material>();
        static Material Edged(DemoPalette p)
        {
            int k=p.GetInstanceID();if(edge.TryGetValue(k,out var m)&&m)return m;
            m=new Material(p.steel){name="Polished bright steel bevel",enableInstancing=true};
            m.SetColor("_BaseColor",new Color(.72f,.77f,.79f));m.SetFloat("_Smoothness",.87f);edge[k]=m;return m;
        }
        static Material MaterialOf(string slot,DemoPalette p)
        {
            if(slot.Contains("Forge_Edge"))return Edged(p);
            if(slot.Contains("Forge_Bronze"))return p.brass;
            if(slot.Contains("Forge_Leather"))return p.leather;
            if(slot.Contains("Forge_Wood"))return p.oak;
            if(slot.Contains("Forge_Ivory"))return p.ivory;
            if(slot.Contains("Forge_Red"))return p.imperialRed;
            if(slot.Contains("Forge_Dark"))return p.dark;
            if(slot.Contains("Forge_Crystal"))return p.glow;
            if(slot.Contains("Forge_Cloth"))return p.uniformBlue;
            return p.steel;
        }
        public static GameObject Build(string key,Transform parent,Vector3 position,DemoPalette palette,float scale=1,Quaternion? rotation=null)
        {
            var prefab=Resources.Load<GameObject>("Models/forge_"+key);
            // Assets are generated before every build and validated by CI;
            // explicit error avoids a scene containing silently absent gear.
            if(!prefab)throw new System.InvalidOperationException("Missing generated forge asset: "+key);
            var holder=Geometry.Group("Imperial equipment · "+key,parent,position);
            holder.transform.localScale=Vector3.one*scale;
            holder.transform.localRotation=rotation??Quaternion.identity;
            var model=UnityEngine.Object.Instantiate(prefab,holder.transform,false);
            var renderers=model.GetComponentsInChildren<Renderer>(true);
            if(renderers.Length==0)throw new System.InvalidOperationException("Empty generated forge asset: "+key);
            foreach(var renderer in renderers){
                var mats=renderer.sharedMaterials;
                for(int i=0;i<mats.Length;i++)mats[i]=MaterialOf(mats[i]?mats[i].name:"Forge_Steel",palette);
                renderer.sharedMaterials=mats;renderer.receiveShadows=true;
            }
            return holder;
        }
        public static void ViewGrip(Transform view,DemoPalette p)
        {
            var grip=Build("glove",view,Vector3.zero,p);
            foreach(var r in grip.GetComponentsInChildren<Renderer>())r.shadowCastingMode=ShadowCastingMode.Off;
        }
        public static string Key(RealmClass c)=>c==RealmClass.Archer?"bow":c==RealmClass.Tank?"hammer":c==RealmClass.Mage||c==RealmClass.Healer||c==RealmClass.Shaman?"staff":"saber";
        // Normalized progress from the original attack timer. Pure visual
        // easing, no change to damage timing, reach or attack input.
        public static Quaternion ViewPose(RealmClass c,float progress,bool guarding,float time)
        {
            float t=Mathf.Clamp01(progress),s=Mathf.Sin(t*Mathf.PI),idle=Mathf.Sin(time*1.7f)*.7f;
            if(guarding)return Quaternion.Euler(-26,12,38);
            switch(Key(c)){
                case "bow":return Quaternion.Euler(8-10*s,-13*s,-12+10*s+idle);
                case "hammer":return Quaternion.Euler(16-86*s,10*s,-18+22*s+idle);
                case "staff":return Quaternion.Euler(9-26*s,17*s,-14-9*s+idle);
                default:return Quaternion.Euler(12-72*s,10*s,-18+26*s+idle);
            }
        }
    }
}
