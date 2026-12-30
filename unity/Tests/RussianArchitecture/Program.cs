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
    var prim=mesh.GetProperty("primitives")[0];var ma=js.GetProperty("materials")[prim.GetProperty("material").GetInt32()].GetProperty("name").GetString().Split('.')[0];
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
  var fallback=new GameObject("Missing resource probe");var saved=Resources.Data["Models/ru_market_2"];Resources.Data.Remove("Models/ru_market_2");
  Check(!RealmRussianArchitecture.TryBuildCapital(fallback.transform,pal,out var result),"missing model fallback");
  Check(result==null&&!fallback.transform.Find(RealmRussianArchitecture.DistrictName),"no partial building on failure");
  Check(!RealmRussianArchitecture.TryMarketMerchantStall(fallback.transform,out _,out _),"original street seller fallback without market");
  Resources.Data["Models/ru_market_2"]=saved;
  Console.WriteLine("RUSSIAN HOST "+n+" checks passed: actual mounting C#, simulated imported assets/physics; NOT Unity native editor.");
 }
}
