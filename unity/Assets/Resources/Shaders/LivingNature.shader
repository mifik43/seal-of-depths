Shader "Seal of Depths/Living Nature" {
 Properties { _BaseColor("Tint",Color)=(1,1,1,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
 Pass {
 Name "LivingFoliage"
 Tags { "LightMode"="UniversalForward" }
 Cull Off ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;
 CBUFFER_END
 struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; half4 color:COLOR; };
 struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half4 color:COLOR; half fog:TEXCOORD2; };
 V Vert(A a) {
 V o;float3 w=TransformObjectToWorld(a.positionOS.xyz);
 float wind=sin(_Time.y*1.6+w.x*.37+w.z*.28)+.45*sin(_Time.y*2.7+w.z*.59);
 w.x+=wind*.08*a.uv.y*a.uv.y;w.z+=wind*.045*a.uv.y*a.uv.y;
 o.positionWS=w;o.positionCS=TransformWorldToHClip(w);o.normalWS=TransformObjectToWorldNormal(a.normalOS);
 o.color=a.color*_BaseColor;o.fog=ComputeFogFactor(o.positionCS.z);return o;
 }
 half4 Frag(V i):SV_Target {
 half3 n=normalize(i.normalWS);
 Light l=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
 half diffuse=.42h+.58h*abs(dot(n,l.direction));
 half3 illumination=SampleSH(half3(0,1,0))*.78h+l.color*diffuse*l.shadowAttenuation*.72h;
 return half4(MixFog(i.color.rgb*max(illumination,half3(.16,.18,.20)),i.fog),1);
 }
 ENDHLSL
 }
 }
 Fallback Off
}
