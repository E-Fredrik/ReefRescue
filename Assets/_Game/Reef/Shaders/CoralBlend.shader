Shader "Reef Rescue/Coral Blend"
{
    Properties
    {
        _BleachedMap("Bleached Map", 2D) = "white" {}
        _HealthyMap("Healthy Map", 2D) = "white" {}
        _Health("Health", Range(0, 1)) = 0
        _WaveOrigin("Wave Origin", Vector) = (0, 0, 0, 0)
        _WaveRadius("Wave Radius", Float) = 0
        _WaveSoftness("Wave Softness", Float) = 3
        _Smoothness("Smoothness", Range(0, 1)) = 0.2
        _HealthyTint("Healthy Tint", Color) = (1, 1, 1, 1)
        _HueShift("Hue Shift", Range(-0.5, 0.5)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            ZWrite On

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

            TEXTURE2D(_BleachedMap);
            SAMPLER(sampler_BleachedMap);
            TEXTURE2D(_HealthyMap);
            SAMPLER(sampler_HealthyMap);

            CBUFFER_START(UnityPerMaterial)
                float4 _BleachedMap_ST;
                float4 _HealthyMap_ST;
                float _Health;
                float4 _WaveOrigin;
                float _WaveRadius;
                float _WaveSoftness;
                float _Smoothness;
                half4 _HealthyTint;
                float _HueShift;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
            };

            half3 HueShiftAndBoost(half3 rgb, float hueShift, half3 tint)
            {
                const float3 k = float3(0.57735, 0.57735, 0.57735);
                float angle = hueShift * 6.2831853;
                float cosAngle = cos(angle);
                float3 shifted = rgb * cosAngle + cross(k, rgb) * sin(angle) + k * dot(k, rgb) * (1.0 - cosAngle);
                half lum = dot(shifted, half3(0.299, 0.587, 0.114));
                half3 vivid = lerp(half3(lum, lum, lum), max(shifted, 0.0), 1.18);
                return saturate(vivid * tint);
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = NormalizeNormalPerVertex(TransformObjectToWorldNormal(input.normalOS));
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = input.uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 p = input.positionWS;
                float3 n = NormalizeNormalPerPixel(input.normalWS);

                half3 bleached = SAMPLE_TEXTURE2D(_BleachedMap, sampler_BleachedMap, TRANSFORM_TEX(input.uv, _BleachedMap)).rgb;
                half3 healthyRaw = SAMPLE_TEXTURE2D(_HealthyMap, sampler_HealthyMap, TRANSFORM_TEX(input.uv, _HealthyMap)).rgb;
                half3 healthy = HueShiftAndBoost(healthyRaw, _HueShift, _HealthyTint.rgb);

                float softness = max(0.05, _WaveSoftness);
                float waveReveal = _WaveRadius > 0.001
                    ? 1.0 - smoothstep(_WaveRadius - softness, _WaveRadius + softness, distance(p.xz, _WaveOrigin.xz))
                    : 1.0;
                float blend = saturate(_Health * waveReveal);
                half3 albedo = lerp(bleached, healthy, blend);

                float4 shadowCoord = TransformWorldToShadowCoord(p);
                Light mainLight = GetMainLight(shadowCoord);
                half ndotl = saturate(dot(n, mainLight.direction));
                half3 viewDir = normalize(_WorldSpaceCameraPos - p);
                half3 halfVec = normalize(mainLight.direction + viewDir);
                half spec = pow(saturate(dot(n, halfVec)), lerp(8.0, 48.0, _Smoothness)) * _Smoothness * 0.35;
                half3 light = mainLight.color * (ndotl + spec) * mainLight.shadowAttenuation + SampleSH(n);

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
            Cull Back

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
            Cull Back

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
