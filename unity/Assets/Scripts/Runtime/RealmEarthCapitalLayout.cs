using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Compact v2 Earth capital: approved 460x380m layout, metre-scale authored assets.
    // The historic province coordinate stays 400; this logical capital has
    // its own isolated scene origin. No other realm's origin or enum changes.
    public static class RealmEarthCapitalLayout
    {
        public const int Version=2;
        public const float WorldOriginX=4000f, Width=460f, Depth=380f;
        public const float HalfX=230f, HalfZ=190f, OuterHalfX=260f, OuterNorth=280f, OuterSouth=-280f;
        public const float RiverHalf=12f,BridgeHalf=22f,RiverBed=-1.65f,WaterSurface=-.12f,BridgeTop=.045f,WallHeight=12f;
        public const float BridgeCrown=5f,BridgeFlatHalf=6f,ChannelHalf=5f,GateOpenHalf=7f;
        public const float DockXMin=200f,DockXMax=220f,DockZMax=18f,WharfZMin=-23f,WharfZMax=-6f;
        public const float BoatLength=10f,BoatBeam=3.4f,BoatDraft=.7f,BoatAirDraft=3f;
        public readonly struct Point {public readonly float X,Z; public Point(float x,float z){X=x;Z=z;}}
        public readonly struct Plot
        {
            public readonly string Id,Name,Kind;public readonly float X,Z,Width,Depth;
            public Plot(string id,string name,string kind,float x,float z,float w,float d) {Id=id;Name=name;Kind=kind;X=x;Z=z;Width=w;Depth=d;}
            public bool Contains(float x,float z)=>Math.Abs(x-X)<=Width*.5f&&Math.Abs(z-Z)<=Depth*.5f;
            public Point Center=>new Point(X,Z);
        }
        public readonly struct RoadSegment
        {
            public readonly Point A,B;public readonly float Width;
            public RoadSegment(float x,float z,float x2,float z2,float w){A=new Point(x,z);B=new Point(x2,z2);Width=w;}
            public bool Contains(float x,float z){
                float a=B.X-A.X,b=B.Z-A.Z,ds=a*a+b*b;if(ds<.001f)return false;
                float t=Math.Max(0,Math.Min(1,((x-A.X)*a+(z-A.Z)*b)/ds));
                float dx=x-(A.X+t*a),dz=z-(A.Z+t*b);
                return dx*dx+dz*dz<=Width*Width*.25f;
            }
        }
        public readonly struct Bridge {public readonly float X,Width;public Bridge(float x,float w){X=x;Width=w;}}
        public static readonly Point Spawn=new Point(-33,-61),Revive=new Point(-120,41),ProvinceArrival=new Point(412,0);
        public static readonly Point Recruiter=new Point(-37,-67),Temple=new Point(-120,64),Auction=new Point(-62,-101),Hunt=new Point(-48,-166);
        public static readonly Point TempleWaystone=new Point(-130,52.1f);
        public static readonly Point ProvinceExit=new Point(-20,-180),ProvincePortal=new Point(400,-3);
        public static readonly Point[] RegionPortals={new Point(183,94),new Point(-11,-177),new Point(-216,45),new Point(220,-68)};
        public static readonly Point[] CapitalPortals={new Point(85,60),new Point(98,60),new Point(111,60)};
        public static readonly Point[] Envoys={new Point(-13,68),new Point(-13,76),new Point(-23,76)};
        public static readonly Point NorthFountain=new Point(-23,65),SouthFountain=new Point(-62,-71);
        public static readonly Point[] Wharves={new Point(125,-12),new Point(204,-12)};
        public static readonly Point[] BridgesAccess={new Point(-155,0),new Point(-20,0),new Point(90,0),new Point(158,0)};
        public static readonly IReadOnlyList<Bridge> Bridges=Array.AsReadOnly(new[]{new Bridge(-155,10),new Bridge(-20,12),new Bridge(90,10),new Bridge(158,10)});
        public static readonly Point[] Towers={new Point(-230,-190),new Point(-230,190),new Point(230,-190),new Point(230,190),new Point(-120,190),new Point(120,190),new Point(-120,-190),new Point(120,-190),new Point(-230,100),new Point(-230,-100),new Point(230,100),new Point(230,-100)};
        public static readonly Point[] LandGates={new Point(-20,190),new Point(-20,-190),new Point(-230,45),new Point(230,-68)};
        public static readonly Point[] RiverGates={new Point(-230,0),new Point(230,0)};
        public static readonly Point[] SmallTownReserves={new Point(-160,-132),new Point(-153,-132),new Point(-146,-132),new Point(-139,-132),new Point(-160,-142),new Point(-153,-142),new Point(-146,-142),new Point(-139,-142)};
        public static readonly IReadOnlyList<Plot> Plots=Array.AsReadOnly(new[]{
            new Plot("САД-1","Дворцовый сад","garden",-125f,151f,44f,52f),
            new Plot("САД-2","Тихий сад у храма","garden",-122f,103f,34f,36f),
            new Plot("САД-3","Верхний сад","garden",187f,132f,38f,34f),
            new Plot("САД-4","Сад ремесленников","garden",154f,-139f,34f,32f),
            new Plot("Р1","Жилой массив I","residential",-197f,-149f,36f,62f),
            new Plot("Р2","Ремесленный посад: мастерские и жильё по рядам, резерв","residential",110f,-91f,35f,40f),
            new Plot("Р3","Жилой массив II: резерв, плотность не финальная","residential",39f,-149f,40f,45f),
            new Plot("Б1","Императорский дворец","existing",-20f,135f,120f,80f),
            new Plot("ПЛ-1","Дворцовая площадь с фонтаном","plaza",-20f,62f,108f,44f),
            new Plot("Б2","Особняк №1","existing",63f,157f,18f,16f),
            new Plot("Б3","Особняк №2","new",126f,157f,18f,16f),
            new Plot("Б4","Особняк №3","new",92f,123f,18f,16f),
            new Plot("Б5","Особняк №4 (резерв)","reserve",124f,123f,18f,16f),
            new Plot("Б6","Имперская гостиница","existing",94f,157f,18f,18f),
            new Plot("К1","Северная колокольня","existing",62f,91f,12f,12f),
            new Plot("Т","Храм Возрождения","existing",-120f,64f,40f,30f),
            new Plot("Б7","Конюшня и ремонт повозок","new",-189f,58f,32f,24f),
            new Plot("Б8","Казармы / стража","new",-190f,94f,34f,20f),
            new Plot("Л","Внешнее летное поле 90×70","landing",-167f,237f,90f,70f),
            new Plot("Ц-ГРУППА","Порталы столиц","portal",98f,60f,58f,27f),
            new Plot("ПМ","Площадь порталов малых городов","portal",-149f,-137f,34f,38f),
            new Plot("Б9","Гостиный двор (крытый рынок)","existing",-110f,-64f,28f,24f),
            new Plot("ПЛ-2","Южная площадь с фонтаном","plaza",-62f,-71f,32f,30f),
            new Plot("А","Аукцион","existing",-62f,-101f,20f,16f),
            new Plot("Рын","Торговая площадь","market",19f,-72f,52f,42f),
            new Plot("Л1","Товар","stall",0f,-64f,8f,7f),
            new Plot("Л2","Рыба","stall",12f,-64f,8f,7f),
            new Plot("Л3","Ремонт","stall",24f,-64f,8f,7f),
            new Plot("Л4","Столяр","stall",36f,-64f,8f,7f),
            new Plot("Л5","Повар","stall",6f,-82f,8f,7f),
            new Plot("Л6","Лекарь","stall",18f,-82f,8f,7f),
            new Plot("Л7","Портной","stall",30f,-82f,8f,7f),
            new Plot("Б10","Кузница Гурта","existing",84f,-52f,17f,14f),
            new Plot("Б11","Аптека","new",55f,-108f,20f,18f),
            new Plot("Б12","Ателье Марфы","new",57f,-71f,18f,16f),
            new Plot("Б13","Трактир","new",-60f,-36f,23f,16f),
            new Plot("К2","Южная колокольня","new",-35f,-103f,10f,10f),
            new Plot("Б14","Рыбный торг","new",177f,-82f,24f,18f),
            new Plot("К3","Восточная колокольня","new",200f,-101f,10f,10f),
            new Plot("Причал280","Причал к южной набережной","dock",125f,-12f,18f,22f),
            new Plot("Причал395","Причал к южной набережной","dock",204f,-12f,18f,22f),
            new Plot("О","Охотничий приказ","existing",-48f,-166f,18f,14f),
            new Plot("КС","Караванная стоянка за Южными воротами","new",-64f,-220f,48f,38f),
            new Plot("Ж3","Жилой массив III","residential",-100f,-158f,42f,42f),
            new Plot("НП","Нижний посад","residential",-65f,-132f,24f,25f),
            new Plot("ЖС","Доходные дома / жильё мастеров","residential",111f,-164f,36f,30f),
            new Plot("Бн","Бани","new",-110f,-111f,20f,14f),
            new Plot("Кр","Корчма / постоялый двор","new",-89f,-100f,16f,12f),
            new Plot("ПК-1","Поварня и пекарня","new",13f,-109f,20f,16f),
            new Plot("РУ1","Рекрутская управа у западных ворот","new",-202f,34f,26f,12f),
            new Plot("РУ2","Рекрутский пункт торговли","new",-4f,-125f,20f,12f),
            new Plot("АРХ","Архив / Приказ","new",184f,160f,24f,18f),
            new Plot("Остр","Острог: отдельный подъезд","new",-194f,160f,40f,28f),
            new Plot("Каз","Казначейство / монетный двор","new",-78f,34f,24f,12f),
            new Plot("Н","Посольство Неба / таможня при летном поле","new",-86f,235f,38f,26f),
            new Plot("ВОД-П","Посольство Воды","new",180f,64f,26f,18f),
            new Plot("ПЗ-1","Подземное каменное подворье","new",26f,-220f,42f,36f),
            new Plot("ПРВ-ПЛ","Ограждённая площадь Провала","portal",183f,94f,36f,32f),
            new Plot("Плц","Плац казарм","plaza",-191f,118f,36f,20f),
            new Plot("Ус","Двор / усыпальница храма","new",-90f,64f,16f,24f),
            new Plot("СТРАХ","Страховая контора при храме","new",-118f,32f,28f,12f),
            new Plot("Тд","Двор трактира / конюшня","new",-86f,-38f,18f,14f),
            new Plot("Гд","Подъезд и конюшенный двор гостиницы","garden",94f,177f,18f,12f),
            new Plot("Д2","Двор или сад особняка","garden",63f,176f,18f,12f),
            new Plot("Д3","Двор или сад особняка","garden",126f,176f,18f,12f),
            new Plot("Д4","Двор или сад особняка","garden",92f,142f,18f,12f),
            new Plot("Д5","Двор или сад особняка","garden",124f,142f,18f,12f),
            new Plot("МД","Мокрый док — береговая площадка","dock",210f,25f,26f,12f),
            new Plot("СК-1","Караванный сухопутный склад I","new",192f,-139f,34f,26f),
            new Plot("СК-2","Караванный сухопутный склад II","new",191f,-173f,34f,22f),
            new Plot("РБ","Рыбная биржа","new",176f,-57f,22f,14f),
            new Plot("ВБ","Водонапорная башня","new",-171f,34f,12f,12f),
            new Plot("Кург","Курганное поле / архив смерти","garden",150f,-232f,100f,66f),
            new Plot("Паш","Огороды и пашня вне стен","garden",-171f,-232f,104f,64f),
            new Plot("ПЩ-1","Площадка прибытия и таможни столиц (не портал)","plaza",98f,39f,42f,10f),
            new Plot("ПЩ-2","Резерв площадки прибытия малых городов (не портал)","plaza",-149f,-113f,30f,8f),
            new Plot("ОП","Резерв внешней грузовой переправы","reserve",-248f,0f,10f,44f),
            new Plot("ПОР","Речной порт: прибрежная погрузочная площадка","dock",200f,-28f,23f,8f),
            new Plot("ПАК","Портовый пакгауз и службы","new",201f,-45f,24f,12f),
            new Plot("МД-В","Мокрый док: резерв водного входа/бассейна","dock",210f,14f,20f,10f),
        });
        public static readonly IReadOnlyList<RoadSegment> Roads=Array.AsReadOnly(new[]{
            new RoadSegment(-220f,22f,-155f,22f,8f),
            new RoadSegment(-155f,22f,-20f,22f,8f),
            new RoadSegment(-20f,22f,47f,22f,8f),
            new RoadSegment(47f,22f,90f,22f,8f),
            new RoadSegment(90f,22f,145f,22f,8f),
            new RoadSegment(145f,22f,158f,22f,8f),
            new RoadSegment(158f,22f,220f,22f,8f),
            new RoadSegment(-220f,-22f,-155f,-22f,8f),
            new RoadSegment(-155f,-22f,-128f,-22f,8f),
            new RoadSegment(-128f,-22f,-20f,-22f,8f),
            new RoadSegment(-20f,-22f,70f,-22f,8f),
            new RoadSegment(70f,-22f,90f,-22f,8f),
            new RoadSegment(90f,-22f,133f,-22f,8f),
            new RoadSegment(133f,-22f,158f,-22f,8f),
            new RoadSegment(158f,-22f,160f,-22f,8f),
            new RoadSegment(160f,-22f,220f,-22f,8f),
            new RoadSegment(-230f,45f,-220f,45f,8f),
            new RoadSegment(-220f,45f,-220f,22f,8f),
            new RoadSegment(-220f,45f,-217f,43f,5f),
            new RoadSegment(-217f,43f,-155f,43f,5f),
            new RoadSegment(-155f,22f,-155f,43f,8f),
            new RoadSegment(-155f,43f,-155f,182f,8f),
            new RoadSegment(-155f,43f,-120f,44f,6f),
            new RoadSegment(-20f,22f,-20f,90f,7f),
            new RoadSegment(-91f,90f,-20f,90f,8f),
            new RoadSegment(-20f,90f,47f,90f,8f),
            new RoadSegment(-155f,182f,-91f,182f,6f),
            new RoadSegment(-91f,182f,-20f,182f,6f),
            new RoadSegment(-20f,182f,47f,182f,6f),
            new RoadSegment(-91f,90f,-91f,182f,6f),
            new RoadSegment(47f,22f,47f,90f,6f),
            new RoadSegment(47f,90f,47f,110f,6f),
            new RoadSegment(47f,110f,47f,182f,6f),
            new RoadSegment(-20f,182f,-20f,190f,8f),
            new RoadSegment(-20f,190f,-20f,208f,8f),
            new RoadSegment(-20f,208f,-167f,208f,6f),
            new RoadSegment(145f,22f,145f,39f,6f),
            new RoadSegment(145f,39f,145f,94f,6f),
            new RoadSegment(145f,94f,145f,110f,6f),
            new RoadSegment(145f,110f,145f,132f,6f),
            new RoadSegment(145f,132f,145f,182f,6f),
            new RoadSegment(47f,39f,98f,39f,6f),
            new RoadSegment(98f,39f,145f,39f,6f),
            new RoadSegment(98f,39f,98f,60f,6f),
            new RoadSegment(47f,110f,78f,110f,5f),
            new RoadSegment(78f,110f,108f,110f,5f),
            new RoadSegment(108f,110f,145f,110f,5f),
            new RoadSegment(78f,110f,78f,182f,6f),
            new RoadSegment(108f,110f,108f,182f,6f),
            new RoadSegment(47f,182f,78f,182f,6f),
            new RoadSegment(78f,182f,108f,182f,6f),
            new RoadSegment(108f,182f,145f,182f,6f),
            new RoadSegment(145f,94f,163f,94f,6f),
            new RoadSegment(145f,132f,165f,132f,6f),
            new RoadSegment(158f,22f,158f,64f,6f),
            new RoadSegment(158f,64f,164f,64f,6f),
            new RoadSegment(-20f,-22f,-20f,-49f,8f),
            new RoadSegment(-20f,-49f,-20f,-71f,8f),
            new RoadSegment(-20f,-71f,-20f,-90f,8f),
            new RoadSegment(-20f,-90f,-20f,-95f,8f),
            new RoadSegment(-20f,-95f,-20f,-166f,8f),
            new RoadSegment(-20f,-166f,-20f,-190f,8f),
            new RoadSegment(-20f,-190f,-20f,-220f,8f),
            new RoadSegment(-20f,-220f,-20f,-250f,8f),
            new RoadSegment(-155f,-22f,-155f,-49f,6f),
            new RoadSegment(-155f,-49f,-128f,-49f,6f),
            new RoadSegment(-128f,-49f,-20f,-49f,6f),
            new RoadSegment(-128f,-22f,-128f,-49f,6f),
            new RoadSegment(-128f,-49f,-128f,-80f,6f),
            new RoadSegment(-128f,-80f,-128f,-90f,6f),
            new RoadSegment(-128f,-90f,-128f,-184f,6f),
            new RoadSegment(-128f,-80f,-96f,-80f,6f),
            new RoadSegment(-128f,-90f,-20f,-90f,6f),
            new RoadSegment(-128f,-184f,-20f,-184f,5f),
            new RoadSegment(-20f,-71f,-45f,-71f,6f),
            new RoadSegment(-20f,-72f,-8f,-72f,6f),
            new RoadSegment(-8f,-72f,43f,-73f,5f),
            new RoadSegment(70f,-22f,70f,-52f,6f),
            new RoadSegment(70f,-52f,70f,-71f,6f),
            new RoadSegment(70f,-71f,70f,-95f,6f),
            new RoadSegment(70f,-95f,70f,-105f,6f),
            new RoadSegment(70f,-105f,70f,-115f,6f),
            new RoadSegment(70f,-115f,70f,-180f,6f),
            new RoadSegment(70f,-52f,73f,-52f,5f),
            new RoadSegment(70f,-71f,68.5f,-71f,5f),
            new RoadSegment(70f,-105f,67.5f,-105f,5f),
            new RoadSegment(-20f,-95f,70f,-95f,6f),
            new RoadSegment(70f,-115f,110f,-115f,6f),
            new RoadSegment(110f,-115f,133f,-115f,6f),
            new RoadSegment(133f,-115f,160f,-115f,6f),
            new RoadSegment(160f,-115f,220f,-115f,6f),
            new RoadSegment(110f,-115f,110f,-113.5f,5f),
            new RoadSegment(133f,-22f,133f,-115f,6f),
            new RoadSegment(133f,-115f,133f,-180f,6f),
            new RoadSegment(160f,-22f,160f,-68f,6f),
            new RoadSegment(160f,-68f,160f,-115f,6f),
            new RoadSegment(160f,-68f,220f,-68f,6f),
            new RoadSegment(220f,-68f,230f,-68f,6f),
            new RoadSegment(220f,-22f,220f,-68f,6f),
            new RoadSegment(220f,-68f,220f,-115f,6f),
            new RoadSegment(220f,-115f,220f,-180f,6f),
            new RoadSegment(-20f,-166f,-36.5f,-166f,5f),
            new RoadSegment(-20f,-220f,-37f,-220f,6f),
            new RoadSegment(-20f,-220f,2f,-220f,6f),
            new RoadSegment(-230f,45f,-248f,45f,8f),
            new RoadSegment(-248f,45f,-248f,26f,8f),
            new RoadSegment(-248f,-26f,-248f,-272f,8f),
            new RoadSegment(-248f,-272f,-20f,-272f,8f),
            new RoadSegment(-20f,-272f,248f,-272f,8f),
            new RoadSegment(248f,-272f,248f,-68f,8f),
            new RoadSegment(248f,-68f,230f,-68f,8f),
        });
        // Purely visual reserved civic sites: no invented facilities or air-defense mechanics.
        public readonly struct PlannedMarker { public readonly string Id,Name; public readonly float X,Z; public PlannedMarker(string id,string name,float x,float z){Id=id;Name=name;X=x;Z=z;} }
        public static readonly IReadOnlyList<PlannedMarker> PlannedMarkers=Array.AsReadOnly(new[]{
            new PlannedMarker("Кл1","Колодец западного квартала",-177f,-124f),
            new PlannedMarker("Кл2","Колодец ремесленного квартала",126f,-109f),
            new PlannedMarker("ПЧ1","Пожарный чан кузницы Б10",92f,-57f),
            new PlannedMarker("ПЧ2","Пожарный чан сухопутных складов",214f,-140f),
            new PlannedMarker("ДН-1","Плановая условная дозорная точка (без механики)",-28f,183f),
            new PlannedMarker("ДН-2","Плановая условная дозорная точка (без механики)",44f,166f),
            new PlannedMarker("ДН-3","Плановая условная дозорная точка (без механики)",-214f,195f),
            new PlannedMarker("ДН-4","Плановая условная дозорная точка (без механики)",-155f,195f),
            new PlannedMarker("ДН-5","Плановый условный дозор у восточного порта (без механики)",222f,-30f),
            new PlannedMarker("ДН-6","Плановый условный дозор у южных ворот и караванной стоянки (без механики)",-28f,-204f),
            new PlannedMarker("ПЧ3","Пожарный чан Гостиного двора Б9",-96f,-62f),
            new PlannedMarker("ПЧ4","Пожарный чан Торговой площади",42f,-51f),
            new PlannedMarker("ПЧ5","Пожарный чан порта / пакгауза",218f,-31f),
            new PlannedMarker("ПЧ6","Пожарный чан сухопутного склада СК-2",214f,-170f),
            new PlannedMarker("Кл3","Колодец Торговой площади",-4f,-95f),
            new PlannedMarker("Кл4","Колодец портовых служб",219f,-48f),
            new PlannedMarker("Кл5","Колодец у сухопутных складов",214f,-127f),
            new PlannedMarker("ТАМ-1","Таможня при прибытии Ц1–3 (план)",84f,39f),
            new PlannedMarker("ТАМ-2","Таможня будущих малых городов (план)",-158f,-113f),
        });
        // Original v1 parcel outlines retained solely for coordinate migration.
        static readonly Plot[] V1Plots={
            new Plot("САД-1","","",-205f,267f,80f,65f),
            new Plot("САД-2","","",-241f,163f,66f,52f),
            new Plot("САД-3","","",399f,169f,38f,59f),
            new Plot("САД-4","","",265f,-255f,84f,66f),
            new Plot("Р1","","",-401f,-284f,62f,78f),
            new Plot("Р2","","",254f,-125f,81f,62f),
            new Plot("Р3","","",91f,-265f,80f,62f),
            new Plot("Б1","","",-40f,275f,120f,80f),
            new Plot("ПЛ-1","","",-40f,170f,145f,100f),
            new Plot("Б2","","",94f,267f,44f,30f),
            new Plot("Б3","","",320f,269f,44f,30f),
            new Plot("Б4","","",270f,168f,44f,30f),
            new Plot("Б5","","",372f,110f,44f,30f),
            new Plot("Б6","","",230f,268f,42f,32f),
            new Plot("К1","","",72f,183f,12f,12f),
            new Plot("Т","","",-270f,105f,40f,30f),
            new Plot("Б7","","",-380f,115f,50f,40f),
            new Plot("Б8","","",-390f,165f,48f,30f),
            new Plot("Л","","",-365f,402f,90f,70f),
            new Plot("Ц-ГРУППА","","",185f,130f,100f,70f),
            new Plot("ПМ","","",-290f,-235f,100f,70f),
            new Plot("Б9","","",-235f,-95f,100f,60f),
            new Plot("ПЛ-2","","",-125f,-120f,88f,70f),
            new Plot("А","","",-125f,-172f,36f,22f),
            new Plot("Рын","","",30f,-130f,120f,100f),
            new Plot("Л1","","",-18f,-105f,17f,13f),
            new Plot("Л2","","",12f,-105f,17f,13f),
            new Plot("Л3","","",43f,-105f,17f,13f),
            new Plot("Л4","","",74f,-105f,17f,13f),
            new Plot("Л5","","",-3f,-152f,17f,13f),
            new Plot("Л6","","",28f,-152f,17f,13f),
            new Plot("Л7","","",59f,-152f,17f,13f),
            new Plot("Б10","","",185f,-75f,30f,20f),
            new Plot("Б11","","",115f,-155f,24f,20f),
            new Plot("Б12","","",116f,-90f,24f,20f),
            new Plot("Б13","","",-78f,-82f,30f,25f),
            new Plot("К2","","",-72f,-162f,12f,12f),
            new Plot("Б14","","",375f,-115f,40f,30f),
            new Plot("К3","","",400f,-153f,12f,12f),
            new Plot("Причал280","","",280f,-19f,18f,22f),
            new Plot("Причал395","","",395f,-19f,18f,22f),
            new Plot("О","","",-85f,-310f,20f,16f),
            new Plot("КС","","",-101f,-390f,88f,45f),
            new Plot("Ж3","","",-194f,-297f,90f,64f),
            new Plot("НП","","",-106f,-260f,78f,58f),
            new Plot("ЖС","","",220f,-314f,82f,42f),
            new Plot("Бн","","",-220f,-225f,26f,20f),
            new Plot("Кр","","",-130f,-220f,32f,20f),
            new Plot("ПК-1","","",25f,-225f,30f,20f),
            new Plot("РУ1","","",-390f,51f,30f,18f),
            new Plot("РУ2","","",-10f,-184f,30f,14f),
            new Plot("АРХ","","",404f,247f,26f,24f),
            new Plot("Остр","","",-405f,315f,42f,30f),
            new Plot("Каз","","",-175f,112f,38f,28f),
            new Plot("Н","","",-290f,395f,46f,34f),
            new Plot("ВОД-П","","",370f,55f,42f,24f),
            new Plot("ПЗ-1","","",35f,-394f,55f,42f),
            new Plot("ПРВ-ПЛ","","",72f,320f,36f,32f),
            new Plot("Плц","","",-390f,199f,48f,25f),
            new Plot("Ус","","",-236f,105f,24f,28f),
            new Plot("СТРАХ","","",-270f,53f,34f,18f),
            new Plot("Тд","","",-116f,-80f,30f,25f),
            new Plot("Гд","","",230f,305f,42f,23f),
            new Plot("Д2","","",117f,299f,40f,22f),
            new Plot("Д3","","",320f,300f,40f,22f),
            new Plot("Д4","","",270f,200f,40f,22f),
            new Plot("Д5","","",350f,145f,40f,22f),
            new Plot("МД","","",415f,26f,34f,14f),
            new Plot("СК-1","","",384f,-257f,60f,62f),
            new Plot("СК-2","","",386f,-315f,60f,32f),
            new Plot("РБ","","",382f,-88f,30f,18f),
            new Plot("ВБ","","",-180f,53f,18f,18f),
            new Plot("Кург","","",310f,-400f,138f,76f),
            new Plot("Паш","","",-300f,-393f,210f,58f),
            new Plot("ПЩ-1","","",185f,86f,68f,16f),
            new Plot("ПЩ-2","","",-290f,-193f,64f,12f),
            new Plot("ОП","","",-480f,0f,14f,66f),
            new Plot("ПОР","","",371f,-24f,28f,10f),
            new Plot("ПАК","","",367f,-46f,30f,12f),
            new Plot("МД-В","","",415f,12f,28f,14f),
        };
        public static Plot Get(string id){foreach(var p in Plots)if(p.Id==id)return p;throw new ArgumentException("Unknown approved capital plot "+id);}
        // Mounted models are human-scale inside the larger reserved plots.
        public static Point MerchantHome(string id,Point fallback)
        {
            switch(id){
                case "earth_market":return new Point(-100f,-64f);
                case "gurt":return new Point(74.8f,-56.5f);
                case "ivor":return new Point(24f,-64f);
                case "marfa":return new Point(57f,-71f);
                case "ruta":return new Point(0f,-64f);
                case "yaromir":return new Point(36f,-64f);
                case "marta":return new Point(6f,-82f);
                case "amber_caravan":return new Point(-76f,-218f);
                case "pearl_caravan":return new Point(-56f,-230f);
                default:return fallback;
            }
        }
        // A shared non-overlapping 0.5m road surface. Junctions used to
        // contain coplanar overlapping quads (seen as black intersection
        // patches in the independent render). Raster only each segment's
        // bounded cells, then vertically merge identical horizontal spans.
        public const float StreetCell=.5f;
        public readonly struct StreetPatch {
            public readonly int X0,X1,Z0,Z1;
            public StreetPatch(int x0,int x1,int z0,int z1){X0=x0;X1=x1;Z0=z0;Z1=z1;}
            public float Width=>(X1-X0)*StreetCell;public float Depth=>(Z1-Z0)*StreetCell;
            public float X=>-OuterHalfX+(X0+X1)*StreetCell*.5f;
            public float Z=>OuterSouth+(Z0+Z1)*StreetCell*.5f;
        }
        public static IReadOnlyList<StreetPatch> StreetSurface(){
            int nx=(int)(OuterHalfX*2/StreetCell),nz=(int)((OuterNorth-OuterSouth)/StreetCell);
            var covered=new bool[nx*nz];
            int Cell(float p,float origin,int count)=>Math.Max(0,Math.Min(count-1,(int)Math.Floor((p-origin)/StreetCell)));
            foreach(var r in Roads){
                float pad=r.Width*.5f;
                int x0=Cell(Math.Min(r.A.X,r.B.X)-pad,-OuterHalfX,nx),x1=Cell(Math.Max(r.A.X,r.B.X)+pad,-OuterHalfX,nx);
                int z0=Cell(Math.Min(r.A.Z,r.B.Z)-pad,OuterSouth,nz),z1=Cell(Math.Max(r.A.Z,r.B.Z)+pad,OuterSouth,nz);
                for(int z=z0;z<=z1;z++){
                    float zz=OuterSouth+(z+.5f)*StreetCell;
                    if(Math.Abs(zz)<RiverHalf)continue;
                    for(int x=x0;x<=x1;x++){int at=z*nx+x;if(!covered[at]&&r.Contains(-OuterHalfX+(x+.5f)*StreetCell,zz))covered[at]=true;}
                }
            }
            var first=new Dictionary<int,StreetPatch>();var second=new Dictionary<int,StreetPatch>();var done=new List<StreetPatch>();
            for(int z=0;z<nz;z++){
                second.Clear();int x=0;
                while(x<nx){
                    if(!covered[z*nx+x]){x++;continue;}
                    int begin=x;while(x<nx&&covered[z*nx+x])x++;
                    int key=begin*(nx+1)+x;
                    second[key]=first.TryGetValue(key,out var prior)?new StreetPatch(begin,x,prior.Z0,z+1):new StreetPatch(begin,x,z,z+1);
                }
                foreach(var item in first)if(!second.ContainsKey(item.Key))done.Add(item.Value);
                var swap=first;first=second;second=swap;
            }
            foreach(var item in first)done.Add(item.Value);
            return done.AsReadOnly();
        }
        public static bool BridgeAt(float x,float z)
        {if(Math.Abs(z)>BridgeHalf)return false;foreach(var b in Bridges)if(Math.Abs(x-b.X)<=b.Width*.5f)return true;return false;}
        // Original road entries stay at the 4.5cm deck threshold. The
        // stone arch has a real open span, no mid-channel pier or solid wall.
        public static float DeckHeight(float z)=>BridgeTop+(BridgeCrown-BridgeTop)*Math.Max(0,Math.Min(1,(BridgeHalf-Math.Abs(z))/(BridgeHalf-BridgeFlatHalf)));
        public static float SoffitHeight(float z){
            float a=Math.Abs(z);if(a>=RiverHalf)return -.10f;
            // Linear interpolation on the exact half-metre masonry sections.
            float n=(float)Math.Floor(a*2)*.5f;
            float Raw(float q)=>4.45f-4.55f*(q/RiverHalf)*(q/RiverHalf);
            return Raw(n)+(Raw(n+.5f)-Raw(n))*(a-n)*2;
        }
        public static float BedHeight(float z)=>Math.Abs(z)>=RiverHalf?0f:RiverBed*Math.Min(1f,(RiverHalf-Math.Abs(z))/4f);
        // Wet basin cuts the north bank inside existing MD-V; dry road at
        // z=22 and its edge at z=18 are left unchanged.
        public static float BedHeight(float x,float z){
            float old=BedHeight(z);
            if(x<=DockXMin||x>=DockXMax||z<=7||z>=DockZMax)return old;
            float across=Math.Min(1,Math.Min(x-DockXMin,DockXMax-x)/2f);
            float along=Math.Min(1,Math.Min((z-7)/1f,(DockZMax-z)/2f));
            return old+across*Math.Max(0,along)*(RiverBed-old);
        }
        public static bool DockAt(float x,float z)=>z>=WharfZMin&&z<=WharfZMax&&(Math.Abs(x-Wharves[0].X)<=9||Math.Abs(x-Wharves[1].X)<=9);
        public static float Floor(float x,float z)=>BridgeAt(x,z)?DeckHeight(z):DockAt(x,z)?BridgeTop:BedHeight(x,z);
        // Save/restore retains former X/Z-only upper-deck choice. Active
        // flight below the bridge must not snap through the stone vault.
        public static float FloorBelow(float x,float z,float footY)=>BridgeAt(x,z)&&footY<DeckHeight(z)-.35f?BedHeight(x,z):Floor(x,z);
        public static bool WaterAt(float x,float z)=>!BridgeAt(x,z)&&!DockAt(x,z)&&BedHeight(x,z)<WaterSurface&&(Math.Abs(z)<=11.5f||x>DockXMin&&x<DockXMax&&z>11.5f&&z<DockZMax);
        public static bool NavigableChannel(float z)=>Math.Abs(z)<=ChannelHalf;
        public static bool FitsChannel(float z,float beam,float draft,float airDraft){
            if(!Finite(z)||!Finite(beam)||!Finite(draft)||!Finite(airDraft)||beam<=0||draft<=0||airDraft<=0)return false;
            float edge=Math.Abs(z)+beam*.5f;
            return edge<=ChannelHalf&&draft+.15f<=WaterSurface-BedHeight(edge)&&airDraft+.15f<=SoffitHeight(edge)-WaterSurface;
        }
        public static bool OnRoad(float x,float z)
        {if(BridgeAt(x,z)||DockAt(x,z))return true;if(Math.Abs(z)<RiverHalf||BedHeight(x,z)<0)return false;foreach(var r in Roads)if(r.Contains(x,z))return true;return false;}
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool Inside(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=HalfX-1&&Math.Abs(z)<=HalfZ-1;
        public static bool CaravanApron(float x,float z)=>Finite(x)&&Finite(z)&&x>=-99&&x<=47&&z>=-241&&z<=-190;
        // Full reserved outer region remains bounded and restore collision checked.
        public static bool SavePosition(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=OuterHalfX-1&&z>=OuterSouth+1&&z<=OuterNorth-1;
        public static bool LegacyPosition(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=45&&Math.Abs(z)<=45;
        // Save schema stays the same: layout 0 is the tiny city, layout 1
        // is the previous 900x700 map; layout 2 uses this compact geometry.
        public static bool V1Position(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=519&&z>=-449&&z<=449;
        public static bool PositionValid(int layout,float x,float z)=>layout==0?LegacyPosition(x,z):layout==1?V1Position(x,z):layout==Version&&SavePosition(x,z);
        static float Clip(float v,float min,float max)=>Math.Max(min,Math.Min(max,v));
        static Point SafePoint(float x,float z)=>new Point(Clip(x,-OuterHalfX+1,OuterHalfX-1),Clip(z,OuterSouth+1,OuterNorth-1));
        static float Compress(float v,float previousWall,float previousOuter,float wall,float outer){float a=Math.Abs(v);float p=a<=previousWall?a*wall/previousWall:wall+(a-previousWall)*(outer-wall)/(previousOuter-previousWall);return Math.Sign(v)*p;}
        public static Point UpgradeV1(float x,float z){
            if(!V1Position(x,z))return Spawn;
            // Old bridges explicitly map to corresponding new physical decks.
            float[] oldBridgeX={-320,-40,160,340},oldBridgeWidth={16,12,12,14};
            if(Math.Abs(z)<=33)for(int i=0;i<Bridges.Count;i++)if(Math.Abs(x-oldBridgeX[i])<=oldBridgeWidth[i]*.5f)return SafePoint(Bridges[i].X+(x-oldBridgeX[i])*Bridges[i].Width/oldBridgeWidth[i],z*BridgeHalf/33f);
            // Preserve location relative to known plot where possible. Smallest
            // containing old plot wins (e.g. actual stall in market). For a
            // smaller parcel, map only the offset that would exceed its bounds.
            Plot? site=null;foreach(var old in V1Plots)if(old.Contains(x,z)&&(!site.HasValue||old.Width*old.Depth<site.Value.Width*site.Value.Depth))site=old;
            if(site.HasValue){var old=site.Value;var now=Get(old.Id);float dx=x-old.X,dz=z-old.Z;return SafePoint(now.X+Clip(dx,-now.Width*.5f+.5f,now.Width*.5f-.5f),now.Z+Clip(dz,-now.Depth*.5f+.5f,now.Depth*.5f-.5f));}
            // Outside plots preserve side of river and relative wall/bypass
            // position. The caller still uses the real capsule restore guard.
            return SafePoint(Compress(x,450,520,HalfX,OuterHalfX),Compress(z,350,450,HalfZ,OuterNorth));
        }
        public static Point RestorePoint(int layout,float x,float z)=>layout==1?UpgradeV1(x,z):layout==Version&&SavePosition(x,z)?new Point(x,z):Spawn;
        public static Point LegacyCorpse(int ordinal){int i=(int)(Math.Abs((long)ordinal)%60);return new Point(Spawn.X-3+(i%6)*1.1f,Spawn.Z-7+(i/6)*1.1f);}
        // Explicit province gate is at the old coordinate, never a streamed
        // physical capital site. Preserve old province origin and save limits.
        // Only the two newly wired portal routes are handled here; the
        // existing Town/region/dungeon routing remains entirely unchanged.
        public static bool CapitalPortalAllowed(DemoArea area,bool targetEarth,bool capitalChild,bool provinceChild)=>
            (area==DemoArea.EarthCapital&&!targetEarth&&capitalChild)||(area==DemoArea.EarthWildlands&&targetEarth&&provinceChild);
        public static bool ProvinceExitAllowed(DemoArea area,bool enlisted,bool capitalChild)=>area==DemoArea.EarthCapital&&enlisted&&capitalChild;
        public static bool IsProvinceGateway(DemoArea area)=>area==DemoArea.EarthCapital;
    }
}
