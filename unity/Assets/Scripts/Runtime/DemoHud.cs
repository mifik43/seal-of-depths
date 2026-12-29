using UnityEngine;
using System.Collections.Generic;

namespace SealUnity
{
    public enum HudAction { None, Blocked, Use, Attack, Magic, Dodge, Guard, Potion, Menu, Train, Buy, Quality, Camera, Travel, Map, Inventory, Ascend, Descend, MainMenu, LearnTalent, AtlasMode, RunToggle, CycleTarget, Talent0=100 }
    public sealed class DemoHud : MonoBehaviour
    {
        public DemoBootstrap Game;
        GUIStyle panel,title,body,small,hint,button,micro,nav;
        string lastMessage;float toastUntil;
        Texture2D bg,ring,orb;
        Texture2D[] icons=new Texture2D[6], cooldownRings=new Texture2D[13];
        bool menu,map,atlasKingdoms;
        int selectedTalent;
        int lastLevel=-1;
        float levelUntil;
        Texture2D shade,navBg,provinceMap;
        readonly Dictionary<string,Texture2D> itemArt=new Dictionary<string,Texture2D>();
        GameObject mapRoot;
        readonly List<Bounds> mapWalls=new List<Bounds>();
        DemoInteractable[] mapMarkers=System.Array.Empty<DemoInteractable>();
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
                if(Game.Hero.LockedEnemy==e){Fill(new Rect(r.x-2,r.y-2,r.width+4,2),new Color(1,.79f,.24f));GUI.Label(new Rect(pos.x-45,pos.y-31,90,20),"Цель",micro);}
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
        public bool TryCloseOverlay(){if(!menu&&!map)return false;ClosePanels();Game.Hero.ClearInput();return true;}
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
        Rect Stats=>StatsRect(W,H);
        public static Rect StatsRect(float width,float height)=>new Rect(width*.5f-92,height>width?height-232:height-53,184,47);
        Rect MiniMap=>new Rect(8,8,90,90);
        Rect Quest=>new Rect(104,8,Mathf.Max(80,W-314),43);
        Rect BagButton=>new Rect(W-143,8,44,44);
        Rect MenuButton=>new Rect(W-49,8,41,44);
        Rect HeroButton=>new Rect(W-96,8,44,44);
        Rect CameraButton=>new Rect(W-190,8,44,44);
        Rect TravelButton=>new Rect(8,H-172,104,43);
        public static Rect RunRect(float width,float height,bool vertical)=>height>width?new Rect(8,height-(vertical?286:222),112,70):new Rect(8,height-(vertical?224:170),104,42);
        public static Rect TargetCycleRect(float width,float height)=>height>width?new Rect(width-128,height-260,116,70):new Rect(width-115,height-216,103,43);
        Rect RunButton=>RunRect(W,H,Game.Hero.CanAdjustHeight);
        Rect CycleButton=>TargetCycleRect(W,H);

