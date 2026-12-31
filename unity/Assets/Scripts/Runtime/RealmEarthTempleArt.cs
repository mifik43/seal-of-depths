using UnityEngine;
namespace SealUnity
{
    // Approved original exterior #12: keep the closed temple and its public
    // forecourt at authored metre scale. The existing waystone is still the
    // only Temple interaction; DemoWorld places it outside the doors.
    public static class RealmEarthTempleArt
    {
        public const string Name="Earth T original red-brick revival temple";
        public const float CourtyardTop=.14f;
        public static readonly Vector3 Position=new Vector3(-270,0,105);
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void Colliders(RealmRussianArchitecture.Building b){
            // Source temple.py: courtyard datum and small raised axial approach.
            Box(b,"Temple courtyard stone paving",-17,-14.25f,0,17,13.25f,.14f);
            Box(b,"Temple axial paving",-2.8f,-13.795f,.1175f,2.8f,-9.645f,.1725f);
            // Source wall bodies shifted +1.10m in authoring; closed interiors.
            foreach(float x in new[]{-7.7f,7.7f}){
                Box(b,"Temple nave solid body",x-3.45f,-3.95f,0,x+3.45f,6.45f,6.5f);
                Box(b,"Temple nave lower copper roof",x-2.65f,-3.85f,6.50f,x+2.65f,6.35f,7.8f);
                Box(b,"Temple nave ridge",x-1.10f,-3.75f,7.80f,x+1.10f,6.25f,8.85f);
            }
            Box(b,"Temple sanctuary solid body",-4.8f,-2.65f,0,4.8f,6.45f,10.2f);
            // No invisible wall across the sheltered porch; the closed door
            // is at y=-3.45 after the original source shift.
            Box(b,"Temple closed carved door",-1.70f,-3.63f,.94f,1.70f,-3.28f,4.45f);
            Box(b,"Temple raised porch landing",-3.85f,-6.95f,0,3.85f,-2.75f,.94f);
            for(int i=0;i<6;i++){
                float height=(i+1)*.153f,depth=.43f*(6-i);
                Box(b,"Temple authored shallow stair",-2.8f,-6.95f-depth,0,2.8f,-6.95f,height);
            }
            foreach(float sign in new[]{-1f,1f}){
                Box(b,"Temple stone stair cheek",sign*3.13f-.25f,-9.445f,0,sign*3.13f+.25f,-6.695f,1.02f);
                foreach(float y in new[]{-6.72f,-3.07f})
                    Box(b,"Temple porch limestone column",sign*2.45f-.42f,y-.42f,.94f,sign*2.45f+.42f,y+.42f,4.37f);
            }
            Box(b,"Temple overhead porch roof",-2.4f,-7.12f,6.37f,2.4f,-2.72f,7.35f);
            // Curved masonry apse: rectangles inscribed in the authored
            // round volume, leaving its exterior garden approachable.
            foreach(float x in new[]{-2.4f,-1.2f,0f,1.2f,2.4f}){
                float y=6.1f+Mathf.Sqrt(3.43f*3.43f-(Mathf.Abs(x)+.6f)*(Mathf.Abs(x)+.6f));
                Box(b,"Temple rounded masonry apse",x-.60f,6.45f,0,x+.60f,y,5.75f);
            }
            // Conservative flight obstruction inside the actual central
            // octagonal masonry, drums and sculpted domes (not full bounding box).
            Box(b,"Temple central lower transition",-3.6f,-1.70f,10.2f,3.6f,5.50f,11.35f);
            Box(b,"Temple central lower drum",-2.65f,-.75f,11.35f,2.65f,4.55f,13.70f);
            Box(b,"Temple central mid tier",-1.95f,-.05f,13.70f,1.95f,3.85f,16.58f);
            Box(b,"Temple central upper tier",-1.40f,.50f,16.58f,1.40f,3.30f,19.20f);
            Box(b,"Temple central gilt bulb core",-.75f,1.15f,19.55f,.75f,2.65f,21.85f);
            foreach(float x in new[]{-7.65f,7.65f}){
                Box(b,"Temple side dome masonry",x-.82f,-.77f,7.8f,x+.82f,.87f,10.6f);
                Box(b,"Temple side gilt bulb core",x-.50f,-.45f,10.6f,x+.50f,.55f,11.94f);
            }
            foreach(float sign in new[]{-1f,1f}){
                foreach(var pos in new[]{new Vector2(sign*4.75f,-9.6f),new Vector2(sign*11.85f,-5.7f)})
                    Box(b,"Temple visible stone planter",pos.x-.675f,pos.y-.575f,0,pos.x+.675f,pos.y+.575f,.50f);
            }
        }
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building building)
            =>RealmRussianArchitecture.TryBuildUrbanAsset(capital,Name,"temple",Position,0,palette,Colliders,out building,true);
    }
}
