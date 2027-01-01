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
    static void Main(string[] args)
    {
        var root=new GameObject("Campaign outfit host smoke");var p=new DemoPalette();
        if(args.Length==1&&args[0]=="--wing-generic-verify"){SkyRosterHostSmoke.VerifyGeneric(p);return;}
        if(args.Length==2&&args[0]=="--wing-generic-capture"){SkyRosterHostSmoke.ExportGeneric(p,args[1]);return;}
        if(args.Length==2&&args[0]=="--earth-roster"){EarthRosterHostSmoke.Verify(p,args[1]);return;}
        if(args.Length==2&&args[0]=="--sky-roster"){SkyRosterHostSmoke.Verify(p,args[1]);return;}
        if(args.Length==1&&args[0]=="--captured-fallback"){
            foreach(var variant in new[]{SealUnity.RealmAuthoredHuman.Variant.Smith,SealUnity.RealmAuthoredHuman.Variant.Guard}){
                var style=variant==SealUnity.RealmAuthoredHuman.Variant.Smith?RealmVisualAvatar.Style.Artisan:RealmVisualAvatar.Style.Veteran;int expected=variant==SealUnity.RealmAuthoredHuman.Variant.Smith?4836:4884;
                var missing=RealmVisualAvatar.Build(root.transform,p,true,style,variant);Check(!missing.UsesAuthoredHuman&&!missing.UsesCapturedWalk&&missing.BodyTriangleCount==expected,"missing authored asset retains full original armored fallback");
            }
            Console.WriteLine("Captured residents: both missing-file cases retain legacy armored geometry and motion.");return;
        }
        int[] triangles={4394,4704,4578,4884,4504,4810,4210,4836};
        int[] vertices={2731,2995,2958,3147,2894,3083,2578,3089};
        foreach(RealmVisualAvatar.Style style in Enum.GetValues(typeof(RealmVisualAvatar.Style)))foreach(bool armored in new[]{false,true}){
            int before=Material.Created;var a=RealmVisualAvatar.Build(root.transform,p,armored,style);var m=a.BodyRenderer.sharedMesh;
            int k=(int)style*2+(armored?1:0);
            Check(a.BodyTriangleCount==triangles[k]&&m.vertexCount==vertices[k],"exact compact outfit budget "+style+" "+armored);
            Check(a.BodyRenderer.bones.Length==18&&m.subMeshCount==9,"same skeleton and slots");
            Check(a.UsesNaturalMotion,"every legacy body uses exact sole-contact motion");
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
            RealmHumanMotionSmoke.Verify(a,campaign);
        }
        AuthoredHumanHostSmoke.Verify(p);
        AuthoredNpcMotionHostSmoke.Verify(p);
        NewResidentsHostSmoke.Verify(p);
        Console.WriteLine(RealmCapturedResidentMotionSmoke.Verify(p)+"; CPU Unity double only.");
        Console.WriteLine($"Campaign outfit: {checks} exact body/weight/style checks; all eight production cloth fixtures passed, campaign/workshop animated leg/garment intersection gates passed. CPU Unity double; native device unmeasured.");
    }
}
