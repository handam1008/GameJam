Shader "TinyWorld/SandStorm"
{
    // 사막을 지나가는 모래폭풍. 화면의 한 점마다 눈에서 땅까지 모래가 얼마나 낀 곳을 지나는지 걸어가며 더한다
    Properties
    {
        [NoScaleOffset] _Noise("Noise", 3D) = "gray" {}
        _Lit("Lit Sand", Color) = (0.86,0.6,0.34,1)
        _Shade("Shaded Sand", Color) = (0.36,0.2,0.11,1)
        _Thick("Thickness", Float) = 0.1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-30" "IgnoreProjector" = "True" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            ZTest Always
            Cull Off
            Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Lit, _Shade;
                float _Thick;
            CBUFFER_END
            TEXTURE3D(_Noise); SAMPLER(sampler_Noise);
            // r: 폭풍이 부는 곳, g: 바위 탁상 위, b: 협곡 바닥
            TEXTURE2D(_TWStormMap);
            float4 _TWStormRect, _TWStormBand, _TWStormWay, _TWStormCalm[4];

            #define STEPS 40

            struct Varyings { float4 positionCS : SV_POSITION; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = float4(positionOS.xy, UNITY_NEAR_CLIP_VALUE, 1);
                return o;
            }

            // 보는 사람이 바위 탁상 위에 있으면 1. 그때는 폭풍이 발아래로 깔린다
            static float perch;

            float Sand(float3 p, bool fine)
            {
                float2 uv = (p.xz - _TWStormRect.xy) * _TWStormRect.zw;
                if (any(uv != saturate(uv))) return 0;
                half4 land = SAMPLE_TEXTURE2D_LOD(_TWStormMap, sampler_LinearClamp, uv, 0);
                if (land.r < 0.004) return 0;
                float2 way = _TWStormWay.xy;
                float along = dot(p.xz, way), behind = _TWStormBand.x - along, time = _Time.y;
                float head = smoothstep(130, 25, behind);
                float3 drift = float3(way.x, 0, way.y) * time * 10 + float3(0, time * lerp(1.2, 6, head), 0);
                float noise = SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, (p - drift) / float3(120, 92, 120), 0).r;
                if (fine) noise = noise * 0.68 + SAMPLE_TEXTURE3D_LOD(_Noise, sampler_Noise, (p - drift * 1.5) / 41, 0).r * 0.32;
                noise = (noise - 0.5) * 1.5;
                behind += noise * 62;
                float holy = smoothstep(120, 55, distance(p.xz, _TWStormWay.zw));
                float top = lerp(lerp(lerp(40, 19, perch), 46, holy), 66, head) + noise * lerp(13, 46, head);
                top = lerp(top, min(top, 11), land.g * (1 - head)) * _TWStormBand.z;
                float sand = smoothstep(0, 16, behind) * smoothstep(0, 60, along - _TWStormBand.y + noise * 40) * smoothstep(top, top - lerp(7, 18, head), p.y) * land.r;
                sand *= 1 - land.b * smoothstep(20, 14, p.y);
                for (int i = 0; i < 4; i++) sand *= smoothstep(_TWStormCalm[i].w * 0.55, _TWStormCalm[i].w + 0.01, distance(p, _TWStormCalm[i].xyz));
                return sand * saturate(0.8 + noise * 1.1);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 eye = _WorldSpaceCameraPos, to = ComputeWorldSpacePosition(uv, SampleSceneDepth(uv), UNITY_MATRIX_I_VP) - eye;
                perch = SAMPLE_TEXTURE2D_LOD(_TWStormMap, sampler_LinearClamp, (eye.xz - _TWStormRect.xy) * _TWStormRect.zw, 0).g;
                float far = length(to);
                float3 way = to / far;
                far = min(far, 1300);

                // 폭풍의 앞면과 뒷면, 꼭대기 사이만 본다
                float near = 0, from = dot(eye.xz, _TWStormWay.xy), run = dot(way.xz, _TWStormWay.xy);
                run = abs(run) < 1e-4 ? 1e-4 : run;
                float a = (_TWStormBand.y - 60 - from) / run, b = (_TWStormBand.x + 60 - from) / run;
                near = max(near, min(a, b));
                far = min(far, max(a, b));
                float rise = abs(way.y) < 1e-4 ? 1e-4 : way.y, roof = (112 - eye.y) / rise;
                if (rise > 0) far = min(far, roof); else near = max(near, roof);
                if (far <= near) return 0;

                float3 sun = _MainLightPosition.xyz;
                half3 light = _MainLightColor.rgb, sky = _TWAmbientSky.rgb;
                half glow = pow(saturate(dot(way, sun) * 0.5 + 0.5), 5);
                float stride = lerp(1.5, 6, saturate(near / 90)), t = near + stride * InterleavedGradientNoise(i.positionCS.xy, 0), clear = 1, met = 0;
                half3 color = 0;
                for (int k = 0; k < STEPS && t < far && clear > 0.02; k++)
                {
                    float3 p = eye + way * t;
                    float sand = Sand(p, true);
                    if (sand > 0.004)
                    {
                        // 해 쪽에 모래가 덜 끼었을수록 밝다
                        half open = saturate(0.62 + (sand - Sand(p + sun * 13, false)) * 0.95);
                        half high = saturate((p.y - 8) / 46);
                        half3 grain = lerp(_Shade.rgb, _Lit.rgb, saturate(open * 0.78 + high * 0.24));
                        half3 lit = grain * (light * (0.34 + 0.5 * open + 0.42 * glow) + sky * 0.5);
                        float thru = exp(-sand * _Thick * _TWStormBand.w * min(stride, far - t));
                        color += lit * (clear * (1 - thru));
                        met += t * clear * (1 - thru);
                        clear *= thru;
                    }
                    t += stride;
                    stride *= 1.085;
                }
                float cover = 1 - clear;
                if (cover < 0.004) return 0;
                cover = saturate(cover * 1.02);
                float f = saturate((met / max(cover, 0.01) - _TWFogParams.x) / max(0.001, _TWFogParams.y - _TWFogParams.x));
                color = lerp(color, _TWFogColor.rgb * cover, f * (2 - f) * _TWFogParams.z * 0.6);
                return half4(color, cover);
            }
            ENDHLSL
        }
    }
}
