using System;
using System.Collections.Generic;
namespace SealUnity {
    // Approved R2 Japanese display names; stable signed IDs/variants/town/slot never change.
    // Review-only namespace, staged separately from signed AuthoredHumans resources.
    public static class RealmSkyNpcR2 {
        public const string ResourceRoot="Sky0596/AuthoredHumans/";
        public readonly struct Row {
            public readonly string Id,Legacy,Japanese,Role;
            public readonly int Variant,Town,Slot,City,Node;
            public readonly bool Female,Powerful;
            public Row(string id,string old,string name,string role,int variant,int town,int slot,bool female,bool powerful,int city,int node){
                Id=id;Legacy=old;Japanese=name;Role=role;Variant=variant;Town=town;Slot=slot;Female=female;Powerful=powerful;City=city;Node=node;
            }
        }
        static readonly Row[] rows={
            new Row("sky_sirin","Сирин","Харуто Аояма","Посланец Белогорья",40,-1,0,false,false,0,25),
            new Row("sky_zarya","Заря","Акари Фудзимото","Торговка",41,-1,1,true,false,0,11),
            new Row("sky_lyra","Лира","Мэй Нисикава","Вышивальщица",42,-1,2,true,false,0,17),
            new Row("sky_feofan","Отец Феофан","Рэн Такахаси","Лекарь",43,-1,3,false,false,0,16),
            new Row("sky_selena","Селена","Юи Хосино","Ювелир",44,-1,4,true,false,0,18),
            new Row("wind_0","Птицевод Орлик","Дайти Хаяси","Староста",45,2,0,false,true,1,42),
            new Row("wind_1","Лада","Рин Кавамура","Поставщик",46,2,1,true,false,1,53),
            new Row("wind_2","Яромир Ветров","Кэндзи Ватанабэ","Лекарь",47,2,2,false,false,1,47),
            new Row("wind_3","Арсений","Ицуки Накамура","Ремесленник",48,2,3,false,false,1,46),
            new Row("wind_4","Илия","Рику Сайто","Караульный",49,2,4,false,false,1,48),
            new Row("cloud_0","Вера","Саюри Танака","Староста",50,3,0,true,true,2,59),
            new Row("cloud_1","Викторин","Кайто Симидзу","Поставщик",51,3,1,false,false,2,76),
            new Row("cloud_2","Любава","Мидори Кобаяси","Лекарь",52,3,2,true,false,2,62),
            new Row("cloud_3","Фрол","Хироси Ямамото","Ремесленник",53,3,3,false,false,2,63),
            new Row("cloud_4","Игнат","Тома Исикава","Караульный",54,3,4,false,false,2,64),
            new Row("cloud_5","Ратмир","Масато Иноуэ","Трактирщик",55,3,5,false,false,2,65),
            new Row("cloud_6","Милена","Нацуми Като","Таможенница",56,3,6,true,false,2,66),
            new Row("cloud_7","Тихон","Сюн Абэ","Летописец",57,3,7,false,false,2,67),
            new Row("sky_aurel","Аурел","Сора Минамото","Смотритель воздушного причала",58,-1,5,false,false,0,22),
            new Row("sky_nadezhda","Надежда","Хана Мори","Горожанка",59,-1,6,true,false,0,33),
            new Row("sky_velimir","Велимир","Такуми Куросава","Небесный дворянин",60,-1,7,false,true,0,1),
            new Row("sky_maryan","Марьяна","Аои Мацуда","Горожанка",61,-1,8,true,false,0,36)
        };
        public static IEnumerable<Row> Rows {get{foreach(var r in rows)yield return r;}}
        public static bool ById(string id,out Row row){foreach(var r in rows)if(string.Equals(r.Id,id,StringComparison.Ordinal)){row=r;return true;}row=default;return false;}
        public static bool ByVariant(int variant,out Row row){foreach(var r in rows)if(r.Variant==variant){row=r;return true;}row=default;return false;}
        public static bool ByTown(int town,int slot,out Row row){foreach(var r in rows)if(r.Town==town&&r.Slot==slot){row=r;return true;}row=default;return false;}
        public static bool BySkyAlias(string display,out Row row){
            foreach(var r in rows)if(string.Equals(r.Legacy,display,StringComparison.Ordinal)||string.Equals(r.Japanese,display,StringComparison.Ordinal)){row=r;return true;}
            string id=display=="Торговка Заря"||display=="Торговка Акари Фудзимото"?"sky_zarya":
                display=="Лира · вышивальщица"||display=="Мэй Нисикава · вышивальщица"?"sky_lyra":
                display=="Отец Феофан · лекарь"||display=="Рэн Такахаси · лекарь"?"sky_feofan":
                display=="Селена · ювелир"||display=="Юи Хосино · ювелир"?"sky_selena":null;
            return ById(id,out row);
        }
        public static string Display(string id,string fallback,bool active)=>active&&ById(id,out var r)?r.Japanese:fallback;
        public static string TownDisplay(int town,int slot,string fallback,bool active)=>active&&ByTown(town,slot,out var r)?r.Japanese:fallback;
        public static string MarketId(string id)=>id=="sky_market"?"sky_zarya":id=="lyra"?"sky_lyra":id=="feofan"?"sky_feofan":id=="selena"?"sky_selena":null;
        public static string MarketDisplay(string economyId,string fallback,bool active){
            if(!active||!ById(MarketId(economyId),out var r))return fallback;
            return economyId=="sky_market"?"Торговка "+r.Japanese:economyId=="lyra"?r.Japanese+" · вышивальщица":economyId=="feofan"?r.Japanese+" · лекарь":r.Japanese+" · ювелир";
        }
        public static string RecruiterDisplay(string fallback,bool active)=>Display("sky_sirin",fallback,active);
        public static IEnumerable<string> RequiredFiles(Row row){
            for(int i=0;i<3;i++)yield return ResourceRoot+row.Id+"_lod"+i;
            yield return ResourceRoot+row.Id+"_blink";
            yield return ResourceRoot+row.Id+"_wingwrap";
        }
        public static bool Validate(Func<string,bool> nativeResource,Func<int,int,bool> node){
            if(nativeResource==null||node==null)return false;
            var ids=new HashSet<string>(StringComparer.Ordinal);var names=new HashSet<string>(StringComparer.Ordinal);
            var variants=new HashSet<int>();var slots=new HashSet<string>();var islands=new HashSet<string>();
            foreach(var r in rows){
                if(!ids.Add(r.Id)||!names.Add(r.Japanese)||!variants.Add(r.Variant)||!slots.Add(r.Town+":"+r.Slot)||!islands.Add(r.City+":"+r.Node)||!node(r.City,r.Node))return false;
                foreach(string file in RequiredFiles(r))if(!nativeResource(file))return false;
            }
            return ids.Count==22;
        }
        // Default always inactive; require explicit release-stage compile symbol and
        // real validated native resources + precise layout. Controller must not
        // auto-enable based on file presence alone.
        public static string RootForVariant(int variant,string legacyRoot)=>Active&&ByVariant(variant,out _)?ResourceRoot:legacyRoot;
        public static bool Active {get;private set;}
        internal static bool TryActivate(bool stageAuthorized,bool nativeQaPassed,Func<string,bool> resource,Func<int,int,bool> node){
#if SEAL_SKY_0596_NPC_STAGE
            Active=stageAuthorized&&nativeQaPassed&&Validate(resource,node);return Active;
#else
            Active=false;return false;
#endif
        }
#if SEAL_SKY_0596_CLOSED_QA
        // Actual native resource validation in the separate synthetic QA app.
        // Never reinterpret this as a production approval/receipt.
        internal static bool TryActivateClosedQa(Func<string,bool> resource,Func<int,int,bool> node){
            Active=RealmSkyClosedQaPermit.SessionReady&&Validate(resource,node);return Active;
        }
#endif
        internal static void Deactivate(){Active=false;}
        // Per-city planner: move/claim existing stable actors only; no duplicates.
        public sealed class ClaimSet {
            readonly int city;readonly HashSet<string> ids=new HashSet<string>(StringComparer.Ordinal);
            public ClaimSet(int cityIndex){city=cityIndex;}
            public bool TryClaim(string id,out Row r){if(!ById(id,out r)||r.City!=city)return false;return ids.Add(id);}
            public bool TryClaimExistingEconomy(string id,out Row r)=>TryClaim(MarketId(id),out r);
            public int Count=>ids.Count;
        }
    }
}
