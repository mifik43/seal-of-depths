using UnityEngine;
namespace SealUnity
{
    // One finite, smooth decorative phase, independent of body/collision.
    public sealed class RealmWindmillRotorMotion:MonoBehaviour
    {
        public const float DegreesPerSecond=7f;
        public float Phase {get;private set;}
        public void Advance(float dt){
            if(float.IsNaN(dt)||float.IsInfinity(dt)||dt<=0)return;
            Phase=(Phase+DegreesPerSecond*Mathf.Clamp(dt,0f,.25f))%360f;
            transform.localRotation=Quaternion.Euler(0,0,Phase);
        }
        void Update()=>Advance(Time.deltaTime);
    }
    // Outside southern wall, in the existing farmland. The approved original
    // postmill retains its proportions and has a separate true hub asset.
    public static class RealmEarthWindmillArt
    {
        public const string Name="Earth farmland original timber postmill",BodyName="Stationary postmill body",RotorName="Independent rotating sails",FootpathName="Postmill farm road approach";
        public static readonly Vector3 Position=new Vector3(-171,0,-245);
        public const float RoadEdge=-268f;
        static void Box(RealmRussianArchitecture.Building b,string name,float x0,float y0,float z0,float x1,float y1,float z1)
        {b.Solid(name,(x0+x1)*.5f,(y0+y1)*.5f,(z0+z1)*.5f,x1-x0,y1-y0,z1-z0);}
        static void BodyColliders(RealmRussianArchitecture.Building b){
            Box(b,"Stone postmill foundation",-1.36f,-1.36f,0,1.36f,1.36f,.26f);
            Box(b,"Visible log crib base",-1.55f,-1.51f,.26f,1.55f,1.51f,1.73f);
            Box(b,"Mill axle support post",-.32f,-.32f,.22f,.32f,.32f,2.26f);
            Box(b,"Raised closed mill house",-1.81f,-1.64f,2.04f,1.81f,1.64f,4.78f);
            for(int i=0;i<5;i++){
                float y=1.55f+(i+.5f)*2.55f/5;float z=2.60f-(i+.5f)*2.18f/5;
                b.Solid("Actual tail pole segment",0,y,z,.20f,.57f,.44f);
            }
            // Real field rail enclosure, not a moving invisible blade wall.
            Box(b,"Front fence rail enclosure",-4.535f,-3.185f,0,4.535f,-3.015f,1.22f);
            Box(b,"Left fence return",-4.535f,-3.185f,0,-4.365f,-1.035f,1.22f);
            Box(b,"Right fence return",4.365f,-3.185f,0,4.535f,-1.035f,1.22f);
            Box(b,"Left field rear cross-rail",-4.535f,-1.205f,0,-1.695f,-1.035f,1.22f);
            Box(b,"Right field rear cross-rail",1.695f,-1.205f,0,4.535f,-1.035f,1.22f);
        }
        public static bool TryBuild(Transform capital,DemoPalette palette,out RealmRussianArchitecture.Building body,out RealmRussianArchitecture.Building rotor){
            body=null;rotor=null;
            var complex=Geometry.Group(Name,capital,Position);
            complex.transform.localRotation=Quaternion.Euler(0,180,0); // sails point into farm, not the road.
            if(RealmRussianArchitecture.TryBuildUrbanAsset(complex.transform,BodyName,"millbody",Vector3.zero,0,palette,BodyColliders,out body,true)){
                var at=complex.transform.InverseTransformPoint(body.SourcePoint(0,-2.0f,4.13f));
                if(RealmRussianArchitecture.TryBuildUrbanAsset(complex.transform,RotorName,"millrotor",at,0,palette,b=>{},out rotor,true)){
                    rotor.Root.AddComponent<RealmWindmillRotorMotion>();return true;
                }
            }
            complex.SetActive(false);
            if(Application.isPlaying)UnityEngine.Object.Destroy(complex);else UnityEngine.Object.DestroyImmediate(complex);
            body=null;rotor=null;return false;
        }
        public static Vector3 RoadApproach(Transform capital,RealmRussianArchitecture.Building body)=>capital.InverseTransformPoint(body.SourcePoint(1.1f,4.45f,0));
    }
}
