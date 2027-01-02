using UnityEngine;
using System;
using System.Reflection;

namespace SealUnity.Editor
{
    public static class RealmMenuSmoke
    {
        static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException("Native menu smoke: "+s);}
        static void Set(object obj,string name,object value)=>obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(obj,value);
        static void Field(object obj,string name,object value)=>obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).SetValue(obj,value);
        static object Get(object obj,string name)=>obj.GetType().GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(obj);
        static void Call(object obj,string name,params object[] args)=>obj.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(obj,args);
        static void Prepare(RealmMainMenu menu,DemoHud hud)
        {
            // No Show()/Refresh() here: native edit-mode smoke never reads or
            // writes a real player slot. Host tests exercise Show/save rules.
            hud.ClosePanels();Field(hud,"profileTransitionFrame",-1);Field(hud,"mapTransitionFrame",-1);
            Set(menu,"Open",true);Field(menu,"page",0);Field(menu,"menuTapAfter",-1f);Time.timeScale=0;
        }
        public static void Verify()
        {
            Check(RealmImperialUiArt.AssetsReady(),"actual imported original UI textures and serif font");
            foreach(var dims in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(568,320),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640),new Vector2(320,568),new Vector2(344,786),new Vector2(400,400)}){
                float scale=DemoHud.LayoutScale(dims.x,dims.y,true);var l=new RealmMenuLayout(dims.x/scale,dims.y/scale,scale);
                Check(l.Screen.Contains(l.Drawer)&&l.Drawer.X>=l.Screen.W*.25f,"right panel preserves visible world");
                for(int i=0;i<RealmMenuLayout.ShortcutCount;i++){var r=l.Shortcut(i);Check(l.DrawerGrid.Contains(r)&&r.W*scale>=43.99f&&r.H*scale>=43.99f,"all visible actions meet 44px");for(int j=0;j<i;j++)Check(!r.Overlaps(l.Shortcut(j)),"no overlap");}
                foreach(var r in new[]{l.DrawerClose,l.SlotBack,l.Confirm(0),l.Confirm(1)})Check(l.Screen.Contains(r)&&r.W*scale>=43.99f&&r.H*scale>=43.99f,"close/confirm targets");
                for(int i=0;i<RealmMenuLayout.SettingCount;i++){var r=l.Setting(i);Check(l.FullRows.Contains(r)&&r.W*scale>=43.99f&&r.H*scale>=43.99f,"settings targets");}
            }
            var host=new GameObject("Native menu synthetic host");host.SetActive(false);
            var player=new GameObject("Native menu synthetic hero");player.SetActive(false);
            float oldScale=Time.timeScale;
            var game=host.AddComponent<DemoBootstrap>();var hud=host.AddComponent<DemoHud>();hud.Game=game;Set(game,"Hud",hud);
            var menu=host.AddComponent<RealmMainMenu>();menu.Game=game;Set(game,"MainMenu",menu);
            var trade=host.AddComponent<RealmTradeHud>();trade.Game=game;Set(game,"TradeHud",trade);
            // This edit-mode fixture has no Awake/Update, network or PlayerPrefs.
            // Emulate account state only in this test and restore the exact prior
            // static values even when any native assertion fails.
            var modeProperty=typeof(RealmAccountSession).GetProperty("Mode",BindingFlags.Static|BindingFlags.Public);
            var tokenProperty=typeof(RealmAccountSession).GetProperty("Token",BindingFlags.Static|BindingFlags.Public);
            var scopeField=typeof(RealmAccountScope).GetField("active",BindingFlags.Static|BindingFlags.NonPublic);
            var modeSetter=modeProperty.GetSetMethod(true);
            var tokenSetter=tokenProperty.GetSetMethod(true);
            var oldMode=RealmAccountSession.Mode;var oldToken=RealmAccountSession.Token;var oldScope=RealmAccountScope.Active;
            string fixtureAccount=new string('a',64),fixtureToken=new string('b',64);
            try{
                var hero=player.AddComponent<FirstPersonHero>();Set(game,"Hero",hero);Set(hero,"Game",game);
                modeSetter.Invoke(null,new object[]{RealmAccountSession.Entry.Pending});
                tokenSetter.Invoke(null,new object[]{null});scopeField.SetValue(null,null);
                Field(game,"capturedAccount",null);
                Set(menu,"Open",true);Check(!menu.DrawerOpen,"no gameplay drawer at title");
                Check(!RealmAccountSession.Ready&&game.IdentityScopeValid,"pending fixture has no account session");
                Prepare(menu,hud);menu.Continue();
                Check(menu.Open&&menu.InputBlocked&&Time.timeScale==0,"pending account cannot continue");
                // No real identity verification or credentials are simulated on
                // the server. These process-local values only exercise menu routes.
                Check(RealmAccountScope.TrySetVerified(fixtureAccount),"synthetic verified account format");
                modeSetter.Invoke(null,new object[]{RealmAccountSession.Entry.Email});
                tokenSetter.Invoke(null,new object[]{fixtureToken});
                Check(RealmAccountSession.Ready&&!game.IdentityScopeValid,"mismatched synthetic account scope");
                Prepare(menu,hud);menu.Continue();
                Check(menu.Open&&menu.InputBlocked&&Time.timeScale==0,"wrong account cannot continue");
                Field(game,"capturedAccount",fixtureAccount);
                Check(RealmAccountSession.Ready&&game.IdentityScopeValid,"matching synthetic session and scope");
                var p=game.Progress;Check(p.Choose(new RealmCharacter(Kingdom.Sky,RealmClass.Archer,new[]{0,5,0,5})),"synthetic existing hero");
                Set(game,"ActiveName","Пробный герой");int gold=p.Gold,xp=p.Xp;
                Prepare(menu,hud);Check(menu.DrawerOpen&&menu.InputBlocked,"drawer owns gameplay input");
                Call(menu,"Shortcut",RealmMenuShortcut.Hero);Check(!menu.Open&&menu.InputBlocked&&hud.HeroProfile.Open&&hud.HeroProfile.Preview.IsAllocated,"actual profile route and origin finger cooldown");
                Prepare(menu,hud);Call(menu,"Shortcut",RealmMenuShortcut.Inventory);Check(!menu.Open&&trade.Open&&trade.InventoryPreview.IsAllocated,"actual inventory route");trade.Close();
                Prepare(menu,hud);Call(menu,"Shortcut",RealmMenuShortcut.Atlas);Check(!menu.Open&&(bool)Get(hud,"map"),"actual atlas route");
                Prepare(menu,hud);Call(menu,"Shortcut",RealmMenuShortcut.Journal);Check(!menu.Open&&(bool)Get(hud,"chatExpanded"),"actual journal route");
                Prepare(menu,hud);Call(menu,"Shortcut",RealmMenuShortcut.Controls);Check(menu.Open&&!menu.DrawerOpen&&(int)Get(menu,"page")==4,"existing controls sheet");Call(menu,"Page",0);Check(menu.DrawerOpen,"back to right pane");
                Prepare(menu,hud);Call(menu,"Shortcut",RealmMenuShortcut.Exit);Check(menu.Open&&!menu.DrawerOpen&&(int)Get(menu,"page")==2,"exit remains confirmation");Call(menu,"Page",0);Check(menu.DrawerOpen,"cancel confirmation");
                menu.Continue();Check(!menu.Open&&menu.InputBlocked&&Time.timeScale==1,"continue unpauses with input cooldown");
                Check(p.Gold==gold&&p.Xp==xp,"all native menu navigation is read-only");
            }finally{
                try{trade.Close();hud.ClosePanels();Set(menu,"Open",false);UnityEngine.Object.DestroyImmediate(player);UnityEngine.Object.DestroyImmediate(host);}
                finally{Time.timeScale=oldScale;scopeField.SetValue(null,oldScope);tokenSetter.Invoke(null,new object[]{oldToken});modeSetter.Invoke(null,new object[]{oldMode});}
            }
            Debug.Log("Native quick menu smoke: right pane geometry, 44px touch targets, actual HUD route entry, old title/control/exit sheets, input cooldown, no player save access.");
        }
    }
}
