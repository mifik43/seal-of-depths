using System;
using UnityEngine;
using static SealUnity.RealmSkyTravelLayout;
namespace SealUnity {
 // Runtime bridge for later versioned online Sky world. No activation call
 // in signed 0.59.5, and compile gate defaults to false.
 public sealed class RealmSkyTravelRuntime:MonoBehaviour{
  Transform[] cityRoots;Transform bridgeRoot;RealmSkyTravelLayout layout;
  public bool Prepared{get;private set;} public bool Active{get;private set;} public int LogicalArea{get;private set;}=-1;
  public RealmSkyTravelLayout Layout=>layout;
  Point lastSafe;bool haveSafe;
  static Point P(Vector3 p)=>new Point(p.x,p.y,p.z);
  static Vector3 V(Point p)=>new Vector3(p.X,p.Y,p.Z);
  public static bool StageCompileEnabled{
   get{
#if SEAL_SKY_0596_CLOSED_QA
    return RealmSkyClosedQaPermit.Ready;
#elif SEAL_SKY_0596_STAGED
    return true;
#else
    return false;
#endif
   }
  }
  // Gate requires external native QA and actual versioned handshake. This
  // candidate has no code passing either as true or starting old presence.
  public bool TryPrepare(Transform[] roots,Transform routes,RealmSkyTravelLayout plan,bool assetsNativeVerified,bool versionedOnlineWorldMatched){
#if SEAL_SKY_0596_CLOSED_QA
   if(!RealmSkyClosedQaPermit.SessionReady)return false;
#endif
   if(!StageCompileEnabled||!assetsNativeVerified||!versionedOnlineWorldMatched||Prepared||plan==null||roots==null||roots.Length!=3||!routes)return false;
   for(int i=0;i<3;i++){var r=roots[i];if(!r||r.gameObject.activeSelf||Vector3.Distance(r.position,new Vector3(plan.Cities[i].OriginX,0,0))>.03f||Vector3.Distance(r.lossyScale,Vector3.one)>.001f||Quaternion.Angle(r.rotation,Quaternion.identity)>.01f)return false;}
   if(routes.gameObject.activeSelf||Vector3.Distance(routes.position,Vector3.zero)>.03f||Vector3.Distance(routes.lossyScale,Vector3.one)>.001f||Quaternion.Angle(routes.rotation,Quaternion.identity)>.01f)return false;
   foreach(var root in roots)if(routes.IsChildOf(root)||root.IsChildOf(routes))return false;
   layout=plan;cityRoots=(Transform[])roots.Clone();bridgeRoot=routes;Prepared=true;return true;
  }
  public bool Begin(int area){
   if(!Prepared||!Applies(area))return false;
   LogicalArea=area;Active=true;haveSafe=false;bridgeRoot.gameObject.SetActive(true);SetResident(layout.ResidentMask(layout.Arrival(area),area));return true;
  }
  void SetResident(int mask){for(int i=0;i<cityRoots.Length;i++){bool on=(mask&(1<<i))!=0;if(cityRoots[i].gameObject.activeSelf!=on)cityRoots[i].gameObject.SetActive(on);}}
  public void End(){if(!Prepared||!Active)return;Active=false;haveSafe=false;LogicalArea=-1;bridgeRoot.gameObject.SetActive(false);SetResident(0);}
  public int Tick(CharacterController body,Vector3 pos){
   if(!Active||!body)return LogicalArea;var p=P(pos);int next=layout.AreaAt(p,LogicalArea);SetResident(layout.ResidentMask(p,next));
   if(next!=LogicalArea){LogicalArea=next;haveSafe=false;}
   if(body.isGrounded&&layout.Checkpoint(LogicalArea,p)){lastSafe=p;haveSafe=true;}return LogicalArea;
  }
  public bool TryFloor(Vector3 player,out float floor){floor=0;return Active&&layout.TryFloorBelow(P(player),.20f,out floor);}
  // Limit attempted movement in our own airspace; no snap to other position.
  public Vector3 LimitMotion(Vector3 from,Vector3 delta,out bool clipped){
   clipped=false;if(!Active)return delta;if(from.x<5380||from.x>6620||from.z<-180||from.z>180){clipped=true;return new Vector3(0,delta.y,0);}
   var wanted=from+delta;
   float x=Mathf.Clamp(wanted.x,5380,6620),z=Mathf.Clamp(wanted.z,-180,180);
   clipped=!Mathf.Approximately(x,wanted.x)||!Mathf.Approximately(z,wanted.z);
   return new Vector3(x-from.x,delta.y,z-from.z);
  }
  bool ClearAt(CharacterController body,Point p){
   if(!body||!layout.Checkpoint(LogicalArea,p))return false;var at=V(p);bool enabled=body.enabled;
   try{
    if(enabled)body.enabled=false;Physics.SyncTransforms();
    // Require collider top near analytic floor, then an empty standing capsule.
    if(!Physics.Raycast(at+Vector3.up*.25f,Vector3.down,out var hit,.8f,~0,QueryTriggerInteraction.Ignore)||Math.Abs(hit.point.y-(p.Y-.12f))>.26f)return false;
    return !Physics.CheckCapsule(at+Vector3.up*.39f,at+Vector3.up*1.41f,.29f,~0,QueryTriggerInteraction.Ignore);
   }finally{if(body&&enabled)body.enabled=true;}
  }
  public bool TryArrival(CharacterController body,out Vector3 at){
   at=default;if(!Active)return false;var arrival=layout.Arrival(LogicalArea);
   foreach(float dx in new[]{0f,-.65f,.65f,-1.10f,1.10f})foreach(float dz in new[]{0f,-.45f,.45f}){var p=arrival+new Point(dx,0,dz);if(ClearAt(body,p)){at=V(p);return true;}}
   return false;
  }
  public bool TryRecovery(CharacterController body,out Vector3 at){at=default;if(!Active)return false;if(haveSafe&&ClearAt(body,lastSafe)){at=V(lastSafe);return true;}return TryArrival(body,out at);}
  public bool TryPersistence(CharacterController body,Vector3 current,out Point p){
   p=default;if(!Active)return false;var candidate=P(current);
   if(body&&body.isGrounded&&layout.Checkpoint(LogicalArea,candidate)){p=candidate;return true;}
   if(haveSafe&&ClearAt(body,lastSafe)){p=lastSafe;return true;}
   if(TryArrival(body,out var at)){p=P(at);return true;}return false;
  }
  public Point ResolveCorpse(CharacterController body,int version,Point saved,int ordinal){
   if(Active&&RealmSkyTravelSave.SameLayout(layout,version)&&ClearAt(body,saved))return saved;
   var arrival=layout.Arrival(LogicalArea);var p=arrival+new Point((ordinal%3-1)*.70f,0,(ordinal%2)*.5f);
   return ClearAt(body,p)?p:arrival;
  }
  public bool TryRestore(CharacterController body,int version,Point saved,out Vector3 at){
   at=default;if(!Active)return false;
   if(RealmSkyTravelSave.SameLayout(layout,version)&&layout.Checkpoint(LogicalArea,saved)&&ClearAt(body,saved)){at=V(saved);lastSafe=saved;haveSafe=true;return true;}
   return TryArrival(body,out at);
  }
 }
}
