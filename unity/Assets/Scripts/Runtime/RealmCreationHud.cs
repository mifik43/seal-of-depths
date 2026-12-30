using UnityEngine;
using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Guided creation with separate compact steps and explicit selection.
    // The same drawn hitboxes drive touch and mouse; no hidden scroll area.
    public sealed class RealmCreationHud:MonoBehaviour
    {
        public DemoBootstrap Game;
        Kingdom realm=Kingdom.Earth;
        RealmClass cls=RealmClass.Warrior;
        int[] points=new int[4];
        int step;
        float nextTap;
        string heroName;
        TouchScreenKeyboard keyboard;
        GUIStyle title,label,button;
        readonly RealmSelectionArt realmArt=new RealmSelectionArt();
        readonly List<KeyValuePair<Rect,Action>> taps=new List<KeyValuePair<Rect,Action>>();
        Rect Safe=>Screen.safeArea.width>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;
        float H=>Safe.height/Scale;
        int Left=>RealmRules.Bonus(realm,cls)-points[0]-points[1]-points[2]-points[3];
        int Primary()=>cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman?2:cls==RealmClass.Archer?3:cls==RealmClass.Duelist?1:0;
        int Secondary()=>cls==RealmClass.Archer?1:cls==RealmClass.Mage||cls==RealmClass.Healer||cls==RealmClass.Shaman?3:cls==RealmClass.Duelist?3:1;
        void Allocate(){int remain=Mathf.Max(0,Left);int first=(remain*6+5)/10;points[Primary()]+=first;points[Secondary()]+=remain-first;}
        void Change(Kingdom k,RealmClass c){if(realm==k&&cls==c)return;realm=k;cls=c;points=new int[4];Allocate();}
        void Next(int n){step=n;nextTap=Time.unscaledTime+.15f;}
        public void ResetDraft(){realm=Kingdom.Earth;cls=RealmClass.Warrior;points=new int[4];Allocate();step=0;heroName=null;}
        void Update()
        {
            if(Game==null||!Game.CreationOpen||!RealmCharacterSlots.ValidSlot(Game.ActiveSlot)||Game.MainMenu!=null&&Game.MainMenu.InputBlocked)return;
            if(keyboard!=null){heroName=keyboard.text;if(keyboard.status!=TouchScreenKeyboard.Status.Visible){heroName=RealmCharacterSlots.CleanName(heroName,Game.ActiveSlot);keyboard=null;}return;}
            if(Time.unscaledTime<nextTap)return;
            void Click(Vector2 raw){
                var point=new Vector2((raw.x-Safe.x)/Scale,(Safe.yMax-raw.y)/Scale);
                foreach(var item in taps.ToArray())if(item.Key.Contains(point)){item.Value();return;}
            }
            foreach(Touch t in Input.touches)if(t.phase==TouchPhase.Began){Click(t.position);return;}
            if(!Game.Hero.TouchMode&&Input.GetMouseButtonDown(0))Click(Input.mousePosition);
        }
        public static Rect ClassCard(float width,float height,int index)
        {
            const float margin=12;int columns=width>=600?4:2;
            float cardWidth=(width-2*margin-6*(columns-1))/columns;
            int rows=(7+columns-1)/columns;float h=Mathf.Min(70,(height-160)/rows-5);
            return new Rect(margin+(index%columns)*(cardWidth+6),55+(index/columns)*(h+5),cardWidth,h);
        }
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=22,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};title.normal.textColor=new Color(.97f,.81f,.46f);
            label=new GUIStyle(GUI.skin.label){fontSize=15,wordWrap=true};label.normal.textColor=Color.white;
            button=new GUIStyle(GUI.skin.box){fontSize=15,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};button.normal.textColor=Color.white;
        }
        void Btn(Rect r,string value,Action action,bool selected=false)
        {
            var c=GUI.backgroundColor;GUI.backgroundColor=selected?new Color(.83f,.65f,.30f):new Color(.18f,.31f,.43f);
            GUI.Box(r,value,button);GUI.backgroundColor=c;
            if(action!=null&&Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));
        }
        void OnGUI()
        {
            if(Game==null||!Game.CreationOpen||!RealmCharacterSlots.ValidSlot(Game.ActiveSlot)||Game.MainMenu!=null&&Game.MainMenu.InputBlocked)return;
            if(title==null)Styles();if(heroName==null)heroName=RealmCharacterSlots.CleanName(null,Game.ActiveSlot);
            if(Event.current.type==EventType.Repaint)taps.Clear();
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var color=GUI.color;GUI.color=new Color(.025f,.055f,.095f,.965f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=color;
            string[] headings={"ВЕК ПЕРЕМИРИЯ","1/3 · ВЫБЕРИ ЦАРСТВО","2/3 · ВЫБЕРИ КЛАСС","3/3 · ИМЯ И ХАРАКТЕРИСТИКИ"};
            if(step==1){
                var layout=new RealmSelectionLayout(W,H,Scale);
                var oldSize=title.fontSize;title.fontSize=layout.Heading;GUI.Label(layout.Header,headings[step],title);title.fontSize=oldSize;
                var oldFont=button.fontSize;button.fontSize=layout.Font;
                Btn(layout.Menu,"Меню",()=>Game.MainMenu.Show());
                realmArt.Draw(layout,realm,(r,k)=>{if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,()=>Change(k,cls)));});
                Btn(layout.Back,"Назад",()=>Next(0));Btn(layout.Next,"ДАЛЕЕ",()=>Next(2),true);button.fontSize=oldFont;
                GUI.matrix=old;return;
            }
            GUI.Label(new Rect(8,7,W-102,38),headings[step],title);Btn(new Rect(W-88,6,80,40),"Меню",()=>Game.MainMenu.Show());
            float margin=12, rowWidth=W-margin*2, bottom=H-54;
            if(step==0){
                GUI.Label(new Rect(W*.08f,58,W*.84f,H-125),RealmLore.Prologue,label);
                Btn(new Rect(W*.26f,bottom,W*.48f,45),"СОЗДАТЬ ГЕРОЯ",()=>Next(1),true);
            }else if(step==2){
                int columns=W>=600?4:2;float width=(rowWidth-6*(columns-1))/columns;
                int rows=(7+columns-1)/columns;float h=Mathf.Min(70,(H-160)/rows-5);
                for(int i=0;i<7;i++){int index=i;RealmClass c=(RealmClass)i;
                    Btn(ClassCard(W,H,i),RealmRules.ClassName(c)+(RealmRules.Native(realm,c)?"\n+10 очков":""),()=>Change(realm,(RealmClass)index),cls==c);}
                GUI.Label(new Rect(margin,60+rows*(h+5),rowWidth,66),"Выбран: "+RealmRules.ClassName(cls)+". "+RealmRules.Specialty(cls)+(RealmRules.Native(realm,cls)?" · +10 очков":" · без стартового бонуса"),label);
                Btn(new Rect(margin,bottom,104,45),"Назад",()=>Next(1));Btn(new Rect(W-180,bottom,168,45),"ДАЛЕЕ",()=>Next(3),true);
            }else{
                GUI.Label(new Rect(margin,50,rowWidth,35),RealmRules.Name(realm)+" · "+RealmRules.ClassName(cls)+" · свободных очков: "+Left,label);
                if(Game.Hero.TouchMode)Btn(new Rect(margin,85,rowWidth,42),"Имя: "+heroName,()=>{if(TouchScreenKeyboard.isSupported)keyboard=TouchScreenKeyboard.Open(heroName,TouchScreenKeyboardType.Default,false,false,false,false,"Имя героя");});
                else heroName=GUI.TextField(new Rect(margin,85,rowWidth,42),heroName,24);
                string[] names={"Сила","Ловкость","Интеллект","Зоркость"};
                float cw=(rowWidth-18)/4;
                for(int i=0;i<4;i++){int stat=i;float x=margin+i*(cw+6),y=135;
                    GUI.Label(new Rect(x,y,cw,44),names[i]+"\n"+(RealmRules.BaseStat+RealmRules.ClassStatBonus(cls,i)+points[i]),label);
                    Btn(new Rect(x,y+47,cw*.47f,42),"−",points[i]>0?()=>points[stat]--:(Action)null);
                    Btn(new Rect(x+cw*.53f,y+47,cw*.47f,42),"+",Left>0?()=>points[stat]++:(Action)null,Left>0);}
                Btn(new Rect(margin,234,rowWidth,42),"Рекомендованное распределение",()=>{points=new int[4];Allocate();});
                Btn(new Rect(margin,bottom,104,45),"Назад",()=>Next(2));
                Btn(new Rect(W-280,bottom,268,45),Left==0?"НАЧАТЬ ИГРУ":"НАЧАТЬ · ОСТАТОК АВТО",()=>{Allocate();Game.CreateCharacter(new RealmCharacter(realm,cls,points),heroName);},true);
            }
            GUI.matrix=old;
        }
    }
}
