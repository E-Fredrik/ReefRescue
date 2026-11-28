Shader "Reef Rescue/Stylized Cloud"
{
    Properties
    {
        _TopColor("Crown Color", Color) = (1.0, 0.995, 0.98, 1)
        _BottomColor("Underside Color", Color) = (0.82, 0.89, 0.95, 1)
        _RimStrength("Rim Glow", Range(0, 0.5)) = 0.14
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
                half4 _TopColor;
                half4 _BottomColor;
                float _RimStrength;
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
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = NormalizeNormalPerVertex(TransformObjectToWorldNormal(input.normalOS));
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float3 n = SafeNormalize(input.normalWS);
                Light mainLight = GetMainLight();
                float3 view = SafeNormalize(_WorldSpaceCameraPos - input.positionWS);

                float halfLambert = dot(n, mainLight.direction) * 0.45 + 0.55;
                float upMask = saturate(n.y * 0.5 + 0.5);
                float blendFactor = saturate(lerp(upMask, halfLambert, 0.55));
                half3 col = lerp(_BottomColor.rgb, _TopColor.rgb, blendFactor);

                float rim = pow(1.0 - saturate(dot(n, view)), 3.0) * saturate(dot(mainLight.direction, view) * -0.5 + 0.5);
                col += mainLight.color * (rim * _RimStrength);

                float eyeDepth = max(0.0, -TransformWorldToView(input.positionWS).z);
                col = MixFog(col, ComputeFogFactorZ0ToFar(eyeDepth));
                return half4(col, 1.0);
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On
            ColorMask R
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
    }
}
