using UnityEngine;
namespace SealUnity
{
    // Named civilian characters at real existing buildings. No quests, prices,
    // service menus or inventory side effects are introduced.
    public static class RealmEarthNewResidents
    {
        public const string PortId="zlatovenets_savva_rechnoy",StableId="zlatovenets_borislav_konyuhov";
        public const string PortName="Савва Речной",StableName="Борислав Конюхов";
        public const string PharmacyId="zlatovenets_aglaya_travnikova",BathId="zlatovenets_evdokia_beregova";
        public const string PharmacyName="Аглая Травникова",BathName="Евдокия Берегова";
        public const string PharmacyGreeting="Сушу целебные травы и держу порядок в аптеке. За водой и свежими листьями хожу по утрам.";
        public const string BathGreeting="В банном дворе всегда есть заботы: бельё, чистая вода и тепло. Заходи поздороваться, путник.";
        public static readonly Vector3 PharmacyHome=new Vector3(62.1f,0,-111.7f);
        public static readonly Vector3 BathHome=new Vector3(-118f,0,-114.5f);
        public const string PortGreeting="Здесь разгружаем товар у реки Златицы. Гляди под ноги, на пристани всегда людно.";
        public const string StableGreeting="За повозками и конями нужен уход. Здесь я присматриваю за конюшней и двором.";
        public static readonly Vector3 PortHome=new Vector3(195.7f,0,-36.8f);
        public static readonly Vector3 StableHome=new Vector3(-184,0,49.5f);
        public static bool Describe(string id,out string name,out string greeting){
            if(id==RealmEarthFishmonger.Id){name=RealmEarthFishmonger.Name;greeting=RealmEarthFishmonger.Greeting;return true;}
            if(id==PortId){name=PortName;greeting=PortGreeting;return true;}
            if(id==StableId){name=StableName;greeting=StableGreeting;return true;}
            if(id==PharmacyId){name=PharmacyName;greeting=PharmacyGreeting;return true;}
            if(id==BathId){name=BathName;greeting=BathGreeting;return true;}
            if(RealmEarthNpcRoster.Find(id,out var e)&&e.Slot<0){
                name=e.Name;
                switch(e.Id){
                    case "earth_tikhon":greeting="Слежу за дорожными грамотами и записями торговцев.";break;
                    case "earth_miroslava":greeting="Как хорошо вечером у фонтанов! В этом квартале я часто гуляю.";break;
                    case "salt_storekeeper":greeting="После дождя соль надо накрывать. С утра проверяю все мешки.";break;
                    case "salt_potter":greeting="Глина из-под брода хороша. Обожгу новые кувшины, когда печь прогреется.";break;
                    case "salt_clerk":greeting="Записываю приход обозов и письма жителей. Всё должно быть в порядке.";break;
                    case "salt_granary":greeting="Амбар стоит на камнях, чтобы зерно не сырело от земли.";break;
                    case "honey_beekeeper":greeting="Пчёлы знают дорогу лучше любого путника. Весной береги цветущие травы.";break;
                    case "honey_baker":greeting="Хлеб испечён с самого утра. У мельника опять мешок муки ждёт разгрузки.";break;
                    case "honey_miller":greeting="Сегодня ветер подходящий: жернова работают ровно. Проверяю лестницу и крылья.";break;
                    default:greeting="Добрый день, путник.";break;
                }return true;
            }
            name=greeting="";return false;
        }
        public static bool Known(string id)=>Describe(id,out _,out _);
        public static bool KnownInArea(string id,DemoArea area){
            if(RealmEarthNpcRoster.Find(id,out var e)&&e.Slot<0)
                return area==(e.Town==0?DemoArea.SaltFord:e.Town==1?DemoArea.HoneyOutpost:DemoArea.EarthCapital);
            return area==DemoArea.EarthCapital&&Known(id);
        }
        public static void Build(DemoBootstrap game,DemoPalette palette,Transform root)
        {
            BuildOne(game,palette,root,RealmEarthNewCivicsArt.PackhouseName,PortId,PortName,"портовый грузчик",PortHome,RealmAuthoredHuman.Variant.PortWorker,0);
            BuildOne(game,palette,root,RealmEarthNewCivicsArt.StableName,StableId,StableName,"конюший",StableHome,RealmAuthoredHuman.Variant.Stablekeeper,180);
            BuildOne(game,palette,root,RealmEarthNewCivicsArt.PharmacyName,PharmacyId,PharmacyName,"аптекарь",PharmacyHome,RealmAuthoredHuman.Variant.Pharmacist,90);
            BuildOne(game,palette,root,RealmEarthNewCivicsArt.BathName,BathId,BathName,"хозяйка бани",BathHome,RealmAuthoredHuman.Variant.Bathkeeper,-90);
            BuildOne(game,palette,root,RealmEarthNewCivicsArt.WestOfficeName,"earth_tikhon","Тихон Писарев","таможенный писарь",new Vector3(-204.5f,0,39.2f),RealmAuthoredHuman.Variant.EarthTikhon,0,.7f);
            BuildOne(game,palette,root,RealmEarthUrbanArt.NorthPlaza,"earth_miroslava","Мирослава Лебедева","горожанка",new Vector3(-36,0,65),RealmAuthoredHuman.Variant.EarthMiroslava,90,.7f);

        }
        public static void BuildMinor(DemoBootstrap game,DemoPalette palette,Transform root,int town)
        {
            if(town!=0&&town!=1)return;
            foreach(var plot in RealmEarthMinorTownAssets.Plots){
                if(plot.Town!=town)continue;
                string id=plot.Kind=="saltshed"?"salt_storekeeper":plot.Kind=="villagepottery"?"salt_potter":plot.Kind=="gildedoffice"?"salt_clerk":plot.Kind=="raisedgranary"?"salt_granary":plot.Kind=="honeyhouse"?"honey_beekeeper":plot.Kind=="villagebakery"?"honey_baker":"honey_miller";
                if(!RealmEarthNpcRoster.Find(id,out var e))continue;
                // All seven stand off the service lane, on the entrance side,
                // bounded short routines remain away from actual walls.
                float z=plot.Position.z+(plot.Kind=="postmill"?2.0f:-1.6f);
                BuildOne(game,palette,root,plot.Name,e.Id,e.Name,e.Role,new Vector3(24f,0,z),e.Variant,90,.55f);
            }
        }
        static void BuildOne(DemoBootstrap game,DemoPalette palette,Transform root,string building,string id,string name,string role,Vector3 position,RealmAuthoredHuman.Variant variant,float yaw,float radius=1.10f)
        {
            if(!root.Find(building)||root.Find(id)||!RealmAuthoredHuman.TryGet(variant,palette,out _))return;
            var n=Geometry.Group(id,root,position);n.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var rig=Geometry.Group(name+" · индивидуальная модель",n.transform,Vector3.zero).transform;
            var avatar=RealmVisualAvatar.Build(rig,palette,false,RealmVisualAvatar.Style.Artisan,variant);
            if(!avatar.UsesAuthoredHuman){n.SetActive(false);UnityEngine.Object.Destroy(n);return;}
            var talk=DemoInteractable.Bind(n,DemoInteraction.CitizenTalk,name+" · "+role,Vector3.up,new Vector3(1.0f,2.1f,1.1f));talk.npcId=id;
            var body=n.AddComponent<CapsuleCollider>();body.center=new Vector3(0,.875f,0);body.radius=.29f;body.height=1.75f;
            RealmTownActor.Bind(n,game,avatar,rig,id,false,false,radius);
        }
    }
}
