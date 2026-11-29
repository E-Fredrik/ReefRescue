Shader "Reef Rescue/Beach Sand Slope"
{
    Properties
    {
        _DrySandColor("Dry Sand Color", Color) = (0.918, 0.808, 0.604, 1)
        _WarmSandColor("Warm Sand Color", Color) = (0.878, 0.753, 0.541, 1)
        _WetSandColor("Wet Sand Color", Color) = (0.59, 0.48, 0.34, 1)
        _DeepSandColor("Deep Sand Color", Color) = (0.74, 0.70, 0.55, 1)
        _WaveSpeed("Wave Speed", Float) = 1.15
        _WaveRunup("Wave Runup", Float) = 0.42
        _GrainScale("Grain Scale", Float) = 20.0
        _RippleScale("Ripple Scale", Float) = 2.4
        _RippleStrength("Ripple Strength", Range(0, 1)) = 0.28
        _BumpScale("Normal Perturb", Range(0, 0.6)) = 0.22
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _DrySandColor;
                half4 _WarmSandColor;
                half4 _WetSandColor;
                half4 _DeepSandColor;
                float _WaveSpeed;
                float _WaveRunup;
                float _GrainScale;
                float _RippleScale;
                float _RippleStrength;
                float _BumpScale;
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

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                float2 u = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, u.x), lerp(c, d, u.x), u.y);
            }

            float Fbm(float2 p)
            {
                float sum = 0.0;
                float amp = 0.5;
                float2x2 rot = float2x2(0.8, -0.6, 0.6, 0.8);
                for (int i = 0; i < 3; i++)
                {
                    sum += amp * ValueNoise(p);
                    p = mul(rot, p) * 2.03 + 17.1;
                    amp *= 0.5;
                }
                return sum;
            }

            float SandHeightField(float2 xz)
            {
                float rippleA = sin(xz.y * _RippleScale + sin(xz.x * 0.45) * 1.3);
                float rippleB = sin((xz.x * 0.35 + xz.y * 0.94) * _RippleScale * 1.4 + cos(xz.x * 0.25));
                float ripples = (rippleA * 0.6 + rippleB * 0.4) * _RippleStrength;
                float grain = (ValueNoise(xz * _GrainScale) - 0.5) * 0.28 + (ValueNoise(xz * (_GrainScale * 2.4)) - 0.5) * 0.14;
                float dune = (Fbm(xz * 0.18) - 0.5) * 0.45;
                return ripples + grain + dune;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 posWS = input.positionWS;
                float2 xz = posWS.xz;

                // Continuous world-space macro/micro sand colour variation — no UV seams or quad blotches
                float broadBlend = smoothstep(0.25, 0.78, Fbm(xz * 0.11 + float2(3.7, 9.2)));
                float mediumBlend = Fbm(xz * 0.42 + float2(11.3, 4.1));
                float fineGrain = ValueNoise(xz * _GrainScale) - 0.5;

                // Keep exact dry sand colour at the top shore stitch (y ~ 0.3..0.7, z <= 0.4)
                float shoreFade = saturate((posWS.z - 0.1) * 0.45);
                half3 sand = lerp(_DrySandColor.rgb, _WarmSandColor.rgb, broadBlend * 0.62 * shoreFade + mediumBlend * 0.18 * shoreFade);
                sand += fineGrain * (0.045 + 0.02 * shoreFade);

                // Depth transition from beach gold into deeper seabed muted warm-beige
                float depth01 = saturate((-posWS.y) / 8.0);
                sand = lerp(sand, _DeepSandColor.rgb, depth01 * 0.72);

                // Dynamic swash wetness synchronized with WaterSurface shoreline wave run-up
                float swashPhase = _Time.y * _WaveSpeed + sin(posWS.x * 0.16) * 1.4 + cos(posWS.x * 0.07) * 0.7;
                float waveRun = 0.5 + 0.5 * sin(swashPhase);
                float wetReachY = 0.16 + _WaveRunup * (0.55 + 0.45 * waveRun);
                float wetness = 1.0 - smoothstep(wetReachY - 0.35, wetReachY + 0.12, posWS.y);
                float submerged = saturate((-posWS.y) * 1.2);
                sand = lerp(sand, sand * _WetSandColor.rgb / max(_DrySandColor.rgb, half3(0.2, 0.2, 0.2)), wetness * 0.72 * (1.0 - submerged * 0.65));

                // Procedural ripple & grain normal perturbation (fades at exact top edge for invisible stitch)
                const float eps = 0.06;
                float h0 = SandHeightField(xz);
                float hx = SandHeightField(xz + float2(eps, 0.0));
                float hz = SandHeightField(xz + float2(0.0, eps));
                float3 bump = float3(-(hx - h0) / eps, 0.0, -(hz - h0) / eps) * (_BumpScale * saturate(posWS.z * 0.25 + depth01));
                float3 normalWS = normalize(input.normalWS + bump);

                Light mainLight = GetMainLight();
                float ndotl = saturate(dot(normalWS, mainLight.direction));
                float3 ambient = SampleSH(normalWS);
                half3 lit = sand * (ambient + mainLight.color * ndotl);

                // Soft wet sand sheen near swash zone
                float3 viewDir = normalize(_WorldSpaceCameraPos - posWS);
                float3 halfVec = normalize(mainLight.direction + viewDir);
                float wetSpec = pow(saturate(dot(normalWS, halfVec)), 48.0) * wetness * (1.0 - submerged) * 0.35;
                lit += mainLight.color * wetSpec;

                float distanceToEye = -TransformWorldToView(posWS).z;
                lit = MixFog(lit, ComputeFogFactorZ0ToFar(distanceToEye));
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
