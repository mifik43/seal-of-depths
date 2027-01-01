using UnityEngine;
namespace SealUnity
{
    // Approved, distinct sage merchant house with corner bay. One residence
    // in the existing R1 reservation, not a reskinned copy or a new NPC.
    public static class RealmEarthMerchantBayArt
    {
        public const string Name="Earth R1 original sage merchant bay residence",FootpathName="R1 new residential pedestrian link";
        public const float AlleyX=-198.4f,AlleySouth=-184f;
        public static readonly Vector3 Position=new Vector3(-205,0,-128);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b){
            // Body and foundations are closed. The separate bay and two
            // garden rail segments have their own measured solid volumes.
            Box(b,"Sage residence solid envelope",-4.25f,-3.425f,0,4.25f,3.425f,6.75f);
            Box(b,"Bay centre",4.25f,-2.28f,0,5.14f,-1.40f,6.63f);
            Box(b,"Bay front return",4.25f,-2.80f,0,4.62f,-2.28f,6.63f);
            Box(b,"Bay back return",4.25f,-1.40f,0,4.62f,-.96f,6.63f);
            Box(b,"Closed roof lower mass",-4.12f,-3.30f,6.75f,4.12f,3.30f,6.88f);
            Box(b,"Closed roof centre",-1.42f,-.73f,6.88f,1.42f,.73f,8.35f);
            foreach(float x in new[]{-1.25f,1.25f}){
                b.Solid("Visible portico foundation",x,-4.305f,.26f,.43f,.43f,.52f);
                b.Solid("Visible portico column",x,-4.305f,1.913f,.28f,.28f,2.826f);
            }
            for(int i=0;i<3;i++)b.Solid("Actual shallow entrance tread",0,-3.775f-i*.23f,.43f-i*.145f,2.05f+i*.13f,.68f,.14f);
            Box(b,"Balcony underside",-1.75f,-4.48f,3.415f,1.75f,-3.31f,3.645f);
            Box(b,"Front left iron railing",-4.9f,-4.69f,.10f,-1.35f,-4.61f,1.12f);
            Box(b,"Front right iron railing",1.35f,-4.69f,.10f,4.9f,-4.61f,1.12f);
            foreach(float x in new[]{-4.9f,-1.35f,1.35f,4.9f})b.Solid("Actual fence stone pier",x,-4.65f,.55f,.24f,.24f,1.10f);
        }
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"merchantbay",Position,-90,palette,Colliders,out building,true);
        public static Vector3 GateApproach(Transform capital,RealmRussianArchitecture.Building b)=>capital.InverseTransformPoint(b.SourcePoint(0,-5.01f,0));
    }
}
