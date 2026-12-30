using UnityEngine;
using UnityEngine.Experimental.Rendering;

namespace SealUnity
{
    // One small GPU density field shared by all five clouds; release it with
    // the atmosphere owner, not each area. Unsupported devices retain the
    // previous opaque cloud asset and do not allocate a 3D texture.
    public static class RealmCloudVisual
    {
        public static Material Create(ref Texture3D field)
        {
            var shader=Resources.Load<Shader>("Shaders/CumulusVolume");
            const GraphicsFormat format=GraphicsFormat.R8G8B8A8_UNorm;
            if(!SystemInfo.supports3DTextures||SystemInfo.maxTexture3DSize<RealmCloudField.Width||!shader||!shader.isSupported||
                !SystemInfo.IsFormatSupported(format,GraphicsFormatUsage.Sample)||!SystemInfo.IsFormatSupported(format,GraphicsFormatUsage.Linear))return null;
            if(!field){
                try{
                    field=new Texture3D(RealmCloudField.Width,RealmCloudField.Height,RealmCloudField.Depth,format,TextureCreationFlags.None)
                    {name="Original cumulus density field",wrapMode=TextureWrapMode.Clamp,filterMode=FilterMode.Bilinear};
                    field.SetPixelData(RealmCloudField.Build(),0);field.Apply(false,true);
                }catch(UnityException){
                    // Driver reports capabilities but rejects allocation:
                    // a cosmetic effect must never block entering the world.
                    if(field)UnityEngine.Object.Destroy(field);field=null;
                    return null;
                }
            }
            var m=new Material(shader){name="Soft volumetric cumulus"};m.SetTexture("_CloudDensity",field);
            m.SetFloat("_CloudSteps",RealmCloudField.Steps(RealmEnvironmentArt.Quality));return m;
        }
        public static Mesh Proxy()
        {
            float x=RealmCloudField.HalfX,y=RealmCloudField.HalfY,z=RealmCloudField.HalfZ;
            var m=new Mesh{name="Cloud bounding volume",vertices=new[]{new Vector3(-x,-y,-z),new Vector3(x,-y,-z),new Vector3(x,y,-z),new Vector3(-x,y,-z),new Vector3(-x,-y,z),new Vector3(x,-y,z),new Vector3(x,y,z),new Vector3(-x,y,z)},
                triangles=new[]{0,2,1,0,3,2,4,5,6,4,6,7,0,1,5,0,5,4,3,7,6,3,6,2,0,4,7,0,7,3,1,2,6,1,6,5}};
            m.RecalculateBounds();return m;
        }
        public static void Configure(Renderer renderer,MaterialPropertyBlock properties,int index,int steps,float fade)
        {
            properties.SetFloat("_CloudVariant",index%2);properties.SetFloat("_CloudSteps",steps);properties.SetFloat("_CloudFade",fade);
            renderer.SetPropertyBlock(properties);
        }
        // Bound the viewport rectangle of the actual transformed proxy. If
        // the eye clips the box, charge the full screen (conservative, also
        // safe when standing inside a cloud). No camera-depth/post pass.
        public static float Coverage(Camera camera,Transform proxy)
        {
            if(!camera)return 0;
            float minX=1,minY=1,maxX=0,maxY=0;bool forward=false,behind=false;
            for(int i=0;i<8;i++){
                var p=new Vector3((i&1)==0?-RealmCloudField.HalfX:RealmCloudField.HalfX,(i&2)==0?-RealmCloudField.HalfY:RealmCloudField.HalfY,(i&4)==0?-RealmCloudField.HalfZ:RealmCloudField.HalfZ);
                var v=camera.WorldToViewportPoint(proxy.TransformPoint(p));
                if(v.z<=camera.nearClipPlane){behind=true;continue;}
                forward=true;minX=Mathf.Min(minX,v.x);minY=Mathf.Min(minY,v.y);maxX=Mathf.Max(maxX,v.x);maxY=Mathf.Max(maxY,v.y);
            }
            if(!forward)return 0;if(behind)return 1;
            const float pad=.002f;
            return Mathf.Max(0,Mathf.Clamp01(maxX+pad)-Mathf.Clamp01(minX-pad))*Mathf.Max(0,Mathf.Clamp01(maxY+pad)-Mathf.Clamp01(minY-pad));
        }
    }
}
