using UnityEngine;
using System;
using System.Reflection;
using System.Collections.Generic;

namespace SealUnity.Editor
{
    public static class RealmProfileSmoke
    {
        static void Check(bool yes,string s){if(!yes)throw new InvalidOperationException("Native hero profile: "+s);}
        static void Set(object obj,string name,object value)=>obj.GetType().GetProperty(name,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(obj,value);
        // Synchronous edit-mode sequence represents separate input frames. In
        // gameplay the same transition field is guarded by Time.frameCount.
        static void NextInput(DemoHud hud)=>typeof(DemoHud).GetField("profileTransitionFrame",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(hud,-1);
        public static void Verify()
        {
            foreach(var dims in new[]{new Vector2(640,360),new Vector2(844,390),new Vector2(568,320),new Vector2(2048,942),new Vector2(390,844),new Vector2(360,640),new Vector2(320,568),new Vector2(344,786),new Vector2(400,400)}){
                float scale=DemoHud.LayoutScale(dims.x,dims.y,true);var l=new RealmProfileLayout(dims.x/scale,dims.y/scale,scale);
                foreach(var r in new[]{l.Header,l.Close,l.Tabs,l.Portrait,l.PortraitArt,l.PortraitGear,l.Stats,l.StatsBars,l.Attributes,l.Combat,l.RotateLeft,l.RotateRight})Check(l.Screen.Contains(r),"safe rectangles");
                foreach(var r in new[]{l.Close,l.Tab(0),l.Tab(1),l.Tab(2),l.RotateLeft,l.RotateRight})Check(r.W*scale>=43.99f&&r.H*scale>=43.99f,"44-pixel physical tap");
                Check(!l.Portrait.Overlaps(l.Stats)&&!l.PortraitArt.Overlaps(l.RotateLeft)&&!l.PortraitArt.Overlaps(l.RotateRight),"separate content regions");
                for(int i=0;i<8;i++)Check(l.JourneyGrid.Contains(l.Milestone(i)),"visible campaign cards");
            }
            var host=new GameObject("Hero profile native smoke host");host.SetActive(false);
            var game=host.AddComponent<DemoBootstrap>();var hud=host.AddComponent<DemoHud>();hud.Game=game;Set(game,"Hud",hud);
            var player=new GameObject("Hero profile synthetic character");player.SetActive(false);
            try{
                var hero=player.AddComponent<FirstPersonHero>();Set(game,"Hero",hero);Set(hero,"Game",game);Set(game,"ActiveName","Пробный герой");
                var p=game.Progress;Check(p.Choose(new RealmCharacter(Kingdom.Sky,RealmClass.Archer,new[]{0,5,0,5})),"choose real hero");
                Check(p.GrantMaterials(new Dictionary<string,int>{{"steel_sword",1},{"iron_armor",1}})&&p.ApplyItem("steel_sword")&&p.ApplyItem("iron_armor"),"real equipment");
                int gold=p.Gold,level=p.Level,xp=p.Xp;
                hud.Dispatch(HudAction.Menu);var profile=hud.HeroProfile;var preview=profile.Preview;
                Check(hud.MenuOpen&&profile.Open&&profile.Page==HeroProfilePage.Overview,"existing tap/Tab opens profile");
                Check(preview!=null&&preview.IsAllocated&&preview.WeaponShown=="steel_sword"&&preview.ArmorShown=="iron_armor"&&preview.WingsShown==WingKind.Light,"actual independent hero studio");
                var l=new RealmProfileLayout(620,880,.7f);var safe=new Rect(0,0,434,616);
                Check(profile.Hit(l,safe,new Vector2(l.Close.CenterX,l.Close.CenterY))==HeroProfileHit.Blocked,"prepaint touch is blocked");
                profile.MarkPainted(safe);Check(profile.Hit(l,safe,new Vector2(l.Close.CenterX,l.Close.CenterY))==HeroProfileHit.Close&&profile.Hit(l,new Rect(10,0,424,616),new Vector2(l.Close.CenterX,l.Close.CenterY))==HeroProfileHit.Blocked,"safe-area paint map invalidates stale touch");
                hud.Dispatch(HudAction.ProfileTalents);Check(profile.Page==HeroProfilePage.Overview,"same-frame tap cannot change modal");
                NextInput(hud);hud.Dispatch(HudAction.ProfileTalents);Check(profile.Page==HeroProfilePage.Talents&&profile.Preview==null&&!preview.IsAllocated,"one tap opens existing talents and releases preview");
                NextInput(hud);hud.Dispatch(HudAction.ProfileOverview);var reopened=profile.Preview;
                Check(reopened!=null&&reopened.IsAllocated&&reopened!=preview,"back to profile creates fresh studio");
                NextInput(hud);hud.Dispatch(HudAction.ProfileJourney);Check(profile.Page==HeroProfilePage.Journey&&profile.Preview==null&&!reopened.IsAllocated,"journey closes studio");
                NextInput(hud);hud.Dispatch(HudAction.ProfileOverview);var beforePause=profile.Preview;
                profile.Suspend();profile.Tick(game);Check(profile.Preview==null&&!beforePause.IsAllocated,"suspended app releases studio and cannot rebuild");
                profile.Resume();profile.Tick(game);var last=profile.Preview;Check(last!=null&&last.IsAllocated,"resume rebuilds studio on demand");
                Check(hud.TryCloseOverlay()&&!profile.Open&&profile.Preview==null&&!last.IsAllocated,"escape/close releases studio");
                Check(hud.MenuOpen,"same-frame gameplay input blocked after close");
                NextInput(hud);Check(!hud.MenuOpen,"gameplay resumes next input frame");
                Check(p.Gold==gold&&p.Level==level&&p.Xp==xp,"all profile transitions are read-only");
            }finally{hud.ClosePanels();UnityEngine.Object.DestroyImmediate(player);UnityEngine.Object.DestroyImmediate(host);}
            Debug.Log("Native profile smoke: real HUD entry, nine safe-area sizes, actual equipped body/weapon/wings, one-tap talent and journey navigation, same-frame guard, studio cleanup and read-only state.");
        }
    }
}
