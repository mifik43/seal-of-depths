using UnityEngine;
using System;
namespace SealUnity.Editor
{
    public static class RealmLandscapeSmoke
    {
        static void Check(bool v,string label){if(!v)throw new InvalidOperationException("Woodland smoke: "+label);}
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
                Debug.Log("Native woodland smoke: 3 species / 6 detail tiers, root route placements, meadow budget, PBR ground shader and camera-only canopy clearance.");
            }finally{UnityEngine.Object.DestroyImmediate(root);}
        }
    }
}
