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
            public Transform[] feet,ears;public float heading,visualHeading,phase,gait,walkBlend,fleeUntil,nextDecision,wakeAt;
            public bool placed,moving;public float flattenedUntil;public Vector3 actual;
        }
        readonly Mesh[] meshes=new Mesh[3*6];
        readonly List<Mesh> owned=new List<Mesh>();
        readonly Material[] coats=new Material[3];
        Material earFur;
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
            // Single continuous, tapered anatomy surface along the longitudinal axis.
            // Sections are z, centre x, centre y, half width, half height in metres.
            static Vector3 Cross(Vector3 a,Vector3 b)=>new Vector3(a.y*b.z-a.z*b.y,a.z*b.x-a.x*b.z,a.x*b.y-a.y*b.x);
            static float Dot(Vector3 a,Vector3 b)=>a.x*b.x+a.y*b.y+a.z*b.z;
            static float Smooth(float a,float b,float c,float d,float q){
                float q2=q*q,q3=q2*q;
                return .5f*((2*b)+(-a+c)*q+(2*a-5*b+4*c-d)*q2+(-a+3*b-3*c+d)*q3);
            }
            public void Loft(float[][] sections,int sides=20)
            {
                // Interpolate anatomical cross-sections; a welded radial seam
                // keeps the tiny matte animals smoothly lit (no texture seam).
                var rows=new List<float[]>();
                for(int r=0;r<sections.Length-1;r++)for(int k=0;k<3;k++){
                    float q=k/3f;var a=sections[r>0?r-1:0];var b=sections[r];var c=sections[r+1];var d=sections[r+2<sections.Length?r+2:r+1];var row=new float[5];
                    row[0]=Mathf.Lerp(b[0],c[0],q);for(int j=1;j<5;j++)row[j]=Smooth(a[j],b[j],c[j],d[j],q);
                    row[3]=Mathf.Max(.00002f,row[3]);row[4]=Mathf.Max(.00002f,row[4]);rows.Add(row);
                }
                rows.Add(sections[sections.Length-1]);int start=v.Count;int rings=rows.Count;
                for(int r=0;r<rings;r++){
                    var q=rows[r];for(int i=0;i<sides;i++){
                        float a=i*Mathf.PI*2/sides;v.Add(new Vector3(q[1]+q[3]*Mathf.Cos(a),q[2]+q[4]*Mathf.Sin(a),q[0]));uv.Add(new Vector2((float)i/sides,(float)r/(rings-1)));
                    }
                    if(r>0)for(int i=0;i<sides;i++){int j=(i+1)%sides,a0=start+(r-1)*sides+i,b0=start+(r-1)*sides+j,c0=start+r*sides+i,d0=start+r*sides+j;t.AddRange(new[]{a0,b0,c0,b0,d0,c0});}
                }
                foreach(int end in new[]{0,rings-1}){
                    var q=rows[end];int centre=v.Count;v.Add(new Vector3(q[1],q[2],q[0]));uv.Add(new Vector2(.5f,.5f));for(int i=0;i<sides;i++){int a0=start+end*sides+i,b0=start+end*sides+(i+1)%sides;if(end==0)t.AddRange(new[]{centre,b0,a0});else t.AddRange(new[]{centre,a0,b0});}
                }
            }
            // Continuous jointed leg/tarsus, not disjoint egg-shaped pieces.
            // Rings travel along the real bent skeleton and share their seam.
            public void Tube(Vector3[] centres,float[] radii,int sides=12)
            {
                int start=v.Count,rings=centres.Length;
                for(int r=0;r<rings;r++){
                    var tangent=(centres[r+1<rings?r+1:r]-centres[r>0?r-1:0]).normalized;
                    var reference=Mathf.Abs(Dot(tangent,Vector3.up))>.85f?Vector3.right:Vector3.up;
                    var u=Cross(tangent,reference).normalized;var w=Cross(tangent,u).normalized;
                    for(int i=0;i<sides;i++){float a=i*Mathf.PI*2/sides;v.Add(centres[r]+(u*Mathf.Cos(a)+w*Mathf.Sin(a))*radii[r]);uv.Add(new Vector2((float)i/sides,(float)r/(rings-1)));}
                    if(r>0)for(int i=0;i<sides;i++){int j=(i+1)%sides,a0=start+(r-1)*sides+i,b0=start+(r-1)*sides+j,c0=start+r*sides+i,d0=start+r*sides+j;t.AddRange(new[]{a0,b0,c0,b0,d0,c0});}
                }
                foreach(int end in new[]{0,rings-1}){
                    int centre=v.Count;v.Add(centres[end]);uv.Add(new Vector2(.5f,.5f));for(int i=0;i<sides;i++){int a0=start+end*sides+i,b0=start+end*sides+(i+1)%sides;if(end==0)t.AddRange(new[]{centre,b0,a0});else t.AddRange(new[]{centre,a0,b0});}
                }
            }
            public Mesh Mesh(string name)=>Geometry.Make(name,v,uv,t);
        }
        static float[] Q(float z,float x,float y,float rx,float ry)=>new[]{z,x,y,rx,ry};
        Mesh Shared(Species type,int part)
        {
            int k=(int)type*6+part;if(meshes[k])return meshes[k];
            var s=new Sculpt();bool rabbit=type==Species.Rabbit,roach=type==Species.Roach;
            if(part==0){
                // Each torso is a single closed profile with real dimensions,
                // not overlapping spheres. Radius changes longitudinally.
                if(roach)s.Loft(new[]{Q(-.020f,0,.005f,.001f,.001f),Q(-.018f,0,.005f,.004f,.003f),Q(-.013f,0,.0055f,.0062f,.0045f),Q(-.006f,0,.0057f,.0072f,.0048f),Q(.000f,0,.0057f,.0065f,.0045f),Q(.005f,0,.0055f,.005f,.0038f),Q(.009f,0,.005f,.002f,.002f)},16);
                else if(rabbit)s.Loft(new[]{Q(-.230f,0,.151f,.018f,.035f),Q(-.215f,0,.161f,.063f,.088f),Q(-.180f,0,.174f,.097f,.112f),Q(-.130f,0,.178f,.102f,.116f),Q(-.071f,0,.166f,.093f,.117f),Q(-.015f,0,.140f,.078f,.098f),Q(.045f,0,.143f,.068f,.087f),Q(.100f,0,.168f,.054f,.069f),Q(.143f,0,.204f,.028f,.036f)},20);
                else s.Loft(new[]{Q(-.052f,0,.021f,.005f,.007f),Q(-.048f,0,.023f,.013f,.017f),Q(-.037f,0,.026f,.020f,.022f),Q(-.020f,0,.026f,.021f,.023f),Q(0,0,.024f,.018f,.020f),Q(.019f,0,.022f,.013f,.015f),Q(.031f,0,.029f,.008f,.009f)},16);
            }else if(part==1){
                if(roach)s.Loft(new[]{Q(-.002f,0,0,.0013f,.0015f),Q(0,0,0,.0027f,.0023f),Q(.003f,0,-.0003f,.0025f,.0019f),Q(.006f,0,-.0005f,.001f,.001f)},12);
                else if(rabbit)s.Loft(new[]{Q(-.050f,0,-.010f,.028f,.037f),Q(-.028f,0,.008f,.049f,.051f),Q(0,0,.016f,.054f,.055f),Q(.028f,0,.011f,.050f,.045f),Q(.056f,0,-.002f,.041f,.035f),Q(.078f,0,-.012f,.030f,.025f),Q(.094f,0,-.017f,.016f,.014f)},20);
                else s.Loft(new[]{Q(-.013f,0,0,.009f,.009f),Q(-.004f,0,.003f,.014f,.014f),Q(.010f,0,.002f,.013f,.013f),Q(.022f,0,-.002f,.009f,.009f),Q(.032f,0,-.005f,.0048f,.006f),Q(.037f,0,-.0055f,.002f,.0028f)},16);
            }else if(part==2||part==5){
                bool rear=part==5;
                if(roach){
                    s.Tube(new[]{new Vector3(0,0,0),new Vector3(.0035f,-.0007f,.0026f),new Vector3(.0076f,-.002f,.0006f),new Vector3(.0118f,-.0035f,-.0036f),new Vector3(.0153f,-.004f,-.0061f)},new[]{.0009f,.00105f,.00072f,.00049f,.00025f},10);
                }else if(rabbit){
                    if(rear)s.Tube(new[]{new Vector3(0,.026f,-.025f),new Vector3(0,-.012f,-.040f),new Vector3(0,-.061f,-.031f),new Vector3(0,-.096f,-.008f),new Vector3(0,-.111f,.025f),new Vector3(0,-.109f,.052f)},new[]{.034f,.046f,.029f,.017f,.012f,.005f},16);
                    else s.Tube(new[]{new Vector3(0,.006f,-.004f),new Vector3(0,-.040f,-.007f),new Vector3(0,-.077f,.001f),new Vector3(0,-.093f,.021f),new Vector3(0,-.093f,.047f)},new[]{.017f,.020f,.014f,.012f,.005f},14);
                }else{
                    s.Tube(new[]{new Vector3(0,.001f,-.002f),new Vector3(0,-.006f,rear?-.003f:0),new Vector3(0,-.012f,.002f),new Vector3(0,-.0125f,rear?.010f:.008f)},rear?new[]{.0045f,.005f,.0033f,.0017f}:new[]{.0039f,.004f,.003f,.0014f},12);
                }
            }else if(part==3){
                if(roach)s.Loft(new[]{Q(0,0,0,.00048f,.00048f),Q(.006f,.002f,.0015f,.00043f,.00043f),Q(.013f,.004f,.003f,.00031f,.00031f),Q(.019f,.0045f,.0035f,.00018f,.00018f),Q(.023f,.004f,.002f,.00008f,.00008f)},8);
                else if(rabbit)s.Form(new Vector3(0,.075f,0),new Vector3(.022f,.088f,.012f),new Vector3(-12,0,0),14,10,-.18f);
                else s.Form(new Vector3(0,.006f,0),new Vector3(.009f,.010f,.0035f),new Vector3(-14,0,0),14,9);
            }else if(part==4){
                if(roach)s.Tube(new[]{new Vector3(0,.0079f,-.018f),new Vector3(0,.0099f,-.013f),new Vector3(0,.0104f,-.006f),new Vector3(0,.0101f,0)},new[]{.00010f,.00013f,.00013f,.00008f},8);
                else if(rabbit)s.Form(new Vector3(0,.02f,-.018f),new Vector3(.034f,.037f,.047f),new Vector3(-25,0,0),14,9);
                else if(!roach)s.Loft(new[]{Q(-.100f,.023f,.005f,.0006f,.0006f),Q(-.086f,.021f,.007f,.0011f,.0011f),Q(-.068f,.014f,.005f,.0017f,.0016f),Q(-.048f,.005f,.002f,.0021f,.0019f),Q(-.027f,-.001f,0,.0026f,.0023f),Q(-.009f,0,0,.0034f,.0029f),Q(0,0,0,.004f,.0034f)},10);
            }
            Mesh m=s.Mesh(type+" anatomy "+part);owned.Add(m);meshes[k]=m;return m;
        }
        Material Coat(Species type)
        {
            int index=(int)type;if(coats[index])return coats[index];
            // Individual matte fur/wing-case pigments. Clone the existing URP
            // Lit material once per species, not per creature or per frame.
            var m=new Material(palette.leather);m.name=type+" local wildlife coat";
            m.SetColor("_BaseColor",type==Species.Rabbit?new Color(.38f,.25f,.14f):type==Species.Mouse?new Color(.29f,.27f,.24f):new Color(.16f,.065f,.025f));
            m.SetFloat("_Metallic",0);m.SetFloat("_Smoothness",type==Species.Roach?.36f:.12f);coats[index]=m;return m;
        }
        Material EarFur(){if(!earFur){earFur=new Material(palette.leather);earFur.name="Local fur muted ear pigment";earFur.SetColor("_BaseColor",new Color(.43f,.27f,.22f));earFur.SetFloat("_Metallic",0);earFur.SetFloat("_Smoothness",.12f);}return earFur;}
        Creature Create(Species type,int index)
        {
            bool rabbit=type==Species.Rabbit,roach=type==Species.Roach;
            var obj=Geometry.Group(type+" · reactive wildlife "+index,root.transform,Vector3.zero);
            var fur=Coat(type);
            var c=new Creature{obj=obj,type=type,phase=R(0,6.28f),actual=Vector3.zero,
                feet=new Transform[roach?6:4],ears=new Transform[2]};
            Geometry.MeshObject("Shaped torso and haunch",obj.transform,Vector3.zero,Shared(type,0),fur);
            c.head=Geometry.Group("Turning head",obj.transform,new Vector3(0,roach?.0055f:rabbit?.234f:.029f,roach?.009f:rabbit?.100f:.027f)).transform;
            Geometry.MeshObject("Muzzle and skull",c.head,Vector3.zero,Shared(type,1),fur);
            for(int i=0;i<2;i++){
                float sign=i==0?-1:1;
                c.ears[i]=Geometry.Group(roach?"Sensory antenna":"Ears",c.head,new Vector3(sign*(roach?.0015f:rabbit?.030f:.0085f),roach?.001f:rabbit?.050f:.012f,roach?.0045f:rabbit?-.014f:.000f)).transform;
                if(roach)c.ears[i].localScale=new Vector3(sign,1,1);
                Geometry.MeshObject("Tapered ear or antenna",c.ears[i],Vector3.zero,Shared(type,3),roach?fur:EarFur());
                if(!roach){
                    // Dark eye and visible iris highlight integrated into the face.
                    var eye=Geometry.Ball("Bright dark eye",c.head,new Vector3(sign*(rabbit?.046f:.011f),rabbit?.025f:.006f,rabbit?.028f:.015f),Vector3.one*(rabbit?.015f:.0036f),palette.dark);
                    eye.GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
                }
            }
            if(!roach){
                // Subtle small nose at the end of the actual tapered muzzle.
                Geometry.Ball("Small dark nose",c.head,new Vector3(0,rabbit?-.017f:-.0055f,rabbit?.093f:.0368f),rabbit?new Vector3(.016f,.010f,.008f):new Vector3(.005f,.0035f,.0035f),palette.dark).GetComponent<Renderer>().shadowCastingMode=ShadowCastingMode.Off;
            }
            for(int i=0;i<c.feet.Length;i++){
                float sign=i%2==0?-1:1;
                float z=roach?.0045f-i/2*.009f:i<2?(rabbit?.080f:.020f):(rabbit?-.117f:-.038f);
                c.feet[i]=Geometry.Group("Articulated foot",obj.transform,new Vector3(sign*(roach?.0043f:rabbit?(i<2?.045f:.067f):.012f),roach?.005f:rabbit?(i<2?.11f:.13f):.016f,z)).transform;
                if(roach)c.feet[i].localScale=new Vector3(sign,1,1);
                Geometry.MeshObject("Curved limb",c.feet[i],Vector3.zero,Shared(type,!roach&&i>=2?5:2),fur);
            }
            if(roach)Geometry.MeshObject("Wing case central seam",obj.transform,Vector3.zero,Shared(type,4),palette.dark);
            if(!roach){
                c.tail=Geometry.Group("Tail",obj.transform,new Vector3(0,rabbit?.145f:.016f,rabbit?-.212f:-.047f)).transform;
                Geometry.MeshObject("Tail anatomy",c.tail,Vector3.zero,Shared(type,4),rabbit?palette.ivory:fur);
            }
            foreach(var renderer in obj.GetComponentsInChildren<Renderer>()){
                // A close mammal needs a real contact shadow; limit extra
                // shadow casters to torso/skull only, never microscopic bugs.
                renderer.shadowCastingMode=!roach&&(renderer.gameObject.name=="Shaped torso and haunch"||renderer.gameObject.name=="Muzzle and skull")?ShadowCastingMode.On:ShadowCastingMode.Off;
            }
            obj.SetActive(false);return c;
        }
        public static bool AllowedCitySurface(Species type,float x,float z)
        {
            if(RealmEarthCapitalLayout.OnRoad(x,z)||Mathf.Abs(z)<RealmEarthCapitalLayout.RiverHalf)return false;
            foreach(var plot in RealmEarthCapitalLayout.Plots){
                if(!plot.Contains(x,z))continue;
                if(plot.Kind=="garden")return true;
                if(type==Species.Rabbit)continue;
                // Small settlement animals stay at quiet plot edges rather
                // than open ceremonial squares, busy roads and building interiors.
                if(plot.Kind=="residential"||plot.Kind=="stall"){
                    float edge=Mathf.Min(plot.Width*.5f-Mathf.Abs(x-plot.X),plot.Depth*.5f-Mathf.Abs(z-plot.Z));
                    if(edge<=2.5f)return true;
                }
            }
            return false;
        }
        bool CitySurface(Species species,Vector3 position)=>game.Area!=DemoArea.EarthCapital||AllowedCitySurface(species,position.x-RealmEarthCapitalLayout.WorldOriginX,position.z);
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
            float scale=c.type==Species.Rabbit?.105f:c.type==Species.Mouse?.018f:.007f;
            for(int j=0;j<9;j++){
                float a=R(0,6.283f),radius=biome==Habitat.Cavern?R(2.4f,5.2f):R(5.2f,11.8f);
                Vector3 p=hero+new Vector3(Mathf.Sin(a)*radius,0,Mathf.Cos(a)*radius);
                if(!CitySurface(c.type,p)||!Ground(p,hero.y-.1f,biome==Habitat.Cavern?.50f:1.45f,out var floor)
                  ||Physics.CheckSphere(floor+Vector3.up*(scale+.06f),scale,~0,QueryTriggerInteraction.Ignore)
                  ||!Clear(new Vector3(hero.x,hero.y-.1f,hero.z),floor,scale))continue;
                c.actual=floor;c.obj.transform.position=floor;c.flattenedUntil=0;c.heading=R(0,360);c.visualHeading=c.heading;c.obj.transform.rotation=Quaternion.Euler(0,c.heading,0);c.gait=c.phase;c.walkBlend=0;c.moving=false;c.nextDecision=Time.time+R(1,4);c.fleeUntil=0;c.placed=true;c.obj.transform.localScale=Vector3.one;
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
                    float size=c.type==Species.Rabbit?.105f:c.type==Species.Mouse?.018f:.007f;
                    for(int j=0;j<5;j++){
                        float angle=c.heading+(fleeing?FleeOffset(j):(j==0?0:j%2==1?j*38:-j*38));
                        Vector3 target=c.actual+Quaternion.Euler(0,angle,0)*Vector3.forward*speed*stepDt;
                        if(CitySurface(c.type,target)&&Ground(target,c.actual.y,.22f,out var floor)&&(!fleeing||SafeEscapeStep(c.actual,floor,hero))&&Clear(c.actual,floor,size)){
                            c.actual=floor;c.visualHeading=angle;
                            stepped=true;break;
                        }
                    }
                    c.moving=stepped;
                }else if(step)c.moving=false;
                moving=c.moving;
                // Integrate a bounded continuous phase, not absolute time
                // multiplied by a state-dependent rate (which snapped poses).
                c.walkBlend=Mathf.Lerp(c.walkBlend,moving?1f:0f,dt*10f);
                float rate=c.type==Species.Rabbit?(fleeing?13f:6f):c.type==Species.Mouse?(fleeing?26f:15f):(fleeing?35f:19f);
                c.gait=(c.gait+dt*rate*c.walkBlend)%(2*Mathf.PI);
                float gait=c.gait;
                c.obj.transform.rotation=Quaternion.RotateTowards(c.obj.transform.rotation,Quaternion.Euler(0,c.visualHeading,0),dt*540);
                float hop=c.type==Species.Rabbit?(.5f-.5f*Mathf.Cos(gait))*(fleeing?.072f:.025f)*c.walkBlend:0;
                var aimed=c.actual+Vector3.up*hop;
                c.obj.transform.position=Vector3.MoveTowards(c.obj.transform.position,aimed,dt*(speed*1.35f+.5f));
                for(int j=0;j<c.feet.Length;j++){
                    float phase=c.type==Species.Rabbit?(j<2?0:1.55f):((j%2+j/2)%2)*Mathf.PI;
                    float wave=Mathf.Sin(gait+phase)*c.walkBlend;
                    c.feet[j].localRotation=c.type==Species.Roach?Quaternion.Euler(wave*5,(j%2==0?-1:1)*wave*(fleeing?26:15),0):
                        Quaternion.Euler(wave*(c.type==Species.Rabbit?(fleeing?15:7):(fleeing?24:12)),0,0);
                }
                c.head.localRotation=Quaternion.Euler(-5*c.walkBlend+(1-c.walkBlend)*Mathf.Sin(now*2+c.phase)*6,(1-c.walkBlend)*Mathf.Sin(now*.8f+c.phase)*20,0);
                if(c.tail)c.tail.localRotation=Quaternion.Euler(0,Mathf.Sin(gait)*15*c.walkBlend,0);
                for(int j=0;j<2;j++)c.ears[j].localRotation=Quaternion.Euler((fleeing?-15*c.walkBlend:0)+Mathf.Sin(now*3+j+c.phase)*7,0,c.type==Species.Roach?0:(j==0?8:-8));
                VisibleCount++;
            }
        }
        public void Dispose()
        {
            if(root){root.SetActive(false);Object.Destroy(root);}
            foreach(var m in owned)if(m)Object.Destroy(m);owned.Clear();foreach(var mat in coats)if(mat)Object.Destroy(mat);if(earFur)Object.Destroy(earFur);
        }
    }
}
