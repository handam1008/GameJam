Shader "WaterTouch/Piece"
{
    // 튀는 물: 물방울(0), 서로 붙은 물덩어리(1), 수면에 퍼지는 고리(2). 물 셰이더(2950)보다 나중에 그려서 물의 깊이 계산에 끼어들지 않는다.
    Properties { [Enum(Drop,0,Splash,1,Ring,2)] _Kind("Kind", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-30" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float _Kind;
            CBUFFER_END
            // uv.z is the particle's own random number, so no two sprays look alike. color.a runs from 1 to 0 over its life.
            struct Varyings { float4 positionCS : SV_POSITION; float3 uv : TEXCOORD0; half4 color : TEXCOORD1; };

            Varyings Vert(float4 positionOS : POSITION, half4 color : COLOR, float3 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                o.color = color;
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(0.1031, 0.1030)); p += dot(p, p.yx + 33.33); return frac((p.x + p.y) * p.x); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }

            half Edge(float value) { float soft = max(fwidth(value), 0.004); return smoothstep(-soft, soft, value); }

            // Flat creamy drop, a touch darker underneath.
            half4 Drop(float2 p, half3 water)
            {
                return half4(water * lerp(0.86, 1, smoothstep(-0.7, 0.2, p.y)), Edge(0.9 - length(p)));
            }

            // Thrown lump of water: arms of clinging blobs that reach out, stretch thin necks and part into drops.
            half4 Splash(float2 p, float seed, half life, half3 water)
            {
                float age = 1 - life, open = 1 - life * life * life;
                float heart = 0.15 * smoothstep(0.75, 0.2, age);
                float field = heart * heart / max(dot(p, p), 0.0001);
                for (uint k = 0; k < 12; k++)
                {
                    float arm = k % 4, bead = k / 4;
                    float a = Hash(float2(arm * 7.3 + 1.1, seed * 91.7)), b = Hash(float2(k * 3.7 + 2.9, seed * 53.1));
                    float turn = 6.2832 * (arm + a * 0.8) / 4 + (b - 0.5) * 0.7;
                    float2 d = p - float2(cos(turn), sin(turn)) * open * (0.2 + 0.24 * bead) * lerp(0.6, 1.1, a);
                    float r = (0.135 - 0.025 * bead) * lerp(0.75, 1.2, b) * smoothstep(1.05, 0.4, age + (b - 0.5) * 0.3);
                    field += r * r / max(dot(d, d), 0.0001);
                }
                return half4(water * lerp(0.93, 1, smoothstep(-0.5, 0.3, p.y)), Edge(min(field - 1, (0.97 - length(p)) * 8)) * 0.95);
            }

            // One uneven circle: thick on one side, broken where it runs thin.
            float Circle(float2 p, float radius, float width, float seed, float age)
            {
                float l = length(p);
                float2 way = p / max(l, 0.001);
                float wave = Noise(way * 1.3 + seed * 37) - 0.5, turn = seed * 6.2832;
                float side = 0.5 + 0.5 * dot(way, float2(cos(turn), sin(turn)));
                float torn = smoothstep(age * 1.1 - 0.35, age * 1.1 + 0.1, Noise(way * 2.4 + seed * 61) * 0.7 + side * 0.45);
                return width * lerp(0.25, 1, side * side) * torn - abs(l - radius * (1 + wave * 0.12)) - 0.002;
            }

            half4 Ring(float2 p, float seed, half life, half3 water)
            {
                float age = 1 - life, grown = 1 - life * life, width = lerp(0.075, 0.018, grown);
                float outer = Circle(p, lerp(0.16, 0.88, grown), width, seed, age);
                float2 off = float2(cos(seed * 40), sin(seed * 40)) * 0.1;
                float inner = Circle(p - off * grown, lerp(0.06, 0.52, grown), width * 0.6, frac(seed * 7.7), age * 1.15);
                return half4(water, Edge(max(outer, inner)) * smoothstep(0, 0.2, life) * 0.92);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy * 2 - 1;
                half4 c = _Kind < 0.5 ? Drop(p, i.color.rgb) : _Kind < 1.5 ? Splash(p, i.uv.z, i.color.a, i.color.rgb) : Ring(p, i.uv.z, i.color.a, i.color.rgb);
                c.rgb *= lerp(0.35, 1, saturate(dot(_MainLightColor.rgb, half3(0.21, 0.72, 0.07))));
                return c;
            }
            ENDHLSL
        }
    }
}
