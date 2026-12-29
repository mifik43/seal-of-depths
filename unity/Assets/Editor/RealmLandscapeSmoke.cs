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
                Check(RealmLandscapeArt.Ground(p).shader.name=="Seal of Depths/Province Ground","native world-space ground shader");
                for(int ix=6;ix<=14;ix++)for(int iz=-1;iz<=0;iz++){
                    var a=RealmLandscapeArt.TreePositions(ix,iz);var b=RealmLandscapeArt.TreePositions(ix,iz);Check(a.Count<=6&&a.Count==b.Count,"stable bounded tree placements");
                    for(int i=0;i<a.Count;i++){Check(a[i]==b[i]&&Mathf.Abs(a[i].y)>=9.2f&&!RealmOpenWorldLayout.NearSite(a[i].x,a[i].y,7),"clear capital/steppe approach");for(int j=0;j<i;j++)Check(Vector2.Distance(a[i],a[j])>=4.999f,"trunk spacing");}
                    var meadow=RealmLandscapeArt.Meadow(ix,iz,2);try{Check(meadow.vertexCount<=5000&&meadow.colors.Length==meadow.vertexCount,"batched ground cover budget");foreach(var v in meadow.vertices)Check(Mathf.Abs(v.z+(iz+.5f)*RealmOpenWorldLayout.Cell)>=4.75f,"clear road vegetation");}finally{UnityEngine.Object.DestroyImmediate(meadow);}
                }
                var bounds=new Bounds(new Vector3(0,3,0),new Vector3(4,4,4));Check(RealmCanopyClearance.Intersects(bounds,new Vector3(0,7,0),new Vector3(0,1,0)),"camera obstruction detected");Check(!RealmCanopyClearance.Intersects(bounds,new Vector3(10,7,0),new Vector3(10,1,0)),"unobstructing canopy remains visible");
                VerifyLanternPool(root.transform,p);
                Debug.Log("Native woodland smoke: 3 species / 6 detail tiers, root route placements, meadow budget, PBR ground shader and camera-only canopy clearance.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
