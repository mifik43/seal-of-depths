Shader "Seal of Depths/Seafloor Caustics" {
 SubShader {
 Tags { "RenderType"="Transparent" "Queue"="Transparent-5" "RenderPipeline"="UniversalPipeline" }
 Pass {
 Name "Animated water caustics"
 Tags { "LightMode"="UniversalForward" }
 ZWrite Off ZTest LEqual Cull Back Blend SrcAlpha One
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_fog
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 struct A {float4 positionOS:POSITION;};
 struct V {float4 positionCS:SV_POSITION;float3 world:TEXCOORD0;half fog:TEXCOORD1;};
 V Vert(A a){V o;o.world=TransformObjectToWorld(a.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.positionCS.z);return o;}
 half4 Frag(V i):SV_Target{
 float2 p=i.world.xz*.78;float t=_Time.y*.52;
 float s=sin(p.x*3.1+sin(p.y*4.3+t))+sin(p.y*3.9+cos(p.x*4.8-t*.8));
 float q=sin(p.x*4.9-p.y*2.7+t*.74)+cos(p.x*2.6+p.y*5.2-t);
 half edge=pow(saturate(1-abs(s*.53+q*.40)),11);
 half dim=ComputeFogIntensity(i.fog);
 return half4(.25,.68,.78,edge*.14*dim);
 }
 ENDHLSL
 }
 }
 Fallback Off
}
