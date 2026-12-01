Shader "Reef Rescue/Caustics"
{
    Properties
    {
        _Color("Color", Color) = (0.749, 0.945, 0.933, 1)
        _Strength("Strength", Range(0, 2)) = 0.45
        _Tiling("Tiling (metres per repeat)", Float) = 6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend One One
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            Stencil
            {
                Ref 128
                ReadMask 128
                WriteMask 128
                Comp NotEqual
                Pass Replace
            }

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_CausticsA);
            TEXTURE2D(_CausticsB);
            SAMPLER(sampler_CausticsA);
            float _CausticsBlend;
            float4 _HealWaveOrigin;
            float _HealWaveRadius;
            half4 _HealWaveColor;

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Strength;
                float _Tiling;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
            };

            Varyings Vertex(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.normalWS = TransformObjectToWorldNormal(normalOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 uv = input.positionWS.xz / max(_Tiling, 0.01);
                half a = SAMPLE_TEXTURE2D(_CausticsA, sampler_CausticsA, uv).a;
                half b = SAMPLE_TEXTURE2D(_CausticsB, sampler_CausticsA, uv).a;
                half facingUp = saturate(normalize(input.normalWS).y);
                half underwater = saturate((-input.positionWS.y) * 2.0);
                half viewUnderwater = lerp(0.0, 1.0, smoothstep(0.05, -0.20, _WorldSpaceCameraPos.y));
                half3 light = _Color.rgb * lerp(a, b, _CausticsBlend) * _Strength * facingUp * underwater * viewUnderwater;
                float waveDistance = distance(input.positionWS.xz, _HealWaveOrigin.xz);
                float front = (waveDistance - _HealWaveRadius) / 2.2;
                half ring = _HealWaveRadius > 0 ? exp(-front * front) : 0;
                half inside = _HealWaveRadius > 0 ? saturate(-front) * 0.18 : 0;
                light += _HealWaveColor.rgb * (ring * 0.9 + inside) * facingUp * underwater;
                float distanceToEye = -TransformWorldToView(input.positionWS).z;
                light = MixFogColor(light, half3(0, 0, 0), ComputeFogFactorZ0ToFar(distanceToEye));
                return half4(light, 1);
            }
            ENDHLSL
        }
    }
}
