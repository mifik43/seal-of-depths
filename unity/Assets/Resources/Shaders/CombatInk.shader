Shader "Seal of Depths/Combat Ink"
{
 Properties { _Tint("Ink colour", Color) = (1,0.65,0.2,1) }
 SubShader {
  Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+15" }
  Pass {
   Name "CombatInk"
   Tags { "LightMode"="UniversalForward" }
   Blend SrcAlpha One
   Cull Off ZWrite Off ZTest LEqual
   HLSLPROGRAM
   #pragma target 2.0
   #pragma vertex Vert
   #pragma fragment Frag
   #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
   CBUFFER_START(UnityPerMaterial)
   half4 _Tint;
   CBUFFER_END
   struct A { float4 positionOS:POSITION; half4 color:COLOR; };
   struct V { float4 positionCS:SV_POSITION; half4 color:COLOR; };
   V Vert(A a) { V o;o.positionCS=TransformObjectToHClip(a.positionOS.xyz);o.color=a.color;return o; }
   half4 Frag(V i):SV_Target { return half4(lerp(_Tint.rgb,half3(1,1,1),i.color.r*.48),saturate(_Tint.a*i.color.a)); }
   ENDHLSL
  }
 }
 Fallback Off
}
