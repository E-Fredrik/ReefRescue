Shader "Reef Rescue/Seabed Blend"
{
    Properties
    {
        _Sand("Sand", Color) = (0.933, 0.827, 0.631, 1)
        _SandShadow("Sand Shadow", Color) = (0.871, 0.741, 0.525, 1)
        _Rock("Rock", Color) = (0.49, 0.545, 0.6, 1)
        _RockDark("Rock Dark", Color) = (0.38, 0.44, 0.5, 1)
        _RippleScale("Ripple Scale", Float) = 0.55
        _BandStrength("Band Strength", Range(0, 1)) = 0.55
        _RockSlope("Rock Starts At Slope", Range(0, 1)) = 0.55
        _RockSoftness("Rock Softness", Range(0.01, 0.5)) = 0.18
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Sand;
                half4 _SandShadow;
                half4 _Rock;
                half4 _RockDark;
                float _RippleScale;
                float _BandStrength;
                float _RockSlope;
                float _RockSoftness;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            float Hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), u.x), lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), u.x), u.y);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float3 n = normalize(input.normalWS);
                float drift = sin(p.z * 0.13) * 2.8 + sin(p.z * 0.057) * 1.4;
                float channelEdge = abs(p.x - drift);
                float bank = smoothstep(2.8, 11.0, channelEdge + (Noise(p.xz * 0.17) - 0.5) * 4.0);
                float warp = Noise(p.xz * 0.16) * 4.5 + Noise(p.xz * 0.43) * 1.4;
                float bands = sin((p.x * 0.27 + p.z - drift * 0.65) * _RippleScale * 5.0 + warp);
                float ripple = smoothstep(0.02, 0.95, bands) * _BandStrength;
                float grain = Noise(p.xz * 1.7);
                half3 sand = lerp(_Sand.rgb, _SandShadow.rgb, saturate(ripple * 0.78 + bank * 0.39 + (grain - 0.5) * 0.14));

                float rockNoise = Noise(p.xz * 0.21 + p.y * 0.3);
                half3 rock = lerp(_RockDark.rgb, _Rock.rgb, rockNoise);
                float steep = 1.0 - saturate(n.y);
                float rockMask = smoothstep(_RockSlope - _RockSoftness, _RockSlope + _RockSoftness, steep + (rockNoise - 0.5) * 0.25);
                float patches = smoothstep(0.27, 0.67, rockNoise) * bank * 0.36;
                half3 albedo = lerp(sand, rock, max(rockMask, patches));

                float4 shadowCoord = TransformWorldToShadowCoord(p);
                Light mainLight = GetMainLight(shadowCoord);
                half ndotl = saturate(dot(n, mainLight.direction));
                half3 light = mainLight.color * ndotl * mainLight.shadowAttenuation + SampleSH(n);
            #if defined(_ADDITIONAL_LIGHTS) || defined(_ADDITIONAL_LIGHTS_VERTEX)
                InputData inputData = (InputData)0;
                inputData.positionWS = p;
                inputData.normalWS = n;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
            #if USE_CLUSTER_LIGHT_LOOP
                UNITY_LOOP for (uint lightIndex = 0; lightIndex < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); lightIndex++)
                {
                    Light extra = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
                    light += extra.color * saturate(dot(n, extra.direction)) * extra.distanceAttenuation * extra.shadowAttenuation;
                }
            #endif
                LIGHT_LOOP_BEGIN(lightCount)
                    Light extra = GetAdditionalLight(lightIndex, p, half4(1, 1, 1, 1));
                    light += extra.color * saturate(dot(n, extra.direction)) * extra.distanceAttenuation * extra.shadowAttenuation;
                LIGHT_LOOP_END
            #endif
                half3 lit = albedo * light;
                float eyeDepth = -TransformWorldToView(p).z;
                lit = MixFog(lit, ComputeFogFactorZ0ToFar(eyeDepth));
                return half4(lit, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 ShadowVertex(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 ShadowFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVertex
            #pragma fragment DepthFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 DepthVertex(float4 positionOS : POSITION) : SV_POSITION
            {
                return TransformObjectToHClip(positionOS.xyz);
            }

            half4 DepthFragment() : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            Cull Back

            HLSLPROGRAM
            #pragma vertex DepthNormalsVertex
            #pragma fragment DepthNormalsFragment
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/RealtimeLights.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 normalWS : TEXCOORD0;
            };

            Varyings DepthNormalsVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.normalWS = NormalizeNormalPerVertex(TransformObjectToWorldNormal(input.normalOS));
                return output;
            }

            void DepthNormalsFragment(Varyings input, out half4 outNormalWS : SV_Target0)
            {
                float3 normalWS = NormalizeNormalPerPixel(input.normalWS);
            #if defined(_GBUFFER_NORMALS_OCT)
                float2 octNormalWS = PackNormalOctQuadEncode(normalWS);
                float2 remappedOctNormalWS = saturate(octNormalWS * 0.5 + 0.5);
                half3 packedNormalWS = PackFloat2To888(remappedOctNormalWS);
                outNormalWS = half4(packedNormalWS, 0.0);
            #else
                outNormalWS = half4(normalWS, 0.0);
            #endif
            }
            ENDHLSL
        }
    }
}
