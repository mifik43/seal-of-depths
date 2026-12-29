using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Fictional imperial fantasy, with an original late-18th/19th-century
    // visual vocabulary. No copied game characters or historical insignia.
    public static class ImperialArt
    {
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);

        // A smooth radial garment/sculpture with a separate width/depth,
        // subtle folds and UVs. Profile dimensions are in metres.
        public static Mesh TailoredMesh(string name,Vector2[] profile,float depth, float folds=0,int sides=32)
        {
            var mesh=Geometry.Lathe(name,profile,sides);
            var vertices=mesh.vertices;
            for(int i=0;i<vertices.Length;i++){
                var v=vertices[i];float angle=Mathf.Atan2(v.z,v.x);
                float ripple=1+folds*Mathf.Cos(angle*8);
                vertices[i]=V(v.x*ripple,v.y,v.z*depth*ripple);
            }
            mesh.vertices=vertices;mesh.RecalculateNormals();mesh.RecalculateTangents();mesh.RecalculateBounds();
            return mesh;
        }
        static GameObject Tailored(string name, Transform parent,Vector3 position,Vector2[] profile,float depth,Material material,float folds=0)
            =>Geometry.MeshObject(name,parent,position,TailoredMesh(name,profile,depth,folds),material);

        // Continuous curved arch molding, not individual blocks or disconnected
        // floating ornaments. Front/back faces have independent normals.
        public static Mesh ArchTrim(float radius,float width,float depth,int segments=24)
        {
            var v=new List<Vector3>();var u=new List<Vector2>();var t=new List<int>();
            float inner=radius-width;
            for(int i=0;i<segments;i++){
                float a=Mathf.PI*i/segments,b=Mathf.PI*(i+1)/segments;
                Vector3 A(float r,float angle,float z)=>V(r*Mathf.Cos(angle),r*Mathf.Sin(angle),z);
                var of=A(radius,a,-depth/2);var nf=A(radius,b,-depth/2);
                var i0=A(inner,a,-depth/2);var i1=A(inner,b,-depth/2);
                var ob=A(radius,a,depth/2);var nb=A(radius,b,depth/2);
                var j0=A(inner,a,depth/2);var j1=A(inner,b,depth/2);
                Geometry.Quad(v,u,t,i0,i1,nf,of,Vector2.one);
                Geometry.Quad(v,u,t,j0,ob,nb,j1,Vector2.one);
                Geometry.Quad(v,u,t,of,nf,nb,ob,Vector2.one);
                Geometry.Quad(v,u,t,i0,j0,j1,i1,Vector2.one);
            }
            return Geometry.Make("Continuous arched molding",v,u,t);
        }
        static void Column(Transform n,Vector3 at,float h,DemoPalette p)
        {
            Tailored("Classical pilaster",n,at,new[]{new Vector2(.27f,0),new Vector2(.29f,.07f),new Vector2(.24f,.15f),new Vector2(.19f,.24f),new Vector2(.15f,h-.28f),new Vector2(.20f,h-.15f),new Vector2(.27f,h-.10f),new Vector2(.30f,h)},.78f,p.ivory);
        }
        static void Window(Transform n,float x,float y,float z,DemoPalette p)
        {
            int side=z<0?-1:1;
            var w=Geometry.Group("Carved nalichnik and arched window",n,V(x,y,z)).transform;
            Geometry.Box("Deep blue glass",w,V(0,.14f,0),V(.77f,1.10f,.12f),p.windowBlue);
            foreach(int s in new[]{-1,1})
                Geometry.Box("Ivory jamb",w,V(s*.50f,.14f,side*.075f),V(.13f,1.17f,.20f),p.ivory);
            Geometry.MeshObject("Rounded carved crown",w,V(0,.69f,side*.10f),ArchTrim(.57f,.17f,.18f),p.ivory);
            Geometry.Ball("Crown medallion",w,V(0,1.29f,side*.11f),V(.26f,.23f,.16f),p.imperialGold);
            Geometry.Box("Mullion",w,V(0,.14f,side*.08f),V(.05f,1.10f,.07f),p.ivory);
            Geometry.Box("Transom",w,V(0,.32f,side*.08f),V(.77f,.055f,.08f),p.ivory);
            Geometry.Box("Moulded sill",w,V(0,-.52f,side*.11f),V(1.26f,.13f,.29f),p.ivory);
        }
        public static void Mansion(Transform root,Vector3 at,bool tall,DemoPalette p)
        {
            var n=Geometry.Group("Pastel imperial merchant house",root,at).transform;
            float h=tall?5.8f:4.15f;
            Material facade=tall?p.imperialTeal:p.imperialRose;
            Geometry.Box("Masonry foundation",n,V(0,.30f,0),V(5.35f,.60f,5.75f),p.wall,true);
            Geometry.Box("Plastered facade",n,V(0,h*.5f+.18f,0),V(5.05f,h-.36f,5.47f),facade,true);
            foreach(int side in new[]{-1,1}){
                float z=side*2.78f;
                foreach(float x in new[]{-2.27f,0,2.27f})Column(n,V(x,.4f,z),h-.67f,p);
                foreach(float x in new[]{-1.22f,1.22f}){
                    Window(n,x,1.58f,z+side*.04f,p);
                    if(tall)Window(n,x,3.98f,z+side*.04f,p);
                }
                Geometry.Box("Entablature",n,V(0,h-.19f,z),V(5.35f,.24f,.27f),p.ivory);
                if(tall)Geometry.Box("Belt course",n,V(0,3.02f,z),V(5.25f,.15f,.23f),p.ivory);
            }
            Geometry.MeshObject("Steep painted standing seam roof",n,V(0,h,0),Geometry.Gable(5.75f,6.1f,1.65f),tall?p.roofTeal:p.roofRed);
            // Close both ends so the building has actual volume.
            var gv=new List<Vector3>{V(-2.51f,0,-2.74f),V(0,1.6f,-2.74f),V(2.51f,0,-2.74f),V(-2.51f,0,2.74f),V(2.51f,0,2.74f),V(0,1.6f,2.74f)};
            Geometry.MeshObject("Painted gables",n,V(0,h,0),Geometry.Make("Gable ends",gv,new List<Vector2>{Vector2.zero,Vector2.up,Vector2.right,Vector2.zero,Vector2.right,Vector2.up},new List<int>{0,1,2,3,4,5}),facade);
            Geometry.Box("Ivory cornice",n,V(0,h-.02f,0),V(5.6f,.17f,5.98f),p.ivory);
            Geometry.Cylinder("Copper finial",n,V(0,h+1.67f,0),.09f,.34f,p.imperialGold);
            Geometry.Box("Door casing",n,V(0,1.08f,-2.9f),V(1.25f,2.16f,.22f),p.ivory);
            Geometry.Scan("Carved merchant door",p.doorPrefab,n,V(0,0,-3.04f),2.06f,p.doorScan);
            Geometry.MeshObject("Arched porch",n,V(0,2.12f,-3.03f),ArchTrim(.82f,.20f,.30f),p.ivory);
            Geometry.Box("Entry step",n,V(0,.12f,-3.17f),V(1.65f,.24f,.63f),p.wall,true);
        }
        public static void Belfry(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Imperial fantasy cupola",root,at).transform;
            // Decorative skyline tower is beyond the traversable village avenue.
            Tailored("Octagonal masonry tower",n,Vector3.zero,new[]{new Vector2(2.0f,0),new Vector2(2.0f,.65f),new Vector2(1.55f,.80f),new Vector2(1.55f,5.7f),new Vector2(1.78f,5.8f),new Vector2(1.78f,6.02f)},1,p.imperialTeal);
            var c=n.gameObject.AddComponent<CapsuleCollider>();c.center=V(0,3,0);c.height=6;c.radius=1.6f;
            foreach(int i in new[]{0,1,2,3}){
                var bay=Geometry.Group("Tower window bay",n,Vector3.zero).transform;bay.localRotation=Quaternion.Euler(0,90*i,0);
                Window(bay,0,4.35f,1.56f,p);
                Column(bay,V(-.82f,.7f,1.46f),5.08f,p);Column(bay,V(.82f,.7f,1.46f),5.08f,p);
            }
            Tailored("Rounded copper onion dome",n,V(0,6.02f,0),new[]{new Vector2(1.25f,0),new Vector2(1.62f,.22f),new Vector2(1.90f,.65f),new Vector2(1.86f,1.04f),new Vector2(1.55f,1.44f),new Vector2(1.12f,1.82f),new Vector2(.71f,2.18f),new Vector2(.36f,2.58f),new Vector2(.13f,2.91f),new Vector2(.03f,3.12f)},1,p.roofTeal,.026f);
            Geometry.Ball("Gilded orb",n,V(0,9.25f,0),V(.39f,.39f,.39f),p.imperialGold);
            Tailored("Star finial",n,V(0,9.4f,0),new[]{new Vector2(.08f,0),new Vector2(.15f,.15f),new Vector2(.01f,.56f)},1,p.imperialGold);
        }
        public static void LanternPost(Transform root,Vector3 at,DemoPalette p)
        {
            var n=Geometry.Group("Cast iron street lantern",root,at).transform;
            Tailored("Cast iron fluted post",n,Vector3.zero,new[]{new Vector2(.23f,0),new Vector2(.24f,.11f),new Vector2(.13f,.19f),new Vector2(.10f,.45f),new Vector2(.07f,2.38f),new Vector2(.16f,2.50f)},1,p.dark,.12f);
            Tailored("Amber glass",n,V(0,2.48f,0),new[]{new Vector2(.15f,0),new Vector2(.22f,.33f),new Vector2(.19f,.51f)},1,p.glow);
            Tailored("Decorative lamp cap",n,V(0,2.99f,0),new[]{new Vector2(.26f,0),new Vector2(.20f,.09f),new Vector2(.11f,.19f),new Vector2(.02f,.29f)},1,p.dark);
            for(int i=0;i<4;i++){float a=i*Mathf.PI/2;Geometry.Cylinder("Lamp cage",n,V(Mathf.Cos(a)*.19f,2.76f,Mathf.Sin(a)*.19f),.018f,.55f,p.dark);}
        }

        // Original tailored greatcoat, cuffs and trim. Animated limb pivots
        // remain separate so idle/movement/strike poses blend continuously.
        public static Transform Coat(Transform rig,DemoPalette p,bool guardian)
        {
            Material fabric=guardian?p.imperialRed:p.uniformBlue;
            return Tailored("Layered imperial coat with folded hem",rig,V(0,.49f,0),new[]{new Vector2(.34f,0),new Vector2(.32f,.11f),new Vector2(.25f,.32f),new Vector2(.20f,.49f),new Vector2(.24f,.69f),new Vector2(.30f,.85f),new Vector2(.26f,.97f),new Vector2(.12f,1.02f)},.72f,fabric,.075f).transform;
        }
        public static void UniformDetails(Transform rig,DemoPalette p,bool guardian)
        {
            Tailored("Gilded standing collar",rig,V(0,1.44f,0),new[]{new Vector2(.14f,0),new Vector2(.16f,.045f),new Vector2(.14f,.115f)},.86f,p.imperialGold);
            Geometry.Cylinder("Leather waist belt",rig,V(0,.98f,0),.222f,.08f,p.leather);
            Geometry.Ball("Embossed belt buckle",rig,V(0,.99f,.20f),V(.14f,.085f,.06f),p.imperialGold);
            foreach(int side in new[]{-1,1})for(int i=0;i<4;i++)
                Geometry.Ball("Brass uniform button",rig,V(side*.085f,1.06f+i*.095f,.18f+i*.012f),V(.039f,.039f,.021f),p.imperialGold);
            if(guardian)Geometry.Ball("Order of the fictional moon",rig,V(-.13f,1.34f,.23f),V(.19f,.20f,.06f),p.glow);
        }
        public static void Sleeve(Transform arm,DemoPalette p,bool guardian)
        {
            Tailored("Tailored sleeve",arm,V(0,-.50f,0),new[]{new Vector2(.075f,0),new Vector2(.11f,.11f),new Vector2(.095f,.25f),new Vector2(.13f,.43f),new Vector2(.12f,.53f)},.94f,guardian?p.imperialRed:p.uniformBlue,.05f);
            Tailored("Embroidered cuff",arm,V(0,-.53f,0),new[]{new Vector2(.096f,0),new Vector2(.092f,.11f)},.95f,p.imperialGold);
            Geometry.Ball("Braided epaulette",arm,V(0,.035f,0),V(.29f,.12f,.27f),p.imperialGold);
        }
        public static void Helmet(Transform body,DemoPalette p,bool guardian)
        {
            Tailored("Rounded imperial cuirassier helmet",body,V(0,1.50f,0),new[]{new Vector2(.17f,0),new Vector2(.20f,.075f),new Vector2(.21f,.19f),new Vector2(.18f,.31f),new Vector2(.10f,.42f),new Vector2(.035f,.46f)},.97f,p.steel);
            Geometry.Ball("Curved visor",body,V(0,1.66f,.19f),V(.37f,.09f,.27f),p.dark);
            Geometry.Ball("Spectral eyes",body,V(0,1.67f,.315f),V(.17f,.029f,.024f),p.glow);
            Tailored("Embossed helmet band",body,V(0,1.61f,0),new[]{new Vector2(.215f,0),new Vector2(.217f,.055f)},.98f,p.imperialGold);
            Geometry.Ball("Crest",body,V(0,1.99f,-.025f),V(.13f,.18f,.24f),guardian?p.imperialRed:p.imperialGold);
        }

        // Double-edged curved cavalry blade, smooth sweep and pointed profile.
        public static Mesh Sabre()
        {
            var v=new List<Vector3>();var uv=new List<Vector2>();var t=new List<int>();const int rows=16;
            for(int i=0;i<=rows;i++){
                float u=(float)i/rows;float x=.14f*u*u;float y=.18f+.70f*u;
                float taper=Mathf.Lerp(.046f,.032f,u)*Mathf.Max(.035f,Mathf.Clamp01((1-u)*7));
                foreach(var q in new[]{V(x-taper,y,0),V(x,y,.017f),V(x+taper,y,0),V(x,y,-.017f)}){
                    v.Add(q);uv.Add(new Vector2(v.Count%4/3f,u));
                }
            }
            for(int i=0;i<rows;i++)for(int j=0;j<4;j++){
                int a=i*4+j,b=i*4+(j+1)%4,c=a+4,d=b+4;
                t.Add(a);t.Add(b);t.Add(c);t.Add(b);t.Add(d);t.Add(c);
            }
            return Geometry.Make("Curved cavalry sabre",v,uv,t);
        }
    }
}
