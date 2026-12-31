using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace SealUnity
{
    // Private Android cooperative expedition prototype. Independent simulated
    // arena matching protocol-6 server cells. No solo character, inventory,
    // gold or progress imported; only authoritative snapshots display state.
    public sealed class RealmCoopMode:MonoBehaviour
    {
        public static void Open(RealmMainMenu menu){
            if(!menu||!menu.Game||!menu.Game.Hero)return;
            var palette=Resources.Load<DemoPalette>("Generated/DemoPalette");if(!palette)return;
            var root=new GameObject("Closed cooperative expedition");
            var mode=root.AddComponent<RealmCoopMode>();mode.solo=menu.Game.gameObject;mode.soloHero=menu.Game.Hero.gameObject;mode.palette=palette;
            mode.soloActive=mode.solo.activeSelf;mode.heroActive=mode.soloHero.activeSelf;
            mode.savedTime=Time.timeScale;
            mode.solo.SetActive(false);mode.soloHero.SetActive(false);Time.timeScale=1;Cursor.lockState=CursorLockMode.None;
            mode.BuildArena();
        }

        [Serializable] sealed class PlayerRow {public int id,stamina;public string name;public float x,z;public bool running;}
        [Serializable] sealed class HeroRow {public int id,hp,max_hp,mp,max_mp,level,potion;public string role;public bool in_battle;}
        [Serializable] sealed class MonsterHp {public int lurker,sentinel,overseer,wraith,guardian,dragon;public int At(int i)=>i==0?lurker:i==1?sentinel:i==2?overseer:i==3?wraith:i==4?guardian:dragon;}
        [Serializable] sealed class Adventure {public HeroRow[] heroes;public MonsterHp monsters;public int quest,turn,epoch;public string combat;}
        [Serializable] sealed class SavedSlot { public string name,role;public int level;}
        [Serializable] sealed class Message {public string type,text;public int id,version;public PlayerRow[] players;public Adventure adventure;public SavedSlot[] slots;}
        sealed class Actor{public GameObject root;public RealmVisualAvatar avatar;public Vector3 previous,target;public string name;public float phase;}

        GameObject solo,soloHero;bool soloActive,heroActive,returning;float savedTime;
        DemoPalette palette;Camera cam;Transform arena;GameObject gate;RealmCoopTransport transport;CancellationTokenSource connection;
        readonly Dictionary<int,Actor> actors=new Dictionary<int,Actor>();
        readonly Dictionary<int,PlayerRow> roster=new Dictionary<int,PlayerRow>();
        readonly GameObject[] monsterVisuals=new GameObject[6];
        readonly RealmMonsterArt.Rig[] guardianRig=new RealmMonsterArt.Rig[6];
        RealmFaunaArt.Rig dragonRig;
        Adventure adventure;SavedSlot[] slots;int own=-1,slot;string endpoint="",key="",room="",heroName="";int role;
        string notice="Введите адрес закрытого сервера и персональный ключ.";bool confirmed,busy,joined,sendBusy,run;
        float nextSend;int mx,mz;GUIStyle heading,body,button;
        static readonly string[] RoleIds={"warrior","mage","ranger","cleric"},RoleLabels={"Воин","Маг","Стрелок","Лекарь"};
        static readonly string[] Map={
            "#####################","#...........#.......#","#..##..##...#..##...#","#...........#.......#",
            "#..##..##...#..##...#","#...........G.......#","#..##..##...#..##...#","#...........#.......#",
            "#..##..##...#..##...#","#...........#.......#","#####################"};
        static readonly string[] Enemies={"lurker","sentinel","overseer","wraith","guardian","dragon"};
        static readonly Vector3[] EnemySites={new Vector3(8,0,4),new Vector3(24,0,12),new Vector3(40,0,36),new Vector3(64,0,4),new Vector3(64,0,36),new Vector3(76,0,20)};
        static Vector3 Point(float x,float z)=>new Vector3(x,0,z);
        void BuildArena(){
            arena=Geometry.Group("Protocol 6 room terrain",transform,Vector3.zero).transform;
            Geometry.Box("Walkable expedition floor",arena,new Vector3(40,-.2f,20),new Vector3(84,.4f,44),palette.cobble,true);
            for(int z=0;z<Map.Length;z++)for(int x=0;x<Map[z].Length;x++){
                char cell=Map[z][x];if(cell!='#'&&cell!='G')continue;
                var w=Geometry.Box(cell=='G'?"Expedition gate":"Ruined stone wall",arena,new Vector3(x*4,1.9f,z*4),new Vector3(4,3.8f,4),palette.wall,true);
                if(cell=='G')gate=w;
            }
            Geometry.Cylinder("Camp stone marker",arena,new Vector3(24,.18f,20),.65f,.36f,palette.ivory);
            Geometry.Box("Camp banner",arena,new Vector3(24,1.5f,20),new Vector3(.9f,.7f,.08f),palette.imperialTeal);
            Geometry.Cylinder("Seal shrine marker",arena,new Vector3(40,.4f,20),.7f,.8f,palette.ivory);
            for(int i=0;i<Enemies.Length;i++){
                var site=EnemySites[i];var group=Geometry.Group("Server encounter visual "+Enemies[i],arena,site);
                monsterVisuals[i]=group;
                if(i==5)dragonRig=RealmFaunaArt.Build(group.transform,"dragon",palette.dragonPrefab,palette.dragonSkin);
                else guardianRig[i]=RealmMonsterArt.Build(group.transform,palette,i<2?"sentinel":i==2?"ember":i==3?"tide":"moon");
                Geometry.Cylinder("Encounter base",group.transform,Vector3.up*.06f,.65f,.12f,palette.roofRed);
                group.SetActive(false);
            }
            var eye=Geometry.Group("Cooperative camera",transform,Vector3.zero);cam=eye.AddComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(.14f,.22f,.30f);cam.fieldOfView=65;cam.farClipPlane=115;
            cam.transform.position=new Vector3(8,9,10);cam.transform.LookAt(new Vector3(8,0,20));eye.AddComponent<AudioListener>();
            var sunlight=Geometry.Group("Coop sun",transform,Vector3.zero);sunlight.transform.rotation=Quaternion.Euler(50,-35,0);var sun=sunlight.AddComponent<Light>();sun.type=LightType.Directional;sun.intensity=1.2f;
        }
        async void Login(){
            if(busy||transport!=null)return;
            if(!RealmCoopTransport.ValidEndpoint(endpoint,false)||!confirmed){notice="Проверь защищённый адрес WSS и подтверди доверие к нему.";return;}
            busy=true;notice="Подключение…";connection=new CancellationTokenSource();
            var active=new RealmCoopTransport();transport=active;var token=connection.Token;
            try{
                using(var limits=CancellationTokenSource.CreateLinkedTokenSource(token)){
                    limits.CancelAfter(TimeSpan.FromSeconds(15));
                    await active.ConnectAsync(endpoint,true,limits.Token);
                    await active.LoginAsync(key,limits.Token);
                }
                key="";
                while(!token.IsCancellationRequested){
                    string text;
                    if(slots==null&&!joined){
                        using(var loginDeadline=CancellationTokenSource.CreateLinkedTokenSource(token)){
                            loginDeadline.CancelAfter(TimeSpan.FromSeconds(15));
                            text=await active.ReceiveAsync(loginDeadline.Token);
                        }
                    }else text=await active.ReceiveAsync(token);
                    if(text==null)throw new InvalidOperationException("closed");
                    var msg=JsonUtility.FromJson<Message>(text);if(msg==null)throw new InvalidOperationException("packet");
                    if(msg.type=="profile"){slots=msg.slots??new SavedSlot[0];busy=false;notice="Выберите или создайте серверного героя.";}
                    else if(msg.type=="welcome"){if(msg.version!=RealmCoopTransport.Protocol||msg.id<1)throw new InvalidOperationException("version");own=msg.id;joined=true;busy=false;notice="Совместный поход подключён.";}
                    else if(msg.type=="snapshot"&&joined){Apply(msg);}
                    else if(msg.type=="notice"){busy=false;notice=Sanitize(msg.text);if(slots==null&&!joined)break;}
                }
            }catch(OperationCanceledException){if(!returning&&!token.IsCancellationRequested)notice="Сервер не ответил вовремя. Повторите вход.";}
            catch(Exception){if(!returning)notice="Соединение прервано. Проверьте адрес и приглашение.";}
            finally{if(transport==active){active.Dispose();transport=null;joined=false;own=-1;busy=false;slots=null;ClearActors();}key="";}
        }
        static string Sanitize(string value){
            if(string.IsNullOrEmpty(value))return "Сервер отклонил действие.";
            var b=new System.Text.StringBuilder();foreach(char c in value)if(!char.IsControl(c)&&b.Length<180)b.Append(c);return b.ToString();
        }
        async void CreateOrJoin(bool create){
            if(busy||transport==null||slots==null||slot<0||slot>=4)return;
            busy=true;
            try{
                if(create)await transport.CreateAsync(slot,heroName,RoleIds[role],connection.Token);
                else await transport.JoinAsync(slot,room,connection.Token);
            }catch(Exception){busy=false;notice="Проверьте имя героя, слот и код комнаты.";}
        }
        void Apply(Message m){
            if(m.players==null||m.players.Length>4||m.adventure==null)return;
            var seen=new HashSet<int>();foreach(var p in m.players){
                if(p==null||p.id<1||!seen.Add(p.id)||float.IsNaN(p.x)||float.IsNaN(p.z)||float.IsInfinity(p.x)||float.IsInfinity(p.z)||p.x<0||p.x>80||p.z<0||p.z>40)return;
            }
            adventure=m.adventure;
            if(gate)gate.SetActive(adventure.quest<3);
            for(int i=0;i<monsterVisuals.Length;i++)if(monsterVisuals[i])monsterVisuals[i].SetActive(adventure.monsters!=null&&adventure.monsters.At(i)>0&&(i<3?adventure.quest==1:adventure.quest==3));
            roster.Clear();
            foreach(var p in m.players){
                roster[p.id]=p;var at=Point(p.x,p.z);
                if(!actors.TryGetValue(p.id,out Actor a)){
                    var g=Geometry.Group("Remote expedition actor "+p.id,arena,at);
                    var avatar=RealmVisualAvatar.Build(g.transform,palette,false,RealmVisualAvatar.Style.Adventurer);
                    a=new Actor{root=g,avatar=avatar,previous=at,target=at,name=Sanitize(p.name)};actors.Add(p.id,a);
                }
                a.target=at;
            }
            var missing=new List<int>();foreach(var id in actors.Keys)if(!seen.Contains(id))missing.Add(id);
            foreach(var id in missing){Destroy(actors[id].root);actors.Remove(id);}
        }
        void ClearActors(){foreach(var a in actors.Values)if(a.root)Destroy(a.root);actors.Clear();roster.Clear();adventure=null;}
        async void SendInput(){
            if(sendBusy||transport==null||!joined)return;sendBusy=true;
            try{await transport.MoveAsync(mx,mz,run,connection.Token);}
            catch(Exception){if(!returning)notice="Связь с сервером потеряна.";}finally{sendBusy=false;}
        }
        async void SendAction(string kind,string target=""){
            if(transport==null||!joined||busy)return;
            try{await transport.ActionAsync(kind,target,adventure==null?0:Math.Max(0,adventure.epoch),connection.Token);}
            catch(Exception){notice="Действие не отправлено.";}
        }
        void Update(){
            if(Input.GetKeyDown(KeyCode.Escape)){ReturnToSolo();return;}
            if(!joined)return;float dt=Mathf.Min(Time.unscaledDeltaTime,.12f);
            foreach(var kv in actors){
                var a=kv.Value;Vector3 at=Vector3.MoveTowards(a.root.transform.position,a.target,8f*dt);Vector3 motion=at-a.root.transform.position;
                a.root.transform.position=at;float speed=dt>0?motion.magnitude/dt:0;
                if(motion.sqrMagnitude>.00005f)a.root.transform.rotation=Quaternion.RotateTowards(a.root.transform.rotation,Quaternion.LookRotation(motion),250*dt);
                a.phase=a.avatar.AdvanceResidentLocomotion(a.phase,motion.magnitude,speed);
                a.avatar.PoseResident(Time.unscaledTime,(uint)kv.Key,a.phase,Mathf.Clamp01(speed),RealmMotion.Activity.Idle,0,speed,0,dt);
            }
            if(actors.TryGetValue(own,out Actor ownActor)){
                Vector3 p=ownActor.root.transform.position;
                cam.transform.position=Vector3.Lerp(cam.transform.position,p+new Vector3(0,9,-10),Mathf.Clamp01(dt*7));
                cam.transform.LookAt(p+Vector3.up*.75f);
            }
            int x=0,z=0;
            if(Input.GetKey(KeyCode.A)||Input.GetKey(KeyCode.LeftArrow))x--;
            if(Input.GetKey(KeyCode.D)||Input.GetKey(KeyCode.RightArrow))x++;
            if(Input.GetKey(KeyCode.W)||Input.GetKey(KeyCode.UpArrow))z++;
            if(Input.GetKey(KeyCode.S)||Input.GetKey(KeyCode.DownArrow))z--;
            // Mobile touch control zones are read directly each frame (no
            // latched movement when the finger leaves or Android pauses).
            Rect safe=Screen.safeArea;float d=Mathf.Min(safe.width,safe.height)*.12f;
            Vector2 pad=new Vector2(safe.xMin+1.65f*d,safe.yMin+1.65f*d);
            foreach(var touch in Input.touches)if(touch.phase!=TouchPhase.Ended&&touch.phase!=TouchPhase.Canceled){
                Vector2 v=touch.position-pad;if(v.magnitude<1.6f*d&&v.magnitude>.25f*d){x=Math.Abs(v.x)>.28f*d?(v.x>0?1:-1):0;z=Math.Abs(v.y)>.28f*d?(v.y>0?1:-1):0;break;}
            }
            mx=x;mz=z;if(Time.unscaledTime>=nextSend){nextSend=Time.unscaledTime+.09f;SendInput();}
            for(int i=0;i<guardianRig.Length;i++)if(guardianRig[i]!=null&&monsterVisuals[i]&&monsterVisuals[i].activeInHierarchy)
                guardianRig[i].Pose(Time.unscaledTime,0,0,0,false,adventure!=null&&adventure.combat==Enemies[i]);
            if(dragonRig!=null&&monsterVisuals[5]&&monsterVisuals[5].activeInHierarchy)
                dragonRig.Pose(Time.unscaledTime,0,0,0,adventure!=null&&adventure.combat==Enemies[5]);
        }
        void Style(){
            heading=new GUIStyle(GUI.skin.label){fontStyle=FontStyle.Bold,alignment=TextAnchor.MiddleCenter,wordWrap=true,richText=false,fontSize=24};
            body=new GUIStyle(GUI.skin.label){alignment=TextAnchor.MiddleLeft,wordWrap=true,richText=false,fontSize=18};
            button=new GUIStyle(GUI.skin.button){wordWrap=true,richText=false,fontSize=17};
        }
        void OnGUI(){
            if(heading==null)Style();var safe=Screen.safeArea;float scale=Mathf.Max(.6f,Mathf.Min(safe.width/920f,safe.height/520f));
            float w=safe.width/scale,h=safe.height/scale;var old=GUI.matrix;GUI.matrix=Matrix4x4.TRS(new Vector3(safe.x,Screen.height-safe.yMax,0),Quaternion.identity,new Vector3(scale,scale,1))*old;
            var back=new Rect(w-130,10,120,44);
            if(!joined){
                GUI.Box(new Rect(0,0,w,h),"");
                if(GUI.Button(back,"Назад",button)){ReturnToSolo();GUI.matrix=old;return;}
                GUI.Label(new Rect(10,10,w-160,44),"СОВМЕСТНЫЙ ПОХОД · закрытая бета",heading);
                float left=20,width=w-40,y=65;
                if(transport==null||slots==null){
                    GUI.Label(new Rect(left,y,width,25),"Адрес сервера (WSS)",body);y+=26;string edited=GUI.TextField(new Rect(left,y,width,44),endpoint,300);if(edited!=endpoint){endpoint=edited;confirmed=false;}y+=50;
                    GUI.Label(new Rect(left,y,width,25),"Персональный ключ приглашения",body);y+=26;key=GUI.PasswordField(new Rect(left,y,width,44),key,'●',64);y+=49;
                    confirmed=GUI.Toggle(new Rect(left,y,width,44),confirmed,"Подтверждаю доверие именно этому адресу");y+=49;
                    if(!busy&&GUI.Button(new Rect(left,y,width,46),"Войти",button))Login();
                }else{
                    GUI.Label(new Rect(left,y,width,24),"Выберите серверного героя",body);y+=28;
                    string[] labels=new string[4];for(int i=0;i<4;i++){var s=i<slots.Length?slots[i]:null;labels[i]=s==null||string.IsNullOrEmpty(s.name)?"Свободно "+(i+1):Sanitize(s.name)+" · "+s.level;}
                    slot=GUI.SelectionGrid(new Rect(left,y,width,48),slot,labels,4,button);y+=52;
                    var current=slot<slots.Length?slots[slot]:null;
                    if(current==null||string.IsNullOrEmpty(current.name)){
                        GUI.Label(new Rect(left,y,width,24),"Имя нового героя",body);y+=26;heroName=GUI.TextField(new Rect(left,y,width,44),heroName,24);y+=48;role=GUI.SelectionGrid(new Rect(left,y,width,44),role,RoleLabels,4,button);y+=50;
                        if(!busy&&GUI.Button(new Rect(left,y,width,46),"Создать героя на сервере",button))CreateOrJoin(true);
                    }else{
                        GUI.Label(new Rect(left,y,width,26),"Общий код комнаты",body);y+=28;room=GUI.TextField(new Rect(left,y,width,44),room,12).ToUpperInvariant();y+=50;
                        if(!busy&&GUI.Button(new Rect(left,y,width,46),"Войти в поход",button))CreateOrJoin(false);
                    }
                }
                GUI.Label(new Rect(20,h-65,w-40,56),notice,body);
            }else{
                if(GUI.Button(back,"Выйти",button)){ReturnToSolo();GUI.matrix=old;return;}
                GUI.Label(new Rect(10,8,w-150,45),"Отряд: "+roster.Count+"/4 • "+(adventure!=null?"Задание "+adventure.quest:""),heading);
                float d=Mathf.Min(w,h)*.12f,px=d*1.65f,py=h-d*1.65f;
                GUI.Box(new Rect(px-d*1.45f,py-d*1.45f,d*2.9f,d*2.9f),"");
                GUI.Label(new Rect(px-d*.5f,py-d*1.35f,d,44),"↑",heading);GUI.Label(new Rect(px-d*1.4f,py-22,d,44),"←",heading);GUI.Label(new Rect(px+d*.45f,py-22,d,44),"→",heading);GUI.Label(new Rect(px-d*.5f,py+d*.55f,d,44),"↓",heading);
                GUI.Label(new Rect(12,58,w-150,55),notice,body);
                if(adventure?.heroes!=null)foreach(var h0 in adventure.heroes)if(h0!=null&&h0.id==own){
                    GUI.Label(new Rect(12,115,w-170,45),"HP "+h0.hp+"/"+h0.max_hp+" · MP "+h0.mp+"/"+h0.max_mp+" · зелья "+h0.potion+(adventure.turn==own?" · Ваш ход":""),body);break;
                }
                float bw=Mathf.Min(156,w*.18f),bx=w-bw-12;float by=h-55;
                if(GUI.Button(new Rect(bx,by,bw,44),run?"Бег: да":"Бег: нет",button))run=!run;by-=48;
                if(GUI.Button(new Rect(bx,by,bw,44),"Поручение",button))SendAction("quest");by-=48;
                if(GUI.Button(new Rect(bx,by,bw,44),"Сражение",button)&&actors.TryGetValue(own,out Actor a)){
                    int n=-1;float best=float.MaxValue;for(int j=0;j<EnemySites.Length;j++){if(!monsterVisuals[j]||!monsterVisuals[j].activeInHierarchy)continue;float dist=(a.root.transform.position-EnemySites[j]).sqrMagnitude;if(dist<best){best=dist;n=j;}}if(n>=0)SendAction("engage",Enemies[n]);
                }by-=48;
                if(GUI.Button(new Rect(bx,by,bw,44),"Удар",button))SendAction("attack");by-=48;
                if(GUI.Button(new Rect(bx,by,bw,44),"Умение",button))SendAction("skill");by-=48;
                if(GUI.Button(new Rect(bx,by,bw,44),"Защита",button))SendAction("guard");
                float second=bx-bw-6,half=by;
                if(GUI.Button(new Rect(second,half,bw,44),"Зелье",button))SendAction("potion");
                if(GUI.Button(new Rect(second,half+48,bw,44),"Отдых",button))SendAction("rest");
                if(GUI.Button(new Rect(second,half+96,bw,44),"Награда",button))SendAction("claim");
                if(GUI.Button(new Rect(second,half+144,bw,44),"Отступить",button))SendAction("retreat");
                foreach(var entry in actors){
                    Vector3 screen=cam.WorldToScreenPoint(entry.Value.root.transform.position+Vector3.up*1.9f);if(screen.z<=0)continue;
                    float x=(screen.x-safe.x)/scale,y=(safe.yMax-screen.y)/scale;GUI.Label(new Rect(x-70,y-22,140,28),entry.Value.name,heading);
                }
            }
            GUI.matrix=old;
        }
        void ReturnToSolo(){
            if(returning)return;returning=true;key="";connection?.Cancel();transport?.Dispose();transport=null;
            Time.timeScale=savedTime;if(solo)solo.SetActive(soloActive);if(soloHero)soloHero.SetActive(heroActive);Destroy(gameObject);
        }
        void OnApplicationPause(bool paused){if(paused&&transport!=null){mx=mz=0;ReturnToSolo();}}
        void OnDestroy(){key="";connection?.Cancel();transport?.Dispose();}
    }
}
