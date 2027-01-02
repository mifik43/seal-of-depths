using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;

namespace SealUnity
{
    // Pure SOLO/local preview domain. The scene must authenticate physical
    // trainer/station/node proximity and pass its real monotonic game clock.
    // These local DTOs are never an authoritative online economy import.
    public enum CraftQuality { Ordinary, Strong, Rare, Crown, Sky }
    public enum CraftTool { None, Hatchet, Pickaxe, Knife, Shears, Sickle, Net, Shovel }
    public enum CraftElement { None, Fire, Frost, Lightning, Ward }
    public sealed class CraftResult
    {
        public string Item {get;}
        public int Count {get;}
        public CraftQuality Quality {get;}
        public bool Customized {get;}
        public int Experience {get;}
        public int Skill {get;}
        internal CraftResult(string item,int count,CraftQuality quality,bool customized,int xp,int skill)
        {Item=item;Count=count;Quality=quality;Customized=customized;Experience=xp;Skill=skill;}
    }
    public sealed class CraftGearView
    {
        public string Item {get;}
        public CraftQuality Quality {get;}
        public int Upgrade {get;}
        public int Durability {get;}
        public CraftElement Element {get;}
        public bool Broken=>Durability==0;
        internal CraftGearView(string item,CraftQuality quality,int upgrade,int durability,CraftElement element)
        {Item=item;Quality=quality;Upgrade=upgrade;Durability=durability;Element=element;}
    }
    public sealed class CraftRuneEffect
    {
        public CraftElement Element {get;}
        public int BonusDamage {get;}
        public int Heal {get;}
        public float SlowSeconds {get;}
        public CraftRuneEffect(CraftElement element,int damage,int heal,float slow)
        {Element=element;BonusDamage=damage;Heal=heal;SlowSeconds=slow;}
    }
    public sealed class GatherRule
    {
        public string Material {get;}
        public CraftTool Tool {get;}
        public int Quantity {get;}
        public int Wear {get;}
        public int RegrowMinutes {get;}
        internal GatherRule(string material,CraftTool tool,int quantity,int wear,int regrow)
        {Material=material;Tool=tool;Quantity=quantity;Wear=wear;RegrowMinutes=regrow;}
    }
    public sealed class CraftNodeView
    {
        public string Id {get;}
        public GatherRule Rule {get;}
        public long ReadyAt {get;}
        internal CraftNodeView(string id,GatherRule rule,long ready){Id=id;Rule=rule;ReadyAt=ready;}
    }
    [Serializable] public sealed class CraftSkillSave { public RealmProfession Profession;public int Experience; }
    [Serializable] public sealed class CraftHistorySave { public string Id;public int Count; }
    [Serializable] public sealed class CraftGearSave { public string Id;public CraftQuality Quality;public int Upgrade,Durability;public CraftElement Element; }
    [Serializable] public sealed class CraftToolSave { public CraftTool Tool;public int Durability; }
    [Serializable] public sealed class CraftNodeSave { public string Id,Material;public long ReadyAt; }
    [Serializable] public sealed class PlayerCraftingSave
    {
        public int Version=1;
        public CraftSkillSave[] Skills;
        public CraftHistorySave[] History;
        public CraftGearSave[] Gear;
        public CraftToolSave[] Tools;
        public CraftNodeSave[] Nodes;
        public long LastMinute;
        public WingKind Wing;
        public int WingUpgrade,WingDurability=100,AirLevel,AirDurability=100;
    }

