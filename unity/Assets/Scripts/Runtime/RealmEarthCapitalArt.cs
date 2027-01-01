using System;
using System.Collections.Generic;
using UnityEngine;

namespace SealUnity
{
    // Private reviewed-layout foundation. Imported buildings remain at human
    // metre scale; larger approved plots are reserved, not fabricated assets.
    public static class RealmEarthCapitalArt
    {
        public const string PlanRoot="Zlatovenets masterplan foundation";
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        internal static Vector3 At(RealmEarthCapitalLayout.Point p,float y=0)=>V(p.X,y,p.Z);
        static Vector3 Plot(string id)=>At(RealmEarthCapitalLayout.Get(id).Center);
        public static bool IsExpanded(Transform capital)=>capital&&capital.Find(PlanRoot);
        static void Collision(Transform root,string name,Vector3 position,Vector3 size)
        {Geometry.Group(name,root,position).AddComponent<BoxCollider>().size=size;}
        sealed class FlatDraft {
            readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> tri=new List<int>();
            void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d){
                // Clockwise from above in Unity; Geometry.Terrain uses +Y too.
                int i=v.Count;v.Add(a);v.Add(b);v.Add(c);v.Add(d);
                foreach(var q in new[]{a,b,c,d})uv.Add(new Vector2(q.x*.45f,q.z*.45f));
                tri.AddRange(new[]{i,i+1,i+2,i,i+2,i+3});
            }
            public void Rect(float x,float z,float w,float dep,float y)
            {Quad(V(x-w*.5f,y,z-dep*.5f),V(x-w*.5f,y,z+dep*.5f),V(x+w*.5f,y,z+dep*.5f),V(x+w*.5f,y,z-dep*.5f));}
            public void Outline(RealmEarthCapitalLayout.Plot p,float y){
                const float edge=.30f;
                Rect(p.X,p.Z-p.Depth*.5f,p.Width,edge,y);Rect(p.X,p.Z+p.Depth*.5f,p.Width,edge,y);
                Rect(p.X-p.Width*.5f,p.Z,edge,Math.Max(0,p.Depth-edge),y);Rect(p.X+p.Width*.5f,p.Z,edge,Math.Max(0,p.Depth-edge),y);
            }
            public void OutlineWithEastGate(RealmEarthCapitalLayout.Plot p,float y,float gateZ){
                // The rest of R3 is still a reserve, but leave a visible
                // 1.30m opening in the plan outline along the real path.
                const float edge=.30f,gap=.65f;
                Rect(p.X,p.Z-p.Depth*.5f,p.Width,edge,y);Rect(p.X,p.Z+p.Depth*.5f,p.Width,edge,y);
                Rect(p.X-p.Width*.5f,p.Z,edge,Math.Max(0,p.Depth-edge),y);
                float lo=p.Z-p.Depth*.5f+edge*.5f,hi=p.Z+p.Depth*.5f-edge*.5f,a=gateZ-gap,b=gateZ+gap;
                if(a>lo)Rect(p.X+p.Width*.5f,(lo+a)*.5f,edge,a-lo,y);
                if(hi>b)Rect(p.X+p.Width*.5f,(b+hi)*.5f,edge,hi-b,y);
            }
            public void Attach(string name,Transform root,Material mat){if(v.Count==0)return;
                var surface=Geometry.MeshObject(name,root,Vector3.zero,Geometry.Make(name,v,uv,tri),mat);
                surface.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
        }
        public static void Build(Transform capital,DemoPalette p){
            var root=Geometry.Group(PlanRoot,capital,Vector3.zero).transform;
            RealmEarthPaving.TryGet(p,out var imperialPaving);
            // Measured high arches and the connected wet-dock geometry.
            float north=RealmEarthCapitalLayout.OuterNorth,south=RealmEarthCapitalLayout.OuterSouth;
            float half=RealmEarthCapitalLayout.RiverHalf,width=RealmEarthCapitalLayout.OuterHalfX*2;
            RealmEarthRiverArt.Build(root,p,imperialPaving);
            // Boundaries are physical perimeter (12m masonry) plus outer
            // safety border, outside the four authentic open approach gates.
            void Wall(float x,float z,float w,float d){Geometry.Box("Capital foundation masonry wall",root,V(x,6,z),V(w,12,d),p.wall,true);}
            float hx=RealmEarthCapitalLayout.HalfX,hz=RealmEarthCapitalLayout.HalfZ;
            void Horizontal(float a,float b,float z){if(b>a)Wall((a+b)*.5f,z,b-a,4.5f);}
            void Vertical(float a,float b,float x){if(b>a)Wall(x,(a+b)*.5f,4.5f,b-a);}
            for(int i=0;i<2;i++){
                var g=RealmEarthCapitalLayout.LandGates[i];Horizontal(-hx,g.X-10,g.Z);Horizontal(g.X+10,hx,g.Z);
            }
            // Fixed river openings and the approved east/west dry gates.
            var west=RealmEarthCapitalLayout.LandGates[2];var east=RealmEarthCapitalLayout.LandGates[3];
            Vertical(-hz,-half,-hx);Vertical(half,west.Z-9,-hx);Vertical(west.Z+9,hz,-hx);
            Vertical(-hz,east.Z-9,hx);Vertical(east.Z+9,-half,hx);Vertical(half,hz,hx);
            RealmEarthRiverArt.RiverGates(root,p);
            foreach(var t in RealmEarthCapitalLayout.Towers){
                var tower=Geometry.Cylinder("Foundation watchtower volume",root,At(t,7.5f),8.6f,15,p.wall);
                var col=tower.AddComponent<CapsuleCollider>();col.radius=.49f;col.height=1.96f; // local cylinder scale; solid outline
            }
            for(int i=0;i<RealmEarthCapitalLayout.LandGates.Length;i++){
                var g=RealmEarthCapitalLayout.LandGates[i];bool horizontal=i<2;float opening=horizontal?20:18;
                foreach(int side in new[]{-1,1}){
                    var center=At(g,5.6f)+(horizontal?V(side*(opening*.5f+.9f),0,0):V(0,0,side*(opening*.5f+.9f)));
                    Geometry.Box("Gate foundation stone pier",root,center,horizontal?V(1.8f,11.2f,4.5f):V(4.5f,11.2f,1.8f),p.ivory,true);
                }
                Geometry.Box("Open gate lintel above travel",root,At(g,10.6f),horizontal?V(opening+3.6f,2.0f,4.5f):V(4.5f,2.0f,opening+3.6f),p.wall,true);
            }
            // Planned customs/guard sites only: neutral markers, no new
            // interaction or enforcement mechanic.
            foreach(var at in new[]{V(-34,0,184),V(-34,0,-179),V(-214,0,54),V(214,0,-79)})
                ImperialArt.LanternPost(root,at,p);
            float mid=(north+south)*.5f;
            foreach(int side in new[]{-1,1})Collision(root,"Outside capital safety boundary",V(side*RealmEarthCapitalLayout.OuterHalfX,19,mid),V(1,42,north-south));
            Collision(root,"North edge safety boundary",V(0,19,north-.3f),V(width,42,1));
            Collision(root,"South edge safety boundary",V(0,19,south+.3f),V(width,42,1));
            // One atomic original palace; missing any section leaves the
            // prior palace and B1 reservation outline intact.
            bool palaceBuilt=RealmEarthPalaceArt.TryBuild(capital,Plot("Б1"),p);
            bool templeBuilt=RealmEarthTempleArt.TryBuild(capital,p,out _);
            bool atelierBuilt=RealmEarthAtelierArt.TryBuild(capital,p,out _);
            bool izbaBuilt=RealmEarthIzbaArt.TryBuild(capital,p,out var izba);
            bool tavernBuilt=RealmEarthTavernArt.TryBuild(capital,p,out var tavern);
            bool merchantBayBuilt=RealmEarthMerchantBayArt.TryBuild(capital,p,out var merchantBay);
            bool artisanBuilt=RealmEarthNewCivicsArt.TryBuildArtisan(capital,p,out var artisanShop);
            bool pharmacyBuilt=RealmEarthNewCivicsArt.TryBuildPharmacy(capital,p,out var pharmacy);
            bool millBuilt=RealmEarthWindmillArt.TryBuild(capital,p,out var millBody,out _);
            bool bakeryBuilt=RealmEarthNewCivicsArt.TryBuildBakery(capital,p,out var bakery);
            bool stableBuilt=RealmEarthNewCivicsArt.TryBuildStable(capital,p,out var stable);
            bool bathBuilt=RealmEarthNewCivicsArt.TryBuildBath(capital,p,out var bath);
            bool packhouseBuilt=RealmEarthNewCivicsArt.TryBuildPackhouse(capital,p,out var packhouse);
            bool exchangeBuilt=RealmEarthNewCivicsArt.TryBuildFishExchange(capital,p,out var fishExchange);
            bool townhouseBuilt=RealmEarthNewCivicsArt.TryBuildTownhouse(capital,p,out var townhouse);
            bool towerBuilt=RealmEarthNewCivicsArt.TryBuildWaterTower(capital,p,out var waterTower);
            bool insuranceBuilt=RealmEarthNewCivicsArt.TryBuildInsurance(capital,p,out var insurance);
            bool creamMansionBuilt=RealmEarthNewCivicsArt.TryBuildCreamMansion(capital,p,out var creamMansion);
            bool dryTimberBuilt=RealmEarthNewCivicsArt.TryBuildDryTimber(capital,p,out var dryTimber);
            bool dryBrickBuilt=RealmEarthNewCivicsArt.TryBuildDryBrick(capital,p,out var dryBrick);
            bool yardHouseBuilt=RealmEarthNewCivicsArt.TryBuildYardHouse(capital,p,out var yardHouse);
            bool plasterHouseBuilt=RealmEarthNewCivicsArt.TryBuildPlasterHouse(capital,p,out var plasterHouse);
            bool archiveBuilt=RealmEarthNewCivicsArt.TryBuildArchive(capital,p,out var archive);
            bool treasuryBuilt=RealmEarthNewCivicsArt.TryBuildTreasury(capital,p,out var treasury);
            bool waterEmbassyBuilt=RealmEarthNewCivicsArt.TryBuildWaterEmbassy(capital,p,out var waterEmbassy);
            bool skyEmbassyBuilt=RealmEarthNewCivicsArt.TryBuildSkyEmbassy(capital,p,out var skyEmbassy);
            bool westOfficeBuilt=RealmEarthNewCivicsArt.TryBuildWestOffice(capital,p,out var westOffice);
            bool marketOfficeBuilt=RealmEarthNewCivicsArt.TryBuildMarketOffice(capital,p,out var marketOffice);
            bool roadInnBuilt=RealmEarthNewCivicsArt.TryBuildRoadInn(capital,p,out var roadInn);
            bool potterHomeBuilt=RealmEarthNewCivicsArt.TryBuildPotterHome(capital,p,out var potterHome);
            bool weaverHomeBuilt=RealmEarthNewCivicsArt.TryBuildWeaverHome(capital,p,out var weaverHome);
            bool carpenterHomeBuilt=RealmEarthNewCivicsArt.TryBuildCarpenterHome(capital,p,out var carpenterHome);
            bool plainHomeBuilt=RealmEarthNewCivicsArt.TryBuildPlainHome(capital,p,out var plainHome);
            bool brickMerchantBuilt=RealmEarthBrickMerchantArt.TryBuild(capital,p,out _);
            bool referenceRedBuilt=RealmEarthNewCivicsArt.TryBuildReferenceRed(capital,p,out var refRed);
            bool referenceLogBuilt=RealmEarthNewCivicsArt.TryBuildReferenceLog(capital,p,out var refLog);
            bool referenceTealBuilt=RealmEarthNewCivicsArt.TryBuildReferenceTeal(capital,p,out var refTeal);
            bool emeraldBuilt=RealmEarthNewCivicsArt.TryBuildEmerald(capital,p,out var emerald);
            bool roundCarvedBuilt=RealmEarthNewCivicsArt.TryBuildRoundCarved(capital,p,out var roundCarved);
            bool joinedLogBuilt=RealmEarthNewCivicsArt.TryBuildJoinedLog(capital,p,out var joinedLog);
            bool darkChapelBuilt=RealmEarthNewCivicsArt.TryBuildDarkChapel(capital,p,out var darkChapel);
            bool carvedCourtBuilt=RealmEarthNewCivicsArt.TryBuildCarvedCourt(capital,p,out var carvedCourt);
            bool stoneGuestHallBuilt=RealmEarthNewCivicsArt.TryBuildStoneGuestHall(capital,p,out var stoneGuestHall);
            // Three shared flat batches, no thousands of primitive tiles.
            var streets=new FlatDraft();foreach(var patch in RealmEarthCapitalLayout.StreetSurface())streets.Rect(patch.X,patch.Z,patch.Width,patch.Depth,.022f);streets.Attach("Approved imperial street network",root,imperialPaving?imperialPaving:(p.trail?p.trail:p.cobble));
            // One modest real footpath from the source open gate to the
            // west edge of original x=70 road. No other road or plot moves.
            if(izbaBuilt){
                var gate=RealmEarthIzbaArt.GateApproach(capital,izba);
                if(gate.x<RealmEarthIzbaArt.RoadWestEdge){
                    var footpath=new FlatDraft();footpath.Rect((gate.x+RealmEarthIzbaArt.RoadWestEdge)*.5f,gate.z,RealmEarthIzbaArt.RoadWestEdge-gate.x,1.04f,.023f);
                    footpath.Attach(RealmEarthIzbaArt.FootpathName,root,imperialPaving?imperialPaving:p.cobble);
                }
            }
            // One narrow pedestrian link from the measured public patio
            // entry to the existing south edge of the z=-22 avenue.
            if(tavernBuilt){
                var entry=RealmEarthTavernArt.EntryApproach(capital,tavern);
                if(entry.z<RealmEarthTavernArt.RoadSouthEdge){
                    var link=new FlatDraft();link.Rect(entry.x,(entry.z+RealmEarthTavernArt.RoadSouthEdge)*.5f,1.40f,RealmEarthTavernArt.RoadSouthEdge-entry.z,.023f);
                    link.Attach(RealmEarthTavernArt.FootpathName,root,imperialPaving?imperialPaving:p.cobble);
                }
            }
            if(merchantBayBuilt){
                // Quiet pedestrian link from the existing south avenue,
                // serving this house and future R1 residences without moving any roads.
                var entry=RealmEarthMerchantBayArt.GateApproach(capital,merchantBay);float ax=RealmEarthMerchantBayArt.AlleyX,sz=RealmEarthMerchantBayArt.AlleySouth;
                var link=new FlatDraft();link.Rect((ax-128)*.5f,sz,Math.Abs(ax+128),1.4f,.023f);
                link.Rect(ax,(sz+entry.z)*.5f,1.4f,Math.Abs(entry.z-sz),.023f);
                link.Rect((ax+entry.x)*.5f,entry.z,Math.Abs(ax-entry.x)+.05f,1.4f,.023f);
                link.Attach(RealmEarthMerchantBayArt.FootpathName,root,imperialPaving?imperialPaving:p.cobble);
            }
            if(artisanBuilt){
                var entry=RealmEarthNewCivicsArt.ArtisanApproach(capital,artisanShop);
                if(entry.z>RealmEarthNewCivicsArt.ArtisanRoadEdge){
                    var link=new FlatDraft();link.Rect(entry.x,(entry.z+RealmEarthNewCivicsArt.ArtisanRoadEdge)*.5f,1.4f,entry.z-RealmEarthNewCivicsArt.ArtisanRoadEdge,.023f);
                    link.Attach(RealmEarthNewCivicsArt.ArtisanFootpath,root,imperialPaving?imperialPaving:p.cobble);
                }
            }
            if(pharmacyBuilt){
                var entry=RealmEarthNewCivicsArt.PharmacyApproach(capital,pharmacy);
                if(entry.x<RealmEarthNewCivicsArt.PharmacyRoadEdge){
                    var link=new FlatDraft();link.Rect((entry.x+RealmEarthNewCivicsArt.PharmacyRoadEdge)*.5f,entry.z,RealmEarthNewCivicsArt.PharmacyRoadEdge-entry.x,1.4f,.023f);
                    link.Attach(RealmEarthNewCivicsArt.PharmacyFootpath,root,imperialPaving?imperialPaving:p.cobble);
                }
            }
            if(millBuilt){
                var entry=RealmEarthWindmillArt.RoadApproach(capital,millBody);
                if(entry.z>RealmEarthWindmillArt.RoadEdge){
                    var link=new FlatDraft();link.Rect(entry.x,(entry.z+RealmEarthWindmillArt.RoadEdge)*.5f,1.5f,entry.z-RealmEarthWindmillArt.RoadEdge,.023f);
                    link.Attach(RealmEarthWindmillArt.FootpathName,root,imperialPaving?imperialPaving:p.cobble);
                }
            }
            if(bakeryBuilt){
                var entry=RealmEarthNewCivicsArt.BakeryApproach(capital,bakery);float edge=RealmEarthNewCivicsArt.BakeryRoadEdge;
                if(entry.z<edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.4f,edge-entry.z,.023f);link.Attach(RealmEarthNewCivicsArt.BakeryFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(stableBuilt){
                var entry=RealmEarthNewCivicsArt.StableApproach(capital,stable);float edge=RealmEarthNewCivicsArt.StableRoadEdge;
                if(entry.z>edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,2.0f,entry.z-edge,.023f);link.Attach(RealmEarthNewCivicsArt.StableFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(bathBuilt){
                var entry=RealmEarthNewCivicsArt.BathApproach(capital,bath);float edge=RealmEarthNewCivicsArt.BathRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.BathFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(packhouseBuilt){
                var entry=RealmEarthNewCivicsArt.PackhouseApproach(capital,packhouse);float edge=RealmEarthNewCivicsArt.PackhouseRoadEdge;
                if(entry.z<edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.8f,edge-entry.z,.023f);link.Attach(RealmEarthNewCivicsArt.PackhouseFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(exchangeBuilt){
                var entry=RealmEarthNewCivicsArt.FishExchangeApproach(capital,fishExchange);float edge=RealmEarthNewCivicsArt.FishExchangeRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.FishExchangeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(townhouseBuilt){
                var entry=RealmEarthNewCivicsArt.TownhouseApproach(capital,townhouse);float edge=RealmEarthNewCivicsArt.TownhouseRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.TownhouseFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(towerBuilt){
                var entry=RealmEarthNewCivicsArt.WaterTowerApproach(capital,waterTower);float edge=RealmEarthNewCivicsArt.WaterTowerRoadEdge;
                if(entry.z<edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.4f,edge-entry.z,.023f);link.Attach(RealmEarthNewCivicsArt.WaterTowerFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(insuranceBuilt){
                var entry=RealmEarthNewCivicsArt.InsuranceApproach(capital,insurance);float edge=RealmEarthNewCivicsArt.InsuranceRoadEdge;
                if(entry.z>edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.4f,entry.z-edge,.023f);link.Attach(RealmEarthNewCivicsArt.InsuranceFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(creamMansionBuilt){
                var entry=RealmEarthNewCivicsArt.CreamMansionApproach(capital,creamMansion);float edge=RealmEarthNewCivicsArt.CreamMansionRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.CreamMansionFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(dryTimberBuilt){
                var entry=RealmEarthNewCivicsArt.DryTimberApproach(capital,dryTimber);float edge=RealmEarthNewCivicsArt.WarehouseRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,2.0f,.023f);link.Attach(RealmEarthNewCivicsArt.DryTimberFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(dryBrickBuilt){
                var entry=RealmEarthNewCivicsArt.DryBrickApproach(capital,dryBrick);float edge=RealmEarthNewCivicsArt.WarehouseRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,2.0f,.023f);link.Attach(RealmEarthNewCivicsArt.DryBrickFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(yardHouseBuilt){
                var entry=RealmEarthNewCivicsArt.YardHouseApproach(capital,yardHouse);float edge=RealmEarthNewCivicsArt.WestHomesRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.YardHouseFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(plasterHouseBuilt){
                var entry=RealmEarthNewCivicsArt.PlasterHouseApproach(capital,plasterHouse);float edge=RealmEarthNewCivicsArt.WestHomesRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.PlasterHouseFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(archiveBuilt){
                var entry=RealmEarthNewCivicsArt.ArchiveApproach(capital,archive);float edge=RealmEarthNewCivicsArt.ArchiveRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.6f,.023f);link.Attach(RealmEarthNewCivicsArt.ArchiveFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(treasuryBuilt){
                var entry=RealmEarthNewCivicsArt.TreasuryApproach(capital,treasury);float edge=RealmEarthNewCivicsArt.TreasuryRoadEdge;
                if(entry.z>edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.6f,entry.z-edge,.023f);link.Attach(RealmEarthNewCivicsArt.TreasuryFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(waterEmbassyBuilt){
                var entry=RealmEarthNewCivicsArt.WaterEmbassyApproach(capital,waterEmbassy);float edge=RealmEarthNewCivicsArt.WaterEmbassyRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.6f,.023f);link.Attach(RealmEarthNewCivicsArt.WaterEmbassyFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(skyEmbassyBuilt){
                var entry=RealmEarthNewCivicsArt.SkyEmbassyApproach(capital,skyEmbassy);float edge=RealmEarthNewCivicsArt.SkyEmbassyRoadEdge;
                if(entry.z>edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.8f,entry.z-edge,.023f);link.Attach(RealmEarthNewCivicsArt.SkyEmbassyFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(westOfficeBuilt){
                var entry=RealmEarthNewCivicsArt.WestOfficeApproach(capital,westOffice);float edge=RealmEarthNewCivicsArt.WestOfficeRoadEdge;
                if(entry.z<edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.4f,edge-entry.z,.023f);link.Attach(RealmEarthNewCivicsArt.WestOfficeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(marketOfficeBuilt){
                var entry=RealmEarthNewCivicsArt.MarketOfficeApproach(capital,marketOffice);float edge=RealmEarthNewCivicsArt.MarketOfficeRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.MarketOfficeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(roadInnBuilt){
                var entry=RealmEarthNewCivicsArt.RoadInnApproach(capital,roadInn);float edge=RealmEarthNewCivicsArt.RoadInnRoadEdge;
                if(entry.z<edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.4f,edge-entry.z,.023f);link.Attach(RealmEarthNewCivicsArt.RoadInnFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(potterHomeBuilt){
                var entry=RealmEarthNewCivicsArt.PotterHomeApproach(capital,potterHome);float edge=RealmEarthNewCivicsArt.R3WestRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.PotterHomeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(weaverHomeBuilt){
                var entry=RealmEarthNewCivicsArt.WeaverHomeApproach(capital,weaverHome);float edge=RealmEarthNewCivicsArt.R3WestRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.WeaverHomeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(carpenterHomeBuilt){
                var entry=RealmEarthNewCivicsArt.CarpenterHomeApproach(capital,carpenterHome);float edge=RealmEarthNewCivicsArt.LowerPosadEastRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.CarpenterHomeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(plainHomeBuilt){
                var entry=RealmEarthNewCivicsArt.PlainHomeApproach(capital,plainHome);float edge=RealmEarthNewCivicsArt.LowerPosadEastRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.PlainHomeFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(referenceRedBuilt){
                var entry=RealmEarthNewCivicsArt.ReferenceRedApproach(capital,refRed);float edge=RealmEarthNewCivicsArt.ReferenceRedRoadEdge;
                if(entry.x<edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,edge-entry.x,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.ReferenceRedFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(referenceLogBuilt){
                var entry=RealmEarthNewCivicsArt.ReferenceLogApproach(capital,refLog);float edge=RealmEarthNewCivicsArt.ReferenceLogRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.ReferenceLogFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(referenceTealBuilt){
                var entry=RealmEarthNewCivicsArt.ReferenceTealApproach(capital,refTeal);float edge=RealmEarthNewCivicsArt.ReferenceTealRoadEdge;
                if(entry.x>edge){var link=new FlatDraft();link.Rect((entry.x+edge)*.5f,entry.z,entry.x-edge,1.4f,.023f);link.Attach(RealmEarthNewCivicsArt.ReferenceTealFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            if(emeraldBuilt){
                var entry=RealmEarthNewCivicsArt.EmeraldApproach(capital,emerald);float edge=RealmEarthNewCivicsArt.EmeraldRoadEdge;
                if(entry.z>edge){var link=new FlatDraft();link.Rect(entry.x,(entry.z+edge)*.5f,1.4f,entry.z-edge,.023f);link.Attach(RealmEarthNewCivicsArt.EmeraldFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            void EastHeritageLink(bool built,RealmRussianArchitecture.Building building,Func<Transform,RealmRussianArchitecture.Building,Vector3> approach,float edge,string name){
                if(!built)return;
                var e=approach(capital,building);
                if(e.x<edge){var link=new FlatDraft();link.Rect((e.x+edge)*.5f,e.z,edge-e.x,1.4f,.023f);link.Attach(name,root,imperialPaving?imperialPaving:p.cobble);}
            }
            EastHeritageLink(roundCarvedBuilt,roundCarved,RealmEarthNewCivicsArt.RoundCarvedApproach,RealmEarthNewCivicsArt.RoundCarvedRoadEdge,RealmEarthNewCivicsArt.RoundCarvedFootpath);
            EastHeritageLink(joinedLogBuilt,joinedLog,RealmEarthNewCivicsArt.JoinedLogApproach,RealmEarthNewCivicsArt.JoinedLogRoadEdge,RealmEarthNewCivicsArt.JoinedLogFootpath);
            EastHeritageLink(darkChapelBuilt,darkChapel,RealmEarthNewCivicsArt.DarkChapelApproach,RealmEarthNewCivicsArt.DarkChapelRoadEdge,RealmEarthNewCivicsArt.DarkChapelFootpath);
            EastHeritageLink(carvedCourtBuilt,carvedCourt,RealmEarthNewCivicsArt.CarvedCourtApproach,RealmEarthNewCivicsArt.CarvedCourtRoadEdge,RealmEarthNewCivicsArt.CarvedCourtFootpath);
            if(stoneGuestHallBuilt){
                var e=RealmEarthNewCivicsArt.StoneGuestHallApproach(capital,stoneGuestHall);float edge=RealmEarthNewCivicsArt.StoneGuestHallRoadEdge;
                if(e.x>edge){var link=new FlatDraft();link.Rect((e.x+edge)*.5f,e.z,e.x-edge,2.6f,.023f);link.Attach(RealmEarthNewCivicsArt.StoneGuestHallFootpath,root,imperialPaving?imperialPaving:p.cobble);}
            }
            var plaza=new FlatDraft();var pads=new FlatDraft();var garden=new FlatDraft();var upperGardenBed=new FlatDraft();var outlines=new FlatDraft();
            foreach(var plot in RealmEarthCapitalLayout.Plots){
                switch(plot.Kind){
                    case "plaza":case "market":plaza.Rect(plot.X,plot.Z,plot.Width,plot.Depth,.034f);break;
                    case "portal":case "landing":pads.Rect(plot.X,plot.Z,plot.Width,plot.Depth,.033f);outlines.Outline(plot,.046f);break;
                    case "garden":(plot.Id=="САД-3"?upperGardenBed:garden).Rect(plot.X,plot.Z,plot.Width,plot.Depth,.012f);break;
                    case "dock":if(plot.Id!="МД-В"&&!plot.Id.StartsWith("Причал",StringComparison.Ordinal))outlines.Outline(plot,.041f);break;
                    case "existing":case "new":case "reserve":case "residential":case "stall":
                        if(izbaBuilt&&plot.Id=="Р3")outlines.OutlineWithEastGate(plot,.041f,RealmEarthIzbaArt.GateApproach(capital,izba).z);
                        else if((!palaceBuilt||plot.Id!="Б1")&&(!templeBuilt||plot.Id!="Т")&&(!atelierBuilt||plot.Id!="Б12")&&(!tavernBuilt||plot.Id!="Б13")&&(!pharmacyBuilt||plot.Id!="Б11")&&(!bakeryBuilt||plot.Id!="ПК-1")&&(!stableBuilt||plot.Id!="Б7")&&(!bathBuilt||plot.Id!="Бн")&&(!packhouseBuilt||plot.Id!="ПАК")&&(!exchangeBuilt||plot.Id!="РБ")&&(!towerBuilt||plot.Id!="ВБ")&&(!insuranceBuilt||plot.Id!="СТРАХ")&&(!dryTimberBuilt||plot.Id!="СК-1")&&(!dryBrickBuilt||plot.Id!="СК-2")&&(!archiveBuilt||plot.Id!="АРХ")&&(!treasuryBuilt||plot.Id!="Каз")&&(!waterEmbassyBuilt||plot.Id!="ВОД-П")&&(!skyEmbassyBuilt||plot.Id!="Н")&&(!westOfficeBuilt||plot.Id!="РУ1")&&(!marketOfficeBuilt||plot.Id!="РУ2")&&(!roadInnBuilt||plot.Id!="Кр")&&(!brickMerchantBuilt||plot.Id!="Б5")&&(!joinedLogBuilt||plot.Id!="Б8")&&(!darkChapelBuilt||plot.Id!="Ус")&&(!carvedCourtBuilt||plot.Id!="Остр")&&(!stoneGuestHallBuilt||plot.Id!="ПЗ-1"))outlines.Outline(plot,.041f);break;
                }
            }
            plaza.Attach("Two plazas and open trade rows",root,imperialPaving?imperialPaving:p.cobble);pads.Attach("Portal and landing foundations",root,p.plaster);garden.Attach("Approved garden beds",root,p.forest);upperGardenBed.Attach("Upper garden original surface",root,RealmEnvironmentArt.UpperGardenMeadow(p));outlines.Attach("Reserved plots awaiting authored structures",root,p.wall);
            // Planned civic sites are flat visual reservation pads, never
            // functional wells, defenses, new NPCs or collision barriers.
            foreach(var mark in RealmEarthCapitalLayout.PlannedMarkers){
                var q=Geometry.Cylinder("Reserved civic site "+mark.Id+" | "+mark.Name,root,V(mark.X,.035f,mark.Z),.38f,.06f,p.wall);
                q.GetComponent<Renderer>().shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            // The existing P1 action is now reached from the western palace
            // route through a clear 8m opening. Modest low physical perimeter
            // is only its foundation; dedicated authored rift architecture is
            // still pending and no new gate/guard mechanics are implied.
            var rift=RealmEarthCapitalLayout.Get("ПРВ-ПЛ");
            Geometry.Box("Rift plaza foundation rail",root,V(rift.X,.58f,rift.Z+rift.Depth*.5f),V(rift.Width,1.16f,.48f),p.wall,true);
            Geometry.Box("Rift plaza foundation rail",root,V(rift.X,.58f,rift.Z-rift.Depth*.5f),V(rift.Width,1.16f,.48f),p.wall,true);
            Geometry.Box("Rift plaza foundation rail",root,V(rift.X+rift.Width*.5f,.58f,rift.Z),V(.48f,1.16f,rift.Depth),p.wall,true);
            foreach(int side in new[]{-1,1})Geometry.Box("Rift plaza foundation rail",root,V(rift.X-rift.Width*.5f,.58f,rift.Z+side*10),V(.48f,1.16f,12),p.wall,true);
            // Reuse distinct imported assets WITHOUT enlarging doorways.
            if(!palaceBuilt)ImperialArchitecture.Palace(capital,Plot("Б1"),p,p.imperialTeal,p.roofTeal);
            if(RealmRussianArchitecture.TryBuildCapital(capital,p,out var buildings)){
                buildings[0].Root.transform.localPosition=Plot("Б3");
                buildings[1].Root.transform.localPosition=Plot("Б9");
                buildings[2].Root.transform.localPosition=Plot("Б10");
            }else{
                ImperialArt.Mansion(capital,Plot("Б3"),true,p);
                ImperialArt.Mansion(capital,Plot("Б9"),false,p);
                ImperialArt.Mansion(capital,Plot("Б10"),false,p);
            }
            if(RealmRussianArchitecture.TryBuildMansion(capital,p,out var residence))residence.Root.transform.localPosition=Plot("Б2");
            else ImperialArt.Mansion(capital,Plot("Б2"),true,p);
            if(RealmRussianArchitecture.TryBuildHotel(capital,p,out var hotel))hotel.Root.transform.localPosition=Plot("Б6");
            foreach(string k in new[]{"К1","К2","К3"})ImperialArt.Belfry(capital,Plot(k),p);
            RealmWorldArt.Fountain(capital,At(RealmEarthCapitalLayout.NorthFountain),p,p.wall,p.roofTeal);
            RealmEarthUrbanArt.TryBuildNorthPlaza(capital,p);
            RealmEarthUrbanArt.BuildBuildings(capital,p);
            RealmEarthOchreArt.TryBuild(capital,p,out _);
            if(!RealmEarthUrbanArt.TryBuildSouthPark(capital,p))RealmWorldArt.Fountain(capital,At(RealmEarthCapitalLayout.SouthFountain),p,p.wall,p.roofTeal);
            if(RealmEarthUrbanArt.TryBuildUpperGarden(capital,p,out var upperGarden))RealmEnvironmentArt.UpperGardenFlowers(upperGarden,p);
            // Real shared vegetation only within garden sites, never near flight
            // approach, road centre or future capital portal pads.
            int seed=93;foreach(var plot in RealmEarthCapitalLayout.Plots)if(plot.Kind=="garden"&&plot.Id.StartsWith("С",StringComparison.Ordinal)){
                foreach(int n in new[]{-1,0,1})
                    RealmLandscapeArt.Tree(root,p,V(plot.X+n*plot.Width*.26f,0,plot.Z+(plot.Id=="САД-3"?8.85f:plot.Depth*.15f)),seed++,4.8f,"linden");
            }
            foreach(var bridge in RealmEarthCapitalLayout.Bridges)foreach(int side in new[]{-1,1})
                foreach(int z in new[]{-18,18})ImperialArt.LanternPost(root,V(bridge.X+side*(bridge.Width*.5f+1.15f),0,z),p);
            // Zero interactables here: planned reserve sockets are purely
            // renderable ring pads; DemoWorld wires actual portal actions.
            foreach(var q in RealmEarthCapitalLayout.SmallTownReserves)
                Geometry.Cylinder("Inactive small-town portal reservation",root,At(q,.065f),2.2f,.13f,p.ivory);
            var lighting=Geometry.Group("Capital directional light",capital,Vector3.zero);lighting.transform.rotation=Quaternion.Euler(50,-35,0);
            var sun=lighting.AddComponent<Light>();sun.type=LightType.Directional;sun.color=new Color(1,.91f,.80f);sun.intensity=1.55f;sun.shadows=LightShadows.Hard;
        }
    }
}
