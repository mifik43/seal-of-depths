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
        public static float AuthoredExtent(string key)=>key=="saber"?1.07f:key=="bow"?1f:key=="hammer"?.94f:key=="staff"?1.21f:key=="shield"?.72f:key=="helmet"?.33f:key=="anvil"?.84f:.42f;
        public static Bounds ModelBounds(Transform relative,Renderer[] renderers){
            var bounds=new Bounds();bool first=true;
            foreach(var r in renderers){
                var b=r.localBounds;var lo=b.min;var hi=b.max;
                for(int i=0;i<8;i++){
                    var world=r.transform.TransformPoint(new Vector3((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z));
                    var at=relative.InverseTransformPoint(world);
                    if(first){bounds=new Bounds(at,Vector3.zero);first=false;}else bounds.Encapsulate(at);
                }
            }
            return bounds;
        }
        public static float Extent(Bounds b)=>Mathf.Max(b.size.x,Mathf.Max(b.size.y,b.size.z));
        public static bool ViewSafe(Bounds cameraBounds,float fieldOfView,float aspect,float near){
            if(cameraBounds.min.z<near+.10f||Extent(cameraBounds)>1.55f||float.IsNaN(Extent(cameraBounds)))return false;
            float tan=Mathf.Tan(fieldOfView*Mathf.Deg2Rad*.5f),x0=1,y0=1,x1=0,y1=0;
            var lo=cameraBounds.min;var hi=cameraBounds.max;
            for(int i=0;i<8;i++){
                float x=(i&1)==0?lo.x:hi.x,y=(i&2)==0?lo.y:hi.y,z=(i&4)==0?lo.z:hi.z;
                float px=.5f+x/(2*z*tan*Mathf.Max(.4f,aspect)),py=.5f+y/(2*z*tan);
                x0=Mathf.Min(x0,px);x1=Mathf.Max(x1,px);y0=Mathf.Min(y0,py);y1=Mathf.Max(y1,py);
            }
            float coverage=Mathf.Max(0,Mathf.Min(1,x1)-Mathf.Max(0,x0))*Mathf.Max(0,Mathf.Min(1,y1)-Mathf.Max(0,y0));
            float central=Mathf.Max(0,Mathf.Min(.75f,x1)-Mathf.Max(.25f,x0))*Mathf.Max(0,Mathf.Min(.75f,y1)-Mathf.Max(.25f,y0));
            return coverage<.38f&&central<.12f;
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
            float imported=Extent(ModelBounds(holder.transform,renderers));
            if(imported<.0001f||float.IsNaN(imported)||float.IsInfinity(imported))throw new System.InvalidOperationException("Invalid equipment scale "+key);
            // FBX importer unit conversion can vary. Preserve the authored
            // grip origin but size the native mesh in local metres before use.
            model.transform.localScale*=AuthoredExtent(key)/imported;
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
            var a=RealmMotion.Attack(progress);float d=a.Draw,k=a.Impact,f=a.Follow,idle=Mathf.Sin(time*1.7f)*.7f;
            if(guarding)return Quaternion.Euler(-26,12,38);
            switch(Key(c)){
                case "bow":return Quaternion.Euler(8-13*d+6*k,-18*d+9*k,-12+10*d-3*f+idle);
                case "hammer":return Quaternion.Euler(16-109*d+30*k+15*f,15*d-17*k,-18+18*d+28*k+idle);
                case "staff":return Quaternion.Euler(9-32*d-16*k,22*d-18*k,-14-12*d+11*k+idle);
                default:return Quaternion.Euler(12-46*d-24*k+17*f,42*d-54*k-12*f,-18+17*d+43*k+idle);
            }
        }
    }
}
