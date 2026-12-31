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
        float blockedUntil,menuTapAfter,drawerOpenedAt;
        readonly RealmQuickMenuView drawer=new RealmQuickMenuView();
        public bool DrawerOpen=>Open&&page==0&&Game!=null&&!Game.CreationOpen;
        RealmMenuLayout Layout=>new RealmMenuLayout(W,H,Scale);
        static Rect R(MenuRect r)=>new Rect(r.X,r.Y,r.W,r.H);
        public bool InputBlocked=>Open||Time.unscaledTime<blockedUntil;
        GUIStyle title,text,button;
        Rect tapSafe;bool tapReady;
        readonly List<KeyValuePair<Rect,Action>> taps=new List<KeyValuePair<Rect,Action>>();
        Rect Safe=>Screen.safeArea.width>0&&Screen.safeArea.height>0?Screen.safeArea:new Rect(0,0,Screen.width,Screen.height);
        float Scale=>DemoHud.LayoutScale(Safe.width,Safe.height,true);
        float W=>Safe.width/Scale;float H=>Safe.height/Scale;
        void Refresh(){for(int i=0;i<slots.Length;i++)slots[i]=RealmCharacterSlots.Summary(i);}
        void InvalidateTapMap(){taps.Clear();tapReady=false;}
        void Page(int value){InvalidateTapMap();page=value;menuTapAfter=Time.unscaledTime+.15f;if(value==0)drawerOpenedAt=Time.unscaledTime;}
        public void Show()
        {
            InvalidateTapMap();
            Game.Hud.ClosePanels();if(Game.TradeHud.Open)Game.TradeHud.Close();if(Game.CraftHud.Open)Game.CraftHud.Close();
            Game.Hero.ClearInput();
            notice=Game.CreationOpen||Game.SaveCharacter()?"":"Сохранение не удалось. Не закрывай игру, повтори сохранение.";
            Refresh();Open=true;page=0;selected=-1;drawerOpenedAt=Time.unscaledTime;menuTapAfter=Time.unscaledTime+.18f;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;
        }
        public void ShowSlots(string error="")
        {Show();notice=error;Page(1);}
        public void Continue()
        {InvalidateTapMap();Open=false;page=0;blockedUntil=Time.unscaledTime+.28f;Time.timeScale=1;Game.Hero.ClearInput();}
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
            if(Game==null)return;RealmCoopMode.EnsureOnline(this);if(RealmCoopMode.LobbyOpen(this))return;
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
            title=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true,richText=false};
            title.normal.textColor=new Color(.97f,.81f,.46f);
            text=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleCenter,wordWrap=true,richText=false};text.normal.textColor=new Color(.94f,.95f,.97f);
            button=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,wordWrap=true,richText=false,alignment=TextAnchor.MiddleCenter,padding=new RectOffset(0,0,0,0)};
            button.normal.textColor=RealmImperialUiArt.Ivory;
            RealmImperialUiArt.Serif(title);RealmImperialUiArt.Serif(button);
        }
        void Btn(MenuRect box,string value,Action action,bool selected=false)
        {
            Rect r=R(box);RealmImperialUiArt.Plate(r,selected);
            var label=new Rect(r.x+7,r.y+3,r.width-14,r.height-6);
            int oldSize=button.fontSize;var content=new GUIContent(value??"");
            while(button.fontSize>Math.Max(10,(int)(oldSize*.70f))&&button.CalcHeight(content,label.width)>label.height)button.fontSize--;
            GUI.Label(label,content,button);button.fontSize=oldSize;
            bool ready=Time.unscaledTime>=menuTapAfter;
            if(Game.Hero.TouchMode||action==null||!ready){
                if(ready&&action!=null&&Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));
            }else if(GUI.Button(r,GUIContent.none,GUIStyle.none))action();
        }
        void DrawerHit(Rect r,Action action)
        {
            if(Time.unscaledTime<menuTapAfter||!DrawerOpen||action==null)return;
            if(Game.Hero.TouchMode){if(Event.current.type==EventType.Repaint)taps.Add(new KeyValuePair<Rect,Action>(r,action));}
            else if(GUI.Button(r,GUIContent.none,GUIStyle.none))action();
        }
        void OpenCoop(){
            if(Game.CreationOpen){notice="Сначала выберите персонажа для подключения к миру.";Refresh();Page(1);return;}
            // Connection settings never mutate or replace local character data.
            RealmCoopMode.Open(this);
        }
        void Shortcut(RealmMenuShortcut shortcut)
        {
            if(!DrawerOpen||Time.unscaledTime<menuTapAfter)return;
            switch(shortcut){
                case RealmMenuShortcut.Characters:Refresh();Page(1);return;
                case RealmMenuShortcut.Controls:Page(4);return;
                case RealmMenuShortcut.Graphics:Game.CycleQuality();return;
                case RealmMenuShortcut.Update:RealmMobileUpdater.CheckNow();return;
                case RealmMenuShortcut.Exit:Page(2);return;
                case RealmMenuShortcut.Coop:OpenCoop();return;
                case RealmMenuShortcut.Feedback:RealmCoopMode.OpenFeedback(this);return;
            }
            // Old modal closes before opening the existing target sheet. The
            // main-menu input cooldown still blocks the originating finger.
            HudAction action;
            switch(shortcut){
                case RealmMenuShortcut.Hero:action=HudAction.Menu;break;
                case RealmMenuShortcut.Inventory:action=HudAction.Inventory;break;
                case RealmMenuShortcut.Atlas:action=HudAction.Map;break;
                case RealmMenuShortcut.Journal:action=HudAction.ChatQuest;break;
                default:return;
            }
            Continue();Game.Hud.Dispatch(action);
        }
        void OnGUI()
        {
            if(!Open||Game==null||RealmCoopMode.LobbyOpen(this))return;if(title==null)Styles();
            if(Event.current.type==EventType.Repaint){taps.Clear();tapSafe=Safe;tapReady=true;}
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var l=Layout;title.fontSize=l.TitleFont;text.fontSize=l.BodyFont;button.fontSize=l.ButtonFont;
            if(DrawerOpen){
                float reveal=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-drawerOpenedAt)/.18f));
                drawer.Draw(l,Game.ActiveName,Game.QualityName,Game.Progress.SkillPoints,notice,Continue,Shortcut,DrawerHit,reveal);
                GUI.matrix=old;return;
            }
            RealmImperialUiArt.Backdrop(R(l.Screen));
            GUI.Label(R(l.Header),page==1?"МОИ ПЕРСОНАЖИ":page==4?"НАСТРОЙКИ И КАМЕРА":"ПЕЧАТЬ ЧЕТЫРЁХ ЦАРСТВ",title);
            if(page==0){
                GUI.Label(R(l.Subtitle),"Век Перемирия · "+Application.version,text);
                int last=LastSlot();string resume=!Game.CreationOpen?"Продолжить · "+Game.ActiveName:last>=0?"Продолжить · "+slots[last].Name:"Начать новую игру";
                Btn(l.Row(0),resume,Resume,true);
                Btn(l.HalfRow(1,0),"Персонажи · 4 ячейки",()=>{Refresh();Page(1);});
                Btn(l.HalfRow(1,1),"Настройки",()=>Page(4));
                Btn(l.Row(2),"Графика · "+Game.QualityName,Game.CycleQuality);
                Btn(l.HalfRow(3,0),"Обновление",RealmMobileUpdater.CheckNow);
                Btn(l.HalfRow(3,1),"Выход",()=>Page(2));
                GUI.Label(R(l.FullNote),string.IsNullOrEmpty(notice)?"Прогресс сохраняется автоматически на этом устройстве.":notice,text);
            }else if(page==1){
                for(int i=0;i<slots.Length;i++){
                    int slot=i;var s=slots[i];
                    string suffix=s.Occupied?s.Readable?"\nВыбрать":"\nАрхивировать…":"\nСоздать";
                    Btn(l.SlotSelect(i,s.Occupied),s.Caption+suffix,()=>{if(s.Occupied&&!s.Readable){selected=slot;Page(3);}else Select(slot);},Game.ActiveSlot==i);
                    if(s.Occupied)Btn(l.SlotActions(i),"⋯",()=>{selected=slot;Page(3);});
                }
                GUI.Label(R(l.SlotNote),string.IsNullOrEmpty(notice)?"Каждый герой имеет отдельный рюкзак, сюжет и мир.":notice,text);
                Btn(l.SlotBack,"Назад",()=>Page(0));
            }else if(page==2){
                GUI.Label(R(l.ConfirmPrompt),"Выйти из игры? Текущий герой будет сохранён.",text);
                Btn(l.Confirm(0),"Отмена",()=>Page(0));
                Btn(l.Confirm(1),"Выйти",()=>{if(Game.CreationOpen||Game.SaveCharacter())Application.Quit();else notice="Сохранение не удалось. Игра остаётся открытой.";},true);
                GUI.Label(R(l.FullNote),notice,text);
            }else if(page==4){
                void Change(Action change){change();Game.Hero.RefreshControls();}
                Btn(l.Setting(0),"Джойстик: "+(RealmControlSettings.FixedJoystick?"фиксированный":"плавающий"),()=>Change(RealmControlSettings.ToggleJoystick));
                Btn(l.Setting(1),"Чувствительность: "+RealmControlSettings.Sensitivity.ToString("0.00")+"×",()=>Change(RealmControlSettings.CycleSensitivity));
                Btn(l.Setting(2),"Бег: "+(RealmControlSettings.AutoSprint?"авто до выбора":"только кнопка"),()=>Change(()=>{RealmControlSettings.ToggleAutoSprint();Game.Hero.ResetRunMode();}));
                Btn(l.Setting(3),"Инверсия взгляда Y: "+(RealmControlSettings.InvertY?"да":"нет"),()=>Change(RealmControlSettings.ToggleInvert));
                Btn(l.Setting(4),"Оружие от 1-го лица: "+(RealmControlSettings.ShowWeapon?"видно":"скрыто"),()=>Change(RealmControlSettings.ToggleWeapon));
                Btn(l.Setting(5),"Камера: "+RealmControlSettings.CameraCaption,()=>Change(RealmControlSettings.CycleZoom));
                Btn(l.Setting(6),"Сброс управления",()=>Change(()=>{RealmControlSettings.Reset();Game.Hero.ResetRunMode();}));
                Btn(l.Setting(7),"Подключение к миру\n"+RealmCoopMode.Caption(this),OpenCoop);
                Btn(l.Setting(8),"Назад",()=>Page(0),true);
                GUI.Label(R(l.FullNote),string.IsNullOrEmpty(notice)?"Коснись цели или кнопки «Цель», веди джойстик, поворачивай взгляд свободным пальцем.":notice,text);
            }else if(page==3){
                string name=RealmCharacterSlots.ValidSlot(selected)?slots[selected].Caption:"";
                GUI.Label(R(l.ConfirmPrompt),name+"\nАрхивировать персонажа и освободить ячейку? Файлы останутся в архиве устройства.",text);
                Btn(l.Confirm(0),"Отмена",()=>Page(1));
                Btn(l.Confirm(1),"Архивировать",()=>{
                    if(!Game.ArchiveSlot(selected))notice="Нельзя архивировать активного героя. Сначала выбери другого.";
                    else notice="Персонаж архивирован.";
                    Refresh();Page(1);
                },true);
            }
            GUI.matrix=old;
        }
        void OnDisable(){InvalidateTapMap();}
        void OnApplicationPause(bool paused){if(paused)InvalidateTapMap();}
        void OnApplicationFocus(bool focused){if(!focused)InvalidateTapMap();}
        void OnDestroy(){InvalidateTapMap();if(Open)Time.timeScale=1;}
    }
}
