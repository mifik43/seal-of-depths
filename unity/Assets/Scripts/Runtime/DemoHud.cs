using UnityEngine;
using System.Collections.Generic;

namespace SealUnity
{
    public enum HudAction { None, Blocked, Use, Attack, Magic, Dodge, Guard, Potion, Menu, Train, Buy, Quality, Camera, Travel, Map, Inventory, Ascend, Descend, MainMenu, LearnTalent, AtlasMode, RunToggle, CycleTarget, Chat, ChatOlder, ChatNewer, ChatHide, ChatShow, ChatDialogue, ChatEvents, ChatQuest, DialogueNext, DialogueBack, DialogueClose, GatherFirst, GatherSecond, AtlasZoomIn, AtlasZoomOut, AtlasCenter, ProfileOverview, ProfileTalents, ProfileJourney, ProfileRotateLeft, ProfileRotateRight, OnlineChat, Talent0=100 }
    public sealed class DemoHud : MonoBehaviour
    {
        public DemoBootstrap Game;
        GUIStyle panel,title,body,small,hint,button,micro,nav,contextStyle,chatPreview,chatText,dialogueMedalStyle,chatArtButton,talentLabelTall,talentLabelWide,talentLabelCompact,talentTitleTall,talentTitleWide,talentTextTall,talentTextWide,talentReqTall,talentReqWide,talentActionTall,talentActionWide;
        Texture2D bg,ring,orb,mapDisk,mapBase,gatherPill;
        readonly RealmGatherTapMap<DemoInteractable> gatherMap=new RealmGatherTapMap<DemoInteractable>();
        GUIStyle playSmall,playMicro,playContext,playPreview;
        string previewMessage;float previewUntil,dialogueUntil;
        string batteryText="АКБ —";float nextBatterySample;
        Rect previousSafe;bool safeObserved;
        readonly RealmDialogueJournal journal=new RealmDialogueJournal();
        readonly RealmDialogueHud dialogue=new RealmDialogueHud();
        public bool DialogueOpen=>dialogue.Open;
        public bool TryOpenDialogue(DemoInteractable item){bool handled=dialogue.TryOpen(Game,item);if(handled)InvalidateGatherChoices();return handled;}
        bool chatExpanded,chatHidden;int chatIndex,chatTab,chatPage,journalSlot=int.MinValue;
        string cachedChatText;float cachedChatWidth,cachedChatHeight;
        List<string> chatPages=new List<string>();
        const string ChatHiddenKey="seal_control_chat_hidden";
        void Awake(){chatHidden=PlayerPrefs.GetInt(ChatHiddenKey,0)!=0;}
        void Update(){
            if(Time.unscaledTime>=nextBatterySample){batteryText=RealmMobileHudLayout.BatteryCaption(SystemInfo.batteryLevel);nextBatterySample=Time.unscaledTime+5f;}
            if(!Game||Game.Progress==null)return;
            if(dialogue.Open&&!dialogue.Validate(Game)){InvalidateGatherChoices();dialogue.Close();if(Game.Hero)Game.Hero.ClearInput();}
            var safe=Safe;if(safeObserved&&!previousSafe.Equals(safe)&&TouchPlay){InvalidateGatherChoices();Game.Hero.ClearInput();worldAtlas.ResetContacts();heroProfile.Invalidate();}previousSafe=safe;safeObserved=true;
            if(menu){
                if(Game.CreationOpen||(Game.MainMenu!=null&&Game.MainMenu.Open)||(Game.TradeHud!=null&&Game.TradeHud.Open)||(Game.CraftHud!=null&&Game.CraftHud.Open))CloseHeroProfile();
                else heroProfile.Tick(Game);
            }
            if(map&&TouchPlay&&!dialogue.Open)worldAtlas.TouchFrame(Input.touches,safe,Scale,AtlasLayout);
            if(journalSlot!=Game.ActiveSlot){journalSlot=Game.ActiveSlot;journal.Clear();chatIndex=chatPage=0;chatExpanded=false;cachedChatText=null;previewMessage=null;previewUntil=dialogueUntil=0;}
            var prior=journal.Latest;journal.Observe(Game.Message);
            if(prior!=journal.Latest&&Time.unscaledTime>=dialogueUntil){previewMessage=journal.Latest;previewUntil=Time.unscaledTime+3.5f;}
        }
        public void RecordDialogue(string message){
            journal.Speak(message);
            if(string.IsNullOrWhiteSpace(message))return;
            previewMessage=message;previewUntil=dialogueUntil=Time.unscaledTime+Mathf.Clamp(5+message.Length*.045f,7,15);
        }
        bool ChatPreviewVisible=>!chatHidden&&!string.IsNullOrEmpty(previewMessage)&&Time.unscaledTime<previewUntil;
        void SetChatHidden(bool hidden){
            chatHidden=hidden;chatExpanded=false;
            PlayerPrefs.SetInt(ChatHiddenKey,hidden?1:0);PlayerPrefs.Save();
        }
        IReadOnlyList<string> ChatEntries=>chatTab==0?journal.Dialogue:journal.Events;
        void OpenChat(int tab){
            chatExpanded=true;chatTab=tab;chatPage=0;chatIndex=tab==2?0:Mathf.Max(0,ChatEntries.Count-1);
            cachedChatText=null;Game.Hero.ClearInput();Cursor.lockState=CursorLockMode.None;
        }
        bool combatActive;int combatFrame=-1;
        Texture2D[] icons=new Texture2D[18], cooldownRings=new Texture2D[13];
        bool menu,map;
        readonly RealmProfileView heroProfile=new RealmProfileView();
        int profileTransitionFrame=-1;
        bool ProfileInputBlocked=>profileTransitionFrame==Time.frameCount;
        RealmProfileLayout ProfileLayout=>new RealmProfileLayout(W,H,Scale);
        public RealmProfileView HeroProfile=>heroProfile;
        void CloseHeroProfile(){if(menu)profileTransitionFrame=Time.frameCount;menu=false;heroProfile.Dispose();}
        void OpenHeroProfile(){if(Game?.Progress?.Character==null)return;menu=true;chatExpanded=false;heroProfile.Show(Game);profileTransitionFrame=Time.frameCount;}
        void ProfilePage(HeroProfilePage page){if(!menu)return;heroProfile.Select(page,Game);profileTransitionFrame=Time.frameCount;Game.Hero.ClearInput();}

        readonly RealmWorldMap worldAtlas=new RealmWorldMap();
        int mapTransitionFrame=-1;
        bool MapInputBlocked=>mapTransitionFrame==Time.frameCount;
        int selectedTalent;
        int lastLevel=-1;
        float levelUntil;
        Texture2D shade,navBg;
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
        public bool MenuOpen=>MapInputBlocked||ProfileInputBlocked||dialogue.Open||menu||map||chatExpanded||Game.CreationOpen||(Game.MainMenu!=null&&Game.MainMenu.InputBlocked)||(Game.TradeHud!=null&&Game.TradeHud.InputBlocked)||(Game.CraftHud!=null&&Game.CraftHud.InputBlocked);
        public void ClosePanels(){if(map)mapTransitionFrame=Time.frameCount;InvalidateGatherChoices();dialogue.Close();CloseHeroProfile();map=chatExpanded=false;worldAtlas.ResetContacts();}
        public bool TryCloseOverlay(){if(!dialogue.Open&&!menu&&!map&&!chatExpanded)return false;ClosePanels();Game.Hero.ClearInput();return true;}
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
        bool TouchPlay=>Game?.Hero?.TouchMode??false;
        RealmMobileHudLayout playLayout;Rect playLayoutSafe;float playLayoutScale;bool playLayoutReady;
        RealmMobileHudLayout Play
        {
            get {
                var safe=Safe;float scale=LayoutScale(safe.width,safe.height,true);
                if(!playLayoutReady||!playLayoutSafe.Equals(safe)||playLayoutScale!=scale){
                    playLayout=new RealmMobileHudLayout(safe.width/scale,safe.height/scale,scale);
                    playLayoutSafe=safe;playLayoutScale=scale;playLayoutReady=true;
                }
                return playLayout;
            }
        }
        Rect Stats=>TouchPlay?Play.Stats:StatsRect(W,H);
        public static Rect StatsRect(float width,float height)=>new Rect(width*.5f-92,height>width?height-232:height-102,184,56);
        Rect MiniMap=>TouchPlay?Play.Map:new Rect(8,8,90,90);
        public static Rect NavigationRect(float w,float h,int index){
            float d=h>w?70:48,gap=h>w?5:3;
            return new Rect(w-8-(4-index)*(d+gap)+gap,8,d,d);
        }
        Rect CameraButton=>TouchPlay?Play.Navigation(0):NavigationRect(W,H,0);
        Rect BagButton=>TouchPlay?Play.Navigation(1):NavigationRect(W,H,1);
        Rect HeroButton=>TouchPlay?Play.Navigation(2):NavigationRect(W,H,2);
        Rect MenuButton=>TouchPlay?Play.Navigation(3):NavigationRect(W,H,3);
        Rect Quest=>TouchPlay?Play.Quest:new Rect(104,8,Mathf.Max(80,CameraButton.x-108),43);
        public static Rect ContextRect(float w,float h)=>h>w?new Rect(w-242,h-342,230,70):new Rect(w-220,h-270,209,46);
        Rect ContextButton=>TouchPlay?Play.Context:ContextRect(W,H);
        public static Rect ChatRect(float w,float h,bool vertical){
            float bottom=h-(h>w?(vertical?286:222):(vertical?224:170))-5;
            if(bottom<161)return new Rect(120,118,Mathf.Min(190,w*.30f),42);
            return new Rect(8,Mathf.Max(123,bottom-110),Mathf.Min(218,w*.32f),Mathf.Min(110,bottom-123));
        }
        Rect ChatBox=>TouchPlay?Play.Chat:ChatRect(W,H,Game.Hero.CanAdjustHeight);
        public static Rect ChatControlRect(float w,float h,bool vertical,int control){
            var box=ChatRect(w,h,vertical);float d=h>w?70:42;
            return new Rect(control==2?box.x:box.xMax+5+control*(d+5),box.y,d,d);
        }
        Rect ChatExpand=>TouchPlay?Play.ChatButton:ChatControlRect(W,H,Game.Hero.CanAdjustHeight,0);
        Rect ChatHide=>ChatControlRect(W,H,Game.Hero.CanAdjustHeight,1);
        Rect ChatShow=>TouchPlay?Play.ChatButton:ChatControlRect(W,H,Game.Hero.CanAdjustHeight,2);
        Rect ChatPanel=>new Rect(W*.07f,H*.09f,W*.86f,H*.82f);
        float ChatButtonHeight=>H>W?70:43;
        Rect ChatClose=>new Rect(ChatPanel.xMax-84,ChatPanel.y+8,76,ChatButtonHeight);
        Rect ChatHidePanel=>new Rect(ChatPanel.xMax-164,ChatPanel.y+8,76,ChatButtonHeight);
        Rect ChatPrev=>new Rect(ChatPanel.x+12,ChatPanel.yMax-ChatButtonHeight-10,112,ChatButtonHeight);
        Rect ChatNext=>new Rect(ChatPanel.xMax-124,ChatPanel.yMax-ChatButtonHeight-10,112,ChatButtonHeight);
        Rect ChatTabRect(int i){
            var r=ChatPanel;float width=(r.width-32)/3;
            return new Rect(r.x+12+i*(width+4),r.y+ChatButtonHeight+14,width,ChatButtonHeight);
        }
        Rect ChatBody=>new Rect(ChatPanel.x+16,ChatPanel.y+2*ChatButtonHeight+25,ChatPanel.width-32,Mathf.Max(25,ChatPanel.height-3*ChatButtonHeight-48));
        Rect TravelButton=>TouchPlay?Play.Travel:new Rect(8,H-172,104,43);
        public static Rect RunRect(float width,float height,bool vertical)=>height>width?new Rect(width-82,height-260,70,70):new Rect(width-58,height-216,43,43);
        public static Rect TargetCycleRect(float width,float height)=>height>width?new Rect(width-158,height-260,70,70):new Rect(width-108,height-216,43,43);
        Rect RunButton=>TouchPlay?Play.Run:RunRect(W,H,Game.Hero.CanAdjustHeight);
        Rect CycleButton=>TouchPlay?Play.Target:TargetCycleRect(W,H);

