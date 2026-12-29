using UnityEngine;
using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Actual title/pause menu, separate from the character backpack.
    public sealed class RealmMainMenu:MonoBehaviour
    {
        public DemoBootstrap Game;
        public bool Open{get;private set;}
        int confirm;
        float blockedUntil;
        public bool InputBlocked=>Open||Time.unscaledTime<blockedUntil;
        GUIStyle title,text,button;
        readonly List<KeyValuePair<Rect,Action>> taps=new List<KeyValuePair<Rect,Action>>();
        Rect Safe=>Screen.safeArea.width>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;float H=>Safe.height/Scale;
        public void Show()
        {
            Game.Hud.ClosePanels();if(Game.TradeHud.Open)Game.TradeHud.Close();if(Game.CraftHud.Open)Game.CraftHud.Close();
            Game.Hero.ClearInput();Open=true;confirm=0;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
        }
        public void Continue()
        {Open=false;confirm=0;blockedUntil=Time.unscaledTime+.25f;Time.timeScale=1;}
        void Update()
        {
            if(Game==null)return;
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(Open){if(confirm>0)confirm=0;else if(!Game.CreationOpen)Continue();else confirm=2;}
                else Show();
            }
            if(!Open||!Game.Hero.TouchMode)return;
            foreach(Touch t in Input.touches)if(t.phase==TouchPhase.Began){
                var pos=new Vector2((t.position.x-Safe.x)/Scale,(Safe.yMax-t.position.y)/Scale);
                foreach(var hit in taps.ToArray())if(hit.Key.Contains(pos)){hit.Value();return;}
            }
        }
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=28,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            title.normal.textColor=new Color(.97f,.81f,.46f);
            text=new GUIStyle(GUI.skin.label){fontSize=16,alignment=TextAnchor.MiddleCenter,wordWrap=true};text.normal.textColor=new Color(.94f,.95f,.97f);
            button=new GUIStyle(GUI.skin.box){fontSize=18,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};button.normal.textColor=Color.white;
        }
        void Btn(Rect r,string value,Action action,bool selected=false)
        {
            var c=GUI.backgroundColor;GUI.backgroundColor=selected?new Color(.72f,.55f,.26f):new Color(.20f,.38f,.46f);
            if(Game.Hero.TouchMode){GUI.Box(r,value,button);if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));}
            else if(GUI.Button(r,value,button))action();GUI.backgroundColor=c;
        }
        void OnGUI()
        {
            if(!Open||Game==null)return;if(title==null)Styles();
            if(Event.current.type==EventType.Repaint)taps.Clear();
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var col=GUI.color;GUI.color=new Color(.025f,.045f,.075f,.90f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=col;
            GUI.Label(new Rect(12,9,W-24,46),"ПЕЧАТЬ ЧЕТЫРЁХ ЦАРСТВ",title);
            GUI.Label(new Rect(12,60,W-24,30),"Век Перемирия · "+Application.version,text);
            float width=Mathf.Min(W-24,440),x=(W-width)*.5f,y=103;
            if(confirm==0){
                Btn(new Rect(x,y,width,45),Game.CreationOpen?"Начать игру":"Продолжить",Continue,true);
                Btn(new Rect(x,y+51,width,45),Game.CreationOpen?"Как играть":"Новый герой",()=>{if(Game.CreationOpen)confirm=3;else confirm=1;});
                Btn(new Rect(x,y+102,width,45),"Графика · "+Game.QualityName,Game.CycleQuality);
                Btn(new Rect(x,y+153,width*.49f,45),"Обновление",RealmMobileUpdater.CheckNow);
                Btn(new Rect(x+width*.51f,y+153,width*.49f,45),"Выход",()=>confirm=2);
                GUI.Label(new Rect(10,H-53,W-20,48),"Возврат в меню не сбрасывает текущую сессию. Новый герой начинает кампанию заново.",text);
            }else if(confirm==3){
                GUI.Label(new Rect(x,y,width,126),"Джойстик — ходьба. Свайп — камера. Круговые навыки справа. Для полёта и плавания доступны подъём и спуск. Герой начинает в своей столице; путевые камни ведут в другие области.",text);
                Btn(new Rect(x,y+128,width,46),"Назад",()=>confirm=0);
            }else{
                GUI.Label(new Rect(x,y,width,92),confirm==1?"Создать нового героя? Незавершённый локальный сюжет и рюкзак текущей сессии будут сброшены.":"Выйти из игры? Локальный сюжет пока сохраняется только в текущем сеансе.",text);
                Btn(new Rect(x,y+100,width*.48f,48),"Отмена",()=>confirm=0);
                Btn(new Rect(x+width*.52f,y+100,width*.48f,48),"Подтвердить",()=>{if(confirm==1)Game.RestartCampaign();else Application.Quit();},true);
            }
            GUI.matrix=old;
        }
        void OnDestroy(){if(Open)Time.timeScale=1;}
    }
}