    public sealed class PlayerCrafting
    {
        public const int Tuition=12,MaxSkill=10,MaxUpgrade=5,MaxDurability=100,ToolMaxDurability=40,MaxNodes=256,MaxHistory=10000;
        private sealed class Profile
        {
            public CraftQuality Quality;
            public int Upgrade,Durability=MaxDurability;
            public CraftElement Element;
        }
        private sealed class Node
        {
            public string Material;
            public long ReadyAt;
        }
        private static readonly Dictionary<string,RealmMarketRecipe> recipes=RealmEconomy.Recipes.ToDictionary(r=>r.Id,StringComparer.Ordinal);
        private static readonly RealmProfession[] professions=Enum.GetValues(typeof(RealmProfession)).Cast<RealmProfession>().Where(p=>p!=RealmProfession.Trader&&p!=RealmProfession.Caravan).ToArray();
        private static readonly IReadOnlyDictionary<CraftTool,int> toolPrices=new ReadOnlyDictionary<CraftTool,int>(new Dictionary<CraftTool,int>
        {
            {CraftTool.Hatchet,18},{CraftTool.Pickaxe,20},{CraftTool.Knife,12},{CraftTool.Shears,14},{CraftTool.Sickle,14},{CraftTool.Net,16},{CraftTool.Shovel,16}
        });
        private static readonly IReadOnlyDictionary<string,GatherRule> gatherRules=BuildGatherRules();
        private readonly Dictionary<RealmProfession,int> skills=new Dictionary<RealmProfession,int>();
        private readonly Dictionary<string,int> history=new Dictionary<string,int>(StringComparer.Ordinal);
        private readonly Dictionary<string,Profile> gear=new Dictionary<string,Profile>(StringComparer.Ordinal);
        private readonly Dictionary<CraftTool,int> tools=new Dictionary<CraftTool,int>();
        private readonly Dictionary<string,Node> nodes=new Dictionary<string,Node>(StringComparer.Ordinal);
        private long lastMinute;
        private WingKind wing;
        private int wingUpgrade,wingDurability=100,airLevel,airDurability=100;
        public static IReadOnlyList<RealmProfession> Professions=>Array.AsReadOnly(professions);
        public static IReadOnlyDictionary<CraftTool,int> ToolPrices=>toolPrices;
        public static IReadOnlyDictionary<string,GatherRule> Gathering=>gatherRules;
        public IReadOnlyDictionary<RealmProfession,int> Skills=>new ReadOnlyDictionary<RealmProfession,int>(new Dictionary<RealmProfession,int>(skills));
        public IReadOnlyDictionary<string,int> CraftHistory=>new ReadOnlyDictionary<string,int>(new Dictionary<string,int>(history,StringComparer.Ordinal));
        public IReadOnlyDictionary<CraftTool,int> Tools=>new ReadOnlyDictionary<CraftTool,int>(new Dictionary<CraftTool,int>(tools));
        public IReadOnlyList<CraftNodeView> Nodes=>Array.AsReadOnly(nodes.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new CraftNodeView(p.Key,gatherRules[p.Value.Material],p.Value.ReadyAt)).ToArray());
        public int AirLevel=>airLevel;
        public int AirDurability=>airDurability;
        public int AirBreathBonus=>airDurability>0?airLevel*15:0;
        public long LastMinute=>lastMinute;
        public bool Learned(RealmProfession profession)=>skills.ContainsKey(profession);
        public int ProfessionExperience(RealmProfession profession)=>skills.TryGetValue(profession,out int xp)?xp:0;
        public int ProfessionSkill(RealmProfession profession)=>Learned(profession)?Math.Min(MaxSkill,1+ProfessionExperience(profession)/12):0;
        public bool CanLearn(RealmProfession profession,RealmEconomy economy,string trainerId,Kingdom at,int gold)
        {
            if(economy==null||!professions.Contains(profession)||Learned(profession)||!ValidGold(gold)||gold<Tuition)return false;
            RealmEconomyNpc teacher=economy.GetNpc(trainerId);
            return teacher!=null&&teacher.Profession==profession&&teacher.Location==at&&!teacher.Absent;
        }
        public bool TryLearn(RealmProfession profession,RealmEconomy economy,string trainerId,Kingdom at,ref int gold)
        {
            if(!CanLearn(profession,economy,trainerId,at,gold))return false;
            gold-=Tuition;skills.Add(profession,0);return true;
        }
        public IReadOnlyList<RealmMarketRecipe> RecipesFor(RealmProfession profession)=>Array.AsReadOnly(RealmEconomy.Recipes.Where(r=>r.Profession==profession).ToArray());
        public int CraftFee(string recipe)=>recipes.TryGetValue(recipe??"",out RealmMarketRecipe r)?Math.Max(1,r.Skill):0;
        public bool RecipeUnlocked(string recipe)
        {
            if(!recipes.TryGetValue(recipe??"",out RealmMarketRecipe r)||ProfessionSkill(r.Profession)<r.Skill)return false;
            return string.IsNullOrEmpty(r.Prerequisite)||history.ContainsKey(r.Prerequisite);
        }
        public bool CanCraft(string recipe,Dictionary<string,int> bag,int gold)
        {
            if(!ValidBag(bag)||!ValidGold(gold)||!RecipeUnlocked(recipe))return false;
            RealmMarketRecipe r=recipes[recipe];
            return Quantity(bag,r.Output)<=RealmEconomy.MaxHeroPerItem-r.Count&&CanPay(bag,gold,r.Need,CraftFee(recipe));
        }
        public CraftQuality PreviewQuality(string recipe)
        {
            if(!recipes.TryGetValue(recipe??"",out RealmMarketRecipe r)||!RecipeUnlocked(recipe)||!Equipment(r.Output))return CraftQuality.Ordinary;
            int mastery=ProfessionSkill(r.Profession)-Math.Max(0,r.Skill-1);
            return mastery>=9?CraftQuality.Sky:mastery>=7?CraftQuality.Crown:mastery>=4?CraftQuality.Rare:mastery>=2?CraftQuality.Strong:CraftQuality.Ordinary;
        }
        public CraftQuality PreviewQuality(string recipe,Dictionary<string,int> bag)
        {
            if(!recipes.TryGetValue(recipe??"",out RealmMarketRecipe r)||Quantity(bag,r.Output)>0&&gear.ContainsKey(r.Output))return CraftQuality.Ordinary;
            return PreviewQuality(recipe);
        }
        public bool TryCraft(string recipe,Dictionary<string,int> bag,ref int gold,out CraftResult result)
        {
            result=null;
            if(!CanCraft(recipe,bag,gold))return false;
            ForgetMissingGear(bag);
            RealmMarketRecipe r=recipes[recipe];
            CraftQuality quality=PreviewQuality(recipe);
            // The existing backpack stacks IDs. At most ONE carried piece per
            // equipment ID is quality-bound; later copies remain ordinary.
            // No quality or rune is transferred into generic market stocks.
            bool custom=Equipment(r.Output)&&!gear.ContainsKey(r.Output);
            Pay(bag,ref gold,r.Need,CraftFee(recipe));
            ForgetMissingGear(bag);
            Add(bag,r.Output,r.Count);
            if(custom)gear.Add(r.Output,new Profile{Quality=quality});
            history[recipe]=Math.Min(MaxHistory,(history.TryGetValue(recipe,out int old)?old:0)+1);
            skills[r.Profession]=Math.Min(108,skills[r.Profession]+r.Experience);
            result=new CraftResult(r.Output,r.Count,custom?quality:CraftQuality.Ordinary,custom,r.Experience,ProfessionSkill(r.Profession));
            return true;
        }

