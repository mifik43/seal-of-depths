using UnityEngine;
using System;
namespace SealUnity.Editor
{
    public static class RealmAtlasSmoke
    {
        static void Check(bool good,string message){if(!good)throw new InvalidOperationException("Native atlas smoke: "+message);}
        public static void Verify()
        {
            foreach(var dim in new[]{new Vector2(320,568),new Vector2(390,844),new Vector2(844,390),new Vector2(2048,942),new Vector2(640,360),new Vector2(360,640),new Vector2(320,180),new Vector2(760,342),new Vector2(540,510)}){
                float scale=DemoHud.LayoutScale(dim.x,dim.y,true),w=dim.x/scale,h=dim.y/scale;var l=new RealmAtlasLayout(w,h,scale);
                var buttons=new[]{l.Close,l.Mode,l.Minus,l.Plus,l.Center};var actions=new[]{HudAction.Map,HudAction.AtlasMode,HudAction.AtlasZoomOut,HudAction.AtlasZoomIn,HudAction.AtlasCenter};
                for(int i=0;i<buttons.Length;i++){var r=buttons[i];Check(r.width*scale>=43.99f&&r.height*scale>=43.99f&&r.xMin>=0&&r.yMin>=0&&r.xMax<=w&&r.yMax<=h&&!r.Overlaps(l.Canvas),"safe physical target");Check(l.Hit(r.center)==actions[i],"matching hit and painted control");for(int j=0;j<i;j++)Check(!r.Overlaps(buttons[j]),"no control overlap");}
                Check(l.Canvas.width>100&&l.Canvas.height*scale>50&&l.Hit(l.Canvas.center)==HudAction.Blocked,"pan surface consumes gameplay input");
                var v=new RealmAtlasView(RealmAtlasData.ProvinceDomain);Vector2 point=new Vector2(900,113),screen=v.Project(l.Canvas,point);Check(Vector2.Distance(v.Unproject(l.Canvas,screen),point)<.001f,"north-up world round trip");
                v.ZoomAt(l.Canvas,l.Canvas.center,4);var anchor=l.Canvas.center+new Vector2(15,0);var before=v.Unproject(l.Canvas,anchor);v.ZoomAt(l.Canvas,anchor,1.3f);Check(Vector2.Distance(v.Unproject(l.Canvas,anchor),before)<.002f,"zoom anchored at pointer");
                v.Pan(l.Canvas,new Vector2(100000,-100000));var box=v.ScreenRect(l.Canvas);Check((box.width<l.Canvas.width?Mathf.Abs(box.center.x-l.Canvas.center.x)<.02f:box.xMin<=l.Canvas.xMin+.02f&&box.xMax>=l.Canvas.xMax-.02f)&&(box.height<l.Canvas.height?Mathf.Abs(box.center.y-l.Canvas.center.y)<.02f:box.yMin<=l.Canvas.yMin+.02f&&box.yMax>=l.Canvas.yMax-.02f),"pan stays in real bounds");
            }
            foreach(var node in RealmAtlasData.Nodes){Check(RealmAtlasData.TryNode(node.Area,out var found)&&found.Point==node.Point&&RealmAtlasData.WideRealmsDomain.Contains(RealmAtlasData.Point(node,true)),"node exact area mapping in both orientations");if(node.Realm>=0&&node.Kind==RealmAtlasKind.Dungeon){int bit=1<<node.Realm;Check(RealmAtlasData.Status(node,DemoArea.Crossroads,true,0,0,0,false,false,false,false,false)==RealmAtlasStatus.Locked,"dungeon remains locked without order");Check(RealmAtlasData.Status(node,DemoArea.Crossroads,true,bit,0,0,false,false,false,false,false)==RealmAtlasStatus.Available,"real order state shown");Check(RealmAtlasData.Status(node,DemoArea.Crossroads,true,bit,bit,0,false,false,false,false,false)==RealmAtlasStatus.Complete,"actual fragment state");}}
            Check(!RealmAtlasData.LocalAllowed(DemoArea.Ruins)&&!RealmAtlasData.LocalAllowed(DemoArea.Vault)&&!RealmAtlasData.LocalAllowed(DemoArea.WaterDungeon),"no undiscovered dungeon plan");
            var pixels=RealmAtlasRaster.Bake(RealmAtlasMode.Province,DemoArea.EarthWildlands,Kingdom.Earth,out int pw,out int ph);Check(pixels.Length==pw*ph&&pw==832&&ph==256,"actual mobile topography budget");
            // Texture row zero corresponds to southern world coordinates,
            // exactly the same inverse projection used by the hero marker.
            var wide=RealmAtlasRaster.Bake(RealmAtlasMode.Realms,DemoArea.SkyCapital,Kingdom.Sky,out int rw,out int rh,true);Check(wide.Length==rw*rh&&rw==960&&rh==320,"wide atlas raster budget");
            var road=RealmAtlasRaster.ProvincePixel(1000,0);var field=RealmAtlasRaster.ProvincePixel(1000,30);Check(road.r==224&&road.g==184&&(road.r!=field.r||road.g!=field.g||road.b!=field.b),"real centreline visible");
            var host=new GameObject("Native map touch probe");host.SetActive(false);var game=host.AddComponent<DemoBootstrap>();var atlas=new RealmWorldMap();
            try{
                atlas.Open(game);var safe=new Rect(0,0,844,390);float scale=DemoHud.LayoutScale(safe.width,safe.height,true);var l=new RealmAtlasLayout(safe.width/scale,safe.height/scale,scale);
                Touch T(int id,Vector2 logical,TouchPhase phase)=>new Touch{fingerId=id,position=new Vector2(logical.x*scale,safe.yMax-logical.y*scale),phase=phase};
                atlas.TouchFrame(Array.Empty<Touch>(),safe,scale,l);atlas.Zoom(l,5);var f=atlas.View.Focus;var c=l.Canvas.center;
                atlas.TouchFrame(new[]{T(1,c,TouchPhase.Began)},safe,scale,l);atlas.TouchFrame(new[]{T(1,c+new Vector2(35,0),TouchPhase.Moved)},safe,scale,l);
                Check(Vector2.Distance(f,atlas.View.Focus)>1,"single-finger actual atlas pan");
                atlas.TouchFrame(Array.Empty<Touch>(),safe,scale,l);float z=atlas.View.Zoom;
                atlas.TouchFrame(new[]{T(2,c-new Vector2(40,0),TouchPhase.Began),T(3,c+new Vector2(40,0),TouchPhase.Began)},safe,scale,l);
                atlas.TouchFrame(new[]{T(2,c-new Vector2(70,0),TouchPhase.Moved),T(3,c+new Vector2(70,0),TouchPhase.Moved)},safe,scale,l);
                Check(atlas.View.Zoom>z*1.5f,"two-finger actual atlas zoom");
                atlas.ResetContacts();var hold=atlas.View.Focus;atlas.TouchFrame(new[]{T(2,c,TouchPhase.Moved)},safe,scale,l);Check(atlas.View.Focus==hold,"stale finger ignored after reset");
            }finally{atlas.Dispose();UnityEngine.Object.DestroyImmediate(host);}
            Debug.Log("Native atlas smoke: safe 44px controls, world coordinates, actual touch pan/pinch, real scene route permissions and topographic raster.");
        }
    }
}
