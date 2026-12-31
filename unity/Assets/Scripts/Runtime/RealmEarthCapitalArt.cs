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
            var plaza=new FlatDraft();var pads=new FlatDraft();var garden=new FlatDraft();var upperGardenBed=new FlatDraft();var outlines=new FlatDraft();
            foreach(var plot in RealmEarthCapitalLayout.Plots){
                switch(plot.Kind){
                    case "plaza":case "market":plaza.Rect(plot.X,plot.Z,plot.Width,plot.Depth,.034f);break;
                    case "portal":case "landing":pads.Rect(plot.X,plot.Z,plot.Width,plot.Depth,.033f);outlines.Outline(plot,.046f);break;
                    case "garden":(plot.Id=="САД-3"?upperGardenBed:garden).Rect(plot.X,plot.Z,plot.Width,plot.Depth,.012f);break;
                    case "dock":if(plot.Id!="МД-В"&&!plot.Id.StartsWith("Причал",StringComparison.Ordinal))outlines.Outline(plot,.041f);break;
                    case "existing":case "new":case "reserve":case "residential":case "stall":
                        if(izbaBuilt&&plot.Id=="Р3")outlines.OutlineWithEastGate(plot,.041f,RealmEarthIzbaArt.GateApproach(capital,izba).z);
                        else if((!palaceBuilt||plot.Id!="Б1")&&(!templeBuilt||plot.Id!="Т")&&(!atelierBuilt||plot.Id!="Б12")&&(!tavernBuilt||plot.Id!="Б13"))outlines.Outline(plot,.041f);break;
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
            RealmEarthBrickMerchantArt.TryBuild(capital,p,out _);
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
