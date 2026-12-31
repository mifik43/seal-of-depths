using UnityEngine;
namespace SealUnity
{
    // One instance of each unique approved building and the southern park.
    // No new NPC, shop role, door action, or save/economy identity.
    public static class RealmEarthUrbanArt
    {
        public const string Residence="Earth B4 original Russian-modern residence";
        public const string Shop="Earth R2 original closed timber shop frontage";
        public const string Park="Earth PL2 original park ensemble";
        public const string Fountain="Original southern classical fountain";
        public const string UpperGarden="Earth upper garden quiet seating";
        public const string NorthPlaza="Earth PL1 west seating nook";
        public static readonly Vector3 NorthPlazaPosition=new Vector3(-36,0,65);
        public static readonly Vector3 NorthBenchA=new Vector3(0,0,-6),NorthBenchB=new Vector3(0,0,6);
        public static readonly Vector3 NorthLampA=new Vector3(-3,0,-6),NorthLampB=new Vector3(-3,0,6);
        public static readonly Vector3 UpperGardenPosition=new Vector3(187,0,132);
        public static readonly Vector3 GardenBenchA=new Vector3(5,0,1),GardenBenchB=new Vector3(10,0,1);
        public static readonly Vector3 GardenLampA=new Vector3(2.5f,0,.2f),GardenLampB=new Vector3(12.2f,0,.2f);
        public static readonly Vector3 ResidencePosition=new Vector3(92,0,123);
        public static readonly Vector3 ShopPosition=new Vector3(110,0,-91);
        public static readonly Vector3 FountainPosition=new Vector3(-62,0,-71);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void ResidenceCollision(RealmRussianArchitecture.Building b){
            // Closed authored body and two tower footprints, not a solid
            // bounding volume that blocks its separate open front porch.
            Box(b,"Modern closed main body",-3.82f,-3.24f,0,3.82f,3.24f,5.45f);
            Box(b,"Modern left octagonal tower core",-4.79f,-3.55f,0,-2.65f,-1.09f,6.47f);
            Box(b,"Modern left tower cross",-5.18f,-3.00f,0,-2.24f,-1.64f,6.47f);
            Box(b,"Modern right tower core",3.42f,-.27f,0,5.42f,1.73f,6.36f);
            Box(b,"Modern right tower cross",3.18f,.12f,0,5.66f,1.34f,6.36f);
            // Three measured visible treads of 12/24/36cm and porch deck.
            Box(b,"Modern first tread",-2.97f,-5.555f,0,.13f,-5.185f,.12f);
            Box(b,"Modern second tread",-2.91f,-5.295f,0,.07f,-4.925f,.24f);
            Box(b,"Modern third tread",-2.85f,-5.035f,0,.01f,-4.665f,.36f);
            Box(b,"Modern porch stone deck",-2.81f,-4.71f,0,-.03f,-3.08f,.36f);
            Box(b,"Modern bay plinth",.13f,-4.23f,0,2.97f,-3.15f,.87f);
            foreach(float x in new[]{-2.60f,-.24f})b.Solid("Modern visible porch column",x,-4.60f,1.55f,.19f,.19f,2.08f);
            Box(b,"Modern rear lower tread",-.75f,3.43f,0,.75f,3.81f,.13f);
            Box(b,"Modern rear upper tread",-.68f,3.18f,0,.68f,3.56f,.22f);
            // Conservative roof mass inside the drawn sloping shell.
            Box(b,"Modern concealed lower roof mass",-3.5f,-3.0f,5.45f,3.5f,3.0f,5.68f);
        }
        static void ShopCollision(RealmRussianArchitecture.Building b){
            Box(b,"Timber closed main structure",-6.15f,-3.37f,0,1.15f,3.40f,6.05f);
            Box(b,"Timber closed shop wing",1.10f,-3.19f,0,6.65f,2.40f,4.05f);
            Box(b,"Timber main visible tread",-1.79f,-3.765f,0,-.35f,-3.335f,.15f);
            Box(b,"Timber side first tread",3.105f,-4.01f,0,4.645f,-3.63f,.16f);
            Box(b,"Timber side second tread",3.175f,-3.76f,0,4.575f,-3.38f,.26f);
            Box(b,"Timber rear visible tread",-4.61f,3.325f,0,-3.39f,3.755f,.15f);
            Box(b,"Timber left display planter",1.44f,-4.13f,0,2.79f,-3.59f,.43f);
            Box(b,"Timber right display planter",4.96f,-4.13f,0,6.31f,-3.59f,.43f);
            Box(b,"Timber main display planter",-3.33f,-4.08f,0,-2.17f,-3.54f,.43f);
            Box(b,"Timber concealed roof mass",-5.9f,-3.2f,6.05f,.95f,3.2f,6.30f);
        }
        static void FountainCollision(RealmRussianArchitecture.Building b){
            // Twelve narrow tangent pieces trace the actual shallow stone
            // basin rim, unlike a large invisible high cube on the plaza.
            for(int i=0;i<12;i++){
                float angle=i*Mathf.PI/6;
                b.Solid("Classical actual basin rim",2.20f,0,.30f,.39f,1.16f,.60f,angle);
            }
            b.Solid("Classical central stone pedestal",0,0,.96f,1.35f,1.35f,1.92f);
        }
        static void BenchCollision(RealmRussianArchitecture.Building b){
            Box(b,"Oak bench seat and legs",-.90f,-.40f,0,.90f,.37f,.51f);
            Box(b,"Oak bench visible back",-.90f,.30f,.49f,.90f,.45f,1.12f);
        }
        static void LampCollision(RealmRussianArchitecture.Building b){
            Box(b,"Cast iron lamp foot",-.19f,-.19f,0,.19f,.19f,.30f);
            Box(b,"Cast iron lamp shaft",-.065f,-.065f,.30f,.065f,.065f,2.62f);
        }
        static float Facing(float x,float z)=>Mathf.Atan2(x,z)*Mathf.Rad2Deg;
        public static void BuildBuildings(Transform capital,DemoPalette palette){
            RealmRussianArchitecture.TryBuildUrbanAsset(capital,Residence,"house2",ResidencePosition,0,palette,ResidenceCollision,out _);
            RealmRussianArchitecture.TryBuildUrbanAsset(capital,Shop,"shop",ShopPosition,0,palette,ShopCollision,out _);
        }
        // An intimate, linear seating nook inside the existing upper garden.
        // Unlike the southern square it has no fountain or central plaza.
        // All four original assets share the existing material/mesh cache.
        public static bool TryBuildUpperGarden(Transform capital,DemoPalette palette,out Transform gardenRoot){
            var garden=Geometry.Group(UpperGarden,capital,UpperGardenPosition);
            gardenRoot=null;
            if(!RealmRussianArchitecture.TryBuildUrbanAsset(garden.transform,"Upper garden oak bench A","bench",GardenBenchA,180,palette,BenchCollision,out _)||
               !RealmRussianArchitecture.TryBuildUrbanAsset(garden.transform,"Upper garden oak bench B","bench",GardenBenchB,180,palette,BenchCollision,out _)||
               !RealmRussianArchitecture.TryBuildUrbanAsset(garden.transform,"Upper garden lamp A","lamp",GardenLampA,0,palette,LampCollision,out _)||
               !RealmRussianArchitecture.TryBuildUrbanAsset(garden.transform,"Upper garden lamp B","lamp",GardenLampB,0,palette,LampCollision,out _)){
                garden.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(garden);else UnityEngine.Object.DestroyImmediate(garden);return false;
            }
            gardenRoot=garden.transform;return true;
        }
        // Quiet western side of the northern plaza, clear of the north-south
        // through road and the three Senate envoys' existing routes. Reuse
        // the approved park #2 assets and their static collision/LOD cache.
        public static bool TryBuildNorthPlaza(Transform capital,DemoPalette palette){
            if(capital.Find(NorthPlaza))return true;
            var nook=Geometry.Group(NorthPlaza,capital,NorthPlazaPosition);
            if(!RealmRussianArchitecture.TryBuildUrbanAsset(nook.transform,"North plaza oak bench A","bench",NorthBenchA,-90,palette,BenchCollision,out _)||
               !RealmRussianArchitecture.TryBuildUrbanAsset(nook.transform,"North plaza oak bench B","bench",NorthBenchB,-90,palette,BenchCollision,out _)||
               !RealmRussianArchitecture.TryBuildUrbanAsset(nook.transform,"North plaza lamp A","lamp",NorthLampA,0,palette,LampCollision,out _)||
               !RealmRussianArchitecture.TryBuildUrbanAsset(nook.transform,"North plaza lamp B","lamp",NorthLampB,0,palette,LampCollision,out _)){
                nook.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(nook);else UnityEngine.Object.DestroyImmediate(nook);return false;
            }
            return true;
        }
        public static bool TryBuildSouthPark(Transform capital,DemoPalette palette){
            var park=Geometry.Group(Park,capital,FountainPosition);
            if(!RealmRussianArchitecture.TryBuildUrbanAsset(park.transform,Fountain,"fountain",Vector3.zero,0,palette,FountainCollision,out _)){
                park.SetActive(false);if(Application.isPlaying)UnityEngine.Object.Destroy(park);else UnityEngine.Object.DestroyImmediate(park);
                return false;
            }
            // Furniture on diagonals preserves the open E-W and N-S routes
            // through the existing southern plaza. Static emission only.
            int item=0;
            foreach(float x in new[]{-6f,6f})foreach(float z in new[]{-6f,6f})
                RealmRussianArchitecture.TryBuildUrbanAsset(park.transform,"Original oak park bench "+(++item),"bench",new Vector3(x,0,z),Facing(x,z),palette,BenchCollision,out _);
            item=0;
            foreach(float x in new[]{-9.5f,9.5f})foreach(float z in new[]{-6f,6f})
                RealmRussianArchitecture.TryBuildUrbanAsset(park.transform,"Original imperial park lamp "+(++item),"lamp",new Vector3(x,0,z),0,palette,LampCollision,out _);
            foreach(float x in new[]{-5f,5f})foreach(float z in new[]{-10f,10f})
                RealmRussianArchitecture.TryBuildUrbanAsset(park.transform,"Original imperial park lamp "+(++item),"lamp",new Vector3(x,0,z),0,palette,LampCollision,out _);
            return true;
        }
    }
}
