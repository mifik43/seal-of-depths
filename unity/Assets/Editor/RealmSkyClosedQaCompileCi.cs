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
   public string schema="sky0596-closed-qa-script-compile-v1",assemblySha256,assemblyName;
   public int assemblyCount,conditionalMethods;
   public bool actualAndroidScriptCompile,editorStageOff,permitAbsent,apkCreated,activation,productionEligible;
  }
  static void Require(bool v,string message){if(!v)throw new InvalidOperationException("Closed QA compile-only: "+message);}
  static bool StageOff()=>!Application.isPlaying&&!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active&&!RealmSkyClosedQaPermit.ActiveBuild&&!RealmSkyClosedQaPermit.Ready&&
   !Resources.Load<TextAsset>(RealmSkyClosedQaPolicy.PermitPath)&&!Resources.Load<TextAsset>("Sky0596/gameplay-native-receipt");
  static void VerifyNoApk(string root){Require(!Directory.GetFiles(Path.Combine(root,"Builds"),"*.apk",SearchOption.AllDirectories).Any(),"APK must be absent");}
  public static void Run(){
   Require(Application.isBatchMode&&EditorUserBuildSettings.activeBuildTarget==BuildTarget.Android&&StageOff(),"stage-off Android editor, no permit/receipt");
   var persistent=PlayerSettings.GetScriptingDefineSymbols(NamedBuildTarget.Android).Split(';');
   Require(!persistent.Any(x=>RealmSkyClosedQaBuild.PlayerDefines.Contains(x)||x=="SEAL_SKY_0596_GAMEPLAY_RECEIPT"),"no persistent QA/stage/receipt defines");
   string root=Directory.GetParent(Application.dataPath).FullName;
   Require(!File.Exists(Path.Combine(root,"Assets","csc.rsp")),"no global response-file defines");
   string evidence=Path.Combine(root,"Builds","ClosedQA-script-check"),output=Path.Combine(root,"Library","ClosedQA-script-only");
   Require(!Directory.Exists(output),"fresh isolated Library script-only compiler output");
   Require(!File.Exists(Path.Combine(evidence,"script-compile-report.json")),"fresh exact evidence marker (runner may create its output directory/logs)");
   Directory.CreateDirectory(evidence);VerifyNoApk(root);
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
    string[] methods={"TryResumeClosedQaCheckpoint","TryRegisterClosedQaResume","BuildClosedQaCity","TryActivateClosedQa"};
    foreach(string method in methods)Require(strings.Contains("\0"+method+"\0"),"actual QA conditional method "+method);
    Require(StageOff(),"editor still stage off and no QA permit");VerifyNoApk(root);
    string sha;using(var h=SHA256.Create())sha=BitConverter.ToString(h.ComputeHash(raw)).Replace("-","").ToLowerInvariant();
    var report=new Evidence{assemblySha256=sha,assemblyName=runtime,assemblyCount=result.assemblies.Count,conditionalMethods=methods.Length,actualAndroidScriptCompile=true,editorStageOff=true,permitAbsent=true,apkCreated=false,activation=false,productionEligible=false};
    File.WriteAllText(Path.Combine(evidence,"script-compile-report.json"),JsonUtility.ToJson(report,true));
    Debug.Log("Closed QA actual Android scripts compiled; stage off; no permit, APK, endpoint, activation or release.");
   }finally{if(Directory.Exists(output))Directory.Delete(output,true);}
  }
 }
}
