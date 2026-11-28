Shader "Reef Rescue/Trash Outline"
{
    Properties
    {
        _Color("Color", Color) = (1, 0.88, 0.18, 1)
        _OutlineWidth("Width", Float) = 0.015
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+1" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On
            ZTest LEqual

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
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vertex(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 nrmWS = SafeNormalize(TransformObjectToWorldNormal(input.normalOS));
                float distanceToEye = max(0.0, -TransformWorldToView(posWS).z);
                float width = _OutlineWidth * clamp(distanceToEye * 0.25, 0.85, 3.0);
                posWS += nrmWS * width;
                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float distanceToEye = max(0.0, -TransformWorldToView(input.positionWS).z);
                half3 col = MixFogColor(_Color.rgb, _Color.rgb * 0.35, ComputeFogFactorZ0ToFar(distanceToEye));
                return half4(col, 1);
            }
            ENDHLSL
        }
    }
}
