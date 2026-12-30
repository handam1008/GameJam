// CHO의 BigSwamp와 같고, 거품이 터지며 퍼지는 고리만 잘리지 않게 그린다.
Shader "Hidden/BasePlus/WaterSwamp"
{
    Properties
    {
        [NoScaleOffset] _WaveMap("Waves (slope, crest)", 2DArray) = "gray" {}
        _Water("Water", Color) = (0.085,0.105,0.034,1)
        _Murk("Murk", Color) = (0.19,0.18,0.06,1)
        _Weed("Duckweed", Color) = (0.27,0.4,0.05,1)
        _WeedDark("Duckweed Shade", Color) = (0.075,0.14,0.03,1)
        _Poison("Bubble Glow", Color) = (0.42,0.5,0.1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-49" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            ZWrite Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Water, _Murk, _Weed, _WeedDark, _Poison;
            CBUFFER_END
            TEXTURE2D_ARRAY(_WaveMap); SAMPLER(sampler_WaveMap);
            #include "WholeBubbles.hlsl"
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
                float2 p = i.positionWS.xz;
                float3 way = i.positionWS - _WorldSpaceCameraPos;
                float far = length(way);
                float3 view = -way / far;
                float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
                float eye = -TransformWorldToView(i.positionWS).z;
                float frame = frac(_Time.y * 0.05) * 64, first = floor(frame);
                float2 slope = (lerp(SAMPLE_TEXTURE2D_ARRAY(_WaveMap, sampler_WaveMap, p / 9, first).rg, SAMPLE_TEXTURE2D_ARRAY(_WaveMap, sampler_WaveMap, p / 9, fmod(first + 1, 64)).rg, frame - first) - 0.5) * 0.2;

                Bubble bubble = WholeBubbles(p);
                slope += bubble.slope;
                float straight = LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eye;
                float2 shifted = screen + slope * 0.05;
                float behind = LinearEyeDepth(SampleSceneDepth(shifted), _ZBufferParams) - eye;
                if (behind < 0) { shifted = screen; behind = straight; }
                float slant = far / max(eye, 0.01), under = max(behind, 0) * slant * saturate(view.y), thick = max(behind, 0) * slant;

                half shadow = TinyShadow(i.positionWS) * TinyCloud(p);
                half3 light = _MainLightColor.rgb;
                float3 sun = _MainLightPosition.xyz;
                half3 normal = normalize(half3(-slope.x, 1, -slope.y));
                // 뿌연 진흙물: 조금만 깊어도 바닥이 보이지 않는다
                half3 clear = exp(-half3(1.9, 1.6, 3.4) * (thick * 0.6 + under));
                float swirl = TinyFbm(p * 0.13 + float2(TinyNoise(p * 0.08 + _Time.y * 0.03), TinyNoise(p * 0.08 + 9 - _Time.y * 0.025)) * 2.4);
                half3 body = lerp(_Water.rgb, _Murk.rgb, smoothstep(0.36, 0.66, swirl));
                half3 color = SampleSceneColor(shifted) * clear + body * (light * (0.35 + 0.5 * saturate(sun.y)) * lerp(0.6, 1, shadow) + _TWAmbientSky.rgb * 1.2) * (1 - clear);

                half facing = saturate(dot(normal, view)), fresnel = 0.03 + 0.97 * pow(1 - max(facing, 0.08), 5);
                half3 sky = lerp(_TWFogColor.rgb, _TWAmbientSky.rgb * 2.2, smoothstep(0, 0.4, reflect(-view, normal).y));
                // 수면에 뜬 기름막
                half film = smoothstep(0.52, 0.68, TinyFbm(p * 0.3 + swirl * 2.2 + 40));
                half3 oil = 0.5 + 0.5 * cos(6.283 * (swirl * 2.6 + facing * 0.7) + half3(0, 2.1, 4.2));
                color = lerp(color, sky * lerp(1, 0.55 + oil * 0.7, film * 0.55), fresnel * 0.62 + film * 0.05);
                half shine = pow(saturate(dot(normal, normalize(view + sun))), 220);
                color += shine * light * shadow * 1.4;

                Weed weed = BigWeed(p, saturate(1 - under * 1.1), far);
                half3 leaf = lerp(_WeedDark.rgb, _Weed.rgb, weed.tone) * (light * 1.25 * lerp(0.3, 1, shadow) * saturate(sun.y * 0.7 + 0.4 + weed.slope.x * 0.35) + _TWAmbientSky.rgb * 1.2);
                color = lerp(color, leaf, weed.cover * (1 - bubble.ring * 0.7));
                color += _Poison.rgb * (light * 0.55 * lerp(0.5, 1, shadow) + _TWAmbientSky.rgb) * bubble.dome;
                color = lerp(color, half3(0.62, 0.64, 0.4) * (light * 0.5 + _TWAmbientSky.rgb), bubble.ring * 0.35);

                color = lerp(SampleSceneColor(screen), color, smoothstep(0, 0.07, max(under, weed.cover * 0.05)));
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
