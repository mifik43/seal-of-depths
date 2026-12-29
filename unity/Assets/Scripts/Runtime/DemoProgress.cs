using System;
using System.Collections.Generic;
using System.Linq;

namespace SealUnity
{
    // JsonUtility-compatible local character snapshot. No Unity references,
    // dictionary serialization, online credentials or server wallet imports.
    [Serializable] public sealed class DemoProgressSave
    {
        public int Version=1;
        public Kingdom Origin;
        public RealmClass Class;
        public int[] Distributed;
        public int[] Talents; // optional on 0.12 saves
        public bool HuntActive,HuntClaimed;public long HuntDay;public int HuntKills;
        public WingKind Wings;
        public bool Enlisted,Accepted,SealFound,Completed,AmberFound,AmberDelivered;
        public int FrontierKills,Gold,Level,Xp,SkillPoints,Strength,Hp,Mana,BasePotions;
        public string EquippedWeapon,EquippedArmor;
        public RealmEconomyCount[] Inventory;
        public PlayerCraftingSave Crafting;
    }

    // Independent demo state. Deliberately never reads or writes production saves.
    public sealed class DemoProgress
    {
        public RealmCharacter Character {get;private set;}
        public Dictionary<string,int> Inventory {get;}=new Dictionary<string,int>();
        public PlayerCrafting Crafting {get;private set;}=new PlayerCrafting();
        public const int MaxLevel=10000,MaxBasePotions=99;
        public bool LearnCraft(RealmProfession profession,RealmEconomy economy,string trainer,Kingdom at)
        {int gold=Gold;if(!Crafting.TryLearn(profession,economy,trainer,at,ref gold))return false;Gold=gold;return true;}
        public bool CraftItem(string recipe,out CraftResult result)
        {
            result=null;var r=System.Linq.Enumerable.FirstOrDefault(RealmEconomy.Recipes,v=>v.Id==recipe);
            if(r==null)return false;
            foreach(var need in r.Need)if(IsEquipped(need.Key)&&Inventory.TryGetValue(need.Key,out int n)&&n<=need.Value)return false;
            int gold=Gold;if(!Crafting.TryCraft(recipe,Inventory,ref gold,out result))return false;Gold=gold;return true;
        }
        public bool CraftBuyTool(CraftTool tool){int gold=Gold;if(!Crafting.TryBuyTool(tool,ref gold))return false;Gold=gold;return true;}
        public bool CraftRepairTool(CraftTool tool){int gold=Gold;if(!Crafting.TryRepairTool(tool,Inventory,ref gold))return false;Gold=gold;return true;}
        public bool CraftUpgrade(string item){int gold=Gold;if(!Crafting.TryUpgradeGear(item,Inventory,ref gold))return false;Gold=gold;return true;}
        public bool CraftRepair(string item){int gold=Gold;if(!Crafting.TryRepairGear(item,Inventory,ref gold))return false;Gold=gold;return true;}
        public bool CraftEnchant(string item,CraftElement element){int gold=Gold;if(!Crafting.TryEnchantGear(item,element,Inventory,ref gold))return false;Gold=gold;return true;}
        public bool UpgradeWing(){int gold=Gold;if(Character==null||!Crafting.TryUpgradeWings(Character.Origin,Character.Wings,Inventory,ref gold))return false;Gold=gold;return true;}
        public bool RepairWing(){int gold=Gold;if(Character==null||!Crafting.TryRepairWings(Character.Wings,Inventory,ref gold))return false;Gold=gold;return true;}
        public bool UpgradeAir(){int gold=Gold;if(!Crafting.TryUpgradeAirGear(Inventory,ref gold))return false;Gold=gold;return true;}
        public bool RepairAir(){int gold=Gold;if(!Crafting.TryRepairAirGear(Inventory,ref gold))return false;Gold=gold;return true;}
        public int ApplyDeath(){int loss=RealmCombatRules.DeathXpLoss(Xp,XpGoal);Xp-=loss;Crafting.WearGear(EquippedArmor,Inventory,6);Crafting.WearGear(EquippedWeapon,Inventory,4);return loss;}
        public Dictionary<string,int> DropCorpse()
        {
            var result=new Dictionary<string,int>();foreach(var pair in new List<KeyValuePair<string,int>>(Inventory)){
                if(!RealmEconomy.Catalog.TryGetValue(pair.Key,out var item)||!item.Tradable||item.Attack>0||item.Defense>0)continue;
                result[pair.Key]=pair.Value;Inventory.Remove(pair.Key);
            }
            return result;
        }
        public bool Buy(RealmEconomy world,string npc,Kingdom k,string item,int qty,int reputation)
        {int gold=Gold;if(!world.TryBuy(npc,k,item,qty,Inventory,ref gold,reputation))return false;Gold=gold;return true;}
        public bool Sell(RealmEconomy world,string npc,Kingdom k,string item,int qty)
        {if(IsEquipped(item)&&Inventory.TryGetValue(item,out int n)&&qty>=n)return false;int gold=Gold;if(!world.TrySell(npc,k,item,qty,Inventory,ref gold))return false;Gold=gold;Crafting.ForgetMissingGear(Inventory);return true;}
        public string EquippedWeapon{get;private set;}
        public string EquippedArmor{get;private set;}
        public bool IsEquipped(string item)=>!string.IsNullOrEmpty(item)&&(EquippedWeapon==item||EquippedArmor==item);
        public int EquipmentAttack=>Crafting.EffectiveAttack(EquippedWeapon,Inventory);
        public int EquipmentDefense=>Crafting.EffectiveDefense(EquippedArmor,Inventory);
        public bool ApplyItem(string item)
        {
            if(!Inventory.TryGetValue(item,out int n)||n<=0||!RealmEconomy.Catalog.TryGetValue(item,out var entry))return false;
            if(entry.Healing>0){if(!Heal(entry.Healing))return false;if(n==1)Inventory.Remove(item);else Inventory[item]=n-1;return true;}
            if(entry.Attack>0){EquippedWeapon=EquippedWeapon==item?null:item;return true;}
            if(entry.Defense>0){EquippedArmor=EquippedArmor==item?null:item;return true;}
            return false;
        }
        public bool GrantMaterials(Dictionary<string,int> stock)
        {int gold=Gold;if(!RealmEconomy.TryGrantReward(Inventory,ref gold,stock,0))return false;Gold=gold;return true;}
        public bool HuntActive{get;private set;}
        public bool HuntClaimed{get;private set;}
        public long HuntDay{get;private set;}
        public int HuntKills{get;private set;}
        public const int HuntGoal=3,HuntRewardXp=140,HuntRewardGold=90;
        public bool AcceptHunt(long minutes){
            if(Character==null||!Enlisted||minutes<0||minutes>1000000000||HuntActive||HuntClaimed&&minutes/1440<=HuntDay)return false;
            HuntDay=minutes/1440;HuntActive=true;HuntClaimed=false;HuntKills=0;return true;
        }
        public bool RecordHuntKill(){
            if(!HuntActive||HuntKills>=HuntGoal)return false;HuntKills++;return true;
        }
        public bool ClaimHunt(long minutes){
            if(!HuntActive||HuntKills!=HuntGoal||HuntClaimed||minutes<0||minutes>1000000000||minutes/1440<HuntDay)return false;
            HuntDay=minutes/1440;HuntActive=false;HuntClaimed=true;Reward(HuntRewardXp,HuntRewardGold);return true;
        }
        public bool Enlisted {get;private set;}
        public bool Enlist(Kingdom k){if(Character==null||k!=Character.Origin||Enlisted)return false;Enlisted=true;Reward(10,15);return true;}
        public bool Choose(RealmCharacter c){if(c==null||Character!=null)return false;Character=c;Crafting.SyncWing(c.Wings);GrantMaterials(new Dictionary<string,int>{{"leather",3},{"wood",3},{"herbs",3}});Restore();return true;}
        public bool BuyWings(WingKind wing){
            if(Character==null||(int)wing<=(int)Character.Wings||!RealmRules.CanFly(Character.Origin,wing)||Gold<RealmRules.WingPrice(wing))return false;
            if(!Character.Equip(wing))return false;Gold-=RealmRules.WingPrice(wing);Crafting.SyncWing(wing);return true;
        }
        public bool Accepted { get; private set; }
        public bool SealFound { get; private set; }
        public bool Completed { get; private set; }
        public int FrontierKills {get;private set;}
        public bool AmberFound {get;private set;}
        public bool AmberDelivered {get;private set;}
        public void FrontierKill(){FrontierKills=Math.Min(2,FrontierKills+1);}
        public bool VaultUnlocked=>Completed&&FrontierKills>=2;
        public bool RecoverAmber(){if(!VaultUnlocked||AmberFound)return false;AmberFound=true;CreditGold(60);return true;}
        public bool DeliverAmber(){if(!AmberFound||AmberDelivered)return false;AmberDelivered=true;Reward(140,90);return true;}
        public string FrontierQuest=>!Completed?"Сначала верни печать Арине":FrontierKills<2?"Берёзовая слобода: победить разведчиков "+FrontierKills+"/2":!AmberFound?"Янтарная обитель: сокрушить стража":!AmberDelivered?"Отнести янтарь Арине":"Янтарь возвращён!";
        public int Gold { get; private set; }
        public int Level { get; private set; }=1;
        public int Xp { get; private set; }
        public int XpGoal => 80+Level*20;
        public int SkillPoints { get; private set; }
        public int Strength { get; private set; }=0;
        public const int TalentCount=12;
        readonly int[] talents=new int[TalentCount];
        public static readonly string[] TalentNames={"Мощь","Стойкость","Разум","Ловкость","Оружейник","Доспех","Чародей","Точность","Берсерк","Несокрушимый","Архимаг","Вихрь"};
        public static readonly string[] TalentEffects={"+3 физ. урона","+12 здоровья","+8 маны","−1 сила на уворот","+4 физ. урона","+2 защиты","+5 маг. урона","+2% крит. шанс","+5 физ. урона","+20 здоровья","+7 маг. урона","−3% задержки атаки"};
        public int TalentRank(int i)=>i>=0&&i<TalentCount?talents[i]:0;
        public static int TalentCap(int i)=>i<4?MaxLevel-1:5;
        public static int TalentLevel(int i)=>i<4?1:i<8?3:7;
        public bool CanLearnTalent(int i)=>Character!=null&&i>=0&&i<TalentCount&&SkillPoints>0&&Level>=TalentLevel(i)&&talents[i]<TalentCap(i)&&(i<4||talents[i-4]>0);
        public bool LearnTalent(int i){
            if(!CanLearnTalent(i))return false;
            int hp=MaxHp,mp=MaxMana;talents[i]++;SkillPoints--;
            if(!Defeated)Hp+=MaxHp-hp;Mana+=MaxMana-mp;return true;
        }
        public int PhysicalTalentDamage=>talents[0]*3+talents[4]*4+talents[8]*5;
        public int MagicTalentDamage=>talents[6]*5+talents[10]*7;
        public int TalentDefense=>talents[5]*2;
        public float TalentCritical=>talents[7]*.02f;
        public float TalentAttackScale=>1-talents[11]*.03f;
        public float TalentDodgeDiscount=>Math.Min(6,talents[3]);

