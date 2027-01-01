using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using static SealUnity.RealmSkyTravelLayout;
namespace SealUnity {
 // No building or island placement; asset adapter owns ground disks.
 public static class RealmSkyTravelGeometry {
 sealed class Buffer {
  readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int> t=new List<int>();readonly float offset,visualLift;
  public Buffer(float x,float y=0){offset=x;visualLift=y;}
  Vector3 V(Point p)=>new Vector3(p.X-offset,p.Y+visualLift,p.Z);
  public void Quad(Point a,Point b,Point c,Point d){
   int i=v.Count;v.Add(V(a));v.Add(V(b));v.Add(V(c));v.Add(V(d));
   float sx=Vector3.Distance(v[i],v[i+3]),sy=Vector3.Distance(v[i],v[i+1]);
   uv.Add(new Vector2(0,0));uv.Add(new Vector2(0,sy));uv.Add(new Vector2(sx,sy));uv.Add(new Vector2(sx,0));
   t.Add(i);t.Add(i+1);t.Add(i+2);t.Add(i);t.Add(i+2);t.Add(i+3);
  }
  public Mesh Make(string name){var m=new Mesh{name=name};if(v.Count>65535)m.indexFormat=IndexFormat.UInt32;m.SetVertices(v);m.SetUVs(0,uv);m.SetTriangles(t,0);m.RecalculateNormals();m.RecalculateBounds();return m;}
 }
 static readonly Point Down=new Point(0,-.22f,0);
 static void Beam(Buffer buf,Path p,float ra,float rb,float ya,float yb,float left,float right,float h){
  if(rb-ra<.00001f)return;
  var a=p.At(ra,ya,left);var b=p.At(rb,yb,left);var c=p.At(rb,yb,right);var d=p.At(ra,ya,right);var up=new Point(0,h,0);
  var A=a+up;var B=b+up;var C=c+up;var D=d+up;
  buf.Quad(A,B,C,D);buf.Quad(d,c,b,a);buf.Quad(a,b,B,A);buf.Quad(d,D,C,c);buf.Quad(a,A,D,d);buf.Quad(b,c,C,B);
 }
 static void Top(Buffer buf,Path p,float left,float right,bool thick){
  for(int j=1;j<p.Profile.Count;j++){
   var a=p.Profile[j-1];var b=p.Profile[j];var A=p.At(a.Run,a.Height,left);var B=p.At(b.Run,b.Height,left);var C=p.At(b.Run,b.Height,right);var D=p.At(a.Run,a.Height,right);
   if(Mathf.Abs(b.Run-a.Run)<.00001f&&Mathf.Abs(b.Height-a.Height)<.00001f)continue;
   buf.Quad(A,B,C,D); // upward top, riser faces ascent
   if(thick&&b.Run-a.Run>.00001f){buf.Quad(A+Down,B+Down,B,A);buf.Quad(D,C,C+Down,D+Down);buf.Quad(D+Down,C+Down,B+Down,A+Down);}
  }
 }
 static void Rail(Buffer collision,Buffer visual,Path p){
  foreach(int side in new[]{-1,1}){
   float center=side*(p.Width*.5f-GuardThickness*.5f),left=center-GuardThickness*.5f,right=center+GuardThickness*.5f;
   for(int j=1;j<p.Profile.Count;j++){var a=p.Profile[j-1];var b=p.Profile[j];if(b.Run-a.Run<.00001f)continue;
    Beam(collision,p,a.Run,b.Run,a.Height-.02f,b.Height-.02f,left,right,GuardHeight+.02f);
    Beam(visual,p,a.Run,b.Run,a.Height+GuardHeight-.12f,b.Height+GuardHeight-.12f,left,right,.12f);
    Beam(visual,p,a.Run,b.Run,a.Height+.48f,b.Height+.48f,center-.045f,center+.045f,.09f);
   }
   int posts=Mathf.Max(1,Mathf.CeilToInt(p.Length/1.65f));for(int i=0;i<=posts;i++){float run=p.Length*i/posts,lo=Mathf.Max(0,run-.07f),hi=Mathf.Min(p.Length,run+.07f);Beam(visual,p,lo,hi,p.FloorAt(lo),p.FloorAt(hi),left,right,GuardHeight);}
  }
 }
 static Transform Group(Transform parent,string name){if(!parent)throw new ArgumentNullException(nameof(parent));var g=new GameObject(name).transform;g.SetParent(parent,false);return g;}
 static void Add(Transform root,string name,Buffer data,Material material,bool physical){
  var n=new GameObject(name);n.transform.SetParent(root,false);n.isStatic=true;var mesh=data.Make(name);n.AddComponent<RealmSkyTravelMeshOwner>().Mesh=mesh;
  if(material){n.AddComponent<MeshFilter>().sharedMesh=mesh;n.AddComponent<MeshRenderer>().sharedMaterial=material;}
  if(physical){var c=n.AddComponent<MeshCollider>();c.sharedMesh=mesh;c.convex=false;}
 }
 static void CheckFrame(Transform root,float origin){
  if(!root||Vector3.Distance(root.position,new Vector3(origin,0,0))>.03f||Quaternion.Angle(root.rotation,Quaternion.identity)>.01f||Vector3.Distance(root.lossyScale,Vector3.one)>.001f)
   throw new InvalidOperationException("Sky routes require metre frame");
 }
 public static Transform BuildCity(Transform cityRoot,RealmSkyTravelLayout layout,int cityIndex,Material deck,Material rail){
  if(layout==null||cityIndex<0||cityIndex>=layout.Cities.Count||!deck||!rail)throw new ArgumentException("Sky city materials/index");
  var city=layout.Cities[cityIndex];CheckFrame(cityRoot,city.OriginX);
  var root=Group(cityRoot,"Sky local pedestrian routes and arrival pad");
  var floor=new Buffer(city.OriginX);var deckVisual=new Buffer(city.OriginX,.006f);var guard=new Buffer(city.OriginX);var railVisual=new Buffer(city.OriginX);
  void Build(Path p){Top(floor,p,-p.Width*.5f,p.Width*.5f,false);Top(deckVisual,p,-p.Width*.5f,p.Width*.5f,true);Rail(guard,railVisual,p);}
  foreach(var p in layout.CityPaths)if(p.CityA==cityIndex)Build(p);
  var arrival=layout.ArrivalPaths[cityIndex];Build(arrival);
  float e=arrival.Length,y=arrival.FloorAt(e);
  Beam(guard,arrival,e-.12f,e,y,y,-arrival.Width*.5f,arrival.Width*.5f,GuardHeight);
  Beam(railVisual,arrival,e-.12f,e,y+GuardHeight-.12f,y+GuardHeight-.12f,-arrival.Width*.5f,arrival.Width*.5f,.12f);
  Beam(railVisual,arrival,e-.12f,e,y+.48f,y+.48f,-arrival.Width*.5f,arrival.Width*.5f,.09f);
  Add(root,"Walkable floor collision",floor,null,true);Add(root,"Wooden stairs and landing surfaces",deckVisual,deck,false);
  Add(root,"Protective handrail collision",guard,null,true);Add(root,"Wooden handrails",railVisual,rail,false);return root;
 }
 public static Material[] RainbowMaterials(Material original){
  if(!original)throw new ArgumentNullException(nameof(original));
  Color[] colors={new Color(.93f,.50f,.47f),new Color(.97f,.71f,.44f),new Color(.98f,.88f,.58f),new Color(.55f,.83f,.66f),new Color(.48f,.80f,.94f),new Color(.59f,.61f,.94f),new Color(.82f,.62f,.93f)};
  var mats=new Material[7];for(int i=0;i<7;i++){var m=new Material(original){name="Seven Heavens band "+(i+1)};if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",colors[i]);else if(m.HasProperty("_Color"))m.SetColor("_Color",colors[i]);mats[i]=m;}return mats;
 }
 public static Transform BuildIntercity(Transform worldRoot,RealmSkyTravelLayout layout,Material[] rainbow,Material rail){
  if(layout==null||rainbow==null||rainbow.Length!=7||!rail)throw new ArgumentException("Seven bridge bands required");
  foreach(var m in rainbow)if(!m)throw new ArgumentException("Missing rainbow material");
  CheckFrame(worldRoot,0);var root=Group(worldRoot,"Мост семи небес — Seven Heavens Bridge");
  foreach(var p in layout.IntercityPaths){
   var bridge=Group(root,"Rainbow "+p.NodeA+"-"+p.NodeB);
   var floor=new Buffer(0);var guard=new Buffer(0);var railVisual=new Buffer(0);Top(floor,p,-p.Width*.5f,p.Width*.5f,false);Rail(guard,railVisual,p);
   for(int i=0;i<7;i++){var stripe=new Buffer(0,.006f);var step=p.Width/7;Top(stripe,p,-p.Width*.5f+i*step,-p.Width*.5f+(i+1)*step,i==0||i==6);Add(bridge,"Spectral band "+(i+1),stripe,rainbow[i],false);}
   Add(bridge,"Continuous physical causeway",floor,null,true);Add(bridge,"Protective collision rails",guard,null,true);Add(bridge,"Visible railing",railVisual,rail,false);
  }return root;
 }
 }
}
