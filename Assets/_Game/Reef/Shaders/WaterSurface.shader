Shader "Reef Rescue/Water Surface"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.31, 0.765, 0.788, 1)
        _DeepColor("Deep Color", Color) = (0.122, 0.478, 0.6, 1)
        _LightColor("Light Color", Color) = (0.749, 0.945, 0.933, 1)
        _RippleScale("Ripple Scale", Float) = 0.9
        _RippleSpeed("Ripple Speed", Float) = 0.8
        _RippleStrength("Ripple Strength", Range(0, 0.5)) = 0.07
        _WindowEdge("Window Edge", Range(0, 1)) = 0.66
        _WindowSoftness("Window Softness", Range(0.01, 0.5)) = 0.14
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            ZWrite Off
            Blend SrcAlpha OneMinusSrcAlpha

            HLSLPROGRAM
            #pragma vertex Vertex
            #pragma fragment Fragment
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Fog.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _LightColor;
                float _RippleScale;
                float _RippleSpeed;
                float _RippleStrength;
                float _WindowEdge;
                float _WindowSoftness;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
            };

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(positionOS.xyz);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                return output;
            }

            float2 Warp(float2 position, float time)
            {
                position += 0.7 * sin(position.yx * 0.63 + float2(time * 0.7, time * -0.5));
                position += 0.4 * sin(position.yx * 1.37 + float2(time * -0.9, time * 1.1));
                return position;
            }

            float2 RippleSlope(float2 position, float time)
            {
                float2 slope = float2(0.8, 0.6) * cos(dot(position, float2(0.8, 0.6)) + time);
                slope += float2(-0.5, 0.9) * cos(dot(position, float2(-0.5, 0.9)) * 1.7 - time * 1.3);
                return slope * _RippleStrength;
            }

            float LightLines(float2 position, float time)
            {
                float first = 1 - abs(sin(position.x * 1.1 + time));
                float second = 1 - abs(sin(position.y * 0.9 - time * 0.8));
                return pow(saturate(max(first, second)), 6);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float time = _Time.y * _RippleSpeed;
                float2 ripple = Warp(input.positionWS.xz * _RippleScale, time);
                float2 slope = RippleSlope(ripple, time);
                float3 normal = normalize(float3(-slope.x, 1, -slope.y));
                float3 toCamera = _WorldSpaceCameraPos - input.positionWS;
                float3 view = normalize(toCamera);
                float facing = saturate(abs(dot(normal, view)));
                float light = LightLines(ripple, time);

                float glance = pow(1 - facing, 3);
                half4 above = lerp(_ShallowColor, _LightColor, saturate(glance * 0.5 + light * 0.15));
                above.a = lerp(0.65, 0.95, glance);

                float window = smoothstep(_WindowEdge - _WindowSoftness, _WindowEdge + _WindowSoftness, facing);
                half4 below = lerp(_DeepColor, _LightColor, saturate(window * 0.75 + light * 0.35));
                below.a = lerp(0.95, 0.85, window);

                half4 color = toCamera.y < 0 ? below : above;
                float distanceToEye = -TransformWorldToView(input.positionWS).z;
                color.rgb = MixFog(color.rgb, ComputeFogFactorZ0ToFar(distanceToEye));
                return color;
            }
            ENDHLSL
        }
    }
}
