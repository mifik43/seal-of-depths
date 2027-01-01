using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace SealUnity {
 // B visual direction: pooled normalized rock LOD; batched per-site decoration.
 // No colliders or changes to original geometry, floor, bridge or world.
 public static class RealmSkyCosmeticArt {
  static readonly float[] Threshold={.22f,.095f,.012f};
  static readonly string[] RockKeys={"b_rock_dark","b_rock_light","b_moss"},GardenKeys={"b_path","b_wood","b_paper","b_blossom","b_leaf"};
  static readonly Dictionary<int,Mesh> SharedRocks=new Dictionary<int,Mesh>();
  static void Require(bool ok,string s){if(!ok)throw new InvalidOperationException("Private Sky B art: "+s);}
  sealed class Buffer {
   readonly List<Vector3> v=new List<Vector3>();readonly List<Vector2> uv=new List<Vector2>();readonly List<int>[] sub;
   public Buffer(int n){sub=new List<int>[n];for(int i=0;i<n;i++)sub[i]=new List<int>();}
   public void Tri(Vector3 a,Vector3 b,Vector3 c,int m){if(Vector3.Cross(b-a,c-a).sqrMagnitude<1e-14f)return;int n=v.Count;v.Add(a);v.Add(b);v.Add(c);foreach(var p in new[]{a,b,c})uv.Add(new Vector2(p.x,p.z)*.3f);sub[m].Add(n);sub[m].Add(n+1);sub[m].Add(n+2);}
   public void Quad(Vector3 a,Vector3 b,Vector3 c,Vector3 d,int m){Tri(a,b,c,m);Tri(a,c,d,m);}
   public Mesh Make(string name){var mesh=new Mesh{name=name};mesh.SetVertices(v);mesh.SetUVs(0,uv);mesh.subMeshCount=sub.Length;for(int i=0;i<sub.Length;i++)mesh.SetTriangles(sub[i],i);mesh.RecalculateNormals();mesh.RecalculateBounds();return mesh;}
   public void Box(Vector3 c,Vector3 size,int m){var e=size*.5f;var p=new[]{c+new Vector3(-e.x,-e.y,-e.z),c+new Vector3(e.x,-e.y,-e.z),c+new Vector3(e.x,-e.y,e.z),c+new Vector3(-e.x,-e.y,e.z),c+new Vector3(-e.x,e.y,-e.z),c+new Vector3(e.x,e.y,-e.z),c+new Vector3(e.x,e.y,e.z),c+new Vector3(-e.x,e.y,e.z)};foreach(var f in new[]{new[]{0,1,2,3},new[]{4,7,6,5},new[]{0,4,5,1},new[]{1,5,6,2},new[]{2,6,7,3},new[]{3,7,4,0}})Quad(p[f[0]],p[f[1]],p[f[2]],p[f[3]],m);}
   public void Puff(Vector3 center,Vector3 scale,int sides,int rings,int m){var p=new Vector3[rings,sides];for(int j=0;j<rings;j++){float phi=-Mathf.PI/2+(j+1)*Mathf.PI/(rings+1);for(int i=0;i<sides;i++){float a=i*2*Mathf.PI/sides;p[j,i]=center+Vector3.Scale(scale,new Vector3(Mathf.Cos(phi)*Mathf.Cos(a),Mathf.Sin(phi),Mathf.Cos(phi)*Mathf.Sin(a)));}}var bottom=center-Vector3.up*scale.y;var top=center+Vector3.up*scale.y;for(int i=0;i<sides;i++){int k=(i+1)%sides;Tri(bottom,p[0,i],p[0,k],m);for(int j=0;j<rings-1;j++)Quad(p[j,i],p[j+1,i],p[j+1,k],p[j,k],m);Tri(top,p[rings-1,k],p[rings-1,i],m);}}
  }
  static Mesh Rock(int variant,int lod){int key=variant*3+lod;if(SharedRocks.TryGetValue(key,out var old)&&old)return old;
   int n=new[]{36,20,12}[lod],layers=new[]{6,5,4}[lod];var random=new System.Random(596+variant*101+lod*7);var p=new Vector3[layers,n];var b=new Buffer(lod==0?3:lod==1?2:1);
   for(int j=0;j<layers;j++){float t=j/(float)(layers-1);float h=-(.94f*t*t+.06f*t);float baseR=1-.86f*Mathf.Pow(t,1.12f);
    for(int i=0;i<n;i++){float a=i*2*Mathf.PI/n;float r=baseR*(.87f+(float)random.NextDouble()*.13f);float y=h+(j==0?0:((float)random.NextDouble()-.5f)*.045f);p[j,i]=new Vector3(r*Mathf.Cos(a),y,r*Mathf.Sin(a));}}
   for(int i=0;i<n;i++){int k=(i+1)%n;for(int j=0;j<layers-1;j++){int m=lod==0&&j==0&&i%5==0?2:(lod<2&&random.NextDouble()<.3?1:0);b.Quad(p[j,i],p[j,k],p[j+1,k],p[j+1,i],m);}b.Tri(Vector3.zero,p[0,k],p[0,i],lod==0?2:0);b.Tri(Vector3.down,p[layers-1,i],p[layers-1,k],0);}
   old=b.Make("B pooled normalized rock "+variant+" LOD"+lod);SharedRocks[key]=old;return old;
  }
  static Mesh Garden(RealmSkyCosmeticPlan.Plan plan,int lod,int id){
   var b=new Buffer(5);var rng=new System.Random(596+id);float inner=plan.inner,outer=plan.outer;
   for(int i=0;i<RealmSkyCosmeticPlan.Sectors;i++)if(plan.pathSectors[i]){float a=i*2*Mathf.PI/RealmSkyCosmeticPlan.Sectors,d=(i+1)*2*Mathf.PI/RealmSkyCosmeticPlan.Sectors;Vector3 P(float r,float angle)=>new Vector3(r*Mathf.Cos(angle),.012f,r*Mathf.Sin(angle));b.Quad(P(inner,a),P(inner,d),P(outer,d),P(outer,a),0);}
   foreach(var s in plan.slots){float x=s.Center.X,z=s.Center.Z;Vector3 P(float y)=>new Vector3(x,y,z);
    if(s.Kind==RealmSkyCosmeticPlan.Lantern){b.Box(P(.76f),new Vector3(.10f,1.52f,.10f),1);b.Box(P(1.62f),new Vector3(.22f,.32f,.22f),2);b.Box(P(1.84f),new Vector3(.24f,.08f,.24f),1);if(lod<2)b.Box(P(1.42f),new Vector3(.24f,.07f,.24f),1);}
    else if(s.Kind==RealmSkyCosmeticPlan.Tree){b.Box(P(.82f),new Vector3(.18f,1.64f,.18f),1);int count=new[]{5,3,1}[lod],sides=new[]{8,6,5}[lod],rings=new[]{3,2,2}[lod];for(int j=0;j<count;j++){float a=j*2*Mathf.PI/count;float offset=count==1?0:.30f;var center=P(1.90f+(float)rng.NextDouble()*.20f)+new Vector3(offset*Mathf.Cos(a),0,offset*Mathf.Sin(a));float size=count==1?.68f:.43f;b.Puff(center,new Vector3(size,.52f,size),sides,rings,3);}}
    else if(s.Kind==RealmSkyCosmeticPlan.Shrub)b.Puff(P(.18f),new Vector3(.28f,.22f,.28f),lod==0?8:6,lod==0?3:2,4);
   }
   return b.Make("B batched garden "+id+" LOD"+lod);
  }
  static Material[] Materials(string[] keys){var mats=new Material[keys.Length];for(int i=0;i<mats.Length;i++){mats[i]=Resources.Load<Material>("Sky0596/Materials/"+keys[i]);Require(mats[i],"shared serialized material "+keys[i]);}return mats;}
  static Renderer Render(Transform root,string name,Mesh mesh,Material[] mats,int lod,bool owned){
   var go=new GameObject(name);go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;var r=go.AddComponent<MeshRenderer>();r.sharedMaterials=mats;r.shadowCastingMode=lod==2?ShadowCastingMode.Off:ShadowCastingMode.On;r.receiveShadows=true;if(owned)go.AddComponent<RealmSkyCosmeticOwnedMesh>().mesh=mesh;return r;
  }
  static void SetLod(Transform root,Renderer[] rr){var g=root.gameObject.AddComponent<LODGroup>();var lods=new LOD[rr.Length];for(int i=0;i<rr.Length;i++)lods[i]=new LOD(Threshold[i],new[]{rr[i]});g.fadeMode=LODFadeMode.None;g.SetLODs(lods);g.RecalculateBounds();}
  public static Transform Stage(Transform site,RealmSkyCosmeticPlan.Input input){
   Require(site,"isolated site");var plan=RealmSkyCosmeticPlan.Build(input);var root=new GameObject("B cosmetic art ONLY").transform;root.SetParent(site,false);
   try{var rm=Materials(RockKeys);var gm=Materials(GardenKeys);var rocks=new GameObject("Pooled deep rock visual").transform;rocks.SetParent(root,false);rocks.localPosition=Vector3.down*.035f;rocks.localScale=new Vector3(input.radius,input.radius*.88f,input.radius);var garden=new GameObject("B ground ornaments visual").transform;garden.SetParent(root,false);var rr=new Renderer[3];var gg=new Renderer[2];for(int i=0;i<3;i++){var rmat=i==0?rm:i==1?new[]{rm[0],rm[1]}:new[]{rm[0]};rr[i]=Render(rocks,"Rock LOD"+i,Rock(plan.rockVariant,i),rmat,i,false);if(i<2)gg[i]=Render(garden,"Garden LOD"+i,Garden(plan,i,input.id),gm,i,true);}SetLod(rocks,rr);SetLod(garden,gg);Require(root.GetComponentsInChildren<Collider>(true).Length==0,"never add physical colliders to cosmetics");return root;
   }catch{if(Application.isPlaying)UnityEngine.Object.Destroy(root.gameObject);else UnityEngine.Object.DestroyImmediate(root.gameObject);throw;}
  }
 }
 public sealed class RealmSkyCosmeticOwnedMesh:MonoBehaviour {public Mesh mesh;void OnDestroy(){if(mesh){if(Application.isPlaying)Destroy(mesh);else DestroyImmediate(mesh);}}}
}
