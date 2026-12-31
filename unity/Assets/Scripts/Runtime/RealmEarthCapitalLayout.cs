using System;
using System.Collections.Generic;

namespace SealUnity
{
    // Private 0.58 Earth-capital foundation, from the approved 900x700m plan.
    // The historic province coordinate stays 400; this logical capital has
    // its own isolated scene origin. No other realm's origin or enum changes.
    public static class RealmEarthCapitalLayout
    {
        public const int Version=1;
        public const float WorldOriginX=4000f, Width=900f, Depth=700f;
        public const float HalfX=450f, HalfZ=350f, OuterHalfX=520f, OuterNorth=450f, OuterSouth=-450f;
        public const float RiverHalf=19f,RiverBed=-.72f,WaterSurface=-.12f,BridgeTop=.045f,WallHeight=12f;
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
        public static readonly Point Spawn=new Point(-49,-116),Revive=new Point(-270,82),ProvinceArrival=new Point(412,0);
        public static readonly Point Recruiter=new Point(-53,-122),Temple=new Point(-270,105),Auction=new Point(-125,-172),Hunt=new Point(-85,-310);
        public static readonly Point TempleWaystone=new Point(-280,93.1f);
        public static readonly Point ProvinceExit=new Point(-40,-337),ProvincePortal=new Point(400,-3);
        public static readonly Point[] RegionPortals={new Point(72,320),new Point(-15,-315),new Point(-420,48),new Point(420,-48)};
        public static readonly Point[] CapitalPortals={new Point(150,132),new Point(185,132),new Point(220,132)};
        public static readonly Point[] Envoys={new Point(-8,190),new Point(3,190),new Point(14,190)};
        public static readonly Point[] BridgesAccess={new Point(-320,0),new Point(-40,0),new Point(160,0),new Point(340,0)};
        public static readonly IReadOnlyList<Bridge> Bridges=Array.AsReadOnly(new[]{new Bridge(-320,16),new Bridge(-40,12),new Bridge(160,12),new Bridge(340,14)});
        public static readonly Point[] Towers={new Point(-450,-350),new Point(-450,350),new Point(450,-350),new Point(450,350),new Point(-250,350),new Point(250,350),new Point(-250,-350),new Point(250,-350),new Point(-450,185),new Point(-450,-185),new Point(450,185),new Point(450,-185)};
        public static readonly Point[] LandGates={new Point(-40,350),new Point(-40,-350),new Point(-450,70),new Point(450,-70)};
        public static readonly Point[] RiverGates={new Point(-450,0),new Point(450,0)};
        public static readonly Point[] SmallTownReserves={new Point(-325,-225),new Point(-302,-225),new Point(-278,-225),new Point(-255,-225),new Point(-325,-247),new Point(-302,-247),new Point(-278,-247),new Point(-255,-247)};
        public static readonly IReadOnlyList<Plot> Plots=Array.AsReadOnly(new[]{
            new Plot("САД-1","Дворцовый сад","garden",-205.0f,267.0f,80.0f,65.0f),
            new Plot("САД-2","Тихий сад у храма","garden",-241.0f,163.0f,66.0f,52.0f),
            new Plot("САД-3","Верхний сад","garden",399.0f,169.0f,38.0f,59.0f),
            new Plot("САД-4","Сад ремесленников","garden",265.0f,-255.0f,84.0f,66.0f),
            new Plot("Р1","Жилой массив I • 40–60 домов","residential",-401.0f,-284.0f,62.0f,78.0f),
            new Plot("Р2","Ремесленный посад: мастерские и жильё по рядам, резерв","residential",254.0f,-125.0f,81.0f,62.0f),
            new Plot("Р3","Жилой массив II: резерв 40–60 домов, плотность не финальная","residential",91.0f,-265.0f,80.0f,62.0f),
            new Plot("Б1","Императорский дворец","existing",-40.0f,275.0f,120.0f,80.0f),
            new Plot("ПЛ-1","Дворцовая площадь с фонтаном","plaza",-40.0f,170.0f,145.0f,100.0f),
            new Plot("Б2","Особняк №1","existing",94.0f,267.0f,44.0f,30.0f),
            new Plot("Б3","Особняк №2","new",320.0f,269.0f,44.0f,30.0f),
            new Plot("Б4","Особняк №3","new",270.0f,168.0f,44.0f,30.0f),
            new Plot("Б5","Особняк №4 (резерв)","reserve",372.0f,110.0f,44.0f,30.0f),
            new Plot("Б6","Имперская гостиница","existing",230.0f,268.0f,42.0f,32.0f),
            new Plot("К1","Северная колокольня","existing",72.0f,183.0f,12.0f,12.0f),
            new Plot("Т","Храм Возрождения","existing",-270.0f,105.0f,40.0f,30.0f),
            new Plot("Б7","Конюшня и ремонт повозок","new",-380.0f,115.0f,50.0f,40.0f),
            new Plot("Б8","Казармы / стража","new",-390.0f,165.0f,48.0f,30.0f),
            new Plot("Л","Внешнее летное поле 90×70","landing",-365.0f,402.0f,90.0f,70.0f),
            new Plot("Ц-ГРУППА","Порталы столиц","portal",185.0f,130.0f,100.0f,70.0f),
            new Plot("ПМ","Площадь порталов малых городов","portal",-290.0f,-235.0f,100.0f,70.0f),
            new Plot("Б9","Гостиный двор (крытый рынок)","existing",-235.0f,-95.0f,100.0f,60.0f),
            new Plot("ПЛ-2","Южная площадь с фонтаном","plaza",-125.0f,-120.0f,88.0f,70.0f),
            new Plot("А","Аукцион","existing",-125.0f,-172.0f,36.0f,22.0f),
            new Plot("Рын","Торговая площадь","market",30.0f,-130.0f,120.0f,100.0f),
            new Plot("Л1","Товар","stall",-18.0f,-105.0f,17.0f,13.0f),
            new Plot("Л2","Рыба","stall",12.0f,-105.0f,17.0f,13.0f),
            new Plot("Л3","Ремонт","stall",43.0f,-105.0f,17.0f,13.0f),
            new Plot("Л4","Столяр","stall",74.0f,-105.0f,17.0f,13.0f),
            new Plot("Л5","Повар","stall",-3.0f,-152.0f,17.0f,13.0f),
            new Plot("Л6","Лекарь","stall",28.0f,-152.0f,17.0f,13.0f),
            new Plot("Л7","Портной","stall",59.0f,-152.0f,17.0f,13.0f),
            new Plot("Б10","Кузница Гурта","existing",185.0f,-75.0f,30.0f,20.0f),
            new Plot("Б11","Аптека","new",115.0f,-155.0f,24.0f,20.0f),
            new Plot("Б12","Ателье Марфы","new",116.0f,-90.0f,24.0f,20.0f),
            new Plot("Б13","Трактир 30×25","new",-78.0f,-82.0f,30.0f,25.0f),
            new Plot("К2","Южная колокольня","new",-72.0f,-162.0f,12.0f,12.0f),
            new Plot("Б14","Рыбный торг","new",375.0f,-115.0f,40.0f,30.0f),
            new Plot("К3","Восточная колокольня","new",400.0f,-153.0f,12.0f,12.0f),
            new Plot("Причал280","Причал к южной набережной","dock",280.0f,-19.0f,18.0f,22.0f),
            new Plot("Причал395","Причал к южной набережной","dock",395.0f,-19.0f,18.0f,22.0f),
            new Plot("О","Охотничий приказ","existing",-85.0f,-310.0f,20.0f,16.0f),
            new Plot("КС","Караванная стоянка за Южными воротами","new",-101.0f,-390.0f,88.0f,45.0f),
            new Plot("Ж3","Жилой массив III • 40–60 домов","residential",-194.0f,-297.0f,90.0f,64.0f),
            new Plot("НП","Нижний посад","residential",-106.0f,-260.0f,78.0f,58.0f),
            new Plot("ЖС","Доходные дома / жильё мастеров","residential",220.0f,-314.0f,82.0f,42.0f),
            new Plot("Бн","Бани","new",-220.0f,-225.0f,26.0f,20.0f),
            new Plot("Кр","Корчма / постоялый двор","new",-130.0f,-220.0f,32.0f,20.0f),
            new Plot("ПК-1","Поварня и пекарня","new",25.0f,-225.0f,30.0f,20.0f),
            new Plot("РУ1","Рекрутская управа у западных ворот","new",-390.0f,51.0f,30.0f,18.0f),
            new Plot("РУ2","Рекрутский пункт торговли","new",-10.0f,-184.0f,30.0f,14.0f),
            new Plot("АРХ","Архив / Приказ","new",404.0f,247.0f,26.0f,24.0f),
            new Plot("Остр","Острог: отдельный подъезд","new",-405.0f,315.0f,42.0f,30.0f),
            new Plot("Каз","Казначейство / монетный двор","new",-175.0f,112.0f,38.0f,28.0f),
            new Plot("Н","Посольство Неба / таможня при летном поле","new",-290.0f,395.0f,46.0f,34.0f),
            new Plot("ВОД-П","Посольство Воды","new",370.0f,55.0f,42.0f,24.0f),
            new Plot("ПЗ-1","Подземное каменное подворье","new",35.0f,-394.0f,55.0f,42.0f),
            new Plot("ПРВ-ПЛ","Ограждённая площадь Провала","portal",72.0f,320.0f,36.0f,32.0f),
            new Plot("Плц","Плац казарм","plaza",-390.0f,199.0f,48.0f,25.0f),
            new Plot("Ус","Двор / усыпальница храма","new",-236.0f,105.0f,24.0f,28.0f),
            new Plot("СТРАХ","Страховая контора при храме","new",-270.0f,53.0f,34.0f,18.0f),
            new Plot("Тд","Двор трактира / конюшня","new",-116.0f,-80.0f,30.0f,25.0f),
            new Plot("Гд","Подъезд и конюшенный двор гостиницы","garden",230.0f,305.0f,42.0f,23.0f),
            new Plot("Д2","Двор или сад особняка","garden",117.0f,299.0f,40.0f,22.0f),
            new Plot("Д3","Двор или сад особняка","garden",320.0f,300.0f,40.0f,22.0f),
            new Plot("Д4","Двор или сад особняка","garden",270.0f,200.0f,40.0f,22.0f),
            new Plot("Д5","Двор или сад особняка","garden",350.0f,145.0f,40.0f,22.0f),
            new Plot("МД","Мокрый док — береговая площадка","dock",415.0f,26.0f,34.0f,14.0f),
            new Plot("СК-1","Караванный сухопутный склад I","new",384.0f,-257.0f,60.0f,62.0f),
            new Plot("СК-2","Караванный сухопутный склад II","new",386.0f,-315.0f,60.0f,32.0f),
            new Plot("РБ","Рыбная биржа","new",382.0f,-88.0f,30.0f,18.0f),
            new Plot("ВБ","Водонапорная башня","new",-180.0f,53.0f,18.0f,18.0f),
            new Plot("Кург","Курганное поле / архив смерти","garden",310.0f,-400.0f,138.0f,76.0f),
            new Plot("Паш","Огороды и пашня вне стен","garden",-300.0f,-393.0f,210.0f,58.0f),
            new Plot("ПЩ-1","Площадка прибытия и таможни столиц (не портал)","plaza",185.0f,86.0f,68.0f,16.0f),
            new Plot("ПЩ-2","Резерв площадки прибытия малых городов (не портал)","plaza",-290.0f,-193.0f,64.0f,12.0f),
            new Plot("ОП","Резерв внешней грузовой переправы","reserve",-480.0f,0.0f,14.0f,66.0f),
            new Plot("ПОР","Речной порт: прибрежная погрузочная площадка","dock",371.0f,-24.0f,28.0f,10.0f),
            new Plot("ПАК","Портовый пакгауз и службы","new",367.0f,-46.0f,30.0f,12.0f),
            new Plot("МД-В","Мокрый док: резерв водного входа/бассейна","dock",415.0f,12.0f,28.0f,14.0f),
        });
        public static readonly IReadOnlyList<RoadSegment> Roads=Array.AsReadOnly(new[]{
            new RoadSegment(-435.0f,33.0f,435.0f,33.0f,14.0f),
            new RoadSegment(-435.0f,-33.0f,435.0f,-33.0f,14.0f),
            new RoadSegment(-450.0f,70.0f,-425.0f,70.0f,12.0f),
            new RoadSegment(-425.0f,70.0f,-425.0f,75.0f,12.0f),
            new RoadSegment(-425.0f,75.0f,430.0f,75.0f,12.0f),
            new RoadSegment(450.0f,-70.0f,340.0f,-70.0f,12.0f),
            new RoadSegment(340.0f,-70.0f,340.0f,-58.0f,12.0f),
            new RoadSegment(340.0f,-58.0f,-430.0f,-58.0f,12.0f),
            new RoadSegment(-40.0f,-350.0f,-40.0f,-33.0f,14.0f),
            new RoadSegment(-40.0f,33.0f,-40.0f,120.0f,14.0f),
            new RoadSegment(-40.0f,120.0f,-99.0f,120.0f,12.0f),
            new RoadSegment(-99.0f,120.0f,-117.0f,220.0f,12.0f),
            new RoadSegment(-117.0f,220.0f,-117.0f,328.0f,12.0f),
            new RoadSegment(-117.0f,328.0f,-40.0f,328.0f,12.0f),
            new RoadSegment(-40.0f,328.0f,-40.0f,350.0f,12.0f),
            new RoadSegment(-40.0f,120.0f,23.0f,120.0f,12.0f),
            new RoadSegment(23.0f,120.0f,37.0f,220.0f,12.0f),
            new RoadSegment(37.0f,220.0f,37.0f,328.0f,12.0f),
            new RoadSegment(37.0f,328.0f,-40.0f,328.0f,12.0f),
            new RoadSegment(-117.0f,222.0f,420.0f,222.0f,12.0f),
            new RoadSegment(-320.0f,33.0f,-320.0f,210.0f,12.0f),
            new RoadSegment(-320.0f,210.0f,-365.0f,210.0f,12.0f),
            new RoadSegment(-365.0f,210.0f,-365.0f,230.0f,12.0f),
            new RoadSegment(-320.0f,105.0f,-288.0f,105.0f,10.0f),
            new RoadSegment(-425.0f,75.0f,-425.0f,165.0f,10.0f),
            new RoadSegment(-425.0f,165.0f,-403.0f,165.0f,10.0f),
            new RoadSegment(-380.0f,75.0f,-380.0f,95.0f,10.0f),
            new RoadSegment(160.0f,33.0f,160.0f,75.0f,12.0f),
            new RoadSegment(160.0f,75.0f,185.0f,75.0f,12.0f),
            new RoadSegment(185.0f,75.0f,185.0f,95.0f,12.0f),
            new RoadSegment(185.0f,165.0f,185.0f,222.0f,10.0f),
            new RoadSegment(340.0f,33.0f,340.0f,222.0f,12.0f),
            new RoadSegment(420.0f,75.0f,420.0f,222.0f,10.0f),
            new RoadSegment(-420.0f,-200.0f,420.0f,-200.0f,14.0f),
            new RoadSegment(-320.0f,-33.0f,-320.0f,-200.0f,12.0f),
            new RoadSegment(-320.0f,-200.0f,-350.0f,-200.0f,12.0f),
            new RoadSegment(-350.0f,-200.0f,-350.0f,-270.0f,12.0f),
            new RoadSegment(-350.0f,-235.0f,-340.0f,-235.0f,10.0f),
            new RoadSegment(-40.0f,-130.0f,-30.0f,-130.0f,10.0f),
            new RoadSegment(-40.0f,-120.0f,-81.0f,-120.0f,10.0f),
            new RoadSegment(-180.0f,-58.0f,-180.0f,-200.0f,11.0f),
            new RoadSegment(160.0f,-33.0f,160.0f,-200.0f,12.0f),
            new RoadSegment(160.0f,-90.0f,128.0f,-90.0f,10.0f),
            new RoadSegment(160.0f,-155.0f,127.0f,-155.0f,10.0f),
            new RoadSegment(340.0f,-33.0f,340.0f,-200.0f,12.0f),
            new RoadSegment(340.0f,-115.0f,355.0f,-115.0f,10.0f),
            new RoadSegment(420.0f,-70.0f,420.0f,-200.0f,10.0f),
            new RoadSegment(400.0f,-35.0f,400.0f,-18.0f,8.0f),
            new RoadSegment(-125.0f,-200.0f,-125.0f,-183.0f,9.0f),
            new RoadSegment(-15.0f,-315.0f,-15.0f,-330.0f,10.0f),
            new RoadSegment(-15.0f,-330.0f,-40.0f,-330.0f,10.0f),
            new RoadSegment(37.0f,325.0f,70.0f,325.0f,8.0f),
            new RoadSegment(-420.0f,33.0f,-420.0f,70.0f,8.0f),
            new RoadSegment(420.0f,-33.0f,420.0f,-70.0f,8.0f),
            new RoadSegment(-75.0f,-310.0f,-40.0f,-310.0f,8.0f),
            new RoadSegment(-40.0f,-350.0f,-40.0f,-416.0f,14.0f),
            new RoadSegment(-57.0f,-390.0f,-40.0f,-390.0f,9.0f),
            new RoadSegment(-40.0f,-416.0f,-40.0f,-443.0f,14.0f),
            new RoadSegment(-40.0f,-443.0f,-480.0f,-443.0f,14.0f),
            new RoadSegment(-480.0f,-443.0f,-480.0f,-26.0f,14.0f),
            new RoadSegment(-480.0f,26.0f,-480.0f,70.0f,14.0f),
            new RoadSegment(-480.0f,70.0f,-450.0f,70.0f,14.0f),
            new RoadSegment(-40.0f,350.0f,-40.0f,379.0f,14.0f),
            new RoadSegment(-365.0f,367.0f,-365.0f,359.0f,12.0f),
            new RoadSegment(-365.0f,359.0f,-52.0f,359.0f,12.0f),
            new RoadSegment(-52.0f,359.0f,-40.0f,379.0f,12.0f),
            new RoadSegment(37.0f,328.0f,52.0f,328.0f,8.0f),
            new RoadSegment(52.0f,328.0f,52.0f,320.0f,8.0f),
            new RoadSegment(-270.0f,90.0f,-270.0f,75.0f,8.0f),
            new RoadSegment(-270.0f,75.0f,-425.0f,75.0f,8.0f),
            new RoadSegment(-425.0f,75.0f,-450.0f,70.0f,8.0f),
            new RoadSegment(-450.0f,70.0f,-480.0f,70.0f,8.0f),
            new RoadSegment(-480.0f,70.0f,-480.0f,23.0f,8.0f),
            new RoadSegment(-480.0f,-23.0f,-480.0f,-443.0f,8.0f),
            new RoadSegment(-480.0f,-443.0f,-40.0f,-443.0f,8.0f),
            new RoadSegment(-40.0f,-443.0f,310.0f,-443.0f,8.0f),
            new RoadSegment(310.0f,-443.0f,310.0f,-438.0f,8.0f),
            new RoadSegment(-320.0f,-200.0f,-320.0f,-298.0f,10.0f),
            new RoadSegment(-320.0f,-298.0f,-285.0f,-298.0f,10.0f),
            new RoadSegment(-180.0f,-200.0f,-180.0f,-340.0f,10.0f),
            new RoadSegment(-180.0f,-340.0f,-40.0f,-340.0f,10.0f),
            new RoadSegment(160.0f,-200.0f,160.0f,-340.0f,12.0f),
            new RoadSegment(160.0f,-340.0f,340.0f,-340.0f,12.0f),
            new RoadSegment(340.0f,-340.0f,340.0f,-200.0f,12.0f),
            new RoadSegment(340.0f,33.0f,340.0f,48.0f,9.0f),
            new RoadSegment(340.0f,48.0f,349.0f,48.0f,9.0f),
            new RoadSegment(420.0f,-200.0f,428.0f,-250.0f,10.0f),
            new RoadSegment(428.0f,-250.0f,428.0f,-320.0f,10.0f),
            new RoadSegment(-40.0f,-200.0f,25.0f,-200.0f,10.0f),
            new RoadSegment(450.0f,-70.0f,490.0f,-70.0f,12.0f),
            new RoadSegment(490.0f,-70.0f,490.0f,-444.0f,12.0f),
            new RoadSegment(490.0f,-444.0f,-40.0f,-444.0f,12.0f),
            new RoadSegment(-40.0f,-444.0f,-40.0f,-416.0f,12.0f),
            new RoadSegment(-290.0f,365.0f,-290.0f,378.0f,9.0f),
            new RoadSegment(428.0f,-320.0f,428.0f,-315.0f,8.0f),
            new RoadSegment(-40.0f,-394.0f,7.5f,-394.0f,12.0f),
            new RoadSegment(420.0f,-48.0f,400.0f,-48.0f,8.0f),
            new RoadSegment(400.0f,-48.0f,382.0f,-46.0f,8.0f),
            new RoadSegment(400.0f,-48.0f,400.0f,-33.0f,8.0f),
        });
        // Purely visual reserved civic sites: no invented facilities or air-defense mechanics.
        public readonly struct PlannedMarker { public readonly string Id,Name; public readonly float X,Z; public PlannedMarker(string id,string name,float x,float z){Id=id;Name=name;X=x;Z=z;} }
        public static readonly IReadOnlyList<PlannedMarker> PlannedMarkers=Array.AsReadOnly(new[]{
            new PlannedMarker("Кл1","Колодец западного квартала",-370.0f,-218.0f),
            new PlannedMarker("Кл2","Колодец ремесленного квартала",260.0f,-182.0f),
            new PlannedMarker("ПЧ1","Пожарный чан кузницы Б10",196.0f,-92.0f),
            new PlannedMarker("ПЧ2","Пожарный чан сухопутных складов",421.0f,-289.0f),
            new PlannedMarker("ДН-1","Плановая условная дозорная точка (без механики)",-70.0f,322.0f),
            new PlannedMarker("ДН-2","Плановая условная дозорная точка (без механики)",28.0f,294.0f),
            new PlannedMarker("ДН-3","Плановая условная дозорная точка (без механики)",-409.0f,355.0f),
            new PlannedMarker("ДН-4","Плановая условная дозорная точка (без механики)",-320.0f,355.0f),
            new PlannedMarker("ДН-5","Плановый условный дозор у восточного порта (без механики)",435.0f,-25.0f),
            new PlannedMarker("ДН-6","Плановый условный дозор у южных ворот и караванной стоянки (без механики)",-70.0f,-366.0f),
            new PlannedMarker("ПЧ3","Пожарный чан Гостиного двора Б9",-200.0f,-68.0f),
            new PlannedMarker("ПЧ4","Пожарный чан Торговой площади",20.0f,-84.0f),
            new PlannedMarker("ПЧ5","Пожарный чан порта / пакгауза",368.0f,-37.0f),
            new PlannedMarker("ПЧ6","Пожарный чан сухопутного склада СК-2",411.0f,-305.0f),
            new PlannedMarker("Кл3","Колодец Торговой площади",-25.0f,-170.0f),
            new PlannedMarker("Кл4","Колодец портовых служб",378.0f,-51.0f),
            new PlannedMarker("Кл5","Колодец у сухопутных складов",411.0f,-271.0f),
            new PlannedMarker("ТАМ-1","Таможня при прибытии Ц1–3 (план)",154.0f,86.0f),
            new PlannedMarker("ТАМ-2","Таможня будущих малых городов (план)",-320.0f,-193.0f),
        });
        public static Plot Get(string id){foreach(var p in Plots)if(p.Id==id)return p;throw new ArgumentException("Unknown approved capital plot "+id);}
        // Mounted models are human-scale inside the larger reserved plots.
        public static Point MerchantHome(string id,Point fallback)
        {
            switch(id){
                case "earth_market":return new Point(-225,-95);
                case "gurt":return new Point(175.8f,-79.5f);
                case "ivor":return new Point(43,-105);
                case "marfa":return new Point(116,-90);
                case "ruta":return new Point(-18,-105);
                case "yaromir":return new Point(74,-105);
                case "marta":return new Point(-3,-152);
                case "amber_caravan":return new Point(-100,-384);
                case "pearl_caravan":return new Point(-85,-400);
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
        {if(Math.Abs(z)>33)return false;foreach(var b in Bridges)if(Math.Abs(x-b.X)<=b.Width*.5f)return true;return false;}
        // Wading canal. Shallow solid river bed and continuous gentle banks:
        // no global "water realm" toggling or changing swimming/speed.
        public static float BedHeight(float z)=>Math.Abs(z)>=RiverHalf?0f:RiverBed*Math.Min(1f,(RiverHalf-Math.Abs(z))/4f);
        public static bool DockAt(float x,float z)=>Math.Abs(z+19)<=11&&(Math.Abs(x-280)<=9||Math.Abs(x-395)<=9);
        public static float Floor(float x,float z)=>BridgeAt(x,z)||DockAt(x,z)?BridgeTop:BedHeight(z);
        public static bool OnRoad(float x,float z)
        {if(BridgeAt(x,z)||DockAt(x,z))return true;if(Math.Abs(z)<RiverHalf)return false;foreach(var r in Roads)if(r.Contains(x,z))return true;return false;}
        public static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
        public static bool Inside(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=HalfX-1&&Math.Abs(z)<=HalfZ-1;
        public static bool CaravanApron(float x,float z)=>Finite(x)&&Finite(z)&&x>=-149&&x<=14&&z>=-418&&z<=-349;
        // Full reserved outer region remains bounded and restore collision checked.
        public static bool SavePosition(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=OuterHalfX-1&&z>=OuterSouth+1&&z<=OuterNorth-1;
        public static bool LegacyPosition(float x,float z)=>Finite(x)&&Finite(z)&&Math.Abs(x)<=45&&Math.Abs(z)<=45;
        public static bool PositionValid(int layout,float x,float z)=>layout==0?LegacyPosition(x,z):layout==Version&&SavePosition(x,z);
        public static Point RestorePoint(int layout,float x,float z)=>layout==Version&&SavePosition(x,z)?new Point(x,z):Spawn;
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
