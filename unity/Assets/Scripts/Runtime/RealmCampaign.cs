using System;

namespace SealUnity
{
    // Player-authored world canon. Unlocks and one-time rewards are independent
    // of scenery, so entering another area cannot grant a relic or duplicate XP.
    public static class RealmLore
    {
        public const string Title="Печать Четырёх Царств";
        public const string Prologue="В год Великого Разлома император Светомир I ушёл в Провал Короля и не вернулся. Сенат подписывает указы от имени пропавшего. Крон-Чернобог поднял легионы, а Небо и Вода вступили в войну. У Пепельного Столба заключили Пепельное перемирие. Теперь четыре посланца ждут новобранцев на нейтральном Перекрёстке Вербовщиков.";
        public static string Recruiter(Kingdom k)=>k==Kingdom.Earth?"Иван Береслав":k==Kingdom.Sky?"Сирин":k==Kingdom.Water?"Айгуль Приливная":"Кром";
        public static string RecruiterRank(Kingdom k)=>k==Kingdom.Earth?"Ротмистр Тайной канцелярии":k==Kingdom.Sky?"Крылатый дьяк":k==Kingdom.Water?"Шаманка":"Тяжёлый страж";
        public static string Dungeon(Kingdom k)=>k==Kingdom.Earth?"Провал Короля":k==Kingdom.Sky?"Небесная Кузня":k==Kingdom.Water?"Затонувший Сенат":"Крон-Литейня";
        public static string Boss(Kingdom k)=>k==Kingdom.Earth?"Тень Регента":k==Kingdom.Sky?"Падший Звонарь":k==Kingdom.Water?"Канцлер-Утопленник":"Молотобоец Крона";
        public static string Mission(Kingdom k)=>k==Kingdom.Earth?"Печать на указе":k==Kingdom.Sky?"Первый взмах":k==Kingdom.Water?"Соль на печати":"Укрепить створ";
        public static string Briefing(Kingdom k)=>k==Kingdom.Earth?"Сенат скрывает следы пустого трона. Забери печать из Провала Короля.":k==Kingdom.Sky?"Кто-то превращает крылья в оружие. Найди Падшего Звонаря в Небесной Кузне.":k==Kingdom.Water?"Приливные врата открывают изнутри. Найди морской договор у Канцлера-Утопленника.":"Литейня готовит второй подъём. Сокруши броню Молотобойца и забери часть печати.";
        public static string Region(int i)=>i==0?"Перекрёсток Вербовщиков":i==1?"Пепельная степь":i==2?"Осколки Неба":i==3?"Коралловые Соборы":"Корневые Шахты";
        public static string FieldMission(Kingdom k)=>k==Kingdom.Earth?"Свидетель из кургана":k==Kingdom.Sky?"Карта в перьях":k==Kingdom.Water?"Раковина-свидетель":"Слепой проводник";
        public static string Evidence(Kingdom k)=>k==Kingdom.Earth?"Свидетель утверждает, что под Пепельным Столбом видели чиновника Сената.":k==Kingdom.Sky?"Старая карта указывает на трещину под дворцом.":k==Kingdom.Water?"На раковине оттиснут герб Земного царства.":"Проводник видел первый трон Земли в глубоких шахтах.";
        public static string BossMechanic(Kingdom k)=>k==Kingdom.Earth?"Теневая волна — отойди от кольца":k==Kingdom.Sky?"Быстрые взмахи — уклоняйся":k==Kingdom.Water?"Прилив — следи за воздухом":"Броня восстанавливается — дождись открытого окна";
    }

    public sealed class RealmCampaign
    {
        readonly bool[] briefing=new bool[4],fragments=new bool[4],evidence=new bool[4];
        readonly int[] reputation=new int[4];
        public int Parts{get{int n=0;foreach(bool found in fragments)if(found)n++;return n;}}
        public bool SealComplete=>Parts==4;
        public bool Briefed(Kingdom k)=>briefing[(int)k];
        public bool HasFragment(Kingdom k)=>fragments[(int)k];
        public bool HasEvidence(Kingdom k)=>evidence[(int)k];
        public int Reputation(Kingdom k)=>reputation[(int)k];
        public bool Accept(Kingdom k,bool enlisted){if(!enlisted||Briefed(k))return false;briefing[(int)k]=true;return true;}
        public bool Recover(Kingdom k,bool guardianDefeated)
        {
            if(!guardianDefeated||!Briefed(k)||HasFragment(k))return false;
            fragments[(int)k]=true;reputation[(int)k]+=25;return true;
        }
        public bool Discover(Kingdom k,bool enlisted)
        {
            if(!enlisted||HasEvidence(k))return false;
            evidence[(int)k]=true;reputation[(int)k]+=10;return true;
        }
        public string Quest(Kingdom k)=>SealComplete?"Дело №1: все четыре фрагмента найдены":!Briefed(k)?"Поручение: "+RealmLore.Mission(k):!HasFragment(k)?"В данж: "+RealmLore.Dungeon(k):"Фрагмент найден · Печать "+Parts+"/4";
    }
}
