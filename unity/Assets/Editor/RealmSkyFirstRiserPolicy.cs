using System;
namespace SealUnity.Editor {
 // Pure predicate: it CANNOT prove movement or authorize a collider by name.
 // The actual Unity fixture supplies object-identity, floor/riser and dynamic
 // controller evidence. Tests exercise fail-closed boundaries independently.
 internal static class RealmSkyFirstRiserPolicy {
  static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);
  internal static bool Permit(bool actualMovementPassed,bool onlyExactRouteCollider,bool lowerSupport,
    float run,float radius,float supportY,float lowerY,float actualRise,float controllerStep,float riserRun,float landingOverlap){
   if(!actualMovementPassed||!onlyExactRouteCollider||!lowerSupport)return false;
   if(!Finite(run)||!Finite(radius)||!Finite(supportY)||!Finite(lowerY)||!Finite(actualRise)||!Finite(controllerStep)||!Finite(riserRun)||!Finite(landingOverlap)||radius<=0||controllerStep<=0||landingOverlap<=0)return false;
   return run<landingOverlap&&run>=landingOverlap-radius-.015f&&Math.Abs(supportY-lowerY)<=.025f&&actualRise>0&&actualRise<=controllerStep&&Math.Abs(riserRun-landingOverlap)<=.035f;
  }
 }
}
