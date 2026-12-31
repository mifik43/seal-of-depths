using UnityEngine;
namespace SealUnity
{
    // One approved house #2 in the first residential reservation; this is
    // a closed decorative private courtyard, not a new merchant/workshop.
    public static class RealmEarthOchreArt
    {
        public const string Name="Earth R1 original ochre courtyard residence";
        public static readonly Vector3 Position=new Vector3(-191,0,-139);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b){
            // Exact measured stone paving and closed body, not a huge
            // bounding collider filling the visible courtyard.
            Box(b,"Ochre visible low stone paving",-5.57f,-4.56f,0,6.15f,5.66f,.11f);
            Box(b,"Ochre visible gate paving",1.64f,-4.725f,0,5.44f,-3.275f,.129f);
            Box(b,"Ochre closed masonry residence",-5.15f,-3.25f,0,.90f,3.10f,3.55f);
            Box(b,"Ochre side entrance visible plinth",.875f,-.805f,0,1.425f,.655f,.54f);
            Box(b,"Ochre rear courtyard stone wall",-5.165f,4.525f,0,5.875f,5.075f,1.65f);
            Box(b,"Ochre east courtyard stone wall",5.585f,-3.235f,0,6.135f,4.815f,1.82f);
            Box(b,"Ochre small front return",.90f,-3.44f,0,1.23f,-3f,2.02f);
            Box(b,"Ochre left gateway stone pier",1.16f,-3.65f,0,1.96f,-2.79f,2.81f);
            Box(b,"Ochre right gateway stone pier",5.12f,-3.65f,0,5.92f,-2.79f,2.81f);
            // Gate is genuinely closed. A narrower curved top cap follows
            // visible arch, while the open yard behind remains walkable.
            Box(b,"Ochre closed timber double gate",1.89f,-3.365f,.11f,5.19f,-3.08f,2.40f);
            Box(b,"Ochre closed arched gate middle",2.32f,-3.365f,2.40f,4.76f,-3.08f,2.68f);
            Box(b,"Ochre gate arch crown",2.87f,-3.365f,2.68f,4.21f,-3.08f,2.81f);
            Box(b,"Ochre open shed raised floor",.985f,.945f,0,5.735f,4.895f,.26f);
            Box(b,"Ochre shed rear board wall",.985f,4.775f,.26f,5.735f,4.895f,2.70f);
            Box(b,"Ochre shed left board wall",.985f,1.19f,.26f,1.13f,4.895f,2.70f);
            Box(b,"Ochre shed right board wall",5.59f,1.19f,.26f,5.735f,4.895f,2.70f);
            foreach(float x in new[]{1.225f,3.36f,5.495f})b.Solid("Ochre visible open shed post",x,1.075f,1.48f,.21f,.23f,2.44f);
            // Conservative solid volumes INSIDE the actual hip/gable roof
            // silhouettes: no high invisible blocking box over the yard.
            Box(b,"Ochre enclosed low hip roof mass",-4.95f,-3.05f,3.55f,.70f,2.90f,3.82f);
            Box(b,"Ochre enclosed middle roof mass",-4.05f,-2.10f,3.82f,-.20f,1.95f,4.36f);
            Box(b,"Ochre enclosed upper roof mass",-3.12f,-.80f,4.36f,-1.13f,.64f,5.06f);
            Box(b,"Ochre open shed lower roof mass",1.13f,.97f,2.70f,5.59f,4.87f,2.85f);
            Box(b,"Ochre open shed inner ridge mass",2.95f,1.02f,2.85f,3.78f,4.83f,3.45f);
        }
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"ochre",Position,-90,palette,Colliders,out building);
    }
}
