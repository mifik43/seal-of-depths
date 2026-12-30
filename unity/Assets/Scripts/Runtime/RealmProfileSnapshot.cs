using System;

namespace SealUnity
{
    public enum HeroProfilePage { Overview, Talents, Journey }
    public readonly struct HeroMilestone
    {
        public readonly string Title,Detail;
        public readonly int Current,Total;
        public HeroMilestone(string title,string detail,int current,int total)
        {Title=title;Detail=detail;Current=Math.Max(0,Math.Min(total,current));Total=Math.Max(1,total);}
        public bool Complete=>Current==Total;
        public float Fraction=>Current/(float)Total;
    }

    /// Read-only presentation of the current character. There is deliberately
    /// no achievement persistence, reward grant, fictitious rank or completion
    /// percentage; every count comes from the existing character/campaign state.
    public sealed class RealmProfileSnapshot
    {
        public readonly string Name,ClassName,KingdomName,Weapon,Armor,Wings;
        public readonly int Level,Gold,Hp,MaxHp,Mana,MaxMana,Xp,XpGoal,SkillPoints;
        public readonly int Strength,Agility,Intellect,Awareness,EquipmentAttack,Defense;
        public readonly HeroMilestone[] Journey;
        static string GearName(string key)=>!string.IsNullOrEmpty(key)&&RealmEconomy.Catalog.TryGetValue(key,out var item)?item.Name:"Не надето";
        RealmProfileSnapshot(DemoProgress p,RealmCampaign campaign,string name)
        {
            var c=p.Character;
            Name=string.IsNullOrWhiteSpace(name)?"Герой":name;
            ClassName=RealmRules.ClassName(c.Class);KingdomName=RealmRules.Name(c.Origin)+" царство";
            Weapon=GearName(p.EquippedWeapon);Armor=GearName(p.EquippedArmor);Wings=RealmRules.WingName(c.Wings);
            Level=p.Level;Gold=p.Gold;Hp=p.Hp;MaxHp=p.MaxHp;Mana=p.Mana;MaxMana=p.MaxMana;Xp=p.Xp;XpGoal=p.XpGoal;SkillPoints=p.SkillPoints;
            Strength=c.Strength+p.Strength;Agility=c.Agility;Intellect=c.Intellect;Awareness=c.Awareness;
            EquipmentAttack=p.EquipmentAttack;Defense=p.EquipmentDefense+p.TalentDefense;
            int talents=0,professions=0,evidence=0;
            for(int i=0;i<DemoProgress.TalentCount;i++)if(p.TalentRank(i)>0)talents++;
            foreach(var profession in PlayerCrafting.Professions)if(p.Crafting.Learned(profession))professions++;
            if(campaign!=null)for(int i=0;i<4;i++)if(campaign.HasEvidence((Kingdom)i))evidence++;
            int hunt=p.HuntActive||p.HuntClaimed?p.HuntKills:0;
            Journey=new[]{
                new HeroMilestone("Присяга",p.Enlisted?"Присяга принята":"Посланец царства",p.Enlisted?1:0,1),
                new HeroMilestone("Печать царств","Части древней печати",campaign?.Parts??0,4),
                new HeroMilestone("Свидетельства","Сведения четырёх земель",evidence,4),
                new HeroMilestone("Речная Гавань","Возвращение печати и янтаря",(p.Completed?1:0)+(p.AmberDelivered?1:0),2),
                new HeroMilestone("Сенат",campaign!=null&&campaign.Party!=SenateParty.None?"Партия выбрана":"Выбор после сбора печати",campaign!=null&&campaign.Party!=SenateParty.None?1:0,1),
                new HeroMilestone("Таланты","Открытые узлы дерева",talents,DemoProgress.TalentCount),
                new HeroMilestone("Ремесла","Изученные профессии",professions,PlayerCrafting.Professions.Count),
                new HeroMilestone("Охота",p.HuntClaimed?"Награда получена":p.HuntActive?(p.HuntKills==DemoProgress.HuntGoal?"Цель выполнена · за наградой":"Текущий заказ"):"Нет активного заказа",hunt,DemoProgress.HuntGoal)
            };
        }
        public static RealmProfileSnapshot Read(DemoProgress p,RealmCampaign campaign,string name)=>p?.Character==null?null:new RealmProfileSnapshot(p,campaign,name);
    }
}
