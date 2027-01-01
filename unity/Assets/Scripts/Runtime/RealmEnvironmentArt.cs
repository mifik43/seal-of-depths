using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Pure scenery: no quest, collision or resource state. All ground cover
    // is batched, seeded, and stays clear of the main navigable avenues.
    public static class RealmEnvironmentArt
    {
        public static int Quality { get; set; }=2;
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        static float R(System.Random random,float a,float b)=>Mathf.Lerp(a,b,(float)random.NextDouble());
        public static bool ClearAvenues(float x,float z,float road,float cross)
            =>Mathf.Abs(x)>road&&Mathf.Abs(z)>cross;
        sealed class Draft
        {
            readonly List<Vector3> v=new List<Vector3>();
            readonly List<Vector2> uv=new List<Vector2>();
            readonly List<int> tri=new List<int>();
            readonly List<Color> colors=new List<Color>();
            public void Triangle(Vector3 a,Vector3 b,Vector3 c,Color lower,Color tip,float wind)
                =>Triangle(a,b,c,lower,lower,tip,0,0,wind);
            public void Triangle(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc,float wa,float wb,float wc)
            {
                int i=v.Count;v.Add(a);v.Add(b);v.Add(c);
                uv.Add(new Vector2(0,wa));uv.Add(new Vector2(1,wb));uv.Add(new Vector2(.5f,wc));
                colors.Add(ca);colors.Add(cb);colors.Add(cc);tri.Add(i);tri.Add(i+1);tri.Add(i+2);
            }
            public void Blade(Vector3 p,float h,float w,float angle,Color low,Color high)
            {
                var side=V(Mathf.Cos(angle),0,Mathf.Sin(angle))*w;
                var bend=V(Mathf.Sin(angle),0,-Mathf.Cos(angle))*h*.33f;
                Vector3 middle=p+V(0,h*.53f,0)+bend*.35f,tip=p+V(0,h,0)+bend;
                Color mid=Color.Lerp(low,high,.55f);
                Triangle(p-side,p+side,middle+side*.62f,low,low,mid,0,0,.53f);
                Triangle(p-side,middle+side*.62f,middle-side*.62f,low,mid,mid,0,.53f,.53f);
                Triangle(middle-side*.62f,middle+side*.62f,tip,mid,mid,high,.53f,.53f,1);
            }
            public Mesh Make(string name)
            {
                var m=new Mesh{name=name};m.SetVertices(v);m.SetUVs(0,uv);m.SetColors(colors);m.SetTriangles(tri,0);
                m.RecalculateNormals();m.RecalculateBounds();var b=m.bounds;b.Expand(.4f);m.bounds=b;return m;
            }
        }
        static void BuildCover(Transform root,DemoPalette p,int realm,float width,float depth,int seed,bool capital,int density,bool extra,Func<float,float,bool> reserveGround=null)
        {
            var random=new System.Random(seed);var draft=new Draft();
            Color low=realm==2?new Color(.14f,.38f,.34f):realm==3?new Color(.29f,.19f,.15f):new Color(.13f,.26f,.13f);
            Color high=realm==2?new Color(.38f,.69f,.50f):realm==3?new Color(.67f,.42f,.20f):realm==1?new Color(.69f,.76f,.41f):new Color(.40f,.59f,.24f);
            float road=capital?5.3f:4.4f,cross=capital?4.7f:3.7f;
            var hotelSection=capital&&realm==0&&root.parent?root.parent.Find(RealmRussianArchitecture.HotelName):null;
            bool hotelPresent=hotelSection&&hotelSection.gameObject.activeSelf;
            for(int i=0;i<density;i++){
                float sign=i%2==0?1:-1;
                // Cluster near landscaped outer strips, not randomly over
                // doorways, quest objects, resource markers or player routes.
                float x=sign*R(random,width*.34f,width*.475f),z=R(random,-depth*.45f,depth*.45f);
                if(!ClearAvenues(x,z,road,cross)||reserveGround!=null&&reserveGround(x,z))continue;
                if(capital&&realm==0&&root.parent&&root.parent.Find(RealmRussianArchitecture.DistrictName)&&RealmRussianArchitecture.ReserveGround(x,z))continue;
                bool hotel=hotelPresent&&RealmRussianArchitecture.ReserveHotelGround(x,z);
                int blades=realm==3?3:6;
                for(int j=0;j<blades;j++){
                    var at=V(x+R(random,-.22f,.22f),.026f,z+R(random,-.22f,.22f));
                    float h=R(random,.12f,realm==2?.58f:.34f),w=R(random,.025f,.075f);
                    float angle=R(random,0,Mathf.PI*2);var tint=Color.Lerp(low,high,R(random,.55f,1));
                    if(!hotel)draft.Blade(at,h,w,angle,low,tint); // consume identical RNG draws outside the footprint
                }
                if(!hotel&&realm!=3&&i%7==0){
                    Color flower=realm==2?new Color(.92f,.45f,.61f):realm==1?new Color(.90f,.83f,.66f):new Color(.90f,.54f,.30f);
                    var center=V(x,.26f,z);draft.Blade(V(x,.03f,z),.25f,.022f,0,low,high);
                    for(int petal=0;petal<5;petal++){
                        float a=petal*Mathf.PI*2/5;Vector3 tip=center+V(Mathf.Cos(a)*.11f,.045f,Mathf.Sin(a)*.11f);
                        Vector3 edge=V(-Mathf.Sin(a)*.045f,0,Mathf.Cos(a)*.045f);
                        draft.Triangle(center,tip+edge,tip-edge,flower,flower,1);
                    }
                }
            }
            var detail=Geometry.MeshObject(extra?"High density ground cover":"Living meadow and reeds",root,Vector3.zero,draft.Make("Batched curved grass"),p.natureDetail);
            var renderer=detail.GetComponent<Renderer>();renderer.shadowCastingMode=ShadowCastingMode.Off;
            if(extra){var toggle=detail.AddComponent<RealmDetailDensity>();toggle.Target=renderer;toggle.Refresh();}
        }
        static Material upperGardenMeadow;
        // Assign the existing grass texture to the exact original S3 pair of
        // triangles, not a second plane or material override for other gardens.
        public static Material UpperGardenMeadow(DemoPalette p){
            if(upperGardenMeadow)return upperGardenMeadow;
            var albedo=Resources.Load<Texture2D>("Textures/province_meadow_albedo");
            var normal=Resources.Load<Texture2D>("Textures/province_meadow_normal");
            if(!albedo||!normal||!p.uniformBlue||!p.uniformBlue.shader)return p.forest;
            upperGardenMeadow=new Material(p.uniformBlue.shader){name="Upper garden original meadow grass",enableInstancing=true};
            upperGardenMeadow.SetTexture("_BaseMap",albedo);upperGardenMeadow.SetColor("_BaseColor",new Color(.83f,.96f,.72f));
            upperGardenMeadow.SetTexture("_BumpMap",normal);upperGardenMeadow.SetFloat("_BumpScale",.66f);upperGardenMeadow.EnableKeyword("_NORMALMAP");
            upperGardenMeadow.SetFloat("_Metallic",0);upperGardenMeadow.SetFloat("_Smoothness",.12f);return upperGardenMeadow;
        }
        // Reuse the same original meadow blade/petal art in two small
        // garden planting beds. No horizontal coplanar surface, collider,
        // harvestable resource or new procedural high-density global cover.
        public static void UpperGardenFlowers(Transform garden,DemoPalette p){
            if(!p.natureDetail)return;
            var random=new System.Random(3871);var draft=new Draft();
            var low=new Color(.13f,.26f,.13f);var high=new Color(.40f,.59f,.24f);
            foreach(float centerX in new[]{5f,10f}){
                for(int i=0;i<36;i++){
                    // Two irregular soft-edged flower clusters by the existing
                    // lindens. Same bounded original blade/petal art, no grid.
                    float phase=i*2.399963f,radius=Mathf.Sqrt((i+.5f)/36f);
                    float x=centerX+Mathf.Cos(phase)*radius*1.52f+R(random,-.09f,.09f),z=5.5f+Mathf.Sin(phase)*radius*.84f+R(random,-.09f,.09f);
                    for(int j=0;j<4;j++)draft.Blade(V(x+R(random,-.10f,.10f),.026f,z+R(random,-.10f,.10f)),R(random,.12f,.29f),R(random,.025f,.055f),R(random,0,Mathf.PI*2),low,high);
                    if(i%3==0){
                        float h=R(random,.24f,.37f);var flower=i%2==0?new Color(.90f,.54f,.30f):new Color(.95f,.84f,.61f);
                        var center=V(x,.03f+h,z);draft.Blade(V(x,.03f,z),h,.022f,0,low,high);
                        for(int petal=0;petal<5;petal++){
                            float a=petal*Mathf.PI*2/5;Vector3 tip=center+V(Mathf.Cos(a)*.11f,.045f,Mathf.Sin(a)*.11f);
                            Vector3 edge=V(-Mathf.Sin(a)*.045f,0,Mathf.Cos(a)*.045f);
                            draft.Triangle(center,tip+edge,tip-edge,flower,flower,1);
                        }
                    }
                }
            }
            var flowers=Geometry.MeshObject("Upper garden original batched flowerbeds",garden,Vector3.zero,draft.Make("Upper garden low blade and petal cover"),p.natureDetail);
            flowers.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            if(p.fernPrefab&&p.fernScan){
                int i=0;foreach(float x in new[]{3.1f,6.9f,8.1f,11.9f}){
                    var fern=Geometry.Scan("Upper garden original fern "+(++i),p.fernPrefab,garden,V(x,.02f,5.5f),.52f,p.fernScan);
                    fern.transform.localRotation=Quaternion.Euler(0,37+i*83,0);
                    foreach(var rr in fern.GetComponentsInChildren<Renderer>(true))rr.shadowCastingMode=ShadowCastingMode.Off;
                }
            }
        }
        public static void Decorate(Transform root,DemoPalette p,int realm,float width,float depth,int seed,bool capital,bool connected=false,Func<float,float,bool> reserveGround=null)
        {
            if(p.natureDetail==null||p.cliffPrefab==null)return;
            var decor=Geometry.Group("Scenic environment",root,Vector3.zero).transform;
            if(realm!=1&&!connected){
                // Soft horizon behind the original boundary, with a lowered
                // center so it cannot cover any gameplay surface or road.
                Func<float,float,float> relief=(x,z)=>{
                    float outward=Mathf.Max(Mathf.Abs(x)-width*.50f,Mathf.Abs(z)-depth*.50f);
                    float blend=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2,31,outward));
                    return -.65f+blend*(3.3f+2.6f*Mathf.Sin(x*.087f+z*.035f)+1.5f*Mathf.Cos(z*.115f-x*.044f));
                };
                Geometry.MeshObject("Continuous distant rolling landscape",decor,Vector3.zero,
                    Geometry.Terrain(width+86,depth+86,66,66,relief,.19f),realm==0?p.forest:realm==2?p.rockScan:p.slate);
            }
            if(realm==2)Caustics(decor,p,width,depth);
            BuildCover(decor,p,realm,width,depth,seed,capital,capital?270:160,false,reserveGround);
            BuildCover(decor,p,realm,width,depth,seed+21,capital,capital?350:200,true,reserveGround);
            var random=new System.Random(seed+173);
            // Real CC0 fern silhouettes and cliff sections replace ball-like
            // vegetation and angular horizon spikes. No physics added.
            for(int side=-1;side<=1;side+=2){
                for(int i=0;i<(capital?7:4);i++){
                    float z=-depth*.43f+i*depth*.86f/(capital?6:3);
                    float x=side*width*.43f;
                    if(reserveGround!=null&&reserveGround(x,z))continue;
                    if(realm==0||realm==1){
                        var fern=Geometry.Scan("Detailed forest fern",p.fernPrefab,decor,V(x,0,z),R(random,.40f,.83f),p.fernScan);
                        fern.transform.localRotation=Quaternion.Euler(0,R(random,0,360),0);
                    }else{
                        var stone=Geometry.Scan("Layered shoreline rock",p.rockPrefab,decor,V(x,0,z),R(random,.45f,1.3f),p.rockScan);
                        stone.transform.localRotation=Quaternion.Euler(0,R(random,0,360),0);
                    }
                }
                // Outside the invisible boundary: silhouettes add depth
                // without obstructing the existing movement grid.
                if(realm!=1&&!connected)for(int j=0;j<3;j++){
                    var cliff=Geometry.Scan("Weathered background cliff",p.cliffPrefab,decor,V(side*(width*.5f+6+j*4),-1f,-depth*.32f+j*depth*.34f),R(random,6.8f,12.5f),p.cliffScan);
                    cliff.transform.localRotation=Quaternion.Euler(0,side*90+R(random,-25,25),0);
                    KeepCliffOutside(cliff,root.position.x,width*.5f,side);
                }
            }
            if(capital&&(realm==0||realm==1))
                foreach(int side in new[]{-1,1})foreach(float z in new[]{-22f,12f})Banner(decor,p,V(side*5.7f,0,z),realm==1);
        }
        // A scan is normalized by height; a wide cliff can still extend
        // through a playable corner after rotation. Keep the actual rendered
        // AABB beyond the physical district boundary, not just its pivot.
        public static void KeepCliffOutside(GameObject cliff,float centerX,float halfWidth,int side){
            var rs=cliff.GetComponentsInChildren<Renderer>(true);if(rs.Length==0)return;
            Bounds b=rs[0].bounds;foreach(var r in rs)b.Encapsulate(r.bounds);
            float edge=centerX+side*(halfWidth+1.6f);
            float shift=side>0?Mathf.Max(0,edge-b.min.x):Mathf.Min(0,edge-b.max.x);
            cliff.transform.position+=Vector3.right*shift;
        }
        static void Caustics(Transform root,DemoPalette p,float width,float depth)
        {
            if(!p.causticOverlay)return;
            var surface=Geometry.MeshObject("Subtle animated underwater light patterns",root,V(0,.044f,0),
                Geometry.Terrain(width-.2f,depth-.2f,3,3,(x,z)=>0,.5f),p.causticOverlay);
            surface.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        public static void Dungeon(Transform root,DemoPalette p,int realm)
        {
            if(!p.cliffPrefab)return;
            var scenery=Geometry.Group("Depth and light of the dungeon chamber",root,Vector3.zero).transform;
            if(realm==2)Caustics(scenery,p,24,36);
            if(realm!=1)foreach(int side in new[]{-1,1})for(int j=0;j<3;j++){
                var cliff=Geometry.Scan("Sculpted outer chamber wall",p.cliffPrefab,scenery,V(side*16,-.3f,-13+j*13),7.2f,p.cliffScan);
                cliff.transform.localRotation=Quaternion.Euler(0,side*90+j*8,0);
            }
            if(realm==0||realm==3)foreach(int side in new[]{-1,1}){
                var pit=Geometry.Scan("Weathered stone brazier",p.firePitPrefab,scenery,V(side*10.4f,0,9),.48f,p.firePitScan);
                var light=Geometry.Group("Warm hearth illumination",pit.transform,V(0,.9f,0)).AddComponent<Light>();
                light.type=LightType.Point;light.color=new Color(1,.54f,.25f);light.range=3.0f;light.intensity=2.2f;light.shadows=LightShadows.None;
            }
        }
        public static void GardenTree(Transform root,DemoPalette p,Vector3 at,int seed,float h)
        {
            RealmLandscapeArt.Tree(root,p,at,seed,h);
        }
        static void Banner(Transform root,DemoPalette p,Vector3 at,bool sky)
        {
            var n=Geometry.Group("Embroidered imperial standard",root,at).transform;
            Geometry.MeshObject("Turned iron standard pole",n,Vector3.zero,Geometry.Lathe("Standard pole",new[]{new Vector2(.16f,0),new Vector2(.10f,.12f),new Vector2(.045f,.32f),new Vector2(.042f,3.8f),new Vector2(.10f,3.93f),new Vector2(.025f,4.0f)},14),p.imperialGold);
            Geometry.Cylinder("Banner crossbar",n,V(.42f,3.62f,0),.035f,.94f,p.imperialGold,V(0,0,90));
            var d=new Draft();Color baseColor=sky?new Color(.16f,.40f,.61f):new Color(.42f,.13f,.21f),gold=new Color(.91f,.72f,.33f);
            for(int i=0;i<12;i++){
                float x=i*.072f+.015f,x1=x+.072f;
                float z=Mathf.Sin(i*.55f)*.05f,z1=Mathf.Sin((i+1)*.55f)*.05f;
                Vector3 a=V(x,3.54f,z),b=V(x1,3.54f,z1),c=V(x,2.1f+.24f*Mathf.Abs(x-.44f),z),e=V(x1,2.1f+.24f*Mathf.Abs(x1-.44f),z1);
                Color tint=i==0||i==11?gold:baseColor;
                d.Triangle(a,b,c,tint,tint,tint,0,0,1);d.Triangle(b,c,e,tint,tint,tint,0,1,1);
            }
            Geometry.MeshObject("Woven standard cloth",n,Vector3.zero,d.Make("Folded banner"),p.natureDetail);
        }
        public static void FountainFlow(Transform root,DemoPalette p)
        {
            if(!p.waterSurface)return;
            var n=Geometry.Group("Animated fountain jets",root,Vector3.zero);
            var f=n.AddComponent<RealmFountainFlow>();f.Material=p.waterSurface;
        }
    }

    public sealed class RealmDetailDensity:MonoBehaviour
    {
        public Renderer Target;
        public void Refresh(){if(Target)Target.enabled=RealmEnvironmentArt.Quality==2;}
        void OnEnable()=>Refresh();
    }

    public sealed class RealmFountainFlow:MonoBehaviour
    {
        public Material Material;Mesh mesh;
        readonly Vector3[] vertices=new Vector3[24*6];
        readonly int[] indices=new int[24*24];
        void Start(){
            mesh=new Mesh{name="Batched animated fountain droplets"};mesh.MarkDynamic();
            for(int i=0;i<24;i++){int q=i*6,o=i*24;int[] f={0,2,4,0,4,3,0,3,5,0,5,2,1,4,2,1,3,4,1,5,3,1,2,5};for(int j=0;j<24;j++)indices[o+j]=q+f[j];}
            mesh.vertices=vertices;mesh.triangles=indices;
            gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            var r=gameObject.AddComponent<MeshRenderer>();r.sharedMaterial=Material;r.shadowCastingMode=ShadowCastingMode.Off;
        }
        void Update(){
            if(!mesh)return;
            for(int i=0;i<24;i++){
                float phase=Mathf.Repeat(Time.time*.93f+(i/6)*.25f,1),a=(i%6)*Mathf.PI/3;
                float radius=.10f+phase*.91f;
                var pos=new Vector3(Mathf.Cos(a)*radius,1.35f+phase*.95f-phase*phase*2.05f,Mathf.Sin(a)*radius);
                float d=.024f+(i%3)*.005f;int q=i*6;
                vertices[q]=pos+Vector3.up*d*1.6f;vertices[q+1]=pos-Vector3.up*d*1.6f;
                vertices[q+2]=pos+Vector3.right*d;vertices[q+3]=pos-Vector3.right*d;
                vertices[q+4]=pos+Vector3.forward*d;vertices[q+5]=pos-Vector3.forward*d;
            }
            mesh.vertices=vertices;mesh.bounds=new Bounds(new Vector3(0,1.0f,0),new Vector3(2.4f,2.2f,2.4f));
        }
        void OnDestroy(){if(mesh)Destroy(mesh);}
    }
}
