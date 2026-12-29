Shader "WaterTouch/BigSea"
{
    // CHO의 BigSea와 같은 물에 플레이어가 만든 물결을 더했다. 게임이 시작될 때 WaterTouch가 바꿔 끼운다.
    Properties
    {
        _DepthMap("Depth (R), Swamp (G)", 2D) = "white" {}
        [NoScaleOffset] _WaveMap("Waves (slope, crest)", 2DArray) = "gray" {}
        [NoScaleOffset] _FoamMap("Foam", 2D) = "black" {}
        [NoScaleOffset] _ShoreMap("Shore Distance, Wave Strength", 2D) = "black" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShallowColor("Shallow", Color) = (0.5,0.85,0.88,1)
        _DeepColor("Deep", Color) = (0.18,0.5,0.7,1)
        _SwampColor("Swamp", Color) = (0.25,0.42,0.45,1)
        _FoamColor("Foam", Color) = (1,1,1,1)
        _Weed("Duckweed", Color) = (0.2,0.31,0.045,1)
        _WeedDark("Duckweed Shade", Color) = (0.075,0.14,0.03,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            Cull Off
            // BodyMask가 적어 둔 플레이어 몸은 일렁이며 흐려지지 않게 건너뛰고, 아래 패스에서 잠긴 곳만 고르게 물들인다.
            Stencil { Ref 2 ReadMask 2 Comp NotEqual }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MapRect;
                half4 _ShallowColor, _DeepColor, _SwampColor, _FoamColor, _Weed, _WeedDark;
            CBUFFER_END
            TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
            TEXTURE2D_ARRAY(_WaveMap); SAMPLER(sampler_WaveMap);
            TEXTURE2D(_FoamMap); SAMPLER(sampler_FoamMap);
            #include "Assets/CHO/Asset/BigMap/Shaders/BigShore.hlsl"
            #include "Assets/CHO/Asset/BigMap/Shaders/BigWeed.hlsl"
            TEXTURE2D(_WaterTouchMap); SAMPLER(sampler_WaterTouchMap);
            float4 _WaterTouchRect, _WaterTouchBody;
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }

            float TouchHeight(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv, 0).r; }

            // 물결의 기울기. 창 밖이나 물이 잔잔할 때는 0
            float2 TouchSlope(float2 p)
            {
                float2 uv = (p - _WaterTouchRect.xy) * _WaterTouchRect.z, rim = min(uv, 1 - uv);
                if (_WaterTouchRect.w < 0.5 || min(rim.x, rim.y) < 0.01) return 0;
                const float2 d = float2(1.0 / 384, 0);
                return clamp(float2(TouchHeight(uv + d.xy) - TouchHeight(uv - d.xy), TouchHeight(uv + d.yx) - TouchHeight(uv - d.yx)) * 30, -0.8, 0.8);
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

            // 물을 뺀 곳: 가운데 x, z와 반지름
            float4 _TWDry;
            half4 Frag(Varyings i) : SV_Target
            {
                if (_TWDry.z > 0 && distance(i.positionWS.xz, _TWDry.xy) < _TWDry.z) discard;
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

                // 물가로 밀려오는 파도: 물마루가 솟고 앞이 하얗게 부서진다
                float2 shore = BigShore(uv, sampler_DepthMap);
                shore.x = outside > 0 ? 24 : shore.x;
                float strength = shore.y * (1 - swamp);
                float phase = BigWave(p, shore.x), back = frac(phase), index = floor(phase);
                float lead = back > 0.5 ? back - 1 : back;
                float share = BigWaveShare(p, lead < 0 ? index + 1 : index), build = strength * share * smoothstep(17, 8, shore.x);
                float swellUp = exp(-lead * lead * 42) * build * smoothstep(-1, 3, shore.x);
                [branch] if (swellUp > 0.004)
                {
                    float2 step_ = 1.6 / _MapRect.zw;
                    float2 rise = float2(BigShore(uv + float2(step_.x, 0), sampler_DepthMap).x - BigShore(uv - float2(step_.x, 0), sampler_DepthMap).x,
                                         BigShore(uv + float2(0, step_.y), sampler_DepthMap).x - BigShore(uv - float2(0, step_.y), sampler_DepthMap).x) / 3.2;
                    slope -= rise * lead * 5.2 * swellUp;
                }
                // 완전한 동그라미로 보이지 않게 자리와 세기를 조금씩 흩는다.
                float2 lap = float2(TinyNoise(p * 1.1 + _Time.y * 0.25), TinyNoise(p * 1.1 + 31.7 - _Time.y * 0.2)) - 0.5;
                float2 touch = TouchSlope(p + lap * 0.5) * lerp(0.55, 1.2, TinyNoise(p * 0.7 + 5.3));
                slope += touch * 0.6;
                float3 normal = normalize(float3(-slope.x, 1, -slope.y));

                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float eye = -TransformWorldToView(i.positionWS).z;
                float straight = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eye;
                // 플레이어 쪽을 보는 자리에서는 깊이와 상관없이 굴절을 없애 물속의 몸이 두 겹으로 갈라지지 않게 한다.
                float calm = _WaterTouchBody.w * (1 - smoothstep(2.4, 4.5, length(cross(_WaterTouchBody.xyz - _WorldSpaceCameraPos, view))));
                float2 shifted = screen + slope * lerp(0.09, 0, calm) * saturate(straight * 0.6) / (1 + far * 0.04);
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
                scatter += _ShallowColor.rgb * (light * 0.5 * lerp(0.5, 1, shadow) + _TWAmbientSky.rgb) * swellUp * 1.1;
                clear *= 1 - swellUp * 0.55;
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

                // 물결을 따라 물색이 부드럽게 어두워지고 밝아진다.
                float bend = dot(touch, normalize(view.xz + 0.0001));
                color = lerp(color, color * half3(0.5, 0.62, 0.68), smoothstep(0.015, 0.3, -bend) * 0.75);
                color = lerp(color, color * 1.18 + (_ShallowColor.rgb * light * 0.22 + _TWAmbientSky.rgb * 0.12) * lerp(1, 0.35, swamp), smoothstep(0.015, 0.3, bend) * 0.75);

                float2 drift = _Time.y * float2(0.012, 0.008);
                half froth = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p / 7.3 + drift + slope * 0.05).r, fine = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p.yx / 2.9 - drift * 2).r;
                half lace = saturate(froth * 0.75 + fine * 0.5);
                // 부서지는 앞머리는 두툼하게 하얗고, 뒤로는 레이스처럼 흩어진다
                float ragged = back + (lace - 0.5) * 0.05 + (TinyNoise(p * 0.9) - 0.5) * 0.05;
                half crash = build * smoothstep(12, 5, shore.x) * smoothstep(-0.005, 0.02, ragged) * step(back, 0.5);
                half lip = crash * smoothstep(0.15, 0.05, ragged), trail = crash * exp(-back * 6);
                // 물가에 닿은 뒤 밀려 나가는 거품
                float after = frac(BigWave(p, 0));
                half wash = strength * smoothstep(3.4, 0.2, shore.x) * smoothstep(-1.5, 0, shore.x) * (0.3 + 0.55 * exp(-after * 3.2) * BigWaveShare(p, floor(BigWave(p, 0))));
                half cover = saturate(max(lip * 1.5, max(trail * 0.95, wash)));
                cover = max(cover, smoothstep(0.3, 0.62, crest) * 0.75 * smoothstep(1.6, 3.4, depth));
                cover *= lerp(1, 0.1, swamp);
                half foam = smoothstep(1 - cover, 1.35 - cover, lace) * saturate(cover * 2);
                half3 white = _FoamColor.rgb * (light * lerp(0.35, 0.72, shadow) * saturate(0.55 + dot(normal, sun) * 0.45) + _TWAmbientSky.rgb * 0.8);
                color = lerp(color, white, foam * 0.9);

                [branch] if (swamp > 0.05)
                {
                    Weed weed = BigWeed(p, saturate(1 - under * 0.6), far);
                    Bubble bubble = BigBubbles(p);
                    half3 leaf = lerp(_WeedDark.rgb, _Weed.rgb, weed.tone) * (light * 1.25 * lerp(0.3, 1, shadow) * saturate(sun.y * 0.7 + 0.4 + weed.slope.x * 0.35) + _TWAmbientSky.rgb * 1.2);
                    color = lerp(color, leaf, weed.cover * smoothstep(0.35, 0.8, swamp) * 0.95);
                    color = lerp(color, half3(0.5, 0.55, 0.4) * (light * 0.5 + _TWAmbientSky.rgb), bubble.ring * 0.3 * swamp);
                }
                color = lerp(SampleSceneColor(screen), color, smoothstep(0, 0.1, max(under, foam * 0.05)));
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
        // 플레이어 몸에서 수면 아래에 있는 곳. 모양은 또렷하게 두고 깊을수록 물빛만 짙어진다.
        Pass
        {
            Tags { "LightMode" = "SRPDefaultUnlit" }
            ZWrite Off
            Cull Off
            Blend SrcAlpha OneMinusSrcAlpha
            Stencil { Ref 2 ReadMask 2 Comp Equal }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MapRect;
                half4 _ShallowColor, _DeepColor, _SwampColor, _FoamColor, _Weed, _WeedDark;
            CBUFFER_END
            TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 way = i.positionWS - _WorldSpaceCameraPos;
                float far = length(way), eye = -TransformWorldToView(i.positionWS).z;
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams) - eye;
                // 수면에서 몸까지 물을 지나온 길이와, 수면에서 곧장 내려간 깊이
                float thick = max(behind, 0) * far / max(eye, 0.01), sunk = thick * abs(way.y) / far;
                half swamp = smoothstep(0.3, 0.7, SAMPLE_TEXTURE2D(_DepthMap, sampler_DepthMap, (i.positionWS.xz - _MapRect.xy) / _MapRect.zw).g);
                half3 water = lerp(lerp(_ShallowColor.rgb, _DeepColor.rgb, 0.45 * saturate(sunk * 0.5)), _SwampColor.rgb, swamp);
                half3 color = water * (_MainLightColor.rgb * (0.3 + 0.45 * saturate(_MainLightPosition.y)) + _TWAmbientSky.rgb);
                half cover = lerp(0.36, 0.84, 1 - exp(-thick * 0.45 - sunk * 0.6));
                // 몸과 수면이 만나는 곳에 밝은 물띠를 두른다.
                half band = smoothstep(0.085, 0.03, sunk + (TinyNoise(i.positionWS.xz * 5 + _Time.y * 0.9) - 0.5) * 0.05);
                color = lerp(color, _FoamColor.rgb * (_MainLightColor.rgb * 0.5 + _TWAmbientSky.rgb), band * 0.6 * (1 - swamp * 0.5));
                cover = lerp(cover, 0.75, band) * smoothstep(0, 0.012, sunk);
                return half4(TinyFog(color, i.positionWS), cover);
            }
            ENDHLSL
        }
    }
}
