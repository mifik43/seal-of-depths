using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Native original FBX buildings. The renderer is entirely independent
    // of the simplified, grounded collision shapes used by the game.
    public static class ImperialArchitecture
    {
        public static readonly string[] Names={"arch_house_short","arch_house_tall","arch_sky_short","arch_sky_tall",
            "arch_deep_short","arch_deep_tall","arch_marine_short","arch_marine_tall","arch_palace"};
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        static Material Role(DemoPalette p,string name,int type,Material facade,Material roof)
        {
            if(name.StartsWith("seal_wall",StringComparison.Ordinal))return facade;
            if(name.StartsWith("seal_roof",StringComparison.Ordinal))return roof;
            if(name.StartsWith("seal_stone",StringComparison.Ordinal))return p.wall;
            if(name.StartsWith("seal_trim",StringComparison.Ordinal))return type==2?p.steel:p.ivory;
            if(name.StartsWith("seal_glass",StringComparison.Ordinal))return type==2?p.glow:p.windowBlue;
            if(name.StartsWith("seal_metal",StringComparison.Ordinal))return p.imperialGold;
            if(name.StartsWith("seal_wood",StringComparison.Ordinal))return p.oak;
            if(name.StartsWith("seal_shadow",StringComparison.Ordinal))return p.dark;
            if(name.StartsWith("seal_accent",StringComparison.Ordinal))return p.imperialRose;
            return null;
        }
        static void SetMaterials(GameObject model,DemoPalette p,int type,Material facade,Material roof)
        {
            foreach(var r in model.GetComponentsInChildren<MeshRenderer>(true)){
                Material mat=Role(p,r.name,type,facade,roof);
                var mf=r.GetComponent<MeshFilter>();
                if(!mat&&mf&&mf.sharedMesh)mat=Role(p,mf.sharedMesh.name,type,facade,roof);
                if(!mat)throw new InvalidOperationException("Unknown architectural material group "+r.name);
                var materials=r.sharedMaterials;
                if(materials.Length==0)materials=new Material[1];
                for(int i=0;i<materials.Length;i++)materials[i]=mat;
                r.sharedMaterials=materials;
                r.shadowCastingMode=ShadowCastingMode.On;r.receiveShadows=true;
            }
        }
        static Bounds BoundsLocal(Transform root,GameObject model)
        {
            bool found=false;Bounds result=new Bounds();
            foreach(var filter in model.GetComponentsInChildren<MeshFilter>(true)){
                if(!filter.sharedMesh)continue;
                var b=filter.sharedMesh.bounds;
                foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                    var point=root.InverseTransformPoint(filter.transform.TransformPoint(b.center+Vector3.Scale(b.extents,V(sx,sy,sz))));
                    if(!found){result=new Bounds(point,Vector3.zero);found=true;}else result.Encapsulate(point);
                }
            }
            if(!found||result.size.x<.001f||result.size.y<.001f)throw new InvalidOperationException("Empty imperial native model");
            return result;
        }
        public static GameObject Mount(Transform parent,Vector3 at,DemoPalette p,int index,float width,int type,Material facade,Material roof)
        {
            if(index<0||index>=Names.Length||p.architectureHigh==null||p.architectureLow==null||
                p.architectureHigh.Length!=Names.Length||p.architectureLow.Length!=Names.Length||
                !p.architectureHigh[index]||!p.architectureLow[index])throw new InvalidOperationException("Incomplete native architecture palette");
            var root=Geometry.Group("Detailed imperial structure "+Names[index],parent,at);
            var high=UnityEngine.Object.Instantiate(p.architectureHigh[index],root.transform,false);
            var low=UnityEngine.Object.Instantiate(p.architectureLow[index],root.transform,false);
            high.name="Near architectural detail";low.name="Distant architecture LOD";
            SetMaterials(high,p,type,facade,roof);SetMaterials(low,p,type,facade,roof);
            var b=BoundsLocal(root.transform,high);
            var scale=width/b.size.x;
            high.transform.localScale*=scale;low.transform.localScale*=scale;
            var shift=-V(b.center.x,b.min.y,b.center.z)*scale;
            high.transform.localPosition+=shift;low.transform.localPosition+=shift;
            var near=high.GetComponentsInChildren<Renderer>(true);
            var far=low.GetComponentsInChildren<Renderer>(true);
            if(near.Length<4||far.Length<4)throw new InvalidOperationException("Architectural material groups missing");
            var lod=root.AddComponent<LODGroup>();lod.fadeMode=LODFadeMode.None;
            lod.SetLODs(new[]{new LOD(.19f,near),new LOD(.014f,far)});lod.RecalculateBounds();
            return root;
        }
        static void Box(GameObject root,Vector3 center,Vector3 size)
        { var b=Geometry.Group("Independent grounded building collision",root.transform,center).AddComponent<BoxCollider>();b.size=size; }

        public static void Residence(Transform parent,Vector3 at,bool tall,int type,DemoPalette p)
        {
            int index=type*2+(tall?1:0);
            float width=type==0?5.75f:type==1?5.25f:type==2?5.15f:4.84f;
            float bodyW=type==0?5.05f:type==1?4.65f:type==2?4.50f:3.88f,bodyD=type==0?5.47f:type==1?4.30f:type==2?4.25f:3.88f;
            float h=type==0?(tall?5.8f:4.15f):type==1?(tall?5.1f:3.6f):type==2?(tall?5.04f:3.64f):(tall?3.82f:2.88f);
            Material wall=type==0?(tall?p.imperialTeal:p.imperialRose):type==1?p.ivory:type==2?p.slate:p.imperialTeal;
            Material roof=type==0?(tall?p.roofTeal:p.roofRed):type==1?p.roofTeal:type==2?p.steel:p.windowBlue;
            var root=Mount(parent,at,p,index,width,type,wall,roof);
            Box(root,V(0,h*.5f,0),V(bodyW,h,bodyD));
            Box(root,V(0,.18f,0),V(bodyW*1.04f,.36f,bodyD*1.04f));
            // The closed entrance has physical steps but no misleading portal.
            Box(root,V(0,.12f,-bodyD*.5f-.16f),V(Mathf.Min(bodyW*.48f,2.4f),.24f,.46f));
        }

        public static void Palace(Transform parent,Vector3 at,DemoPalette p,Material wall,Material roof)
        {
            var root=Mount(parent,at,p,8,21.1f,0,wall,roof);
            Box(root,V(0,.35f,0),V(20,.7f,5.6f));
            Box(root,V(0,3.8f,0),V(12,6.2f,5.0f));
            foreach(int s in new[]{-1,1})Box(root,V(s*8.15f,2.65f,.2f),V(4.3f,4.6f,4.8f));
            Box(root,V(0,.17f,-3.0f),V(3.2f,.34f,.65f));
        }
    }
}
