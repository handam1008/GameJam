Shader "TinyWorld/Grass"
{
    Properties
    {
        _GroundMap("Ground", 2D) = "white" {}
        [NoScaleOffset] _SplatMap("Dirt, Sand, Paving, Pebble", 2D) = "black" {}
        [NoScaleOffset] _BiomeMap("Ash, Snow, Leaves, Shore Pebbles", 2D) = "black" {}
        _MapRect("Map Rect (origin, size)", Vector) = (0,0,1,1)
        _Height("Blade Height", Float) = 0.62
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #include "TinyCommon.hlsl"
            TEXTURE2D(_GroundMap); SAMPLER(sampler_GroundMap);
            TEXTURE2D(_SplatMap); SAMPLER(sampler_SplatMap);
            TEXTURE2D(_BiomeMap); SAMPLER(sampler_BiomeMap);
            Texture2D<float> _HeightMap;
            StructuredBuffer<float2> _Tiles;
            float4 _Grid;
            float4 _Clump;
            CBUFFER_START(UnityPerMaterial)
                float4 _MapRect;
                float _Height;
            CBUFFER_END

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                half3 ground : TEXCOORD2;
                half3 blade : TEXCOORD3;
            };

            float HeightAt(int2 c) { return _HeightMap.Load(int3(clamp(c, 0, int2(_Grid.yz) - 1), 0)); }

            float Ground(float2 p, out half3 normal)
            {
                float2 g = (p - _MapRect.xy) / _Grid.x;
                int2 c = floor(g);
                g -= c;
                float a = HeightAt(c), b = HeightAt(c + int2(1, 0)), d = HeightAt(c + int2(0, 1)), e = HeightAt(c + 1);
                normal = normalize(half3(lerp(a - b, d - e, g.y), _Grid.x, lerp(a - d, b - e, g.x)));
                return g.x + g.y <= 1 ? a + (b - a) * g.x + (d - a) * g.y : e + (d - e) * (1 - g.x) + (b - e) * (1 - g.y);
            }

            Varyings Vert(float3 positionOS : POSITION, float4 root : TEXCOORD0, uint id : SV_InstanceID)
            {
                Varyings o = (Varyings)0;
                uint side = (uint)_Clump.x;
                uint local = id % (side * side);
                float2 cell = _Tiles[id / (side * side)] + float2(local % side, local / side) * _Clump.y;
                float spin = TinyHash(cell * 0.71) * 6.283;
                float2 offset = root.xy - 0.5;
                offset = float2(offset.x * cos(spin) - offset.y * sin(spin), offset.x * sin(spin) + offset.y * cos(spin));
                float2 at = cell + (offset * 1.25 + 0.5) * _Clump.y;
                float dice = TinyHash(at * 7.13);

                float2 uv = (at - _MapRect.xy) / _MapRect.zw;
                half4 splat = SAMPLE_TEXTURE2D_LOD(_SplatMap, sampler_SplatMap, uv, 0);
                half4 biome = SAMPLE_TEXTURE2D_LOD(_BiomeMap, sampler_BiomeMap, uv, 0);
                half3 normal;
                float y = Ground(at, normal);
                float field = TinyFbm(at * 0.07 + 40);
                float grow = saturate(1 - dot(splat, 1) * 1.6 - biome.a) * lerp(1, 0.22, biome.r) * lerp(1, 0.5, saturate(biome.g * 1.4)) * lerp(1, 0.8, biome.b);
                grow *= smoothstep(0.71, 0.79, normal.y) * smoothstep(-0.35, -0.05, y);
                float size = step(dice, grow * 1.05) * lerp(0.55, 1, grow) * 0.85;
                float away = distance(at, _WorldSpaceCameraPos.xz);
                size *= smoothstep(_Clump.w, _Clump.w * 0.8, away);
                size *= _Height * lerp(0.5, 1.35, smoothstep(0.25, 0.75, field)) * lerp(0.65, 1.3, TinyHash(at * 3.7 + 5));
                if (size < 0.02) return o;

                float turn = root.z * 6.283 + spin;
                float2 face = float2(cos(turn), sin(turn));
                float t = positionOS.y;
                float lean = (0.18 + root.w * 0.42) * size;
                float3 p = float3(at.x, y - 0.03, at.y);
                p.xz += float2(-face.y, face.x) * positionOS.x * _Clump.z * 0.6 * lerp(1, 1.6, saturate(away / 70)) + face * lean * t * t;
                p.y += size * t * (1 - 0.18 * root.w * t);
                p += TinyWind(p, t * t * size * 0.62);
                float2 push = p.xz - _TWPlayerPos.xz;
                float d = length(push);
                float press = saturate(1.25 - d) * saturate(1.5 - abs(p.y - _TWPlayerPos.y)) * t;
                p.xz += push / max(d, 0.05) * press * 0.55;
                p.y -= press * size * 0.45;

                o.positionWS = p;
                o.positionCS = TransformWorldToHClip(p);
                o.normalWS = normalize(normal + float3(face.x, 0, face.y) * 0.22);
                o.ground = SAMPLE_TEXTURE2D_LOD(_GroundMap, sampler_GroundMap, uv, 1).rgb;
                o.ground *= lerp(0.8, 1.14, TinyFbm(at * 0.06 + 3.1)) * lerp(half3(0.84, 1, 0.92), half3(1.16, 1, 0.86), smoothstep(0.3, 0.7, TinyFbm(at * 0.11 + 21)));
                o.ground = TinyAlive(o.ground, p);
                float gust = TinyNoise(at * 0.045 - _Time.y * float2(0.42, 0.2));
                o.blade = half3(t, dice / max(grow, 0.05), smoothstep(0.55, 0.85, gust));
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half t = i.blade.x;
                half3 root = i.ground * half3(0.42, 0.5, 0.44), tip = i.ground * half3(1.12, 1.1, 0.92) + half3(0.03, 0.035, 0.01);
                half3 color = lerp(root, tip, smoothstep(0.05, 0.95, t));
                color = lerp(color, color * half3(1.22, 1.02, 0.7), smoothstep(0.55, 1, i.blade.y) * 0.45);
                color *= 1 + i.blade.z * t * 0.22;

                color = color * half3(0.8, 0.88, 0.66);
                color *= lerp(half3(1, 1, 1), half3(1.3, 1.1, 0.75), smoothstep(0.7, 1, i.blade.y) * 0.6);
                Light light = GetMainLight();
                half shadow = TinyShadow(i.positionWS) * TinyCloud(i.positionWS.xz);
                half3 normal = normalize(i.normalWS);
                half open = lerp(0.3, 1, t);
                half3 lit = color * (light.color * 1.4 * saturate(dot(normal, light.direction) * 0.8 + 0.2) * shadow + TinyAir(normal) * open);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half through = pow(saturate(dot(-view, light.direction) * 0.5 + 0.5), 4) * t * shadow;
                lit += color * light.color * half3(1.1, 1.1, 0.4) * through * 1.1;
                lit += light.color * pow(saturate(dot(normal, normalize(view + light.direction))), 20) * 0.05 * t * shadow;
                return half4(TinyFog(lit, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
