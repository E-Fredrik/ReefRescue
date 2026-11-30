Shader "Reef Rescue/Coastal Mountain"
{
    Properties
    {
        _SandColor("Shore Sand Color", Color) = (0.90, 0.83, 0.64, 1)
        _RockLight("Rock Light Color", Color) = (0.45, 0.51, 0.54, 1)
        _RockDark("Rock Dark Color", Color) = (0.30, 0.37, 0.41, 1)
        _GrassColor("Grass Color", Color) = (0.24, 0.56, 0.36, 1)
        _GrassLight("Grass Highlight Color", Color) = (0.34, 0.67, 0.42, 1)
        _NoiseScale("Noise Scale", Float) = 0.08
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _SandColor;
                half4 _RockLight;
                half4 _RockDark;
                half4 _GrassColor;
                half4 _GrassLight;
                float _NoiseScale;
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

            float Hash31(float3 p)
            {
                p = frac(p * float3(443.897, 441.423, 437.195));
                p += dot(p, p.yzx + 19.19);
                return frac((p.x + p.y) * p.z);
            }

            float Noise3D(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                float3 u = f * f * (3.0 - 2.0 * f);

                float n000 = Hash31(i + float3(0, 0, 0));
                float n100 = Hash31(i + float3(1, 0, 0));
                float n010 = Hash31(i + float3(0, 1, 0));
                float n110 = Hash31(i + float3(1, 1, 0));
                float n001 = Hash31(i + float3(0, 0, 1));
                float n101 = Hash31(i + float3(1, 0, 1));
                float n011 = Hash31(i + float3(0, 1, 1));
                float n111 = Hash31(i + float3(1, 1, 1));

                float nx00 = lerp(n000, n100, u.x);
                float nx10 = lerp(n010, n110, u.x);
                float nx01 = lerp(n001, n101, u.x);
                float nx11 = lerp(n011, n111, u.x);
                float nxy0 = lerp(nx00, nx10, u.y);
                float nxy1 = lerp(nx01, nx11, u.y);
                return lerp(nxy0, nxy1, u.z);
            }

            float Fbm3D(float3 p)
            {
                float sum = 0.0;
                float amp = 0.55;
                for (int i = 0; i < 3; i++)
                {
                    sum += amp * Noise3D(p);
                    p = p * 2.07 + 7.13;
                    amp *= 0.45;
                }
                return sum;
            }

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(TransformObjectToWorldNormal(input.normalOS));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float3 n = SafeNormalize(input.normalWS);

                float nMacro = Fbm3D(posWS * _NoiseScale);
                float nDetail = Noise3D(posWS * (_NoiseScale * 3.1));

                float strata = 0.5 + 0.5 * sin(posWS.y * 0.55 - posWS.x * 0.075 + nMacro * 4.0);
                float rockMix = saturate(nMacro * 0.72 + nDetail * 0.26 + strata * 0.15);
                half3 rockCol = lerp(_RockDark.rgb, _RockLight.rgb, rockMix);
                float steepness = saturate(1.0 - max(0.0, n.y));
                rockCol *= lerp(1.0, 0.88, steepness * 0.6);

                float wetLine = 1.0 - smoothstep(0.2, 1.6 + nMacro, posWS.y);

                float slopeUp = smoothstep(0.31, 0.71, n.y + (nMacro - 0.35) * 0.36);
                float grassAlt = smoothstep(0.9, 3.6, posWS.y + (nMacro - 0.5) * 2.4);
                float grassMask = saturate(slopeUp * grassAlt);
                half3 forestShade = _GrassColor.rgb * half3(0.58, 0.74, 0.91);
                half3 grassCol = lerp(forestShade, _GrassLight.rgb, saturate(nMacro * 1.35 + nDetail * 0.25));

                half3 albedo = rockCol * lerp(1.0, 0.72, wetLine);
                albedo = lerp(albedo, grassCol, grassMask);

                Light mainLight = GetMainLight();
                float ndotl = saturate(dot(n, mainLight.direction) * 0.65 + 0.35);
                half3 ambient = SampleSH(n);
                half3 lit = albedo * (mainLight.color * ndotl + ambient * 0.85);

                float eyeDepth = max(0.0, -TransformWorldToView(posWS).z);
                float distanceHaze = smoothstep(115.0, 385.0, distance(posWS, _WorldSpaceCameraPos));
                half3 hazeColor = half3(0.38, 0.61, 0.68);
                lit = lerp(lit, hazeColor, distanceHaze * 0.55);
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
            ZTest LEqual
            ColorMask 0
            Cull Back

            HLSLPROGRAM
            #pragma vertex ShadowVertex
            #pragma fragment ShadowFragment
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 ShadowFragment(Varyings input) : SV_Target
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

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFragment(Varyings input) : SV_Target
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
