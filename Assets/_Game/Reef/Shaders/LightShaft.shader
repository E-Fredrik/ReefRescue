Shader "Reef Rescue/Light Shaft"
{
    Properties
    {
        _MainTex("Mask", 2D) = "white" {}
        _Color("Color", Color) = (0.749, 0.945, 0.933, 1)
        _Brightness("Brightness", Range(0, 2)) = 0.35
        _NearFade("Near Fade (metres)", Float) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            Cull Off

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color;
                float _Brightness;
                float _NearFade;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
            };

            Varyings Vertex(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.uv = TRANSFORM_TEX(uv, _MainTex);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half mask = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, input.uv).a;
                float distanceToEye = -TransformWorldToView(input.positionWS).z;
                half nearFade = saturate(distanceToEye / max(_NearFade, 0.01));
                half underwaterVisibility = smoothstep(0.05, -0.2, _WorldSpaceCameraPos.y) * smoothstep(0.0, -0.35, input.positionWS.y);
                half3 light = _Color.rgb * mask * _Brightness * nearFade * underwaterVisibility;
                light = MixFogColor(light, half3(0, 0, 0), ComputeFogFactorZ0ToFar(distanceToEye));
                return half4(light, 1);
            }
            ENDHLSL
        }
    }
}
