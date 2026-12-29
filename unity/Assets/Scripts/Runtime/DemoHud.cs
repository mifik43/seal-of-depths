using UnityEngine;
using System.Collections.Generic;

namespace SealUnity
{
    public enum HudAction { None, Blocked, Use, Attack, Magic, Dodge, Guard, Potion, Menu, Train, Buy, Quality, Camera, Travel, Map, Inventory, Ascend, Descend, MainMenu }
    public sealed class DemoHud : MonoBehaviour
    {
        public DemoBootstrap Game;
        GUIStyle panel,title,body,small,hint,button,micro;
        string lastMessage;float toastUntil;
        Texture2D bg,ring,orb;
        Texture2D[] icons=new Texture2D[6], cooldownRings=new Texture2D[13];
        bool menu,map;
        struct DamageMark {public Vector3 at;public int damage;public float start;}
        readonly List<DamageMark> marks=new List<DamageMark>();
        public void ShowDamage(Vector3 at,int damage){if(marks.Count>=12)marks.RemoveAt(0);marks.Add(new DamageMark{at=at,damage=damage,start=Time.unscaledTime});}
        void DrawWorldCombat()
        {
            foreach(var e in Game.VisibleEnemies()){
                var q=Game.Hero.Eyes.WorldToScreenPoint(e.transform.position+Vector3.up*(e.Boss?2.48f:1.96f));
                if(q.z<=0)continue;var pos=ToLogical(q);
                if(pos.x<0||pos.x>W||pos.y<0||pos.y>H)continue;
                var r=new Rect(pos.x-26,pos.y-7,52,6);Fill(r,new Color(.05f,.06f,.08f,.9f));
                Fill(new Rect(r.x,r.y,r.width*e.Hp/Mathf.Max(1f,e.MaxHp),r.height),e.WindingUp?new Color(1,.51f,.12f):new Color(.83f,.22f,.30f));
            }
            for(int i=marks.Count-1;i>=0;i--){
                var mark=marks[i];float age=Time.unscaledTime-mark.start;
                if(age>.85f){marks.RemoveAt(i);continue;}
                var q=Game.Hero.Eyes.WorldToScreenPoint(mark.at+Vector3.up*age*.8f);if(q.z<=0)continue;
                var at=ToLogical(q);if(at.x<0||at.x>W||at.y<0||at.y>H)continue;
                var prev=GUI.color;GUI.color=new Color(1,.82f,.34f,1-age/.85f);
                GUI.Label(new Rect(at.x-30,at.y-15,60,30),mark.damage.ToString(),title);GUI.color=prev;
            }
        }
        public bool MenuOpen=>menu||map||Game.CreationOpen||(Game.MainMenu!=null&&Game.MainMenu.InputBlocked)||(Game.TradeHud!=null&&Game.TradeHud.InputBlocked)||(Game.CraftHud!=null&&Game.CraftHud.InputBlocked);
        public void ClosePanels(){menu=map=false;}
        // Coordinates in a safe-area-relative logical canvas. Drawing and hit testing
        // use the same rectangles, including notches and orientation changes.
        Rect Safe=>Screen.safeArea.width>0&&Screen.safeArea.height>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale
        {
            get {
                var a=Safe;bool touch=Game?.Hero?.TouchMode??false;
                return LayoutScale(a.width,a.height,touch);
            }
        }
        public static float LayoutScale(float width,float height,bool touch)=>Mathf.Max(.2f,Mathf.Min(width/(touch?620f:940f),height/(touch?360f:580f)));
        float W=>Safe.width/Scale;
        float H=>Safe.height/Scale;
        Vector2 ToLogical(Vector2 p)=>new Vector2((p.x-Safe.x)/Scale,(Safe.yMax-p.y)/Scale);
        Rect Stats=>new Rect(80,8,138,72);
        Rect MiniMap=>new Rect(8,8,68,68);
        Rect Quest=>new Rect(222,5,Mathf.Max(80,W-426),46);
        Rect MenuButton=>new Rect(W-49,8,41,44);
        Rect HeroButton=>new Rect(W-96,8,44,44);
        Rect CameraButton=>new Rect(W-190,8,44,44);
        Rect TravelButton=>new Rect(12,H-160,98,40);
        Rect MapButton=>new Rect(W-143,8,44,44);
        Rect MapClose=>new Rect(W-105,12,95,48);
        Rect Joy=>new Rect(12,H-112,100,100);
        Rect Ascend=>new Rect(122,H-120,54,54);
        Rect Descend=>new Rect(122,H-62,54,54);
        Rect Target=>new Rect(W*.5f-102,H*.51f,204,32);
        Rect Message=>new Rect(Mathf.Max(180,W*.23f),H-51,Mathf.Max(108,W-416),45);
        Rect Action(int index)=>ActionRect(W,H,index);
        public static Rect ActionRect(float width,float height,int index)
        {
            // Portrait fallback retains larger physical targets. Normal Android
            // gameplay is landscape and uses a smaller, less obstructive arc.
            if(height>width)switch(index){
                case 0:return new Rect(width-232,height-180,70,70);
                case 1:return new Rect(width-98,height-98,86,86);
                case 2:return new Rect(width-84,height-180,70,70);
                case 3:return new Rect(width-158,height-180,70,70);
                case 4:return new Rect(width-173,height-88,70,70);
                default:return new Rect(width-247,height-88,70,70);
            }
            switch(index){
                case 0:return new Rect(width-204,height-151,58,58);
                case 1:return new Rect(width-86,height-86,76,76);
                case 2:return new Rect(width-76,height-161,60,60);
                case 3:return new Rect(width-140,height-151,58,58);
                case 4:return new Rect(width-151,height-79,58,58);
                default:return new Rect(width-215,height-70,58,58);
            }
        }
        Rect Modal=>new Rect((W-Mathf.Min(W-24,450))*.5f,(H-340)*.5f,Mathf.Min(W-24,450),340);
        Rect ModalAction(int i){var m=Modal;return new Rect(m.x+14,m.y+128+i*50,m.width-28,44);}
        void CreateStyles()
        {
            bg=new Texture2D(1,1,TextureFormat.RGBA32,false);
            bg.SetPixel(0,0,new Color(.035f,.055f,.075f,.91f));bg.Apply();
            ring=new Texture2D(96,96,TextureFormat.RGBA32,false);
            var pixels=new Color32[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(47.5f,47.5f));
                pixels[y*96+x]=d<46?new Color32(222,192,132,(byte)(d>43?200:45)):new Color32(0,0,0,0);
            }
            ring.SetPixels32(pixels);ring.Apply();
            orb=Texture("Action orb",(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y),alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1f,r));
                float glow=Mathf.Clamp01(.20f+.42f*(y+1)*.5f+.28f*(1-r));
                return new Color(glow,glow,glow,alpha*.89f);
            });
            for(int i=0;i<6;i++){int index=i;icons[i]=Texture("Original skill icon "+i,(x,y)=>new Color(1,1,1,IconAlpha(index,new Vector2(x,y))));}
            for(int i=0;i<=12;i++){int step=i;cooldownRings[i]=Texture("Cooldown arc "+i,(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y),angle=(Mathf.Atan2(x,y)+Mathf.PI*2)%(Mathf.PI*2);
                return new Color(1,.76f,.35f,r>.82f&&r<.97f&&angle<step*Mathf.PI/6?1:0);
            });}
            panel=new GUIStyle(GUI.skin.box);panel.normal.background=bg;
            panel.padding=new RectOffset(10,10,8,8);
            title=new GUIStyle(GUI.skin.label){fontSize=18,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.97f,.81f,.46f);
            body=new GUIStyle(GUI.skin.label){fontSize=16,wordWrap=true};body.normal.textColor=new Color(.93f,.96f,.98f);
            small=new GUIStyle(body){fontSize=13};micro=new GUIStyle(body){fontSize=11,alignment=TextAnchor.MiddleCenter,wordWrap=false};
            hint=new GUIStyle(body){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            button=new GUIStyle(GUI.skin.button){fontSize=18,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};
            button.normal.textColor=Color.white;
        }
        static Texture2D Texture(string name,System.Func<float,float,Color> paint)
        {
            const int size=96;var t=new Texture2D(size,size,TextureFormat.RGBA32,false){name=name,filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
            var p=new Color[size*size];
            for(int y=0;y<size;y++)for(int x=0;x<size;x++)p[y*size+x]=paint(2f*x/(size-1)-1,2f*y/(size-1)-1);
            t.SetPixels(p);t.Apply(false,true);return t;
        }
        static float Segment(Vector2 p,Vector2 a,Vector2 b)
        {
            var d=b-a;return Vector2.Distance(p,a+d*Mathf.Clamp01(Vector2.Dot(p-a,d)/Mathf.Max(.001f,d.sqrMagnitude)));
        }
        static float IconAlpha(int index,Vector2 p)
        {
            float d=100;void Line(float ax,float ay,float bx,float by){d=Mathf.Min(d,Segment(p,new Vector2(ax,ay),new Vector2(bx,by)));}
            switch(index){
                case 0: Line(-.42f,0,.42f,0);Line(0,-.42f,0,.42f);Line(-.42f,.42f,-.42f,.21f);Line(-.42f,.42f,-.21f,.42f);Line(.42f,-.42f,.42f,-.21f);Line(.42f,-.42f,.21f,-.42f);break;
                case 1: Line(-.35f,-.35f,.48f,.48f);Line(-.34f,.03f,.03f,-.34f);Line(.16f,.48f,.48f,.48f);Line(.48f,.48f,.48f,.15f);break;
                case 2: for(int i=0;i<8;i++){float a=i*Mathf.PI/4;Line(Mathf.Cos(a)*.12f,Mathf.Sin(a)*.12f,Mathf.Cos(a)*.48f,Mathf.Sin(a)*.48f);}break;
                case 3:Line(-.42f,.36f,.42f,.36f);Line(.42f,.36f,.35f,-.15f);Line(.35f,-.15f,0,-.44f);Line(0,-.44f,-.35f,-.15f);Line(-.35f,-.15f,-.42f,.36f);Line(0,.27f,0,-.29f);break;
                case 4:Line(-.5f,.2f,.0f,.2f);Line(-.18f,.42f,.05f,.2f);Line(-.18f,-.02f,.05f,.2f);Line(-.05f,-.25f,.46f,-.25f);Line(.20f,-.02f,.46f,-.25f);Line(.20f,-.48f,.46f,-.25f);break;
                default:Line(-.22f,.40f,.22f,.40f);Line(-.13f,.40f,-.13f,.15f);Line(.13f,.40f,.13f,.15f);Line(-.13f,.15f,-.35f,-.14f);Line(.13f,.15f,.35f,-.14f);Line(-.35f,-.14f,-.24f,-.40f);Line(.35f,-.14f,.24f,-.40f);Line(-.24f,-.40f,.24f,-.40f);Line(-.17f,-.14f,.17f,-.14f);break;
            }
            return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.083f,d));
        }
        static bool CircleContains(Rect r,Vector2 p)=>Vector2.Distance(p,r.center)<=r.width*.5f;
        void DrawOrb(int index,Color tint,string label,float ready)
        {
            var r=Action(index);var old=GUI.color;GUI.color=tint;GUI.DrawTexture(r,orb);
            GUI.color=Color.white;GUI.DrawTexture(r,ring);
            GUI.DrawTexture(new Rect(r.x+r.width*.16f,r.y+r.height*.12f,r.width*.68f,r.height*.68f),icons[index]);
            int step=Mathf.RoundToInt(Mathf.Clamp01(ready)*12);GUI.DrawTexture(r,cooldownRings[step]);
            if(!string.IsNullOrEmpty(label))GUI.Label(new Rect(r.x,r.y+r.height*.66f,r.width,r.height*.3f),label,micro);GUI.color=old;
        }
        void DrawMiniMap()
        {
            var r=MiniMap;Fill(r,new Color(.025f,.05f,.08f,.50f));
            var position=Game.Hero.transform.position;
            float offset=Game.ZoneOffset;
            float span=Game.IsMinorTown?42:Game.IsCapital?66:Game.IsRegion?48:Game.IsRealmDungeon?36:Game.Area==DemoArea.Town?70:Game.Area==DemoArea.Forest?44:Game.Area==DemoArea.Vault?36:24;
            Vector2 Point(Vector3 at)=>new Vector2(r.center.x+(at.x-offset)/span*(r.width-12),r.center.y-at.z/span*(r.height-12));
            Fill(new Rect(r.x+5,r.y+5,r.width-10,r.height-10),new Color(.14f,.26f,.31f,.55f));
            var lane=new Rect(r.center.x-7,r.y+7,14,r.height-14);Fill(lane,new Color(.61f,.54f,.39f,.8f));
            if(Game.Area==DemoArea.Vault)foreach(float z in new[]{-6f,4f}){var point=Point(new Vector3(offset,0,z));Fill(new Rect(r.x+7,point.y-1,r.width*.31f,3),Color.gray);Fill(new Rect(r.xMax-7-r.width*.31f,point.y-1,r.width*.31f,3),Color.gray);}
            foreach(var e in Game.VisibleEnemies()){
                var q=Point(e.transform.position);Fill(new Rect(q.x-3,q.y-3,6,6),new Color(.95f,.25f,.24f));
            }
            var p=Point(position);Fill(new Rect(p.x-4,p.y-4,8,8),new Color(.28f,.96f,.86f));GUI.Label(new Rect(r.x+5,r.y+2,r.width-10,15),"↑",micro);
        }
        public HudAction TouchHit(Vector2 screen)
        {
            if(Game.TradeHud!=null&&Game.TradeHud.InputBlocked||Game.CraftHud!=null&&Game.CraftHud.InputBlocked||Game.MainMenu!=null&&Game.MainMenu.InputBlocked)return HudAction.Blocked;
            var p=ToLogical(screen);
            if(map)return MapClose.Contains(p)?HudAction.Map:HudAction.Blocked;
            if(menu){
                for(int i=0;i<4;i++)if(ModalAction(i).Contains(p))return new[]{HudAction.Train,HudAction.Buy,HudAction.Inventory,HudAction.Menu}[i];
                return HudAction.Blocked;
            }
            if(MenuButton.Contains(p))return HudAction.MainMenu;
            if(HeroButton.Contains(p))return HudAction.Menu;
            if(CameraButton.Contains(p))return HudAction.Camera;
            if(MapButton.Contains(p)||MiniMap.Contains(p)||Quest.Contains(p))return HudAction.Map;
            if(Game.Hero.CanAdjustHeight){if(Ascend.Contains(p))return HudAction.Ascend;if(Descend.Contains(p))return HudAction.Descend;if(TravelButton.Contains(p))return HudAction.Travel;}
            if(Game.Hero.TouchMode){
                for(int i=0;i<6;i++)if((i!=0||Game.Hero.Target)&&CircleContains(Action(i),p))return new[]{HudAction.Use,HudAction.Attack,HudAction.Magic,HudAction.Guard,HudAction.Dodge,HudAction.Potion}[i];
            }
            if(Stats.Contains(p))return HudAction.Blocked;
            return HudAction.None;
        }
        public bool InJoystick(Vector2 screen)=>Joy.Contains(ToLogical(screen));
        public void Dispatch(HudAction a)
        {
            if(a==HudAction.MainMenu){Game.MainMenu.Show();return;}
            if(a==HudAction.Menu){menu=!menu;if(menu)Cursor.lockState=CursorLockMode.None;return;}
            if(a==HudAction.Quality){Game.CycleQuality();Game.SetMessage("Графика: "+Game.QualityName);return;}
            if(a==HudAction.Camera){Game.Hero.ToggleCamera();return;}
            if(a==HudAction.Map){map=!map;return;}
            if(a==HudAction.Travel){Game.Hero.ToggleTravel();return;}
            if(a==HudAction.Inventory){menu=false;Game.TradeHud.ShowInventory();return;}
            if(a==HudAction.Train){Game.Train();return;}
            if(a==HudAction.Buy){Game.BuyPotion();return;}
            if(menu)return;
            switch(a){
                case HudAction.Use: Game.Hero.UseTarget();break;
                case HudAction.Attack:Game.Hero.Attack(false);break;
                case HudAction.Magic:Game.Hero.Attack(true);break;
                case HudAction.Guard:Game.Hero.Guard();break;
                case HudAction.Dodge:Game.Hero.Dodge();break;
                case HudAction.Potion:Game.Drink();break;
            }
        }
        void Box(Rect r)=>GUI.Box(r,GUIContent.none,panel);
        void Fill(Rect r,Color color){Color before=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=before;}
        void Bar(Rect r,float value,float max,Color c,string caption)
        {
            Fill(r,new Color(.11f,.16f,.21f));Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value/Mathf.Max(1,max)),r.height),c);
            GUI.Label(r,caption,hint);
        }
        void CompactBar(Rect r,float value,float max,Color c,string caption)
        {
            Fill(r,new Color(.06f,.09f,.13f,.64f));Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value/Mathf.Max(1,max)),r.height),c);
            GUI.Label(r,caption,micro);
        }
        void Btn(Rect r,string label,HudAction a,Color tint,bool touch)
        {
            Color previous=GUI.backgroundColor;GUI.backgroundColor=tint;
            if(touch)GUI.Box(r,label,button);else if(GUI.Button(r,label,button))Dispatch(a);
            GUI.backgroundColor=previous;
        }
        void OnGUI()
        {
            if(Game==null||Game.Hero==null||Game.CreationOpen||(Game.TradeHud!=null&&Game.TradeHud.Open)||(Game.CraftHud!=null&&Game.CraftHud.Open)||(Game.MainMenu!=null&&Game.MainMenu.Open))return;
            if(panel==null)CreateStyles();
            float s=Scale,w=W,h=H;var a=Safe;bool touch=Game.Hero.TouchMode;
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(a.x,Screen.height-a.yMax,0),Quaternion.identity,new Vector3(s,s,1))*old;
            var p=Game.Progress;DrawWorldCombat();DrawMiniMap();Rect r=Stats;
            Fill(r,new Color(.03f,.055f,.08f,.35f));
            GUI.Label(new Rect(r.x+3,r.y+1,r.width-6,19),"Ур. "+p.Level+"  ◈ "+p.Gold,small);
            CompactBar(new Rect(r.x+3,r.y+20,r.width-6,12),p.Hp,p.MaxHp,new Color(.70f,.12f,.18f,.90f),"HP "+p.Hp);
            CompactBar(new Rect(r.x+3,r.y+33,r.width-6,12),p.Mana,p.MaxMana,new Color(.15f,.44f,.83f,.90f),"MP "+p.Mana);
            CompactBar(new Rect(r.x+3,r.y+46,r.width-6,12),Game.Hero.Stamina,100,new Color(.18f,.60f,.39f,.90f),"Силы "+Mathf.RoundToInt(Game.Hero.Stamina));
            CompactBar(new Rect(r.x+3,r.y+59,r.width-6,10),p.Xp,p.XpGoal,new Color(.66f,.46f,.15f,.90f),"XP");
            r=Quest;GUI.Label(new Rect(r.x,r.y,r.width,19),Game.AreaName,small);
            GUI.Label(new Rect(r.x,r.y+19,r.width,26),Game.QuestText,micro);
            Btn(MenuButton,"☰",HudAction.MainMenu,new Color(.20f,.30f,.39f,.75f),touch);
            Btn(HeroButton,p.SkillPoints>0?"+"+p.SkillPoints:"Герой",HudAction.Menu,new Color(.55f,.39f,.20f,.75f),touch);
            Btn(CameraButton,"Вид",HudAction.Camera,new Color(.27f,.47f,.56f,.75f),touch);
            Btn(MapButton,"Карта",HudAction.Map,new Color(.25f,.46f,.40f,.75f),touch);
            if(Game.InWater)CompactBar(new Rect(w*.50f-72,52,144,15),Game.Hero.Air,Game.Hero.MaxAir,new Color(.20f,.75f,.89f,.92f),"Воздух "+Mathf.CeilToInt(Game.Hero.Air)+" с");
            if(Game.Hero.NearEnemy){
                var e=Game.Hero.NearEnemy;var er=new Rect(w*.5f-90,Game.InWater?72:52,180,28);
                GUI.Label(new Rect(er.x,er.y,er.width,15),e.Title+(e.Armoured?" · БРОНЯ":e.WindingUp?" !!":""),micro);
                CompactBar(new Rect(er.x+5,er.y+15,er.width-10,12),e.Hp,e.MaxHp,new Color(.73f,.16f,.23f,.90f),e.Hp+"/"+e.MaxHp);
            }
            if(!Game.Hero.Tactical)GUI.Label(new Rect(w*.5f-14,h*.5f-14,28,28),"+",hint);
            if(Game.Hero.Target)GUI.Label(Target,Game.Hero.Target.caption+(touch?"":" · E"),hint);
            if(lastMessage!=Game.Message){lastMessage=Game.Message;toastUntil=Time.unscaledTime+4f;}
            if(Time.unscaledTime<toastUntil&&!string.IsNullOrEmpty(lastMessage)){
                Fill(Message,new Color(.03f,.05f,.08f,.35f));
                GUI.Label(new Rect(Message.x+3,Message.y+1,Message.width-6,Message.height-2),lastMessage,small);
            }
            if(touch){
                var j=Joy;GUI.DrawTexture(j,ring);
                var stick=Game.Hero.TouchJoystick;var center=j.center+new Vector2(stick.x,-stick.y)*28;
                GUI.DrawTexture(new Rect(center.x-20,center.y-20,40,40),ring);
                if(Game.Hero.CanAdjustHeight){
                    Btn(TravelButton,Game.Hero.TravelAction,HudAction.Travel,new Color(.32f,.50f,.65f,.7f),touch);
                    Btn(Ascend,"↑",HudAction.Ascend,new Color(.30f,.48f,.65f,.7f),touch);
                    Btn(Descend,"↓",HudAction.Descend,new Color(.30f,.48f,.65f,.7f),touch);
                    GUI.Label(new Rect(115,h-177,100,38),Game.Hero.HeightCaption,small);
                }
                Color[] colors={new Color(.31f,.53f,.48f),new Color(.71f,.24f,.22f),new Color(.45f,.34f,.78f),new Color(.22f,.44f,.65f),new Color(.37f,.49f,.31f),new Color(.62f,.35f,.48f)};
                for(int i=0;i<6;i++){
                    if(i==0&&!Game.Hero.Target)continue;
                    float ready=(i==1||i==2)?1-Mathf.Clamp01(Game.Hero.AttackCooldown/.8f):1;
                    if(i==2&&p.Mana<12||i==5&&p.Potions==0)ready=0;
                    DrawOrb(i,colors[i],i==5?p.Potions.ToString():"",ready);
                }
            }else GUI.Label(new Rect(12,h-40,w-24,31),"WASD · Shift бег · ЛКМ удар · E действие · Q магия · PageUp/PageDown высота · Esc меню",body);
            if(Game.Hero.Guarding)GUI.Label(new Rect(w*.5f-90,h*.5f-28,180,25),"ЗАЩИТА",hint);
            if(map)DrawAtlas(w,h,touch);
            if(menu){
                Fill(new Rect(0,0,w,h),new Color(0,0,0,.62f));r=Modal;Box(r);
                GUI.Label(new Rect(r.x+14,r.y+10,r.width-28,31),Game.ActiveName+" · ур. "+p.Level,title);
                GUI.Label(new Rect(r.x+14,r.y+42,r.width-28,82),RealmRules.ClassName(p.Character.Class)+" · "+RealmRules.Name(p.Character.Origin)+" • Сила "+(p.Strength+p.Character.Strength)+"\nЗелья: "+p.Potions+"   •   Монеты: "+p.Gold+"   •   Очки: "+p.SkillPoints+"\n"+(p.SealFound?"Печать Лунного камня":"Печать ещё не найдена"),body);
                Btn(ModalAction(0),"Прокачать силу ("+p.SkillPoints+")",HudAction.Train,new Color(.6f,.46f,.21f),touch);
                Btn(ModalAction(1),"Купить зелье · 12 монет · в городе",HudAction.Buy,new Color(.2f,.5f,.4f),touch);
                Btn(ModalAction(2),"РЮКЗАК И ЭКИПИРОВКА",HudAction.Inventory,new Color(.3f,.5f,.5f),touch);
                Btn(ModalAction(3),"ВЕРНУТЬСЯ В ИГРУ",HudAction.Menu,new Color(.3f,.4f,.55f),touch);
            }
            GUI.matrix=old;
        }
        void DrawAtlas(float w,float h,bool touch)
        {
            Fill(new Rect(0,0,w,h),new Color(.035f,.055f,.08f,.96f));
            GUI.Label(new Rect(10,8,w-125,35),"АТЛАС · ПЕЧАТЬ "+Game.Campaign.Parts+"/4",title);
            Btn(MapClose,"Закрыть",HudAction.Map,new Color(.40f,.35f,.3f),touch);
            float cardWidth=(w-60)/4;float y=64;
            for(int i=0;i<4;i++){
                var k=(Kingdom)i;float x=12+i*(cardWidth+12);
                Rect r=new Rect(x,y,cardWidth,67);Box(r);
                GUI.Label(new Rect(r.x+5,r.y+4,r.width-10,23),RealmRules.Name(k),hint);
                GUI.Label(new Rect(r.x+5,r.y+27,r.width-10,38),RealmRules.Capital(k)+(Game.IsCapital&&Game.LocalRealm==k?" · здесь":""),small);
                Fill(new Rect(r.center.x-2,r.yMax,4,10),new Color(.75f,.57f,.30f));
                Rect outer=new Rect(x,142,cardWidth,54);Box(outer);GUI.Label(new Rect(x+5,146,cardWidth-10,46),RealmLore.Region(i+1)+(Game.Campaign.HasEvidence(k)?" ✓":""),small);
                Rect dungeon=new Rect(x,202,cardWidth,63);Box(dungeon);
                GUI.Label(new Rect(x+5,206,cardWidth-10,55),RealmLore.Dungeon(k)+(Game.Campaign.HasFragment(k)?" ✓":Game.Campaign.Briefed(k)?" · открыт":" · приказ"),small);
            }
            GUI.Label(new Rect(12,269,w-24,38),Game.IsMinorTown?"Поселение: "+RealmTowns.Names[Game.CurrentTown]+" · дороги ведут в соседний город и область.":"8 малых поселений · по 2 в каждой внешней области.",small);
            GUI.Label(new Rect(12,h-50,w-24,44),"Путевые камни соединяют зоны. Речной маршрут и прежние руины сохранены. Первая развилка Сената доступна после Печати.",small);
        }
        void OnDestroy(){if(bg)Destroy(bg);if(ring)Destroy(ring);if(orb)Destroy(orb);foreach(var t in icons)if(t)Destroy(t);foreach(var t in cooldownRings)if(t)Destroy(t);}
    }
}