        RealmAtlasLayout AtlasLayout=>new RealmAtlasLayout(W,H,Scale);
        Rect Joy=>TouchPlay?Play.Joy:new Rect(14,H-120,106,106);
        public float JoystickRadius=>(TouchPlay?Play.JoyRadius:43)*Scale;
        public Vector2 ClampJoystickOrigin(Vector2 screen){
            var p=RealmControlSettings.FixedJoystick?Joy.center:ToLogical(screen);
            if(TouchPlay)p=Play.ClampJoy(p);
            else{p.x=Mathf.Clamp(p.x,54,Mathf.Min(150,W*.32f-54));p.y=Mathf.Clamp(p.y,H-122,H-54);}
            return new Vector2(Safe.x+p.x*Scale,Safe.yMax-p.y*Scale);
        }
        Rect Ascend=>TouchPlay?Play.Ascend:new Rect(124,H-174,48,48);
        Rect Descend=>TouchPlay?Play.Descend:new Rect(124,H-122,48,48);
        Rect Target=>new Rect(W*.5f-98,H*.60f,196,27);

        Rect Action(int index)=>TouchPlay?Play.Action(index):ActionRect(W,H,index);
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
        public static Rect TalentNodeRect(float width,float height,int node)=>new RealmTalentLayout(width,height).Icon(node);
        public static Rect TalentCardRect(float width,float height,int node)=>new RealmTalentLayout(width,height).Card(node);
        RealmTalentLayout TalentLayout=>new RealmTalentLayout(W,H);
        Rect LearnButton=>TalentLayout.Learn;
        Rect TalentClose=>TalentLayout.Close;
        void CreateStyles()
        {
            bg=new Texture2D(1,1,TextureFormat.RGBA32,false);
            bg.SetPixel(0,0,new Color(.035f,.055f,.075f,.91f));bg.Apply();
            ring=new Texture2D(96,96,TextureFormat.RGBA32,false);
            var pixels=new Color32[96*96];
            for(int y=0;y<96;y++)for(int x=0;x<96;x++){
                float d=Vector2.Distance(new Vector2(x,y),new Vector2(47.5f,47.5f));
                pixels[y*96+x]=d<46?new Color32(235,197,122,(byte)(d>43?225:10)):new Color32(0,0,0,0);
            }
            ring.SetPixels32(pixels);ring.Apply();
            orb=Texture("Action orb",(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y),alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.94f,1f,r));
                float glow=Mathf.Clamp01(.20f+.42f*(y+1)*.5f+.20f*(1-r)+.33f*Mathf.Exp(-80*(r-.83f)*(r-.83f)));
                return new Color(glow,glow,glow,alpha*.89f);
            });
            shade=Texture("Cooldown mask",(x,y)=>new Color(.025f,.040f,.075f,x*x+y*y<.9f?.68f:0));
            mapDisk=Texture("Round emerald cartography",(x,y)=>{
                float r=Mathf.Sqrt(x*x+y*y),alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.97f,1,r));
                if(r>.91f)return new Color(.86f,.69f,.34f,alpha);
                if(r>.87f)return new Color(.08f,.18f,.22f,alpha);
                return new Color(.08f+.12f*(1-r),.23f+.13f*(1-r),.22f+.07f*(1-r),alpha*.93f);
            });
            navBg=Texture("Brass navigation",(x,y)=>{
                float r=Mathf.Max(Mathf.Abs(x),Mathf.Abs(y));return new Color(.07f+.12f*(y+1),.12f+.12f*(y+1),.20f+.13f*(y+1),r<.93f?.88f:0);
            });
            gatherPill=Texture("Harvest pill",(x,y)=>{
                float round=Mathf.Sqrt(Mathf.Pow(Mathf.Max(0,Mathf.Abs(x)-.67f),2)+Mathf.Pow(Mathf.Abs(y)*.33f,2));
                return new Color(.13f+.07f*(1-y)*.5f,.26f+.08f*(1-y)*.5f,.23f,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.30f,.34f,round)));
            });
            for(int i=0;i<icons.Length;i++){int index=i;icons[i]=Texture("Original skill icon "+i,(x,y)=>new Color(1,1,1,IconAlpha(index,new Vector2(x,y))));}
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
            contextStyle=new GUIStyle(hint){fontSize=14,wordWrap=true};chatPreview=new GUIStyle(small){fontSize=13,clipping=TextClipping.Clip};chatText=new GUIStyle(body){fontSize=18,wordWrap=true};
            dialogueMedalStyle=new GUIStyle(micro){alignment=TextAnchor.MiddleCenter,wordWrap=false,padding=new RectOffset(0,0,0,0)};RealmImperialUiArt.Serif(dialogueMedalStyle);
            chatArtButton=new GUIStyle(dialogueMedalStyle);
            playSmall=new GUIStyle(small){wordWrap=false};playMicro=new GUIStyle(micro);playContext=new GUIStyle(contextStyle);playPreview=new GUIStyle(chatPreview);
            button=new GUIStyle(GUI.skin.button){fontSize=18,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};
            talentLabelTall=new GUIStyle(micro){fontSize=19,wordWrap=true};talentLabelWide=new GUIStyle(micro){fontSize=13,wordWrap=true};talentLabelCompact=new GUIStyle(talentLabelTall){fontSize=18};
            talentTitleTall=new GUIStyle(title){fontSize=24,wordWrap=true};talentTitleWide=new GUIStyle(title){fontSize=19,wordWrap=true};
            talentTextTall=new GUIStyle(body){fontSize=20};talentTextWide=new GUIStyle(body){fontSize=16};
            talentReqTall=new GUIStyle(small){fontSize=18};talentReqWide=new GUIStyle(small){fontSize=14};
            talentActionTall=new GUIStyle(hint){fontSize=21,wordWrap=true};talentActionWide=new GUIStyle(hint){fontSize=17,wordWrap=true};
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
                case 5:Line(-.22f,.40f,.22f,.40f);Line(-.13f,.40f,-.13f,.15f);Line(.13f,.40f,.13f,.15f);Line(-.13f,.15f,-.35f,-.14f);Line(.13f,.15f,.35f,-.14f);Line(-.35f,-.14f,-.24f,-.40f);Line(.35f,-.14f,.24f,-.40f);Line(-.24f,-.40f,.24f,-.40f);Line(-.17f,-.14f,.17f,-.14f);break;
                case 6: // eye
                    Line(-.53f,0,-.25f,.25f);Line(-.25f,.25f,.25f,.25f);Line(.25f,.25f,.53f,0);
                    Line(.53f,0,.25f,-.25f);Line(.25f,-.25f,-.25f,-.25f);Line(-.25f,-.25f,-.53f,0);
                    d=Mathf.Min(d,Mathf.Abs(p.magnitude-.13f));break;
                case 7: // backpack
                    Line(-.34f,-.45f,.34f,-.45f);Line(-.34f,-.45f,-.34f,.25f);Line(.34f,-.45f,.34f,.25f);
                    Line(-.34f,.25f,-.17f,.43f);Line(-.17f,.43f,.17f,.43f);Line(.17f,.43f,.34f,.25f);
                    Line(-.33f,.08f,.33f,.08f);Line(-.17f,-.15f,.17f,-.15f);Line(0,.08f,0,-.13f);break;
                case 8: // talent constellation
                    for(int i=0;i<3;i++){float a=i*2*Mathf.PI/3+Mathf.PI/2;var q=new Vector2(Mathf.Cos(a),Mathf.Sin(a))*.39f;
                        d=Mathf.Min(d,Mathf.Abs((p-q).magnitude-.105f));d=Mathf.Min(d,Segment(p,q*.28f,q*.72f));}
                    d=Mathf.Min(d,Mathf.Abs(p.magnitude-.12f));break;
                case 9: // menu
                    for(int i=-1;i<=1;i++)Line(-.39f,i*.23f,.39f,i*.23f);break;
                case 10: // target
                    d=Mathf.Min(d,Mathf.Abs(p.magnitude-.37f));Line(0,.25f,0,.56f);Line(0,-.25f,0,-.56f);
                    Line(.25f,0,.56f,0);Line(-.25f,0,-.56f,0);d=Mathf.Min(d,p.magnitude+.015f);break;
                case 11: // running
                    d=Mathf.Min(d,Mathf.Abs((p-new Vector2(.16f,.43f)).magnitude-.10f));Line(.12f,.29f,-.07f,-.05f);
                    Line(-.07f,-.05f,-.40f,-.44f);Line(-.07f,-.05f,.28f,-.18f);Line(.28f,-.18f,.18f,-.44f);
                    Line(.09f,.23f,-.26f,.08f);Line(-.26f,.08f,-.42f,.31f);Line(.09f,.23f,.39f,.08f);break;
                case 12: // chat balloon
                    Line(-.44f,.35f,.44f,.35f);Line(.44f,.35f,.44f,-.21f);Line(.44f,-.21f,-.06f,-.21f);
                    Line(-.06f,-.21f,-.31f,-.42f);Line(-.31f,-.42f,-.24f,-.21f);Line(-.24f,-.21f,-.44f,-.21f);Line(-.44f,-.21f,-.44f,.35f);
                    Line(-.25f,.14f,.25f,.14f);Line(-.25f,-.05f,.15f,-.05f);break;
                case 13: // map pointer, filled triangle
                    return p.y<.53f&&p.y>-.42f&&Mathf.Abs(p.x)<(.53f-p.y)*.46f?1:0;
                case 14: // expand dialogue
                    Line(-.42f,-.42f,.42f,.42f);Line(.42f,.42f,.42f,.06f);Line(.42f,.42f,.06f,.42f);
                    Line(-.42f,-.42f,-.42f,-.06f);Line(-.42f,-.42f,-.06f,-.42f);break;
                case 15: // hide panel
                    Line(-.44f,0,.44f,0);break;
                case 16: // walking silhouette (upright, unlike sprint icon)
                    d=Mathf.Min(d,Mathf.Abs((p-new Vector2(0,.43f)).magnitude-.105f));Line(0,.31f,-.04f,-.10f);
                    Line(-.04f,-.10f,-.18f,-.48f);Line(-.04f,-.10f,.26f,-.43f);
                    Line(0,.18f,-.28f,-.04f);Line(0,.18f,.24f,-.09f);break;
                case 17: // original outlined harvesting hand
                    Line(-.31f,-.10f,-.31f,.24f);Line(-.31f,.24f,-.18f,.41f);Line(-.18f,.41f,-.06f,.23f);
                    Line(-.06f,.23f,-.06f,.48f);Line(-.06f,.48f,.07f,.48f);Line(.07f,.48f,.07f,.26f);
                    Line(.07f,.26f,.19f,.42f);Line(.19f,.42f,.31f,.25f);Line(.31f,.25f,.40f,.25f);
                    Line(.40f,.25f,.40f,-.11f);Line(.40f,-.11f,.17f,-.43f);Line(.17f,-.43f,-.13f,-.43f);
                    Line(-.13f,-.43f,-.31f,-.10f);Line(-.07f,-.21f,-.22f,-.07f);break;
            }
            return 1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.045f,.083f,d));
        }
        static bool CircleContains(Rect r,Vector2 p)=>Vector2.Distance(p,r.center)<=r.width*.5f;
        Texture2D IconArt(string key){
            if(!itemArt.TryGetValue(key,out var t)){t=Resources.Load<Texture2D>("Textures/ui_item_"+key);itemArt[key]=t;}return t;
        }
        void RoundNav(Rect r,int icon,Color tint,HudAction action,bool touch,string badge=null){
            var old=GUI.color;GUI.color=tint;GUI.DrawTexture(r,orb);GUI.color=Color.white;GUI.DrawTexture(r,ring);
            // Navigation uses unmistakable shape glyphs, not clipped labels or platform font icons.
            GUI.DrawTexture(new Rect(r.x+r.width*.16f,r.y+r.height*.16f,r.width*.68f,r.height*.68f),icons[icon],ScaleMode.ScaleToFit,true);
            if(!string.IsNullOrEmpty(badge)){
                float d=touch?Mathf.Max(Play.SmallFont*1.35f,r.width*.25f):19;
                var b=new Rect(r.xMax-d*.85f,r.y,d,d);GUI.color=new Color(.94f,.57f,.12f);GUI.DrawTexture(b,orb);GUI.color=Color.white;GUI.Label(b,badge,touch?playMicro:micro);
            }
            GUI.color=old;if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(action);
        }
        bool MagicAllowed=>Game?.Progress?.Character!=null&&RealmRules.CanCastMagic(Game.Progress.Character.Class);
        public static bool ShowAction(int index,bool fighting,bool magicAllowed)=>index!=0&&(index!=2||magicAllowed)&&(fighting||index!=3&&index!=4);
        bool Fighting(){
            if(combatFrame!=Time.frameCount){combatFrame=Time.frameCount;combatActive=Game.HasActiveCombat;}
            return combatActive;
        }
        public static string InteractionTitle(DemoInteraction action,string caption,string resourceName){
            switch(action){
                case DemoInteraction.Resource:return "Собрать: "+(string.IsNullOrEmpty(resourceName)?"ресурс":resourceName);
                case DemoInteraction.Guide:case DemoInteraction.Recruit:case DemoInteraction.TownErrand:case DemoInteraction.SenateChoice:case DemoInteraction.CitizenTalk:return "Диалог";
                case DemoInteraction.Craftsman:return "Торговля";
                case DemoInteraction.Chest:case DemoInteraction.VaultChest:return "Открыть сундук";
                case DemoInteraction.Corpse:return "Забрать добычу";
                case DemoInteraction.Heal:case DemoInteraction.Temple:return "Восстановить силы";
                case DemoInteraction.AuctionHouse:return "Аукцион";
                case DemoInteraction.HuntingBoard:return "Доска заданий";
                case DemoInteraction.WingMerchant:return "Купить крылья";
                case DemoInteraction.AirPocket:return "Набрать воздух";
                case DemoInteraction.RealmRelic:return "Взять фрагмент";
                case DemoInteraction.Evidence:return "Изучить улику";
                case DemoInteraction.Statue:return "Прочитать надпись";
                default:return "Перейти";
            }
        }
        string ContextTitle(DemoInteractable item){
            string name=null;
            if(item.action==DemoInteraction.Resource){
                if(!string.IsNullOrEmpty(item.materialId)&&RealmEconomy.Catalog.TryGetValue(item.materialId,out var m))name=m.Name;
                var node=Game.Progress.Crafting.GetNode(item.resourceId);
                if(node!=null&&node.ReadyAt>Game.Economy.GameMinutes)return "Восстановление · "+(node.ReadyAt-Game.Economy.GameMinutes)+" мин";
            }
            return InteractionTitle(item.action,item.caption,name);
        }
        // Fit full labels or mark a shortened preview with an ellipsis.
        // The journal still contains the original unabridged text.
        static string FitLabel(string value,GUIStyle style,Rect area)
        {
            value=value??string.Empty;
            if(!style.wordWrap)value=value.Replace('\n',' ').Replace('\r',' ');
            bool Fits(string t)=>style.wordWrap?style.CalcHeight(new GUIContent(t),area.width)<=area.height+.01f:style.CalcSize(new GUIContent(t)).x<=area.width;
            if(Fits(value))return value;
            int lo=0,hi=value.Length,best=0;
            while(lo<=hi){int n=lo+(hi-lo)/2;string t=value.Substring(0,n).TrimEnd()+"…";if(Fits(t)){best=n;lo=n+1;}else hi=n-1;}
            if(best>0&&char.IsHighSurrogate(value[best-1]))best--;
            return value.Substring(0,best).TrimEnd()+"…";
        }
        void DrawTravel(Rect rect,string primary,string secondary)
        {
            var c=GUI.color;GUI.color=new Color(.30f,.48f,.65f,.68f);GUI.DrawTexture(rect,navBg);GUI.color=c;
            if(string.IsNullOrEmpty(secondary)){GUI.Label(rect,primary,playContext);return;}
            var top=new Rect(rect.x+2,rect.y+1,rect.width-4,rect.height*.5f);
            var bottom=new Rect(rect.x+2,top.yMax,rect.width-4,rect.yMax-top.yMax-1);
            GUI.Label(top,FitLabel(primary,playMicro,top),playMicro);
            secondary=secondary.Replace("Высота ","↑ ").Replace("Глубина ","↓ ");
            GUI.Label(bottom,FitLabel(secondary,playMicro,bottom),playMicro);
        }
        // Snapshot only the painted resource identities. Input never derives
        // a different resource from a fresh rank after the world has moved.
        void InvalidateGatherChoices(){gatherMap.Invalidate();}
        bool DrawGatherChoices(bool touch)
        {
            gatherMap.Begin(Safe);
            if(!touch||MenuOpen||Game.Progress.Defeated||Game.Hero.Target&&Game.Hero.Target.action!=DemoInteraction.Resource)return false;
            for(int i=0;i<2&&gatherMap.Count<Play.GatherRows;i++){
                var item=Game.Hero.GatherChoice(i);
                if(!item||!item.gameObject.activeInHierarchy||!RealmEconomy.Catalog.TryGetValue(item.materialId,out var material))continue;
                var node=Game.Progress.Crafting.GetNode(item.resourceId);
                if(node==null||node.Rule.Material!=item.materialId||node.ReadyAt>Game.Economy.GameMinutes)continue;
                bool can=Game.Progress.Crafting.CanGather(item.resourceId,Game.Economy.GameMinutes,Game.Progress.Inventory);
                int slot=gatherMap.Count;if(!gatherMap.Add(item,item.resourceId))continue;
                var r=Play.Gather(slot);
                var old=GUI.color;GUI.color=can?new Color(.82f,1,.92f,.86f):new Color(.88f,.76f,.58f,.78f);GUI.DrawTexture(r,gatherPill);GUI.color=Color.white;
                float icon=r.height*.38f;
                GUI.DrawTexture(new Rect(r.x+r.height*.12f,r.center.y-icon*.5f,icon,icon),icons[17],ScaleMode.ScaleToFit,true);
                var name=new Rect(r.x+r.height*.54f,r.y+2,r.width-r.height*.54f-4,r.height*.49f);
                var note=new Rect(name.x,name.yMax,name.width,r.yMax-name.yMax-2);
                GUI.Label(name,FitLabel(material.Name,playSmall,name),playSmall);
                string status=can?"Собрать":node.Rule.Tool!=CraftTool.None&&Game.Progress.Crafting.ToolDurability(node.Rule.Tool)<node.Rule.Wear?
                    "Нужен: "+RealmCraftHud.ToolName(node.Rule.Tool):"Нет свободного места";
                GUI.Label(note,FitLabel(status,playPreview,note),playPreview);
                GUI.color=old;
            }
            gatherMap.Finish();return gatherMap.Ready;
        }
        void DrawStaminaArc(bool touch)
        {
            var hero=Game.Hero;
            if(!touch||MenuOpen||!RealmMobileHudLayout.ShowStamina(hero.Stamina,hero.Running,hero.Guarding,hero.Dodging,hero.Flying,hero.InnateFlight))return;
            var at=new Vector2(W*.5f,H*.5f);
            if(hero.Tactical){
                var q=hero.Eyes.WorldToScreenPoint(hero.transform.position+Vector3.up*.92f);
                if(q.z>0)at=ToLogical(q);
            }
            var arc=Play.StaminaArc(at,hero.CanAdjustHeight,gatherMap.Count);
            if(arc.width<=0)return;
            float radius=arc.width*.40f,length=arc.width*.115f,thick=arc.width*.045f;
            for(int i=0;i<12;i++){
                float angle=-75+i*150f/11,rad=angle*Mathf.PI/180;
                var point=arc.center+new Vector2(-Mathf.Cos(rad),Mathf.Sin(rad))*radius;
                var old=GUI.matrix;GUIUtility.RotateAroundPivot(-angle,point);
                var tick=new Rect(point.x-length*.5f,point.y-thick*.5f,length,thick);
                Fill(tick,new Color(.10f,.09f,.07f,.60f));
                float amount=RealmMobileHudLayout.StaminaSegment(hero.Stamina,i);
                if(amount>0)Fill(new Rect(tick.x,tick.y,tick.width*amount,tick.height),new Color(.99f,.75f,.19f,.96f));
                GUI.matrix=old;
            }
        }
        void DrawContext(bool touch){
            var item=Game.Hero.Target;if(!item)return;
            var r=ContextButton;var old=GUI.color;GUI.color=new Color(.16f,.31f,.29f,touch ? .78f : .95f);GUI.DrawTexture(r,navBg);GUI.color=old;
            var label=ContextTitle(item);bool detail=item.action!=DemoInteraction.Resource&&!string.IsNullOrEmpty(item.caption);
            if(touch){
                var top=new Rect(r.x+3,r.y+1,r.width-6,detail?r.height*.50f:r.height-2);
                GUI.Label(top,FitLabel(label,playContext,top),playContext);
                if(detail){var sub=new Rect(r.x+3,top.yMax,r.width-6,r.yMax-top.yMax-1);GUI.Label(sub,FitLabel(item.caption,playPreview,sub),playPreview);}
            }else{
                GUI.Label(new Rect(r.x+5,r.y+2,r.width-10,detail?23:r.height-4),label,contextStyle);
                if(detail)GUI.Label(new Rect(r.x+6,r.y+24,r.width-12,r.height-25),item.caption,chatPreview);
            }
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(HudAction.Use);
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
            if(!string.IsNullOrEmpty(label)){var labelRect=new Rect(r.x+1,r.y+r.height*.62f,r.width-2,r.height*.34f);GUI.Label(labelRect,FitLabel(label,playMicro,labelRect),playMicro);}
            if(ready<.999f&&(index==1||index==2)&&Game.Hero.AttackCooldown>0)
                GUI.Label(new Rect(r.x,r.y+r.height*.22f,r.width,r.height*.45f),Game.Hero.AttackCooldown.ToString("0.0"),playContext);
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
            mapRoot=root;if(mapBase){Destroy(mapBase);mapBase=null;}mapWalls.Clear();mapMarkers=System.Array.Empty<DemoInteractable>();if(!root)return;
            mapMarkers=root.GetComponentsInChildren<DemoInteractable>(true);
            foreach(var c in root.GetComponentsInChildren<BoxCollider>(true)){
                if(c.isTrigger||c.GetComponentInParent<DemoEnemy>()||c.GetComponentInParent<DemoInteractable>())continue;
                var b=c.bounds;if(b.size.y<1.1f||Mathf.Max(b.size.x,b.size.z)>60||Mathf.Min(b.size.x,b.size.z)<.25f)continue;
                if(mapWalls.Count<180)mapWalls.Add(b);
            }
        }
        // A single cached circular map texture for terrain/walls; moving markers
        // are clipped with an inset radius, avoiding masks/cameras and off-disk pixels.
        public static bool MapDotFits(Rect r,Vector2 point,float size)=>Vector2.Distance(r.center,point)<=r.width*.435f-size;
        Vector2 MapClamp(Rect r,Vector2 p)=>r.center+Vector2.ClampMagnitude(p-r.center,r.width*.35f);
        void MapDot(Rect r,Vector2 pos,float size,Color c){
            if(TouchPlay)size*=r.width/90f;
            if(!MapDotFits(r,pos,size))return;
            Fill(new Rect(pos.x-size*.5f,pos.y-size*.5f,size,size),c);
        }
        void DrawMapPointer(Rect r,Vector2 pos){
            pos=MapClamp(r,pos);var prev=GUI.matrix;var old=GUI.color;GUIUtility.RotateAroundPivot(Game.Hero.transform.eulerAngles.y,pos);
            float size=TouchPlay?r.width*.19f:20;
            GUI.color=new Color(.31f,1,.97f);GUI.DrawTexture(new Rect(pos.x-size*.5f,pos.y-size*.5f,size,size),icons[13]);GUI.matrix=prev;GUI.color=old;
            GUI.Label(new Rect(r.x,r.y+1,r.width,TouchPlay?Play.SmallFont+2:15),"С",TouchPlay?playMicro:micro);
        }
        void DrawMiniMap(){
            if(Game.IsEarthWildland){DrawWildernessMap();return;}
            CacheMap();var r=MiniMap;GUI.DrawTexture(r,mapDisk);
            bool expandedTown=RealmEarthMinorTownLayout.Applies(Game.Area);
            float offset=Game.ZoneOffset+(expandedTown?RealmEarthMinorTownLayout.MapCenter:0);
            float span=expandedTown?RealmEarthMinorTownLayout.MapSpan:Game.Area==DemoArea.EarthCapital?Mathf.Max(RealmEarthCapitalLayout.OuterHalfX*2,RealmEarthCapitalLayout.OuterNorth-RealmEarthCapitalLayout.OuterSouth)*1.15f:Game.IsMinorTown?42:Game.IsCapital?66:Game.IsRegion?48:Game.IsRealmDungeon?RealmDungeonLayout.Depth:Game.Area==DemoArea.Town?70:Game.Area==DemoArea.Forest?44:Game.Area==DemoArea.Vault?36:24;
            float inner=r.width*.79f;
            Vector2 Point(Vector3 at)=>new Vector2(r.center.x+(at.x-offset)/span*inner,r.center.y-at.z/span*inner);
            if(!mapBase){
                const int n=128;mapBase=new Texture2D(n,n,TextureFormat.RGBA32,false){name="Circular map geometry",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
                var data=new Color32[n*n];
                if(expandedTown){
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                        float dx=(x+.5f)/n-.5f,dy=(y+.5f)/n-.5f;
                        if(dx*dx+dy*dy>=.425f*.425f)continue;
                        float wx=RealmEarthMinorTownLayout.MapCenter+dx*span/.79f,wz=-dy*span/.79f;
                        if(wx<RealmEarthMinorTownLayout.West||wx>RealmEarthMinorTownLayout.East||Mathf.Abs(wz)>RealmEarthMinorTownLayout.North)continue;
                        data[y*n+x]=RealmAtlasRaster.LocalPixel(Game.Area,Game.LocalRealm,wx,wz);
                    }
                }
                if(Game.Area==DemoArea.EarthCapital){
                    for(int y=0;y<n;y++)for(int x=0;x<n;x++){
                        float dx=(x+.5f)/n-.5f,dy=(y+.5f)/n-.5f;
                        if(dx*dx+dy*dy<.425f*.425f){
                            float wx=dx*span/.79f,wz=dy*span/.79f;
                            if(Mathf.Abs(wx)<=RealmEarthCapitalLayout.OuterHalfX&&wz>=RealmEarthCapitalLayout.OuterSouth&&wz<=RealmEarthCapitalLayout.OuterNorth)
                                data[y*n+x]=RealmAtlasRaster.EarthCapitalPixel(wx,wz);
                        }
                    }
                }
                foreach(var b in mapWalls){
                    var q=Point(b.center);float bw=Mathf.Max(1,b.size.x/span*inner),bh=Mathf.Max(1,b.size.z/span*inner);
                    int x0=Mathf.Clamp(Mathf.FloorToInt((q.x-bw/2-r.x)/r.width*n),0,n-1),x1=Mathf.Clamp(Mathf.CeilToInt((q.x+bw/2-r.x)/r.width*n),0,n-1);
                    int y0=Mathf.Clamp(Mathf.FloorToInt((r.yMax-q.y-bh/2)/r.height*n),0,n-1),y1=Mathf.Clamp(Mathf.CeilToInt((r.yMax-q.y+bh/2)/r.height*n),0,n-1);
                    if(q.x+bw/2<r.x||q.x-bw/2>r.xMax||q.y+bh/2<r.y||q.y-bh/2>r.yMax)continue;
                    for(int y=y0;y<=y1;y++)for(int x=x0;x<=x1;x++){
                        float dx=(x+.5f)/n-.5f,dy=(y+.5f)/n-.5f;
                        if(dx*dx+dy*dy<.425f*.425f)data[y*n+x]=new Color32(181,163,116,220);
                    }
                }
                mapBase.SetPixels32(data);mapBase.Apply(false,true);
            }
            GUI.DrawTexture(r,mapBase);
            foreach(var m in mapMarkers){
                if(!m||!m.gameObject.activeInHierarchy||m.Opened)continue;
                bool gate=m.action==DemoInteraction.ToCapital||m.action==DemoInteraction.ToTown||m.action==DemoInteraction.ToRegion||m.action==DemoInteraction.ToMinorTown||m.action==DemoInteraction.ToRealmDungeon||m.action==DemoInteraction.ToEarthProvince;
                MapDot(r,Point(m.transform.position),4,gate?new Color(.38f,.76f,1):m.action==DemoInteraction.Resource?new Color(.42f,.85f,.48f):new Color(1,.79f,.28f));
            }
            foreach(var e in Game.VisibleEnemies())MapDot(r,Point(e.transform.position),4,new Color(.95f,.25f,.24f));
            DrawMapPointer(r,Point(Game.Hero.transform.position));
        }
        void DrawWildernessMap(){
            var r=MiniMap;GUI.DrawTexture(r,mapDisk);
            var pos=Game.Hero.transform.position;float scale=r.width/144,roadY=r.center.y+pos.z*scale,dy=Mathf.Abs(roadY-r.center.y)+2,radius=r.width*.43f;
            if(dy<radius){float chord=Mathf.Sqrt(radius*radius-dy*dy);Fill(new Rect(r.center.x-chord,roadY-2,chord*2,4),new Color(.72f,.60f,.39f));}
            foreach(var site in RealmOpenWorldLayout.Sites)MapDot(r,new Vector2(r.center.x+(site.X-pos.x)*scale,roadY),6,new Color(.94f,.77f,.31f));
            foreach(var e in Game.VisibleEnemies())MapDot(r,new Vector2(r.center.x+(e.transform.position.x-pos.x)*scale,r.center.y-(e.transform.position.z-pos.z)*scale),4,new Color(.95f,.25f,.24f));
            DrawMapPointer(r,r.center);
        }
        public HudAction TouchHit(Vector2 screen)
        {
            if(Game.TradeHud!=null&&Game.TradeHud.InputBlocked||Game.CraftHud!=null&&Game.CraftHud.InputBlocked||Game.MainMenu!=null&&Game.MainMenu.InputBlocked)return HudAction.Blocked;
            var p=ToLogical(screen);
            if(dialogue.Open)return dialogue.Hit(p,W,H,Scale);
            if(MapInputBlocked||ProfileInputBlocked)return HudAction.Blocked;
            if(chatExpanded){
                if(ChatClose.Contains(p))return HudAction.Chat;
                if(ChatHidePanel.Contains(p))return HudAction.ChatHide;
                if(ChatPrev.Contains(p))return HudAction.ChatOlder;
                if(ChatNext.Contains(p))return HudAction.ChatNewer;
                for(int i=0;i<3;i++)if(ChatTabRect(i).Contains(p))return (HudAction)((int)HudAction.ChatDialogue+i);
                return HudAction.Blocked;
            }
            if(map)return AtlasLayout.Hit(p);
            if(menu){
                if(heroProfile.Page==HeroProfilePage.Talents){
                    if(!heroProfile.CanHit(Safe))return HudAction.Blocked;
                    if(TalentClose.Contains(p))return HudAction.ProfileOverview;
                    if(LearnButton.Contains(p))return HudAction.LearnTalent;
                    int node=TalentLayout.Hit(p);if(node>=0)return (HudAction)((int)HudAction.Talent0+node);
                    return HudAction.Blocked;
                }
                switch(heroProfile.Hit(ProfileLayout,Safe,p)){
                    case HeroProfileHit.Close:return HudAction.Menu;
                    case HeroProfileHit.Overview:return HudAction.ProfileOverview;
                    case HeroProfileHit.Talents:return HudAction.ProfileTalents;
                    case HeroProfileHit.Journey:return HudAction.ProfileJourney;
                    case HeroProfileHit.RotateLeft:return HudAction.ProfileRotateLeft;
                    case HeroProfileHit.RotateRight:return HudAction.ProfileRotateRight;
                    default:return HudAction.Blocked;
                }
            }
            if(TouchPlay){
                // If the displayed map is stale, do not let an old resource
                // row fall through to a newly moved context/attack control.
                if(gatherMap.Count>0&&!gatherMap.Matches(Safe))return HudAction.Blocked;
                for(int i=0;i<gatherMap.Count;i++)if(Play.Gather(i).Contains(p))
                    return gatherMap.Item(i)?(i==0?HudAction.GatherFirst:HudAction.GatherSecond):HudAction.Blocked;
                return Play.Hit(p,chatHidden,ChatPreviewVisible,gatherMap.Count==0&&Game.Hero.Target!=null,Game.Hero.CanAdjustHeight,Game.InCombatZone,Fighting(),MagicAllowed);
            }
            if(CircleContains(MenuButton,p))return HudAction.MainMenu;
            if(CircleContains(HeroButton,p))return HudAction.Menu;
            if(CircleContains(CameraButton,p))return HudAction.Camera;
            if(CircleContains(BagButton,p))return HudAction.Inventory;
            if(CircleContains(MiniMap,p))return HudAction.Map;
            if(chatHidden){if(CircleContains(ChatShow,p))return HudAction.OnlineChat;}
            else{
                if(CircleContains(ChatHide,p))return HudAction.ChatHide;
                if(CircleContains(ChatExpand,p))return HudAction.OnlineChat;
                if(ChatBox.Contains(p))return HudAction.Chat;
            }
            if(Game.Hero.Target&&ContextButton.Contains(p))return HudAction.Use;
            if(Quest.Contains(p))return HudAction.ChatQuest;
            if(Game.Hero.CanAdjustHeight){if(Ascend.Contains(p))return HudAction.Ascend;if(Descend.Contains(p))return HudAction.Descend;if(TravelButton.Contains(p))return HudAction.Travel;}
            if(Game.Hero.TouchMode){
                if(CircleContains(RunButton,p))return HudAction.RunToggle;
                if(Game.InCombatZone&&CircleContains(CycleButton,p))return HudAction.CycleTarget;
                for(int i=0;i<6;i++)if(ShowAction(i,Fighting(),MagicAllowed)&&CircleContains(Action(i),p))return new[]{HudAction.Use,HudAction.Attack,HudAction.Magic,HudAction.Guard,HudAction.Dodge,HudAction.Potion}[i];
            }
            if(Stats.Contains(p))return HudAction.Blocked;
            return HudAction.None;
        }
        public bool InJoystick(Vector2 screen){
            var p=ToLogical(screen);return TouchPlay?Play.JoyZone.Contains(p):p.x>=0&&p.x<=Mathf.Min(195,W*.32f)&&p.y>=H-142&&p.y<=H;
        }
        public void Dispatch(HudAction a)
        {
            if(dialogue.Open){InvalidateGatherChoices();dialogue.Dispatch(Game,a);return;}
            if(MapInputBlocked||ProfileInputBlocked)return;
            if(a==HudAction.ProfileOverview||a==HudAction.ProfileTalents||a==HudAction.ProfileJourney){
                ProfilePage(a==HudAction.ProfileOverview?HeroProfilePage.Overview:a==HudAction.ProfileTalents?HeroProfilePage.Talents:HeroProfilePage.Journey);return;
            }
            if(a==HudAction.ProfileRotateLeft||a==HudAction.ProfileRotateRight){if(menu)heroProfile.Rotate(a==HudAction.ProfileRotateLeft?-35:35);return;}
            if(a==HudAction.GatherFirst||a==HudAction.GatherSecond){
                int i=a==HudAction.GatherFirst?0:1;
                if(!MenuOpen&&gatherMap.TryTake(i,Safe,out var item,out var id)&&item)Game.Hero.UseResource(item,id);
                return;
            }
            if(a==HudAction.MainMenu||a==HudAction.Menu||a==HudAction.Map||a==HudAction.Inventory||a==HudAction.Chat||a==HudAction.ChatHide||a==HudAction.ChatQuest||a==HudAction.ChatDialogue||a==HudAction.ChatEvents)InvalidateGatherChoices();
            if((int)a>=(int)HudAction.Talent0&&(int)a<(int)HudAction.Talent0+DemoProgress.TalentCount){if(menu&&heroProfile.Page==HeroProfilePage.Talents)selectedTalent=(int)a-(int)HudAction.Talent0;return;}
            if(a==HudAction.LearnTalent){if(menu&&heroProfile.Page==HeroProfilePage.Talents&&Game.Progress.CanLearnTalent(selectedTalent))Game.LearnTalent(selectedTalent);return;}
            if(menu&&a!=HudAction.Menu)return;
            if(a==HudAction.OnlineChat){InvalidateGatherChoices();chatExpanded=false;RealmCoopMode.OpenChat(Game.MainMenu);return;}
            if(a==HudAction.Chat){if(chatExpanded)chatExpanded=false;else OpenChat(journal.Dialogue.Count>0?0:1);return;}
            if(a==HudAction.ChatHide){SetChatHidden(true);return;}
            if(a==HudAction.ChatShow){SetChatHidden(false);return;}
            if(a==HudAction.ChatDialogue||a==HudAction.ChatEvents||a==HudAction.ChatQuest){OpenChat((int)a-(int)HudAction.ChatDialogue);return;}
            if(a==HudAction.ChatOlder){
                if(chatPage>0)chatPage--;
                else if(chatTab!=2&&chatIndex>0){chatIndex--;chatPage=int.MaxValue;cachedChatText=null;}
                return;
            }
            if(a==HudAction.ChatNewer){
                if(chatPage+1<chatPages.Count)chatPage++;
                else if(chatTab!=2&&chatIndex+1<ChatEntries.Count){chatIndex++;chatPage=0;cachedChatText=null;}
                return;
            }
            if(a==HudAction.MainMenu){Game.Hero.ClearInput();Game.MainMenu.Show();return;}
            if(a==HudAction.Menu){if(map){mapTransitionFrame=Time.frameCount;map=false;worldAtlas.ResetContacts();Game.Hero.ClearInput();return;}if(menu)CloseHeroProfile();else OpenHeroProfile();Game.Hero.ClearInput();if(menu)Cursor.lockState=CursorLockMode.None;return;}
            if(a==HudAction.Quality){Game.CycleQuality();Game.SetMessage("Графика: "+Game.QualityName);return;}
            if(a==HudAction.Camera){Game.Hero.ToggleCamera();return;}
            if(a==HudAction.RunToggle){Game.Hero.ToggleRun();return;}
            if(a==HudAction.CycleTarget){if(Game.InCombatZone)Game.Hero.CycleTarget();return;}
            if(a==HudAction.AtlasMode){if(map)worldAtlas.Cycle(Game);return;}
            if(a==HudAction.AtlasZoomIn||a==HudAction.AtlasZoomOut){if(map)worldAtlas.Zoom(AtlasLayout,a==HudAction.AtlasZoomIn?1.35f:1/1.35f);return;}
            if(a==HudAction.AtlasCenter){if(map)worldAtlas.Center(AtlasLayout,Game,CurrentMapRoot());return;}
            if(a==HudAction.Map){InvalidateGatherChoices();mapTransitionFrame=Time.frameCount;map=!map;Game.Hero.ClearInput();worldAtlas.ResetContacts();if(map){CloseHeroProfile();chatExpanded=false;worldAtlas.Open(Game);Cursor.lockState=CursorLockMode.None;}return;}
            if(a==HudAction.Travel){Game.Hero.ToggleTravel();return;}
            if(a==HudAction.Inventory){CloseHeroProfile();Game.Hero.ClearInput();Game.TradeHud.ShowInventory();return;}
            if(a==HudAction.Train){Game.Train();return;}
            if(a==HudAction.Buy){Game.BuyPotion();return;}
            if(menu)return;
            switch(a){
                case HudAction.Use: Game.Hero.UseTarget();break;
                case HudAction.Attack:Game.Hero.Attack(false);break;
                case HudAction.Magic:if(MagicAllowed)Game.Hero.Attack(true);break;
                case HudAction.Guard:if(!Game.Hero.TouchMode||Fighting())Game.Hero.Guard();break;
                case HudAction.Dodge:if(!Game.Hero.TouchMode||Fighting())Game.Hero.Dodge();break;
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
            Fill(r,new Color(.03f,.05f,.08f,.83f));Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value/Mathf.Max(1,max)),r.height),c);
            Fill(new Rect(r.x,r.y,r.width*Mathf.Clamp01(value/Mathf.Max(1,max)),Mathf.Max(1,r.height*.19f)),new Color(1,1,1,.24f));
            GUI.Label(r,TouchPlay?FitLabel(caption,playMicro,r):caption,TouchPlay?playMicro:micro);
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
            if(Game==null||Game.Hero==null||Game.CreationOpen||(Game.TradeHud!=null&&Game.TradeHud.Open)||(Game.CraftHud!=null&&Game.CraftHud.Open)||(Game.MainMenu!=null&&Game.MainMenu.Open)){InvalidateGatherChoices();return;}
            if(Game.Hero.TouchMode&&Event.current.type!=EventType.Repaint)return;
            if(panel==null)CreateStyles();
            if(TouchPlay){playSmall.fontSize=playContext.fontSize=Mathf.RoundToInt(Play.Font);playPreview.fontSize=playMicro.fontSize=Mathf.RoundToInt(Play.SmallFont);}
            float s=Scale,w=W,h=H;var a=Safe;bool touch=Game.Hero.TouchMode;
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(a.x,Screen.height-a.yMax,0),Quaternion.identity,new Vector3(s,s,1))*old;
            if(dialogue.Open){InvalidateGatherChoices();dialogue.Draw(Game,w,h,s,touch);GUI.matrix=old;return;}
            if(map){InvalidateGatherChoices();DrawAtlas(w,h,touch);GUI.matrix=old;return;}
            if(menu){InvalidateGatherChoices();if(heroProfile.Page==HeroProfilePage.Talents){DrawTalents(w,h,touch);if(Event.current.type==EventType.Repaint&&heroProfile.Page==HeroProfilePage.Talents)heroProfile.MarkPainted(Safe);}else heroProfile.Draw(ProfileLayout,Safe,Game,touch,Dispatch);GUI.matrix=old;return;}
            var p=Game.Progress;DrawWorldCombat();DrawMiniMap();Rect r=Stats;
            Fill(r,new Color(.03f,.055f,.08f,touch ? .26f : .57f));
            CompactBar(touch?Play.Hp:new Rect(r.x+3,r.y+2,r.width-6,14),p.Hp,p.MaxHp,new Color(.80f,.17f,.26f,.96f),"HP "+p.Hp+"/"+p.MaxHp);
            CompactBar(touch?Play.Mp:new Rect(r.x+3,r.y+17,r.width-6,14),p.Mana,p.MaxMana,new Color(.12f,.59f,.88f,.94f),"MP "+p.Mana+"/"+p.MaxMana);
            CompactBar(touch?Play.Stamina:new Rect(r.x+3,r.y+32,r.width-6,14),Game.Hero.Stamina,RealmRules.MaxStamina,new Color(.26f,.82f,.47f,.94f),(touch&&Play.Stamina.width*Scale<80?"":"Вын. ")+Mathf.RoundToInt(Game.Hero.Stamina)+"/"+Mathf.RoundToInt(RealmRules.MaxStamina));
            CompactBar(touch?Play.Xp:new Rect(r.x+3,r.y+47,r.width-6,5),p.Xp,p.XpGoal,new Color(.98f,.66f,.22f,.96f),"");
            r=Quest;
            string area=Game.AreaName+(Game.Atmosphere?" · "+Game.Atmosphere.ClockText+(Game.Atmosphere.IsNight?" · ночь":""):"");
            if(touch){
                Fill(r,new Color(.02f,.04f,.07f,.22f));
                var line=new Rect(r.x,r.y,r.width,r.height*.48f);
                GUI.Label(line,FitLabel(area+(Game.InCombatZone?" · PvE":""),playSmall,line),playSmall);
                var task=new Rect(r.x,line.yMax,r.width-Play.SmallFont*1.3f,r.height-line.height);
                GUI.Label(task,FitLabel(Game.QuestText,playSmall,task),playSmall);
                float e=Play.SmallFont;GUI.DrawTexture(new Rect(r.xMax-e,task.y+(task.height-e)*.5f,e,e),icons[14]);
                GUI.Label(Play.Level,FitLabel("Ур. "+p.Level+" · "+p.Gold+" м.",playSmall,Play.Level),playSmall);
                GUI.Label(Play.Battery,FitLabel(batteryText,playSmall,Play.Battery),playSmall);
            }else{
                GUI.Label(new Rect(r.x,r.y,r.width,20),area,small);
                GUI.Label(new Rect(r.x,r.y+20,r.width-20,22),Game.QuestText,small);
                GUI.DrawTexture(new Rect(r.xMax-18,r.y+20,18,18),icons[14]);
                if(GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(HudAction.ChatQuest);
                GUI.Label(new Rect(8,99,112,22),"Ур. "+p.Level+"  · "+p.Gold+" м.",small);
                GUI.Label(new Rect(124,99,100,22),batteryText,small);
                GUI.Label(new Rect(104,51,Mathf.Max(70,Quest.width),20),Game.InCombatZone?"ОПАСНАЯ ЗОНА · PvE":"МИРНАЯ ЗОНА",small);
            }
            RoundNav(MenuButton,9,new Color(.36f,.56f,.76f),HudAction.MainMenu,touch);
            RoundNav(HeroButton,8,new Color(.75f,.41f,.84f),HudAction.Menu,touch,p.SkillPoints>0?p.SkillPoints.ToString():null);
            RoundNav(CameraButton,6,new Color(.20f,.68f,.83f),HudAction.Camera,touch);
            RoundNav(BagButton,7,new Color(.78f,.52f,.22f),HudAction.Inventory,touch);
            if(lastLevel<0)lastLevel=p.Level;
            else if(p.Level>lastLevel){lastLevel=p.Level;levelUntil=Time.unscaledTime+5;}
            if(Time.unscaledTime<levelUntil)GUI.Label(new Rect(w*.5f-140,h*.28f,280,29),"НОВЫЙ УРОВЕНЬ · "+p.Level+"  ✦",title);
            if(Game.InWater)CompactBar(touch?Play.Air:new Rect(w*.50f-72,76,144,15),Game.Hero.Air,Game.Hero.MaxAir,new Color(.20f,.75f,.89f,.92f),"Воздух "+Mathf.CeilToInt(Game.Hero.Air)+" с");
            bool naturalFlight=Game.Hero.Flying&&Game.Hero.InnateFlight&&!Game.InWater;
            if(naturalFlight)GUI.Label(touch?Play.Air:new Rect(w*.5f-90,76,180,18),touch?"Свободный полёт":"Полёт без расхода сил",touch?playMicro:micro);
            if(Game.InCombatZone&&Game.Hero.NearEnemy){
                var e=Game.Hero.NearEnemy;var er=touch?Play.Enemy:new Rect(w*.5f-90,Game.InWater||naturalFlight?94:76,180,28);
                float eh=touch?er.height*.5f:15;
                var enemyName=new Rect(er.x,er.y,er.width,eh);
                string enemy=e.Title+(e.Armoured?" · БРОНЯ":e.WindingUp?" !!":"");
                GUI.Label(enemyName,touch?FitLabel(enemy,playMicro,enemyName):enemy,touch?playMicro:micro);
                CompactBar(new Rect(er.x+3,er.y+eh,er.width-6,touch?er.height-eh:12),e.Hp,e.MaxHp,new Color(.73f,.16f,.23f,.90f),e.Hp+"/"+e.MaxHp);
            }
            if(!Game.Hero.Tactical)GUI.Label(new Rect(w*.5f-14,h*.5f-14,28,28),"+",hint);
            if(Game.Hero.Target&&!touch)GUI.Label(Target,Game.Hero.Target.caption+" · E",hint);
            DrawChat(touch);if(!DrawGatherChoices(touch))DrawContext(touch);DrawStaminaArc(touch);
            if(touch){
                RoundNav(RunButton,Game.Hero.RunRequested?11:16,Game.Hero.RunRequested?new Color(.25f,.90f,.50f):new Color(.39f,.60f,.80f),HudAction.RunToggle,touch);
                if(Game.InCombatZone)RoundNav(CycleButton,10,Game.Hero.LockedEnemy?new Color(.93f,.34f,.24f):new Color(.30f,.65f,.92f),HudAction.CycleTarget,touch);
                // A faint idle anchor shows where locomotion is available;
                // holding the stick reveals the full floating control.
                var j=Joy;bool held=Game.Hero.JoystickHeld;if(held)j.center=ToLogical(Game.Hero.JoystickOrigin);
                var color=GUI.color;GUI.color=new Color(.30f,.65f,.82f,held ? .64f : .22f);GUI.DrawTexture(j,orb);GUI.color=new Color(1,1,1,held?1:.45f);GUI.DrawTexture(j,ring);
                var stick=held?Game.Hero.TouchJoystick:Vector2.zero;var center=j.center+new Vector2(stick.x,-stick.y)*(j.width*.35f);
                float thumbD=j.width*.30f;var thumb=new Rect(center.x-thumbD*.5f,center.y-thumbD*.5f,thumbD,thumbD);GUI.color=new Color(.44f,.78f,.94f,held ? .95f : .35f);GUI.DrawTexture(thumb,orb);GUI.color=new Color(1,1,1,held?1:.45f);GUI.DrawTexture(thumb,ring);
                GUI.color=color;
                if(Game.Hero.CanAdjustHeight){
                    DrawTravel(TravelButton,Game.Hero.TravelAction,Game.Hero.HeightCaption);
                    DrawTravel(Ascend,"↑",null);DrawTravel(Descend,"↓",null);
                }
                Color[] colors={new Color(.17f,.72f,.53f),new Color(.96f,.32f,.16f),new Color(.59f,.27f,.95f),new Color(.16f,.60f,.93f),new Color(.27f,.81f,.49f),new Color(.88f,.24f,.48f)};
                for(int i=0;i<6;i++){
                    if(!ShowAction(i,Fighting(),MagicAllowed))continue;
                    float ready=(i==1||i==2)?1-Mathf.Clamp01(Game.Hero.CooldownFraction):1;
                    if(i==1&&Game.Hero.Stamina<(p.Character.Class==RealmClass.Duelist?7:10)||i==2&&p.Mana<12||i==3&&Game.Hero.Stamina<8||i==4&&(Game.Hero.Dodging||Game.Hero.Stamina<Mathf.Max(2,RealmCombatRules.DodgeCost(p.Character.Agility)-p.TalentDodgeDiscount))||i==5&&p.Potions==0)ready=0;
                    string label=i==1?p.Character.Class==RealmClass.Archer?"Выстрел":"Удар":i==2?p.Character.Class==RealmClass.Healer?"Лечение":"Магия":i==3?"Щит":i==4?"Уворот":"Зелье "+p.Potions;
                    DrawOrb(i,colors[i],label,ready);
                }
            }else GUI.Label(new Rect(12,h-40,w-24,31),"WASD · Shift бег · ЛКМ удар · E действие"+(MagicAllowed?" · Q магия":"")+" · PageUp/PageDown высота · Esc меню",body);
            if(Game.Hero.Guarding)GUI.Label(new Rect(w*.5f-90,h*.5f-28,180,25),"ЗАЩИТА",hint);
            if(chatExpanded)DrawChatHistory(touch);
            GUI.matrix=old;
        }
        void DrawDialogueNav(Rect r,HudAction action,bool touch){
            if(!RealmImperialUiArt.Dialogue(r,dialogueMedalStyle,Scale,chatHidden)){
                RoundNav(r,12,new Color(.25f,.72f,.81f),action,touch);return;
            }
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(action);
        }
        void DrawOnlineChatNav(Rect r,bool touch){
            int unread=RealmCoopMode.ChatUnread(Game.MainMenu);string badge=unread>0?unread.ToString():null;
            if(!RealmImperialUiArt.Dialogue(r,dialogueMedalStyle,Scale,false,"Чат")){
                RoundNav(r,12,new Color(.25f,.72f,.81f),HudAction.OnlineChat,touch,badge);return;
            }
            if(unread>0){float d=Mathf.Max(10,r.width*.28f);var b=new Rect(r.xMax-d,r.y,d,d);Fill(b,new Color(.62f,.22f,.13f,.98f));GUI.Label(b,badge,micro);}
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(HudAction.OnlineChat);
        }
        void ChatArtBtn(Rect r,string label,HudAction action,bool selected,bool touch){
            RealmImperialUiArt.Plate(r,selected);chatArtButton.fontSize=Mathf.Max(10,(int)Mathf.Min(17,r.height*.38f));
            var content=new GUIContent(label);
            while(chatArtButton.fontSize>9&&chatArtButton.CalcSize(content).x>r.width-12)chatArtButton.fontSize--;
            chatArtButton.normal.textColor=RealmImperialUiArt.Ivory;
            GUI.Label(r,content,chatArtButton);
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(action);
        }
        void DrawChat(bool touch){
            if(touch){
                DrawOnlineChatNav(ChatExpand,touch);
                if(ChatPreviewVisible){var box=ChatBox;Fill(box,new Color(.025f,.055f,.09f,.48f));var pad=new Rect(box.x+3,box.y+2,box.width-6,box.height-4);GUI.Label(pad,FitLabel(previewMessage,playPreview,pad),playPreview);}
                return;
            }
            if(chatHidden){DrawOnlineChatNav(ChatShow,touch);return;}
            var r=ChatBox;Fill(r,new Color(.025f,.055f,.09f,.75f));
            Fill(new Rect(r.x,r.y,2,r.height),new Color(.36f,.78f,.84f));
            // No separate title consuming a line: the latest text occupies the full box.
            GUI.Label(new Rect(r.x+6,r.y+3,r.width-12,r.height-6),journal.Latest??"Диалоги и события",chatPreview);
            DrawOnlineChatNav(ChatExpand,touch);
            RoundNav(ChatHide,15,new Color(.53f,.45f,.68f),HudAction.ChatHide,touch);
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(HudAction.Chat);
        }
        void DrawChatHistory(bool touch){
            var r=ChatPanel;Fill(new Rect(0,0,W,H),new Color(.015f,.025f,.045f,.55f));RealmImperialUiArt.Panel(r);
            GUI.Label(new Rect(r.x+12,r.y+8,r.width-175,ChatButtonHeight),"Журнал героя",title);
            ChatArtBtn(ChatClose,"Назад",HudAction.Chat,false,touch);
            ChatArtBtn(ChatHidePanel,"Скрыть",HudAction.ChatHide,false,touch);
            string[] labels={"Диалоги","События","Задание"};
            for(int i=0;i<3;i++)ChatArtBtn(ChatTabRect(i),labels[i],(HudAction)((int)HudAction.ChatDialogue+i),i==chatTab,touch);
            string message;
            if(chatTab==2)message=Game.QuestText??"Нет активного задания.";
            else{
                var entries=ChatEntries;chatIndex=Mathf.Clamp(chatIndex,0,Mathf.Max(0,entries.Count-1));
                message=entries.Count>0?entries[chatIndex]:chatTab==0?"Поговори с жителем. Его ответ появится здесь.":"Событий пока нет.";
            }
            var content=ChatBody;
            if(cachedChatText!=message||cachedChatWidth!=content.width||cachedChatHeight!=content.height){
                cachedChatText=message;cachedChatWidth=content.width;cachedChatHeight=content.height;
                chatPages=RealmDialogueJournal.Pages(message,x=>chatText.CalcHeight(new GUIContent(x),content.width)<=content.height);
            }
            chatPage=Mathf.Clamp(chatPage,0,Mathf.Max(0,chatPages.Count-1));
            if(chatPages.Count>0)GUI.Label(content,chatPages[chatPage],chatText);
            string counter=chatTab==2?"Задание":ChatEntries.Count==0?"0 / 0":(chatIndex+1)+" / "+ChatEntries.Count;
            if(chatPages.Count>1)counter+=" · "+(chatPage+1)+"/"+chatPages.Count;
            GUI.Label(new Rect(r.center.x-72,ChatPrev.y,144,ChatButtonHeight),counter,hint);
            ChatArtBtn(ChatPrev,"Раньше",HudAction.ChatOlder,false,touch);
            ChatArtBtn(ChatNext,"Дальше",HudAction.ChatNewer,false,touch);
        }
        static readonly Color[] TalentColors={new Color(.86f,.36f,.25f),new Color(.34f,.65f,.85f),new Color(.61f,.41f,.93f),new Color(.33f,.80f,.53f)};
        static readonly string[] TalentArts={"sword","plate","orb","compass"};
        static readonly int[] TalentIcons={1,3,2,4};
        void TalentButton(Rect r,string text,HudAction action,Color tint,bool touch,GUIStyle style){
            var old=GUI.color;GUI.color=tint;GUI.DrawTexture(r,navBg);GUI.color=old;GUI.Label(r,text,style);
            if(!touch&&GUI.Button(r,GUIContent.none,GUIStyle.none))Dispatch(action);
        }
        void DrawTalents(float w,float h,bool touch){
            Fill(new Rect(0,0,w,h),new Color(.025f,.045f,.085f,.98f));
            var p=Game.Progress;var l=new RealmTalentLayout(w,h);var label=l.LargeTargets?talentLabelTall:talentLabelWide;
            var heading=l.LargeTargets?talentTitleTall:talentTitleWide;var text=l.LargeTargets?talentTextTall:talentTextWide;
            var req=l.LargeTargets?talentReqTall:talentReqWide;var action=l.LargeTargets?talentActionTall:talentActionWide;
            GUI.Label(l.Header,(l.LargeTargets?"Навыки · ":Game.ActiveName+" · Навыки · ")+RealmRules.ClassName(p.Character.Class),heading);
            GUI.Label(l.Subtitle,"Свободно: "+p.SkillPoints+" · Ур. "+p.Level+" · Сила "+(p.Strength+p.Character.Strength),req);
            TalentButton(l.Close,"Назад",HudAction.ProfileOverview,new Color(.25f,.40f,.51f),touch,action);
            for(int i=4;i<DemoProgress.TalentCount;i++)Fill(l.Connector(i),p.TalentRank(i-4)>0?TalentColors[i%4]:new Color(.25f,.30f,.38f));
            for(int i=0;i<DemoProgress.TalentCount;i++){
                var card=l.Card(i);var r=l.Icon(i);bool learned=p.TalentRank(i)>0,available=p.CanLearnTalent(i),selected=i==selectedTalent;var c=GUI.color;
                Fill(card,selected?new Color(.21f,.30f,.38f):new Color(.09f,.14f,.22f));
                Fill(new Rect(card.x,card.y,card.width,selected?3:2),selected?new Color(.98f,.77f,.35f):TalentColors[i%4]);
                GUI.color=learned||available?TalentColors[i%4]:new Color(.26f,.31f,.42f,.72f);GUI.DrawTexture(r,orb);GUI.color=Color.white;GUI.DrawTexture(r,ring);
                if(selected)GUI.DrawTexture(r,cooldownRings[12]);
                var art=IconArt(TalentArts[i%4]);
                GUI.DrawTexture(new Rect(r.x+r.width*.16f,r.y+r.height*.07f,r.width*.68f,r.height*.65f),art?art:icons[TalentIcons[i%4]],ScaleMode.ScaleToFit,true);
                if(!learned&&!available)GUI.DrawTexture(r,shade);
                GUI.Label(new Rect(r.x,r.y+r.height*.59f,r.width,r.height*.39f),learned?p.TalentRank(i).ToString():available?"+":"×",label);
                GUI.Label(l.Label(i),l.LabelText(i,DemoProgress.TalentNames[i]),l.LabelSizeFor(i)==18?talentLabelCompact:label);GUI.color=c;
                if(!touch&&GUI.Button(card,GUIContent.none,GUIStyle.none))selectedTalent=i;
            }
            Box(l.Detail);int sel=selectedTalent;
            GUI.Label(l.Name,l.DetailNameText(sel,DemoProgress.TalentNames[sel]),heading);
            GUI.Label(l.Effect,DemoProgress.TalentEffects[sel]+" за ранг\nРанг: "+p.TalentRank(sel)+" / "+DemoProgress.TalentCap(sel),text);
            string requirement=p.CanLearnTalent(sel)?"Можно изучить · 1 очко":p.SkillPoints==0?"Нужно очко навыка":p.Level<DemoProgress.TalentLevel(sel)?"Нужен уровень "+DemoProgress.TalentLevel(sel):sel>=4&&p.TalentRank(sel-4)==0?"Сначала: "+DemoProgress.TalentNames[sel-4]:"Максимальный ранг";
            GUI.Label(l.Requirement,requirement,req);
            TalentButton(l.Learn,p.CanLearnTalent(sel)?"Изучить · 1":"Недоступно",HudAction.LearnTalent,p.CanLearnTalent(sel)?new Color(.34f,.48f,.25f):new Color(.22f,.26f,.32f),touch,action);
        }
        void DrawAtlas(float w,float h,bool touch)=>worldAtlas.Draw(AtlasLayout,Game,CurrentMapRoot(),w,h,touch,Dispatch);
        void OnApplicationPause(bool paused){if(paused){InvalidateGatherChoices();worldAtlas.ResetContacts();heroProfile.Suspend();}else heroProfile.Resume();}
        void OnApplicationFocus(bool focused){if(!focused){InvalidateGatherChoices();worldAtlas.ResetContacts();heroProfile.Suspend();}else heroProfile.Resume();}
        void OnDisable(){CloseHeroProfile();}
        void OnDestroy(){heroProfile.Dispose();dialogue.Destroy();if(gatherPill)Destroy(gatherPill);if(bg)Destroy(bg);if(ring)Destroy(ring);if(orb)Destroy(orb);if(shade)Destroy(shade);if(navBg)Destroy(navBg);worldAtlas.Dispose();if(mapDisk)Destroy(mapDisk);if(mapBase)Destroy(mapBase);foreach(var t in icons)if(t)Destroy(t);foreach(var t in cooldownRings)if(t)Destroy(t);}
    }
}