        Rect MapClose=>new Rect(W-105,12,95,48);
        Rect AtlasToggle=>new Rect(W-220,12,108,48);
        Rect Joy=>new Rect(14,H-120,106,106);
        public float JoystickRadius=>43*Scale;
        public Vector2 ClampJoystickOrigin(Vector2 screen){
            var p=RealmControlSettings.FixedJoystick?Joy.center:ToLogical(screen);
            p.x=Mathf.Clamp(p.x,54,96);p.y=Mathf.Clamp(p.y,H-122,H-54);
            return new Vector2(Safe.x+p.x*Scale,Safe.yMax-p.y*Scale);
        }
        Rect Ascend=>new Rect(124,H-174,48,48);
        Rect Descend=>new Rect(124,H-122,48,48);
        Rect Target=>new Rect(W*.5f-98,H*.60f,196,27);
        Rect Message=>new Rect(W*.5f-94,H>W?H-271:H-88,188,32);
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
                case 0:return new Rect(width-205,height-151,56,56);
                case 1:return new Rect(width-87,height-89,77,77);
                case 2:return new Rect(width-70,height-160,60,60);
                case 3:return new Rect(width-141,height-153,57,57);
                case 4:return new Rect(width-150,height-83,56,56);
                default:return new Rect(width-215,height-72,56,56);
            }
        }
        public static Rect TalentNodeRect(float width,float height,int node){
            float tree=width*.69f, size=height>width?66:54;
            float x=18+(node%4+.5f)*(tree-35)/4-size*.5f;
            float y=61+(node/4)*(height>width?105:82);
            return new Rect(x,y,size,size);
        }
        Rect TalentNode(int i)=>TalentNodeRect(W,H,i);
        Rect LearnButton=>new Rect(W*.70f,H-60,W*.30f-12,46);
        Rect TalentClose=>new Rect(W-96,8,88,44);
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
                float glow=Mathf.Clamp01(.19f+.62f*(y+1)*.5f+.34f*(1-r)+.19f*Mathf.Exp(-35*(r-.76f)*(r-.76f)));
                return new Color(glow,glow,glow,alpha*.89f);
            });
            shade=Texture("Cooldown mask",(x,y)=>new Color(.025f,.040f,.075f,x*x+y*y<.9f?.68f:0));
            navBg=Texture("Brass navigation",(x,y)=>{
                float r=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));return new Color(.07f+.12f*(y+1),.12f+.12f*(y+1),.20f+.13f*(y+1),r<.93f?.88f:0);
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
            small=new GUIStyle(body){fontSize=13};micro=new GUIStyle(body){fontSize=11,alignment=TextAnchor.MiddleCenter,wordWrap=false,padding=new RectOffset(0,0,0,0)};
            hint=new GUIStyle(body){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            nav=new GUIStyle(hint){fontSize=13};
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
        Texture2D IconArt(string key){
            if(!itemArt.TryGetValue(key,out var t)){t=Resources.Load<Texture2D>("Textures/ui_item_"+key);itemArt[key]=t;}return t;
        }
        void DrawOrb(int index,Color tint,string label,float ready)
        {
            var r=Action(index);var old=GUI.color;GUI.color=tint;GUI.DrawTexture(r,orb);
            GUI.color=Color.white;GUI.DrawTexture(r,ring);
            var cls=Game.Progress.Character.Class;
            string art=index==1?cls==RealmClass.Archer?"bow":cls==RealmClass.Tank?"hammer":cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman?"staff":"sword":index==2?cls==RealmClass.Healer?"sun":"orb":index==5?"health":null;
            var sprite=art==null?null:IconArt(art);
            GUI.DrawTexture(new Rect(r.x+r.width*.12f,r.y+r.height*.04f,r.width*.76f,r.height*.68f),sprite?sprite:icons[index],ScaleMode.ScaleToFit,true);
            if(ready<.999f)GUI.DrawTexture(r,shade);
            int step=Mathf.RoundToInt(Mathf.Clamp01(ready)*12);GUI.DrawTexture(r,cooldownRings[step]);
            if(!string.IsNullOrEmpty(label))GUI.Label(new Rect(r.x,r.y+r.height*.62f,r.width,r.height*.34f),label,micro);
            if(ready<.999f&&(index==1||index==2)&&Game.Hero.AttackCooldown>0)
                GUI.Label(new Rect(r.x,r.y+r.height*.22f,r.width,r.height*.45f),Game.Hero.AttackCooldown.ToString("0.0"),hint);
            GUI.color=old;
        }
        GameObject CurrentMapRoot(){
            var world=Game.SceneWorld;
            return Game.IsMinorTown?world.MinorTowns[Game.CurrentTown]:
                Game.IsCapital?world.Capitals[(int)Game.LocalRealm]:
                Game.IsRegion?world.Regions[(int)Game.Area-(int)DemoArea.Crossroads]:
                Game.IsRealmDungeon?world.RealmDungeons[(int)Game.LocalRealm]:
                Game.Area==DemoArea.Vault?world.Vault:Game.Area==DemoArea.Ruins?world.Ruins:Game.Area==DemoArea.Forest?world.Forest:world.Town;
        }
        public void InvalidateMap(){mapRoot=null;}
        void CacheMap(){
            var root=CurrentMapRoot();if(root==mapRoot)return;
            mapRoot=root;mapWalls.Clear();mapMarkers=System.Array.Empty<DemoInteractable>();if(!root)return;
            mapMarkers=root.GetComponentsInChildren<DemoInteractable>(true);
            foreach(var c in root.GetComponentsInChildren<BoxCollider>(true)){
                if(c.isTrigger||c.GetComponentInParent<DemoEnemy>()||c.GetComponentInParent<DemoInteractable>())continue;
                var b=c.bounds;if(b.size.y<1.1f||Mathf.Max(b.size.x,b.size.z)>60||Mathf.Min(b.size.x,b.size.z)<.25f)continue;
                if(mapWalls.Count<180)mapWalls.Add(b);
            }
        }
        void DrawMiniMap()
        {
            if(Game.IsEarthWildland){DrawWildernessMap();return;}
            CacheMap();var r=MiniMap;Fill(r,new Color(.025f,.05f,.08f,.75f));
            var position=Game.Hero.transform.position;float offset=Game.ZoneOffset;
            float span=Game.IsMinorTown?42:Game.IsCapital?66:Game.IsRegion?48:Game.IsRealmDungeon?RealmDungeonLayout.Depth:Game.Area==DemoArea.Town?70:Game.Area==DemoArea.Forest?44:Game.Area==DemoArea.Vault?36:24;
            float inner=r.width-12;
            Vector2 Point(Vector3 at)=>new Vector2(r.center.x+(at.x-offset)/span*inner,r.center.y-at.z/span*inner);
            var border=new Rect(r.x+5,r.y+5,r.width-10,r.height-10);
            Fill(border,Game.InWater?new Color(.12f,.29f,.39f,.8f):new Color(.15f,.27f,.22f,.8f));
            foreach(var b in mapWalls){
                var q=Point(b.center);float bw=Mathf.Max(1,b.size.x/span*inner),bh=Mathf.Max(1,b.size.z/span*inner);
                float left=Mathf.Max(border.xMin,q.x-bw/2),top=Mathf.Max(border.yMin,q.y-bh/2),right=Mathf.Min(border.xMax,q.x+bw/2),bottom=Mathf.Min(border.yMax,q.y+bh/2);
                if(right>left&&bottom>top)Fill(new Rect(left,top,right-left,bottom-top),new Color(.63f,.57f,.44f,.83f));
            }
            foreach(var m in mapMarkers){
                if(!m||!m.gameObject.activeInHierarchy||m.Opened)continue;
                var q=Point(m.transform.position);if(!border.Contains(q))continue;
                bool gate=m.action==DemoInteraction.ToCapital||m.action==DemoInteraction.ToTown||m.action==DemoInteraction.ToRegion||m.action==DemoInteraction.ToMinorTown||m.action==DemoInteraction.ToRealmDungeon;
                Fill(new Rect(q.x-2,q.y-2,4,4),gate?new Color(.38f,.76f,1):m.action==DemoInteraction.Resource?new Color(.42f,.85f,.48f):new Color(1,.79f,.28f));
            }
            foreach(var e in Game.VisibleEnemies()){
                var q=Point(e.transform.position);if(border.Contains(q))Fill(new Rect(q.x-2,q.y-2,4,4),new Color(.95f,.25f,.24f));
            }
            var p=Point(position);p=new Vector2(Mathf.Clamp(p.x,border.xMin+4,border.xMax-4),Mathf.Clamp(p.y,border.yMin+4,border.yMax-4));
            var prev=GUI.matrix;GUIUtility.RotateAroundPivot(Game.Hero.transform.eulerAngles.y,p);
            GUI.Label(new Rect(p.x-9,p.y-10,18,20),"▲",hint);GUI.matrix=prev;
            GUI.Label(new Rect(r.x+5,r.y+2,r.width-10,15),"С",micro);
        }
        void DrawWildernessMap(){
            var r=MiniMap;Fill(r,new Color(.08f,.18f,.14f,.78f));
            var pos=Game.Hero.transform.position;
            float scale=r.width/144;
            float roadY=r.center.y+pos.z*scale;
            if(roadY>=r.yMin&&roadY<=r.yMax)Fill(new Rect(r.x,roadY-2,r.width,4),new Color(.72f,.60f,.39f));
            foreach(var site in RealmOpenWorldLayout.Sites){
                float x=r.center.x+(site.X-pos.x)*scale,z=roadY;
                if(x>=r.xMin&&x<=r.xMax&&z>=r.yMin&&z<=r.yMax)Fill(new Rect(x-3,z-3,6,6),new Color(.94f,.77f,.31f));
            }
            foreach(var e in Game.VisibleEnemies()){
                var q=new Vector2(r.center.x+(e.transform.position.x-pos.x)*scale,r.center.y-(e.transform.position.z-pos.z)*scale);
                if(r.Contains(q))Fill(new Rect(q.x-2,q.y-2,4,4),new Color(.95f,.25f,.24f));
            }
            var prev=GUI.matrix;GUIUtility.RotateAroundPivot(Game.Hero.transform.eulerAngles.y,r.center);
            GUI.Label(new Rect(r.center.x-10,r.center.y-10,20,20),"▲",hint);GUI.matrix=prev;
            GUI.Label(new Rect(r.x,r.y+2,r.width,15),"С",micro);
        }
        public HudAction TouchHit(Vector2 screen)
        {
            if(Game.TradeHud!=null&&Game.TradeHud.InputBlocked||Game.CraftHud!=null&&Game.CraftHud.InputBlocked||Game.MainMenu!=null&&Game.MainMenu.InputBlocked)return HudAction.Blocked;
            var p=ToLogical(screen);
            if(map)return MapClose.Contains(p)?HudAction.Map:Game.Stream&&Game.Stream.Active&&AtlasToggle.Contains(p)?HudAction.AtlasMode:HudAction.Blocked;
            if(menu){
                if(TalentClose.Contains(p))return HudAction.Menu;
                if(LearnButton.Contains(p))return HudAction.LearnTalent;
                for(int i=0;i<DemoProgress.TalentCount;i++)if(CircleContains(TalentNode(i),p))return (HudAction)((int)HudAction.Talent0+i);
                return HudAction.Blocked;
            }
            if(MenuButton.Contains(p))return HudAction.MainMenu;
            if(HeroButton.Contains(p))return HudAction.Menu;
            if(CameraButton.Contains(p))return HudAction.Camera;
            if(BagButton.Contains(p))return HudAction.Inventory;
            if(MiniMap.Contains(p))return HudAction.Map;
            if(Quest.Contains(p))return HudAction.Blocked;
            if(Game.Hero.CanAdjustHeight){if(Ascend.Contains(p))return HudAction.Ascend;if(Descend.Contains(p))return HudAction.Descend;if(TravelButton.Contains(p))return HudAction.Travel;}
            if(Game.Hero.TouchMode){
                if(RunButton.Contains(p))return HudAction.RunToggle;
                if(CycleButton.Contains(p))return HudAction.CycleTarget;
                for(int i=0;i<6;i++)if((i!=0||Game.Hero.Target)&&CircleContains(Action(i),p))return new[]{HudAction.Use,HudAction.Attack,HudAction.Magic,HudAction.Guard,HudAction.Dodge,HudAction.Potion}[i];
            }
            if(Stats.Contains(p))return HudAction.Blocked;
            return HudAction.None;
        }
        public bool InJoystick(Vector2 screen){
            var p=ToLogical(screen);return p.x>=0&&p.x<=122&&p.y>=H-142&&p.y<=H;
        }
        public void Dispatch(HudAction a)
        {
            if((int)a>=(int)HudAction.Talent0&&(int)a<(int)HudAction.Talent0+DemoProgress.TalentCount){selectedTalent=(int)a-(int)HudAction.Talent0;return;}
            if(a==HudAction.LearnTalent){if(menu&&Game.Progress.CanLearnTalent(selectedTalent))Game.LearnTalent(selectedTalent);return;}
            if(a==HudAction.MainMenu){Game.Hero.ClearInput();Game.MainMenu.Show();return;}
            if(a==HudAction.Menu){menu=!menu;Game.Hero.ClearInput();if(menu)Cursor.lockState=CursorLockMode.None;return;}
            if(a==HudAction.Quality){Game.CycleQuality();Game.SetMessage("Графика: "+Game.QualityName);return;}
            if(a==HudAction.Camera){Game.Hero.ToggleCamera();return;}
            if(a==HudAction.RunToggle){Game.Hero.ToggleRun();return;}
            if(a==HudAction.CycleTarget){Game.Hero.CycleTarget();return;}
            if(a==HudAction.AtlasMode){atlasKingdoms=!atlasKingdoms;return;}
            if(a==HudAction.Map){map=!map;atlasKingdoms=false;Game.Hero.ClearInput();return;}
            if(a==HudAction.Travel){Game.Hero.ToggleTravel();return;}
            if(a==HudAction.Inventory){menu=false;Game.Hero.ClearInput();Game.TradeHud.ShowInventory();return;}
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
            if(touch){var c=GUI.color;GUI.color=tint;GUI.DrawTexture(r,navBg);GUI.color=c;GUI.Label(r,label,nav);}
            else if(GUI.Button(r,label,button))Dispatch(a);
            GUI.backgroundColor=previous;
        }
        void OnGUI()
        {
            if(Game==null||Game.Hero==null||Game.CreationOpen||(Game.TradeHud!=null&&Game.TradeHud.Open)||(Game.CraftHud!=null&&Game.CraftHud.Open)||(Game.MainMenu!=null&&Game.MainMenu.Open))return;
            if(Game.Hero.TouchMode&&Event.current.type!=EventType.Repaint)return;
            if(panel==null)CreateStyles();
            float s=Scale,w=W,h=H;var a=Safe;bool touch=Game.Hero.TouchMode;
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(a.x,Screen.height-a.yMax,0),Quaternion.identity,new Vector3(s,s,1))*old;
            var p=Game.Progress;DrawWorldCombat();DrawMiniMap();Rect r=Stats;
            Fill(r,new Color(.03f,.055f,.08f,.57f));
            CompactBar(new Rect(r.x+3,r.y+2,r.width-6,14),p.Hp,p.MaxHp,new Color(.80f,.17f,.26f,.96f),"HP "+p.Hp+"/"+p.MaxHp);
            CompactBar(new Rect(r.x+3,r.y+17,r.width-6,14),p.Mana,p.MaxMana,new Color(.12f,.59f,.88f,.94f),"MP "+p.Mana+"/"+p.MaxMana);
            CompactBar(new Rect(r.x+3,r.y+32,r.width-6,6),Game.Hero.Stamina,100,new Color(.26f,.82f,.47f,.94f),"");
            CompactBar(new Rect(r.x+3,r.y+39,r.width-6,5),p.Xp,p.XpGoal,new Color(.98f,.66f,.22f,.96f),"");
            r=Quest;GUI.Label(new Rect(r.x,r.y,r.width,20),Game.AreaName+(Game.Atmosphere?" · "+Game.Atmosphere.ClockText+(Game.Atmosphere.IsNight?" · ночь":""):""),small);
            GUI.Label(new Rect(r.x,r.y+20,r.width,22),Game.QuestText,small);
            GUI.Label(new Rect(8,99,150,22),"Ур. "+p.Level+"  · "+p.Gold+" м.",small);
            Btn(MenuButton,"Меню",HudAction.MainMenu,new Color(.85f,.92f,1,.95f),touch);
            Btn(HeroButton,p.SkillPoints>0?"+"+p.SkillPoints:"Навык",HudAction.Menu,new Color(1,.80f,.40f,1),touch);
            Btn(CameraButton,"Вид",HudAction.Camera,new Color(.70f,.89f,1,.90f),touch);
            Btn(BagButton,"Сумка",HudAction.Inventory,new Color(.83f,.96f,.79f,.92f),touch);
            if(lastLevel<0)lastLevel=p.Level;
            else if(p.Level>lastLevel){lastLevel=p.Level;levelUntil=Time.unscaledTime+5;}
            if(Time.unscaledTime<levelUntil)GUI.Label(new Rect(w*.5f-140,h*.28f,280,29),"НОВЫЙ УРОВЕНЬ · "+p.Level+"  ✦",title);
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
                Btn(RunButton,(Game.Hero.RunRequested||Game.Hero.Running)?"Бег":"Шаг",HudAction.RunToggle,new Color(.72f,.89f,.72f,.85f),touch);
                Btn(CycleButton,Game.Hero.LockedEnemy?"Цель · след.":"Цель",HudAction.CycleTarget,new Color(.73f,.84f,1,.85f),touch);
                var j=Joy;if(Game.Hero.JoystickHeld)j.center=ToLogical(Game.Hero.JoystickOrigin);
                var color=GUI.color;GUI.color=new Color(.30f,.65f,.82f,.55f);GUI.DrawTexture(j,orb);GUI.color=Color.white;GUI.DrawTexture(j,ring);
                var stick=Game.Hero.TouchJoystick;var center=j.center+new Vector2(stick.x,-stick.y)*43;
                var thumb=new Rect(center.x-22,center.y-22,44,44);GUI.color=new Color(.44f,.78f,.94f,.95f);GUI.DrawTexture(thumb,orb);GUI.color=Color.white;GUI.DrawTexture(thumb,ring);
                GUI.color=color;if(Game.Hero.Running)GUI.Label(new Rect(j.x,j.y-19,j.width,20),"БЕГ",micro);
                if(Game.Hero.CanAdjustHeight){
                    Btn(TravelButton,Game.Hero.TravelAction,HudAction.Travel,new Color(.32f,.50f,.65f,.7f),touch);
                    Btn(Ascend,"↑",HudAction.Ascend,new Color(.30f,.48f,.65f,.7f),touch);
                    Btn(Descend,"↓",HudAction.Descend,new Color(.30f,.48f,.65f,.7f),touch);
                    GUI.Label(new Rect(122,h-198,112,22),Game.Hero.HeightCaption,small);
                }
                Color[] colors={new Color(.31f,.53f,.48f),new Color(.71f,.24f,.22f),new Color(.45f,.34f,.78f),new Color(.22f,.44f,.65f),new Color(.37f,.49f,.31f),new Color(.62f,.35f,.48f)};
                for(int i=0;i<6;i++){
                    if(i==0&&!Game.Hero.Target)continue;
                    float ready=(i==1||i==2)?1-Mathf.Clamp01(Game.Hero.CooldownFraction):1;
                    if(i==2&&p.Mana<12||i==5&&p.Potions==0)ready=0;
                    string label=i==0?"Действие":i==1?p.Character.Class==RealmClass.Archer?"Выстрел":"Удар":i==2?p.Character.Class==RealmClass.Healer?"Лечение":"Магия":i==3?"Щит":i==4?"Уворот":"Зелье "+p.Potions;
                    DrawOrb(i,colors[i],label,ready);
                }
            }else GUI.Label(new Rect(12,h-40,w-24,31),"WASD · Shift бег · ЛКМ удар · E действие · Q магия · PageUp/PageDown высота · Esc меню",body);
            if(Game.Hero.Guarding)GUI.Label(new Rect(w*.5f-90,h*.5f-28,180,25),"ЗАЩИТА",hint);
            if(map)DrawAtlas(w,h,touch);
            if(menu)DrawTalents(w,h,touch);
            GUI.matrix=old;
        }
        void DrawTalents(float w,float h,bool touch){
            Fill(new Rect(0,0,w,h),new Color(.025f,.045f,.085f,.98f));
            var p=Game.Progress;GUI.Label(new Rect(12,7,w-120,28),Game.ActiveName+" · "+RealmRules.ClassName(p.Character.Class)+" · Навыки",title);
            GUI.Label(new Rect(12,36,w*.68f,22),"Свободно: "+p.SkillPoints+"  ·  Ур. "+p.Level+"  ·  Сила "+(p.Strength+p.Character.Strength),small);
            Btn(TalentClose,"Назад",HudAction.Menu,new Color(.75f,.89f,1),touch);
            Color[] branch={new Color(.86f,.36f,.25f),new Color(.34f,.65f,.85f),new Color(.61f,.41f,.93f),new Color(.33f,.80f,.53f)};
            for(int i=4;i<DemoProgress.TalentCount;i++){
                var a=TalentNode(i-4);var b=TalentNode(i);
                Fill(new Rect(a.center.x-2,a.yMax+15,4,Mathf.Max(1,b.yMin-a.yMax-15)),p.TalentRank(i-4)>0?branch[i%4]:new Color(.25f,.30f,.38f));
            }
            for(int i=0;i<DemoProgress.TalentCount;i++){
                var r=TalentNode(i);bool learned=p.TalentRank(i)>0,available=p.CanLearnTalent(i);var c=GUI.color;
                GUI.color=learned||available?branch[i%4]:new Color(.26f,.31f,.42f,.72f);GUI.DrawTexture(r,orb);GUI.color=Color.white;GUI.DrawTexture(r,ring);
                if(selectedTalent==i)GUI.DrawTexture(r,cooldownRings[12]);
                var art=IconArt(new[]{"sword","plate","orb","compass"}[i%4]);
                GUI.DrawTexture(new Rect(r.x+8,r.y+3,r.width-16,r.height-19),art?art:icons[new[]{1,3,2,4}[i%4]],ScaleMode.ScaleToFit,true);
                if(!learned&&!available)GUI.DrawTexture(r,shade);
                GUI.Label(new Rect(r.x,r.y+r.height*.60f,r.width,r.height*.37f),learned?p.TalentRank(i).ToString():available?"+":"×",micro);
                GUI.Label(new Rect(r.center.x-48,r.yMax,96,17),DemoProgress.TalentNames[i],micro);GUI.color=c;
                if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))selectedTalent=i;
            }
            float x=w*.70f,rw=w-x-12;var detail=new Rect(x,62,rw,h-132);
            Box(detail);int sel=selectedTalent;
            GUI.Label(new Rect(x+8,68,rw-16,40),DemoProgress.TalentNames[sel],title);
            GUI.Label(new Rect(x+8,110,rw-16,65),DemoProgress.TalentEffects[sel]+" за ранг\nРанг: "+p.TalentRank(sel),body);
            string requirement=p.CanLearnTalent(sel)?"Можно изучить · 1 очко":p.SkillPoints==0?"Нужно очко навыка":p.Level<DemoProgress.TalentLevel(sel)?"Нужен уровень "+DemoProgress.TalentLevel(sel):sel>=4&&p.TalentRank(sel-4)==0?"Сначала: "+DemoProgress.TalentNames[sel-4]:"Максимальный ранг";
            GUI.Label(new Rect(x+8,180,rw-16,73),requirement,small);
            Btn(LearnButton,p.CanLearnTalent(sel)?"Изучить · 1":"Недоступно",HudAction.LearnTalent,p.CanLearnTalent(sel)?new Color(.99f,.81f,.42f):new Color(.45f,.52f,.62f,.9f),touch);
        }
        void DrawProvinceAtlas(float w,float h,bool touch){
            Fill(new Rect(0,0,w,h),new Color(.025f,.055f,.07f,.98f));
            GUI.Label(new Rect(12,10,w-230,33),"ЗЕМНЫЕ ПРОСТОРЫ · 0,85 км²",title);
            Btn(MapClose,"Закрыть",HudAction.Map,new Color(.75f,.89f,1),touch);
            Btn(AtlasToggle,"Царства",HudAction.AtlasMode,new Color(.76f,.91f,.82f),touch);
            if(!provinceMap){
                const int width=208,height=64;provinceMap=new Texture2D(width,height,TextureFormat.RGBA32,false){name="Province atlas",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var data=new Color[width*height];
                for(int y=0;y<height;y++)for(int x=0;x<width;x++){
                    float wx=Mathf.Lerp(RealmOpenWorldLayout.MinX,RealmOpenWorldLayout.MaxX,(x+.5f)/width),wz=Mathf.Lerp(RealmOpenWorldLayout.MinZ,RealmOpenWorldLayout.MaxZ,(y+.5f)/height);
                    float elevation=Mathf.InverseLerp(-1,7,RealmOpenWorldLayout.Height(wx,wz));
                    data[y*width+x]=Color.Lerp(new Color(.16f,.31f,.21f),new Color(.42f,.52f,.30f),elevation);
                }
                provinceMap.SetPixels(data);provinceMap.Apply(false,true);
            }
            float mapW=w-24,mapH=Mathf.Min(h-147,mapW*512/1664);
            var r=new Rect(12,66,mapW,mapH);
            GUI.DrawTexture(r,provinceMap);var mid=r.center.y;Fill(new Rect(r.x,mid-2,r.width,4),new Color(.81f,.66f,.42f));
            Vector2 Point(float x,float z)=>new Vector2(Mathf.Lerp(r.xMin,r.xMax,Mathf.InverseLerp(RealmOpenWorldLayout.MinX,RealmOpenWorldLayout.MaxX,x)),Mathf.Lerp(r.yMax,r.yMin,Mathf.InverseLerp(RealmOpenWorldLayout.MinZ,RealmOpenWorldLayout.MaxZ,z)));
            int i=0;
            foreach(var site in RealmOpenWorldLayout.Sites){
                var pos=Point(site.X,0);Fill(new Rect(pos.x-5,pos.y-5,10,10),new Color(1,.82f,.40f));
                float lineY=i%2==0?mid-32:mid+15;float labelX=Mathf.Clamp(pos.x-76,r.xMin,r.xMax-152);
                Fill(new Rect(pos.x-1,Mathf.Min(mid,lineY+15),2,Mathf.Abs(mid-lineY-15)),new Color(.79f,.69f,.45f,.85f));
                GUI.Label(new Rect(labelX,lineY,152,22),site.Name,small);i++;
            }
            var hero=Game.Hero.transform.position;var hp=Point(hero.x,hero.z);
            Fill(new Rect(hp.x-3,hp.y-3,6,6),new Color(.30f,.98f,1));GUI.Label(new Rect(Mathf.Clamp(hp.x-30,r.xMin,r.xMax-60),Mathf.Clamp(hp.y+8,r.yMin,r.yMax-20),60,19),"Ты здесь",micro);
            GUI.Label(new Rect(12,r.yMax+9,w-24,28),"1,66 × 0,51 км · восток ↔ запад · 4 физических поселения и области",small);
            GUI.Label(new Rect(12,r.yMax+40,w-24,42),Game.QuestText+" · участки подгружаются вокруг героя, переходы пешком.",body);
        }
        void DrawAtlas(float w,float h,bool touch)
        {
            if(Game.Stream&&Game.Stream.Active&&!atlasKingdoms){DrawProvinceAtlas(w,h,touch);return;}
            Fill(new Rect(0,0,w,h),new Color(.035f,.055f,.08f,.96f));
            GUI.Label(new Rect(10,8,w-125,35),"АТЛАС · ПЕЧАТЬ "+Game.Campaign.Parts+"/4",title);
            Btn(MapClose,"Закрыть",HudAction.Map,new Color(.40f,.35f,.3f),touch);
            if(Game.Stream&&Game.Stream.Active)Btn(AtlasToggle,"Просторы",HudAction.AtlasMode,new Color(.76f,.91f,.82f),touch);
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
            GUI.Label(new Rect(12,269,w-24,38),Game.IsEarthWildland?"Земные просторы: Златовенец — Пепельная степь — Соляной брод — Медовая застава. Восток ↔ запад.":Game.IsMinorTown?"Поселение: "+RealmTowns.Names[Game.CurrentTown]+" · дороги ведут в соседний город и область.":"8 малых поселений · по 2 в каждой внешней области.",small);
            GUI.Label(new Rect(12,h-50,w-24,44),"Путевые камни соединяют зоны. Речной маршрут и прежние руины сохранены. Первая развилка Сената доступна после Печати.",small);
        }
        void OnDestroy(){if(bg)Destroy(bg);if(ring)Destroy(ring);if(orb)Destroy(orb);if(shade)Destroy(shade);if(navBg)Destroy(navBg);if(provinceMap)Destroy(provinceMap);foreach(var t in icons)if(t)Destroy(t);foreach(var t in cooldownRings)if(t)Destroy(t);}
    }
}
