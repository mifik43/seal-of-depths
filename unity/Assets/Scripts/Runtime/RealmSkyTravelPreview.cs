using System;
using UnityEngine;
using static SealUnity.RealmSkyTravelLayout;
namespace SealUnity {
 // Explicit isolated native fixture. No characters, saves, online or production enable.
 public sealed class RealmSkyTravelPreview:MonoBehaviour {
  public Material ground,deck,rail;
  public bool qaRadii;
  public Transform Fixture{get;private set;}
  Material[] rainbow;RealmSkyTravelLayout layout;
  [ContextMenu("Build isolated 0.59.6 travel fixture")]
  public void BuildFixture(){
   if(!ground||!deck||!rail||Fixture)throw new InvalidOperationException("Assign materials and clear previous fixture");
   layout=new RealmSkyTravelLayout(qaRadii);
   Fixture=new GameObject("ISOLATED SKY TRAVEL PREVIEW — NO GAME SAVE").transform;
   Fixture.position=Vector3.zero;rainbow=RealmSkyTravelGeometry.RainbowMaterials(deck);
   foreach(var c in layout.Cities){
    var root=new GameObject("Fixture city "+c.Area).transform;root.SetParent(Fixture,false);root.localPosition=new Vector3(c.OriginX,0,0);
    foreach(var n in c.Nodes){
     var disk=new GameObject("QA ground disk "+n.Id);disk.transform.SetParent(root,false);disk.transform.localPosition=new Vector3(n.Local.X,n.Local.Y,n.Local.Z);
     var vertices=new Vector3[65];var indices=new int[192];
     for(int i=0;i<64;i++){float angle=i*Mathf.PI*2/64;vertices[i+1]=new Vector3(Mathf.Cos(angle)*n.Radius,0,Mathf.Sin(angle)*n.Radius);indices[3*i]=0;indices[3*i+1]=(i+1)%64+1;indices[3*i+2]=i+1;}
     var mesh=new Mesh{name="Fixture physical disk "+n.Id};mesh.vertices=vertices;mesh.triangles=indices;mesh.RecalculateNormals();mesh.RecalculateBounds();
     disk.AddComponent<RealmSkyTravelMeshOwner>().Mesh=mesh;disk.AddComponent<MeshFilter>().sharedMesh=mesh;disk.AddComponent<MeshRenderer>().sharedMaterial=ground;disk.AddComponent<MeshCollider>().sharedMesh=mesh;
    }
    RealmSkyTravelGeometry.BuildCity(root,layout,c.Index,deck,rail);
   }
   RealmSkyTravelGeometry.BuildIntercity(Fixture,layout,rainbow,rail);Physics.SyncTransforms();
  }
  [ContextMenu("Clear isolated fixture")]
  public void ClearFixture(){
   if(Fixture){if(Application.isPlaying)Destroy(Fixture.gameObject);else DestroyImmediate(Fixture.gameObject);Fixture=null;}
   if(rainbow!=null)foreach(var m in rainbow)if(m){if(Application.isPlaying)Destroy(m);else DestroyImmediate(m);}
   rainbow=null;
  }
  void OnDestroy()=>ClearFixture();
  [ContextMenu("Native ray-check all 94 paths")]
  public void NativeRayCheck(){
   if(!Fixture||layout==null)throw new InvalidOperationException("Build fixture first");
   Physics.SyncTransforms();int checks=0;
   foreach(var p in layout.AllPaths())for(int i=1;i<=200;i++){
    var run=p.Length*i/201f;var floor=p.FloorAt(run);var loc=p.At(run,floor+.14f);
    if(!Physics.Raycast(new Vector3(loc.X,loc.Y,loc.Z),Vector3.down,out var hit,.4f,~0,QueryTriggerInteraction.Ignore)||!hit.collider.transform.IsChildOf(Fixture)||Math.Abs(hit.point.y-floor)>.21f)
     throw new InvalidOperationException("Native floor miss "+p.NodeA+"-"+p.NodeB+" run "+run);
    checks++;
   }
   Debug.Log("ISOLATED NATIVE SKY RAY CHECK PASS "+checks+" only if this method actually ran");
  }
 }
}
