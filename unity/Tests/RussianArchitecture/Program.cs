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
   var file=d.GetProperty("texture").GetString();if(file!="")Resources.Data["Textures/"+file]=new Texture2D();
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
    var o=Geometry.Group("seal_ru_"+kind+"_"+ma,prefab.transform,Vector3.zero);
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
  Console.WriteLine("RUSSIAN HOST "+n+" checks passed: actual mounting C#, simulated imported assets/physics; NOT Unity native editor.");
 }
}
