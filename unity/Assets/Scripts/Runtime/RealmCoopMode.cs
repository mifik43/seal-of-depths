using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace SealUnity
{
    // Closed, visual-only presence in the ACTUAL current local world. It
    // never replaces scene/hero/camera, teleports the player or imports
    // character statistics, inventory, economy, quest or combat results.
    public sealed class RealmCoopMode:MonoBehaviour
    {
        static RealmCoopMode active;
        static bool SessionMode=>RealmAccountSession.Mode==RealmAccountSession.Entry.Email;
        static string CurrentCredential()=>SessionMode?RealmAccountSession.Token:RealmAccountSession.LegacyAllowed?ReadStoredInvite():"";
        public static void StopForAccountSwitch(){if(active)active.ReturnToSolo();}
        // No persistent capability. Actual current identity+connection ack,
        // compile gate and separately verified native assets are all required.
        public static bool SkyCapabilityReady(DemoBootstrap game)=>RealmSkyTravelRuntime.StageCompileEnabled&&active&&active.game==game&&game.IdentityScopeValid&&
            active.joined&&!active.scope.Pending&&active.scope.Capable&&active.SkyTravelServerAllowed;
        readonly RealmFeedbackDraft feedbackDraft=new RealmFeedbackDraft();
        const string AutoPref="seal_online_autoconnect",SignOutPref="seal_online_signed_out";
        static RealmCoopMode Bind(RealmMainMenu menu){
            if(!menu||!menu.Game||!menu.Game.Hero||menu.Game.CreationOpen||!menu.Game.IdentityScopeValid||!RealmAccountSession.OnlineAllowed)return null;
            if(active&&(active.menu!=menu||active.boundSlot!=menu.Game.ActiveSlot))active.ReturnToSolo();
            if(active)return active;
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");if(!palette)return null;
            var root=new GameObject("Online world presence");root.transform.SetParent(menu.Game.transform,false);
            var mode=root.AddComponent<RealmCoopMode>();mode.menu=menu;mode.game=menu.Game;mode.palette=palette;mode.boundSlot=menu.Game.ActiveSlot;mode.boundMode=RealmAccountSession.Mode;
            mode.savedInvite=RealmIdentityClient.TokenValid(CurrentCredential());
            if(!mode.savedInvite&&PlayerPrefs.GetInt(AutoPref,0)==1){PlayerPrefs.SetInt(AutoPref,0);PlayerPrefs.Save();}
            mode.retry.SetEnabled(mode.savedInvite&&RealmAccountSession.AutoConnectAllowed&&(SessionMode||PlayerPrefs.GetInt(SignOutPref,0)!=1),Time.unscaledTime);active=mode;
            return mode;
        }
        // Called when the selected existing character is ready, not from title
        // or character creation. An existing securely stored credential connects by default.
        public static void EnsureOnline(RealmMainMenu menu){
            if(active)return;
            Bind(menu);
        }
        public static void OpenFeedback(RealmMainMenu menu){
            var mode=Bind(menu);if(!mode){if(menu&&menu.Game)menu.ShowAccount();return;}
            mode.lobby=true;mode.feedbackOpen=true;mode.chatOpen=false;
            if(mode.transport==null)mode.feedbackOnly=true;
            mode.notice="Для отправки войдите в аккаунт.";
        }
        public static bool ChatAvailable(RealmMainMenu menu)=>active&&active.menu==menu&&active.joined&&active.chatVersion==1&&active.chat.Ready;
        public static void OpenChat(RealmMainMenu menu){
            var mode=Bind(menu);if(!mode)return;
            mode.chatResumeWorld=!menu.Open;if(mode.chatResumeWorld)menu.Show();
            mode.chatUnread=0;mode.chatOpen=true;mode.chatSettingsOpen=false;mode.feedbackOpen=false;mode.lobby=true;mode.chatDetail="";mode.chatBlocks=false;mode.chatReport=false;
        }
        public static int ChatUnread(RealmMainMenu menu)=>active&&active.menu==menu?active.chatUnread:0;
        public static bool LobbyOpen(RealmMainMenu menu)=>active&&active.menu==menu&&active.lobby;
        public static void Open(RealmMainMenu menu){
            var mode=Bind(menu);if(!mode){if(menu&&menu.Game)menu.ShowAccount();return;}mode.feedbackOpen=false;mode.chatOpen=false;mode.lobby=true;
            mode.savedInvite=RealmIdentityClient.TokenValid(CurrentCredential());
        }
        public static string Caption(RealmMainMenu menu)=>active&&active.menu==menu?active.ConnectionCaption:"Офлайн";
        string ConnectionCaption=>joined&&!scope.CanSend(DesiredWorld())?"Переключение мира…":joined?"Онлайн":busy?"Подключение…":retry.Scheduled?"Офлайн · повтор подключения":"Офлайн";
        [Serializable] sealed class PlayerRow {public int id,area,origin,wings,@class;public string name;public float x,y,z,yaw;public bool run,fly,swim;}
        [Serializable] sealed class PacketKind {public string type;}
        [Serializable] sealed class FeedbackReceipt {public string type,id,status;}
        [Serializable] sealed class Message {public string type,text,world,account_id,target,reason;public int id,version,chat_version,sky_revision,transition,capacity;public bool sky_travel;public PlayerRow[] players;}
        sealed class Actor{public GameObject root;public RealmVisualAvatar avatar;public RealmWings wings;public Vector3 target;public Quaternion rotation;public PlayerRow row;public float phase,blend;}
        RealmMainMenu menu;DemoBootstrap game;DemoPalette palette;RealmCoopTransport transport;CancellationTokenSource connection;RealmAccountSession.Entry boundMode;
        readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();
        int own=-1,partyCount,shownArea=-1,boundSlot=-1;
        readonly RealmOnlineRetry retry=new RealmOnlineRetry();
        readonly RealmSkyPresenceSession scope=new RealmSkyPresenceSession();
#if SEAL_CLOSED_PRESENCE_R3
        bool SkyTravelServerAllowed;
#else
        bool SkyTravelServerAllowed=>true;
#endif
        float switchDeadline;
        readonly RealmChatModel chat=new RealmChatModel();
        int chatVersion,chatAttempt,chatUnread;float chatDeadline;bool chatOpen,chatResumeWorld,chatBlocks,chatReport;
        string chatDetail="";Vector2 chatScroll;
        const string ChatFontPref="seal_chat_font_v1",ChatBackdropPref="seal_chat_backdrop_v1";
        int chatFontSize=18,chatBackdrop=1;bool chatSettingsOpen;
        GUIStyle chatText,chatInput,chatField,badgeText;
        public static int ClampChatFont(int value)=>Mathf.Clamp(value,14,26);
        public static int ClampChatBackdrop(int value)=>Mathf.Clamp(value,0,2);
        // Presentation only; count is supplied exclusively by validated world snapshots.
        public static string FormatWorldBadge(bool joined,bool currentWorld,bool busy,bool retry,int count,int capacity)
        {
            if(joined&&!currentWorld)return "Переключение мира…";
            if(joined)return count>0&&capacity>0&&count<=capacity?"Онлайн · "+count+"/"+capacity:"Онлайн · ожидание состава";
            return busy?"Подключение…":retry?"Офлайн · переподключение":"Офлайн";
        }
        TouchScreenKeyboard chatKeyboard;string notice="Подключение аккаунта…";
        bool lobby,savedInvite,busy,joined,sendBusy,returning,authenticated,feedbackOpen,feedbackOnly,paused;float nextSend,feedbackDeadline;int feedbackAttempt;TouchScreenKeyboard feedbackKeyboard;GUIStyle heading,body,button;
        public static bool HasStoredInvite(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopInviteStore"))return store.CallStatic<bool>("has",activity);}catch(Exception){}
#endif
            return false;
        }
        public static bool HasUsableLegacyCredential()=>RealmIdentityClient.TokenValid(ReadStoredInvite());
        static string ReadStoredInvite(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopInviteStore"))return store.CallStatic<string>("read",activity);}catch(Exception){}
#endif
            return "";
        }
        void SetAuto(bool value){
            bool enabled=value&&savedInvite;
            RealmAccountSession.SetAutoConnect(enabled);
            if(SessionMode){retry.SetEnabled(enabled,Time.unscaledTime);return;}
            PlayerPrefs.SetInt(AutoPref,enabled?1:0);if(enabled)PlayerPrefs.SetInt(SignOutPref,0);PlayerPrefs.Save();
            retry.SetEnabled(enabled,Time.unscaledTime);
        }
        void Disconnect(){
            var client=transport;transport=null;var cancellation=connection;connection=null;
            cancellation?.Cancel();client?.Dispose();
            CloseChatKeyboard();chatVersion=0;chatUnread=0;chat.Disconnect();chatDetail="";chatReport=false;joined=false;authenticated=false;busy=false;sendBusy=false;own=-1;partyCount=0;scope.Reset();
#if SEAL_CLOSED_PRESENCE_R3
            SkyTravelServerAllowed=false;
#endif
            ClearActors();if(active==this)feedbackDraft.Interrupted();
        }
        void StopOnline(){
            if(!SessionMode)PlayerPrefs.SetInt(SignOutPref,1);SetAuto(false);Disconnect();feedbackOnly=false;notice="Офлайн. Локальная игра продолжается.";
        }
        string DesiredWorld()=>RealmSkyPresence.Desired(game&&game.SkyTravelActive);
        int AreaId()=>RealmSkyPresence.AreaId((int)game.Area,game.Stream!=null&&game.Stream.Active,game.SkyTravelActive);
        RealmCoopPresence.State Capture(){var hero=game.Hero;var p=hero.transform.position;return new RealmCoopPresence.State(AreaId(),p.x,p.y,p.z,Mathf.Repeat(hero.transform.eulerAngles.y,360),(int)game.Progress.Character.Wings,hero.Running,hero.Flying,hero.Swimming);}
        async void Login(string invitation,bool automatic=false){
            if(busy||transport!=null||!game||!game.IdentityScopeValid||game.CreationOpen||paused||!RealmAccountSession.OnlineAllowed||boundMode!=RealmAccountSession.Mode)return;
            if(game.SkyTravelActive&&!RealmSkyTravelRuntime.StageCompileEnabled){notice="Небесный мир пока не прошёл проверку.";return;}
            if(!RealmCoopInvite.ValidKey(invitation)||!RealmCoopTransport.ValidEndpoint(RealmCoopInvite.Server,false)){retry.Lost(Time.unscaledTime,true);notice="Не удалось подтвердить вход. Откройте онлайн-аккаунт.";return;}
            if(!automatic)retry.Manual();else retry.Started();
            bool sessionMode=SessionMode; string account=RealmAccountScope.Active;
            bool feedbackSession=feedbackOpen&&!joined&&!automatic,rejected=false,scopeRejected=false;feedbackOnly=feedbackSession;
            busy=true;notice="Подключение…";connection=new CancellationTokenSource();
            var client=new RealmCoopTransport();transport=client;var source=connection;var token=source.Token;bool sentJoin=false;
            try{
                using(var limits=CancellationTokenSource.CreateLinkedTokenSource(token)){
                    limits.CancelAfter(TimeSpan.FromSeconds(15));await client.ConnectAsync(RealmCoopInvite.Server,true,limits.Token);if(sessionMode)await client.LoginSessionAsync(invitation,limits.Token);else await client.LoginAsync(invitation,limits.Token);
                }
                while(!token.IsCancellationRequested){
                    string text;
                    if(!authenticated||!joined&&!feedbackSession){using(var limits=CancellationTokenSource.CreateLinkedTokenSource(token)){limits.CancelAfter(TimeSpan.FromSeconds(15));text=await client.ReceiveAsync(limits.Token);}}
                    else text=await client.ReceiveAsync(token);
                    if(returning||transport!=client||token.IsCancellationRequested||!game||!game.IdentityScopeValid||boundMode!=RealmAccountSession.Mode)break;
                    if(text==null)throw new InvalidOperationException("closed");
                    // Separate receipt DTO avoids the world protocol's integer player id.
                    var kind=JsonUtility.FromJson<PacketKind>(text);
                    if(kind!=null&&kind.type=="developer_feedback_receipt"){
                        var receipt=JsonUtility.FromJson<FeedbackReceipt>(text);
                        if(authenticated&&receipt!=null)feedbackDraft.Receive(receipt.id,receipt.status);
                        continue;
                    }
                    if(kind!=null&&kind.type!=null&&kind.type.StartsWith("chat_",StringComparison.Ordinal)){
                        if(joined&&chatVersion==1){
                            switch(kind.type){
                                case "chat_roster":chat.ApplyRoster(JsonUtility.FromJson<RealmChatModel.Roster>(text));break;
                                case "chat_message":
                                    var row=JsonUtility.FromJson<RealmChatModel.Row>(text);
                                    if(chat.ApplyMessage(row)){chatScroll.y=100000f;if(!chatOpen&&row.sender!=chat.Self)chatUnread=Math.Min(99,chatUnread+1);}
                                    break;
                                case "chat_ack":chat.Ack(JsonUtility.FromJson<RealmChatModel.Receipt>(text));break;
                                case "chat_control":chat.Control(JsonUtility.FromJson<RealmChatModel.Receipt>(text)?.status);break;
                                case "chat_report_receipt":chat.ReportResult(JsonUtility.FromJson<RealmChatModel.Receipt>(text)?.status);break;
                            }
                        }
                        continue;
                    }
                    var msg=JsonUtility.FromJson<Message>(text);if(msg==null)throw new InvalidOperationException("packet");
                    if(msg.type=="profile"&&!sentJoin&&!authenticated){
                        if(sessionMode&&(!RealmAccountScope.Owns(account)||!RealmAccountSession.ProfileMatches(account,msg.account_id))){rejected=true;notice="Аккаунт не подтверждён.";break;}
                        authenticated=true;
                        invitation=null;
                        if(feedbackSession){busy=false;notice="Вход принят. Можно написать сообщение.";continue;}
                        notice="Входим в знакомый мир…";
                        string desired=DesiredWorld();bool probe=RealmSkyTravelRuntime.StageCompileEnabled;
#if SEAL_CLOSED_PRESENCE_R3
                        probe=true;
#endif
                        var state=Capture();
                        if(!scope.RequestJoin(desired,probe)||!RealmSkyPresence.Valid(desired,state)){scopeRejected=rejected=true;notice="Позиция или версия мира не прошла проверку.";break;}
                        var c=game.Progress.Character;sentJoin=true;
                        if(desired==RealmSkyPresence.World)await client.JoinSkyRoamAsync(RealmCoopPresence.SafeName(game.ActiveName),(int)c.Origin,(int)c.Class,state,token);
                        else if(probe)await client.JoinRoamWithSkyProbeAsync(RealmCoopPresence.SafeName(game.ActiveName),(int)c.Origin,(int)c.Class,state,token);
                        else await client.JoinRoamAsync(RealmCoopPresence.SafeName(game.ActiveName),(int)c.Origin,(int)c.Class,state,token);
                    }
                    else if(msg.type=="roam_welcome"&&sentJoin&&!joined){
                        #if SEAL_CLOSED_PRESENCE_R3
                        if(msg.capacity!=RealmSkyPresence.Capacity){scopeRejected=rejected=true;notice="Сервер не подтвердил вместимость мира.";break;}
                        SkyTravelServerAllowed=msg.sky_travel;
                        if(DesiredWorld()==RealmSkyPresence.World&&!SkyTravelServerAllowed){scopeRejected=rejected=true;notice="Небесный мир пока не доступен.";break;}
#endif
                        if(!scope.AcceptWelcome(msg.version,msg.world,msg.sky_revision,msg.id)){scopeRejected=rejected=true;notice="Сервер не подтвердил версию мира.";break;}
                        own=msg.id;joined=true;busy=false;retry.Connected();shownArea=AreaId();notice="Онлайн. Ваш мир, герой и личные сохранения не меняются.";
                        chatVersion=msg.chat_version==1?1:0;
                        if(chatVersion==1)await client.ChatHelloAsync(token);
                    }
                    else if(msg.type=="roam_switch_ack"&&joined){
                        #if SEAL_CLOSED_PRESENCE_R3
                        if(msg.capacity!=RealmSkyPresence.Capacity){scopeRejected=rejected=true;notice="Сервер не подтвердил вместимость мира.";break;}
#endif
                        if(!scope.AcceptSwitch(msg.version,msg.world,msg.target,msg.sky_revision,msg.id,msg.transition)){scopeRejected=rejected=true;notice="Неверное подтверждение перехода мира.";break;}
                        ClearActors();partyCount=0;shownArea=-1;notice="Онлайн · мир подтверждён.";
                    }
                    else if(msg.type=="roam_switch_rejected"&&joined){
                        bool valid=scope.IsRejection(msg.version,msg.world,msg.target,msg.sky_revision,msg.id,msg.transition);
                        scopeRejected=true;rejected=!valid;notice=valid?"Мир заполнен. Повторяем подключение.":"Некорректный ответ перехода.";break;
                    }
                    else if(msg.type=="roam_snapshot"&&joined){
                        #if SEAL_CLOSED_PRESENCE_R3
                        if(msg.capacity!=RealmSkyPresence.Capacity){ClearActors();partyCount=0;continue;}
#endif
                        if(scope.AcceptSnapshot(msg.world,msg.sky_revision,DesiredWorld()))Apply(msg.players);
                        else if(!scope.Pending&&(scope.World==RealmSkyPresence.World||PresenceLimit>4)){ClearActors();partyCount=0;}
                    }
                    else if(msg.type=="notice"){notice=msg.reason=="room_full"||msg.text=="Комната друзей уже заполнена."?"Онлайн-мир заполнен. Освободите место или повторите позже.":"Сервер не подтвердил вход. Откройте онлайн-аккаунт или попробуйте позже.";if(!joined){if(sentJoin)scopeRejected=true;rejected=true;break;}}
                }
            }catch(OperationCanceledException){if(!returning&&transport==client&&!token.IsCancellationRequested)notice="Сервер не ответил вовремя. Локальная игра продолжается.";}
            catch(Exception){if(!returning&&transport==client)notice=DesiredWorld()==RealmSkyPresence.World?"Небесный онлайн-мир не подтверждён.":"Связь недоступна. Локальная игра продолжается.";}
            finally{
                invitation=null;
                if(transport==client){
                    Disconnect();
                    if(!returning&&!paused&&!feedbackSession){
                        if(rejected&&!scopeRejected&&savedInvite&&!sessionMode){PlayerPrefs.SetInt(SignOutPref,1);PlayerPrefs.Save();}
                        retry.Lost(Time.unscaledTime,rejected);
                    }
                }
                source.Dispose();
            }
        }
        static RealmCoopPresence.State State(PlayerRow p)=>new RealmCoopPresence.State(p.area,p.x,p.y,p.z,p.yaw,p.wings,p.run,p.fly,p.swim);
        #if SEAL_CLOSED_PRESENCE_R3
        const int PresenceLimit=RealmSkyPresence.Capacity;
#else
        const int PresenceLimit=4;
#endif
        void Apply(PlayerRow[] list){
            if(list==null||list.Length>PresenceLimit||!scope.CanSend(DesiredWorld())){if(scope.World==RealmSkyPresence.World||PresenceLimit>4){ClearActors();partyCount=0;}return;}var seen=new HashSet<int>();
            foreach(var p in list)if(p==null||p.id<=0||!seen.Add(p.id)||!RealmSkyPresence.Valid(scope.World,State(p))||!RealmCoopPresence.ValidAppearance(p.origin,p.@class)){if(scope.World==RealmSkyPresence.World){ClearActors();partyCount=0;}return;}
            #if SEAL_CLOSED_PRESENCE_R3
            if(!seen.Contains(own)){ClearActors();partyCount=0;return;}
#endif
            partyCount=list.Length;int area=AreaId();if(area!=shownArea){ClearActors();shownArea=area;}
            var visible=new HashSet<int>();foreach(var p in list){
                if(p.id==own||p.area!=area)continue;p.name=RealmCoopPresence.SafeName(p.name);visible.Add(p.id);Vector3 pos=new Vector3(p.x,p.y,p.z);
                if(actors.TryGetValue(p.id,out Actor a)&&(a.row.@class!=p.@class||a.row.origin!=p.origin)){Destroy(a.root);actors.Remove(p.id);a=null;}
                if(a==null){var g=Geometry.Group("Remote friend "+p.id,transform,pos);
                    var style=p.@class==(int)RealmClass.Tank?RealmVisualAvatar.Style.Veteran:p.@class==(int)RealmClass.Mage||p.@class==(int)RealmClass.Healer||p.@class==(int)RealmClass.Shaman?RealmVisualAvatar.Style.Scholar:RealmVisualAvatar.Style.Adventurer;
                    var avatar=RealmVisualAvatar.Build(g.transform,palette,p.@class==(int)RealmClass.Tank,style);
                    foreach(var collider in g.GetComponentsInChildren<Collider>(true))collider.enabled=false;
                    a=new Actor{root=g,avatar=avatar,row=p,target=pos,rotation=Quaternion.Euler(0,p.yaw,0)};g.transform.rotation=a.rotation;actors[p.id]=a;
                    if(p.wings!=0)a.wings=RealmWings.Create(g.transform,palette,p.wings==(int)WingKind.Heavy);
                }else if(a.row.wings!=p.wings){if(a.wings)Destroy(a.wings.gameObject);a.wings=p.wings==0?null:RealmWings.Create(a.root.transform,palette,p.wings==(int)WingKind.Heavy);}
                a.row=p;a.target=pos;a.rotation=Quaternion.Euler(0,p.yaw,0);if(a.wings)a.wings.Flying=p.fly;
            }
            var missing=new List<int>();foreach(var id in actors.Keys)if(!visible.Contains(id))missing.Add(id);foreach(var id in missing){Destroy(actors[id].root);actors.Remove(id);}
        }
        void ClearActors(){foreach(var a in actors.Values)if(a.root)Destroy(a.root);actors.Clear();}
        async void SendPresence(){
            if(sendBusy||transport==null||!joined||!game||!game.IdentityScopeValid||game.CreationOpen||boundMode!=RealmAccountSession.Mode||!scope.CanSend(DesiredWorld()))return;
            var state=Capture();var world=scope.World;if(!RealmSkyPresence.Valid(world,state))return;sendBusy=true;
            var client=transport;var cancel=connection;
            try{if(world==RealmSkyPresence.World)await client.SkyPresenceAsync(state,cancel.Token);else await client.PresenceAsync(state,cancel.Token);}catch(Exception){if(transport==client&&!returning)cancel.Cancel();}finally{if(transport==client)sendBusy=false;}
        }
        async void SendScopeSwitch(){
            if(!game||!game.IdentityScopeValid||!joined||transport==null||scope.Pending||sendBusy||!RealmSkyTravelRuntime.StageCompileEnabled)return;
            var target=DesiredWorld();var current=scope.World;var state=Capture();
            if(!RealmSkyPresence.Valid(target,state))return;
            if(!scope.BeginSwitch(target,out int transition))return;
            switchDeadline=Time.unscaledTime+5;ClearActors();partyCount=0;notice="Переключение мира…";
            var client=transport;var cancel=connection;
            try{await client.SwitchRoamAsync(current,target,transition,state,cancel.Token);}catch(Exception){if(transport==client&&!returning)cancel.Cancel();}
        }
        async void SendFeedback(){
            if(!authenticated||transport==null||connection==null||!feedbackDraft.Begin(Application.version))return;
            feedbackDeadline=Time.unscaledTime+15f;
            int attempt=++feedbackAttempt;var client=transport;string id=feedbackDraft.Id;
            try{await client.FeedbackAsync(id,feedbackDraft.Version,feedbackDraft.Text,connection.Token);}
            catch(Exception){if(active==this&&transport==client&&feedbackAttempt==attempt&&feedbackDraft.Id==id)feedbackDraft.Interrupted();}
        }
        void CloseFeedback(){
            CloseFeedbackKeyboard();feedbackAttempt++;feedbackDraft.Interrupted();feedbackOpen=false;
            lobby=false;
            if(feedbackOnly){Disconnect();feedbackOnly=false;retry.Resume(Time.unscaledTime);}
        }
        void CloseFeedbackKeyboard(){
            if(feedbackKeyboard==null)return;
            if(feedbackKeyboard.status!=TouchScreenKeyboard.Status.Canceled)feedbackDraft.Edit(feedbackKeyboard.text);
            feedbackKeyboard.active=false;feedbackKeyboard=null;
        }
        async void SendChat(){
            if(!joined||chatVersion!=1||transport==null||connection==null||!chat.Begin())return;
            int attempt=++chatAttempt;var client=transport;string nonce=chat.Nonce;
            chatDeadline=Time.unscaledTime+10f;
            try{await client.ChatAsync(nonce,chat.Personal?"direct":"common",chat.Target,chat.Draft,connection.Token);}
            catch(Exception){if(transport==client&&chatAttempt==attempt&&chat.Nonce==nonce)chat.Interrupted();}
        }
        async void ChangeChatBlock(string target){
            if(!joined||chatVersion!=1||!chat.Ready||transport==null||connection==null||!RealmChatModel.Id(target)||target==chat.Self)return;
            var client=transport;try{await client.ChatBlockAsync(target,!chat.IsBlocked(target),connection.Token);}
            catch(Exception){if(transport==client)chat.Control("unavailable");}
        }
        async void ReportChat(RealmChatModel.Row row,string reason){
            if(!joined||chatVersion!=1||!chat.Ready||transport==null||connection==null||row==null||row.sender==chat.Self)return;
            chatReport=false;chatDetail="";var client=transport;
            try{await client.ChatReportAsync(row.id,reason,Application.version,connection.Token);}
            catch(Exception){if(transport==client)chat.ReportResult("unavailable");}
        }
        void CloseChatKeyboard(){
            if(chatKeyboard==null)return;
            if(chatKeyboard.status!=TouchScreenKeyboard.Status.Canceled)chat.Edit(chatKeyboard.text);
            chatKeyboard.active=false;chatKeyboard=null;
        }
        void CloseChat(){
            CloseChatKeyboard();chatOpen=false;chatSettingsOpen=false;lobby=false;chatDetail="";chatReport=false;chatBlocks=false;
            if(chatResumeWorld)menu.Continue();chatResumeWorld=false;
        }
        void Update(){
            if(chatKeyboard!=null&&chatKeyboard.status!=TouchScreenKeyboard.Status.Visible)CloseChatKeyboard();
            if(chat.Pending&&Time.unscaledTime>=chatDeadline)chat.Interrupted();
            if(feedbackKeyboard!=null&&feedbackKeyboard.status!=TouchScreenKeyboard.Status.Visible)CloseFeedbackKeyboard();
            if(feedbackDraft.Pending&&Time.unscaledTime>=feedbackDeadline)feedbackDraft.Interrupted();
            if(returning)return;
            if(!game||!game.IdentityScopeValid||game.CreationOpen||game.ActiveSlot!=boundSlot||boundMode!=RealmAccountSession.Mode){ReturnToSolo();return;}
            if(game.SkyTravelActive&&!RealmSkyTravelRuntime.StageCompileEnabled){ReturnToSolo();return;}
            if(scope.Pending){if(Time.unscaledTime>=switchDeadline&&connection!=null){notice="Переход мира не подтверждён.";connection.Cancel();}return;}
            if(joined&&scope.World!=DesiredWorld()){
                ClearActors();partyCount=0;
                if(!scope.Capable||!SkyTravelServerAllowed||!RealmSkyTravelRuntime.StageCompileEnabled){Disconnect();retry.Lost(Time.unscaledTime,true);notice="Сервер не поддерживает новый мир.";return;}
                SendScopeSwitch();return;
            }
            if(lobby&&Input.GetKeyDown(KeyCode.Escape)){if(chatOpen&&chatSettingsOpen)chatSettingsOpen=false;else if(chatOpen)CloseChat();else if(feedbackOpen)CloseFeedback();else{lobby=false;if(chatResumeWorld){chatResumeWorld=false;menu.Continue();}}return;}
            if(!paused&&!feedbackOpen&&!feedbackOnly&&!busy&&transport==null&&retry.Due(Time.unscaledTime)){Login(CurrentCredential(),true);}
            if(!joined)return;int area=AreaId();if(area!=shownArea){ClearActors();shownArea=area;}
            float dt=Mathf.Min(Time.unscaledDeltaTime,.12f);
            foreach(var pair in actors){var a=pair.Value;var old=a.root.transform.position;
                bool snap=(a.target-old).sqrMagnitude>64;
                var next=snap? a.target:Vector3.Lerp(old,a.target,Mathf.Clamp01(dt*14));Vector3 delta=next-old;delta.y=0;
                a.root.transform.position=next;a.root.transform.rotation=Quaternion.Slerp(a.root.transform.rotation,a.rotation,Mathf.Clamp01(dt*18));
                var actualDelta=a.root.transform.position-old;
                float speed=dt>0&&delta.sqrMagnitude<64?Mathf.Min(12,delta.magnitude/dt):0;
                a.blend=Mathf.MoveTowards(a.blend,Mathf.Clamp01(speed/3.3f),dt*5);
                a.phase=a.avatar.AdvanceLocomotion(a.phase,delta.sqrMagnitude<64?delta.magnitude:0,new RealmMotion.Gait(speed,a.blend,a.row.run));
                RealmFlightVisual.Input? airVisual=null;
                if(a.row.fly){
                    bool discontinuity=snap||actualDelta.sqrMagnitude>64||(a.root.transform.position-next).sqrMagnitude>.0001f;
                    var localAir=!discontinuity&&dt>.001f?a.root.transform.InverseTransformDirection(actualDelta)/dt:Vector3.zero;
                    float visualUp=!discontinuity&&dt>.001f?actualDelta.y/dt:0;
                    airVisual=new RealmFlightVisual.Input(localAir.x,localAir.z,visualUp,a.root.transform.eulerAngles.y,dt,discontinuity,!a.wings||a.wings.FlightVisualFullyOpen,a.wings?a.wings.FlightVisualPhase:float.NaN,a.wings?a.wings.FlightVisualSpread:1);
                }
                a.avatar.PoseLocomotion(Time.time,a.phase,a.blend,a.row.run,0,false,a.row.fly||a.row.swim,speed,0,1,airVisual);
            }
            if(Time.unscaledTime>=nextSend){nextSend=Time.unscaledTime+.12f;SendPresence();}
        }
        void Style(){
            heading=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true,richText=false,fontSize=24};
            body=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true,richText=false,fontSize=18};
            button=new GUIStyle(GUI.skin.button){wordWrap=true,richText=false,fontSize=17};
            chatText=new GUIStyle(body);chatInput=new GUIStyle(button);
            chatField=new GUIStyle(GUI.skin.textField){richText=false};
            badgeText=new GUIStyle(body){wordWrap=false,alignment=TextAnchor.MiddleCenter,fontStyle=FontStyle.Bold,fontSize=17};
            chatFontSize=ClampChatFont(PlayerPrefs.GetInt(ChatFontPref,18));
            chatBackdrop=ClampChatBackdrop(PlayerPrefs.GetInt(ChatBackdropPref,1));
            ApplyChatAppearance();
        }
        void ApplyChatAppearance(){chatText.fontSize=chatFontSize;chatInput.fontSize=chatFontSize;chatField.fontSize=chatFontSize;}
        void SaveChatAppearance(int font,int backdrop){
            chatFontSize=ClampChatFont(font);chatBackdrop=ClampChatBackdrop(backdrop);ApplyChatAppearance();
            PlayerPrefs.SetInt(ChatFontPref,chatFontSize);PlayerPrefs.SetInt(ChatBackdropPref,chatBackdrop);PlayerPrefs.Save();
            chatScroll=Vector2.zero;
        }
        void ChatBackdrop(float w,float h){
            var old=GUI.color;GUI.color=new Color(.025f,.075f,.10f,chatBackdrop==0 ? .82f : chatBackdrop==1 ? .92f : 1f);
            GUI.DrawTexture(new Rect(0,0,w,h),Texture2D.whiteTexture);GUI.color=old;
        }
        void ChatAppearance(float left,float y,float width,float touch){
            float gap=6,half=(width-gap)*.5f;
            GUI.Label(new Rect(left,y,width,40),"Размер текста: "+chatFontSize,heading);y+=44;
            if(GUI.Button(new Rect(left,y,half,touch),"А −",button))SaveChatAppearance(chatFontSize-2,chatBackdrop);
            if(GUI.Button(new Rect(left+half+gap,y,half,touch),"А +",button))SaveChatAppearance(chatFontSize+2,chatBackdrop);
            y+=touch+gap;
            if(GUI.Button(new Rect(left,y,width,touch),"Фон: "+(chatBackdrop==0?"82%":chatBackdrop==1?"92%":"100%"),button))SaveChatAppearance(chatFontSize,(chatBackdrop+1)%3);
            y+=touch+gap;
            GUI.Label(new Rect(left,y,width,touch*1.6f),"Пример: Добро пожаловать в общий чат!",chatText);y+=touch*1.6f+gap;
            if(GUI.Button(new Rect(left,y,width,touch),"По умолчанию",button))SaveChatAppearance(18,1);
        }
        void WorldBadge(float w){
            string label=FormatWorldBadge(joined,scope.CanSend(DesiredWorld()),busy,retry.Scheduled,partyCount,PresenceLimit);
            float width=Mathf.Min(310,w*.40f);var rect=new Rect((w-width)*.5f,6,width,32);
            var old=GUI.color;GUI.color=new Color(.015f,.055f,.08f,.90f);GUI.DrawTexture(rect,Texture2D.whiteTexture);GUI.color=old;
            GUI.Label(rect,label,badgeText);
        }
        void FeedbackForm(float w,float h,float touch){
            float left=20,width=w-40,top=18+touch,editorTop=top+68;
            GUI.Label(new Rect(left,top,width,64),"Будут переданы только текст и версия игры "+Application.version+". Не указывайте пароли, адрес, телефон или другие личные данные.",body);
            float editorHeight=Mathf.Max(16,h-editorTop-2*touch-64);
            if(Application.isMobilePlatform){
                GUI.Label(new Rect(left,editorTop,width,editorHeight),feedbackDraft.Text.Length==0?"Введите сообщение…":feedbackDraft.Text,body);
                if(!feedbackDraft.Pending&&!feedbackDraft.Completed&&feedbackKeyboard==null&&GUI.Button(new Rect(left,editorTop+editorHeight,width,touch),"Ввести / изменить текст",button))
                    feedbackKeyboard=TouchScreenKeyboard.Open(feedbackDraft.Text,TouchScreenKeyboardType.Default,false,true,false,false,"Текст сообщения",RealmFeedbackDraft.MaximumChars);
            }else if(!feedbackDraft.Pending&&!feedbackDraft.Completed)feedbackDraft.Edit(GUI.TextArea(new Rect(left,editorTop,width,editorHeight),feedbackDraft.Text,RealmFeedbackDraft.MaximumChars,body));
            else GUI.Label(new Rect(left,editorTop,width,editorHeight),feedbackDraft.Text,body);
            GUI.Label(new Rect(left,h-touch-64,width,58),feedbackDraft.Status,body);
            if(feedbackDraft.Completed){
                if(GUI.Button(new Rect(left,h-touch-4,width,touch),"Новое сообщение",button))feedbackDraft.NewMessage();
            }else if(!feedbackDraft.Pending&&feedbackKeyboard==null&&RealmFeedbackDraft.ValidText(feedbackDraft.Text)){
                if(GUI.Button(new Rect(left,h-touch-4,width,touch),"Отправить",button))SendFeedback();
            }else GUI.Label(new Rect(left,h-touch-4,width,touch),feedbackDraft.Pending?"Ожидаем подтверждение сервера…":"До 1000 символов (2000 байт UTF-8)",body);
        }
        void ChatPanel(float w,float h,float touch){
            float left=20,width=w-40,gap=6,half=(width-gap)*.5f,y=10;
            ChatBackdrop(w,h);
            GUI.Label(new Rect(left,y,width-touch*4-gap*2,touch),chatSettingsOpen?"НАСТРОЙКИ ЧАТА":"ЧАТ ИГРОКОВ",heading);
            if(GUI.Button(new Rect(w-left-touch*4-gap,y,touch*2,touch),"Аа / фон",button)){CloseChatKeyboard();chatSettingsOpen=!chatSettingsOpen;}
            if(GUI.Button(new Rect(w-left-touch*2,y,touch*2,touch),"Назад",button)){if(chatSettingsOpen)chatSettingsOpen=false;else CloseChat();return;}y+=touch+gap;
            if(chatSettingsOpen){ChatAppearance(left,y,width,touch);return;}
            if(!chat.Ready||!joined){
                string state=joined&&chatVersion!=1?"На сервере нет поддержки чата.":joined?"Подключаем чат…":ConnectionCaption;
                GUI.Label(new Rect(left,y,width,80),state+". Чат доступен после входа в аккаунт. История не сохраняется.",body);
                if(!joined&&!busy&&GUI.Button(new Rect(left,y+84,width,touch),"Подключение к аккаунту",button)){chatOpen=false;feedbackOpen=false;lobby=true;}
                return;
            }
            if(GUI.Button(new Rect(left,y,half,touch),chat.Personal?"Общий":"Общий ✓",button)){chat.Select(false);chatDetail="";chatReport=false;chatBlocks=false;chatScroll=Vector2.zero;}
            var others=chat.Peers.Where(p=>p.id!=chat.Self).ToArray();
            if(GUI.Button(new Rect(left+half+gap,y,half,touch),chat.Personal?"Личные ✓":"Личные",button)&&others.Length>0&&!chat.Personal){chat.Select(true,others[0].id);chatDetail="";chatReport=false;chatBlocks=false;chatScroll=Vector2.zero;}y+=touch+gap;
            if(chat.Personal){
                if(GUI.Button(new Rect(left,y,half,touch),"Получатель: "+chat.PeerName(chat.Target),button)&&others.Length>0){
                    int index=Array.FindIndex(others,p=>p.id==chat.Target);chat.Select(true,others[(index+1)%others.Length].id);chatDetail="";chatReport=false;chatBlocks=false;chatScroll=Vector2.zero;
                }
                if(RealmChatModel.Id(chat.Target)&&GUI.Button(new Rect(left+half+gap,y,half,touch),chat.IsBlocked(chat.Target)?"Разблокировать":"Заблокировать",button))ChangeChatBlock(chat.Target);
            }else{
                if(GUI.Button(new Rect(left,y,half,touch),chat.Muted?"Показать входящие":"Скрыть входящие",button))chat.ToggleMute();
                if(GUI.Button(new Rect(left+half+gap,y,half,touch),chatBlocks?"К сообщениям":"Блокировки",button)){chatBlocks=!chatBlocks;chatDetail="";chatReport=false;chatScroll=Vector2.zero;}
            }y+=touch+gap;
            float inputY=h-touch-10,statusY=inputY-44-gap,viewH=Mathf.Max(12,statusY-gap-y),inner=width-24;
            var selected=chat.Rows.FirstOrDefault(r=>r.id==chatDetail);
            if(chatBlocks){
                var ids=chat.Blocked.ToArray();
                chatScroll=GUI.BeginScrollView(new Rect(left,y,width,viewH),chatScroll,new Rect(0,0,inner,Mathf.Max(viewH,ids.Length*(touch+gap)+44)));
                GUI.Label(new Rect(0,0,inner,44),ids.Length==0?"Нет блокировок.":"Блокировки действуют до перезапуска сервера.",body);
                for(int i=0;i<ids.Length;i++)if(GUI.Button(new Rect(0,44+i*(touch+gap),inner,touch),"Разблокировать "+RealmChatModel.Label(ids[i]),button))ChangeChatBlock(ids[i]);
                GUI.EndScrollView();
            }else if(selected!=null){
                string info=RealmChatModel.DisplayNick(selected)+": "+selected.text+(chatReport?"\n\nЖалоба отправит разработчику этот текст, номер отправителя и причину.":"");
                float height=Mathf.Max(viewH,chatText.CalcHeight(new GUIContent(info),inner)+12);
                chatScroll=GUI.BeginScrollView(new Rect(left,y,width,viewH),chatScroll,new Rect(0,0,inner,height));GUI.Label(new Rect(0,0,inner,height),info,chatText);GUI.EndScrollView();
            }else{
                var visible=chat.Visible().ToArray();float total=0;var heights=new float[visible.Length];
                for(int i=0;i<visible.Length;i++){var r=visible[i];heights[i]=Mathf.Max(touch,chatText.CalcHeight(new GUIContent(RealmChatModel.DisplayNick(r)+": "+r.text),inner-8)+12);total+=heights[i]+gap;}
                chatScroll=GUI.BeginScrollView(new Rect(left,y,width,viewH),chatScroll,new Rect(0,0,inner,Mathf.Max(viewH,total)));
                if(visible.Length==0)GUI.Label(new Rect(0,0,inner,Mathf.Max(40,viewH)),"Нет сообщений. Не сообщайте пароли, адрес или телефон.",body);
                float at=0;for(int i=0;i<visible.Length;i++){var r=visible[i];if(GUI.Button(new Rect(0,at,inner,heights[i]),RealmChatModel.DisplayNick(r)+": "+r.text,chatText)){chatDetail=r.id;chatScroll=Vector2.zero;chatReport=false;}at+=heights[i]+gap;}
                GUI.EndScrollView();
            }
            GUI.Label(new Rect(left,statusY,width,44),chat.Status,body);
            if(selected!=null&&chatReport){
                float quarter=(width-3*gap)/4;
                if(GUI.Button(new Rect(left,inputY,quarter,touch),"Опасный текст",button))ReportChat(selected,"abuse");
                if(GUI.Button(new Rect(left+quarter+gap,inputY,quarter,touch),"Спам",button))ReportChat(selected,"spam");
                if(GUI.Button(new Rect(left+2*(quarter+gap),inputY,quarter,touch),"Личные данные",button))ReportChat(selected,"personal_info");
                if(GUI.Button(new Rect(left+3*(quarter+gap),inputY,quarter,touch),"Отмена",button))chatReport=false;
            }else if(selected!=null){
                float third=(width-2*gap)/3;
                if(GUI.Button(new Rect(left,inputY,third,touch),"К списку",button)){chatDetail="";chatScroll.y=100000f;}
                if(selected.sender!=chat.Self){
                    if(GUI.Button(new Rect(left+third+gap,inputY,third,touch),chat.IsBlocked(selected.sender)?"Разблокировать":"Заблокировать",button))ChangeChatBlock(selected.sender);
                    if(GUI.Button(new Rect(left+2*(third+gap),inputY,third,touch),"Пожаловаться…",button)){chatReport=true;chatScroll=Vector2.zero;}
                }
            }else if(!chatBlocks){
                float sendWidth=Mathf.Max(touch*1.6f,width*.30f);
                if(Application.isMobilePlatform){
                    if(!chat.Pending&&chatKeyboard==null&&GUI.Button(new Rect(left,inputY,width-sendWidth-gap,touch),chat.Draft.Length==0?"Ввести текст…":chat.Draft,chatInput))
                        chatKeyboard=TouchScreenKeyboard.Open(chat.Draft,TouchScreenKeyboardType.Default,false,false,false,false,"Текст чата",RealmChatModel.MaximumChars);
                }else if(!chat.Pending)chat.Edit(GUI.TextField(new Rect(left,inputY,width-sendWidth-gap,touch),chat.Draft,RealmChatModel.MaximumChars,chatField));
                else GUI.Label(new Rect(left,inputY,width-sendWidth-gap,touch),chat.Draft,chatText);
                if(chat.CanSend&&chatKeyboard==null){if(GUI.Button(new Rect(w-left-sendWidth,inputY,sendWidth,touch),"Отправить",button))SendChat();}
                else GUI.Label(new Rect(w-left-sendWidth,inputY,sendWidth,touch),chat.Pending?"Ожидание":chat.Personal&&(!chat.Peers.Any(p=>p.id==chat.Target)||chat.IsBlocked(chat.Target))?"Недоступно":"Введите текст",body);
            }
        }
        void OnGUI(){
            if(returning||!game||!game.IdentityScopeValid||boundMode!=RealmAccountSession.Mode)return;
            if(heading==null)Style();var safe=Screen.safeArea;float scale=Mathf.Max(.6f,Mathf.Min(safe.width/920f,safe.height/520f));float w=safe.width/scale,h=safe.height/scale;var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1))*old;
            if(lobby&&chatOpen){ChatPanel(w,h,Mathf.Max(44,Mathf.Ceil(44/scale)));GUI.matrix=old;return;}
            if(lobby){
                float nav=feedbackOpen&&authenticated?Mathf.Max(44,Mathf.Ceil(44/scale)):44,navWidth=Mathf.Max(120,nav*1.35f);
                GUI.Box(new Rect(0,0,w,h),"");if(GUI.Button(new Rect(w-navWidth-10,10,navWidth,nav),"Назад",button)){if(feedbackOpen){CloseFeedback();GUI.matrix=old;return;}lobby=false;if(chatResumeWorld){chatResumeWorld=false;menu.Continue();}GUI.matrix=old;return;}
                GUI.Label(new Rect(10,10,w-navWidth-30,nav),feedbackOpen?"НАПИСАТЬ РАЗРАБОТЧИКУ":"ПОДКЛЮЧЕНИЕ К МИРУ",heading);
                if(feedbackOpen&&authenticated){FeedbackForm(w,h,nav);GUI.matrix=old;return;}
                float left=20,width=w-40,y=65;
                GUI.Label(new Rect(left,y,width,46),feedbackOpen?"Вход в аккаунт. Мир и прогресс не меняются.":ConnectionCaption+" · локальные сохранения работают без сервера",body);y+=50;
                if(!feedbackOpen&&(joined||busy)){
                    GUI.Label(new Rect(left,y,width,42),joined?"Игроков в мире: "+partyCount+"/"+PresenceLimit+". Бои и задания пока личные.":"Подключение к закрытому серверу…",body);y+=48;
                    if(GUI.Button(new Rect(left,y,width,48),joined?"Отключиться":"Отменить подключение",button))StopOnline();y+=54;

                }else if(!busy&&savedInvite){
                    if(GUI.Button(new Rect(left,y,width,54),feedbackOpen?"Войти в аккаунт":"Подключиться сейчас",button)){if(!feedbackOpen)SetAuto(true);Login(CurrentCredential());}y+=60;
                    if(GUI.Button(new Rect(left,y,width,48),"Онлайн-аккаунт",button)){lobby=false;menu.ShowAccount();}
                }else if(!busy){
                    GUI.Label(new Rect(left,y,width,44),"Войдите в онлайн-аккаунт.",body);y+=48;
                    if(GUI.Button(new Rect(left,y,width,52),"Открыть вход",button)){lobby=false;menu.ShowAccount();}
                }
                GUI.Label(new Rect(20,h-65,w-40,56),notice,body);
            }else if(joined&&game.Hero.Eyes){

                foreach(var a in actors.Values){Vector3 head=a.root.transform.position+Vector3.up*1.95f;var cam=game.Hero.Eyes;
                    if((cam.transform.position-head).sqrMagnitude>625||Physics.Linecast(cam.transform.position,head,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    Vector3 pixel=cam.WorldToScreenPoint(head);if(pixel.z<=0)continue;float x=(pixel.x-safe.x)/scale,y=(safe.yMax-pixel.y)/scale;GUI.Label(new Rect(x-70,y-22,140,28),a.row.name,heading);}
            }
            if(!lobby&&!menu.Open&&game.Hero)WorldBadge(w);
            GUI.matrix=old;
        }
        void ReturnToSolo(){if(returning)return;CloseFeedbackKeyboard();returning=true;lobby=false;retry.Pause();Disconnect();if(active==this)active=null;Destroy(gameObject);}
        void OnApplicationPause(bool value){
            paused=value;
            if(paused){CloseFeedbackKeyboard();retry.Pause();Disconnect();}
            else{savedInvite=RealmIdentityClient.TokenValid(CurrentCredential());if(!savedInvite&&retry.Enabled)SetAuto(false);retry.Resume(Time.unscaledTime);}
        }
        void OnDestroy(){returning=true;retry.Pause();Disconnect();if(active==this)active=null;}
    }
}
