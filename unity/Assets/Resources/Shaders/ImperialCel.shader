Shader "Seal of Depths/Imperial Cel"
{
    Properties
    {
        _BaseColor("Base colour", Color) = (1,1,1,1)
        _BaseMap("Base map", 2D) = "white" {}
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.5
        _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ImperialForward"
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            ZWrite On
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
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half _Cutoff;
                float _Cull;
            CBUFFER_END
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half fog : TEXCOORD3;
                half3 vertexLighting : TEXCOORD4;
            };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                VertexPositionInputs pos = GetVertexPositionInputs(v.positionOS.xyz);
                o.positionCS = pos.positionCS;
                o.positionWS = pos.positionWS;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
                o.fog = ComputeFogFactor(pos.positionCS.z);
                o.vertexLighting = VertexLighting(pos.positionWS, o.normalWS);
                return o;
            }
            half3 PaintedLight(Light light, half3 normal)
            {
                half ndl = dot(normal, light.direction);
                // Two softened value bands, instead of hard black outlines or
                // expensive screen-space post effects on phone GPUs.
                half shape = 0.32h + 0.40h * smoothstep(-0.15h, 0.24h, ndl)
                                    + 0.28h * smoothstep(0.55h, 0.78h, ndl);
                return shape * light.color * light.distanceAttenuation * light.shadowAttenuation;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 n = normalize(i.normalWS);
                half3 baseColor = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb * _BaseColor.rgb;
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light main = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 light = SampleSH(n) * 0.9h + PaintedLight(main, n) * 0.76h;
                #if defined(_ADDITIONAL_LIGHTS)
                    uint count = GetAdditionalLightsCount();
                    for(uint j = 0u; j < count; ++j)
                        light += PaintedLight(GetAdditionalLight(j, i.positionWS), n) * 0.68h;
                #elif defined(_ADDITIONAL_LIGHTS_VERTEX)
                    light += i.vertexLighting * 0.68h;
                #endif
                half rim = smoothstep(0.60h, 0.94h, 1.0h - saturate(dot(n,view)));
                half3 color = baseColor * max(light, half3(0.09h,0.10h,0.14h));
                color += rim * baseColor * half3(0.15h,0.22h,0.30h);
                return half4(MixFog(color, i.fog), 1.0h);
            }
            ENDHLSL
        }
        // Unity's standard opaque passes retain real cast shadows and depth.
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
    Fallback "Universal Render Pipeline/Lit"
}
