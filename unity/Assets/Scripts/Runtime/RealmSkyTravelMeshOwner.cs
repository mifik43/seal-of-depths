using UnityEngine;
namespace SealUnity {
 public sealed class RealmSkyTravelMeshOwner:MonoBehaviour{
  public Mesh Mesh;
  void OnDestroy(){if(Mesh){if(Application.isPlaying)Destroy(Mesh);else DestroyImmediate(Mesh);}}
 }
}
