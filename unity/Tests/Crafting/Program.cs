using System;
using System.Collections.Generic;
using System.Linq;
using SealUnity;
class Program
{
 static int checks,failures;
 static void Check(bool cond,string text){checks++;if(!cond){failures++;Console.Error.WriteLine("FAIL: "+text);}}
 static Dictionary<string,int> Bag()=>new Dictionary<string,int>();
 static void Fill(Dictionary<string,int> bag,IReadOnlyDictionary<string,int> need){foreach(var p in need)bag[p.Key]=99;}
 static void Main(){
  var c=new PlayerCrafting();var e=new RealmEconomy();var bag=Bag();int gold=50000;
  Check(PlayerCrafting.Professions.Count==12&&PlayerCrafting.Professions.All(p=>c.ProfessionSkill(p)==0),"12 independent professions, none free");
  Check(!c.TryLearn(RealmProfession.Smith,e,"marfa",Kingdom.Earth,ref gold)&&!c.TryLearn(RealmProfession.Smith,e,"gurt",Kingdom.Water,ref gold),"wrong trainer/realm denied");
  foreach(var p in PlayerCrafting.Professions){
   var trainer=e.Npcs.First(n=>n.Profession==p);int before=gold;
   Check(c.TryLearn(p,e,trainer.Id,trainer.Location,ref gold)&&gold==before-PlayerCrafting.Tuition&&c.ProfessionSkill(p)==1,"learn at actual NPC "+p);
   Check(!c.TryLearn(p,e,trainer.Id,trainer.Location,ref gold),"cannot buy duplicate profession "+p);
  }
  Check(c.Tools.Count==0&&c.RegisterNode("earth:tree","wood")&&c.RegisterNode("earth:stone","stone"),"real registered nodes, tools initially absent");
  Check(!c.RegisterNode("earth:tree","stone")&&!c.TryGather("random",0,bag,out int _),"unknown/conflicting resource nodes");
  Check(!c.TryGather("earth:tree",0,bag,out _)&&c.TryGather("earth:stone",0,bag,out int stone)&&stone==2,"wood needs tool, hand stone works");
  Check(c.TryBuyTool(CraftTool.Hatchet,ref gold)&&!c.TryBuyTool(CraftTool.Hatchet,ref gold),"one finite tool");
  Check(c.TryGather("earth:tree",0,bag,out int wood)&&wood==2&&c.ToolDurability(CraftTool.Hatchet)==38,"real wood and actual tool wear");
  Check(c.RegisterNode("earth:tree","wood")&&!c.TryGather("earth:tree",89,bag,out _)&&c.TryGather("earth:tree",90,bag,out _),"no duplicate, actual regrowth");
  Check(!c.TryGather("earth:stone",89,bag,out _),"monotonic clock");
  for(int i=2;i<20;i++)Check(c.TryGather("earth:tree",90*i,bag,out _),"finite tool use "+i);
  Check(c.ToolDurability(CraftTool.Hatchet)==0&&!c.TryGather("earth:tree",1800,bag,out _),"broken tool stops gathering");
  Fill(bag,c.ToolRepairNeed(CraftTool.Hatchet));Check(c.TryRepairTool(CraftTool.Hatchet,bag,ref gold)&&c.ToolDurability(CraftTool.Hatchet)==40,"real material and fee repairs tool");
  int oldGold=gold;Check(!c.TryCraft("reinforced_armor",bag,ref gold,out _)&&gold==oldGold,"higher recipe skill and prerequisites");
  var observed=new HashSet<CraftQuality>();
  for(int i=0;i<24;i++){
   bag["leather"]=99;
   if(bag.TryGetValue("leather_armor",out int n)&&n>0){bag.Remove("leather_armor");c.ForgetMissingGear(bag);}
   Check(c.TryCraft("leather_armor",bag,ref gold,out var result),"actual craft "+i);
   observed.Add(result.Quality);
  }
  Check(observed.SetEquals(Enum.GetValues(typeof(CraftQuality)).Cast<CraftQuality>()),"all five meaningful quality tiers achievable");
  Check(c.ProfessionSkill(RealmProfession.Smith)==10&&c.ProfessionSkill(RealmProfession.Tailor)==1,"skill XP independent and capped");
  var quality=c.Gear("leather_armor",bag);Check(quality.Quality==CraftQuality.Sky&&c.EffectiveDefense("leather_armor",bag)>RealmEconomy.Catalog["leather_armor"].Defense,"quality actual stat bonus");
  Check(c.TryCraft("leather_armor",bag,ref gold,out var copy)&&!copy.Customized&&copy.Quality==CraftQuality.Ordinary&&c.Gear("leather_armor",bag).Quality==CraftQuality.Sky,"duplicate stack cannot duplicate bound quality");
  for(int i=0;i<5;i++){Fill(bag,c.GearUpgradeNeed("leather_armor",bag));Check(c.TryUpgradeGear("leather_armor",bag,ref gold),"upgrade "+(i+1));}
  Check(c.Gear("leather_armor",bag).Upgrade==5&&!c.TryUpgradeGear("leather_armor",bag,ref gold),"five-level cap");
  Check(c.WearGear("leather_armor",bag,100)&&c.EffectiveDefense("leather_armor",bag)==0,"broken armor loses bonus");
  Fill(bag,c.GearRepairNeed("leather_armor",bag));Check(c.TryRepairGear("leather_armor",bag,ref gold)&&c.Gear("leather_armor",bag).Durability==100,"repair restores durable piece");
  bag["sword"]=1;
  foreach(CraftElement el in new[]{CraftElement.Fire,CraftElement.Frost,CraftElement.Lightning,CraftElement.Ward}){
   Fill(bag,c.EnchantNeed(el));Check(c.TryEnchantGear("sword",el,bag,ref gold)&&c.Gear("sword",bag).Element==el,"enchant "+el);
   Check(c.RuneEffect("sword",bag,true,true).Element==el&&c.RuneEffect("sword",bag,false).BonusDamage==0,"actual rune hit only");
   Check(!c.TryEnchantGear("sword",el,bag,ref gold),"identical enchant not charged");
  }
  Check(c.RuneEffect("sword",bag,true).Heal==2,"ward actual healing");
  bag.Remove("sword");c.ForgetMissingGear(bag);bag["sword"]=1;Check(c.Gear("sword",bag).Element==CraftElement.None,"sold last bound copy loses rune");
  // Same flight update used by FirstPersonHero on every rendered frame.
  foreach(var kind in new[]{WingKind.Light,WingKind.Royal,WingKind.Heavy}){
   var innate=new PlayerCrafting();innate.SyncWing(kind);float stamina=0,wear=14.9f;
   Check(innate.CanTakeOff(Kingdom.Sky,kind,0),"native takeoff with zero stamina "+kind);
   bool sustained=true;
   for(int frame=0;frame<216000;frame++)
    sustained&=innate.AdvanceFlight(Kingdom.Sky,kind,1f/60,ref stamina,ref wear);
   Check(sustained&&stamina==100&&wear==0&&innate.WingGear(kind).Durability==100,"one continuous hour native flight, no gear wear "+kind);
   innate.WearWings(kind,100);stamina=0;
   Check(innate.WingLift(Kingdom.Sky,kind)==1&&innate.CanTakeOff(Kingdom.Sky,kind,stamina)&&innate.AdvanceFlight(Kingdom.Sky,kind,60,ref stamina,ref wear),"old broken equipment cannot disable natural flight "+kind);
  }
  foreach(var origin in new[]{Kingdom.Earth,Kingdom.Water,Kingdom.Underground}){
   var gear=new PlayerCrafting();gear.SyncWing(WingKind.Heavy);float stamina=100,wear=0;
   Check(!gear.CanTakeOff(origin,WingKind.Heavy,9)&&gear.CanTakeOff(origin,WingKind.Heavy,10),"bought wing takeoff threshold "+origin);
   Check(gear.AdvanceFlight(origin,WingKind.Heavy,10,ref stamina,ref wear)&&stamina==20,"bought wing stamina drains "+origin);
   Check(!gear.AdvanceFlight(origin,WingKind.Heavy,6,ref stamina,ref wear)&&stamina==0&&gear.WingGear(WingKind.Heavy).Durability==99,"bought wing exhaustion lands and wears "+origin);
   gear.WearWings(WingKind.Heavy,99);stamina=100;
   Check(!gear.CanTakeOff(origin,WingKind.Heavy,stamina)&&!gear.AdvanceFlight(origin,WingKind.Heavy,1,ref stamina,ref wear),"broken bought wing cannot fly "+origin);
  }
  Check(RealmRules.Breath(Kingdom.Sky)==30&&RealmRules.Breath(Kingdom.Water)==240&&!RealmRules.CanSwim(Kingdom.Underground),"breath and swimming unaffected");
  Check(c.WingLift(Kingdom.Underground,WingKind.Light)==0&&c.WingLift(Kingdom.Sky,WingKind.Light)==1,"origin lift gating");
  Check(!c.TryUpgradeWings(Kingdom.Underground,WingKind.Light,bag,ref gold),"upgrade does not bypass weight");
  for(int i=0;i<5;i++){Fill(bag,c.WingUpgradeNeed(WingKind.Heavy));Check(c.TryUpgradeWings(Kingdom.Underground,WingKind.Heavy,bag,ref gold),"wing upgrade "+i);}
  Check(c.WingGear(WingKind.Heavy).Upgrade==5&&Math.Abs(c.WingLift(Kingdom.Underground,WingKind.Heavy)-1.4)<.001&&!c.TryUpgradeWings(Kingdom.Underground,WingKind.Heavy,bag,ref gold),"wing cap and actual lift");
  Check(c.WearWings(WingKind.Heavy,100)&&c.WingLift(Kingdom.Underground,WingKind.Heavy)==0,"broken wings lose lift");
  Fill(bag,c.WingRepairNeed(WingKind.Heavy));Check(c.TryRepairWings(WingKind.Heavy,bag,ref gold)&&c.WingLift(Kingdom.Underground,WingKind.Heavy)>1,"wing repair");
  for(int i=0;i<5;i++){Fill(bag,c.AirUpgradeNeed);Check(c.TryUpgradeAirGear(bag,ref gold),"air upgrade "+i);}
  Check(c.AirLevel==5&&c.AirBreathBonus==75&&!c.TryUpgradeAirGear(bag,ref gold),"air breath +75 and cap");
  Check(c.WearAirGear(100)&&c.AirBreathBonus==0,"broken air equipment");
  Fill(bag,c.AirRepairNeed);Check(c.TryRepairAirGear(bag,ref gold)&&c.AirBreathBonus==75,"air repair");
  // All recipe paths, including alternate NPC specialties, are attainable by
  // a learned player with actual materials and prerequisite practice.
  var all=new PlayerCrafting();var materials=Bag();int funds=100000;
  foreach(var p in PlayerCrafting.Professions){
   var teacher=e.Npcs.First(n=>n.Profession==p);all.TryLearn(p,e,teacher.Id,teacher.Location,ref funds);
   var known=all.RecipesFor(p);
   for(int cycle=0;cycle<30;cycle++)foreach(var recipe in known)
   {
    if(!all.RecipeUnlocked(recipe.Id))continue;
    Fill(materials,recipe.Need);
    materials.Remove(recipe.Output);all.ForgetMissingGear(materials);
    if(!all.TryCraft(recipe.Id,materials,ref funds,out _))throw new Exception("craft fixture "+recipe.Id);
   }
   Check(all.ProfessionSkill(p)==10&&known.All(r=>all.CraftHistory.ContainsKey(r.Id)),"all recipe paths and mastery reachable "+p);
  }
  Check(PlayerCrafting.RestoreState(all.ExportState(),materials,WingKind.None)!=null,"all professions full history validates");
  var saved=c.ExportState();var restored=PlayerCrafting.RestoreState(saved,bag,WingKind.Heavy);
  Check(restored!=null&&restored.ProfessionSkill(RealmProfession.Smith)==10&&restored.AirLevel==5&&restored.WingGear(WingKind.Heavy).Upgrade==5&&restored.GetNode("earth:tree").ReadyAt==c.GetNode("earth:tree").ReadyAt,"bounded save restores all progress");
  saved=c.ExportState();saved.Gear[0].Upgrade=99;Check(PlayerCrafting.RestoreState(saved,bag,WingKind.Heavy)==null,"invalid gear saved rejected");
  saved=c.ExportState();saved.Skills.First(x=>x.Profession==RealmProfession.Tailor).Experience=108;Check(PlayerCrafting.RestoreState(saved,bag,WingKind.Heavy)==null,"unearned XP rejected");
  saved=c.ExportState();saved.Nodes[0].ReadyAt=long.MaxValue;Check(PlayerCrafting.RestoreState(saved,bag,WingKind.Heavy)==null,"invalid resource cooldown rejected");
  Console.WriteLine($"PLAYER CRAFTING {checks-failures}/{checks} passed ({failures} failed)");Environment.ExitCode=failures==0?0:1;
 }
}
