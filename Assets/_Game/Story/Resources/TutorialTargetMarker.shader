Shader "Reef Rescue/Tutorial Target Marker"
{
    Properties
    {
        _Color("Color", Color) = (1, 1, 1, 1)
        _OutlineWidth("Outline Width", Float) = 0
        _Cull("Cull", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull [_Cull]
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _OutlineWidth;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float fogDepth : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS) +
                    SafeNormalize(TransformObjectToWorldNormal(input.normalOS)) * _OutlineWidth;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.fogDepth = max(0.0, -TransformWorldToView(positionWS).z);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                half fog = ComputeFogFactorZ0ToFar(input.fogDepth);
                return half4(MixFog(_Color.rgb, fog), _Color.a);
            }
            ENDHLSL
        }
    }
}
