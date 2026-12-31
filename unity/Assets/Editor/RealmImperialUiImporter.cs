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
            ConfigureTexture((TextureImporter)assetImporter);
        }
        // Also invoked explicitly by GenerateDemo after the final pipeline
        // refresh: a first clean import can precede this postprocessor.
        internal static void ConfigureTexture(TextureImporter t)
        {
            t.textureType=TextureImporterType.Default;
            t.textureShape=TextureImporterShape.Texture2D;
            t.sRGBTexture=true;t.alphaSource=TextureImporterAlphaSource.FromInput;t.alphaIsTransparency=true;
            t.npotScale=TextureImporterNPOTScale.None;t.maxTextureSize=512;t.mipmapEnabled=false;
            t.streamingMipmaps=false;t.isReadable=false;
            t.wrapMode=TextureWrapMode.Clamp;t.filterMode=FilterMode.Bilinear;t.textureCompression=TextureImporterCompression.Uncompressed;
            var defaults=t.GetDefaultPlatformTextureSettings();
            defaults.maxTextureSize=512;defaults.format=TextureImporterFormat.RGBA32;
            defaults.textureCompression=TextureImporterCompression.Uncompressed;
            t.SetPlatformTextureSettings(defaults);
            var a=t.GetPlatformTextureSettings("Android");a.name="Android";a.overridden=true;
            a.maxTextureSize=512;a.format=TextureImporterFormat.RGBA32;
            a.textureCompression=TextureImporterCompression.Uncompressed;a.allowsAlphaSplitting=false;
            t.SetPlatformTextureSettings(a);
        }
    }
}
