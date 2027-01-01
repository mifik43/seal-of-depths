using UnityEditor;
using UnityEngine;
using System;
using System.IO;
namespace SealUnity.Editor
{
    public sealed class RealmAuthoredHumanImporter:AssetPostprocessor
    {
        const string Root="Assets/Resources/AuthoredHumans";
        const string R2Root="Assets/Resources/Sky0596/AuthoredHumans";
        static bool ConfigureTexture(TextureImporter t,string path)
        {
            bool normal=path.EndsWith("_normal.png",StringComparison.Ordinal);var type=normal?TextureImporterType.NormalMap:TextureImporterType.Default;
            var alpha=normal?TextureImporterAlphaSource.None:TextureImporterAlphaSource.FromInput;bool changed=false;
            if(t.textureType!=type){t.textureType=type;changed=true;}
            if(t.sRGBTexture==normal){t.sRGBTexture=!normal;changed=true;}
            if(t.textureShape!=TextureImporterShape.Texture2D){t.textureShape=TextureImporterShape.Texture2D;changed=true;}
            if(t.alphaSource!=alpha){t.alphaSource=alpha;changed=true;}
            if(t.alphaIsTransparency==normal){t.alphaIsTransparency=!normal;changed=true;}
            if(t.npotScale!=TextureImporterNPOTScale.None){t.npotScale=TextureImporterNPOTScale.None;changed=true;}
            if(t.maxTextureSize!=2048){t.maxTextureSize=2048;changed=true;}
            if(!t.mipmapEnabled){t.mipmapEnabled=true;changed=true;}
            if(t.wrapMode!=TextureWrapMode.Repeat){t.wrapMode=TextureWrapMode.Repeat;changed=true;}
            if(t.filterMode!=FilterMode.Trilinear){t.filterMode=FilterMode.Trilinear;changed=true;}
            if(t.anisoLevel!=4){t.anisoLevel=4;changed=true;}
            if(t.textureCompression!=TextureImporterCompression.CompressedHQ){t.textureCompression=TextureImporterCompression.CompressedHQ;changed=true;}
            var android=t.GetPlatformTextureSettings("Android");
            if(!android.overridden||android.maxTextureSize!=2048||android.format!=TextureImporterFormat.ASTC_6x6||android.textureCompression!=TextureImporterCompression.CompressedHQ){
                android.name="Android";android.overridden=true;android.maxTextureSize=2048;android.format=TextureImporterFormat.ASTC_6x6;android.textureCompression=TextureImporterCompression.CompressedHQ;t.SetPlatformTextureSettings(android);changed=true;
            }
            return changed;
        }
        void OnPreprocessTexture()
        {
            if(assetPath.StartsWith(Root+"/",StringComparison.Ordinal)||assetPath.StartsWith(R2Root+"/",StringComparison.Ordinal))ConfigureTexture((TextureImporter)assetImporter,assetPath);
        }
        // Review-only R2 assets must receive the same importer settings, even after initial import.
        public static void ConfigureR2()
        {
            foreach(var path in Directory.GetFiles(R2Root,"*.png")){
                string asset=path.Replace('\\','/');var t=AssetImporter.GetAtPath(asset)as TextureImporter;
                if(t==null)throw new InvalidOperationException("Missing R2 authored human TextureImporter: "+asset);
                if(ConfigureTexture(t,asset))AssetDatabase.WriteImportSettingsIfDirty(asset);
                AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);
            }
        }
        // Initial import can precede script compilation in a clean checkout.
        // Enforce the identical settings explicitly before native asset smoke.
        public static void Configure()
        {
            foreach(var path in Directory.GetFiles(Root,"*.png")){
                string asset=path.Replace('\\','/');var t=AssetImporter.GetAtPath(asset)as TextureImporter;
                if(t==null)throw new InvalidOperationException("Missing authored human TextureImporter: "+asset);
                if(ConfigureTexture(t,asset)){AssetDatabase.WriteImportSettingsIfDirty(asset);AssetDatabase.ImportAsset(asset,ImportAssetOptions.ForceUpdate|ImportAssetOptions.ForceSynchronousImport);}
            }
        }
    }
}
