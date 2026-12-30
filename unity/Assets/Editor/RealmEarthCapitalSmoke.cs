using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace SealUnity.Editor
{
    // Real editor entry through DemoWorld, including actual mesh colliders.
    public static class RealmEarthCapitalSmoke
    {
        static void Check(bool yes,string message){if(!yes)throw new InvalidOperationException("Earth capital foundation smoke: "+message);}
        public static void Verify(){
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(p,"native palette");
            var fixture=new GameObject("Isolated expanded Earth native entry");fixture.transform.position=new Vector3(22000,30,22000);
            try{
                var world=new DemoWorld(p);world.Build(fixture.transform);world.EnsureCapital(Kingdom.Earth);world.EnsureCapital(Kingdom.Sky);
                var earth=world.Capitals[0];var sky=world.Capitals[1];
                Check(earth.transform.localPosition.x==RealmEarthCapitalLayout.WorldOriginX&&sky.transform.localPosition.x==500,"isolated Earth and unchanged Sky origin");
                Check(!earth.activeSelf&&!sky.activeSelf,"existing lazy activation lifecycle");
                earth.SetActive(true);Physics.SyncTransforms();var root=earth.transform;
                Vector3 W(float x,float y,float z)=>root.TransformPoint(new Vector3(x,y,z));
                void Ground(float x,float z,float y,string what){
                    Check(Physics.Raycast(W(x,5,z),Vector3.down,out var hit,12,~0,QueryTriggerInteraction.Ignore)&&hit.collider.transform.IsChildOf(root),"actual physical ground "+what);
                    Check(Mathf.Abs(root.InverseTransformPoint(hit.point).y-y)<.035f,"native collider matches floor "+what);
                }
                bool Blocked(float x,float z)=>Physics.CheckCapsule(W(x,.36f,z),W(x,1.43f,z),.29f,~0,QueryTriggerInteraction.Ignore);
                Check(RealmEarthCapitalArt.IsExpanded(root),"new actual entry uses expanded art");
                foreach(var b in RealmEarthCapitalLayout.Bridges)foreach(float z in new[]{-32f,-20f,0f,20f,32f})Ground(b.X,z,RealmEarthCapitalLayout.BridgeTop,"bridge "+b.X+"/"+z);
                Ground(0,0,RealmEarthCapitalLayout.RiverBed,"no hidden terrain plane across river");
                Ground(0,17,RealmEarthCapitalLayout.BedHeight(17),"continuous sloped river bank");
                Ground(0,30,0,"north bank");Ground(0,-30,0,"south bank");
                foreach(float x in new[]{280f,395f})Ground(x,-19,RealmEarthCapitalLayout.BridgeTop,"walkable wharf");
                foreach(var g in RealmEarthCapitalLayout.LandGates)Check(!Blocked(g.X,g.Z),"clear gated corridor "+g.X+"/"+g.Z);
                Check(Blocked(0,350)&&Blocked(450,200)&&Blocked(-450,-200)&&Blocked(0,-350),"solid wall segments");
                Check(Blocked(-450,0)&&Blocked(450,0),"protected river boundary");
                Check(!Blocked(RealmEarthCapitalLayout.Spawn.X,RealmEarthCapitalLayout.Spawn.Z),"dry clear arrival");
                Check(!Blocked(RealmEarthCapitalLayout.Revive.X,RealmEarthCapitalLayout.Revive.Z),"dry clear revival");
                var map=RealmAtlasData.LocalDomain(DemoArea.EarthCapital);
                Check(map.xMin==-520&&map.xMax==520&&map.yMin==-450&&map.yMax==450,"outer map exact playable dimensions");
                var waterPixel=RealmAtlasRaster.EarthCapitalPixel(0,0);var bridgePixel=RealmAtlasRaster.EarthCapitalPixel(-40,0);
                Check(!waterPixel.Equals(bridgePixel),"river and walkable crossing distinct in actual map texture");
                Ground(371,-24,0,"planned actual river-port apron on dry bank");
                Ground(415,12,RealmEarthCapitalLayout.RiverBed,"reserved wet dock has water access, not imaginary deck");
                Ground(490,-200,0,"new outer east bypass remains dry and walkable");
                Check(RealmEarthCapitalLayout.OnRoad(490,-200)&&!Blocked(490,-200)&&!Blocked(428,-315)&&!Blocked(-290,372),"clear east, warehouse and airport road approach");
                Check(!Blocked(435,-25)&&!Blocked(-70,-366)&&!Blocked(-20,-394)&&!Blocked(405,-48),"relocated visual watch points and dry service/underground approach remain physically open");
                var transforms=root.GetComponentsInChildren<Transform>(true);
                var civics=transforms.Where(t=>t.name.StartsWith("Reserved civic site ",StringComparison.Ordinal)).ToArray();
                Check(civics.Length==RealmEarthCapitalLayout.PlannedMarkers.Count&&civics.All(t=>!t.GetComponent<Collider>()&&!t.GetComponent<DemoInteractable>()),"purely decorative civic/watch reservations, no gameplay or colliders");
                var street=transforms.Single(t=>t.name=="Approved imperial street network");
                var mesh=street.GetComponent<MeshFilter>().sharedMesh;var renderer=street.GetComponent<Renderer>();
                var patches=RealmEarthCapitalLayout.StreetSurface();
                Check(mesh&&mesh.vertexCount==patches.Count*4&&mesh.GetIndexCount(0)==(uint)(patches.Count*6)&&mesh.vertexCount<20000,"actual unified bounded street mesh");
                Check(renderer.sharedMaterial==(p.trail?p.trail:p.cobble)&&renderer.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off&&!street.GetComponent<Collider>(),"single material, no self-shadow or unintended road collider");
                var vertices=mesh.vertices;var uv=mesh.uv;var normals=mesh.normals;
                for(int v=0;v<vertices.Length;v++)Check(normals[v].y>.99f&&Mathf.Abs(uv[v].x-vertices[v].x*.45f)<.001f&&Mathf.Abs(uv[v].y-vertices[v].z*.45f)<.001f,"consistent road front winding and world-repeat UV");
                Check(transforms.Count(t=>t.name=="Walkable bridge deck")==4&&transforms.Count(t=>t.name=="Walkable river wharf")==2,"four bridge decks and two docks");
                Check(transforms.Count(t=>t.name=="Foundation watchtower volume")==12,"twelve physical tower foundations");
                var reservations=transforms.Where(t=>t.name=="Inactive small-town portal reservation").ToArray();
                Check(reservations.Length==8&&reservations.All(t=>!t.GetComponent<DemoInteractable>()),"eight future portal reservations without actions");
                Check(root.Find(RealmRussianArchitecture.DistrictName)&&root.Find(RealmRussianArchitecture.MansionName)&&root.Find(RealmRussianArchitecture.HotelName),"actual five imported buildings remain");
                var actions=root.GetComponentsInChildren<DemoInteractable>(true);
                Check(actions.Count(a=>a.action==DemoInteraction.SenateChoice)==3&&actions.Where(a=>a.action==DemoInteraction.SenateChoice).Select(a=>a.senateParty).Distinct().Count()==3,"all three existing Senate factions");
                Check(actions.Count(a=>a.action==DemoInteraction.Recruit)==1&&actions.Count(a=>a.action==DemoInteraction.Temple)==1&&actions.Count(a=>a.action==DemoInteraction.HuntingBoard)==1,"original recruiter, temple, hunt board");
                Check(actions.Count(a=>a.action==DemoInteraction.ToRealmDungeon)==1&&actions.Count(a=>a.action==DemoInteraction.ToTown)==1&&actions.Count(a=>a.action==DemoInteraction.ToRegion)==2,"all four old travel actions");
                var caps=actions.Where(a=>a.action==DemoInteraction.ToCapital).ToArray();
                Check(caps.Length==3&&caps.All(a=>a.targetRealm!=Kingdom.Earth)&&caps.Select(a=>a.targetRealm).Distinct().Count()==3,"three distinct capital destinations");
                Check(actions.Count(a=>a.action==DemoInteraction.ToEarthProvince)==1,"explicit reversible province exit");
                var landing=RealmEarthCapitalLayout.Get("Л");
                Ground(landing.X,landing.Z,0,"external landing beyond northern wall");
                Check(landing.Z-landing.Depth*.5f>RealmEarthCapitalLayout.HalfZ&&!Blocked(landing.X,landing.Z),"clear external landing");
                Check(Mathf.Abs(actions.Single(a=>a.action==DemoInteraction.ToRealmDungeon).transform.localPosition.z-320)<.01f,"P1 moved behind palace");
                Check(!Blocked(54,320)&&Blocked(72,336)&&Blocked(90,320),"open western approach and real low rift plaza perimeter");
                var marketFixture=new GameObject("Expanded capital resident fixture");marketFixture.SetActive(false);
                try{
                    var game=marketFixture.AddComponent<DemoBootstrap>();var economy=new RealmEconomy();
                    typeof(DemoBootstrap).GetProperty("Economy").SetValue(game,economy);typeof(DemoBootstrap).GetProperty("SceneWorld").SetValue(game,world);typeof(DemoBootstrap).GetField("palette",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,p);
                    Check(RealmRussianArchitecture.TryMarketMerchantStall(root,out var sellerLocal,out var sellerFacing)&&!Blocked(sellerLocal.x,sellerLocal.z),"relocated genuine market still has clear authored seller anchor");
                    var originalIds=economy.Npcs.Where(n=>n.Home==Kingdom.Earth||n.Profession==RealmProfession.Caravan).Select(n=>n.Id).OrderBy(n=>n).ToArray();
                    foreach(string id in originalIds.Where(id=>id!="earth_market")){var home=RealmEarthCapitalLayout.MerchantHome(id,new RealmEarthCapitalLayout.Point(0,0));Check(!Blocked(home.X,home.Z),"clear resident anchor "+id);}
                    typeof(DemoBootstrap).GetMethod("SpawnMarkets",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{Kingdom.Earth});Physics.SyncTransforms();
                    var actualIds=root.GetComponentsInChildren<RealmMarketActor>(true).Select(a=>a.name.Substring("Market actor ".Length)).OrderBy(n=>n).ToArray();
                    Check(actualIds.SequenceEqual(originalIds),"all existing economic identities exactly once");
                    var seller=root.Find("Market actor earth_market");Check(seller&&Vector3.Distance(seller.localPosition,sellerLocal)<.002f,"real relocated Savely entry point");
                    Check(root.GetComponentsInChildren<DemoInteractable>(true).Count(a=>a.action==DemoInteraction.AuctionHouse)==1,"one original auction, at approved square");
                    Check(root.Find("Auction house").localPosition==new Vector3(RealmEarthCapitalLayout.Auction.X,0,RealmEarthCapitalLayout.Auction.Z),"auction exact relocated anchor");
                    RealmTownActor.BindGuides(root,game,false);
                    Check(actions.Where(a=>a.action==DemoInteraction.SenateChoice).All(a=>a.GetComponent<RealmTownActor>()),"three existing Senate envoys have walk routines");
                }finally{UnityEngine.Object.DestroyImmediate(marketFixture);}
                var stream=Geometry.Group("Separate province gateway fixture",fixture.transform,new Vector3(RealmOpenWorldLayout.OriginX,0,0));
                var gate=world.BuildEarthProvinceGate(stream.transform);var marker=gate.GetComponent<DemoInteractable>();
                Check(marker&&marker.action==DemoInteraction.ToCapital&&marker.targetRealm==Kingdom.Earth,"old world gateway destination preserved");
                var q=fixture.transform.InverseTransformPoint(gate.transform.position);
                Check(Mathf.Abs(q.x-RealmEarthCapitalLayout.ProvincePortal.X)<.001f&&Mathf.Abs(q.z-RealmEarthCapitalLayout.ProvincePortal.Z)<.001f,"old province position");
            }finally{UnityEngine.Object.DestroyImmediate(fixture);Physics.SyncTransforms();}
            Debug.Log("Earth capital foundation native smoke passed: real entry, four bridges and walkable riverbed, portal identities, dry arrival, authored assets and isolated other realm.");
        }
    }
}
