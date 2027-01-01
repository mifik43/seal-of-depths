using System;
namespace SealUnity {
    // Stable visual identities: no quest, economy or save identifiers changed.
    public static class RealmSkyNpcRoster {
        public readonly struct Entry {
            public readonly RealmAuthoredHuman.Variant Variant;public readonly string Id,LegacyName,Role;public string Name=>RealmSkyNpcR2.Display(Id,LegacyName,RealmSkyNpcR2.Active);public readonly int Town,Slot;public readonly bool Female,Powerful;
            public Entry(RealmAuthoredHuman.Variant v,string id,string name,string role,int town,int slot,bool female,bool powerful){Variant=v;Id=id;LegacyName=name;Role=role;Town=town;Slot=slot;Female=female;Powerful=powerful;}
        }
        public static readonly Entry[] Entries={
            new Entry(RealmAuthoredHuman.Variant.SkySirin,"sky_sirin","Сирин","Посланец Белогорья",-1,0,false,false),
            new Entry(RealmAuthoredHuman.Variant.SkyZarya,"sky_zarya","Заря","Торговка",-1,1,true,false),
            new Entry(RealmAuthoredHuman.Variant.SkyLyra,"sky_lyra","Лира","Вышивальщица",-1,2,true,false),
            new Entry(RealmAuthoredHuman.Variant.SkyFeofan,"sky_feofan","Отец Феофан","Лекарь",-1,3,false,false),
            new Entry(RealmAuthoredHuman.Variant.SkySelena,"sky_selena","Селена","Ювелир",-1,4,true,false),
            new Entry(RealmAuthoredHuman.Variant.Wind0,"wind_0","Птицевод Орлик","Староста",2,0,false,true),
            new Entry(RealmAuthoredHuman.Variant.Wind1,"wind_1","Лада","Поставщик",2,1,true,false),
            new Entry(RealmAuthoredHuman.Variant.Wind2,"wind_2","Яромир Ветров","Лекарь",2,2,false,false),
            new Entry(RealmAuthoredHuman.Variant.Wind3,"wind_3","Арсений","Ремесленник",2,3,false,false),
            new Entry(RealmAuthoredHuman.Variant.Wind4,"wind_4","Илия","Караульный",2,4,false,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud0,"cloud_0","Вера","Староста",3,0,true,true),
            new Entry(RealmAuthoredHuman.Variant.Cloud1,"cloud_1","Викторин","Поставщик",3,1,false,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud2,"cloud_2","Любава","Лекарь",3,2,true,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud3,"cloud_3","Фрол","Ремесленник",3,3,false,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud4,"cloud_4","Игнат","Караульный",3,4,false,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud5,"cloud_5","Ратмир","Трактирщик",3,5,false,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud6,"cloud_6","Милена","Таможенница",3,6,true,false),
            new Entry(RealmAuthoredHuman.Variant.Cloud7,"cloud_7","Тихон","Летописец",3,7,false,false),
            new Entry(RealmAuthoredHuman.Variant.SkyAurel,"sky_aurel","Аурел","Смотритель воздушного причала",-1,5,false,false),
            new Entry(RealmAuthoredHuman.Variant.SkyNadezhda,"sky_nadezhda","Надежда","Горожанка",-1,6,true,false),
            new Entry(RealmAuthoredHuman.Variant.SkyVelimir,"sky_velimir","Велимир","Небесный дворянин",-1,7,false,true),
            new Entry(RealmAuthoredHuman.Variant.SkyMaryan,"sky_maryan","Марьяна","Горожанка",-1,8,true,false),
        };
        // Measured per approved authored body using the production folded
        // geometry and an independent surface collision check. Extra 15 mm
        // motion allowance; unlisted avatars keep their measured fallback.
        public static float FoldedBackClearance(RealmAuthoredHuman.Variant v,float fallback){
            switch(v){
                case RealmAuthoredHuman.Variant.Cloud1:
                case RealmAuthoredHuman.Variant.Cloud2:
                case RealmAuthoredHuman.Variant.Cloud3:
                case RealmAuthoredHuman.Variant.Cloud4:
                case RealmAuthoredHuman.Variant.Cloud5:
                case RealmAuthoredHuman.Variant.Cloud7:
                case RealmAuthoredHuman.Variant.SkyAurel:
                case RealmAuthoredHuman.Variant.SkyFeofan:
                case RealmAuthoredHuman.Variant.SkyMaryan:
                case RealmAuthoredHuman.Variant.SkySelena:
                case RealmAuthoredHuman.Variant.SkySirin:
                case RealmAuthoredHuman.Variant.SkyVelimir:
                case RealmAuthoredHuman.Variant.SkyZarya:
                case RealmAuthoredHuman.Variant.Wind0:
                case RealmAuthoredHuman.Variant.Wind2:
                case RealmAuthoredHuman.Variant.Wind3:
                case RealmAuthoredHuman.Variant.Wind4:
                    return 0.025f;
                case RealmAuthoredHuman.Variant.Cloud0:
                case RealmAuthoredHuman.Variant.SkyLyra:
                case RealmAuthoredHuman.Variant.SkyNadezhda:
                case RealmAuthoredHuman.Variant.Wind1:
                    return 0.040f;
                case RealmAuthoredHuman.Variant.Cloud6:
                    return 0.045f;
                default:return fallback;
            }
        }
        public static bool IsNew(RealmAuthoredHuman.Variant v)=>Find(v,out _);
        public static bool IsFemale(RealmAuthoredHuman.Variant v)=>Find(v,out var e)&&e.Female;
        public static string Stem(RealmAuthoredHuman.Variant v)=>Find(v,out var e)?e.Id:null;
        public static bool Find(RealmAuthoredHuman.Variant v,out Entry e){foreach(var q in Entries)if(q.Variant==v){e=q;return true;}e=default;return false;}
        public static RealmAuthoredHuman.Variant TownVariant(int town,int index){foreach(var e in Entries)if(e.Town==town&&e.Slot==index)return e.Variant;return RealmAuthoredHuman.Variant.Legacy;}
        public static RealmAuthoredHuman.Variant MarketVariant(string id)=>id=="sky_market"?RealmAuthoredHuman.Variant.SkyZarya:id=="lyra"?RealmAuthoredHuman.Variant.SkyLyra:id=="feofan"?RealmAuthoredHuman.Variant.SkyFeofan:id=="selena"?RealmAuthoredHuman.Variant.SkySelena:RealmAuthoredHuman.Variant.Legacy;
    }
}
