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
        public GameObject[] RealmDungeonGates {get;}=new GameObject[4];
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
        // Private real staged gameplay; legacy builders remain unchanged.
        internal void BuildSkyGameplay(DemoBootstrap game,DemoPalette palette,Transform[] cities)
        {
            var claims=new[]{new RealmSkyNpcR2.ClaimSet(0),new RealmSkyNpcR2.ClaimSet(1),new RealmSkyNpcR2.ClaimSet(2)};
            Transform stagedRoot(int c){foreach(Transform child in cities[c])if(child.name.StartsWith("PRIVATE Sky0596 staged ",System.StringComparison.Ordinal))return child;throw new System.InvalidOperationException("Missing staged city");}
            Transform Claim(RealmSkyNpcR2.Row r,out Vector3 at){
                if(RealmSkyNpcR2PlacementAdapter.Resolve(stagedRoot(r.City),r.City,claims[r.City],r.Id,out var root,out at)!=RealmSkyNpcR2PlacementAdapter.Result.Staged)
                    throw new System.InvalidOperationException("Cannot claim staged NPC "+r.Id);
                return root;
            }
            DemoInteractable Marker(int city,string id,DemoInteraction action,string caption){
                var root=RealmSkyGameplayPlan.Place(cities[city],id,out var at);
                var n=Geometry.Group("Sky gameplay "+id,root,at);
                Geometry.Box("Action lectern",n.transform,V(0,.40f,0),V(.40f,.80f,.40f),p.ivory);
                Geometry.Ball("Action light",n.transform,V(0,.90f,0),V(.30f,.30f,.30f),p.imperialGold);
                return DemoInteractable.Bind(n,action,caption,V(0,.8f,0),V(.85f,1.8f,.85f));
            }
            foreach(var r in RealmSkyNpcR2.Rows){
                if(r.Id=="sky_zarya"||r.Id=="sky_lyra"||r.Id=="sky_feofan"||r.Id=="sky_selena")continue;
                var root=Claim(r,out var at);
                if(r.Id=="sky_sirin"){Recruiter(root,at,Kingdom.Sky,skyCapital:true);continue;}
                var resident=r.Town>=0?RealmTowns.Resident(r.Town,r.Slot):null;
                var n=Geometry.Group("Sky role "+r.Id,root,at);
                var rig=Geometry.Group("Resident rig",n.transform,Vector3.zero).transform;
                var avatar=RealmVisualAvatar.Build(rig,p,false,r.Town>=0?RealmVisualAvatar.ResidentStyle(r.Town,r.Slot):RealmVisualAvatar.Style.Scholar,(RealmAuthoredHuman.Variant)r.Variant);
                if(avatar.AuthoredRenderers==null||avatar.AuthoredRenderers.Length==0)throw new System.InvalidOperationException("Missing native actor "+r.Id);
                RealmWings.Create(rig,p,r.Powerful);
                var idle=n.AddComponent<GuideIdle>();idle.rig=rig;idle.avatar=avatar;
                var item=DemoInteractable.Bind(n,r.Town>=0?DemoInteraction.TownErrand:DemoInteraction.CitizenTalk,r.Japanese+" · "+r.Role,V(0,1,0),V(.95f,2.1f,1.05f));
                item.npcId=r.Id;if(r.Town>=0){item.townIndex=r.Town;item.npcIndex=r.Slot;}
                var collider=n.AddComponent<CapsuleCollider>();collider.radius=.3f;collider.center=V(0,.9f,0);collider.height=1.8f;
            }
            foreach(var npc in game.Economy.Npcs){
                if(npc.Home!=Kingdom.Sky&&npc.Profession!=RealmProfession.Caravan)continue;
                string id=RealmSkyNpcR2.MarketId(npc.Id);Transform root;Vector3 at;
                if(id!=null&&RealmSkyNpcR2.ById(id,out var row))root=Claim(row,out at);
                else if(npc.Profession==RealmProfession.Caravan)root=RealmSkyGameplayPlan.Place(cities[0],npc.Id,out at);
                else throw new System.InvalidOperationException("Unmapped economy NPC "+npc.Id);
                RealmMarketActor.Build(game,palette,root,Kingdom.Sky,npc,at,fixedStall:true);
            }
            if(claims[0].Count!=9||claims[1].Count!=5||claims[2].Count!=8)throw new System.InvalidOperationException("Incomplete staged role claims");
            Marker(0,"temple",DemoInteraction.Temple,"Храм царства · восстановление");
            Marker(0,"dungeon",DemoInteraction.ToRealmDungeon,RealmLore.Dungeon(Kingdom.Sky)).targetRealm=Kingdom.Sky;
            Marker(0,"region",DemoInteraction.ToRegion,RealmLore.Region(2)).regionIndex=2;
            Marker(0,"crossroads",DemoInteraction.ToRegion,RealmLore.Region(0)).regionIndex=0;
            Marker(0,"harbour",DemoInteraction.ToTown,"Путь в Речную Гавань");
            Marker(0,"auction",DemoInteraction.AuctionHouse,RealmMarketClient.HouseNames[1]);
            for(int i=1;i<=3;i++){var kind=(WingKind)i;Marker(0,"wing"+i,DemoInteraction.WingMerchant,RealmRules.WingName(kind)+" крылья · "+RealmRules.WingPrice(kind)+" монет").offeredWing=kind;}
            foreach(int k in new[]{0,2,3})Marker(0,"capital"+k,DemoInteraction.ToCapital,RealmRules.Capital((Kingdom)k)).targetRealm=(Kingdom)k;
            for(int town=2;town<=3;town++){
                int c=town-1;string prefix=town==2?"wind":"cloud";
                Marker(0,"town"+town,DemoInteraction.ToMinorTown,RealmTowns.Names[town]).townIndex=town;
                Marker(c,prefix+"_region",DemoInteraction.ToRegion,RealmLore.Region(2)).regionIndex=2;
                Marker(c,prefix+"_next",DemoInteraction.ToMinorTown,RealmTowns.Names[town^1]).townIndex=town^1;
                Marker(c,prefix+"_cap",DemoInteraction.ToCapital,RealmRules.Capital(Kingdom.Sky)).targetRealm=Kingdom.Sky;
                string[] resources={"feathers","herbs","web","wood","crystal","grain"};
                for(int i=0;i<resources.Length;i++){
                    string mat=resources[i];if(!PlayerCrafting.Gathering.ContainsKey(mat)||!RealmEconomy.Catalog.ContainsKey(mat))continue;
                    var root=RealmSkyGameplayPlan.Place(cities[c],prefix+"_resource"+i,out var at);
                    RealmResourceNode.Build(game,palette,root,at,((int)DemoArea.SaltFord+town)+"-"+i+"-"+mat,mat);
                }
            }
        }
        public void EnsureCapital(Kingdom k)
        {
            if(Capitals[(int)k])return;
            var parent=Town.transform.parent;
                int i=(int)k;var capital=Geometry.Group(RealmRules.Capital(k),parent,V(k==Kingdom.Earth?RealmEarthCapitalLayout.WorldOriginX:400+i*100,0,0));Capitals[i]=capital;
                if(k==Kingdom.Earth){BuildExpandedEarth(capital.transform);capital.SetActive(false);return;}
                RealmWorldArt.Build(capital.transform,p,i);
                Recruiter(capital.transform,V(2.4f,0,2.0f),k,skyCapital:k==Kingdom.Sky);
                BuildTemple(capital.transform,V(1.8f,0,-23),k);
                var dungeon=CapitalGate(capital.transform,V(-2.3f,0,8),k,DemoInteraction.ToRealmDungeon,RealmLore.Dungeon(k));
                var region=CapitalGate(capital.transform,V(2.3f,0,8),k,DemoInteraction.ToRegion,RealmLore.Region(i+1));
                region.GetComponent<DemoInteractable>().regionIndex=i+1;
                var crossroads=CapitalGate(capital.transform,V(-2.3f,0,16),k,DemoInteraction.ToRegion,RealmLore.Region(0));
                crossroads.GetComponent<DemoInteractable>().regionIndex=0;
                var exit=CapitalGate(capital.transform,V(0,0,16),k,DemoInteraction.ToTown,"Путь в Речную Гавань");
                if(k==Kingdom.Water){
                    var air=Geometry.Group("Воздушный источник",capital.transform,V(2.3f,0,-8));
                    RealmWaterStationArt.Air(air.transform,V(0,1.15f,0),.7f,p);
                    DemoInteractable.Bind(air,DemoInteraction.AirPocket,"Источник воздуха",V(0,1,0),V(1.6f,2,1.6f));
                    var air2=Geometry.Group("Воздушный источник у ворот",capital.transform,V(2.3f,0,14));
                    RealmWaterStationArt.Air(air2.transform,V(0,1.15f,0),.7f,p);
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
        // Actual Earth entry; old art builder remains available to verify
        // legacy imported assets separately. Only this realm gets the new city.
        void BuildExpandedEarth(Transform root){
            RealmEarthCapitalArt.Build(root,p);
            Vector3 At(RealmEarthCapitalLayout.Point q)=>RealmEarthCapitalArt.At(q);
            Recruiter(root,At(RealmEarthCapitalLayout.Recruiter),Kingdom.Earth,true);
            // The same interaction and existing safe respawn point stay intact.
            // Fall back to the original waystone if the optional native
            // temple art did not load, avoiding a displaced floating object.
            var templeAt=root.Find(RealmEarthTempleArt.Name)?
                At(RealmEarthCapitalLayout.TempleWaystone)+Vector3.up*RealmEarthTempleArt.CourtyardTop:
                At(RealmEarthCapitalLayout.Temple);
            BuildTemple(root,templeAt,Kingdom.Earth);
            BuildHuntBoard(root,At(RealmEarthCapitalLayout.Hunt));
            for(int faction=1;faction<=3;faction++){
                var n=Geometry.Group("Senate emissary",root,At(RealmEarthCapitalLayout.Envoys[faction-1]));
                var rig=Geometry.Group("Emissary rig",n.transform,Vector3.zero).transform;
                var avatar=RealmVisualAvatar.Build(rig,p,false,RealmVisualAvatar.Style.Scholar,RealmEarthNpcRoster.Envoy(faction));
                var idle=n.AddComponent<GuideIdle>();idle.rig=rig;idle.avatar=avatar;
                var capsule=n.AddComponent<CapsuleCollider>();capsule.radius=.30f;capsule.center=V(0,.9f,0);capsule.height=1.8f;
                var name=faction==1?"Мир с Кроном":faction==2?"Война до конца":"Вернуть Императора";
                var marker=DemoInteractable.Bind(n,DemoInteraction.SenateChoice,RealmEarthNpcRoster.EnvoyName(faction)+" · "+name,V(0,1,0),V(1.4f,2,1.4f));marker.senateParty=(SenateParty)faction;
            }
            var sites=RealmEarthCapitalLayout.RegionPortals;
            CapitalGate(root,At(sites[0]),Kingdom.Earth,DemoInteraction.ToRealmDungeon,RealmLore.Dungeon(Kingdom.Earth));
            var steppe=CapitalGate(root,At(sites[1]),Kingdom.Earth,DemoInteraction.ToRegion,RealmLore.Region(1));
            steppe.GetComponent<DemoInteractable>().regionIndex=1;
            var crossroads=CapitalGate(root,At(sites[2]),Kingdom.Earth,DemoInteraction.ToRegion,RealmLore.Region(0));
            crossroads.GetComponent<DemoInteractable>().regionIndex=0;
            CapitalGate(root,At(sites[3]),Kingdom.Earth,DemoInteraction.ToTown,"Путь в Речную Гавань");
            for(int i=1;i<=3;i++)
                CapitalGate(root,At(RealmEarthCapitalLayout.CapitalPortals[i-1]),(Kingdom)i,DemoInteraction.ToCapital,"Портал: "+RealmRules.Capital((Kingdom)i));
            CapitalGate(root,At(RealmEarthCapitalLayout.ProvinceExit),Kingdom.Earth,DemoInteraction.ToEarthProvince,"Дорога: Земные просторы");
        }
        // Physical travel waypoint at the original province coordinate:
        // the large capital itself is not a streamed second scene.
        public GameObject BuildEarthProvinceGate(Transform streamRoot)
        {
            var q=RealmEarthCapitalLayout.ProvincePortal;
            float y=RealmOpenWorldLayout.Height(q.X,q.Z);
            return CapitalGate(streamRoot,V(q.X-RealmOpenWorldLayout.OriginX,y,q.Z),Kingdom.Earth,DemoInteraction.ToCapital,"Ворота: Златовенец");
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
            RealmDungeonGates[(int)k]=RealmDungeonArt.Build(root.transform,p,k);
            var layout=new RealmDungeonLayout(k);
            CapitalGate(root.transform,RealmDungeonLayout.Exit,k,DemoInteraction.ToCapital,"Вернуться: "+RealmRules.Capital(k));
            var relic=Geometry.Group("Fragment reliquary",root.transform,RealmDungeonLayout.Relic);
            ImperialArchitecture.Waystone(relic.transform,Vector3.zero,p,1.48f,1.05f);
            GameObject gem=ImperialFrontier.Crystal(relic.transform,V(0,1.05f,0),.65f,p);
            var item=DemoInteractable.Bind(relic,DemoInteraction.RealmRelic,"Фрагмент Печати Четырёх",V(0,1,0),V(1.6f,2,1.6f));item.targetRealm=k;item.loot=gem;
            foreach(var at in layout.RestStations){
                var shrine=Geometry.Group("Labyrinth sanctuary",root.transform,at);
                ImperialArchitecture.Waystone(shrine.transform,Vector3.zero,p,.84f,.92f);
                if(k==Kingdom.Water)RealmWaterStationArt.Power(shrine.transform,V(0,1.15f,0),p);
                else Geometry.Ball("Blessing jewel",shrine.transform,V(0,1.15f,0),V(.42f,.42f,.42f),p.glow);
                DemoInteractable.Bind(shrine,DemoInteraction.Heal,"Святилище · восстановление",V(0,1,0),V(1.6f,2,1.6f));
            }
            if(k==Kingdom.Water)foreach(var at in layout.AirStations)AirStation(root.transform,at);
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
                var avatar=RealmVisualAvatar.Build(rig,p,kingdom==Kingdom.Underground||i%3==0,RealmVisualAvatar.ResidentStyle(index,i),(kingdom==Kingdom.Sky?RealmSkyNpcRoster.TownVariant(index,i):RealmEarthNpcRoster.TownVariant(index,i)));
                if(kingdom==Kingdom.Sky)RealmWings.Create(rig,p,i==0);
                var idle=n.AddComponent<GuideIdle>();idle.rig=rig;idle.avatar=avatar;
                var item=DemoInteractable.Bind(n,DemoInteraction.TownErrand,resident.Name+" · "+resident.Role,V(0,1,0),V(.95f,2.1f,1.05f));
                item.townIndex=index;item.npcIndex=i;
                var collider=n.AddComponent<CapsuleCollider>();collider.radius=.3f;collider.center=V(0,.9f,0);collider.height=1.8f;
            }
            if(kingdom==Kingdom.Earth)BuildHuntBoard(root.transform,V(-3.25f,0,-14));
            if(kingdom==Kingdom.Water){AirStation(root.transform,V(2.3f,0,-14));AirStation(root.transform,V(-2.3f,0,14));}
            root.SetActive(false);
        }
        void BuildHuntBoard(Transform root,Vector3 at){
            var n=Geometry.Group("Имперский охотничий приказ",root,at);
            ImperialArchitecture.Waystone(n.transform,Vector3.zero,p,.94f,.99f);
            Geometry.MeshObject("Bronze hunt seal",n.transform,V(0,1.05f,.19f),ImperialArt.Sabre(),p.imperialGold).transform.localScale=Vector3.one*.30f;
            DemoInteractable.Bind(n,DemoInteraction.HuntingBoard,"Приказы охотникам · земли империи",V(0,.8f,0),V(1.45f,1.8f,1.35f));
        }
        void BuildTemple(Transform root,Vector3 at,Kingdom kingdom)
        {
            var n=Geometry.Group("Храм возрождения",root,at);
            ImperialArchitecture.Waystone(n.transform,Vector3.zero,p,1.80f,1.30f);
            ImperialFrontier.Crystal(n.transform,V(0,1.3f,0),.75f,p);
            DemoInteractable.Bind(n,DemoInteraction.Temple,"Храм царства · восстановление",V(0,1,0),V(2,2.4f,2));
        }
        void AirStation(Transform root,Vector3 at)
        {
            var n=Geometry.Group("Breathing sanctuary",root,at);
            ImperialArchitecture.Waystone(n.transform,Vector3.zero,p,.78f,.92f);
            RealmWaterStationArt.Air(n.transform,V(0,1.21f,0),.50f,p);
            DemoInteractable.Bind(n,DemoInteraction.AirPocket,"Источник воздуха",V(0,1,0),V(1.6f,2,1.6f));
        }
        void Recruiter(Transform root,Vector3 at,Kingdom kingdom,bool earthCapital=false,bool skyCapital=false)
        {
            var n=Geometry.Group("Realm recruiter",root,at);var rig=Geometry.Group("Recruiter's body",n.transform,Vector3.zero).transform;
            var avatar=RealmVisualAvatar.Build(rig,p,kingdom==Kingdom.Underground,kingdom==Kingdom.Water||kingdom==Kingdom.Sky?RealmVisualAvatar.Style.Scholar:RealmVisualAvatar.Style.Veteran,earthCapital?RealmAuthoredHuman.Variant.EarthRecruiter:skyCapital?RealmAuthoredHuman.Variant.SkySirin:RealmAuthoredHuman.Variant.Legacy);
            var idle=n.AddComponent<GuideIdle>();idle.rig=rig;idle.avatar=avatar;
            if(kingdom==Kingdom.Sky)RealmWings.Create(rig,p,false);
            var item=DemoInteractable.Bind(n,DemoInteraction.Recruit,RealmLore.Recruiter(kingdom)+" · "+RealmLore.RecruiterRank(kingdom),V(0,1,0),V(.9f,2.1f,.8f));item.targetRealm=kingdom;
            var col=n.AddComponent<CapsuleCollider>();col.radius=.30f;col.center=V(0,.9f,0);col.height=1.8f;
        }
        GameObject CapitalGate(Transform root,Vector3 at,Kingdom kingdom,DemoInteraction action,string caption)
        {
            var n=Geometry.Group("Realm travel · "+caption,root,at);
            ImperialArchitecture.Waystone(n.transform,Vector3.zero,p,1.50f,1.64f);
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
                // The north-ring rock at (3.50,23.83) enclosed the sentinel
                // and crossed the ruin entrance. Reserve the entire arch and
                // sculpture approach; place this one in the clear NE perimeter
                // pocket instead. Keep all 13 rocks and the exact seeded size
                // and yaw draws (including later vegetation's RNG sequence).
                if(i==3){x=27;z=24;}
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
            // The 2.6 m scan is about 2.2 m wide (plus fitted trigger
            // padding). Old x=±3 overlapped the arch pillars at ±1.72.
            // Shift both sculptures just 0.45 m outward, keep their original
            // shape and height, and seat them on the actual terrain profile.
            foreach(int side in new[]{-1,1}){
                float x=side*3.45f,z=.4f,y=Height(pos.x+x,pos.z+z)-pos.y;
                ReadableStatue(n,V(x,y,z),2.6f,side<0?RealmStatueKind.HarbourHistorian:RealmStatueKind.HarbourSentinel);
            }
        }
        void Guide(Transform root,Vector3 pos)
        {
            var n=Geometry.Group("Arina | guide",root,pos);
            var body=Geometry.Group("Humanoid rig",n.transform,Vector3.zero).transform;
            var avatar=RealmVisualAvatar.Build(body,p,false,RealmVisualAvatar.Style.Scholar);
            var npc=n.AddComponent<GuideIdle>();npc.rig=body;npc.avatar=avatar;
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
            var lid=ImperialArchitecture.Chest(chest,p,1.12f,.72f,.72f);
            var loot=Geometry.Ball("Rune seal",chest.transform,V(0,.26f,0),V(.30f,.13f,.30f),p.glow);
            var interaction=DemoInteractable.Bind(chest,DemoInteraction.Chest,"Реликварий · открыть",V(0,.50f,0),V(1.42f,1.18f,1.04f));
            interaction.lid=lid;interaction.loot=loot;
            // Return marker stands in front of an actual stone portal geometry.
            var exit=Geometry.Group("Return portal",root,V(0,0,-10.65f));
            for(int i=-1;i<=1;i++)Geometry.Box("Return seal",exit.transform,V(i*.50f,1.60f,-.05f),V(.36f,.42f,.10f),p.glow);
            DemoInteractable.Bind(exit,DemoInteraction.ToTown,"Вернуться в Речную Гавань",V(0,1.0f,.11f),V(2.5f,2.0f,.55f));
            var altar=Geometry.Group("Ancient altar",root,V(-4,0,7.8f)).transform;
            ImperialArchitecture.Waystone(altar,Vector3.zero,p,1.68f,1.12f);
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
            ReadableStatue(root,V(4.7f,0,9.0f),2.2f,RealmStatueKind.MoonstoneKeeper);
        }
        // A tight trigger on the actual sculpture, not a floating icon,
        // wall-sized box or second physical collider.
        void ReadableStatue(Transform root,Vector3 at,float height,RealmStatueKind kind)
        {
            var statue=Geometry.Scan(RealmStatueLore.Title(kind),p.statuePrefab,root,at,height,p.statueScan);
            var renderers=statue.GetComponentsInChildren<Renderer>(true);var b=renderers[0].bounds;
            foreach(var r in renderers)b.Encapsulate(r.bounds);
            var lo=b.min;var hi=b.max;var local=new Bounds(statue.transform.InverseTransformPoint(lo),Vector3.zero);
            for(int i=0;i<8;i++)local.Encapsulate(statue.transform.InverseTransformPoint(V((i&1)==0?lo.x:hi.x,(i&2)==0?lo.y:hi.y,(i&4)==0?lo.z:hi.z)));
            var item=DemoInteractable.Bind(statue,DemoInteraction.Statue,RealmStatueLore.Title(kind),local.center,local.size+Vector3.one*.12f);item.statueKind=kind;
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

