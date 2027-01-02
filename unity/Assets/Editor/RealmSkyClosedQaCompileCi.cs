using System;
using System.IO;
using System.Linq;
using System.Text;
using System.Security.Cryptography;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Player;
using UnityEngine;
namespace SealUnity.Editor {
 public static class RealmSkyClosedQaCompileCi {
  [Serializable] sealed class Evidence {
   public string schema="sky0596-closed-tester-script-compile-v1",assemblySha256,assemblyName;
   public int assemblyCount,conditionalMethods,policyChecks;
   public bool actualAndroidScriptCompile,editorStageOff,permitAbsent,apkCreated,activation,productionEligible;
  }
  static void Require(bool v,string message){if(!v)throw new InvalidOperationException("Closed tester compile-only: "+message);}
  static bool StageOff()=>!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active&&!RealmSkyClosedQaPermit.ActiveBuild&&!RealmSkyClosedQaPermit.Ready&&
   !Resources.Load<TextAsset>(RealmSkyClosedQaPolicy.PermitPath)&&!Resources.Load<TextAsset>("Sky0596/closed-qa-native-permit")&&!Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt");
  static void VerifyNoApk(string root){Require(!Directory.GetFiles(Path.Combine(root,"Builds"),"*.apk",SearchOption.AllDirectories).Any(),"APK must be absent");}
  static int PolicyChecks(){
   int n=0;void Check(bool valid,string name){Require(valid,"pure real-stage policy "+name);n++;}
   // Syntax-only strings, never used for a connection, permit or build.
   Check(RealmSkyClosedQaPolicy.OriginValid("https://unit-stage.unconfigured"),"canonical public DNS form");
   foreach(string invalid in new[]{"https://coop.sssmall75.ru","https://sssmall75.ru","https://www.sssmall75.ru","https://anything.coop.sssmall75.ru","http://unit-stage.unconfigured","https://127.0.0.1","https://unit-stage.invalid","https://unit-stage.test","https://unit-stage.example.net","https://user@unit-stage.unconfigured","https://unit-stage.unconfigured/","https://unit-stage.unconfigured:8443","https://unit-stage.unconfigured?query=1"})
    Check(!RealmSkyClosedQaPolicy.OriginValid(invalid),"denied origin form");
   Check(RealmSkyClosedQaPolicy.RealEmail("unit@stage.unconfigured"),"email syntax only");
   foreach(string invalid in new[]{"unit@stage.invalid","unit@stage.test","unit@example.com","unit@.unconfigured","unit@stage..unconfigured","unit@@stage.unconfigured"})
    Check(!RealmSkyClosedQaPolicy.RealEmail(invalid),"denied email form");
   return n;
  }
  public static void Run(){
   Require(Application.isBatchMode&&EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android&&StageOff(),"stage-off Android editor, no permit/receipt");
   var persistent=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
   Require(!persistent.Any(x=>RealmSkyClosedQaBuild.PlayerDefines.Contains(x)||x=="SEAL_SKY_0596_GAMEPLAY_RECEIPT"),"no persistent QA/stage/receipt defines");
   string root=Directory.GetParent(Application.dataPath).FullName;
   Require(!File.Exists(Path.Combine(root,"Assets","csc.rsp")),"no global response-file defines");
   string evidence=Path.Combine(root,"Builds","ClosedTester-script-check"),output=Path.Combine(root,"Library","ClosedTester-script-only");
   Require(!Directory.Exists(output),"fresh isolated Library script-only compiler output");
   Require(!File.Exists(Path.Combine(evidence,"script-compile-report.json")),"fresh exact evidence marker (runner may create its output directory/logs)");
   Directory.CreateDirectory(evidence);VerifyNoApk(root);int policyChecks=PolicyChecks();
   try {
    Directory.CreateDirectory(output);
    var settings=new ScriptCompilationSettings{target=BuildTarget.Android,group=BuildTargetGroup.Android,extraScriptingDefines=RealmSkyClosedQaBuild.PlayerDefines};
    var result=PlayerBuildInterface.CompilePlayerScripts(settings,output);
    Require(result.assemblies!=null&&result.assemblies.Count>0,"actual player compiler output");
    const string runtime="SealUnity.Runtime.dll"; // exact project runtime asmdef and actual Bee player output
    Require(result.assemblies.Count(x=>Path.GetFileName(x)==runtime)==1,"actual compiler result contains exact runtime assembly once");
    string[] dll=Directory.GetFiles(output,runtime,SearchOption.AllDirectories);
    Require(dll.Length==1&&new FileInfo(dll[0]).Length>1024,"actual player SealUnity.Runtime");
    byte[] raw=File.ReadAllBytes(dll[0]);string strings=Encoding.UTF8.GetString(raw);
    string[] methods={"TryResumeClosedQaCheckpoint","TryRegisterClosedQaResume","BuildClosedQaCity","TryActivateClosedQa","RequireRealStageConnection"};
    foreach(string method in methods)Require(strings.Contains("\0"+method+"\0"),"actual QA conditional method "+method);
    Require(StageOff(),"editor still stage off and no QA permit");VerifyNoApk(root);
    string sha;using(var h=SHA256.Create())sha=BitConverter.ToString(h.ComputeHash(raw)).Replace("-","").ToLowerInvariant();
    var report=new Evidence{assemblySha256=sha,assemblyName=runtime,assemblyCount=result.assemblies.Count,conditionalMethods=methods.Length,policyChecks=policyChecks,actualAndroidScriptCompile=true,editorStageOff=true,permitAbsent=true,apkCreated=false,activation=false,productionEligible=false};
    File.WriteAllText(Path.Combine(evidence,"script-compile-report.json"),JsonUtility.ToJson(report,true));
    Debug.Log("Closed tester actual Android scripts compiled; stage off; no permit, APK, endpoint, activation or release.");
   }finally{if(Directory.Exists(output))Directory.Delete(output,true);}
  }
 }
}
