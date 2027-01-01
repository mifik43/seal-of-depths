using UnityEngine;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace SealUnity
{
    // Persistent title menu and four separate local campaigns.
    public sealed class RealmMainMenu:MonoBehaviour
    {
        public DemoBootstrap Game;
        public bool Open{get;private set;}
        int page,selected=-1;
        string email="",code="",challenge;
        bool accountBusy;
        CancellationTokenSource accountRequest;
        TouchScreenKeyboard accountKeyboard;bool typingCode;
        void CloseAccountKeyboard(){
            if(accountKeyboard==null)return;
            if(accountKeyboard.status!=TouchScreenKeyboard.Status.Canceled){
                if(typingCode)code=accountKeyboard.text??"";else email=(accountKeyboard.text??"").Trim();
            }
            accountKeyboard.active=false;accountKeyboard=null;
        }
        public void ShowAccount(){
            if(!Open)Show();
            if(accountBusy)return;
            CloseAccountKeyboard();notice="";email="";code="";challenge=null;Page(5);
        }
        void AccountPage()=>ShowAccount();
        bool CurrentRequest(CancellationTokenSource req)=>this&&accountRequest==req&&!req.IsCancellationRequested;
        void EndRequest(CancellationTokenSource req){
            if(accountRequest==req){accountBusy=false;accountRequest=null;}
            req.Dispose();
        }
        async void RestoreAccount(){
            if(RealmAccountSession.RestoreAttempted)return;
            RealmAccountSession.RestoreAttempted=true;
            if(RealmAccountSession.Ready)return;
            bool stored=RealmAccountSession.HasStored();
            if(RealmAccountSession.TryResumeLegacyAtStartup(stored,RealmCoopMode.HasUsableLegacyCredential())){Page(0);return;}
            Page(5);
            if(!RealmAccountSession.MayRestore)return;
            var token=RealmAccountSession.ReadStored();
            if(!RealmIdentityClient.TokenValid(token)){
                if(stored)notice="Сохранённый вход недоступен. Войдите по почте.";
                return;
            }
            accountBusy=true;InvalidateTapMap();notice="Проверяем сохранённый аккаунт…";accountRequest=new CancellationTokenSource();var req=accountRequest;
            try{
                var id=await RealmAccountSession.VerifyAsync(token,req.Token);
                if(!CurrentRequest(req))return;
                if(id==null){notice="Сохранённый вход не подтверждён. Войдите по почте.";return;}
                EnterVerified(token,id);
            }catch(Exception){if(CurrentRequest(req))notice="Сервер пока недоступен. Повторите вход позже.";}
            finally{EndRequest(req);}
        }
        void EnterVerified(string token,string id){
            if(!Game||!Game.PrepareAccountSwitch()){notice="Сначала сохраните текущего героя.";return;}
            if(!RealmAccountSession.ActivateVerified(token,id)){Game.CancelAccountSwitch();notice="Не удалось безопасно сохранить вход.";return;}
            CloseAccountKeyboard();email="";code="";challenge=null;Game.ReloadAccount();
        }
        void ChooseOffline(){
            if(accountBusy||RealmAccountScope.Active!=null)return;
            CloseAccountKeyboard();email="";code="";challenge=null;
            RealmCoopMode.StopForAccountSwitch();
            RealmAccountSession.SetOffline();notice="Локальная игра. Онлайн отключён.";Page(0);
        }
        void ChooseLegacy(){
            if(accountBusy||RealmAccountScope.Active!=null)return;
            if(!RealmCoopMode.HasUsableLegacyCredential()){notice="Прежний вход недоступен.";return;}
            RealmCoopMode.StopForAccountSwitch();
            if(!RealmAccountSession.TryChooseLegacy(true)){notice="Прежний вход недоступен.";return;}
            CloseAccountKeyboard();email="";code="";challenge=null;notice="Прежний онлайн-вход сохранён.";Page(0);
        }
        async void StartEmail(){
            if(accountBusy||!RealmIdentityClient.EmailInputValid(email))return;
            accountBusy=true;InvalidateTapMap();notice="Запрашиваем письмо…";accountRequest=new CancellationTokenSource();var req=accountRequest;
            try{using(var client=new RealmIdentityClient()){
                var result=await client.StartAsync(email,req.Token);
                if(!CurrentRequest(req))return;
                challenge=result;code="";notice=result==null?"Сейчас запрос недоступен. Попробуйте позже.":"Если адрес принят, проверьте почту и введите 8 цифр.";
            }}catch(Exception){if(CurrentRequest(req))notice="Сервер недоступен. Попробуйте позже.";}
            finally{EndRequest(req);}
        }
        async void VerifyEmail(){
            if(accountBusy||!RealmIdentityClient.ChallengeValid(challenge)||!RealmIdentityClient.CodeValid(code))return;
            accountBusy=true;InvalidateTapMap();notice="Проверяем код…";accountRequest=new CancellationTokenSource();var req=accountRequest;
            try{using(var client=new RealmIdentityClient()){
                var token=await client.ConfirmAsync(challenge,code,req.Token);code="";
                if(!CurrentRequest(req))return;
                if(token==null){notice="Код не принят. Проверьте код или запросите новый.";return;}
                var id=await RealmAccountSession.VerifyAsync(token,req.Token);
                if(!CurrentRequest(req))return;
                if(id==null){notice="Игровой сервер не подтвердил аккаунт. Запросите новый код.";challenge=null;return;}
                EnterVerified(token,id);
            }}catch(Exception){if(CurrentRequest(req)){challenge=null;notice="Связь недоступна. Запросите новый код." ;}}
            finally{EndRequest(req);}
        }
        async void SignOut(){
            if(accountBusy||RealmAccountScope.Active==null)return;
            if(!Game.PrepareAccountSwitch()){notice="Сначала сохраните текущего героя.";return;}
            accountBusy=true;InvalidateTapMap();notice="Выходим из аккаунта…";accountRequest=new CancellationTokenSource();var req=accountRequest;
            string token=RealmAccountSession.Token;
            try{
                RealmAccountSession.BlockAutomaticEntry();
                bool revoked=false;
                try{using(var client=new RealmIdentityClient())revoked=await client.LogoutAsync(token,req.Token);}
                catch(Exception){/* local signout still must finish */}
                if(!CurrentRequest(req))return;
                bool removed=RealmAccountSession.ClearStored();
                RealmAccountSession.ReturnToEntry();
                nextAccountNotice=!revoked?"Выход на телефоне выполнен. Сервер не подтвердил завершение сеанса.":!removed?"Выход выполнен; удаление старой записи на телефоне не подтверждено.":"Вы вышли из аккаунта.";
                Game.ReloadAccount();
            }catch(Exception){if(CurrentRequest(req)){Game.CancelAccountSwitch();notice="Не удалось безопасно завершить выход. Повторите." ;}}
            finally{EndRequest(req);}
        }
        static string nextAccountNotice;
        void AccountForm(RealmMenuLayout l){
            GUI.Label(R(l.Subtitle),RealmAccountScope.Active==null?"Вход или регистрация":"Аккаунт подтверждён",text);
            if(RealmAccountScope.Active!=null){
                Btn(l.Row(0),"Сменить аккаунт / выйти",accountBusy?null:(Action)SignOut,true);
                Btn(l.Row(1),"Подключение к миру",accountBusy||Game.CreationOpen?null:(Action)(()=>RealmCoopMode.Open(this)));
                Btn(l.Row(2),"Назад",accountBusy?null:(Action)(()=>Page(0)));
            }else{
                bool confirm=RealmIdentityClient.ChallengeValid(challenge);
                if(!accountBusy&&accountKeyboard==null){
                    if(Application.isMobilePlatform){
                        Btn(l.Row(0),confirm?(code.Length==0?"Введите код из письма":new string('•',code.Length)):(email.Length==0?"Введите электронную почту":email),()=>{
                            if(accountBusy)return;
                            typingCode=confirm;accountKeyboard=TouchScreenKeyboard.Open(confirm?code:email,confirm?TouchScreenKeyboardType.NumberPad:TouchScreenKeyboardType.EmailAddress,false,false,confirm,false,confirm?"Код из письма":"Электронная почта",confirm?8:254);
                        });
                    }else if(confirm)code=GUI.PasswordField(R(l.Row(0)),code,'•',8);else email=GUI.TextField(R(l.Row(0)),email,254);
                    Btn(l.Row(1),confirm?"Подтвердить код":"Получить письмо",confirm?(RealmIdentityClient.CodeValid(code)?(Action)VerifyEmail:null):(RealmIdentityClient.EmailInputValid(email)?(Action)StartEmail:null),true);
                    if(confirm)Btn(l.Row(2),"Другой адрес / новый код",()=>{if(!accountBusy){challenge=null;code="";notice="";}});
                }
                if(RealmCoopMode.HasStoredInvite()){
                    Btn(l.HalfRow(3,0),"Играть офлайн",accountBusy?null:(Action)ChooseOffline);
                    Btn(l.HalfRow(3,1),"Прежний вход",accountBusy?null:(Action)ChooseLegacy);
                }else Btn(l.Row(3),"Играть офлайн",accountBusy?null:(Action)ChooseOffline);
            }
            GUI.Label(R(l.FullNote),notice,text);
        }

        string notice="";
        RealmSlotSummary[] slots=new RealmSlotSummary[RealmCharacterSlots.Count];
        float blockedUntil,menuTapAfter,drawerOpenedAt;
        readonly RealmQuickMenuView drawer=new RealmQuickMenuView();
        public bool DrawerOpen=>Open&&page==0&&Game!=null&&!Game.CreationOpen;
        RealmMenuLayout Layout=>new RealmMenuLayout(W,H,Scale);
        static Rect R(MenuRect r)=>new Rect(r.X,r.Y,r.W,r.H);
        public bool InputBlocked=>!RealmAccountSession.Ready||!Game||!Game.IdentityScopeValid||Open||Time.unscaledTime<blockedUntil;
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
            Refresh();Open=true;page=RealmAccountSession.Ready?0:5;selected=-1;drawerOpenedAt=Time.unscaledTime;menuTapAfter=Time.unscaledTime+.18f;Time.timeScale=0;Cursor.lockState=CursorLockMode.None;if(!string.IsNullOrEmpty(nextAccountNotice)){notice=nextAccountNotice;nextAccountNotice=null;}
        }
        public void ShowSlots(string error="")
        {Show();notice=error;Page(1);}
        public void Continue()
        {if(!RealmAccountSession.Ready||!Game||!Game.IdentityScopeValid)return;InvalidateTapMap();Open=false;page=0;blockedUntil=Time.unscaledTime+.28f;Time.timeScale=1;Game.Hero.ClearInput();}
        int LastSlot()
        {
            int last=PlayerPrefs.GetInt(RealmAccountScope.LastSlotPref,-1);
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
            if(!RealmAccountSession.RestoreAttempted)RestoreAccount();
            if(!Game.IdentityScopeValid)return;
            if(accountKeyboard!=null&&accountKeyboard.status!=TouchScreenKeyboard.Status.Visible)CloseAccountKeyboard();
            if(accountBusy&&Input.GetKeyDown(KeyCode.Escape))return;
            if(!RealmAccountSession.Ready&&page==5&&Input.GetKeyDown(KeyCode.Escape))return;
            if(page!=5)RealmCoopMode.EnsureOnline(this);if(RealmCoopMode.LobbyOpen(this))return;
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
                case RealmMenuShortcut.Update:RealmMobileUpdater.CheckNow();return;
                case RealmMenuShortcut.Exit:Page(2);return;
                case RealmMenuShortcut.Coop:AccountPage();return;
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
            if(!Open||Game==null||!Game.IdentityScopeValid||RealmCoopMode.LobbyOpen(this))return;if(title==null)Styles();
            if(Event.current.type==EventType.Repaint){taps.Clear();tapSafe=Safe;tapReady=true;}
            var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(Safe.x,Screen.height-Safe.yMax,0),Quaternion.identity,new Vector3(Scale,Scale,1))*old;
            var l=Layout;title.fontSize=l.TitleFont;text.fontSize=l.BodyFont;button.fontSize=l.ButtonFont;
            if(DrawerOpen){
                float reveal=Mathf.SmoothStep(0,1,Mathf.Clamp01((Time.unscaledTime-drawerOpenedAt)/.18f));
                drawer.Draw(l,Game.ActiveName,Game.QualityName,Game.Progress.SkillPoints,notice,Continue,Shortcut,DrawerHit,reveal);
                GUI.matrix=old;return;
            }
            RealmImperialUiArt.Backdrop(R(l.Screen));
            GUI.Label(R(l.Header),page==1?"МОИ ПЕРСОНАЖИ":page==4?"НАСТРОЙКИ И КАМЕРА":page==5?"ОНЛАЙН-АККАУНТ":"ПЕЧАТЬ ЧЕТЫРЁХ ЦАРСТВ",title);
            if(page==0){
                GUI.Label(R(l.Subtitle),"Век Перемирия · "+Application.version,text);
                int last=LastSlot();string resume=!Game.CreationOpen?"Продолжить · "+Game.ActiveName:last>=0?"Продолжить · "+slots[last].Name:"Начать новую игру";
                Btn(l.Row(0),resume,Resume,true);
                Btn(l.HalfRow(1,0),"Персонажи · 4 ячейки",()=>{Refresh();Page(1);});
                Btn(l.HalfRow(1,1),"Настройки",()=>Page(4));
                Btn(l.HalfRow(2,0),"Обновление",RealmMobileUpdater.CheckNow);
                Btn(l.HalfRow(2,1),"Выход",()=>Page(2));
                Btn(l.Row(3),RealmAccountScope.Active!=null?"Онлайн-аккаунт":"Войти / зарегистрироваться",AccountPage,true);
                GUI.Label(R(l.FullNote),string.IsNullOrEmpty(notice)?"Прогресс сохраняется автоматически на этом устройстве.":notice,text);
            }else if(page==5){AccountForm(l);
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
                Btn(l.Setting(7),"Онлайн-аккаунт\n"+RealmCoopMode.Caption(this),AccountPage);
                Btn(l.Setting(8),"Графика · "+Game.QualityName,Game.CycleQuality);
                Btn(l.Setting(9),"Назад",()=>Page(0),true);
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
        void OnDestroy(){accountRequest?.Cancel();CloseAccountKeyboard();InvalidateTapMap();if(Open&&Game&&Game.IdentityScopeValid)Time.timeScale=1;}
    }
}
