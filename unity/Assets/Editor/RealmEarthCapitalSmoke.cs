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
                Check(RealmEarthPaving.TryGet(p,out var paving)&&renderer.sharedMaterial==paving&&renderer.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off&&!street.GetComponent<Collider>(),"actual single original paving material, no self-shadow or unintended road collider");
                Check(paving.name==RealmEarthPaving.MaterialName&&paving.IsKeywordEnabled("_NORMALMAP")&&paving.IsKeywordEnabled("_METALLICSPECGLOSSMAP")&&paving.GetFloat("_Metallic")==0&&paving.GetFloat("_Smoothness")==1&&paving.GetFloat("_BumpScale")==1,"actual original non-metallic PBR semantics");
                var tileScale=paving.GetTextureScale("_BaseMap");Check(Mathf.Abs(tileScale.x*.45f*2.68f-1)<.0001f&&Mathf.Abs(tileScale.y*.45f*3f-1)<.0001f,"actual metre tile over unchanged street UV");
                foreach(var role in new[]{new[]{"albedo","_BaseMap"},new[]{"normal","_BumpMap"},new[]{"metal","_MetallicGlossMap"}}){
                    string resource="earth_imperial_paving_"+role[0];var mapTexture=paving.GetTexture(role[1]);
                    Check(mapTexture&&mapTexture.name==resource&&mapTexture.width==1024&&mapTexture.height==1024,"exact original native texture "+resource);
                    var importer=UnityEditor.AssetImporter.GetAtPath("Assets/Resources/Textures/"+resource+".png")as UnityEditor.TextureImporter;
                    Check(importer&&importer.maxTextureSize==1024&&importer.mipmapEnabled&&importer.wrapMode==TextureWrapMode.Repeat&&importer.anisoLevel==4&&importer.sRGBTexture==(role[0]=="albedo")&&importer.textureType==(role[0]=="normal"?UnityEditor.TextureImporterType.NormalMap:UnityEditor.TextureImporterType.Default),"native texture import semantics "+resource);
                    var android=importer.GetPlatformTextureSettings("Android");
                    Check(android.overridden&&android.maxTextureSize==1024&&android.format==UnityEditor.TextureImporterFormat.ASTC_6x6&&!android.allowsAlphaSplitting,"native mobile texture budget "+resource);
                }
                Check(p.trail.GetTexture("_BaseMap").name=="trail_albedo"&&p.cobble.GetTexture("_BaseMap").name=="cobble_albedo","old palettes untouched");
                Check(transforms.Single(t=>t.name=="Two plazas and open trade rows").GetComponent<Renderer>().sharedMaterial==paving,"one material shared with existing plazas");
                foreach(var deck in transforms.Where(t=>t.name=="Walkable bridge deck")){
                    var deckMesh=deck.GetComponent<MeshFilter>().sharedMesh;var collider=deck.GetComponent<BoxCollider>();
                    Check(deckMesh&&deckMesh.vertexCount==24&&deckMesh.GetIndexCount(0)==36&&collider&&collider.size==Vector3.one&&deck.GetComponent<Renderer>().sharedMaterial==paving,"same physical cube and actual shared original paving");
                    var dv=deckMesh.vertices;var dn=deckMesh.normals;var du=deckMesh.uv;
                    for(int i=0;i<dv.Length;i++){
                        var local=deck.localPosition+Vector3.Scale(dv[i],deck.localScale);var expected=RealmEarthPaving.BridgeUv(local,dn[i]);
                        Check(Mathf.Abs(du[i].x-expected.x)<.001f&&Mathf.Abs(du[i].y-expected.y)<.001f,"real metre-deck UV");
                    }
                }
                var vertices=mesh.vertices;var uv=mesh.uv;var normals=mesh.normals;
                for(int v=0;v<vertices.Length;v++)Check(normals[v].y>.99f&&Mathf.Abs(uv[v].x-vertices[v].x*.45f)<.001f&&Mathf.Abs(uv[v].y-vertices[v].z*.45f)<.001f,"consistent road front winding and world-repeat UV");
                Check(transforms.Count(t=>t.name=="Walkable bridge deck")==4&&transforms.Count(t=>t.name=="Walkable river wharf")==2,"four bridge decks and two docks");
                Check(transforms.Count(t=>t.name=="Foundation watchtower volume")==12,"twelve physical tower foundations");
                var reservations=transforms.Where(t=>t.name=="Inactive small-town portal reservation").ToArray();
                Check(reservations.Length==8&&reservations.All(t=>!t.GetComponent<DemoInteractable>()),"eight future portal reservations without actions");
                Check(root.Find(RealmRussianArchitecture.DistrictName)&&root.Find(RealmRussianArchitecture.MansionName)&&root.Find(RealmRussianArchitecture.HotelName),"actual five imported buildings remain");
                // Actual new native FBX mounts at the existing expanded Earth entry.
                var modern=root.Find(RealmEarthUrbanArt.Residence);var timber=root.Find(RealmEarthUrbanArt.Shop);var park=root.Find(RealmEarthUrbanArt.Park);
                Check(modern&&timber&&park,"distinct B4 residence, R2 shop and PL2 park");
                Check(modern.localPosition==RealmEarthUrbanArt.ResidencePosition&&timber.localPosition==RealmEarthUrbanArt.ShopPosition&&park.localPosition==RealmEarthUrbanArt.FountainPosition,"exact approved placement");
                var tiers=modern.GetComponentsInChildren<LODGroup>(true).Concat(timber.GetComponentsInChildren<LODGroup>(true)).Concat(park.GetComponentsInChildren<LODGroup>(true)).ToArray();
                Check(tiers.Length==15&&park.childCount==13,"two unique buildings, one southern fountain, four benches and eight lamps");
                Check(root.GetComponentsInChildren<Transform>(true).Count(t=>t.name=="Carved fountain")==1,"old north fountain retained, southern genuinely replaced");
                Check(park.GetComponentsInChildren<Light>(true).Length==0,"park lamps are emissive, not 8 dynamic point lights");
                foreach(var tier in tiers){
                    var levels=tier.GetLODs();Check(levels.Length==3,"three original source LODs");
                    long previous=long.MaxValue;
                    for(int i=0;i<levels.Length;i++){
                        long count=0;
                        foreach(var rr in levels[i].renderers){
                            var mf=rr.GetComponent<MeshFilter>();Check(mf&&mf.sharedMesh&&rr.sharedMaterial,"native mesh and PBR");
                            count+=(long)mf.sharedMesh.GetIndexCount(0)/3;
                            var m=rr.sharedMaterial;bool transparent=m.name.EndsWith("fountain_water",StringComparison.Ordinal)||m.name.EndsWith("fountain_waterlight",StringComparison.Ordinal)||m.name.EndsWith("lamp_amber_glass",StringComparison.Ordinal);
                            if(transparent){
                                float alpha=m.name.EndsWith("fountain_water",StringComparison.Ordinal)?.59f:m.name.EndsWith("fountain_waterlight",StringComparison.Ordinal)?.40f:.65f;
                                Check(Mathf.Abs(m.GetColor("_BaseColor").a-alpha)<.002f&&m.renderQueue==3000&&m.GetFloat("_Surface")==1&&m.GetFloat("_ZWrite")==0&&m.GetFloat("_SrcBlend")==5&&m.GetFloat("_DstBlend")==10&&m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")&&rr.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,"real transparent water/glass material and no opaque shadow");
                            }else Check(m.renderQueue<3000,"opaque original stone/wood/metal");
                        }
                        Check(count>0&&count<previous&&count<=60000,"native urban triangle budget");previous=count;
                    }
                    Check(tier.GetComponentsInChildren<BoxCollider>(true).Length>0,"visible solid volumes get separate actual collider");
                }
                var benches=park.GetComponentsInChildren<LODGroup>(true).Where(x=>x.name=="Russian bench").ToArray();
                var lamps=park.GetComponentsInChildren<LODGroup>(true).Where(x=>x.name=="Russian lamp").ToArray();
                Check(benches.Length==4&&lamps.Length==8,"furniture quantities");
                foreach(var group in new[]{benches,lamps}){
                    var first=group[0].GetLODs()[0].renderers[0];var meshId=first.GetComponent<MeshFilter>().sharedMesh;
                    Check(group.All(g=>g.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh==meshId&&g.GetLODs()[0].renderers[0].sharedMaterial==first.sharedMaterial),"repeated furniture shares one native mesh and material");
                }
                Check(Blocked(270,168)&&Blocked(254,-142)&&Blocked(-125,-120),"new visible solid interiors reject stale position");
                for(int sample=0;sample<36;sample++){
                    float a=sample*Mathf.PI/18;
                    Check(Blocked(-125+2.2f*Mathf.Cos(a),-120+2.2f*Mathf.Sin(a)),"continuous actual low stone rim");
                    Check(!Blocked(-125+3.1f*Mathf.Cos(a),-120+3.1f*Mathf.Sin(a)),"clear actual path just beyond visible basin");
                }

                foreach(var urbanApproach in new[]{new Vector2(270,159),new Vector2(254,-151),new Vector2(-125,-128),new Vector2(-117,-120),new Vector2(-133,-120),new Vector2(-125,-112)})Check(!Blocked(urbanApproach.x,urbanApproach.y),"clear actual urban approaches "+urbanApproach);
                foreach(var benchPoint in new[]{new Vector2(-119,-114),new Vector2(-131,-114),new Vector2(-119,-126),new Vector2(-131,-126)})Check(Blocked(benchPoint.x,benchPoint.y),"visible bench collision "+benchPoint);
                Check(!modern.GetComponentInChildren<DemoInteractable>()&&!timber.GetComponentInChildren<DemoInteractable>()&&!park.GetComponentInChildren<DemoInteractable>(),"architecture only, no unapproved new interaction");
                // Quiet upper garden, distinct from the fountain ensemble.
                var upperGarden=root.Find(RealmEarthUrbanArt.UpperGarden);Check(upperGarden&&upperGarden.localPosition==RealmEarthUrbanArt.UpperGardenPosition,"actual approved upper garden anchor");
                var upperGroups=upperGarden.GetComponentsInChildren<LODGroup>(true);
                Check(upperGroups.Length==4&&upperGroups.Count(g=>g.name=="Russian bench")==2&&upperGroups.Count(g=>g.name=="Russian lamp")==2,"exactly two benches, two lamps, no new fountain");
                Check(Enumerable.Range(0,3).Select(i=>upperGroups.Sum(g=>g.GetLODs()[i].renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3))).SequenceEqual(new long[]{20456,9912,3824}),"exact actual upper furniture tiers");
                foreach(var pair in new[]{"Russian bench","Russian lamp"}){
                    var oldGroup=park.GetComponentsInChildren<LODGroup>(true).First(g=>g.name==pair);
                    Check(upperGroups.Where(g=>g.name==pair).All(g=>g.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh==oldGroup.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh&&g.GetLODs()[0].renderers[0].sharedMaterial==oldGroup.GetLODs()[0].renderers[0].sharedMaterial),"native shared furniture meshes and materials with southern park");
                }
                var flowers=upperGarden.Find("Upper garden original batched flowerbeds");Check(flowers&&flowers.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3==1056&&flowers.GetComponent<MeshCollider>()==null,"actual one batched blade and petal geometry, no collider or new path mesh");
                var gardenFerns=upperGarden.GetComponentsInChildren<Transform>(true).Where(t=>t.name.StartsWith("Upper garden original fern ",StringComparison.Ordinal)).ToArray();
                Check(gardenFerns.Length==4&&gardenFerns.All(f=>f.GetComponentsInChildren<Collider>(true).Length==0),"four real original ferns, no invisible plant collisions");
                Check(gardenFerns.Sum(f=>f.GetComponentsInChildren<MeshFilter>(true).Sum(m=>(long)m.sharedMesh.GetIndexCount(0)/3))==3136,"exact native fern budget");
                Check(upperGarden.GetComponentsInChildren<Light>(true).Length==0&&!upperGarden.GetComponentInChildren<DemoInteractable>(),"no dynamic lamp or new service");
                foreach(var site in new[]{RealmEarthUrbanArt.GardenBenchA,RealmEarthUrbanArt.GardenBenchB,RealmEarthUrbanArt.GardenLampA,RealmEarthUrbanArt.GardenLampB})Check(Blocked(399+site.x,169+site.z),"actual physical furniture collision");
                for(float z=165;z<=178;z+=1)for(float x=413;x<=420;x+=1)Check(!Blocked(x,z),"actual east avenue and clear grass approach");
                for(float x=402;x<=420;x+=1)Check(!Blocked(x,166),"actual central garden crossover");
                foreach(float x in new[]{404f,409f})Check(!Blocked(x,172),"actual usable open bench anterior side");
                Ground(413,166,0,"unchanged true garden ground without extra floor mesh");
                var upperSurface=root.Find(RealmEarthCapitalArt.PlanRoot).Find("Upper garden original surface");
                Check(upperSurface&&upperSurface.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3==2&&upperSurface.GetComponent<Collider>()==null,"same original two-triangle garden surface, no overlay or new physics");
                var upperMat=upperSurface.GetComponent<Renderer>().sharedMaterial;
                Check(upperMat.GetTexture("_BaseMap")==Resources.Load<Texture2D>("Textures/province_meadow_albedo")&&upperMat.GetTexture("_BumpMap")==Resources.Load<Texture2D>("Textures/province_meadow_normal")&&upperMat.IsKeywordEnabled("_NORMALMAP"),"existing original meadow texture and normal on only S3");
                var remainingGardenSurface=root.Find(RealmEarthCapitalArt.PlanRoot).Find("Approved garden beds");
                Check(remainingGardenSurface.GetComponent<Renderer>().sharedMaterial==p.forest,"all other garden beds keep original material");
                Check(remainingGardenSurface.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3+2==2*RealmEarthCapitalLayout.Plots.Count(plot=>plot.Kind=="garden"),"garden surface triangle total unchanged, no duplicate layer");
                // Original B1 after verified sectioned native FBX import.
                var palace=root.Find(RealmEarthPalaceArt.Name);Check(palace&&Mathf.Abs(palace.localPosition.y-RealmEarthPalaceArt.RootHeight)<.001f,"real full palace, original terrace mounting");
                var palaceBudget=palace.GetComponent<RealmPalaceSectionLod>();Check(palaceBudget&&palaceBudget.ActiveTriangles==17932,"initial far budget before camera approach");
                var palaceGroups=palace.GetComponentsInChildren<LODGroup>(true);Check(palaceGroups.Length==6&&palace.childCount==6,"five independently mounted corps + one open court");
                Bounds palaceBounds=new Bounds();bool havePalaceBounds=false;
                foreach(var kind in RealmEarthPalaceArt.Kinds){
                    var section=palace.Find("Original palace section "+kind);Check(section,"approved native named section "+kind);
                    var group=section.GetComponentInChildren<LODGroup>(true);var detail=group.GetLODs();Check(detail.Length==3,"three original separate section LODs");
                    foreach(var rr in detail[0].renderers){
                        var mf=rr.GetComponent<MeshFilter>();Check(mf&&mf.sharedMesh,"actual native palace geometry");
                        var bb=mf.sharedMesh.bounds;
                        foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                            var point=palace.InverseTransformPoint(mf.transform.TransformPoint(bb.center+Vector3.Scale(bb.extents,new Vector3(sx,sy,sz))));
                            if(!havePalaceBounds){palaceBounds=new Bounds(point,Vector3.zero);havePalaceBounds=true;}else palaceBounds.Encapsulate(point);
                        }
                    }
                }
                Check(havePalaceBounds&&Mathf.Abs(palaceBounds.size.x-120.037f)<.12f&&Mathf.Abs(palaceBounds.size.z-80.162f)<.12f&&Mathf.Abs(palaceBounds.size.y-30.515f)<.08f,"actual 120x80m assembly with metre pivots, not rescaled sections");
                var sharedPalaceMaterials=palace.GetComponentsInChildren<MeshRenderer>(true).Select(rr=>rr.sharedMaterial).Distinct().ToArray();
                Check(sharedPalaceMaterials.Length==11,"actual eleven shared native PBR materials for all 18 FBXs");
                var palaceAtlas=Resources.Load<Texture2D>("Textures/ru_albedo_c51d041d6a2309");Check(palaceAtlas&&palaceAtlas.width==512&&palaceAtlas.height==1024&&sharedPalaceMaterials.Single(m=>m.name=="Russian architecture palace_far_facade").GetTexture("_BaseMap")==palaceAtlas,"actual authored single 512x1024 shared far atlas");
                foreach(var eye in new[]{W(-40,1.7f,247),W(-40,1.7f,286),W(-90,1.7f,275),W(10,1.7f,275),W(-40,16,275),W(-40,1.7f,-110)}){
                    palaceBudget.RefreshForCamera(eye);var chosen=Enumerable.Range(0,6).Select(palaceBudget.TierAt).ToArray();
                    Check(chosen.Count(t=>t==0)<=1&&chosen.Count(t=>t==1)<=2&&chosen[5]==2&&palaceBudget.ActiveTriangles<=77128,"actual native camera section budget");
                }
                Ground(-40,275,0,"open palace court uses true dry terrain");
                Ground(-40,279.65f,.118f,"actual first above-ground palace step");
                Ground(-40,280.15f,.271f,"actual next 15.3cm stair riser");
                Check(!Blocked(-40,250)&&!Blocked(-40,275)&&!Blocked(-117,328)&&!Blocked(37,328)&&!Blocked(54,320),"front court and retained western/eastern/P1 routes clear");
                Check(Blocked(-40,298.6f)&&Blocked(-87.5f,261.25f)&&Blocked(7.5f,261.25f),"closed body exteriors with native collisions");
                Check(!palace.GetComponentInChildren<DemoInteractable>(),"real decorative palace exterior, no unapproved new door or interior");
                // One original approved house #2 in the first housing plot.
                var ochre=root.Find(RealmEarthOchreArt.Name);Check(ochre&&ochre.localPosition==RealmEarthOchreArt.Position,"actual one R1 courtyard residence");
                var ochreLod=ochre.GetComponentInChildren<LODGroup>(true);Check(ochreLod&&ochreLod.GetLODs().Length==3,"actual 3 original R1 LODs");
                var ochreCounts=ochreLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).ToArray();
                Check(ochreCounts.SequenceEqual(new long[]{12340,5568,3868}),"exact original native R1 triangle budgets");
                var ochreNative=ochreLod.transform.Find("Native ochre LOD 0");Check(ochreNative,"native metre marker root");
                Vector3 OchreMarker(string marker)=>ochreNative.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var ochreO=OchreMarker("ru_axis_origin");var ochreX=OchreMarker("ru_axis_x")-ochreO;var ochreB=ochreO-OchreMarker("ru_axis_front");var ochreUp=OchreMarker("ru_axis_up")-ochreO;
                Vector3 OchrePoint(float sx,float sy,float sz)=>ochreO+ochreX*sx+ochreB*sy+ochreUp*sz;
                bool OchreBlocked(float sx,float sy,float foot){var point=OchrePoint(sx,sy,foot);return Physics.CheckCapsule(point+Vector3.up*.36f,point+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
                Check(Vector3.Dot((-ochreB).normalized,root.TransformDirection(Vector3.right))>.99f,"actual front faces east toward future residential street");
                Check(OchreBlocked(-2,0,.12f)&&OchreBlocked(3.54f,-3.25f,.12f)&&OchreBlocked(5.85f,0,.12f)&&OchreBlocked(-1,4.8f,.12f),"actual closed home, gate and courtyard walls");
                Check(!OchreBlocked(3.54f,-5.7f,.12f)&&!OchreBlocked(3.4f,-1.7f,.13f)&&!OchreBlocked(3.68f,1.65f,.27f),"actual clear exterior, open visible yard and shed aisle");
                var ochreYard=root.InverseTransformPoint(OchrePoint(3.4f,-1.7f,0));Ground(ochreYard.x,ochreYard.z,.11f,"actual visible shallow courtyard paving");
                Check(!ochre.GetComponentInChildren<DemoInteractable>(),"closed private courtyard exterior only, no new actor/service/gate mechanics");
                // Original merchant residence in the existing B5 reservation.
                var brickMerchant=root.Find(RealmEarthBrickMerchantArt.Name);Check(brickMerchant&&brickMerchant.localPosition==RealmEarthBrickMerchantArt.Position,"actual one B5 brick merchant residence");
                var brickLod=brickMerchant.GetComponentInChildren<LODGroup>(true);Check(brickLod&&brickLod.GetLODs().Length==3,"actual 3 original B5 LODs");
                Check(brickLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{32742,14646,8962}),"exact original native brick triangle budgets");
                Check(brickLod.GetLODs().Select(tier=>tier.renderers.Length).SequenceEqual(new[]{14,14,11}),"exact original native brick material groups");
                var brickNative=brickLod.transform.Find("Native brickmerchant LOD 0");Check(brickNative,"brick native metre marker root");
                Vector3 BrickMarker(string marker)=>brickNative.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var brickO=BrickMarker("ru_axis_origin");var brickX=BrickMarker("ru_axis_x")-brickO;var brickB=brickO-BrickMarker("ru_axis_front");var brickUp=BrickMarker("ru_axis_up")-brickO;
                Vector3 BrickPoint(float sx,float sy,float sz)=>brickO+brickX*sx+brickB*sy+brickUp*sz;
                bool BrickBlocked(float sx,float sy,float foot){var point=BrickPoint(sx,sy,foot);return Physics.CheckCapsule(point+Vector3.up*.36f,point+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
                Check(Vector3.Dot((-brickB).normalized,root.TransformDirection(Vector3.left))>.99f,"actual front faces west toward existing avenue");
                Check(BrickBlocked(0,0,.49f)&&BrickBlocked(0,-4.3f,.49f),"closed masonry and display frontage");
                Check(BrickBlocked(-4.12f,-5.12f,.12f)&&BrickBlocked(4.12f,-5.12f,.12f)&&BrickBlocked(.5f,-4.70f,.12f),"physical flower planters and real display shelf");
                Check(!BrickBlocked(0,-5.55f,.12f)&&!BrickBlocked(0,-6.5f,0)&&!Blocked(340,110),"actual front pavement and avenue clear");
                var brickApron=root.InverseTransformPoint(BrickPoint(0,-5.55f,0));Ground(brickApron.x,brickApron.z,.11f,"actual front pavement height");
                Check(!brickMerchant.GetComponentInChildren<DemoInteractable>(),"closed merchant residence exterior only, no service created");
                var templeArt=root.Find(RealmEarthTempleArt.Name);Check(templeArt&&templeArt.localPosition==RealmEarthTempleArt.Position,"approved original temple in exact T plot");
                var templeLod=templeArt.GetComponentInChildren<LODGroup>(true);Check(templeLod&&templeLod.GetLODs().Length==3,"actual three distinct temple LODs");
                Check(templeLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{57328,24652,12524}),"exact native temple geometry");
                Check(templeLod.GetLODs().Select(tier=>tier.renderers.Length).SequenceEqual(new[]{13,12,11}),"exact native temple PBR groups");
                Ground(-282,93.1f,.14f,"approved quiet courtyard actual pavement");
                Ground(-270,93.28f,.1725f,"actual axial paving approach");
                Ground(-270,95.7f,.153f,"first original shallow step");
                Ground(-270,96f,.306f,"second original shallow step");
                Ground(-270,99.5f,.94f,"covered actual porch landing");
                bool TempleBlocked(float x,float z,float foot)=>Physics.CheckCapsule(W(x,foot+.36f,z),W(x,foot+1.43f,z),.29f,~0,QueryTriggerInteraction.Ignore);
                Check(!TempleBlocked(-270,93.28f,.1725f)&&!TempleBlocked(-270,99.5f,.94f),"open central approach and sheltered porch");
                Check(TempleBlocked(-270,105,.14f)&&TempleBlocked(-270,101.55f,.94f),"actual closed temple body and carved door");
                Check(!templeArt.GetComponentInChildren<DemoInteractable>(),"temple exterior does not duplicate original action");
                var actions=root.GetComponentsInChildren<DemoInteractable>(true);
                Check(actions.Count(a=>a.action==DemoInteraction.SenateChoice)==3&&actions.Where(a=>a.action==DemoInteraction.SenateChoice).Select(a=>a.senateParty).Distinct().Count()==3,"all three existing Senate factions");
                Check(actions.Count(a=>a.action==DemoInteraction.Recruit)==1&&actions.Count(a=>a.action==DemoInteraction.Temple)==1&&actions.Count(a=>a.action==DemoInteraction.HuntingBoard)==1,"original recruiter, temple, hunt board");
                var waystone=actions.Single(a=>a.action==DemoInteraction.Temple);
                Check(Vector3.Distance(waystone.transform.localPosition,new Vector3(-280,.14f,93.1f))<.002f,"sole revival interaction on approved accessible forecourt");
                Check(!TempleBlocked(-282,93.1f,.14f)&&!Blocked(RealmEarthCapitalLayout.Revive.X,RealmEarthCapitalLayout.Revive.Z),"clear waystone side approach and unchanged safe revival position");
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
