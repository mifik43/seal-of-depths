using UnityEngine;
using System;
namespace SealUnity.Editor
{
    public static class RealmInventorySmoke
    {
        static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException("Inventory smoke: "+s);}
        static bool Inside(Rect outer,Rect r)=>r.width>0&&r.height>0&&r.xMin>=outer.xMin-.01f&&r.yMin>=outer.yMin-.01f&&r.xMax<=outer.xMax+.01f&&r.yMax<=outer.yMax+.01f;
        public static void VerifyLayout(float w,float h,float scale)
        {
            var l=new RealmInventoryLayout(w,h,scale);var safe=new Rect(0,0,w,h);
            foreach(var r in new[]{l.Header,l.Close,l.Filters,l.Grid,l.Hero,l.Detail,l.Pager,l.Model,l.Stats,l.Slots,l.Equip,l.Prev,l.Next,l.RotateLeft,l.RotateRight})Check(Inside(safe,r),"safe rectangle");
            Check(!l.Header.Overlaps(l.Close)&&!l.Filters.Overlaps(l.Header)&&!l.Filters.Overlaps(l.Close)&&!l.Filters.Overlaps(l.Grid)&&!l.Filters.Overlaps(l.Hero),"header/filter overlap");
            Check(!l.Grid.Overlaps(l.Hero)&&!l.Hero.Overlaps(l.Detail)&&!l.Grid.Overlaps(l.Detail)&&!l.Grid.Overlaps(l.Pager)&&!l.Detail.Overlaps(l.Pager),"panel overlap");
            Check(!l.Model.Overlaps(l.Stats)&&!l.Model.Overlaps(l.Slots)&&!l.Stats.Overlaps(l.Slots),"paper-doll panel overlap");
            Check(l.Stats.height/9+.01f>=l.StatFont,"all nine stats rows fit their chosen font");
            Check(Inside(l.Model,l.RotateLeft)&&Inside(l.Model,l.RotateRight)&&!l.RotateLeft.Overlaps(l.RotateRight),"rotation controls inside model");
            Check(Inside(l.Pager,l.Prev)&&Inside(l.Pager,l.Next)&&Inside(l.Pager,l.PagerInfo)&&!l.Prev.Overlaps(l.Next)&&!l.Next.Overlaps(l.PagerInfo),"pager control geometry");
            Check(Inside(l.Detail,l.Equip)&&Inside(l.Detail,l.ItemIcon)&&Inside(l.Detail,l.ItemName)&&Inside(l.Detail,l.ItemEffect)&&Inside(l.Detail,l.ItemCondition)&&!l.ItemName.Overlaps(l.ItemEffect)&&!l.ItemEffect.Overlaps(l.ItemCondition)&&!l.ItemCondition.Overlaps(l.Equip),"item comparison and condition visible");
            foreach(var r in new[]{l.Close,l.Equip,l.Prev,l.Next,l.RotateLeft,l.RotateRight})Check(r.width*scale>=39.99f&&r.height*scale>=39.99f,"physical tap size");
            for(int i=0;i<6;i++){var r=l.Filter(i);Check(Inside(l.Filters,r)&&r.width*scale>=39.99f&&r.height*scale>=39.99f,"filter touch area");for(int j=0;j<i;j++)Check(!r.Overlaps(l.Filter(j)),"filter overlap");}
            for(int i=0;i<l.PerPage;i++){var r=l.Cell(i);Check(r.width*scale>=38&&Inside(l.Grid,r)&&Inside(r,l.CellLabel(r))&&Inside(r,l.CellArt(r))&&Inside(r,l.CellCount(r))&&!l.CellArt(r).Overlaps(l.CellLabel(r)),"touch target cell and art/label");for(int j=0;j<i;j++)Check(!r.Overlaps(l.Cell(j)),"cell overlap");}
            for(int i=0;i<3;i++){var r=l.Slot(i);Check(Inside(l.Slots,r)&&r.width*scale>=39.99f&&r.height*scale>=39.99f,"equipment physical tap size");}
        }
        public static void Verify()
        {
            RealmHeldWeaponSmoke.Verify();
            foreach(var dims in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640),new Vector2(320,568),new Vector2(344,786),new Vector2(760,352),new Vector2(400,400),new Vector2(1920,1080)}){float scale=DemoHud.LayoutScale(dims.x,dims.y,true);VerifyLayout(dims.x/scale,dims.y/scale,scale);}
            var painted=new Rect(0,0,390,844);
            Check(RealmInventoryLayout.TapMapMatches(painted,painted,true)&&!RealmInventoryLayout.TapMapMatches(painted,painted,false)&&!RealmInventoryLayout.TapMapMatches(painted,new Rect(0,0,844,390),true)&&!RealmInventoryLayout.TapMapMatches(painted,new Rect(24,0,366,844),true),"stale orientation/notch or unopened touch map rejected");
            // Inventory, trade, craft and title menu all consume the same
            // map policy. A callback captured before repaint must not replay.
            var hits=new System.Collections.Generic.List<System.Collections.Generic.KeyValuePair<Rect,Action>>();
            bool ready=true;int calls=0;
            hits.Add(new System.Collections.Generic.KeyValuePair<Rect,Action>(new Rect(0,0,50,50),()=>calls++));
            Check(!RealmInventoryLayout.TryConsumeTap(painted,new Rect(0,0,844,390),ref ready,hits,new Vector2(10,10))&&calls==0&&ready,"market/craft/menu stale repaint does not trigger");
            Check(!RealmInventoryLayout.TryConsumeTap(painted,painted,ref ready,hits,new Vector2(55,55))&&calls==0&&ready,"outside tap does not consume map");
            Check(RealmInventoryLayout.TryConsumeTap(painted,painted,ref ready,hits,new Vector2(10,10))&&calls==1&&!ready&&hits.Count==0,"current map dispatch exactly once and invalidate");
            Check(!RealmInventoryLayout.TryConsumeTap(painted,painted,ref ready,hits,new Vector2(10,10))&&calls==1,"consumed map cannot replay callback");
            foreach(var item in RealmEconomy.Catalog.Values){Check(!string.IsNullOrWhiteSpace(RealmInventoryLayout.TileName(item.Id,item.Name)),"caption "+item.Id);var t=Resources.Load<Texture2D>("Textures/ui_item_"+RealmInventoryArt.Key(item.Id));Check(t&&t.width>=64&&t.height>=64,"sprite "+item.Id);}
            // The four original 3D woodworking illustrations travel through
            // the actual inventory Resources path, with no atlas cropping,
            // fallback medal or extra texture allocation. Native size guard.
            var woodIcons=new System.Collections.Generic.HashSet<Texture2D>();
            foreach(var id in new[]{"wood","plank","ship_plank","ship_hull"}){
                Check(RealmInventoryArt.Key(id)==id,"woodwork art id "+id);
                var icon=Resources.Load<Texture2D>("Textures/ui_item_"+RealmInventoryArt.Key(id));
                Check(icon&&icon.width==128&&icon.height==128&&woodIcons.Add(icon),"imported distinct 128px woodworking art "+id);
            }
            // Actual opening entry point. Inactive object avoids DemoBootstrap
            // Awake (world creation), just as a narrow UI/editor test should.
            var root=new GameObject("Inventory native smoke");root.SetActive(false);
            var game=root.AddComponent<DemoBootstrap>();var hud=root.AddComponent<RealmTradeHud>();hud.Game=game;
            try{
                var p=game.Progress;Check(p.Choose(new RealmCharacter(Kingdom.Sky,RealmClass.Archer,new[]{0,5,0,5})),"choose test hero");
                p.GrantMaterials(new System.Collections.Generic.Dictionary<string,int>{{"sword",1},{"steel_sword",1},{"staff",1},{"iron_armor",1},{"boots",1},{"shield",1}});
                hud.ShowInventory();var preview=hud.InventoryPreview;
                Check(hud.Open&&preview!=null&&preview.IsAllocated&&preview.Texture.width==320&&preview.Texture.height==384&&preview.WingsShown==WingKind.Light,"open real preview");
                int serial=preview.BuildSerial;var oldBody=preview.BodyMesh;Check(p.ApplyItem("steel_sword")&&p.ApplyItem("iron_armor"),"apply test gear");hud.RefreshInventoryPreview();
                Check(preview.BuildSerial==serial+1&&preview.WeaponShown=="steel_sword"&&preview.ArmorShown=="iron_armor"&&preview.ModelRenderers>0&&preview.BodyMesh!=oldBody,"equipment changes actual paper doll");
                serial=preview.BuildSerial;hud.RefreshInventoryPreview();Check(preview.BuildSerial==serial,"unchanged avoids rebuilding");
                Check(p.ApplyItem("shield"),"equip shield");hud.RefreshInventoryPreview();Check(preview.ArmorShown=="shield"&&preview.BuildSerial==serial+1,"shield slot visual");
                int atk=RealmInventoryArt.HitPower(p,false);Check(atk>0&&p.EquipmentAttack==10&&p.EquipmentDefense==5,"actual base/equipment stats");
                hud.Close();Check(!hud.Open&&hud.InventoryPreview==null&&!preview.IsAllocated,"close releases RT and studio");
                hud.ShowInventory();var again=hud.InventoryPreview;Check(again!=null&&again.IsAllocated,"reopen fresh RT");hud.ShowLocal("test");Check(hud.InventoryPreview==null&&!again.IsAllocated,"leaving inventory releases RT");
            }finally{hud.Close();UnityEngine.Object.DestroyImmediate(root);}
            Debug.Log("Native inventory smoke: 10 safe-area sizes, all catalog sprites, real open/equip/reopen/close RT lifecycle and actual weapon/armor/wing models.");
        }
    }
}