        // A sale/deposit/consumption of the last stack copy erases the binding.
        // Root should call this immediately after every inventory mutation.
        public void ForgetMissingGear(Dictionary<string,int> bag)
        {
            if(bag==null)return;
            foreach(string id in gear.Keys.Where(id=>Quantity(bag,id)<=0).ToArray())gear.Remove(id);
        }
        public CraftGearView Gear(string item,Dictionary<string,int> bag)
        {
            if(!Equipment(item)||bag==null||Quantity(bag,item)<1)return null;
            return View(item,gear.TryGetValue(item,out Profile p)?p:new Profile());
        }
        private static CraftGearView View(string id,Profile p)=>new CraftGearView(id,p.Quality,p.Upgrade,p.Durability,p.Element);
        private Profile Bound(string id)
        {if(!gear.TryGetValue(id,out Profile p))gear.Add(id,p=new Profile());return p;}
        public int EffectiveAttack(string item,Dictionary<string,int> bag)
        {
            CraftGearView g=Gear(item,bag);if(g==null||g.Broken)return 0;
            int baseAtk=RealmEconomy.Catalog[item].Attack;
            return baseAtk==0?0:baseAtk+(int)g.Quality+g.Upgrade*2;
        }
        public int EffectiveDefense(string item,Dictionary<string,int> bag)
        {
            CraftGearView g=Gear(item,bag);if(g==null||g.Broken)return 0;
            int baseDef=RealmEconomy.Catalog[item].Defense;
            return baseDef==0?0:baseDef+(int)g.Quality+g.Upgrade;
        }
        public int GearUpgradeFee(string item,Dictionary<string,int> bag)
        {var g=Gear(item,bag);return g==null||g.Upgrade>=MaxUpgrade?0:10+8*(g.Upgrade+1);}
        public IReadOnlyDictionary<string,int> GearUpgradeNeed(string item,Dictionary<string,int> bag)
        {
            CraftGearView g=Gear(item,bag);if(g==null||g.Upgrade>=MaxUpgrade)return EmptyNeed();
            return ReadNeed(UpgradeNeed(RealmEconomy.Catalog[item].Category,g.Upgrade+1));
        }
        public bool TryUpgradeGear(string item,Dictionary<string,int> bag,ref int gold)
        {
            var g=Gear(item,bag);int fee=GearUpgradeFee(item,bag);
            if(g==null||g.Broken||fee==0||!CanPay(bag,gold,GearUpgradeNeed(item,bag),fee))return false;
            Pay(bag,ref gold,GearUpgradeNeed(item,bag),fee);Bound(item).Upgrade++;return true;
        }
        public bool WearGear(string item,Dictionary<string,int> bag,int amount=1)
        {
            var g=Gear(item,bag);if(g==null||g.Broken||amount<1||amount>MaxDurability)return false;
            Bound(item).Durability=Math.Max(0,g.Durability-amount);return true;
        }
        public int GearRepairFee(string item,Dictionary<string,int> bag)
        {var g=Gear(item,bag);return g==null?0:RepairFee(g.Durability,MaxDurability);}
        public IReadOnlyDictionary<string,int> GearRepairNeed(string item,Dictionary<string,int> bag)
        {
            var g=Gear(item,bag);return g==null?EmptyNeed():ReadNeed(RepairNeed(RealmEconomy.Catalog[item].Category,g.Durability,MaxDurability));
        }
        public bool TryRepairGear(string item,Dictionary<string,int> bag,ref int gold)
        {
            var g=Gear(item,bag);int fee=GearRepairFee(item,bag);
            if(g==null||fee==0||!CanPay(bag,gold,GearRepairNeed(item,bag),fee))return false;
            Pay(bag,ref gold,GearRepairNeed(item,bag),fee);Bound(item).Durability=MaxDurability;return true;
        }
        public int EnchantFee(CraftElement element)=>ValidElement(element)?18:0;
        public IReadOnlyDictionary<string,int> EnchantNeed(CraftElement element)
        {
            if(!ValidElement(element))return EmptyNeed();
            string token=element==CraftElement.Fire?"ash":element==CraftElement.Frost?"salt":element==CraftElement.Lightning?"pearl":"herbs";
            return ReadNeed(new Dictionary<string,int>{{"crystal",1},{token,2}});
        }
        public bool TryEnchantGear(string item,CraftElement element,Dictionary<string,int> bag,ref int gold)
        {
            var g=Gear(item,bag);
            if(g==null||g.Broken||RealmEconomy.Catalog[item].Attack<=0||!ValidElement(element)||g.Element==element||!CanPay(bag,gold,EnchantNeed(element),EnchantFee(element)))return false;
            Pay(bag,ref gold,EnchantNeed(element),EnchantFee(element));Bound(item).Element=element;return true;
        }
        public CraftRuneEffect RuneEffect(string item,Dictionary<string,int> bag,bool hit,bool critical=false)
        {
            var g=Gear(item,bag);if(!hit||g==null||g.Broken)return new CraftRuneEffect(CraftElement.None,0,0,0);
            switch(g.Element)
            {
                case CraftElement.Fire:return new CraftRuneEffect(g.Element,3,0,0);
                case CraftElement.Frost:return new CraftRuneEffect(g.Element,1,0,1.8f);
                case CraftElement.Lightning:return new CraftRuneEffect(g.Element,critical?5:2,0,0);
                case CraftElement.Ward:return new CraftRuneEffect(g.Element,1,2,0);
                default:return new CraftRuneEffect(CraftElement.None,0,0,0);
            }
        }

