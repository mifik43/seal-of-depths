using UnityEngine;
using System;
namespace SealUnity.Editor
{
    public static class RealmInventorySmoke
    {
        static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException("Inventory smoke: "+s);}
        public static void VerifyLayout(float w,float h,float scale)
        {
            var l=new RealmInventoryLayout(w,h);
            foreach(var r in new[]{l.Grid,l.Hero,l.Detail,l.Pager,l.Model,l.Stats,l.Slots,l.Equip})Check(r.width>0&&r.height>0&&r.xMin>=0&&r.yMin>=89&&r.xMax<=w+.01f&&r.yMax<=h+.01f,"safe rectangle");
            Check(!l.Grid.Overlaps(l.Hero)&&!l.Hero.Overlaps(l.Detail)&&!l.Grid.Overlaps(l.Detail)&&!l.Grid.Overlaps(l.Pager),"panel overlap");
            Check(!l.Model.Overlaps(l.Stats)&&!l.Model.Overlaps(l.Slots)&&!l.Stats.Overlaps(l.Slots),"paper-doll panel overlap");
            for(int i=0;i<l.PerPage;i++){var r=l.Cell(i);Check(r.width*scale>=38&&r.xMax<=l.Grid.xMax+.01f&&r.yMax<=l.Grid.yMax+.01f,"touch target cell");for(int j=0;j<i;j++)Check(!r.Overlaps(l.Cell(j)),"cell overlap");}
            for(int i=0;i<3;i++){var r=l.Slot(i);Check(r.xMin>=l.Slots.xMin&&r.xMax<=l.Slots.xMax+.01f,"equipment slot");}
        }
        public static void Verify()
        {
            foreach(var dims in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640),new Vector2(320,568)}){float scale=DemoHud.LayoutScale(dims.x,dims.y,true);VerifyLayout(dims.x/scale,dims.y/scale,scale);}
            foreach(var item in RealmEconomy.Catalog.Values){var t=Resources.Load<Texture2D>("Textures/ui_item_"+RealmInventoryArt.Key(item.Id));Check(t&&t.width>=64&&t.height>=64,"sprite "+item.Id);}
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
            Debug.Log("Native inventory smoke: 6 safe-area sizes, all catalog sprites, real open/equip/reopen/close RT lifecycle and actual weapon/armor/wing models.");
        }
    }
}
