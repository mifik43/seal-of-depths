using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace SealUnity.Editor
{
    // Real native editor verification. Never substitute placeholder shapes
    // for a missing import: BuildPlayer fails if any of fifteen FBXs, materials,
    // alignment, collider or reserved access paths do not pass.
    public static class RealmRussianArchitectureSmoke
    {
        static void Check(bool yes,string what){if(!yes)throw new InvalidOperationException("Russian architecture native smoke: "+what);}
        static bool Occupied(Vector3 foot)
        {return Physics.CheckCapsule(foot+Vector3.up*.36f,foot+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
        static Vector3 P(RealmRussianArchitecture.Building b,float x,float y,float z)=>b.SourcePoint(x,y,z);
        static void Open(RealmRussianArchitecture.Building b,float x,float y,float z,string what)=>Check(!Occupied(P(b,x,y,z)),what);
        static void Blocked(RealmRussianArchitecture.Building b,float x,float y,float z,string what)=>Check(Occupied(P(b,x,y,z)),what);
        public static void Verify()
        {
            var p=Resources.Load<DemoPalette>("Generated/DemoPalette");Check(p,"palette");
            var root=new GameObject("Isolated Russian architecture probe");
            root.transform.position=new Vector3(19000,30,19000);
            try{
                Check(RealmRussianArchitecture.TryBuildCapital(root.transform,p,out var b),"actual native 3-building district");
                Check(b.Length==3,"three distinct buildings");Physics.SyncTransforms();
                int totalTris=0,allChecks=0;var footprints=new System.Collections.Generic.List<Vector4>();
                foreach(var house in b){
                    var levels=house.Lod.GetLODs();Check(levels.Length==3&&house.Lod.fadeMode==LODFadeMode.None,"three exclusive LOD tiers "+house.Kind);
                    long last=long.MaxValue;
                    foreach(var level in levels){
                        long tris=0;Check(level.renderers.Length>=10&&level.renderers.Length<=15,"bounded material groups "+house.Kind);
                        foreach(var renderer in level.renderers){
                            var mf=renderer.GetComponent<MeshFilter>();Check(mf&&mf.sharedMesh&&renderer.sharedMaterial,"native textured resource "+house.Kind);
                            Check(renderer.sharedMaterial.name.StartsWith("Russian architecture ",StringComparison.Ordinal),"source PBR identity");
                            if(!renderer.sharedMaterial.name.Contains("_glass")&&!renderer.sharedMaterial.name.Contains("_fire_orange"))
                                Check(renderer.sharedMaterial.GetTexture("_BaseMap"),"real mapped texture");
                            tris+=(long)mf.sharedMesh.GetIndexCount(0)/3;
                        }
                        Check(tris>2000&&tris<last&&tris<=60000,"LOD budget order "+house.Kind+" "+tris);
                        if(last==long.MaxValue)totalTris+=(int)tris;
                        last=tris;allChecks++;
                    }
                    var box=house.LocalBounds;
                    Check(box.size.x>5&&box.size.y>4&&box.size.z>4&&Mathf.Abs(box.min.y)<.06f,"grounded plausible metres "+house.Kind);
                    Check(house.Root.GetComponentsInChildren<BoxCollider>(true).Length>=5,"independent physical collisions");
                    Check(house.Root.GetComponentsInChildren<DemoInteractable>(true).Length==0,"no new trigger or duplicate quest identity");
                    Check(house.Scale>.79f&&house.Scale<1.01f,"uniform human-scale placement");
                    // Bounds after actual model orientation and scale; retain
                    // central merchant/NPC corridor |x| <= 6.5m.
                    float minX=float.PositiveInfinity,maxX=float.NegativeInfinity,minZ=float.PositiveInfinity,maxZ=float.NegativeInfinity;
                    foreach(float sx in new[]{-1f,1f})foreach(float sz in new[]{-1f,1f}){
                        var loc=root.transform.InverseTransformPoint(house.Root.transform.TransformPoint(box.center+Vector3.Scale(box.extents,new Vector3(sx,0,sz))));
                        minX=Mathf.Min(minX,loc.x);maxX=Mathf.Max(maxX,loc.x);minZ=Mathf.Min(minZ,loc.z);maxZ=Mathf.Max(maxZ,loc.z);
                    }
                    Check(minX>6.5f||maxX< -6.5f,"merchant and travel centre reserved "+house.Kind);
                    Check(minX> -32&&maxX<32&&minZ> -30&&maxZ<30,"inside capital "+house.Kind);
                    footprints.Add(new Vector4(minX,maxX,minZ,maxZ));
                    Debug.Log("Russian architecture bounds "+house.Kind+" "+minX+","+maxX+" / "+minZ+","+maxZ);
                }
                Check(totalTris<120000&&allChecks==9,"bounded combined pilot budget");
                for(int i=0;i<footprints.Count;i++)for(int j=i+1;j<footprints.Count;j++){
                    var a=footprints[i];var c=footprints[j];
                    Check(a.y+1<c.x||c.y+1<a.x||a.w+1<c.z||c.w+1<a.z,"pilot buildings have at least metre clearance");
                }
                // The old west fountain reaches x=-8.72; reserve a real walk
                // gap wider than two .33m hero radii.
                Check(footprints[1].y< -9.42f,"market/fountain pedestrian clearance");
                for(float x=-6.25f;x<=6.25f;x+=2.5f)for(int z=-24;z<=22;z+=2)
                    Check(!Occupied(root.transform.TransformPoint(new Vector3(x,.08f,z))),"old central route x="+x+" z="+z);
                var house0=b[0];Blocked(house0,-2,0,.5f,"closed house stays a genuine solid");
                BoxCollider cut=null;
                foreach(var c in house0.Root.GetComponentsInChildren<BoxCollider>(true))if(c.name.Contains("Residence left enclosed wing")){cut=c;break;}
                Check(cut,"physical house cutaway wall");
                var original=house0.Lod.GetLODs()[0].renderers[0].sharedMaterial;
                var cutaway=new RealmTacticalOcclusion();
                try{
                    cutaway.Begin();Check(cutaway.Handle(cut)&&cutaway.Count>=30&&cutaway.Count<=45,"bounded three-tier tactical cutaway");
                    cutaway.End(.10f);Check(cut.enabled&&house0.Lod.GetLODs()[0].renderers[0].sharedMaterial!=original,"view-only native material fade");
                }finally{cutaway.Reset();}
                Check(cut.enabled&&house0.Lod.GetLODs()[0].renderers[0].sharedMaterial==original,"native material and collision restored");
                Open(house0,-.23f,-5.50f,.1f,"house porch approach stays open");
                var market=b[1];
                // Deliberately stall-free third bay: enter a real clear arch
                // and walk under the gallery, without a solid box collider.
                foreach(float y in new[]{-3.20f,-2.62f,-2.0f,-1.2f,-.5f})
                    Open(market,-1.275f,y,.28f,"open trading arcade bay "+y);
                Blocked(market,-7.65f,-2.62f,.30f,"stone pier physically blocks");
                Blocked(market,-1.275f,2.52f,.30f,"market rear masonry physically blocks");
                // Actual corner customer space and native collision geometry.
                Check(RealmRussianArchitecture.TryMarketMerchantStall(root.transform,out var sellerLocal,out var sellerFacing),"actual market corner anchor available");
                var sellerFoot=market.SourcePoint(5.25f,-4.75f,0);var approach=market.SourcePoint(3.05f,-4.75f,0);
                Check(Vector3.Distance(root.transform.TransformPoint(sellerLocal),sellerFoot)<.0001f&&!Occupied(sellerFoot)&&!Occupied(approach),"real corner NPC capsule and customer approach clear");
                Check(Vector3.Dot(root.transform.TransformDirection(sellerFacing*Vector3.forward),(market.SourcePoint(4.25f,-4.75f,0)-sellerFoot).normalized)>.999f,"market merchant orientation faces courtyard");
                // Run the same SpawnMarkets entry used on the phone, on the
                // actual imported market. Exactly one existing economy ID;
                // no duplicate stall rotas or overlapping casks.
                var gameRoot=new GameObject("Market seller native fixture");gameRoot.SetActive(false);
                try{
                    var game=gameRoot.AddComponent<DemoBootstrap>();var economy=new RealmEconomy();var world=new DemoWorld(p);world.Capitals[0]=root;
                    typeof(DemoBootstrap).GetProperty("Economy").SetValue(game,economy);typeof(DemoBootstrap).GetProperty("SceneWorld").SetValue(game,world);typeof(DemoBootstrap).GetField("palette",BindingFlags.Instance|BindingFlags.NonPublic).SetValue(game,p);
                    typeof(DemoBootstrap).GetMethod("SpawnMarkets",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{Kingdom.Earth});Physics.SyncTransforms();
                    var seller=root.transform.Find("Market actor earth_market");Check(seller&&Vector3.Distance(seller.position,sellerFoot)<.0001f,"existing Savely moved to exact corner, actual game entry");
                    var sellers=root.GetComponentsInChildren<RealmMarketActor>(true).Where(a=>a.name=="Market actor earth_market").ToArray();Check(sellers.Length==1,"one original market actor");
                    var items=seller.GetComponentsInChildren<DemoInteractable>(true);var item=items.Single(x=>x.npcId=="earth_market"&&x.gameObject.activeInHierarchy);Check(item.action==DemoInteraction.Craftsman&&items.Length==2&&seller.GetComponentsInChildren<RealmTownActor>(true).Length==1,"same working trade ID and absence notice");
                    Check(seller.Find("Stationary workplace").childCount==0,"author-made counter and produce replace duplicated cask props");
                    var eye=approach+Vector3.up*1.6f;Check(Vector3.Distance(eye,item.InteractionPoint)<3.15f&&game.ClearSight(eye,item.InteractionPoint,gameRoot.transform,item.transform),"actual first-person customer reach and clear sight beside counter");
                    var direction=item.InteractionPoint-eye;var hits=Physics.RaycastAll(eye,direction.normalized,3.15f,~0,QueryTriggerInteraction.Collide);Array.Sort(hits,(a,b)=>a.distance.CompareTo(b.distance));
                    DemoInteractable picked=null;foreach(var hit in hits){var found=hit.collider.GetComponentInParent<DemoInteractable>();if(found){picked=found;break;}if(!hit.collider.isTrigger)break;}
                    Check(picked==item,"actual first-person selection finds merchant before solid environment");
                }finally{
                    // Do not leave real actor colliders in the subsequent
                    // building probes in this same isolated test fixture.
                    foreach(var actor in root.GetComponentsInChildren<RealmMarketActor>(true))UnityEngine.Object.DestroyImmediate(actor.gameObject);
                    var auction=root.transform.Find("Auction house");if(auction)UnityEngine.Object.DestroyImmediate(auction.gameObject);
                    UnityEngine.Object.DestroyImmediate(gameRoot);Physics.SyncTransforms();
                }
                var smith=b[2];foreach(float y in new[]{-4.25f,-3.72f,-3.18f,-2.9f,-2.45f})
                    Open(smith,-.45f,y,y<=-4.0f?.06f:y<=-3.46f?.25f:y<=-3.02f?.45f:.53f,"walkable forge entry "+y);
                Blocked(smith,-2.65f,-2.9f,.53f,"brick facade beside forge entrance");
                Blocked(smith,-.45f,.25f,.53f,"forge pedestal physical");
                Check(RealmRussianArchitecture.TryBuildMansion(root.transform,p,out var mansion),"independently mounted fourth merchant residence");
                var levelsM=mansion.Lod.GetLODs();var expectedM=new[]{53988,19816,8692};
                Check(levelsM.Length==3&&Mathf.Abs(mansion.Scale-.9f)<.001f,"actual mansion LOD and human-scale opening");
                for(int tier=0;tier<3;tier++){
                    long tris=0;Check(levelsM[tier].renderers.Length==13,"new unique mansion materials");
                    foreach(var rr in levelsM[tier].renderers){var mf=rr.GetComponent<MeshFilter>();Check(mf&&mf.sharedMesh&&rr.sharedMaterial&&rr.sharedMaterial.name.StartsWith("Russian architecture mansion_",StringComparison.Ordinal),"real native mansion PBR");tris+=(long)mf.sharedMesh.GetIndexCount(0)/3;}
                    Check(tris>=expectedM[tier]*.99f&&tris<=expectedM[tier],"native mansion exact source budget");
                }
                // Actual world bounds preserve the pedestrian corridor and
                // clearance from the unchanged eastern fountain and planters.
                var mb=mansion.LocalBounds;var ma0=root.transform.InverseTransformPoint(mansion.Root.transform.TransformPoint(mb.min));var ma1=root.transform.InverseTransformPoint(mansion.Root.transform.TransformPoint(mb.max));
                float minMX=Mathf.Min(ma0.x,ma1.x),maxMX=Mathf.Max(ma0.x,ma1.x),minMZ=Mathf.Min(ma0.z,ma1.z),maxMZ=Mathf.Max(ma0.z,ma1.z);
                Check(minMX>7.7f&&maxMX<16.3f&&minMZ>7f&&maxMZ<15f,"actual grounded mansion footprint");
                float fx=Mathf.Max(0,minMX-7.3f),fz=Mathf.Max(0,17-maxMZ);
                Check(Mathf.Sqrt(fx*fx+fz*fz)-1.42f>.66f&&20.25f-maxMX>4f,"visual gap > hero diameter from fountain and >4m to garden");
                foreach(var oldFootprint in footprints)Check(oldFootprint.y+1<minMX||maxMX+1<oldFootprint.x||oldFootprint.w+1<minMZ||maxMZ+1<oldFootprint.z,"new house isolated from each existing district building");
                Physics.SyncTransforms();Check(mansion.Root.GetComponentsInChildren<DemoInteractable>(true).Length==0,"closed residence no new trigger");
                foreach(float y in new[]{-5.45f,-5.00f,-4.58f,-4.24f,-3.85f})Open(mansion,-2.9f,y,y<=-5.15f?0:y<=-4.78f?.19f:y<=-4.42f?.38f:.57f,"leading capsule clears exact new doorstep tread "+y);
                Blocked(mansion,-2.9f,-3.4f,.57f,"closed door still physically solid");
                for(float x=-6.25f;x<=6.25f;x+=2.5f)for(int z=-24;z<=22;z+=2)Check(!Occupied(root.transform.TransformPoint(new Vector3(x,.08f,z))),"central route after mansion");
                Check(!Occupied(root.transform.TransformPoint(new Vector3(7.3f,.08f,15.2f)))&&!Occupied(root.transform.TransformPoint(new Vector3(17.2f,.08f,11))),"clear east fountain/garden approach");
                Check(RealmRussianArchitecture.TryBuildHotel(root.transform,p,out var hotel),"independent fifth brick corner hotel");
                var tiersH=hotel.Lod.GetLODs();var expectedH=new[]{51128,19532,8512};var groupsH=new[]{13,13,12};
                Check(tiersH.Length==3&&hotel.Lod.fadeMode==LODFadeMode.None&&Mathf.Abs(hotel.Scale-.9f)<.001f,"real hotel LODs and human scale");
                for(int tier=0;tier<3;tier++){
                    long tris=0;Check(tiersH[tier].renderers.Length==groupsH[tier],"hotel unique material groups");
                    foreach(var rr in tiersH[tier].renderers){
                        var mf=rr.GetComponent<MeshFilter>();Check(mf&&mf.sharedMesh&&rr.sharedMaterial&&rr.sharedMaterial.name.StartsWith("Russian architecture hotel_",StringComparison.Ordinal),"actual native hotel PBR identity");
                        if(!rr.sharedMaterial.name.EndsWith("_glass",StringComparison.Ordinal)&&!rr.sharedMaterial.name.EndsWith("_flower",StringComparison.Ordinal)&&!rr.sharedMaterial.name.EndsWith("_warm",StringComparison.Ordinal))Check(rr.sharedMaterial.GetTexture("_BaseMap"),"real hotel textured PBR slot");
                        tris+=(long)mf.sharedMesh.GetIndexCount(0)/3;
                    }
                    Check(tris>=expectedH[tier]*.99f&&tris<=expectedH[tier],"exact imported hotel triangle budgets");
                }
                var hb=hotel.LocalBounds;var ha=root.transform.InverseTransformPoint(hotel.Root.transform.TransformPoint(hb.min));var hz=root.transform.InverseTransformPoint(hotel.Root.transform.TransformPoint(hb.max));
                float hx0=Mathf.Min(ha.x,hz.x),hx1=Mathf.Max(ha.x,hz.x),hz0=Mathf.Min(ha.z,hz.z),hz1=Mathf.Max(ha.z,hz.z);
                Check(Mathf.Abs(hb.min.y)<.06f&&Mathf.Abs(hb.size.y-9f)<.02f,"grounded actual hotel metre bounds");
                Check(hx0>18.8f&&hx1<27.2f&&hz0>17f&&hz1<27f,"north-east hotel separate from old capital footprint and playable edge");
                Check(hx0-maxMX>2.5f&&hz0-maxMZ>2f,"hotel isolated from existing green mansion");
                foreach(var oldFootprint in footprints)Check(oldFootprint.y+1<hx0||hx1+1<oldFootprint.x||oldFootprint.w+1<hz0||hz1+1<oldFootprint.z,"hotel separated from original three authored buildings");
                Check(RealmRussianArchitecture.ReserveHotelGround(hx0,hz0)&&RealmRussianArchitecture.ReserveHotelGround(hx1,hz1)&&!RealmRussianArchitecture.ReserveHotelGround(22,9),"only art footprint reserved, not east garden");
                Vector3 HotelPoint(float x,float y,float z)=>hotel.SourcePoint(3.79f+(x-y)*.70710678f,-2.84f+(x+y)*.70710678f,z);
                Physics.SyncTransforms();Check(hotel.Root.GetComponentsInChildren<DemoInteractable>(true).Length==0,"closed hotel adds no NPC, quest, or trigger");
                foreach(var step in new[]{new Vector2(-2.05f,0),new Vector2(-1.69f,0),new Vector2(-1.40f,.19f),new Vector2(-1.06f,.38f),new Vector2(-.70f,.57f),new Vector2(-.46f,.57f)})
                    Check(!Occupied(HotelPoint(0,step.x,step.y)),"actual diagonal hotel porch access "+step.x);
                Check(Occupied(HotelPoint(0,-.10f,.57f)),"closed angled hotel door physically closed");
                Blocked(hotel,0,0,.1f,"hotel main closed body");
                Blocked(hotel,4,1,.1f,"hotel side body");
                Blocked(hotel,-.81f,-4.42f,0,"actual bench collidable");
                var entry=root.transform.InverseTransformPoint(HotelPoint(0,-2.05f,0));
                for(float x=16.8f;x<entry.x;x+=.2f)Check(!Occupied(root.transform.TransformPoint(new Vector3(x,.08f,entry.z))),"actual clear approach from inner courtyard");
                var hotelWall=hotel.Root.GetComponentsInChildren<BoxCollider>(true).First(c=>c.name.Contains("Hotel closed main masonry"));
                var hotelMat=tiersH[0].renderers[0].sharedMaterial;var hotelCutaway=new RealmTacticalOcclusion();
                try{hotelCutaway.Begin();Check(hotelCutaway.Handle(hotelWall)&&hotelCutaway.Count==38,"bounded native hotel cutaway covers all actual tiers");hotelCutaway.End(.10f);Check(hotelWall.enabled&&tiersH[0].renderers[0].sharedMaterial!=hotelMat,"hotel cutaway visual only");}finally{hotelCutaway.Reset();}
                Check(hotelWall.enabled&&tiersH[0].renderers[0].sharedMaterial==hotelMat,"hotel collision and material restored");
                for(float x=-6.25f;x<=6.25f;x+=2.5f)for(int z=-24;z<=22;z+=2)Check(!Occupied(root.transform.TransformPoint(new Vector3(x,.08f,z))),"old central route after hotel");
                // No obstacle outside of actual placed district/its structure.
                Check(!Occupied(root.transform.TransformPoint(new Vector3(0,.08f,-10))),"unchanged hero spawn");
            }finally{UnityEngine.Object.DestroyImmediate(root);Physics.SyncTransforms();}
            // Legacy compact art builder: retain native verification of earlier authored assets;
            // actual expanded capital entry is verified separately in RealmEarthCapitalSmoke.
            var real=new GameObject("Isolated actual earth capital entry probe");real.transform.position=new Vector3(19500,30,19500);
            try{
                RealmWorldArt.Build(real.transform,p,RealmWorldArt.Earth);
                var district=real.transform.Find(RealmRussianArchitecture.DistrictName);
                Check(district&&district.childCount==3,"real capital uses pilot");
                int legacyHomes=0,gardens=0;
                foreach(Transform child in real.transform){
                    if(child.name.StartsWith("Detailed imperial structure arch_house_",StringComparison.Ordinal))legacyHomes++;
                    if(child.name=="Formal garden of the court")gardens++;
                }
                Check(legacyHomes==0&&gardens==5&&real.transform.Find(RealmRussianArchitecture.MansionName)&&real.transform.Find(RealmRussianArchitecture.HotelName),"all four prior authored buildings preserved plus independent hotel, same five original gardens");
                Physics.SyncTransforms();
                Check(!Occupied(real.transform.TransformPoint(RealmWorldArt.Spawn)),"actual capital entrance remains clear");
                Check(!Occupied(real.transform.TransformPoint(new Vector3(7.3f,.08f,15.2f)))&&!Occupied(real.transform.TransformPoint(new Vector3(17.2f,.08f,11))),"actual eastern fountain and garden passages remain open");
                Check(!Occupied(real.transform.TransformPoint(new Vector3(17.1f,.08f,22)))&&!Occupied(real.transform.TransformPoint(new Vector3(28.3f,.08f,22))),"actual real town north-east hotel both approach alleys open");
            }finally{UnityEngine.Object.DestroyImmediate(real);Physics.SyncTransforms();}
            // Invoke the existing restore entry point with a stale coordinate
            // which was outside the old 5.05m facade but inside new masonry.
            // No save files or production hero are touched.
            var restoreRoot=new GameObject("Mansion stale position isolated fixture");restoreRoot.transform.position=new Vector3(RealmEarthCapitalLayout.WorldOriginX,0,100);
            var gameFixture=new GameObject("Restore game fixture");gameFixture.SetActive(false);
            var heroFixture=new GameObject("Restore capsule fixture");
            try{
                Check(RealmRussianArchitecture.TryBuildMansion(restoreRoot.transform,p,out _)&&RealmRussianArchitecture.TryBuildHotel(restoreRoot.transform,p,out _),"actual mansion and hotel at isolated Earth world offset");
                var game=gameFixture.AddComponent<DemoBootstrap>();var hero=heroFixture.AddComponent<FirstPersonHero>();var cc=heroFixture.GetComponent<CharacterController>();
                typeof(DemoBootstrap).GetProperty("Area").SetValue(game,DemoArea.EarthCapital);
                typeof(DemoBootstrap).GetProperty("Hero").SetValue(game,hero);
                typeof(FirstPersonHero).GetProperty("Body").SetValue(hero,cc);
                var spawn=restoreRoot.transform.TransformPoint(RealmWorldArt.Spawn);heroFixture.transform.position=spawn;
                Physics.SyncTransforms();Check(Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX+15.2f,.12f,111)),"stale formerly free position now inside new masonry");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{15.2f,111f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"saved location blocked by mansion: existing actual restore keeps safe arrival");
                Check(Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX+23f,.12f,122)),"stale empty-plot position now inside actual hotel");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{23f,122f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"saved location blocked by hotel: existing actual restore keeps safe arrival");
                RealmEarthUrbanArt.BuildBuildings(restoreRoot.transform,p);Physics.SyncTransforms();
                foreach(var newSite in new[]{new Vector2(270,268),new Vector2(254,-42)}){
                    Check(RealmEarthCapitalLayout.SavePosition(newSite.x,newSite.y)&&Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX+newSite.x,.12f,newSite.y)),"previously valid site now occupied by actual approved urban architecture");
                    typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{newSite.x,newSite.y,90f});
                    Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"new house/shop blocked save location retains safe arrival");
                }
                Check(RealmEarthPalaceArt.TryBuild(restoreRoot.transform,new Vector3(-40,0,175),p),"new full palace at actual isolated offset");
                Physics.SyncTransforms();
                Check(RealmEarthCapitalLayout.SavePosition(-87.5f,261.25f)&&Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX-87.5f,.12f,261.25f)),"old free B1 west wing site now occupied");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{-87.5f,261.25f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"new palace blocked save location retains safe arrival");
                Check(RealmEarthOchreArt.TryBuild(restoreRoot.transform,p,out _),"actual R1 site at isolated restore offset");
                Physics.SyncTransforms();
                Check(RealmEarthCapitalLayout.SavePosition(-380,-168)&&Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX-380,.12f,-168)),"old free residential plot now occupied by actual closed body");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{-380f,-168f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"new R1 blocked save retains safe arrival");
                Check(RealmEarthBrickMerchantArt.TryBuild(restoreRoot.transform,p,out _),"actual B5 site at isolated restore offset");
                Physics.SyncTransforms();
                Check(RealmEarthCapitalLayout.SavePosition(372,210)&&Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX+372,.12f,210)),"old free B5 site now occupied by actual closed body");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{372f,210f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"new B5 blocked save retains safe arrival");
                Check(RealmEarthUrbanArt.TryBuildUpperGarden(restoreRoot.transform,p,out _),"actual upper garden fixture at inherited restore offset");
                Physics.SyncTransforms();
                Check(RealmEarthCapitalLayout.SavePosition(404,270f)&&Occupied(new Vector3(RealmEarthCapitalLayout.WorldOriginX+404,.12f,270f)),"old free upper garden site now occupied by actual bench");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{404f,270f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"new garden bench blocked save retains safe arrival");


            }finally{UnityEngine.Object.DestroyImmediate(heroFixture);UnityEngine.Object.DestroyImmediate(gameFixture);UnityEngine.Object.DestroyImmediate(restoreRoot);Physics.SyncTransforms();}
            Debug.Log("Russian architecture native smoke passed: 15 FBXs, 5 actual earth-capital buildings, material/LOD units, real trade gallery and smithy access, unchanged arrival routes.");
        }
    }
}
