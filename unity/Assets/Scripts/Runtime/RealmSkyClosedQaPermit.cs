using System;
using UnityEngine;
namespace SealUnity {
 // Closed real-email tester evidence only. This is intentionally NOT the production
 // RealmSkyGameplayGate receipt, and cannot authorize a production app.
 public static class RealmSkyClosedQaPolicy {
  public const string Package="com.sealofdepths.closedtester";
  public const string Version="0.59.6-test1";
  public const int VersionCode=59602;
  public const string ReviewTree="e486772b3c75c2cf05df08052bc4d01e6dbc262c";
  public const string FlightTree="0f11401588f31e24db10503bd16fd83fbe360d4a";
  public const string FlightArtifactSha256="4b44d192845387562c72bea1fbebeadb1b7df45a84b2da5f537d4cdc229b7c5d";
  public const string ManifestSha256="561ad6d6a89f7c04dff06d22e4b95538fcf89d4302517ca5c2d945d3ed383043";
  public const string ProxySha256="5fb202ad5c80abe9e88a61f1bcc6dee3b52f070b7cd4272df5e36dccb0c0e8fe";
  public const string StructuralReportSha256="c0e81ea32baefe8b55839114e35a650b0391f34729aa327aeced40ead80417cf";
  public const string VisualReportSha256="0a28914aa777d4828ce872a51b8422545047a053ae8892aa22910aa6dc51ec5f";
  public const string PermitPath="Sky0596/closed-tester-native-permit";
  public const string Schema="sky0596-closed-real-tester-native-assets-v1";
  public const int ReviewSites=58,WorldRevision=3,Capacity=8;
  public static bool Hex(string value,int length){
   if(value==null||value.Length!=length)return false;
   foreach(char c in value)if(!((c>='0'&&c<='9')||(c>='a'&&c<='f')))return false;
   return true;
  }
  // Syntax and deny-list only; an owner-approved exact origin is supplied
  // separately at build time, never inferred or editable by testers. TLS is
  // the platform's ordinary certificate and hostname validation.
  static bool RealDomain(string host){
   if(string.IsNullOrEmpty(host)||host.Length>253||!host.Contains("."))return false;
   foreach(string suffix in new[]{".test",".invalid",".localhost",".local",".example",".onion",".home",".internal",".arpa"})if(host.EndsWith(suffix,StringComparison.Ordinal))return false;
   foreach(string reserved in new[]{"example.com","example.net","example.org"})if(host==reserved||host.EndsWith("."+reserved,StringComparison.Ordinal))return false;
   foreach(var label in host.Split('.')){
    if(label.Length==0||label.Length>63||label.StartsWith("-")||label.EndsWith("-"))return false;
    foreach(char c in label)if(!((c>='a'&&c<='z')||(c>='0'&&c<='9')||c=='-'))return false;
   }
   return true;
  }
  public static bool OriginValid(string value){
   if(string.IsNullOrEmpty(value)||value.Length>200||value.Trim()!=value||value.Contains("\\")||value.Contains("%")||!Uri.TryCreate(value,UriKind.Absolute,out var uri))return false;
   if(uri.Scheme!="https"||uri.HostNameType!=UriHostNameType.Dns||uri.IsLoopback||!uri.IsDefaultPort||uri.AbsolutePath!="/"||uri.UserInfo.Length!=0||uri.Query.Length!=0||uri.Fragment.Length!=0)return false;
   if(value!=uri.GetLeftPart(UriPartial.Authority)||!RealDomain(uri.Host))return false;
   // Production game and the existing inventory/site host can never be used.
   return uri.Host!="sssmall75.ru"&&uri.Host!="www.sssmall75.ru"&&uri.Host!="coop.sssmall75.ru"&&!uri.Host.EndsWith(".coop.sssmall75.ru",StringComparison.Ordinal);
  }
  public static bool RealEmail(string email){
   if(string.IsNullOrEmpty(email)||email.Length>254||email!=email.Trim())return false;
   int at=email.IndexOf('@');if(at<1||at>64||at!=email.LastIndexOf('@'))return false;
   foreach(char c in email)if(c<33||c>126)return false;
   return RealDomain(email.Substring(at+1).ToLowerInvariant());
  }
  public static bool ExactCheckpoint(int expectedSlot,int expectedArea,int slot,int area,int layoutRevision,int currentRevision,bool valid,float distance)=>
   slot==expectedSlot&&area==expectedArea&&layoutRevision==currentRevision&&currentRevision==2&&valid&&
   !float.IsNaN(distance)&&!float.IsInfinity(distance)&&distance>=0&&distance<=.001f;
  public static bool CanEnter(bool ready,bool authenticated,bool capability)=>ready&&authenticated&&capability;
 }
#if SEAL_SKY_0596_CLOSED_TESTER && !SEAL_SKY_0596_CLOSED_QA
#error Closed tester profile requires common closed QA stage gates.
#endif
 public static class RealmSkyClosedQaPermit {
  [Serializable] public sealed class Data {
   public string schema,package,version,origin,reviewTree,manifestSha256,structuralProxySha256,structuralReportSha256,visualReportSha256;
   public string flightTree,flightArtifactSha256,flightReportSha256,flightComparisonSha256,flightPhaseSha256,buildTree,freshStructuralReportSha256;
   public int sites,structuralBoxes,paths,standing,guards,landings,entries,npcBodies,actions,stepLanes,visualFrames,manualFlags,flightFixtures,flightPairs,flightAirTicks,phaseFixtures,phasePairs,phaseAirTicks;
   public bool structuralNativePass,visualNativePass,flightStageOffPass,syntheticOnly,realEmailMode,activeQaOnly,productionEligible,manualApproved,receiptGenerated;
  }
  static Data data;static bool ready;
  public static bool Ready=>ready;
  public static bool ActiveBuild{
   get{
#if SEAL_SKY_0596_CLOSED_QA
    return true;
#else
    return false;
#endif
   }
  }
  public static string AuthBase=>ready?data.origin+"/auth/":"";
  public static string PresenceEndpoint=>ready?"wss://"+new Uri(data.origin).Authority+"/rpg":"";
  public static string Origin=>ready?data.origin:"";
  public static bool ValidData(Data d)=>d!=null&&d.schema==RealmSkyClosedQaPolicy.Schema&&d.package==RealmSkyClosedQaPolicy.Package&&d.version==RealmSkyClosedQaPolicy.Version&&
   RealmSkyClosedQaPolicy.OriginValid(d.origin)&&
   d.reviewTree==RealmSkyClosedQaPolicy.ReviewTree&&d.manifestSha256==RealmSkyClosedQaPolicy.ManifestSha256&&d.structuralProxySha256==RealmSkyClosedQaPolicy.ProxySha256&&d.structuralReportSha256==RealmSkyClosedQaPolicy.StructuralReportSha256&&d.visualReportSha256==RealmSkyClosedQaPolicy.VisualReportSha256&&
   d.flightTree==RealmSkyClosedQaPolicy.FlightTree&&d.flightArtifactSha256==RealmSkyClosedQaPolicy.FlightArtifactSha256&&RealmSkyClosedQaPolicy.Hex(d.flightReportSha256,64)&&RealmSkyClosedQaPolicy.Hex(d.flightComparisonSha256,64)&&RealmSkyClosedQaPolicy.Hex(d.flightPhaseSha256,64)&&RealmSkyClosedQaPolicy.Hex(d.buildTree,40)&&RealmSkyClosedQaPolicy.Hex(d.freshStructuralReportSha256,64)&&
   d.sites==76&&d.structuralBoxes==1608&&d.paths==94&&d.standing==124030&&d.guards==41786&&d.landings==185&&d.entries==76&&d.npcBodies==22&&d.actions==34&&d.stepLanes==120&&d.visualFrames==130&&d.manualFlags==RealmSkyClosedQaPolicy.ReviewSites&&d.flightFixtures==20&&d.flightPairs==2456&&d.flightAirTicks==2376&&d.phaseFixtures==40&&d.phasePairs==1384&&d.phaseAirTicks==7128&&
   d.structuralNativePass&&d.visualNativePass&&d.flightStageOffPass&&!d.syntheticOnly&&d.realEmailMode&&d.activeQaOnly&&!d.productionEligible&&!d.manualApproved&&!d.receiptGenerated;
  public static bool SessionReady=>ready&&RealmAccountSession.Mode==RealmAccountSession.Entry.Email&&RealmIdentityClient.TokenValid(RealmAccountSession.Token)&&RealmIdentityClient.TokenValid(RealmAccountScope.Active);
#if SEAL_SKY_0596_CLOSED_QA
#if !SEAL_SKY_0596_CLOSED_TESTER || !SEAL_SKY_0596_STAGED || !SEAL_SKY_0596_NPC_STAGE || !SEAL_CLOSED_PRESENCE_R3 || SEAL_SKY_0596_GAMEPLAY_RECEIPT || !UNITY_ANDROID
#error Closed real-email tester requires explicit tester + Android + staged assets + NPC + R3 only, never production gameplay receipt.
#endif
  [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
  static void Initialize(){
   ready=false;data=null;
   try{
    if(Application.isEditor||!Debug.isDebugBuild||Application.identifier!=RealmSkyClosedQaPolicy.Package||Application.version!=RealmSkyClosedQaPolicy.Version||
       Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt")||Resources.Load<TextAsset>("Sky0596/closed-qa-native-permit")||RealmSkyPresence.Revision!=RealmSkyClosedQaPolicy.WorldRevision)return;
    var permit=Resources.Load<TextAsset>(RealmSkyClosedQaPolicy.PermitPath);
    var manifest=Resources.Load<TextAsset>(RealmSkyAssetPlacement.ManifestPath);var proxy=Resources.Load<TextAsset>(RealmSkyStructuralProxy.CatalogPath);
    if(!permit||!manifest||!proxy)return;
    string Hash(byte[] bytes){using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(bytes)).Replace("-","").ToLowerInvariant();}
    var d=JsonUtility.FromJson<Data>(permit.text);
    if(!ValidData(d)||Hash(manifest.bytes)!=d.manifestSha256||Hash(proxy.bytes)!=d.structuralProxySha256)return;
    var c=RealmSkyStructuralProxy.Read();int flags=0,boxes=0;
    foreach(var e in c.entries){if(e.approved||e.hostBlockers==null||e.boxes==null||e.boxes.Length<1||e.boxes.Length>48)return;boxes+=e.boxes.Length;if(e.hostBlockers.Length>0)flags++;}
    if(c.entries.Length!=76||boxes!=1608||flags!=RealmSkyClosedQaPolicy.ReviewSites)return;
    data=d;ready=true;
    Debug.Log("CLOSED_TESTER assets permit verified; real-email allowlisted stage session required; no production approval.");
   }catch(Exception e){Debug.LogWarning("Closed QA permit rejected: "+e.GetType().Name);}
  }
#endif
 }
}
