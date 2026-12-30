using System;
using System.Linq;
using System.Reflection;
using UnityEngine;
namespace SealUnity.Editor
{
    // Real native editor verification. Never substitute placeholder shapes
    // for a missing import: BuildPlayer fails if any of twelve FBXs, materials,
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
                // No obstacle outside of actual placed district/its structure.
                Check(!Occupied(root.transform.TransformPoint(new Vector3(0,.08f,-10))),"unchanged hero spawn");
            }finally{UnityEngine.Object.DestroyImmediate(root);Physics.SyncTransforms();}
            // The same builder used when the user enters the capital: proves
            // the actual Earth branch replaces the final ordinary residence only.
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
                Check(legacyHomes==0&&gardens==5&&real.transform.Find(RealmRussianArchitecture.MansionName),"only remaining ordinary residence replaced, same five original gardens");
                Physics.SyncTransforms();
                Check(!Occupied(real.transform.TransformPoint(RealmWorldArt.Spawn)),"actual capital entrance remains clear");
                Check(!Occupied(real.transform.TransformPoint(new Vector3(7.3f,.08f,15.2f)))&&!Occupied(real.transform.TransformPoint(new Vector3(17.2f,.08f,11))),"actual eastern fountain and garden passages remain open");
            }finally{UnityEngine.Object.DestroyImmediate(real);Physics.SyncTransforms();}
            // Invoke the existing restore entry point with a stale coordinate
            // which was outside the old 5.05m facade but inside new masonry.
            // No save files or production hero are touched.
            var restoreRoot=new GameObject("Mansion stale position isolated fixture");restoreRoot.transform.position=new Vector3(400,0,0);
            var gameFixture=new GameObject("Restore game fixture");gameFixture.SetActive(false);
            var heroFixture=new GameObject("Restore capsule fixture");
            try{
                Check(RealmRussianArchitecture.TryBuildMansion(restoreRoot.transform,p,out _),"actual mansion at Earth world offset 400");
                var game=gameFixture.AddComponent<DemoBootstrap>();var hero=heroFixture.AddComponent<FirstPersonHero>();var cc=heroFixture.GetComponent<CharacterController>();
                typeof(DemoBootstrap).GetProperty("Area").SetValue(game,DemoArea.EarthCapital);
                typeof(DemoBootstrap).GetProperty("Hero").SetValue(game,hero);
                typeof(FirstPersonHero).GetProperty("Body").SetValue(hero,cc);
                var spawn=restoreRoot.transform.TransformPoint(RealmWorldArt.Spawn);heroFixture.transform.position=spawn;
                Physics.SyncTransforms();Check(Occupied(new Vector3(415.2f,.12f,11)),"stale formerly free position now inside new masonry");
                typeof(DemoBootstrap).GetMethod("TryRestorePosition",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(game,new object[]{15.2f,11f,90f});
                Check(cc.enabled&&Vector3.Distance(heroFixture.transform.position,spawn)<.001f,"saved location blocked: existing actual restore keeps safe arrival");
            }finally{UnityEngine.Object.DestroyImmediate(heroFixture);UnityEngine.Object.DestroyImmediate(gameFixture);UnityEngine.Object.DestroyImmediate(restoreRoot);Physics.SyncTransforms();}
            Debug.Log("Russian architecture native smoke passed: 12 FBXs, 4 actual earth-capital buildings, material/LOD units, real trade gallery and smithy access, unchanged arrival routes.");
        }
    }
}
