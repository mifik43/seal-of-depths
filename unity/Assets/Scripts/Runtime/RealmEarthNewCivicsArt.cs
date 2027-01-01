using UnityEngine;
namespace SealUnity
{
    // New reviewed architecture, no fictitious shop functionality or new
    // character assignments. Both closed buildings retain the source metre pivot.
    public static class RealmEarthNewCivicsArt
    {
        public const string ArtisanName="Earth R2 original brick artisan shop";
        public const string PharmacyName="Earth B11 original apothecary";
        public const string ArtisanFootpath="Artisan entry pedestrian link";
        public const string PharmacyFootpath="Apothecary entry pedestrian link";
        public static readonly Vector3 ArtisanPosition=new Vector3(118,0,-105);
        public static readonly Vector3 PharmacyPosition=new Vector3(55,0,-108);
        public const float ArtisanRoadEdge=-112f,PharmacyRoadEdge=67f;
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void ArtisanColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed masonry and wood shop body",-4.50f,-3.0f,0,3.0f,3.32f,6.12f);
            Box(b,"Visible stone shop plinth",-4.59f,-3.09f,0,3.09f,3.41f,.42f);
            for(int i=0;i<2;i++)b.Solid("Actual low shop step",.93f,-3.30f-i*.19f,.28f-i*.14f,1.44f,.55f,.16f);
            Box(b,"Covered shop awning upper volume",-4.05f,-3.78f,2.50f,-.38f,-3.0f,2.61f);
            Box(b,"Covered shop door awning upper volume",.28f,-3.78f,2.70f,1.60f,-3.0f,2.82f);
            Box(b,"Woodshed stone low deck",3.0f,-2.48f,0,5.0f,1.03f,.24f);
            Box(b,"Woodshed side cladding",4.945f,-2.48f,.13f,5.055f,1.03f,2.71f);
            foreach(float y in new[]{-2.48f,1.03f})b.Solid("Real woodshed post",4.92f,y,1.42f,.18f,.20f,2.83f);
            Box(b,"Woodshed overhead roof",3.0f,-2.73f,2.53f,5.25f,1.28f,2.66f);
            Box(b,"Visible stacked fuelwood",3.09f,-2.71f,.24f,4.52f,-1.89f,1.48f);
            foreach(var at in new[]{new Vector2(-4.0f,-3.56f),new Vector2(2.32f,-3.55f),new Vector2(4.55f,-2.92f)})
                b.Solid("Visible barrel",at.x,at.y,.43f,.52f,.52f,.67f);
            b.Solid("Real bench volume",-2.10f,-3.67f,.42f,1.48f,.35f,.55f);
            Box(b,"Closed upper roof lower volume",-4.40f,-2.94f,6.12f,2.90f,3.20f,6.30f);
        }
        static void PharmacyColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed mint stucco apothecary shell",-5.3f,-3.45f,0,5.3f,3.45f,6.55f);
            Box(b,"Ashlar foundation",-5.35f,-3.50f,0,5.35f,3.50f,.48f);
            Box(b,"Closed central projecting entry",-1.925f,-3.82f,0,1.925f,-3.45f,6.55f);
            for(int i=0;i<3;i++){float h=.48f*(i+1)/3;b.Solid("Actual broad stone entry tread",0,-4.47f+i*.19f,h*.5f,2.15f,.24f,h);}
            // Canopy overhead remains walkable below.
            Box(b,"Apothecary overhead arched canopy", -1.32f,-4.87f,3.02f,1.32f,-3.81f,3.12f);
            foreach(float x in new[]{-4.65f,-4.06f,2.86f,4.65f})b.Solid("Original herb planter pot",x,-4.11f,.36f,.84f,.84f,.62f);
            Box(b,"Lower enclosed roof",-5.2f,-3.4f,6.55f,5.2f,3.4f,6.64f);
        }
        public const string BakeryName="Earth PK-1 original bakery";
        public const string StableName="Earth B7 original stable";
        public const string BathName="Earth Bn original bathhouse";
        public const string BakeryFootpath="Bakery entry pedestrian link";
        public const string StableFootpath="Stable entry pedestrian link";
        public const string BathFootpath="Bathhouse entry pedestrian link";
        public static readonly Vector3 BakeryPosition=new Vector3(13,0,-109);
        public static readonly Vector3 StablePosition=new Vector3(-189,0,58);
        public static readonly Vector3 BathPosition=new Vector3(-110,0,-111);
        public const float BakeryRoadEdge=-98f,StableRoadEdge=45.5f,BathRoadEdge=-125f;
        static void BakeryColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed bakery masonry", -4.7f,-3.2f,0,4.7f,3.2f,3.8f);
            Box(b,"Visible bakery foundation",-4.76f,-3.26f,0,4.76f,3.26f,.42f);
            Box(b,"Bread display solid counter",-4f,-4.14f,0,.3f,-3.37f,1.175f);
            Box(b,"Canvas awning overhead",-4.35f,-4.43f,2.74f,.65f,-3.35f,3.18f);
            Box(b,"Visible entrance step",2.025f,-3.90f,.22f,3.775f,-3.22f,.42f);
        }
        static void StableColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed timber carriage stable",-8.1f,-4.1f,0,8.1f,4.1f,3.85f);
            Box(b,"Visible stable foundation",-8.14f,-4.14f,0,8.14f,4.14f,.36f);
            foreach(float x in new[]{-3f,3f})Box(b,"Solid carriage door sill",x-1.7f,-4.81f,.16f,x+1.7f,-4.13f,.36f);
            Box(b,"Real feed trough",-7.48f,-5.35f,0,-5.15f,-4.51f,.95f);
            Box(b,"Real wagon bed and wheels",6f,-5.735f,0,7.6f,-4.90f,.90f);
            Box(b,"Visible cart shafts",6.4f,-4.9f,.63f,7.2f,-3.77f,1.02f);
        }
        static void BathColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed brick bathhouse",-5.4f,-3.375f,0,5.4f,3.375f,3.8f);
            Box(b,"Visible ashlar bath foundation",-5.46f,-3.435f,0,5.46f,3.435f,.42f);
            Box(b,"Actual porch landing",-1.67f,-4.61f,0,1.67f,-3.29f,.62f);
            Box(b,"Actual lower tread",-1.82f,-4.91f,0,1.82f,-4.49f,.22f);
            foreach(float x in new[]{-1.47f,1.47f})b.Solid("Real wooden porch pillar",x,-4.37f,1.62f,.20f,.20f,2.86f);
            Box(b,"Overhead porch roof",-1.775f,-4.81f,2.90f,1.775f,-2.99f,3.10f);
        }
        public static bool TryBuildBakery(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,BakeryName,"bakery",BakeryPosition,180,palette,BakeryColliders,out b,true);
        public static bool TryBuildStable(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,StableName,"stable",StablePosition,0,palette,StableColliders,out b,true);
        public static bool TryBuildBath(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,BathName,"bathhouse",BathPosition,90,palette,BathColliders,out b,true);
        public static Vector3 BakeryApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(2.9f,-4.70f,0));
        public static Vector3 StableApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-3,-5.50f,0));
        public static Vector3 BathApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.65f,0));
        public const string PackhouseName="Earth PAK original riverside packhouse";
        public const string FishExchangeName="Earth RB original fish exchange";
        public const string TownhouseName="Earth R1 original carved teal townhouse";
        public const string PackhouseFootpath="Packhouse coastal pedestrian link";
        public const string FishExchangeFootpath="Fish exchange pedestrian link";
        public const string TownhouseFootpath="Townhouse pedestrian alley link";
        public static readonly Vector3 PackhousePosition=new Vector3(201,0,-45);
        public static readonly Vector3 FishExchangePosition=new Vector3(176,0,-57);
        public static readonly Vector3 TownhousePosition=new Vector3(-205,0,-160);
        public const float PackhouseRoadEdge=-26f,FishExchangeRoadEdge=163f,TownhouseRoadEdge=-198.4f;
        static void PackhouseColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed riverside masonry", -7.4f,-3.325f,0,7.4f,3.325f,4.7f);
            Box(b,"Actual ashlar foundation",-7.46f,-3.385f,0,7.46f,3.385f,.42f);
            Box(b,"Stone loading platform",-6.525f,-4.78f,0,4.025f,-3.20f,.46f);
            foreach(float x in new[]{-6.5f,-.9f,3.95f})b.Solid("Real freight canopy post",x,-4.74f,2.05f,.22f,.22f,3.20f);
            Box(b,"Overhead loading canopy",-6.73f,-4.96f,3.52f,4.18f,-3.33f,4.05f);
            foreach(float x in new[]{-6f,-5.1f,3.1f})b.Solid("Visible freight crate",x,-3.99f,.76f,.83f,.72f,.60f);
            foreach(float x in new[]{5.5f,6.16f})b.Solid("Visible cargo barrel",x,-4.06f,.39f,.64f,.64f,.78f);
        }
        static void FishExchangeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed brick exchange body",-6.1f,-3.55f,0,6.1f,3.55f,3.55f);
            Box(b,"Actual stone foundation",-6.16f,-3.61f,0,6.16f,3.61f,.42f);
            foreach(float x in new[]{-4.25f,-1.45f,1.21f})b.Solid("Solid visible fish display counter",x,-4.06f,.59f,2.38f,.83f,1.18f);
            foreach(float x in new[]{-5.6f,-2.83f,-.06f,2.55f})b.Solid("Real canvas post",x,-4.62f,1.47f,.14f,.16f,2.94f);
            Box(b,"Overhead canvas",-5.87f,-4.98f,2.91f,2.79f,-3.56f,3.26f);
            b.Solid("Visible barrel",5.18f,-4.08f,.39f,.64f,.64f,.78f);
            b.Solid("Actual stone entrance tread",3.9f,-3.90f,.32f,1.85f,.68f,.20f);
        }
        static void TownhouseColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed two-storey timber house",-3.8f,-3.2f,0,3.8f,3.2f,5.75f);
            Box(b,"Visible stone foundation",-3.86f,-3.26f,0,3.86f,3.26f,.48f);
            Box(b,"Visible street balcony overhead",-.60f,-4.43f,3.10f,3.10f,-3.25f,3.30f);
            foreach(float x in new[]{-.48f,2.98f})b.Solid("Actual balcony roof post",x,-4.40f,4.4f,.14f,.14f,2.20f);
            for(int i=0;i<2;i++)b.Solid("Actual entrance tread",-2.52f,-3.82f-i*.28f,.20f-i*.09f,1.35f+i*.10f,.43f,.22f-i*.08f);
        }
        public static bool TryBuildPackhouse(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,PackhouseName,"packhouse",PackhousePosition,180,palette,PackhouseColliders,out b,true);
        public static bool TryBuildFishExchange(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,FishExchangeName,"fishexchange",FishExchangePosition,90,palette,FishExchangeColliders,out b,true);
        public static bool TryBuildTownhouse(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,TownhouseName,"townhouse",TownhousePosition,-90,palette,TownhouseColliders,out b,true);
        public static Vector3 PackhouseApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(1.3f,-5.65f,0));
        public static Vector3 FishExchangeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(3.9f,-5.65f,0));
        public static Vector3 TownhouseApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-2.52f,-5.1f,0));
        public const string WaterTowerName="Earth VB original octagonal water tower";
        public const string InsuranceName="Earth STRAH original insurance office";
        public const string CreamMansionName="Earth ZhS original cream mansard residence";
        public const string WaterTowerFootpath="Water tower pedestrian link";
        public const string InsuranceFootpath="Insurance office pedestrian link";
        public const string CreamMansionFootpath="Cream mansion pedestrian link";
        public static readonly Vector3 WaterTowerPosition=new Vector3(-171,0,34);
        public static readonly Vector3 InsurancePosition=new Vector3(-118,0,32);
        public static readonly Vector3 CreamMansionPosition=new Vector3(120,0,-160);
        public const float WaterTowerRoadEdge=40.5f,InsuranceRoadEdge=26f,CreamMansionRoadEdge=130f;
        static void TowerColliders(RealmRussianArchitecture.Building b)
        {
            // Four in-bound rectangles reconstruct each real octagonal footprint.
            foreach(float a in new[]{0f,Mathf.PI/4,Mathf.PI/2,Mathf.PI*3/4}){
                b.Solid("Octagonal stone plinth",0,0,.225f,4.72f,1.95f,.45f,a);
                b.Solid("Closed octagonal brick shaft",0,0,3.98f,4.34f,1.79f,7.15f,a);
                b.Solid("Upper transition drum",0,0,7.47f,4.62f,1.91f,.66f,a);
                b.Solid("Closed elevated water reservoir",0,0,8.78f,5.02f,2.07f,2.0f,a);
            }
            b.Solid("Actual stone upper step",0,-2.46f,.44f,1.50f,.50f,.22f);
            b.Solid("Actual stone lower step",0,-2.71f,.16f,1.68f,.37f,.31f);
        }
        static void InsuranceColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed cream office",-6.20f,-3.0f,0,6.20f,3.0f,4.4f);
            Box(b,"Raised real ashlar base",-6.26f,-3.06f,0,6.26f,3.06f,.58f);
            Box(b,"Actual portico landing",-1.77f,-4.125f,0,1.77f,-2.955f,.64f);
            Box(b,"Actual lower tread",-1.875f,-4.445f,0,1.875f,-4.035f,.24f);
            foreach(float x in new[]{-1.4f,1.4f})b.Solid("Actual stone portico column",x,-3.79f,2.075f,.35f,.35f,2.93f);
            Box(b,"Overhead entablature", -1.675f,-4.09f,3.535f,1.675f,-3.51f,3.825f);
        }
        static void CreamMansionColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed two-storey cream dwelling",-5.3f,-3.4f,0,5.3f,3.4f,5.8f);
            Box(b,"Actual stone plinth",-5.37f,-3.47f,0,5.37f,3.47f,.50f);
            Box(b,"Real elevated stone balcony",-.545f,-4.505f,3.125f,2.905f,-3.315f,3.375f);
            Box(b,"Real entrance landing",-4.485f,-4.11f,0,-2.615f,-3.45f,.52f);
            Box(b,"Real lower stone step",-4.58f,-4.45f,0,-2.52f,-4.05f,.24f);
            Box(b,"Overhead entrance shelter",-4.625f,-4.52f,2.87f,-2.475f,-3.24f,3.02f);
        }
        public static bool TryBuildWaterTower(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,WaterTowerName,"watertower",WaterTowerPosition,180,palette,TowerColliders,out b,true);
        public static bool TryBuildInsurance(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,InsuranceName,"insurance",InsurancePosition,0,palette,InsuranceColliders,out b,true);
        public static bool TryBuildCreamMansion(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,CreamMansionName,"creammansion",CreamMansionPosition,-90,palette,CreamMansionColliders,out b,true);
        public static Vector3 WaterTowerApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-3.7f,0));
        public static Vector3 InsuranceApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.0f,0));
        public static Vector3 CreamMansionApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-3.55f,-5.15f,0));
        public const string DryTimberName="Earth SK1 original timber caravan warehouse";
        public const string DryBrickName="Earth SK2 original masonry caravan warehouse";
        public const string YardHouseName="Earth Zh3 original carved timber courtyard home";
        public const string PlasterHouseName="Earth Zh3 original painted veranda home";
        public const string DryTimberFootpath="Timber warehouse dry access link";
        public const string DryBrickFootpath="Brick warehouse dry access link";
        public const string YardHouseFootpath="Courtyard home pedestrian gate link";
        public const string PlasterHouseFootpath="Veranda home pedestrian link";
        public static readonly Vector3 DryTimberPosition=new Vector3(195,0,-139);
        public static readonly Vector3 DryBrickPosition=new Vector3(195,0,-173);
        public static readonly Vector3 YardHousePosition=new Vector3(-112,0,-149);
        public static readonly Vector3 PlasterHousePosition=new Vector3(-112,0,-163);
        public const float WarehouseRoadEdge=217f,WestHomesRoadEdge=-125f;
        static void DryTimberColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed dry timber warehouse",-8.30f,-4.25f,0,8.30f,4.25f,4.8f);
            Box(b,"Actual stone foundation",-8.36f,-4.31f,0,8.36f,4.31f,.60f);
            Box(b,"Actual raised cargo deck",-5.90f,-5.63f,0,5.90f,-4.27f,.56f);
            Box(b,"Actual shallow ramp edge",-5.90f,-5.87f,0,5.90f,-5.53f,.26f);
            foreach(float x in new[]{-5.85f,0f,5.85f})b.Solid("Actual canopy support",x,-5.54f,2.25f,.23f,.23f,3.40f);
            foreach(float x in new[]{-5.1f,-4.2f,4.2f,5.1f})b.Solid("Visible timber cargo crate",x,-4.96f,.86f,.83f,.72f,.60f);
            Box(b,"Actual overhead canopy",-6.07f,-5.78f,3.76f,6.07f,-4.20f,4.20f);
        }
        static void DryBrickColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed dry masonry warehouse",-7.10f,-4f,0,7.10f,4f,4.7f);
            Box(b,"Actual stone warehouse foundation",-7.16f,-4.06f,0,7.16f,4.06f,.46f);
            foreach(float x in new[]{-3.55f,3.55f})b.Solid("Visible threshold",x,-4.49f,.22f,3.10f,.81f,.44f);
            foreach(float x in new[]{-5.8f,-4.9f,5f,5.9f})b.Solid("Visible cargo crate",x,-4.78f,.30f,.83f,.72f,.60f);
        }
        static void YardHouseColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed traditional timber dwelling",-3.30f,-2.90f,0,3.30f,2.90f,3f);
            Box(b,"Actual stone house base",-3.36f,-2.96f,0,3.36f,2.96f,.38f);
            Box(b,"Connected closed service wing",2.96f,-1.30f,0,6.16f,2.50f,2.40f);
            Box(b,"Original entrance step",-2.585f,-3.68f,0,-1.315f,-3.16f,.38f);
            Box(b,"Visible narrow fence near gate",-3.82f,-4.41f,0,-3.00f,-4.23f,1.14f);
            Box(b,"Visible front fence east of open gate",-1.23f,-4.41f,0,6.42f,-4.23f,1.14f);
            Box(b,"Visible return fence",6.27f,-4.41f,0,6.43f,2.69f,1.14f);
            foreach(float x in new[]{-3.05f,-1.15f})b.Solid("Actual gate posts",x,-4.32f,.68f,.19f,.18f,1.36f);
        }
        static void PlasterHouseColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed modest painted house",-3.90f,-2.90f,0,3.90f,2.90f,3.15f);
            Box(b,"Visible rubble foundation",-3.97f,-2.97f,0,3.97f,2.97f,.42f);
            Box(b,"Closed front timber veranda",-.965f,-4.275f,0,3.765f,-2.925f,2.905f);
            Box(b,"Visible veranda stone base",-1.01f,-4.325f,0,3.81f,-2.875f,.38f);
            Box(b,"Visible front landing",1.89f,-4.82f,0,3.31f,-4.24f,.45f);
            Box(b,"Visible low step",1.795f,-5.105f,0,3.405f,-4.715f,.17f);
            Box(b,"Visible bench",-3.165f,-3.70f,0,-1.715f,-3.36f,.54f);
        }
        public static bool TryBuildDryTimber(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,DryTimberName,"drytimber",DryTimberPosition,-90,palette,DryTimberColliders,out b,true);
        public static bool TryBuildDryBrick(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,DryBrickName,"drybrick",DryBrickPosition,-90,palette,DryBrickColliders,out b,true);
        public static bool TryBuildYardHouse(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,YardHouseName,"yardhouse",YardHousePosition,90,palette,YardHouseColliders,out b,true);
        public static bool TryBuildPlasterHouse(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,PlasterHouseName,"plasterhouse",PlasterHousePosition,90,palette,PlasterHouseColliders,out b,true);
        public static Vector3 DryTimberApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-3.4f,-6.5f,0));
        public static Vector3 DryBrickApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-3.55f,-5.85f,0));
        public static Vector3 YardHouseApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-1.95f,-5.0f,0));
        public static Vector3 PlasterHouseApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(2.6f,-5.76f,0));
        public const string ArchiveName="Earth ARH original civic archive";
        public const string TreasuryName="Earth KAZ original treasury";
        public const string WaterEmbassyName="Earth VOD-P original maritime embassy";
        public const string ArchiveFootpath="Archive entry pedestrian link";
        public const string TreasuryFootpath="Treasury entry pedestrian link";
        public const string WaterEmbassyFootpath="Maritime embassy entry pedestrian link";
        public static readonly Vector3 ArchivePosition=new Vector3(184,0,160);
        public static readonly Vector3 TreasuryPosition=new Vector3(-78,0,34);
        public static readonly Vector3 WaterEmbassyPosition=new Vector3(180,0,64);
        public const float ArchiveRoadEdge=148f,TreasuryRoadEdge=26f,WaterEmbassyRoadEdge=164f;
        static void ArchiveColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed civic archive masonry",-7.5f,-4.5f,0,7.5f,4.5f,6.9f);
            Box(b,"Visible archive foundation",-7.56f,-4.56f,0,7.56f,4.56f,.50f);
            Box(b,"Closed projecting archive risalit",-2.03f,-5.20f,.5f,2.03f,-4.40f,7.44f);
            Box(b,"Actual archive threshold",-1.32f,-6.13f,0,1.32f,-5.25f,.50f);
            Box(b,"Visible broad lower tread",-1.40f,-6.44f,0,1.40f,-6.10f,.22f);
        }
        static void TreasuryColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed treasury masonry",-7.5f,-3.45f,0,7.5f,3.45f,4.75f);
            Box(b,"Visible treasury plinth",-7.56f,-3.51f,0,7.56f,3.51f,.48f);
            Box(b,"Actual broad treasury landing",-2.49f,-5f,0,2.49f,-3.90f,.48f);
            Box(b,"Actual lower tread",-2.575f,-5.27f,0,2.575f,-4.97f,.20f);
            foreach(float x in new[]{-1.94f,-1.15f,1.15f,1.94f})b.Solid("Visible stone pier",x,-3.97f,2.28f,.42f,.43f,3.60f);
            Box(b,"Overhead stone entablature",-2.4f,-4.335f,4.045f,2.4f,-3.565f,4.395f);
        }
        static void MaritimeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed maritime embassy masonry",-6.85f,-4.05f,0,6.85f,4.05f,5.9f);
            Box(b,"Visible embassy stone foundation",-6.91f,-4.11f,0,6.91f,4.11f,.52f);
            // Six thin rotated rectangles conservatively cover the real polygonal pavilion.
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/6;
                b.Solid("Closed polygonal maritime pavilion",0,0,3.375f,3.84f,1.0f,5.71f,a,new Vector3(0,-4.08f,0));
                b.Solid("Actual stone polygonal pavilion base",0,0,.26f,4.0f,1.0f,.52f,a,new Vector3(0,-4.08f,0));
            }
            Box(b,"Actual embassy threshold",-1.175f,-6.82f,0,1.175f,-6.10f,.52f);
            Box(b,"Actual embassy lower tread",-1.275f,-7.165f,0,1.275f,-6.795f,.24f);
        }
        public static bool TryBuildArchive(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,ArchiveName,"archivehouse",ArchivePosition,90,p,ArchiveColliders,out b,true);
        public static bool TryBuildTreasury(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,TreasuryName,"treasuryhouse",TreasuryPosition,0,p,TreasuryColliders,out b,true);
        public static bool TryBuildWaterEmbassy(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,WaterEmbassyName,"waterembassy",WaterEmbassyPosition,90,p,MaritimeColliders,out b,true);
        public static Vector3 ArchiveApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-7.05f,0));
        public static Vector3 TreasuryApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.95f,0));
        public static Vector3 WaterEmbassyApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-7.80f,0));
        public const string SkyEmbassyName="Earth N original sky embassy";
        public const string WestOfficeName="Earth RU1 original civic reception";
        public const string MarketOfficeName="Earth RU2 original market clerk office";
        public const string RoadInnName="Earth Kr original timber roadside inn";
        public const string SkyEmbassyFootpath="Sky embassy pedestrian link";
        public const string WestOfficeFootpath="West civic reception pedestrian link";
        public const string MarketOfficeFootpath="Market clerk pedestrian link";
        public const string RoadInnFootpath="Roadside inn pedestrian link";
        public static readonly Vector3 SkyEmbassyPosition=new Vector3(-86,0,235);
        public static readonly Vector3 WestOfficePosition=new Vector3(-202,0,34);
        public static readonly Vector3 MarketOfficePosition=new Vector3(-4,0,-125);
        public static readonly Vector3 RoadInnPosition=new Vector3(-89,0,-100);
        public const float SkyEmbassyRoadEdge=211f,WestOfficeRoadEdge=40.5f,MarketOfficeRoadEdge=-16f,RoadInnRoadEdge=-93f;
        static void SkyEmbassyColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed sky embassy masonry",-8.6f,-5.2f,0,8.6f,5.2f,6.8f);
            Box(b,"Actual embassy foundation",-8.66f,-5.26f,0,8.66f,5.26f,.56f);
            Box(b,"Closed central tall pavilion",-2.15f,-6.21f,.56f,2.15f,-3.63f,8.44f);
            Box(b,"Real central pavilion plinth",-2.215f,-6.25f,0,2.215f,-3.59f,.56f);
            Box(b,"Actual stone landing",-1.375f,-7.13f,0,1.375f,-6.23f,.56f);
            Box(b,"Actual broad lower step",-1.50f,-7.47f,0,1.50f,-7.09f,.23f);
            foreach(float x in new[]{-1.30f,1.30f})b.Solid("Visible stone porch column",x,-6.87f,2.13f,.23f,.23f,3.14f);
            Box(b,"Actual high entry canopy",-1.515f,-7.275f,3.73f,1.515f,-6.025f,3.91f);
        }
        static void WestOfficeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed west civic reception",-7f,-3.6f,0,7f,3.6f,4.62f);
            Box(b,"Actual stone foundation",-7.06f,-3.66f,0,7.06f,3.66f,.48f);
            Box(b,"Visible stone landing",-1.20f,-4.445f,0,1.20f,-3.695f,.48f);
            Box(b,"Visible lower entry tread",-1.295f,-4.645f,0,1.295f,-4.415f,.20f);
        }
        static void MarketOfficeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed timber market office",-4.45f,-3.25f,0,4.45f,3.25f,3.72f);
            Box(b,"Visible foundation",-4.51f,-3.31f,0,4.51f,3.31f,.42f);
            Box(b,"Actual covered porch step",-1.22f,-4.34f,0,1.22f,-3.34f,.42f);
            Box(b,"Actual lower tread",-1.30f,-4.62f,0,1.30f,-4.34f,.20f);
            foreach(float x in new[]{-1.09f,1.09f})b.Solid("Visible porch pillar",x,-4.07f,1.74f,.18f,.18f,2.64f);
            Box(b,"Actual covered porch roof",-1.47f,-4.605f,2.88f,1.47f,-2.935f,3.05f);
        }
        static void RoadInnColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed timber inn",-5.25f,-3.5f,0,5.25f,3.5f,5.5f);
            Box(b,"Actual foundation",-5.31f,-3.56f,0,5.31f,3.56f,.46f);
            Box(b,"Actual covered landing",-1.56f,-4.57f,0,1.56f,-3.67f,.46f);
            Box(b,"Actual lower tread",-1.66f,-4.87f,0,1.66f,-4.53f,.20f);
            foreach(float x in new[]{-1.95f,1.95f})b.Solid("Real porch support",x,-4.65f,1.77f,.23f,.23f,3.15f);
            Box(b,"Real elevated balcony slab",-2.09f,-4.82f,3.005f,2.09f,-3.54f,3.235f);
        }
        public static bool TryBuildSkyEmbassy(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,SkyEmbassyName,"skyembassy",SkyEmbassyPosition,0,p,SkyEmbassyColliders,out b,true);
        public static bool TryBuildWestOffice(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,WestOfficeName,"westoffice",WestOfficePosition,180,p,WestOfficeColliders,out b,true);
        public static bool TryBuildMarketOffice(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,MarketOfficeName,"marketoffice",MarketOfficePosition,90,p,MarketOfficeColliders,out b,true);
        public static bool TryBuildRoadInn(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,RoadInnName,"roadinn",RoadInnPosition,180,p,RoadInnColliders,out b,true);
        public static Vector3 SkyEmbassyApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-8.12f,0));
        public static Vector3 WestOfficeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.30f,0));
        public static Vector3 MarketOfficeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.25f,0));
        public static Vector3 RoadInnApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.50f,0));
        public const string PotterHomeName="Earth R3 original pottery cottage";
        public const string WeaverHomeName="Earth R3 original blue weaver house";
        public const string CarpenterHomeName="Earth NP original carpenter cottage";
        public const string PlainHomeName="Earth NP original plastered dwelling";
        public const string PotterHomeFootpath="Pottery cottage pedestrian link";
        public const string WeaverHomeFootpath="Weaver house pedestrian link";
        public const string CarpenterHomeFootpath="Carpenter cottage pedestrian link";
        public const string PlainHomeFootpath="Lower posad plastered home pedestrian link";
        public static readonly Vector3 PotterHomePosition=new Vector3(30,0,-138.5f);
        public static readonly Vector3 WeaverHomePosition=new Vector3(30,0,-161);
        public static readonly Vector3 CarpenterHomePosition=new Vector3(-65,0,-126.3f);
        public static readonly Vector3 PlainHomePosition=new Vector3(-65,0,-138);
        public const float R3WestRoadEdge=-16f,LowerPosadEastRoadEdge=-24f;
        static void PotterHomeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed pottery cottage masonry",-3.8f,-3,0,3.8f,3,3.45f);
            Box(b,"Actual masonry plinth",-3.86f,-3.06f,0,3.86f,3.06f,.46f);
            Box(b,"Closed connected side annex",3.72f,-1.375f,0,6.72f,2.475f,2.55f);
            Box(b,"Actual cottage doorstep",-3.09f,-3.755f,0,-1.55f,-3.105f,.46f);
            Box(b,"Pottery table actual top",3.93f,-2.93f,.6f,6.13f,-2.21f,.74f);
            foreach(float x in new[]{4.11f,5.95f})foreach(float y in new[]{-2.87f,-2.27f})
                b.Solid("Visible drying table leg",x,y,.30f,.15f,.15f,.60f);
            b.Solid("Actual large pottery jar",4.25f,-2.62f,.99f,.5f,.5f,.48f);
            b.Solid("Actual tall pottery jar",5.02f,-2.62f,1.04f,.58f,.58f,.58f);
            b.Solid("Actual small pottery jar",5.78f,-2.62f,.96f,.46f,.46f,.42f);
            Box(b,"Visible side yard fence",6.73f,-2.22f,0,6.91f,2.76f,1.14f);
        }
        static void WeaverHomeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed blue timber weaver house",-3.7f,-2.9f,0,3.7f,2.9f,4.25f);
            Box(b,"Actual stone foundation",-3.76f,-2.96f,0,3.76f,2.96f,.42f);
            Box(b,"Closed side entrance annex",3.695f,-2.58f,0,6.145f,.62f,2.80f);
            Box(b,"Visible side annex plinth",3.645f,-2.63f,0,6.195f,.67f,.40f);
            Box(b,"Actual cottage landing",-3.19f,-3.715f,0,-1.71f,-3.145f,.42f);
            Box(b,"Visible household bench",1.16f,-3.70f,0,2.74f,-3.34f,.52f);
            Box(b,"Actual side fence",6.39f,-3.23f,0,6.57f,2.20f,1.14f);
        }
        static void CarpenterHomeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed carpenter cottage",-3.3f,-2.75f,0,3.3f,2.75f,3.03f);
            Box(b,"Actual stone cottage foundation",-3.36f,-2.81f,0,3.36f,2.81f,.35f);
            Box(b,"Visible rear shed wall",3.37f,1.43f,.17f,6.01f,1.61f,2.35f);
            Box(b,"Real shed stone platform",3.34f,-1.85f,0,6.04f,1.57f,.24f);
            foreach(float x in new[]{3.45f,5.9f})b.Solid("Real shed post",x,-1.73f,1.32f,.18f,.18f,2.15f);
            Box(b,"Visible stacked timber planks",3.62f,-.61f,.24f,5.74f,.17f,.80f);
            Box(b,"Open high shed roof",3.18f,-1.95f,2.35f,6.18f,1.77f,3f);
            Box(b,"Actual cottage doorstep",-2.40f,-3.545f,0,-1.06f,-2.975f,.35f);
        }
        static void PlainHomeColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed lower posad dwelling",-3.75f,-2.875f,0,3.75f,2.875f,3.16f);
            Box(b,"Actual foundation",-3.81f,-2.935f,0,3.81f,2.935f,.42f);
            Box(b,"Closed glazed entry",-1.18f,-3.985f,0,1.18f,-2.875f,2.50f);
            Box(b,"Actual veranda foundation",-1.22f,-4.035f,0,1.22f,-2.825f,.42f);
            Box(b,"Visible entrance step",-.685f,-4.68f,0,.685f,-4.04f,.42f);
            Box(b,"Actual bench",-3.06f,-3.50f,0,-1.50f,-3.14f,.53f);
        }
        public static bool TryBuildPotterHome(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,PotterHomeName,"potterhouse",PotterHomePosition,90,p,PotterHomeColliders,out b,true);
        public static bool TryBuildWeaverHome(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,WeaverHomeName,"weaverhouse",WeaverHomePosition,90,p,WeaverHomeColliders,out b,true);
        public static bool TryBuildCarpenterHome(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,CarpenterHomeName,"carpenterhouse",CarpenterHomePosition,-90,p,CarpenterHomeColliders,out b,true);
        public static bool TryBuildPlainHome(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,PlainHomeName,"plainhouse",PlainHomePosition,-90,p,PlainHomeColliders,out b,true);
        public static Vector3 PotterHomeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-2.32f,-4.35f,0));
        public static Vector3 WeaverHomeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-2.45f,-4.35f,0));
        public static Vector3 CarpenterHomeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(-1.73f,-4.15f,0));
        public static Vector3 PlainHomeApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.30f,0));
        // Historic reference-inspired closed residences. The mesh remains exact source metres.
        public const string ReferenceRedName="Earth R3 carved red roof historic residence";
        public const string ReferenceLogName="Earth R1 two-storey log manor with balcony";
        public const string ReferenceTealName="Earth ZhS turquoise pavilion residence";
        public const string ReferenceRedFootpath="Carved manor pedestrian link";
        public const string ReferenceLogFootpath="Historic log manor pedestrian link";
        public const string ReferenceTealFootpath="Turquoise pavilion pedestrian link";
        // B5 belongs to the distinct brick merchant house. This home faces the east R3 street.
        public static readonly Vector3 ReferenceRedPosition=new Vector3(40,0,-138.5f);
        // Keep the ochre courtyard and its gate clear; use the vacant south end of R1.
        public static readonly Vector3 ReferenceLogPosition=new Vector3(-186.8f,0,-170);
        public static readonly Vector3 ReferenceTealPosition=new Vector3(102,0,-164);
        public const float ReferenceRedRoadEdge=67f,ReferenceLogRoadEdge=-198.4f,ReferenceTealRoadEdge=73f;
        static void ReferenceRedColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed main hewn timber manor",-7.5f,-4.5f,0,7.5f,4.5f,6.6f);
            Box(b,"Real main foundation",-7.56f,-4.56f,0,7.56f,4.56f,.46f);
            Box(b,"Closed projecting center risalit",-2.125f,-5.92f,0,2.125f,-4.02f,8.81f);
            Box(b,"Central stone base",-2.185f,-5.98f,0,2.185f,-3.96f,.46f);
            Box(b,"Real raised open porch platform",-1.31f,-7.46f,0,1.31f,-6.03f,.46f);
            for(int j=0;j<3;j++)b.Solid("Actual porch stair",0,-7.66f+j*.24f,.46f*(j+1)/6f,2.36f,.26f,.46f*(j+1)/3f);
            foreach(float x in new[]{-1.14f,1.14f})b.Solid("Actual shelter column",x,-7.31f,1.635f,.24f,.20f,2.35f);
            Box(b,"Overhead pitched entry hood",-1.49f,-7.68f,2.75f,1.49f,-5.81f,3.55f);
        }
        static void ReferenceLogColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed two-storey log manor",-7.9f,-4.6f,0,7.9f,4.6f,6.35f);
            Box(b,"Real main stone foundation",-7.96f,-4.66f,0,7.96f,4.66f,.38f);
            Box(b,"Closed upper balcony loft",.50f,-4.70f,6.35f,6.5f,1.50f,8.80f);
            Box(b,"Actual raised balcony decking",1.045f,-5.885f,6.37f,5.955f,-4.795f,6.57f);
            Box(b,"Real porch floor",1.535f,-6.45f,0,4.665f,-4.73f,.38f);
            for(int j=0;j<3;j++)b.Solid("Actual porch step",3.1f,-6.65f+j*.24f,.38f*(j+1)/6f,2.87f,.26f,.38f*(j+1)/3f);
            foreach(float x in new[]{1.705f,4.495f})b.Solid("Real shelter column",x,-6.30f,1.555f,.24f,.20f,2.35f);
            Box(b,"Overhead entry roof",1.355f,-6.67f,2.68f,4.845f,-4.51f,3.48f);
        }
        static void ReferenceTealColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed painted timber base",-7.10f,-4.30f,0,7.10f,4.30f,3.65f);
            Box(b,"Actual main stone foundation",-7.16f,-4.36f,0,7.16f,4.36f,.42f);
            Box(b,"Closed twin west pavilion",-7.175f,-4.75f,0,-2.125f,3.05f,6.75f);
            Box(b,"Closed twin east pavilion",2.125f,-4.75f,0,7.175f,3.05f,6.75f);
            Box(b,"Closed upper central connector",-2.075f,-3.14f,3.285f,2.075f,2.94f,5.335f);
            Box(b,"Closed central vestibule",-2.24f,-5.13f,0,2.24f,-3.77f,2.98f);
            Box(b,"Actual vestibule plinth",-2.29f,-5.19f,0,2.29f,-3.71f,.42f);
            Box(b,"Real shallow doorstep",-1.07f,-6.12f,0,1.07f,-5.18f,.36f);
        }
        public static bool TryBuildReferenceRed(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,ReferenceRedName,"refredmanor",ReferenceRedPosition,-90,p,ReferenceRedColliders,out b,true);
        public static bool TryBuildReferenceLog(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,ReferenceLogName,"reflogmanor",ReferenceLogPosition,90,p,ReferenceLogColliders,out b,true);
        public static bool TryBuildReferenceTeal(Transform capital,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,ReferenceTealName,"refturquoise",ReferenceTealPosition,90,p,ReferenceTealColliders,out b,true);
        public static Vector3 ReferenceRedApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-8.35f,0));
        public static Vector3 ReferenceLogApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(3.1f,-7.30f,0));
        public static Vector3 ReferenceTealApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-6.67f,0));
        public const string EmeraldManorName="Earth Zh3 emerald turret historic residence";
        public const string SaltBalconyName="Salt Ford historic high gable home";
        public const string HoneyBlueName="Honey Outpost blue-trim historic dwelling";
        public const string EmeraldFootpath="Emerald residence south pedestrian link";
        public static readonly Vector3 EmeraldPosition=new Vector3(-89.5f,0,-167.5f);
        public static readonly Vector3 SaltBalconyPosition=new Vector3(-9,0,13.3f);
        public static readonly Vector3 HoneyBluePosition=new Vector3(8.7f,0,-17.6f);
        public const float EmeraldRoadEdge=-181.5f;
        static void EmeraldColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed emerald timber body",-5.95f,-4,0,5.95f,4,4.85f);
            Box(b,"Closed west bay",-5.95f,-4.45f,0,-1.85f,3.25f,6f);
            Box(b,"Closed east bay",1.5f,-4.40f,0,6.1f,3.30f,5.25f);
            foreach(float a in new[]{0f,Mathf.PI/4,Mathf.PI/2,Mathf.PI*3/4})
                b.Solid("Closed round turret",.22f,-4.22f,3.22f,3.08f,1.28f,6.44f,a);
            Box(b,"Actual white stone step",6.175f,-.74f,0,6.785f,.74f,.56f);
        }
        static void SaltBalconyColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed tall weathered home",-2.4f,-3.125f,0,2.4f,3.125f,4.98f);
            Box(b,"Closed low attached dwelling",-6.25f,-2.75f,0,-2.29f,2.85f,2.68f);
            Box(b,"Actual balcony deck",-2.325f,-4.16f,2.76f,2.325f,-3.22f,2.94f);
            Box(b,"Visible front doorstep",.015f,-3.8f,0,1.385f,-3.26f,.33f);
        }
        static void HoneyBlueColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed weathered log hut",-3.55f,-2.75f,0,3.55f,2.75f,2.89f);
            Box(b,"Closed side entry",3.52f,-2.495f,0,4.88f,.615f,2.59f);
            Box(b,"Actual entry stair",3.455f,-3.2f,0,4.945f,-2.58f,.32f);
        }
        public static bool TryBuildEmerald(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,EmeraldManorName,"emeraldmanor",EmeraldPosition,0,p,EmeraldColliders,out b,true);
        public static bool TryBuildSaltBalcony(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,SaltBalconyName,"oldbalcony",SaltBalconyPosition,-90,p,SaltBalconyColliders,out b,true);
        public static bool TryBuildHoneyBlue(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,HoneyBlueName,"bluehut",HoneyBluePosition,180,p,HoneyBlueColliders,out b,true);
        public static Vector3 EmeraldApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(7.4f,0,0));
        public static Vector3 SaltBalconyApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(.7f,-4.9f,0));
        public static Vector3 HoneyBlueApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(4.2f,-3.7f,0));
        // Original timber buildings, visual-only placements on the approved plots.
        public const string RoundCarvedName="Earth R3 round carved timber residence";
        public const string JoinedLogName="Earth B8 linked timber courtyard building";
        public const string DarkChapelName="Earth Us small wooden chapel";
        public const string RoundCarvedFootpath="Round carved home side entry link";
        public const string JoinedLogFootpath="Linked timber building east entry link";
        public const string DarkChapelFootpath="Wooden chapel east plaza link";
        public static readonly Vector3 RoundCarvedPosition=new Vector3(54,0,-132);
        public static readonly Vector3 JoinedLogPosition=new Vector3(-190,0,94);
        public static readonly Vector3 DarkChapelPosition=new Vector3(-90,0,64);
        public const float RoundCarvedRoadEdge=67,JoinedLogRoadEdge=-159,DarkChapelRoadEdge=-74;
        static void RoundCarvedColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed carved log dwelling",-4.075f,-3.225f,0,4.075f,3.225f,3.54f);
            Box(b,"Visible side stone step",4.145f,-1.61f,0,4.695f,-.19f,.33f);
        }
        static void JoinedLogColliders(RealmRussianArchitecture.Building b)
        {
            foreach(float x in new[]{-4.07f,4.07f})Box(b,"Closed timber pavilion",x-2.09f,-2.23f,0,x+2.09f,2.23f,5.1f);
            Box(b,"Closed timber connector",-2.05f,-1.95f,0,2.05f,1.95f,3.14f);
            Box(b,"Visible entry stone step",-.8f,-2.595f,0,.8f,-2.045f,.33f);
        }
        static void DarkChapelColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed timber chapel",-4.35f,-3.75f,0,4.35f,3.75f,4.8f);
            foreach(float x in new[]{-6f,6f})Box(b,"Closed timber chapel wing",x-1.7f,-2.9f,0,x+1.7f,2.9f,3.75f);
            Box(b,"Visible porch landing",-1.25f,-5.04f,0,1.25f,-3.86f,.46f);
            for(int j=0;j<3;j++){float cy=-5.24f+j*.24f,h=.46f*(j+1)/3;Box(b,"Visible front step",-1.12f,cy-.13f,0,1.12f,cy+.13f,h);}
            foreach(float x in new[]{-1.08f,1.08f})b.Solid("Real porch post",x,-4.89f,1.635f,.24f,.2f,2.35f);
        }
        public static bool TryBuildRoundCarved(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,RoundCarvedName,"roundcarvedhome",RoundCarvedPosition,0,p,RoundCarvedColliders,out b,true);
        public static bool TryBuildJoinedLog(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,JoinedLogName,"joinedloghouse",JoinedLogPosition,-90,p,JoinedLogColliders,out b,true);
        public static bool TryBuildDarkChapel(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,DarkChapelName,"darkwoodchapel",DarkChapelPosition,-90,p,DarkChapelColliders,out b,true);
        public static Vector3 RoundCarvedApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(5.35f,-.9f,0));
        public static Vector3 JoinedLogApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(0,-3.2f,0));
        public static Vector3 DarkChapelApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(0,-6.0f,0));
        public const string CarvedCourtName="Earth Ostrog historic carved timber building";
        public const string StoneGuestHallName="Earth PZ1 stone guest courtyard hall";
        public const string CarvedCourtFootpath="Carved courtyard east pedestrian link";
        public const string StoneGuestHallFootpath="Guest hall west approach";
        public static readonly Vector3 CarvedCourtPosition=new Vector3(-194,0,160);
        public static readonly Vector3 StoneGuestHallPosition=new Vector3(26,0,-220);
        public const float CarvedCourtRoadEdge=-159,StoneGuestHallRoadEdge=2;
        static void CarvedCourtColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed carved timber volume",-8,-4.6f,0,8,4.6f,6.42f);
            Box(b,"Closed projecting entry bay",.19f,-5.90f,0,4.29f,-3.82f,8.67f);
            Box(b,"Visible porch stone landing",.86f,-7.41f,0,3.62f,-6.06f,.48f);
            for(int j=0;j<3;j++){float cy=-7.55f+j*.24f,h=.48f*(j+1)/3;Box(b,"Actual porch step",.99f,cy-.13f,0,3.49f,cy+.13f,h);}
            foreach(float x in new[]{1.03f,3.45f})b.Solid("Actual porch post",x,-7.26f,1.655f,.24f,.2f,2.35f);
            foreach(float a in new[]{0f,Mathf.PI/4,Mathf.PI/2,Mathf.PI*3/4})b.Solid("Closed raised historic polygon bay",-8.05f,-1.85f,4.815f,2.84f,1.08f,3.07f,a);
        }
        static void StoneGuestHallColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed natural stone hall",-8.2f,-5.3f,0,8.2f,5.3f,4.65f);
            foreach(float x in new[]{-6.03f,6.03f})Box(b,"Closed projecting service room",x-2,-6.265f,0,x+2,-3.115f,3.42f);
            Box(b,"Closed stone entrance", -1.86f,-6.10f,0,1.86f,-5.22f,3.98f);
            Box(b,"Visible stone doorstep",-1.825f,-6.91f,0,1.825f,-5.95f,.50f);
            Box(b,"Visible broad stone stair",-1.855f,-7.25f,0,1.855f,-6.83f,.25f);
        }
        public static bool TryBuildCarvedCourt(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,CarvedCourtName,"carvedcourt",CarvedCourtPosition,-90,p,CarvedCourtColliders,out b,true);
        public static bool TryBuildStoneGuestHall(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,StoneGuestHallName,"stoneguesthall",StoneGuestHallPosition,90,p,StoneGuestHallColliders,out b,true);
        public static Vector3 CarvedCourtApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(2.24f,-8.25f,0));
        public static Vector3 StoneGuestHallApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(0,-7.95f,0));
        public const string GoldIzbaName="Salt Ford carved golden log house";
        public const string GlazedVerandaName="Honey Outpost glazed veranda house";
        public const string SteepGableName="Salt Ford steep gabled dwelling";
        public const string PorchCottageName="Salt Ford covered porch cottage";
        public static readonly Vector3 GoldIzbaPosition=new Vector3(9,0,-17.4f);
        public static readonly Vector3 GlazedVerandaPosition=new Vector3(-9,0,-17.25f);
        public static readonly Vector3 SteepGablePosition=new Vector3(-9,0,-17.45f);
        public static readonly Vector3 PorchCottagePosition=new Vector3(9,0,17.4f);
        static void GoldIzbaColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed golden log home",-2.725f,-2.375f,0,2.725f,2.375f,2.92f);
            Box(b,"Real side doorstep",2.83f,.225f,0,3.35f,1.475f,.28f);
            foreach(float x in new[]{-1.535f,1.535f})b.Solid("Visible front fence rail",x,-3.36f,.51f,2.23f,.12f,.94f);
        }
        static void GlazedVerandaColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed timber home",-2.9f,-2.625f,0,2.9f,2.625f,3.05f);
            Box(b,"Closed glazed veranda",-2.39f,-3.90f,0,2.39f,-2.4f,2.81f);
            Box(b,"Visible front doorstep",.90f,-4.415f,0,2.14f,-3.945f,.35f);
        }
        static void SteepGableColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed gabled log home",-2.325f,-2.05f,0,2.325f,2.05f,3.48f);
            Box(b,"Visible side step",2.445f,0,0,2.955f,1.24f,.32f);
        }
        static void PorchCottageColliders(RealmRussianArchitecture.Building b)
        {
            Box(b,"Closed low cottage",-2.425f,-2.125f,0,2.425f,2.125f,2.88f);
            Box(b,"Visible porch deck",-2.345f,-3.45f,0,2.345f,-2.21f,.29f);
            foreach(float x in new[]{-2.11f,2.11f})b.Solid("Actual porch post",x,-3.37f,1.45f,.16f,.16f,2.33f);
            Box(b,"Visible entry step",-.725f,-3.765f,0,.725f,-3.375f,.28f);
        }
        public static bool TryBuildGoldIzba(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,GoldIzbaName,"goldizba",GoldIzbaPosition,180,p,GoldIzbaColliders,out b,true);
        public static bool TryBuildGlazedVeranda(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,GlazedVerandaName,"glazedveranda",GlazedVerandaPosition,-90,p,GlazedVerandaColliders,out b,true);
        public static bool TryBuildSteepGable(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,SteepGableName,"steepgabledwelling",SteepGablePosition,0,p,SteepGableColliders,out b,true);
        public static bool TryBuildPorchCottage(Transform parent,DemoPalette p,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(parent,PorchCottageName,"porchcottage",PorchCottagePosition,90,p,PorchCottageColliders,out b,true);
        public static Vector3 GoldIzbaApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(4.0f,.85f,0));
        public static Vector3 GlazedVerandaApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(1.52f,-4.95f,0));
        public static Vector3 SteepGableApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(3.55f,.62f,0));
        public static Vector3 PorchCottageApproach(Transform root,RealmRussianArchitecture.Building b)=>root.InverseTransformPoint(b.SourcePoint(0,-4.22f,0));
        public static bool TryBuildArtisan(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,ArtisanName,"artisanshop",ArtisanPosition,0,palette,ArtisanColliders,out b,true);
        public static bool TryBuildPharmacy(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building b)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,PharmacyName,"apothecary",PharmacyPosition,-90,palette,PharmacyColliders,out b,true);
        public static Vector3 ArtisanApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(.93f,-4.25f,0));
        public static Vector3 PharmacyApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.15f,0));
    }
}
