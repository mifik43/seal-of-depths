using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace SealUnity
{
    // Bounded, deterministic, in-memory NPC economy. The owner of the actual
    // game/server controls clock and save lifetime. This class does not access
    // wall time, network, PlayerPrefs or files, and is not an online ledger.
    public enum RealmProfession { Smith, Tailor, Healer, Leatherworker, Carpenter, Jeweler, Alchemist, Weaponsmith, Baker, Mason, Shipwright, Glassblower, Trader, Caravan }
    public enum RealmPersonality { Curious, Stubborn, Greedy, Cautious }
    public sealed class RealmMarketItem
    {
        public string Id {get;}
        public string Name {get;}
        public string Category {get;}
        public bool Tradable=>Category!="quest";
        public int BasePrice {get;}
        public Kingdom Native {get;}
        public int Attack {get;}
        public int Defense {get;}
        public int Healing {get;}
        internal RealmMarketItem(string id,string name,string category,int price,Kingdom native,int attack=0,int defense=0,int healing=0)
        { Id=id;Name=name;Category=category;BasePrice=price;Native=native;Attack=attack;Defense=defense;Healing=healing; }
    }
    public sealed class RealmMarketRecipe
    {
        public string Id {get;}
        public string Output {get;}
        public RealmProfession Profession {get;}
        public string Track {get;}
        public int Skill {get;}
        public int Count {get;}
        public int Experience {get;}
        public string Prerequisite {get;}
        public IReadOnlyDictionary<string,int> Need {get;}
        internal RealmMarketRecipe(string id,string output,RealmProfession role,string track,int skill,int count,int xp,string prerequisite,Dictionary<string,int> need)
        { Id=id;Output=output;Profession=role;Track=track;Skill=skill;Count=count;Experience=xp;Prerequisite=prerequisite;Need=new ReadOnlyDictionary<string,int>(need); }
    }
    public sealed class RealmEconomyNpc
    {
        public string Id {get;}
        public string LegacyName {get;}
        public string Name=>RealmSkyNpcR2.MarketDisplay(Id,LegacyName,RealmSkyNpcR2.Active);
        public RealmProfession Profession {get;}
        public string Specialty {get;}
        public RealmPersonality Personality {get;}
        public Kingdom Home {get;}
        public Kingdom Location {get;}
        public Kingdom Destination {get;}
        public int TravelMinutes {get;}
        public bool Travelling => TravelMinutes>0;
        public string SupplyItem {get;}
        public int SupplyMinutes {get;}
        public int SupplyCount {get;}
        public bool SupplySelf {get;}
        public bool Absent=>Travelling||(SupplySelf&&SupplyMinutes>0);
        public string SupplyStatus=>SupplyMinutes<=0?string.Empty:
            (SupplySelf?"Мастер ушёл за сырьём":"Подмастерье отправлен за сырьём")+": "+RealmEconomy.Catalog[SupplyItem].Name+
            " ×"+SupplyCount+" · возвращение примерно через "+SupplyMinutes+" игр. мин.";
        public int Gold {get;}
        public int Experience {get;}
        public int Skill => Math.Min(10,1+Experience/12);
        public string Research {get;}
        public int Insights {get;}
        public int Observation {get;}
        public IReadOnlyDictionary<string,int> Stock {get;}
        public IReadOnlyDictionary<string,int> PlayerStock {get;}
        public IReadOnlyList<string> KnownRecipes {get;}
        public IReadOnlyList<string> Journal {get;}
        public string LastEvent {get;}
        internal RealmEconomyNpc(string id,string name,RealmProfession role,string specialty,RealmPersonality personality,Kingdom home,Kingdom location,Kingdom destination,int travel,int gold,int xp,string research,int insights,int observation,Dictionary<string,int> stock,Dictionary<string,int> playerStock,string[] recipes,string[] journal,string supplyItem,int supplyMinutes,int supplyCount,bool supplySelf)
        {
            Id=id;LegacyName=name;Profession=role;Specialty=specialty;Personality=personality;Home=home;Location=location;Destination=destination;TravelMinutes=travel;
            Gold=gold;Experience=xp;Research=research;Insights=insights;Observation=observation;SupplyItem=supplyItem;SupplyMinutes=supplyMinutes;SupplyCount=supplyCount;SupplySelf=supplySelf;
            Stock=new ReadOnlyDictionary<string,int>(stock);PlayerStock=new ReadOnlyDictionary<string,int>(playerStock);
            KnownRecipes=Array.AsReadOnly(recipes);Journal=Array.AsReadOnly(journal);LastEvent=journal.Length==0?string.Empty:journal[journal.Length-1];
        }
    }

    // Local preview DTOs, deliberately arrays/public fields for Unity's
    // JsonUtility. No credentials, authoritative balance or server import.
    [Serializable] public sealed class RealmEconomySave
    {
        public int Version=2;
        public long Ticks;
        public int Remainder;
        public RealmEconomyNpcSave[] Npcs;
    }
    [Serializable] public sealed class RealmEconomyCount
    {
        public string Item;
        public int Count;
    }
    [Serializable] public sealed class RealmEconomyLotSave
    {
        public string Item;
        public int Count,Paid,Ask;
    }
    [Serializable] public sealed class RealmEconomyNpcSave
    {
        public string Id,Research;
        public Kingdom Location,Destination;
        public int Gold,Experience,Insight,Observation,TravelMinutes;
        public bool DockTrade;
        public string SupplyItem;
        public int SupplyMinutes,SupplyCount;
        public bool SupplySelf;
        public long LastSupplyDay=-1;
        public RealmEconomyCount[] Stock;
        public RealmEconomyLotSave[] PlayerLots;
        public string[] Known,Journal;
    }

    public sealed class RealmEconomy
    {
        public const int TickMinutes=60, OfflineCapMinutes=4320, ActiveCapMinutes=1440;
        public const int MaxNpcPerItem=32, MaxNpcItems=240, MaxHeroPerItem=99, MaxGold=1000000, MaxTradeCount=20;
        public const int InsightIntervalHours=24;
        private sealed class ResaleLot
        {
            public int Count, Paid, Ask;
            public ResaleLot(int count,int paid,int ask){Count=count;Paid=paid;Ask=ask;}
        }
        private sealed class Npc
        {
            public string Id,Name,Specialty,Research="";
            public RealmProfession Role;
            public RealmPersonality Personality;
            public Kingdom Home,Location,Destination;
            public int Gold,Experience,Insight,Observation,TravelMinutes,Index;
            public bool DockTrade=true;
            public string SupplyItem="";
            public int SupplyMinutes,SupplyCount;
            public bool SupplySelf;
            public long LastSupplyDay=-1;
            public bool Absent=>TravelMinutes>0||(SupplySelf&&SupplyMinutes>0);
            public readonly Dictionary<string,int> Stock=new Dictionary<string,int>(StringComparer.Ordinal);
            public readonly Dictionary<string,List<ResaleLot>> PlayerLots=new Dictionary<string,List<ResaleLot>>(StringComparer.Ordinal);
            public readonly HashSet<string> Known=new HashSet<string>(StringComparer.Ordinal);
            public readonly List<string> Journal=new List<string>();
            public int Skill=>Math.Min(10,1+Experience/12);
            public int Quantity(string item)=>Stock.TryGetValue(item,out int n)?n:0;
        }
        private static readonly IReadOnlyDictionary<string,RealmMarketItem> items=BuildCatalog();
        private static readonly IReadOnlyList<RealmMarketRecipe> recipes=BuildRecipes();
        private static readonly Dictionary<string,RealmMarketRecipe> recipeById=recipes.ToDictionary(r=>r.Id,StringComparer.Ordinal);
        private static readonly Dictionary<Kingdom,string[]> renewable=new Dictionary<Kingdom,string[]>
        {
            {Kingdom.Earth,new[]{"wood","leather","grain","stone","herbs","resin","cloth"}},
            {Kingdom.Sky,new[]{"feathers","cloth","web","herbs","crystal"}},
            {Kingdom.Water,new[]{"salt","pearl","scales","sand","herbs","wood"}},
            {Kingdom.Underground,new[]{"iron_ore","charcoal","stone","crystal","ash"}}
        };
        private static readonly Kingdom[] route={Kingdom.Earth,Kingdom.Sky,Kingdom.Water,Kingdom.Underground};
        private readonly List<Npc> npcs=new List<Npc>();
        private readonly Dictionary<string,Npc> byId=new Dictionary<string,Npc>(StringComparer.Ordinal);
        private readonly Dictionary<Kingdom,Npc> traders=new Dictionary<Kingdom,Npc>();
        private long ticks;
        private int remainder;
        public long GameMinutes=>ticks*TickMinutes+remainder;
        public long TotalNpcGold=>npcs.Sum(n=>(long)n.Gold);
        public static IReadOnlyDictionary<string,RealmMarketItem> Catalog=>items;
        public static IReadOnlyList<RealmMarketRecipe> Recipes=>recipes;
        public IReadOnlyList<RealmEconomyNpc> Npcs=>Array.AsReadOnly(npcs.Select(View).ToArray());
        public IReadOnlyList<RealmEconomyNpc> NpcsAt(Kingdom place)=>Array.AsReadOnly(npcs.Where(n=>n.Location==place&&!n.Absent).Select(View).ToArray());
        public RealmEconomyNpc GetNpc(string id)=>id!=null&&byId.TryGetValue(id,out Npc n)?View(n):null;

        public RealmEconomy()
        {
            Market("earth_market","Купец Савелий",Kingdom.Earth,RealmPersonality.Greedy);
            Market("sky_market","Торговка Заря",Kingdom.Sky,RealmPersonality.Curious);
            Market("water_market","Купец Нерей",Kingdom.Water,RealmPersonality.Cautious);
            Market("deep_market","Купчиха Бруна",Kingdom.Underground,RealmPersonality.Stubborn);
            Artisan("gurt","Гурт · кузнец Златовенца",Kingdom.Earth,RealmProfession.Smith,"frontier",RealmPersonality.Curious,"leather_armor");
            Artisan("krom","Кром · кузнец глубин",Kingdom.Underground,RealmProfession.Smith,"steel",RealmPersonality.Stubborn,"iron_ingot");
            Artisan("ivor","Ивор · мастер древесной брони",Kingdom.Earth,RealmProfession.Smith,"wood",RealmPersonality.Cautious,"wooden_armor");
            Artisan("marfa","Марфа · портниха",Kingdom.Earth,RealmProfession.Tailor,"cloth",RealmPersonality.Curious,"linen_clothing");
            Artisan("lyra","Лира · вышивальщица",Kingdom.Sky,RealmProfession.Tailor,"wing",RealmPersonality.Cautious,"linen_clothing");
            Artisan("feofan","Отец Феофан · лекарь",Kingdom.Sky,RealmProfession.Healer,"restoration",RealmPersonality.Cautious,"healing_potion");
            Artisan("nahara","Нахара · травница",Kingdom.Water,RealmProfession.Healer,"water",RealmPersonality.Curious,"healing_potion");
            Artisan("ruta","Рута · кожевница",Kingdom.Earth,RealmProfession.Leatherworker,"hide",RealmPersonality.Stubborn,"leather_strips");
            Artisan("yaromir","Яромир · плотник",Kingdom.Earth,RealmProfession.Carpenter,"wood",RealmPersonality.Cautious,"plank");
            Artisan("selena","Селена · ювелир",Kingdom.Sky,RealmProfession.Jeweler,"gem",RealmPersonality.Greedy,"ring");
            Artisan("ksenia","Ксения · алхимик",Kingdom.Water,RealmProfession.Alchemist,"tide",RealmPersonality.Curious,"salt_tincture");
            Artisan("borin","Борин · оружейник",Kingdom.Underground,RealmProfession.Weaponsmith,"steel",RealmPersonality.Stubborn,"sword");
            Artisan("marta","Марта · пекарь",Kingdom.Earth,RealmProfession.Baker,"grain",RealmPersonality.Cautious,"bread");
            Artisan("taron","Тарон · каменщик",Kingdom.Underground,RealmProfession.Mason,"stone",RealmPersonality.Cautious,"brick");
            Artisan("neva","Нева · корабел",Kingdom.Water,RealmProfession.Shipwright,"tide",RealmPersonality.Greedy,"ship_plank");
            Artisan("vesta","Веста · стеклодув",Kingdom.Water,RealmProfession.Glassblower,"glass",RealmPersonality.Curious,"glass");
            Caravan("amber_caravan","Янтарный караван",Kingdom.Earth);
            Caravan("pearl_caravan","Жемчужный караван",Kingdom.Water);
        }

        // Clock advances only by caller-supplied time: 1 real second =
        // 1 game minute, shared with the server tick. Offline caller must
        // supply a trusted elapsed interval once, not retry an old timestamp.
        // Clamped time is discarded rather than banked as future free work.
        public int Advance(int gameMinutes)=>AdvanceBounded(Math.Max(0,Math.Min(ActiveCapMinutes,gameMinutes)));
        public int AdvanceOffline(long elapsedSeconds)=>AdvanceBounded((int)Math.Max(0L,Math.Min((long)OfflineCapMinutes,elapsedSeconds)));
        private int AdvanceBounded(int minutes)
        {
            int steps=(remainder+minutes)/TickMinutes;
            remainder=(remainder+minutes)%TickMinutes;
            for(int i=0;i<steps;i++){ticks++;Tick();}
            return steps;
        }

        public RealmEconomySave ExportState()
        {
            return new RealmEconomySave{
                Ticks=ticks,Remainder=remainder,Npcs=npcs.Select(n=>new RealmEconomyNpcSave{
                    Id=n.Id,Research=n.Research,Location=n.Location,Destination=n.Destination,Gold=n.Gold,Experience=n.Experience,
                    Insight=n.Insight,Observation=n.Observation,TravelMinutes=n.TravelMinutes,DockTrade=n.DockTrade,SupplyItem=n.SupplyItem,SupplyMinutes=n.SupplyMinutes,SupplyCount=n.SupplyCount,SupplySelf=n.SupplySelf,LastSupplyDay=n.LastSupplyDay,
                    Stock=n.Stock.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new RealmEconomyCount{Item=p.Key,Count=p.Value}).ToArray(),
                    PlayerLots=n.PlayerLots.OrderBy(p=>p.Key,StringComparer.Ordinal).SelectMany(p=>p.Value.Select(l=>new RealmEconomyLotSave{Item=p.Key,Count=l.Count,Paid=l.Paid,Ask=l.Ask})).ToArray(),
                    Known=n.Known.OrderBy(id=>id,StringComparer.Ordinal).ToArray(),Journal=n.Journal.ToArray()
                }).ToArray()
            };
        }
        // Validate into a fresh object; a malformed local preview cannot
        // overwrite a live economy. The actual online market MUST NOT call
        // this method on a client-supplied snapshot.
        public static RealmEconomy RestoreState(RealmEconomySave save)
        {
            if(save==null||(save.Version!=1&&save.Version!=2)||save.Ticks<0||save.Ticks>1000000000||save.Remainder<0||save.Remainder>=TickMinutes||save.Npcs==null)return null;
            var economy=new RealmEconomy();
            if(save.Npcs.Length!=economy.npcs.Count)return null;
            var encountered=new HashSet<string>(StringComparer.Ordinal);
            foreach(RealmEconomyNpcSave data in save.Npcs)
            {
                if(data==null||data.Id==null||!encountered.Add(data.Id)||!economy.byId.TryGetValue(data.Id,out Npc n)||
                    data.Gold<0||data.Gold>MaxGold||data.Experience<0||data.Experience>108||data.Observation<0||data.Observation>12||
                    data.Observation>data.Experience||data.Insight<0||data.Insight>4||data.Research==null||
                    !Enum.IsDefined(typeof(Kingdom),data.Location)||!Enum.IsDefined(typeof(Kingdom),data.Destination)||
                    data.TravelMinutes<0||data.TravelMinutes>180||data.TravelMinutes%TickMinutes!=0||
                    data.Stock==null||data.Stock.Length>items.Count||data.PlayerLots==null||data.PlayerLots.Length>MaxNpcItems||
                    data.Known==null||data.Known.Length>recipes.Count||data.Journal==null||data.Journal.Length>18)return null;
                bool travelling=data.TravelMinutes>0;
                if(n.Role!=RealmProfession.Caravan)
                {
                    if(data.Location!=n.Home||data.Destination!=n.Home||travelling)return null;
                }
                else if(travelling&&data.Destination!=NextRealm(n,data.Location))return null;
                n.Gold=data.Gold;n.Experience=data.Experience;n.Observation=data.Observation;n.Location=data.Location;n.Destination=data.Destination;
                n.TravelMinutes=data.TravelMinutes;n.DockTrade=data.DockTrade;
                var required=new HashSet<string>(n.Known,StringComparer.Ordinal);
                n.Known.Clear();
                foreach(string id in data.Known)
                {
                    if(id==null||!recipeById.TryGetValue(id,out RealmMarketRecipe r)||r.Profession!=n.Role||r.Skill>n.Skill||!Matches(n,r)||!n.Known.Add(id))return null;
                }
                if(!required.IsSubsetOf(n.Known)||n.Known.Any(id=>!string.IsNullOrEmpty(recipeById[id].Prerequisite)&&!n.Known.Contains(recipeById[id].Prerequisite)))return null;
                if(!IsArtisan(n)&&(n.Known.Count!=0||data.Experience!=0||data.Observation!=0||data.Research.Length!=0||data.Insight!=0))return null;
                if(data.Research.Length==0)
                {
                    if(data.Insight!=0)return null;
                }
                else
                {
                    if(!recipeById.TryGetValue(data.Research,out RealmMarketRecipe r)||r.Profession!=n.Role||r.Skill>n.Skill||!Matches(n,r)||n.Known.Contains(r.Id)||
                        (!string.IsNullOrEmpty(r.Prerequisite)&&!n.Known.Contains(r.Prerequisite))||data.Insight<=0||
                        data.Insight>=(n.Personality==RealmPersonality.Stubborn?5:4))return null;
                }
                n.Research=data.Research;n.Insight=data.Insight;
                if(save.Version==2){
                    if(data.LastSupplyDay< -1||data.LastSupplyDay>save.Ticks/24)return null;
                    if(data.SupplyMinutes<0||data.SupplyMinutes>180||data.SupplyMinutes%TickMinutes!=0)return null;
                    if(data.SupplyMinutes==0){
                        if(!string.IsNullOrEmpty(data.SupplyItem)||data.SupplyCount!=0||data.SupplySelf)return null;
                    }else{
                        if(!IsArtisan(n)||data.LastSupplyDay<0||save.Ticks/24-data.LastSupplyDay>1||
                            data.SupplyCount<1||data.SupplyCount>3||data.SupplySelf!=(n.Skill<2)||
                            !Tradable(data.SupplyItem)||!CanSource(n,data.SupplyItem)||
                            !recipes.Any(r=>r.Profession==n.Role&&Matches(n,r)&&r.Skill<=n.Skill&&r.Need.ContainsKey(data.SupplyItem)))return null;
                    }
                    if(!IsArtisan(n)&&data.LastSupplyDay!=-1)return null;
                    n.LastSupplyDay=data.LastSupplyDay;n.SupplyItem=data.SupplyItem??"";n.SupplyMinutes=data.SupplyMinutes;n.SupplyCount=data.SupplyCount;n.SupplySelf=data.SupplySelf;
                }

                n.Stock.Clear();n.PlayerLots.Clear();
                foreach(RealmEconomyCount entry in data.Stock)
                {
                    if(entry==null||!Tradable(entry.Item)||entry.Count<1||entry.Count>MaxNpcPerItem||n.Stock.ContainsKey(entry.Item)||!CanAdd(n,entry.Item,entry.Count))return null;
                    Add(n,entry.Item,entry.Count);
                }
                int markup=n.Personality==RealmPersonality.Greedy?130:n.Personality==RealmPersonality.Curious?120:125;
                foreach(RealmEconomyLotSave lot in data.PlayerLots)
                {
                    if(lot==null||!Tradable(lot.Item)||lot.Count<1||lot.Count>MaxNpcPerItem||lot.Paid<1||lot.Paid>Ceil(items[lot.Item].BasePrice*140,100)||
                        lot.Ask!=Ceil(lot.Paid*markup,100))return null;
                    if(!n.PlayerLots.TryGetValue(lot.Item,out List<ResaleLot> lots))n.PlayerLots[lot.Item]=lots=new List<ResaleLot>();
                    if(lots.Sum(l=>l.Count)>n.Quantity(lot.Item)-lot.Count)return null;
                    lots.Add(new ResaleLot(lot.Count,lot.Paid,lot.Ask));
                }
                n.Journal.Clear();
                foreach(string line in data.Journal){if(line==null||line.Length>240)return null;n.Journal.Add(line);}
            }
            economy.ticks=save.Ticks;economy.remainder=save.Remainder;
            return economy;
        }

        // Unit quotes return 0 when unavailable. QuoteBuy handles mixed
        // FIFO player-sold lots with different integer acquisition prices.
        // Reputation 25/50/75 gives 5/10/15% discounts, bounded by resale
        // cost floor. The actual game must pass its ONE wallet and inventory.
        public int BuyPrice(string npc,Kingdom at,string item,int reputation=0)=>QuoteBuy(npc,at,item,1,reputation);
        public int SellPrice(string npc,Kingdom at,string item)
        {
            if(!Local(npc,at,out Npc n)||!Tradable(item)||!CanAdd(n,item,1))return 0;
            int price=Bid(n,item);
            return n.Gold>=price?price:0;
        }
        public int QuoteBuy(string npc,Kingdom at,string item,int count,int reputation=0)
        {
            if(!Local(npc,at,out Npc n)||!ValidCount(count)||!Tradable(item)||n.Quantity(item)<count)return 0;
            return PurchaseQuote(n,item,count,reputation);
        }
        public int QuoteSell(string npc,Kingdom at,string item,int count)
        {
            if(!Local(npc,at,out Npc n)||!ValidCount(count)||!Tradable(item)||!CanAdd(n,item,count))return 0;
            int total=Bid(n,item)*count;
            return n.Gold>=total?total:0;
        }
        public bool TryBuy(string npc,Kingdom at,string item,int count,Dictionary<string,int> heroInventory,ref int heroGold,int reputation=0)
        {
            if(!ValidHero(heroInventory,heroGold)||!Local(npc,at,out Npc n)||!ValidCount(count)||!Tradable(item)||n.Quantity(item)<count)return false;
            int held=heroInventory.TryGetValue(item,out int h)?h:0;
            int price=PurchaseQuote(n,item,count,reputation);
            if(price<=0||heroGold<price||held>MaxHeroPerItem-count||n.Gold>MaxGold-price)return false;
            Remove(n,item,count);
            n.Gold+=price;heroGold-=price;heroInventory[item]=held+count;
            Note(n,"Продано путнику: "+items[item].Name+" ×"+count);
            return true;
        }
        public bool TrySell(string npc,Kingdom at,string item,int count,Dictionary<string,int> heroInventory,ref int heroGold)
        {
            if(!ValidHero(heroInventory,heroGold)||!Local(npc,at,out Npc n)||!ValidCount(count)||!Tradable(item)||!heroInventory.TryGetValue(item,out int held)||held<count||!CanAdd(n,item,count))return false;
            int unit=Bid(n,item),price=unit*count;
            if(price<=0||n.Gold<price||heroGold>MaxGold-price)return false;
            int markup=n.Personality==RealmPersonality.Greedy?130:n.Personality==RealmPersonality.Curious?120:125;
            int ask=Ceil(unit*markup,100);
            Add(n,item,count);
            if(!n.PlayerLots.TryGetValue(item,out List<ResaleLot> lots))n.PlayerLots[item]=lots=new List<ResaleLot>();
            if(lots.Count>0&&lots[lots.Count-1].Paid==unit&&lots[lots.Count-1].Ask==ask)lots[lots.Count-1].Count+=count;
            else lots.Add(new ResaleLot(count,unit,ask));
            n.Gold-=price;heroGold+=price;
            if(held==count)heroInventory.Remove(item);else heroInventory[item]=held-count;
            Note(n,"Выкуплено у путника: "+items[item].Name+" ×"+count+"; выставлено в продаже");
            return true;
        }
        // External gameplay rewards (quest/dungeon/relic) only enter by an
        // explicitly verified caller; no XP/gold/item is granted by the NPC tick.
        // This helper validates the whole reward packet before mutating.
        public static bool TryGrantReward(Dictionary<string,int> heroInventory,ref int heroGold,IReadOnlyDictionary<string,int> reward,int gold)
        {
            if(!ValidHero(heroInventory,heroGold)||reward==null||gold<0||gold>MaxGold-heroGold||reward.Count>items.Count)return false;
            foreach(var pair in reward)
            {
                if(!items.ContainsKey(pair.Key??"")||pair.Value<=0||pair.Value>MaxHeroPerItem)return false;
                int held=heroInventory.TryGetValue(pair.Key,out int n)?n:0;
                if(held>MaxHeroPerItem-pair.Value)return false;
            }
            foreach(var pair in reward)heroInventory[pair.Key]=(heroInventory.TryGetValue(pair.Key,out int n)?n:0)+pair.Value;
            heroGold+=gold;
            return true;
        }

        private void Tick()
        {
            // Fixed order: renewable local supply, one finite job per artisan,
            // local wholesale, then caravan progress. No real-time RNG.
            foreach(Kingdom k in route)
            {
                Npc vendor=traders[k];
                foreach(string item in renewable[k])if(vendor.Quantity(item)<12&&CanAdd(vendor,item,1))Add(vendor,item,1);
                // Real bounded consumption/maintenance replenishes demand
                // without creating coin or stock. City supplies leave the
                // shop's inventory; no phantom purchase is booked.
                if(ticks%24==0)
                    foreach(string item in new[]{"bread","healing_potion","brick","plank","ship_plank","glass","nails","linen_clothing","leather_armor"})
                        if(vendor.Quantity(item)>2)Remove(vendor,item,1);
            }
            foreach(Npc n in npcs)if(IsArtisan(n)){FinishSupply(n);if(!n.Absent)Work(n);}
            foreach(Npc n in npcs)if(IsArtisan(n)&&!n.Absent)BuyWorkshopStock(n);
            foreach(Npc n in npcs)if(n.Role==RealmProfession.Caravan)CaravanTick(n);
        }
        private static bool IsArtisan(Npc n)=>n.Role!=RealmProfession.Trader&&n.Role!=RealmProfession.Caravan;
        private void Work(Npc n)
        {
            Npc market=traders[n.Location];
            // Individual insights are attempted at most once per game day.
            // Offset by person so a town doesn't perform all experiments at midnight.
            if(ticks%InsightIntervalHours==n.Index%InsightIntervalHours)
            {
                var candidates=recipes.Where(r=>r.Profession==n.Role&&!n.Known.Contains(r.Id)&&r.Skill<=n.Skill&&
                    (string.IsNullOrEmpty(r.Prerequisite)||n.Known.Contains(r.Prerequisite))&&Matches(n,r)).ToList();
                RealmMarketRecipe chosen=candidates.FirstOrDefault(r=>r.Id==n.Research)??candidates.OrderByDescending(r=>ResearchScore(n,market,r)).ThenBy(r=>r.Id,StringComparer.Ordinal).FirstOrDefault();
                if(chosen!=null)
                {
                    Procure(n,market,chosen);
                    bool unmet=market.Quantity(chosen.Output)<3;
                    bool rumor=market.Quantity(chosen.Output)>0||chosen.Need.Keys.Any(id=>items[id].Native!=n.Location&&market.Quantity(id)>0);
                    if(HasInputs(n,chosen)&&(n.Observation>0||rumor)&&(unmet||rumor))
                    {
                        if(n.Research!=chosen.Id){n.Research=chosen.Id;n.Insight=0;}
                        string sample=chosen.Need.Keys.OrderBy(id=>id,StringComparer.Ordinal).First();
                        Remove(n,sample,1);
                        int insight=1+(n.Personality==RealmPersonality.Curious?1:0)+(unmet&&n.Observation>0?1:0)+(rumor?1:0);
                        // Stubborn specialists require more experiments; demand
                        // and imported-goods rumors matter only when a sample can be consumed.
                        n.Insight+=Math.Min(3,insight);
                        int target=n.Personality==RealmPersonality.Stubborn?5:4;
                        if(n.Insight>=target)
                        {
                            n.Known.Add(chosen.Id);n.Research="";n.Insight=0;
                            Note(n,"Открытие: "+items[chosen.Output].Name+(rumor?" · по привозным образцам":unmet?" · спрос жителей":" · опыт ремесла"));
                        }
                        else Note(n,"Опыт: "+items[chosen.Output].Name+" ("+n.Insight+"/"+target+") · образец израсходован");
                        return;
                    }
                    else {Note(n,"Ищу материалы для открытия: "+items[chosen.Output].Name);if(!HasInputs(n,chosen)){RequestSupply(n,market,chosen);if(n.Absent)return;}}
                }
            }
            // Prefer a product with actual demand; stable rotating tiebreaker
            // prevents one starter recipe from starving the other specialties.
            var known=recipes.Where(r=>n.Known.Contains(r.Id)&&n.Quantity(r.Output)<6&&CanAdd(n,r.Output,r.Count)).ToArray();
            if(known.Length==0)return;
            int offset=(int)((ticks+n.Index)%known.Length);
            var order=known.Select((r,i)=>new{r,i}).OrderBy(v=>market.Quantity(v.r.Output)).ThenBy(v=>(v.i-offset+known.Length)%known.Length);
            foreach(var entry in order)
            {
                RealmMarketRecipe r=entry.r;
                Procure(n,market,r);
                if(!HasInputs(n,r)){RequestSupply(n,market,r);if(n.Absent)return;continue;}
                if(!CanAdd(n,r.Output,r.Count))continue;
                foreach(var pair in r.Need)Remove(n,pair.Key,pair.Value);
                Add(n,r.Output,r.Count);
                int old=n.Skill;n.Experience=Math.Min(108,n.Experience+r.Experience);
                n.Observation=Math.Min(12,n.Observation+1);
                Note(n,"Изготовлено: "+items[r.Output].Name+" ×"+r.Count+(n.Skill>old?" · навык "+n.Skill+"/10":""));
                break;
            }
        }
        private static bool Matches(Npc n,RealmMarketRecipe r)=>r.Track=="all"||r.Track==n.Specialty||
            n.Role==RealmProfession.Smith&&n.Specialty=="frontier"&&(r.Track=="wood"||r.Track=="steel")||
            n.Role==RealmProfession.Tailor&&n.Specialty=="cloth"&&r.Track=="wing"||
            n.Role==RealmProfession.Healer&&n.Specialty=="restoration"&&r.Track=="water";
        private static int ResearchScore(Npc n,Npc market,RealmMarketRecipe r)=>(r.Track==n.Specialty?5:0)+(market.Quantity(r.Output)<3?3:0)+r.Need.Keys.Count(id=>n.Quantity(id)>=r.Need[id])+(n.Personality==RealmPersonality.Greedy?items[r.Output].BasePrice/10:0);
        private static bool HasInputs(Npc n,RealmMarketRecipe r)=>r.Need.All(pair=>n.Quantity(pair.Key)>=pair.Value);
        private void Procure(Npc n,Npc market,RealmMarketRecipe r)
        {
            foreach(var pair in r.Need)
            {
                int need=pair.Value-n.Quantity(pair.Key);
                if(need<=0)continue;
                Transfer(market,n,pair.Key,Math.Min(need,market.Quantity(pair.Key)));
            }
        }

        // Renewable field supplies are raw local resources, not manufactured
        // intermediates. Foreign inputs are transported from real vendor stock.
        private static bool Gatherable(Npc n,string item)=>item!="cloth"&&renewable[n.Home].Contains(item);
        private static bool CanSource(Npc n,string item)=>Gatherable(n,item)||items[item].Native!=n.Home;
        private void RequestSupply(Npc n,Npc local,RealmMarketRecipe r)
        {
            long day=ticks/24;
            if(n.SupplyMinutes>0||n.LastSupplyDay==day)return;
            foreach(var pair in r.Need.OrderBy(p=>p.Key,StringComparer.Ordinal)){
                int missing=pair.Value-n.Quantity(pair.Key);
                if(missing<=0||!CanSource(n,pair.Key))continue;
                int count=Math.Min(3,missing);
                bool gather=Gatherable(n,pair.Key);
                int fee=gather?2:4;
                Npc source=traders[items[pair.Key].Native];
                if(!CanAdd(n,pair.Key,count)||local.Gold>MaxGold-fee||n.Gold<fee)continue;
                // Don't dispatch a remote wagon to an empty supplier or
                // promise a purchase its master cannot finance.
                if(!gather&&(source.Quantity(pair.Key)<count||n.Gold<fee+Wholesale(source,pair.Key)*count))continue;
                n.Gold-=fee;local.Gold+=fee; // actual supplies/transport fee, no coin minted
                n.SupplyItem=pair.Key;n.SupplyCount=count;n.SupplyMinutes=gather?120:180;n.SupplySelf=n.Skill<2;n.LastSupplyDay=day;
                Note(n,(n.SupplySelf?"Ушёл за сырьём: ":"Подмастерье в пути: ")+items[pair.Key].Name+" ×"+count);
                return;
            }
        }
        private void FinishSupply(Npc n)
        {
            if(n.SupplyMinutes<=0)return;
            n.SupplyMinutes-=TickMinutes;
            if(n.SupplyMinutes>0)return;
            string item=n.SupplyItem;int count=n.SupplyCount;bool self=n.SupplySelf;
            n.SupplyItem="";n.SupplyCount=0;n.SupplySelf=false;
            bool gather=Gatherable(n,item);
            int delivered=0;
            if(gather){
                // One paid trip/day/artisan, 1–3 units, storage bounded.
                // This is a separate finite off-screen field harvest, not
                // a duplicate of stock already present in the town vendor.
                if(CanAdd(n,item,count)){Add(n,item,count);delivered=count;}
            }else{
                Npc supplier=traders[items[item].Native];
                count=Math.Min(count,supplier.Quantity(item));
                if(count>0&&Transfer(supplier,n,item,count))delivered=count;
            }
            Note(n,(self?"Мастер вернулся":"Подмастерье вернулся")+(delivered>0?": "+items[item].Name+" ×"+delivered:" без припасов: нет запаса, средств или места"));
        }
        private void BuyWorkshopStock(Npc n)
        {
            Npc market=traders[n.Location];
            foreach(string item in n.Known.Select(id=>recipeById[id].Output).Distinct(StringComparer.Ordinal).OrderBy(id=>id,StringComparer.Ordinal))
            {
                // Keep output that may be used for future upgrades in the shop.
                int reserve=recipes.Any(r=>r.Profession==n.Role&&Matches(n,r)&&r.Need.ContainsKey(item))?2:1;
                if(n.Quantity(item)<=reserve||market.Quantity(item)>=6)continue;
                if(Transfer(n,market,item,Math.Min(2,n.Quantity(item)-reserve)))break;
            }
        }
        private void CaravanTick(Npc caravan)
        {
            if(caravan.TravelMinutes>0)
            {
                caravan.TravelMinutes=Math.Max(0,caravan.TravelMinutes-TickMinutes);
                if(caravan.TravelMinutes==0)
                {
                    caravan.Location=caravan.Destination;
                    caravan.DockTrade=true;
                    Note(caravan,"Прибытие: "+RealmRules.Capital(caravan.Location));
                }
                else return;
            }
            if(caravan.DockTrade)
            {
                Npc local=traders[caravan.Location];
                // Real unload first. Imported supplies circulate only when
                // the destination merchant can pay and has actual capacity.
                foreach(string item in caravan.Stock.Keys.OrderByDescending(id=>Demand(caravan.Location,id)).ThenBy(id=>local.Quantity(id)).ThenBy(id=>id,StringComparer.Ordinal).ToArray())
                {
                    int target=Demand(caravan.Location,item)>0?6:3;
                    int quantity=Math.Min(Math.Min(3,caravan.Quantity(item)),target-local.Quantity(item));
                    if(quantity>0)Transfer(caravan,local,item,quantity);
                }
                Kingdom next=NextRealm(caravan,caravan.Location);
                Npc nextMarket=traders[next];
                int shipments=0;
                foreach(string item in local.Stock.Keys.OrderByDescending(id=>Demand(next,id)).ThenBy(id=>nextMarket.Quantity(id)).ThenBy(id=>id,StringComparer.Ordinal).ToArray())
                {
                    if(shipments>=5)break;
                    int minimum=renewable[caravan.Location].Contains(item)?7:4;
                    if(local.Quantity(item)<minimum||nextMarket.Quantity(item)>=5||(!renewable[caravan.Location].Contains(item)&&items[item].Native!=caravan.Location)||caravan.Quantity(item)>=8)continue;
                    if(Transfer(local,caravan,item,2))shipments++;
                }
                caravan.DockTrade=false;
                return;
            }
            caravan.Destination=NextRealm(caravan,caravan.Location);
            caravan.TravelMinutes=180;
            caravan.DockTrade=true;
            Note(caravan,"В пути: "+RealmRules.Capital(caravan.Location)+" → "+RealmRules.Capital(caravan.Destination));
        }
        private static Kingdom NextRealm(Npc caravan,Kingdom from)
        {
            int direction=caravan.Id=="pearl_caravan"?-1:1;
            return route[(Array.IndexOf(route,from)+route.Length+direction)%route.Length];
        }
        private int Demand(Kingdom at,string item)
        {
            int score=0;
            foreach(Npc n in npcs)
            {
                if(n.Location!=at||!IsArtisan(n))continue;
                foreach(RealmMarketRecipe r in recipes)
                    if(r.Profession==n.Role&&Matches(n,r)&&r.Skill<=n.Skill+1&&r.Need.ContainsKey(item))
                        score+=Math.Max(0,r.Need[item]-n.Quantity(item))*(n.Known.Contains(r.Id)?2:1);
            }
            return score;
        }
        private bool Transfer(Npc from,Npc to,string item,int count)
        {
            if(count<=0||from==to||from.Quantity(item)<count||!CanAdd(to,item,count))return false;
            int unit=Wholesale(from,item),price=unit*count;
            if(to.Gold<price||from.Gold>MaxGold-price)return false;
            Remove(from,item,count);Add(to,item,count);
            from.Gold+=price;to.Gold-=price;
            Note(to,"Поставка: "+items[item].Name+" ×"+count+" от "+from.Name);
            return true;
        }
        private static bool CanAdd(Npc n,string item,int count)=>count>0&&n.Quantity(item)<=MaxNpcPerItem-count&&n.Stock.Values.Sum()<=MaxNpcItems-count;
        private static void Add(Npc n,string item,int count){n.Stock[item]=n.Quantity(item)+count;}
        private static void Remove(Npc n,string item,int count)
        {
            int left=n.Quantity(item)-count;
            if(left==0)n.Stock.Remove(item);else n.Stock[item]=left;
            // Direct player-sold lots leave stock FIFO. Production and NPC
            // wholesale use the same physical counts; no phantom second stock.
            if(!n.PlayerLots.TryGetValue(item,out List<ResaleLot> lots))return;
            int remaining=count;
            while(remaining>0&&lots.Count>0)
            {
                int use=Math.Min(remaining,lots[0].Count);remaining-=use;lots[0].Count-=use;
                if(lots[0].Count==0)lots.RemoveAt(0);
            }
            if(lots.Count==0)n.PlayerLots.Remove(item);
        }

        private static int Ceil(int numerator,int denominator)=>(numerator+denominator-1)/denominator;
        private static int ImportMultiplier(Kingdom location,RealmMarketItem item)=>location==item.Native?100:110+10*Math.Abs((int)location-(int)item.Native);
        private static int LocalValue(Npc n,string item)=>Ceil(items[item].BasePrice*ImportMultiplier(n.Location,items[item]),100);
        private static int ReputationDiscount(int value)=>value>=75?15:value>=50?10:value>=25?5:0;
        private static int NormalAsk(Npc n,string item,int rep)
        {
            int scarcity=n.Quantity(item)<=2?115:n.Quantity(item)>=12?90:100;
            int personality=n.Personality==RealmPersonality.Greedy?105:100;
            return Math.Max(1,Ceil(LocalValue(n,item)*scarcity*personality*(100-ReputationDiscount(rep)),1000000));
        }
        private static int Bid(Npc n,string item)
        {
            // Spread stays below even the best reputation/surplus ask,
            // so buying then immediately selling in the same market cannot mint gold.
            int factor=n.Quantity(item)<=2?70:n.Quantity(item)>=12?62:66;
            return Math.Max(1,LocalValue(n,item)*factor/100);
        }
        private static int Wholesale(Npc n,string item)=>Math.Max(1,Ceil(LocalValue(n,item)*(n.Quantity(item)>=7?78:90),100));
        private static int PurchaseQuote(Npc n,string item,int count,int rep)
        {
            int total=0,left=count;
            if(n.PlayerLots.TryGetValue(item,out List<ResaleLot> lots))
            {
                foreach(ResaleLot lot in lots)
                {
                    if(left<=0)break;
                    int amount=Math.Min(left,lot.Count);
                    // Reputation never undercuts the producer's actual
                    // purchase basis; resale remains 15–30% before integer rounding.
                    int ask=Math.Max(Ceil(lot.Paid*115,100),Ceil(lot.Ask*(100-ReputationDiscount(rep)),100));
                    total+=amount*ask;left-=amount;
                }
            }
            return total+left*NormalAsk(n,item,rep);
        }
        private bool Local(string id,Kingdom at,out Npc n)
        {
            n=null;
            return id!=null&&byId.TryGetValue(id,out n)&&n.Location==at&&!n.Absent;
        }
        private static bool ValidCount(int n)=>n>0&&n<=MaxTradeCount;
        private static bool Tradable(string item)=>item!=null&&items.TryGetValue(item,out RealmMarketItem entry)&&entry.Tradable;
        private static bool ValidHero(Dictionary<string,int> bag,int gold)
        {
            // Existing gameplay may carry non-market quest IDs. They remain
            // untouched; only recognized market IDs can be bought/sold here.
            return bag!=null&&gold>=0&&gold<=MaxGold&&bag.All(pair=>pair.Value>=0&&pair.Value<=MaxHeroPerItem);
        }
        private static void Note(Npc n,string line)
        {
            if(n.Journal.Count>=18)n.Journal.RemoveAt(0);
            n.Journal.Add(line);
        }
        private RealmEconomyNpc View(Npc n)
        {
            var playerStock=n.PlayerLots.ToDictionary(pair=>pair.Key,pair=>pair.Value.Sum(lot=>lot.Count),StringComparer.Ordinal);
            return new RealmEconomyNpc(n.Id,n.Name,n.Role,n.Specialty,n.Personality,n.Home,n.Location,n.Destination,n.TravelMinutes,n.Gold,n.Experience,n.Research,n.Insight,n.Observation,new Dictionary<string,int>(n.Stock,StringComparer.Ordinal),playerStock,n.Known.OrderBy(id=>id,StringComparer.Ordinal).ToArray(),n.Journal.ToArray(),n.SupplyItem,n.SupplyMinutes,n.SupplyCount,n.SupplySelf);
        }
        private Npc NewNpc(string id,string name,Kingdom realm,RealmProfession role,string specialty,RealmPersonality personality,int gold)
        {
            var n=new Npc{Id=id,Name=name,Home=realm,Location=realm,Destination=realm,Role=role,Specialty=specialty,Personality=personality,Gold=gold,Index=npcs.Count};
            npcs.Add(n);byId.Add(id,n);return n;
        }
        private void Market(string id,string name,Kingdom realm,RealmPersonality personality)
        {
            Npc n=NewNpc(id,name,realm,RealmProfession.Trader,"market",personality,3000);
            traders.Add(realm,n);
            foreach(RealmMarketItem i in items.Values.OrderBy(i=>i.Id,StringComparer.Ordinal))
                if(i.Category=="material")Add(n,i.Id,renewable[realm].Contains(i.Id)?10:2);
            Note(n,"Местные припасы и привозное сырьё");
        }
        private void Artisan(string id,string name,Kingdom realm,RealmProfession role,string specialty,RealmPersonality personality,string first)
        {
            Npc n=NewNpc(id,name,realm,role,specialty,personality,360);
            n.Known.Add(first);
            RealmMarketRecipe starter=recipeById[first];
            foreach(var pair in starter.Need)Add(n,pair.Key,Math.Min(10,pair.Value*3));
            Note(n,"Освоено: "+items[starter.Output].Name);
        }
        private void Caravan(string id,string name,Kingdom realm)
        {
            Npc n=NewNpc(id,name,realm,RealmProfession.Caravan,"route",RealmPersonality.Greedy,500);
            Note(n,"Открыт торговый маршрут четырёх царств");
        }

        private static IReadOnlyDictionary<string,RealmMarketItem> BuildCatalog()
        {
            var d=new Dictionary<string,RealmMarketItem>(StringComparer.Ordinal);
            void I(string id,string name,string kind,int price,Kingdom native,int atk=0,int def=0,int heal=0)
                =>d.Add(id,new RealmMarketItem(id,name,kind,price,native,atk,def,heal));
            Kingdom e=Kingdom.Earth,s=Kingdom.Sky,w=Kingdom.Water,u=Kingdom.Underground;
            I("wood","Древесина","material",8,e);I("leather","Кожа","material",10,e);I("cloth","Ткань","material",8,s);I("herbs","Травы","material",7,e);
            I("iron_ore","Железная руда","material",9,u);I("charcoal","Уголь","material",7,u);I("stone","Камень","material",7,u);I("resin","Смола","material",9,e);
            I("feathers","Перья","material",11,s);I("web","Паутинное волокно","material",12,s);I("silk","Шёлк","material",20,s);I("scales","Чешуя","material",15,w);
            I("salt","Соль","material",7,w);I("pearl","Жемчужина","material",22,w);I("sand","Песок","material",7,w);I("crystal","Кристалл","material",20,s);
            I("ash","Пепел Разлома","material",10,u);I("grain","Зерно","material",7,e);I("iron_ingot","Железный слиток","material",18,u);
            I("steel_ingot","Стальной слиток","material",30,u);I("nails","Железные заклёпки","material",10,u);I("leather_strips","Кожаные полосы","material",9,e);
            I("plank","Доска","material",10,e);I("glass","Стекло","material",15,w);I("brick","Кирпич","material",9,u);
            I("leather_armor","Кожаный доспех","armor",35,e,0,3);I("reinforced_armor","Усиленный заклёпками доспех","armor",85,e,0,7);
            I("wooden_armor","Деревянная броня","armor",42,e,0,4);I("shield","Щит","armor",52,e,0,5);I("iron_armor","Железный панцирь","armor",105,u,0,9);
            I("linen_clothing","Льняная одежда","armor",24,e,0,1);I("wing_lining","Подкладка крыльев","armor",54,s,0,4);I("scale_cape","Чешуйчатый плащ","armor",83,w,0,6);
            I("boots","Кожаные сапоги","armor",34,e,0,2);I("ring","Кольцо","accessory",36,s,1,1);I("pearl_ring","Жемчужное кольцо","accessory",70,w,2,2);
            I("healing_potion","Лечебное зелье","supply",24,e,0,0,22);I("deep_ointment","Мазь глубин","supply",42,s,0,0,40);
            I("pearl_infusion","Жемчужный настой","supply",55,w,0,0,48);I("wing_balm","Бальзам крыла","supply",46,s,0,0,34);
            I("salt_tincture","Солевой эликсир","supply",22,w,0,0,14);I("ash_smoke","Дым Пепельной печати","supply",36,w);
            I("fantasy_venom","Морок Разлома","supply",62,w);I("mana_potion","Мановый настой","supply",33,w);
            I("glass_lens","Стеклянная линза","material",30,w);I("ship_hull","Обшивка корабля","material",55,w);
            I("ship_plank","Корабельная доска","material",18,w);I("sword","Клинок оружейника","weapon",48,u,5);I("steel_sword","Стальной меч","weapon",91,u,10);
            I("staff","Посох","weapon",43,e,4);I("bread","Хлеб","supply",16,e,0,0,12);I("travel_bread","Походной хлеб","supply",28,e,0,0,24);
            I("stone_arch","Каменная арка","material",32,u);I("cut_crystal","Гранёный кристалл","material",35,s);
            // Explicit optional quest/dungeon reward catalog, never generated by NPC clocks.
            I("realm_relic","Осколок царской реликвии","relic",90,u);I("seal_fragment","Часть древней печати","quest",120,e);
            return new ReadOnlyDictionary<string,RealmMarketItem>(d);
        }
        private static IReadOnlyList<RealmMarketRecipe> BuildRecipes()
        {
            var list=new List<RealmMarketRecipe>();
            var smith=RealmProfession.Smith;var tailor=RealmProfession.Tailor;var healer=RealmProfession.Healer;
            void R(string id,RealmProfession role,string track,int skill,int count,int xp,string pre,params object[] input)
            {
                var need=new Dictionary<string,int>(StringComparer.Ordinal);
                for(int i=0;i<input.Length;i+=2)need.Add((string)input[i],(int)input[i+1]);
                list.Add(new RealmMarketRecipe(id,id,role,track,skill,count,xp,pre,need));
            }
            R("leather_armor",smith,"frontier",1,1,5,"","leather",2);
            R("iron_ingot",smith,"steel",1,2,4,"","iron_ore",2,"charcoal",1);
            R("wooden_armor",smith,"wood",1,1,5,"","wood",2,"leather",1);
            R("nails",smith,"steel",2,3,5,"iron_ingot","iron_ingot",1);
            R("reinforced_armor",smith,"frontier",3,1,8,"leather_armor","leather_armor",1,"nails",2);
            R("shield",smith,"wood",2,1,6,"wooden_armor","wood",3,"resin",1);
            R("steel_ingot",smith,"steel",3,1,7,"iron_ingot","iron_ingot",2,"charcoal",1);
            R("iron_armor",smith,"steel",5,1,10,"steel_ingot","steel_ingot",2,"leather",1);
            R("linen_clothing",tailor,"all",1,1,4,"","cloth",2);
            R("wing_lining",tailor,"wing",2,1,6,"linen_clothing","cloth",1,"feathers",2);
            R("silk",tailor,"cloth",3,1,6,"linen_clothing","web",3);
            R("scale_cape",tailor,"cloth",5,1,9,"silk","silk",1,"scales",2);
            R("healing_potion",healer,"all",1,2,4,"","herbs",2);
            R("deep_ointment",healer,"restoration",2,1,6,"healing_potion","herbs",2,"resin",1);
            R("pearl_infusion",healer,"water",3,1,7,"healing_potion","pearl",1,"herbs",2);
            R("wing_balm",healer,"restoration",4,1,8,"deep_ointment","deep_ointment",1,"feathers",1);
            R("leather_strips",RealmProfession.Leatherworker,"hide",1,2,4,"","leather",1);
            R("boots",RealmProfession.Leatherworker,"hide",2,1,6,"leather_strips","leather_strips",2,"resin",1);
            R("plank",RealmProfession.Carpenter,"wood",1,2,4,"","wood",2);
            R("staff",RealmProfession.Carpenter,"wood",2,1,6,"plank","plank",2,"crystal",1);
            R("ring",RealmProfession.Jeweler,"gem",1,1,5,"","iron_ingot",1,"crystal",1);
            R("cut_crystal",RealmProfession.Jeweler,"gem",2,1,6,"ring","crystal",2);
            R("pearl_ring",RealmProfession.Jeweler,"gem",4,1,8,"cut_crystal","cut_crystal",1,"pearl",1);
            R("salt_tincture",RealmProfession.Alchemist,"tide",1,1,4,"","salt",1,"herbs",1);
            R("ash_smoke",RealmProfession.Alchemist,"tide",2,1,6,"salt_tincture","ash",1,"crystal",1);
            // Abstract fictional-world inventory only. These names and
            // quantities are virtual game tokens, not real chemistry.
            R("fantasy_venom",RealmProfession.Alchemist,"tide",4,1,8,"ash_smoke","salt_tincture",1,"crystal",1);
            R("mana_potion",RealmProfession.Alchemist,"tide",3,1,7,"salt_tincture","herbs",2,"pearl",1);
            list.Add(new RealmMarketRecipe("lens_formula","glass_lens",RealmProfession.Alchemist,"tide",5,1,8,"ash_smoke",new Dictionary<string,int>{{"glass",2},{"crystal",1}}));
            R("sword",RealmProfession.Weaponsmith,"steel",1,1,5,"","iron_ingot",2,"wood",1);
            R("steel_sword",RealmProfession.Weaponsmith,"steel",3,1,8,"sword","steel_ingot",2,"leather_strips",1);
            R("bread",RealmProfession.Baker,"grain",1,2,4,"","grain",2);
            R("travel_bread",RealmProfession.Baker,"grain",2,1,6,"bread","bread",1,"herbs",1);
            R("brick",RealmProfession.Mason,"stone",1,3,4,"","stone",2);
            R("stone_arch",RealmProfession.Mason,"stone",3,1,7,"brick","brick",4);
            R("ship_plank",RealmProfession.Shipwright,"tide",1,2,4,"","wood",2,"salt",1);
            R("ship_hull",RealmProfession.Shipwright,"tide",3,1,7,"ship_plank","ship_plank",3,"nails",1);
            R("glass",RealmProfession.Glassblower,"glass",1,2,4,"","sand",2,"charcoal",1);
            R("glass_lens",RealmProfession.Glassblower,"glass",3,1,7,"glass","glass",2,"crystal",1);
            return list.AsReadOnly();
        }
    }
}
