Shader "TinyWorld/Sea"
{
    Properties
    {
        _DepthMap("Depth (R), Swamp (G)", 2D) = "white" {}
        [NoScaleOffset] _WaveMap("Waves (slope, crest)", 2DArray) = "gray" {}
        [NoScaleOffset] _FoamMap("Foam", 2D) = "black" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShallowColor("Shallow", Color) = (0.5,0.85,0.88,1)
        _DeepColor("Deep", Color) = (0.18,0.5,0.7,1)
        _SwampColor("Swamp", Color) = (0.25,0.42,0.45,1)
        _FoamColor("Foam", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "TinyCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MapRect;
                half4 _ShallowColor, _DeepColor, _SwampColor, _FoamColor;
            CBUFFER_END
            TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
            TEXTURE2D_ARRAY(_WaveMap); SAMPLER(sampler_WaveMap);
            TEXTURE2D(_FoamMap); SAMPLER(sampler_FoamMap);
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float3 Wave(float2 p, float size, float2 turn, float pace)
            {
                float2 uv = float2(p.x * turn.x - p.y * turn.y, p.x * turn.y + p.y * turn.x) / size;
                float frame = frac(_Time.y * pace / 8) * 64, first = floor(frame);
                float3 w = lerp(SAMPLE_TEXTURE2D_ARRAY(_WaveMap, sampler_WaveMap, uv, first).rgb,
                                SAMPLE_TEXTURE2D_ARRAY(_WaveMap, sampler_WaveMap, uv, fmod(first + 1, 64)).rgb, frame - first) - 0.5;
                return float3(w.x * turn.x + w.y * turn.y, w.y * turn.x - w.x * turn.y, w.z);
            }

            half3 Heaven(float3 way)
            {
                half3 middle = _TWAmbientSky.rgb * 2.6;
                return lerp(_TWFogColor.rgb, middle, smoothstep(0, 0.35, way.y)) * lerp(1, 0.72, smoothstep(0.3, 1, way.y));
            }

            half3 Mirror(float3 from, float3 way)
            {
                half3 sky = Heaven(way);
                float stride = 0.6, along = stride;
                UNITY_LOOP for (int k = 0; k < 26; k++)
                {
                    float3 at = from + way * along;
                    float4 clip = TransformWorldToHClip(at);
                    if (clip.w < 0.1) break;
                    float2 uv = ComputeNormalizedDeviceCoordinates(at, UNITY_MATRIX_VP);
                    if (any(uv != saturate(uv))) break;
                    float over = clip.w - LinearEyeDepth(LoadSceneDepth(uv * _ScaledScreenParams.xy), _ZBufferParams);
                    if (over > 0)
                    {
                        if (over > stride * 1.6 + 1) break;
                        for (int j = 0; j < 4; j++)
                        {
                            stride *= 0.5;
                            along += over > 0 ? -stride : stride;
                            at = from + way * along;
                            uv = ComputeNormalizedDeviceCoordinates(at, UNITY_MATRIX_VP);
                            over = TransformWorldToHClip(at).w - LinearEyeDepth(LoadSceneDepth(uv * _ScaledScreenParams.xy), _ZBufferParams);
                        }
                        float2 rim = smoothstep(0, 0.12, uv) * smoothstep(1, 0.88, uv);
                        return lerp(sky, SAMPLE_TEXTURE2D_X_LOD(_CameraOpaqueTexture, sampler_CameraOpaqueTexture, uv, 0).rgb, rim.x * rim.y);
                    }
                    stride *= 1.24;
                    along += stride;
                }
                return sky;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float3 way = i.positionWS - _WorldSpaceCameraPos;
                float far = length(way);
                float3 view = -way / far;
                float2 uv = (p - _MapRect.xy) / _MapRect.zw;
                float outside = max(max(-uv.x, uv.x - 1), max(-uv.y, uv.y - 1));
                half2 map = SAMPLE_TEXTURE2D(_DepthMap, sampler_DepthMap, uv).rg;
                float depth = max(map.r * 4, smoothstep(-0.02, 0, outside) * 4);
                half swamp = smoothstep(0.3, 0.7, map.g);

                float gust = TinyFbm(p * 0.013 + _Time.y * 0.02);
                float rough = lerp(0.4, 1, smoothstep(0.3, 3.4, depth)) * lerp(0.75, 1.3, gust) * lerp(1, 0.22, swamp);
                float3 swell = Wave(p, 61, float2(0.96, 0.28), 0.72), chop = Wave(p, 19, float2(0.75, -0.66), 1.1), ripple = Wave(p, 5.3, float2(0.34, 0.94), 1.5);
                float2 slope = (swell.xy * 0.95 + chop.xy * 0.75 + ripple.xy * 0.6 * saturate(1.4 - far * 0.02)) * rough;
                float crest = swell.z * 0.6 + chop.z * 0.5;
                float3 normal = normalize(float3(-slope.x, 1, -slope.y));

                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float eye = -TransformWorldToView(i.positionWS).z;
                float straight = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eye;
                float2 shifted = screen + slope * 0.09 * saturate(straight * 0.6) / (1 + far * 0.04);
                float behind = LinearEyeDepth(SampleSceneDepth(shifted), _ZBufferParams) - eye;
                if (behind < 0) { shifted = screen; behind = straight; }
                float slant = far / max(eye, 0.01), thick = max(behind, 0) * slant;
                float under = max(behind, 0) * slant * saturate(view.y);

                half shadow = TinyShadow(i.positionWS) * TinyCloud(p);
                float3 sun = _MainLightPosition.xyz;
                half3 light = _MainLightColor.rgb;
                half3 absorb = lerp(half3(0.42, 0.085, 0.06), half3(0.75, 0.42, 0.85), swamp);
                half3 clear = exp(-absorb * (thick * 0.75 + under * 0.9));
                half3 bottom = SampleSceneColor(shifted);
                float net = Wave(p + slope * 2, 7, float2(0.6, 0.8), 1.2).z + Wave(p, 4.3, float2(-0.28, 0.96), 1.4).z;
                bottom *= 1 + smoothstep(0.12, 0.75, net) * 1.5 * exp(-under * 0.7) * smoothstep(0.05, 0.4, under) * shadow * (1 - swamp);

                half3 body = lerp(lerp(_ShallowColor.rgb, _DeepColor.rgb, smoothstep(0.4, 3.4, depth)), _SwampColor.rgb, swamp);
                half3 scatter = body * (light * (0.3 + 0.45 * saturate(sun.y)) * lerp(0.6, 1, shadow) + _TWAmbientSky.rgb);
                half glow = pow(saturate(dot(view, -sun) * 0.5 + 0.5), 4) * saturate(0.35 + crest * 1.4);
                scatter += _ShallowColor.rgb * light * glow * 0.35 * shadow * (1 - swamp);
                half3 color = bottom * clear + scatter * (1 - clear);

                half facing = saturate(dot(normal, view));
                half fresnel = 0.02 + 0.98 * pow(1 - max(facing, 0.05 + 0.12 * saturate(far / 200)), 5);
                float3 bounce = reflect(-view, normalize(lerp(normal, float3(0, 1, 0), 0.45)));
                bounce.y = abs(bounce.y) + 0.01;
                half3 mirror = Mirror(i.positionWS, normalize(bounce));
                color = lerp(color, mirror, fresnel * lerp(0.9, 0.7, swamp));

                float3 middle = normalize(view + sun);
                float width = lerp(0.012, 0.05, saturate(far / 180)), nh = saturate(dot(normal, middle)), lobe = nh * nh * (width - 1) + 1;
                float shine = width / (lobe * lobe) * 0.08 * (0.02 + 0.98 * pow(1 - saturate(dot(view, middle)), 5) + 0.05);
                color += min(shine, 6) * light * shadow * (1 - swamp * 0.7);

                float2 drift = _Time.y * float2(0.012, 0.008);
                half froth = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p / 7.3 + drift + slope * 0.05).r, fine = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p.yx / 2.9 - drift * 2).r;
                half lace = saturate(froth * 0.75 + fine * 0.5);
                float roll = depth * 1.55 + TinyFbm(p * 0.22) * 0.55 + _Time.y * 0.085, front = frac(roll);
                half wash = smoothstep(0.55, 0.98, front) * smoothstep(1, 0.985, front) + smoothstep(0.28, 0, front) * 0.45;
                half surf = wash * smoothstep(1.25, 0.25, depth) * smoothstep(-0.02, 0.06, depth);
                half cover = saturate(surf * 1.15 + smoothstep(0.28, 0.02, depth) * 0.6 + smoothstep(0.5, 0, under) * 0.35 * smoothstep(60, 20, far));
                cover = max(cover, smoothstep(0.3, 0.62, crest) * 0.75 * smoothstep(1.6, 3.4, depth));
                cover *= lerp(1, 0.12, swamp);
                half foam = smoothstep(1 - cover, 1.35 - cover, lace) * saturate(cover * 2);
                half3 white = _FoamColor.rgb * (light * lerp(0.35, 0.72, shadow) * saturate(0.55 + dot(normal, sun) * 0.45) + _TWAmbientSky.rgb * 0.8);
                color = lerp(color, white, foam * 0.9);

                color = lerp(SampleSceneColor(screen), color, smoothstep(0, 0.1, max(under, foam * 0.05)));
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
