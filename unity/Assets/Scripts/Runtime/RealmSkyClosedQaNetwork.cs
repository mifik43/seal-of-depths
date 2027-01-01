using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
namespace SealUnity {
 // Public instance identifier is a safety fence, NOT a credential or proof of
 // authentication. TLS uses the ordinary OS trust store; no bypass/redirect.
 internal static class RealmSkyClosedQaNetwork {
  internal const string Header="X-Seal-QA-Instance";
  [Serializable] sealed class Hello {
   public string type,mode,instance;
   public int version,world_revision,capacity;
   public bool synthetic_mail;
  }
  static void RequireReady(){
   if(!RealmSkyClosedQaPermit.Ready)throw new InvalidOperationException("Closed QA permit/server configuration unavailable.");
  }
  static Hello Parse(string text){
   if(string.IsNullOrEmpty(text)||Encoding.UTF8.GetByteCount(text)>2048)throw new InvalidDataException("Closed QA hello missing or oversized.");
   var h=JsonUtility.FromJson<Hello>(text);
   if(h==null||!RealmSkyClosedQaPolicy.HelloValid(h.mode,h.instance,RealmSkyClosedQaPermit.PublicInstance,h.world_revision,h.capacity,h.synthetic_mail))
    throw new InvalidDataException("Closed QA isolated instance mismatch.");
   return h;
  }
  internal static async Task VerifyHttpAsync(HttpClient client,CancellationToken cancel){
   RequireReady();
   using(var request=new HttpRequestMessage(HttpMethod.Get,new Uri(RealmSkyClosedQaPermit.AuthBase+"v1/closed-qa")))
   using(var result=await client.SendAsync(request,HttpCompletionOption.ResponseHeadersRead,cancel).ConfigureAwait(false)){
    if(result.StatusCode!=HttpStatusCode.OK||result.Content.Headers.ContentLength.HasValue&&result.Content.Headers.ContentLength.Value>2048)
     throw new InvalidDataException("Closed QA instance unavailable.");
    using(var stream=await result.Content.ReadAsStreamAsync().ConfigureAwait(false))using(var output=new MemoryStream()){
     byte[] buffer=new byte[512];try{
      while(true){int n=await stream.ReadAsync(buffer,0,buffer.Length,cancel).ConfigureAwait(false);if(n==0)break;if(output.Length+n>2048)throw new InvalidDataException("Closed QA hello oversized.");output.Write(buffer,0,n);}
      Parse(new UTF8Encoding(false,true).GetString(output.ToArray()));
     }finally{Array.Clear(buffer,0,buffer.Length);}
    }
   }
  }
  internal static async Task VerifyBeforeWssAsync(string endpoint,CancellationToken cancel){
   RequireReady();
   if(endpoint!=RealmSkyClosedQaPermit.PresenceEndpoint)throw new InvalidOperationException("Closed QA WSS origin mismatch.");
   using(var client=new HttpClient(new HttpClientHandler{AllowAutoRedirect=false,UseCookies=false},true)){
    client.Timeout=TimeSpan.FromSeconds(15);await VerifyHttpAsync(client,cancel).ConfigureAwait(false);
   }
  }
  internal static string HelloPacket(){
   RequireReady();
   return "{\"type\":\"qa_hello\",\"version\":6,\"instance\":\""+RealmSkyClosedQaPermit.PublicInstance+"\"}";
  }
  internal static void VerifyWssHello(string text){
   RequireReady();var h=Parse(text);if(h.type!="qa_hello"||h.version!=6)throw new InvalidDataException("Closed QA WSS hello mismatch.");
  }
  internal static void AddInstance(HttpRequestMessage request){
   RequireReady();request.Headers.Add(Header,RealmSkyClosedQaPermit.PublicInstance);
  }
 }
}
