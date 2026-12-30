using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // Recycled, cosmetic actors only: no collider, combat, save, XP or loot.
    public sealed class RealmLocalWildlife
    {
        public enum Species { Rabbit, Mouse, Roach }
        public enum Habitat { None, Meadow, Settlement, Cavern }
        public const int PoolSize=6;
        public static Habitat Biome(DemoArea area,bool surface,bool water)
        {
            if(water||area==DemoArea.WaterDungeon)return Habitat.None;
            if(!surface)return Habitat.Cavern;
            if(area==DemoArea.Forest||area==DemoArea.EarthWildlands||area==DemoArea.AshSteppe)return Habitat.Meadow;
            if(area==DemoArea.SkyCapital||area==DemoArea.SkyFragments||area==DemoArea.WindHarbor||area==DemoArea.CloudGardens)return Habitat.None;
            return Habitat.Settlement;
        }
        public static int Budget(Habitat habitat,int quality,bool night)=>habitat==Habitat.None?0:quality==0?2:night?4:quality==1?4:6;
        public static Species Kind(Habitat habitat,bool night,int index)
            =>habitat==Habitat.Cavern?(index%2==0?Species.Roach:Species.Mouse)
             :night?(index%3==0?Species.Roach:Species.Mouse)
             :habitat==Habitat.Meadow?(index%3!=1?Species.Rabbit:Species.Mouse)
             :(index%3==0?Species.Rabbit:index%3==1?Species.Mouse:Species.Roach);
        public static float AlertRadius(Species type)=>type==Species.Rabbit?4.6f:type==Species.Mouse?2.1f:1.05f;
        public static bool Crushable(Species type,bool grounded,float heroTravel,float distance,float vertical,float elapsed)
        {
            // Preserve the original 1.5cm threshold at 60Hz (~.9m/s).
            // Match FirstPersonHero's movement timestep cap, not the wildlife
            // animation's .05s cap. A paused or missing sample cannot stomp.
            // More than a metre in one sample is a relocation, not a local
            // grounded step (max dash .6m plus controller step .35m).
            return type==Species.Roach&&grounded&&elapsed>0&&!float.IsInfinity(elapsed)
                &&heroTravel<=1f&&heroTravel>.015f*(Mathf.Min(elapsed,.08f)/(1f/60f))
                &&distance<.28f&&Mathf.Abs(vertical)<.23f;
        }
        // A fleeing animal may skirt an obstacle, but must never choose a
        // backward alternative into the approaching player. Keep exactly
        // five probes and use symmetric, outward-facing alternatives.
        public static float FleeOffset(int attempt)
            =>attempt<1||attempt>4?0:(attempt%2==1?1f:-1f)*((attempt+1)/2)*38f;
        public static bool SafeEscapeStep(Vector3 from,Vector3 to,Vector3 hero)
        {
            var before=from-hero;var after=to-hero;before.y=after.y=0;
            return after.sqrMagnitude>before.sqrMagnitude+.000001f;
        }
        sealed class Creature
        {
            public Species type; public GameObject obj; public Transform head,tail;
            public Transform[] feet,ears;public float heading,phase,fleeUntil,nextDecision,wakeAt;
            public bool placed,moving;public float flattenedUntil;public Vector3 actual;
        }
        readonly Mesh[] meshes=new Mesh[3*5];
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Creature[,] pool=new Creature[3,PoolSize]; // 18 dormant rigs, at most six active
        readonly RaycastHit[] hits=new RaycastHit[24];readonly Collider[] overlaps=new Collider[16];
        readonly GameObject root;readonly DemoBootstrap game;readonly DemoPalette palette;
        readonly System.Random random=new System.Random(97420);
        FirstPersonHero sampledHero;Vector3 lastHero;float nextSpawn,nextStep,lastStep;Habitat lastBiome;bool lastNight;
        public int VisibleCount {get;private set;}
        public RealmLocalWildlife(DemoBootstrap owner,DemoPalette p,Transform parent)
        {
            game=owner;palette=p;root=Geometry.Group("Local noncombat wildlife pool",parent,Vector3.zero);
            if(game.Hero){sampledHero=game.Hero;lastHero=game.Hero.transform.position;}
        }
        float R(float min,float max)=>min+(float)random.NextDouble()*(max-min);
        // Parametric closed anatomy, not primitive sphere GameObjects.
        sealed class Sculpt
        {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> t=new List<int>();
            public void Form(Vector3 center,Vector3 half,Vector3 euler,int sides=12,int rings=8,float taper=0)
            {
                var rot=Quaternion.Euler(euler);int start=v.Count;
                for(int y=0;y<=rings;y++)
                {
                    float f=(float)y/rings, latitude=Mathf.Lerp(-Mathf.PI/2,Mathf.PI/2,f);
                    float radius=Mathf.Max(.002f,Mathf.Cos(latitude))*(1+taper*Mathf.Sin(latitude));
                    for(int i=0;i<=sides;i++){
                        float a=i*Mathf.PI*2/sides;
                        v.Add(center+rot*new Vector3(Mathf.Cos(a)*radius*half.x,Mathf.Sin(latitude)*half.y,Mathf.Sin(a)*radius*half.z));
                        uv.Add(new Vector2((float)i/sides,f));
                        if(y>0&&i>0){int d=start+y*(sides+1)+i,c=d-1,b=d-(sides+1),a0=b-1;t.AddRange(new[]{a0,c,b,b,c,d});}
                    }
                }
            }
            public Mesh Mesh(string name)=>Geometry.Make(name,v,uv,t);
        }
        Mesh Shared(Species type,int part)
        {
            int k=(int)type*5+part;if(meshes[k])return meshes[k];
            var s=new Sculpt();bool rabbit=type==Species.Rabbit,roach=type==Species.Roach;
            if(part==0){
                if(roach){s.Form(new Vector3(0,.038f,-.025f),new Vector3(.048f,.028f,.105f),Vector3.zero,12,8);s.Form(new Vector3(0,.036f,.065f),new Vector3(.040f,.024f,.046f),Vector3.zero);}
                else{
                    // Two blended anatomical masses overlap only beneath fur: long flank and high hindquarters.
                    s.Form(new Vector3(0,rabbit?.185f:.079f,-.044f),new Vector3(rabbit?.102f:.052f,rabbit?.142f:.064f,rabbit?.205f:.11f),new Vector3(-16,0,0),16,10,.12f);
                    s.Form(new Vector3(0,rabbit?.155f:.063f,.105f),new Vector3(rabbit?.073f:.040f,rabbit?.103f:.047f,rabbit?.122f:.069f),new Vector3(28,0,0));
                }
            }else if(part==1){
                if(roach)s.Form(new Vector3(0,0,.026f),new Vector3(.025f,.019f,.035f),Vector3.zero);
                else{
                    s.Form(new Vector3(0,.025f,.014f),new Vector3(rabbit?.069f:.039f,rabbit?.069f:.036f,rabbit?.095f:.052f),new Vector3(12,0,0),16,10);
                    s.Form(new Vector3(0,.002f,.083f),new Vector3(rabbit?.044f:.019f,rabbit?.037f:.017f,rabbit?.051f:.035f),Vector3.zero,12,8);
                }
            }else if(part==2){
                if(roach){s.Form(new Vector3(.027f,-.014f,.012f),new Vector3(.009f,.009f,.044f),new Vector3(12,48,0),8,5);s.Form(new Vector3(.052f,-.024f,-.018f),new Vector3(.006f,.006f,.046f),new Vector3(-14,-29,0),8,5);}
                else{
                    s.Form(new Vector3(0,-.025f,-.016f),new Vector3(rabbit?.037f:.017f,rabbit?.073f:.033f,rabbit?.046f:.021f),new Vector3(20,0,0));
                    s.Form(new Vector3(0,rabbit?-.085f:-.043f,.018f),new Vector3(rabbit?.031f:.015f,rabbit?.019f:.012f,rabbit?.070f:.032f),Vector3.zero);
                }
            }else if(part==3){
                if(roach){s.Form(new Vector3(0,0,.044f),new Vector3(.0035f,.004f,.067f),new Vector3(-18,20,0),6,5);}
                else s.Form(new Vector3(0,rabbit?.078f:.020f,0),new Vector3(rabbit?.026f:.027f,rabbit?.101f:.030f,rabbit?.012f:.009f),new Vector3(-14,0,0),12,8,-.25f);
            }else{
                if(rabbit)s.Form(new Vector3(0,.02f,-.026f),new Vector3(.046f,.050f,.063f),new Vector3(-25,0,0));
                else if(!roach){s.Form(new Vector3(0,.0f,-.068f),new Vector3(.012f,.011f,.085f),new Vector3(0,15,0),10,8,-.2f);s.Form(new Vector3(.03f,0,-.15f),new Vector3(.007f,.007f,.074f),new Vector3(0,-32,0),8,6);}
            }
            Mesh m=s.Mesh(type+" anatomy "+part);owned.Add(m);meshes[k]=m;return m;
        }
        Creature Create(Species type,int index)
        {
            bool rabbit=type==Species.Rabbit,roach=type==Species.Roach;
            var obj=Geometry.Group(type+" · reactive wildlife "+index,root.transform,Vector3.zero);
            var fur=roach?palette.dark:rabbit?palette.leather:palette.bark;
            var c=new Creature{obj=obj,type=type,phase=R(0,6.28f),actual=Vector3.zero,
                feet=new Transform[roach?6:4],ears=new Transform[2]};
            Geometry.MeshObject("Shaped torso and haunch",obj.transform,Vector3.zero,Shared(type,0),fur);
            c.head=Geometry.Group("Turning head",obj.transform,new Vector3(0,roach?.04f:rabbit?.28f:.126f,roach?.091f:rabbit?.14f:.101f)).transform;
            Geometry.MeshObject("Muzzle and skull",c.head,Vector3.zero,Shared(type,1),fur);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                c.ears[i]=Geometry.Group(roach?"Sensory antenna":"Ears",c.head,new Vector3(sign*(roach?.013f:rabbit?.040f:.028f),roach?.012f:rabbit?.069f:.041f,roach?.047f:0)).transform;
                Geometry.MeshObject("Tapered ear or antenna",c.ears[i],Vector3.zero,Shared(type,3),roach?palette.dark:palette.leather);
                if(!roach){
                    // Dark eye and visible iris highlight integrated into the face.
                    var eye=Geometry.Ball("Bright dark eye",c.head,new Vector3(sign*(rabbit?.061f:.035f),.036f,rabbit?.052f:.033f),Vector3.one*(rabbit?.024f:.015f),palette.dark);
                    eye.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            for(int i=0;i<c.feet.Length;i++){
                float sign=i%2==0?-1:1;
                float z=roach?.045f-i/2*.054f:i<2?(rabbit?.105f:.064f):(rabbit?-.10f:-.067f);
                c.feet[i]=Geometry.Group("Articulated foot",obj.transform,new Vector3(sign*(roach?.014f:rabbit?.065f:.031f),roach?.033f:rabbit?.10f:.055f,z)).transform;
                if(roach)c.feet[i].localScale=new Vector3(sign,1,1);
                Geometry.MeshObject("Curved limb",c.feet[i],Vector3.zero,Shared(type,2),fur);
            }
            if(!roach){
                c.tail=Geometry.Group("Tail",obj.transform,new Vector3(0,rabbit?.15f:.062f,rabbit?-.21f:-.13f)).transform;
                Geometry.MeshObject("Tail anatomy",c.tail,Vector3.zero,Shared(type,4),rabbit?palette.ivory:fur);
            }
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>())renderer.shadowCastingMode=ShadowCastingMode.Off;
            obj.SetActive(false);return c;
        }
        bool IsHero(Collider c)=>c&&game.Hero&&c.transform.IsChildOf(game.Hero.transform);
        bool Ground(Vector3 p,float reference,float maxRise,out Vector3 at)
        {
            at=p;float closest=float.MaxValue;bool found=false;
            int n=Physics.RaycastNonAlloc(new Vector3(p.x,reference+maxRise+.20f,p.z),Vector3.down,hits,maxRise*2+.40f,~0,QueryTriggerInteraction.Ignore);
            if(n>=hits.Length)return false;
            for(int i=0;i<n;i++){
                var h=hits[i];if(!h.collider||IsHero(h.collider)||h.normal.y<.72f||h.distance>=closest)continue;
                // Refuse to climb furniture or leap vertically through walls.
                if(Mathf.Abs(h.point.y-reference)>maxRise)continue;
                closest=h.distance;at=h.point;found=true;
            }
            return found;
        }
        bool Clear(Vector3 from,Vector3 to,float size)
        {
            Vector3 a=from+Vector3.up*(size+.06f),b=to+Vector3.up*(size+.06f),dir=b-a;
            if(dir.sqrMagnitude<.000001f)return true;
            int n=Physics.SphereCastNonAlloc(a,size,dir.normalized,hits,dir.magnitude,~0,QueryTriggerInteraction.Ignore);
            if(n>=hits.Length)return false;
            for(int i=0;i<n;i++)if(hits[i].collider&&!IsHero(hits[i].collider)&&hits[i].normal.y<.72f)return false;
            // Avoid spawning in walls even where a cast begins inside geometry.
            int overlapsCount=Physics.OverlapSphereNonAlloc(b,size,overlaps,~0,QueryTriggerInteraction.Ignore);
            if(overlapsCount>=overlaps.Length)return false;
            for(int i=0;i<overlapsCount;i++)if(overlaps[i]&&!IsHero(overlaps[i]))return false;
            return true;
        }
        bool Spawn(Creature c,Vector3 hero,Habitat biome)
        {
            float scale=c.type==Species.Rabbit?.13f:c.type==Species.Mouse?.065f:.026f;
            for(int j=0;j<9;j++){
                float a=R(0,6.283f),radius=biome==Habitat.Cavern?R(2.4f,5.2f):R(5.2f,11.8f);
                Vector3 p=hero+new Vector3(Mathf.Sin(a)*radius,0,Mathf.Cos(a)*radius);
                if(!Ground(p,hero.y-.1f,biome==Habitat.Cavern?.50f:1.45f,out var floor)
                  ||Physics.CheckSphere(floor+Vector3.up*(scale+.06f),scale,~0,QueryTriggerInteraction.Ignore)
                  ||!Clear(new Vector3(hero.x,hero.y-.1f,hero.z),floor,scale))continue;
                c.actual=floor;c.obj.transform.position=floor;c.flattenedUntil=0;c.heading=R(0,360);c.nextDecision=Time.time+R(1,4);c.fleeUntil=0;c.placed=true;c.obj.transform.localScale=Vector3.one;
                c.obj.SetActive(true);return true;
            }
            return false;
        }
        public void Tick(bool surface,bool water,bool night)
        {
            if(!game||!game.Hero||!root){sampledHero=null;return;}
            var hero=game.Hero.transform.position;
            float travel=sampledHero==game.Hero?Vector3.Distance(hero,lastHero):0;
            // Sample even when character creation is open, so a relocation
            // while that UI is active isn't charged to the next active frame.
            sampledHero=game.Hero;lastHero=hero;
            if(game.CreationOpen)return;
            float elapsed=Time.deltaTime;
            Habitat biome=Biome(game.Area,surface,water||game.InWater);float now=Time.time,dt=Mathf.Min(elapsed,.05f);
            int budget=Budget(biome,RealmEnvironmentArt.Quality,night);VisibleCount=0;
            if(biome!=lastBiome||night!=lastNight){for(int s=0;s<3;s++)for(int i=0;i<PoolSize;i++)if(pool[s,i]!=null){pool[s,i].placed=false;pool[s,i].obj.SetActive(false);}lastBiome=biome;lastNight=night;}
            bool spawn=now>=nextSpawn;if(spawn)nextSpawn=now+.25f;
            // Keep path/ground probes at 12 Hz on all display refresh rates.
            bool step=now>=nextStep;float stepDt=Mathf.Clamp(now-lastStep,.025f,.12f);
            if(step){lastStep=now;nextStep=now+1f/12;}

            for(int i=0;i<PoolSize;i++)for(int s=0;s<3;s++){
                bool wanted=i<budget&&Kind(biome,night,i)==(Species)s;
                var c=pool[s,i];if(!wanted){if(c!=null){c.placed=false;c.obj.SetActive(false);}continue;}
                if(c==null){if(!spawn)continue;c=Create((Species)s,i);pool[s,i]=c;}
                if(!c.placed){if(spawn&&now>=c.wakeAt&&Spawn(c,hero,biome))spawn=false;else continue;}
                if(c.flattenedUntil>0){
                    if(now>=c.flattenedUntil){c.placed=false;c.obj.SetActive(false);}
                    else VisibleCount++;
                    continue;
                }
                float range=Vector3.Distance(hero,c.obj.transform.position);
                if(range>20||Mathf.Abs(hero.y-c.actual.y)>3.5f){c.placed=false;c.obj.SetActive(false);continue;}
                if(Crushable(c.type,game.Hero.Body.isGrounded,travel,range,hero.y-c.actual.y,elapsed)){
                    // A tiny harmless squash animation; no blood, collection, reward or persistence.
                    c.obj.transform.localScale=new Vector3(1.1f,.12f,1.1f);c.wakeAt=now+15;
                    c.flattenedUntil=now+.35f;VisibleCount++;continue;
                }
                bool alarm=range<AlertRadius(c.type)&&Mathf.Abs(hero.y-c.actual.y)<1.35f;
                if(alarm){Vector3 away=c.actual-hero;away.y=0;if(away.sqrMagnitude>.0001f)c.heading=Mathf.Atan2(away.x,away.z)*Mathf.Rad2Deg;c.fleeUntil=now+1.6f;}
                bool fleeing=now<c.fleeUntil;
                if(now>c.nextDecision&&!fleeing){c.heading+=R(-65,65);c.nextDecision=now+R(2,5);}
                bool moving=fleeing||Mathf.Sin(now*.75f+c.phase)>.35f;
                float speed=c.type==Species.Rabbit?(fleeing?2.55f:.42f):c.type==Species.Mouse?(fleeing?1.8f:.48f):(fleeing?.80f:.30f);
                if(step&&moving){
                    bool stepped=false;
                    float size=c.type==Species.Rabbit?.13f:c.type==Species.Mouse?.055f:.022f;
                    for(int j=0;j<5;j++){
                        float angle=c.heading+(fleeing?FleeOffset(j):(j==0?0:j%2==1?j*38:-j*38));
                        Vector3 target=c.actual+Quaternion.Euler(0,angle,0)*Vector3.forward*speed*stepDt;
                        if(Ground(target,c.actual.y,.22f,out var floor)&&(!fleeing||SafeEscapeStep(c.actual,floor,hero))&&Clear(c.actual,floor,size)){
                            c.actual=floor;c.obj.transform.rotation=Quaternion.RotateTowards(c.obj.transform.rotation,Quaternion.Euler(0,angle,0),stepDt*540);
                            stepped=true;break;
                        }
                    }
                    c.moving=stepped;
                }else if(step)c.moving=false;
                moving=c.moving;
                float gait=now*(fleeing?16:6)+c.phase;
                var aimed=c.actual+Vector3.up*(c.type==Species.Rabbit&&moving?Mathf.Abs(Mathf.Sin(gait))*.085f:0);
                c.obj.transform.position=Vector3.MoveTowards(c.obj.transform.position,aimed,dt*(speed*1.35f+.5f));
                for(int j=0;j<c.feet.Length;j++)c.feet[j].localRotation=Quaternion.Euler(moving?Mathf.Sin(gait+(j%2+j/2)*Mathf.PI)*(fleeing?34:17):0,0,0);
                c.head.localRotation=Quaternion.Euler(moving?-5:Mathf.Sin(now*2+c.phase)*6,moving?0:Mathf.Sin(now*.8f+c.phase)*20,0);
                if(c.tail)c.tail.localRotation=Quaternion.Euler(0,Mathf.Sin(gait)*15,0);
                for(int j=0;j<2;j++)c.ears[j].localRotation=Quaternion.Euler((fleeing?-24:0)+Mathf.Sin(now*3+j+c.phase)*9,0,j==0?8:-8);
                VisibleCount++;
            }
        }
        public void Dispose()
        {
            if(root){root.SetActive(false);Object.Destroy(root);}
            foreach(var m in owned)if(m)Object.Destroy(m);owned.Clear();
        }
    }
}
