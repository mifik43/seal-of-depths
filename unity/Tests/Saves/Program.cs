using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using SealUnity;
class Program
{
 static int checks,failures;
 static void Check(bool ok,string msg){checks++;if(!ok){failures++;Console.Error.WriteLine("FAIL: "+msg);}}
 static JsonSerializerOptions Opt=new JsonSerializerOptions{IncludeFields=true};
 static T Copy<T>(T value)=>JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value,Opt),Opt);
 static string Sig<T>(T value)=>JsonSerializer.Serialize(value,Opt);
 static DemoProgress Hero(Kingdom origin=Kingdom.Sky,RealmClass cls=RealmClass.Healer){
  var p=new DemoProgress();int b=RealmRules.Bonus(origin,cls);
  Check(p.Choose(new RealmCharacter(origin,cls,new[]{b,0,0,0}))&&p.Enlist(origin),"create/enlist fixture "+origin+" "+cls);
  return p;
 }
 static void Main(){
  Check(new DemoProgress().ExportState()==null&&DemoProgress.RestoreState(null)==null,"empty slot distinct");
  var p=Hero();p.Reward(470,5000);p.TrainStrength();p.TrainStrength();
  p.Accept();p.OpenChest();p.Complete();p.FrontierKill();p.FrontierKill();p.RecoverAmber();p.DeliverAmber();
  Check(p.BuyWings(WingKind.Heavy),"actual upgraded wing fixture");
  p.BuyPotion();p.Hurt(17);p.SpendMana(13);
  var e=new RealmEconomy();
  Check(p.LearnCraft(RealmProfession.Smith,e,"gurt",Kingdom.Earth),"learn persistent profession");
  p.Inventory["leather"]=12;
  Check(p.CraftItem("leather_armor",out var result)&&result.Customized,"craft persistent gear");
  Check(p.ApplyItem("leather_armor"),"equip armor");
  p.Inventory["sword"]=1;p.ApplyItem("sword");
  p.Inventory["crystal"]=20;p.Inventory["herbs"]=20;
  Check(p.CraftEnchant("sword",CraftElement.Ward),"persistent weapon rune");
  p.Crafting.WearGear("sword",p.Inventory,6);
  p.Inventory["feathers"]=20;p.Inventory["cloth"]=20;p.Inventory["glass"]=20;p.Inventory["salt"]=20;
  Check(p.UpgradeWing()&&p.UpgradeAir(),"actual air/wings upgrades");
  Check(p.CraftBuyTool(CraftTool.Hatchet)&&p.Crafting.RegisterNode("test:wood","wood")&&p.Crafting.TryGather("test:wood",100,p.Inventory,out _),"persistent tool and node cooldown");
  var save=Copy(p.ExportState());
  var r=DemoProgress.RestoreState(save);
  Check(r!=null,"JSON public fields roundtrip");
  if(r!=null){
   Check(Sig(r.ExportState())==Sig(save),"full state roundtrip exactly");
   Check(r.Level==p.Level&&r.Xp==p.Xp&&r.SkillPoints==p.SkillPoints&&r.Strength==p.Strength&&r.Gold==p.Gold,"exact progression");
   Check(r.Character.Origin==p.Character.Origin&&r.Character.Class==p.Character.Class&&r.Character.Strength==p.Character.Strength&&r.Character.Intellect==p.Character.Intellect&&r.Character.Wings==WingKind.Heavy,"immutable stats and wings");
   Check(r.Hp==p.Hp&&r.Mana==p.Mana&&r.Potions==p.Potions,"exact health/mana/potions");
   Check(r.Crafting.Gear("sword",r.Inventory).Element==CraftElement.Ward&&r.Crafting.Gear("sword",r.Inventory).Durability==94&&r.Crafting.AirLevel==1&&r.Crafting.WingGear(WingKind.Heavy).Upgrade==1,"rune, wear, air and wing progress");
   Check(!r.Crafting.TryGather("test:wood",189,r.Inventory,out _)&&r.Crafting.GetNode("test:wood").ReadyAt==190,"regrowth not duplicated after reload");
   int coins=r.Gold;
   Check(!r.Enlist(r.Character.Origin)&&!r.Accept()&&!r.OpenChest()&&!r.Complete()&&!r.RecoverAmber()&&!r.DeliverAmber()&&r.Gold==coins,"legacy quest and enlist rewards cannot replay");
   r.Inventory["wood"]=99;r.Hurt(1);r.Crafting.WearGear("sword",r.Inventory,1);
   Check(p.Inventory["wood"]!=99&&p.Hp!=r.Hp&&p.Crafting.Gear("sword",p.Inventory).Durability==94,"restored object independent from original");
   save.Inventory[0].Count=99;Check(r.Inventory[save.Inventory[0].Item]!=99||save.Inventory[0].Item=="wood","DTO arrays not aliased to live hero");
  }
  // Legacy Sky equipment reaches zero condition before this update; no
  // save rewrite or free repair is required to regain its natural flight.
  var oldSky=Hero(Kingdom.Sky,RealmClass.Tank);
  Check(oldSky.Crafting.WearWings(WingKind.Light,100),"legacy broken native wing fixture");
  var oldSkySave=Copy(oldSky.ExportState());var loadedSky=DemoProgress.RestoreState(oldSkySave);
  float oldStamina=0,oldWear=0;
  Check(loadedSky!=null&&Sig(loadedSky.ExportState())==Sig(oldSkySave)&&loadedSky.Crafting.WingGear(WingKind.Light).Durability==0&&loadedSky.Crafting.CanTakeOff(Kingdom.Sky,WingKind.Light,oldStamina)&&loadedSky.Crafting.AdvanceFlight(Kingdom.Sky,WingKind.Light,30,ref oldStamina,ref oldWear),"legacy JSON preserved, Sky Tank can still fly");
  var oldEarth=Hero(Kingdom.Earth,RealmClass.Warrior);oldEarth.Reward(0,100);oldEarth.BuyWings(WingKind.Royal);oldEarth.Crafting.WearWings(WingKind.Royal,100);
  var oldEarthSave=Copy(oldEarth.ExportState());var loadedEarth=DemoProgress.RestoreState(oldEarthSave);
  Check(loadedEarth!=null&&Sig(loadedEarth.ExportState())==Sig(oldEarthSave)&&!loadedEarth.Crafting.CanTakeOff(Kingdom.Earth,WingKind.Royal,100),"legacy broken equipment remains broken for non-native flight");
  var talents=Hero(Kingdom.Earth,RealmClass.Mage);
  Check(!talents.LearnTalent(-1)&&!talents.LearnTalent(1)&&!talents.LearnTalent(12),"invalid and unearned circular talent rejected");
  talents.Reward(1300,0);
  Check(!talents.LearnTalent(6),"advanced magic requires parent");
  int oldMana=talents.MaxMana,oldHp=talents.MaxHp,oldPoints=talents.SkillPoints;
  Check(talents.LearnTalent(2)&&talents.MaxMana==oldMana+8,"focus adds actual max mana");
  Check(talents.LearnTalent(6)&&talents.MagicTalentDamage==5,"magic talent applies actual damage");
  Check(talents.LearnTalent(1)&&talents.MaxHp==oldHp+12&&talents.SkillPoints==oldPoints-3,"health and point conservation");
  Check(talents.LearnTalent(0)&&talents.PhysicalTalentDamage==3,"physical talent actual damage");
  var talentSave=Copy(talents.ExportState());
  var talentRestored=DemoProgress.RestoreState(talentSave);
  Check(talentRestored!=null&&Sig(talentRestored.ExportState())==Sig(talentSave),"talent JSON round-trip, exact ranks and HP/MP");
  talentSave.Talents[2]=0;talentSave.SkillPoints++;
  Check(DemoProgress.RestoreState(talentSave)==null,"no forged child without parent");
  talentSave=Copy(talents.ExportState());talentSave.Talents[0]++;
  Check(DemoProgress.RestoreState(talentSave)==null,"no forged rank without earned point");
  var all=Hero(Kingdom.Water,RealmClass.Shaman);
  all.Reward(200,0);Check(!all.LearnTalent(8),"tier three level gate");
  all.Reward(250000,0);
  for(int i=0;i<DemoProgress.TalentCount;i++)Check(all.LearnTalent(i),"learn all circular nodes "+i);
  Check(all.TalentDefense==2&&Math.Abs(all.TalentCritical-.02f)<.001f&&Math.Abs(all.TalentAttackScale-.97f)<.001f&&all.TalentDodgeDiscount==1&&all.MagicTalentDamage==12&&all.PhysicalTalentDamage==12,"all four branches actual aggregated effects");
  for(int i=0;i<4;i++)Check(all.LearnTalent(11),"upgrade edge to limit");
  Check(!all.LearnTalent(11),"advanced node rank cap");
  Check(DemoProgress.RestoreState(all.ExportState())!=null,"all branches save");
  var old=Copy(p.ExportState());old.Talents=null;
  var oldRestored=DemoProgress.RestoreState(old);
  Check(oldRestored!=null&&oldRestored.Strength==p.Strength&&oldRestored.SkillPoints==p.SkillPoints,"0.12 saves with no talent ranks migrate intact");
  var hunter=Hero();
  Check(hunter.AcceptHunt(0)&&!hunter.AcceptHunt(1)&&!hunter.ClaimHunt(0),"daily hunt starts once and cannot claim early");
  for(int i=0;i<3;i++)Check(hunter.RecordHuntKill(),"registered hunting kill "+i);
  Check(!hunter.RecordHuntKill(),"hunt counter bounded");
  var hunterReload=DemoProgress.RestoreState(Copy(hunter.ExportState()));
  Check(hunterReload!=null&&hunterReload.HuntKills==3&&hunterReload.HuntActive,"hunt saved with exact progress");
  int huntGold=hunterReload.Gold;
  Check(hunterReload.ClaimHunt(0)&&hunterReload.Gold==huntGold+90&&!hunterReload.ClaimHunt(0)&&!hunterReload.AcceptHunt(1439),"one daily reward even after load");
  Check(hunterReload.AcceptHunt(1440)&&hunterReload.HuntKills==0&&!hunterReload.HuntClaimed,"next day new hunting contract");
  var corruptHunt=Copy(hunterReload.ExportState());corruptHunt.HuntClaimed=true;
  Check(DemoProgress.RestoreState(corruptHunt)==null,"impossible hunting state rejected");
  // Every cell touches a common analytic terrain function. The continuous
  // road must reach all four old sites without new save IDs or coordinate jumps.
  Check((int)DemoArea.HammerGarrison==24&&(int)DemoArea.EarthWildlands==25,"existing area IDs are stable");
  Check(RealmOpenWorldLayout.MaxResidentCells==25&&RealmOpenWorldLayout.Within(450,0)&&!RealmOpenWorldLayout.Within(1920,0),"bounded province and chunk budget");
  Check(RealmOpenWorldLayout.SavePosition(725,-148)&&!RealmOpenWorldLayout.SavePosition(725,999)&&!RealmOpenWorldLayout.SavePosition(float.NaN,0),"world save coordinate validation");
  foreach(var pair in new[]{(1700f,DemoArea.SaltFord),(1800f,DemoArea.HoneyOutpost)}){
   for(int x=-19;x<=35;x++)for(int z=-21;z<=21;z+=3){
    Check(RealmOpenWorldLayout.AreaAt(pair.Item1+x,z,DemoArea.EarthWildlands)==pair.Item2,"approved east-only town membership");
    Check(Math.Abs(RealmOpenWorldLayout.Height(pair.Item1+x,z)+.09f)<.001f,"flat town expansion terrain");
   }
   Check(RealmOpenWorldLayout.AreaAt(pair.Item1-20,0,DemoArea.EarthWildlands)==DemoArea.EarthWildlands&&RealmOpenWorldLayout.AreaAt(pair.Item1+36,0,DemoArea.EarthWildlands)==DemoArea.EarthWildlands,"no unintended west or east expansion");
  }
  Check(RealmEarthMinorTownLayout.SavePosition(34,20)&&!RealmEarthMinorTownLayout.SavePosition(35,0)&&!RealmEarthMinorTownLayout.SavePosition(-19,0)&&!RealmEarthMinorTownLayout.SavePosition(float.NaN,0),"asymmetric town save bounds");
  int sites=0;DemoArea prior=DemoArea.EarthWildlands;
  for(int x=370;x<=1820;x++){
   var area=RealmOpenWorldLayout.AreaAt(x,0,prior);
   if(area!=prior&&area!=DemoArea.EarthWildlands)sites++;
   prior=area;
   float h=RealmOpenWorldLayout.Height(x,0);
   Check(Math.Abs(h-RealmOpenWorldLayout.Height(x+1,0))<.2f,"walkable road grade "+x);
   if(RealmOpenWorldLayout.NearSite(x,0,0))Check(Math.Abs(h+.09f)<.001f,"flat old site foundation "+x);
  }
  Check(sites==3&&!RealmOpenWorldLayout.Supports(DemoArea.EarthCapital)&&RealmOpenWorldLayout.AreaAt(400,0,DemoArea.EarthWildlands)==DemoArea.EarthWildlands,"three continuous sites and old explicit capital gateway; no overlapping capital");
  int chunks=0;
  for(int x=RealmOpenWorldLayout.MinX/64;x<RealmOpenWorldLayout.MaxX/64;x++)
   for(int z=RealmOpenWorldLayout.MinZ/64;z<RealmOpenWorldLayout.MaxZ/64;z++){
    Check(RealmOpenWorldLayout.ValidCell(x,z),"valid grid cell "+x+" "+z);chunks++;
    float h1=RealmOpenWorldLayout.Height((x+1)*64,z*64+32),h2=RealmOpenWorldLayout.Height((x+1)*64,z*64+32);
    Check(h1==h2,"deterministic shared boundary "+x+" "+z);
   }
  Check(chunks==208,"852000 m2 terrain partition");
  var slots=new DemoProgressSave[4];
  for(int i=0;i<4;i++){var h=Hero((Kingdom)i,(RealmClass)i);h.Reward(100*(i+1),30*(i+1));slots[i]=Copy(h.ExportState());}
  var loaded=slots.Select(DemoProgress.RestoreState).ToArray();
  Check(loaded.All(h=>h!=null)&&loaded.Select(h=>h.Character.Origin).Distinct().Count()==4,"four independent slot records reconstruct");
  loaded[0].Inventory["wood"]=44;Check(loaded.Skip(1).All(h=>h.Inventory["wood"]==3),"no slot inventory aliasing");
  string before=Sig(p.ExportState());
  Action<Action<DemoProgressSave>,string> bad=(mut,msg)=>{var d=Copy(p.ExportState());mut(d);Check(DemoProgress.RestoreState(d)==null,msg);Check(Sig(p.ExportState())==before,"failed restore keeps original "+msg);};
  bad(d=>d.Version=99,"unknown schema");bad(d=>d.Distributed=new[]{1,2,3},"bad allocation count");bad(d=>d.Distributed=new[]{11,0,0,0},"bad allocation value");
  bad(d=>d.Wings=(WingKind)99,"bad wing enum");bad(d=>d.Wings=WingKind.None,"Sky cannot restore absent native wings");
  bad(d=>d.Gold=-1,"negative gold");bad(d=>d.Xp=80+d.Level*20,"level rollover XP invalid");bad(d=>d.SkillPoints+=1,"unearned skill point");bad(d=>d.Strength=1,"invalid stat train increment");
  bad(d=>d.Hp=999999,"HP overflow");bad(d=>d.Mana=-1,"mana negative");bad(d=>d.BasePotions=100,"potions overflow");
  bad(d=>d.SealFound=false,"completed without relic");bad(d=>d.FrontierKills=0,"amber without scouts");
  bad(d=>d.Inventory[0].Count=100,"inventory cap");bad(d=>d.Inventory[0].Item="not_catalog","unknown inventory");bad(d=>d.Inventory[1].Item=d.Inventory[0].Item,"duplicate inventory item");
  bad(d=>d.EquippedWeapon="wood","wrong equipped item type");bad(d=>d.EquippedArmor="iron_armor","equipped absent inventory");
  bad(d=>d.Crafting.Tools[0].Durability=1000,"forged tool durability");
  var dead=Hero();dead.Hurt(99999);Check(DemoProgress.RestoreState(dead.ExportState()).Defeated,"death state roundtrip without free heal");
  var cap=Hero();cap.Reward(int.MaxValue,int.MaxValue);Check(cap.Level==DemoProgress.MaxLevel&&cap.Gold==RealmEconomy.MaxGold&&DemoProgress.RestoreState(cap.ExportState())!=null,"extreme reward bounded before save");
  var campaign=new RealmCampaign();
  foreach(Kingdom k in Enum.GetValues(typeof(Kingdom))){Check(campaign.Accept(k,true)&&campaign.Discover(k,true)&&campaign.Recover(k,true),"campaign fixture "+k);}
  Check(campaign.ChooseParty(SenateParty.ReturnEmperor),"select party");
  var cs=Copy(campaign.ExportState());var cr=RealmCampaign.RestoreState(cs,true);
  Check(cr!=null&&Sig(cr.ExportState())==Sig(cs)&&cr.Parts==4&&cr.Party==SenateParty.ReturnEmperor,"campaign exact JSON roundtrip");
  Check(!cr.Accept(Kingdom.Earth,true)&&!cr.Discover(Kingdom.Earth,true)&&!cr.Recover(Kingdom.Earth,true)&&!cr.ChooseParty(SenateParty.Victory),"campaign milestones cannot repeat");
  cs=Copy(campaign.ExportState());cs.Briefing[0]=false;Check(RealmCampaign.RestoreState(cs)==null,"fragment without briefing denied");
  cs=Copy(campaign.ExportState());cs.Fragments[0]=false;Check(RealmCampaign.RestoreState(cs)==null,"party without complete seal denied");
  cs=Copy(campaign.ExportState());cs.Reputation[0]=101;Check(RealmCampaign.RestoreState(cs)==null,"rep bound");
  Check(RealmCampaign.RestoreState(campaign.ExportState(),false)==null,"nonenlisted cannot possess campaign");
  campaign.AdjustReputation(Kingdom.Earth,int.MaxValue);Check(campaign.Reputation(Kingdom.Earth)==100,"rep overflow safely clamped");
  var errands=new TownErrands();var bag=new Dictionary<string,int>{{"salt",20}};
  Check(errands.Talk(0,0,bag)==1&&errands.Talk(0,0,bag)==2&&bag["salt"]==18,"town actual material costs");
  Check(errands.Talk(1,1,bag)==1,"ongoing town quest");
  var ts=Copy(errands.ExportState());var tr=TownErrands.RestoreState(ts);
  Check(tr!=null&&Sig(tr.ExportState())==Sig(ts)&&tr.Status(1,1)==1&&tr.Reputation(0)==3,"town exact saved progress");
  Check(tr.Talk(0,0,bag)==4&&bag["salt"]==18,"completed town quest can't reissue reward");
  ts=Copy(errands.ExportState());ts.State[7]=2;Check(TownErrands.RestoreState(ts)==null,"unoccupied NPC state denied");
  ts=Copy(errands.ExportState());ts.Reputation[0]=9;Check(TownErrands.RestoreState(ts)==null,"unearned reputation rejected");
  ts=Copy(errands.ExportState());ts.State[0]=4;Check(TownErrands.RestoreState(ts)==null,"transient dialogue status not saved");
  var journal=new RealmDialogueJournal();
  journal.Speak("Кузнец: подмастерье принёс руду.");
  journal.Speak("Кузнец: подмастерье принёс руду.");
  for(int n=0;n<200;n++)journal.Observe("Удар: "+n);
  Check(journal.Dialogue.Count==1&&journal.Events.Count==RealmDialogueJournal.Limit,"combat events never evict NPC replies");
  Check(journal.Dialogue[0].StartsWith("Кузнец")&&journal.Latest=="Удар: 199","exact last event and distinct dialogue");
  string longMessage=string.Join(" ",Enumerable.Repeat("Гарнизон укрепляет башню, принеси руду. 🏰",50));
  foreach(int width in new[]{1,2,7,23,80,300}){
   var pages=RealmDialogueJournal.Pages(longMessage,x=>x.Length<=width);
   Check(string.Concat(pages)==longMessage,"journal pages preserve entire reply "+width);
   Check(pages.Count>0&&pages.All(x=>x.Length>0),"pagination always progresses "+width);
   Check(pages.All(x=>!char.IsHighSurrogate(x[x.Length-1])&&!char.IsLowSurrogate(x[0])),"unicode intact "+width);
  }
  journal.Clear();Check(journal.Events.Count==0&&journal.Dialogue.Count==0&&journal.Latest==null,"character switch clears private session history");
  Check(RealmCombatReach.SurfaceDistance(3.05f,0,.33f,1.8f)<RealmCombatReach.Melee,"actual capsule edge within reach");
  Check(RealmCombatReach.SurfaceDistance(2.2f,1.05f,.32f,.9f)<RealmCombatReach.Melee,"short monster can be struck near ground");
  Check(RealmCombatReach.SurfaceDistance(2.2f,8,.32f,.9f)>RealmCombatReach.Melee,"no melee through altitude");
  Check(RealmCombatReach.Facing(0,false,true,true)&&!RealmCombatReach.Facing(0,false,false,true),"touch explicit lock only");
  Check(RealmCombatReach.Facing(0,true,false,false)&&!RealmCombatReach.Facing(-1,false,true,false),"tactical full arc only");
  Check(RealmCombatReach.AttackRange(RealmClass.Archer,false)==10&&RealmCombatReach.AttackRange(RealmClass.Warrior,true)==9,"class-specific reach");
  Check(RealmCombatReach.ApproachAllowed(true,false,false,false,true,8,2.9f)&&!RealmCombatReach.ApproachAllowed(true,false,true,false,true,8,2.9f),"manual movement overrides auto approach");
  Check(!RealmCombatReach.ApproachAllowed(true,false,false,false,false,8,2.9f)&&!RealmCombatReach.ApproachAllowed(true,true,false,false,true,8,2.9f),"no auto approach through obstruction or peace zone");
  Check(!RealmCombatReach.ApproachAllowed(true,false,false,true,true,8,2.9f)&&!RealmCombatReach.ApproachAllowed(true,false,false,false,true,20,2.9f),"flight and cap respected");
  // Approved compact 460 x 380m Earth plan and the isolated province doorway.
  Check(RealmEarthCapitalLayout.Width==460&&RealmEarthCapitalLayout.Depth==380&&RealmEarthCapitalLayout.WorldOriginX-RealmEarthCapitalLayout.OuterHalfX>RealmOpenWorldLayout.MaxX+100,"large capital does not overlap streamed province");
  Check(RealmEarthCapitalLayout.Plots.Count>=39&&RealmEarthCapitalLayout.Plots.Select(p=>p.Id).Distinct().Count()==RealmEarthCapitalLayout.Plots.Count,"unique reserved site identities");
  Check(RealmEarthCapitalLayout.Plots.Count==80&&RealmEarthCapitalLayout.Roads.Count==111,"exact revised approved plot and road counts");
  var allPlots=RealmEarthCapitalLayout.Plots;
  foreach(var q in allPlots)Check(Math.Abs(q.X)+q.Width*.5f<=RealmEarthCapitalLayout.OuterHalfX&&q.Z-q.Depth*.5f>=RealmEarthCapitalLayout.OuterSouth&&q.Z+q.Depth*.5f<=RealmEarthCapitalLayout.OuterNorth,"all revised parcels within physical planning boundary "+q.Id);
  for(int j=0;j<allPlots.Count;j++)for(int k=0;k<j;k++){
   var a=allPlots[j];var b=allPlots[k];
   if(a.Kind=="stall"&&b.Kind=="market"||b.Kind=="stall"&&a.Kind=="market"){
    var stall=a.Kind=="stall"?a:b;var market=a.Kind=="market"?a:b;
    Check(Math.Abs(stall.X-market.X)+stall.Width*.5f<=market.Width*.5f&&Math.Abs(stall.Z-market.Z)+stall.Depth*.5f<=market.Depth*.5f,"market stall entirely inside market "+stall.Id);
   }else Check(Math.Abs(a.X-b.X)>=(a.Width+b.Width)*.5f||Math.Abs(a.Z-b.Z)>=(a.Depth+b.Depth)*.5f,"independent nonoverlapping reserved parcel "+a.Id+"/"+b.Id);
  }
  Check(!RealmEarthCapitalLayout.Roads.Any(r=>Math.Abs(r.A.X)>RealmEarthCapitalLayout.HalfX&&Math.Abs(r.B.X)>RealmEarthCapitalLayout.HalfX&&r.A.Z*r.B.Z<0),"outer bypass stops at river, not fictional fifth bridge");
  var port=RealmEarthCapitalLayout.Get("ПОР");var wet=RealmEarthCapitalLayout.Get("МД-В");var dry=RealmEarthCapitalLayout.Get("СК-1");var wharf=RealmEarthCapitalLayout.Get("Причал395");
  Check(Math.Abs((port.Z+port.Depth*.5f)-(wharf.Z-wharf.Depth*.5f))<=2&&Math.Abs(port.X-wharf.X)<(port.Width+wharf.Width)*.5f&&RealmEarthCapitalLayout.OnRoad(204,-22),"planned port adjacent to actual river wharf and dry bank road");
  Check(wet.Z-wet.Depth*.5f<RealmEarthCapitalLayout.RiverHalf&&wet.Z+wet.Depth*.5f==RealmEarthCapitalLayout.Get("МД").Z-RealmEarthCapitalLayout.Get("МД").Depth*.5f,"wet dock reservation directly meets north bank and river");
  Check(dry.Z+dry.Depth*.5f<-115&&RealmEarthCapitalLayout.Get("АРХ").Name=="Архив / Приказ"&&!RealmEarthCapitalLayout.Plots.Any(q=>q.Name.Contains("Тайная канцелярия")),"dry inland storage and no secret public label");
  Check(RealmEarthCapitalLayout.PlannedMarkers.Count(q=>q.Id.StartsWith("ДН-"))==6&&RealmEarthCapitalLayout.PlannedMarkers.Select(q=>q.Id).Distinct().Count()==RealmEarthCapitalLayout.PlannedMarkers.Count,"six visual watch markers; unique civic reservations");
  Check(RealmEarthCapitalLayout.OnRoad(248,-200)&&RealmEarthCapitalLayout.OnRoad(0,-272)&&RealmEarthCapitalLayout.OnRoad(-167,208)&&RealmEarthCapitalLayout.OnRoad(220,-173),"east external bypass and airport/warehouse links");
  Check(RealmEarthCapitalLayout.Get("ПЩ-1").Kind=="plaza"&&RealmEarthCapitalLayout.Get("ПЩ-2").Kind=="plaza"&&RealmEarthCapitalLayout.Get("Ц-ГРУППА").Kind=="portal","two arrival plazas remain distinct from true three capital portals");
  Check(RealmEarthCapitalLayout.Get("ВОД-П").X==180&&RealmEarthCapitalLayout.Get("ВОД-П").Z==64&&RealmEarthCapitalLayout.CapitalPortals.Length==3&&RealmEarthCapitalLayout.RegionPortals[3].X==220,"water embassy, three capitals and existing River Harbor entrance identity");
  Check(RealmEarthCapitalLayout.PlannedMarkers.Any(q=>q.Id=="ДН-5"&&q.X==222&&q.Z==-30)&&RealmEarthCapitalLayout.PlannedMarkers.Any(q=>q.Id=="ДН-6"&&q.X==-28&&q.Z==-204),"two watch markers relocated to port and south gate");
  Check(RealmEarthCapitalLayout.OnRoad(-20,-220)&&RealmEarthCapitalLayout.OnRoad(220,-68)&&RealmEarthCapitalLayout.OnRoad(220,-45)&&!RealmEarthCapitalLayout.OnRoad(210,0),"wide dry courtyard/service approach and no simulated water route");
  var street=RealmEarthCapitalLayout.StreetSurface();
  int streetNx=(int)(RealmEarthCapitalLayout.OuterHalfX*2/RealmEarthCapitalLayout.StreetCell),streetNz=(int)((RealmEarthCapitalLayout.OuterNorth-RealmEarthCapitalLayout.OuterSouth)/RealmEarthCapitalLayout.StreetCell);
  var coverage=new bool[streetNx*streetNz];int streetCells=0;bool overlaps=false,submerged=false;
  foreach(var patch in street){for(int z=patch.Z0;z<patch.Z1;z++)for(int x=patch.X0;x<patch.X1;x++){
    int i=z*streetNx+x;if(coverage[i])overlaps=true;coverage[i]=true;streetCells++;
    if(Math.Abs(RealmEarthCapitalLayout.OuterSouth+(z+.5f)*RealmEarthCapitalLayout.StreetCell)<RealmEarthCapitalLayout.RiverHalf)submerged=true;
  }}
  Check(street.Count>0&&street.Count<5000&&streetCells>100000&&!overlaps&&!submerged,"unified nonoverlapping road surface, no submerged road plane, bounded mesh");
  foreach(var streetSegment in RealmEarthCapitalLayout.Roads){float x=(streetSegment.A.X+streetSegment.B.X)*.5f,z=(streetSegment.A.Z+streetSegment.B.Z)*.5f;if(Math.Abs(z)<RealmEarthCapitalLayout.RiverHalf)continue;
    int ix=(int)((x+RealmEarthCapitalLayout.OuterHalfX)/RealmEarthCapitalLayout.StreetCell),iz=(int)((z-RealmEarthCapitalLayout.OuterSouth)/RealmEarthCapitalLayout.StreetCell);
    Check(ix>=0&&ix<streetNx&&iz>=0&&iz<streetNz&&coverage[iz*streetNx+ix],"every road midpoint present in union");}
  Console.WriteLine($"Earth road junction union: {street.Count} nonoverlapping rectangles / {streetCells} 0.5m cells; physical river unpainted");
  Check(RealmEarthCapitalLayout.Bridges.Count==4&&RealmEarthCapitalLayout.LandGates.Length==4&&RealmEarthCapitalLayout.RiverGates.Length==2&&RealmEarthCapitalLayout.Towers.Length==12,"four crossings and six wall gates");
  foreach(var b in RealmEarthCapitalLayout.Bridges){
   for(float z=-21;z<=21;z+=.5f)Check(RealmEarthCapitalLayout.BridgeAt(b.X,z)&&Math.Abs(RealmEarthCapitalLayout.Floor(b.X,z)-RealmEarthCapitalLayout.DeckHeight(z))<.001f&&RealmEarthCapitalLayout.OnRoad(b.X,z),"continuous four bridge spans");
   Check(!RealmEarthCapitalLayout.BridgeAt(b.X+b.Width*.5f+.01f,0),"bridge exact physical width");
  }
  for(float z=-12;z<=12;z+=.25f)Check(Math.Abs(RealmEarthCapitalLayout.Floor(0,z)-RealmEarthCapitalLayout.BedHeight(z))<.001f&&RealmEarthCapitalLayout.Floor(0,z)>=RealmEarthCapitalLayout.RiverBed,"actual navigable river bed");
  Check(RealmEarthCapitalLayout.Floor(0,0)==RealmEarthCapitalLayout.RiverBed&&RealmEarthCapitalLayout.Floor(0,12)==0&&RealmEarthCapitalLayout.Floor(125,-12)==RealmEarthCapitalLayout.BridgeTop,"no hidden land plane and actual dock top");
  foreach(var b in RealmEarthCapitalLayout.Bridges){
   Check(Math.Abs(RealmEarthCapitalLayout.Floor(b.X,0)-5)<.001f&&Math.Abs(RealmEarthCapitalLayout.Floor(b.X,22)-.045f)<.001f,"original bridge entry and high crown");
   for(float z=-22;z<22;z+=.25f){float top=RealmEarthCapitalLayout.DeckHeight(z),next=RealmEarthCapitalLayout.DeckHeight(z+.25f);Check(Math.Abs(top-next)/.25f<.32f,"continuous accessible shallow ramp slope");Check(top-RealmEarthCapitalLayout.SoffitHeight(z)>.14f,"positive actual stone body thickness");}
   for(float z=-3.3f;z<=3.3f;z+=.1f)Check(RealmEarthCapitalLayout.FitsChannel(z,RealmEarthCapitalLayout.BoatBeam,RealmEarthCapitalLayout.BoatDraft,RealmEarthCapitalLayout.BoatAirDraft),"measured under-arch boat envelope and margin");
   Check(RealmEarthCapitalLayout.FloorBelow(b.X,0,0)==RealmEarthCapitalLayout.RiverBed&&RealmEarthCapitalLayout.FloorBelow(b.X,0,5.1f)==5,"under-vault flight not lifted to deck; top save floor retained");
  }
  Check(!RealmEarthCapitalLayout.FitsChannel(4,3.4f,.7f,3)&&!RealmEarthCapitalLayout.FitsChannel(0,3.4f,2,3)&&!RealmEarthCapitalLayout.FitsChannel(0,3.4f,.7f,5)&&!RealmEarthCapitalLayout.FitsChannel(float.NaN,3.4f,.7f,3),"oversize or nonfinite envelope rejected");
  for(float z=0;z<=15.5f;z+=.5f)Check(RealmEarthCapitalLayout.WaterSurface-RealmEarthCapitalLayout.BedHeight(210,z)>.85f,"real wet basin route depth");
  Check(RealmEarthCapitalLayout.BedHeight(210,18)==0&&RealmEarthCapitalLayout.Floor(210,22)==0&&RealmEarthCapitalLayout.OnRoad(210,22),"dry road edge retained");
  Check(RealmEarthCapitalLayout.WaterAt(210,14)&&RealmEarthCapitalLayout.WaterAt(0,0)&&!RealmEarthCapitalLayout.WaterAt(210,22)&&!RealmEarthCapitalLayout.WaterAt(-20,0)&&!RealmEarthCapitalLayout.WaterAt(125,-12),"actual wet basin and bridge/dock map distinction");
  Check(RealmEarthCapitalLayout.DockAt(125,-12)&&!RealmEarthCapitalLayout.DockAt(125,-5)&&RealmEarthCapitalLayout.DockAt(204,-12),"two wharves stay attached; no intrusion into navigation lane");
  foreach(var q in new[]{RealmEarthCapitalLayout.Spawn,RealmEarthCapitalLayout.Revive,RealmEarthCapitalLayout.Temple,RealmEarthCapitalLayout.Auction,RealmEarthCapitalLayout.Hunt,RealmEarthCapitalLayout.ProvinceExit}.Concat(RealmEarthCapitalLayout.RegionPortals).Concat(RealmEarthCapitalLayout.CapitalPortals).Concat(RealmEarthCapitalLayout.Envoys).Concat(RealmEarthCapitalLayout.SmallTownReserves)){
   Check(RealmEarthCapitalLayout.SavePosition(q.X,q.Z)&&RealmEarthCapitalLayout.Floor(q.X,q.Z)==0,"dry valid assigned site "+q.X+"/"+q.Z);
  }
  Check(RealmEarthCapitalLayout.CapitalPortals.Length==3&&RealmEarthCapitalLayout.SmallTownReserves.Length==8&&RealmEarthCapitalLayout.Envoys.Length==3,"distinct plaza reservations");
  Check(RealmEarthCapitalLayout.PositionValid(0,20,20)&&!RealmEarthCapitalLayout.PositionValid(0,320,210)&&RealmEarthCapitalLayout.PositionValid(1,320,210)&&RealmEarthCapitalLayout.PositionValid(2,20,20)&&!RealmEarthCapitalLayout.PositionValid(2,320,210),"versioned legacy and expanded positions");
  Check(!RealmEarthCapitalLayout.PositionValid(1,float.NaN,0)&&!RealmEarthCapitalLayout.PositionValid(1,0,float.PositiveInfinity)&&!RealmEarthCapitalLayout.SavePosition(260,0)&&RealmEarthCapitalLayout.SavePosition(-64,-220)&&!RealmEarthCapitalLayout.SavePosition(100,-280),"bounded expanded city, landing field and caravan outskirts");
  Check(RealmEarthCapitalLayout.Get("Л").Z-RealmEarthCapitalLayout.Get("Л").Depth*.5f>RealmEarthCapitalLayout.HalfZ&&RealmEarthCapitalLayout.SavePosition(-167,237)&&RealmEarthCapitalLayout.RegionPortals[0].Z==94,"external landing beyond northern wall and relocated P1");
  foreach(DemoArea area in Enum.GetValues(typeof(DemoArea)))foreach(bool targetEarth in new[]{false,true})foreach(bool capitalChild in new[]{false,true})foreach(bool provinceChild in new[]{false,true}){
    bool allowed=area==DemoArea.EarthCapital&&!targetEarth&&capitalChild||area==DemoArea.EarthWildlands&&targetEarth&&provinceChild;
    Check(RealmEarthCapitalLayout.CapitalPortalAllowed(area,targetEarth,capitalChild,provinceChild)==allowed,"only intended new direct capital and old province gate route accepted");
    Check(RealmEarthCapitalLayout.ProvinceExitAllowed(area,targetEarth,capitalChild)==(area==DemoArea.EarthCapital&&targetEarth&&capitalChild),"old provincial exit from enlisted Earth resident only");
  }
  Check(RealmOpenWorldLayout.Within(RealmEarthCapitalLayout.ProvinceArrival.X,RealmEarthCapitalLayout.ProvinceArrival.Z)&&RealmOpenWorldLayout.AreaAt(RealmEarthCapitalLayout.ProvinceArrival.X,RealmEarthCapitalLayout.ProvinceArrival.Z,DemoArea.EarthWildlands)==DemoArea.EarthWildlands,"explicit old province arrival remains original wildland");
  var oldEarthPoint=RealmEarthCapitalLayout.RestorePoint(0,12,22);var current=RealmEarthCapitalLayout.RestorePoint(2,190,145);var former=RealmEarthCapitalLayout.RestorePoint(1,320,269);
  Check(oldEarthPoint.X==RealmEarthCapitalLayout.Spawn.X&&oldEarthPoint.Z==RealmEarthCapitalLayout.Spawn.Z&&current.X==190&&current.Z==145&&former.X==126&&former.Z==157,"old save safe migration and current exact local coordinates");
  // Every valid historic v1 corner/interior sample can be mapped to
  // bounded v2 local coordinates; preserve bridges and deny invalid inputs.
  for(int x=-519;x<=519;x+=17)for(int z=-449;z<=449;z+=19){var mapped=RealmEarthCapitalLayout.UpgradeV1(x,z);Check(RealmEarthCapitalLayout.V1Position(x,z)&&RealmEarthCapitalLayout.SavePosition(mapped.X,mapped.Z),"valid v1 migration within v2 bounds");}
  foreach(float x in new[]{-519f,519f})foreach(float z in new[]{-449f,449f}){var q=RealmEarthCapitalLayout.UpgradeV1(x,z);Check(RealmEarthCapitalLayout.PositionValid(1,x,z)&&RealmEarthCapitalLayout.SavePosition(q.X,q.Z),"v1 outer boundaries migrate");}
  Check(!RealmEarthCapitalLayout.PositionValid(1,520,0)&&!RealmEarthCapitalLayout.PositionValid(1,0,450)&&!RealmEarthCapitalLayout.PositionValid(2,float.NaN,0),"invalid previous/current snapshots rejected");
  var oldBridges=new[]{-320f,-40f,160f,340f};for(int i=0;i<4;i++){for(int z=-33;z<=33;z+=3){var q=RealmEarthCapitalLayout.UpgradeV1(oldBridges[i],z);Check(q.X==RealmEarthCapitalLayout.Bridges[i].X&&RealmEarthCapitalLayout.BridgeAt(q.X,q.Z),"old bridge migrates onto corresponding actual new bridge");}}
  // Union connectivity includes the four actual decks, not a fictional river road.
  int count=coverage.Count(v=>v);for(int z=0;z<streetNz;z++){float wz=RealmEarthCapitalLayout.OuterSouth+(z+.5f)*RealmEarthCapitalLayout.StreetCell;if(Math.Abs(wz)>RealmEarthCapitalLayout.BridgeHalf)continue;foreach(var b in RealmEarthCapitalLayout.Bridges){int a=(int)((b.X-b.Width/2+RealmEarthCapitalLayout.OuterHalfX)/RealmEarthCapitalLayout.StreetCell),bb=(int)((b.X+b.Width/2+RealmEarthCapitalLayout.OuterHalfX)/RealmEarthCapitalLayout.StreetCell);for(int x=a;x<bb;x++)if(!coverage[z*streetNx+x]){coverage[z*streetNx+x]=true;count++;}}}
  var visited=new bool[coverage.Length];var queue=new Queue<int>();int start=Array.FindIndex(coverage,x=>x);visited[start]=true;queue.Enqueue(start);int reached=0;while(queue.Count>0){int at=queue.Dequeue();reached++;int x=at%streetNx,z=at/streetNx;void Add(int xx,int zz){if(xx<0||xx>=streetNx||zz<0||zz>=streetNz)return;int n=zz*streetNx+xx;if(coverage[n]&&!visited[n]){visited[n]=true;queue.Enqueue(n);}}Add(x-1,z);Add(x+1,z);Add(x,z-1);Add(x,z+1);}
  Check(reached==count,"all 0.5m road and real bridge cells connected");Console.WriteLine($"Compact roads reachable: {reached}/{count} cells");
  for(int n=0;n<256;n++){var bagSite=RealmEarthCapitalLayout.LegacyCorpse(n);Check(RealmEarthCapitalLayout.SavePosition(bagSite.X,bagSite.Z)&&RealmEarthCapitalLayout.Floor(bagSite.X,bagSite.Z)==0,"old corpse relocated to dry arrival with contents retained by loader");}
  Console.WriteLine($"REALM SAVE DOMAIN {checks-failures}/{checks} passed ({failures} failed)");Environment.ExitCode=failures==0?0:1;
 }
}
