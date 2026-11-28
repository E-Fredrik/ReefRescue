Shader "Reef Rescue/Sparkle"
{
    Properties
    {
        _Intensity("Intensity", Float) = 2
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float _Intensity;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.uv = input.uv;
                output.color = input.color;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float2 d = input.uv - 0.5;
                float r = length(d) * 2.0;
                half core = saturate(1.0 - r);
                half star = saturate(1.0 - abs(d.x) * 9.0) * saturate(1.0 - abs(d.y) * 1.6) + saturate(1.0 - abs(d.y) * 9.0) * saturate(1.0 - abs(d.x) * 1.6);
                half glow = core * core + star * 0.6;
                return half4(input.color.rgb * glow * input.color.a * _Intensity, 0);
            }
            ENDHLSL
        }
    }
}
