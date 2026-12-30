Shader "Seal of Depths/Cumulus Volume"
{
    Properties
    {
        _CloudDensity("Two-channel cloud density",3D)="" {}
        _CloudSteps("Bounded ray samples",Float)=9
        _CloudVariant("Density channel",Range(0,1))=0
        _CloudFade("Distance fade",Range(0,1))=1
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "Cumulus scattering"
            Tags { "LightMode"="UniversalForward" }
            Blend One OneMinusSrcAlpha
            Cull Off ZWrite Off ZTest LEqual
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _CloudSteps;
                half _CloudVariant;
                half _CloudFade;
            CBUFFER_END
            TEXTURE3D(_CloudDensity); SAMPLER(sampler_CloudDensity);
            static const float3 HalfSize=float3(9.0,4.1,4.5);
            struct A { float4 positionOS:POSITION; };
            struct V { float4 positionCS:SV_POSITION; float3 proxy:TEXCOORD0; half fog:TEXCOORD1; };
            V Vert(A a){
                V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);
                o.proxy=a.positionOS.xyz/HalfSize;o.fog=ComputeFogFactor(o.positionCS.z);return o;
            }
            half4 Frag(V i,FRONT_FACE_TYPE facing : FRONT_FACE_SEMANTIC):SV_Target
            {
                if(_CloudFade<.004h)discard;
                float3 cam=TransformWorldToObject(GetCameraPositionWS())/HalfSize;
                float3 delta=i.proxy-cam;
                float3 ray=normalize(delta);
                bool inside=all(abs(cam)<=1.025);
                bool front=IS_FRONT_VFACE(facing,true,false);
                // One proxy face per ray: entry from outside, exit from within.
                // No double-density rendering and no opaque shadow/depth pass.
                if((inside&&front)||(!inside&&!front))discard;
                float3 safeDir=(step(0,ray)*2-1)*max(abs(ray),1e-5);
                float3 ta=(-1-cam)/safeDir,tb=(1-cam)/safeDir;
                float3 lo=min(ta,tb),hi=max(ta,tb);
                float entry=max(max(lo.x,lo.y),max(lo.z,0));
                float leave=min(hi.x,min(hi.y,hi.z));
                if(leave<=entry)discard;
                int steps=clamp((int)_CloudSteps,6,12);
                float dt=(leave-entry)/steps;
                // Local dimensions give a comparable optical depth at any
                // view angle. The moving world transform varies silhouette,
                // without relying on fixed-depth planar sprites.
                float extinction=length(ray*HalfSize)*dt*.59;
                Light light=GetMainLight();
                half sunLevel=saturate(max(light.color.r,max(light.color.g,light.color.b)));
                half3 ambient=SampleSH(half3(0,1,0));
                half3 sunTint=lerp(half3(.60h,.70h,.88h),max(light.color,half3(.48h,.52h,.60h)),sunLevel*.65h);
                half3 sum=0;half opacity=0;
                [loop] for(int k=0;k<12;k++){
                    if(k>=steps||opacity>.985h)break;
                    float3 p=cam+ray*(entry+(k+.5)*dt);
                    half4 data=SAMPLE_TEXTURE3D_LOD(_CloudDensity,sampler_CloudDensity,p*.5+.5,0);
                    half d=lerp(data.r,data.g,_CloudVariant);
                    half lit=lerp(data.b,data.a,_CloudVariant);
                    half a=1-exp2(-d*extinction*1.442695);
                    half upper=smoothstep(-.54h,.58h,(half)p.y);
                    half side=saturate((half)(p.z*.2-p.x*.11+.62));
                    half glow=saturate(lit*.66h+upper*.21h+side*.10h+(1-d)*.03h);
                    half3 baseTone=lerp(half3(.29h,.42h,.59h),half3(.98h,.99h,1.0h),glow);
                    half3 color=baseTone*(.22h+.65h*sunLevel)+baseTone*ambient*.32h+sunTint*glow*.14h;
                    half weight=(1-opacity)*a;sum+=color*weight;opacity+=weight;
                }
                if(opacity<.004h)discard;
                half alpha=opacity*_CloudFade;
                return half4(MixFog(sum/max(opacity,.004h),i.fog)*alpha,alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
