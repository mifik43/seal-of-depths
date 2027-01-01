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
                    Check(Physics.Raycast(W(x,Mathf.Max(5,y+1.5f),z),Vector3.down,out var hit,18,~0,QueryTriggerInteraction.Ignore)&&hit.collider.transform.IsChildOf(root),"actual physical ground "+what);
                    Check(Mathf.Abs(root.InverseTransformPoint(hit.point).y-y)<.035f,"native collider matches floor "+what);
                }
                bool Blocked(float x,float z)=>Physics.CheckCapsule(W(x,.36f,z),W(x,1.43f,z),.29f,~0,QueryTriggerInteraction.Ignore);
                Check(RealmEarthCapitalArt.IsExpanded(root),"new actual entry uses expanded art");
                var recruitment=root.GetComponentsInChildren<DemoInteractable>(true).Single(a=>a.action==DemoInteraction.Recruit);
                Check(recruitment.GetComponentInChildren<RealmVisualAvatar>(true).AuthoredVariant==RealmAuthoredHuman.Variant.EarthRecruiter,"real named capital recruiter");
                foreach(var envoy in root.GetComponentsInChildren<DemoInteractable>(true).Where(a=>a.action==DemoInteraction.SenateChoice))
                    Check(envoy.GetComponentInChildren<RealmVisualAvatar>(true).AuthoredVariant==RealmEarthNpcRoster.Envoy((int)envoy.senateParty),"real individual Senate envoy, preserved party");

                foreach(var b in RealmEarthCapitalLayout.Bridges)foreach(float z in new[]{-21f,-12f,0f,12f,21f})Ground(b.X,z,RealmEarthCapitalLayout.DeckHeight(z),"bridge "+b.X+"/"+z);
                Ground(0,0,RealmEarthCapitalLayout.RiverBed,"no hidden terrain plane across river");
                Ground(0,10,RealmEarthCapitalLayout.BedHeight(10),"continuous sloped river bank");
                Ground(0,30,0,"north bank");Ground(0,-30,0,"south bank");
                foreach(float x in new[]{125f,204f})Ground(x,-12,RealmEarthCapitalLayout.BridgeTop,"walkable wharf");
                foreach(var g in RealmEarthCapitalLayout.LandGates)Check(!Blocked(g.X,g.Z),"clear gated corridor "+g.X+"/"+g.Z);
                Check(Blocked(0,190)&&Blocked(230,130)&&Blocked(-230,-130)&&Blocked(0,-190),"solid wall segments");
                Check(!Blocked(-230,0)&&!Blocked(230,0)&&Blocked(-230,9.5f)&&Blocked(230,-9.5f),"open river gates and solid visible side piers");
                Check(!Blocked(RealmEarthCapitalLayout.Spawn.X,RealmEarthCapitalLayout.Spawn.Z),"dry clear arrival");
                Check(!Blocked(RealmEarthCapitalLayout.Revive.X,RealmEarthCapitalLayout.Revive.Z),"dry clear revival");
                var map=RealmAtlasData.LocalDomain(DemoArea.EarthCapital);
                Check(map.xMin==-260&&map.xMax==260&&map.yMin==-280&&map.yMax==280,"outer map exact playable dimensions");
                var waterPixel=RealmAtlasRaster.EarthCapitalPixel(0,0);var bridgePixel=RealmAtlasRaster.EarthCapitalPixel(-20,0);
                Check(!waterPixel.Equals(bridgePixel)&&waterPixel.Equals(RealmAtlasRaster.EarthCapitalPixel(210,14)),"river, actual wet basin and crossing distinct in actual map texture");
                Ground(200,-28,0,"planned actual river-port apron on dry bank");
                Ground(210,10,RealmEarthCapitalLayout.BedHeight(210,10),"connected actual wet dock water access");
                Ground(210,14,RealmEarthCapitalLayout.BedHeight(210,14),"excavated wet basin");
                Ground(210,22,0,"dry adjacent dock road");
                Ground(248,-200,0,"new outer east bypass remains dry and walkable");
                Check(RealmEarthCapitalLayout.OnRoad(248,-200)&&!Blocked(248,-200)&&!Blocked(220,-173)&&!Blocked(-167,208),"clear east, warehouse and airport road approach");
                Check(!Blocked(222,-30)&&!Blocked(-28,-204)&&!Blocked(-20,-220)&&!Blocked(220,-68),"relocated visual watch points and dry service/underground approach remain physically open");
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
                    var deckMesh=deck.GetComponent<MeshFilter>().sharedMesh;var vault=deck.parent.Find("High arch load-bearing vault masonry");
                    Check(deckMesh&&deckMesh.vertexCount==352&&deckMesh.GetIndexCount(0)==528&&vault&&vault.GetComponent<MeshCollider>()&&deck.GetComponent<Renderer>().sharedMaterial==paving,"actual shaped top and closed native mesh collider share metre profile");
                    var dv=deckMesh.vertices;var du=deckMesh.uv;
                    for(int i=0;i<dv.Length;i++){
                        var local=root.InverseTransformPoint(deck.TransformPoint(dv[i]));
                        Check(Mathf.Abs(du[i].x-local.x*.45f)<.001f&&Mathf.Abs(du[i].y-local.z*.45f)<.001f&&Mathf.Abs(local.y-RealmEarthCapitalLayout.DeckHeight(local.z))<.001f,"real vaulted deck datum and metre UV");
                    }
                }
                foreach(var b in RealmEarthCapitalLayout.Bridges)for(int z=-22;z<=22;z++){
                    float h=RealmEarthCapitalLayout.DeckHeight(z);
                    Check(!Physics.CheckCapsule(W(b.X,h+.36f,z),W(b.X,h+1.43f,z),.29f,~0,QueryTriggerInteraction.Ignore),"walkable arch crown and approaches");
                }
                // Physically sweep the specified vessel envelope through four
                // spans, both river gates and from the river into the basin.
                float water=RealmEarthCapitalLayout.WaterSurface;var hullHalf=new Vector3(5,1.85f,1.7f);
                for(float x=-254;x<=254;x+=.5f)Check(!Physics.CheckBox(W(x,water+1.15f,0),hullHalf,Quaternion.identity,~0,QueryTriggerInteraction.Ignore),"actual cleared navigation envelope");
                for(float z=0;z<=10.5f;z+=.5f)Check(!Physics.CheckBox(W(210,water+1.15f,z),hullHalf,Quaternion.Euler(0,90,0),~0,QueryTriggerInteraction.Ignore),"actual wet dock approach");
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
                Check(Blocked(92,123)&&Blocked(110,-91)&&Blocked(-62,-71),"new visible solid interiors reject stale position");
                for(int sample=0;sample<36;sample++){
                    float a=sample*Mathf.PI/18;
                    Check(Blocked(-62+2.2f*Mathf.Cos(a),-71+2.2f*Mathf.Sin(a)),"continuous actual low stone rim");
                    Check(!Blocked(-62+3.1f*Mathf.Cos(a),-71+3.1f*Mathf.Sin(a)),"clear actual path just beyond visible basin");
                }

                foreach(var urbanApproach in new[]{new Vector2(92,114),new Vector2(110,-100),new Vector2(-62,-79),new Vector2(-54,-71),new Vector2(-70,-71),new Vector2(-62,-63)})Check(!Blocked(urbanApproach.x,urbanApproach.y),"clear actual urban approaches "+urbanApproach);
                foreach(var benchPoint in new[]{new Vector2(-56,-65),new Vector2(-68,-65),new Vector2(-56,-77),new Vector2(-68,-77)})Check(Blocked(benchPoint.x,benchPoint.y),"visible bench collision "+benchPoint);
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
                var northNook=root.Find(RealmEarthUrbanArt.NorthPlaza);Check(northNook&&northNook.localPosition==RealmEarthUrbanArt.NorthPlazaPosition,"one western PL1 nook at the existing northern fountain");
                var northGroups=northNook.GetComponentsInChildren<LODGroup>(true);
                Check(northGroups.Length==4&&northGroups.Count(g=>g.name=="Russian bench")==2&&northGroups.Count(g=>g.name=="Russian lamp")==2,"north nook two original benches and two lamps only");
                Check(Enumerable.Range(0,3).Select(i=>northGroups.Sum(g=>g.GetLODs()[i].renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3))).SequenceEqual(new long[]{20456,9912,3824}),"north nook exact shared LOD budgets");
                foreach(var pair in new[]{"Russian bench","Russian lamp"}){
                    var oldGroup=park.GetComponentsInChildren<LODGroup>(true).First(g=>g.name==pair);
                    Check(northGroups.Where(g=>g.name==pair).All(g=>g.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh==oldGroup.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh&&g.GetLODs()[0].renderers[0].sharedMaterial==oldGroup.GetLODs()[0].renderers[0].sharedMaterial),"north nook reuses actual southern furniture mesh/material");
                }
                Check(northNook.GetComponentsInChildren<Light>(true).Length==0&&!northNook.GetComponentInChildren<DemoInteractable>(),"north nook static emission only, no new action");
                var northPlot=RealmEarthCapitalLayout.Get("ПЛ-1");
                foreach(var site in new[]{RealmEarthUrbanArt.NorthBenchA,RealmEarthUrbanArt.NorthBenchB,RealmEarthUrbanArt.NorthLampA,RealmEarthUrbanArt.NorthLampB}){
                    var v=RealmEarthUrbanArt.NorthPlazaPosition+site;
                    Check(Blocked(v.x,v.z),"north nook actual visible furniture collision");
                    foreach(float dx in new[]{-1.3f,1.3f})foreach(float dz in new[]{-1.3f,1.3f})
                        Check(northPlot.Contains(v.x+dx,v.z+dz)&&!RealmEarthCapitalLayout.OnRoad(v.x+dx,v.z+dz),"north nook physical margins in plaza and outside road");
                    foreach(var envoy in RealmEarthCapitalLayout.Envoys)
                        Check(Vector2.Distance(new Vector2(v.x,v.z),new Vector2(envoy.X,envoy.Z))>4.0f,"north nook clear of original envoy routine envelope");
                }
                for(int x=-34;x<=-28;x++)for(int z=57;z<=73;z++)Check(!Blocked(x,z),"north nook clear open pedestrian/bench anterior corridor");
                foreach(var site in new[]{RealmEarthUrbanArt.GardenBenchA,RealmEarthUrbanArt.GardenBenchB,RealmEarthUrbanArt.GardenLampA,RealmEarthUrbanArt.GardenLampB})Check(Blocked(187+site.x,132+site.z),"actual physical furniture collision");
                for(float z=128;z<=141;z+=1)for(float x=201;x<=208;x+=1)Check(!Blocked(x,z),"actual open garden approaches");
                for(float x=190;x<=208;x+=1)Check(!Blocked(x,129),"actual central garden crossover");
                foreach(float x in new[]{192f,197f})Check(!Blocked(x,135),"actual usable open bench anterior side");
                Ground(201,129,0,"unchanged true garden ground without extra floor mesh");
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
                        var meshBounds=mf.sharedMesh.bounds;
                        foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})foreach(int sz in new[]{-1,1}){
                            var point=palace.InverseTransformPoint(mf.transform.TransformPoint(meshBounds.center+Vector3.Scale(meshBounds.extents,new Vector3(sx,sy,sz))));
                            if(!havePalaceBounds){palaceBounds=new Bounds(point,Vector3.zero);havePalaceBounds=true;}else palaceBounds.Encapsulate(point);
                        }
                    }
                }
                Check(havePalaceBounds&&Mathf.Abs(palaceBounds.size.x-120.037f)<.12f&&Mathf.Abs(palaceBounds.size.z-80.162f)<.12f&&Mathf.Abs(palaceBounds.size.y-30.515f)<.08f,"actual 120x80m assembly with metre pivots, not rescaled sections");
                var sharedPalaceMaterials=palace.GetComponentsInChildren<MeshRenderer>(true).Select(rr=>rr.sharedMaterial).Distinct().ToArray();
                Check(sharedPalaceMaterials.Length==11,"actual eleven shared native PBR materials for all 18 FBXs");
                var palaceAtlas=Resources.Load<Texture2D>("Textures/ru_albedo_c51d041d6a2309");Check(palaceAtlas&&palaceAtlas.width==512&&palaceAtlas.height==1024&&sharedPalaceMaterials.Single(m=>m.name=="Russian architecture palace_far_facade").GetTexture("_BaseMap")==palaceAtlas,"actual authored single 512x1024 shared far atlas");
                foreach(var eye in new[]{W(-20,1.7f,107),W(-20,1.7f,146),W(-70,1.7f,135),W(30,1.7f,135),W(-20,16,135),W(-20,1.7f,-110)}){
                    palaceBudget.RefreshForCamera(eye);var chosen=Enumerable.Range(0,6).Select(palaceBudget.TierAt).ToArray();
                    Check(chosen.Count(t=>t==0)<=1&&chosen.Count(t=>t==1)<=2&&chosen[5]==2&&palaceBudget.ActiveTriangles<=77128,"actual native camera section budget");
                }
                Ground(-20,135,0,"open palace court uses true dry terrain");
                Ground(-20,139.65f,.118f,"actual first above-ground palace step");
                Ground(-20,140.15f,.271f,"actual next 15.3cm stair riser");
                Check(!Blocked(-20,110)&&!Blocked(-20,135)&&!Blocked(-91,182)&&!Blocked(47,182)&&!Blocked(165,94),"front court and retained western/eastern/P1 routes clear");
                Check(Blocked(-20,158.6f)&&Blocked(-67.5f,121.25f)&&Blocked(27.5f,121.25f),"closed body exteriors with native collisions");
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
                Check(!BrickBlocked(0,-5.55f,.12f)&&!BrickBlocked(0,-6.5f,0)&&!Blocked(108,123),"actual front pavement and avenue clear");
                Check(Vector3.Distance(RealmEarthBrickMerchantArt.Position,RealmEarthNewCivicsArt.ReferenceRedPosition)>30,"separate actual B5 and R3 residences");
                Check(Vector3.Distance(RealmEarthOchreArt.Position,RealmEarthNewCivicsArt.ReferenceLogPosition)>25,"separate actual R1 courtyard and historic balcony residence");
                var brickApron=root.InverseTransformPoint(BrickPoint(0,-5.55f,0));Ground(brickApron.x,brickApron.z,.11f,"actual front pavement height");
                Check(!brickMerchant.GetComponentInChildren<DemoInteractable>(),"closed merchant residence exterior only, no service created");
                var templeArt=root.Find(RealmEarthTempleArt.Name);Check(templeArt&&templeArt.localPosition==RealmEarthTempleArt.Position,"approved original temple in exact T plot");
                var templeLod=templeArt.GetComponentInChildren<LODGroup>(true);Check(templeLod&&templeLod.GetLODs().Length==3,"actual three distinct temple LODs");
                Check(templeLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{57328,24652,12524}),"exact native temple geometry");
                Check(templeLod.GetLODs().Select(tier=>tier.renderers.Length).SequenceEqual(new[]{13,12,11}),"exact native temple PBR groups");
                Ground(-132,52.1f,.14f,"approved quiet courtyard actual pavement");
                Ground(-120,52.28f,.1725f,"actual axial paving approach");
                Ground(-120,54.7f,.153f,"first original shallow step");
                Ground(-120,55f,.306f,"second original shallow step");
                Ground(-120,58.5f,.94f,"covered actual porch landing");
                bool TempleBlocked(float x,float z,float foot)=>Physics.CheckCapsule(W(x,foot+.36f,z),W(x,foot+1.43f,z),.29f,~0,QueryTriggerInteraction.Ignore);
                Check(!TempleBlocked(-120,52.28f,.1725f)&&!TempleBlocked(-120,58.5f,.94f),"open central approach and sheltered porch");
                Check(TempleBlocked(-120,64,.14f)&&TempleBlocked(-120,60.55f,.94f),"actual closed temple body and carved door");
                Check(!templeArt.GetComponentInChildren<DemoInteractable>(),"temple exterior does not duplicate original action");
                var atelierArt=root.Find(RealmEarthAtelierArt.Name);Check(atelierArt&&atelierArt.localPosition==new Vector3(57,0,-71),"exact original B12 artisan home");
                var atelierLod=atelierArt.GetComponentInChildren<LODGroup>(true);Check(atelierLod&&atelierLod.GetLODs().Length==3,"actual three atelier LODs");
                Check(atelierLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{29176,11440,5548}),"exact original atelier triangle budget");
                Check(atelierLod.GetLODs().Select(tier=>tier.renderers.Length).SequenceEqual(new[]{15,15,15}),"exact atelier PBR groups");
                var atelierNative=atelierLod.transform.Find("Native atelier LOD 0");Check(atelierNative,"atelier native metre marker root");
                Vector3 AMarker(string marker)=>atelierNative.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var ao=AMarker("ru_axis_origin");var ax=AMarker("ru_axis_x")-ao;var ab=ao-AMarker("ru_axis_front");var au=AMarker("ru_axis_up")-ao;
                Vector3 APoint(float x,float y,float z)=>ao+ax*x+ab*y+au*z;
                bool ABlocked(float x,float y,float foot){var point=APoint(x,y,foot);return Physics.CheckCapsule(point+Vector3.up*.36f,point+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
                Check(Vector3.Distance(ao,W(57,0,-71))<.002f&&Vector3.Dot((-ab).normalized,root.TransformDirection(Vector3.back))>.99f,"native metre origin and front preserved");
                for(int i=0;i<=40;i++)Check(!ABlocked(-2.73f,-5f+4.9f*i/40,.08f),"physical clear arched approach");
                for(int i=0;i<=30;i++)Check(!ABlocked(-2.73f+2.73f*i/30,-.10f,.08f),"physical clear courtyard turn");
                for(int i=0;i<=30;i++)Check(!ABlocked(0,-1.35f+2.7f*i/30,.08f),"existing artisan routine unobstructed");
                Check(ABlocked(4.5f,0,.49f)&&ABlocked(7,-3.25f,.46f)&&ABlocked(-4.97f,-2.93f,.08f),"native solid closed showroom, entry, arch pier");
                Check(!atelierArt.GetComponentInChildren<DemoInteractable>(),"atelier exterior has no duplicate actor or new action");
                var izbaArt=root.Find(RealmEarthIzbaArt.Name);Check(izbaArt&&izbaArt.localPosition==new Vector3(54,0,-149),"actual original R3 log residence");
                var izbaLod=izbaArt.GetComponentInChildren<LODGroup>(true);Check(izbaLod&&izbaLod.GetLODs().Length==3,"actual three distinct izba LODs");
                Check(izbaLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{20852,6336,2344}),"exact original izba triangle budget");
                Check(izbaLod.GetLODs().Select(tier=>tier.renderers.Length).SequenceEqual(new[]{14,14,14}),"exact original izba PBR groups");
                var izbaNative=izbaLod.transform.Find("Native izba LOD 0");Check(izbaNative,"izba native metre marker root");
                Vector3 IMarker(string marker)=>izbaNative.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var io=IMarker("ru_axis_origin");var ix=IMarker("ru_axis_x")-io;var ib=io-IMarker("ru_axis_front");var iu=IMarker("ru_axis_up")-io;
                Vector3 IPoint(float x,float y,float z)=>io+ix*x+ib*y+iu*z;
                bool IBlocked(float x,float y,float foot){var point=IPoint(x,y,foot);return Physics.CheckCapsule(point+Vector3.up*.36f,point+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
                Check(Vector3.Distance(io,W(54,0,-149))<.002f&&Vector3.Dot((-ib).normalized,root.TransformDirection(Vector3.right))>.99f,"native source pivot and front east");
                for(int n=0;n<=30;n++)Check(!IBlocked(2.3f,-4.9f+3.45f*n/30,.08f),"physical clear garden gate approach");
                Check(IBlocked(-2.2f,0,.36f)&&IBlocked(3.2f,1.15f,.36f)&&IBlocked(-3.35f,2.9f,.36f),"actual closed izba, closed woodshed and rear carved door");
                var izbaGate=root.InverseTransformPoint(IPoint(2.3f,-3.60f,0));
                for(int n=0;n<=25;n++)Check(!Blocked(izbaGate.x+(67-izbaGate.x)*n/25,izbaGate.z),"yard entrance leads to original adjacent road");
                var izbaPath=transforms.Single(t=>t.name==RealmEarthIzbaArt.FootpathName);
                Check(izbaPath.GetComponent<MeshFilter>().sharedMesh.vertexCount==4&&!izbaPath.GetComponent<Collider>()&&izbaPath.GetComponent<Renderer>().sharedMaterial==paving,"actual small nonblocking paved path only");
                Check(!izbaArt.GetComponentInChildren<DemoInteractable>(),"private residence has no fabricated resident or interior action");
                var tavernArt=root.Find(RealmEarthTavernArt.Name);Check(tavernArt&&tavernArt.localPosition==new Vector3(-60,0,-36),"actual original B13 red brick courtyard inn");
                var tavernLod=tavernArt.GetComponentInChildren<LODGroup>(true);Check(tavernLod&&tavernLod.GetLODs().Length==3,"actual three distinct tavern LODs");
                Check(tavernLod.GetLODs().Select(tier=>tier.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{21250,8918,4970}),"exact original tavern triangle budget");
                Check(tavernLod.GetLODs().Select(tier=>tier.renderers.Length).SequenceEqual(new[]{12,12,12}),"exact original tavern PBR groups");
                var tavernNative=tavernLod.transform.Find("Native tavern LOD 0");Check(tavernNative,"tavern native metre marker root");
                Vector3 TMarker(string marker)=>tavernNative.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var taO=TMarker("ru_axis_origin");var taX=TMarker("ru_axis_x")-taO;var taB=taO-TMarker("ru_axis_front");var taU=TMarker("ru_axis_up")-taO;
                Vector3 TPoint(float x,float y,float z)=>taO+taX*x+taB*y+taU*z;
                bool TBlocked(float x,float y,float foot){var point=TPoint(x,y,foot);return Physics.CheckCapsule(point+Vector3.up*.36f,point+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
                Check(Vector3.Distance(taO,W(-60,0,-36))<.002f&&Vector3.Dot((-taB).normalized,root.TransformDirection(Vector3.forward))>.99f,"native source pivot and front north");
                for(int n=0;n<=35;n++)Check(!TBlocked(-6.02f,-9.9f+4.95f*n/35,.08f),"physical clear public entry from road");
                for(int n=0;n<=50;n++)Check(!TBlocked(-6.02f+9.32f*n/50,-5.80f,.08f),"physical clear public patio");
                Check(!TBlocked(-6.02f,-4.49f,.16f)&&!TBlocked(-6.02f,-4.10f,.32f)&&!TBlocked(-6.02f,-3.45f,.48f),"actual three walkable shallow steps");
                Check(TBlocked(-6.02f,-2.88f,.48f)&&TBlocked(0,0,.36f)&&TBlocked(6.48f,-2.84f,.08f)&&TBlocked(-3.52f,-4.51f,.08f),"closed exterior, real gate and table, no invented interior");
                var tavernEntry=root.InverseTransformPoint(TPoint(-6.02f,-5.35f,0));
                for(int n=0;n<=25;n++)Check(!Blocked(tavernEntry.x,tavernEntry.z+(-26-tavernEntry.z)*n/25),"public inn door linked to original avenue");
                var tavernPath=transforms.Single(t=>t.name==RealmEarthTavernArt.FootpathName);
                Check(tavernPath.GetComponent<MeshFilter>().sharedMesh.vertexCount==4&&!tavernPath.GetComponent<Collider>()&&tavernPath.GetComponent<Renderer>().sharedMaterial==paving,"actual small nonblocking paved path only");
                Check(!tavernArt.GetComponentInChildren<DemoInteractable>(),"private tavern exterior has no fabricated resident or interior action");
                var bayArt=root.Find(RealmEarthMerchantBayArt.Name);Check(bayArt&&bayArt.localPosition==new Vector3(-205,0,-128),"new approved distinct R1 merchant bay residence");
                var bayLod=bayArt.GetComponentInChildren<LODGroup>(true);Check(bayLod&&bayLod.GetLODs().Length==3,"merchant bay all native LODs");
                Check(bayLod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{53032,10052,7332}),"exact bay native triangle budgets");
                Check(bayLod.GetLODs().Select(t=>t.renderers.Length).SequenceEqual(new[]{12,12,10}),"merchant bay exact material groups");
                var bayIvory=bayLod.GetLODs()[0].renderers.Single(rr=>rr.name=="seal_ru_merchantbay_ivory"||rr.GetComponent<MeshFilter>().sharedMesh.name=="seal_ru_merchantbay_ivory").GetComponent<MeshFilter>().sharedMesh;
                Check(bayIvory.indexFormat==UnityEngine.Rendering.IndexFormat.UInt32,"native merchant bay ivory retains 32-bit mesh indices without automatic split");
                var bayNative=bayLod.transform.Find("Native merchantbay LOD 0");Check(bayNative,"merchant bay native marker root");
                Vector3 BMarker(string marker)=>bayNative.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var bo=BMarker("ru_axis_origin");var bx=BMarker("ru_axis_x")-bo;var bb=bo-BMarker("ru_axis_front");var bu=BMarker("ru_axis_up")-bo;
                Vector3 BPoint(float x,float y,float z)=>bo+bx*x+bb*y+bu*z;
                bool BBlocked(float x,float y,float foot){var point=BPoint(x,y,foot);return Physics.CheckCapsule(point+Vector3.up*.36f,point+Vector3.up*1.43f,.29f,~0,QueryTriggerInteraction.Ignore);}
                Check(Vector3.Distance(bo,W(-205,0,-128))<.002f&&Vector3.Dot((-bb).normalized,root.TransformDirection(Vector3.right))>.99f,"bay pivot and front east");
                Check(BBlocked(0,0,.08f)&&BBlocked(4.8f,-1.85f,.08f)&&BBlocked(3,-4.65f,.08f)&&!BBlocked(0,-5.1f,.08f),"closed building, solid bay and fence, clear gate");
                var bayEntry=root.InverseTransformPoint(BPoint(0,-5.01f,0));
                for(int n=0;n<=20;n++)Check(!Blocked(bayEntry.x+(RealmEarthMerchantBayArt.AlleyX-bayEntry.x)*n/20,bayEntry.z),"clear connection to R1 alley");
                for(int n=0;n<=112;n++)Check(!Blocked(RealmEarthMerchantBayArt.AlleyX,-184+56f*n/112),"clear entire R1 pedestrian alley");
                for(int n=0;n<=141;n++)Check(!Blocked(RealmEarthMerchantBayArt.AlleyX+(-128-RealmEarthMerchantBayArt.AlleyX)*n/141,-184),"clear connection to outer south avenue");
                var bayPath=transforms.Single(t=>t.name==RealmEarthMerchantBayArt.FootpathName);Check(bayPath.GetComponent<MeshFilter>().sharedMesh.vertexCount==12&&!bayPath.GetComponent<Collider>()&&bayPath.GetComponent<Renderer>().sharedMaterial==paving,"three real flat pedestrian links");
                Check(!bayArt.GetComponentInChildren<DemoInteractable>(),"private dwelling has no fabricated resident or interior action");
                foreach(var civic in new[]{
                    new {Name=RealmEarthNewCivicsArt.ArtisanName,Kind="artisanshop",Position=RealmEarthNewCivicsArt.ArtisanPosition,Triangles=new long[]{35892,4872,4204},Groups=new[]{11,11,11},Plot="Р2",Path=RealmEarthNewCivicsArt.ArtisanFootpath,Yaw=Vector3.back},
                    new {Name=RealmEarthNewCivicsArt.PharmacyName,Kind="apothecary",Position=RealmEarthNewCivicsArt.PharmacyPosition,Triangles=new long[]{38416,7300,3788},Groups=new[]{12,12,11},Plot="Б11",Path=RealmEarthNewCivicsArt.PharmacyFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.BakeryName,Kind="bakery",Position=RealmEarthNewCivicsArt.BakeryPosition,Triangles=new long[]{25964,2700,1988},Groups=new[]{14,14,14},Plot="ПК-1",Path=RealmEarthNewCivicsArt.BakeryFootpath,Yaw=Vector3.forward},
                    new {Name=RealmEarthNewCivicsArt.StableName,Kind="stable",Position=RealmEarthNewCivicsArt.StablePosition,Triangles=new long[]{19844,2636,1972},Groups=new[]{10,10,10},Plot="Б7",Path=RealmEarthNewCivicsArt.StableFootpath,Yaw=Vector3.back},
                    new {Name=RealmEarthNewCivicsArt.BathName,Kind="bathhouse",Position=RealmEarthNewCivicsArt.BathPosition,Triangles=new long[]{37114,4258,2806},Groups=new[]{14,14,14},Plot="Бн",Path=RealmEarthNewCivicsArt.BathFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.PackhouseName,Kind="packhouse",Position=RealmEarthNewCivicsArt.PackhousePosition,Triangles=new long[]{36400,3624,2696},Groups=new[]{12,12,12},Plot="ПАК",Path=RealmEarthNewCivicsArt.PackhouseFootpath,Yaw=Vector3.forward},
                    new {Name=RealmEarthNewCivicsArt.FishExchangeName,Kind="fishexchange",Position=RealmEarthNewCivicsArt.FishExchangePosition,Triangles=new long[]{28448,2808,2044},Groups=new[]{15,15,15},Plot="РБ",Path=RealmEarthNewCivicsArt.FishExchangeFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.TownhouseName,Kind="townhouse",Position=RealmEarthNewCivicsArt.TownhousePosition,Triangles=new long[]{34460,4952,4212},Groups=new[]{12,12,12},Plot="Р1",Path=RealmEarthNewCivicsArt.TownhouseFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.WaterTowerName,Kind="watertower",Position=RealmEarthNewCivicsArt.WaterTowerPosition,Triangles=new long[]{35856,4560,3532},Groups=new[]{12,12,11},Plot="ВБ",Path=RealmEarthNewCivicsArt.WaterTowerFootpath,Yaw=Vector3.forward},
                    new {Name=RealmEarthNewCivicsArt.InsuranceName,Kind="insurance",Position=RealmEarthNewCivicsArt.InsurancePosition,Triangles=new long[]{21928,3016,2660},Groups=new[]{13,13,12},Plot="СТРАХ",Path=RealmEarthNewCivicsArt.InsuranceFootpath,Yaw=Vector3.back},
                    new {Name=RealmEarthNewCivicsArt.CreamMansionName,Kind="creammansion",Position=RealmEarthNewCivicsArt.CreamMansionPosition,Triangles=new long[]{49560,5804,4996},Groups=new[]{14,14,13},Plot="ЖС",Path=RealmEarthNewCivicsArt.CreamMansionFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.DryTimberName,Kind="drytimber",Position=RealmEarthNewCivicsArt.DryTimberPosition,Triangles=new long[]{34464,3280,2352},Groups=new[]{12,12,12},Plot="СК-1",Path=RealmEarthNewCivicsArt.DryTimberFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.DryBrickName,Kind="drybrick",Position=RealmEarthNewCivicsArt.DryBrickPosition,Triangles=new long[]{38852,3612,2780},Groups=new[]{12,12,12},Plot="СК-2",Path=RealmEarthNewCivicsArt.DryBrickFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.YardHouseName,Kind="yardhouse",Position=RealmEarthNewCivicsArt.YardHousePosition,Triangles=new long[]{29756,3672,2920},Groups=new[]{14,14,13},Plot="Ж3",Path=RealmEarthNewCivicsArt.YardHouseFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.PlasterHouseName,Kind="plasterhouse",Position=RealmEarthNewCivicsArt.PlasterHousePosition,Triangles=new long[]{19316,2396,2088},Groups=new[]{13,13,12},Plot="Ж3",Path=RealmEarthNewCivicsArt.PlasterHouseFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.ArchiveName,Kind="archivehouse",Position=RealmEarthNewCivicsArt.ArchivePosition,Triangles=new long[]{50328,5776,4748},Groups=new[]{15,15,14},Plot="АРХ",Path=RealmEarthNewCivicsArt.ArchiveFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.TreasuryName,Kind="treasuryhouse",Position=RealmEarthNewCivicsArt.TreasuryPosition,Triangles=new long[]{20732,2604,2344},Groups=new[]{11,11,10},Plot="Каз",Path=RealmEarthNewCivicsArt.TreasuryFootpath,Yaw=Vector3.back},
                    new {Name=RealmEarthNewCivicsArt.WaterEmbassyName,Kind="waterembassy",Position=RealmEarthNewCivicsArt.WaterEmbassyPosition,Triangles=new long[]{40934,6046,5290},Groups=new[]{13,13,12},Plot="ВОД-П",Path=RealmEarthNewCivicsArt.WaterEmbassyFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.SkyEmbassyName,Kind="skyembassy",Position=RealmEarthNewCivicsArt.SkyEmbassyPosition,Triangles=new long[]{47954,6370,6014},Groups=new[]{10,10,9},Plot="Н",Path=RealmEarthNewCivicsArt.SkyEmbassyFootpath,Yaw=Vector3.back},
                    new {Name=RealmEarthNewCivicsArt.WestOfficeName,Kind="westoffice",Position=RealmEarthNewCivicsArt.WestOfficePosition,Triangles=new long[]{35612,3140,2448},Groups=new[]{14,14,13},Plot="РУ1",Path=RealmEarthNewCivicsArt.WestOfficeFootpath,Yaw=Vector3.forward},
                    new {Name=RealmEarthNewCivicsArt.MarketOfficeName,Kind="marketoffice",Position=RealmEarthNewCivicsArt.MarketOfficePosition,Triangles=new long[]{25308,2524,1916},Groups=new[]{13,13,12},Plot="РУ2",Path=RealmEarthNewCivicsArt.MarketOfficeFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.RoadInnName,Kind="roadinn",Position=RealmEarthNewCivicsArt.RoadInnPosition,Triangles=new long[]{29244,4404,3536},Groups=new[]{13,13,12},Plot="Кр",Path=RealmEarthNewCivicsArt.RoadInnFootpath,Yaw=Vector3.forward},
                    new {Name=RealmEarthNewCivicsArt.PotterHomeName,Kind="potterhouse",Position=RealmEarthNewCivicsArt.PotterHomePosition,Triangles=new long[]{30416,3596,2632},Groups=new[]{14,14,13},Plot="Р3",Path=RealmEarthNewCivicsArt.PotterHomeFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.WeaverHomeName,Kind="weaverhouse",Position=RealmEarthNewCivicsArt.WeaverHomePosition,Triangles=new long[]{23552,3508,2800},Groups=new[]{14,14,13},Plot="Р3",Path=RealmEarthNewCivicsArt.WeaverHomeFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.CarpenterHomeName,Kind="carpenterhouse",Position=RealmEarthNewCivicsArt.CarpenterHomePosition,Triangles=new long[]{16276,2492,2132},Groups=new[]{12,12,12},Plot="НП",Path=RealmEarthNewCivicsArt.CarpenterHomeFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.PlainHomeName,Kind="plainhouse",Position=RealmEarthNewCivicsArt.PlainHomePosition,Triangles=new long[]{12128,1584,1312},Groups=new[]{13,13,12},Plot="НП",Path=RealmEarthNewCivicsArt.PlainHomeFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.ReferenceRedName,Kind="refredmanor",Position=RealmEarthNewCivicsArt.ReferenceRedPosition,Triangles=new long[]{27576,15040,7272},Groups=new[]{13,13,12},Plot="Р3",Path=RealmEarthNewCivicsArt.ReferenceRedFootpath,Yaw=Vector3.right},
                    new {Name=RealmEarthNewCivicsArt.ReferenceLogName,Kind="reflogmanor",Position=RealmEarthNewCivicsArt.ReferenceLogPosition,Triangles=new long[]{14268,9948,5648},Groups=new[]{14,14,13},Plot="Р1",Path=RealmEarthNewCivicsArt.ReferenceLogFootpath,Yaw=Vector3.left},
                    new {Name=RealmEarthNewCivicsArt.ReferenceTealName,Kind="refturquoise",Position=RealmEarthNewCivicsArt.ReferenceTealPosition,Triangles=new long[]{19740,12604,6788},Groups=new[]{14,14,12},Plot="ЖС",Path=RealmEarthNewCivicsArt.ReferenceTealFootpath,Yaw=Vector3.left}}){
                    var art=root.Find(civic.Name);Check(art&&art.localPosition==civic.Position,"new civic placement "+civic.Kind);
                    var lod=art.GetComponentInChildren<LODGroup>(true);Check(lod&&lod.GetLODs().Length==3,"new civic native LOD triplet");
                    Check(lod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(civic.Triangles),"new civic exact native triangles");
                    Check(lod.GetLODs().Select(t=>t.renderers.Length).SequenceEqual(civic.Groups),"new civic exact material groups");
                    var native=lod.transform.Find("Native "+civic.Kind+" LOD 0");Check(native,"native civic frame");
                    Vector3 CMarker(string marker)=>native.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                    var co=CMarker("ru_axis_origin");var cx=CMarker("ru_axis_x")-co;var cb=co-CMarker("ru_axis_front");var cu=CMarker("ru_axis_up")-co;
                    Vector3 CPoint(float x,float y,float z)=>co+cx*x+cb*y+cu*z;
                    Check(Vector3.Distance(co,root.TransformPoint(civic.Position))<.002f&&Vector3.Dot((-cb).normalized,root.TransformDirection(civic.Yaw))>.99f,"exact source metres and street facing");
                    var plot=RealmEarthCapitalLayout.Get(civic.Plot);
                    foreach(var rr in lod.GetLODs()[0].renderers){
                        var bounds=rr.bounds;
                        foreach(float x in new[]{bounds.min.x,bounds.max.x})foreach(float z in new[]{bounds.min.z,bounds.max.z}){
                            var c=root.InverseTransformPoint(new Vector3(x,bounds.min.y,z));
                            Check(plot.Contains(c.x,c.z),"actual new civic visible model stays within assigned plot");
                        }
                    }
                    var entry=root.InverseTransformPoint(civic.Kind=="artisanshop"?CPoint(.93f,-4.25f,0):civic.Kind=="bakery"?CPoint(2.9f,-4.70f,0):civic.Kind=="stable"?CPoint(-3,-5.50f,0):civic.Kind=="bathhouse"?CPoint(0,-5.65f,0):civic.Kind=="packhouse"?CPoint(1.3f,-5.65f,0):civic.Kind=="fishexchange"?CPoint(3.9f,-5.65f,0):civic.Kind=="townhouse"?CPoint(-2.52f,-5.1f,0):civic.Kind=="watertower"?CPoint(0,-3.7f,0):civic.Kind=="insurance"?CPoint(0,-5.0f,0):civic.Kind=="creammansion"?CPoint(-3.55f,-5.15f,0):civic.Kind=="drytimber"?CPoint(-3.4f,-6.5f,0):civic.Kind=="drybrick"?CPoint(-3.55f,-5.85f,0):civic.Kind=="yardhouse"?CPoint(-1.95f,-5.0f,0):civic.Kind=="plasterhouse"?CPoint(2.6f,-5.76f,0):civic.Kind=="archivehouse"?CPoint(0,-7.05f,0):civic.Kind=="treasuryhouse"?CPoint(0,-5.95f,0):civic.Kind=="waterembassy"?CPoint(0,-7.80f,0):civic.Kind=="skyembassy"?CPoint(0,-8.12f,0):civic.Kind=="westoffice"?CPoint(0,-5.30f,0):civic.Kind=="marketoffice"?CPoint(0,-5.25f,0):civic.Kind=="roadinn"?CPoint(0,-5.50f,0):civic.Kind=="potterhouse"?CPoint(-2.32f,-4.35f,0):civic.Kind=="weaverhouse"?CPoint(-2.45f,-4.35f,0):civic.Kind=="carpenterhouse"?CPoint(-1.73f,-4.15f,0):civic.Kind=="plainhouse"?CPoint(0,-5.30f,0):civic.Kind=="refredmanor"?CPoint(0,-8.35f,0):civic.Kind=="reflogmanor"?CPoint(3.1f,-7.30f,0):civic.Kind=="refturquoise"?CPoint(0,-6.67f,0):CPoint(0,-5.15f,0));
                    bool across=civic.Kind=="apothecary"||civic.Kind=="bathhouse"||civic.Kind=="fishexchange"||civic.Kind=="townhouse"||civic.Kind=="creammansion"||civic.Kind=="drytimber"||civic.Kind=="drybrick"||civic.Kind=="yardhouse"||civic.Kind=="plasterhouse"||civic.Kind=="archivehouse"||civic.Kind=="waterembassy"||civic.Kind=="marketoffice"||civic.Kind=="potterhouse"||civic.Kind=="weaverhouse"||civic.Kind=="carpenterhouse"||civic.Kind=="plainhouse"||civic.Kind=="refredmanor"||civic.Kind=="reflogmanor"||civic.Kind=="refturquoise";
                    float edge=civic.Kind=="artisanshop"?RealmEarthNewCivicsArt.ArtisanRoadEdge:civic.Kind=="bakery"?RealmEarthNewCivicsArt.BakeryRoadEdge:civic.Kind=="stable"?RealmEarthNewCivicsArt.StableRoadEdge:civic.Kind=="bathhouse"?RealmEarthNewCivicsArt.BathRoadEdge:civic.Kind=="packhouse"?RealmEarthNewCivicsArt.PackhouseRoadEdge:civic.Kind=="fishexchange"?RealmEarthNewCivicsArt.FishExchangeRoadEdge:civic.Kind=="townhouse"?RealmEarthNewCivicsArt.TownhouseRoadEdge:civic.Kind=="watertower"?RealmEarthNewCivicsArt.WaterTowerRoadEdge:civic.Kind=="insurance"?RealmEarthNewCivicsArt.InsuranceRoadEdge:civic.Kind=="creammansion"?RealmEarthNewCivicsArt.CreamMansionRoadEdge:civic.Kind=="drytimber"||civic.Kind=="drybrick"?RealmEarthNewCivicsArt.WarehouseRoadEdge:civic.Kind=="yardhouse"||civic.Kind=="plasterhouse"?RealmEarthNewCivicsArt.WestHomesRoadEdge:civic.Kind=="archivehouse"?RealmEarthNewCivicsArt.ArchiveRoadEdge:civic.Kind=="treasuryhouse"?RealmEarthNewCivicsArt.TreasuryRoadEdge:civic.Kind=="waterembassy"?RealmEarthNewCivicsArt.WaterEmbassyRoadEdge:civic.Kind=="skyembassy"?RealmEarthNewCivicsArt.SkyEmbassyRoadEdge:civic.Kind=="westoffice"?RealmEarthNewCivicsArt.WestOfficeRoadEdge:civic.Kind=="marketoffice"?RealmEarthNewCivicsArt.MarketOfficeRoadEdge:civic.Kind=="roadinn"?RealmEarthNewCivicsArt.RoadInnRoadEdge:civic.Kind=="potterhouse"?RealmEarthNewCivicsArt.R3WestRoadEdge:civic.Kind=="weaverhouse"?RealmEarthNewCivicsArt.R3WestRoadEdge:civic.Kind=="carpenterhouse"?RealmEarthNewCivicsArt.LowerPosadEastRoadEdge:civic.Kind=="plainhouse"?RealmEarthNewCivicsArt.LowerPosadEastRoadEdge:civic.Kind=="refredmanor"?RealmEarthNewCivicsArt.ReferenceRedRoadEdge:civic.Kind=="reflogmanor"?RealmEarthNewCivicsArt.ReferenceLogRoadEdge:civic.Kind=="refturquoise"?RealmEarthNewCivicsArt.ReferenceTealRoadEdge:RealmEarthNewCivicsArt.PharmacyRoadEdge;
                    for(int n=0;n<=30;n++){
                        float routeX=across?entry.x+(edge-entry.x)*n/30:entry.x,routeZ=across?entry.z:entry.z+(edge-entry.z)*n/30;
                        if(Blocked(routeX,routeZ)){
                            var blockers=Physics.OverlapCapsule(W(routeX,.36f,routeZ),W(routeX,1.43f,routeZ),.29f,~0,QueryTriggerInteraction.Ignore);
                            Check(false,"civic foot route to existing street clear: "+civic.Kind+" at "+routeX+","+routeZ+" blocked by "+string.Join(", ",blockers.Select(c=>c.name)));
                        }
                    }
                    Check(Blocked(civic.Position.x,civic.Position.z),"solid closed body");
                    var path=transforms.Single(t=>t.name==civic.Path);Check(path.GetComponent<MeshFilter>().sharedMesh.vertexCount==4&&!path.GetComponent<Collider>()&&path.GetComponent<Renderer>().sharedMaterial==paving,"one simple flat street link");
                    Check(!art.GetComponentInChildren<DemoInteractable>(), "no invented NPC or service interaction");
                }
                foreach(var heritage in new[]{
                    new {Name=RealmEarthNewCivicsArt.RoundCarvedName,Kind="roundcarvedhome",Position=RealmEarthNewCivicsArt.RoundCarvedPosition,Plot="Р3",Path=RealmEarthNewCivicsArt.RoundCarvedFootpath,Triangles=new long[]{6968,4504,2504},Groups=new[]{13,13,11},EntryX=5.35f,EntryY=-.9f,Edge=67f},
                    new {Name=RealmEarthNewCivicsArt.JoinedLogName,Kind="joinedloghouse",Position=RealmEarthNewCivicsArt.JoinedLogPosition,Plot="Б8",Path=RealmEarthNewCivicsArt.JoinedLogFootpath,Triangles=new long[]{12844,6492,3380},Groups=new[]{11,11,10},EntryX=0f,EntryY=-3.2f,Edge=-159f},
                    new {Name=RealmEarthNewCivicsArt.DarkChapelName,Kind="darkwoodchapel",Position=RealmEarthNewCivicsArt.DarkChapelPosition,Plot="Ус",Path=RealmEarthNewCivicsArt.DarkChapelFootpath,Triangles=new long[]{18000,9568,4452},Groups=new[]{13,13,11},EntryX=0f,EntryY=-6f,Edge=-74f},
                    new {Name=RealmEarthNewCivicsArt.CarvedCourtName,Kind="carvedcourt",Position=RealmEarthNewCivicsArt.CarvedCourtPosition,Plot="Остр",Path=RealmEarthNewCivicsArt.CarvedCourtFootpath,Triangles=new long[]{25092,14900,7664},Groups=new[]{14,14,12},EntryX=2.24f,EntryY=-8.25f,Edge=-159f},
                    new {Name=RealmEarthNewCivicsArt.StoneGuestHallName,Kind="stoneguesthall",Position=RealmEarthNewCivicsArt.StoneGuestHallPosition,Plot="ПЗ-1",Path=RealmEarthNewCivicsArt.StoneGuestHallFootpath,Triangles=new long[]{8834,5642,2918},Groups=new[]{14,14,13},EntryX=0f,EntryY=-7.95f,Edge=2f}}){
                    var art=root.Find(heritage.Name);Check(art&&art.localPosition==heritage.Position,"heritage placement");
                    var lod=art.GetComponentInChildren<LODGroup>(true);Check(lod&&lod.GetLODs().Length==3,"heritage LODs");
                    Check(lod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(heritage.Triangles),"heritage native triangle budgets");
                    Check(lod.GetLODs().Select(t=>t.renderers.Length).SequenceEqual(heritage.Groups),"heritage native material groups");
                    var native=lod.transform.Find("Native "+heritage.Kind+" LOD 0");Check(native,"heritage source frame");
                    Vector3 Marker(string marker)=>native.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                    var origin=Marker("ru_axis_origin");
                    var entry=root.InverseTransformPoint(origin+(Marker("ru_axis_x")-origin)*heritage.EntryX+(origin-Marker("ru_axis_front"))*heritage.EntryY);
                    var plot=RealmEarthCapitalLayout.Get(heritage.Plot);
                    foreach(var rr in lod.GetLODs()[0].renderers)foreach(float x in new[]{rr.bounds.min.x,rr.bounds.max.x})foreach(float z in new[]{rr.bounds.min.z,rr.bounds.max.z}){
                        var loc=root.InverseTransformPoint(new Vector3(x,rr.bounds.min.y,z));Check(plot.Contains(loc.x,loc.z),"heritage model inside lot");
                    }
                    Check(Blocked(heritage.Position.x,heritage.Position.z),"heritage closed volume");
                    for(int n=0;n<=30;n++)Check(!Blocked(entry.x+(heritage.Edge-entry.x)*n/30,entry.z),"heritage actual entry route clear");
                    Check(transforms.Single(t=>t.name==heritage.Path).GetComponent<MeshFilter>().sharedMesh.vertexCount==4,"heritage simple path");
                    Check(!art.GetComponentInChildren<DemoInteractable>(),"heritage no invented service");
                }
                Check(root.Find(RealmEarthUrbanArt.Shop)!=null&&!Blocked(126,-109),"earlier timber shop and reserved well access retained");
                var millArt=root.Find(RealmEarthWindmillArt.Name);Check(millArt&&millArt.localPosition==RealmEarthWindmillArt.Position,"postmill in existing farmland beyond the walls");
                var stationary=millArt.Find(RealmEarthWindmillArt.BodyName);var rotating=millArt.Find(RealmEarthWindmillArt.RotorName);
                Check(stationary&&rotating,"separate stationary building and actual rotating sails");
                var bodyLod=stationary.GetComponentInChildren<LODGroup>(true);var rotorLod=rotating.GetComponentInChildren<LODGroup>(true);
                Check(bodyLod&&rotorLod&&bodyLod.GetLODs().Length==3&&rotorLod.GetLODs().Length==3,"both native mill triplets");
                Check(bodyLod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{11188,1748,1188}),"exact mill body geometry");
                Check(rotorLod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{1060,412,268})&&rotating.GetComponentsInChildren<Collider>(true).Length==0,"exact independent sail geometry without rotating colliders");
                var rotorMotion=rotating.GetComponentInChildren<RealmWindmillRotorMotion>();Check(rotorMotion,"rotor driver attached");
                var millHub=rotorMotion.transform.position;var millFixed=stationary.position;var oldRotorPoint=rotorMotion.transform.TransformPoint(Vector3.right);
                for(int n=0;n<60;n++)rotorMotion.Advance(1f/60f);
                Check(Mathf.Abs(rotorMotion.Phase-7)<.002f&&Vector3.Distance(rotorMotion.transform.position,millHub)<.001f&&Vector3.Distance(stationary.position,millFixed)<.001f&&Vector3.Distance(rotorMotion.transform.TransformPoint(Vector3.right),oldRotorPoint)>.1f,"actual rotor rotates steadily about anchored hub; body unchanged");
                Ground(-170,-251,0,"dry mill rear viewing point");Check(Blocked(-171,-245)&&Blocked(-171,-241.9f),"real mill foundation and farm fence block");
                var nativeBody=bodyLod.transform.Find("Native millbody LOD 0");Check(nativeBody,"actual source marker frame for mill");
                Vector3 MMarker(string marker)=>nativeBody.GetComponentsInChildren<Transform>(true).Single(t=>t.name==marker).position;
                var mo=MMarker("ru_axis_origin");var mx=MMarker("ru_axis_x")-mo;var mb=mo-MMarker("ru_axis_front");var mu=MMarker("ru_axis_up")-mo;
                Check(Vector3.Distance(millHub,mo-mb*2+mu*4.13f)<.002f,"detached rotor exact physical hub alignment");
                var millEntry=root.InverseTransformPoint(mo+mx*1.1f+mb*4.45f);
                for(int n=0;n<=40;n++)Check(!Blocked(millEntry.x,millEntry.z+(RealmEarthWindmillArt.RoadEdge-millEntry.z)*n/40),"native clear rear footpath to outer bypass");
                var millPath=transforms.Single(t=>t.name==RealmEarthWindmillArt.FootpathName);Check(millPath.GetComponent<MeshFilter>().sharedMesh.vertexCount==4&&!millPath.GetComponent<Collider>()&&millPath.GetComponent<Renderer>().sharedMaterial==paving,"one flat mill approach, no blocking collider");
                Check(!millArt.GetComponentInChildren<DemoInteractable>(), "decorative mill not invented gameplay");
                var actions=root.GetComponentsInChildren<DemoInteractable>(true);
                Check(actions.Count(a=>a.action==DemoInteraction.SenateChoice)==3&&actions.Where(a=>a.action==DemoInteraction.SenateChoice).Select(a=>a.senateParty).Distinct().Count()==3,"all three existing Senate factions");
                Check(actions.Count(a=>a.action==DemoInteraction.Recruit)==1&&actions.Count(a=>a.action==DemoInteraction.Temple)==1&&actions.Count(a=>a.action==DemoInteraction.HuntingBoard)==1,"original recruiter, temple, hunt board");
                var waystone=actions.Single(a=>a.action==DemoInteraction.Temple);
                Check(Vector3.Distance(waystone.transform.localPosition,new Vector3(-130,.14f,52.1f))<.002f,"sole revival interaction on approved accessible forecourt");
                Check(!TempleBlocked(-132,52.1f,.14f)&&!Blocked(RealmEarthCapitalLayout.Revive.X,RealmEarthCapitalLayout.Revive.Z),"clear waystone side approach and relocated safe revival approach");
                Check(actions.Count(a=>a.action==DemoInteraction.ToRealmDungeon)==1&&actions.Count(a=>a.action==DemoInteraction.ToTown)==1&&actions.Count(a=>a.action==DemoInteraction.ToRegion)==2,"all four old travel actions");
                var caps=actions.Where(a=>a.action==DemoInteraction.ToCapital).ToArray();
                Check(caps.Length==3&&caps.All(a=>a.targetRealm!=Kingdom.Earth)&&caps.Select(a=>a.targetRealm).Distinct().Count()==3,"three distinct capital destinations");
                Check(actions.Count(a=>a.action==DemoInteraction.ToEarthProvince)==1,"explicit reversible province exit");
                var landing=RealmEarthCapitalLayout.Get("Л");
                Ground(landing.X,landing.Z,0,"external landing beyond northern wall");
                Check(landing.Z-landing.Depth*.5f>RealmEarthCapitalLayout.HalfZ&&!Blocked(landing.X,landing.Z),"clear external landing");
                Check(Mathf.Abs(actions.Single(a=>a.action==DemoInteraction.ToRealmDungeon).transform.localPosition.z-94)<.01f,"P1 remains in its approved rift plaza");
                Check(!Blocked(165,94)&&Blocked(183,110)&&Blocked(201,94),"open western approach and real low rift plaza perimeter");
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
                    var marfa=root.Find("Market actor marfa");Check(marfa&&marfa.localPosition==new Vector3(57,0,-71),"exact original Marfa identity and economic position remain");
                    var seller=root.Find("Market actor earth_market");Check(seller&&Vector3.Distance(seller.localPosition,sellerLocal)<.002f,"real relocated Savely entry point");
                    Check(root.GetComponentsInChildren<DemoInteractable>(true).Count(a=>a.action==DemoInteraction.AuctionHouse)==1,"one original auction, at approved square");
                    Check(root.Find("Auction house").localPosition==new Vector3(RealmEarthCapitalLayout.Auction.X,0,RealmEarthCapitalLayout.Auction.Z),"auction exact relocated anchor");
                    RealmTownActor.BindGuides(root,game,false);
                    Check(actions.Where(a=>a.action==DemoInteraction.SenateChoice).All(a=>a.GetComponent<RealmTownActor>()),"three existing Senate envoys have walk routines");
                    RealmEarthNewResidents.Build(game,p,root);RealmEarthNewResidents.Build(game,p,root);
                    foreach(var id in new[]{"earth_tikhon","earth_miroslava"}){
                        var person=root.Find(id);Check(person,"two additional roster citizens at existing facilities");
                        Check(RealmEarthNpcRoster.Find(id,out var entry),"exact roster identity");
                        var avatar=person.GetComponentInChildren<RealmVisualAvatar>(true);
                        Check(avatar&&avatar.UsesAuthoredHuman&&avatar.AuthoredVariant==entry.Variant,"actual native individual citizen at capital facility");
                    }

                    RealmSkyNpcRosterSmoke.VerifyWorld(world,game);
                }finally{UnityEngine.Object.DestroyImmediate(marketFixture);}
                // Native in-place minor town smoke (new art does not alter travel or NPC anchors).
                foreach(int townIndex in new[]{0,1}){
                    world.EnsureMinorTown(townIndex);var minor=world.MinorTowns[townIndex];
                    Check(!minor.activeSelf,"minor town lazy activation");
                    minor.SetActive(true);Physics.SyncTransforms();var tr=minor.transform;
                    var homes=townIndex==0?new[]{
                        (RealmEarthNewCivicsArt.GoldIzbaName,"goldizba",RealmEarthNewCivicsArt.GoldIzbaPosition,4f,.85f,3.2f,new long[]{6572,3460,2020}),
                        (RealmEarthNewCivicsArt.SteepGableName,"steepgabledwelling",RealmEarthNewCivicsArt.SteepGablePosition,3.55f,.62f,-3.2f,new long[]{6508,3268,1856}),
                        (RealmEarthNewCivicsArt.PorchCottageName,"porchcottage",RealmEarthNewCivicsArt.PorchCottagePosition,0f,-4.22f,3.2f,new long[]{5412,3484,1864})}:
                        new[]{(RealmEarthNewCivicsArt.GlazedVerandaName,"glazedveranda",RealmEarthNewCivicsArt.GlazedVerandaPosition,1.52f,-4.95f,-3.2f,new long[]{5864,3604,2200})};
                    foreach(var (name,kind,pos,x,y,edge,tri) in homes){
                        var section=tr.Find(name);Check(section&&section.localPosition==pos,"new historic dwelling at measured vacant minor town lot");
                        var lod=section.GetComponentInChildren<LODGroup>(true);Check(lod&&lod.GetLODs().Length==3,"minor town native LODs");
                        Check(lod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"minor town native exact triangles");
                        var native=lod.transform.Find("Native "+kind+" LOD 0");Check(native,"minor town native preserved axes");
                        Vector3 Mark(string m)=>native.GetComponentsInChildren<Transform>(true).Single(t=>t.name==m).position;
                        var origin=Mark("ru_axis_origin");
                        var e=tr.InverseTransformPoint(origin+(Mark("ru_axis_x")-origin)*x+(origin-Mark("ru_axis_front"))*y);
                        foreach(var rr in lod.GetLODs()[0].renderers)foreach(float xx in new[]{rr.bounds.min.x,rr.bounds.max.x})foreach(float zz in new[]{rr.bounds.min.z,rr.bounds.max.z}){
                            var c=tr.InverseTransformPoint(new Vector3(xx,rr.bounds.min.y,zz));
                            Check(Mathf.Abs(c.x)<MinorTownArt.Width*.5f&&Mathf.Abs(c.z)<MinorTownArt.Depth*.5f&&Mathf.Abs(c.x)>3.2f,"minor town geometry stays off street and on parcel");
                        }
                        for(int n=0;n<=20;n++){float xx=e.x+(edge-e.x)*n/20;
                            var low=tr.TransformPoint(new Vector3(xx,.38f,e.z));var high=tr.TransformPoint(new Vector3(xx,1.42f,e.z));
                            Check(!Physics.CheckCapsule(low,high,.28f,~0,QueryTriggerInteraction.Ignore),"minor town actual entrance clear");
                        }
                        Check(!section.GetComponentInChildren<DemoInteractable>(),"no new false services");
                    }
                    var extension=tr.Find("Approved eastern settlement terrain");
                    Check(extension&&extension.GetComponent<MeshCollider>()&&tr.Find("Approved eastern service street"),"approved east-only walkable ground and service road");
                    foreach(var plot in RealmEarthMinorTownAssets.Plots.Where(p=>p.Town==townIndex)){
                        var section=tr.Find(plot.Name);Check(section&&section.localPosition==plot.Position,"approved seven native model placements");
                        var lod=section.GetComponentInChildren<LODGroup>(true);Check(lod&&lod.GetLODs().Length==3,"approved native model LODs");
                        var native=lod.transform.Find("Native "+plot.Kind+" LOD 0");Check(native,"preserved source orientation markers");
                        Vector3 Mark(string m)=>native.GetComponentsInChildren<Transform>(true).Single(t=>t.name==m).position;
                        var origin=Mark("ru_axis_origin");
                        var e=tr.InverseTransformPoint(origin+(Mark("ru_axis_x")-origin)*plot.EntryX+(origin-Mark("ru_axis_front"))*plot.EntryY);
                        var expectedTriangles=plot.Kind=="saltshed"?new long[]{2696,1772,1112}:plot.Kind=="villagepottery"?new long[]{4248,2984,1684}:plot.Kind=="gildedoffice"?new long[]{10524,5812,2756}:plot.Kind=="raisedgranary"?new long[]{2284,1624,928}:plot.Kind=="honeyhouse"?new long[]{4520,2944,1632}:plot.Kind=="villagebakery"?new long[]{3196,2196,1424}:new long[]{2964,2116,1520};
                        var actualTriangles=lod.GetLODs().Select(t=>t.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).ToArray();
                        Check(actualTriangles.SequenceEqual(expectedTriangles),"exact approved native triangles "+plot.Kind+": expected "+string.Join(",",expectedTriangles)+", actual "+string.Join(",",actualTriangles));
                        foreach(var rr in lod.GetLODs()[0].renderers)foreach(float xx in new[]{rr.bounds.min.x,rr.bounds.max.x})foreach(float zz in new[]{rr.bounds.min.z,rr.bounds.max.z}){
                            var c=tr.InverseTransformPoint(new Vector3(xx,rr.bounds.min.y,zz));
                            Check(c.x>RealmEarthMinorTownLayout.LaneEdge&&c.x<RealmEarthMinorTownLayout.East&&Mathf.Abs(c.z)<RealmEarthMinorTownLayout.North,"actual native new model remains in permitted east plot");
                        }
                        for(int n=0;n<=32;n++){float xx=e.x+(RealmEarthMinorTownLayout.LaneEdge-e.x)*n/32;
                            Check(!Physics.CheckCapsule(tr.TransformPoint(new Vector3(xx,.38f,e.z)),tr.TransformPoint(new Vector3(xx,1.42f,e.z)),.28f,~0,QueryTriggerInteraction.Ignore),"clear actual service street-to-entrance route");
                        }
                        if(plot.Kind=="postmill"){
                            var rotor=lod.transform.Find("Honey mill independent sail pivot");
                            Check(rotor&&rotor.GetComponentsInChildren<MeshRenderer>(true).Length==12&&rotor.GetComponentsInChildren<Collider>(true).Length==0,"native all three LOD rotor geometry independent");
                            var motion=rotor.GetComponent<RealmWindmillRotorMotion>();var hub=rotor.position;motion.Advance(.1f);
                            Check(motion.Phase>0&&Vector3.Distance(hub,rotor.position)<.001f,"real native rotating hub stays fixed");
                        }
                        Check(!section.GetComponentInChildren<DemoInteractable>(),"no unapproved new vendor or quest");
                    }
                    for(float zz=-18;zz<=18;zz+=.75f){
                        var point=tr.TransformPoint(new Vector3(RealmEarthMinorTownLayout.LaneCenter,0,zz));
                        Check(Physics.Raycast(point+Vector3.up*2,Vector3.down,out var groundHit,3,~0,QueryTriggerInteraction.Ignore)&&Mathf.Abs(groundHit.point.y-point.y)<.10f,"new service road has actual ground");
                        Check(!Physics.CheckCapsule(point+Vector3.up*.38f,point+Vector3.up*1.42f,.28f,~0,QueryTriggerInteraction.Ignore),"clear actual service road");
                    }
                    var atlas=RealmAtlasData.LocalDomain(townIndex==0?DemoArea.SaltFord:DemoArea.HoneyOutpost);
                    Check(atlas.xMin==-19&&atlas.xMax==35&&atlas.yMin==-21&&atlas.yMax==21,"correct expanded atlas extent");
                    Check(tr.GetComponentsInChildren<DemoInteractable>(true).Count(q=>q.action==DemoInteraction.TownErrand)==RealmTowns.Population(townIndex),"existing town population unchanged");
                    foreach(var resident in tr.GetComponentsInChildren<DemoInteractable>(true).Where(a=>a.action==DemoInteraction.TownErrand)){
                        var a=resident.GetComponentInChildren<RealmVisualAvatar>(true);
                        Check(a&&a.UsesAuthoredHuman&&a.AuthoredVariant==RealmEarthNpcRoster.TownVariant(townIndex,resident.npcIndex),"individual native town resident, preserved errand identity");
                    }
                    var actorProbe=Geometry.Group("Private resident native fixture game",fixture.transform,Vector3.zero);
                    try {
                        var probe=actorProbe.AddComponent<DemoBootstrap>();
                        RealmEarthNewResidents.BuildMinor(probe,p,tr,townIndex);RealmEarthNewResidents.BuildMinor(probe,p,tr,townIndex);
                        var citizens=tr.GetComponentsInChildren<DemoInteractable>(true).Where(a=>a.action==DemoInteraction.CitizenTalk).ToArray();
                        Check(citizens.Length==(townIndex==0?4:3)&&citizens.Select(a=>a.npcId).Distinct().Count()==citizens.Length,"unique local facility citizens, idempotent");
                        foreach(var resident in citizens){
                            var a=resident.GetComponentInChildren<RealmVisualAvatar>(true);
                            Check(RealmEarthNpcRoster.Find(resident.npcId,out var entry)&&entry.Town==townIndex&&a&&a.UsesAuthoredHuman&&a.AuthoredVariant==entry.Variant,"exact individual workhouse citizen");
                            Check(RealmEarthNewResidents.KnownInArea(resident.npcId,townIndex==0?DemoArea.SaltFord:DemoArea.HoneyOutpost)&&!RealmEarthNewResidents.KnownInArea(resident.npcId,DemoArea.EarthCapital),"no cross-city dialogue");
                        }
                    }finally{UnityEngine.Object.DestroyImmediate(actorProbe);}

                    minor.SetActive(false);Physics.SyncTransforms();
                }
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
