using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
namespace SealUnity {
 // Real-email closed stage uses the existing reviewed /auth + /rpg
 // contract, not the synthetic QA instance/hello/header. The server applies
 // the owner-local HMAC tester allowlist. No address list or secret in app.
 internal static class RealmSkyClosedQaNetwork {
  internal static void RequireHttp(HttpRequestMessage request){
   if(!RealmSkyClosedQaPermit.Ready||request==null||request.Method!=HttpMethod.Post||request.RequestUri==null)
    throw new InvalidOperationException("Closed tester stage configuration unavailable.");
   string path=request.RequestUri.AbsoluteUri,origin=RealmSkyClosedQaPermit.Origin,auth=RealmSkyClosedQaPermit.AuthBase;
   if(!RealmSkyClosedQaPolicy.OriginValid(origin)||(path!=auth+"v1/email/start"&&path!=auth+"v1/email/verify"&&path!=auth+"v1/logout"))
    throw new InvalidOperationException("Closed tester exact approved stage auth route required.");
   request.Headers.Add("Origin",origin);
  }
  internal static void RequireRealStageConnection(string endpoint){
   if(!RealmSkyClosedQaPermit.Ready||!RealmSkyClosedQaPolicy.OriginValid(RealmSkyClosedQaPermit.Origin)||endpoint!=RealmSkyClosedQaPermit.PresenceEndpoint)
    throw new InvalidOperationException("Closed tester exact approved stage WSS required.");
  }
 }
}
