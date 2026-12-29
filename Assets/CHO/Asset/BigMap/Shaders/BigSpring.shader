Shader "TinyWorld/BigSpring"
{
    // 온천물: 얕은 가장자리는 돌이 비치고 가운데로 갈수록 뽀얀 청록이 된다. 바닥에서 방울이 올라와 동그랗게 번진다
    Properties
    {
        [NoScaleOffset] _WaveMap("Waves (slope, crest)", 2DArray) = "gray" {}
        [NoScaleOffset] _FoamMap("Foam", 2D) = "black" {}
        _Shallow("Shallow", Color) = (0.48,0.9,0.84,1)
        _Deep("Deep", Color) = (0.03,0.46,0.52,1)
        _Milk("Milk", Color) = (0.82,0.97,0.94,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-48" }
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
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep, _Milk;
            CBUFFER_END
            TEXTURE2D_ARRAY(_WaveMap); SAMPLER(sampler_WaveMap);
            TEXTURE2D(_FoamMap); SAMPLER(sampler_FoamMap);
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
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

            // xy: 물결의 기울기, z: 올라오는 방울, w: 터진 자리에서 번지는 고리
            float4 Rise(float2 p)
            {
                float4 all = 0;
                float2 g = p / 1.15, cell = floor(g);
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 c = cell + float2(x, y);
                    float pick = TinyHash(c), clock = _Time.y * (0.22 + 0.16 * pick) + pick * 9, turn = floor(clock), t = clock - turn;
                    float2 at = (c + 0.2 + 0.6 * float2(TinyHash(c + turn * 13), TinyHash(c + turn * 13 + 57))) * 1.15, to = p - at;
                    float d = length(to), size = 0.035 + 0.05 * TinyHash(c + 91);
                    float up = smoothstep(0, 0.3, t) * step(t, 0.36), after = saturate((t - 0.36) / 0.64);
                    all.z += up * smoothstep(size, size * 0.7, d);
                    all.xy += up * smoothstep(size * 1.05, size * 0.5, d) * to / size * 0.5;
                    float near = (d - after * 0.62) / 0.05, ring = exp(-near * near) * (1 - after) * step(0.001, after);
                    all.w += ring;
                    all.xy += to / max(d, 0.01) * ring * -near * 0.3;
                }
                return all;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float3 way = i.positionWS - _WorldSpaceCameraPos;
                float far = length(way);
                float3 view = -way / far, sun = _MainLightPosition.xyz;
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float eye = -TransformWorldToView(i.positionWS).z;
                half shadow = TinyShadow(i.positionWS) * TinyCloud(p);
                half3 light = _MainLightColor.rgb;
                // 잿불 분지의 붉은 빛 아래에서도 물은 제 색을 지킨다
                half3 lit = light * (0.32 + 0.42 * saturate(sun.y)) * lerp(0.6, 1, shadow) + _TWAmbientSky.rgb * 0.9;
                lit = lerp(lit, Luminance(lit), 0.55) + 0.16;

                // 대나무에서 떨어지는 물줄기
                [branch] if (abs(i.normalWS.y) < 0.72)
                {
                    half facing = abs(dot(normalize(i.normalWS), view));
                    float side = atan2(i.normalWS.x, i.normalWS.z);
                    float run = TinyNoise(float2(side * 2.2, i.positionWS.y * 2.4 + _Time.y * 4.6)) * 0.6 + TinyNoise(float2(side * 5.3, i.positionWS.y * 5 + _Time.y * 7)) * 0.4;
                    half3 behind = SampleSceneColor(screen + (run - 0.5) * 0.02);
                    half3 stream = lerp(behind * _Shallow.rgb, lerp(_Shallow.rgb, _Milk.rgb, run) * lit * 1.25, saturate(0.32 + smoothstep(0.42, 0.7, run) * 0.5 + pow(1 - facing, 2) * 0.4));
                    return half4(TinyFog(stream, i.positionWS), 1);
                }

                float3 swell = Wave(p, 7.5, float2(0.96, 0.28), 0.6), ripple = Wave(p, 2.7, float2(0.34, 0.94), 0.9);
                float4 rise = Rise(p) * saturate(1.6 - far * 0.03);
                float2 slope = (swell.xy * 0.4 + ripple.xy * 0.3) * saturate(1.5 - far * 0.012) + rise.xy;
                half3 normal = normalize(half3(-slope.x, 1, -slope.y));

                float straight = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eye;
                float2 shifted = screen + slope * 0.07 * saturate(straight * 1.5) / (1 + far * 0.05);
                float behindEye = LinearEyeDepth(SampleSceneDepth(shifted), _ZBufferParams) - eye;
                if (behindEye < 0) { shifted = screen; behindEye = straight; }
                float slant = far / max(eye, 0.01), thick = max(behindEye, 0) * slant, under = thick * saturate(view.y);

                half3 clear = exp(-half3(3.3, 0.95, 0.85) * (thick * 0.3 + under));
                half3 bottom = SampleSceneColor(shifted);
                float net = Wave(p + slope, 2.6, float2(0.6, 0.8), 1).z + Wave(p, 1.7, float2(-0.28, 0.96), 1.2).z;
                bottom *= 1 + smoothstep(0.1, 0.7, net) * 1.3 * smoothstep(0.02, 0.2, under) * exp(-under * 1.2);

                // 광물이 풀려 뽀얗게 도는 결
                float2 curl = float2(TinyNoise(p * 0.42 + _Time.y * 0.07), TinyNoise(p * 0.42 + 19 - _Time.y * 0.06)) * 2.2;
                half milk = smoothstep(0.42, 0.74, TinyFbm(p * 0.62 + curl));
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0.08, 0.6, under));
                body = lerp(body, _Milk.rgb, milk * 0.34);
                half3 color = bottom * clear + body * lit * 1.12 * (1 - clear);

                half fresnel = 0.02 + 0.98 * pow(1 - max(saturate(dot(normal, view)), 0.09), 5);
                float3 bounce = reflect(-view, normal);
                half3 sky = lerp(_TWFogColor.rgb, _TWAmbientSky.rgb * 2.4, smoothstep(0, 0.4, abs(bounce.y)));
                color = lerp(color, sky, fresnel * 0.6);
                float3 middle = normalize(view + sun);
                color += pow(saturate(dot(normal, middle)), 260) * light * shadow * 1.5;

                // 돌 둘레의 잔거품과 방울
                float2 drift = _Time.y * float2(0.02, 0.014);
                half lace = SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p / 2.6 + drift + slope * 0.1).r * 0.7 + SAMPLE_TEXTURE2D(_FoamMap, sampler_FoamMap, p.yx / 1.1 - drift * 1.7).r * 0.5;
                half edge = smoothstep(0.24, 0.02, under + (TinyNoise(p * 1.6 + _Time.y * 0.25) - 0.5) * 0.12);
                half foam = saturate(smoothstep(0.75 - edge * 0.62, 1.15 - edge * 0.5, lace + edge * 0.35)) * edge;
                half3 white = _Milk.rgb * lit * 1.35;
                color = lerp(color, white, foam * 0.8);
                color = lerp(color, white, saturate(rise.w * 0.28));
                color = lerp(color, lerp(body, _Milk.rgb, 0.65) * lit * 1.4, saturate(rise.z) * 0.55);

                color = lerp(SampleSceneColor(screen), color, smoothstep(0, 0.05, under));
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