        public int MaxHp => 100+(Level-1)*15+(Character!=null&&Character.Class==RealmClass.Tank?35:0)+talents[1]*12+talents[9]*20;
        public int Hp { get; private set; }=100;
        public int MaxMana => 60+(Level-1)*5+(Character!=null?(Character.Intellect-5)*3:0)+talents[2]*8;
        public int Mana { get; private set; }=60;
        int basePotions=3;
        public int Potions=>basePotions+(Inventory.TryGetValue("healing_potion",out int n)?n:0);
        public bool Defeated => Hp<=0;
        public bool Accept()
        {
            if (Accepted) return false;
            Accepted = true;
            return true;
        }
        public bool OpenChest()
        {
            if (!Accepted || SealFound) return false;
            SealFound = true;
            CreditGold(25);
            return true;
        }
        public bool Complete()
        {
            if (!Accepted || !SealFound || Completed) return false;
            Completed = true;
            CreditGold(30);
            return true;
        }
        public void Reward(int xp,int gold)
        {
            if(xp<0||gold<0)return;
            CreditGold(gold);
            long total=(long)Xp+xp;
            while(Level<MaxLevel&&total>=XpGoal){total-=XpGoal;Level++;SkillPoints++;Restore();}
            Xp=(int)Math.Min(total,XpGoal-1L);
        }
        void CreditGold(int amount){Gold=(int)Math.Min(RealmEconomy.MaxGold,(long)Gold+amount);}
        public bool TrainStrength()
        {
            if(SkillPoints<=0)return false;SkillPoints--;Strength+=2;return true;
        }
        public void Hurt(int damage){Hp=Math.Max(0,Hp-Math.Max(0,damage));}
        public bool SpendMana(int amount){if(amount<0||Mana<amount)return false;Mana-=amount;return true;}
        public bool DrinkPotion(){if(Potions<=0||Hp>=MaxHp||Defeated)return false;if(Inventory.TryGetValue("healing_potion",out int n)&&n>0){if(n==1)Inventory.Remove("healing_potion");else Inventory["healing_potion"]=n-1;}else basePotions--;Hp=Math.Min(MaxHp,Hp+45);return true;}
        public bool BuyPotion(){if(Gold<12||basePotions>=MaxBasePotions)return false;Gold-=12;basePotions++;return true;}
        public void Restore(){Hp=MaxHp;Mana=MaxMana;}
        public bool Heal(int amount){if(amount<=0||Defeated||Hp>=MaxHp)return false;Hp=Math.Min(MaxHp,Hp+amount);return true;}

