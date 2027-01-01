#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;
namespace SealUnity {
 // Editor-only callback for a disposable QA CharacterController. No player
 // attachment, scene registration, game state, network or production code.
 [ExecuteAlways] public sealed class RealmSkyStructuralProbeContact:MonoBehaviour {
  [Serializable] public sealed class HitRecord {
   public int tick,colliderId;public string collider;public float pointY,normalY;
  }
  [NonSerialized] public int Tick;
  [NonSerialized] public readonly List<HitRecord> Hits=new List<HitRecord>();
  public static string Label(Collider c){
   if(!c)return "(no collider)";
   var names=new List<string>();for(Transform t=c.transform;t;t=t.parent)names.Add(t.name);
   names.Reverse();return string.Join("/",names)+" #"+c.GetInstanceID();
  }
  void OnControllerColliderHit(ControllerColliderHit hit){
   if(hit==null||!hit.collider)return;
   Hits.Add(new HitRecord{tick=Tick,colliderId=hit.collider.GetInstanceID(),collider=Label(hit.collider),pointY=hit.point.y,normalY=hit.normal.y});
  }
 }
}
#endif
