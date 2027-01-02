using System;

namespace SealUnity
{
    public enum Kingdom { Earth, Sky, Water, Underground }
    public enum RealmClass { Warrior, Mage, Archer, Healer, Tank, Shaman, Duelist }
    public enum WingKind { None, Light, Royal, Heavy }
    public static class RealmRules
    {
        public const int BaseStat=5;
        public const float MaxStamina=150f;
        // Same per-second running cost and recovery; only the total capacity changes.
        public static float AdvanceGroundStamina(float value,float seconds,bool running)
            =>Math.Max(0f,Math.Min(MaxStamina,value+seconds*(running?-19f:13f)));
        public static bool CanCastMagic(RealmClass c)=>c==RealmClass.Mage||c==RealmClass.Healer||c==RealmClass.Shaman;
        public static string Name(Kingdom k)=>k==Kingdom.Sky?"Небесное":k==Kingdom.Water?"Водное":k==Kingdom.Underground?"Подземное":"Земное";
        public static string Capital(Kingdom k)=>k==Kingdom.Sky?"Белогорье":k==Kingdom.Water?"Лазуреград":k==Kingdom.Underground?"Глубинный Кронштадт":"Златовенец";
        public static string ClassName(RealmClass c)=>c==RealmClass.Mage?"Маг":c==RealmClass.Archer?"Лучник":c==RealmClass.Healer?"Лекарь":c==RealmClass.Tank?"Тяжёлый страж":c==RealmClass.Shaman?"Шаман":c==RealmClass.Duelist?"Фехтовальщик":"Воин";
        public static string WingName(WingKind k)=>k==WingKind.Light?"Лёгкие":k==WingKind.Royal?"Княжеские":k==WingKind.Heavy?"Усиленные":"Нет";
        public static bool Native(Kingdom k,RealmClass c)=>
            k==Kingdom.Earth&&(c==RealmClass.Warrior||c==RealmClass.Mage)||
            k==Kingdom.Sky&&(c==RealmClass.Archer||c==RealmClass.Healer)||
            k==Kingdom.Water&&(c==RealmClass.Shaman||c==RealmClass.Duelist)||
            k==Kingdom.Underground&&c==RealmClass.Tank;
        public static int Bonus(Kingdom k,RealmClass c)=>Native(k,c)?10:0;
        public static float Breath(Kingdom k)=>k==Kingdom.Water?240:k==Kingdom.Sky?30:60;
        public static bool InnateFlight(Kingdom k)=>k==Kingdom.Sky;
        public static bool CanSwim(Kingdom k)=>k!=Kingdom.Underground;
        public static int Weight(Kingdom k)=>k==Kingdom.Underground?3:k==Kingdom.Sky?1:2;
        public static bool CanFly(Kingdom realm,WingKind wing)=>(int)wing>=1&&(int)wing<=3&&(int)wing>=Weight(realm);
        public static int WingPrice(WingKind wing)=>wing==WingKind.Light?30:wing==WingKind.Royal?60:wing==WingKind.Heavy?100:0;
        public static int ClassStatBonus(RealmClass c,int index)
        {
            if(c==RealmClass.Archer)return index==1||index==3?1:0;
            if(c==RealmClass.Healer||c==RealmClass.Shaman)return index==2||index==3?1:0;
            return index==(c==RealmClass.Duelist?1:c==RealmClass.Mage?2:0)?2:0;
        }
        public static string Traits(Kingdom k)=>k==Kingdom.Sky?"Родные лучники и лекари · свободный полёт · дыхание 30 с":k==Kingdom.Water?"Шаманы и фехтовальщики · дыхание 240 с":k==Kingdom.Underground?"Тяжёлые стражи · ходьба по дну · усиленные крылья":"Воины и маги · дыхание 60 с";
        public static string Specialty(RealmClass c)=>c==RealmClass.Archer?"Дальний обычный выстрел":c==RealmClass.Healer?"Заклинание восстановления":c==RealmClass.Tank?"Дополнительное здоровье и защита":c==RealmClass.Duelist?"Быстрая лёгкая атака":c==RealmClass.Mage?"Усиленная боевая магия":c==RealmClass.Shaman?"Смешанная магия и лёгкое оружие":"Сильный удар в ближнем бою";
    }
    public sealed class RealmCharacter
    {
        public Kingdom Origin{get;}
        public RealmClass Class{get;}
        public int Strength{get;}
        public int Agility{get;}
        public int Intellect{get;}
        public int Awareness{get;}
        public WingKind Wings{get;private set;}
        public int InitialBonus=>RealmRules.Bonus(Origin,Class);
        public RealmCharacter(Kingdom origin, RealmClass cls,int[] distributed)
        {
            if(!Enum.IsDefined(typeof(Kingdom),origin)||!Enum.IsDefined(typeof(RealmClass),cls)||distributed==null||distributed.Length!=4)
                throw new ArgumentException("Invalid hero");
            int sum=0;foreach(int p in distributed){if(p<0||p>10)throw new ArgumentException("Invalid stat points");sum+=p;}
            if(sum!=RealmRules.Bonus(origin,cls))throw new ArgumentException("Distribute exactly the origin bonus");
            Origin=origin;Class=cls;Strength=RealmRules.BaseStat+RealmRules.ClassStatBonus(cls,0)+distributed[0];Agility=RealmRules.BaseStat+RealmRules.ClassStatBonus(cls,1)+distributed[1];
            Intellect=RealmRules.BaseStat+RealmRules.ClassStatBonus(cls,2)+distributed[2];Awareness=RealmRules.BaseStat+RealmRules.ClassStatBonus(cls,3)+distributed[3];
            Wings=origin==Kingdom.Sky?WingKind.Light:WingKind.None;
        }
        public bool Equip(WingKind wing){if(!RealmRules.CanFly(Origin,wing))return false;Wings=wing;return true;}
    }
}