        public DemoProgressSave ExportState()
        {
            if(Character==null)return null;
            var distributed=new[]{Character.Strength,Character.Agility,Character.Intellect,Character.Awareness};
            for(int i=0;i<distributed.Length;i++)distributed[i]-=RealmRules.BaseStat+RealmRules.ClassStatBonus(Character.Class,i);
            var crafting=Crafting.ExportState();
            // Stale external market/deposit bindings must never be exported.
            // Do not mutate the running hero as a side effect of a save.
            crafting.Gear=crafting.Gear.Where(g=>Inventory.TryGetValue(g.Id,out int n)&&n>0).ToArray();
            return new DemoProgressSave
            {
                Origin=Character.Origin,Class=Character.Class,Distributed=distributed,Wings=Character.Wings,Talents=(int[])talents.Clone(),
                HuntActive=HuntActive,HuntClaimed=HuntClaimed,HuntDay=HuntDay,HuntKills=HuntKills,
                Enlisted=Enlisted,Accepted=Accepted,SealFound=SealFound,Completed=Completed,
                AmberFound=AmberFound,AmberDelivered=AmberDelivered,FrontierKills=FrontierKills,
                Gold=Gold,Level=Level,Xp=Xp,SkillPoints=SkillPoints,Strength=Strength,Hp=Hp,Mana=Mana,BasePotions=basePotions,
                EquippedWeapon=EquippedWeapon??string.Empty,EquippedArmor=EquippedArmor??string.Empty,
                Inventory=Inventory.OrderBy(p=>p.Key,StringComparer.Ordinal).Select(p=>new RealmEconomyCount{Item=p.Key,Count=p.Value}).ToArray(),
                Crafting=crafting
            };
        }
        // Validate into a fresh object. Never call Choose/Enlist/Reward/
        // Complete/GrantMaterials during restore, as they award actual loot.
        // A failed restore therefore leaves the caller's prior hero intact.
        public static DemoProgress RestoreState(DemoProgressSave save)
        {
            if(save==null||save.Version!=1||save.Distributed==null||save.Distributed.Length!=4||
                !Enum.IsDefined(typeof(Kingdom),save.Origin)||!Enum.IsDefined(typeof(RealmClass),save.Class)||
                !Enum.IsDefined(typeof(WingKind),save.Wings)||save.Gold<0||save.Gold>RealmEconomy.MaxGold||
                save.Level<1||save.Level>MaxLevel||save.Xp<0||save.Xp>=80+save.Level*20||
                save.SkillPoints<0||save.SkillPoints>=save.Level||save.Strength<0||save.Strength%2!=0||
                save.HuntDay<0||save.HuntDay>694444||save.HuntKills<0||save.HuntKills>HuntGoal||
                save.HuntActive&&save.HuntClaimed||save.HuntClaimed&&save.HuntKills!=HuntGoal||!save.HuntActive&&!save.HuntClaimed&&(save.HuntDay!=0||save.HuntKills!=0)||
                (save.HuntActive||save.HuntClaimed)&&!save.Enlisted||
                save.FrontierKills<0||save.FrontierKills>2||save.BasePotions<0||save.BasePotions>MaxBasePotions||
                save.SealFound&&!save.Accepted||save.Completed&&!save.SealFound||
                save.FrontierKills>0&&!save.Completed||save.AmberFound&&(!save.Completed||save.FrontierKills<2)||
                save.AmberDelivered&&!save.AmberFound||save.Inventory==null||
                save.Inventory.Length>RealmEconomy.Catalog.Count||save.Crafting==null)return null;
            RealmCharacter hero;
            try{hero=new RealmCharacter(save.Origin,save.Class,(int[])save.Distributed.Clone());}
            catch(ArgumentException){return null;}
            if(save.Wings!=hero.Wings&&(save.Wings==WingKind.None||!hero.Equip(save.Wings)))return null;
            var result=new DemoProgress{Character=hero,Level=save.Level};
            var ranks=save.Talents??new int[TalentCount];
            if(ranks.Length!=TalentCount)return null;
            long spent=save.Strength/2L+save.SkillPoints;
            for(int i=0;i<TalentCount;i++){
                if(ranks[i]<0||ranks[i]>TalentCap(i)||ranks[i]>0&&(save.Level<TalentLevel(i)||i>=4&&ranks[i-4]==0))return null;
                spent+=ranks[i];result.talents[i]=ranks[i];
            }
            if(spent!=save.Level-1)return null;
            if(save.Hp<0||save.Hp>result.MaxHp||save.Mana<0||save.Mana>result.MaxMana)return null;
            foreach(var entry in save.Inventory)
            {
                if(entry==null||entry.Item==null||!RealmEconomy.Catalog.ContainsKey(entry.Item)||
                    entry.Count<1||entry.Count>RealmEconomy.MaxHeroPerItem||result.Inventory.ContainsKey(entry.Item))return null;
                result.Inventory.Add(entry.Item,entry.Count);
            }
            string weapon=string.IsNullOrEmpty(save.EquippedWeapon)?null:save.EquippedWeapon;
            string armor=string.IsNullOrEmpty(save.EquippedArmor)?null:save.EquippedArmor;
            if(weapon!=null&&(!result.Inventory.ContainsKey(weapon)||RealmEconomy.Catalog[weapon].Attack<=0)||
                armor!=null&&(!result.Inventory.ContainsKey(armor)||RealmEconomy.Catalog[armor].Defense<=0||RealmEconomy.Catalog[armor].Attack>0))return null;
            var crafting=PlayerCrafting.RestoreState(save.Crafting,result.Inventory,hero.Wings);
            if(crafting==null)return null;
            result.Crafting=crafting;
            result.HuntActive=save.HuntActive;result.HuntClaimed=save.HuntClaimed;result.HuntDay=save.HuntDay;result.HuntKills=save.HuntKills;
            result.Enlisted=save.Enlisted;result.Accepted=save.Accepted;result.SealFound=save.SealFound;
            result.Completed=save.Completed;result.FrontierKills=save.FrontierKills;
            result.AmberFound=save.AmberFound;result.AmberDelivered=save.AmberDelivered;
            result.Gold=save.Gold;result.Xp=save.Xp;result.SkillPoints=save.SkillPoints;result.Strength=save.Strength;
            result.Hp=save.Hp;result.Mana=save.Mana;result.basePotions=save.BasePotions;
            result.EquippedWeapon=weapon;result.EquippedArmor=armor;
            return result;
        }
        public string Quest => !Accepted ? "Поговори с хранительницей Ариной" :
            !SealFound ? "Войди в руины и отыщи печать" :
            !Completed ? "Вернись к Арине с печатью" : "Печать возвращена!";
    }
}
