using UnityEngine;

namespace SealUnity
{
    // One responsive safe-area layout drives both painting and touch hit tests.
    // Size controls in physical pixels first (never below 44 px), then convert
    // to the existing logical canvas. Modal/inventory scales are unchanged.
    public readonly struct RealmMobileHudLayout
    {
        public readonly Rect Map,Level,Battery,Quest,Chat,ChatButton,Stats,Hp,Mp,Stamina,Xp,Air,Enemy,Context,Run,Target,Joy,JoyZone,Travel,Ascend,Descend;
        public readonly float Font,SmallFont,JoyRadius;
        readonly float width,height,scale,d,attack,gap,margin;
        public RealmMobileHudLayout(float w,float h,float s)
        {
            float unit=Mathf.Max(.2f,s);scale=unit;width=w*unit;height=h*unit;
            float shortSide=Mathf.Min(width,height);
            d=Mathf.Max(44,shortSide*.084f);attack=Mathf.Max(52,shortSide*.112f);
            gap=Mathf.Max(4,shortSide*.009f);margin=Mathf.Max(6,shortSide*.012f);
            Font=Mathf.Max(11,Mathf.Min(20,shortSide*.019f))/scale;
            SmallFont=Mathf.Max(10,Mathf.Min(17,shortSide*.016f))/scale;
            float line=Mathf.Max(15,Font*scale+5),thin=Mathf.Max(3,shortSide*.004f);
            float statH=3*line+thin+8;
            float mapD=Mathf.Max(48,shortSide*.155f);
            Rect R(float x,float y,float a,float b)=>new Rect(x/unit,y/unit,a/unit,b/unit);
            Map=R(margin,margin,mapD,mapD);
            Level=R(margin,margin+mapD+2,Mathf.Max(mapD,Font*scale*8),line);
            Battery=R(Level.xMax*scale+gap,Level.y*scale,Mathf.Max(58,Font*scale*6),line);
            float navX=width-margin-4*d-3*gap;
            bool narrow=height>width*1.12f;
            float topEnd=Mathf.Max(margin+mapD+2+line,margin+d);
            float qHeight=Mathf.Max(44,line*2+2);
            if(narrow){
                Quest=R(margin,topEnd+gap,width-2*margin,qHeight);
                topEnd=Quest.yMax*scale;
            }else{
                float qx=margin+mapD+gap,qw=Mathf.Min(shortSide*.58f,navX-qx-gap);
                Quest=R(qx,margin,Mathf.Max(44,qw),qHeight);
                topEnd=Mathf.Max(topEnd,margin+qHeight);
            }
            float chatY=topEnd+gap,chatW=Mathf.Min(width*.28f,shortSide*.45f);
            float chatD=Mathf.Max(d,Mathf.Min(d*1.25f,shortSide*.102f));
            ChatButton=R(margin,chatY,chatD,chatD);
            Chat=R(margin+chatD+gap,chatY,Mathf.Max(44,chatW),Mathf.Max(chatD,line*2+2));
            // Make the left thumb easy to acquire while keeping the idle
            // anchor translucent and preserving room for bottom status bars.
            float ax=width-margin-attack,ay=height-margin-attack;
            float right=ax-2*d-3*gap;
            float joyCap=narrow?width*.40f:Mathf.Min(width*.40f,right-gap-48);
            float joyD=Mathf.Min(Mathf.Max(102,shortSide*.235f),joyCap-margin-12);
            float joyExtra=Mathf.Max(15,shortSide*.028f);
            Joy=R(margin,height-margin-joyD,joyD,joyD);
            JoyZone=R(0,height-margin-joyD-joyExtra,Mathf.Min(joyCap,margin+joyD+joyExtra),margin+joyD+joyExtra);
            JoyRadius=joyD*.40f/scale;
            // Leave a real dead corridor between the thumb zone and height
            // commands. Wide phones can place the row beside the stick, out
            // of chat, with compact displays using the space above it instead.
            float travelW=Mathf.Max(72,d*1.65f),travelGap=Mathf.Max(22,shortSide*.033f);
            float rowW=travelW+2*d+2*gap;
            float sideX=JoyZone.xMax*scale+travelGap;
            bool side=!narrow&&sideX+rowW+gap<=right;
            float travelX=side?sideX:margin;
            float travelY=side?Mathf.Min(height-margin-statH-gap-d,JoyZone.y*scale+joyD*.30f):JoyZone.y*scale-travelGap-d;
            Travel=R(travelX,travelY,travelW,d);
            Ascend=R(travelX+travelW+gap,travelY,d,d);
            Descend=R(travelX+travelW+d+2*gap,travelY,d,d);
            float magicX=ax+(attack-d)*.5f,magicY=ay-gap-d;
            float runY=magicY-gap-d;
            Run=R(magicX,runY,d,d);
            Target=R(magicX-gap-d,runY,d,d);
            float contextW=Mathf.Max(2*d+gap,shortSide*.26f);
            float contextH=Mathf.Max(d,2*line+6);
            Context=R(width-margin-contextW,runY-gap-contextH,contextW,contextH);
            float statusY;
            if(narrow){
                float sy=Chat.yMax*scale+gap;
                float sw=Mathf.Min(width-2*margin,Mathf.Max(136,shortSide*.48f));
                Stats=R((width-sw)*.5f,sy,sw,statH);
                statusY=Stats.yMax*scale+gap;
            }else{
                float left=JoyZone.xMax*scale+gap;
                float sw=Mathf.Min(Mathf.Max(110,shortSide*.21f),right-left);
                Stats=R((left+right-sw)*.5f,height-margin-statH,sw,statH);
                statusY=chatY;
            }
            float sx=Stats.x*scale,sy2=Stats.y*scale,sw2=Stats.width*scale;
            Hp=R(sx+2,sy2+2,sw2-4,line);
            Mp=R(sx+2,sy2+line+3,sw2-4,line);
            Stamina=R(sx+2,sy2+2*line+4,sw2-4,line);
            Xp=R(sx+2,sy2+3*line+5,sw2-4,thin);
            float statusW=Mathf.Max(112,shortSide*.23f);
            if(!narrow)statusW=Mathf.Min(statusW,Mathf.Max(60,width-margin-contextW-Chat.xMax*scale-2*gap));
            float statusX=narrow?(width-statusW)*.5f:Mathf.Clamp((width-statusW)*.5f,Chat.xMax*scale+gap,Mathf.Max(Chat.xMax*scale+gap,width-margin-contextW-statusW-gap));
            Air=R(statusX,statusY,statusW,line);
            Enemy=R(statusX,statusY+line+3,statusW,2*line);
        }
        Rect R(float x,float y,float w,float h)=>new Rect(x/scale,y/scale,w/scale,h/scale);
        public Rect Navigation(int i)=>R(width-margin-(4-i)*d-(3-i)*gap,margin,d,d);
        public Rect Action(int i)
        {
            float ax=width-margin-attack,ay=height-margin-attack;
            float mx=ax+(attack-d)*.5f,my=ay-gap-d;
            switch(i){
                case 1:return R(ax,ay,attack,attack);
                case 2:return R(mx,my,d,d);
                case 3:return R(mx-gap-d,my,d,d);
                case 4:return R(ax-gap-d,height-margin-d,d,d);
                case 5:return R(ax-2*(gap+d),height-margin-d,d,d);
                default:return new Rect(0,0,0,0);
            }
        }
        // Gathering replaces the ordinary context button; a second row is
        // offered only when it has a full safe 44px target and no overlap.
        public Rect Gather(int index)
        {
            // Reserve enough name width even on a narrow phone, unless that
            // would cover another active control; the original context slot
            // remains the guaranteed safe fallback.
            float wide=Mathf.Max(Context.width,Mathf.Min(144,width*.46f)/scale);
            var first=new Rect(Context.xMax-wide,Context.y,wide,Context.height);
            if(!ClearOfControls(first,true,false))first=Context;
            return index==0?first:new Rect(first.x,first.y-first.height-gap/scale,first.width,first.height);
        }
        public int GatherRows=>ClearOfControls(Gather(1),true,false)?2:1;
        bool ClearOfControls(Rect r,bool vertical,bool context)
        {
            if(r.xMin<0||r.yMin<0||r.xMax>width/scale||r.yMax>height/scale)return false;
            if(r.Overlaps(Map)||r.Overlaps(Level)||r.Overlaps(Battery)||r.Overlaps(Quest)||r.Overlaps(ChatButton)||r.Overlaps(Chat)||
               r.Overlaps(Stats)||r.Overlaps(Air)||r.Overlaps(Enemy)||r.Overlaps(Run)||r.Overlaps(Target)||r.Overlaps(JoyZone)||
               context&&r.Overlaps(Context)||vertical&&(r.Overlaps(Travel)||r.Overlaps(Ascend)||r.Overlaps(Descend)))return false;
            for(int i=0;i<4;i++)if(r.Overlaps(Navigation(i)))return false;
            for(int i=1;i<=5;i++)if(r.Overlaps(Action(i)))return false;
            return true;
        }
        // Prefer beside the projected player (or crosshair), not on its face.
        // Fall back to the other side, then to screen centre, and suppress the
        // decorative gauge rather than overlap a control on a tiny viewport.
        public Rect StaminaArc(Vector2 anchor,bool vertical,int gatherCount)
        {
            float normal=Mathf.Clamp(Mathf.Min(width,height)*.095f,36,86)/scale;
            float w=width/scale,h=height/scale,pad=margin/scale;
            if(float.IsNaN(anchor.x)||float.IsNaN(anchor.y)||float.IsInfinity(anchor.x)||float.IsInfinity(anchor.y)||
                anchor.x<0||anchor.x>w||anchor.y<0||anchor.y>h)anchor=new Vector2(w*.5f,h*.5f);
            // On tiny portrait/foldable screens, try a nearby vertical offset
            // and then a smaller decorative arc. Buttons remain full-size.
            for(int pass=0;pass<2;pass++){
                float size=pass==0?normal:Mathf.Max(28/scale,normal*.78f);
                for(int origin=0;origin<2;origin++){
                    var a=origin==0?anchor:new Vector2(w*.5f,h*.5f);
                    for(int offset=0;offset<7;offset++){
                        float dy=offset==0?0:((offset+1)/2)*(offset%2==1?1:-1)*size*.75f;
                        for(int side=0;side<2;side++){
                            float left=a.x+(side==0?-size*1.35f:size*.35f);
                            var r=new Rect(left,Mathf.Clamp(a.y+dy-size*.5f,pad,h-pad-size),size,size);
                            if(ClearOfControls(r,vertical,true)&&(gatherCount<1||!r.Overlaps(Gather(0)))&&(gatherCount<2||!r.Overlaps(Gather(1))))return r;
                        }
                    }
                }
            }
            return new Rect(0,0,0,0);
        }
        public static string BatteryCaption(float level)=>level>=0f&&level<=1f?"АКБ "+Mathf.FloorToInt(level*100f+.5f)+"%":"АКБ —";
        public static bool ShowStamina(float stamina,bool running,bool guarding,bool dodging,bool flying,bool innate)
            =>stamina<RealmRules.MaxStamina-.5f||guarding||dodging||running&&!flying||flying&&!innate;
        // Exact per-segment fill including partial last segment; no artificial
        // timer, simply the character's existing stamina value.
        public static float StaminaSegment(float stamina,int index)
            =>Mathf.Clamp01(Mathf.Clamp01(stamina/RealmRules.MaxStamina)*12-index);
        static bool Circle(Rect r,Vector2 p)=>Vector2.Distance(p,r.center)<=r.width*.5f;
        public HudAction Hit(Vector2 p,bool hidden,bool preview,bool context,bool vertical,bool zone,bool fighting,bool magicAllowed)
        {
            if(Circle(Navigation(3),p))return HudAction.MainMenu;
            if(Circle(Navigation(2),p))return HudAction.Menu;
            if(Circle(Navigation(0),p))return HudAction.Camera;
            if(Circle(Navigation(1),p))return HudAction.Inventory;
            if(Circle(Map,p))return HudAction.Map;
            if(Circle(ChatButton,p))return HudAction.OnlineChat;
            if(!hidden&&preview&&Chat.Contains(p))return HudAction.Chat;
            if(context&&Context.Contains(p))return HudAction.Use;
            if(Quest.Contains(p))return HudAction.ChatQuest;
            if(vertical){
                if(Ascend.Contains(p))return HudAction.Ascend;
                if(Descend.Contains(p))return HudAction.Descend;
                if(Travel.Contains(p))return HudAction.Travel;
            }
            if(Circle(Run,p))return HudAction.RunToggle;
            if(zone&&Circle(Target,p))return HudAction.CycleTarget;
            for(int i=1;i<=5;i++){
                if((!fighting&&(i==3||i==4))||(i==2&&!magicAllowed)||!Circle(Action(i),p))continue;
                switch(i){
                    case 1:return HudAction.Attack;
                    case 2:return HudAction.Magic;
                    case 3:return HudAction.Guard;
                    case 4:return HudAction.Dodge;
                    case 5:return HudAction.Potion;
                }
            }
            return Stats.Contains(p)||Battery.Contains(p)?HudAction.Blocked:HudAction.None;
        }
        // The raw interaction origin is the actual first touch in floating
        // mode. Clamping only the drawing keeps an edge tap neutral.
        public static Vector2 JoystickVector(Vector2 position,Vector2 inputOrigin,float radius)
        {
            var raw=(position-inputOrigin)/Mathf.Max(1,radius);
            float magnitude=raw.magnitude;
            return magnitude<=.12f?Vector2.zero:raw.normalized*Mathf.Clamp01((magnitude-.12f)/.88f);
        }
        public Vector2 ClampJoy(Vector2 p)
        {
            float r=Joy.width*.5f;
            return new Vector2(Mathf.Clamp(p.x,JoyZone.xMin+r,JoyZone.xMax-r),Mathf.Clamp(p.y,JoyZone.yMin+r,JoyZone.yMax-r));
        }
    }
}
