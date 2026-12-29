Shader "Seal of Depths/Flowing Water" {
 Properties { _BaseColor("Deep water",Color)=(0.055,0.28,0.32,1) }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
 Pass {
 Name "Water surface"
 Tags { "LightMode"="UniversalForward" }
 Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 CBUFFER_START(UnityPerMaterial)
 half4 _BaseColor;
 CBUFFER_END
 struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; };
 struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half fog:TEXCOORD1; };
 V Vert(A a) { V o;o.positionWS=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);o.fog=ComputeFogFactor(o.positionCS.z);return o; }
 half4 Frag(V i):SV_Target {
 float2 p=i.positionWS.xz;
 float t=_Time.y;float w=sin(p.x*7.7+p.y*5.2+t*1.8),q=sin(p.x*3.1-p.y*8.6-t*2.3);
 half3 n=normalize(half3(w*.055+q*.035,1,q*.08-w*.035));half3 view=GetWorldSpaceNormalizeViewDir(i.positionWS);
 Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
 half fresnel=pow(1-saturate(dot(n,view)),4);
 half spec=pow(saturate(dot(n,normalize(light.direction+view))),72)*light.shadowAttenuation;
 half waves=.5+.5*sin(p.x*5+p.y*6+t*1.5+w*.7);
 half3 c=lerp(_BaseColor.rgb*(.82+waves*.19),half3(.37,.60,.69),fresnel*.68)+light.color*spec*.92;
 return half4(MixFog(c,i.fog),1);
 }
 ENDHLSL
 }
 }
 Fallback Off
}
