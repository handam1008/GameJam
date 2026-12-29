Shader "TinyWorld/Ground"
{
    Properties
    {
        _GroundMap("Ground (A = lava)", 2D) = "white" {}
        [NoScaleOffset] _SplatMap("Dirt, Sand, Paving, Pebble", 2D) = "black" {}
        [NoScaleOffset] _BiomeMap("Ash, Snow, Leaves, Shore Pebbles", 2D) = "black" {}
        [NoScaleOffset] _DetailMap("Paint (A = height)", 2DArray) = "gray" {}
        [NoScaleOffset] _DetailNormal("Paint Normal", 2DArray) = "bump" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShadowTint("Shadow Tint", Color) = (0.35,0.3,0.6,1)
        _RockColor("Rock", Color) = (0.6,0.57,0.65,1)
        [HDR] _LavaColor("Lava Glow", Color) = (1,0.5,0.2,1)
        _Shell("Shell Mountain (xz, radius)", Vector) = (0,116.8,60,0)
        _WaterLevel("Water Level", Float) = -0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MapRect, _Shell;
            half4 _ShadowTint, _RockColor, _LavaColor;
            float _WaterLevel;
        CBUFFER_END
        TEXTURE2D(_GroundMap); SAMPLER(sampler_GroundMap);
        TEXTURE2D(_SplatMap); SAMPLER(sampler_SplatMap);
        TEXTURE2D(_BiomeMap); SAMPLER(sampler_BiomeMap);
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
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
                o.color = lerp(1, c.rgb * c.rgb * 4, 0.6);
                o.height = c.a;
                o.bump = (n.xy * 2 - 1) * 0.45;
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
                half outsideShell = smoothstep(_Shell.z, _Shell.z + 2, distance(p, _Shell.xy));
                half steep = smoothstep(0.77, 0.725, flat.y + wobble * 0.08 + (paint.height - 0.5) * 0.1) * outsideShell;
                [branch] if (steep > 0.01)
                {
                    half2 side = abs(flat.xz);
                    side = side * side / max(dot(side, side), 0.001);
                    float3 q = i.positionWS + float3(wobble, wobble * 0.6, -wobble) * 2;
                    Paint x = Sample(q.zy, 9, 4), z = Sample(q.xy, 9, 4), broad = Sample(turned, 11, 5);
                    half3 rock = lerp(z.color, x.color, side.x) * lerp(0.8, 1.15, broad.color.g);
                    half3 bump = half3(z.bump.x * side.y, lerp(z.bump.y, x.bump.y, side.x), x.bump.x * side.x);
                    color = lerp(color, lerp(map.rgb, _RockColor.rgb, 0.72), steep);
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
                color *= paint.color;

                half wet = smoothstep(_WaterLevel + 0.55, _WaterLevel + 0.1, i.positionWS.y + wobble * 0.35);
                color *= lerp(1, half3(0.62, 0.6, 0.62), wet);

                half3 lit = TinyToon(color, _ShadowTint.rgb, i.positionWS, normal, i.positionCS, 0);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half shine = pow(saturate(dot(normal, normalize(view + _MainLightPosition.xyz))), 60);
                lit += smoothstep(0.35, 0.6, shine) * (wet * 0.35 + snow * 0.12) * _MainLightColor.rgb * TinyShadow(i.positionWS);
                half pulse = 0.75 + 0.25 * sin(_Time.y * 1.3 + TinyFbm(p * 0.4) * 12);
                lit += map.a * map.rgb * _LavaColor.rgb * pulse * lerp(0.7, 1.5, paint.height);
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
