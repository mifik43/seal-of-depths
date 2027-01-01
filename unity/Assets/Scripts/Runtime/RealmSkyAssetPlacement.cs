using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
namespace SealUnity {
 // PRIVATE 0.59.6. No old world, save or scene activation. Ground marker retained.
 public static class RealmSkyAssetPlacement {
  public const string ManifestPath="Sky0596/sky_manifest",Schema="sky0596-native-staging-v1",Baseline="e344f6f8a45a41b54f99b78d1e41ea78198d81a0";
  public const int DiskSegments=64,MobileColliderBudget=3500;
  [Serializable] public sealed class Manifest {public string schema,baseline;public Entry[] entries;public Level[] commonIslandLevels;public MaterialDef[] materials;}
  [Serializable] public sealed class Entry {public int id,collisionTriangles;public string kind,city,label,entrySource,islandPolicy,collisionPolicy;public float[] position,entry,dimensions;public float radius,groundPlane,footprintClearance,islandVisualScaleXZ;public Level[] levels,islandLevels;public BridgeLanding[] bridgeLandings;public string[] reviewFlags;public bool activationApproved;}
  [Serializable] public sealed class BridgeLanding {public float width;public float[] directionXZ;}
  [Serializable] public sealed class Level {public int lod,triangles;public string resource,sha256;public float[] boundsMin,boundsMax;public float footprintRadius;public Group[] groups;public Anchor[] anchors;}
  [Serializable] public sealed class Group {public string sourceName,name,materialKey;public int triangles,vertices;}
  [Serializable] public sealed class Anchor {public string name;public float[] xyz;}
  [Serializable] public sealed class MaterialDef {public string key,texture,alphaMode;public float[] color,emission;public float roughness,metallic,alphaCutoff,emissionStrength;public bool doubleSided;}
  public sealed class Frame {public Vector3 Origin,X,Back,Up;public Vector3 Point(float[] v)=>Origin+X*v[0]+Back*v[1]+Up*v[2];}
  static readonly string[] Cities={"Белогорье","Ветровая пристань","Облачные сады"};static Manifest manifest;
  public static void Require(bool ok,string s){if(!ok)throw new InvalidOperationException("Private Sky0596: "+s);}
  static bool Finite(float v)=>!float.IsNaN(v)&&!float.IsInfinity(v);
  public static Vector3 V(float[] a){Require(a!=null&&a.Length==3&&Finite(a[0])&&Finite(a[1])&&Finite(a[2]),"finite metre vector");return new Vector3(a[0],a[1],a[2]);}
  public static Manifest ReadManifest(){if(manifest!=null)return manifest;var text=Resources.Load<TextAsset>(ManifestPath);Require(text,"manifest");var m=JsonUtility.FromJson<Manifest>(text.text);Require(m!=null&&m.schema==Schema&&m.baseline==Baseline&&m.entries.Length==76&&m.commonIslandLevels.Length==3,"manifest identity");var ids=new HashSet<int>();foreach(var e in m.entries){Require(e.id>=1&&e.id<=76&&ids.Add(e.id)&&e.levels.Length==3&&e.radius>0&&!e.activationApproved,"private geometry entry");V(e.position);V(e.entry);}return manifest=m;}
  public static Transform Marker(Transform root,string name){Transform found=null;foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name){Require(!found,"duplicate marker "+name);found=t;}Require(found,"missing marker "+name);return found;}
  static Frame ReadFrame(Transform parent,Transform imported){Vector3 P(string n)=>parent.InverseTransformPoint(Marker(imported,n).position);var o=P("ru_axis_origin");var f=new Frame{Origin=o,X=P("ru_axis_x")-o,Back=o-P("ru_axis_front"),Up=P("ru_axis_up")-o};Require(f.Up.magnitude>.0001f&&Mathf.Abs(f.X.magnitude/f.Up.magnitude-1)<.015f&&Mathf.Abs(f.Back.magnitude/f.Up.magnitude-1)<.015f,"uniform source metres");Require(Mathf.Abs(Vector3.Dot(f.X.normalized,f.Back.normalized))<.015f&&Mathf.Abs(Vector3.Dot(f.Up.normalized,f.Back.normalized))<.015f&&Mathf.Abs(Vector3.Dot(f.Up.normalized,f.X.normalized))<.015f,"orthogonal axes");return f;}
  public static Frame Normalize(Transform parent,Transform model){var f=ReadFrame(parent,model);var align=Quaternion.LookRotation(Vector3.back,Vector3.up)*Quaternion.Inverse(Quaternion.LookRotation(-f.Back,f.Up));model.localRotation=align*model.localRotation;model.localScale*=1f/f.Up.magnitude;f=ReadFrame(parent,model);model.localPosition-=f.Origin;f=ReadFrame(parent,model);Require(f.Origin.sqrMagnitude<.0001f&&Vector3.Distance(f.Up,Vector3.up)<.012f&&Vector3.Distance(f.Back,Vector3.forward)<.012f&&Mathf.Abs(Mathf.Abs(f.X.x)-1)<.012f,"native unit/front alignment");return f;}
  public static Bounds SourceBounds(Transform parent,Transform model,Frame f){Bounds b=new Bounds();bool started=false;foreach(var mf in model.GetComponentsInChildren<MeshFilter>(true)){Require(mf.sharedMesh,"native MeshFilter");var a=mf.sharedMesh.bounds;foreach(int sx in new[]{-1,1})foreach(int sy in new[]{-1,1})foreach(int sz in new[]{-1,1}){var q=parent.InverseTransformPoint(mf.transform.TransformPoint(a.center+Vector3.Scale(a.extents,new Vector3(sx,sy,sz))))-f.Origin;var p=new Vector3(Vector3.Dot(q,f.X),Vector3.Dot(q,f.Back),Vector3.Dot(q,f.Up));if(!started){b=new Bounds(p,Vector3.zero);started=true;}else b.Encapsulate(p);}}Require(started,"native bounds empty");return b;}
  public static string PrefabPath(int id,bool island)=>"Sky0596/Prefabs/"+(island?"I":"B")+id.ToString("D2");
  static GameObject Part(Transform holder,int id,bool island){var p=Resources.Load<GameObject>(PrefabPath(id,island));Require(p,"staged prefab missing "+id);return UnityEngine.Object.Instantiate(p,holder,false);}
  public static Mesh DeckMesh(float radius){Require(Finite(radius)&&radius>0,"radius");var v=new Vector3[DiskSegments+1];var uv=new Vector2[v.Length];var normals=new Vector3[v.Length];var t=new int[DiskSegments*3];normals[0]=Vector3.up;for(int i=0;i<DiskSegments;i++){float a=i*2*Mathf.PI/DiskSegments;var p=new Vector3(radius*Mathf.Cos(a),0,radius*Mathf.Sin(a));v[i+1]=p;uv[i+1]=new Vector2(p.x,p.z)*.2f;normals[i+1]=Vector3.up;t[3*i]=0;t[3*i+1]=(i+1)%DiskSegments+1;t[3*i+2]=i+1;}var mesh=new Mesh{name="Private exact visible deck"};mesh.vertices=v;mesh.uv=uv;mesh.normals=normals;mesh.triangles=t;mesh.RecalculateBounds();return mesh;}
  sealed class DeckRef {public Mesh mesh;public int users;}
  static readonly Dictionary<float,DeckRef> pool=new Dictionary<float,DeckRef>();
  static Mesh RetainDeck(float r){if(!pool.TryGetValue(r,out var d)||!d.mesh){d=new DeckRef{mesh=DeckMesh(r)};pool[r]=d;}d.users++;return d.mesh;}
  internal static void ReleaseDeck(float r){if(!pool.TryGetValue(r,out var d)||--d.users>0)return;pool.Remove(r);if(d.mesh){if(Application.isPlaying)UnityEngine.Object.Destroy(d.mesh);else UnityEngine.Object.DestroyImmediate(d.mesh);}}
  static void BuildDeck(Transform root,float r,Material material){var floor=new GameObject("Island ground collision/visible deck");floor.transform.SetParent(root,false);var mesh=RetainDeck(r);floor.AddComponent<RealmSkyOwnedMesh>().radius=r;floor.AddComponent<MeshFilter>().sharedMesh=mesh;var ren=floor.AddComponent<MeshRenderer>();ren.sharedMaterial=material;ren.shadowCastingMode=ShadowCastingMode.Off;floor.AddComponent<MeshCollider>().sharedMesh=mesh;}
  // Returns an inactive local staged child; caller must never activate production.
  [Serializable] sealed class CosmeticNpcCatalog {public CosmeticNpc[] entries;}
  [Serializable] sealed class CosmeticNpc {public int node;public float[] xz;}
  static CosmeticNpcCatalog npcCatalog;
  static RealmSkyCosmeticPlan.P[] NpcReserves(int node){
   if(npcCatalog==null){var text=Resources.Load<TextAsset>("Sky0596/cosmetic_npc_reservations");Require(text,"private exact NPC reservations");npcCatalog=JsonUtility.FromJson<CosmeticNpcCatalog>(text.text);Require(npcCatalog!=null&&npcCatalog.entries!=null&&npcCatalog.entries.Length==22,"all 22 staged NPC anchors");}
   var p=new List<RealmSkyCosmeticPlan.P>();foreach(var e in npcCatalog.entries)if(e.node==node){Require(e.xz!=null&&e.xz.Length==2,"NPC metre vector");p.Add(new RealmSkyCosmeticPlan.P(e.xz[0],e.xz[1]));}return p.ToArray();
  }
  static RealmSkyCosmeticPlan.Input CosmeticInput(Entry e,Manifest manifest,bool gameplay){
   var landings=new List<RealmSkyCosmeticPlan.Landing>();
   foreach(var l in e.bridgeLandings??new BridgeLanding[0]){Require(l.directionXZ!=null&&l.directionXZ.Length==2,"landing vector");landings.Add(new RealmSkyCosmeticPlan.Landing(new RealmSkyCosmeticPlan.P(l.directionXZ[0],l.directionXZ[1]),l.width));}
   if(e.id==22||e.id==41||e.id==66)landings.Add(new RealmSkyCosmeticPlan.Landing(new RealmSkyCosmeticPlan.P(0,-1),4f));
   int other=e.id==24?48:e.id==48?24:e.id==25?66:e.id==66?25:0;
   if(other!=0){Entry target=null;foreach(var targetNode in manifest.entries)if(targetNode.id==other)target=targetNode;Require(target!=null,"intercity target");float Origin(int id)=>id<=40?6000:id<=58?5500:6500;var a=V(e.position);var b=V(target.position);float dx=Origin(target.id)+b.x-Origin(e.id)-a.x,dz=b.z-a.z;float length=Mathf.Sqrt(dx*dx+dz*dz);Require(length>1,"intercity direction");landings.Add(new RealmSkyCosmeticPlan.Landing(new RealmSkyCosmeticPlan.P(dx/length,dz/length),4.5f));}
   var actors=new List<RealmSkyCosmeticPlan.P>(NpcReserves(e.id));if(gameplay)actors.AddRange(RealmSkyGameplayPlan.Reserves(e.id));return new RealmSkyCosmeticPlan.Input{id=e.id,city=e.id<=40?0:e.id<=58?1:2,radius=e.radius,footprint=e.levels[0].footprintRadius,entry=new RealmSkyCosmeticPlan.P(e.entry[0],e.entry[1]),landings=landings.ToArray(),actors=actors.ToArray()};
  }
  public static Transform BuildCity(Transform root,int cityIndex)=>BuildCity(root,cityIndex,false,false,false);
  // Approved B direction remains explicit private QA opt-in: returns inactive child.
  public static Transform BuildCityWithCosmetics(Transform root,int cityIndex)=>BuildCity(root,cityIndex,true,false,false);
  internal static Transform BuildPlayableCity(Transform root,int cityIndex)=>BuildCity(root,cityIndex,true,true,false);
  public static Transform BuildNativeGameplayReviewCity(Transform root,int cityIndex)=>BuildCity(root,cityIndex,true,true,true);
#if SEAL_SKY_0596_CLOSED_QA
  internal static Transform BuildClosedQaCity(Transform root,int cityIndex){
   Require(RealmSkyClosedQaPermit.SessionReady,"closed QA session and exact candidate evidence");
   return BuildCity(root,cityIndex,true,true,false,true);
  }
#endif
  static Transform BuildCity(Transform root,int cityIndex,bool cosmeticStyle,bool gameplay,bool structuralReview,bool closedQa=false){Require(root&&cityIndex>=0&&cityIndex<Cities.Length,"private city/root");var m=ReadManifest();var mat=Resources.Load<Material>("Sky0596/Materials/sky_deck");Require(mat,"deck material");var city=new GameObject("PRIVATE Sky0596 staged "+Cities[cityIndex]);city.SetActive(false);city.transform.SetParent(root,false);try{foreach(var e in m.entries){if(e.city!=Cities[cityIndex])continue;var site=new GameObject("Sky island "+e.id+" "+e.label).transform;site.SetParent(city.transform,false);site.localPosition=V(e.position);if(cosmeticStyle){RealmSkyCosmeticArt.Stage(site,CosmeticInput(e,m,gameplay));}else{bool custom=e.islandLevels!=null&&e.islandLevels.Length==3;var rock=Part(site,custom?e.id:0,true);float scale=custom?e.islandVisualScaleXZ:e.radius/m.commonIslandLevels[0].footprintRadius;Require(Finite(scale)&&scale>.1f&&scale<10f,"decorative scale");rock.transform.localScale=new Vector3(scale,1,scale);rock.transform.localPosition=Vector3.down*.035f; /* Cosmetic separation only; ground/collision remain at node.Y. */ Require(rock.GetComponentsInChildren<Collider>(true).Length==0,"no decorative rock colliders");}BuildDeck(site,e.radius,mat);var building=Part(site,e.id,false);Require(building.transform.localPosition==Vector3.zero&&building.transform.localScale==Vector3.one,"unchanged source metres/pivot");foreach(var collider in building.GetComponentsInChildren<Collider>(true))collider.enabled=false;if(gameplay)RealmSkyStructuralProxy.Build(site,building.transform,e,structuralReview,closedQa);}return city.transform;}catch{if(Application.isPlaying)UnityEngine.Object.Destroy(city);else UnityEngine.Object.DestroyImmediate(city);throw;}}
 }
 public sealed class RealmSkyOwnedMesh:MonoBehaviour {public float radius;void OnDestroy(){if(radius>0)RealmSkyAssetPlacement.ReleaseDeck(radius);}}
}
