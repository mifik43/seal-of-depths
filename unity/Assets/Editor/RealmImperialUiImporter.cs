using UnityEditor;
using UnityEngine;
namespace SealUnity.Editor
{
    // Dedicated PNG-only settings; no global texture import changes.
    public sealed class RealmImperialUiImporter : AssetPostprocessor
    {
        const string Folder="Assets/Resources/ImperialUI/";
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith(Folder,System.StringComparison.Ordinal)||!assetPath.EndsWith(".png",System.StringComparison.OrdinalIgnoreCase))return;
            var t=(TextureImporter)assetImporter;
            t.textureType=TextureImporterType.Default;
            t.sRGBTexture=true;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;
            t.npotScale=TextureImporterNPOTScale.None;t.maxTextureSize=512;t.mipmapEnabled=false;
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.textureCompression=TextureImporterCompression.Uncompressed;
            var a=t.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;
            a.maxTextureSize=512;a.format=TextureImporterFormat.RGBA32;t.SetPlatformTextureSettings(a);
        }
    }
}
