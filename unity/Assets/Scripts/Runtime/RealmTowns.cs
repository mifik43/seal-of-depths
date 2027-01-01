using System;
using System.Collections.Generic;

namespace SealUnity
{
    public sealed class TownResident
    {
        public readonly string Name,Role,Story,Material;
        public readonly int Amount,Reward;
        public TownResident(string name,string role,string story,string material,int amount,int reward)
        {Name=name;Role=role;Story=story;Material=material;Amount=amount;Reward=reward;}
    }
    public static class RealmTowns
    {
        public static readonly string[] Names={"Соляной Брод","Медовая застава","Ветровая пристань","Облачные сады","Жемчужный посад","Соляные купола","Рудный посад","Молотный гарнизон"};
        static readonly string[][] people={
            new[]{"Староста Савва","Лукерья","Фаддей","Макар","Анисья"},
            new[]{"Елисей","Дарья","Пахом","Никанор","Аграфена","Ефим","Кира","Варлаам"},
            new[]{"Птицевод Орлик","Лада","Яромир Ветров","Арсений","Илия"},
            new[]{"Вера","Викторин","Любава","Фрол","Игнат","Ратмир","Милена","Тихон"},
            new[]{"Ныряльщик Нерей","Пелагея","Амар","Полина","Ермак"},
            new[]{"Сольва","Илар","Ульяна","Ренат","Евдокия","Гаврила","Тамара","Гордей"},
            new[]{"Ратобор","Молчан","Устин","Злата","Янка"},
            new[]{"Мирон","Бажен","Василиса","Артемий","Клим","Дарина","Ильмар","Оксана"}
        };
        static readonly string[] roles={"староста","поставщик","лекарь","ремесленник","караульный","трактирщик","таможенник","летописец"};
        static readonly string[][] materials={
            new[]{"salt","iron_ore","herbs","wood","leather","grain","cloth","ash"},
            new[]{"grain","wood","herbs","cloth","leather","bread","salt","stone"},
            new[]{"feathers","cloth","herbs","web","wood","bread","crystal","glass"},
            new[]{"web","feathers","herbs","silk","crystal","glass","cloth","grain"},
            new[]{"pearl","scales","herbs","salt","wood","glass","sand","cloth"},
            new[]{"salt","scales","herbs","pearl","glass","sand","wood","cloth"},
            new[]{"iron_ore","charcoal","herbs","stone","wood","leather","iron_ingot","ash"},
            new[]{"iron_ingot","charcoal","herbs","stone","leather","wood","nails","crystal"}
        };
        static readonly string[] stories={"Тайная накладная старосты ведёт к кронской руде на границе.","На заставе ждут обоз и не хватает припасов.","Птицеводы предупреждают о разведчиках у Моста Ветров.","Садовые мастера готовят праздничные флаги.","Водолазы нашли следы поддельных договоров.","Купола требуют новых материалов после прилива.","Шахтёры ждут поставок, а проводники ищут пропавший отряд.","Гарнизон укрепляет створы, пока Крон готовит второй подъём."};
        public static Kingdom Realm(int town)=>(Kingdom)(town/2);
        public static int Population(int town)=>people[town].Length;
        public static int TravelMinutes(int town)=>town%2==0?12:24;
        public static TownResident Resident(int town,int index)
        {
            if(town<0||town>=8||index<0||index>=Population(town))throw new ArgumentOutOfRangeException();
            return new TownResident(RealmSkyNpcR2.TownDisplay(town,index,people[town][index],RealmSkyNpcR2.Active),roles[index],stories[town],materials[town][index],2+index%3,14+index*3);
        }
    }
    [Serializable] public sealed class TownErrandsSave
    {
        public int Version=1;
        public int[] State,Reputation;
    }
    public sealed class TownErrands
    {
        readonly int[,] state=new int[8,8];readonly int[] reputation=new int[8];
        public int Status(int town,int npc)=>state[town,npc];
        public int Reputation(int town)=>reputation[town];
        // 0 unavailable, 1 accepted, 2 completed, 3 missing materials, 4 already completed.
        public int Talk(int town,int npc,Dictionary<string,int> inventory)
        {
            if(town<0||town>=8||npc<0||npc>=RealmTowns.Population(town)||inventory==null)return 0;
            if(state[town,npc]==0){state[town,npc]=1;return 1;}
            if(state[town,npc]==2)return 4;
            var res=RealmTowns.Resident(town,npc);
            if(!inventory.TryGetValue(res.Material,out int count)||count<res.Amount)return 3;
            if(count==res.Amount)inventory.Remove(res.Material);else inventory[res.Material]=count-res.Amount;
            state[town,npc]=2;reputation[town]+=3;return 2;
        }
        public TownErrandsSave ExportState()
        {
            var flat=new int[64];
            for(int town=0;town<8;town++)for(int npc=0;npc<8;npc++)flat[town*8+npc]=state[town,npc];
            return new TownErrandsSave{State=flat,Reputation=(int[])reputation.Clone()};
        }
        public static TownErrands RestoreState(TownErrandsSave save)
        {
            if(save==null||save.Version!=1||save.State==null||save.State.Length!=64||save.Reputation==null||save.Reputation.Length!=8)return null;
            var result=new TownErrands();
            for(int town=0;town<8;town++)
            {
                int completed=0;
                for(int npc=0;npc<8;npc++)
                {
                    int status=save.State[town*8+npc];
                    if(status<0||status>2||(npc>=RealmTowns.Population(town)&&status!=0))return null;
                    result.state[town,npc]=status;
                    if(status==2)completed++;
                }
                if(save.Reputation[town]!=3*completed)return null;
                result.reputation[town]=save.Reputation[town];
            }
            return result;
        }
    }

    public enum DamageKind { Physical, Heavy, Fire, Water, Light, Wind }
    public static class RealmCombatRules
    {
        public static float Vulnerability(Kingdom k,DamageKind kind)
        {
            if(k==Kingdom.Earth&&kind==DamageKind.Water||k==Kingdom.Sky&&kind==DamageKind.Heavy||
                k==Kingdom.Water&&kind==DamageKind.Fire||k==Kingdom.Underground&&kind==DamageKind.Light)return 1.30f;
            return 1f;
        }
        public static DamageKind DefaultDamage(RealmClass c,bool magic)=>magic?(c==RealmClass.Shaman?DamageKind.Water:c==RealmClass.Healer?DamageKind.Light:DamageKind.Fire):c==RealmClass.Tank?DamageKind.Heavy:DamageKind.Physical;
        public static float DodgeCost(int agility)=>Math.Max(12,22-(agility-5)*.8f);
        public static float DodgeDuration(int agility)=>Math.Min(.48f,.27f+(agility-5)*.013f);
        public static float AttackCooldown(int agility,bool duelist,bool magic)=>magic?.8f:Math.Max(.24f,(duelist?.34f:.48f)-(agility-5)*.009f);
        public static int DeathXpLoss(int xp,int goal)=>Math.Min(Math.Max(0,xp),Math.Max(1,goal/10));
    }
}
