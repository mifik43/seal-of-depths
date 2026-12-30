using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Bounded streaming of real collision meshes; walking never calls Teleport
    // at a site boundary. The old gate actions remain optional shortcuts.
    public sealed class RealmSeamlessWorld:MonoBehaviour
    {
        sealed class Tile {public GameObject root,detail,meadowVisual;public Mesh ground,road,meadow;public MeshCollider collider;public int meadowQuality=-1;}
        readonly Dictionary<Vector2Int,Tile> tiles=new Dictionary<Vector2Int,Tile>();
        readonly List<Vector2Int> detach=new List<Vector2Int>(),pending=new List<Vector2Int>();
        readonly Dictionary<Light,bool> suppressed=new Dictionary<Light,bool>();
        readonly Dictionary<int,DemoEnemy> wildlife=new Dictionary<int,DemoEnemy>();
        static readonly float[] PatrolX={515,645,775,1035,1165,1295,1425,1555,1648,1855};
        DemoBootstrap game;DemoPalette palette;GameObject root;Light sun;
        GameObject[] treeTemplates;
        int lastX=int.MinValue,lastZ=int.MinValue,lastQuality=-1;
        public GameObject Root=>root;
        public bool Active=>root&&root.activeSelf;
        public int ResidentCells=>tiles.Count;
        public bool IsWildAnimal(DemoEnemy e)=>e&&wildlife.ContainsValue(e);
        public void Initialize(DemoBootstrap owner,DemoPalette p){
            game=owner;palette=p;
            root=Geometry.Group("Earth province · streamed wilderness",transform,new Vector3(RealmOpenWorldLayout.OriginX,0,0));
            var l=Geometry.Group("Single continuous provincial sunlight",root.transform,Vector3.zero);l.transform.rotation=Quaternion.Euler(52,-32,0);
            sun=l.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.55f;sun.color=new Color(1,.91f,.80f);
            sun.shadows=LightShadows.Soft;sun.shadowStrength=.91f;sun.shadowBias=.035f;sun.shadowNormalBias=.21f;
            // Keep the finite first province traversable without dropping into a void.
            float length=RealmOpenWorldLayout.MaxX-RealmOpenWorldLayout.MinX,depth=RealmOpenWorldLayout.MaxZ-RealmOpenWorldLayout.MinZ;
            float mid=(RealmOpenWorldLayout.MinX+RealmOpenWorldLayout.MaxX)*.5f-RealmOpenWorldLayout.OriginX;
            void Edge(Vector3 pos,Vector3 size){Geometry.Group("Province frontier",root.transform,pos).AddComponent<BoxCollider>().size=size;}
            Edge(new Vector3(RealmOpenWorldLayout.MinX-RealmOpenWorldLayout.OriginX+.5f,14,0),new Vector3(1,38,depth));
            Edge(new Vector3(RealmOpenWorldLayout.MaxX-RealmOpenWorldLayout.OriginX-.5f,14,0),new Vector3(1,38,depth));
            Edge(new Vector3(mid,14,RealmOpenWorldLayout.MinZ+.5f),new Vector3(length,38,1));
            Edge(new Vector3(mid,14,RealmOpenWorldLayout.MaxZ-.5f),new Vector3(length,38,1));
            // Imported shared FBX geometry; two real canopy/trunk detail tiers,
            // no per-chunk mesh synthesis or CombineMeshes allocations.
            var templates=Geometry.Group("Shared woodland asset templates",root.transform,Vector3.zero);treeTemplates=new GameObject[3];
            string[] kind={"birch","spruce","linden"};float[] height={5.7f,6.4f,5.25f};
            for(int i=0;i<treeTemplates.Length;i++)treeTemplates[i]=RealmLandscapeArt.Tree(templates.transform,p,Vector3.zero,i,height[i],kind[i]);
            templates.SetActive(false);game.SceneWorld.BuildEarthProvinceGate(root.transform);root.SetActive(false);
        }
        public void Begin(){
            if(!root)return;
            root.SetActive(true);lastX=lastZ=int.MinValue;lastQuality=-1;
            SyncAt(game.Hero.transform.position,true);
        }
        public void End(){
            if(!root)return;
            foreach(var p in suppressed)if(p.Key)p.Key.enabled=p.Value;suppressed.Clear();
            foreach(var pair in tiles)Dispose(pair.Value);tiles.Clear();pending.Clear();root.SetActive(false);
            lastX=lastZ=int.MinValue;
        }
        void Dispose(Tile t){if(t.root){t.root.SetActive(false);Destroy(t.root);}if(t.ground)Destroy(t.ground);if(t.road)Destroy(t.road);if(t.meadow)Destroy(t.meadow);}
        // Only the nine near tiles own grass meshes. Far terrain stays
        // collision-ready but never wastes meadow geometry; a settings change
        // rebuilds the exact deterministic prefix at the new quality tier.
        void RefreshMeadow(Tile t,int ix,int iz,bool near,int quality){
            if(t.meadow&&near&&t.meadowQuality==quality&&palette.natureDetail)return;
            if(t.meadowVisual){t.meadowVisual.SetActive(false);Destroy(t.meadowVisual);t.meadowVisual=null;}
            if(t.meadow){Destroy(t.meadow);t.meadow=null;}t.meadowQuality=-1;
            if(!near||!palette.natureDetail)return;
            t.meadow=RealmLandscapeArt.Meadow(ix,iz,quality);t.meadowQuality=quality;
            t.meadowVisual=Geometry.MeshObject("Near-field living meadow",t.detail.transform,Vector3.zero,t.meadow,palette.natureDetail);
            t.meadowVisual.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
        }
        public int ResidentMeadows {get{int n=0;foreach(var t in tiles.Values)if(t.meadow)n++;return n;}}

        public static Mesh TerrainMesh(int ix,int iz){
            float centerX=(ix+.5f)*RealmOpenWorldLayout.Cell,centerZ=(iz+.5f)*RealmOpenWorldLayout.Cell;
            var mesh=Geometry.Terrain(RealmOpenWorldLayout.Cell,RealmOpenWorldLayout.Cell,21,21,(x,z)=>RealmOpenWorldLayout.Height(centerX+x,centerZ+z),.23f);
            var vertices=mesh.vertices;var normals=new Vector3[vertices.Length];var uv=mesh.uv;
            for(int i=0;i<vertices.Length;i++){
                float x=centerX+vertices[i].x,z=centerZ+vertices[i].z;
                float dx=RealmOpenWorldLayout.Height(x+.25f,z)-RealmOpenWorldLayout.Height(x-.25f,z),dz=RealmOpenWorldLayout.Height(x,z+.25f)-RealmOpenWorldLayout.Height(x,z-.25f);
                normals[i]=new Vector3(-dx,.50f,-dz).normalized;
                uv[i]=new Vector2(x*.23f,z*.23f);
            }
            mesh.normals=normals;mesh.uv=uv;return mesh;
        }
        void AddTile(int ix,int iz){
            var key=new Vector2Int(ix,iz);if(tiles.ContainsKey(key)||!RealmOpenWorldLayout.ValidCell(ix,iz))return;
            float size=RealmOpenWorldLayout.Cell,cx=(ix+.5f)*size,cz=(iz+.5f)*size;
            var t=new Tile();t.root=Geometry.Group("Terrain cell "+ix+" "+iz,root.transform,new Vector3(cx-RealmOpenWorldLayout.OriginX,0,cz));
            t.detail=Geometry.Group("Near tile details",t.root.transform,Vector3.zero);
            t.ground=TerrainMesh(ix,iz);var ground=RealmLandscapeArt.Ground(palette);var floor=Geometry.MeshObject("Seamless terrain collision",t.root.transform,Vector3.zero,t.ground,ground,true);
            t.collider=floor.GetComponent<MeshCollider>();
            // Supported URP material paints road and meadow in one pass on
            // the unchanged collision mesh. Retain a geometry fallback only
            // for unsupported graphics devices, fitted to that same mesh.
            float lo=Mathf.Max(cz-size/2,-RealmOpenWorldLayout.RoadHalf),hi=Mathf.Min(cz+size/2,RealmOpenWorldLayout.RoadHalf);
            if(hi>lo&&!RealmRoadArt.IntegratedRoad(ground)){
                t.road=RealmRoadArt.FallbackRoad(t.ground,cx,cz);
                if(t.road.vertexCount>0)Geometry.MeshObject("Draped imperial road fallback",t.root.transform,Vector3.zero,t.road,palette.trail);
            }
            var random=new System.Random(unchecked(ix*73856093^iz*19349663^17013));
            // Identical physical placements at every graphics setting. Trees
            // never crowd the approach, the original quest/resource positions,
            // or another trunk. Maximum six per tile, 150 resident trees.
            foreach(var point in RealmLandscapeArt.TreePositions(ix,iz)){
                float x=point.x,z=point.y;var pos=new Vector3(x-cx,RealmOpenWorldLayout.Height(x,z),z-cz);
                var tree=Instantiate(treeTemplates[random.Next(treeTemplates.Length)],t.root.transform,false);tree.transform.localPosition=pos;
                tree.transform.localRotation=Quaternion.Euler(0,random.Next(360),0);tree.transform.localScale=Vector3.one*Mathf.Lerp(.82f,1.18f,(float)random.NextDouble());tree.SetActive(true);
                var trunk=tree.AddComponent<CapsuleCollider>();trunk.radius=.21f;trunk.height=1.9f;trunk.center=Vector3.up*.95f;
            }
            for(int i=0;i<2;i++){
                float x=cx+Mathf.Lerp(-25,25,(float)random.NextDouble()),z=cz+Mathf.Lerp(-25,25,(float)random.NextDouble());
                if(Mathf.Abs(z)<7.5f||RealmOpenWorldLayout.NearSite(x,z,4))continue;
                Geometry.Scan("Natural weathered rock",palette.rockPrefab,t.detail.transform,new Vector3(x-cx,RealmOpenWorldLayout.Height(x,z),z-cz),Mathf.Lerp(.6f,1.2f,(float)random.NextDouble()),palette.rockScan);
            }
            // Stable gathering IDs for roadside meadows and ore. No duplicate
            // rewards on unload/reload; PlayerCrafting retains cooldowns.
            if(iz==0||iz==-1){
                float x=cx+7,z=iz==0?10:-10;
                if(!RealmOpenWorldLayout.NearSite(x,z,5)&&game.Progress.Character!=null){
                    string material=ix%3==0?"herbs":ix%3==1?"stone":"wood";
                    var at=new Vector3(x-cx,RealmOpenWorldLayout.Height(x,z),z-cz);
                    RealmResourceNode.Build(game,palette,t.detail.transform,at,"earth-road-"+ix+"-"+iz,material);
                }
            }
            bool near=Mathf.Abs(ix-lastX)<=1&&Mathf.Abs(iz-lastZ)<=1;
            t.detail.SetActive(near);RefreshMeadow(t,ix,iz,near,RealmEnvironmentArt.Quality);tiles[key]=t;
        }
        public void SyncAt(Vector3 pos,bool force=false){
            if(!Active||!RealmOpenWorldLayout.Within(pos.x,pos.z))return;
            int ix=RealmOpenWorldLayout.CellIndex(pos.x),iz=RealmOpenWorldLayout.CellIndex(pos.z),quality=RealmEnvironmentArt.Quality;
            if(!force&&ix==lastX&&iz==lastZ&&quality==lastQuality)return;
            lastX=ix;lastZ=iz;lastQuality=quality;
            // Release far cells first; active terrain count is bounded.
            detach.Clear();foreach(var pair in tiles)if(Mathf.Abs(pair.Key.x-ix)>RealmOpenWorldLayout.Radius||Mathf.Abs(pair.Key.y-iz)>RealmOpenWorldLayout.Radius)detach.Add(pair.Key);
            foreach(var key in detach){Dispose(tiles[key]);tiles.Remove(key);}
            foreach(var pair in tiles)if(pair.Value.detail){
                bool near=Mathf.Abs(pair.Key.x-ix)<=1&&Mathf.Abs(pair.Key.y-iz)<=1;
                pair.Value.detail.SetActive(near);RefreshMeadow(pair.Value,pair.Key.x,pair.Key.y,near,quality);
            }
            pending.Clear();
            for(int dz=-RealmOpenWorldLayout.Radius;dz<=RealmOpenWorldLayout.Radius;dz++)for(int dx=-RealmOpenWorldLayout.Radius;dx<=RealmOpenWorldLayout.Radius;dx++){
                var key=new Vector2Int(ix+dx,iz+dz);
                if(!RealmOpenWorldLayout.ValidCell(key.x,key.y)||tiles.ContainsKey(key))continue;
                // Immediate adjacent ground/collision, outer ring in subsequent
                // frames so generating twenty-five chunks never stalls a single frame.
                if(Mathf.Abs(dx)<=1&&Mathf.Abs(dz)<=1)AddTile(key.x,key.y);else pending.Add(key);
            }
            foreach(var site in RealmOpenWorldLayout.Sites){
                if(site.Area==DemoArea.EarthCapital)continue; // only the explicit old-coordinate gateway exists here
                bool nearby=site.Contains(pos.x,pos.z,112)||site.Area==game.Area;
                var zone=game.StreamedSite(site.Area,nearby);
                if(zone&&zone.activeSelf){
                    foreach(var l in zone.GetComponentsInChildren<Light>(true))if(l.type==LightType.Directional){
                        if(!suppressed.ContainsKey(l))suppressed[l]=l.enabled;l.enabled=false;
                    }
                }
            }
            for(int i=0;i<PatrolX.Length;i++){
                float worldX=PatrolX[i],worldZ=i%2==0?15:-16;bool close=Mathf.Abs(pos.x-worldX)<116&&Mathf.Abs(pos.z-worldZ)<100;
                if(close&&!wildlife.ContainsKey(i)){
                    var local=new Vector3(worldX-RealmOpenWorldLayout.OriginX,RealmOpenWorldLayout.Height(worldX,worldZ)+.12f,worldZ);
                    var animal=DemoEnemy.Create(game,palette,root.transform,local,false,species:i%3==1?"ram":"wolf");
                    wildlife.Add(i,animal);game.RegisterWildEnemy(animal);
                }
                if(wildlife.TryGetValue(i,out var e)&&e&&e.gameObject.activeSelf!=close)e.gameObject.SetActive(close);
            }
            RefreshLight(quality);
            Physics.SyncTransforms();
        }
        public void RefreshLight(int quality){if(sun){RenderSettings.sun=sun;sun.shadows=quality==0?LightShadows.Hard:LightShadows.Soft;}}
        public float FloorAt(float x,float z){
            if(tiles.TryGetValue(new Vector2Int(RealmOpenWorldLayout.CellIndex(x),RealmOpenWorldLayout.CellIndex(z)),out var tile)&&tile.collider.Raycast(new Ray(new Vector3(x,35,z),Vector3.down),out var hit,70))return hit.point.y;
            return RealmOpenWorldLayout.Height(x,z);
        }
        void Update(){
            if(!Active||!game||!game.Hero||game.CreationOpen)return;
            var p=game.Hero.transform.position;SyncAt(p);
            if(pending.Count>0){var next=pending[0];pending.RemoveAt(0);AddTile(next.x,next.y);}
            foreach(var animal in wildlife.Values)if(animal&&animal.gameObject.activeSelf)game.CheckWildRespawn(animal);
            var area=RealmOpenWorldLayout.AreaAt(p.x,p.z,game.Area);
            if(area!=game.Area)game.StreamedVisit(area);
        }
        void OnDestroy(){foreach(var t in tiles.Values)Dispose(t);}
    }
}
