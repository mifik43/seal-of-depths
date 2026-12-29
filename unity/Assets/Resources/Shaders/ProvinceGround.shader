Shader "Seal of Depths/Province Ground" {
 Properties {
 [HideInInspector] _BaseMap("Shadow surface",2D)="white" {} [HideInInspector] _BaseColor("Shadow tint",Color)=(1,1,1,1) [HideInInspector] _Cutoff("Cutoff",Range(0,1))=.5 [HideInInspector] _Cull("Cull",Float)=2
 _GrassMap("Meadow albedo",2D)="white" {} _SoilMap("Earth albedo",2D)="white" {}
 _GrassNormal("Meadow normals",2D)="bump" {} _SoilNormal("Earth normals",2D)="bump" {}
 _GrassTint("Meadow tint",Color)=(1,1,1,1) _SoilTint("Soil tint",Color)=(1,1,1,1)
 }
 SubShader {
 Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
 Pass {
 Name "ProvinceForward" Tags { "LightMode"="UniversalForward" }
 Cull Back ZWrite On
 HLSLPROGRAM
 #pragma target 3.0
 #pragma vertex Vert
 #pragma fragment Frag
 #pragma multi_compile_fog
 #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
 #pragma multi_compile_fragment _ _SHADOWS_SOFT
 #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
 #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
 TEXTURE2D(_GrassMap); SAMPLER(sampler_GrassMap); TEXTURE2D(_SoilMap); SAMPLER(sampler_SoilMap);
 TEXTURE2D(_GrassNormal); SAMPLER(sampler_GrassNormal); TEXTURE2D(_SoilNormal); SAMPLER(sampler_SoilNormal);
 CBUFFER_START(UnityPerMaterial)
 half4 _GrassTint; half4 _SoilTint;
 CBUFFER_END
 struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; };
 struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; half fog:TEXCOORD2; half3 extra:TEXCOORD3; };
 V Vert(A a){V o;VertexPositionInputs p=GetVertexPositionInputs(a.positionOS.xyz);o.positionWS=p.positionWS;o.positionCS=p.positionCS;o.normalWS=TransformObjectToWorldNormal(a.normalOS);o.fog=ComputeFogFactor(o.positionCS.z);o.extra=VertexLighting(o.positionWS,o.normalWS);return o;}
 half4 Frag(V i):SV_Target {
 half3 n=normalize(i.normalWS);float2 world=i.positionWS.xz;
 // Seamless world-space UV and large-scale chromatic variation suppress
 // repetitious square tiles. Dirt appears naturally on slopes/road shoulder.
 float macro=sin(world.x*.079+cos(world.y*.12))*cos(world.y*.083-world.x*.041);
 float detail=sin(world.x*.39+world.y*.31)*sin(world.y*.43-world.x*.27);
 half slope=1-saturate(n.y);half edge=1-smoothstep(3.2,9.0,abs(world.y));
 half soil=saturate(slope*2.7h+edge*.72h+smoothstep(.20,.87,macro*.67+detail*.33)*.58h);
 float2 uv=world*.31;float2 uvSoil=world*.43+float2(.37,.19);
 half3 grass=SAMPLE_TEXTURE2D(_GrassMap,sampler_GrassMap,uv).rgb*_GrassTint.rgb;
 half3 dirt=SAMPLE_TEXTURE2D(_SoilMap,sampler_SoilMap,uvSoil).rgb*_SoilTint.rgb;
 half3 col=lerp(grass,dirt,soil)*(1+.115h*macro+.045h*detail);
 half3 g=UnpackNormal(SAMPLE_TEXTURE2D(_GrassNormal,sampler_GrassNormal,uv));
 half3 d=UnpackNormal(SAMPLE_TEXTURE2D(_SoilNormal,sampler_SoilNormal,uvSoil));half3 bump=normalize(lerp(g,d,soil));
 half3 t=normalize(half3(1,0,0)-n*n.x);half3 b=normalize(cross(t,n));n=normalize(n+b*bump.y*.54h+t*bump.x*.54h);
 Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));half diffuse=saturate(dot(n,sun.direction));
 half3 light=SampleSH(n)+sun.color*(.18h+.82h*diffuse)*sun.shadowAttenuation;
 #if defined(_ADDITIONAL_LIGHTS)
 uint count=GetAdditionalLightsCount();for(uint j=0u;j<count;j++){Light l=GetAdditionalLight(j,i.positionWS);light+=l.color*saturate(dot(l.direction,n))*l.distanceAttenuation*l.shadowAttenuation;}
 #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
 light+=i.extra;
 #endif
 return half4(MixFog(col*max(light,half3(.11,.12,.15)),i.fog),1);
 }
 ENDHLSL
 }
 UsePass "Universal Render Pipeline/Lit/ShadowCaster"
 UsePass "Universal Render Pipeline/Lit/DepthOnly"
 }
 Fallback "Universal Render Pipeline/Lit"
}
