using UnityEngine;
namespace SealUnity
{
    // Approved B12 exterior, at original artisan home. The existing Marfa
    // craft interaction and routine remain independently owned by the market.
    public static class RealmEarthAtelierArt
    {
        public const string Name="Earth B12 original Marfa atelier";
        public static readonly Vector3 Position=new Vector3(57,0,-71);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b)
        {
            // Measured authored metres (X right, Y back, Z up). Closed
            // showroom and closed entry are decorative, not a new interior.
            Box(b,"Atelier closed display and masonry body",1.70f,-3.20f,0,8.05f,4.35f,6.53f);
            Box(b,"Atelier visible front stone foundation",1.66f,-3.24f,0,8.09f,4.39f,.46f);
            Box(b,"Atelier closed glass and door frontage",2.55f,-3.30f,.46f,7.88f,-3.20f,3.36f);
            // Three actual grounded treads, no giant courtyard collider.
            b.Solid("Atelier upper visible tread",7,-3.57f,.23f,1.65f,.52f,.46f);
            b.Solid("Atelier middle visible tread",7,-3.71f,.16f,1.73f,.81f,.32f);
            b.Solid("Atelier first visible tread",7,-3.85f,.08f,1.81f,1.10f,.16f);
            // Source pitch is 6.57 to 8.24. Smaller inscribed boxes never
            // protrude above the visible roof for flying characters.
            Box(b,"Atelier enclosed lower roof",2.3f,-3.18f,6.53f,7.45f,4.34f,6.83f);
            Box(b,"Atelier enclosed middle roof",3.15f,-3.18f,6.83f,6.60f,4.34f,7.32f);
            Box(b,"Atelier enclosed ridge",4.15f,-3.18f,7.32f,5.60f,4.34f,7.82f);
            foreach(float x in new[]{-4.97f,-.49f}){
                b.Solid("Atelier stone arch pier",x,-2.93f,2.13f,.80f,.80f,4.26f);
                b.Solid("Atelier stone pier base",x,-2.93f,.20f,.93f,.93f,.40f);
            }
            // Gate is an actual open semicircle, not a flat wall through
            // the actor or arch. Section bottoms follow the highest inner
            // curve in each slice; rectangular boxes stay within the stone.
            const float cx=-2.73f,ri=2.08f,spring=1.62f;
            const int strips=12;
            for(int i=0;i<strips;i++){
                float a=-ri+2*ri*i/strips,c=-ri+2*ri*(i+1)/strips;
                float near=System.Math.Min(Mathf.Abs(a),Mathf.Abs(c));
                float bottom=spring+Mathf.Sqrt(ri*ri-near*near)+.025f;
                Box(b,"Atelier solid arch masonry overhead",cx+a,-3.28f,bottom,cx+c,-2.58f,4.10f);
            }
            b.Solid("Atelier masonry crown",cx,-2.93f,4.16f,4.90f,.85f,.16f);
            b.Solid("Atelier left solid screen",-6.39f,-2.93f,1.25f,2.05f,.55f,2.50f);
            b.Solid("Atelier right solid screen",.79f,-2.93f,1.30f,1.74f,.55f,2.60f);
            foreach(float x in new[]{-4.68f,-.78f})
                b.Solid("Atelier visibly open gate leaf",x,-1.78f,1.28f,.145f,1.33f,2.20f);
            foreach(float x in new[]{-5.2f,7.7f})
                b.Solid("Atelier visible planter",x,x<0?.7f:-3.85f,.29f,.42f,.42f,.55f);
            // Source paving is only .018m high above the existing ground.
            // Do not add a competing ground collider or change saved heights.
        }
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"atelier",Position,0,palette,Colliders,out building,true);
    }
}
