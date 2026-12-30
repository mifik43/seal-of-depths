using System;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEditor;

namespace SealUnity
{
    public static class RealmCloudSmoke
    {
        public static void Verify()
        {
            var a=RealmCloudField.Build();var b=RealmCloudField.Build();if(a.Length!=110592||a.Length!=b.Length)throw new InvalidOperationException("Cloud texture budget");
            int soft=0,solid=0,empty=0,different=0,shadowed=0;
            for(int z=0;z<RealmCloudField.Depth;z++)for(int y=0;y<RealmCloudField.Height;y++)for(int x=0;x<RealmCloudField.Width;x++){
                int i=((z*RealmCloudField.Height+y)*RealmCloudField.Width+x)*4;
                for(int c=0;c<4;c++)if(a[i+c]!=b[i+c])throw new InvalidOperationException("Non-deterministic cloud volume");
                if(a[i+2]<20&&a[i+3]<20)throw new InvalidOperationException("Cloud light range");
                if(a[i]>100&&a[i+2]<110)shadowed++;
                for(int c=0;c<2;c++){
                    int d=a[i+c];if(d>0&&d<255)soft++;if(d==255)solid++;if(d==0)empty++;
                    if((x==0||x==RealmCloudField.Width-1||y==0||y==RealmCloudField.Height-1||z==0||z==RealmCloudField.Depth-1)&&d!=0)throw new InvalidOperationException("Hard box boundary");
                }
                if(Math.Abs(a[i]-a[i+1])>25)different++;
            }
            if(soft<3000||solid<1000||empty<10000||different<700||shadowed<500)throw new InvalidOperationException("Cloud shape is not varied soft density");
            var rng=new System.Random(3324);
            for(int q=0;q<3;q++)for(int f=0;f<1000;f++){
                float remain=RealmCloudField.Budget(q),used=0;
                for(int j=0;j<RealmCloudField.Count(q);j++){
                    float area=(float)rng.NextDouble();int n=RealmCloudField.Affordable(q,area,remain);
                    if(n!=0&&(n<6||n>RealmCloudField.Steps(q)))throw new InvalidOperationException("Invalid volume steps");
                    used+=n*area;remain-=n*area;
                }
                if(used>RealmCloudField.Budget(q)+.0001f)throw new InvalidOperationException("Cloud screen lookup budget exceeded");
            }
            if(RealmCloudField.Fade(76)!=1||RealmCloudField.Fade(106)!=0||RealmCloudField.Affordable(0,1,6)!=6)throw new InvalidOperationException("Cloud range / flight budget");
            var shader=Resources.Load<Shader>("Shaders/CumulusVolume");
            if(!shader||ShaderUtil.ShaderHasError(shader))throw new InvalidOperationException("Cumulus shader missing/compile error");
            var root=new GameObject("Cloud projection smoke");Mesh proxy=null;Texture3D density=null;Material material=null,again=null;
            try{
                var camera=root.AddComponent<Camera>();camera.nearClipPlane=.055f;camera.farClipPlane=150;camera.fieldOfView=73;camera.aspect=844f/390;
                var cloud=new GameObject("Proxy");cloud.transform.SetParent(root.transform,false);cloud.transform.position=new Vector3(0,0,45);
                proxy=RealmCloudVisual.Proxy();if(proxy.vertexCount!=8||proxy.triangles.Length!=36)throw new InvalidOperationException("Cloud proxy budget");
                float area=RealmCloudVisual.Coverage(camera,cloud.transform);
                if(area<=.005f||area>.3f)throw new InvalidOperationException("Cloud projected area");
                cloud.transform.position=new Vector3(0,0,-45);if(RealmCloudVisual.Coverage(camera,cloud.transform)!=0)throw new InvalidOperationException("Behind camera cloud was charged");
                cloud.transform.position=new Vector3(0,0,0);if(RealmCloudVisual.Coverage(camera,cloud.transform)!=1)throw new InvalidOperationException("Inside cloud budget");
                material=RealmCloudVisual.Create(ref density);
                if(material){
                    if(material.renderQueue!=3000||material.passCount!=1)throw new InvalidOperationException("Cloud transparent render order/pass budget");
                    if(!density||density.width!=48||density.height!=24||density.depth!=24||density.graphicsFormat!=GraphicsFormat.R8G8B8A8_UNorm||density.isReadable||density.mipmapCount!=1)throw new InvalidOperationException("Cloud GPU format/memory");
                    var first=density;again=RealmCloudVisual.Create(ref density);
                    if(density!=first||!again||material.GetTexture("_CloudDensity")!=density)throw new InvalidOperationException("Cloud texture not shared");
                }else if(density)throw new InvalidOperationException("Unsupported GPU allocated a volume");
            }finally{
                UnityEngine.Object.DestroyImmediate(root);if(proxy)UnityEngine.Object.DestroyImmediate(proxy);if(material)UnityEngine.Object.DestroyImmediate(material);if(again)UnityEngine.Object.DestroyImmediate(again);if(density)UnityEngine.Object.DestroyImmediate(density);
            }
            Debug.Log("Native cumulus smoke: two varied deterministic soft density volumes, conservative viewport and sample budgets, transparent shader import, 12-triangle proxy, supported GPU shared texture / fallback.");
        }
    }
}
