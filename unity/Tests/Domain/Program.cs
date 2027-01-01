using System;
using System.Collections.Generic;
using System.Linq;
using SealUnity;

public static class Program
{
    static int checks,failures;
    static void Check(bool ok,string what){checks++;if(!ok){failures++;Console.Error.WriteLine("FAIL: "+what);}}
    static string Signature(RealmEconomy economy)
    {
        return economy.GameMinutes+"|"+string.Join("\n",economy.Npcs.Select(n=>n.Id+":"+n.Location+":"+n.Destination+":"+n.TravelMinutes+":"+n.Gold+":"+n.Experience+":"+n.Observation+":"+n.Research+":"+n.Insights+"|"+string.Join(",",n.Stock.OrderBy(p=>p.Key).Select(p=>p.Key+"="+p.Value))+"|"+string.Join(",",n.PlayerStock.OrderBy(p=>p.Key).Select(p=>p.Key+"="+p.Value))+"|"+string.Join(",",n.KnownRecipes)+"|"+string.Join(",",n.Journal)));
    }
    static bool Bounded(RealmEconomy e)=>e.Npcs.All(n=>n.Gold>=0&&n.Gold<=RealmEconomy.MaxGold&&n.Skill>=1&&n.Skill<=10&&n.Stock.Values.All(v=>v>0&&v<=RealmEconomy.MaxNpcPerItem)&&n.Stock.Values.Sum()<=RealmEconomy.MaxNpcItems&&n.PlayerStock.All(p=>n.Stock.ContainsKey(p.Key)&&p.Value<=n.Stock[p.Key])&&n.Journal.Count<=18);
    static RealmEconomyNpc N(RealmEconomy e,string id)=>e.GetNpc(id);
    static RealmEconomy Fresh()=>new RealmEconomy();
    public static int Main()
    {
        foreach(RealmClass role in Enum.GetValues(typeof(RealmClass)))Check(RealmRules.CanCastMagic(role)==(role==RealmClass.Mage||role==RealmClass.Healer||role==RealmClass.Shaman),"magical classes keep their roles; physical classes cannot cast: "+role);
        Check(!RealmRules.CanCastMagic((RealmClass)999),"unknown class fails closed");
        var e=Fresh();
        Check(e.Npcs.Count==22,"16 craftsmen four markets two caravans");
        Check(e.Npcs.Where(n=>n.Profession!=RealmProfession.Trader&&n.Profession!=RealmProfession.Caravan).Select(n=>n.Profession).Distinct().Count()==12,"12 distinct professions");
        Check(RealmEconomy.Catalog.Count>=50&&RealmEconomy.Recipes.Count>=35,"rich authored catalog");
        Check(RealmEconomy.Recipes.All(r=>RealmEconomy.Catalog.ContainsKey(r.Output)&&r.Need.All(p=>RealmEconomy.Catalog.ContainsKey(p.Key)&&p.Value>0)&&!r.Need.ContainsKey(r.Output)&&r.Count>0&&r.Skill>=1&&r.Skill<=10),"catalog and recipe IDs resolve");
        Check(RealmEconomy.Recipes.All(r=>r.Prerequisite==""||RealmEconomy.Recipes.Any(other=>other.Id==r.Prerequisite&&other.Profession==r.Profession)),"prerequisite role and existence");
        Check(N(e,"gurt").KnownRecipes.SequenceEqual(new[]{"leather_armor"})&&N(e,"krom").KnownRecipes.SequenceEqual(new[]{"iron_ingot"})&&N(e,"ivor").KnownRecipes.SequenceEqual(new[]{"wooden_armor"}),"independent smith starting styles");
        Check(Bounded(e),"initial stock and wallets bounded");
        var snapshot=N(e,"earth_market");
        try{((IDictionary<string,int>)snapshot.Stock).Add("fake",99);Check(false,"snapshot writable");}catch(NotSupportedException){Check(true,"stock snapshot immutable");}
        var hero=new Dictionary<string,int>{{"realm_relic",1},{"seal_fragment",1}};
        int gold=200;long total=e.TotalNpcGold+gold;
        int original=N(e,"earth_market").Stock["wood"];
        int price=e.BuyPrice("earth_market",Kingdom.Earth,"wood");
        Check(price>0&&e.TryBuy("earth_market",Kingdom.Earth,"wood",1,hero,ref gold)&&hero["wood"]==1&&gold==200-price&&N(e,"earth_market").Stock["wood"]==original-1,"buy atomic actual wallet and stock");
        Check(e.TotalNpcGold+gold==total,"buyer transfers gold, not source");
        Check(e.SellPrice("earth_market",Kingdom.Earth,"wood")<price,"same-market purchase cannot mint gold");
        int bid=e.SellPrice("earth_market",Kingdom.Earth,"realm_relic");
        Check(bid>0&&e.TrySell("earth_market",Kingdom.Earth,"realm_relic",1,hero,ref gold)&&!hero.ContainsKey("realm_relic")&&N(e,"earth_market").PlayerStock["realm_relic"]==1,"player sale visible as real merchant item");
        int ask=e.BuyPrice("earth_market",Kingdom.Earth,"realm_relic");
        Check(ask>=bid*1.15&&ask<=Math.Ceiling(bid*1.30),"actual player lot resale markup");
        Check(e.TryBuy("earth_market",Kingdom.Earth,"realm_relic",1,hero,ref gold)&&hero["realm_relic"]==1&&!N(e,"earth_market").PlayerStock.ContainsKey("realm_relic")&&!N(e,"earth_market").Stock.ContainsKey("realm_relic"),"actual lot consumed on repurchase, no phantom stock");
        Check(e.TotalNpcGold+gold==total,"buy and resale conserve total gold");
        Check(!e.TrySell("earth_market",Kingdom.Earth,"seal_fragment",1,hero,ref gold)&&hero["seal_fragment"]==1,"story-bound item protected");
        Check(!e.TryBuy("earth_market",Kingdom.Sky,"wood",1,hero,ref gold)&&!e.TryBuy("missing",Kingdom.Earth,"wood",1,hero,ref gold)&&!e.TryBuy("earth_market",Kingdom.Earth,"wood",-1,hero,ref gold),"remote/invalid/negative blocked");
        int before=gold;
        hero["wood"]=99;
        Check(!e.TryBuy("earth_market",Kingdom.Earth,"wood",1,hero,ref gold)&&gold==before&&hero["wood"]==99,"capacity failure no mutation");
        Check(!RealmEconomy.TryGrantReward(hero,ref gold,new Dictionary<string,int>{{"wood",1},{"bread",1}},20)&&gold==before&&!hero.ContainsKey("bread"),"whole reward packet atomic");
        Check(RealmEconomy.TryGrantReward(hero,ref gold,new Dictionary<string,int>{{"bread",2}},10)&&hero["bread"]==2&&gold==before+10,"explicit caller reward only");
        Check(e.BuyPrice("earth_market",Kingdom.Earth,"wood",75)<e.BuyPrice("earth_market",Kingdom.Earth,"wood",0),"reputation discount");
        Check(e.BuyPrice("sky_market",Kingdom.Sky,"wood",0)>e.BuyPrice("earth_market",Kingdom.Earth,"wood",0),"import premium with scarcity");
        var c=Fresh();var npcGold=c.TotalNpcGold;
        c.Advance(60);
        Check(N(c,"amber_caravan").Stock.Values.Sum()>0&&N(c,"amber_caravan").Location==Kingdom.Earth,"caravan loads real stock");
        c.Advance(60);
        Check(N(c,"amber_caravan").Travelling&&N(c,"amber_caravan").TravelMinutes==180&&!c.NpcsAt(Kingdom.Earth).Any(n=>n.Id=="amber_caravan"),"caravan departs and can't trade remotely");
        c.Advance(180);
        Check(N(c,"amber_caravan").Location==Kingdom.Sky&&!N(c,"amber_caravan").Travelling,"caravan arrives physically at next realm");
        Check(c.TotalNpcGold==npcGold,"NPC internal transport and commerce preserve gold");
        var a=Fresh();var b=Fresh();a.Advance(1440);for(int i=0;i<24;i++)b.Advance(60);
        Check(Signature(a)==Signature(b),"bulk and hour ticks deterministic");
        var offline=Fresh();Check(offline.AdvanceOffline(60)==1&&offline.GameMinutes==60,"server-aligned one second per game minute");
        offline=Fresh();Check(offline.AdvanceOffline(999999999)==72&&offline.GameMinutes==4320&&offline.AdvanceOffline(-1)==0,"offline catchup hard capped to three game days");
        foreach(bool apprentice in new[]{false,true}){
            var legacy=Fresh().ExportState();legacy.Version=1;
            var master=legacy.Npcs.Single(n=>n.Id=="gurt");master.Stock=master.Stock.Where(x=>x.Item!="leather").ToArray();
            var market=legacy.Npcs.Single(n=>n.Id=="earth_market");market.Stock=market.Stock.Where(x=>x.Item!="leather").ToArray();
            if(apprentice){master.Experience=12;master.Observation=3;}
            var supply=RealmEconomy.RestoreState(legacy);
            Check(supply!=null&&supply.ExportState().Version==2,"supply v1 save migration");
            if(supply==null)continue;
            long coins=supply.TotalNpcGold;supply.Advance(60);var npc=N(supply,"gurt");
            Check(npc.SupplyMinutes==120&&npc.SupplyCount>=1&&npc.SupplyCount<=3&&npc.SupplySelf!=apprentice&&npc.Absent!=apprentice,"bounded local supply with worker availability");
            Check(supply.NpcsAt(Kingdom.Earth).Any(x=>x.Id=="gurt")==apprentice,"real NPC absence or available apprentice");
            var resumed=RealmEconomy.RestoreState(supply.ExportState());
            Check(resumed!=null&&N(resumed,"gurt").SupplyMinutes==npc.SupplyMinutes,"active run persisted");
            if(resumed!=null){resumed.Advance(120);Check(!N(resumed,"gurt").Absent&&N(resumed,"gurt").SupplyMinutes==0&&resumed.TotalNpcGold==coins,"return with bounded supply, conservation");}
        }
        var longRun=Fresh();long npcOnly=longRun.TotalNpcGold;
        for(int i=0;i<60;i++)longRun.Advance(1440);
        Check(longRun.TotalNpcGold==npcOnly&&Bounded(longRun),"sixty game days finite and gold conserved");
        foreach(var n in longRun.Npcs.Where(n=>n.Profession!=RealmProfession.Trader&&n.Profession!=RealmProfession.Caravan))
            Console.WriteLine(n.Id+" XP="+n.Experience+" skill="+n.Skill+" gold="+n.Gold+" known="+string.Join(",",n.KnownRecipes)+" research="+n.Research);
        Check(N(longRun,"gurt").KnownRecipes.Count>N(Fresh(),"gurt").KnownRecipes.Count,"Gurt independently discovers advanced recipes");
        Check(N(longRun,"krom").KnownRecipes.Contains("steel_ingot"),"Krom learns steel");
        Check(N(longRun,"ivor").KnownRecipes.Contains("shield")&&!N(longRun,"ivor").KnownRecipes.Contains("steel_ingot"),"Ivor wood speciality distinct");
        Check(new[]{"wing_lining","silk","scale_cape"}.All(id=>N(longRun,"marfa").KnownRecipes.Contains(id)),"Marfa discovers wing lining, silk and scale cape with trade supplies");
        Check(new[]{"deep_ointment","pearl_infusion","wing_balm"}.All(id=>N(longRun,"feofan").KnownRecipes.Contains(id)),"Feofan independently discovers all requested healing branches");
        Check(new[]{"ash_smoke","fantasy_venom","lens_formula"}.All(id=>N(longRun,"ksenia").KnownRecipes.Contains(id)),"Ksenia discovers fictional reagent and glass-lens methods");
        Check(N(longRun,"gurt").KnownRecipes.Contains("reinforced_armor")&&N(longRun,"gurt").KnownRecipes.Contains("shield"),"Gurt develops metal reinforcement and wood defense branches");
        Check(longRun.Npcs.Where(n=>n.Profession!=RealmProfession.Trader&&n.Profession!=RealmProfession.Caravan).All(n=>n.Skill>=2),"every artisan progresses beyond novice");
        var day=Fresh();var researchChanges=new Dictionary<string,int>();
        var previousResearch=day.Npcs.ToDictionary(n=>n.Id,n=>n.Research+":"+n.Insights+":"+string.Join(",",n.KnownRecipes));
        bool dailyBound=true;
        for(int hour=0;hour<24*7;hour++)
        {
            if(hour%24==0)researchChanges.Clear();
            day.Advance(60);
            foreach(var n in day.Npcs)
            {
                string after=n.Research+":"+n.Insights+":"+string.Join(",",n.KnownRecipes);
                if(after==previousResearch[n.Id])continue;
                researchChanges[n.Id]=(researchChanges.TryGetValue(n.Id,out int oldCount)?oldCount:0)+1;
                if(researchChanges[n.Id]>1)dailyBound=false;
                previousResearch[n.Id]=after;
            }
        }
        Check(dailyBound,"each craftsman performs at most one research event per 24 game hours");
        Check(N(longRun,"gurt").KnownRecipes.Any(r=>r=="reinforced_armor"||r=="shield"),"Gurt develops hardened/wooden protection");
        Check(longRun.Npcs.Where(n=>n.Profession!=RealmProfession.Trader&&n.Profession!=RealmProfession.Caravan).Count(n=>n.Experience>0)==16,"all 16 actual productive artisans");
        var save=longRun.ExportState();var restored=RealmEconomy.RestoreState(save);
        Check(restored!=null&&Signature(restored)==Signature(longRun),"complete bounded local state roundtrip");
        if(restored!=null){longRun.Advance(1440);restored.Advance(1440);Check(Signature(restored)==Signature(longRun),"restored next day deterministic");}
        var bad=longRun.ExportState();bad.Npcs[0].Stock[0].Count=999;Check(RealmEconomy.RestoreState(bad)==null,"invalid stock rejected");
        bad=longRun.ExportState();bad.Npcs[0].Gold=-1;Check(RealmEconomy.RestoreState(bad)==null,"invalid wallet rejected");
        bad=longRun.ExportState();bad.Npcs[1].Id=bad.Npcs[0].Id;Check(RealmEconomy.RestoreState(bad)==null,"duplicate NPC rejected");
        bad=longRun.ExportState();bad.Npcs.First(n=>n.Id=="gurt").Known=new[]{"steel_sword"};Check(RealmEconomy.RestoreState(bad)==null,"impossible role recipe rejected");
        var sale=Fresh();var bag=new Dictionary<string,int>{{"realm_relic",2}};int pGold=0;sale.TrySell("earth_market",Kingdom.Earth,"realm_relic",2,bag,ref pGold);
        restored=RealmEconomy.RestoreState(sale.ExportState());Check(restored!=null&&N(restored,"earth_market").PlayerStock["realm_relic"]==2&&restored.BuyPrice("earth_market",Kingdom.Earth,"realm_relic")==sale.BuyPrice("earth_market",Kingdom.Earth,"realm_relic"),"player resale metadata persists");
        bad=sale.ExportState();bad.Npcs.First(n=>n.Id=="earth_market").PlayerLots[0].Count=32;Check(RealmEconomy.RestoreState(bad)==null,"no forged lots larger than stock");
        var cap=Fresh();var many=new Dictionary<string,int>{{"realm_relic",40}};int capGold=0;
        Check(cap.TrySell("earth_market",Kingdom.Earth,"realm_relic",20,many,ref capGold),"first bulk sale");
        int capBefore=capGold;Check(!cap.TrySell("earth_market",Kingdom.Earth,"realm_relic",20,many,ref capGold)&&many["realm_relic"]==20&&capGold==capBefore,"NPC per-item cap blocks second bulk atomic");
        int tradeChecks=0;
        foreach(var npc in Fresh().Npcs.Where(n=>n.Profession==RealmProfession.Trader))
        {
            foreach(var pair in npc.Stock.Take(4))
            {
                var t=Fresh();var player=new Dictionary<string,int>();int coins=10000;
                int count=Math.Min(10,pair.Value);
                if(!t.TryBuy(npc.Id,npc.Location,pair.Key,count,player,ref coins,75))continue;
                bool sold=t.TrySell(npc.Id,npc.Location,pair.Key,count,player,ref coins);
                if(sold){Check(coins<=10000,"same-NPC bulk and max reputation never mint gold");tradeChecks++;}
            }
        }
        Check(tradeChecks>=10,"arbitrage test exercised multiple stores");
        // Actual character/campaign/player ledger integration in the same pure C# assembly.
        for(int r=0;r<4;r++)for(int classIndex=0;classIndex<7;classIndex++){
            var realm=(Kingdom)r;var cls=(RealmClass)classIndex;int bonus=RealmRules.Bonus(realm,cls);
            var heroRules=new RealmCharacter(realm,cls,new[]{bonus,0,0,0});
            Check(heroRules.InitialBonus==bonus&&heroRules.Strength+heroRules.Agility+heroRules.Intellect+heroRules.Awareness==22+bonus,"realm/class combination "+r+"/"+classIndex);
        }
        var campaign=new RealmCampaign();
        foreach(Kingdom k in Enum.GetValues(typeof(Kingdom))){
            Check(!campaign.Accept(k,false)&&campaign.Accept(k,true)&&!campaign.Recover(k,false)&&campaign.Recover(k,true)&&!campaign.Recover(k,true),"campaign gate exactly once "+k);
            Check(campaign.Discover(k,true)&&!campaign.Discover(k,true),"field evidence exactly once "+k);
        }
        Check(campaign.Parts==4&&campaign.SealComplete,"four-part seal completion");
        var progress=new DemoProgress();progress.Choose(new RealmCharacter(Kingdom.Earth,RealmClass.Warrior,new[]{10,0,0,0}));
        progress.Reward(0,100);var shop=Fresh();var merchant=N(shop,"earth_market");var firstItem=merchant.Stock.First(p=>RealmEconomy.Catalog[p.Key].Tradable).Key;
        int beforeGold=progress.Gold,expected=shop.QuoteBuy(merchant.Id,Kingdom.Earth,firstItem,1,0),beforeQty=progress.Inventory.TryGetValue(firstItem,out int num)?num:0;
        Check(progress.Buy(shop,merchant.Id,Kingdom.Earth,firstItem,1,0)&&progress.Gold==beforeGold-expected&&progress.Inventory[firstItem]==beforeQty+1,"single player ledger buy");
        Check(progress.Sell(shop,merchant.Id,Kingdom.Earth,firstItem,1)&&progress.Gold<=beforeGold,"player ledger resale without minting");
        progress.GrantMaterials(new Dictionary<string,int>{{"leather_armor",1}});
        Check(progress.ApplyItem("leather_armor")&&progress.EquipmentDefense>0&&!progress.Sell(shop,merchant.Id,Kingdom.Earth,"leather_armor",1),"equipped armor cannot be sold");
        Check(progress.ApplyItem("leather_armor")&&!progress.IsEquipped("leather_armor"),"equipment can be removed");
        var errands=new TownErrands();int citizens=0;
        for(int town=0;town<8;town++)for(int npc=0;npc<RealmTowns.Population(town);npc++){
            var resident=RealmTowns.Resident(town,npc);citizens++;
            Check(RealmEconomy.Catalog.ContainsKey(resident.Material),"town resource "+resident.Name);
            var supply=new Dictionary<string,int>{{resident.Material,resident.Amount}};
            Check(errands.Talk(town,npc,supply)==1&&errands.Talk(town,npc,supply)==2&&supply.Count==0&&errands.Talk(town,npc,supply)==4,"resident quest once "+resident.Name);
        }
        Check(citizens==52,"eight villages, 52 named resident quests");
        Check(RealmCombatRules.Vulnerability(Kingdom.Earth,DamageKind.Water)==1.30f&&RealmCombatRules.Vulnerability(Kingdom.Sky,DamageKind.Heavy)==1.30f&&RealmCombatRules.Vulnerability(Kingdom.Water,DamageKind.Fire)==1.30f&&RealmCombatRules.Vulnerability(Kingdom.Underground,DamageKind.Light)==1.30f,"four realm weaknesses");
        Check(RealmCombatRules.DodgeCost(15)<RealmCombatRules.DodgeCost(5)&&RealmCombatRules.DodgeDuration(15)>RealmCombatRules.DodgeDuration(5),"agility affects dodge");
        Check(RealmCombatRules.DeathXpLoss(0,100)==0&&RealmCombatRules.DeathXpLoss(5,100)==5,"death XP loss bounded");
        progress.Reward(40,0);Check(progress.ApplyDeath()==10&&progress.Xp==30,"death retains level and deducts XP");
        var fallen=progress.DropCorpse();Check(fallen.Count>0&&progress.Inventory.ContainsKey("leather_armor")&&progress.GrantMaterials(fallen),"corpse materials recover once through caller");
        Check(campaign.ChooseParty(SenateParty.ReturnEmperor)&&!campaign.ChooseParty(SenateParty.Victory),"Senate branch chooses once after four fragments");
        Console.WriteLine($"REALM ECONOMY {checks-failures}/{checks} passed ({failures} failed)");
        return failures==0?0:1;
    }
}
