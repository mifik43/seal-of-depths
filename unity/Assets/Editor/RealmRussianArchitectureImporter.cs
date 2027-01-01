using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace SealUnity.Editor
{
    // Match the existing native architecture asset route, with retained
    // metre/front marker transforms and original explicit mesh normals.
    public sealed class RealmRussianArchitectureImporter:AssetPostprocessor
    {
        static bool ModelPath(string p)=>p.StartsWith("Assets/Resources/Models/ru_",StringComparison.Ordinal)&&p.EndsWith(".fbx",StringComparison.Ordinal);
        static bool TexturePath(string p)=>p.StartsWith("Assets/Resources/Textures/ru_albedo_",StringComparison.Ordinal)&&p.EndsWith(".png",StringComparison.Ordinal);
        static bool SetModel(ModelImporter m)
        {
            bool changed=false;
            if(m.materialImportMode!=ModelImporterMaterialImportMode.None){m.materialImportMode=ModelImporterMaterialImportMode.None;changed=true;}
            if(m.importNormals!=ModelImporterNormals.Import){m.importNormals=ModelImporterNormals.Import;changed=true;}
            if(m.importTangents!=ModelImporterTangents.CalculateMikk){m.importTangents=ModelImporterTangents.CalculateMikk;changed=true;}
            if(m.animationType!=ModelImporterAnimationType.None){m.animationType=ModelImporterAnimationType.None;changed=true;}
            if(m.importAnimation){m.importAnimation=false;changed=true;}
            if(m.optimizeGameObjects){m.optimizeGameObjects=false;changed=true;}
            if(m.importBlendShapes){m.importBlendShapes=false;changed=true;}
            if(m.addCollider){m.addCollider=false;changed=true;}
            if(!m.preserveHierarchy){m.preserveHierarchy=true;changed=true;}
            if(m.meshCompression!=ModelImporterMeshCompression.Off){m.meshCompression=ModelImporterMeshCompression.Off;changed=true;}
            // The close merchant-bay ivory mesh exceeds 65,535 imported vertices
            // after normal/UV seams. Keep its one authored material group intact.
            // Unity 6 Android uses GLES3/Vulkan, both support 32-bit mesh indices.
            if(m.assetPath=="Assets/Resources/Models/ru_merchantbay_0.fbx"&&m.indexFormat!=ModelImporterIndexFormat.UInt32){
                m.indexFormat=ModelImporterIndexFormat.UInt32;changed=true;
            }
            if(m.globalScale!=1f){m.globalScale=1f;changed=true;}
            return changed;
        }
        static bool SetTexture(TextureImporter t)
        {
            bool changed=false;
            // Keep the sole original 512×1024 far-palace atlas intact.
            // Every previously shipped map retains its existing 512 cap.
            int maxSize=t.assetPath.EndsWith("/ru_albedo_c51d041d6a2309.png",StringComparison.Ordinal)?1024:512;
            if(t.textureType!=TextureImporterType.Default){t.textureType=TextureImporterType.Default;changed=true;}
            if(!t.sRGBTexture){t.sRGBTexture=true;changed=true;}
            if(t.textureShape!=TextureImporterShape.Texture2D){t.textureShape=TextureImporterShape.Texture2D;changed=true;}
            if(t.wrapMode!=TextureWrapMode.Repeat){t.wrapMode=TextureWrapMode.Repeat;changed=true;}
            if(t.filterMode!=FilterMode.Trilinear){t.filterMode=FilterMode.Trilinear;changed=true;}
            if(t.maxTextureSize!=maxSize){t.maxTextureSize=maxSize;changed=true;}
            if(!t.mipmapEnabled){t.mipmapEnabled=true;changed=true;}
            if(t.anisoLevel!=4){t.anisoLevel=4;changed=true;}
            if(t.textureCompression!=TextureImporterCompression.CompressedHQ){t.textureCompression=TextureImporterCompression.CompressedHQ;changed=true;}
            var a=t.GetPlatformTextureSettings("Android");
            if(!a.overridden||a.maxTextureSize!=maxSize||a.format!=TextureImporterFormat.ASTC_6x6){
                a.name="Android";a.overridden=true;a.maxTextureSize=maxSize;a.format=TextureImporterFormat.ASTC_6x6;a.textureCompression=TextureImporterCompression.CompressedHQ;t.SetPlatformTextureSettings(a);changed=true;
            }
            return changed;
        }
        void OnPreprocessModel(){if(ModelPath(assetPath))SetModel((ModelImporter)assetImporter);}
        void OnPreprocessTexture(){if(TexturePath(assetPath))SetTexture((TextureImporter)assetImporter);}
        public static void Configure()
        {
            // First import in a clean checkout may precede script compilation.
            // Reapply exactly once after the ordinary project importer.
            foreach(var path in Directory.GetFiles("Assets/Resources/Models","ru_*.fbx")){
                string p=path.Replace('\\','/');var m=AssetImporter.GetAtPath(p)as ModelImporter;
                if(m==null)throw new InvalidOperationException("Missing Russian native ModelImporter "+p);
                if(SetModel(m)){AssetDatabase.WriteImportSettingsIfDirty(p);AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);}
            }
            foreach(var path in Directory.GetFiles("Assets/Resources/Textures","ru_albedo_*.png")){
                string p=path.Replace('\\','/');var t=AssetImporter.GetAtPath(p)as TextureImporter;
                if(t==null)throw new InvalidOperationException("Missing Russian native TextureImporter "+p);
                if(SetTexture(t)){AssetDatabase.WriteImportSettingsIfDirty(p);AssetDatabase.ImportAsset(p,ImportAssetOptions.ForceSynchronousImport|ImportAssetOptions.ForceUpdate);}
            }
        }
    }
}
