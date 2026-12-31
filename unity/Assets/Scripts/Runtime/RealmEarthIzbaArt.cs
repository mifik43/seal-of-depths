using UnityEngine;
namespace SealUnity
{
    // Approved original #9, a single simple log residence in R3. A real
    // open yard and footpath, closed dwelling/woodshed: no invented resident.
    public static class RealmEarthIzbaArt
    {
        public const string Name="Earth R3 original carved log residence";
        public const string FootpathName="R3 original short pedestrian approach";
        public const float RoadWestEdge=67f;
        public static readonly Vector3 Position=new Vector3(54,0,-149);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b){
            // Exact source metres from izba.py: cabin(-2.2,0), 6.35x5.45,
            // low stone foundation 0.36, closed log body 3m. No playable interior.
            Box(b,"Izba stone foundation",-5.375f,-2.725f,0,.975f,2.725f,.36f);
            Box(b,"Izba continuous closed log walls",-5.485f,-2.835f,.35f,1.085f,2.835f,3.0f);
            Box(b,"Izba actual rear stone tread",-3.95f,2.925f,0,-2.75f,3.505f,.36f);
            Box(b,"Izba closed carved rear door",-3.80f,2.80f,.36f,-2.90f,3.03f,2.40f);
            // Exact attached woodshed (3.2,1.15), 3x3.25m. Real narrow
            // frontage and stacked fuelwood remain distinct from the gate.
            Box(b,"Izba woodshed foundation",1.70f,-.475f,0,4.70f,2.775f,.36f);
            Box(b,"Izba closed woodshed boards",1.59f,-.585f,.35f,4.81f,2.885f,2.12f);
            Box(b,"Izba actual closed plank door",2.575f,-.695f,.18f,3.825f,-.595f,2.17f);
            Box(b,"Izba visible stack of fuelwood",2.60f,-.865f,.07f,3.68f,-.505f,.94f);
            // Three actual picket runs. Preserve 1.04m between the gate
            // posts. No invisible fence through the central opening.
            b.Solid("Izba timber front left fence",-2.15f,-3.55f,.635f,7.70f,.10f,1.27f);
            b.Solid("Izba timber front right fence",4.025f,-3.55f,.635f,2.25f,.10f,1.27f);
            b.Solid("Izba timber side fence",-6f,-.225f,.635f,.10f,6.65f,1.27f);
            foreach(float x in new[]{1.70f,2.90f})b.Solid("Izba actual open gate post",x,-3.55f,.76f,.16f,.18f,1.52f);
            b.Solid("Izba visible yard bench",0,-3.01f,.31f,1.32f,.34f,.62f);
            // Conservative internal roof volumes remain inside pitched silhouettes.
            Box(b,"Izba lower enclosed roof",-4.80f,-2.70f,3.00f,.40f,2.70f,3.40f);
            Box(b,"Izba middle enclosed roof",-3.90f,-2.70f,3.40f,-.50f,2.70f,4.00f);
            Box(b,"Izba inner ridge",-2.90f,-2.70f,4.00f,-1.50f,2.70f,4.55f);
            Box(b,"Izba visible brick chimney",-3.62f,.375f,4.0f,-3.04f,1.025f,6.07f);
            Box(b,"Izba woodshed low roof",2f,-.45f,2.12f,4.40f,2.75f,2.34f);
            Box(b,"Izba woodshed inner ridge",2.80f,-.45f,2.34f,3.60f,2.75f,2.80f);
        }
        // Measured frame handles native source handedness: draw the actual
        // gate-to-road path from this marker, not a guessed mirrored offset.
        public static Vector3 GateApproach(Transform capital,RealmRussianArchitecture.Building b)
            =>capital.InverseTransformPoint(b.SourcePoint(2.30f,-3.60f,0));
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"izba",Position,-90,palette,Colliders,out building,true);
    }
}
