using System;
namespace SealUnity {
    // Immutable identity table for all planned Earth residents. Existing actor IDs and quest indices are preserved.
    public static class RealmEarthNpcRoster {
        public readonly struct Entry {
            public readonly RealmAuthoredHuman.Variant Variant;public readonly string Id,Name,Role;public readonly int Town,Slot;public readonly bool Female;
            public Entry(RealmAuthoredHuman.Variant v,string id,string name,string role,int town,int slot,bool female){Variant=v;Id=id;Name=name;Role=role;Town=town;Slot=slot;Female=female;}
        }
        public static readonly Entry[] Entries={
            new Entry(RealmAuthoredHuman.Variant.EarthRecruiter,"earth_recruiter","Иван Береслав","Капитан-вербовщик",-1,0,false),
            new Entry(RealmAuthoredHuman.Variant.EarthEnvoyPeace,"earth_envoy_peace","Мстислав Ратников","Посланец мира",-1,1,false),
            new Entry(RealmAuthoredHuman.Variant.EarthEnvoyWar,"earth_envoy_war","Всеволод Яров","Посланец войны",-1,2,false),
            new Entry(RealmAuthoredHuman.Variant.EarthEnvoyEmperor,"earth_envoy_emperor","Родион Златов","Посланец реставрации",-1,3,false),
            new Entry(RealmAuthoredHuman.Variant.Salt0,"salt_0","Староста Савва","Староста",0,0,false),
            new Entry(RealmAuthoredHuman.Variant.Salt1,"salt_1","Лукерья","Поставщик",0,1,true),
            new Entry(RealmAuthoredHuman.Variant.Salt2,"salt_2","Фаддей","Лекарь",0,2,false),
            new Entry(RealmAuthoredHuman.Variant.Salt3,"salt_3","Макар","Ремесленник",0,3,false),
            new Entry(RealmAuthoredHuman.Variant.Salt4,"salt_4","Анисья","Караульная",0,4,true),
            new Entry(RealmAuthoredHuman.Variant.Honey0,"honey_0","Елисей","Староста",1,0,false),
            new Entry(RealmAuthoredHuman.Variant.Honey1,"honey_1","Дарья","Поставщик",1,1,true),
            new Entry(RealmAuthoredHuman.Variant.Honey2,"honey_2","Пахом","Лекарь",1,2,false),
            new Entry(RealmAuthoredHuman.Variant.Honey3,"honey_3","Никанор","Ремесленник",1,3,false),
            new Entry(RealmAuthoredHuman.Variant.Honey4,"honey_4","Аграфена","Караульная",1,4,true),
            new Entry(RealmAuthoredHuman.Variant.Honey5,"honey_5","Ефим","Трактирщик",1,5,false),
            new Entry(RealmAuthoredHuman.Variant.Honey6,"honey_6","Кира","Таможенница",1,6,true),
            new Entry(RealmAuthoredHuman.Variant.Honey7,"honey_7","Варлаам","Летописец",1,7,false),
            new Entry(RealmAuthoredHuman.Variant.EarthTikhon,"earth_tikhon","Тихон Писарев","Таможенный писарь",-1,-1,false),
            new Entry(RealmAuthoredHuman.Variant.EarthMiroslava,"earth_miroslava","Мирослава Лебедева","Горожанка",-1,-1,true),
            new Entry(RealmAuthoredHuman.Variant.SaltStorekeeper,"salt_storekeeper","Григорий Солин","Смотритель склада",0,-1,false),
            new Entry(RealmAuthoredHuman.Variant.SaltPotter,"salt_potter","Пелагея Гончарова","Гончарка",0,-1,true),
            new Entry(RealmAuthoredHuman.Variant.SaltClerk,"salt_clerk","Степан Книжник","Волостной писарь",0,-1,false),
            new Entry(RealmAuthoredHuman.Variant.SaltGranary,"salt_granary","Роман Зернов","Амбарщик",0,-1,false),
            new Entry(RealmAuthoredHuman.Variant.HoneyBeekeeper,"honey_beekeeper","Мелания Медникова","Пасечница",1,-1,true),
            new Entry(RealmAuthoredHuman.Variant.HoneyBaker,"honey_baker","Ольга Хлебникова","Пекарь",1,-1,true),
            new Entry(RealmAuthoredHuman.Variant.HoneyMiller,"honey_miller","Антип Мельников","Мельник",1,-1,false),
        };
        public static bool IsNew(RealmAuthoredHuman.Variant v)=>Find(v,out _);
        public static bool IsFemale(RealmAuthoredHuman.Variant v)=>Find(v,out var e)&&e.Female;
        public static string Stem(RealmAuthoredHuman.Variant v)=>Find(v,out var e)?e.Id:null;
        public static bool Find(RealmAuthoredHuman.Variant v,out Entry e){foreach(var q in Entries)if(q.Variant==v){e=q;return true;}e=default;return false;}
        public static bool Find(string id,out Entry e){foreach(var q in Entries)if(q.Id==id){e=q;return true;}e=default;return false;}
        public static RealmAuthoredHuman.Variant TownVariant(int town,int index){foreach(var e in Entries)if(e.Town==town&&e.Slot==index)return e.Variant;return RealmAuthoredHuman.Variant.Legacy;}
        public static RealmAuthoredHuman.Variant Envoy(int faction)=>TownVariant(-1,faction);
        public static string EnvoyName(int faction)=>Find(Envoy(faction),out var e)?e.Name:"Посланец Сената";
    }
}
