using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Native editor CPU-side scene sanity, not a GPU framebuffer assertion.
    // Build the exact Crossroads art at its real world offset, rather than
    // testing just assets at origin or disabling normal culling.
    public static class RealmCrossroadsVisualSmoke
    {
        static void Check(bool value,string label)
        {
            if(!value)throw new InvalidOperationException("Crossroads visual smoke: "+label);
        }
        static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        static bool ValidBounds(Bounds b)=>Finite(b.center.x)&&Finite(b.center.y)&&Finite(b.center.z)&&
            Finite(b.size.x)&&Finite(b.size.y)&&Finite(b.size.z)&&b.size.sqrMagnitude>.000001f;
        static GameObject[] Named(GameObject root,string prefix)=>root.GetComponentsInChildren<Transform>(true)
            .Where(t=>t.name.StartsWith(prefix,StringComparison.Ordinal)).Select(t=>t.gameObject).ToArray();
        public static void Run()
        {
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");
            Check(p&&p.rockPrefab&&p.rockScan,"palette and actual scanned stone import");
            var oldSmoothness=p.rockScan.GetFloat("_Smoothness");
            var oldMap=p.rockScan.GetTexture("_MetallicGlossMap");
            var oldKeyword=p.rockScan.IsKeywordEnabled("_METALLICSPECGLOSSMAP");
            var prefabMeshes=p.rockPrefab.GetComponentsInChildren<MeshFilter>(true).Select(f=>f.sharedMesh).ToArray();
            Check(prefabMeshes.Length>0&&prefabMeshes.All(m=>m&&m.vertexCount>100),"nonprimitive original scan geometry");
            var root=new GameObject("Crossroads source visual test at actual offset");root.transform.position=new Vector3(800,0,0);
            Material stone=null;GameObject cameraObject=null;
            try
            {
                RealmRegionArt.Build(root.transform,p,RealmRegionArt.Crossroads);
                var rocks=Named(root,"Natural wayside rock ");
                Check(rocks.Length==6&&Named(root,"Green wayside stone").Length==0,"six distinct actual rocks, no sphere placeholders");
                foreach(int side in new[]{-1,1})for(int j=0;j<3;j++)
                {
                    var rock=rocks.Single(o=>o.name=="Natural wayside rock "+side+"/"+j);
                    var pos=rock.transform.position;float h=j==0?.62f:j==1?.74f:.57f;
                    Check(Vector3.Distance(pos,new Vector3(800+side*(18+j*1.7f),0,-1.5f+j*.52f))<.002f,"preserved sites");
                    Check(rock.GetComponentsInChildren<Collider>(true).Length==0,"cosmetic only");
                    var filters=rock.GetComponentsInChildren<MeshFilter>(true);
                    Check(filters.Length>0&&filters.All(f=>prefabMeshes.Contains(f.sharedMesh)),"uses shared imported rock mesh");
                    var rr=rock.GetComponentsInChildren<Renderer>(true);
                    Check(rr.Length>0&&rr.All(r=>r.enabled&&!r.forceRenderingOff&&ValidBounds(r.bounds)),"active correct scene visibility");
                    var b=rr[0].bounds;foreach(var r in rr)b.Encapsulate(r.bounds);
                    Check(Mathf.Abs(b.size.y-h)<.03f&&Mathf.Abs(b.min.y)<.03f,"grounded varied rock scale");
                    Check(b.min.x>=776.01f&&b.max.x<=823.99f&&Mathf.Min(Mathf.Abs(b.min.x-800),Mathf.Abs(b.max.x-800))>16,"intact avenues/boundary");
                    foreach(var r in rr)foreach(var m in r.sharedMaterials)
                    {
                        if(!stone)stone=m;
                        Check(m&&m==stone&&m!=p.rockScan&&m.shader==p.rockScan.shader&&Mathf.Abs(m.GetFloat("_Smoothness")-.22f)<.001f&&Mathf.Abs(m.GetFloat("_Metallic"))<.001f,"one scoped matte nonmetal material");
                        Check(!m.GetTexture("_MetallicGlossMap")&&!m.IsKeywordEnabled("_METALLICSPECGLOSSMAP"),"no unwanted glossy map");
                        Check(m.GetTexture("_BaseMap")==p.rockScan.GetTexture("_BaseMap")&&m.GetTexture("_BumpMap")==p.rockScan.GetTexture("_BumpMap")&&m.GetTexture("_OcclusionMap")==p.rockScan.GetTexture("_OcclusionMap"),"original stone detail maps preserved");
                    }
                }
                Check(Mathf.Abs(p.rockScan.GetFloat("_Smoothness")-oldSmoothness)<.001f&&p.rockScan.GetTexture("_MetallicGlossMap")==oldMap&&p.rockScan.IsKeywordEnabled("_METALLICSPECGLOSSMAP")==oldKeyword,"shared palette unchanged");
                // Test the originally reported missing camps at their real
                // world offset: CPU-side mesh/material/bounds and the actual
                // first-person camera frustum. This does not claim that a
                // particular on-phone graphics driver drew those pixels.
                var camps=Named(root,"Neutral recruitment camp");
                Check(camps.Length==4,"four real recruitment camps");
                cameraObject=new GameObject("Crossroads first-person view probe");
                var eye=cameraObject.AddComponent<Camera>();eye.enabled=false;eye.nearClipPlane=.055f;eye.farClipPlane=150;eye.fieldOfView=73;eye.aspect=844f/390;
                foreach(var camp in camps)
                {
                    var rs=camp.GetComponentsInChildren<MeshRenderer>(true);
                    Check(rs.Length>6&&rs.All(r=>r.enabled&&!r.forceRenderingOff&&r.gameObject.activeInHierarchy&&ValidBounds(r.bounds)&&r.sharedMaterials.All(m=>m&&m.renderQueue<=2500)),"opaque camp geometry visible on CPU");
                    Check(rs.All(r=>{var f=r.GetComponent<MeshFilter>();return f&&f.sharedMesh&&f.sharedMesh.vertexCount>2;}),"camp real meshes exist");
                    eye.transform.position=new Vector3(800,1.58f,camp.transform.position.z);
                    eye.transform.rotation=Quaternion.LookRotation(camp.transform.position+Vector3.up*1.2f-eye.transform.position,Vector3.up);
                    var planes=GeometryUtility.CalculateFrustumPlanes(eye);
                    Check(rs.Count(r=>GeometryUtility.TestPlanesAABB(planes,r.bounds))>6,"camp intersects first-person frustum at X800");
                    Check(rs.Any(r=>r.shadowCastingMode==ShadowCastingMode.On),"camp has opaque shadow casters");
                }
                Debug.Log("Crossroads native CPU scene smoke: six imported matte rocks and four visible real camps at X800");
            }
            finally
            {
                if(cameraObject)UnityEngine.Object.DestroyImmediate(cameraObject);
                UnityEngine.Object.DestroyImmediate(root);
                if(stone)UnityEngine.Object.DestroyImmediate(stone);
            }
        }
    }
}
