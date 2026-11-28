Shader "Reef Rescue/Water Surface"
{
    Properties
    {
        _ShallowColor("Shallow Color", Color) = (0.28, 0.78, 0.80, 1)
        _DeepColor("Deep Color", Color) = (0.09, 0.42, 0.56, 1)
        _LightColor("Light Color", Color) = (0.78, 0.96, 0.95, 1)
        _FoamColor("Foam Color", Color) = (0.96, 0.99, 1.0, 1)
        _RippleScale("Ripple Scale", Float) = 0.78
        _RippleSpeed("Ripple Speed", Float) = 0.85
        _RippleStrength("Ripple Strength", Range(0, 0.5)) = 0.085
        _WaveSpeed("Shore Wave Speed", Float) = 1.15
        _WaveAmp("Wave Height", Range(0, 0.4)) = 0.095
        _SwashReach("Shore Swash Reach", Range(0, 5)) = 2.5
        _WindowEdge("Window Edge", Range(0, 1)) = 0.62
        _WindowSoftness("Window Softness", Range(0.01, 0.5)) = 0.16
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
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _LightColor;
                half4 _FoamColor;
                float _RippleScale;
                float _RippleSpeed;
                float _RippleStrength;
                float _WaveSpeed;
                float _WaveAmp;
                float _SwashReach;
                float _WindowEdge;
                float _WindowSoftness;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float waveCrest : TEXCOORD1;
                float swashState : TEXCOORD2;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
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

            float FoamFbm(float2 p)
            {
                float s = 0.0;
                float a = 0.55;
                float2x2 r = float2x2(0.82, -0.57, 0.57, 0.82);
                for (int i = 0; i < 3; i++)
                {
                    s += a * Noise2D(p);
                    p = mul(r, p) * 2.1 + 9.4;
                    a *= 0.48;
                }
                return s;
            }

            // Analytical Hermite beach+slope elevation near z in [-4, 16] so waves track sand height closely
            float ApproxShoreHeight(float z, float x)
            {
                float contour = 0.46 + 0.12 * sin(x * 0.14) - 0.06 * cos(x * 0.27);
                if (z <= 0.0)
                    return contour + (-z) * 0.045;
                float t = saturate(z / 27.0);
                float h01 = t * t * (3.0 - 2.0 * t);
                return lerp(contour, -7.85, h01);
            }

            Varyings Vertex(float4 positionOS : POSITION)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(positionOS.xyz);
                float t = _Time.y;

                // 4 non-orthogonal traveling ocean swells drifting shoreward (-Z)
                float w1 = sin(posWS.z * 0.42 + t * (_WaveSpeed * 1.15) + sin(posWS.x * 0.16) * 1.4);
                float w2 = sin(dot(posWS.xz, float2(0.38, 0.92)) * 0.31 + t * (_WaveSpeed * 0.85));
                float w3 = sin(dot(posWS.xz, float2(-0.55, 0.83)) * 0.53 + t * (_WaveSpeed * 1.45));
                float w4 = sin(dot(posWS.xz, float2(0.84, 0.54)) * 0.72 - t * 0.9);

                float nearShore = 1.0 - saturate((posWS.z - 1.0) / 14.0);
                float height = _WaveAmp * (w1 * 0.48 + w2 * 0.28 + w3 * 0.16 + w4 * 0.08);
                // Shoal waves slightly taller in shallow water, taper gently right on dry sand
                height *= lerp(1.0, 1.35, nearShore);

                // Swash surge moves water sheet slightly onto sloping beach sand in sync with BeachSandSlope
                float swash = sin(t * _WaveSpeed + sin(posWS.x * 0.16) * 1.4 + cos(posWS.x * 0.07) * 0.7);
                float swashPush = smoothstep(8.0, -3.0, posWS.z) * (_SwashReach * 0.22 * (0.5 + 0.5 * swash));
                posWS.y += height + swashPush;

                output.positionWS = posWS;
                output.positionCS = TransformWorldToHClip(posWS);
                output.waveCrest = saturate(w1 * 0.65 + w2 * 0.35);
                output.swashState = 0.5 + 0.5 * swash;
                return output;
            }

            float2 Warp(float2 position, float time)
            {
                position += 0.65 * sin(position.yx * 0.58 + float2(time * 0.72, time * -0.53));
                position += 0.38 * sin(mul(float2x2(0.76, -0.65, 0.65, 0.76), position) * 1.29 + float2(time * -0.95, time * 1.08));
                return position;
            }

            float2 RippleSlope(float2 position, float time)
            {
                float2 slope = float2(0.76, 0.65) * cos(dot(position, float2(0.76, 0.65)) * 1.05 + time * 1.15);
                slope += float2(-0.48, 0.88) * cos(dot(position, float2(-0.48, 0.88)) * 1.73 - time * 1.37);
                slope += float2(0.91, -0.41) * cos(dot(position, float2(0.91, -0.41)) * 2.31 + time * 0.91) * 0.55;
                slope += float2(-0.29, -0.96) * cos(dot(position, float2(-0.29, -0.96)) * 3.17 - time * 1.63) * 0.35;
                return slope * _RippleStrength;
            }

            // Organic 4-octave underwater refracted light pattern (no boxy repeating grid)
            float OrganicSurfaceCaustics(float2 p, float time)
            {
                float a = sin(dot(p, float2(0.92, 0.39)) * 1.15 + time * 1.1);
                float b = sin(dot(p, float2(-0.31, 0.95)) * 1.48 - time * 0.92);
                float c = sin(dot(p, float2(0.61, -0.79)) * 1.93 + time * 1.41);
                float d = sin(dot(p, float2(-0.84, -0.54)) * 2.47 - time * 1.23);
                float n = FoamFbm(p * 0.75 + float2(time * 0.15, -time * 0.11));
                float caustic = saturate(1.0 - abs(a + b * 0.7)) * 0.6 + saturate(1.0 - abs(c - d * 0.8)) * 0.4;
                return pow(saturate(caustic * (0.65 + 0.7 * n)), 2.8);
            }

            half4 Fragment(Varyings input) : SV_Target
            {
                float time = _Time.y * _RippleSpeed;
                float3 posWS = input.positionWS;
                float2 ripple = Warp(posWS.xz * _RippleScale, time);
                float2 slope = RippleSlope(ripple, time);
                float3 normal = normalize(float3(-slope.x, 1.0, -slope.y));

                float3 toCamera = _WorldSpaceCameraPos - posWS;
                float3 view = normalize(toCamera);
                float facing = saturate(abs(dot(normal, view)));
                float underwaterCaustics = OrganicSurfaceCaustics(ripple * 0.9, time);

                // Above-water appearance: depth-tinted turquoise water, Fresnel reflections, sun sparkle & shoreline whitewash
                float glance = pow(1.0 - facing, 3.0);
                float offshore = saturate((posWS.z + 1.0) / 30.0);
                float sandY = ApproxShoreHeight(posWS.z, posWS.x);
                float waterDepth = posWS.y - sandY;
                float depthOpacity = smoothstep(0.05, 1.35, waterDepth);
                half3 waterBase = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(offshore * 0.85 + depthOpacity * 0.25));
                half3 aboveRgb = lerp(waterBase, _LightColor.rgb, saturate(glance * 0.58 + underwaterCaustics * 0.14));

                Light mainLight = GetMainLight();
                float3 halfVec = normalize(mainLight.direction + view);
                float spec = pow(saturate(dot(normal, halfVec)), 96.0);
                aboveRgb += mainLight.color * spec * 0.55;

                // Smooth shore alpha cutout where wave recedes off dry sand
                float shoreMask = smoothstep(-0.04, 0.16, waterDepth);

                float foamNoise = FoamFbm(posWS.xz * 1.65 + float2(time * 0.18, -_Time.y * 0.45));
                float fineBubbles = Noise2D(posWS.xz * 5.2 + float2(0.0, -_Time.y * 0.8));

                // 1) Leading bubbly swash foam where wave laps the beach
                float edgeFoamBand = 1.0 - smoothstep(0.02, 0.52 + 0.35 * input.swashState, waterDepth);
                float edgeLace = smoothstep(0.28, 0.68, foamNoise * 0.75 + fineBubbles * 0.45 + edgeFoamBand * 0.55);
                float swashFoam = edgeFoamBand * edgeLace * smoothstep(-0.02, 0.04, waterDepth);

                // 2) Rolling surf wave crests approaching the beach (z in [0, 12])
                float surfZone = smoothstep(14.0, 1.5, posWS.z) * smoothstep(-1.5, 1.0, posWS.z);
                float waveLine = pow(saturate(sin(posWS.z * 0.42 + _Time.y * (_WaveSpeed * 1.15) + sin(posWS.x * 0.16) * 1.4)), 4.0);
                float crestFoam = surfZone * waveLine * smoothstep(0.38, 0.75, foamNoise * 0.8 + fineBubbles * 0.35) * (0.45 + 0.55 * input.waveCrest);

                float totalFoam = saturate(swashFoam * 1.15 + crestFoam * 0.85);
                aboveRgb = lerp(aboveRgb, _FoamColor.rgb, totalFoam * 0.92);
                half aboveAlpha = lerp(0.72, 0.99, saturate(depthOpacity * 0.78 + glance * 0.55 + offshore * 0.35)) * shoreMask;
                aboveAlpha = saturate(aboveAlpha + totalFoam * 0.45 * shoreMask);

                // Underwater view (looking UP from beneath): Snell's Window + shimmering sun sky + organic waves
                float window = smoothstep(_WindowEdge - _WindowSoftness, _WindowEdge + _WindowSoftness, facing);
                float sunAligned = pow(saturate(dot(-view, mainLight.direction) * 0.5 + 0.5), 5.0);
                float ringGlow = pow(saturate(1.0 - abs(facing - _WindowEdge) / max(_WindowSoftness, 0.05)), 2.0);
                half3 skyWindowCol = lerp(_ShallowColor.rgb * 0.95, _LightColor.rgb, 0.65) + mainLight.color * (sunAligned * 0.32 + underwaterCaustics * 0.28);
                half3 tirDepthCol = lerp(_DeepColor.rgb * 0.45, _ShallowColor.rgb * 0.72, underwaterCaustics * 0.55);
                half3 belowRgb = lerp(tirDepthCol, skyWindowCol, window) + _LightColor.rgb * (ringGlow * 0.25 + totalFoam * 0.2);
                half belowAlpha = lerp(0.95, 0.78, window) * shoreMask;

                half4 color = toCamera.y < 0.0 ? half4(belowRgb, belowAlpha) : half4(aboveRgb, aboveAlpha);
                float distanceToEye = -TransformWorldToView(posWS).z;
                color.rgb = MixFog(color.rgb, ComputeFogFactorZ0ToFar(distanceToEye));
                return color;
            }
            ENDHLSL
        }
    }
}