        // Wings use the hero's actual existing equipped WingKind, not bag
        // tokens. Changing kind replaces the sole upgrade binding. Upgrades
        // never turn a wing unsuitable to the hero's origin into a valid one.
        public CraftGearView WingGear(WingKind actual)
        {
            if(!ValidWing(actual))return null;
            return new CraftGearView("wing",CraftQuality.Ordinary,wing==actual?wingUpgrade:0,wing==actual?wingDurability:100,CraftElement.None);
        }
        public void SyncWing(WingKind actual)
        {
            if(!ValidWing(actual))actual=WingKind.None;
            if(wing==actual)return;
            wing=actual;wingUpgrade=0;wingDurability=100;
        }
        public float WingLift(Kingdom origin,WingKind actual)
        {
            var w=WingGear(actual);
            if(RealmRules.InnateFlight(origin))
                return w==null||w.Broken?1f:1f+.08f*w.Upgrade;
            return w==null||w.Broken||!RealmRules.CanFly(origin,actual)?0f:1f+.08f*w.Upgrade;
        }
        // Natural wings are a racial ability, not consumable flight equipment.
        // Old saves may contain worn/broken upgrades: keep them as-is, but
        // their condition can never take away the underlying natural lift.
        public bool CanTakeOff(Kingdom origin,WingKind actual,float stamina)
            =>WingLift(origin,actual)>0&&(RealmRules.InnateFlight(origin)||stamina>=10);
        public bool AdvanceFlight(Kingdom origin,WingKind actual,float seconds,ref float stamina,ref float wearElapsed)
        {
            if(RealmRules.InnateFlight(origin)){
                wearElapsed=0;
                stamina=Math.Min(RealmRules.MaxStamina,Math.Max(0f,stamina+seconds*13f));
                return true;
            }
            stamina=Math.Max(0f,stamina-seconds*(8f-.8f*(WingGear(actual)?.Upgrade??0)));
            wearElapsed+=seconds;
            if(wearElapsed>15f){wearElapsed=0;WearWings(actual);}
            return stamina>0&&WingLift(origin,actual)>0;
        }
        public int WingUpgradeFee(WingKind actual)
        {var w=WingGear(actual);return w==null||w.Upgrade>=5?0:18+12*(w.Upgrade+1);}
        public IReadOnlyDictionary<string,int> WingUpgradeNeed(WingKind actual)
        {
            var w=WingGear(actual);if(w==null||w.Upgrade>=5)return EmptyNeed();
            int next=w.Upgrade+1;
            return ReadNeed(new Dictionary<string,int>{{"feathers",next+1},{"cloth",next},{"crystal",(next+1)/2}});
        }
        public bool TryUpgradeWings(Kingdom origin,WingKind actual,Dictionary<string,int> bag,ref int gold)
        {
            var w=WingGear(actual);int fee=WingUpgradeFee(actual);
            if(w==null||w.Broken||!RealmRules.CanFly(origin,actual)||fee==0||!CanPay(bag,gold,WingUpgradeNeed(actual),fee))return false;
            Pay(bag,ref gold,WingUpgradeNeed(actual),fee);SyncWing(actual);wingUpgrade++;return true;
        }
        public bool WearWings(WingKind actual,int amount=1)
        {
            var w=WingGear(actual);if(w==null||w.Broken||amount<1||amount>100)return false;
            SyncWing(actual);wingDurability=Math.Max(0,wingDurability-amount);return true;
        }
        public int WingRepairFee(WingKind actual){var w=WingGear(actual);return w==null?0:RepairFee(w.Durability,100);}
        public IReadOnlyDictionary<string,int> WingRepairNeed(WingKind actual)
        {var w=WingGear(actual);return w==null?EmptyNeed():ReadNeed(RepairNeed("wing",w.Durability,100));}
        public bool TryRepairWings(WingKind actual,Dictionary<string,int> bag,ref int gold)
        {
            int fee=WingRepairFee(actual);if(fee==0||!CanPay(bag,gold,WingRepairNeed(actual),fee))return false;
            Pay(bag,ref gold,WingRepairNeed(actual),fee);SyncWing(actual);wingDurability=100;return true;
        }
        public int AirUpgradeFee=>airLevel>=MaxUpgrade?0:16+10*(airLevel+1);
        public IReadOnlyDictionary<string,int> AirUpgradeNeed=>airLevel>=MaxUpgrade?EmptyNeed():ReadNeed(new Dictionary<string,int>{{"glass",airLevel+1},{"leather",airLevel+1},{"salt",airLevel+1}});
        public bool TryUpgradeAirGear(Dictionary<string,int> bag,ref int gold)
        {
            if(AirUpgradeFee==0||airDurability==0||!CanPay(bag,gold,AirUpgradeNeed,AirUpgradeFee))return false;
            Pay(bag,ref gold,AirUpgradeNeed,AirUpgradeFee);airLevel++;return true;
        }
        public bool WearAirGear(int amount=1)
        {if(airLevel==0||airDurability==0||amount<1||amount>100)return false;airDurability=Math.Max(0,airDurability-amount);return true;}
        public int AirRepairFee=>airLevel==0?0:RepairFee(airDurability,100);
        public IReadOnlyDictionary<string,int> AirRepairNeed=>airLevel==0?EmptyNeed():ReadNeed(RepairNeed("air",airDurability,100));
        public bool TryRepairAirGear(Dictionary<string,int> bag,ref int gold)
        {
            if(AirRepairFee==0||!CanPay(bag,gold,AirRepairNeed,AirRepairFee))return false;
            Pay(bag,ref gold,AirRepairNeed,AirRepairFee);airDurability=100;return true;
        }

