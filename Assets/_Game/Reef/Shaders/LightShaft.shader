Shader "Reef Rescue/Light Shaft"
{
    Properties
    {
        _Color("Color", Color) = (0.749, 0.945, 0.933, 1)
        _Brightness("Brightness", Range(0, 2)) = 0.35
        _NearFade("Near Fade (metres)", Float) = 9
        _FadeDepth("Fade Depth (metres)", Float) = 7
        _Seed("Seed", Float) = 0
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

            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Brightness;
                float _NearFade;
                float _FadeDepth;
                float _Seed;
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
                output.uv = uv;
                return output;
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float t = _Time.y;
                float across = input.uv.x + 0.025 * sin(input.uv.y * 5.0 + t * 0.4 + _Seed * 9.0);
                half wide = 0.5 + 0.5 * sin(across * 7.0 + _Seed * 2.3 + t * 0.21);
                half ripple = 0.5 * sin(across * 11.3 + _Seed * 6.1 + t * 0.43) + 0.3 * sin(across * 23.7 - _Seed * 3.7 - t * 0.61) + 0.2 * sin(across * 41.9 + _Seed * 9.3 + t * 0.29);
                half thin = pow(saturate(0.5 + 0.5 * ripple), 1.6);
                half streaks = lerp(0.45, 1.0, thin) * lerp(0.7, 1.0, wide);
                half centre = 1.0 - abs(input.uv.x * 2.0 - 1.0);
                half sides = pow(centre * centre * (3.0 - 2.0 * centre), 1.8);
                half depthBelowSurface = max(0.0, -input.positionWS.y);
                half depthFade = exp(-depthBelowSurface / max(_FadeDepth, 0.01)) * smoothstep(0.0, 2.2, depthBelowSurface) * smoothstep(0.0, 0.25, input.uv.y);
                half shimmer = 0.75 + 0.25 * sin(t * 0.8 + _Seed * 11.0);
                half mask = streaks * sides * depthFade * shimmer;
                float distanceToEye = -TransformWorldToView(input.positionWS).z;
                half nearFade = smoothstep(_NearFade * 0.2, _NearFade, distanceToEye);
                float3 shaftAxis = normalize(GetObjectToWorldMatrix()._m01_m11_m21);
                float3 viewDir = normalize(input.positionWS - _WorldSpaceCameraPos);
                half viewFade = 1.0 - smoothstep(0.45, 0.9, abs(dot(viewDir, shaftAxis)));
                half underwaterVisibility = smoothstep(0.05, -0.2, _WorldSpaceCameraPos.y);
                half3 light = _Color.rgb * mask * _Brightness * nearFade * viewFade * underwaterVisibility * 0.8;
                light = MixFogColor(light, half3(0, 0, 0), ComputeFogFactorZ0ToFar(distanceToEye));
                return half4(light, 1);
            }
            ENDHLSL
        }
    }
}
