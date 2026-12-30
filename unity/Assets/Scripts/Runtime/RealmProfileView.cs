using UnityEngine;
using System;

namespace SealUnity
{
    /// Existing real hero progression presented in a private paper-doll studio.
    /// The view never mutates progression or unlocks rewards.
    public sealed class RealmProfileView : IDisposable
    {
        static readonly Color Night=new Color(.025f,.055f,.095f),Blue=new Color(.075f,.15f,.25f),Ink=new Color(.045f,.095f,.16f),
            Border=new Color(.34f,.39f,.43f),Gold=new Color(.83f,.65f,.34f),Bright=new Color(1,.87f,.59f),
            Ivory=new Color(.91f,.94f,.99f),Muted=new Color(.61f,.72f,.83f),Teal=new Color(.18f,.61f,.60f);
        GUIStyle left,center,right,heading;
        RealmInventoryPreview preview;
        DemoPalette palette;
        float nextSync,nextSnapshot;
        DemoProgress snapshotSource;
        RealmProfileSnapshot snapshot;
        bool open,painted,suspended;
        Rect paintedSafe;
        HeroProfilePage paintedPage;
        public bool Open=>open;
        public HeroProfilePage Page{get;private set;}=HeroProfilePage.Overview;
        public RealmInventoryPreview Preview=>preview;
        public void Show(DemoBootstrap game){open=true;suspended=false;Page=HeroProfilePage.Overview;painted=false;ReadSnapshot(game);Refresh(game);}
        public void Select(HeroProfilePage page,DemoBootstrap game)
        {
            if(!open||Page==page)return;
            Page=page;painted=false;ReadSnapshot(game);
            if(page!=HeroProfilePage.Overview)ReleasePreview();else Refresh(game);
        }
        public void Refresh(DemoBootstrap game)
        {
            if(!open||suspended||Page!=HeroProfilePage.Overview||game?.Progress?.Character==null){ReleasePreview();return;}
            if(!palette)palette=Resources.Load<DemoPalette>("Generated/DemoPalette");
            if(!palette)return;
            if(preview==null)preview=new RealmInventoryPreview();
            preview.Sync(game.Progress,palette);
            nextSync=Time.unscaledTime+.2f;
        }
        void ReadSnapshot(DemoBootstrap game)
        {snapshotSource=game?.Progress;snapshot=RealmProfileSnapshot.Read(snapshotSource,game?.Campaign,game?.ActiveName);nextSnapshot=Time.unscaledTime+.2f;}
        public void Tick(DemoBootstrap game)
        {
            if(!open||suspended)return;
            if(Time.unscaledTime>=nextSnapshot||snapshotSource!=game?.Progress)ReadSnapshot(game);
            if(Page==HeroProfilePage.Overview){if(Time.unscaledTime>=nextSync||preview==null)Refresh(game);preview?.Tick(Time.unscaledDeltaTime);}
        }
        public void Rotate(float degrees){if(open&&Page==HeroProfilePage.Overview)preview?.Rotate(degrees);}
        public void Invalidate(){painted=false;}
        public void Suspend(){suspended=true;painted=false;ReleasePreview();}
        public void Resume(){suspended=false;painted=false;}
        public void Dispose(){open=false;suspended=false;painted=false;Page=HeroProfilePage.Overview;snapshot=null;snapshotSource=null;ReleasePreview();}
        void ReleasePreview(){if(preview!=null){preview.Dispose();preview=null;}nextSync=0;}
        public bool CanHit(Rect safe)=>open&&!suspended&&painted&&paintedPage==Page&&safe.Equals(paintedSafe);
        public void MarkPainted(Rect safe){if(open&&!suspended){paintedSafe=safe;paintedPage=Page;painted=true;}}
        public HeroProfileHit Hit(RealmProfileLayout layout,Rect safe,Vector2 point)
        {
            if(!CanHit(safe))return HeroProfileHit.Blocked;
            return layout.Hit(Page,point.x,point.y);
        }
        static GUIStyle Style(TextAnchor align,FontStyle weight)=>new GUIStyle(GUI.skin.label){alignment=align,fontStyle=weight,
            wordWrap=false,richText=false,clipping=TextClipping.Clip,padding=new RectOffset(0,0,0,0)};
        void Init(){left=Style(TextAnchor.MiddleLeft,FontStyle.Normal);right=Style(TextAnchor.MiddleRight,FontStyle.Bold);
            center=Style(TextAnchor.MiddleCenter,FontStyle.Bold);heading=Style(TextAnchor.MiddleLeft,FontStyle.Bold);}
        static Rect R(ProfileRect r)=>new Rect(r.X,r.Y,r.W,r.H);
        static Rect Inset(Rect r,float n)=>new Rect(r.x+n,r.y+n,r.width-2*n,r.height-2*n);
        static void Paint(Rect r,Color color){if(r.width<=0||r.height<=0)return;var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;}
        static void Frame(Rect r,Color edge,Color fill,float width=1.5f){Paint(r,edge);Paint(Inset(r,width),fill);}
        static void Ornament(Rect r,Color color)
        {
            float n=Mathf.Min(13,Mathf.Min(r.width,r.height)*.13f);
            Paint(new Rect(r.x+3,r.y+3,n,2),color);Paint(new Rect(r.x+3,r.y+3,2,n),color);
            Paint(new Rect(r.xMax-n-3,r.y+3,n,2),color);Paint(new Rect(r.xMax-5,r.y+3,2,n),color);
            Paint(new Rect(r.x+3,r.yMax-5,n,2),color);Paint(new Rect(r.x+3,r.yMax-n-3,2,n),color);
            Paint(new Rect(r.xMax-n-3,r.yMax-5,n,2),color);Paint(new Rect(r.xMax-5,r.yMax-n-3,2,n),color);
        }
        static void Label(Rect r,string value,GUIStyle style,int font,Color color)
        {
            if(r.width<=0||r.height<=0)return;
            value=value??"";style.normal.textColor=color;style.fontSize=Math.Max(10,Math.Min(font,(int)r.height));
            var content=new GUIContent(value);
            int min=Math.Max(10,(int)(style.fontSize*.78f));
            while(style.fontSize>min&&style.CalcSize(content).x>r.width)style.fontSize--;
            if(style.CalcSize(content).x>r.width){int len=value.Length;
                while(len>0&&style.CalcSize(new GUIContent(value.Substring(0,len)+"…")).x>r.width)len--;
                content.text=len==0?"":value.Substring(0,len)+"…";
            }
            GUI.Label(r,content,style);
        }
        void Control(ProfileRect box,string title,bool selected,bool touch,int font,HudAction action,Action<HudAction> dispatch)
        {
            var r=R(box);Frame(r,selected?Bright:Gold,selected?new Color(.19f,.32f,.45f):Ink,selected?2:1.2f);
            if(selected)Paint(new Rect(r.x+3,r.y+3,r.width-6,2),Bright);
            Label(Inset(r,3),title,center,font,selected?Bright:Ivory);
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))dispatch(action);
        }
        void Metric(ProfileRect box,string title,string value,RealmProfileLayout layout)
        {
            var r=R(box);Frame(r,Border,Blue,1);float number=Mathf.Min(r.width*.35f,Mathf.Max(layout.BodyFont*3.1f,layout.Touch*.5f));
            Label(new Rect(r.x+4,r.y+1,r.width-number-9,r.height-2),title,left,layout.SmallFont,Muted);
            Label(new Rect(r.xMax-number-4,r.y+1,number,r.height-2),value,right,layout.BodyFont,Bright);
        }
        void Gauge(ProfileRect box,string name,int current,int max,Color tint,RealmProfileLayout l)
        {
            var r=R(box);Frame(r,Border,Ink,1);Paint(new Rect(r.x+2,r.y+2,(r.width-4)*Mathf.Clamp01(current/(float)Math.Max(1,max)),r.height-4),tint);
            Paint(new Rect(r.x+2,r.y+2,(r.width-4)*Mathf.Clamp01(current/(float)Math.Max(1,max)),1.5f),new Color(1,1,1,.28f));
            Label(Inset(r,2),name+"  "+current+" / "+max,center,l.SmallFont,Ivory);
        }
        void Milestone(ProfileRect box,HeroMilestone milestone,RealmProfileLayout l)
        {
            var r=R(box);Frame(r,milestone.Complete?Gold:Border,milestone.Complete?new Color(.095f,.23f,.27f):Blue,milestone.Complete?1.7f:1);
            float pad=Mathf.Max(4,l.Gap*.45f),track=Mathf.Max(4,Mathf.Min(9,r.height*.09f));
            var label=new Rect(r.x+pad,r.y+2,r.width*.65f-pad,r.height*.45f);
            var count=new Rect(label.xMax,r.y+2,r.xMax-label.xMax-pad,r.height*.45f);
            Label(label,milestone.Title,heading,l.BodyFont,milestone.Complete?Bright:Ivory);
            Label(count,milestone.Current+" / "+milestone.Total,right,l.BodyFont,Bright);
            Label(new Rect(r.x+pad,label.yMax,r.width-2*pad,r.height*.45f-track),milestone.Detail,left,l.SmallFont,Muted);
            var progress=new Rect(r.x+pad,r.yMax-pad-track,r.width-2*pad,track);Paint(progress,Ink);
            Paint(new Rect(progress.x,progress.y,progress.width*milestone.Fraction,progress.height),milestone.Complete?Gold:Teal);
        }
        public void Draw(RealmProfileLayout layout,Rect safe,DemoBootstrap game,bool touch,Action<HudAction> dispatch)
        {
            if(!open||suspended)return;
            if(snapshotSource!=game.Progress||snapshot==null)ReadSnapshot(game);
            var p=snapshot;if(p==null)return;
            if(heading==null)Init();
            var l=layout;Paint(R(l.Screen),Night);Frame(R(l.Screen.Inset(3)),Border,Night,1);Ornament(R(l.Screen.Inset(3)),Gold);
            Label(R(l.HeaderTitle),p.Name,heading,l.TitleFont,Bright);
            Label(R(l.HeaderSubtitle),p.ClassName+" · "+p.KingdomName,left,l.SmallFont,Muted);
            Control(l.Close,"Закрыть",false,touch,l.ButtonFont,HudAction.Menu,dispatch);
            Control(l.Tab(0),"Профиль",Page==HeroProfilePage.Overview,touch,l.ButtonFont,HudAction.ProfileOverview,dispatch);
            Control(l.Tab(1),p.SkillPoints>0?"Таланты · "+p.SkillPoints:"Таланты",false,touch,l.ButtonFont,HudAction.ProfileTalents,dispatch);
            Control(l.Tab(2),"Путь героя",Page==HeroProfilePage.Journey,touch,l.ButtonFont,HudAction.ProfileJourney,dispatch);
            if(Page==HeroProfilePage.Journey){for(int i=0;i<p.Journey.Length;i++)Milestone(l.Milestone(i),p.Journey[i],l);}
            else if(Page==HeroProfilePage.Overview){
                Frame(R(l.Portrait),Gold,Ink,1.8f);Ornament(R(l.Portrait),Gold);
                Label(R(l.PortraitTitle),"Ур. "+p.Level+"  ·  "+p.Gold+" монет",center,l.BodyFont,Bright);
                if(preview!=null&&preview.Texture)GUI.DrawTexture(R(l.PortraitArt),preview.Texture,ScaleMode.ScaleToFit,false);
                else Label(R(l.PortraitArt),"Облик недоступен",center,l.SmallFont,Muted);
                Control(l.RotateLeft,"‹",false,touch,l.TitleFont,HudAction.ProfileRotateLeft,dispatch);
                Control(l.RotateRight,"›",false,touch,l.TitleFont,HudAction.ProfileRotateRight,dispatch);
                Label(R(l.GearLine(0)),"Оружие: "+p.Weapon,left,l.SmallFont,Ivory);
                Label(R(l.GearLine(1)),"Доспех: "+p.Armor,left,l.SmallFont,Ivory);
                Label(R(l.GearLine(2)),"Крылья: "+p.Wings,left,l.SmallFont,Ivory);
                Frame(R(l.Stats),Gold,Ink,1.8f);Ornament(R(l.Stats),Gold);
                Gauge(l.Bar(0),"Здоровье",p.Hp,p.MaxHp,new Color(.53f,.16f,.24f),l);
                Gauge(l.Bar(1),"Мана",p.Mana,p.MaxMana,new Color(.12f,.40f,.66f),l);
                Gauge(l.Bar(2),"Опыт",p.Xp,p.XpGoal,new Color(.47f,.36f,.15f),l);
                Metric(l.Attribute(0),"Сила",p.Strength.ToString(),l);Metric(l.Attribute(1),"Ловкость",p.Agility.ToString(),l);
                Metric(l.Attribute(2),"Интеллект",p.Intellect.ToString(),l);Metric(l.Attribute(3),"Зоркость",p.Awareness.ToString(),l);
                // The same pre-critical, pre-rune value used by inventory.
                Metric(l.CombatStat(0),"Баз. удар",RealmInventoryArt.HitPower(game.Progress,false).ToString(),l);
                Metric(l.CombatStat(1),game.Progress.Character.Class==RealmClass.Healer?"Лечение":"Баз. магия",RealmInventoryArt.HitPower(game.Progress,true).ToString(),l);
                Metric(l.CombatStat(2),"Защита",p.Defense.ToString(),l);Metric(l.CombatStat(3),"Оружие","+"+p.EquipmentAttack,l);
            }
            if(Event.current.type==EventType.Repaint)MarkPainted(safe);
        }
    }
}
