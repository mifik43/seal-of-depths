using UnityEngine;

namespace SealUnity
{
    // One responsive safe-area layout drives both painting and touch hit tests.
    // Size controls in physical pixels first (never below 44 px), then convert
    // to the existing logical canvas. Modal/inventory scales are unchanged.
    public readonly struct RealmMobileHudLayout
    {
        public readonly Rect Map,Level,Quest,Chat,ChatButton,Stats,Hp,Mp,Stamina,Xp,Air,Enemy,Context,Run,Target,Joy,JoyZone,Travel,Ascend,Descend;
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
            float mapD=Mathf.Max(48,shortSide*.155f);
            Rect R(float x,float y,float a,float b)=>new Rect(x/unit,y/unit,a/unit,b/unit);
            Map=R(margin,margin,mapD,mapD);
            Level=R(margin,margin+mapD+2,Mathf.Max(mapD,Font*scale*8),line);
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
            ChatButton=R(margin,chatY,d,d);
            Chat=R(margin+d+gap,chatY,Mathf.Max(44,chatW),Mathf.Max(d,line*2+2));
            float joyD=Mathf.Max(80,shortSide*.19f),joyExtra=Mathf.Max(15,shortSide*.022f);
            Joy=R(margin,height-margin-joyD,joyD,joyD);
            JoyZone=R(0,height-margin-joyD-joyExtra,Mathf.Min(width*.32f,margin+joyD+joyExtra),margin+joyD+joyExtra);
            JoyRadius=joyD*.40f/scale;
            float travelY=JoyZone.y*scale-gap-d;
            float travelW=Mathf.Max(72,d*1.65f);
            Travel=R(margin,travelY,travelW,d);
            Ascend=R(margin+travelW+gap,travelY,d,d);
            Descend=R(margin+travelW+d+2*gap,travelY,d,d);
            float ax=width-margin-attack,ay=height-margin-attack;
            float magicX=ax+(attack-d)*.5f,magicY=ay-gap-d;
            float runY=magicY-gap-d;
            Run=R(magicX,runY,d,d);
            Target=R(magicX-gap-d,runY,d,d);
            float contextW=Mathf.Max(2*d+gap,shortSide*.26f);
            float contextH=Mathf.Max(d,2*line+6);
            Context=R(width-margin-contextW,runY-gap-contextH,contextW,contextH);
            float statH=2*line+2*thin+8;
            float statusY;
            if(narrow){
                float sy=Chat.yMax*scale+gap;
                float sw=Mathf.Min(width-2*margin,Mathf.Max(136,shortSide*.48f));
                Stats=R((width-sw)*.5f,sy,sw,statH);
                statusY=Stats.yMax*scale+gap;
            }else{
                float left=JoyZone.xMax*scale+gap,right=ax-2*d-3*gap;
                float sw=Mathf.Min(Mathf.Max(110,shortSide*.21f),right-left);
                Stats=R((left+right-sw)*.5f,height-margin-statH,sw,statH);
                statusY=chatY;
            }
            float sx=Stats.x*scale,sy2=Stats.y*scale,sw2=Stats.width*scale;
            Hp=R(sx+2,sy2+2,sw2-4,line);
            Mp=R(sx+2,sy2+line+3,sw2-4,line);
            Stamina=R(sx+2,sy2+2*line+4,sw2-4,thin);
            Xp=R(sx+2,sy2+2*line+thin+5,sw2-4,thin);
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
        static bool Circle(Rect r,Vector2 p)=>Vector2.Distance(p,r.center)<=r.width*.5f;
        public HudAction Hit(Vector2 p,bool hidden,bool preview,bool context,bool vertical,bool zone,bool fighting)
        {
            if(Circle(Navigation(3),p))return HudAction.MainMenu;
            if(Circle(Navigation(2),p))return HudAction.Menu;
            if(Circle(Navigation(0),p))return HudAction.Camera;
            if(Circle(Navigation(1),p))return HudAction.Inventory;
            if(Circle(Map,p))return HudAction.Map;
            if(Circle(ChatButton,p))return hidden?HudAction.ChatShow:HudAction.Chat;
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
                if((!fighting&&(i==3||i==4))||!Circle(Action(i),p))continue;
                switch(i){
                    case 1:return HudAction.Attack;
                    case 2:return HudAction.Magic;
                    case 3:return HudAction.Guard;
                    case 4:return HudAction.Dodge;
                    case 5:return HudAction.Potion;
                }
            }
            return Stats.Contains(p)?HudAction.Blocked:HudAction.None;
        }
        public Vector2 ClampJoy(Vector2 p)
        {
            float r=Joy.width*.5f;
            return new Vector2(Mathf.Clamp(p.x,JoyZone.xMin+r,JoyZone.xMax-r),Mathf.Clamp(p.y,JoyZone.yMin+r,JoyZone.yMax-r));
        }
    }
}