        // Tools initially absent. Named purchases/repairs are one durable tool,
        // never inventory duplicates. Gathering is only from registered real
        // scene nodes, one yield per cooldown, using their declared tool.
        public int ToolDurability(CraftTool tool)=>tools.TryGetValue(tool,out int n)?n:0;
        public bool HasTool(CraftTool tool)=>tools.ContainsKey(tool);
        public bool TryBuyTool(CraftTool tool,ref int gold)
        {
            if(!ValidGold(gold)||!toolPrices.TryGetValue(tool,out int price)||HasTool(tool)||gold<price)return false;
            gold-=price;tools.Add(tool,ToolMaxDurability);return true;
        }
        public int ToolRepairFee(CraftTool tool)=>HasTool(tool)?RepairFee(ToolDurability(tool),ToolMaxDurability):0;
        public IReadOnlyDictionary<string,int> ToolRepairNeed(CraftTool tool)=>HasTool(tool)?ReadNeed(RepairNeed("tool",ToolDurability(tool),ToolMaxDurability)):EmptyNeed();
        public bool TryRepairTool(CraftTool tool,Dictionary<string,int> bag,ref int gold)
        {
            int fee=ToolRepairFee(tool);
            if(fee==0||!CanPay(bag,gold,ToolRepairNeed(tool),fee))return false;
            Pay(bag,ref gold,ToolRepairNeed(tool),fee);tools[tool]=ToolMaxDurability;return true;
        }
        public bool RegisterNode(string id,string material)
        {
            if(!ValidNodeId(id)||!gatherRules.ContainsKey(material??""))return false;
            // Idempotent region rebuild preserves the prior cooldown.
            if(nodes.TryGetValue(id,out Node node))return node.Material==material;
            if(nodes.Count>=MaxNodes)return false;
            nodes.Add(id,new Node{Material=material});return true;
        }
        public CraftNodeView GetNode(string id)=>id!=null&&nodes.TryGetValue(id,out Node n)?new CraftNodeView(id,gatherRules[n.Material],n.ReadyAt):null;
        public bool CanGather(string id,long gameMinutes,Dictionary<string,int> bag)
        {
            if(!ValidBag(bag)||id==null||!nodes.TryGetValue(id,out Node node)||gameMinutes<lastMinute||gameMinutes<node.ReadyAt||gameMinutes>1000000000)return false;
            GatherRule rule=gatherRules[node.Material];
            return Quantity(bag,node.Material)<=RealmEconomy.MaxHeroPerItem-rule.Quantity&&(rule.Tool==CraftTool.None||ToolDurability(rule.Tool)>=rule.Wear);
        }
        public bool TryGather(string id,long gameMinutes,Dictionary<string,int> bag,out int quantity)
        {
            quantity=0;if(!CanGather(id,gameMinutes,bag))return false;
            Node node=nodes[id];GatherRule rule=gatherRules[node.Material];
            Add(bag,node.Material,rule.Quantity);
            if(rule.Tool!=CraftTool.None)tools[rule.Tool]-=rule.Wear;
            lastMinute=gameMinutes;node.ReadyAt=gameMinutes+rule.RegrowMinutes;quantity=rule.Quantity;return true;
        }

