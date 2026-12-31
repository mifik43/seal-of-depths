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
