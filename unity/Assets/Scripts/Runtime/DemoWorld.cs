using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace SealUnity
{
    // One playable original village and a small enclosed ruin, not a game port.
    public sealed class DemoWorld
    {
        readonly DemoPalette p;
        public GameObject Town { get; private set; }
        public GameObject Ruins { get; private set; }
        public GameObject Forest {get;private set;}
        public GameObject Vault {get;private set;}
        public GameObject[] Capitals {get;}=new GameObject[4];
        public GameObject[] Regions {get;}=new GameObject[5];
        public GameObject[] RealmDungeons {get;}=new GameObject[4];
        public GameObject[] MinorTowns {get;}=new GameObject[8];
        public Light Sun {get;private set;}
        public static readonly Vector3 TownSpawn = new Vector3(0,0.12f,-12.5f);
        public static readonly Vector3 RuinSpawn = new Vector3(100,0.12f,-8.5f);
        public static readonly Vector3 ForestSpawn = new Vector3(200,.12f,-15.5f);
        public static readonly Vector3 VaultSpawn = new Vector3(300,.12f,-13.5f);

        public DemoWorld(DemoPalette palette) { p=palette; }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        public static float Height(float x,float z)
        {
            float road=Mathf.SmoothStep(0,1,Mathf.InverseLerp(2.4f,11,Mathf.Abs(x)));
            float townMask=Mathf.SmoothStep(0,1,Mathf.InverseLerp(7,19,Mathf.Sqrt(x*x+(z+2)*(z+2))));
            return Mathf.Max(-.12f, .8f + Mathf.Sin(x*.15f+z*.067f)*.65f + Mathf.Cos(z*.13f-x*.035f)*.6f)*road*townMask;
        }
        public void Build(Transform parent)
        {
            Town=Geometry.Group("River Harbour | 3D village",parent,Vector3.zero);
            Ruins=Geometry.Group("Moonstone ruin | 3D dungeon",parent,V(100,0,0));
            BuildTown(Town.transform);
            BuildRuins(Ruins.transform);
            Forest=Geometry.Group("Birch frontier",parent,V(200,0,0));
            Vault=Geometry.Group("Amber sanctum",parent,V(300,0,0));
            ImperialFrontier.Forest(Forest.transform,p);ImperialFrontier.Vault(Vault.transform,p);
            ImperialFrontier.TownExit(Town.transform,p);
            for(int i=0;i<4;i++){
                var k=(Kingdom)i;float x=(i-1.5f)*6;
                CapitalGate(Town.transform,V(x,Height(x,-24),-24),k,DemoInteraction.ToCapital,RealmRules.Capital(k));
            }
            Ruins.SetActive(false);Forest.SetActive(false);Vault.SetActive(false);
        }
        public void SetTactical(bool tactical)
        {
            foreach(var renderer in Ruins.GetComponentsInChildren<Renderer>(true))
                if(renderer.gameObject.name=="Roof"||renderer.gameObject.name=="Rounded imperial crypt vault")renderer.enabled=!tactical;

        }
        public void EnsureCapital(Kingdom k)
        {
            if(Capitals[(int)k])return;
            var parent=Town.transform.parent;
                int i=(int)k;var capital=Geometry.Group(RealmRules.Capital(k),parent,V(400+i*100,0,0));Capitals[i]=capital;
                RealmWorldArt.Build(capital.transform,p,i);
                Recruiter(capital.transform,V(2.4f,0,2.0f),k);
                BuildTemple(capital.transform,V(1.8f,0,-23),k);
                if(k==Kingdom.Earth)for(int faction=1;faction<=3;faction++){
                    var n=Geometry.Group("Senate emissary",capital.transform,V(-2.2f,0,-12+faction*3.5f));
                    Geometry.Ball("Seal of political party",n.transform,V(0,1.2f,0),V(.53f,.53f,.25f),p.imperialGold);
                    var name=faction==1?"Мир с Кроном":faction==2?"Война до конца":"Вернуть Императора";
                    var factionMarker=DemoInteractable.Bind(n,DemoInteraction.SenateChoice,name,V(0,1,0),V(1.4f,2,1.4f));factionMarker.senateParty=(SenateParty)faction;
                }
                var dungeon=CapitalGate(capital.transform,V(-2.3f,0,8),k,DemoInteraction.ToRealmDungeon,RealmLore.Dungeon(k));
                var region=CapitalGate(capital.transform,V(2.3f,0,8),k,DemoInteraction.ToRegion,RealmLore.Region(i+1));
                region.GetComponent<DemoInteractable>().regionIndex=i+1;
                var crossroads=CapitalGate(capital.transform,V(-2.3f,0,16),k,DemoInteraction.ToRegion,RealmLore.Region(0));
                crossroads.GetComponent<DemoInteractable>().regionIndex=0;
                var exit=CapitalGate(capital.transform,V(0,0,16),k,DemoInteraction.ToTown,"Путь в Речную Гавань");
                if(k==Kingdom.Water){
                    var air=Geometry.Group("Воздушный источник",capital.transform,V(2.3f,0,-8));
                    Geometry.Ball("Breathing bubble",air.transform,V(0,1.15f,0),V(.7f,.7f,.7f),p.glow);
                    DemoInteractable.Bind(air,DemoInteraction.AirPocket,"Источник воздуха",V(0,1,0),V(1.6f,2,1.6f));
                    var air2=Geometry.Group("Воздушный источник у ворот",capital.transform,V(2.3f,0,14));
                    Geometry.Ball("Breathing bubble",air2.transform,V(0,1.15f,0),V(.7f,.7f,.7f),p.glow);
                    DemoInteractable.Bind(air2,DemoInteraction.AirPocket,"Источник воздуха",V(0,1,0),V(1.6f,2,1.6f));
                }
                if(k==Kingdom.Sky){
                    for(int j=0;j<3;j++){
                        var m=Geometry.Group("Wing merchant",capital.transform,V(-2.2f,0,-4+j*4));
                        Geometry.MeshObject("Gilded stand",m.transform,Vector3.zero,Geometry.Lathe("Shop pedestal",new[]{new Vector2(.48f,0),new Vector2(.33f,.2f),new Vector2(.25f,.9f),new Vector2(.49f,1.05f)},24),p.ivory);
                        RealmWings.Create(m.transform,p,j==2);
                        WingKind kind=(WingKind)(j+1);
                        var it=DemoInteractable.Bind(m,DemoInteraction.WingMerchant,RealmRules.WingName(kind)+" крылья · "+RealmRules.WingPrice(kind)+" монет",V(0,1,0),V(1.6f,2.1f,1.6f));it.offeredWing=kind;
                    }
                }
            capital.SetActive(false);
        }
        public void EnsureRegion(int i)
        {
            if(i<0||i>4)throw new System.ArgumentOutOfRangeException(nameof(i));if(Regions[i])return;
            var region=Geometry.Group(RealmLore.Region(i),Town.transform.parent,V(800+i*100,0,0));Regions[i]=region;
            RealmRegionArt.Build(region.transform,p,i);
            if(i==0){
                for(int j=0;j<4;j++){
                    var k=(Kingdom)j;float x=j<2?-2.25f:2.25f;float z=-4+(j%2)*6;
                    Recruiter(region.transform,V(x,0,z),k);
                    CapitalGate(region.transform,V((j-1.5f)*4.8f,0,16),k,DemoInteraction.ToCapital,RealmRules.Capital(k));
                }
            }else{
                var k=(Kingdom)(i-1);
                CapitalGate(region.transform,V(0,0,-16),k,DemoInteraction.ToCapital,RealmRules.Capital(k));
                var clue=Geometry.Group("Witness evidence",region.transform,V(0,0,15));
                Geometry.MeshObject("Carved witness lectern",clue.transform,Vector3.zero,Geometry.Lathe("Evidence pedestal",new[]{new Vector2(.48f,0),new Vector2(.35f,.2f),new Vector2(.22f,.45f),new Vector2(.31f,1.08f),new Vector2(.52f,1.21f)},28),p.wall);
                ImperialFrontier.Crystal(clue.transform,V(0,1.21f,0),.55f,p);
                var item=DemoInteractable.Bind(clue,DemoInteraction.Evidence,RealmLore.FieldMission(k),V(0,1,0),V(1.6f,2,1.6f));item.targetRealm=k;
                for(int j=0;j<2;j++){
                    int town=(i-1)*2+j;var way=CapitalGate(region.transform,V(j==0?-2.3f:2.3f,0,7),k,DemoInteraction.ToMinorTown,"Дорога: "+RealmTowns.Names[town]);
                    way.GetComponent<DemoInteractable>().townIndex=town;
                }
                if(k==Kingdom.Water)for(int j=0;j<4;j++)AirStation(region.transform,V(2.5f,0,-12+j*8));
            }
            region.SetActive(false);
        }
        public void EnsureRealmDungeon(Kingdom k)
        {
            if(RealmDungeons[(int)k])return;
            var root=Geometry.Group(RealmLore.Dungeon(k),Town.transform.parent,V(1300+(int)k*100,0,0));RealmDungeons[(int)k]=root;
            RealmDungeonArt.Build(root.transform,p,k);
            CapitalGate(root.transform,V(0,0,-16),k,DemoInteraction.ToCapital,"Вернуться: "+RealmRules.Capital(k));
            var relic=Geometry.Group("Fragment reliquary",root.transform,V(0,0,15.2f));
            Geometry.MeshObject("Four-realms seal altar",relic.transform,Vector3.zero,Geometry.Lathe("Sculpted seal base",new[]{new Vector2(.74f,0),new Vector2(.56f,.2f),new Vector2(.33f,.4f),new Vector2(.34f,.85f),new Vector2(.65f,1.05f)},32),p.imperialGold);
            GameObject gem=ImperialFrontier.Crystal(relic.transform,V(0,1.05f,0),.65f,p);
            var item=DemoInteractable.Bind(relic,DemoInteraction.RealmRelic,"Фрагмент Печати Четырёх",V(0,1,0),V(1.6f,2,1.6f));item.targetRealm=k;item.loot=gem;
            if(k==Kingdom.Water)for(int j=0;j<5;j++)AirStation(root.transform,V(2.6f,0,-12+j*6.5f));
            root.SetActive(false);
        }
        public void EnsureMinorTown(int index)
        {
            if(MinorTowns[index])return;var kingdom=RealmTowns.Realm(index);
            var root=Geometry.Group(RealmTowns.Names[index],Town.transform.parent,V(1700+index*100,0,0));MinorTowns[index]=root;
            MinorTownArt.Build(root.transform,p,index);
            var back=CapitalGate(root.transform,V(0,0,-17.5f),kingdom,DemoInteraction.ToRegion,"Дорога: "+RealmLore.Region((int)kingdom+1));
            back.GetComponent<DemoInteractable>().regionIndex=(int)kingdom+1;
            var next=CapitalGate(root.transform,V(0,0,17),kingdom,DemoInteraction.ToMinorTown,"Дорога: "+RealmTowns.Names[index^1]);
            next.GetComponent<DemoInteractable>().townIndex=index^1;
            for(int i=0;i<RealmTowns.Population(index);i++){
                var resident=RealmTowns.Resident(index,i);int side=i%2==0?-1:1;
                var n=Geometry.Group(resident.Name,root.transform,V(side*2.25f,0,-10+(i/2)*6));
                var rig=Geometry.Group("Resident rig",n.transform,Vector3.zero).transform;
                ImperialArt.Coat(rig,p,kingdom==Kingdom.Underground||i%3==0);
                ImperialArt.UniformDetails(rig,p,false);Geometry.Scan("Resident face",p.headPrefab,rig,V(0,1.51f,0),.37f,p.skin);
                Geometry.Ball("Resident hair",rig,V(0,1.82f,.04f),V(.28f,.22f,.28f),p.dark);
                if(kingdom==Kingdom.Sky)RealmWings.Create(rig,p,i==0);
                var idle=n.AddComponent<GuideIdle>();idle.rig=rig;
                foreach(int limb in new[]{-1,1}){
                    Geometry.Ball("Leg",rig,V(limb*.15f,.45f,0),V(.20f,.75f,.23f),p.leather);
                    Geometry.Ball("Boot",rig,V(limb*.15f,.11f,-.04f),V(.22f,.22f,.35f),p.dark);
                    var arm=Geometry.Group("Shoulder",rig,V(limb*.33f,1.39f,0)).transform;ImperialArt.Sleeve(arm,p,false);
                    Geometry.Ball("Hand",arm,V(0,-.58f,0),V(.14f,.19f,.15f),p.skin);
                    if(limb<0)idle.left=arm;else idle.right=arm;
                }
                var item=DemoInteractable.Bind(n,DemoInteraction.TownErrand,resident.Name+" · "+resident.Role,V(0,1,0),V(.95f,2.1f,1.05f));
                item.townIndex=index;item.npcIndex=i;
                var collider=n.AddComponent<CapsuleCollider>();collider.radius=.3f;collider.center=V(0,.9f,0);collider.height=1.8f;
            }
            if(kingdom==Kingdom.Water){AirStation(root.transform,V(2.3f,0,-14));AirStation(root.transform,V(-2.3f,0,14));}
            root.SetActive(false);
        }
        void BuildTemple(Transform root,Vector3 at,Kingdom kingdom)
        {
            var n=Geometry.Group("Храм возрождения",root,at);
            Geometry.MeshObject("Carved sacred pedestal",n.transform,Vector3.zero,Geometry.Lathe("Temple shrine",new[]{new Vector2(.9f,0),new Vector2(.72f,.24f),new Vector2(.4f,.55f),new Vector2(.4f,1.1f),new Vector2(.8f,1.3f)},36),p.ivory);
            ImperialFrontier.Crystal(n.transform,V(0,1.3f,0),.75f,p);
            DemoInteractable.Bind(n,DemoInteraction.Temple,"Храм царства · восстановление",V(0,1,0),V(2,2.4f,2));
        }
        void AirStation(Transform root,Vector3 at)
        {
            var n=Geometry.Group("Breathing sanctuary",root,at);
            Geometry.MeshObject("Air stand",n.transform,Vector3.zero,Geometry.Lathe("Air fountain",new[]{new Vector2(.39f,0),new Vector2(.28f,.22f),new Vector2(.18f,.72f),new Vector2(.32f,.92f)},20),p.ivory);
            Geometry.Ball("Glowing air pearl",n.transform,V(0,1.21f,0),V(.50f,.53f,.50f),p.glow);
            DemoInteractable.Bind(n,DemoInteraction.AirPocket,"Источник воздуха",V(0,1,0),V(1.6f,2,1.6f));
        }
        void Recruiter(Transform root,Vector3 at,Kingdom kingdom)
        {
            var n=Geometry.Group("Realm recruiter",root,at);var rig=Geometry.Group("Recruiter's body",n.transform,Vector3.zero).transform;
            ImperialArt.Coat(rig,p,kingdom==Kingdom.Underground);
            ImperialArt.UniformDetails(rig,p,kingdom==Kingdom.Underground);
            var head=Geometry.Scan("Officer face",p.headPrefab,rig,V(0,1.51f,0),.37f,p.skin);
            Geometry.Ball("Officer hair",rig,V(0,1.81f,.04f),V(.29f,.22f,.28f),p.dark);
            var idle=n.AddComponent<GuideIdle>();idle.rig=rig;idle.head=head.transform;
            foreach(int side in new[]{-1,1}){
                Geometry.Ball("Officer leg",rig,V(side*.15f,.45f,0),V(.20f,.77f,.23f),p.leather);
                Geometry.Ball("Riding boot",rig,V(side*.15f,.11f,-.05f),V(.23f,.22f,.36f),p.dark);
                var arm=Geometry.Group("Officer arm",rig,V(side*.33f,1.39f,0)).transform;
                ImperialArt.Sleeve(arm,p,kingdom==Kingdom.Underground);Geometry.Ball("Hand",arm,V(0,-.58f,0),V(.14f,.19f,.15f),p.skin);
                if(side<0)idle.left=arm;else idle.right=arm;
            }
            if(kingdom==Kingdom.Sky)RealmWings.Create(rig,p,false);
            var item=DemoInteractable.Bind(n,DemoInteraction.Recruit,RealmLore.Recruiter(kingdom)+" · "+RealmLore.RecruiterRank(kingdom),V(0,1,0),V(.9f,2.1f,.8f));item.targetRealm=kingdom;
            var col=n.AddComponent<CapsuleCollider>();col.radius=.30f;col.center=V(0,.9f,0);col.height=1.8f;
        }
        GameObject CapitalGate(Transform root,Vector3 at,Kingdom kingdom,DemoInteraction action,string caption)
        {
            var n=Geometry.Group("Realm travel · "+caption,root,at);
            Geometry.MeshObject("Portal sculpted pedestal",n.transform,Vector3.zero,Geometry.Lathe("Waystone",new[]{new Vector2(.75f,0),new Vector2(.61f,.22f),new Vector2(.35f,.48f),new Vector2(.28f,1.46f),new Vector2(.53f,1.64f)},32),p.ivory);
            var gem=ImperialFrontier.Crystal(n.transform,V(0,1.64f,0),.78f,p);
            var item=DemoInteractable.Bind(n,action,caption,V(0,1,0),V(1.9f,2.2f,1.9f));item.targetRealm=kingdom;return n;
        }
        void BuildTown(Transform root)
        {
            Geometry.MeshObject("Photographic ground",root,Vector3.zero,Geometry.Terrain(70,62,81,73,Height,.42f),p.forest,true);
            var road=Geometry.Box("Cobblestone avenue",root,V(0,.035f,-2),V(4.8f,.07f,38),p.cobble);
            // Floor transition remains on the actual terrain; perimeter collision
            // prevents falling beyond the authored demo.
            Boundary(root,V(-35,2.4f,0),V(.7f,4.8f,62));Boundary(root,V(35,2.4f,0),V(.7f,4.8f,62));
            Boundary(root,V(0,2.4f,-31),V(70,4.8f,.7f));Boundary(root,V(0,2.4f,31),V(70,4.8f,.7f));
            // Welcoming market and timber/stone silhouettes on both sides.
            ImperialArt.Mansion(root,V(-7,0,-6),false,p);ImperialArt.Mansion(root,V(7,0,-6),true,p);
            ImperialArt.Mansion(root,V(-11,0,5),true,p);ImperialArt.Mansion(root,V(10,0,7),false,p);
            ImperialArt.Belfry(root,V(-7,0,23),p);ImperialArt.Belfry(root,V(8,0,24),p);
            foreach(float z in new[]{-10f,2f,11f})foreach(int side in new[]{-1,1})ImperialArt.LanternPost(root,V(side*3.0f,Height(side*3.0f,z),z),p);
            Bridge(root,V(0,0,16));
            Market(root,V(-5,0,.4f));
            DistantArch(root,V(0,0,22));
            var portal=Geometry.Group("Ancient threshold",root,V(0,0,22.0f));
            Geometry.Ball("Rune light",portal.transform,V(0,2.5f,.05f),V(.45f,.45f,.45f),p.glow);
            DemoInteractable.Bind(portal,DemoInteraction.ToRuins,"Войти в руины Лунного камня",V(0,1.1f,0),V(2.5f,2.5f,.65f));
            Guide(root,V(2.7f,0,1.0f));
            var rng=new System.Random(81423);
            var trees=new []{V(-18,0,-14),V(-20,0,-5),V(-21,0,12),V(-16,0,19),V(18,0,-15),V(21,0,-8),V(20,0,8),V(18,0,20),V(-13,0,24),V(12,0,25)};
            foreach(var at in trees){var loc=V(at.x,Height(at.x,at.z),at.z);Tree(root,loc,5.1f+(float)rng.NextDouble()*2f,rng);}
            for(int i=0;i<13;i++){
                float angle=i*Mathf.PI*2/13;
                float x=Mathf.Cos(angle)*29,z=Mathf.Sin(angle)*24;
                Geometry.Scan("Weathered boulder",p.rockPrefab,root,V(x,Height(x,z),z),1.2f+(float)rng.NextDouble()*1.6f,p.rockScan,true)
                    .transform.localRotation=Quaternion.Euler(0,(float)rng.NextDouble()*360,0);
            }
            foreach(var at in new[]{V(-4.3f,0,-13),V(4.5f,0,-12),V(-13,0,9),V(10,0,15),V(-6,0,19)}){
                var pos=V(at.x,Height(at.x,at.z),at.z);
                Geometry.Scan("Weathered tree stump",p.stumpPrefab,root,pos,.42f+(float)rng.NextDouble()*.32f,p.stumpScan,true);
            }
            // Ground vegetation is a single low-cost, alpha-cut batch.
            var gv=new List<Vector3>();var gu=new List<Vector2>();var gt=new List<int>();
            for(int i=0;i<180;i++){
                float x=(float)(rng.NextDouble()-.5)*60,z=(float)(rng.NextDouble()-.5)*54;
                if(Mathf.Abs(x)<3.2f||Mathf.Abs(x)<14&&z>-11&&z<11)continue;
                var at=V(x,Height(x,z)+.02f,z);float tall=.25f+(float)rng.NextDouble()*.37f;
                for(int card=0;card<2;card++){
                    var side=card==0?Vector3.right:Vector3.forward;side*=tall*.45f;
                    Geometry.Quad(gv,gu,gt,at-side,at-side+Vector3.up*tall,at+side+Vector3.up*tall,at+side,Vector2.one);
                }
            }
            Geometry.MeshObject("Ground plants",root,Vector3.zero,Geometry.Make("Batched understory",gv,gu,gt),p.leaf);
            // One coherent ridge mesh around the perimeter; smooth, layered hills.
            for(int i=0;i<7;i++){
                float theta=i*Mathf.PI*2/7;
                float seed=(float)rng.NextDouble()*5;
                var m=Geometry.Terrain(35,24,31,23,(x,z)=>{
                    float edge=Mathf.Max(0,1-Mathf.Sqrt(x*x/306.25f+z*z/144));
                    return Mathf.Pow(edge,.7f)*(6.0f+Mathf.Sin(x*.25f+seed)*2.8f+Mathf.Cos(z*.33f+x*.11f)*1.7f);
                },.15f);
                var hill=Geometry.MeshObject("Distant hills",root,V(Mathf.Cos(theta)*48,-1.8f,Mathf.Sin(theta)*43),m,p.wall);
                hill.transform.localRotation=Quaternion.Euler(0,theta*Mathf.Rad2Deg,0);
            }
            var sunlight=Geometry.Group("Golden late-afternoon sun",root,Vector3.zero);
            sunlight.transform.rotation=Quaternion.Euler(48,-28,0);
            Sun=sunlight.AddComponent<Light>();Sun.type=LightType.Directional;Sun.color=new Color(1,.91f,.80f);Sun.intensity=1.7f;
            Sun.shadows=LightShadows.Soft;Sun.shadowStrength=.88f;Sun.shadowBias=.045f;Sun.shadowNormalBias=.28f;
        }
        void Boundary(Transform root,Vector3 pos,Vector3 size)
        {
            var n=Geometry.Group("Boundary collider",root,pos);n.AddComponent<BoxCollider>().size=size;
        }
        void Tree(Transform root,Vector3 pos,float h,System.Random rng)
        {
            var t=Geometry.Group("Branching tree",root,pos).transform;
            var trunk=Geometry.MeshObject("Bark trunk",t,Vector3.zero,Geometry.Lathe("Trunk",new[]{new Vector2(.42f,0),new Vector2(.29f,.5f),new Vector2(.22f,h*.55f),new Vector2(.12f,h*.87f),new Vector2(.02f,h)},12),p.bark);
            var col=t.gameObject.AddComponent<CapsuleCollider>();col.radius=.36f;col.height=h*.68f;col.center=V(0,h*.34f,0);
            // Original alpha-cut botanical atlas on crossed, curved-branch
            // sprigs; one indexed mesh per tree rather than opaque green balls.
            var leaves=new List<Vector3>();var uv=new List<Vector2>();var triangles=new List<int>();
            for(int i=0;i<10;i++){
                float a=i*2.399f;float y=h*(.60f+.34f*(i%3)/2f);
                var radial=h*.21f;Vector3 tip=V(Mathf.Cos(a)*radial,y,Mathf.Sin(a)*radial);
                var branch=Geometry.Cylinder("Bark branch",t,(tip+V(0,h*.47f,0))*.5f,.085f,(tip-V(0,h*.47f,0)).magnitude,p.bark);
                branch.transform.localRotation=Quaternion.FromToRotation(Vector3.up,tip-V(0,h*.47f,0));
                for(int card=0;card<11;card++){
                    float angle=(float)rng.NextDouble()*Mathf.PI*2;
                    var offset=V((float)(rng.NextDouble()-.5)*h*.38f,(float)(rng.NextDouble()-.5)*h*.25f,(float)(rng.NextDouble()-.5)*h*.38f);
                    var center=tip+offset;
                    var dir=V(Mathf.Cos(angle),.10f+(float)rng.NextDouble()*.48f,Mathf.Sin(angle)).normalized;
                    var side=Vector3.Cross(dir,Vector3.up).normalized;
                    var len=h*(.25f+(float)rng.NextDouble()*.15f);var width=len*.77f;
                    Geometry.Quad(leaves,uv,triangles,center-dir*len*.5f-side*width*.5f,center-dir*len*.5f+side*width*.5f,center+dir*len*.5f+side*width*.5f,center+dir*len*.5f-side*width*.5f,Vector2.one);
                }
            }
            Geometry.MeshObject("Detailed leaf sprigs",t,Vector3.zero,Geometry.Make("Original cutout canopy",leaves,uv,triangles),p.leaf);
        }
        void Bridge(Transform root,Vector3 center)
        {
            // Short dry-gully bridge, all surfaces physical (no water crossing logic).
            var n=Geometry.Group("Stone bridge",root,center).transform;
            Geometry.Box("Bridge slab",n,V(0,.19f,0),V(4.7f,.28f,4.8f),p.cobble,true);
            foreach(int side in new[]{-1,1}){
                Geometry.Box("Stone parapet",n,V(side*2.14f,.57f,0),V(.29f,.78f,4.9f),p.wall,true);
                for(int i=0;i<4;i++)Geometry.Box("Parapet pier",n,V(side*2.14f,.73f,-1.9f+i*1.25f),V(.48f,1.08f,.5f),p.wall);
                Geometry.Box("Coping",n,V(side*2.14f,1.01f,0),V(.44f,.14f,5.0f),p.cobble);
            }
        }
        void Market(Transform root,Vector3 at)
        {
            var m=Geometry.Group("Covered market",root,at).transform;
            Geometry.Box("Counter",m,V(0,.59f,0),V(2.8f,1.18f,.75f),p.oak,true);
            Geometry.Box("Counter top",m,V(0,1.21f,0),V(3.0f,.12f,.9f),p.oak);
            foreach(float x in new[]{-1.37f,1.37f}) foreach(float z in new[]{-.47f,.47f})
                Geometry.Box("Awning post",m,V(x,1.65f,z),V(.12f,3.3f,.12f),p.oak);
            Geometry.Box("Woven canopy",m,V(0,3.22f,0),V(3.4f,.12f,1.55f),p.cloth,false,V(0,0,6));
            for(int i=0;i<4;i++){
                var jar=Geometry.MeshObject("Glazed jar",m,V(-1.0f+i*.64f,1.28f,0),Geometry.Lathe("Jar",new[]{new Vector2(.11f,0),new Vector2(.19f,.10f),new Vector2(.17f,.30f),new Vector2(.08f,.43f),new Vector2(.13f,.47f)},20),i%2==0?p.pale:p.brass);
            }
            Geometry.Scan("Wine cask",p.barrelPrefab,m,V(-1.8f,0,0),1.0f,p.barrelScan,true);
            Geometry.Scan("Wooden crate",p.cratePrefab,m,V(1.8f,0,0),.73f,p.crateScan,true);
        }
        void DistantArch(Transform root,Vector3 pos)
        {
            var n=Geometry.Group("Ruined stone arch",root,pos).transform;
            foreach(int side in new[]{-1,1}){
                Geometry.Box("Arch pillar",n,V(side*1.72f,1.66f,0),V(.63f,3.32f,.92f),p.wall,true);
                Geometry.Box("Carved base",n,V(side*1.72f,.13f,0),V(.86f,.26f,1.08f),p.wall);
                Geometry.Box("Capital",n,V(side*1.72f,3.22f,0),V(.83f,.26f,1.04f),p.brass);
            }
            for(int i=0;i<13;i++){
                float a=Mathf.PI*i/12;
                Geometry.Box("Voussoir",n,V(Mathf.Cos(a)*1.72f,3.18f+Mathf.Sin(a)*1.55f,0),V(.54f,.56f,.90f),p.wall,false,V(0,0,a*Mathf.Rad2Deg-90));
            }
            // Real CC0 sculptured stone sentinels.
            foreach(int side in new[]{-1,1})Geometry.Scan("Carved sentinel",p.statuePrefab,n,V(side*3.0f,0,.4f),2.6f,p.statueScan);
        }
        void Guide(Transform root,Vector3 pos)
        {
            var n=Geometry.Group("Arina | guide",root,pos);
            var body=Geometry.Group("Humanoid rig",n.transform,Vector3.zero).transform;
            ImperialArt.Coat(body,p,false);
            var head=Geometry.Scan("Anatomical CC0 head",p.headPrefab,body,V(0,1.51f,0),.37f,p.skin);
            Geometry.Ball("Swept dark hair",body,V(0,1.79f,.045f),V(.29f,.22f,.27f),p.dark);
            Geometry.Ball("Braided hair bun",body,V(0,1.73f,.17f),V(.18f,.19f,.17f),p.dark);
            Geometry.Ball("Embroidered shawl",body,V(0,1.42f,0),V(.66f,.19f,.37f),p.imperialRed);
            ImperialArt.UniformDetails(body,p,false);
            var npc=n.AddComponent<GuideIdle>();npc.rig=body;npc.head=head.transform;
            foreach(int side in new[]{-1,1}){
                var x=side*.15f;
                Geometry.Ball("Tailored trousers",body,V(x,.45f,0),V(.18f,.79f,.21f),p.uniformBlue);
                Geometry.Ball("Leather boot",body,V(x,.12f,-.055f),V(.21f,.24f,.34f),p.leather);
                var arm=Geometry.Group("Guide arm pivot",body,V(side*.33f,1.39f,0)).transform;
                ImperialArt.Sleeve(arm,p,false);
                Geometry.Ball("Hand",arm,V(0,-.58f,0),V(.13f,.19f,.15f),p.skin);
                if(side<0)npc.left=arm;else npc.right=arm;
            }
            DemoInteractable.Bind(n,DemoInteraction.Guide,"Арина · поговорить",V(0,1,0),V(.80f,2.1f,.70f));
            var col=n.AddComponent<CapsuleCollider>();col.center=V(0,.88f,0);col.height=1.76f;col.radius=.31f;
        }
        void BuildRuins(Transform root)
        {
            Geometry.MeshObject("Stone floor",root,Vector3.zero,Geometry.Terrain(16,24,17,25,(x,z)=>0f,.70f),p.cobble,true);
            Geometry.Box("Roof",root,V(0,4.45f,0),V(16,.40f,24),p.wall,true);
            foreach(float x in new[]{-8.0f,8.0f}) Geometry.Box("Long masonry wall",root,V(x,2.12f,0),V(.8f,4.25f,24),p.wall,true);
            foreach(float z in new[]{-12f,12f}) Geometry.Box("End wall",root,V(0,2.12f,z),V(16,4.25f,.8f),p.wall,true);
            // Three separated arch ribs and reinforced pillars.
            for(int row=0;row<3;row++){
                float z=-5.6f+row*5.2f;
                foreach(int side in new[]{-1,1}){
                    var n=Geometry.Group("Column",root,V(side*4.8f,0,z)).transform;
                    Geometry.Box("Plinth",n,V(0,.15f,0),V(.88f,.30f,.88f),p.wall,true);
                    Geometry.MeshObject("Stone column",n,Vector3.zero,Geometry.Lathe("Column",new[]{new Vector2(.47f,0),new Vector2(.40f,.35f),new Vector2(.29f,.48f),new Vector2(.30f,3.82f),new Vector2(.49f,4.0f),new Vector2(.52f,4.18f)},20),p.wall);
                    Geometry.Box("Capital",n,V(0,4.05f,0),V(.94f,.19f,.94f),p.brass);
                }
                var vault=Geometry.MeshObject("Rounded imperial crypt vault",root,V(0,2.1f,z),ImperialArt.ArchTrim(2.15f,.18f,.65f),p.wall);
                vault.transform.localScale=V(2.23f,1,1);
            }
            for(int i=0;i<6;i++){
                float z=-9.2f+i*3.6f; Lantern(root,V(i%2==0?-7.46f:7.46f,2.14f,z),i%2==0?90:-90);
            }
            // Real carved chest with independent back hinge and visible treasure.
            var chest=Geometry.Group("Moonstone chest",root,V(0,0,8.1f));
            var chestBody=chest.AddComponent<BoxCollider>();chestBody.center=V(0,.37f,0);chestBody.size=V(1.12f,.74f,.75f);
            Geometry.Box("Oak chest floor",chest.transform,V(0,.08f,0),V(1.12f,.16f,.74f),p.oak);
            foreach(float x in new[]{-.51f,.51f})Geometry.Box("Oak side",chest.transform,V(x,.39f,0),V(.11f,.61f,.74f),p.oak);
            foreach(float z in new[]{-.33f,.33f})Geometry.Box("Oak front/back",chest.transform,V(0,.39f,z),V(1.04f,.61f,.11f),p.oak);
            Geometry.Box("Velvet lining",chest.transform,V(0,.17f,0),V(.87f,.035f,.52f),p.cloth);
            foreach(float x in new[]{-.49f,.49f})Geometry.Box("Iron side strap",chest.transform,V(x,.43f,0),V(.12f,.76f,.77f),p.brass);
            var lid=Geometry.Group("Hinged curved lid",chest.transform,V(0,.72f,.36f));
            // Curved profile transverse to hinge, approximated with short planks.
            for(int i=0;i<9;i++){
                float a=Mathf.PI*i/8f;
                Geometry.Box("Curved lid plank",lid.transform,V(0,Mathf.Sin(a)*.25f,-.36f+Mathf.Cos(a)*.36f),V(1.14f,.085f,.155f),p.oak,false,V(a*Mathf.Rad2Deg-90,0,0));
            }
            Geometry.Box("Lock",chest.transform,V(0,.56f,-.40f),V(.20f,.19f,.06f),p.brass);
            var loot=Geometry.Ball("Rune seal",chest.transform,V(0,.26f,0),V(.30f,.13f,.30f),p.glow);
            var interaction=DemoInteractable.Bind(chest,DemoInteraction.Chest,"Реликварий · открыть",V(0,.50f,0),V(1.42f,1.18f,1.04f));
            interaction.lid=lid.transform;interaction.loot=loot;
            // Return marker stands in front of an actual stone portal geometry.
            var exit=Geometry.Group("Return portal",root,V(0,0,-10.65f));
            for(int i=-1;i<=1;i++)Geometry.Box("Return seal",exit.transform,V(i*.50f,1.60f,-.05f),V(.36f,.42f,.10f),p.glow);
            DemoInteractable.Bind(exit,DemoInteraction.ToTown,"Вернуться в Речную Гавань",V(0,1.0f,.11f),V(2.5f,2.0f,.55f));
            var altar=Geometry.Group("Ancient altar",root,V(-4,0,7.8f)).transform;
            Geometry.MeshObject("Carved pedestal",altar,Vector3.zero,Geometry.Lathe("Altar",new[]{new Vector2(.84f,0),new Vector2(.68f,.18f),new Vector2(.42f,.47f),new Vector2(.45f,.94f),new Vector2(.82f,1.12f)},24),p.wall);
            Geometry.Ball("Ritual stone",altar,V(0,1.35f,0),V(.64f,.30f,.52f),p.glow);
            DemoInteractable.Bind(altar.gameObject,DemoInteraction.Heal,"Алтарь · благословение",V(0,.8f,0),V(1.7f,1.6f,1.7f));
            var light=Geometry.Group("Lunar altar glow",altar,V(0,1.6f,0)).AddComponent<Light>();
            light.type=LightType.Point;light.color=new Color(.27f,.66f,1f);light.intensity=2.2f;light.range=5;
            // Small inset architectural details give the crypt scale and depth.
            for(int i=0;i<8;i++){
                float z=-9.5f+i*2.65f;
                foreach(int side in new[]{-1,1}){
                    Geometry.Box("Masonry wall plinth",root,V(side*7.42f,.19f,z),V(.35f,.38f,2.4f),p.wall);
                    Geometry.Box("Carved wall course",root,V(side*7.42f,3.65f,z),V(.36f,.25f,2.4f),p.wall);
                }
            }
            Geometry.Scan("Crypt sculpture",p.statuePrefab,root,V(4.7f,0,9.0f),2.2f,p.statueScan);
        }
        void Lantern(Transform root,Vector3 at,float yaw)
        {
            var n=Geometry.Group("Wall mounted lamp",root,at).transform;n.localRotation=Quaternion.Euler(0,yaw,0);
            Geometry.Box("Mounted back plate",n,V(0,0,-.17f),V(.30f,.45f,.09f),p.steel);
            Geometry.Box("Iron bracket",n,V(0,-.12f,.12f),V(.08f,.09f,.48f),p.steel);
            Geometry.Cylinder("Lamp base",n,V(0,-.13f,.29f),.15f,.10f,p.brass);
            Geometry.Cylinder("Glowing lantern",n,V(0,.06f,.29f),.12f,.34f,p.glow);
            Geometry.Cylinder("Lamp cap",n,V(0,.265f,.29f),.18f,.09f,p.steel);
            for(int i=0;i<6;i++){float a=i*Mathf.PI*2/6;Geometry.Cylinder("Cage",n,V(Mathf.Cos(a)*.145f,.065f,.29f+Mathf.Sin(a)*.145f),.018f,.41f,p.steel);}
            var light=Geometry.Group("Lantern light",n,V(0,.05f,.38f)).AddComponent<Light>();
            light.type=LightType.Point;light.color=new Color(1,.63f,.28f);light.intensity=2.8f;light.range=9.0f;
            light.shadows=LightShadows.None;light.gameObject.AddComponent<LanternFlicker>();
        }
    }

}
