using System;
using System.Collections.Generic;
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
        public static bool LobbyOpen(RealmMainMenu menu)=>active&&active.menu==menu&&active.lobby;
        public static void Open(RealmMainMenu menu){
            if(!menu||!menu.Game||!menu.Game.Hero||menu.Game.CreationOpen)return;
            if(active&&active.menu==menu){active.lobby=true;return;}
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");if(!palette)return;
            var root=new GameObject("Closed world friends presence");root.transform.SetParent(menu.Game.transform,false);
            var mode=root.AddComponent<RealmCoopMode>();mode.menu=menu;mode.game=menu.Game;mode.palette=palette;mode.savedInvite=HasStoredInvite();mode.lobby=true;active=mode;
        }
        [Serializable] sealed class PlayerRow {public int id,area,origin,wings,@class;public string name;public float x,y,z,yaw;public bool run,fly,swim;}
        [Serializable] sealed class Message {public string type,text,world;public int id,version;public PlayerRow[] players;}
        sealed class Actor{public GameObject root;public RealmVisualAvatar avatar;public RealmWings wings;public Vector3 target;public Quaternion rotation;public PlayerRow row;public float phase,blend;}
        RealmMainMenu menu;DemoBootstrap game;DemoPalette palette;RealmCoopTransport transport;CancellationTokenSource connection;
        readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();
        int own=-1,partyCount,shownArea=-1;string key="",notice="Скопируйте своё персональное приглашение и войдите.";
        bool lobby=true,savedInvite,manualInvite,busy,joined,sendBusy,returning;float nextSend;GUIStyle heading,body,button;
        static bool HasStoredInvite(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopInviteStore"))return store.CallStatic<bool>("has",activity);}catch(Exception){}
#endif
            return false;
        }
        static string ReadStoredInvite(){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopInviteStore"))return store.CallStatic<string>("read",activity);}catch(Exception){}
#endif
            return "";
        }
        static bool SaveStoredInvite(string invite){
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopInviteStore"))return store.CallStatic<bool>("save",activity,invite);}catch(Exception){}
#endif
            return false;
        }
        void ForgetInvite(){
            if(busy||transport!=null)return;
            bool cleared=false;
#if UNITY_ANDROID && !UNITY_EDITOR
            try{using(var unity=new AndroidJavaClass("com.unity3d.player.UnityPlayer"))using(var activity=unity.GetStatic<AndroidJavaObject>("currentActivity"))using(var store=new AndroidJavaClass("com.sealofdepths.updater.CoopInviteStore"))cleared=store.CallStatic<bool>("clear",activity);}catch(Exception){}
#endif
            savedInvite=HasStoredInvite();key="";
            notice=cleared||!savedInvite?"Скопируйте новое персональное приглашение.":"Не удалось забыть приглашение. Повторите попытку.";
        }
        void LoginFromClipboard(bool remember){
            if(busy||transport!=null)return;
            // Android clipboard is read only after the user presses this button.
            string raw;try{raw=GUIUtility.systemCopyBuffer;}catch(Exception){notice="Буфер недоступен. Введите приглашение вручную.";manualInvite=true;return;}
            if(!RealmCoopInvite.TryClipboard(raw,out string invite)){notice="Сначала скопируйте персональное приглашение целиком.";return;}
            Login(invite,remember);
        }
        int AreaId()=>RealmCoopPresence.AreaId((int)game.Area,game.Stream!=null&&game.Stream.Active);
        RealmCoopPresence.State Capture(){var hero=game.Hero;var p=hero.transform.position;return new RealmCoopPresence.State(AreaId(),p.x,p.y,p.z,Mathf.Repeat(hero.transform.eulerAngles.y,360),(int)game.Progress.Character.Wings,hero.Running,hero.Flying,hero.Swimming);}
        async void Login(string invitation,bool remember){
            if(busy||transport!=null||!game||game.CreationOpen)return;
            if(!RealmCoopInvite.ValidKey(invitation)||!RealmCoopTransport.ValidEndpoint(RealmCoopInvite.Server,false)){notice="Приглашение не найдено или неверно. Скопируйте его целиком.";return;}
            key="";busy=true;notice="Подключение…";connection=new CancellationTokenSource();
            var client=new RealmCoopTransport();transport=client;var token=connection.Token;bool sentJoin=false;
            try{
                using(var limits=CancellationTokenSource.CreateLinkedTokenSource(token)){
                    limits.CancelAfter(TimeSpan.FromSeconds(15));await client.ConnectAsync(RealmCoopInvite.Server,true,limits.Token);await client.LoginAsync(invitation,limits.Token);
                }
                while(!token.IsCancellationRequested){
                    string text;
                    if(!joined){using(var limits=CancellationTokenSource.CreateLinkedTokenSource(token)){limits.CancelAfter(TimeSpan.FromSeconds(15));text=await client.ReceiveAsync(limits.Token);}}
                    else text=await client.ReceiveAsync(token);
                    if(returning||token.IsCancellationRequested)break;
                    if(text==null)throw new InvalidOperationException("closed");
                    var msg=JsonUtility.FromJson<Message>(text);if(msg==null)throw new InvalidOperationException("packet");
                    if(msg.type=="profile"&&!sentJoin){
                        bool saved=true;if(remember){saved=SaveStoredInvite(invitation);savedInvite=HasStoredInvite();}
                        invitation=null;remember=false;
                        notice=saved?"Входим в знакомый мир…":"Вход принят, но не удалось запомнить приглашение.";
                        var c=game.Progress.Character;sentJoin=true;
                        await client.JoinRoamAsync(RealmCoopPresence.SafeName(game.ActiveName),(int)c.Origin,(int)c.Class,Capture(),token);
                    }
                    else if(msg.type=="roam_welcome"&&sentJoin&&!joined){
                        if(msg.version!=RealmCoopTransport.Protocol||msg.world!=RealmCoopPresence.World||msg.id<1)throw new InvalidOperationException("world mismatch");
                        own=msg.id;joined=true;busy=false;lobby=false;shownArea=AreaId();notice="Друзья могут присоединиться. Прогресс у каждого свой.";menu.Continue();game.SetMessage("Вы в общем мире с друзьями.");
                    }
                    else if(msg.type=="roam_snapshot"&&joined&&msg.world==RealmCoopPresence.World)Apply(msg.players);
                    else if(msg.type=="notice"){notice="Сервер отклонил вход. Проверьте приглашение или попробуйте позже.";if(!joined)break;}
                }
            }catch(OperationCanceledException){if(!returning&&!token.IsCancellationRequested)notice="Сервер не ответил вовремя. Повторите вход.";}
            catch(Exception){if(!returning)notice="Связь прервана. Проверьте интернет и приглашение.";}
            finally{
                invitation=null;key="";
                if(transport==client){bool wasJoined=joined;client.Dispose();transport=null;joined=false;busy=false;own=-1;partyCount=0;ClearActors();if(wasJoined&&!returning&&game)game.SetMessage("Связь с друзьями прервана. Обычная игра продолжается.");}
            }
        }
        static RealmCoopPresence.State State(PlayerRow p)=>new RealmCoopPresence.State(p.area,p.x,p.y,p.z,p.yaw,p.wings,p.run,p.fly,p.swim);
        void Apply(PlayerRow[] list){
            if(list==null||list.Length>4)return;var seen=new HashSet<int>();
            foreach(var p in list)if(p==null||p.id<=0||!seen.Add(p.id)||!RealmCoopPresence.Valid(State(p))||!RealmCoopPresence.ValidAppearance(p.origin,p.@class))return;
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
            if(sendBusy||transport==null||!joined||!game||game.CreationOpen)return;
            var state=Capture();if(!RealmCoopPresence.Valid(state))return;sendBusy=true;
            try{await transport.PresenceAsync(state,connection.Token);}catch(Exception){if(!returning&&game)game.SetMessage("Связь с друзьями потеряна.");}finally{sendBusy=false;}
        }
        void Update(){
            if(!game||game.CreationOpen){ReturnToSolo();return;}
            if(lobby&&Input.GetKeyDown(KeyCode.Escape)){if(joined){lobby=false;menu.Continue();}else ReturnToSolo();return;}
            if(!joined)return;int area=AreaId();if(area!=shownArea){ClearActors();shownArea=area;}
            float dt=Mathf.Min(Time.unscaledDeltaTime,.12f);
            foreach(var pair in actors){var a=pair.Value;var old=a.root.transform.position;
                var next=(a.target-old).sqrMagnitude>64? a.target:Vector3.Lerp(old,a.target,Mathf.Clamp01(dt*14));Vector3 delta=next-old;delta.y=0;
                a.root.transform.position=next;a.root.transform.rotation=Quaternion.Slerp(a.root.transform.rotation,a.rotation,Mathf.Clamp01(dt*18));
                float speed=dt>0&&delta.sqrMagnitude<64?Mathf.Min(12,delta.magnitude/dt):0;
                a.blend=Mathf.MoveTowards(a.blend,Mathf.Clamp01(speed/3.3f),dt*5);
                a.phase=a.avatar.AdvanceLocomotion(a.phase,delta.sqrMagnitude<64?delta.magnitude:0,new RealmMotion.Gait(speed,a.blend,a.row.run));
                a.avatar.PoseLocomotion(Time.time,a.phase,a.blend,a.row.run,0,false,a.row.fly||a.row.swim,speed,0,1);
            }
            if(Time.unscaledTime>=nextSend){nextSend=Time.unscaledTime+.12f;SendPresence();}
        }
        void Style(){heading=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true,richText=false,fontSize=24};body=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true,richText=false,fontSize=18};button=new GUIStyle(GUI.skin.button){wordWrap=true,richText=false,fontSize=17};}
        void OnGUI(){
            if(heading==null)Style();var safe=Screen.safeArea;float scale=Mathf.Max(.6f,Mathf.Min(safe.width/920f,safe.height/520f));float w=safe.width/scale,h=safe.height/scale;var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1))*old;
            if(lobby){
                GUI.Box(new Rect(0,0,w,h),"");if(GUI.Button(new Rect(w-130,10,120,44),"Назад",button)){if(joined){lobby=false;menu.Continue();}else ReturnToSolo();GUI.matrix=old;return;}
                GUI.Label(new Rect(10,10,w-160,44),"ИГРАТЬ С ДРУЗЬЯМИ",heading);float left=20,width=w-40,y=65;
                GUI.Label(new Rect(left,y,width,46),"Тот же мир · ваш герой и обычный прогресс не меняются",body);y+=50;
                if(joined){GUI.Label(new Rect(left,y,width,42),"В комнате друзей: "+partyCount+"/4. Общие бои и задания пока не синхронизируются.",body);y+=48;
                    if(GUI.Button(new Rect(left,y,width,54),"Продолжить вместе",button)){lobby=false;menu.Continue();}y+=60;
                    if(GUI.Button(new Rect(left,y,width,44),"Отключиться от друзей",button))ReturnToSolo();
                }else if(!busy&&savedInvite){if(GUI.Button(new Rect(left,y,width,54),"Играть с друзьями",button))Login(ReadStoredInvite(),false);y+=60;if(GUI.Button(new Rect(left,y,width,44),"Забыть приглашение на этом телефоне",button))ForgetInvite();}
                else if(!busy){GUI.Label(new Rect(left,y,width,44),"Скопируйте приглашение, которое прислал взрослый, и нажмите кнопку.",body);y+=48;
                    if(GUI.Button(new Rect(left,y,width,52),"Вставить, войти и запомнить на телефоне",button))LoginFromClipboard(true);y+=58;
                    if(GUI.Button(new Rect(left,y,width,44),"Вставить и войти без сохранения",button))LoginFromClipboard(false);y+=50;
                    if(GUI.Button(new Rect(left,y,width,38),manualInvite?"Скрыть ручной ввод":"Ввести приглашение вручную",button))manualInvite=!manualInvite;y+=42;
                    if(manualInvite){key=GUI.PasswordField(new Rect(left,y,width,44),key,'●',64);y+=48;float half=(width-8)*.5f;if(GUI.Button(new Rect(left,y,half,44),"Войти и запомнить",button))Login(key,true);if(GUI.Button(new Rect(left+half+8,y,half,44),"Только войти",button))Login(key,false);}}
                GUI.Label(new Rect(20,h-65,w-40,56),notice,body);
            }else if(joined&&game.Hero.Eyes){
                GUI.Label(new Rect(w*.4f,10,w*.2f,32),"Друзья: "+partyCount+"/4",heading);
                foreach(var a in actors.Values){Vector3 head=a.root.transform.position+Vector3.up*1.95f;var cam=game.Hero.Eyes;
                    if((cam.transform.position-head).sqrMagnitude>625||Physics.Linecast(cam.transform.position,head,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))continue;
                    Vector3 pixel=cam.WorldToScreenPoint(head);if(pixel.z<=0)continue;float x=(pixel.x-safe.x)/scale,y=(safe.yMax-pixel.y)/scale;GUI.Label(new Rect(x-70,y-22,140,28),a.row.name,heading);}
            }
            GUI.matrix=old;
        }
        void ReturnToSolo(){if(returning)return;returning=true;lobby=false;key="";connection?.Cancel();transport?.Dispose();transport=null;ClearActors();Destroy(gameObject);}
        void OnApplicationPause(bool paused){if(paused&&transport!=null)ReturnToSolo();}
        void OnDestroy(){returning=true;key="";connection?.Cancel();transport?.Dispose();ClearActors();if(active==this)active=null;}
    }
}
