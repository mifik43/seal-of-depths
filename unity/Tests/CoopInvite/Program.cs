using System;
using SealUnity;
static class Smoke {
 static int count;
 static void Check(bool yes,string label){count++;if(!yes)throw new Exception(label);}
 public static void Main(){
  var key=new string('a',64);
  Check(RealmCoopInvite.Server=="wss://coop.sssmall75.ru/rpg","fixed owner-approved WSS");
  Check(RealmCoopTransport.ValidEndpoint(RealmCoopInvite.Server,false),"accepted secure endpoint");
  Check(RealmCoopInvite.Room=="ZLATO","same private testers' expedition");
  Check(!RealmCoopTransport.ValidEndpoint("ws://coop.sssmall75.ru/rpg",false),"no cleartext");
  Check(!RealmCoopTransport.ValidEndpoint("wss://coop.sssmall75.ru/rpg?key=abc",false),"no URL credential injection");
  Check(RealmCoopInvite.ValidKey(key),"exact lowercase hex");
  Check(RealmCoopInvite.TryClipboard("\n "+key+" \r\n",out string clean)&&clean==key,"clipboard whitespace only");
  string[] bad={null,"",new string('a',63),new string('a',65),new string('A',64),new string('g',64),"https://"+key,key+"\n"+key,new string('x',257),new string('a',31)+" "+new string('a',32),"🔑"+key};
  foreach(string x in bad){Check(!RealmCoopInvite.ValidKey(x),"reject invalid key");Check(!RealmCoopInvite.TryClipboard(x,out string invalid)&&invalid==null,"reject invalid clipboard without retaining partial invite");}
  // Exhaustively reject non-hex ASCII and accept only exact 64-char invitation alphabet.
  for(int c=0;c<128;c++){char ch=(char)c;bool expected=(ch>='0'&&ch<='9')||(ch>='a'&&ch<='f');string v=new string('c',31)+ch+new string('c',32);Check(RealmCoopInvite.ValidKey(v)==expected,"ASCII key validation");}
  Check(RealmCoopPresence.World=="unity-0592","tested world identity");
  Check(RealmCoopPresence.Valid(new RealmCoopPresence.State(4,4000,.12f,0,180,0,true,false,false)),"actual 460x380 capital origin");
  Check(!RealmCoopPresence.Valid(new RealmCoopPresence.State(4,40,.12f,0,180,0,true,false,false)),"arena coordinates rejected");
  Check(RealmCoopPresence.Valid(new RealmCoopPresence.State(4,4000,.12f,270,180,0,false,false,false)),"outer capital approaches remain available");
  Check(RealmCoopPresence.Valid(new RealmCoopPresence.State(25,712,.12f,-30,180,1,true,true,false)),"seamless open world");
  Check(!RealmCoopPresence.Valid(new RealmCoopPresence.State(25,float.NaN,.12f,0,180,0,false,false,false)),"nonfinite rejected");
  Check(!RealmCoopPresence.Valid(new RealmCoopPresence.State(25,712,.12f,0,180,0,false,true,true)),"conflicting travel state rejected");
  Check(RealmCoopPresence.AreaId(9,true)==25&&RealmCoopPresence.AreaId(17,true)==25&&RealmCoopPresence.AreaId(18,true)==25&&RealmCoopPresence.AreaId(4,true)==4,"streamed areas share actual world");
  for(int area=0;area<26;area++){
   float x=area==4?4000:area==25?712:area<=3?100*area:area<=7?400+100*(area-4):area<=12?800+100*(area-8):area<=16?1300+100*(area-13):1700+100*(area-17);
   Check(RealmCoopPresence.Valid(new RealmCoopPresence.State(area,x,.12f,0,0,0,false,false,false)),"origin for every existing area");
   Check(!RealmCoopPresence.Valid(new RealmCoopPresence.State(area,x+3000,.12f,0,0,0,false,false,false)),"outside area rejected");}
  Check(RealmCoopPresence.SafeName("  Герой\u202e ")=="Герой"&&RealmCoopPresence.SafeName("\n") == "Герой","safe display names");
  Console.WriteLine($"Coop invite and existing-world presence policy: {count} checks passed.");
 }
}
