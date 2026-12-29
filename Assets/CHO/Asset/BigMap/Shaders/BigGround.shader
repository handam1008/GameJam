Shader "TinyWorld/BigGround"
{
    Properties
    {
        _GroundMap("Ground (A = lava)", 2D) = "white" {}
        [NoScaleOffset] _SplatMap("Dirt, Sand, Paving, Pebble", 2D) = "black" {}
        [NoScaleOffset] _BiomeMap("Ash, Snow, Leaves, Shore Pebbles", 2D) = "black" {}
        [NoScaleOffset] _FeatureMap("Poison, Ice, Strata, Upness", 2D) = "black" {}
        [NoScaleOffset] _DetailMap("Paint (A = height)", 2DArray) = "gray" {}
        [NoScaleOffset] _DetailNormal("Paint Normal", 2DArray) = "bump" {}
        [NoScaleOffset] _ShoreMap("Shore Distance, Wave Strength", 2D) = "black" {}
        [NoScaleOffset] _FoamMap("Foam", 2D) = "black" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _RockColor("Rock (A = share)", Color) = (0.6,0.57,0.65,0.15)
        [HDR] _LavaColor("Lava Glow", Color) = (1,0.5,0.2,1)
        _City("Undersea City (xz, radius)", Vector) = (0,0,0,0)
        _WaterLevel("Water Level", Float) = -0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "Assets/RYU/Shaders/TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MapRect, _City;
            half4 _RockColor, _LavaColor;
            float _WaterLevel;
        CBUFFER_END
        TEXTURE2D(_GroundMap); SAMPLER(sampler_GroundMap);
        TEXTURE2D(_SplatMap); SAMPLER(sampler_SplatMap);
        TEXTURE2D(_BiomeMap); SAMPLER(sampler_BiomeMap);
        TEXTURE2D(_FeatureMap);
        TEXTURE2D(_FoamMap);
        #include "BigShore.hlsl"
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 cliff : TEXCOORD0; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; half cliff : TEXCOORD2; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.cliff = v.cliff.x;
            return o;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            struct Paint { half3 color; half height; half2 bump; };

            Paint Sample(float2 p, float size, float layer)
            {
                float2 uv = p / size, dx = ddx(uv) + float2(0.012, 0), dy = ddy(uv) + float2(0, 0.012);
                half4 c = SAMPLE_TEXTURE2D_ARRAY_GRAD(_DetailMap, sampler_DetailMap, uv, layer, dx, dy);
                half3 n = SAMPLE_TEXTURE2D_ARRAY_GRAD(_DetailNormal, sampler_DetailNormal, uv, layer, dx, dy).rgb;
                Paint o;
                o.color = c.rgb * c.rgb * 4;
                o.height = c.a;
                o.bump = (n.xy * 2 - 1) * 0.9;
                return o;
            }

            // 절벽은 가까이에서 보므로 뭉개지 않고 또렷하게 읽는다
            Paint Sharp(float2 p, float size, float layer)
            {
                float2 uv = p / size;
                half4 c = SAMPLE_TEXTURE2D_ARRAY(_DetailMap, sampler_DetailMap, uv, layer);
                half3 n = SAMPLE_TEXTURE2D_ARRAY(_DetailNormal, sampler_DetailNormal, uv, layer).rgb;
                Paint o;
                o.color = c.rgb * c.rgb * 4;
                o.height = c.a;
                o.bump = n.xy * 2 - 1;
                return o;
            }

            void Stack(inout Paint sum, inout half top, inout half total, Paint next, half weight)
            {
                half rise = weight * (0.35 + next.height);
                half share = saturate((rise - top) * 5 + 0.5) * step(0.004, weight);
                sum.color = lerp(sum.color, next.color, share);
                sum.bump = lerp(sum.bump, next.bump, share);
                sum.height = lerp(sum.height, next.height, share);
                top = max(top, rise);
                total = max(total, share);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                half3 flat = normalize(i.normalWS);
                float2 uv = (p - _MapRect.xy) / _MapRect.zw;
                float2 drift = float2(TinyNoise(p * 0.7), TinyNoise(p * 0.7 + 17)) - 0.5;
                half4 map = SAMPLE_TEXTURE2D(_GroundMap, sampler_GroundMap, uv);
                half4 splat = SAMPLE_TEXTURE2D(_SplatMap, sampler_SplatMap, uv + drift * 1.1 / _MapRect.zw);
                half4 biome = SAMPLE_TEXTURE2D(_BiomeMap, sampler_BiomeMap, uv + drift * 3 / _MapRect.zw);
                half4 feature = SAMPLE_TEXTURE2D(_FeatureMap, sampler_BiomeMap, uv + drift * 0.6 / _MapRect.zw);
                half poison = smoothstep(0.35, 0.65, feature.r), ice = smoothstep(0.35, 0.65, feature.g);
                float2 turned = float2(p.x * 0.83 - p.y * 0.56, p.x * 0.56 + p.y * 0.83);
                half meadow = saturate(1 - dot(splat, 1));

                Paint paint = Sample(turned, 4.2, 0);
                half top = meadow * (0.35 + paint.height), total = 1;
                [branch] if (biome.r > 0.01) Stack(paint, top, total, Sample(turned, 5.5, 9), biome.r * (1 - splat.b));
                [branch] if (biome.b > 0.01) Stack(paint, top, total, Sample(p, 3.4, 10), biome.b * meadow);
                [branch] if (splat.r > 0.01) Stack(paint, top, total, Sample(turned, 3.6, 1), splat.r * (1 - biome.r));
                [branch] if (splat.g > 0.01) Stack(paint, top, total, Sample(p, 6.5, 2), splat.g);
                [branch] if (splat.a > 0.01) Stack(paint, top, total, Sample(turned, 7.5, 5), splat.a);
                [branch] if (splat.b > 0.01) Stack(paint, top, total, Sample(turned, 4.8, 3), splat.b);
                [branch] if (biome.a > 0.01) Stack(paint, top, total, Sample(p, 3.2, 11), biome.a);

                float blotch = TinyFbm(p * 0.06 + 3.1), speck = TinyFbm(p * 0.5);
                half3 color = map.rgb * lerp(0.8, 1.14, blotch) * lerp(0.92, 1.07, speck);
                half3 normal = normalize(flat + half3(paint.bump.x, 0, paint.bump.y) * 0.85);

                float wobble = TinyFbm(p * 0.35) - 0.5;
                // 삼각형 무늬가 드러나는 꼭짓점 법선 대신 구워 둔 가파름을 쓴다
                half upness = lerp(flat.y, SAMPLE_TEXTURE2D(_FeatureMap, sampler_BiomeMap, uv).a, 0.85);
                // 잘게 나눈 절벽은 제 모양을 그대로 믿는다. 위에서 내려다본 그림이 벽에 길게 늘어지지 않게
                half wall = saturate(i.cliff * 2.5);
                upness = lerp(upness, flat.y + 0.04, wall);
                half steep = smoothstep(0.75, 0.69, upness + wobble * 0.14 + (paint.height - 0.5) * 0.12);
                [branch] if (steep > 0.01)
                {
                    half2 side = abs(flat.xz);
                    side = side * side / max(dot(side, side), 0.001);
                    side = side * side / max(dot(side, side), 0.001);
                    float3 q = i.positionWS + float3(wobble, wobble * 0.6, -wobble) * 0.8;
                    Paint x = Sharp(q.zy, 7, 4), z = Sharp(q.xy, 7, 4);
                    half broad = TinyFbm(float2(p.x + p.y, i.positionWS.y * 1.4) * 0.16);
                    half3 rock = lerp(z.color, x.color, side.x) * lerp(0.78, 1.2, broad);
                    half3 bump = half3(z.bump.x * side.y, lerp(z.bump.y, x.bump.y, side.x), x.bump.x * side.x);
                    // 벽 색은 둘레 땅의 색을 넓게 섞어 쓴다. 그대로 쓰면 위아래로 줄이 간다
                    half3 around = SAMPLE_TEXTURE2D_LOD(_GroundMap, sampler_GroundMap, uv, 3.5).rgb;
                    half3 stone = lerp(map.rgb, around, wall);
                    // 절벽 색은 땅 그림에서 오고, 높이를 따라 지층 띠가 진다
                    float layer = i.positionWS.y * 0.62 + wobble * 1.6 + TinyNoise(p * 0.045) * 3;
                    half band = smoothstep(0.25, 0.42, abs(frac(layer) - 0.5) * 2) * 0.5 + smoothstep(0.55, 0.62, frac(layer * 0.37 + 0.2)) * 0.5;
                    color = lerp(color, lerp(stone, _RockColor.rgb * dot(stone, 0.5), lerp(_RockColor.a, 0.55, wall)), steep);
                    color *= lerp(1, lerp(half3(0.66, 0.6, 0.62), half3(1.2, 1.14, 1.06), band), steep * feature.b);
                    paint.color = lerp(paint.color, rock, steep);
                    normal = normalize(lerp(normal, flat + bump * 1.1, steep));
                }
                half snow = biome.g * smoothstep(0.62, 0.82, normal.y + (paint.height - 0.5) * 0.35) * smoothstep(0.2, 0.55, biome.g + speck * 0.5 - 0.2);
                [branch] if (snow > 0.01)
                {
                    Paint cover = Sample(p, 9, 8);
                    color = lerp(color, half3(0.66, 0.75, 0.9), snow);
                    paint.color = lerp(paint.color, cover.color, snow);
                    normal = normalize(lerp(normal, flat + half3(cover.bump.x, 0, cover.bump.y) * 0.5, snow));
                }
                color *= lerp(paint.color, 1, saturate(poison + ice * 0.85));
                [branch] if (poison > 0.01)
                {
                    // 독 웅덩이: 천천히 도는 보라 물결과 터지는 거품
                    float2 flow = p * 0.42 + float2(TinyNoise(p * 0.22 + _Time.y * 0.12), TinyNoise(p * 0.22 - _Time.y * 0.1)) * 1.8;
                    float swirl = TinyFbm(flow);
                    float2 cell = floor(p * 0.55), spot = frac(p * 0.55) - 0.5 - (float2(TinyHash(cell), TinyHash(cell + 31)) - 0.5) * 0.5;
                    float age = frac(_Time.y * 0.22 + TinyHash(cell + 7)), ring = smoothstep(0.045, 0, abs(length(spot) - age * 0.26)) * (1 - age);
                    color = lerp(color, map.rgb * lerp(0.75, 1.5, smoothstep(0.42, 0.58, swirl)) + ring * half3(0.35, 0.18, 0.5), poison);
                    normal = normalize(lerp(normal, half3(swirl - 0.5, 1.6, TinyNoise(flow + 9) - 0.5), poison));
                }
                normal = normalize(lerp(normal, flat, ice * 0.8));

                float up = i.positionWS.y - _WaterLevel, foam = 0, film = 0;
                half wet = smoothstep(0.55, 0.1, up + wobble * 0.35) * smoothstep(-7, -2, i.positionWS.y);
                // 모래밭을 타고 올라왔다 빠지는 얇은 물과 거품
                [branch] if (up > -0.3 && up < 1.3)
                {
                    float strength = BigShore(uv, sampler_BiomeMap).y;
                    [branch] if (strength > 0.03)
                    {
                        float phase = BigWave(p, 0), age = frac(phase), part = BigWaveShare(p, floor(phase));
                        float reach = strength * (0.12 + 0.62 * part) * smoothstep(0, 0.22, age) * smoothstep(1, 0.3, age) + (TinyNoise(p * 0.8) - 0.5) * 0.07;
                        float lace = SAMPLE_TEXTURE2D(_FoamMap, sampler_DetailMap, p / 5.1).r * 0.75 + SAMPLE_TEXTURE2D(_FoamMap, sampler_DetailMap, p.yx / 2.3).r * 0.5;
                        film = smoothstep(0, 0.03, reach - up);
                        half rim = smoothstep(0.1, 0.02, abs(reach - up - 0.03)) * smoothstep(1, 0.55, age);
                        half cover = saturate(rim * 1.1 + film * (1 - age) * 0.62);
                        foam = smoothstep(1 - cover, 1.3 - cover, lace) * saturate(cover * 2) * smoothstep(0.02, 0.2, strength);
                        wet = max(wet, smoothstep(strength * 0.95 + 0.12, strength * 0.55, up + wobble * 0.2));
                    }
                }
                color *= lerp(1, half3(0.62, 0.6, 0.62), wet);
                color = lerp(color, color * half3(0.72, 0.9, 0.92) + half3(0, 0.015, 0.02), film);
                normal = normalize(lerp(normal, half3(0, 1, 0), film * 0.8));
                color = lerp(color, 0.86, foam);

                color = lerp(TinyAlive(color, i.positionWS), color, saturate(steep + wet));
                half3 lit = TinyLit(color, i.positionWS, normal, i.positionCS, 0.18);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half shine = pow(saturate(dot(normal, normalize(view + _MainLightPosition.xyz))), 60);
                lit += smoothstep(0.35, 0.6, shine) * (wet * 0.35 + film * 0.6 + snow * 0.12 + poison * 0.9 + ice * 0.8) * _MainLightColor.rgb * TinyShadow(i.positionWS);
                half pulse = 0.75 + 0.25 * sin(_Time.y * 1.3 + TinyFbm(p * 0.4) * 12);
                // 용암 둘레의 달궈진 땅
                lit += map.a * map.a * _LavaColor.rgb * pulse * lerp(1.3, 0.35, paint.height);
                // 물속에서 볼 때 바닥에 어리는 햇살 그물. 도시의 공기 방울 안에는 없다
                [branch] if (_WorldSpaceCameraPos.y < _WaterLevel && i.positionWS.y < _WaterLevel)
                {
                    float2 q = p * 0.3 + flat.xz;
                    float net = abs(TinyNoise(q + _Time.y * 0.35) - TinyNoise(q * 1.3 + 11 - _Time.y * 0.28));
                    half dry = smoothstep(_City.z, _City.z - 2, distance(p, _City.xy));
                    lit += map.rgb * smoothstep(0.09, 0, net) * exp(i.positionWS.y * 0.045) * 0.75 * saturate(flat.y) * (1 - dry) * half3(0.7, 1, 1);
                }
                return half4(TinyFog(lit, i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            float4 ShadowVert(Attributes v) : SV_POSITION { return TinyShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS)); }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
