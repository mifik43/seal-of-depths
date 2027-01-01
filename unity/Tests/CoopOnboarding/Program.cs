using System;using System.Linq;using System.Reflection;using System.Threading;using System.Collections;using UnityEngine;using SealUnity;
static class Smoke {
 static int checks;static string Fixture=new string('a',64);
 static readonly BindingFlags Flags=BindingFlags.Instance|BindingFlags.NonPublic;
 static void Check(bool yes,string label){checks++;if(!yes)throw new Exception(label);}
 static void Wait(Func<bool> f,string l){Check(SpinWait.SpinUntil(f,2500),l);}
 static object Field(RealmCoopMode m,string n)=>m.GetType().GetField(n,Flags).GetValue(m);
 static void Invoke(RealmCoopMode m,string n)=>m.GetType().GetMethod(n,Flags).Invoke(m,null);
 static void Paint(RealmCoopMode m,string tap=null){GUI.cmds.Clear();GUI.click=tap;Invoke(m,"OnGUI");GUI.click=null;}
 static void Close(RealmCoopMode m){Invoke(m,"ReturnToSolo");Invoke(m,"OnDestroy");}
 static RealmCoopMode New(out RealmMainMenu menu){menu=new RealmMainMenu();menu.Game.Hero.transform.position=new Vector3(4000,.12f,0);RealmCoopMode.Open(menu);return (RealmCoopMode)typeof(RealmCoopMode).GetField("active",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);}
 static void Layout(){foreach(var (w,h) in new[]{(1920,1080),(844,390),(736,414),(932,430),(640,360),(390,844),(320,568),(2560,1440),(1024,768)}){Screen.height=h;Screen.safeArea=new Rect(0,0,w,h);float scale=Math.Max(.6f,Math.Min(w/920f,h/520f));var m=New(out var menu);int reads=GUIUtility.Reads;Paint(m);Check(GUIUtility.Reads==reads,"clipboard not read on render");Check(!GUI.cmds.Any(c=>c.Kind=="text"||c.Kind=="password"),"no endpoint field by default");Paint(m,"Ввести приглашение вручную");Paint(m);foreach(var c in GUI.cmds.Where(c=>c.Kind=="button"||c.Kind=="password")){Check(c.Rect.xMin>=0&&c.Rect.yMin>=0&&c.Rect.xMax<=w/scale+.01&&c.Rect.yMax<=h/scale+.01,"target inside safe screen");Check(c.Rect.height*scale>=22,"usable minimum button height");}var notice=GUI.cmds.Last(c=>c.Kind=="label");Check(GUI.cmds.Where(c=>c.Kind=="button"||c.Kind=="password").All(c=>c.Rect.yMax<=notice.Rect.yMin||c.Text=="Назад"),"no actions under notice");Check(menu.Game.gameObject.activeSelf&&menu.Game.Hero.gameObject.activeSelf,"existing world remains active in lobby");Close(m);}}
 static void Authenticate(RealmCoopTransport t){t.Push("{\"type\":\"profile\",\"slots\":[]}");Wait(()=>t.Joins==1,"account joins existing world without making another hero");t.Push("{\"type\":\"roam_welcome\",\"world\":\"unity-0592\",\"version\":6,\"id\":1}");}
 static string Snapshot(int area,float x)=>"{\"type\":\"roam_snapshot\",\"world\":\"unity-0592\",\"players\":[{\"id\":1,\"name\":\"Я\",\"origin\":0,\"class\":0,\"wings\":0,\"area\":4,\"x\":4000,\"y\":0.12,\"z\":0,\"yaw\":0,\"run\":false,\"fly\":false,\"swim\":false},{\"id\":2,\"name\":\"Друг\",\"origin\":0,\"class\":1,\"wings\":0,\"area\":"+area+",\"x\":"+x.ToString(System.Globalization.CultureInfo.InvariantCulture)+",\"y\":0.12,\"z\":0,\"yaw\":0,\"run\":true,\"fly\":false,\"swim\":false}]}";
 static void Feedback(){
  var menu=new RealmMainMenu();int before=RealmCoopTransport.All.Count;
  RealmCoopMode.OpenFeedback(menu);var mode=(RealmCoopMode)typeof(RealmCoopMode).GetField("active",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Paint(mode);Check(RealmCoopTransport.All.Count==before,"no automatic feedback login");
  GUIUtility.Clipboard=Fixture;Paint(mode,"Вставить и войти без сохранения");var transport=RealmCoopTransport.All.Last();
  transport.Push(@"{""type"":""profile"",""slots"":[]}");Wait(()=>(bool)Field(mode,"authenticated"),"feedback-only auth");
  Check(transport.Joins==0&&menu.Continues==0,"feedback login never joins world");
  Application.isMobilePlatform=true;
  foreach(var (w,h) in new[]{(1920,1080),(844,390),(736,414),(932,430),(640,360),(390,844),(320,568),(2560,1440),(1024,768)}){
    Screen.height=h;Screen.safeArea=new Rect(0,0,w,h);float scale=Math.Max(.6f,Math.Min(w/920f,h/520f));
    Paint(mode);foreach(var c in GUI.cmds.Where(c=>c.Kind=="button")){
      Check(c.Rect.width*scale>=43.99f&&c.Rect.height*scale>=43.99f,"feedback physical touch target");
      Check(c.Rect.xMin>=0&&c.Rect.yMin>=0&&c.Rect.xMax<=w/scale+.01&&c.Rect.yMax<=h/scale+.01,"feedback safe area");
    }
  }
  Screen.height=520;Screen.safeArea=new Rect(0,0,920,520);
  Paint(mode,"Ввести / изменить текст");Check(TouchScreenKeyboard.Latest!=null,"explicit native keyboard");
  TouchScreenKeyboard.Latest.text="Синтетический отзыв";TouchScreenKeyboard.Latest.status=TouchScreenKeyboard.Status.Done;Invoke(mode,"Update");
  Paint(mode);Check(GUI.cmds.Any(c=>c.Text.Contains("0.59.3")&&c.Text.Contains("пароли")),"disclosure shown");
  Paint(mode,"Отправить");Wait(()=>transport.Feedbacks==1,"explicit send only");
  Check(transport.FeedbackText=="Синтетический отзыв"&&transport.FeedbackVersion=="0.59.3","only typed text/version");
  string id=transport.FeedbackId;Check(RealmFeedbackDraft.ValidId(id),"idempotency key");
  transport.Push(System.Text.Json.JsonSerializer.Serialize(new{type="developer_feedback_receipt",id="wrong",status="queued"}));
  Time.unscaledTime+=16;Invoke(mode,"Update");Paint(mode,"Отправить");Wait(()=>transport.Feedbacks==2,"timeout retry");Check(transport.FeedbackId==id,"same logical submission id");
  transport.Push(System.Text.Json.JsonSerializer.Serialize(new{type="developer_feedback_receipt",id,status="queued"}));
  var draft=(RealmFeedbackDraft)typeof(RealmCoopMode).GetField("feedbackDraft",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Wait(()=>draft.Completed,"queue receipt accepted");
  Paint(mode);Check(GUI.cmds.Any(c=>c.Text.Contains("поставлено в очередь")&&c.Text.Contains("не подтверждена")),"no delivery claim");
  Paint(mode,"Отправить");Check(transport.Feedbacks==2,"no duplicate after queue receipt");
  Paint(mode,"Новое сообщение");Check(draft.Text==""&&!draft.Completed,"explicit new message");
  Close(mode);Application.isMobilePlatform=false;
 }
 static RealmCoopMode Active()=> (RealmCoopMode)typeof(RealmCoopMode).GetField("active",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
 static void Pause(RealmCoopMode m,bool paused)=>m.GetType().GetMethod("OnApplicationPause",Flags).Invoke(m,new object[]{paused});
 static void Tick(RealmCoopMode m,float seconds){Time.unscaledTime+=seconds;Invoke(m,"Update");}
 static void Online(){
  string pref="seal_online_autoconnect";int before=RealmCoopTransport.All.Count,reads=AndroidJavaClass.ReadCalls,clipboard=GUIUtility.Reads;
  PlayerPrefs.SetInt(pref,0);PlayerPrefs.SetInt("seal_online_signed_out",0);AndroidJavaClass.Stored=Fixture;var menu=new RealmMainMenu();
  menu.Game.CreationOpen=true;RealmCoopMode.EnsureOnline(menu);Check(Active()==null,"no login during character creation");
  menu.Game.CreationOpen=false;menu.Game.Hero.transform.position=new Vector3(4000,.12f,0);RealmCoopMode.EnsureOnline(menu);var mode=Active();
  Check(mode!=null&&!RealmCoopMode.LobbyOpen(menu)&&RealmCoopTransport.All.Count==before,"existing hero initializes online in background");
  Tick(mode,1);Wait(()=>RealmCoopTransport.All.Count==before+1,"stored credential automatically connects even with legacy opt-in off");
  var t=RealmCoopTransport.All.Last();Authenticate(t);Wait(()=>(bool)Field(mode,"joined"),"seamless online joined");
  Check(menu.Continues==0&&!RealmCoopMode.LobbyOpen(menu)&&AndroidJavaClass.ReadCalls==reads+1&&GUIUtility.Reads==clipboard,"no hidden clipboard or mode switch");
  Pause(mode,true);Check(t.Done&&!(bool)Field(mode,"joined"),"pause disconnect and remove remote actors");
  Tick(mode,100);Check(RealmCoopTransport.All.Count==before+1,"no auto while paused");
  Pause(mode,false);Tick(mode,1);Wait(()=>RealmCoopTransport.All.Count==before+2,"foreground reconnect");
  t=RealmCoopTransport.All.Last();Authenticate(t);Wait(()=>(bool)Field(mode,"joined"),"foreground relogin");
  menu.Game.ActiveSlot=1;Tick(mode,.1f);Check(t.Done&&Active()==null&&menu.Game.Hero.gameObject.activeSelf,"slot transition disposes old connection, local hero preserved");
  RealmCoopMode.EnsureOnline(menu);mode=Active();Tick(mode,1);Wait(()=>RealmCoopTransport.All.Count==before+3,"new selected slot auto login");
  t=RealmCoopTransport.All.Last();t.Push(@"{""type"":""notice"",""text"":""Вход недоступен""}");Wait(()=>t.Done,"rejected key disconnects");
  Tick(mode,100);Check(RealmCoopTransport.All.Count==before+3&&RealmCoopMode.Caption(menu)=="Офлайн","rejected login does not auto retry");
  RealmCoopMode.Open(menu);Paint(mode,"Подключиться сейчас");Wait(()=>RealmCoopTransport.All.Count==before+4,"manual retry after rejection");
  t=RealmCoopTransport.All.Last();Authenticate(t);Wait(()=>(bool)Field(mode,"joined"),"manual relogin succeeds");
  Paint(mode,"Отключиться");Check(t.Done&&PlayerPrefs.GetInt(pref,1)==0&&PlayerPrefs.GetInt("seal_online_signed_out",0)==1,"manual disconnect disables auto reconnect");
  Tick(mode,100);Check(RealmCoopTransport.All.Count==before+4,"manual stop persists");
  Paint(mode,"Забыть приглашение и отключиться");Check(AndroidJavaClass.Stored==null&&PlayerPrefs.GetInt(pref,1)==0,"forget clears key and opt-in");Close(mode);
  // Server unavailable: exact bounded retries without blocking the existing hero.
  AndroidJavaClass.Stored=Fixture;PlayerPrefs.SetInt(pref,1);PlayerPrefs.SetInt("seal_online_signed_out",0);menu=new RealmMainMenu();menu.Game.Hero.transform.position=new Vector3(4000,.12f,0);before=RealmCoopTransport.All.Count;
  RealmCoopTransport.FailConnect=true;RealmCoopMode.EnsureOnline(menu);mode=Active();
  foreach(float delay in new[]{1f,2.1f,5.1f,15.1f}){Tick(mode,delay);Check(RealmCoopTransport.All.Last().Done,"unavailable transport disposed");}
  Check(RealmCoopTransport.All.Count==before+4,"initial plus three bounded attempts");
  Tick(mode,1000);Check(RealmCoopTransport.All.Count==before+4&&RealmCoopMode.Caption(menu)=="Офлайн"&&menu.Continues==0,"offline game after exhaustion");
  RealmCoopTransport.FailConnect=false;Close(mode);PlayerPrefs.SetInt(pref,0);AndroidJavaClass.Stored=null;
  // A feedback-only login never consumes a world place even with auto opt-in waiting.
  AndroidJavaClass.Stored=Fixture;PlayerPrefs.SetInt(pref,1);PlayerPrefs.SetInt("seal_online_signed_out",0);menu=new RealmMainMenu();menu.Game.Hero.transform.position=new Vector3(4000,.12f,0);before=RealmCoopTransport.All.Count;
  RealmCoopMode.EnsureOnline(menu);mode=Active();RealmCoopMode.OpenFeedback(menu);Tick(mode,1);
  Check(RealmCoopTransport.All.Count==before,"feedback form inhibits background world login");
  Paint(mode,"Войти по приглашению");t=RealmCoopTransport.All.Last();t.Push(@"{""type"":""profile"",""slots"":[]}");Wait(()=>(bool)Field(mode,"authenticated"),"feedback-only auth with auto preference");
  Check(t.Joins==0,"feedback login never enters online world");
  Paint(mode,"Назад");Check(t.Done&&!RealmCoopMode.LobbyOpen(menu),"close feedback-only transport");
  Tick(mode,1);t=RealmCoopTransport.All.Last();Authenticate(t);Wait(()=>(bool)Field(mode,"joined"),"prior opt-in resumes normal online after feedback");
  Close(mode);PlayerPrefs.SetInt(pref,0);AndroidJavaClass.Stored=null;
  // Explicit cancellation during initial login cannot persist an invite.
  mode=New(out menu);GUIUtility.Clipboard=Fixture;int saves=AndroidJavaClass.SaveCalls;
  Paint(mode,"Вставить, запомнить и автоматически подключаться");t=RealmCoopTransport.All.Last();Paint(mode,"Отменить подключение");
  t.Push(@"{""type"":""profile"",""slots"":[]}");Wait(()=>t.Done,"cancelled login transport disposed");
  Check(AndroidJavaClass.SaveCalls==saves&&PlayerPrefs.GetInt(pref,0)==0&&AndroidJavaClass.Stored==null,"cancel cannot enable storage or auto");
  Close(mode);
  // A storage failure never persists auto opt-in.
  AndroidJavaClass.SaveWorks=false;mode=New(out menu);Paint(mode,"Вставить, запомнить и автоматически подключаться");
  t=RealmCoopTransport.All.Last();Authenticate(t);Wait(()=>(bool)Field(mode,"joined"),"temporary online succeeds despite storage failure");
  Check(PlayerPrefs.GetInt(pref,0)==0&&AndroidJavaClass.Stored==null,"storage failure cannot silently enable auto");AndroidJavaClass.SaveWorks=true;Close(mode);
  var retry=new RealmOnlineRetry();retry.SetEnabled(true,0);Check(!retry.Due(.5f)&&retry.Due(.75f),"initial delay");
  retry.Started();retry.Lost(1,false);Check(!retry.Due(2.9f)&&retry.Due(3),"first retry delay");
  retry.Started();retry.Lost(3,true);retry.Resume(4);Check(!retry.Scheduled,"terminal rejection survives background");
 }
 static object Roster(string a,string b,string c,string[] blocked=null)=>new{type="chat_roster",self=a,players=new[]{new{id=a,label=RealmChatModel.Label(a),player=1,name="Я"},new{id=b,label=RealmChatModel.Label(b),player=2,name="Герой Б"},new{id=c,label=RealmChatModel.Label(c),player=3,name="Герой В"}},blocked=blocked??Array.Empty<string>()};
 static string ChatRow(string id,string channel,string sender,string target,string text)=>System.Text.Json.JsonSerializer.Serialize(new{type="chat_message",id,channel,sender,label=RealmChatModel.Label(sender),target,text});
 static void Chat(){
  var menu=new RealmMainMenu();AndroidJavaClass.Stored=null;int noKeyBefore=RealmCoopTransport.All.Count;RealmCoopMode.EnsureOnline(menu);var mode=Active();
  Check(mode!=null&&!RealmCoopMode.ChatAvailable(menu),"chat initialized without pretending to be online");RealmCoopMode.OpenChat(menu);Paint(mode);
  Check(menu.Open&&RealmCoopMode.LobbyOpen(menu)&&GUI.cmds.Any(x=>x.Text=="Подключение к аккаунту")&&!GUI.cmds.Any(x=>x.Text=="Отправить")&&RealmCoopTransport.All.Count==noKeyBefore,"chat visible before login, no send, no anonymous dial");
  Paint(mode,"Назад");Check(menu.Continues==1,"offline chat closes to same world");Close(mode);
  mode=New(out menu);GUIUtility.Clipboard=Fixture;Paint(mode,"Вставить и войти без сохранения");var t=RealmCoopTransport.All.Last();Authenticate(t);
  Wait(()=>(bool)Field(mode,"joined"),"old server remains online");
  Check(t.ChatHellos==0&&!RealmCoopMode.ChatAvailable(menu),"old server fallback sends no chat hello");Close(mode);
  mode=New(out menu);Paint(mode,"Вставить и войти без сохранения");t=RealmCoopTransport.All.Last();t.Push(@"{""type"":""profile"",""slots"":[]}");Wait(()=>t.Joins==1,"new chat peer joins existing world");
  t.Push(@"{""type"":""roam_welcome"",""world"":""unity-0592"",""version"":6,""id"":1,""chat_version"":1}");
  Wait(()=>t.ChatHellos==1,"negotiated chat hello");
  string a=new string('a',32),b=new string('b',32),c=new string('c',32),mid=new string('d',32);
  t.Push(System.Text.Json.JsonSerializer.Serialize(Roster(a,b,c)));Wait(()=>RealmCoopMode.ChatAvailable(menu),"chat roster verified");
  Paint(mode,"Назад");RealmCoopMode.OpenChat(menu);Check(menu.Shows==1&&menu.Open&&RealmCoopMode.LobbyOpen(menu),"chat world entry opens overlay without new mode");
  Application.isMobilePlatform=true;
  foreach(var (w,h) in new[]{(1920,1080),(844,390),(736,414),(932,430),(640,360),(390,844),(320,568),(2560,1440),(1024,768)}){
    Screen.height=h;Screen.safeArea=new Rect(0,0,w,h);float scale=Math.Max(.6f,Math.Min(w/920f,h/520f));Paint(mode);
    foreach(var item in GUI.cmds.Where(x=>x.Kind=="button"||x.Kind=="scroll")){
      Check(item.Rect.xMin>=0&&item.Rect.yMin>=0&&item.Rect.xMax<=w/scale+.01&&item.Rect.yMax<=h/scale+.01,"chat safe-area bounds");
      if(item.Kind=="button")Check(item.Rect.height*scale>=43.99f&&item.Rect.width*scale>=43.99f,"chat physical target");
    }
  }
  Screen.height=520;Screen.safeArea=new Rect(0,0,920,520);Paint(mode,"Ввести текст…");Check(TouchScreenKeyboard.Latest!=null,"chat native keyboard explicit");
  TouchScreenKeyboard.Latest.text="<b>Тест</b>";TouchScreenKeyboard.Latest.status=TouchScreenKeyboard.Status.Done;Invoke(mode,"Update");Paint(mode,"Отправить");
  Wait(()=>t.ChatSends==1,"common explicit send");Check(t.ChatChannel=="common"&&t.ChatTarget==""&&t.ChatText=="<b>Тест</b>","common packet no sender");
  var model=(RealmChatModel)Field(mode,"chat");
  t.Push(ChatRow(mid,"common",b,"","<b>Тест</b>"));t.Push(System.Text.Json.JsonSerializer.Serialize(new{type="chat_ack",nonce=t.ChatNonce,status="accepted"}));Wait(()=>model.Rows.Count==1&&!model.Pending,"server echo and ack");
  Paint(mode);Check(GUI.cmds.Any(x=>x.Text.Contains("<b>Тест</b>")),"markup remains literal");
  Paint(mode,"Скрыть входящие");t.Push(ChatRow(new string('e',32),"common",c,"","Скрыто"));Thread.Sleep(30);Check(model.Muted&&model.Rows.Count==1,"muted incoming suppressed");
  Paint(mode,"Показать входящие");Paint(mode,"Личные");Check(model.Personal&&model.Target==b,"select private recipient");
  t.Push(ChatRow(new string('f',32),"direct",b,c,"Чужой личный"));Thread.Sleep(30);Check(model.Rows.Count==1,"foreign private never rendered");
  t.Push(ChatRow(new string('e',32),"direct",b,a,"Личный тест"));Wait(()=>model.Visible().Count()==1,"private message visible only selected thread");
  Paint(mode,RealmChatModel.Label(b)+": Личный тест");Paint(mode,"Пожаловаться…");Check(t.ChatReports==0,"report needs explicit confirmation");
  Paint(mode,"Отмена");Check(t.ChatReports==0,"cancel report");
  Paint(mode,"Пожаловаться…");Paint(mode,"Спам");Wait(()=>t.ChatReports==1,"report explicit selected message");Check(t.ReportId==new string('e',32)&&t.ReportReason=="spam","report id/reason only");
  t.Push(@"{""type"":""chat_report_receipt"",""status"":""queued""}");Wait(()=>model.Status.Contains("не подтверждена"),"report queue not delivered");
  Paint(mode,"Заблокировать");Wait(()=>t.ChatBlocks==1,"block selected recipient");
  t.Push(System.Text.Json.JsonSerializer.Serialize(Roster(a,b,c,new[]{b})));Wait(()=>model.IsBlocked(b)&&!model.Rows.Any(x=>x.sender==b),"server block removes transcript");
  Paint(mode,"Разблокировать");Wait(()=>t.ChatBlocks==2,"explicit unblock");
  Paint(mode,"Назад");Check(menu.Continues==1&&(bool)Field(mode,"joined")&&!t.Done,"chat back returns same local world");
  t.Push(ChatRow(new string('f',32),"common",c,"","Новое сообщение"));Wait(()=>(int)Field(mode,"chatUnread")==1,"one unread indicator without pop-up or preview");
  Paint(mode);Check(RealmCoopMode.ChatUnread(menu)==1&&!GUI.cmds.Any(x=>x.Text.Contains("Новое сообщение")),"HUD badge value, no chat text leaked on game HUD");
  RealmCoopMode.OpenChat(menu);Check((int)Field(mode,"chatUnread")==0&&RealmCoopMode.LobbyOpen(menu),"opening chat clears unread");
  Paint(mode,"Назад");
  Pause(mode,true);Check(!model.Ready&&model.Rows.Count==0&&t.Done,"disconnect clears transcript");
  Close(mode);Application.isMobilePlatform=false;
 }
 public static void Main(){
  Layout();Screen.height=520;Screen.safeArea=new Rect(0,0,920,520);var first=New(out var menu);GUIUtility.Clipboard="not a key";int n=RealmCoopTransport.All.Count;Paint(first,"Вставить, запомнить и автоматически подключаться");Check(RealmCoopTransport.All.Count==n,"invalid clipboard never dials");
  GUIUtility.Clipboard=" \n"+Fixture+" ";Paint(first,"Вставить, запомнить и автоматически подключаться");Wait(()=>RealmCoopTransport.All.Count==n+1,"explicit copy starts login");var t=RealmCoopTransport.All.Last();Check(t.Host==RealmCoopInvite.Server&&t.LoginKey==Fixture,"fixed TLS endpoint, personal key");Check(AndroidJavaClass.SaveCalls==0,"not saved before successful auth");Authenticate(t);Wait(()=>(bool)Field(first,"joined"),"same world connects without resuming menu");Check(menu.Continues==0&&RealmCoopMode.LobbyOpen(menu),"connection never forces resume");Paint(first,"Назад");Check(AndroidJavaClass.SaveCalls==1&&AndroidJavaClass.Stored==Fixture&&PlayerPrefs.GetInt("seal_online_autoconnect",0)==1,"save and auto opt-in only after successful profile");Check(menu.Game.Hero.transform.position.x==4000&&menu.Game.gameObject.activeSelf&&menu.Game.Hero.gameObject.activeSelf,"same existing world and coordinates");Check(t.Last.Area==4&&t.Last.X==4000&&t.Name==menu.Game.ActiveName,"real local appearance/coordinates, not arena");Check(!RealmCoopMode.LobbyOpen(menu),"normal controls restored");
  t.Push(Snapshot(4,4002));Wait(()=>((IDictionary)Field(first,"actors")).Count==1,"only remote friend visual in same area");Check(!((IDictionary)Field(first,"actors")).Contains(1),"no own duplicate avatar");t.Push(Snapshot(25,712));Wait(()=>((IDictionary)Field(first,"actors")).Count==0,"different area never projected over local world");
  menu.Game.Area=DemoArea.AshSteppe;menu.Game.Stream.Active=true;menu.Game.Hero.transform.position=new Vector3(712,.12f,0);Time.unscaledTime=1;Invoke(first,"Update");Wait(()=>t.Positions==1,"existing hero sends visual position");Check(t.Last.Area==25&&t.Last.X==712,"seamless area normalized, local position unchanged");Check(menu.Game.Hero.transform.position.x==712,"server never teleports local hero");
  RealmCoopMode.Open(menu);Check(RealmCoopMode.LobbyOpen(menu),"existing menu opens status for same connection");Paint(first,"Назад");Check(menu.Continues==0&&!RealmCoopMode.LobbyOpen(menu),"back returns to existing menu without changing play state");
  int connectionCount=RealmCoopTransport.All.Count;RealmCoopMode.OpenFeedback(menu);GUI.EditText="Сообщение друга";Paint(first);
  Paint(first,"Отправить");Wait(()=>t.Feedbacks==1,"joined friend uses existing feedback transport");
  Check(RealmCoopTransport.All.Count==connectionCount&&t.Joins==1,"no new login or room join for feedback");
  t.Push(System.Text.Json.JsonSerializer.Serialize(new{type="developer_feedback_receipt",id=t.FeedbackId,status="queued"}));
  var sharedDraft=(RealmFeedbackDraft)typeof(RealmCoopMode).GetField("feedbackDraft",BindingFlags.Static|BindingFlags.NonPublic).GetValue(null);
  Wait(()=>sharedDraft.Completed,"joined queue receipt");Paint(first,"Новое сообщение");Paint(first,"Назад");
  Check(!RealmCoopMode.LobbyOpen(menu)&&(bool)Field(first,"joined"),"feedback back preserves joined world");Close(first);Check(menu.Game.Hero.gameObject.activeSelf&&menu.Game.gameObject.activeSelf,"disconnect does not destroy solo world");
  var returning=New(out var rmenu);Paint(returning);Check(AndroidJavaClass.ReadCalls==0,"stored invite not fetched during render");Paint(returning,"Подключиться сейчас");Wait(()=>AndroidJavaClass.ReadCalls==1,"one-tap returning login");var r=RealmCoopTransport.All.Last();Authenticate(r);Wait(()=>(bool)Field(returning,"joined"),"stored login joins existing world without mode switch");Check(AndroidJavaClass.SaveCalls==1,"no extra save on returning login");Close(returning);
  var forget=New(out var fmenu);Paint(forget,"Забыть приглашение и отключиться");Check(AndroidJavaClass.Stored==null&&AndroidJavaClass.ClearCalls==1,"explicit forgetting");Close(forget);
  var noSave=New(out var uMenu);Paint(noSave,"Вставить и войти без сохранения");var u=RealmCoopTransport.All.Last();Authenticate(u);Wait(()=>(bool)Field(noSave,"joined"),"temporary access accepted");Check(AndroidJavaClass.SaveCalls==1&&AndroidJavaClass.Stored==null&&PlayerPrefs.GetInt("seal_online_autoconnect",0)==0,"no-save stays temporary");Close(noSave);
  var denied=New(out var dmenu);Paint(denied,"Вставить, запомнить и автоматически подключаться");var d=RealmCoopTransport.All.Last();d.Push("{\"type\":\"notice\",\"text\":\"Вход недоступен\"}");Wait(()=>d.Done,"server rejection disconnects");Check(AndroidJavaClass.SaveCalls==1&&AndroidJavaClass.Stored==null,"rejected key not stored");Close(denied);
  var abandoned=New(out var xmenu);Paint(abandoned,"Вставить, запомнить и автоматически подключаться");var x=RealmCoopTransport.All.Last();Close(abandoned);x.Push("{\"type\":\"profile\",\"slots\":[]}");Wait(()=>x.Done,"cancelled connection disposed");Check(AndroidJavaClass.SaveCalls==1,"cancelled login not saved");Feedback();Online();Chat();Console.WriteLine($"Actual RealmCoopMode existing world, Unity/JNI/network doubles: {checks} checks passed; Android device and native Unity remain pending.");
 }
}
