using UnityEngine;
using System;
namespace SealUnity.Editor
{
    public static class RealmLandscapeSmoke
    {
        static void Check(bool v,string label){if(!v)throw new InvalidOperationException("Woodland smoke: "+label);}
        // The real dungeon Build is already exercised by DemoCiBuilder;
        // verify its glowing fixtures route into the one bounded light pool.
        public static void VerifyDungeonLights(Transform root,Kingdom realm){
            var markers=root.GetComponentsInChildren<RealmLanternSource>(true);int halls=0;
            foreach(var s in markers)if(s.Kind==(realm==Kingdom.Water?RealmLanternKind.HallWater:RealmLanternKind.HallWarm))halls++;
            Check(markers.Length>=2&&halls==2,"two original boss fixtures share pool "+realm);
            foreach(var l in root.GetComponentsInChildren<Light>(true))Check(l.type!=LightType.Point,"dungeon has no unbounded fixture point lights "+realm);
        }
        static void VerifyLanternPool(Transform root,DemoPalette palette){
            var fixture=Geometry.Group("Native night light fixture",root,new Vector3(100,0,0)).transform;
            ImperialArt.LanternPost(fixture,Vector3.zero,palette);
            var lamp=fixture.GetComponentInChildren<RealmLanternSource>();Check(lamp&&lamp.Kind==RealmLanternKind.Street,"actual street lantern supplies marker");
            Check(Mathf.Abs(lamp.transform.position.y-2.76f)<.001f&&fixture.GetComponentsInChildren<Light>(true).Length==0,"emissive glass center, no fixture light added");
            var pool=new RealmLanternLighting(fixture,fixture);var observer=fixture.position+Vector3.up;
            try{
                pool.Tick(observer,true,1,2,.15f,0);Check(pool.ActiveCount==0,"street fixture off in broad daylight");
                pool.Tick(observer,true,0,0,.15f,1);Check(pool.ActiveCount==1&&pool.Assigned(0)==lamp,"night illuminates real lamp within low budget");
                var b=RealmLanternSource.Place(fixture,new Vector3(3,1.43f,0),RealmLanternKind.Brazier);
                var c=RealmLanternSource.Place(fixture,new Vector3(-4,1.08f,0),RealmLanternKind.SkyPearl);
                RealmLanternSource.Place(fixture,new Vector3(45,1.43f,0),RealmLanternKind.Brazier);
                pool.Tick(observer,false,0,2,.15f,2);Check(pool.ActiveCount==3,"high profile never exceeds three near lights");
                for(int j=0;j<3;j++){var s=pool.Assigned(j);Check(s==lamp||s==b||s==c,"no far source allocated");}
                foreach(var l in fixture.GetComponentsInChildren<Light>(true))Check(l.type==LightType.Point&&l.shadows==LightShadows.None,"pool has no extra shadowmaps");
                pool.Tick(observer,false,0,1,.15f,3);Check(pool.ActiveCount<=2,"quality reduction hard caps lights");
                pool.Tick(observer,false,0,0,.15f,4);Check(pool.ActiveCount<=1,"quality reduction low cap");
                lamp.gameObject.SetActive(false);b.gameObject.SetActive(false);c.gameObject.SetActive(false);
                pool.Tick(observer,false,0,2,.15f,5);Check(pool.ActiveCount==0,"disabled/streamed-out sources never leave ghost illumination");
            }finally{pool.Dispose();UnityEngine.Object.DestroyImmediate(fixture.gameObject);}
        }
        public static void Verify()
        {
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");var root=new GameObject("Native route woodland probe");
            try{
                foreach(var kind in new[]{"birch","spruce","linden"}){
                    int high=0,low=0;foreach(string tier in new[]{"","_lod"}){
                        var asset=Resources.Load<GameObject>("Models/landscape_tree_"+kind+tier);Check(asset!=null,"native asset "+kind+tier);var mesh=asset.GetComponentsInChildren<MeshFilter>(true);Check(mesh.Length==2,"two meshes "+kind+tier);int n=0;
                        foreach(var m in mesh){Check(m.sharedMesh&&m.sharedMesh.subMeshCount==1,"one material per mesh");n+=(int)m.sharedMesh.GetIndexCount(0)/3;}
                        if(tier=="")high=n;else low=n;
                    }
                    Check(high<9500&&low<2500&&low<high*.36f,"mobile LOD reduction");
                    var tree=RealmLandscapeArt.Tree(root.transform,p,Vector3.zero,0,5.7f,kind);var group=tree.GetComponent<LODGroup>();Check(group&&group.GetLODs().Length==2,"native runtime detail tiers");
                    Check(tree.GetComponentsInChildren<Collider>().Length==0,"art does not change physics");
                    foreach(var lod in group.GetLODs())Check(lod.renderers.Length==2,"two visible mesh groups per tier");
                }
                var fallback=RealmLandscapeArt.FallbackTree(root.transform,p,Vector3.zero,5.7f,"birch");var another=RealmLandscapeArt.FallbackTree(root.transform,p,Vector3.right,5.7f,"birch");
                var f1=fallback.GetComponentsInChildren<MeshFilter>();var f2=another.GetComponentsInChildren<MeshFilter>();Check(f1.Length==2&&f2.Length==2&&f1[0].sharedMesh==f2[0].sharedMesh&&f1[1].sharedMesh==f2[1].sharedMesh,"fallback reuses shared geometry");
                var material=RealmLandscapeArt.Ground(p);
                Check(RealmRoadArt.IntegratedRoad(material)&&Mathf.Abs(material.GetFloat("_RoadHalf")-RealmOpenWorldLayout.RoadHalf)<.001f,"native single-surface road shader");
                var grass=material.GetTexture("_GrassMap");var normal=material.GetTexture("_GrassNormal");
                Check(grass&&normal&&grass.name=="province_meadow_albedo"&&normal.name=="province_meadow_normal"&&grass.width==512&&normal.width==512,"native meadow PBR uses existing CC0 short-grass textures");
                Check(!RealmRoadArt.IntegratedRoad(p.forest),"unsupported shader uses fitted fallback");
                // Actual runtime collision mesh remains unchanged. Fallback
                // triangles are verified against the mesh collider, not the
                // analytic terrain function which originally caused floating rims.
                foreach(int iz in new[]{-1,0}){
                    int ix=10;float cx=(ix+.5f)*RealmOpenWorldLayout.Cell,cz=(iz+.5f)*RealmOpenWorldLayout.Cell;
                    var g=RealmSeamlessWorld.TerrainMesh(ix,iz);var floor=Geometry.MeshObject("Native fitted road probe",root.transform,Vector3.zero,g,p.forest,true);
                    var hits=floor.GetComponent<MeshCollider>();var original=g.vertices;var road=RealmRoadArt.FallbackRoad(g,cx,cz);
                    try{
                        Physics.SyncTransforms();Check(g.vertexCount==441&&road.vertexCount>0&&road.vertexCount<=480,"fallback budget");
                        var unchanged=g.vertices;for(int u=0;u<original.Length;u++)Check(unchanged[u]==original[u],"walkable terrain unchanged");
                        foreach(var v in road.vertices){
                            Check(Mathf.Abs(v.z+cz)<=RealmOpenWorldLayout.RoadHalf+.001f,"fallback stays within road strip");
                            // MeshCollider.Raycast can miss a shared edge by
                            // floating point epsilon; verify all triangle centroids below.
                        }
                        var rv=road.vertices;var rt=road.triangles;float area=0;
                        for(int i=0;i<rt.Length;i+=3){var a=rv[rt[i]];var b=rv[rt[i+1]];var c=rv[rt[i+2]];var at=(a+b+c)/3;area+=Vector3.Cross(b-a,c-a).y*.5f;
                            Check(hits.Raycast(new Ray(at+Vector3.up*2,Vector3.down),out var hit,4)&&Mathf.Abs(at.y-hit.point.y-RealmRoadArt.FallbackLift)<.001f,"fallback exactly draped above native collider");
                        }
                        Check(Mathf.Abs(area-RealmOpenWorldLayout.Cell*RealmOpenWorldLayout.RoadHalf)<.05f,"fallback covers full half-road without overlap");
                    }finally{UnityEngine.Object.DestroyImmediate(floor);UnityEngine.Object.DestroyImmediate(g);UnityEngine.Object.DestroyImmediate(road);}
                }
                for(int ix=6;ix<=14;ix++)for(int iz=-1;iz<=0;iz++){
                    var a=RealmLandscapeArt.TreePositions(ix,iz);var b=RealmLandscapeArt.TreePositions(ix,iz);Check(a.Count<=6&&a.Count==b.Count,"stable bounded tree placements");
                    for(int i=0;i<a.Count;i++){Check(a[i]==b[i]&&Mathf.Abs(a[i].y)>=9.2f&&!RealmOpenWorldLayout.NearSite(a[i].x,a[i].y,7),"clear capital/steppe approach");for(int j=0;j<i;j++)Check(Vector2.Distance(a[i],a[j])>=4.999f,"trunk spacing");}
                    // Verify true near grass at all quality tiers against the
                    // same native collision mesh used by the streamed world.
                    var surface=RealmSeamlessWorld.TerrainMesh(ix,iz);
                    var floor=Geometry.MeshObject("Meadow footing probe",root.transform,Vector3.zero,surface,p.forest,true);
                    var collider=floor.GetComponent<MeshCollider>();Physics.SyncTransforms();
                    var meadow=new Mesh[3];float cx=(ix+.5f)*RealmOpenWorldLayout.Cell,cz=(iz+.5f)*RealmOpenWorldLayout.Cell;
                    try{
                        for(int q=0;q<3;q++){
                            meadow[q]=RealmLandscapeArt.Meadow(ix,iz,q);var mesh=meadow[q];var vs=mesh.vertices;var uv=mesh.uv;
                            int budget=q==0?RealmMeadowArt.LowVertices:q==1?RealmMeadowArt.MediumVertices:RealmMeadowArt.MaxVertices;
                            Check(mesh.vertexCount<=budget&&mesh.colors.Length==mesh.vertexCount&&mesh.triangles.Length/3<=RealmMeadowArt.MaxTriangles,"batched tier budget");
                            int rootsTested=0;
                            for(int k=0;k<vs.Length;k++){
                                var v=vs[k];Check(Mathf.Abs(v.z+cz)>5.27f&&!RealmOpenWorldLayout.NearSite(v.x+cx,v.z+cz,1.8f),"road and site vegetation clearance");
                                if(uv[k].y==0&&k%19==0&&collider.Raycast(new Ray(v+Vector3.up*2,Vector3.down),out var hit,4)){
                                    rootsTested++;Check(Mathf.Abs(hit.point.y-v.y-RealmMeadowArt.RootSink)<.002f,"root fitted to actual collision surface");
                                }
                            }
                            if(vs.Length>80)Check(rootsTested>0,"sample actual collider at roots");
                        }
                        var highRoots=new System.Collections.Generic.HashSet<Vector3>();var hv=meadow[2].vertices;var hu=meadow[2].uv;
                        for(int k=0;k<hv.Length;k++)if(hu[k].y==0)highRoots.Add(hv[k]);
                        for(int q=0;q<2;q++){var vs=meadow[q].vertices;var uv=meadow[q].uv;for(int k=0;k<vs.Length;k++)if(uv[k].y==0)Check(highRoots.Contains(vs[k]),"stable roots across quality tiers");}
                    }finally{foreach(var m in meadow)if(m)UnityEngine.Object.DestroyImmediate(m);UnityEngine.Object.DestroyImmediate(floor);UnityEngine.Object.DestroyImmediate(surface);}
                }
                var bounds=new Bounds(new Vector3(0,3,0),new Vector3(4,4,4));Check(RealmCanopyClearance.Intersects(bounds,new Vector3(0,7,0),new Vector3(0,1,0)),"camera obstruction detected");Check(!RealmCanopyClearance.Intersects(bounds,new Vector3(10,7,0),new Vector3(10,1,0)),"unobstructing canopy remains visible");
                VerifyLanternPool(root.transform,p);
                Debug.Log("Native woodland smoke: 3 species / 6 detail tiers, root route placements, meadow budget, PBR ground shader and camera-only canopy clearance.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