        // Save preview locally; controller must bind to actual hero bag/wing.
        public PlayerCraftingSave ExportState()
        {
            return new PlayerCraftingSave {
                Skills=skills.OrderBy(p=>p.Key).Select(p=>new CraftSkillSave{Profession=p.Key,Experience=p.Value}).ToArray(),
                History=history.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new CraftHistorySave{Id=p.Key,Count=p.Value}).ToArray(),
                Gear=gear.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new CraftGearSave{Id=p.Key,Quality=p.Value.Quality,Upgrade=p.Value.Upgrade,Durability=p.Value.Durability,Element=p.Value.Element}).ToArray(),
                Tools=tools.OrderBy(p=>p.Key).Select(p=>new CraftToolSave{Tool=p.Key,Durability=p.Value}).ToArray(),
                Nodes=nodes.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new CraftNodeSave{Id=p.Key,Material=p.Value.Material,ReadyAt=p.Value.ReadyAt}).ToArray(),
                LastMinute=lastMinute,Wing=wing,WingUpgrade=wingUpgrade,WingDurability=wingDurability,AirLevel=airLevel,AirDurability=airDurability
            };
        }
        public static PlayerCrafting RestoreState(PlayerCraftingSave save,Dictionary<string,int> bag,WingKind actualWing)
        {
            if(save==null||save.Version!=1||!ValidBag(bag)||save.LastMinute<0||save.LastMinute>1000000000||
               save.Skills==null||save.Skills.Length>professions.Length||save.History==null||save.History.Length>recipes.Count||
               save.Gear==null||save.Gear.Length>RealmEconomy.Catalog.Count||save.Tools==null||save.Tools.Length>toolPrices.Count||
               save.Nodes==null||save.Nodes.Length>MaxNodes||save.Wing!=WingKind.None&&!ValidWing(save.Wing)||
               save.Wing!=WingKind.None&&save.Wing!=actualWing||save.WingUpgrade<0||save.WingUpgrade>5||
               save.WingDurability<0||save.WingDurability>100||save.Wing==WingKind.None&&(save.WingUpgrade!=0||save.WingDurability!=100)||
               save.AirLevel<0||save.AirLevel>5||save.AirDurability<0||save.AirDurability>100||save.AirLevel==0&&save.AirDurability!=100)return null;
            var result=new PlayerCrafting();
            foreach(var s in save.Skills)
            {if(s==null||!professions.Contains(s.Profession)||s.Experience<0||s.Experience>108||result.skills.ContainsKey(s.Profession))return null;result.skills.Add(s.Profession,s.Experience);}
            foreach(var h in save.History)
            {if(h==null||!recipes.TryGetValue(h.Id??"",out RealmMarketRecipe r)||result.ProfessionSkill(r.Profession)<r.Skill||h.Count<1||h.Count>MaxHistory||result.history.ContainsKey(h.Id))return null;result.history.Add(h.Id,h.Count);}
            foreach(var h in result.history)
            {var pre=recipes[h.Key].Prerequisite;if(!string.IsNullOrEmpty(pre)&&!result.history.ContainsKey(pre))return null;}
            foreach(var s in result.skills)
            {
                long earned=result.history.Where(h=>recipes[h.Key].Profession==s.Key).Sum(h=>(long)h.Value*recipes[h.Key].Experience);
                if(s.Value!=Math.Min(108L,earned))return null;
            }
            foreach(var g in save.Gear)
            {
                if(g==null||!Equipment(g.Id)||Quantity(bag,g.Id)<1||result.gear.ContainsKey(g.Id)||!Enum.IsDefined(typeof(CraftQuality),g.Quality)||g.Upgrade<0||g.Upgrade>5||g.Durability<0||g.Durability>100||
                   !Enum.IsDefined(typeof(CraftElement),g.Element)||g.Element!=CraftElement.None&&RealmEconomy.Catalog[g.Id].Attack<=0)return null;
                if(g.Quality!=CraftQuality.Ordinary&&!result.history.Any(h=>recipes[h.Key].Output==g.Id&&result.PreviewQuality(h.Key)>=g.Quality))return null;
                result.gear.Add(g.Id,new Profile{Quality=g.Quality,Upgrade=g.Upgrade,Durability=g.Durability,Element=g.Element});
            }
            foreach(var t in save.Tools)
            {if(t==null||!toolPrices.ContainsKey(t.Tool)||t.Durability<0||t.Durability>ToolMaxDurability||result.tools.ContainsKey(t.Tool))return null;result.tools.Add(t.Tool,t.Durability);}
            foreach(var n in save.Nodes)
            {
                if(n==null||!ValidNodeId(n.Id)||!gatherRules.TryGetValue(n.Material??"",out GatherRule rule)||n.ReadyAt<0||n.ReadyAt>save.LastMinute+rule.RegrowMinutes||result.nodes.ContainsKey(n.Id))return null;
                result.nodes.Add(n.Id,new Node{Material=n.Material,ReadyAt=n.ReadyAt});
            }
            result.lastMinute=save.LastMinute;result.wing=save.Wing;result.wingUpgrade=save.WingUpgrade;result.wingDurability=save.WingDurability;
            result.airLevel=save.AirLevel;result.airDurability=save.AirDurability;return result;
        }

        private static bool ValidGold(int gold)=>gold>=0&&gold<=RealmEconomy.MaxGold;
        private static bool ValidBag(Dictionary<string,int> bag)=>bag!=null&&bag.All(p=>p.Value>=0&&p.Value<=RealmEconomy.MaxHeroPerItem);
        private static int Quantity(Dictionary<string,int> bag,string id)=>bag!=null&&id!=null&&bag.TryGetValue(id,out int n)?n:0;
        private static bool Equipment(string item)=>RealmEconomy.Catalog.TryGetValue(item??"",out RealmMarketItem i)&&(i.Category=="weapon"||i.Category=="armor"||i.Category=="accessory");
        private static bool ValidWing(WingKind w)=>w>=WingKind.Light&&w<=WingKind.Heavy;
        private static bool ValidElement(CraftElement e)=>e>=CraftElement.Fire&&e<=CraftElement.Ward;
        private static bool ValidNodeId(string id)=>!string.IsNullOrEmpty(id)&&id.Length<=80&&id.All(c=>char.IsLetterOrDigit(c)||c=='_'||c=='-'||c==':');
        private static bool CanPay(Dictionary<string,int> bag,int gold,IReadOnlyDictionary<string,int> need,int fee)
            =>ValidBag(bag)&&ValidGold(gold)&&fee>=0&&gold>=fee&&need.All(p=>p.Value>0&&Quantity(bag,p.Key)>=p.Value);
        private static void Pay(Dictionary<string,int> bag,ref int gold,IReadOnlyDictionary<string,int> need,int fee)
        {
            foreach(var p in need){int rest=Quantity(bag,p.Key)-p.Value;if(rest==0)bag.Remove(p.Key);else bag[p.Key]=rest;}
            gold-=fee;
        }
        private static void Add(Dictionary<string,int> bag,string id,int count)=>bag[id]=Quantity(bag,id)+count;
        private static IReadOnlyDictionary<string,int> EmptyNeed()=>ReadNeed(new Dictionary<string,int>());
        private static IReadOnlyDictionary<string,int> ReadNeed(Dictionary<string,int> need)=>new ReadOnlyDictionary<string,int>(need);
        private static Dictionary<string,int> UpgradeNeed(string category,int next)
        {
            string primary=category=="weapon"?"iron_ingot":category=="armor"?"leather":"crystal";
            return new Dictionary<string,int>{{primary,next},{"nails",next},{"resin",(next+1)/2}};
        }
        private static int RepairFee(int durability,int maximum)=>durability>=maximum?0:4+2*((maximum-durability+9)/10);
        private static Dictionary<string,int> RepairNeed(string category,int durability,int maximum)
        {
            if(durability>=maximum)return new Dictionary<string,int>();
            string item=category=="weapon"||category=="tool"?"iron_ingot":category=="armor"?"leather":category=="wing"?"cloth":category=="air"?"glass":"crystal";
            return new Dictionary<string,int>{{item,Math.Max(1,(maximum-durability+24)/25)}};
        }
        private static IReadOnlyDictionary<string,GatherRule> BuildGatherRules()
        {
            var result=new Dictionary<string,GatherRule>(StringComparer.Ordinal);
            void G(string material,CraftTool tool,int qty,int wear,int regrow)=>result.Add(material,new GatherRule(material,tool,qty,wear,regrow));
            G("wood",CraftTool.Hatchet,2,2,90);G("iron_ore",CraftTool.Pickaxe,2,3,120);G("crystal",CraftTool.Pickaxe,1,4,180);
            G("stone",CraftTool.None,2,0,90);G("herbs",CraftTool.None,2,0,60);G("resin",CraftTool.Knife,1,2,90);
            G("leather",CraftTool.Knife,1,3,120);G("scales",CraftTool.Knife,1,2,120);G("web",CraftTool.Shears,1,2,90);
            G("grain",CraftTool.Sickle,2,2,60);G("pearl",CraftTool.Net,1,3,180);G("sand",CraftTool.Shovel,2,1,60);
            G("feathers",CraftTool.None,1,0,90);G("salt",CraftTool.None,2,0,60);G("charcoal",CraftTool.None,1,0,90);G("ash",CraftTool.None,1,0,90);
            return ReadGather(result);
        }
        private static IReadOnlyDictionary<string,GatherRule> ReadGather(Dictionary<string,GatherRule> source)=>new ReadOnlyDictionary<string,GatherRule>(source);
    }
}
