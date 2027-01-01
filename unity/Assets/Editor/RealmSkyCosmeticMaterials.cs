using System.IO;
using UnityEditor;
using UnityEngine;
namespace SealUnity.Editor {
 public static class RealmSkyCosmeticMaterials {
  [MenuItem("Seal of Depths/Private 0.59.6/Build B cosmetic shared materials")]
  public static void Build(){
   const string dir="Assets/Resources/Sky0596/Materials";Directory.CreateDirectory(dir);AssetDatabase.Refresh();
   var shader=Shader.Find("Universal Render Pipeline/Lit");if(!shader)throw new System.InvalidOperationException("URP Lit missing");
   void Make(string key,Color color,float smooth,bool emission=false){var p=dir+"/"+key+".mat";var mat=AssetDatabase.LoadAssetAtPath<Material>(p);if(!mat){mat=new Material(shader){name=key};AssetDatabase.CreateAsset(mat,p);}mat.enableInstancing=true;mat.SetColor("_BaseColor",color);mat.SetFloat("_Smoothness",smooth);if(emission){mat.SetColor("_EmissionColor",color*.2f);mat.EnableKeyword("_EMISSION");}EditorUtility.SetDirty(mat);}
   Make("b_rock_dark",new Color(.25f,.31f,.38f),.15f);Make("b_rock_light",new Color(.37f,.43f,.50f),.15f);Make("b_moss",new Color(.28f,.43f,.18f),.12f);Make("b_path",new Color(.64f,.57f,.45f),.12f);Make("b_wood",new Color(.34f,.18f,.09f),.22f);Make("b_paper",new Color(.95f,.68f,.26f),.45f,true);Make("b_blossom",new Color(.90f,.58f,.72f),.16f);Make("b_leaf",new Color(.22f,.43f,.18f),.12f);
   AssetDatabase.SaveAssets();AssetDatabase.Refresh();
  }
 }
}
