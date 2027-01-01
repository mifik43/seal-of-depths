using System;
using System.Linq;
using System.Reflection;
using SealUnity;
using UnityEngine;
static class Program
{
    static int checks;
    static void Check(bool yes,string s){checks++;if(!yes)throw new Exception("Menu: "+s);}
    static void Invoke(RealmMainMenu m,string name)=>m.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(m,null);
    static void Inside(MenuRect outer,MenuRect r,string s)=>Check(outer.Contains(r),s+" bounds");
    static void Target(MenuRect r,RealmMenuLayout l,string s)=>Check(r.W*l.Scale>=43.99f&&r.H*l.Scale>=43.99f,s+" touch "+r.W*l.Scale+" × "+r.H*l.Scale);
    static RealmMenuLayout Layout(float w,float h){float scale=DemoHud.LayoutScale(w,h,true);return new RealmMenuLayout(w/scale,h/scale,scale);}
    static void Geometry(float w,float h)
    {
        var l=Layout(w,h);string s=w+"×"+h;
        Check(l.Drawer.X>=l.Screen.W*.25f&&l.Drawer.X<l.Screen.W*.65f,s+" right pane preserves world");
        foreach(var r in new[]{l.Drawer,l.Header,l.Subtitle,l.FullNote,l.FullRows,l.SlotGrid,l.SlotBack,l.SlotNote,l.ConfirmPrompt,l.ConfirmActions})Inside(l.Screen,r,s);
        foreach(var r in new[]{l.DrawerHeading,l.DrawerClose,l.DrawerGrid,l.DrawerNote})Inside(l.Drawer,r,s);
        Check(!l.DrawerHeading.Overlaps(l.DrawerClose)&&!l.DrawerGrid.Overlaps(l.DrawerClose)&&!l.DrawerGrid.Overlaps(l.DrawerNote),s+" separate header/content/footer");
        Target(l.DrawerClose,l,s);Target(l.DrawerFeedback,l,s);Inside(l.Drawer,l.DrawerFeedback,s);Check(!l.DrawerFeedback.Overlaps(l.DrawerGrid)&&!l.DrawerFeedback.Overlaps(l.DrawerClose),s+" feedback target independent");
        for(int i=0;i<RealmMenuLayout.ShortcutCount;i++){var r=l.Shortcut(i);Inside(l.DrawerGrid,r,s);Target(r,l,s);for(int j=0;j<i;j++)Check(!r.Overlaps(l.Shortcut(j)),s+" shortcut overlap");}
        for(int i=0;i<4;i++){Target(l.Row(i),l,s);Target(l.SlotSelect(i,true),l,s);Target(l.SlotActions(i),l,s);Inside(l.SlotGrid,l.SlotSelect(i,true),s);Check(!l.SlotSelect(i,true).Overlaps(l.SlotActions(i)),s+" independent archive");}
        for(int i=0;i<RealmMenuLayout.SettingCount;i++){Target(l.Setting(i),l,s);Inside(l.FullRows,l.Setting(i),s);for(int j=0;j<i;j++)Check(!l.Setting(i).Overlaps(l.Setting(j)),s+" settings overlap");}
        foreach(var r in new[]{l.SlotBack,l.Confirm(0),l.Confirm(1)})Target(r,l,s);
        var coopSlot=new MenuRect(l.Screen.Right-l.SlotBack.Right,l.SlotBack.Y,l.SlotBack.W,l.SlotBack.H);
        Inside(l.Screen,coopSlot,s);Target(coopSlot,l,s);Check(!coopSlot.Overlaps(l.SlotBack)&&!coopSlot.Overlaps(l.SlotNote)&&!coopSlot.Overlaps(l.SlotGrid),s+" cooperative character-sheet navigation independent");
        Target(l.HalfRow(1,1),l,s);Check(!l.HalfRow(1,1).Overlaps(l.HalfRow(1,0)),s+" cooperative title button independent");
        Check(!l.FullRows.Overlaps(l.FullNote)&&!l.SlotBack.Overlaps(l.SlotNote)&&!l.SlotGrid.Overlaps(l.SlotNote)&&!l.ConfirmPrompt.Overlaps(l.ConfirmActions),s+" old sheets and confirmations remain separate");
    }
    static void Paint(RealmMainMenu m){GUI.cmds.Clear();Invoke(m,"OnGUI");Check(GUI.GroupDepth==0,"balanced clipping group");}
    static void SetViewport(int w,int h){Screen.width=w+16;Screen.height=h+12;Screen.safeArea=new Rect(8,6,w,h);}
    static void Tap(RealmMainMenu m,MenuRect r,RealmMenuLayout l)
    {Input.touches=new[]{new Touch{phase=TouchPhase.Began,position=new Vector2(Screen.safeArea.x+r.CenterX*l.Scale,Screen.safeArea.yMax-r.CenterY*l.Scale)}};Invoke(m,"Update");Input.touches=Array.Empty<Touch>();}
    static void Settled(RealmMainMenu m){Time.unscaledTime+=.25f;Paint(m);}
    static void Esc(RealmMainMenu m){Input.Escape=true;Invoke(m,"Update");}
    static void Main(string[] args)
    {
        if(args.Length>0&&args[0]=="--preview"){
            SetViewport(2048,942);var g=new DemoBootstrap{ActiveName="Златовенец · Герой"};var m=new RealmMainMenu{Game=g};
            m.Show();Settled(m);var options=new System.Text.Json.JsonSerializerOptions{IncludeFields=true};
            Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(new{layout=Layout(2048,942),commands=GUI.cmds.Select(c=>new{c.Kind,Rect=new{c.Rect.x,c.Rect.y,c.Rect.width,c.Rect.height},c.Text,c.Color,c.Font,UV=c.UV.HasValue?(object)new{c.UV.Value.x,c.UV.Value.y,c.UV.Value.width,c.UV.Value.height}:null})},options));return;
        }
        Check(RealmImperialUiArt.AssetsReady(),"resource names and dimensions");GUI.cmds.Clear();Check(RealmImperialUiArt.Dialogue(new Rect(0,0,96,96),new GUIStyle(),1,false),"actual dialogue medallion rendering");Check(GUI.cmds.Any(c=>c.Text=="ImperialUI/dialogue_medallion")&&GUI.cmds.Any(c=>c.Text=="Диалог"),"real texture and dynamic Cyrillic caption");
        foreach(var (w,h) in new (int,int)[]{(2048,942),(844,390),(568,320),(320,568),(320,844),(390,844),(360,640),(344,786),(760,352),(400,400),(1920,1080),(300,568),(600,280),(320,320)}){
            var scale=DemoHud.LayoutScale(w,h,true);SealUnity.Editor.RealmMobileHudSmoke.Verify(w/scale,h/scale,scale);
        }
        Console.WriteLine("Actual native HUD geometry Verify method (14 sizes) passed on host Unity doubles; native dialogue not invoked");
        foreach(var (w,h) in new (int,int)[]{(640,360),(844,390),(568,320),(390,844),(344,786),(320,568),(360,640),(400,400),(2048,942),(1920,1080),(924,372),(312,556),(616,320)})Geometry(w,h);
        foreach(var (w,h) in new (int,int)[]{(844,390),(320,568)}){
            SetViewport(w,h);var l=Layout(w,h);var game=new DemoBootstrap();var m=new RealmMainMenu{Game=game};
            m.Show();Check(m.DrawerOpen&&m.InputBlocked&&Time.timeScale==0&&game.SaveCalls==1,"in-game pause saves once");
            Paint(m);Tap(m,l.Shortcut(0),l);Check(m.Open&&game.Hud.DispatchCalls==0,"slide-in cannot tap through");
            Settled(m);Check(GUI.cmds.Any(c=>c.Kind=="texture"&&c.Rect.width==l.Screen.W&&c.Color.a<.3f),"world-visible scrim");
            foreach(var command in GUI.cmds){var r=command.Rect;Check(r.width>0&&r.height>0&&r.x>=-.01f&&r.y>=-.01f&&r.xMax<=l.Screen.W+.01f&&r.yMax<=l.Screen.H+.01f,"settled render within logical safe area");}
            Check(GUI.cmds.Any(c=>c.Kind=="label"&&c.Text=="Герой · 3")&&!GUI.cmds.Any(c=>c.Kind=="label"&&c.Text.Contains("Графика")),"real labels; no graphics in drawer");
            // Old safe geometry must not invoke a control after notch change.
            Screen.safeArea=new Rect(17,6,w-9,h);Tap(m,l.Shortcut(0),l);Check(m.Open&&game.Hud.DispatchCalls==0,"stale notch map blocked");SetViewport(w,h);Paint(m);
            Tap(m,new MenuRect(0,l.Screen.H*.5f,20,20),l);Check(m.InputBlocked&&game.Hud.DispatchCalls==0,"outside left world tap does nothing");
            for(int i=0;i<4;i++){
                if(!m.Open){m.Show();Settled(m);}int previous=game.Hud.DispatchCalls;
                Tap(m,l.Shortcut(i),l);Check(!m.Open&&m.InputBlocked&&game.Hud.DispatchCalls==previous+1&&game.Hud.LastAction==new[]{HudAction.Menu,HudAction.Inventory,HudAction.Map,HudAction.ChatQuest}[i],"existing target opened "+i);
                Tap(m,l.Shortcut(i),l);Check(game.Hud.DispatchCalls==previous+1,"stale button cannot replay after close");Time.unscaledTime+=.31f;Check(!m.InputBlocked,"cooldown expires");
            }
            m.Show();Settled(m);Tap(m,l.Shortcut(5),l);Check(m.Open&&!m.DrawerOpen,"control sheet");Settled(m);int refresh=game.Hero.Refreshes;Tap(m,l.Setting(0),l);Check(game.Hero.Refreshes==refresh+1,"settings still call real control callback");Paint(m);int modeResets=game.Hero.RunResets;bool autoBefore=RealmControlSettings.AutoSprint;Tap(m,l.Setting(2),l);Check(RealmControlSettings.AutoSprint!=autoBefore&&game.Hero.RunResets==modeResets+1,"auto setting resets explicit run choice");Paint(m);Tap(m,l.Setting(6),l);Check(!RealmControlSettings.AutoSprint&&game.Hero.RunResets==modeResets+2,"control reset restores initial walk");Paint(m);Check(GUI.cmds.Count(c=>c.Kind=="label"&&c.Text.Contains("Графика"))==1,"graphics appears exactly once in settings");Tap(m,l.Setting(8),l);Check(game.QualityCalls==1&&m.Open&&!m.DrawerOpen,"settings quality toggle");Tap(m,l.Setting(8),l);Check(game.QualityCalls==1,"one painted map consumes a toggle once");Paint(m);Tap(m,l.Setting(9),l);Check(m.DrawerOpen,"back to drawer");Settled(m);
            int updates=RealmMobileUpdater.Calls;Tap(m,l.Shortcut(6),l);Check(RealmMobileUpdater.Calls==updates+1,"update callback retained");Paint(m);
            Tap(m,l.Shortcut(7),l);Check(m.Open&&!m.DrawerOpen,"exit confirmation");Settled(m);game.SaveResult=false;int quit=Application.QuitCalls;Tap(m,l.Confirm(1),l);Check(Application.QuitCalls==quit&&m.Open,"failed save prevents exit");Paint(m);Tap(m,l.Confirm(0),l);Check(m.DrawerOpen,"cancel exit returns drawer");Settled(m);
            game.SaveResult=true;Tap(m,l.Shortcut(7),l);Settled(m);int saveBefore=game.SaveCalls;Tap(m,l.Confirm(1),l);Check(Application.QuitCalls==quit+1&&game.SaveCalls==saveBefore+1,"successful exit saves before quit");Paint(m);Tap(m,l.Confirm(0),l);Settled(m);
            Tap(m,l.Shortcut(4),l);Check(m.Open&&!m.DrawerOpen,"characters sheet");Settled(m);Tap(m,l.SlotSelect(1,true),l);Check(m.Open&&!m.DrawerOpen&&game.ArchiveCalls==0,"corrupt slot opens confirmation without archiving");Settled(m);Tap(m,l.Confirm(0),l);Check(game.ArchiveCalls==0,"archive cancel");Settled(m);Tap(m,l.SlotActions(0),l);Settled(m);Tap(m,l.Confirm(1),l);Check(game.ArchiveCalls==1&&m.Open,"active slot rejection preserves flow");Settled(m);Tap(m,l.SlotActions(1),l);Settled(m);Tap(m,l.Confirm(1),l);Check(game.ArchiveCalls==2&&m.Open,"non-active slot archive requires confirm");Settled(m);Tap(m,l.SlotSelect(2,false),l);Check(game.RequestedSlot==2&&game.RequestedCreate,"new slot selection unchanged");
            Esc(m);Check(m.DrawerOpen,"Back leaves sheet");Settled(m);Tap(m,l.DrawerClose,l);Check(!m.Open&&m.InputBlocked&&Time.timeScale==1,"explicit resume safely unpauses");
            m.Show();Settled(m);int drawerCoop=RealmCoopMode.Calls,feedback=RealmCoopMode.FeedbackCalls;int saveBeforeSettings=game.SaveCalls;game.SaveResult=false;
            Tap(m,l.DrawerFeedback,l);Check(RealmCoopMode.Calls==drawerCoop&&RealmCoopMode.FeedbackCalls==feedback+1&&m.Open,"separate feedback footer, no connection or save");
            Tap(m,l.DrawerFeedback,l);Check(RealmCoopMode.FeedbackCalls==feedback+1,"stale feedback tap cannot replay");Paint(m);
            Tap(m,l.Shortcut(5),l);Settled(m);Check(GUI.cmds.Any(c=>c.Text.Contains("Подключение к миру")&&c.Text.Contains("Офлайн")),"settings shows connection status");
            Tap(m,l.Setting(7),l);Check(RealmCoopMode.Calls==drawerCoop+1&&m.Open&&game.SaveCalls==saveBeforeSettings,"connection settings never mutate local saves");
            game.SaveResult=true;m.Show();Settled(m);Check(!GUI.cmds.Any(c=>c.Kind=="label"&&c.Text=="Играть с друзьями"),"no separate co-op mode in drawer");
            Check(GUI.cmds.Any(c=>c.Kind=="label"&&c.Text=="Написать разработчику"),"feedback label on real footer");
            Tap(m,l.Shortcut(5),l);Settled(m);Tap(m,l.Setting(7),l);Check(RealmCoopMode.Calls==drawerCoop+2,"connection accessible under settings");
            // Title page is still full-screen and selection works independently.
            game.CreationOpen=true;int saves=game.SaveCalls;m.Show();Check(m.Open&&!m.DrawerOpen&&game.SaveCalls==saves,"title does not write save");Settled(m);Check(GUI.cmds.Any(c=>c.Kind=="texture"&&c.Color.a>.9f&&c.Rect.width==l.Screen.W),"title remains full sheet");Check(!GUI.cmds.Any(c=>c.Kind=="label"&&c.Text.Contains("Графика")),"no graphics in title");Tap(m,l.Row(0),l);Check(game.RequestedSlot==0&&!game.RequestedCreate,"resume reads last available slot");
            Paint(m);int coopBefore=RealmCoopMode.Calls;Tap(m,l.HalfRow(1,1),l);Settled(m);Tap(m,l.Setting(7),l);Check(RealmCoopMode.Calls==coopBefore,"title without loaded hero must select character before connection");
            game.CreationOpen=false;m.Show();Settled(m);Tap(m,l.Shortcut(5),l);Settled(m);Tap(m,l.Setting(7),l);Check(RealmCoopMode.Calls==coopBefore+1,"connection accessible with loaded existing character");
            game.CreationOpen=false;game.SaveResult=false;m.Show();Settled(m);Check(GUI.cmds.Any(c=>c.Kind=="label"&&c.Text.Contains("Не сохранено")),"failed save warning visible in drawer");int f=RealmCoopMode.FeedbackCalls;Tap(m,l.DrawerFeedback,l);Check(RealmCoopMode.FeedbackCalls==f+1,"feedback still accessible after failed save");Paint(m);game.SaveResult=true;game.Hero.TouchMode=false;GUI.click=new Vector2(l.Shortcut(2).CenterX,l.Shortcut(2).CenterY);Paint(m);Check(!m.Open&&game.Hud.LastAction==HudAction.Map,"desktop button dispatch");
            int ensures=RealmCoopMode.EnsureCalls;Invoke(m,"Update");Check(RealmCoopMode.EnsureCalls==ensures+1,"auto connection entry runs while menu closed");
        }
        Console.WriteLine("Actual C# menu/layout/view/tap-map with isolated Unity and game doubles: "+checks+" checks passed");
    }
}
