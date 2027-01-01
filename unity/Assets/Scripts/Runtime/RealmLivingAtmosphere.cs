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
        RealmLanternLighting lanterns;
        Material sky,cloudMaterial;Texture3D cloudDensity;bool cloudVolume;readonly Renderer[] cloudRenderers=new Renderer[5];readonly MaterialPropertyBlock[] cloudBlocks=new MaterialPropertyBlock[5];readonly float[] cloudArea=new float[5],cloudDistance=new float[5];readonly int[] cloudOrder=new int[5],cloudSteps=new int[5];readonly float[] cloudFade=new float[5];Mesh bodyMesh,wingMesh,cloudMesh;RealmLocalWildlife ground;GameObject weather;readonly List<Transform> clouds=new List<Transform>();bool surface,water;int lastMinute=-1;
        readonly List<Transform> bodies=new List<Transform>(),left=new List<Transform>(),right=new List<Transform>();
        RealmAmbientBirdArt birdArt;readonly List<RealmAmbientBirdArt.Rig> birdRigs=new List<RealmAmbientBirdArt.Rig>();
        int perchState;float nextPerch,fleeUntil;Vector3 perchPoint,fleeDirection;
        public static int ClockMinute(long minute)=>(int)((minute%1440+480+1440)%1440);
        public static float Daylight(long minute){
            float hour=ClockMinute(minute)/60f;
            return Mathf.SmoothStep(0,1,Mathf.Clamp01((hour-5.3f)/1.8f))*Mathf.SmoothStep(0,1,Mathf.Clamp01((20.7f-hour)/2.0f));
        }
        public bool IsNight=>surface&&game&&game.Economy!=null&&Daylight(game.Economy.GameMinutes)<.15f;
        public string ClockText=>game==null||game.Economy==null?"":(ClockMinute(game.Economy.GameMinutes)/60).ToString("00")+":"+(ClockMinute(game.Economy.GameMinutes)%60).ToString("00");
        public void Exit(){
            lanterns?.Dispose();lanterns=null;
            if(sun){sun.intensity=sunIntensity;sun.color=sunColor;}
            if(sky&&sky.HasProperty("_Exposure"))sky.SetFloat("_Exposure",sunExposure);
            sun=null;sky=null;surface=false;water=false;
            if(visual){visual.SetActive(false);Destroy(visual);}
            ground?.Dispose();ground=null;if(weather){weather.SetActive(false);Destroy(weather);}weather=null;clouds.Clear();for(int i=0;i<cloudRenderers.Length;i++){cloudRenderers[i]=null;cloudBlocks[i]=null;}if(cloudMesh)Destroy(cloudMesh);cloudMesh=null;if(cloudMaterial)Destroy(cloudMaterial);cloudMaterial=null;
            perchState=0;nextPerch=fleeUntil=0;visual=null;if(bodyMesh)Destroy(bodyMesh);if(wingMesh)Destroy(wingMesh);bodyMesh=wingMesh=null;bodies.Clear();left.Clear();right.Clear();birdArt?.Dispose();birdArt=null;birdRigs.Clear();
        }
        public void Enter(DemoBootstrap owner,DemoPalette palette,Transform root,bool openSky,bool underwater){
            game=owner;surface=openSky;water=underwater;lastMinute=-1;sun=RenderSettings.sun;sky=surface?RenderSettings.skybox:null;
            if(sun){sunIntensity=sun.intensity;sunColor=sun.color;}
            if(sky&&sky.HasProperty("_Exposure"))sunExposure=sky.GetFloat("_Exposure");
            ambientSky=RenderSettings.ambientSkyColor;ambientEquator=RenderSettings.ambientEquatorColor;ambientGround=RenderSettings.ambientGroundColor;fog=RenderSettings.fogColor;
            ground=new RealmLocalWildlife(game,palette,root);
            lanterns=new RealmLanternLighting(owner.transform,root);
            if(surface){
                weather=Geometry.Group("Traveling volumetric cloud cover",root,Vector3.zero);
                cloudMaterial=RealmCloudVisual.Create(ref cloudDensity);cloudVolume=cloudMaterial!=null;
                cloudMesh=cloudVolume?RealmCloudVisual.Proxy():Cloud();
                if(!cloudVolume){
                    cloudMaterial=new Material(palette.pale){name="Fallback opaque cloud layers"};
                    if(cloudMaterial.HasProperty("_BaseColor"))cloudMaterial.SetColor("_BaseColor",new Color(.92f,.95f,1));
                    if(cloudMaterial.HasProperty("_Smoothness"))cloudMaterial.SetFloat("_Smoothness",.05f);
                }
                for(int i=0;i<5;i++){
                    var n=Geometry.MeshObject("Wind-carried cloud "+i,weather.transform,Vector3.zero,cloudMesh,cloudMaterial);
                    var renderer=n.GetComponent<Renderer>();
                    renderer.shadowCastingMode=ShadowCastingMode.Off;
                    if(cloudVolume){renderer.receiveShadows=false;cloudRenderers[i]=renderer;cloudBlocks[i]=new MaterialPropertyBlock();cloudSteps[i]=0;cloudFade[i]=-1;}
                    n.transform.localScale=new Vector3(1+i*.15f,.7f+i*.11f,1+i*.08f);
                    clouds.Add(n.transform);
                }
            }
            if(!surface&&!water)return;
            visual=Geometry.Group(water?"Shoal of small fish":"Migrating bird flock",root,Vector3.zero);
            if(game.Stream&&game.Stream.Active&&game.Hero){var p=game.Hero.transform.position;visual.transform.localPosition=new Vector3(p.x-RealmOpenWorldLayout.OriginX,0,p.z);}
            if(water){bodyMesh=Body(true);wingMesh=Wing(true);}else birdArt=new RealmAmbientBirdArt(palette);
            for(int i=0;i<6;i++){
                var bird=Geometry.Group("Ambient wildlife "+i,visual.transform,Vector3.zero).transform;
                bird.localScale=water?Vector3.one*.76f*(1+(i%3)*.10f):Vector3.one*1.04f*(1-(i%3)*.10f);
                if(water){
                    var body=Geometry.MeshObject("Tapered body",bird,Vector3.zero,bodyMesh,water?palette.imperialTeal:palette.dark);
                    var l=Geometry.Group("Left fin or wing",bird,new Vector3(-.055f,0,.03f)).transform;
                    var r=Geometry.Group("Right fin or wing",bird,new Vector3(.055f,0,.03f)).transform;
                    var a=Geometry.MeshObject("Swept membrane",l,Vector3.zero,wingMesh,water?palette.imperialTeal:palette.dark);
                    var b=Geometry.MeshObject("Swept membrane",r,Vector3.zero,wingMesh,water?palette.imperialTeal:palette.dark);
                    b.transform.localScale=new Vector3(-1,1,1);left.Add(l);right.Add(r);
                }else birdRigs.Add(birdArt.Build(bird));
                foreach(var renderer in bird.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=ShadowCastingMode.Off;
                bird.localPosition=new Vector3(8+i*.35f,water?2.45f:6.8f,i*1.8f);bodies.Add(bird);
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
            // Closed swept wing with articulated root and feathered trailing
            // contour. Fish use the same lifting surface at reduced scale.
            float scale=fish?.50f:1;
            var outline=new[]{Vector3.zero,new Vector3(-.14f,.02f,.10f),new Vector3(-.27f,.04f,.09f),
                new Vector3(-.49f,.03f,.025f),new Vector3(-.59f,0,-.045f),new Vector3(-.48f,-.01f,-.09f),
                new Vector3(-.43f,-.005f,-.087f),new Vector3(-.43f,-.01f,-.14f),new Vector3(-.35f,-.01f,-.12f),
                new Vector3(-.33f,-.012f,-.16f),new Vector3(-.22f,-.02f,-.135f),new Vector3(-.09f,-.018f,-.11f)};
            var v=new List<Vector3>();var tri=new List<int>();
            for(int layer=0;layer<2;layer++){
                v.Add(new Vector3(-.23f,layer==0?.04f:-.018f,-.025f)*scale);
                foreach(var q in outline)v.Add((q+Vector3.up*(layer==0?.008f:-.006f))*scale);
            }
            int n=outline.Length,offset=n+1;
            for(int i=0;i<n;i++){
                int a=1+i,b=1+(i+1)%n;tri.AddRange(new[]{0,b,a,offset,offset+a,offset+b,a,b,offset+a,b,offset+b,offset+a});
            }
            return MeshFrom("Feathered airfoil wing",v,tri);
        }
        static Mesh Cloud(){
            // Low polygon continuous irregular billow with no alpha sorting,
            // no billboard or particle overdraw. Existing sun casts their silhouettes.
            var v=new List<Vector3>();var t=new List<int>();const int rows=12,n=36;
            for(int y=0;y<=rows;y++)for(int x=0;x<=n;x++){
                float a=x*Mathf.PI*2/n,b=Mathf.Lerp(-Mathf.PI/2,Mathf.PI/2,(float)y/rows);
                float ripple=1+.13f*Mathf.Sin(a*5+b*3)+.09f*Mathf.Cos(a*9-b*4)+.065f*Mathf.Sin(b*11+a*2);
                float r=Mathf.Max(.002f,Mathf.Cos(b))*ripple;
                v.Add(new Vector3(Mathf.Cos(a)*r*6.4f,Mathf.Sin(b)*1.32f*ripple,Mathf.Sin(a)*r*3.1f));
                if(x>0&&y>0){int d=y*(n+1)+x,c=d-1,b0=d-n-1,a0=b0-1;t.AddRange(new[]{a0,c,b0,b0,c,d});}
            }
            return MeshFrom("Continuous billowing cloud",v,t);
        }
        static Mesh MeshFrom(string label,List<Vector3> v,List<int> t){var m=new Mesh{name=label};m.SetVertices(v);var uv=new List<Vector2>();foreach(var q in v)uv.Add(new Vector2(q.x+.5f,q.z+.5f));m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
        // Sample actual player movement after every MonoBehaviour.Update,
        // so the displacement and its elapsed frame time refer to the same
        // frame even when display refresh varies. Enter's manual Update
        // refreshes only the visuals; wildlife has one Tick per frame.
        void LateUpdate(){
            if(!game||game.Economy==null)return;
            ground?.Tick(surface,water,IsNight);
        }
        void Update(){
            if(!game||game.Economy==null)return;
            long time=game.Economy.GameMinutes;
            if(game.Hero)lanterns?.Tick(game.Hero.transform.position,surface,Daylight(time),RealmEnvironmentArt.Quality,Time.deltaTime,Time.time);
            if(weather&&game.Hero){
                var pos=game.Hero.transform.position;
                // World-relative wind; center follows only when crossing a
                // broad tile, avoid attaching cloud motion to camera rotation.
                weather.transform.position=Vector3.zero;
                int quality=RealmEnvironmentArt.Quality,cloudBudget=RealmCloudField.Count(quality);
                var eyes=game.Hero.Eyes;
                for(int i=0;i<clouds.Count;i++){
                    var cloud=clouds[i];bool candidate=i<cloudBudget;
                    float x=pos.x+Mathf.Repeat(Time.time*.74f+i*47.6f-pos.x+115,230)-115;
                    float z=pos.z+Mathf.Repeat(i*79.7f-pos.z+105,210)-105;
                    cloud.position=new Vector3(x,23+i%3*3.8f,z);
                    cloud.localRotation=Quaternion.Euler(0,14+i*27,0);
                    if(!cloudVolume){if(cloud.gameObject.activeSelf!=candidate)cloud.gameObject.SetActive(candidate);continue;}
                    cloudDistance[i]=eyes?Vector3.Distance(eyes.transform.position,cloud.position):999;
                    cloudArea[i]=candidate&&RealmCloudField.Fade(cloudDistance[i])>.004f?RealmCloudVisual.Coverage(eyes,cloud):0;
                    cloudOrder[i]=i;
                }
                if(cloudVolume){
                    // Closest visible cloud first: a flying hero can enter
                    // one soft volume; the farther clouds lose samples.
                    for(int i=1;i<clouds.Count;i++){int j=i,idx=cloudOrder[i];while(j>0&&cloudDistance[cloudOrder[j-1]]>cloudDistance[idx]){cloudOrder[j]=cloudOrder[j-1];j--;}cloudOrder[j]=idx;}
                    float remain=RealmCloudField.Budget(quality);
                    for(int j=0;j<clouds.Count;j++){
                        int i=cloudOrder[j],steps=RealmCloudField.Affordable(quality,cloudArea[i],remain);
                        float fade=RealmCloudField.Fade(cloudDistance[i]);bool active=steps>0;
                        if(active){
                            remain-=steps*cloudArea[i];
                            if(steps!=cloudSteps[i]||Mathf.Abs(fade-cloudFade[i])>.005f){
                                RealmCloudVisual.Configure(cloudRenderers[i],cloudBlocks[i],i,steps,fade);
                                cloudSteps[i]=steps;cloudFade[i]=fade;
                            }
                        }
                        if(clouds[i].gameObject.activeSelf!=active)clouds[i].gameObject.SetActive(active);
                    }
                }
            }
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
                var anchor=new Vector3(pos.x-RealmOpenWorldLayout.OriginX,0,pos.z);
                visual.transform.localPosition=Vector3.MoveTowards(visual.transform.localPosition,anchor,Time.deltaTime*12);
            }
            float phase=Time.time*(water?.27f:.19f);
            bool dayPerch=surface&&!water&&!IsNight&&game.Hero&&!game.Hero.Flying&&!game.CreationOpen;
            if(!dayPerch)perchState=0;
            if(dayPerch&&bodies.Count>0&&perchState==0&&Time.time>=nextPerch){
                nextPerch=Time.time+8;
                var hero=game.Hero.transform.position;float angle=Time.time*.37f;
                var sample=hero+new Vector3(Mathf.Cos(angle)*7,3.8f,Mathf.Sin(angle)*7);
                if(Physics.Raycast(sample,Vector3.down,out var hit,7.5f,~0,QueryTriggerInteraction.Ignore)&&hit.normal.y>.65f&&Mathf.Abs(hit.point.y-hero.y)<1.6f&&
                   !Physics.CheckSphere(hit.point+Vector3.up*.27f,.15f,~0,QueryTriggerInteraction.Ignore)){
                    perchPoint=hit.point+Vector3.up*.14f;perchState=1;
                }
            }
            int budget=RealmEnvironmentArt.Quality==0?3:6;
            if(!water&&IsNight)budget=1;
            for(int i=0;i<bodies.Count;i++){
                var bird=bodies[i];bool active=i<budget;
                if(bird.gameObject.activeSelf!=active)bird.gameObject.SetActive(active);
                if(!active)continue;
                if(!water)birdRigs[i].SelectLod(game.Hero?Vector3.Distance(bird.position,game.Hero.transform.position):99,RealmEnvironmentArt.Quality==0);
                if(i==0&&dayPerch&&perchState>0){
                    var hero=game.Hero.transform.position;
                    if(perchState==1){
                        float range=Vector3.Distance(hero,perchPoint);
                        if(range>20){perchState=0;nextPerch=Time.time+4;}
                        else if(range<3.2f){
                            fleeDirection=perchPoint-hero;fleeDirection.y=0;if(fleeDirection.sqrMagnitude<.01f)fleeDirection=Vector3.forward;fleeDirection.Normalize();
                            perchState=2;fleeUntil=Time.time+2.6f;
                        }else{
                            Vector3 toward=perchPoint-bird.position;
                            bird.position=Vector3.MoveTowards(bird.position,perchPoint,Time.deltaTime*6);
                            float distance=Vector3.Distance(bird.position,perchPoint);
                            toward.y=0;if(toward.sqrMagnitude>.015f)bird.rotation=Quaternion.RotateTowards(bird.rotation,Quaternion.LookRotation(toward),Time.deltaTime*180);
                            if(distance<.08f){var heading=bird.forward;heading.y=0;if(heading.sqrMagnitude>.001f)bird.rotation=Quaternion.RotateTowards(bird.rotation,Quaternion.LookRotation(heading),Time.deltaTime*240);}
                            float fold=1-Mathf.SmoothStep(0,1,Mathf.Clamp01(distance/.65f));
                            birdRigs[i].Pose(Time.time,i,fold,false,Time.deltaTime);continue;
                        }
                    }
                    if(perchState==2){
                        bird.position+=(fleeDirection*3.5f+Vector3.up*2.7f)*Time.deltaTime;
                        bird.rotation=Quaternion.RotateTowards(bird.rotation,Quaternion.LookRotation(fleeDirection+Vector3.up*.23f),Time.deltaTime*420);
                        birdRigs[i].Pose(Time.time,i,0,true,Time.deltaTime);
                        if(Time.time>=fleeUntil){perchState=0;nextPerch=Time.time+20;}
                        continue;
                    }
                }
                float a=phase+i*.29f;float rx=water?2.7f:13.6f,rz=water?8.2f:16f;
                var goal=new Vector3(Mathf.Cos(a)*rx+i*.42f,water?2.45f+Mathf.Sin(a*1.7f+i)*.55f:6.8f+(i%3)*.40f+Mathf.Sin(a*1.3f)*.7f,Mathf.Sin(a)*rz);
                if(game.Hero){
                    var away=visual.transform.TransformPoint(goal)-game.Hero.transform.position;
                    float alarm=water?2.3f:4.2f;
                    if(away.sqrMagnitude<alarm*alarm&&away.sqrMagnitude>.001f)goal+=visual.transform.InverseTransformDirection(away.normalized)*(water?2.1f:3.0f);
                }
                bird.localPosition=Vector3.MoveTowards(bird.localPosition,goal,Time.deltaTime*(water?5:12));
                bird.localRotation=Quaternion.LookRotation(new Vector3(-Mathf.Sin(a)*rx,0,Mathf.Cos(a)*rz));
                if(water){
                    float flap=Mathf.Sin(Time.time*(water?5f:7.7f)+i*.8f)*(water?19:31);
                    left[i].localRotation=Quaternion.Euler(0,0,flap);right[i].localRotation=Quaternion.Euler(0,0,-flap);
                }else birdRigs[i].Pose(Time.time,i,0,false,Time.deltaTime);
            }
        }
        void OnDestroy(){Exit();if(cloudDensity)Destroy(cloudDensity);cloudDensity=null;}
    }
}
