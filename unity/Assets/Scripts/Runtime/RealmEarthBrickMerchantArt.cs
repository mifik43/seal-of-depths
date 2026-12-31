using UnityEngine;
namespace SealUnity
{
    // One original approved house #6; existing B5 residential reservation.
    // No new service, interaction, or interior.
    public static class RealmEarthBrickMerchantArt
    {
        public const string Name="Earth B5 original brick merchant residence";
        public static readonly Vector3 Position=new Vector3(372,0,110);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b){
            // Measured original low paving, stone foundation and closed
            // rectilinear masonry body. Preserve the actual front pavement.
            Box(b,"Brick merchant shallow visible paving",-5.175f,-5.80f,0,5.175f,4.90f,.11f);
            Box(b,"Brick merchant visible stone foundation",-4.60f,-4.40f,0,4.60f,4.40f,.48f);
            Box(b,"Brick merchant front plinth trim",-4.655f,-4.625f,0,4.655f,-3.975f,.48f);
            Box(b,"Brick merchant rear plinth trim",-4.655f,3.975f,0,4.655f,4.625f,.48f);
            Box(b,"Brick merchant left plinth trim",-4.825f,-4.455f,0,-4.175f,4.455f,.48f);
            Box(b,"Brick merchant right plinth trim",4.175f,-4.455f,0,4.825f,4.455f,.48f);
            Box(b,"Brick merchant left front doorway step",-4.098f,-4.995f,.12f,-2.618f,-4.425f,.475f);
            Box(b,"Brick merchant right front doorway step",2.618f,-4.995f,.12f,4.098f,-4.425f,.475f);
            Box(b,"Brick merchant rear doorstep",-4.035f,4.425f,.12f,-2.475f,4.995f,.475f);
            Box(b,"Brick merchant left side doorstep",-5.195f,-3.496f,.12f,-4.625f,-1.936f,.475f);
            Box(b,"Brick merchant right side doorstep",4.625f,1.936f,.12f,5.195f,3.496f,.475f);
            Box(b,"Brick merchant closed display cabinet",-2.44f,-4.79f,.38f,2.44f,-4.37f,3.03f);
            foreach(float x in new[]{-4.12f,4.12f})b.Solid("Brick merchant visible flower planter",x,-4.99f,.395f,.66f,.66f,.55f);
            Box(b,"Brick merchant closed masonry body",-4.60f,-4.40f,.48f,4.60f,4.40f,10.10f);
            // Conservative volumes under the hipped roof (no collider
            // above the actual silhouette, and no blocked outdoor aisle).
            Box(b,"Brick merchant lower enclosed roof",-4.35f,-4.12f,10.1f,4.35f,4.12f,10.48f);
            Box(b,"Brick merchant central roof",-2.85f,-2.62f,10.48f,2.85f,2.62f,11.02f);
            Box(b,"Brick merchant hipped ridge",-1.6f,-1.30f,11.02f,1.60f,1.30f,11.54f);
            // The original fabric canopy is genuinely above the player;
            // its compact support volume does not fill the space below.
            Box(b,"Brick merchant overhead awning",-4.078f,-5.43f,2.815f,2.51f,-4.46f,3.10f);
        }
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"brickmerchant",Position,90,palette,Colliders,out building);
    }
}
