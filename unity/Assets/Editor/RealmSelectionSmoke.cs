using System;
using UnityEngine;
namespace SealUnity
{
    // These are UI illustrations; preserve source aspect and alpha, avoid mip
    // memory on phones. Source files are generated before Unity import.
    sealed class RealmSelectionPlateImporter : UnityEditor.AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/Resources/Textures/realm_select_",StringComparison.Ordinal)||!assetPath.EndsWith(".png",StringComparison.Ordinal))return;
            var t=(UnityEditor.TextureImporter)assetImporter;
            t.textureType=UnityEditor.TextureImporterType.Default;
            t.npotScale=UnityEditor.TextureImporterNPOTScale.None;
            t.maxTextureSize=512;t.mipmapEnabled=false;t.alphaIsTransparency=true;t.sRGBTexture=true;t.isReadable=false;
        }
    }
    public static class RealmSelectionSmoke
    {
        public static void Verify()
        {
            foreach(var d in new[]{new Vector2(844,390),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640),new Vector2(640,360),new Vector2(320,180),new Vector2(320,568),new Vector2(942,2048),new Vector2(770,340)}){
                float scale=DemoHud.LayoutScale(d.x,d.y,true);var l=new RealmSelectionLayout(d.x/scale,d.y/scale,scale);
                var targets=new[]{l.Card(0),l.Card(1),l.Card(2),l.Card(3),l.Menu,l.Back,l.Next};
                for(int i=0;i<targets.Length;i++){
                    var r=targets[i];if(r.width*scale<43.99f||r.height*scale<43.99f||r.xMin<0||r.yMin<0||r.xMax>l.Width+.01f||r.yMax>l.Height+.01f)
                        throw new InvalidOperationException("Realm selection target too small or out of safe area "+d);
                    for(int j=0;j<i;j++)if(r.Overlaps(targets[j]))throw new InvalidOperationException("Realm selection target overlap");
                }
                for(int i=0;i<4;i++){
                    Rect c=l.Card(i),name=l.Name(i),capital=l.Capital(i);
                    if(name.Overlaps(capital)||name.yMin<c.yMin-.01f||capital.yMax>c.yMax+.01f)throw new InvalidOperationException("Realm title overlaps card");
                    if(l.ShowRoles&&(l.Roles(i).Overlaps(capital)||l.Roles(i).yMax>c.yMax+.01f))throw new InvalidOperationException("Origin roles overlap card");
                    if(!l.Compact&&(l.Art(i).Overlaps(name)||l.Art(i).height<=0||c.Overlaps(l.Details)))throw new InvalidOperationException("Realm miniature overlaps description");
                }
            }
            var paper=RealmSelectionArt.Parchment();if(!paper||paper.width!=256||paper.height!=256)throw new InvalidOperationException("Missing parchment illustration");
            for(int i=0;i<4;i++){
                var k=(Kingdom)i;var plate=RealmSelectionArt.Plate(k);
                if(!plate||plate.width!=480||plate.height!=320)throw new InvalidOperationException("Missing/generated realm illustration: "+k);
                for(int j=0;j<7;j++){
                    var c=(RealmClass)j;
                    if(RealmSelectionLayout.NativeClasses(k).Contains(RealmRules.ClassName(c))!=RealmRules.Native(k,c))throw new InvalidOperationException("Origin class hint diverged");
                    if(RealmRules.Bonus(k,c)!=(RealmRules.Native(k,c)?10:0))throw new InvalidOperationException("Origin bonus diverged");
                }
            }
            Debug.Log("Native realm selection smoke: original generated 480×320 capital plates, 9 safe-area target layouts, actual origin/class rules.");
        }
    }
}
