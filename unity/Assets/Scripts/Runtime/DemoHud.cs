using UnityEngine;

namespace SealUnity
{
    public enum HudAction { None, Blocked, Use, Attack, Magic, Dodge, Guard, Potion, Menu, Train, Buy, Quality }
    public sealed class DemoHud : MonoBehaviour
    {
        public DemoBootstrap Game;
        GUIStyle panel,title,body,small,hint,button;
        Texture2D bg,ring;
        bool menu;
        public bool MenuOpen=>menu;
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
        Rect Stats=>new Rect(10,10,Mathf.Min(252,W*.45f),137);
        Rect Quest=>new Rect(Mathf.Max(270,W-274),10,Mathf.Min(264,W-280),88);
        Rect MenuButton=>new Rect(W-113,104,103,54);
        Rect QualityButton=>new Rect(W-224,104,103,54);
        Rect Joy=>new Rect(12,H-144,128,128);
        Rect Target=>new Rect(W*.5f-109,H*.5f+16,218,49);
        Rect Message=>Game.Hero.TouchMode?new Rect(145,H-84,Mathf.Max(140,W-402),72):new Rect(W*.26f,H-105,W*.48f,61);
        Rect Action(int index)=>ActionRect(W,H,index);
        public static Rect ActionRect(float width,float height,int index)
        {
            const float size=69,gap=5;
            return new Rect(width-12-(3-index%3)*(size+gap)+gap,height-12-(2-index/3)*(size+gap)+gap,size,size);
        }
        Rect Modal=>new Rect((W-Mathf.Min(W-24,450))*.5f,(H-320)*.5f,Mathf.Min(W-24,450),320);
        Rect ModalAction(int i){var m=Modal;return new Rect(m.x+14,m.y+150+i*51,m.width-28,44);}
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
            panel=new GUIStyle(GUI.skin.box);panel.normal.background=bg;
            panel.padding=new RectOffset(10,10,8,8);
            title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold};title.normal.textColor=new Color(.97f,.81f,.46f);
            body=new GUIStyle(GUI.skin.label){fontSize=18,wordWrap=true};body.normal.textColor=new Color(.93f,.96f,.98f);
            small=new GUIStyle(body){fontSize=15};
            hint=new GUIStyle(body){alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold};
            button=new GUIStyle(GUI.skin.button){fontSize=18,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};
            button.normal.textColor=Color.white;
        }
        public HudAction TouchHit(Vector2 screen)
        {
            var p=ToLogical(screen);
            if(menu){
                for(int i=0;i<3;i++)if(ModalAction(i).Contains(p))return new[]{HudAction.Train,HudAction.Buy,HudAction.Menu}[i];
                return HudAction.Blocked;
            }
            if(MenuButton.Contains(p))return HudAction.Menu;
            if(QualityButton.Contains(p))return HudAction.Quality;
            if(Game.Hero.TouchMode){
                for(int i=0;i<6;i++)if(Action(i).Contains(p))return new[]{HudAction.Use,HudAction.Attack,HudAction.Magic,HudAction.Guard,HudAction.Dodge,HudAction.Potion}[i];
            }
            if(Stats.Contains(p)||Quest.Contains(p)||Message.Contains(p))return HudAction.Blocked;
            return HudAction.None;
        }
        public bool InJoystick(Vector2 screen)=>Joy.Contains(ToLogical(screen));
        public void Dispatch(HudAction a)
        {
            if(a==HudAction.Menu){menu=!menu;if(menu)Cursor.lockState=CursorLockMode.None;return;}
            if(a==HudAction.Quality){Game.CycleQuality();return;}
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
        void Btn(Rect r,string label,HudAction a,Color tint,bool touch)
        {
            Color previous=GUI.backgroundColor;GUI.backgroundColor=tint;
            if(touch)GUI.Box(r,label,button);else if(GUI.Button(r,label,button))Dispatch(a);
            GUI.backgroundColor=previous;
        }
        void OnGUI()
        {
            if(Game==null||Game.Hero==null)return;
            if(panel==null)CreateStyles();
            float s=Scale,w=W,h=H;var a=Safe;bool touch=Game.Hero.TouchMode;
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(a.x,Screen.height-a.yMax,0),Quaternion.identity,new Vector3(s,s,1))*old;
            var p=Game.Progress;Rect r=Stats;Box(r);
            GUI.Label(new Rect(r.x+9,r.y+4,r.width-18,27),"Герой · ур. "+p.Level+"  ◈ "+p.Gold,title);
            Bar(new Rect(r.x+9,r.y+34,r.width-18,23),p.Hp,p.MaxHp,new Color(.72f,.13f,.19f),"HP "+p.Hp+"/"+p.MaxHp);
            Bar(new Rect(r.x+9,r.y+60,r.width-18,23),p.Mana,p.MaxMana,new Color(.15f,.44f,.83f),"MP "+p.Mana+"/"+p.MaxMana);
            Bar(new Rect(r.x+9,r.y+86,r.width-18,20),Game.Hero.Stamina,100,new Color(.15f,.59f,.38f),"Силы "+Mathf.RoundToInt(Game.Hero.Stamina));
            Bar(new Rect(r.x+9,r.y+109,r.width-18,18),p.Xp,p.XpGoal,new Color(.66f,.46f,.15f),"XP "+p.Xp+"/"+p.XpGoal);
            r=Quest;Box(r);GUI.Label(new Rect(r.x+8,r.y+3,r.width-16,24),Game.InRuins?"Лунные руины":"Речная Гавань",title);
            GUI.Label(new Rect(r.x+8,r.y+28,r.width-16,56),p.Quest,body);
            Btn(MenuButton,p.SkillPoints>0?"ГЕРОЙ +"+p.SkillPoints:"ГЕРОЙ",HudAction.Menu,new Color(.55f,.39f,.20f),touch);
            Btn(QualityButton,Game.QualityName,HudAction.Quality,new Color(.25f,.37f,.50f),touch);
            if(Game.Hero.NearEnemy){
                var e=Game.Hero.NearEnemy;
                var enemyRect=new Rect(10,153,Mathf.Min(252,w*.45f),46);Box(enemyRect);
                GUI.Label(new Rect(enemyRect.x+3,enemyRect.y+1,enemyRect.width-6,20),e.Title+(e.WindingUp?"  !!":""),hint);
                Bar(new Rect(enemyRect.x+6,enemyRect.y+23,enemyRect.width-12,19),e.Hp,e.MaxHp,new Color(.73f,.16f,.23f),e.Hp+"/"+e.MaxHp);
            }
            GUI.Label(new Rect(w*.5f-14,h*.5f-14,28,28),"+",hint);
            if(Game.Hero.Target){Box(Target);GUI.Label(Target,Game.Hero.Target.caption+(touch?"":" · E"),hint);}
            Box(Message);GUI.Label(new Rect(Message.x+5,Message.y+2,Message.width-10,Message.height-4),Game.Message,small);
            if(touch){
                var j=Joy;GUI.DrawTexture(j,ring);
                var stick=Game.Hero.TouchJoystick;
                var center=j.center+new Vector2(stick.x,-stick.y)*35;
                GUI.DrawTexture(new Rect(center.x-23,center.y-23,46,46),ring);
                string[] labels={"Действие","Удар","Магия","Щит","Уворот","Зелье "+p.Potions};
                Color[] colors={new Color(.31f,.53f,.48f),new Color(.71f,.24f,.22f),new Color(.45f,.34f,.78f),new Color(.22f,.44f,.65f),new Color(.37f,.49f,.31f),new Color(.62f,.35f,.48f)};
                var acts=new[]{HudAction.Use,HudAction.Attack,HudAction.Magic,HudAction.Guard,HudAction.Dodge,HudAction.Potion};
                for(int i=0;i<6;i++)Btn(Action(i),labels[i],acts[i],colors[i],true);
            }else GUI.Label(new Rect(12,h-40,w-24,31),"WASD · Shift бег · ЛКМ удар · E действие · Q магия · R блок · Space уворот · H зелье · Tab герой · Esc",body);
            if(Game.Hero.Guarding)GUI.Label(new Rect(w*.5f-90,h*.5f-28,180,25),"ЗАЩИТА",hint);
            if(menu){
                Fill(new Rect(0,0,w,h),new Color(0,0,0,.62f));r=Modal;Box(r);
                GUI.Label(new Rect(r.x+14,r.y+10,r.width-28,31),"РЮКЗАК · ПЕРСОНАЖ",title);
                GUI.Label(new Rect(r.x+14,r.y+50,r.width-28,91),"Меч путника   •   Сила +"+p.Strength+"\nЗелья: "+p.Potions+"   •   Монеты: "+p.Gold+"   •   Очки: "+p.SkillPoints+"\n"+(p.SealFound?"Печать Лунного камня":"Печать ещё не найдена"),body);
                Btn(ModalAction(0),"Прокачать силу ("+p.SkillPoints+")",HudAction.Train,new Color(.6f,.46f,.21f),touch);
                Btn(ModalAction(1),"Купить зелье · 12 монет · в городе",HudAction.Buy,new Color(.2f,.5f,.4f),touch);
                Btn(ModalAction(2),"ВЕРНУТЬСЯ В ИГРУ",HudAction.Menu,new Color(.3f,.4f,.55f),touch);
            }
            GUI.matrix=old;
        }
        void OnDestroy(){if(bg)Destroy(bg);if(ring)Destroy(ring);}
    }
}
