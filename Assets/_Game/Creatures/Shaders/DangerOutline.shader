Shader "ReefRescue/DangerOutline"
{
    Properties
    {
        [HDR] _OutlineColor ("Outline Color", Color) = (2.3, 1.2, 2.5, 0.9)
        _OutlineWidth ("Outline Width (m)", Float) = 0.012
        _DistanceGrowth ("Width Growth Per Metre", Float) = 0.12
        _PulseSpeed ("Pulse Speed", Float) = 2.5
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.35
    }

    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+50" "IgnoreProjector" = "True" }

        Pass
        {
            Name "DangerOutline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            ZWrite Off
            ZTest LEqual
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _OutlineColor;
                float _OutlineWidth;
                float _DistanceGrowth;
                float _PulseSpeed;
                float _PulseAmount;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes input)
            {
                Varyings output = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(output);
                float3 positionWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normalWS = normalize(TransformObjectToWorldNormal(input.normalOS));
                float distanceToCamera = distance(GetCameraPositionWS(), positionWS);
                float width = _OutlineWidth * max(1.0, distanceToCamera * _DistanceGrowth);
                output.positionCS = TransformWorldToHClip(positionWS + normalWS * width);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half pulse = 1.0h - _PulseAmount * (0.5h + 0.5h * sin(_Time.y * _PulseSpeed));
                return half4(_OutlineColor.rgb, saturate(_OutlineColor.a * pulse));
            }
            ENDHLSL
        }
    }

    FallBack Off
}
