using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
namespace SealUnity {
#if SEAL_SKY_0596_CLOSED_QA
 // Actual player observation only. No injected motion, teleport, key, account,
 // email, player name, save contents, network telemetry or approval receipts.
 internal sealed class RealmSkyClosedQaTrace:MonoBehaviour {
  [Serializable] sealed class Row {
   public string schema="sky0596-closed-tester-observation-v1",kind;
   public float time,stamina;
   public int area,site,sitesObserved,pathA,pathB;
   public float pathRun,pathLateral;
   public bool stageActive,grounded,flying,success,hasPoint;
   public Vector3 position,point;
  }
  static readonly HashSet<int> observedSites=new HashSet<int>();
  static float next;static bool lastFlying,lastStage,stopped;
  const long Limit=4*1024*1024;
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
  static void Install(){
   var root=new GameObject("CLOSED TESTER — real-email closed test");UnityEngine.Object.DontDestroyOnLoad(root);root.AddComponent<RealmSkyClosedQaTrace>();
  }
  void OnGUI(){
   string status=!RealmSkyClosedQaPermit.Ready?"approved stage required":lastStage?"active closed Sky test":"stage not active; sign in using approved email";
   GUI.Box(new Rect(8,8,Mathf.Min(Screen.width-16,560),28),"CLOSED TESTER 0.59.6 • "+status);
  }
  static Row Snapshot(string kind,DemoBootstrap game,bool success,Vector3? point){
   var r=new Row{kind=kind,time=Time.unscaledTime,success=success,hasPoint=point.HasValue,point=point.GetValueOrDefault()};
   if(!game||!game.Hero||!game.Hero.Body)return r;
   var h=game.Hero;r.area=(int)game.Area;r.position=h.transform.position;r.grounded=h.Body.isGrounded;r.flying=h.Flying;r.stamina=h.Stamina;r.stageActive=game.SkyTravelActive;
   if(r.stageActive){
    var layout=game.SkyTravel.Layout;var pos=new RealmSkyTravelLayout.Point(r.position.x,r.position.y,r.position.z);
    if(r.grounded&&!r.flying&&layout.Checkpoint(r.area,pos)){
     foreach(var city in layout.Cities)if(city.Area==r.area)foreach(var n in city.Nodes){
      var w=city.World(n);if(RealmSkyTravelLayout.DistanceXZ(w,pos)<=n.Radius-.65f&&Mathf.Abs(pos.Y-w.Y)<.33f){
       r.site=n.Id;observedSites.Add(n.Id);break;
      }
     }
    }
    foreach(var p in layout.AllPaths())if(p.Project(pos.X,pos.Z,out float run,out float side)&&Mathf.Abs(pos.Y-p.FloorAt(run))<.38f){
     r.pathA=p.NodeA;r.pathB=p.NodeB;r.pathRun=run;r.pathLateral=side;break;
    }
   }
   r.sitesObserved=observedSites.Count;return r;
  }
  static void Write(Row row,bool eventLog){
   if(stopped||!RealmSkyClosedQaPermit.Ready)return;
   try{
    string dir=Path.Combine(Application.persistentDataPath,"closed-tester-0596-v1");Directory.CreateDirectory(dir);
    string file=Path.Combine(dir,"actual-player-observations.jsonl");
    if(File.Exists(file)&&new FileInfo(file).Length>=Limit){stopped=true;Debug.LogWarning("Closed QA trace cap reached; no further samples.");return;}
    string line=JsonUtility.ToJson(row);File.AppendAllText(file,line+"\n");
    if(eventLog)Debug.Log("CLOSED_TESTER_OBS "+line);
   }catch(Exception e){stopped=true;Debug.LogWarning("Closed QA trace unavailable: "+e.GetType().Name);}
  }
  internal static void Event(string kind,DemoBootstrap game,bool success=true,Vector3? point=null)=>Write(Snapshot(kind,game,success,point),true);
  internal static void Tick(DemoBootstrap game){
   if(!game||!game.Hero||!RealmSkyClosedQaPermit.Ready)return;
   bool stage=game.SkyTravelActive,fly=game.Hero.Flying;
   if(stage!=lastStage){lastStage=stage;Event("stage-state",game);}
   if(fly!=lastFlying){lastFlying=fly;Event("flight-state",game);}
   if(stage&&Time.unscaledTime>=next){next=Time.unscaledTime+.5f;Write(Snapshot("player-sample",game,true,null),false);}
  }
 }
#endif
}
