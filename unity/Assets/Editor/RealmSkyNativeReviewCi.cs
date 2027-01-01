using System;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
namespace SealUnity.Editor {
 // Private native QA only: no player build, save, network, registration or deploy.
 public static class RealmSkyNativeReviewCi {
  const string Completion="Sky0596 native-review completed; architecture=76; routes=94; floor-rays=18800; arrivals=3; npc-bodies=22; wingwrap-binaries=22; activation=off";
  static void Require(bool pass,string detail){if(!pass)throw new InvalidOperationException("Sky0596 native review: "+detail);}
  static void CheckWingWrapBinary(string key){
   var asset=Resources.Load<TextAsset>(RealmSkyNpcR2.ResourceRoot+key+"_wingwrap");
   Require(asset,"missing native wing-wrap resource "+key);
   using(var stream=new MemoryStream(asset.bytes,false))using(var reader=new BinaryReader(stream)){
    uint magic=reader.ReadUInt32();int groups=reader.ReadByte(),stages=reader.ReadByte();
    Require(groups==8&&((magic==0x31505757&&stages==4)||(magic==0x32505757&&stages==5)),"wing-wrap header "+key);
    for(int g=0;g<groups;g++){
     int n=reader.ReadUInt16();Require(n>0&&n<=2500,"wing-wrap count "+key);
     for(int s=0;s<stages;s++)for(int i=0;i<n;i++){
      var v=new Vector3(reader.ReadSingle(),reader.ReadSingle(),reader.ReadSingle());
      Require(!float.IsNaN(v.x)&&!float.IsNaN(v.y)&&!float.IsNaN(v.z)&&!float.IsInfinity(v.x)&&!float.IsInfinity(v.y)&&!float.IsInfinity(v.z)&&v.magnitude<=3,"wing-wrap finite bounds "+key);
     }
    }
    Require(stream.Position==stream.Length,"wing-wrap complete "+key);
   }
  }
  static int CheckNpcResources(){
   // Invoke exact internal R2-native parser from Editor assembly WITHOUT enabling stage.
   var parse=typeof(RealmAuthoredHuman).GetMethod("TryGetR2ForQa",BindingFlags.Static|BindingFlags.NonPublic);
   Require(parse!=null,"R2 native parser");
   var palette=ScriptableObject.CreateInstance<DemoPalette>();
   palette.uniformBlue=Resources.Load<Material>("Sky0596/Materials/b_path");
   Require(palette.uniformBlue,"native B URP material");
   int count=0;
   try{
    foreach(var row in RealmSkyNpcR2.Rows){
     var args=new object[]{(RealmAuthoredHuman.Variant)row.Variant,palette,null};
     Require((bool)parse.Invoke(null,args),"native body/LOD/blink parser "+row.Id);
     var model=args[2] as RealmAuthoredHuman.Asset;
     Require(model!=null&&model.SourceRoot==RealmSkyNpcR2.ResourceRoot&&model.Lods.Length==3,"isolated R2 source "+row.Id);
     foreach(var lod in model.Lods)Require(lod.Mesh&&lod.Mesh.vertexCount>0&&lod.Triangles>0,"native nonempty mesh "+row.Id);
     CheckWingWrapBinary(row.Id);
     count++;
    }
   }finally{UnityEngine.Object.DestroyImmediate(palette);}
   Require(count==22,"all R2 NPC resource sets");
   return count;
  }
  [MenuItem("Seal of Depths/Private 0.59.6/Run native review (no player build)")]
  public static void Run(){
   string marker=Path.Combine(Directory.GetParent(Application.dataPath).FullName,"Builds","Sky0596-native-review",".native-scene.success");
   if(File.Exists(marker))File.Delete(marker);
   Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"stage must stay off");
   AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
   RealmSkyArchitectureImporter.BuildAll();
   RealmSkyCosmeticMaterials.Build();
   RealmSkyArchitectureSmoke.Run();
   RealmSkyIntegratedPhysicsReview.Run();
   Require(CheckNpcResources()==22,"R2 native resource tests");
   Require(!RealmSkyTravelRuntime.StageCompileEnabled&&!RealmSkyNpcR2.Active,"no activation after QA");
   Directory.CreateDirectory(Path.GetDirectoryName(marker));
   File.WriteAllText(marker,Completion+"\n");
   Debug.Log(Completion);
  }
 }
}
