using UnityEngine;
using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Persistent title menu and four separate local campaigns.
    public sealed class RealmMainMenu:MonoBehaviour
    {
        public DemoBootstrap Game;
        public bool Open{get;private set;}
        int page,selected=-1;
        string notice="";
        RealmSlotSummary[] slots=new RealmSlotSummary[RealmCharacterSlots.Count];
        float blockedUntil,menuTapAfter;
        public bool InputBlocked=>Open||Time.unscaledTime<blockedUntil;
        GUIStyle title,text,button;
        Rect tapSafe;bool tapReady;
        readonly List<KeyValuePair<Rect,Action>> taps=new List<KeyValuePair<Rect,Action>>();
        Rect Safe=>Screen.safeArea.width>0&&Screen.safeArea.height>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;float H=>Safe.height/Scale;
        void Refresh(){for(int i=0;i<slots.Length;i++)slots[i]=RealmCharacterSlots.Summary(i);}
        void InvalidateTapMap(){taps.Clear();tapReady=false;}
        void Page(int value){InvalidateTapMap();page=value;menuTapAfter=Time.unscaledTime+.15f;}
        public void Show()
        {
            InvalidateTapMap();
            Game.Hud.ClosePanels();if(Game.TradeHud.Open)Game.TradeHud.Close();if(Game.CraftHud.Open)Game.CraftHud.Close();
            Game.Hero.ClearInput();
            notice=Game.CreationOpen||Game.SaveCharacter()?"":"Сохранение не удалось. Не закрывай игру, повтори сохранение.";
            Refresh();Open=true;page=0;selected=-1;menuTapAfter=Time.unscaledTime+.18f;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
        }
        public void ShowSlots(string error="")
        {Show();notice=error;Page(1);}
        public void Continue()
        {InvalidateTapMap();Open=false;page=0;blockedUntil=Time.unscaledTime+.28f;Time.timeScale=1;}
        int LastSlot()
        {
            int last=PlayerPrefs.GetInt("seal_last_character",-1);
            if(RealmCharacterSlots.ValidSlot(last)&&slots[last]?.Readable==true)return last;
            for(int i=0;i<slots.Length;i++)if(slots[i]?.Readable==true)return i;
            return -1;
        }
        void Select(int slot)
        {
            if(slots[slot].Readable){
                if(!Game.RequestSlot(slot,false))notice="Сохранение не читается или текущий герой не сохранён.";
            }else if(!slots[slot].Occupied){
                if(!Game.RequestSlot(slot,true))notice="Не удалось безопасно переключить персонажа.";
            }else notice="Ячейка повреждена. Можно архивировать её, не удаляя файл.";
        }
        void Resume()
        {
            if(!Game.CreationOpen){Continue();return;}
            int slot=LastSlot();if(slot>=0){Select(slot);return;}
            Page(1);
        }
        void Update()
        {
            if(Game==null)return;
            if(Input.GetKeyDown(KeyCode.Escape)){
                if(Open){if(page!=0)Page(0);else if(!Game.CreationOpen)Continue();else Page(2);}
                else{
                    // Android Back first dismisses the active game sheet.
                    // It must not replace a covered view with another overlay.
                    if(Game.TradeHud!=null&&Game.TradeHud.Open){Game.TradeHud.Close();return;}
                    if(Game.CraftHud!=null&&Game.CraftHud.Open){Game.CraftHud.Close();return;}
                    if(Game.Hud!=null&&Game.Hud.TryCloseOverlay())return;
                    Show();
                }
            }
            if(!Open||!Game.Hero.TouchMode||Time.unscaledTime<menuTapAfter)return;
            Rect safe=Safe;float scale=Scale;
            foreach(Touch t in Input.touches)if(t.phase==TouchPhase.Began){
                var pos=new Vector2((t.position.x-safe.x)/scale,(safe.yMax-t.position.y)/scale);
                if(RealmInventoryLayout.TryConsumeTap(tapSafe,safe,ref tapReady,taps,pos))return;
            }
        }
        void Styles()
        {
            title=new GUIStyle(GUI.skin.label){fontSize=25,fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true};
            title.normal.textColor=new Color(.97f,.81f,.46f);
            text=new GUIStyle(GUI.skin.label){fontSize=15,alignment=TextAnchor.MiddleCenter,wordWrap=true};text.normal.textColor=new Color(.94f,.95f,.97f);
            button=new GUIStyle(GUI.skin.box){fontSize=16,fontStyle=FontStyle.Bold,wordWrap=true,alignment=TextAnchor.MiddleCenter};button.normal.textColor=Color.white;
        }
        void Btn(Rect r,string value,Action action,bool selected=false)
        {
            var c=GUI.backgroundColor;GUI.backgroundColor=selected?new Color(.72f,.55f,.26f):new Color(.20f,.38f,.46f);
            if(Game.Hero.TouchMode||action==null){GUI.Box(r,value,button);if(action!=null&&Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));}
            else if(GUI.Button(r,value,button))action();GUI.backgroundColor=c;
        }
        void OnGUI()
        {
            if(!Open||Game==null)return;if(title==null)Styles();
            if(Event.current.type==EventType.Repaint){taps.Clear();tapSafe=Safe;tapReady=true;}
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var col=GUI.color;GUI.color=new Color(.025f,.045f,.075f,.96f);GUI.DrawTexture(new Rect(0,0,W,H),Texture2D.whiteTexture);GUI.color=col;
            GUI.Label(new Rect(12,6,W-24,38),page==1?"МОИ ПЕРСОНАЖИ":page==4?"УПРАВЛЕНИЕ И КАМЕРА":"ПЕЧАТЬ ЧЕТЫРЁХ ЦАРСТВ",title);
            float width=Mathf.Min(W-24,472),x=(W-width)*.5f,y=76,bottom=H-52;
            if(page==0){
                GUI.Label(new Rect(12,46,W-24,26),"Век Перемирия · "+Application.version,text);
                int last=LastSlot();string resume=!Game.CreationOpen?"Продолжить · "+Game.ActiveName:last>=0?"Продолжить · "+slots[last].Name:"Начать новую игру";
                Btn(new Rect(x,y,width,45),resume,Resume,true);
                Btn(new Rect(x,y+51,width,45),"Персонажи · 4 ячейки",()=>{Refresh();Page(1);});
                Btn(new Rect(x,y+102,width*.49f,45),"Графика · "+Game.QualityName,Game.CycleQuality);
                Btn(new Rect(x+width*.51f,y+102,width*.49f,45),"Управление",()=>Page(4));
                Btn(new Rect(x,y+153,width*.49f,45),"Обновление",RealmMobileUpdater.CheckNow);
                Btn(new Rect(x+width*.51f,y+153,width*.49f,45),"Выход",()=>Page(2));
                GUI.Label(new Rect(10,H-53,W-20,48),string.IsNullOrEmpty(notice)?"Прогресс сохраняется автоматически на этом устройстве.":notice,text);
            }else if(page==1){
                float card=(W-36)*.5f,h=Mathf.Min(94,(H-150)*.5f);
                for(int i=0;i<slots.Length;i++){
                    int slot=i;var s=slots[i];float px=12+(i%2)*(card+12),py=51+(i/2)*(h+8);
                    string suffix=s.Occupied?s.Readable?"\nВыбрать":"\nАрхивировать":"\nСоздать";
                    Btn(new Rect(px,py,card-50,h),s.Caption+suffix,()=>Select(slot),Game.ActiveSlot==i);
                    if(s.Occupied)Btn(new Rect(px+card-47,py,47,45),"⋯",()=>{selected=slot;Page(3);});
                }
                GUI.Label(new Rect(12,55+2*(h+8),W-24,45),string.IsNullOrEmpty(notice)?"Каждый герой имеет отдельный рюкзак, сюжет и мир.":notice,text);
                Btn(new Rect(12,bottom,130,44),"Назад",()=>Page(0));
            }else if(page==2){
                GUI.Label(new Rect(x,y,width,102),"Выйти из игры? Текущий герой будет сохранён.",text);
                Btn(new Rect(x,y+111,width*.48f,48),"Отмена",()=>Page(0));
                Btn(new Rect(x+width*.52f,y+111,width*.48f,48),"Выйти",()=>{if(Game.CreationOpen||Game.SaveCharacter())Application.Quit();else notice="Сохранение не удалось. Игра остаётся открытой.";},true);
                GUI.Label(new Rect(x,y+163,width,52),notice,text);
            }else if(page==4){
                float half=width*.49f,rx=x+width*.51f;
                void Change(Action change){change();Game.Hero.RefreshControls();}
                Btn(new Rect(x,y,half,48),"Джойстик: "+(RealmControlSettings.FixedJoystick?"фиксированный":"плавающий"),()=>Change(RealmControlSettings.ToggleJoystick));
                Btn(new Rect(rx,y,half,48),"Чувствительность: "+RealmControlSettings.Sensitivity.ToString("0.00")+"×",()=>Change(RealmControlSettings.CycleSensitivity));
                Btn(new Rect(x,y+54,half,48),"Бег: "+(RealmControlSettings.AutoSprint?"авто + кнопка":"только кнопка"),()=>Change(RealmControlSettings.ToggleAutoSprint));
                Btn(new Rect(rx,y+54,half,48),"Инверсия взгляда Y: "+(RealmControlSettings.InvertY?"да":"нет"),()=>Change(RealmControlSettings.ToggleInvert));
                Btn(new Rect(x,y+108,half,48),"Оружие от 1-го лица: "+(RealmControlSettings.ShowWeapon?"видно":"скрыто"),()=>Change(RealmControlSettings.ToggleWeapon));
                Btn(new Rect(rx,y+108,half,48),"Камера: "+RealmControlSettings.CameraCaption,()=>Change(RealmControlSettings.CycleZoom));
                Btn(new Rect(x,y+162,half,48),"Сброс управления",()=>Change(RealmControlSettings.Reset));
                Btn(new Rect(rx,y+162,half,48),"Назад",()=>Page(0),true);
                GUI.Label(new Rect(12,H-53,W-24,46),"Коснись цели или кнопки «Цель», веди джойстик, поворачивай взгляд свободным пальцем.",text);
            }else if(page==3){
                string name=RealmCharacterSlots.ValidSlot(selected)?slots[selected].Caption:"";
                GUI.Label(new Rect(x,y,width,98),name+"\nАрхивировать персонажа и освободить ячейку? Файлы останутся в архиве устройства.",text);
                Btn(new Rect(x,y+107,width*.48f,48),"Отмена",()=>Page(1));
                Btn(new Rect(x+width*.52f,y+107,width*.48f,48),"Архивировать",()=>{
                    if(!Game.ArchiveSlot(selected))notice="Нельзя архивировать активного героя. Сначала выбери другого.";
                    else notice="Персонаж архивирован.";
                    Refresh();Page(1);
                },true);
            }
            GUI.matrix=old;
        }
        void OnDisable(){InvalidateTapMap();}
        void OnApplicationPause(bool paused){if(paused)InvalidateTapMap();}
        void OnDestroy(){InvalidateTapMap();if(Open)Time.timeScale=1;}
    }
}
