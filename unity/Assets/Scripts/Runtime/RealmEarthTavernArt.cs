using UnityEngine;
namespace SealUnity
{
    // Approved original #7 red-brick inn exterior. Real public patio,
    // closed carved entrance and yard gate; no invented merchant/interior.
    public static class RealmEarthTavernArt
    {
        public const string Name="Earth B13 original red brick courtyard inn";
        public const string FootpathName="B13 short public tavern approach";
        public const float RoadSouthEdge=-26f;
        public static readonly Vector3 Position=new Vector3(-60,0,-36);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b){
            // Exact source metres, closed red-brick building and real door.
            Box(b,"Tavern original stone foundation",-7.30f,-2.90f,0,4.10f,3.85f,.50f);
            Box(b,"Tavern closed masonry body",-7.25f,-2.95f,.50f,4.05f,3.80f,6.46f);
            Box(b,"Tavern closed carved arched door",-6.73f,-3.04f,.49f,-5.31f,-2.86f,2.61f);
            // 16cm risers and 36-41cm treads; actual 82cm upper landing
            // remains clear before the genuinely closed source door.
            b.Solid("Tavern first visible stone tread",-6.02f,-3.80f,.08f,1.848f,1.66f,.16f);
            b.Solid("Tavern middle visible stone tread",-6.02f,-3.57f,.16f,1.784f,1.30f,.32f);
            b.Solid("Tavern upper visible stone tread",-6.02f,-3.35f,.24f,1.72f,1.02f,.48f);
            Box(b,"Tavern real timber balcony deck",-4.95f,-4.43f,3.42f,3.32f,-2.85f,3.64f);
            foreach(float x in new[]{-4.95f,-2.9f,-.85f,1.2f,3.32f})b.Solid("Tavern actual balcony upright",x,-4.09f,4.90f,.19f,.21f,2.54f);
            Box(b,"Tavern wooden crossed balcony railing",-4.95f,-4.415f,3.70f,3.32f,-4.285f,4.59f);
            foreach(float x in new[]{-4.95f,3.32f})b.Solid("Tavern side balcony railing",x,-3.66f,4.15f,.14f,1.42f,.90f);
            // Actual low yard piers and closed timber gate, NOT an open
            // route or decorative invisible blocker in the public patio.
            foreach(float x in new[]{4.34f,8.62f})b.Solid("Tavern real brick gate pier",x,-2.84f,1.50f,.58f,.69f,3.0f);
            Box(b,"Tavern closed double timber gate",4.63f,-2.94f,.14f,8.33f,-2.71f,2.74f);
            Box(b,"Tavern arched gate middle",5.55f,-2.94f,2.74f,7.40f,-2.71f,2.88f);
            Box(b,"Tavern closed side courtyard screen",8.49f,-2.475f,0,8.75f,3.475f,2.20f);
            Box(b,"Tavern closed rear courtyard screen",3.94f,3.48f,0,8.74f,3.72f,2.20f);
            foreach(float x in new[]{-3.52f,.66f}){
                b.Solid("Tavern real outdoor oak table",x,-4.51f,.42f,1.58f,.62f,.84f);
                b.Solid("Tavern real outdoor bench",x,-5.15f,.265f,1.58f,.36f,.53f);
            }
            b.Solid("Tavern visible left barrel",-7.12f,-4.07f,.38f,.49f,.49f,.75f);
            b.Solid("Tavern visible gate barrel",3.42f,-3.53f,.38f,.49f,.49f,.75f);
            foreach(float x in new[]{-5.05f,2.80f})b.Solid("Tavern terracotta planter",x,x<0?-3.64f:-3.61f,.28f,.37f,.37f,.49f);
            // Conservative internal hip roof cores, never an oversized box
            // over the patio or yard. Fabric canopy remains decorative.
            Box(b,"Tavern lower enclosed hip roof",-6.60f,-2.25f,6.46f,3.40f,3.10f,6.88f);
            Box(b,"Tavern enclosed middle roof",-5.70f,-1.35f,6.88f,2.10f,2.25f,7.30f);
            Box(b,"Tavern enclosed inner ridge",-5.00f,-.10f,7.30f,1.80f,1.00f,7.80f);
            Box(b,"Tavern curved masonry pediment base",-2.15f,-3.04f,6.35f,2.85f,-2.62f,6.64f);
            Box(b,"Tavern curved masonry pediment middle",-1.10f,-3.04f,6.64f,1.80f,-2.62f,7.15f);
            Box(b,"Tavern curved masonry pediment crown",-.42f,-3.04f,7.15f,1.12f,-2.62f,8.15f);
            Box(b,"Tavern brick left chimney",-5.69f,1.03f,7.025f,-5.11f,1.67f,8.95f);
            Box(b,"Tavern brick right chimney",2.81f,.63f,7.075f,3.39f,1.27f,9.00f);
        }
        // Source frame preserves actual native handedness for the entry path.
        public static Vector3 EntryApproach(Transform capital,RealmRussianArchitecture.Building b)
            =>capital.InverseTransformPoint(b.SourcePoint(-6.02f,-5.35f,0));
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"tavern",Position,180,palette,Colliders,out building,true);
    }
}
