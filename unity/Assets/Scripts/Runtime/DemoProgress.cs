using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Independent demo state. Deliberately never reads or writes production saves.
    public sealed class DemoProgress
    {
        public RealmCharacter Character {get;private set;}
        public Dictionary<string,int> Inventory {get;}=new Dictionary<string,int>();
        public PlayerCrafting Crafting {get;}=new PlayerCrafting();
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
        public bool RecoverAmber(){if(!VaultUnlocked||AmberFound)return false;AmberFound=true;Gold+=60;return true;}
        public bool DeliverAmber(){if(!AmberFound||AmberDelivered)return false;AmberDelivered=true;Reward(140,90);return true;}
        public string FrontierQuest=>!Completed?"Сначала верни печать Арине":FrontierKills<2?"Берёзовая слобода: победить разведчиков "+FrontierKills+"/2":!AmberFound?"Янтарная обитель: сокрушить стража":!AmberDelivered?"Отнести янтарь Арине":"Янтарь возвращён!";
        public int Gold { get; private set; }
        public int Level { get; private set; }=1;
        public int Xp { get; private set; }
        public int XpGoal => 80+Level*20;
        public int SkillPoints { get; private set; }
        public int Strength { get; private set; }=0;
        public int MaxHp => 100+(Level-1)*15+(Character!=null&&Character.Class==RealmClass.Tank?35:0);
        public int Hp { get; private set; }=100;
        public int MaxMana => 60+(Level-1)*5+(Character!=null?(Character.Intellect-5)*3:0);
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
            Gold += 25;
            return true;
        }
        public bool Complete()
        {
            if (!Accepted || !SealFound || Completed) return false;
            Completed = true;
            Gold += 30;
            return true;
        }
        public void Reward(int xp,int gold)
        {
            if(xp<0||gold<0)return;
            Gold+=gold; Xp+=xp;
            while(Xp>=XpGoal){Xp-=XpGoal;Level++;SkillPoints++;Restore();}
        }
        public bool TrainStrength()
        {
            if(SkillPoints<=0)return false;SkillPoints--;Strength+=2;return true;
        }
        public void Hurt(int damage){Hp=Math.Max(0,Hp-Math.Max(0,damage));}
        public bool SpendMana(int amount){if(amount<0||Mana<amount)return false;Mana-=amount;return true;}
        public bool DrinkPotion(){if(Potions<=0||Hp>=MaxHp||Defeated)return false;if(Inventory.TryGetValue("healing_potion",out int n)&&n>0){if(n==1)Inventory.Remove("healing_potion");else Inventory["healing_potion"]=n-1;}else basePotions--;Hp=Math.Min(MaxHp,Hp+45);return true;}
        public bool BuyPotion(){if(Gold<12)return false;Gold-=12;basePotions++;return true;}
        public void Restore(){Hp=MaxHp;Mana=MaxMana;}
        public bool Heal(int amount){if(amount<=0||Defeated||Hp>=MaxHp)return false;Hp=Math.Min(MaxHp,Hp+amount);return true;}
        public string Quest => !Accepted ? "Поговори с хранительницей Ариной" :
            !SealFound ? "Войди в руины и отыщи печать" :
            !Completed ? "Вернись к Арине с печатью" : "Печать возвращена!";
    }
}
