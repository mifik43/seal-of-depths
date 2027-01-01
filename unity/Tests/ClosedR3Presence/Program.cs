using System;
using SealUnity;
static class Program {
 static int count;
 static void Check(bool v,string label){if(!v)throw new Exception(label);Console.WriteLine("PASS "+label);count++;}
 static RealmCoopPresence.State Earth()=>new RealmCoopPresence.State(4,4000,.12f,0,0,0,false,false,false);
 static RealmCoopPresence.State Sky()=>new RealmCoopPresence.State(26,5500,.12f,-37,0,0,false,false,false);
 static void Main(){
  var desired=RealmSkyPresence.Desired(false);var sky=RealmSkyPresence.Desired(true);
  Check(RealmSkyPresence.Valid(desired,Earth())&&!RealmSkyPresence.Valid(desired,Sky()),"Earth bounds preserved");
  Check(RealmSkyPresence.Valid(sky,Sky())&&!RealmSkyPresence.Valid(sky,Earth()),"Sky bounds preserved");
  var s=new RealmSkyPresenceSession();
#if SEAL_CLOSED_PRESENCE_R3
  Check(desired=="unity-0596-earth-r3"&&sky=="unity-0596-sky-r3"&&RealmSkyPresence.Revision==3&&RealmSkyPresence.Capacity==8,"R3 names and capacity");
  Check(!s.RequestJoin(desired,false),"R3 requires negotiated probe");
  Check(s.RequestJoin(desired,true),"R3 Earth joins with probe even if travel stage off");
  Check(!s.AcceptWelcome(6,desired,2,7),"old revision rejected");
  Check(s.AcceptWelcome(6,desired,3,7),"R3 matching welcome");
  Check(!s.AcceptSnapshot(desired,0,desired)&&!s.AcceptSnapshot("unity-0592",3,desired),"legacy snapshots rejected");
  Check(s.AcceptSnapshot(desired,3,desired),"R3 snapshot matching");
  Check(s.BeginSwitch(sky,out int n)&&n==1,"R3 serialized scope switch");
  Check(!s.AcceptSwitch(6,sky,sky,2,7,n),"wrong revision rejected");
  Check(s.AcceptSwitch(6,sky,sky,3,7,n),"R3 Sky switch same ID");
#else
  Check(desired=="unity-0592"&&sky=="unity-0596-sky-r2"&&RealmSkyPresence.Capacity==4,"legacy and R2 names remain exact");
  Check(s.RequestJoin(desired,false),"stage-off legacy Earth joins without probe");
  Check(s.AcceptWelcome(6,desired,0,7),"legacy welcome unchanged");
  Check(s.AcceptSnapshot(desired,0,desired),"legacy snapshot unchanged");
  Check(!s.BeginSwitch(sky,out _),"legacy no Sky permission");
  s.Reset();Check(!s.RequestJoin(sky,false),"direct Sky requires probe");
  Check(s.RequestJoin(desired,true)&&s.AcceptWelcome(6,desired,2,7),"R2 capability probe");
  Check(s.BeginSwitch(sky,out int n)&&s.AcceptSwitch(6,sky,sky,2,7,n),"R2 transfer unchanged");
#endif
  Console.WriteLine(count+" checks passed");
 }
}
