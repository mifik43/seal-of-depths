using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace SealUnity
{
    /// Original tree assets, PBR palette and near-ground dressing. No quest,
    /// enemy, inventory, terrain height or save logic.
    public static class RealmLandscapeArt
    {
        static readonly string[] Names={"birch","spruce","linden"};
        static readonly Dictionary<int,Material[]> Palettes=new Dictionary<int,Material[]>();
        static readonly Dictionary<int,Material> Grounds=new Dictionary<int,Material>();
        static readonly Dictionary<string,GameObject> Prefabs=new Dictionary<string,GameObject>();
        static readonly Dictionary<string,Mesh[]> FallbackMeshes=new Dictionary<string,Mesh[]>();
        static bool warnedFallback;
        public static string Kind(int seed)=>Names[(seed&int.MaxValue)%Names.Length];
        static Material[] Materials(DemoPalette p){
            int id=p.GetInstanceID();if(Palettes.TryGetValue(id,out var m)&&m[0])return m;
            var birch=new Material(p.bark){name="Paper birch bark PBR"};var tex=Resources.Load<Texture2D>("Textures/landscape_birch_albedo");
            if(tex)birch.SetTexture("_BaseMap",tex);birch.SetColor("_BaseColor",Color.white);birch.SetFloat("_BumpScale",.48f);
            birch.enableInstancing=true;
            Material foliage(Material source,Color tint,string label){var mat=new Material(source){name=label,enableInstancing=true};mat.SetColor("_BaseColor",tint);mat.SetFloat("_Cutoff",.35f);return mat;}
            m=new[]{birch,p.bark,foliage(p.leaf,new Color(.89f,.98f,.77f),"Silver birch leaf cutout"),foliage(p.pine,new Color(.70f,.85f,.67f),"Spruce needle cutout"),foliage(p.leaf,new Color(.78f,.90f,.59f),"Linden crown cutout")};Palettes[id]=m;return m;
        }
        static Material Semantic(Material[] materials,string name){
            if(name.Contains("Tree_BirchWood"))return materials[0];if(name.Contains("Tree_BirchLeaf"))return materials[2];if(name.Contains("Tree_Needle"))return materials[3];if(name.Contains("Tree_LindenLeaf"))return materials[4];return materials[1];
        }
        static Bounds BoundsLocal(Transform anchor,Renderer[] renderers){
            bool present=false;Bounds result=new Bounds();foreach(var r in renderers){var b=r.bounds;for(int i=0;i<8;i++){var pt=anchor.InverseTransformPoint(new Vector3((i&1)==0?b.min.x:b.max.x,(i&2)==0?b.min.y:b.max.y,(i&4)==0?b.min.z:b.max.z));if(!present){result=new Bounds(pt,Vector3.zero);present=true;}else result.Encapsulate(pt);}}return result;
        }
        static GameObject Asset(string key){if(Prefabs.TryGetValue(key,out var existing)&&existing)return existing;var value=Resources.Load<GameObject>("Models/landscape_tree_"+key);if(value)Prefabs[key]=value;return value;}
        static void Delete(GameObject o){if(!o)return;o.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(o);else UnityEngine.Object.DestroyImmediate(o);}
        // Bounded last-resort scenery if a native model did not import. Shared
        // geometry is cached once per kind (six meshes total); no cloned tile
        // can destroy a cached mesh. Actual CI requires the native assets.
        public static GameObject FallbackTree(Transform parent,DemoPalette palette,Vector3 at,float height,string kind)
        {
            if(!warnedFallback){warnedFallback=true;Debug.LogWarning("Native woodland asset unavailable; using shared simplified foliage until the next complete build.");}
            if(!FallbackMeshes.TryGetValue(kind,out var m)||!m[0]){
                var trunk=Geometry.Lathe("Shared fallback trunk",new[]{new Vector2(.034f,0),new Vector2(.025f,.14f),new Vector2(.018f,.62f),new Vector2(.003f,1)},10);
                var v=new List<Vector3>();var uv=new List<Vector2>();var tri=new List<int>();
                for(int i=0;i<36;i++){float a=i*2.399963f,t=(i%9)/8f;float y=kind=="spruce"?.36f+t*.59f:.55f+t*.38f;float spread=kind=="spruce"?.24f*(1-t)+.025f:.14f*Mathf.Sin((t+.1f)*Mathf.PI);
                    Vector3 c=new Vector3(Mathf.Cos(a)*spread,y,Mathf.Sin(a)*spread);Vector3 side=new Vector3(Mathf.Cos(a+1.57f),0,Mathf.Sin(a+1.57f))*(kind=="spruce"?.14f:.105f),up=Vector3.up*.11f;
                    Geometry.Quad(v,uv,tri,c-side-up,c-side+up,c+side+up,c+side-up,Vector2.one);}
                m=new[]{trunk,Geometry.Make("Shared fallback canopy",v,uv,tri)};FallbackMeshes[kind]=m;
            }
            var root=Geometry.Group("Woodland fallback · "+kind,parent,at);var visual=Geometry.Group("Scaled fallback visual",root.transform,Vector3.zero);visual.transform.localScale=Vector3.one*Mathf.Clamp(height,.8f,9f);
            var materials=Materials(palette);var trunkRenderer=Geometry.MeshObject("Fallback bark",visual.transform,Vector3.zero,m[0],kind=="birch"?materials[0]:materials[1]).GetComponent<Renderer>();
            var leaves=Geometry.MeshObject("Fallback foliage",visual.transform,Vector3.zero,m[1],kind=="spruce"?materials[3]:kind=="birch"?materials[2]:materials[4]).GetComponent<Renderer>();leaves.shadowCastingMode=ShadowCastingMode.Off;
            var group=root.AddComponent<LODGroup>();group.SetLODs(new[]{new LOD(.018f,new[]{trunkRenderer,leaves})});group.RecalculateBounds();root.AddComponent<RealmCanopyClearance>().Bind(new[]{leaves});return root;
        }
        public static GameObject Tree(Transform parent,DemoPalette palette,Vector3 at,int seed,float height,string kind=null)
        {
            kind=kind??Kind(seed);if(Array.IndexOf(Names,kind)<0)throw new ArgumentException("Unknown landscape tree");
            var high=Asset(kind);var low=Asset(kind+"_lod");
            if(!high||!low||high.GetComponentsInChildren<Renderer>(true).Length!=2||low.GetComponentsInChildren<Renderer>(true).Length!=2)return FallbackTree(parent,palette,at,height,kind);
            var root=Geometry.Group("Native woodland · "+kind,parent,at);var mats=Materials(palette);
            var lods=new LOD[2];var canopies=new List<Renderer>(2);
            for(int lod=0;lod<2;lod++){
                var prefab=lod==0?high:low;
                var model=UnityEngine.Object.Instantiate(prefab,root.transform,false);model.name="Native "+kind+" LOD"+lod;
                var rs=model.GetComponentsInChildren<Renderer>(true);if(rs.Length!=2){Delete(root);return FallbackTree(parent,palette,at,height,kind);}
                var bounds=BoundsLocal(root.transform,rs);if(bounds.size.y<.001f||float.IsNaN(bounds.size.y)||float.IsInfinity(bounds.size.y)){Delete(root);return FallbackTree(parent,palette,at,height,kind);}
                model.transform.localScale*=Mathf.Clamp(height,.8f,9f)/bounds.size.y;bounds=BoundsLocal(root.transform,rs);model.transform.localPosition-=Vector3.up*bounds.min.y;
                foreach(var renderer in rs){var materials=renderer.sharedMaterials;bool canopy=false;
                    for(int i=0;i<materials.Length;i++){string name=materials[i]?materials[i].name:"Tree_Bark";canopy|=name.Contains("Leaf")||name.Contains("Needle");materials[i]=Semantic(mats,name);}
                    renderer.sharedMaterials=materials;renderer.receiveShadows=true;
                    if(canopy){renderer.shadowCastingMode=lod==0?ShadowCastingMode.On:ShadowCastingMode.Off;canopies.Add(renderer);}
                }
                float threshold=lod==0?(RealmEnvironmentArt.Quality==0?.23f:RealmEnvironmentArt.Quality==1?.15f:.10f):.018f;
                lods[lod]=new LOD(threshold,rs);
            }
            var group=root.AddComponent<LODGroup>();group.SetLODs(lods);group.fadeMode=LODFadeMode.None;group.RecalculateBounds();
            root.AddComponent<RealmCanopyClearance>().Bind(canopies.ToArray());return root;
        }
        public static Material Ground(DemoPalette p){
            int key=p.GetInstanceID();if(Grounds.TryGetValue(key,out var old)&&old)return old;
            var shader=Resources.Load<Shader>("Shaders/ProvinceGround");if(!shader||SystemInfo.graphicsDeviceType!=GraphicsDeviceType.Null&&!shader.isSupported)return p.forest;
            var m=new Material(shader){name="Imperial meadow and worn roadside",enableInstancing=true};
            m.SetTexture("_GrassMap",p.forest.GetTexture("_BaseMap"));m.SetTexture("_SoilMap",p.trail.GetTexture("_BaseMap"));m.SetTexture("_GrassNormal",p.forest.GetTexture("_BumpMap"));m.SetTexture("_SoilNormal",p.trail.GetTexture("_BumpMap"));
            m.SetColor("_GrassTint",p.forest.GetColor("_BaseColor"));m.SetColor("_SoilTint",p.trail.GetColor("_BaseColor"));m.SetFloat("_RoadHalf",RealmOpenWorldLayout.RoadHalf);Grounds[key]=m;return m;
        }
        // A fixed physical tree layout per tile, independent of graphics.
        public static List<Vector2> TreePositions(int ix,int iz){
            float cx=(ix+.5f)*RealmOpenWorldLayout.Cell,cz=(iz+.5f)*RealmOpenWorldLayout.Cell;
            var random=new System.Random(unchecked(ix*73856093^iz*19349663^17013));var planted=new List<Vector2>(6);
            for(int attempt=0;attempt<24&&planted.Count<6;attempt++){
                float x=cx+Mathf.Lerp(-26,26,(float)random.NextDouble()),z=cz+Mathf.Lerp(-26,26,(float)random.NextDouble());
                if(Mathf.Abs(z)<9.2f||RealmOpenWorldLayout.NearSite(x,z,7)||Mathf.Abs(x-(cx+7))<4&&Mathf.Abs(Mathf.Abs(z)-10)<4)continue;
                var point=new Vector2(x,z);bool close=false;foreach(var prev in planted)if((prev-point).sqrMagnitude<25){close=true;break;}if(!close)planted.Add(point);
            }
            return planted;
        }
        // Batched, deterministic near-field grass, seed independent of quality.
        // No collider: these blades never become a camera or movement obstacle.
        public static Mesh Meadow(int ix,int iz,int quality){
            int count=quality==0?24:quality==1?52:92;var rng=new System.Random(unchecked(ix*7321943^iz*1939417^771));
            float cx=(ix+.5f)*RealmOpenWorldLayout.Cell,cz=(iz+.5f)*RealmOpenWorldLayout.Cell;
            var v=new List<Vector3>(count*25);var uv=new List<Vector2>(count*25);var color=new List<Color>(count*25);var tri=new List<int>(count*45);
            float R(float a,float b)=>Mathf.Lerp(a,b,(float)rng.NextDouble());
            void Triangle(Vector3 a,Vector3 b,Vector3 c,Color ca,Color cb,Color cc,float wa,float wb,float wc){int k=v.Count;v.Add(a);v.Add(b);v.Add(c);color.Add(ca);color.Add(cb);color.Add(cc);uv.Add(new Vector2(0,wa));uv.Add(new Vector2(1,wb));uv.Add(new Vector2(.5f,wc));tri.Add(k);tri.Add(k+1);tri.Add(k+2);}
            for(int i=0;i<count;i++){
                float x=cx+R(-31,31),z=cz+R(-31,31);
                // Dense patches on both shoulders, no vegetation on roads,
                // important sites or existing collection points.
                if(iz==0||iz==-1){z=iz==0?R(5.5f,28):R(-28,-5.5f);if(Mathf.Abs(x-(cx+7))<2.8f&&Mathf.Abs(Mathf.Abs(z)-10)<2.8f)continue;}
                if(Mathf.Abs(z)<4.8f||RealmOpenWorldLayout.NearSite(x,z,2))continue;
                float tint=R(.0f,1f);Color dark=Color.Lerp(new Color(.12f,.25f,.095f),new Color(.25f,.34f,.13f),tint),light=Color.Lerp(new Color(.36f,.56f,.16f),new Color(.62f,.60f,.26f),tint);
                for(int j=0;j<5;j++){
                    float gx=x+R(-.26f,.26f),gz=z+R(-.24f,.24f),h=R(.18f,.43f),w=R(.026f,.052f),a=R(0,Mathf.PI*2);
                    Vector3 p=new Vector3(gx-cx,RealmOpenWorldLayout.Height(gx,gz)+.015f,gz-cz),side=new Vector3(Mathf.Cos(a),0,Mathf.Sin(a))*w,bend=new Vector3(Mathf.Sin(a),0,-Mathf.Cos(a))*h*.33f;
                    Vector3 m=p+Vector3.up*h*.55f+bend*.3f,tip=p+Vector3.up*h+bend;Color mid=Color.Lerp(dark,light,.54f);
                    Triangle(p-side,p+side,m+side*.6f,dark,dark,mid,0,0,.54f);Triangle(p-side,m+side*.6f,m-side*.6f,dark,mid,mid,0,.54f,.54f);Triangle(m-side*.6f,m+side*.6f,tip,mid,mid,light,.54f,.54f,1);
                }
                if(i%9==0&&quality>0){var p=new Vector3(x-cx,RealmOpenWorldLayout.Height(x,z)+.24f,z-cz);var petal=new Color(.91f,.80f,.58f);for(int j=0;j<5;j++){float a=j*Mathf.PI*2/5;Vector3 tip=p+new Vector3(Mathf.Cos(a)*.075f,.025f,Mathf.Sin(a)*.075f),edge=new Vector3(-Mathf.Sin(a)*.027f,0,Mathf.Cos(a)*.027f);Triangle(p,tip+edge,tip-edge,petal,petal,petal,1,1,1);}}
            }
            var mesh=new Mesh{name="Wind-shaped province meadow"};mesh.SetVertices(v);mesh.SetColors(color);mesh.SetUVs(0,uv);mesh.SetTriangles(tri,0);mesh.RecalculateNormals();mesh.RecalculateBounds();var bounds=mesh.bounds;bounds.Expand(.24f);mesh.bounds=bounds;return mesh;
        }
    }
    // Only the two canopy renderers are hidden if a tactical camera ray
    // crosses them; the wood, collisions, gameplay and camera stay unchanged.
    public sealed class RealmCanopyClearance:MonoBehaviour
    {
        [SerializeField] Renderer[] canopy;
        static Camera camera;static FirstPersonHero hero;
        float next,until;bool hidden;int quality=-1;LODGroup group;
        public void Bind(Renderer[] renderers){canopy=renderers;}
        public static bool Intersects(Bounds bounds,Vector3 from,Vector3 to){
            Vector3 delta=to-from;float length=delta.magnitude;if(length<.001f)return bounds.Contains(from);bounds.Expand(.12f);
            return bounds.Contains(from)||bounds.IntersectRay(new Ray(from,delta/length),out float distance)&&distance<=length;
        }
        void LateUpdate(){
            if(Time.unscaledTime<next||canopy==null)return;next=Time.unscaledTime+.14f;
            if(quality!=RealmEnvironmentArt.Quality){quality=RealmEnvironmentArt.Quality;if(!group)group=GetComponent<LODGroup>();if(group){var lods=group.GetLODs();if(lods.Length==2){lods[0].screenRelativeTransitionHeight=quality==0?.23f:quality==1?.15f:.10f;group.SetLODs(lods);}}}
            if(!camera||!hero){camera=Camera.main;hero=camera?camera.GetComponentInParent<FirstPersonHero>():null;}
            bool block=false;
            if(camera&&hero&&(hero.transform.position-transform.position).sqrMagnitude<260){
                Vector3 from=camera.transform.position,to=hero.AimOrigin;
                foreach(var r in canopy){if(!r)continue;if(hero.Tactical?Intersects(r.bounds,from,to):r.bounds.Contains(from)){block=true;break;}}
            }
            if(block)until=Time.unscaledTime+.24f;bool want=block||hidden&&Time.unscaledTime<until;if(want==hidden)return;hidden=want;foreach(var r in canopy)if(r)r.enabled=!hidden;
        }
        void OnDisable(){if(hidden&&canopy!=null)foreach(var r in canopy)if(r)r.enabled=true;hidden=false;until=0;}
    }
}
