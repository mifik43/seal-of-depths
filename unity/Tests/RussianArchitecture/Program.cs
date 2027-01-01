using System.Text.Json;using SealUnity;using UnityEngine;
using U=UnityEngine.Object;
class Program {
 static int n;
 static void Check(bool v,string label){if(!v)throw new Exception("FAIL "+label);n++;}
 static Vector3 V(float x,float y,float z)=>new(x,y,z);
 static float[] A(JsonElement e)=>e.EnumerateArray().Select(x=>x.GetSingle()).ToArray();
 static bool Occupied(GameObject root,Vector3 p){
  // Deterministic host OBB check of sampled capsule centers, not Unity physics.
  foreach(var c in root.GetComponentsInChildren<BoxCollider>(true)){
   var half=c.size*.5f;var scale=c.transform.lossyScale;
   for(int i=0;i<=12;i++){
    var q=c.transform.InverseTransformPoint(p+Vector3.up*(.36f+1.07f*i/12));
    float dx=Math.Max(0,Math.Abs(q.x)-half.x)*scale.x,dy=Math.Max(0,Math.Abs(q.y)-half.y)*scale.y,dz=Math.Max(0,Math.Abs(q.z)-half.z)*scale.z;
    if(dx*dx+dy*dy+dz*dz<.29f*.29f-1e-5)return true;
   }
  }return false;
 }
 static void Main(string[] args){
  string basePath=Path.GetFullPath(args.Length==0?Directory.GetCurrentDirectory():args[0]),assets=Path.Combine(basePath,"unity/Assets/Resources"),source=Path.Combine(basePath,"unity/SourceAssets/RussianArchitecture");
  var text=File.ReadAllText(Path.Combine(assets,"Models/ru_building_materials.json"));
  Resources.Data["Models/ru_building_materials"]=new TextAsset{text=text};
  var j=JsonDocument.Parse(text).RootElement;
  foreach(var d in j.GetProperty("materials").EnumerateArray()){
   var file=d.GetProperty("texture").GetString();if(file!="")Resources.Data["Textures/"+file]=file=="ru_albedo_c51d041d6a2309"?new Texture2D{width=512,height=1024}:new Texture2D();
  }
  foreach(var l in j.GetProperty("levels").EnumerateArray()){
   string key=l.GetProperty("name").GetString();var kind=key.Split('_')[0];
   var prefab=new GameObject("stub native "+key);prefab.transform.localScale=V(.01f,.01f,.01f);prefab.transform.localRotation=Quaternion.Euler(0,37,0);
   foreach(var (name,p) in new[]{("origin",V(0,0,0)),("x",V(1,0,0)),("front",V(0,0,-1)),("up",V(0,1,0))})Geometry.Group("ru_axis_"+name,prefab.transform,p);
   var mins=A(l.GetProperty("bounds")[0]);var maxs=A(l.GetProperty("bounds")[1]);var lo=V(mins[0],mins[2],mins[1]);var hi=V(maxs[0],maxs[2],maxs[1]);var bounds=new Bounds((lo+hi)*.5f,hi-lo);
   var raw=File.ReadAllBytes(Path.Combine(source,key+".glb"));var js=JsonDocument.Parse(raw.AsMemory(20,BitConverter.ToInt32(raw,12))).RootElement;
   foreach(var mesh in js.GetProperty("meshes").EnumerateArray()){
    var prim=mesh.GetProperty("primitives")[0];var ma=js.GetProperty("materials")[prim.GetProperty("material").GetInt32()].GetProperty("name").GetString().Split('.')[0].Replace('-','_');
    int tris=js.GetProperty("accessors")[prim.GetProperty("indices").GetInt32()].GetProperty("count").GetInt32()/3;
    var o=Geometry.Group("seal_ru_"+(kind.StartsWith("palace")?"palace":kind)+"_"+ma,prefab.transform,Vector3.zero);
    o.AddComponent<MeshFilter>().sharedMesh=new Mesh{name=o.name,bounds=bounds,triangles=tris};o.AddComponent<MeshRenderer>();
   }
   Resources.Data["Models/ru_"+key]=prefab;
  }
  var root=new GameObject("Host test district");var pal=new DemoPalette();
  Check(RealmRussianArchitecture.TryBuildCapital(root.transform,pal,out var b),"actual runtime mount call over synthetic native resource data");
  Check(b.Length==3,"three models");
  foreach(var building in b){var levels=building.Lod.GetLODs();Check(levels.Length==3,building.Kind+" LODs");long last=long.MaxValue;foreach(var level in levels){long c=level.renderers.Sum(r=>(long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);Check(c<last&&c<=60000,"LOD budget");last=c;}
   Check(building.Root.GetComponentsInChildren<BoxCollider>(true).Length>=5,"independent colliders");
   Check(Math.Abs(building.LocalBounds.min.y)<.06,"grounded model");
  }
  for(float x=-6.25f;x<=6.25f;x+=2.5f)for(int z=-24;z<=22;z+=2)Check(!Occupied(root,V(x,.08f,z)),"old route");
  foreach(float y in new[]{-3.20f,-2.62f,-2.0f,-1.2f,-.5f})Check(!Occupied(root,b[1].SourcePoint(-1.275f,y,.28f)),"market arch open "+y);
  Check(Occupied(root,b[1].SourcePoint(-7.65f,-2.62f,.3f)),"market pier");
  Check(Occupied(root,b[1].SourcePoint(-1.275f,2.52f,.3f)),"market back");
  foreach(float y in new[]{-4.25f,-3.72f,-3.18f,-2.9f,-2.45f})Check(!Occupied(root,b[2].SourcePoint(-.45f,y,y<=-4.0f?.06f:y<=-3.46f?.25f:y<=-3.02f?.45f:.53f)),"smithy front "+y);
  Check(Occupied(root,b[2].SourcePoint(-2.65f,-2.9f,.53f)),"smithy wall");
  Check(Occupied(root,b[2].SourcePoint(-.45f,.25f,.53f)),"smithy furnace");
  Check(Occupied(root,b[0].SourcePoint(-2,0,.5f)),"house closed");
  Check(!Occupied(root,b[0].SourcePoint(-.23f,-5.5f,.1f)),"house approach");
  // The actual marker-derived seller spot must stand beside the corner stall,
  // not in a table/column. Compare against source coordinates independently.
  Check(RealmRussianArchitecture.TryMarketMerchantStall(root.transform,out var merchant,out var facing),"existing corner seller anchor");
  var home=b[1].SourcePoint(5.25f,-4.75f,0);var front=b[1].SourcePoint(4.25f,-4.75f,0);var approach=b[1].SourcePoint(3.05f,-4.75f,0);
  Check(Vector3.Distance(merchant,root.transform.InverseTransformPoint(home))<.0001f,"actual native marker position");
  var orientation=Geometry.Group("Seller facing probe",root.transform,merchant);orientation.transform.localRotation=facing;
  Check(Vector3.Dot(orientation.transform.TransformDirection(Vector3.forward),(front-home).normalized)>.999f,"seller faces court, including reflected import");
  Check(!Occupied(root,home)&&!Occupied(root,approach)&&Vector3.Distance(home,approach)<2.8f,"real corner capsule and accessible customer space");
  // Test line toward interaction point along the open side of the counter in the
  // same OBB model – native gate separately exercises actual physics.
  for(int step=0;step<=50;step++){
   var q=approach+Vector3.up*1.6f+(home+Vector3.up*.8f-approach-Vector3.up*1.6f)*(step/50f);
   foreach(var collider in root.GetComponentsInChildren<BoxCollider>(true)){var local=collider.transform.InverseTransformPoint(q);var half=collider.size*.5f;Check(Math.Abs(local.x)>half.x||Math.Abs(local.y)>half.y||Math.Abs(local.z)>half.z,"seller eye line outside actual market OBB");}
  }
  Check(RealmRussianArchitecture.TryBuildMansion(root.transform,pal,out var mansion),"independent fourth green residence actual mount");
  Check(mansion.Kind=="mansion"&&Math.Abs(mansion.Scale-.9f)<.001f&&mansion.Lod.GetLODs().Length==3,"human scale and 3 LODs");
  var levelsM=mansion.Lod.GetLODs();Check(levelsM.Select(l=>l.renderers.Sum(r=>(long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{53988,19816,8692}),"exact actual mansion triangle budgets");
  var boxM=mansion.LocalBounds;Check(Math.Abs(boxM.min.y)<.06&&Math.Abs(boxM.size.y-8.86545f)<.02,"grounded exact imported metres");
  var worldMin=mansion.Root.transform.TransformPoint(boxM.min);var worldMax=mansion.Root.transform.TransformPoint(boxM.max);
  float xMinM=Math.Min(worldMin.x,worldMax.x),xMaxM=Math.Max(worldMin.x,worldMax.x),zMinM=Math.Min(worldMin.z,worldMax.z),zMaxM=Math.Max(worldMin.z,worldMax.z);
  Check(xMinM>7.7f&&xMaxM<16.3f&&zMinM>7f&&zMaxM<15f,"central avenue and eastern fountain approach reserve");
  var fx=Math.Max(0,xMinM-7.3f);var fz=Math.Max(0,17-zMaxM);Check(Math.Sqrt(fx*fx+fz*fz)-1.42f>.66f&&20.25f-xMaxM>4f,"actual imported visible clearance from fountain and garden");

  for(float x=-6.25f;x<=6.25f;x+=2.5f)for(int z=-24;z<=22;z+=2)Check(!Occupied(root,V(x,.08f,z)),"unchanged central path after fourth house");
  Check(!Occupied(root,V(7.3f,.08f,15.2f))&&!Occupied(root,V(17.2f,.08f,11)),"fountain and east garden passage clear");
  foreach(float y in new[]{-5.45f,-5.00f,-4.58f,-4.24f,-3.85f})Check(!Occupied(root,mansion.SourcePoint(-2.9f,y,y<=-5.15f?0:y<=-4.78f?.19f:y<=-4.42f?.38f:.57f)),"leading capsule clears real doorstep tread "+y);
  Check(Occupied(root,mansion.SourcePoint(-2.9f,-3.4f,.57f)),"closed entrance stays solid");
  Check(Occupied(root,V(15.2f,.12f,11)),"expanded masonry catches stale save position; existing RestorePosition rejects blocked capsule");
  Check(RealmRussianArchitecture.TryBuildHotel(root.transform,pal,out var hotel),"independent fifth closed corner hotel mount");
  Check(hotel.Kind=="hotel"&&Math.Abs(hotel.Scale-.9f)<.001f&&hotel.Lod.GetLODs().Length==3,"hotel source scale and three LODs");
  Check(hotel.Lod.GetLODs().Select(l=>l.renderers.Sum(r=>(long)r.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{51128,19532,8512}),"exact hotel geometry budgets");
  Check(hotel.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{13,13,12}),"hotel material groups");
  var hb=hotel.LocalBounds;var ha=hotel.Root.transform.TransformPoint(hb.min);var hz=hotel.Root.transform.TransformPoint(hb.max);
  float hx0=Math.Min(ha.x,hz.x),hx1=Math.Max(ha.x,hz.x),hz0=Math.Min(ha.z,hz.z),hz1=Math.Max(ha.z,hz.z);
  Check(Math.Abs(hb.min.y)<.06&&Math.Abs(hb.size.y-9f)<.02,"hotel grounded source metres");
  Check(hx0>18.8f&&hx1<27.2f&&hz0>17f&&hz1<27f,"north-east footprint clear of every existing capital building and edge");
  Check(hx0-xMaxM>2.5f&&hz0-zMaxM>2f,"new hotel physically separate from green mansion");
  Check(RealmRussianArchitecture.ReserveHotelGround(hx0,hz0)&&RealmRussianArchitecture.ReserveHotelGround(hx1,hz1)&&!RealmRussianArchitecture.ReserveHotelGround(22,9)&&!RealmRussianArchitecture.ReserveHotelGround(0,0),"scenic grass reserve exactly new footprint; existing garden/path intact");
  Vector3 HotelPoint(float x,float y,float z)=>hotel.SourcePoint(3.79f+(x-y)*.70710678f,-2.84f+(x+y)*.70710678f,z);
  foreach(var step in new[]{(-2.05f,0f),(-1.69f,0f),(-1.40f,.19f),(-1.06f,.38f),(-.70f,.57f),(-.46f,.57f)})
   Check(!Occupied(root,HotelPoint(0,step.Item1,step.Item2)),"clear actual diagonal hotel porch step "+step.Item1);
  Check(Occupied(root,HotelPoint(0,-.10f,.57f)),"closed hotel door blocks capsule, no invisible portal");
  Check(Occupied(root,hotel.SourcePoint(0,0,.1f)),"hotel main body solid");
  Check(Occupied(root,hotel.SourcePoint(4.0f,1.0f,.1f)),"hotel adjoining right wing solid");
  Check(Occupied(root,hotel.SourcePoint(-.81f,-4.42f,0)),"visible bench has physical collision");
  var entry=HotelPoint(0,-2.05f,0);
  for(float x=16.8f;x<entry.x;x+=.2f)Check(!Occupied(root,V(x,.08f,entry.z)),"open pedestrian route from capital inner courtyard to angled hotel");
  for(float x=-6.25f;x<=6.25f;x+=2.5f)for(int z=-24;z<=22;z+=2)Check(!Occupied(root,V(x,.08f,z)),"old central route unchanged after hotel");
  Check(!Occupied(root,V(17.2f,.08f,11))&&!Occupied(root,V(7.3f,.08f,15.2f)),"mansion and fountain approach unchanged after hotel");
  var missingHotel=new GameObject("Missing fifth hotel resource");var savedH=Resources.Data["Models/ru_hotel_2"];Resources.Data.Remove("Models/ru_hotel_2");
  Check(RealmRussianArchitecture.TryBuildCapital(missingHotel.transform,pal,out var oldDistrict)&&oldDistrict.Length==3&&RealmRussianArchitecture.TryBuildMansion(missingHotel.transform,pal,out _),"missing fifth asset keeps all four author-made buildings");
  Check(!RealmRussianArchitecture.TryBuildHotel(missingHotel.transform,pal,out _)&&!missingHotel.transform.Find(RealmRussianArchitecture.HotelName),"missing hotel leaves original empty plot no partial geometry");Resources.Data["Models/ru_hotel_2"]=savedH;
  var newFallback=new GameObject("Missing fourth mansion resource");var savedM=Resources.Data["Models/ru_mansion_2"];Resources.Data.Remove("Models/ru_mansion_2");
  Check(RealmRussianArchitecture.TryBuildCapital(newFallback.transform,pal,out var original)&&original.Length==3,"missing fourth asset cannot destroy existing three-building pilot");
  Check(!RealmRussianArchitecture.TryBuildMansion(newFallback.transform,pal,out _)&&!newFallback.transform.Find(RealmRussianArchitecture.MansionName),"missing fourth asset preserves original legacy residence");Resources.Data["Models/ru_mansion_2"]=savedM;
  var fallback=new GameObject("Missing resource probe");var saved=Resources.Data["Models/ru_market_2"];Resources.Data.Remove("Models/ru_market_2");
  Check(!RealmRussianArchitecture.TryBuildCapital(fallback.transform,pal,out var result),"missing model fallback");
  Check(result==null&&!fallback.transform.Find(RealmRussianArchitecture.DistrictName),"no partial building on failure");
  Check(!RealmRussianArchitecture.TryMarketMerchantStall(fallback.transform,out _,out _),"original street seller fallback without market");
  Resources.Data["Models/ru_market_2"]=saved;
  var urban=new GameObject("Expanded Earth urban asset probe");
  RealmEarthUrbanArt.BuildBuildings(urban.transform,pal);
  Check(RealmEarthUrbanArt.TryBuildSouthPark(urban.transform,pal),"approved park mounts");
  var modern=urban.transform.Find(RealmEarthUrbanArt.Residence);var timber=urban.transform.Find(RealmEarthUrbanArt.Shop);var park=urban.transform.Find(RealmEarthUrbanArt.Park);
  Check(modern&&timber&&park,"distinct actual buildings and park");
  Check(urban.GetComponentsInChildren<LODGroup>(true).Length==15,"2 buildings, 1 fountain, 4 benches and 8 lamps with 3 LOD");
  foreach(var lod in urban.GetComponentsInChildren<LODGroup>(true)) {
   var levels=lod.GetLODs();Check(levels.Length==3,"each has all three tiers");
   long last=long.MaxValue;foreach(var level in levels){long total=level.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3);Check(total<last&&total<=60000,"actual new native source triangle budget");last=total;
    foreach(var rr in level.renderers){var m=rr.sharedMaterial;bool transparent=m.name.EndsWith("fountain_water")||m.name.EndsWith("fountain_waterlight")||m.name.EndsWith("lamp_amber_glass");if(transparent){float alpha=m.name.EndsWith("fountain_water")?.59f:m.name.EndsWith("fountain_waterlight")?.4f:.65f;Check(Math.Abs(m.GetColor("_BaseColor").a-alpha)<.001f&&m.renderQueue==3000&&m.GetFloat("_Surface")==1&&m.GetFloat("_ZWrite")==0&&m.IsKeywordEnabled("_SURFACE_TYPE_TRANSPARENT")&&m.GetFloat("_SrcBlend")==5&&m.GetFloat("_DstBlend")==10&&rr.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off,"authored alpha / transparent render queue / no shadow");}
    }
   }
  }
  Check(Occupied(urban,RealmEarthUrbanArt.ResidencePosition)&&Occupied(urban,RealmEarthUrbanArt.ShopPosition),"new closed architecture has actual colliders");
  foreach(var q in new[]{V(92,.08f,114),V(110,.08f,-100),V(-62,.08f,-79),V(-54,.08f,-71),V(-70,.08f,-71),V(-62,.08f,-63)})Check(!Occupied(urban,q),"open planned approach "+q);
  Check(Occupied(urban,RealmEarthUrbanArt.FountainPosition),"fountain central stem");
  for(int angle=0;angle<36;angle++){float a=angle*MathF.PI/18;var dir=V(MathF.Cos(a),0,MathF.Sin(a));Check(Occupied(urban,RealmEarthUrbanArt.FountainPosition+dir*2.2f),"continuous low visible basin rim");Check(!Occupied(urban,RealmEarthUrbanArt.FountainPosition+dir*3.1f),"clear path outside visible basin");}

  foreach(var q in new[]{V(-56,.08f,-65),V(-68,.08f,-65),V(-56,.08f,-77),V(-68,.08f,-77)})Check(Occupied(urban,q),"physical bench "+q);
  var upperFixture=new GameObject("Upper garden actual fixture");
  Check(RealmEarthUrbanArt.TryBuildUpperGarden(upperFixture.transform,pal,out var upperGarden),"upper garden actual separate furniture group");
  Check(Vector3.Distance(upperGarden.localPosition,RealmEarthUrbanArt.UpperGardenPosition)<.001f,"approved upper garden anchor");
  var upperLods=upperGarden.gameObject.GetComponentsInChildren<LODGroup>(true);
  Check(upperLods.Length==4&&upperLods.Count(g=>g.name=="Russian bench")==2&&upperLods.Count(g=>g.name=="Russian lamp")==2,"two benches and two lamps only");
  Check(upperLods[0].GetLODs().Length==3&&Enumerable.Range(0,3).Select(i=>upperLods.Sum(g=>g.GetLODs()[i].renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3))).SequenceEqual(new long[]{20456,9912,3824}),"upper garden complete bounded furniture near/mid/far budgets");
  foreach(var pair in new[]{"Russian bench","Russian lamp"}){
   var sharedUpper=upperLods.Where(g=>g.name==pair).ToArray();var sharedSouth=park.gameObject.GetComponentsInChildren<LODGroup>(true).First(g=>g.name==pair);
   Check(sharedUpper.All(g=>g.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh==sharedSouth.GetLODs()[0].renderers[0].GetComponent<MeshFilter>().sharedMesh&&g.GetLODs()[0].renderers[0].sharedMaterial==sharedSouth.GetLODs()[0].renderers[0].sharedMaterial),"shared original bench/lamp resources across parks");
  }
  foreach(var site in new[]{RealmEarthUrbanArt.GardenBenchA,RealmEarthUrbanArt.GardenBenchB,RealmEarthUrbanArt.GardenLampA,RealmEarthUrbanArt.GardenLampB})Check(Occupied(upperFixture,RealmEarthUrbanArt.UpperGardenPosition+site),"actual furniture body collision");
  for(float z=128;z<=141;z+=.5f)for(float x=201;x<=208;x+=.5f)Check(!Occupied(upperFixture,V(x,.08f,z)),"existing east avenue and clear grass approach");
  for(float x=190;x<=208;x+=.5f)Check(!Occupied(upperFixture,V(x,.08f,129)),"clear central pedestrian cross approach");
  foreach(float x in new[]{192f,197f})Check(!Occupied(upperFixture,V(x,.08f,135)),"usable open bench anterior side");
  var failUpper=new GameObject("Missing upper lamp fixture");var savedUpperLamp=Resources.Data["Models/ru_lamp_2"];Resources.Data.Remove("Models/ru_lamp_2");
  Check(!RealmEarthUrbanArt.TryBuildUpperGarden(failUpper.transform,pal,out _)&&!failUpper.transform.Find(RealmEarthUrbanArt.UpperGarden)&&failUpper.GetComponentsInChildren<BoxCollider>(true).Length==0,"incomplete upper garden rollback removes actual preceding furniture and collisions");Resources.Data["Models/ru_lamp_2"]=savedUpperLamp;
  var missing=new GameObject("Missing urban resource probe");
  var savedF=Resources.Data["Models/ru_fountain_2"];Resources.Data.Remove("Models/ru_fountain_2");
  Check(!RealmEarthUrbanArt.TryBuildSouthPark(missing.transform,pal)&&!missing.transform.Find(RealmEarthUrbanArt.Park),"missing fountain removes incomplete group");Resources.Data["Models/ru_fountain_2"]=savedF;
  var savedS=Resources.Data["Models/ru_shop_2"];Resources.Data.Remove("Models/ru_shop_2");RealmEarthUrbanArt.BuildBuildings(missing.transform,pal);
  Check(missing.transform.Find(RealmEarthUrbanArt.Residence)&&!missing.transform.Find(RealmEarthUrbanArt.Shop),"missing shop leaves other house intact");Resources.Data["Models/ru_shop_2"]=savedS;
  var palaceFixture=new GameObject("Approved palace section probe");
  Check(RealmEarthPalaceArt.TryBuild(palaceFixture.transform,V(-40,0,275),pal),"actual palace atomic mount");
  var palaceRoot=palaceFixture.transform.Find(RealmEarthPalaceArt.Name);
  var controller=palaceRoot.GetComponent<RealmPalaceSectionLod>();
  Check(controller&&palaceRoot.gameObject.GetComponentsInChildren<LODGroup>(true).Length==6,"six actual original LOD groups");
  Check(controller.ActiveTriangles==17932&&palaceRoot.gameObject.GetComponentsInChildren<LODGroup>(true).All(l=>l.forced==2),"initial all far, no simultaneous expensive LODs");
  Check(Math.Abs(palaceRoot.localPosition.y-RealmEarthPalaceArt.RootHeight)<.001f,"flat visual terrace avoids overlapping ground");
  for(int i=0;i<6;i++){
   var section=palaceRoot.Find("Original palace section "+RealmEarthPalaceArt.Kinds[i]);Check(section,"named native section");
   var pos=section.localPosition;Check(Math.Abs(Math.Abs(pos.x)-Math.Abs(RealmEarthPalaceArt.Pivots[i].x))<.015f&&Math.Abs(pos.z-RealmEarthPalaceArt.Pivots[i].y)<.015f,"source pivot preserved at physical metre "+RealmEarthPalaceArt.Kinds[i]+" actual "+pos+" expected "+RealmEarthPalaceArt.Pivots[i].x+","+RealmEarthPalaceArt.Pivots[i].y);
  }
  var allMats=palaceRoot.gameObject.GetComponentsInChildren<MeshRenderer>(true).Select(rr=>rr.sharedMaterial).ToArray();
  Check(allMats.Distinct().Count()==11,"eleven original shared material instances across all 18 FBXs");
  foreach(var q in new[]{V(-40,.08f,275),V(-40,.08f,260),V(-40,.08f,250),V(-110,.08f,275),V(30,.08f,275),V(37,.08f,328),V(-117,.08f,328)})Check(!Occupied(palaceFixture,q),"dry open court and approach "+q);
  foreach(var q in new[]{V(-40,.08f,298.6f),V(-77,.08f,300.25f),V(-3,.08f,300.25f),V(-87.5f,.08f,261.25f),V(7.5f,.08f,261.25f)})Check(Occupied(palaceFixture,q),"visible palace body "+q);
  var eyes=new[]{V(-40,1.7f,247),V(-40,1.7f,286),V(-90,1.7f,275),V(10,1.7f,275),V(-40,1.7f,160),V(-40,16f,275),V(-40,1.7f,-110)};
  foreach(var eye in eyes){controller.RefreshForCamera(eye);var active=Enumerable.Range(0,6).Select(controller.TierAt).ToArray();Check(active.Count(t=>t==0)<=1&&active.Count(t=>t==1)<=2&&controller.ActiveTriangles<=RealmPalaceBudget.MaxTriangles&&active[5]==2,"actual section camera budget");}
  var dist=new float[6];var priorT=new[]{2,2,2,2,2,2};var chosen=new int[6];var rng=new Random(590);
  for(int iter=0;iter<10000;iter++){for(int k=0;k<6;k++)dist[k]=(float)rng.NextDouble()*130;RealmPalaceBudget.Choose(dist,priorT,chosen);Check(chosen.Count(t=>t==0)<=1&&chosen.Count(t=>t==1)<=2&&chosen[5]==2&&RealmPalaceBudget.TriangleCount(chosen)<=77128,"bounded camera sequence");Array.Copy(chosen,priorT,6);}
  Array.Fill(dist,99);Array.Fill(priorT,2);dist[0]=17;RealmPalaceBudget.Choose(dist,priorT,chosen);Check(chosen[0]==0,"near threshold");Array.Copy(chosen,priorT,6);dist[0]=21.8f;RealmPalaceBudget.Choose(dist,priorT,chosen);Check(chosen[0]==0,"four metre near hysteresis");Array.Copy(chosen,priorT,6);dist[0]=22.1f;RealmPalaceBudget.Choose(dist,priorT,chosen);Check(chosen[0]==1,"exit near at quiet threshold");
  int tested=0,worst=0;for(int code=0;code<243;code++){int rem=code;for(int x=0;x<5;x++){chosen[x]=rem%3;rem/=3;}chosen[5]=2;if(chosen.Count(t=>t==0)>1||chosen.Count(t=>t==1)>2)continue;tested++;worst=Math.Max(worst,RealmPalaceBudget.TriangleCount(chosen));}
  Check(tested==71&&worst==77128,"exhaustive legal native LOD combinations exact worst budget");
  Array.Fill(dist,25);Array.Fill(priorT,2);RealmPalaceBudget.Choose(dist,priorT,chosen);
  long allocationStart=GC.GetAllocatedBytesForCurrentThread();for(int nudge=0;nudge<100000;nudge++){dist[0]=10+nudge%31;RealmPalaceBudget.Choose(dist,priorT,chosen);Array.Copy(chosen,priorT,6);}
  Check(GC.GetAllocatedBytesForCurrentThread()-allocationStart==0,"no managed allocations in fixed section selection");
  var missingPalace=new GameObject("Missing final palace section");var savedPalace=Resources.Data["Models/ru_palacecourt_2"];Resources.Data.Remove("Models/ru_palacecourt_2");
  Check(!RealmEarthPalaceArt.TryBuild(missingPalace.transform,V(-40,0,275),pal)&&!missingPalace.transform.Find(RealmEarthPalaceArt.Name),"atomic failure leaves no hidden partial palace/colliders");Resources.Data["Models/ru_palacecourt_2"]=savedPalace;
  Check(!RealmEarthPaving.TryGet(pal,out _),"missing original texture fallback");
  foreach(string key in new[]{"albedo","normal","metal"})Resources.Data[RealmEarthPaving.ResourcePrefix+key]=new Texture2D{width=1024,height=1024,name=key};
  Check(RealmEarthPaving.TryGet(pal,out var paving)&&RealmEarthPaving.TryGet(pal,out var pavingAgain)&&ReferenceEquals(paving,pavingAgain),"one shared exact paving material");
  var texScale=paving.GetTextureScale("_BaseMap");Check(Math.Abs(texScale.x*.45f*2.68f-1)<1e-5&&Math.Abs(texScale.y*.45f*3-1)<1e-5,"exact original physical repeat");
  Check(paving.GetFloat("_Metallic")==0&&paving.GetFloat("_Smoothness")==1&&paving.IsKeywordEnabled("_NORMALMAP")&&paving.IsKeywordEnabled("_METALLICSPECGLOSSMAP"),"original nonmetal normal/roughness actual material");
  var oldCube=new Mesh{name="Simulated original Unity cube",triangles=12,vertices=new Vector3[24],normals=new Vector3[24],uv=new Vector2[24]};
  for(int face=0;face<6;face++)for(int corner=0;corner<4;corner++){
   float a=corner%2==0?-.5f:.5f,cornerV=corner/2==0?-.5f:.5f;int index=face*4+corner;float sign=face%2==0?1:-1;
   if(face<2){oldCube.vertices[index]=V(a,.5f*sign,cornerV);oldCube.normals[index]=V(0,sign,0);}
   else if(face<4){oldCube.vertices[index]=V(.5f*sign,a,cornerV);oldCube.normals[index]=V(sign,0,0);}
   else{oldCube.vertices[index]=V(a,cornerV,.5f*sign);oldCube.normals[index]=V(0,0,sign);}
  }
  foreach(var pair in new[]{(-320f,16f),(-40f,12f),(160f,12f),(340f,14f)}){
   var deck=Geometry.Group("actual bridge host",urban.transform,V(pair.Item1,-.055f,0));deck.transform.localScale=V(pair.Item2,.2f,66);
   deck.AddComponent<MeshFilter>().sharedMesh=oldCube;deck.AddComponent<MeshRenderer>().sharedMaterial=pal.cobble;var collider=deck.AddComponent<BoxCollider>();
   Check(RealmEarthPaving.TryApplyBridge(deck,paving),"actual bridge mesh re-UV");var copied=deck.GetComponent<MeshFilter>().sharedMesh;
   Check(copied!=oldCube&&copied.vertices.SequenceEqual(oldCube.vertices)&&copied.GetIndexCount(0)==oldCube.GetIndexCount(0)&&deck.GetComponent<BoxCollider>()==collider&&ReferenceEquals(deck.GetComponent<Renderer>().sharedMaterial,paving),"same vertices/indices/collider and one material");
   for(int i=0;i<24;i++){var pt=deck.transform.localPosition+Vector3.Scale(oldCube.vertices[i],deck.transform.localScale);var uvExpected=RealmEarthPaving.BridgeUv(pt,oldCube.normals[i]);Check(Math.Abs(copied.uv[i].x-uvExpected.x)<1e-5&&Math.Abs(copied.uv[i].y-uvExpected.y)<1e-5,"actual top/side world repeat");}
   Check(RealmEarthPaving.TryApplyBridge(deck,paving)&&ReferenceEquals(deck.GetComponent<MeshFilter>().sharedMesh,copied),"fixed bridge copy shared on remount");
  }
  Check(oldCube.uv.All(v=>v.x==0&&v.y==0),"original primitive UV unchanged globally");
  var ochreFixture=new GameObject("Approved courtyard host");
  Check(RealmEarthOchreArt.TryBuild(ochreFixture.transform,pal,out var ochre),"one unique residential R1 actual mount");
  Check(ochre.Kind=="ochre"&&ochre.Lod.GetLODs().Length==3&&Vector3.Distance(ochreFixture.transform.Find(RealmEarthOchreArt.Name).localPosition,RealmEarthOchreArt.Position)<.001f,"real R1 position and LODs");
  Check(ochre.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{12340,5568,3868}),"exact source triangle budgets");
  Check(Occupied(ochreFixture,ochre.SourcePoint(-2,0,.12f))&&Occupied(ochreFixture,ochre.SourcePoint(3.54f,-3.25f,.12f)),"closed house and actually closed gates");
  Check(Occupied(ochreFixture,ochre.SourcePoint(5.85f,0,.12f))&&Occupied(ochreFixture,ochre.SourcePoint(-1,4.8f,.12f)),"actual courtyard walls");
  Check(!Occupied(ochreFixture,ochre.SourcePoint(3.54f,-5.7f,.12f))&&!Occupied(ochreFixture,ochre.SourcePoint(3.4f,-1.7f,.13f))&&!Occupied(ochreFixture,ochre.SourcePoint(3.68f,1.65f,.27f)),"clear exterior, open yard and open shed aisle");
  var missOchre=new GameObject("missing ochre asset fixture");var savedOchre=Resources.Data["Models/ru_ochre_2"];Resources.Data.Remove("Models/ru_ochre_2");
  Check(!RealmEarthOchreArt.TryBuild(missOchre.transform,pal,out _)&&!missOchre.transform.Find(RealmEarthOchreArt.Name),"missing asset leaves former reserved plot, no hidden collider");Resources.Data["Models/ru_ochre_2"]=savedOchre;
  var brickFixture=new GameObject("Approved brick merchant host");
  Check(RealmEarthBrickMerchantArt.TryBuild(brickFixture.transform,pal,out var brickMerchant),"one unique B5 approved merchant residence mount");
  Check(brickMerchant.Kind=="brickmerchant"&&brickMerchant.Lod.GetLODs().Length==3&&Vector3.Distance(brickFixture.transform.Find(RealmEarthBrickMerchantArt.Name).localPosition,RealmEarthBrickMerchantArt.Position)<.001f,"actual B5 position and 3 LODs");
  Check(brickMerchant.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{32742,14646,8962}),"exact actual merchant triangle budgets");
  Check(brickMerchant.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{14,14,11}),"exact actual material groups");
  Check(Occupied(brickFixture,brickMerchant.SourcePoint(0,0,.49f))&&Occupied(brickFixture,brickMerchant.SourcePoint(0,-4.3f,.49f)),"closed body and opaque display frontage");
  Check(Occupied(brickFixture,brickMerchant.SourcePoint(-4.12f,-5.12f,.12f))&&Occupied(brickFixture,brickMerchant.SourcePoint(4.12f,-5.12f,.12f))&&Occupied(brickFixture,brickMerchant.SourcePoint(.5f,-4.70f,.12f)),"real storefront display and actual flower pots block capsule");
  Check(!Occupied(brickFixture,brickMerchant.SourcePoint(0,-5.55f,.12f))&&!Occupied(brickFixture,brickMerchant.SourcePoint(0,-6.5f,0)),"actual front pavement and canopy approach clear");
  Check(Vector3.Dot((brickMerchant.SourcePoint(0,-1,0)-brickMerchant.SourcePoint(0,0,0)).normalized,V(-1,0,0))>.99f,"front faces west toward existing road");
  var missBrick=new GameObject("missing brick merchant native fixture");var savedBrick=Resources.Data["Models/ru_brickmerchant_2"];Resources.Data.Remove("Models/ru_brickmerchant_2");
  Check(!RealmEarthBrickMerchantArt.TryBuild(missBrick.transform,pal,out _)&&!missBrick.transform.Find(RealmEarthBrickMerchantArt.Name),"missing asset leaves former B5 reservation, no hidden collider");Resources.Data["Models/ru_brickmerchant_2"]=savedBrick;
  var templeFixture=new GameObject("Approved temple host");
  Check(RealmEarthTempleArt.TryBuild(templeFixture.transform,pal,out var temple),"approved native-format temple mount");
  Check(temple.Kind=="temple"&&temple.Lod.GetLODs().Length==3&&Vector3.Distance(templeFixture.transform.Find(RealmEarthTempleArt.Name).localPosition,RealmEarthTempleArt.Position)<.001f,"exact isolated T plot, no scale change");
  Check(temple.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{57328,24652,12524}),"exact actual temple triangle budgets");
  Check(temple.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{13,12,11}),"exact original temple material groups");
  Check(Vector3.Distance(temple.SourcePoint(0,0,0),RealmEarthTempleArt.Position)<.01f,"preserved original metre pivot");
  Check(Occupied(templeFixture,temple.SourcePoint(0,0,.14f))&&Occupied(templeFixture,temple.SourcePoint(0,-3.45f,.94f)),"closed body and real closed door");
  Check(Occupied(templeFixture,temple.SourcePoint(4.75f,-9.6f,.14f))&&Occupied(templeFixture,temple.SourcePoint(-2.45f,-6.72f,.94f)),"visible planters and porch columns solid");
  Check(!Occupied(templeFixture,temple.SourcePoint(0,-11.8f,.1725f))&&!Occupied(templeFixture,temple.SourcePoint(0,-5.50f,.94f)),"open approach and covered porch");
  Check(!Occupied(templeFixture,V(-130,.14f,52.1f))&&!Occupied(templeFixture,V(-120,0,41)),"approved waystone forecourt and original respawn position clear of architecture");
  var missTemple=new GameObject("missing temple native fixture");var savedTemple=Resources.Data["Models/ru_temple_2"];Resources.Data.Remove("Models/ru_temple_2");
  Check(!RealmEarthTempleArt.TryBuild(missTemple.transform,pal,out _)&&!missTemple.transform.Find(RealmEarthTempleArt.Name),"missing asset leaves former reserve, no architecture colliders");Resources.Data["Models/ru_temple_2"]=savedTemple;
  var atelierFixture=new GameObject("Approved Marfa atelier host");
  Check(RealmEarthAtelierArt.TryBuild(atelierFixture.transform,pal,out var atelier),"one unique B12 authored atelier mount");
  Check(atelier.Kind=="atelier"&&atelier.Scale==1&&atelier.Lod.GetLODs().Length==3,"original metre scale and all 3 tiers");
  Check(atelier.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{29176,11440,5548}),"exact actual atelier geometry budgets");
  Check(atelier.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{15,15,15}),"exact atelier material groups");
  Check(Vector3.Distance(atelier.SourcePoint(0,0,0),V(57,0,-71))<.001f&&Vector3.Distance(atelier.SourcePoint(0,-1,0),V(57,0,-72))<.001f,"asymmetric source pivot retained at original artisan home; front south");
  Check(atelier.LocalBounds.size.x<18&&atelier.LocalBounds.size.z<16,"authored visual within signed reserved plot");
  for(int i=0;i<=40;i++)Check(!Occupied(atelierFixture,atelier.SourcePoint(-2.73f,-5f+4.9f*i/40,.08f)),"real open stone arch approach");
  for(int i=0;i<=30;i++)Check(!Occupied(atelierFixture,atelier.SourcePoint(-2.73f+2.73f*i/30,-.10f,.08f)),"open courtyard turn to Marfa");
  for(int i=0;i<=30;i++)Check(!Occupied(atelierFixture,atelier.SourcePoint(0,-1.35f+2.7f*i/30,.08f)),"original Marfa route free");
  Check(Occupied(atelierFixture,atelier.SourcePoint(4.5f,0,.49f))&&Occupied(atelierFixture,atelier.SourcePoint(7,-3.25f,.46f)),"closed body and real closed shop entry");
  Check(Occupied(atelierFixture,atelier.SourcePoint(-4.97f,-2.93f,.08f))&&Occupied(atelierFixture,atelier.SourcePoint(-.78f,-1.78f,.08f)),"actual gate pier and open gate leaf remain solid");
  Check(!Occupied(atelierFixture,atelier.SourcePoint(7,-4.75f,.08f)),"shop approach remains free before step");
  var missAtelier=new GameObject("Missing atelier fixture");var savedAtelier=Resources.Data["Models/ru_atelier_2"];Resources.Data.Remove("Models/ru_atelier_2");
  Check(!RealmEarthAtelierArt.TryBuild(missAtelier.transform,pal,out _)&&!missAtelier.transform.Find(RealmEarthAtelierArt.Name),"missing tier retains old reserved site with no colliders");Resources.Data["Models/ru_atelier_2"]=savedAtelier;
  var izbaFixture=new GameObject("Approved R3 original carved log residence");
  Check(RealmEarthIzbaArt.TryBuild(izbaFixture.transform,pal,out var izba),"one unique authored R3 log residence mount");
  Check(izba.Kind=="izba"&&izba.Scale==1&&izba.Lod.GetLODs().Length==3,"source metre scale and all 3 tiers");
  Check(izba.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{20852,6336,2344}),"exact actual izba geometry budgets");
  Check(izba.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{14,14,14}),"exact source material groups");
  Check(Vector3.Distance(izba.SourcePoint(0,0,0),V(54,0,-149))<.001f&&Vector3.Dot((izba.SourcePoint(0,-1,0)-izba.SourcePoint(0,0,0)).normalized,V(1,0,0))>.99f,"asymmetric source pivot retained, front toward east road");
  var iz=izba.LocalBounds;var iz0=izba.Root.transform.TransformPoint(iz.min);var iz1=izba.Root.transform.TransformPoint(iz.max);
  Check(Math.Min(iz0.x,iz1.x)>19&&Math.Max(iz0.x,iz1.x)<59&&Math.Min(iz0.z,iz1.z)>-171.5f&&Math.Max(iz0.z,iz1.z)<-126.5f,"original model fully inside R3 plot");
  var gp=RealmEarthIzbaArt.GateApproach(izbaFixture.transform,izba);Check(gp.x>57.5f&&gp.x<58&&Math.Abs(gp.z+149)>2.2f&&Math.Abs(gp.z+149)<2.4f,"actual native gate-to-road path origin");
  for(int nudge=0;nudge<=30;nudge++)Check(!Occupied(izbaFixture,izba.SourcePoint(2.3f,-4.9f+3.45f*nudge/30,.08f)),"real open gate and courtyard route to woodshed");
  for(int nudge=0;nudge<=25;nudge++)Check(!Occupied(izbaFixture,V(gp.x+(67-gp.x)*nudge/25,.08f,gp.z)),"open native gate-to-existing road approach");
  Check(Occupied(izbaFixture,izba.SourcePoint(-2.2f,0,.36f))&&Occupied(izbaFixture,izba.SourcePoint(3.2f,1.15f,.36f)),"closed log home and real closed woodshed");
  Check(Occupied(izbaFixture,izba.SourcePoint(-3.35f,2.9f,.36f))&&Occupied(izbaFixture,izba.SourcePoint(1.7f,-3.55f,.08f)),"closed rear door and physical gatepost");
  Check(!Occupied(izbaFixture,izba.SourcePoint(-3.35f,3.85f,.08f)),"rear doorway approach outside tread");
  var missIzba=new GameObject("Missing izba fixture");var savedIzba=Resources.Data["Models/ru_izba_2"];Resources.Data.Remove("Models/ru_izba_2");
  Check(!RealmEarthIzbaArt.TryBuild(missIzba.transform,pal,out _)&&!missIzba.transform.Find(RealmEarthIzbaArt.Name),"missing tier retains prior R3 reserve without hidden colliders");Resources.Data["Models/ru_izba_2"]=savedIzba;
  var bayFixture=new GameObject("Approved R1 sage bay residence");
  Check(RealmEarthMerchantBayArt.TryBuild(bayFixture.transform,pal,out var bay),"unique new R1 merchant bay mount");
  Check(bay.Kind=="merchantbay"&&bay.Scale==1&&bay.Lod.GetLODs().Length==3,"source metres and 3 LODs");
  Check(bay.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{53032,10052,7332}),"exact bay geometry budgets");
  Check(bay.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{12,12,10}),"exact bay material groups");
  Check(Vector3.Distance(bay.SourcePoint(0,0,0),V(-205,0,-128))<.001f&&Vector3.Dot((bay.SourcePoint(0,-1,0)-bay.SourcePoint(0,0,0)).normalized,V(1,0,0))>.99f,"bay true front east and original pivot");
  Check(Occupied(bayFixture,bay.SourcePoint(0,0,.08f))&&Occupied(bayFixture,bay.SourcePoint(4.80f,-1.85f,.08f)),"solid closed residence and polygon bay");
  Check(Occupied(bayFixture,bay.SourcePoint(3,-4.65f,.08f))&&!Occupied(bayFixture,bay.SourcePoint(0,-5.10f,.08f)),"fence line and clear open pedestrian entrance");
  var bayGate=RealmEarthMerchantBayArt.GateApproach(bayFixture.transform,bay);for(int nudge=0;nudge<=20;nudge++)Check(!Occupied(bayFixture,V(bayGate.x+(RealmEarthMerchantBayArt.AlleyX-bayGate.x)*nudge/20,.08f,bayGate.z)),"bay gate connects to pedestrian alley");
  Check(RealmEarthOchreArt.TryBuild(bayFixture.transform,pal,out _),"earlier ochre home retained beside the new distinct residence");
  for(int nudge=0;nudge<=112;nudge++)Check(!Occupied(bayFixture,V(RealmEarthMerchantBayArt.AlleyX,.08f,-184+56f*nudge/112)),"full alley clear of both R1 residences");
  for(int nudge=0;nudge<=141;nudge++)Check(!Occupied(bayFixture,V(RealmEarthMerchantBayArt.AlleyX+(-128-RealmEarthMerchantBayArt.AlleyX)*nudge/141,.08f,-184)),"connection to existing south avenue clear of both R1 residences");
  var missingBay=new GameObject("Missing bay fixture");var savedBay=Resources.Data["Models/ru_merchantbay_2"];Resources.Data.Remove("Models/ru_merchantbay_2");
  Check(!RealmEarthMerchantBayArt.TryBuild(missingBay.transform,pal,out _)&&!missingBay.transform.Find(RealmEarthMerchantBayArt.Name),"missing tier leaves no hidden collider");Resources.Data["Models/ru_merchantbay_2"]=savedBay;
  var civicFixture=new GameObject("New reviewed civic architecture");
  Check(RealmEarthNewCivicsArt.TryBuildArtisan(civicFixture.transform,pal,out var artisan),"approved separate R2 artisan shop native mount");
  Check(RealmEarthNewCivicsArt.TryBuildPharmacy(civicFixture.transform,pal,out var pharmacy),"approved B11 pharmacy native mount");
  foreach(var pair in new[]{(building:artisan,triangles:new long[]{35892,4872,4204},groups:new[]{11,11,11}),(building:pharmacy,triangles:new long[]{38416,7300,3788},groups:new[]{12,12,11})}){
    Check(pair.building.Scale==1&&pair.building.Lod.GetLODs().Length==3,"source metre scale and native triplet");
    Check(pair.building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(pair.triangles),"exact measured new art geometry triangles");
    Check(pair.building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(pair.groups),"exact new art material groups");
    Check(Math.Abs(pair.building.LocalBounds.min.y)<.06f,"grounded new building");
  }
  Check(Vector3.Distance(artisan.SourcePoint(0,0,0),V(118,0,-105))<.001f&&Vector3.Distance(artisan.SourcePoint(0,-1,0),V(118,0,-106))<.001f,"artisan original metre pivot; front south");
  Check(Vector3.Distance(pharmacy.SourcePoint(0,0,0),V(55,0,-108))<.001f&&Vector3.Dot((pharmacy.SourcePoint(0,-1,0)-pharmacy.SourcePoint(0,0,0)).normalized,V(1,0,0))>.99f,"pharmacy original pivot; front east");
  Check(Occupied(civicFixture,artisan.SourcePoint(0,0,.08f))&&Occupied(civicFixture,artisan.SourcePoint(4.0f,-2.16f,.24f))&&Occupied(civicFixture,artisan.SourcePoint(4.92f,1.03f,.25f)),"closed workshop, real woodpile and real shed supports");
  Check(!Occupied(civicFixture,artisan.SourcePoint(3.83f,.37f,.26f)),"covered woodshed remains open where no props");
  Check(Occupied(civicFixture,pharmacy.SourcePoint(0,0,.08f))&&Occupied(civicFixture,pharmacy.SourcePoint(2.86f,-4.11f,.08f)),"closed pharmacy and real herb pots");
  RealmEarthUrbanArt.BuildBuildings(civicFixture.transform,pal);
  Check(civicFixture.transform.Find(RealmEarthUrbanArt.Shop)!=null,"formerly existing timber R2 shop retained");
  var boundsA=artisan.LocalBounds;var bA0=artisan.Root.transform.TransformPoint(boundsA.min);var bA1=artisan.Root.transform.TransformPoint(boundsA.max);
  Check(Math.Min(bA0.x,bA1.x)>92.5f&&Math.Max(bA0.x,bA1.x)<127.5f&&Math.Min(bA0.z,bA1.z)>-111&&Math.Max(bA0.z,bA1.z)<-71,"artisan visible near bounds fit original R2 reservation");
  Check(126-Math.Max(bA0.x,bA1.x)>2.5f,"retain room for reserved R2 well");
  var boundsP=pharmacy.LocalBounds;var bP0=pharmacy.Root.transform.TransformPoint(boundsP.min);var bP1=pharmacy.Root.transform.TransformPoint(boundsP.max);
  Check(Math.Min(bP0.x,bP1.x)>45&&Math.Max(bP0.x,bP1.x)<65&&Math.Min(bP0.z,bP1.z)>-117&&Math.Max(bP0.z,bP1.z)<-99,"pharmacy visible bounds fit original B11 reservation");
  var ae=RealmEarthNewCivicsArt.ArtisanApproach(civicFixture.transform,artisan);var pe=RealmEarthNewCivicsArt.PharmacyApproach(civicFixture.transform,pharmacy);
  for(int m=0;m<=30;m++){
    Check(!Occupied(civicFixture,V(ae.x,.08f,ae.z+(RealmEarthNewCivicsArt.ArtisanRoadEdge-ae.z)*m/30)),"artisan route to existing street clear");
    Check(!Occupied(civicFixture,V(pe.x+(RealmEarthNewCivicsArt.PharmacyRoadEdge-pe.x)*m/30,.08f,pe.z)),"pharmacy route to existing street clear");
  }
  // Existing named models remain available; missing native LOD never leaves an invisible blocker.
  var missingCivic=new GameObject("Missing civic models");
  var oldArtisan=Resources.Data["Models/ru_artisanshop_2"];Resources.Data.Remove("Models/ru_artisanshop_2");
  Check(!RealmEarthNewCivicsArt.TryBuildArtisan(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.ArtisanName),"missing artisan tier leaves no hidden collider");
  Resources.Data["Models/ru_artisanshop_2"]=oldArtisan;
  var oldPharmacy=Resources.Data["Models/ru_apothecary_2"];Resources.Data.Remove("Models/ru_apothecary_2");
  Check(!RealmEarthNewCivicsArt.TryBuildPharmacy(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.PharmacyName),"missing pharmacy tier leaves no hidden collider");
  Resources.Data["Models/ru_apothecary_2"]=oldPharmacy;
  Check(RealmEarthNewCivicsArt.TryBuildBakery(civicFixture.transform,pal,out var bakery),"original bakery mounts");
  Check(RealmEarthNewCivicsArt.TryBuildStable(civicFixture.transform,pal,out var stable),"original stable mounts");
  Check(RealmEarthNewCivicsArt.TryBuildBath(civicFixture.transform,pal,out var bath),"original bathhouse mounts");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (bakery,RealmEarthNewCivicsArt.BakeryPosition,V(0,0,1),new long[]{25964,2700,1988},14,3f,23f,-117f,-101f),
   (stable,RealmEarthNewCivicsArt.StablePosition,V(0,0,-1),new long[]{19844,2636,1972},10,-205f,-173f,46f,70f),
   (bath,RealmEarthNewCivicsArt.BathPosition,V(-1,0,0),new long[]{37114,4258,2806},14,-120f,-100f,-118f,-104f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three levels");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"exact civic triangle budgets");
   Check(building.Lod.GetLODs().All(l=>l.renderers.Length==groups),"exact civic material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact civic pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all source model bounds within plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed building body collider");
  }
  var be=RealmEarthNewCivicsArt.BakeryApproach(civicFixture.transform,bakery);
  var se=RealmEarthNewCivicsArt.StableApproach(civicFixture.transform,stable);
  var bne=RealmEarthNewCivicsArt.BathApproach(civicFixture.transform,bath);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(be.x,.08f,be.z+(-98-be.z)*m/30)),"bakery approach unobstructed");
   Check(!Occupied(civicFixture,V(se.x,.08f,se.z+(45.5f-se.z)*m/30)),"stable approach unobstructed");
   Check(!Occupied(civicFixture,V(bne.x+(-125-bne.x)*m/30,.08f,bne.z)),"bath approach unobstructed");
  }
  foreach(var (name,kind) in new[]{(RealmEarthNewCivicsArt.BakeryName,"bakery"),(RealmEarthNewCivicsArt.StableName,"stable"),(RealmEarthNewCivicsArt.BathName,"bathhouse")}){
   var key="Models/ru_"+kind+"_2";var old=Resources.Data[key];Resources.Data.Remove(key);
   bool built=kind=="bakery"?RealmEarthNewCivicsArt.TryBuildBakery(missingCivic.transform,pal,out _):kind=="stable"?RealmEarthNewCivicsArt.TryBuildStable(missingCivic.transform,pal,out _):RealmEarthNewCivicsArt.TryBuildBath(missingCivic.transform,pal,out _);
   Check(!built&&!missingCivic.transform.Find(name),"missing native model tier no invisible blocker");Resources.Data[key]=old;
  }
  Check(RealmEarthNewCivicsArt.TryBuildPackhouse(civicFixture.transform,pal,out var packhouse),"original packhouse mounts");
  Check(RealmEarthNewCivicsArt.TryBuildFishExchange(civicFixture.transform,pal,out var exchange),"original fish exchange mounts");
  Check(RealmEarthNewCivicsArt.TryBuildTownhouse(civicFixture.transform,pal,out var townhouse),"original townhouse mounts");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (packhouse,RealmEarthNewCivicsArt.PackhousePosition,V(0,0,1),new long[]{36400,3624,2696},12,189f,213f,-51f,-39f),
   (exchange,RealmEarthNewCivicsArt.FishExchangePosition,V(-1,0,0),new long[]{28448,2808,2044},15,165f,187f,-64f,-50f),
   (townhouse,RealmEarthNewCivicsArt.TownhousePosition,V(1,0,0),new long[]{34460,4952,4212},12,-215f,-179f,-180f,-118f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three levels");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"exact port/home triangle budgets");
   Check(building.Lod.GetLODs().All(l=>l.renderers.Length==groups),"exact port/home material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact port/home pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all port/home source model bounds within plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed building body collider");
  }
  var pke=RealmEarthNewCivicsArt.PackhouseApproach(civicFixture.transform,packhouse);
  var fe=RealmEarthNewCivicsArt.FishExchangeApproach(civicFixture.transform,exchange);
  var te=RealmEarthNewCivicsArt.TownhouseApproach(civicFixture.transform,townhouse);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(pke.x,.08f,pke.z+(-26-pke.z)*m/30)),"packhouse access unobstructed");
   Check(!Occupied(civicFixture,V(fe.x+(163-fe.x)*m/30,.08f,fe.z)),"fish exchange access unobstructed");
   Check(!Occupied(civicFixture,V(te.x+(-198.4f-te.x)*m/30,.08f,te.z)),"townhouse access unobstructed");
  }
  foreach(var (name,kind) in new[]{(RealmEarthNewCivicsArt.PackhouseName,"packhouse"),(RealmEarthNewCivicsArt.FishExchangeName,"fishexchange"),(RealmEarthNewCivicsArt.TownhouseName,"townhouse")}){
   var key="Models/ru_"+kind+"_2";var old=Resources.Data[key];Resources.Data.Remove(key);
   bool built=kind=="packhouse"?RealmEarthNewCivicsArt.TryBuildPackhouse(missingCivic.transform,pal,out _):kind=="fishexchange"?RealmEarthNewCivicsArt.TryBuildFishExchange(missingCivic.transform,pal,out _):RealmEarthNewCivicsArt.TryBuildTownhouse(missingCivic.transform,pal,out _);
   Check(!built&&!missingCivic.transform.Find(name),"missing native model tier no invisible blocker");Resources.Data[key]=old;
  }
  Check(RealmEarthNewCivicsArt.TryBuildWaterTower(civicFixture.transform,pal,out var waterTower),"original water tower mounts");
  Check(RealmEarthNewCivicsArt.TryBuildInsurance(civicFixture.transform,pal,out var insurance),"original insurance office mounts");
  Check(RealmEarthNewCivicsArt.TryBuildCreamMansion(civicFixture.transform,pal,out var creamMansion),"original cream mansion mounts");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (waterTower,RealmEarthNewCivicsArt.WaterTowerPosition,V(0,0,1),new long[]{35856,4560,3532},new[]{12,12,11},-177f,-165f,28f,40f),
   (insurance,RealmEarthNewCivicsArt.InsurancePosition,V(0,0,-1),new long[]{21928,3016,2660},new[]{13,13,12},-132f,-104f,26f,38f),
   (creamMansion,RealmEarthNewCivicsArt.CreamMansionPosition,V(1,0,0),new long[]{49560,5804,4996},new[]{14,14,13},93f,129f,-179f,-149f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three levels");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"exact civic triangle budgets");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact civic material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact source pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual source model bounds within approved plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed building body collider");
  }
  var wte=RealmEarthNewCivicsArt.WaterTowerApproach(civicFixture.transform,waterTower);
  var ie=RealmEarthNewCivicsArt.InsuranceApproach(civicFixture.transform,insurance);
  var ce=RealmEarthNewCivicsArt.CreamMansionApproach(civicFixture.transform,creamMansion);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(wte.x,.08f,wte.z+(40.5f-wte.z)*m/30)),"water tower access unobstructed");
   Check(!Occupied(civicFixture,V(ie.x,.08f,ie.z+(26-ie.z)*m/30)),"insurance access unobstructed");
   Check(!Occupied(civicFixture,V(ce.x+(130-ce.x)*m/30,.08f,ce.z)),"mansion access unobstructed");
  }
  foreach(var (name,kind) in new[]{(RealmEarthNewCivicsArt.WaterTowerName,"watertower"),(RealmEarthNewCivicsArt.InsuranceName,"insurance"),(RealmEarthNewCivicsArt.CreamMansionName,"creammansion")}){
   var key="Models/ru_"+kind+"_2";var old=Resources.Data[key];Resources.Data.Remove(key);
   bool built=kind=="watertower"?RealmEarthNewCivicsArt.TryBuildWaterTower(missingCivic.transform,pal,out _):kind=="insurance"?RealmEarthNewCivicsArt.TryBuildInsurance(missingCivic.transform,pal,out _):RealmEarthNewCivicsArt.TryBuildCreamMansion(missingCivic.transform,pal,out _);
   Check(!built&&!missingCivic.transform.Find(name),"missing native model tier no invisible blocker");Resources.Data[key]=old;
  }
  Check(RealmEarthNewCivicsArt.TryBuildDryTimber(civicFixture.transform,pal,out var dryTimber),"original dry timber warehouse mounts");
  Check(RealmEarthNewCivicsArt.TryBuildDryBrick(civicFixture.transform,pal,out var dryBrick),"original dry brick warehouse mounts");
  Check(RealmEarthNewCivicsArt.TryBuildYardHouse(civicFixture.transform,pal,out var yardHouse),"original courtyard residence mounts");
  Check(RealmEarthNewCivicsArt.TryBuildPlasterHouse(civicFixture.transform,pal,out var plasterHouse),"original veranda residence mounts");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (dryTimber,RealmEarthNewCivicsArt.DryTimberPosition,V(1,0,0),new long[]{34464,3280,2352},new[]{12,12,12},175f,209f,-152f,-126f),
   (dryBrick,RealmEarthNewCivicsArt.DryBrickPosition,V(1,0,0),new long[]{38852,3612,2780},new[]{12,12,12},174f,208f,-184f,-162f),
   (yardHouse,RealmEarthNewCivicsArt.YardHousePosition,V(-1,0,0),new long[]{29756,3672,2920},new[]{14,14,13},-121f,-79f,-179f,-137f),
   (plasterHouse,RealmEarthNewCivicsArt.PlasterHousePosition,V(-1,0,0),new long[]{19316,2396,2088},new[]{13,13,12},-121f,-79f,-179f,-137f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three levels");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"exact warehouse and home triangle budgets");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact warehouse and home material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact source pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual source model bounds within approved plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed building body collider");
  }
  var dte=RealmEarthNewCivicsArt.DryTimberApproach(civicFixture.transform,dryTimber);
  var dbe=RealmEarthNewCivicsArt.DryBrickApproach(civicFixture.transform,dryBrick);
  var ye=RealmEarthNewCivicsArt.YardHouseApproach(civicFixture.transform,yardHouse);
  var ple=RealmEarthNewCivicsArt.PlasterHouseApproach(civicFixture.transform,plasterHouse);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(dte.x+(217-dte.x)*m/30,.08f,dte.z)),"timber warehouse access unobstructed");
   Check(!Occupied(civicFixture,V(dbe.x+(217-dbe.x)*m/30,.08f,dbe.z)),"brick warehouse access unobstructed");
   Check(!Occupied(civicFixture,V(ye.x+(-125-ye.x)*m/30,.08f,ye.z)),"courtyard access unobstructed");
   Check(!Occupied(civicFixture,V(ple.x+(-125-ple.x)*m/30,.08f,ple.z)),"veranda home access unobstructed");
  }
  for(int m=0;m<=12;m++)Check(!Occupied(civicFixture,yardHouse.SourcePoint(-1.95f,-5f+.08f*m,.08f)),"real timber fence open gate to home");
  Check(Occupied(civicFixture,yardHouse.SourcePoint(-1.95f,-3.42f,.08f)),"visible entrance tread remains solid");
  Check(Occupied(civicFixture,yardHouse.SourcePoint(0,-4.32f,.5f)),"actual visible fence blocks outside gate");
  var yb=yardHouse.LocalBounds;var yp0=yardHouse.Root.transform.TransformPoint(yb.min);var yp1=yardHouse.Root.transform.TransformPoint(yb.max);
  var pb=plasterHouse.LocalBounds;var pp0=plasterHouse.Root.transform.TransformPoint(pb.min);var pp1=plasterHouse.Root.transform.TransformPoint(pb.max);
  Check(Math.Min(yp0.z,yp1.z)-Math.Max(pp0.z,pp1.z)>2.0f,"two distinctive homes have genuine free courtyard spacing");
  foreach(var (name,kind) in new[]{(RealmEarthNewCivicsArt.DryTimberName,"drytimber"),(RealmEarthNewCivicsArt.DryBrickName,"drybrick"),(RealmEarthNewCivicsArt.YardHouseName,"yardhouse"),(RealmEarthNewCivicsArt.PlasterHouseName,"plasterhouse")}){
   var key="Models/ru_"+kind+"_2";var old=Resources.Data[key];Resources.Data.Remove(key);
   bool built=kind=="drytimber"?RealmEarthNewCivicsArt.TryBuildDryTimber(missingCivic.transform,pal,out _):kind=="drybrick"?RealmEarthNewCivicsArt.TryBuildDryBrick(missingCivic.transform,pal,out _):kind=="yardhouse"?RealmEarthNewCivicsArt.TryBuildYardHouse(missingCivic.transform,pal,out _):RealmEarthNewCivicsArt.TryBuildPlasterHouse(missingCivic.transform,pal,out _);
   Check(!built&&!missingCivic.transform.Find(name),"missing native model tier no invisible blocker");Resources.Data[key]=old;
  }
  Check(RealmEarthNewCivicsArt.TryBuildArchive(civicFixture.transform,pal,out var archive),"original archive mounted");
  Check(RealmEarthNewCivicsArt.TryBuildTreasury(civicFixture.transform,pal,out var treasury),"original treasury mounted");
  Check(RealmEarthNewCivicsArt.TryBuildWaterEmbassy(civicFixture.transform,pal,out var waterEmbassy),"original embassy mounted");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (archive,RealmEarthNewCivicsArt.ArchivePosition,V(-1,0,0),new long[]{50328,5776,4748},new[]{15,15,14},172f,196f,151f,169f),
   (treasury,RealmEarthNewCivicsArt.TreasuryPosition,V(0,0,-1),new long[]{20732,2604,2344},new[]{11,11,10},-90f,-66f,28f,40f),
   (waterEmbassy,RealmEarthNewCivicsArt.WaterEmbassyPosition,V(-1,0,0),new long[]{40934,6046,5290},new[]{13,13,12},167f,193f,55f,73f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three civic tiers");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri)&&tri[0]<=60000,"exact original civic triangle budgets");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact civic material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact civic pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual civic bounds within assigned plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed civic building body collider");
  }
  var ar=RealmEarthNewCivicsArt.ArchiveApproach(civicFixture.transform,archive);
  var tr=RealmEarthNewCivicsArt.TreasuryApproach(civicFixture.transform,treasury);
  var we=RealmEarthNewCivicsArt.WaterEmbassyApproach(civicFixture.transform,waterEmbassy);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(ar.x+(148-ar.x)*m/30,.08f,ar.z)),"archive pedestrian approach clear");
   Check(!Occupied(civicFixture,V(tr.x,.08f,tr.z+(26-tr.z)*m/30)),"treasury pedestrian approach clear");
   Check(!Occupied(civicFixture,V(we.x+(164-we.x)*m/30,.08f,we.z)),"maritime embassy approach clear");
  }
  Check(Occupied(civicFixture,waterEmbassy.SourcePoint(0,-5.7f,.08f)),"closed round maritime bay solid");
  foreach(var (name,kind) in new[]{(RealmEarthNewCivicsArt.ArchiveName,"archivehouse"),(RealmEarthNewCivicsArt.TreasuryName,"treasuryhouse"),(RealmEarthNewCivicsArt.WaterEmbassyName,"waterembassy")}){
   var key="Models/ru_"+kind+"_2";var old=Resources.Data[key];Resources.Data.Remove(key);
   bool built=kind=="archivehouse"?RealmEarthNewCivicsArt.TryBuildArchive(missingCivic.transform,pal,out _):kind=="treasuryhouse"?RealmEarthNewCivicsArt.TryBuildTreasury(missingCivic.transform,pal,out _):RealmEarthNewCivicsArt.TryBuildWaterEmbassy(missingCivic.transform,pal,out _);
   Check(!built&&!missingCivic.transform.Find(name),"missing original civic tier no invisible blocker");Resources.Data[key]=old;
  }
  // Authored new resident approaches: all nine samples around each exact
  // pharmacy/bath home are clear of actual closed architecture.
  foreach(var residentHome in new[]{V(62.1f,0,-111.7f),V(-118f,0,-114.5f)})
   foreach(float dx in new[]{-1.1f,0f,1.1f})foreach(float dz in new[]{-1.1f,0f,1.1f})
    Check(!Occupied(civicFixture,residentHome+V(dx,.08f,dz)),"individual pharmacy/bath resident local routine clear");
  Check(RealmEarthNewCivicsArt.TryBuildSkyEmbassy(civicFixture.transform,pal,out var sky),"original sky embassy mounted");
  Check(RealmEarthNewCivicsArt.TryBuildWestOffice(civicFixture.transform,pal,out var west),"original west office mounted");
  Check(RealmEarthNewCivicsArt.TryBuildMarketOffice(civicFixture.transform,pal,out var marketOffice),"original market clerk office mounted");
  Check(RealmEarthNewCivicsArt.TryBuildRoadInn(civicFixture.transform,pal,out var roadInn),"original road inn mounted");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (sky,RealmEarthNewCivicsArt.SkyEmbassyPosition,V(0,0,-1),new long[]{47954,6370,6014},new[]{10,10,9},-105f,-67f,222f,248f),
   (west,RealmEarthNewCivicsArt.WestOfficePosition,V(0,0,1),new long[]{35612,3140,2448},new[]{14,14,13},-215f,-189f,28f,40f),
   (marketOffice,RealmEarthNewCivicsArt.MarketOfficePosition,V(-1,0,0),new long[]{25308,2524,1916},new[]{13,13,12},-14f,6f,-131f,-119f),
   (roadInn,RealmEarthNewCivicsArt.RoadInnPosition,V(0,0,1),new long[]{29244,4404,3536},new[]{13,13,12},-97f,-81f,-106f,-94f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three civic tiers");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri)&&tri[0]<=60000,"exact original civic triangle budgets");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact civic material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact civic pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual civic bounds within assigned plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed civic body solid");
  }
  var skyEntryR6=RealmEarthNewCivicsArt.SkyEmbassyApproach(civicFixture.transform,sky);
  var westEntryR6=RealmEarthNewCivicsArt.WestOfficeApproach(civicFixture.transform,west);
  var marketEntryR6=RealmEarthNewCivicsArt.MarketOfficeApproach(civicFixture.transform,marketOffice);
  var innEntryR6=RealmEarthNewCivicsArt.RoadInnApproach(civicFixture.transform,roadInn);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(skyEntryR6.x,.08f,skyEntryR6.z+(211-skyEntryR6.z)*m/30)),"sky embassy walking approach clear");
   Check(!Occupied(civicFixture,V(westEntryR6.x,.08f,westEntryR6.z+(40.5f-westEntryR6.z)*m/30)),"west civic reception approach clear");
   Check(!Occupied(civicFixture,V(marketEntryR6.x+(-16-marketEntryR6.x)*m/30,.08f,marketEntryR6.z)),"market clerk pedestrian approach clear");
   Check(!Occupied(civicFixture,V(innEntryR6.x,.08f,innEntryR6.z+(-93-innEntryR6.z)*m/30)),"roadside inn approach clear");
  }
  foreach(var (name,kind) in new[]{(RealmEarthNewCivicsArt.SkyEmbassyName,"skyembassy"),(RealmEarthNewCivicsArt.WestOfficeName,"westoffice"),(RealmEarthNewCivicsArt.MarketOfficeName,"marketoffice"),(RealmEarthNewCivicsArt.RoadInnName,"roadinn")}){
   var key="Models/ru_"+kind+"_2";var old=Resources.Data[key];Resources.Data.Remove(key);
   bool built=kind=="skyembassy"?RealmEarthNewCivicsArt.TryBuildSkyEmbassy(missingCivic.transform,pal,out _):kind=="westoffice"?RealmEarthNewCivicsArt.TryBuildWestOffice(missingCivic.transform,pal,out _):kind=="marketoffice"?RealmEarthNewCivicsArt.TryBuildMarketOffice(missingCivic.transform,pal,out _):RealmEarthNewCivicsArt.TryBuildRoadInn(missingCivic.transform,pal,out _);
   Check(!built&&!missingCivic.transform.Find(name),"missing native model tier no invisible blocker");Resources.Data[key]=old;
  }
  Check(RealmEarthNewCivicsArt.TryBuildPotterHome(civicFixture.transform,pal,out var potterR7),"original potterhouse mounted");
  Check(RealmEarthNewCivicsArt.TryBuildWeaverHome(civicFixture.transform,pal,out var weaverR7),"original weaverhouse mounted");
  Check(RealmEarthNewCivicsArt.TryBuildCarpenterHome(civicFixture.transform,pal,out var carpenterR7),"original carpenterhouse mounted");
  Check(RealmEarthNewCivicsArt.TryBuildPlainHome(civicFixture.transform,pal,out var plainR7),"original plainhouse mounted");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (potterR7,RealmEarthNewCivicsArt.PotterHomePosition,V(-1,0,0),new long[]{30416,3596,2632},new[]{14,14,13},19f,59f,-171.5f,-126.5f),
   (weaverR7,RealmEarthNewCivicsArt.WeaverHomePosition,V(-1,0,0),new long[]{23552,3508,2800},new[]{14,14,13},19f,59f,-171.5f,-126.5f),
   (carpenterR7,RealmEarthNewCivicsArt.CarpenterHomePosition,V(1,0,0),new long[]{16276,2492,2132},new[]{12,12,12},-77f,-53f,-144.5f,-119.5f),
   (plainR7,RealmEarthNewCivicsArt.PlainHomePosition,V(1,0,0),new long[]{12128,1584,1312},new[]{13,13,12},-77f,-53f,-144.5f,-119.5f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three civic tiers");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri)&&tri[0]<=60000,"exact original civic triangle budgets");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact civic material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact civic pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual civic bounds within assigned plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed civic body solid");
  }
  var potterR7Entry=RealmEarthNewCivicsArt.PotterHomeApproach(civicFixture.transform,potterR7);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(potterR7Entry.x+(RealmEarthNewCivicsArt.R3WestRoadEdge-potterR7Entry.x)*m/30,.08f,potterR7Entry.z)),"potterhouse pedestrian approach clear");
  {var key="Models/ru_potterhouse_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildPotterHome(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.PotterHomeName),"missing home tier rollback");Resources.Data[key]=old;}
  var weaverR7Entry=RealmEarthNewCivicsArt.WeaverHomeApproach(civicFixture.transform,weaverR7);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(weaverR7Entry.x+(RealmEarthNewCivicsArt.R3WestRoadEdge-weaverR7Entry.x)*m/30,.08f,weaverR7Entry.z)),"weaverhouse pedestrian approach clear");
  {var key="Models/ru_weaverhouse_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildWeaverHome(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.WeaverHomeName),"missing home tier rollback");Resources.Data[key]=old;}
  var carpenterR7Entry=RealmEarthNewCivicsArt.CarpenterHomeApproach(civicFixture.transform,carpenterR7);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(carpenterR7Entry.x+(RealmEarthNewCivicsArt.LowerPosadEastRoadEdge-carpenterR7Entry.x)*m/30,.08f,carpenterR7Entry.z)),"carpenterhouse pedestrian approach clear");
  {var key="Models/ru_carpenterhouse_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildCarpenterHome(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.CarpenterHomeName),"missing home tier rollback");Resources.Data[key]=old;}
  var plainR7Entry=RealmEarthNewCivicsArt.PlainHomeApproach(civicFixture.transform,plainR7);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(plainR7Entry.x+(RealmEarthNewCivicsArt.LowerPosadEastRoadEdge-plainR7Entry.x)*m/30,.08f,plainR7Entry.z)),"plainhouse pedestrian approach clear");
  {var key="Models/ru_plainhouse_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildPlainHome(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.PlainHomeName),"missing home tier rollback");Resources.Data[key]=old;}
  Check(RealmEarthNewCivicsArt.TryBuildReferenceRed(civicFixture.transform,pal,out var redReference),"historic photo inspired refredmanor mounted");
  Check(RealmEarthNewCivicsArt.TryBuildReferenceLog(civicFixture.transform,pal,out var logReference),"historic photo inspired reflogmanor mounted");
  Check(RealmEarthNewCivicsArt.TryBuildReferenceTeal(civicFixture.transform,pal,out var tealReference),"historic photo inspired refturquoise mounted");
  foreach(var (building,pos,dir,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (redReference,RealmEarthNewCivicsArt.ReferenceRedPosition,V(1,0,0),new long[]{27576,15040,7272},new[]{13,13,12},19f,59f,-171.5f,-126.5f),
   (logReference,RealmEarthNewCivicsArt.ReferenceLogPosition,V(-1,0,0),new long[]{14268,9948,5648},new[]{14,14,13},-215f,-179f,-180f,-118f),
   (tealReference,RealmEarthNewCivicsArt.ReferenceTealPosition,V(-1,0,0),new long[]{19740,12604,6788},new[]{14,14,12},93f,129f,-179f,-149f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"source metre and actual three civic tiers");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri)&&tri[0]<=60000,"exact original civic triangle budgets");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact civic material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f&&Vector3.Dot((building.SourcePoint(0,-1,0)-pos).normalized,dir)>.99f,"exact civic pivot and approach facing");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual civic bounds within assigned plot");
   Check(Occupied(civicFixture,building.SourcePoint(0,0,.08f)),"closed civic body solid");
  }
  Check(RealmEarthBrickMerchantArt.TryBuild(civicFixture.transform,pal,out var combinedBrick),"combined city fixture includes earlier brick residence");
  Check(RealmEarthOchreArt.TryBuild(civicFixture.transform,pal,out var combinedOchre),"combined city fixture includes earlier ochre courtyard");
  Check(RealmEarthIzbaArt.TryBuild(civicFixture.transform,pal,out _),"combined city fixture includes earlier R3 izba");
  Check(!Occupied(civicFixture,combinedBrick.SourcePoint(0,-5.55f,.12f))&&!Occupied(civicFixture,combinedBrick.SourcePoint(0,-6.5f,0)),"combined B5 front remains clear");
  Check(!Occupied(civicFixture,combinedOchre.SourcePoint(3.54f,-5.7f,.12f))&&!Occupied(civicFixture,combinedOchre.SourcePoint(3.68f,1.65f,.27f)),"combined R1 yard remains clear");
  var redReferenceEntry=RealmEarthNewCivicsArt.ReferenceRedApproach(civicFixture.transform,redReference);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(redReferenceEntry.x+(RealmEarthNewCivicsArt.ReferenceRedRoadEdge-redReferenceEntry.x)*m/30,.08f,redReferenceEntry.z)),"refredmanor pedestrian approach clear");
  {var key="Models/ru_refredmanor_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildReferenceRed(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.ReferenceRedName),"missing historic home tier rollback");Resources.Data[key]=old;}
  var logReferenceEntry=RealmEarthNewCivicsArt.ReferenceLogApproach(civicFixture.transform,logReference);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(logReferenceEntry.x+(RealmEarthNewCivicsArt.ReferenceLogRoadEdge-logReferenceEntry.x)*m/30,.08f,logReferenceEntry.z)),"reflogmanor pedestrian approach clear");
  {var key="Models/ru_reflogmanor_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildReferenceLog(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.ReferenceLogName),"missing historic home tier rollback");Resources.Data[key]=old;}
  var tealReferenceEntry=RealmEarthNewCivicsArt.ReferenceTealApproach(civicFixture.transform,tealReference);
  for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(tealReferenceEntry.x+(RealmEarthNewCivicsArt.ReferenceTealRoadEdge-tealReferenceEntry.x)*m/30,.08f,tealReferenceEntry.z)),"refturquoise pedestrian approach clear");
  {var key="Models/ru_refturquoise_2";var old=Resources.Data[key];Resources.Data.Remove(key);Check(!RealmEarthNewCivicsArt.TryBuildReferenceTeal(missingCivic.transform,pal,out _)&&!missingCivic.transform.Find(RealmEarthNewCivicsArt.ReferenceTealName),"missing historic home tier rollback");Resources.Data[key]=old;}
  Check(Occupied(civicFixture,redReference.SourcePoint(0,-7.66f,.08f)),"red manor actual first stone stair");
  Check(Occupied(civicFixture,logReference.SourcePoint(3.1f,-6.65f,.08f)),"log manor actual first stone stair");
  Check(Occupied(civicFixture,tealReference.SourcePoint(0,-5.65f,.08f)),"turquoise manor actual front step");
  var saltHomeFixture=new GameObject("Salt Ford new vacant-lot dwelling");
  var honeyHomeFixture=new GameObject("Honey Outpost new vacant-lot dwelling");
  Check(RealmEarthNewCivicsArt.TryBuildEmerald(civicFixture.transform,pal,out var emeraldR9),"emerald reference mounted");
  Check(RealmEarthNewCivicsArt.TryBuildSaltBalcony(saltHomeFixture.transform,pal,out var saltR9),"Salt Ford reference mounted");
  Check(RealmEarthNewCivicsArt.TryBuildHoneyBlue(honeyHomeFixture.transform,pal,out var honeyR9),"Honey Outpost reference mounted");
  foreach(var (building,pos,tri,groups,xlo,xhi,zlo,zhi) in new[]{
   (emeraldR9,RealmEarthNewCivicsArt.EmeraldPosition,new long[]{14916,7516,3668},new[]{13,13,12},-121f,-79f,-179f,-137f),
   (saltR9,RealmEarthNewCivicsArt.SaltBalconyPosition,new long[]{8020,4744,2876},new[]{12,12,11},-19f,-3.2f,-21f,21f),
   (honeyR9,RealmEarthNewCivicsArt.HoneyBluePosition,new long[]{4864,3000,1796},new[]{9,9,9},3.2f,19f,-21f,21f)}){
   Check(building.Scale==1&&building.Lod.GetLODs().Length==3,"exact source scale and three authored tiers");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"exact new photo home triangle budget");
   Check(building.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"exact material groups");
   Check(Vector3.Distance(building.SourcePoint(0,0,0),pos)<.001f,"real source pivot");
   var bb=building.LocalBounds;var v0=building.Root.transform.TransformPoint(bb.min);var v1=building.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"all actual geometry fits assigned lot and existing street width");
  }
  var ed=RealmEarthNewCivicsArt.EmeraldApproach(civicFixture.transform,emeraldR9);
  var sd=RealmEarthNewCivicsArt.SaltBalconyApproach(saltHomeFixture.transform,saltR9);
  var hd=RealmEarthNewCivicsArt.HoneyBlueApproach(honeyHomeFixture.transform,honeyR9);
  for(int m=0;m<=30;m++){
   Check(!Occupied(civicFixture,V(ed.x,.08f,ed.z+(-181.5f-ed.z)*m/30)),"emerald home south pedestrian link clear");
   Check(!Occupied(saltHomeFixture,V(sd.x+(-3.2f-sd.x)*m/30,.08f,sd.z)),"salt home approach clear of own structure");
   Check(!Occupied(honeyHomeFixture,V(hd.x+(3.2f-hd.x)*m/30,.08f,hd.z)),"honey home approach clear of own structure");
  }
  Check(RealmEarthNewCivicsArt.TryBuildRoundCarved(civicFixture.transform,pal,out var roundR10),"round carved residence mounted");
  Check(RealmEarthNewCivicsArt.TryBuildJoinedLog(civicFixture.transform,pal,out var joinedR10),"linked wooden courtyard mounted");
  Check(RealmEarthNewCivicsArt.TryBuildDarkChapel(civicFixture.transform,pal,out var chapelR10),"wooden chapel mounted");
  foreach(var (heritage,pos,tri,groups,xlo,xhi,zlo,zhi,e,edge) in new[]{
   (roundR10,RealmEarthNewCivicsArt.RoundCarvedPosition,new long[]{6968,4504,2504},new[]{13,13,11},19f,59f,-171.5f,-126.5f,RealmEarthNewCivicsArt.RoundCarvedApproach(civicFixture.transform,roundR10),67f),
   (joinedR10,RealmEarthNewCivicsArt.JoinedLogPosition,new long[]{12844,6492,3380},new[]{11,11,10},-207f,-173f,84f,104f,RealmEarthNewCivicsArt.JoinedLogApproach(civicFixture.transform,joinedR10),-159f),
   (chapelR10,RealmEarthNewCivicsArt.DarkChapelPosition,new long[]{18000,9568,4452},new[]{13,13,11},-98f,-82f,52f,76f,RealmEarthNewCivicsArt.DarkChapelApproach(civicFixture.transform,chapelR10),-74f)}){
   Check(heritage.Scale==1&&heritage.Lod.GetLODs().Length==3,"heritage source scale and tiers");
   Check(heritage.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"heritage triangle counts");
   Check(heritage.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"heritage material groups");
   Check(Vector3.Distance(heritage.SourcePoint(0,0,0),pos)<.001f,"heritage original pivot");
   var bb=heritage.LocalBounds;var v0=heritage.Root.transform.TransformPoint(bb.min);var v1=heritage.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"heritage building fits approved lot");
   Check(Occupied(civicFixture,heritage.SourcePoint(0,0,.15f)),"heritage closed body");
   for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(e.x+(edge-e.x)*m/30,.08f,e.z)),"heritage pedestrian route clear");
  }
  Check(RealmEarthNewCivicsArt.TryBuildCarvedCourt(civicFixture.transform,pal,out var courtR11),"carved timber court mounted");
  Check(RealmEarthNewCivicsArt.TryBuildStoneGuestHall(civicFixture.transform,pal,out var guestR11),"stone guest hall mounted");
  foreach(var (heritage,pos,tri,groups,xlo,xhi,zlo,zhi,e,edge) in new[]{
   (courtR11,RealmEarthNewCivicsArt.CarvedCourtPosition,new long[]{25092,14900,7664},new[]{14,14,12},-214f,-174f,146f,174f,RealmEarthNewCivicsArt.CarvedCourtApproach(civicFixture.transform,courtR11),-159f),
   (guestR11,RealmEarthNewCivicsArt.StoneGuestHallPosition,new long[]{8834,5642,2918},new[]{14,14,13},5f,47f,-238f,-202f,RealmEarthNewCivicsArt.StoneGuestHallApproach(civicFixture.transform,guestR11),2f)}){
   Check(heritage.Scale==1&&heritage.Lod.GetLODs().Length==3,"last capital building source scale and tiers");
   Check(heritage.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"last capital building triangle counts");
   Check(heritage.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"last capital building material groups");
   Check(Vector3.Distance(heritage.SourcePoint(0,0,0),pos)<.001f,"last capital building original pivot");
   var bb=heritage.LocalBounds;var v0=heritage.Root.transform.TransformPoint(bb.min);var v1=heritage.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"last capital building fits approved lot");
   Check(Occupied(civicFixture,heritage.SourcePoint(0,0,.15f)),"last capital building closed body");
   for(int m=0;m<=30;m++)Check(!Occupied(civicFixture,V(e.x+(edge-e.x)*m/30,.08f,e.z)),"last capital building pedestrian route clear");
  }
  Check(RealmEarthNewCivicsArt.TryBuildGoldIzba(saltHomeFixture.transform,pal,out var goldR12),"golden izba mounted");
  Check(RealmEarthNewCivicsArt.TryBuildGlazedVeranda(honeyHomeFixture.transform,pal,out var glazedR12),"glazed veranda mounted");
  Check(RealmEarthNewCivicsArt.TryBuildSteepGable(saltHomeFixture.transform,pal,out var steepR12),"gabled dwelling mounted");
  Check(RealmEarthNewCivicsArt.TryBuildPorchCottage(saltHomeFixture.transform,pal,out var porchR12),"porch cottage mounted");
  foreach(var (heritage,pos,tri,groups,xlo,xhi,zlo,zhi,e,edge,fixture) in new[]{
   (goldR12,RealmEarthNewCivicsArt.GoldIzbaPosition,new long[]{6572,3460,2020},new[]{14,14,13},3.2f,19f,-21f,-13f,RealmEarthNewCivicsArt.GoldIzbaApproach(saltHomeFixture.transform,goldR12),3.2f,saltHomeFixture),
   (glazedR12,RealmEarthNewCivicsArt.GlazedVerandaPosition,new long[]{5864,3604,2200},new[]{14,14,13},-19f,-3.2f,-21f,-13.1f,RealmEarthNewCivicsArt.GlazedVerandaApproach(honeyHomeFixture.transform,glazedR12),-3.2f,honeyHomeFixture),
   (steepR12,RealmEarthNewCivicsArt.SteepGablePosition,new long[]{6508,3268,1856},new[]{11,11,10},-19f,-3.2f,-21f,-13.1f,RealmEarthNewCivicsArt.SteepGableApproach(saltHomeFixture.transform,steepR12),-3.2f,saltHomeFixture),
   (porchR12,RealmEarthNewCivicsArt.PorchCottagePosition,new long[]{5412,3484,1864},new[]{12,12,10},3.2f,19f,13.5f,21f,RealmEarthNewCivicsArt.PorchCottageApproach(saltHomeFixture.transform,porchR12),3.2f,saltHomeFixture)}){
   Check(heritage.Scale==1&&heritage.Lod.GetLODs().Length==3,"small city historic source scale and tiers");
   Check(heritage.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(tri),"small city triangle counts");
   Check(heritage.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(groups),"small city material groups");
   Check(Vector3.Distance(heritage.SourcePoint(0,0,0),pos)<.001f,"small city original pivot");
   var bb=heritage.LocalBounds;var v0=heritage.Root.transform.TransformPoint(bb.min);var v1=heritage.Root.transform.TransformPoint(bb.max);
   Check(Math.Min(v0.x,v1.x)>xlo&&Math.Max(v0.x,v1.x)<xhi&&Math.Min(v0.z,v1.z)>zlo&&Math.Max(v0.z,v1.z)<zhi,"small city model fits vacant lot");
   Check(Occupied(fixture,heritage.SourcePoint(0,0,.15f)),"small city closed body");
   for(int m=0;m<=30;m++)Check(!Occupied(fixture,V(e.x+(edge-e.x)*m/30,.08f,e.z)),"small city pedestrian route clear of authored homes");
  }
  var finalTownFixtures=new[]{new GameObject("Salt Ford approved east street"),new GameObject("Honey Outpost approved east street")};
  var finalTownBounds=new List<(int town,float x0,float x1,float z0,float z1)>();
  foreach(var plot in RealmEarthMinorTownAssets.Plots){
   var fixture=finalTownFixtures[plot.Town];
   Check(RealmEarthMinorTownAssets.TryBuild(fixture.transform,plot,pal,out var b13),"verified final town model "+plot.Kind);
   Check(Vector3.Distance(b13.SourcePoint(0,0,0),plot.Position)<.001f&&b13.Lod.GetLODs().Length==3,"approved source pivot and 3 LOD");
   var box=b13.LocalBounds;var boundA13=b13.Root.transform.TransformPoint(box.min);var boundB13=b13.Root.transform.TransformPoint(box.max);
   float x0=Math.Min(boundA13.x,boundB13.x),x1=Math.Max(boundA13.x,boundB13.x),z0=Math.Min(boundA13.z,boundB13.z),z1=Math.Max(boundA13.z,boundB13.z);
   Check(x0>RealmEarthMinorTownLayout.LaneEdge+.4f&&x1<RealmEarthMinorTownLayout.East-.5f&&z0>RealmEarthMinorTownLayout.South+.5f&&z1<RealmEarthMinorTownLayout.North-.5f,"new model within eastern plot");
   foreach(var old in finalTownBounds.Where(x=>x.town==plot.Town))
    Check(x0>old.x1+.8f||x1<old.x0-.8f||z0>old.z1+.8f||z1<old.z0-.8f,"approved lots separated");
   finalTownBounds.Add((plot.Town,x0,x1,z0,z1));
   var e=RealmEarthMinorTownAssets.Approach(fixture.transform,plot,b13);
   Check(e.x>RealmEarthMinorTownLayout.LaneEdge,"approach faces service road");
   for(int m=0;m<=32;m++)Check(!Occupied(fixture,V(e.x+(RealmEarthMinorTownLayout.LaneEdge-e.x)*m/32,.08f,e.z)),"new lot approach clear");
   if(plot.Kind=="postmill"){
    var rotorPivot=b13.Root.transform.Find("Honey mill independent sail pivot");
    Check(rotorPivot&&rotorPivot.gameObject.GetComponentsInChildren<MeshRenderer>(true).Length==12&&rotorPivot.gameObject.GetComponentsInChildren<Collider>(true).Length==0,"four independent moving materials per tier");
    var rotorMotion=rotorPivot.GetComponent<RealmWindmillRotorMotion>();Check(rotorMotion!=null,"real rotor motion");var hub13=rotorPivot.position;
    for(int i=0;i<60;i++)rotorMotion.Advance(1f/60);
    Check(Math.Abs(rotorMotion.Phase-7)<.001f&&Vector3.Distance(hub13,rotorPivot.position)<.001f,"real fixed rotor axis");
   }
  }
  for(int t=0;t<2;t++)for(float z=-18;z<=18;z+=.5f)
   Check(!Occupied(finalTownFixtures[t],V(RealmEarthMinorTownLayout.LaneCenter,.08f,z)),"unblocked eastern street");
  Check(RealmEarthMinorTownLayout.SavePosition(34,20)&&!RealmEarthMinorTownLayout.SavePosition(35,0)&&!RealmEarthMinorTownLayout.SavePosition(-19,0),"asymmetric local save limits");
  var millFixture=new GameObject("Approved farmland mill");
  Check(RealmEarthWindmillArt.TryBuild(millFixture.transform,pal,out var mill,out var rotor),"atomic stationary mill and independent real rotor mounts");
  Check(mill.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{11188,1748,1188}),"mill real body triangle budgets");
  Check(rotor.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{1060,412,268}),"independent sail geometry budgets");
  Check(rotor.Root.GetComponentsInChildren<Collider>(true).Length==0,"rotor has no moving hidden collider");
  var origin=mill.SourcePoint(0,0,0);var hub=mill.SourcePoint(0,-2.0f,4.13f);
  Check(Vector3.Distance(origin,RealmEarthWindmillArt.Position)<.001f&&Vector3.Distance(rotor.SourcePoint(0,0,0),hub)<.001f,"real centered rotor on actual body hub");
  Check(Vector3.Dot((mill.SourcePoint(0,-1,0)-origin).normalized,V(0,0,1))>.99f,"sails face farmland north, rear approach faces bypass");
  var motion=rotor.Root.GetComponent<RealmWindmillRotorMotion>();Check(motion!=null,"real motion on independent rotor holder");
  var originalX=rotor.SourcePoint(1,0,0)-hub;
  for(int i=0;i<60;i++)motion.Advance(1f/60);
  Check(Math.Abs(motion.Phase-7)<.001f&&Vector3.Distance(rotor.SourcePoint(0,0,0),hub)<.001f&&Vector3.Distance(mill.SourcePoint(0,0,0),origin)<.001f,"measured natural 7 degree per second rotation with hub and body fixed");
  Check(Vector3.Dot(originalX.normalized,(rotor.SourcePoint(1,0,0)-hub).normalized)<.999f,"independent sail geometry truly changes orientation");
  var phase=motion.Phase;motion.Advance(float.NaN);motion.Advance(-1);Check(motion.Phase==phase,"invalid time cannot move rotor");
  motion.Advance(99);Check(Math.Abs(motion.Phase-phase-1.75f)<.001f,"bounded resume frame");
  for(int n=0;n<10000;n++)motion.Advance(.1f);
  Check(motion.Phase>=0&&motion.Phase<360,"continuous bounded phase over long play");
  Check(Occupied(millFixture,mill.SourcePoint(0,0,.08f))&&Occupied(millFixture,mill.SourcePoint(1.7f,-3.1f,.08f)),"stationary mill base and visible field fence solid");
  var millEntry=RealmEarthWindmillArt.RoadApproach(millFixture.transform,mill);
  for(int n=0;n<=40;n++)Check(!Occupied(millFixture,V(millEntry.x,.08f,millEntry.z+(RealmEarthWindmillArt.RoadEdge-millEntry.z)*n/40f)),"open rear viewing path to existing bypass");
  var missingMill=new GameObject("Missing rotor fixture");var missingRotor=Resources.Data["Models/ru_millrotor_2"];Resources.Data.Remove("Models/ru_millrotor_2");
  Check(!RealmEarthWindmillArt.TryBuild(missingMill.transform,pal,out _,out _)&&!missingMill.transform.Find(RealmEarthWindmillArt.Name),"missing rotor tier atomically removes stationary mill and colliders");Resources.Data["Models/ru_millrotor_2"]=missingRotor;
  var tavernFixture=new GameObject("Approved B13 original red brick courtyard inn");
  Check(RealmEarthTavernArt.TryBuild(tavernFixture.transform,pal,out var tavern),"one unique authored B13 inn mount");
  Check(tavern.Kind=="tavern"&&tavern.Scale==1&&tavern.Lod.GetLODs().Length==3,"source metre scale and all 3 tiers");
  Check(tavern.Lod.GetLODs().Select(l=>l.renderers.Sum(rr=>(long)rr.GetComponent<MeshFilter>().sharedMesh.GetIndexCount(0)/3)).SequenceEqual(new long[]{21250,8918,4970}),"exact actual tavern geometry budgets");
  Check(tavern.Lod.GetLODs().Select(l=>l.renderers.Length).SequenceEqual(new[]{12,12,12}),"exact source material groups");
  Check(Vector3.Distance(tavern.SourcePoint(0,0,0),V(-60,0,-36))<.001f&&Vector3.Dot((tavern.SourcePoint(0,-1,0)-tavern.SourcePoint(0,0,0)).normalized,V(0,0,1))>.99f,"asymmetric source pivot retained, front toward north road");
  var tavBounds=tavern.LocalBounds;var tav0=tavern.Root.transform.TransformPoint(tavBounds.min);var tav1=tavern.Root.transform.TransformPoint(tavBounds.max);
  Check(Math.Min(tav0.x,tav1.x)>-71.5f&&Math.Max(tav0.x,tav1.x)<-48.5f&&Math.Min(tav0.z,tav1.z)>-44f&&Math.Max(tav0.z,tav1.z)<-28f,"original model fully inside B13 plot");
  var tavGate=RealmEarthTavernArt.EntryApproach(tavernFixture.transform,tavern);Check(Math.Abs(tavGate.z+30.65f)<.01f&&Math.Abs(Math.Abs(tavGate.x+60)-6.02f)<.01f,"actual native entry-to-road path origin");
  for(int nudge=0;nudge<=35;nudge++)Check(!Occupied(tavernFixture,tavern.SourcePoint(-6.02f,-9.9f+4.95f*nudge/35,.08f)),"real clear road-to-tavern entry path");
  for(int nudge=0;nudge<=50;nudge++)Check(!Occupied(tavernFixture,tavern.SourcePoint(-6.02f+9.32f*nudge/50,-5.80f,.08f)),"real public patio circulation in front of seating");
  Check(!Occupied(tavernFixture,tavern.SourcePoint(-6.02f,-4.49f,.16f)),"first shallow tread safe stand");
  Check(!Occupied(tavernFixture,tavern.SourcePoint(-6.02f,-4.10f,.32f)),"middle shallow tread safe stand");
  Check(!Occupied(tavernFixture,tavern.SourcePoint(-6.02f,-3.45f,.48f)),"upper widened landing clear of closed door");
  Check(Occupied(tavernFixture,tavern.SourcePoint(-6.02f,-2.88f,.48f))&&Occupied(tavernFixture,tavern.SourcePoint(0,0,.36f)),"actual closed door and masonry, no fake interior");
  Check(Occupied(tavernFixture,tavern.SourcePoint(6.48f,-2.84f,.08f))&&Occupied(tavernFixture,tavern.SourcePoint(-3.52f,-4.51f,.08f)),"real closed courtyard gate and physical table");
  var missTavern=new GameObject("Missing tavern fixture");var savedTavern=Resources.Data["Models/ru_tavern_2"];Resources.Data.Remove("Models/ru_tavern_2");
  Check(!RealmEarthTavernArt.TryBuild(missTavern.transform,pal,out _)&&!missTavern.transform.Find(RealmEarthTavernArt.Name),"missing tier retains prior B13 reserve without hidden colliders");Resources.Data["Models/ru_tavern_2"]=savedTavern;
  Console.WriteLine("RUSSIAN HOST "+n+" checks passed: actual mounting C#, simulated imported assets/physics; NOT Unity native editor.");
 }
}
