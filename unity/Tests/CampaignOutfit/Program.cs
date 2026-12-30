// Run the actual production Draft, pose code and native cloth smoke through
// a CPU Unity-double. Native Editor runs the same gate on BakeMesh in CI;
// this is not a GPU/device frame-rate or Unity physics test.
using System;
using SealUnity;
using SealUnity.Editor;
using UnityEngine;
class Program
{
    static int checks;
    static void Check(bool ok,string label){if(!ok)throw new InvalidOperationException(label);checks++;}
    static void Main()
    {
        var root=new GameObject("Campaign outfit host smoke");var p=new DemoPalette();
        int[] triangles={4394,4704,4578,4884,4504,4810,4210,4836};
        int[] vertices={2731,2995,2958,3147,2894,3083,2578,3089};
        foreach(RealmVisualAvatar.Style style in Enum.GetValues(typeof(RealmVisualAvatar.Style)))foreach(bool armored in new[]{false,true}){
            int before=Material.Created;var a=RealmVisualAvatar.Build(root.transform,p,armored,style);var m=a.BodyRenderer.sharedMesh;
            int k=(int)style*2+(armored?1:0);
            Check(a.BodyTriangleCount==triangles[k]&&m.vertexCount==vertices[k],"exact compact outfit budget "+style+" "+armored);
            Check(a.BodyRenderer.bones.Length==18&&m.subMeshCount==9,"same skeleton and slots");
            foreach(var w in m.boneWeights)Check(Mathf.Abs(w.weight0+w.weight1+w.weight2+w.weight3-1)<.0001f,"normalized actual bone weights");
            bool campaign=k==0,workshop=k==6;
            if(campaign){
                // Five campaign materials plus cached portrait skin only;
                // no temporary old-material array is created and discarded.
                Check(Material.Created-before==6,"no orphan campaign material copies");
                int allocated=Material.Created;var again=RealmVisualAvatar.Build(root.transform,p,false,style);
                Check(Material.Created==allocated&&ReferenceEquals(a.BodyRenderer.sharedMaterials[0],again.BodyRenderer.sharedMaterials[0]),"identical resident reuses cached material instances");
            }
            Check((a.BodyRenderer.sharedMaterials[0].name=="Imperial campaign embroidery")==campaign,"only selected campaign outfit");
            Check((a.BodyRenderer.sharedMaterials[0].name=="Workshop stitched leather")==workshop,"only selected workshop outfit");
            if(workshop){
                Check(Material.Created-before==7,"six workwear copies plus cached portrait skin only");
                int allocated=Material.Created;var again=RealmVisualAvatar.Build(root.transform,p,false,style);
                Check(Material.Created==allocated&&ReferenceEquals(a.BodyRenderer.sharedMaterials[0],again.BodyRenderer.sharedMaterials[0]),"identical artisan reuses cached material instances");
            }
            RealmClothSmoke.Verify(a); // existing seam, weights and native intersection checks
            if(campaign)RealmHumanMotionSmoke.Verify(a);
        }
        AuthoredHumanHostSmoke.Verify(p);
        AuthoredNpcMotionHostSmoke.Verify(p);
        Console.WriteLine($"Campaign outfit: {checks} exact body/weight/style checks; all eight production cloth fixtures passed, campaign/workshop animated leg/garment intersection gates passed. CPU Unity double; native device unmeasured.");
    }
}
