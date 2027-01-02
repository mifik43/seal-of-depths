using System;
using System.Collections;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace SealUnity.Editor {
    // Test branch only, no player build, save, network or live endpoint contact.
    public static class RealmClosedR3NativeSmoke {
        const BindingFlags Fields=BindingFlags.Instance|BindingFlags.Static|BindingFlags.Public|BindingFlags.NonPublic;
        static int checks;
        static void Check(bool pass,string label){if(!pass)throw new InvalidOperationException("ClosedR3 native QA: "+label);checks++;Debug.Log("PASS ClosedR3 native: "+label);}
        static FieldInfo Field(Type t,string name){var f=t.GetField(name,Fields);if(f==null)throw new MissingFieldException(t.FullName,name);return f;}
        static void Set(object o,string name,object value)=>Field(o.GetType(),name).SetValue(o,value);
        static RealmCoopPresence.State Earth()=>new RealmCoopPresence.State(4,4000,.12f,0,0,0,false,false,false);
        static RealmCoopPresence.State Sky()=>new RealmCoopPresence.State(26,5500,.12f,-37,0,0,false,false,false);
        static void Protocol(){
            Check(RealmSkyPresence.Revision==3&&RealmSkyPresence.Capacity==8&&RealmSkyPresence.EarthWorld=="unity-0596-earth-r3"&&RealmSkyPresence.World=="unity-0596-sky-r3","actual runtime compiled R3");
            Check(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"Sky stage remains off");
            Check(RealmSkyPresence.Valid(RealmSkyPresence.EarthWorld,Earth())&&!RealmSkyPresence.Valid(RealmSkyPresence.EarthWorld,Sky()),"Earth state bound");
            Check(RealmSkyPresence.Valid(RealmSkyPresence.World,Sky())&&!RealmSkyPresence.Valid(RealmSkyPresence.World,Earth()),"Sky state bound");
            var session=new RealmSkyPresenceSession();var earth=RealmSkyPresence.EarthWorld;var sky=RealmSkyPresence.World;
            Check(!session.RequestJoin(earth,false)&&session.RequestJoin(earth,true),"R3 explicit probe even with Sky travel off");
            Check(!session.AcceptWelcome(6,earth,2,7)&&session.AcceptWelcome(6,earth,3,7),"reject old and accept exact revision");
            Check(!session.AcceptSnapshot("unity-0592",3,earth)&&!session.AcceptSnapshot(earth,0,earth)&&session.AcceptSnapshot(earth,3,earth),"no legacy snapshot fallback");
            Check(session.BeginSwitch(sky,out int n)&&n==1&&!session.AcceptSwitch(6,sky,sky,2,7,n)&&session.AcceptSwitch(6,sky,sky,3,7,n),"serialized exact switch same peer ID");
            var mode=typeof(RealmCoopMode);Check((int)Field(mode,"PresenceLimit").GetRawConstantValue()==8,"actual CoopMode native actor limit eight");
            var message=mode.GetNestedType("Message",BindingFlags.NonPublic);Check(message!=null&&Field(message,"capacity").FieldType==typeof(int)&&Field(message,"sky_travel").FieldType==typeof(bool),"actual native capacity and Sky gate fields");
            var format=typeof(RealmCoopTransport).GetMethod("ClosedEarthFields",Fields);Check(format!=null,"actual R3 transport formatter exists");
            var packet=(string)format.Invoke(null,new object[]{Earth()});Check(packet.Contains("\"world\":\"unity-0596-earth-r3\"")&&packet.Contains("\"area\":4")&&!packet.Contains("unity-0592"),"native R3 transport serializes correct Earth world");
            var oldFormat=typeof(RealmCoopTransport).GetMethod("PositionFields",Fields);var legacy=(string)oldFormat.Invoke(null,new object[]{Earth(),RealmCoopPresence.World});Check(legacy.Contains("\"world\":\"unity-0592\""),"legacy formatter exact scope retained");
        }
        static void SaveScope(){
            var root=Path.Combine(Path.GetTempPath(),"seal-qa-fictional-saves");string a=new string('a',64),b=new string('b',64);
            RealmAccountScope.SetOffline();try{
                Check(RealmAccountScope.SaveRoot(root,null)==root,"offline save root remains unchanged");
                Check(RealmAccountScope.TrySetVerified(a)&&RealmAccountScope.Owns(a),"verified account A active");
                var pa=RealmAccountScope.SaveRoot(root,a);var keyA=RealmAccountScope.LastSlotPref;
                Check(RealmAccountScope.TrySetVerified(b)&&!RealmAccountScope.Owns(a)&&RealmAccountScope.Owns(b),"account switch excludes previous captured owner");
                Check(pa!=RealmAccountScope.SaveRoot(root,b)&&keyA!=RealmAccountScope.LastSlotPref,"different local slot/economy namespace and preference key");
            }finally{RealmAccountScope.SetOffline();}
        }
        static Array Rows(Type row,int area,int otherArea,float move){
            var rows=Array.CreateInstance(row,8);
            for(int i=0;i<8;i++){
                var r=Activator.CreateInstance(row,true);Set(r,"id",i+1);Set(r,"area",i==7?otherArea:area);Set(r,"origin",0);Set(r,"class",0);Set(r,"wings",0);Set(r,"name","Synthetic "+i);
                Set(r,"x",4000f+i*.6f+move);Set(r,"y",.12f);Set(r,"z",i*.7f+move);Set(r,"yaw",0f);Set(r,"run",false);Set(r,"fly",false);Set(r,"swim",false);rows.SetValue(r,i);
            }
            // Valid legacy-world area1 uses origin 100; no sea/realm coordinate leakage.
            if(otherArea!=area)Set(rows.GetValue(7),"x",100f);
            return rows;
        }
        static void Actors(){
            DemoProjectBuilder.GenerateDemo();
            var palette=AssetDatabase.LoadAssetAtPath<DemoPalette>("Assets/Resources/Generated/DemoPalette.asset");Check(palette,"native generated palette");
            var fixture=new GameObject("Closed R3 native actor fixture");fixture.SetActive(false);IDictionary actors=null;
            try{
                var game=fixture.AddComponent<DemoBootstrap>();typeof(DemoBootstrap).GetProperty("Area",Fields).GetSetMethod(true).Invoke(game,new object[]{DemoArea.EarthCapital});
                var mode=fixture.AddComponent<RealmCoopMode>();Set(mode,"game",game);Set(mode,"palette",palette);Set(mode,"own",1);Set(mode,"shownArea",-1);
                var scope=(RealmSkyPresenceSession)Field(typeof(RealmCoopMode),"scope").GetValue(mode);
                Check(scope.RequestJoin(RealmSkyPresence.EarthWorld,true)&&scope.AcceptWelcome(6,RealmSkyPresence.EarthWorld,3,1),"actual mode synthetic accepted welcome");
                var row=typeof(RealmCoopMode).GetNestedType("PlayerRow",BindingFlags.NonPublic);var apply=typeof(RealmCoopMode).GetMethod("Apply",Fields);actors=(IDictionary)Field(typeof(RealmCoopMode),"actors").GetValue(mode);
                Check(row!=null&&apply!=null,"actual native Apply method and row type");
                apply.Invoke(mode,new object[]{Rows(row,4,1,0)});Check(actors.Count==6&&!actors.Contains(1)&&!actors.Contains(8),"same-area native actors: own/other-area excluded");
                apply.Invoke(mode,new object[]{Rows(row,4,4,1)});Check(actors.Count==7&&!actors.Contains(1)&&actors.Contains(8),"eight rows yield seven actual remote actor roots");
                foreach(DictionaryEntry pair in actors){
                    var a=pair.Value;var root=(GameObject)Field(a.GetType(),"root").GetValue(a);var target=(Vector3)Field(a.GetType(),"target").GetValue(a);int i=(int)pair.Key-1;
                    Check(root&&root.GetComponentsInChildren<Renderer>(true).Length>0,"native renderers peer "+pair.Key);
                    Check(Mathf.Abs(target.x-(4000+i*.6f+1))<.002f&&Mathf.Abs(target.z-(i*.7f+1))<.002f,"native movement target peer "+pair.Key);
                }
            }finally{if(actors!=null)actors.Clear();UnityEngine.Object.DestroyImmediate(fixture);}
        }
        static void Presentation(){
            Check(RealmCoopMode.ClampChatFont(-1)==14&&RealmCoopMode.ClampChatFont(18)==18&&RealmCoopMode.ClampChatFont(999)==26,"chat font bounded");
            Check(RealmCoopMode.ClampChatBackdrop(-1)==0&&RealmCoopMode.ClampChatBackdrop(5)==2,"chat backdrop bounded");
            Check(RealmCoopMode.FormatWorldBadge(true,true,false,false,1,8)=="Онлайн · 1/8","badge actual joined count");
            Check(RealmCoopMode.FormatWorldBadge(false,false,false,false,8,8)=="Офлайн"&&RealmCoopMode.FormatWorldBadge(true,false,false,false,2,8)=="Переключение мира…","badge never presents stale count");
            Check(RealmCoopMode.FormatWorldBadge(true,true,false,false,0,8)=="Онлайн · ожидание состава"&&RealmCoopMode.FormatWorldBadge(true,true,false,false,9,8)=="Онлайн · ожидание состава","no fabricated count");
            const string self="aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",peer="bbbbbbbbbbbbbbbbbbbbbbbbbbbbbbbb",mid="cccccccccccccccccccccccccccccccc";
            var chat=new RealmChatModel();
            Check(chat.ApplyRoster(new RealmChatModel.Roster{self=self,players=new[]{new RealmChatModel.Peer{id=self,label=RealmChatModel.Label(self),name="Первый",player=1},new RealmChatModel.Peer{id=peer,label=RealmChatModel.Label(peer),name="Северный ветер",player=2}},blocked=Array.Empty<string>()}),"valid nickname roster");
            var row=new RealmChatModel.Row{id=mid,sender=peer,label=RealmChatModel.Label(peer),channel="common",target="",text="Привет"};
            Check(chat.ApplyMessage(row)&&RealmChatModel.DisplayNick(row)=="Северный ветер"&&row.label==RealmChatModel.Label(peer),"nickname uses validated roster while ID label remains authoritative");
            var forged=new RealmChatModel.Row{id="dddddddddddddddddddddddddddddddd",sender=peer,label="Другой игрок",channel="common",target="",text="Привет"};
            Check(!chat.ApplyMessage(forged),"forged sender label rejected");
        }
        public static void Run(){
            string marker=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","ClosedR3-native-review",".closed-r3.success");
            if(File.Exists(marker))File.Delete(marker);checks=0;Protocol();SaveScope();Actors();Presentation();
            Directory.CreateDirectory(Path.GetDirectoryName(marker));File.WriteAllText(marker,"ClosedR3 native-review completed; checks="+checks+"; remote-roots=7; sky-stage=off; network=none\n");Debug.Log("ClosedR3 native-review completed; checks="+checks);
        }
    }
}
