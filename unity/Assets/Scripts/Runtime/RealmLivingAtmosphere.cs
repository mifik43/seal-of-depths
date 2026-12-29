using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Cosmetic wildlife and daylight follow the persisted economy clock. No
    // actor here has colliders, combat, loot, or access to progression.
    public sealed class RealmLivingAtmosphere:MonoBehaviour
    {
        DemoBootstrap game;GameObject visual;Light sun;float sunIntensity,sunExposure;
        Color sunColor,ambientSky,ambientEquator,ambientGround,fog;
        Material sky;Mesh bodyMesh,wingMesh;bool surface,water;int lastMinute=-1;
        readonly List<Transform> bodies=new List<Transform>(),left=new List<Transform>(),right=new List<Transform>();
        public static int ClockMinute(long minute)=>(int)((minute%1440+480+1440)%1440);
        public static float Daylight(long minute){
            float hour=ClockMinute(minute)/60f;
            return Mathf.SmoothStep(0,1,Mathf.Clamp01((hour-5.3f)/1.8f))*Mathf.SmoothStep(0,1,Mathf.Clamp01((20.7f-hour)/2.0f));
        }
        public bool IsNight=>surface&&game&&game.Economy!=null&&Daylight(game.Economy.GameMinutes)<.15f;
        public string ClockText=>game==null||game.Economy==null?"":(ClockMinute(game.Economy.GameMinutes)/60).ToString("00")+":"+(ClockMinute(game.Economy.GameMinutes)%60).ToString("00");
        public void Exit(){
            if(sun){sun.intensity=sunIntensity;sun.color=sunColor;}
            if(sky&&sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",sunExposure);
            sun=null;sky=null;surface=false;water=false;
            if(visual){visual.SetActive(false);Destroy(visual);}
            visual=null;if(bodyMesh)Destroy(bodyMesh);if(wingMesh)Destroy(wingMesh);bodyMesh=wingMesh=null;bodies.Clear();left.Clear();right.Clear();
        }
        public void Enter(DemoBootstrap owner,DemoPalette palette,Transform root,bool openSky,bool underwater){
            game=owner;surface=openSky;water=underwater;lastMinute=-1;sun=RenderSettings.sun;sky=surface?RenderSettings.skybox:null;
            if(sun){sunIntensity=sun.intensity;sunColor=sun.color;}
            if(sky&&sky.HasProperty("_Exposure"))sunExposure=sky.GetFloat("_Exposure");
            ambientSky=RenderSettings.ambientSkyColor;ambientEquator=RenderSettings.ambientEquatorColor;ambientGround=RenderSettings.ambientGroundColor;fog=RenderSettings.fogColor;
            if(!surface&&!water)return;
            visual=Geometry.Group(water?"Shoal of small fish":"Migrating bird flock",root,Vector3.zero);
            bodyMesh=Body(water);wingMesh=Wing(water);
            for(int i=0;i<6;i++){
                var bird=Geometry.Group("Ambient wildlife "+i,visual.transform,Vector3.zero).transform;
                bird.localScale=Vector3.one*(water?.76f:1.04f)*(1+(i%3)*.10f);
                var body=Geometry.MeshObject("Tapered body",bird,Vector3.zero,bodyMesh,water?palette.imperialTeal:palette.dark);
                var l=Geometry.Group("Left fin or wing",bird,new Vector3(-.055f,0,.03f)).transform;
                var r=Geometry.Group("Right fin or wing",bird,new Vector3(.055f,0,.03f)).transform;
                var a=Geometry.MeshObject("Swept membrane",l,Vector3.zero,wingMesh,water?palette.imperialTeal:palette.dark);
                var b=Geometry.MeshObject("Swept membrane",r,Vector3.zero,wingMesh,water?palette.imperialTeal:palette.dark);
                b.transform.localScale=new Vector3(-1,1,1);
                foreach(var renderer in bird.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=ShadowCastingMode.Off;
                bodies.Add(bird);left.Add(l);right.Add(r);
            }
            Update();
        }
        static Mesh Body(bool fish){
            // Closed tapered cross-sections with a pointed tail/head, rather
            // than spheres or card sprites. At flying distance silhouette is key.
            var v=new List<Vector3>();var tris=new List<int>();
            float[] z={-.36f,-.19f,.03f,.20f,.30f};
            float[] width={.012f,.056f,.092f,.064f,.012f},height={.012f,.05f,fish?.15f:.076f,.048f,.012f};
            const int n=10;
            for(int i=0;i<z.Length;i++)for(int j=0;j<n;j++){
                float angle=j*Mathf.PI*2/n;v.Add(new Vector3(Mathf.Cos(angle)*width[i],Mathf.Sin(angle)*height[i],z[i]));
                if(i>0){int a=(i-1)*n+j,b=(i-1)*n+(j+1)%n,c=i*n+j,d=i*n+(j+1)%n;tris.AddRange(new[]{a,b,c,b,d,c});}
            }
            for(int j=1;j<n-1;j++){tris.AddRange(new[]{0,j+1,j,(z.Length-1)*n,(z.Length-1)*n+j,(z.Length-1)*n+j+1});}
            // Forked tail.
            int t=v.Count;v.AddRange(new[]{new Vector3(0,0,-.29f),fish?new Vector3(0,.15f,-.49f):new Vector3(-.12f,0,-.49f),new Vector3(0,0,-.43f),fish?new Vector3(0,-.15f,-.49f):new Vector3(.12f,0,-.49f)});
            tris.AddRange(new[]{t,t+1,t+2,t,t+2,t+3});
            int reverse=v.Count;for(int j=0;j<4;j++)v.Add(v[t+j]);
            tris.AddRange(new[]{reverse,reverse+2,reverse+1,reverse,reverse+3,reverse+2});
            return MeshFrom("Ambient tapered body",v,tris);
        }
        static Mesh Wing(bool fish){
            var v=new List<Vector3>{Vector3.zero,new Vector3(-.19f,.025f,.09f),new Vector3(fish?-.26f:-.48f,.05f,-.03f),new Vector3(fish?-.20f:-.37f,0,-.12f),new Vector3(-.085f,-.015f,-.11f)};
            var tri=new List<int>{0,1,2,0,2,3,0,3,4,5,7,6,5,8,7,5,9,8};for(int i=0;i<5;i++)v.Add(v[i]);
            return MeshFrom("Swept wildlife wing",v,tri);
        }
        static Mesh MeshFrom(string label,List<Vector3> v,List<int> t){var m=new Mesh{name=label};m.SetVertices(v);var uv=new List<Vector2>();foreach(var q in v)uv.Add(new Vector2(q.x+.5f,q.z+.5f));m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
        void Update(){
            if(!game||game.Economy==null)return;
            long time=game.Economy.GameMinutes;
            int minute=ClockMinute(time);
            if(surface&&minute!=lastMinute){
                lastMinute=minute;float day=Daylight(time),warm=1-Mathf.Abs(2*day-1);
                if(sun){sun.intensity=sunIntensity*Mathf.Lerp(.30f,1,day);sun.color=Color.Lerp(new Color(.45f,.58f,.96f),sunColor,day);sun.color=Color.Lerp(sun.color,new Color(1,.64f,.35f),warm*.25f);}
                RenderSettings.ambientSkyColor=Color.Lerp(new Color(.16f,.22f,.39f),ambientSky,day);
                RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.10f,.13f,.24f),ambientEquator,day);
                RenderSettings.ambientGroundColor=Color.Lerp(new Color(.12f,.12f,.20f),ambientGround,day);
                RenderSettings.fogColor=Color.Lerp(new Color(.12f,.18f,.31f),fog,day);
                if(sky&&sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",sunExposure*Mathf.Lerp(.27f,1,day));
            }
            if(visual&&game.Stream&&game.Stream.Active&&game.Hero){
                var pos=game.Hero.transform.position;
                var anchor=new Vector3((RealmOpenWorldLayout.CellIndex(pos.x)+.5f)*RealmOpenWorldLayout.Cell-RealmOpenWorldLayout.OriginX,0,(RealmOpenWorldLayout.CellIndex(pos.z)+.5f)*RealmOpenWorldLayout.Cell);
                visual.transform.localPosition=Vector3.MoveTowards(visual.transform.localPosition,anchor,Time.deltaTime*12);
            }
            float phase=Time.time*(water?.27f:.19f);
            int budget=RealmEnvironmentArt.Quality==0?3:6;
            for(int i=0;i<bodies.Count;i++){
                var bird=bodies[i];bool active=i<budget;
                if(bird.gameObject.activeSelf!=active)bird.gameObject.SetActive(active);
                if(!active)continue;
                float a=phase+i*.29f;float rx=water?2.7f:13.6f,rz=water?8.2f:16f;
                bird.localPosition=new Vector3(Mathf.Cos(a)*rx+i*.42f,water?2.45f+Mathf.Sin(a*1.7f+i)*.55f:6.8f+(i%3)*.40f+Mathf.Sin(a*1.3f)*.7f,Mathf.Sin(a)*rz);
                bird.localRotation=Quaternion.LookRotation(new Vector3(-Mathf.Sin(a)*rx,0,Mathf.Cos(a)*rz));
                float flap=Mathf.Sin(Time.time*(water?5f:7.7f)+i*.8f)*(water?19:31);
                left[i].localRotation=Quaternion.Euler(0,0,flap);right[i].localRotation=Quaternion.Euler(0,0,-flap);
            }
        }
        void OnDestroy(){Exit();}
    }
}
