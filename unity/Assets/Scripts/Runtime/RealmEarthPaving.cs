using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity
{
    // One original texture-only surface on the already approved Earth city.
    // The alpha-packed roughness, not a copied photographic tint, is used.
    public static class RealmEarthPaving
    {
        public const string MaterialName="Earth original imperial granite paving";
        public const string ResourcePrefix="Textures/earth_imperial_paving_";
        public const float ExistingUvPerMetre=.45f,TileWidth=2.68f,TileLength=3f;
        public static Vector2 MaterialScale=>new Vector2(1f/(ExistingUvPerMetre*TileWidth),1f/(ExistingUvPerMetre*TileLength));
        static Material material;
        static readonly Dictionary<float,Mesh> bridgeMeshes=new Dictionary<float,Mesh>(4);
        public static bool TryGet(DemoPalette palette,out Material result){
            result=material;if(result)return true;
            if(!palette||!palette.cobble||!palette.cobble.shader||palette.cobble.shader.name!="Universal Render Pipeline/Lit")return false;
            var albedo=Resources.Load<Texture2D>(ResourcePrefix+"albedo");
            var normal=Resources.Load<Texture2D>(ResourcePrefix+"normal");
            var metal=Resources.Load<Texture2D>(ResourcePrefix+"metal");
            bool Valid(Texture2D t)=>t&&t.width==1024&&t.height==1024;
            if(!Valid(albedo)||!Valid(normal)||!Valid(metal))return false;
            material=new Material(palette.cobble.shader){name=MaterialName,enableInstancing=true};
            material.SetColor("_BaseColor",Color.white);material.SetTexture("_BaseMap",albedo);
            material.SetTextureScale("_BaseMap",MaterialScale);
            material.SetTexture("_BumpMap",normal);material.SetFloat("_BumpScale",1f);material.EnableKeyword("_NORMALMAP");
            material.SetTexture("_MetallicGlossMap",metal);material.SetFloat("_Metallic",0f);material.SetFloat("_Smoothness",1f);material.EnableKeyword("_METALLICSPECGLOSSMAP");
            result=material;return true;
        }
        // Keep the new road material calibrated on the same legacy UV scale.
        // On the four existing box render meshes only, replace stretched
        // unit-cube UVs with real capital-local metres (top matches streets).
        // BoxCollider, primitive vertices/indices/normals and transform unchanged.
        public static Vector2 BridgeUv(Vector3 localMetres,Vector3 normal){
            if(Mathf.Abs(normal.y)>.5f)return new Vector2(localMetres.x*ExistingUvPerMetre,localMetres.z*ExistingUvPerMetre);
            if(Mathf.Abs(normal.x)>.5f)return new Vector2(localMetres.z*ExistingUvPerMetre,localMetres.y*ExistingUvPerMetre);
            return new Vector2(localMetres.x*ExistingUvPerMetre,localMetres.y*ExistingUvPerMetre);
        }
        public static bool TryApplyBridge(GameObject deck,Material paving){
            if(!deck||!paving)return false;
            var mf=deck.GetComponent<MeshFilter>();var rr=deck.GetComponent<Renderer>();
            if(!mf||!mf.sharedMesh||!rr||!deck.GetComponent<BoxCollider>())return false;
            float x=deck.transform.localPosition.x;
            if(bridgeMeshes.TryGetValue(x,out var existing)&&existing){mf.sharedMesh=existing;rr.sharedMaterial=paving;return true;}
            Mesh copy=null;
            try{
                Mesh source=mf.sharedMesh;
                var vertices=source.vertices;var normals=source.normals;
                if(vertices.Length!=24||normals.Length!=24||source.subMeshCount!=1||source.GetIndexCount(0)!=36)return false;
                var uv=new Vector2[vertices.Length];
                for(int i=0;i<vertices.Length;i++){
                    var local=deck.transform.localPosition+Vector3.Scale(vertices[i],deck.transform.localScale);
                    uv[i]=BridgeUv(local,normals[i]);
                }
                copy=UnityEngine.Object.Instantiate(source);copy.name="Earth street-metre UV bridge deck";copy.uv=uv;copy.RecalculateTangents();
                bridgeMeshes[x]=copy;mf.sharedMesh=copy;rr.sharedMaterial=paving;return true;
            }catch(Exception e){
                if(copy){if(Application.isPlaying)UnityEngine.Object.Destroy(copy);else UnityEngine.Object.DestroyImmediate(copy);}
                Debug.LogWarning("Original paved bridge material unavailable; previous solid deck retained. "+e.Message);return false;
            }
        }
    }
}
