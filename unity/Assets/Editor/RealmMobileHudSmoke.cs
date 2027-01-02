using System;
using UnityEngine;
namespace SealUnity.Editor
{
    public static class RealmMobileHudSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Compact HUD: "+message);}
        static bool Inside(Rect outer,Rect r)=>r.width>0&&r.height>0&&r.xMin>=outer.xMin-.01f&&r.yMin>=outer.yMin-.01f&&r.xMax<=outer.xMax+.01f&&r.yMax<=outer.yMax+.01f;
        public static void Verify(float w,float h,float scale)
        {
            var l=new RealmMobileHudLayout(w,h,scale);
            var safe=new Rect(0,0,w,h);
            var controls=new[]{l.Map,l.Navigation(0),l.Navigation(1),l.Navigation(2),l.Navigation(3),l.Quest,l.ChatButton,l.Chat,l.Context,l.Run,l.Target,l.Travel,l.Ascend,l.Descend,l.Action(1),l.Action(2),l.Action(3),l.Action(4),l.Action(5)};
            var occupied=new System.Collections.Generic.List<Rect>(controls);
            occupied.AddRange(new[]{l.Level,l.Battery,l.Stats,l.Air,l.Enemy,l.JoyZone});
            foreach(var r in controls)Check(r.width*scale>=43.99f&&r.height*scale>=43.99f,"physical target < 44 px "+r);
            for(int i=0;i<occupied.Count;i++){
                var a=occupied[i];Check(Inside(safe,a),"outside safe area "+i+" "+a);
                for(int j=0;j<i;j++)Check(!a.Overlaps(occupied[j]),"overlap "+i+"/"+j+" "+a+" "+occupied[j]);
            }
            foreach(var bar in new[]{l.Hp,l.Mp,l.Stamina,l.Xp})Check(Inside(l.Stats,bar),"status bars clipped");
            Check(!l.Hp.Overlaps(l.Mp)&&!l.Hp.Overlaps(l.Stamina)&&!l.Mp.Overlaps(l.Stamina)&&!l.Stamina.Overlaps(l.Xp),"four real separate status bars");
            Check(RealmMobileHudLayout.BatteryCaption(-1)=="АКБ —"&&RealmMobileHudLayout.BatteryCaption(float.NaN)=="АКБ —"&&RealmMobileHudLayout.BatteryCaption(float.PositiveInfinity)=="АКБ —"&&RealmMobileHudLayout.BatteryCaption(0)=="АКБ 0%"&&RealmMobileHudLayout.BatteryCaption(.37f)=="АКБ 37%"&&RealmMobileHudLayout.BatteryCaption(1)=="АКБ 100%","battery real percent and unsupported sentinel");
            Check(l.Font*scale>=10.99f&&l.SmallFont*scale>=9.99f,"physical readable text");
            Check(Inside(l.JoyZone,l.Joy),"idle joystick inside activation region");
            Check(l.Joy.width*scale>=90&&l.JoyRadius*scale>=36,"comfortable joystick disc and input travel");
            foreach(var heightCommand in new[]{l.Travel,l.Ascend,l.Descend}){
                float dx=Mathf.Max(0,Mathf.Max(heightCommand.xMin-l.JoyZone.xMax,l.JoyZone.xMin-heightCommand.xMax));
                float dy=Mathf.Max(0,Mathf.Max(heightCommand.yMin-l.JoyZone.yMax,l.JoyZone.yMin-heightCommand.yMax));
                Check(Mathf.Sqrt(dx*dx+dy*dy)*scale>=21.99f,"height controls separated from joystick activation area");
            }
            foreach(var at in new[]{l.JoyZone.min,l.JoyZone.max,l.JoyZone.center}){
                var p=l.ClampJoy(at);float r=l.Joy.width*.5f;
                Check(Inside(l.JoyZone,new Rect(p.x-r,p.y-r,2*r,2*r)),"floating joystick rim escapes activation area");
                Check(RealmMobileHudLayout.JoystickVector(at,at,l.JoyRadius)==Vector2.zero,"a floating edge tap is neutral even when drawing is clamped");
                foreach(var axis in new[]{Vector2.up,Vector2.down,Vector2.left,Vector2.right}){
                    Check(RealmMobileHudLayout.JoystickVector(at+axis*l.JoyRadius*.10f,at,l.JoyRadius)==Vector2.zero,"stable joystick centre");
                    Check(Vector2.Distance(RealmMobileHudLayout.JoystickVector(at+axis*l.JoyRadius,at,l.JoyRadius),axis)<.0001f,"full displacement in four directions");
                }
            }
            HudAction Hit(Rect r,bool hidden=false,bool preview=true,bool context=true,bool vertical=true,bool zone=true,bool fight=true,bool magicAllowed=true)
                =>l.Hit(r.center,hidden,preview,context,vertical,zone,fight,magicAllowed);
            Check(Hit(l.Map)==HudAction.Map&&Hit(l.Navigation(0))==HudAction.Camera&&Hit(l.Navigation(1))==HudAction.Inventory&&Hit(l.Navigation(2))==HudAction.Menu&&Hit(l.Navigation(3))==HudAction.MainMenu,"top controls match rendered centres");
            Check(Hit(l.ChatButton)==HudAction.OnlineChat&&Hit(l.ChatButton,true)==HudAction.OnlineChat&&Hit(l.Chat)==HudAction.Chat&&Hit(l.Chat,false,false)==HudAction.None&&Hit(l.Chat,true)==HudAction.None,"collapsed/transient/hidden journal hit states");
            Check(Hit(l.Quest)==HudAction.ChatQuest&&Hit(l.Context)==HudAction.Use&&Hit(l.Context,false,true,false)==HudAction.None,"quest and contextual action match visibility");
            Check(Hit(l.Run)==HudAction.RunToggle&&Hit(l.Target)==HudAction.CycleTarget&&Hit(l.Target,false,true,true,true,false)==HudAction.None,"run and combat target");
            foreach(var at in new[]{l.Joy.center,l.JoyZone.center,new Vector2(l.JoyZone.xMin+.1f,l.JoyZone.yMax-.1f)})
                foreach(bool canHeight in new[]{false,true})Check(l.Hit(at,false,true,true,canHeight,true,true,true)==HudAction.None,"ground, flight and underwater left-thumb start cannot trigger a height or combat action");
            Check(Hit(l.Travel)==HudAction.Travel&&Hit(l.Ascend)==HudAction.Ascend&&Hit(l.Descend)==HudAction.Descend&&Hit(l.Travel,false,true,true,false)==HudAction.None,"height actions match visibility");
            Check(Hit(l.Action(1))==HudAction.Attack&&Hit(l.Action(2))==HudAction.Magic&&Hit(l.Action(3))==HudAction.Guard&&Hit(l.Action(4))==HudAction.Dodge&&Hit(l.Action(5))==HudAction.Potion,"combat actions match visible locations");
            Check(Hit(l.Action(2),false,true,true,true,true,true,false)==HudAction.None,"physical hero has no hidden magic tap");
            Check(Hit(l.Battery)==HudAction.Blocked,"battery display is not a world action");
            Check(Hit(l.Action(3),false,true,true,true,true,false)==HudAction.None&&Hit(l.Action(4),false,true,true,true,true,false)==HudAction.None,"peaceful actions not active");
            Check(Hit(l.Stats)==HudAction.Blocked&&Hit(l.Joy)==HudAction.None,"status and joystick cannot accidentally attack");
            Check(l.GatherRows>=1&&l.GatherRows<=2&&Inside(l.Gather(0),l.Context),"gather replaces context, never overlays it");
            for(int i=0;i<l.GatherRows;i++){
                var row=l.Gather(i);Check(Inside(safe,row)&&row.height*scale>=43.99f&&row.width*scale>=43.99f,"gather physical target");
                foreach(var occupiedRect in occupied)if(i!=0||!occupiedRect.Equals(l.Context))Check(!row.Overlaps(occupiedRect),"gather choice overlaps HUD");
            }
            foreach(var at in new[]{safe.center,new Vector2(w*.05f,h*.05f),new Vector2(w*.95f,h*.95f)}){
                var arc=l.StaminaArc(at,true,l.GatherRows);
                if(arc.width<=0){Check(Inside(l.Stats,l.Stamina),"persistent stamina when decorative arc has no room");continue;}
                Check(Inside(safe,arc),"stamina arc safe placement");
                foreach(var occupiedRect in occupied)Check(!arc.Overlaps(occupiedRect),"stamina arc obstructs control");
                Check(!arc.Overlaps(l.Gather(0)),"stamina arc obstructs gathering");
                if(l.GatherRows==2)Check(!arc.Overlaps(l.Gather(1)),"stamina arc obstructs second gathering choice");
            }
            if(w*scale>=2000&&h*scale>=900&&w>h){
                Check(l.Map.width*scale<170&&l.Navigation(0).width*scale<90&&l.Action(1).width*scale<115,"large display compactness regression");
                Check(l.Chat.height*scale<100&&l.Stats.height*scale<90,"large auxiliary panels compact");
            }
        }
        public static void VerifyAll()
        {
            RealmDialogueSmoke.VerifyAll();
            foreach(var dim in new[]{new Vector2(2048,942),new Vector2(844,390),new Vector2(568,320),new Vector2(320,568),new Vector2(320,844),new Vector2(390,844),new Vector2(360,640),new Vector2(344,786),new Vector2(760,352),new Vector2(400,400),new Vector2(1920,1080),new Vector2(300,568),new Vector2(600,280),new Vector2(320,320)}){
                float scale=DemoHud.LayoutScale(dim.x,dim.y,true);Verify(dim.x/scale,dim.y/scale,scale);
            }
            Check(!RealmMobileHudLayout.ShowStamina(RealmRules.MaxStamina,false,false,false,true,true)&&RealmMobileHudLayout.ShowStamina(RealmRules.MaxStamina,false,false,false,true,false)&&
                RealmMobileHudLayout.ShowStamina(52,false,false,false,true,true)&&RealmMobileHudLayout.ShowStamina(100,false,false,false,false,false)&&!RealmMobileHudLayout.ShowStamina(RealmRules.MaxStamina,false,false,false,false,false),"stamina visibility, no natural flight timer");
            for(int n=0;n<=RealmRules.MaxStamina;n++){
                float sum=0;for(int i=0;i<12;i++)sum+=RealmMobileHudLayout.StaminaSegment(n,i);
                Check(Mathf.Abs(sum-n*12f/RealmRules.MaxStamina)<.001f,"continuous exact stamina arc fill");
            }
            Debug.Log("Native compact HUD smoke: 14 safe-area sizes, 44 px controls, visible state-specific hit targets, floating joystick, reduced large-screen map and action footprint.");
        }
    }
}
