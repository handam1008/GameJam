Shader "WaterTouch/Piece"
{
    // 튀는 물: 물방울(0), 물보라(1). 물 셰이더(2950)보다 나중에 그려서 물의 깊이 계산에 끼어들지 않는다.
    Properties { [Enum(Drop,0,Spray,1)] _Kind("Kind", Float) = 0 }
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

            // Rotated octaves hide the grid of the noise.
            float Flow(float2 p)
            {
                const float2x2 turn = float2x2(0.8, -0.6, 0.6, 0.8);
                float sum = Noise(p) * 0.5;
                p = mul(turn, p) * 2.1 + 3.7; sum += Noise(p) * 0.27;
                p = mul(turn, p) * 2.1 + 7.1; sum += Noise(p) * 0.15;
                p = mul(turn, p) * 2.1 + 1.9; return sum + Noise(p) * 0.08;
            }

            // Round specks of different sizes, one per cell.
            half Specks(float2 p)
            {
                float2 cell = floor(p), f = p - cell;
                float size = Hash(cell + 7.7);
                float d = length(f - 0.3 - 0.4 * float2(Hash(cell), Hash(cell + 41)));
                return smoothstep(size * 0.28, size * 0.12, d) * step(0.45, size);
            }

            // Clear bead: see-through middle, denser rim, one small highlight.
            half4 Drop(float2 p, half3 water)
            {
                float r = length(p);
                half body = smoothstep(1, 0.8, r), rim = smoothstep(0.35, 0.95, r);
                half shine = smoothstep(0.34, 0.1, length(p - float2(-0.3, 0.32))), glow = smoothstep(0.7, 0.1, length(p - float2(0.25, -0.35)));
                half3 color = lerp(water * 0.9, water * 1.15, rim) + glow * 0.18 + shine;
                return half4(color, body * saturate(0.35 + rim * 0.25 + shine + glow * 0.15));
            }

            // Thrown sheet of water: torn by noise, and it breaks into fine specks as it ages.
            half4 Spray(float2 p, float seed, half life, half3 water)
            {
                float2 q = p + seed * 57;
                float2 bend = float2(Flow(q * 1.8), Flow(q * 1.8 + 19)) - 0.5;
                float r = length(p + bend * 1.3);
                float sheet = Flow(q * 3 + bend * 5);
                float dense = sheet + (1 - r) * 0.75 - 0.35;
                float torn = lerp(0.75, 0.28, life);
                half film = smoothstep(torn, torn + 0.3, dense);
                half specks = max(Specks(q * 7 + bend), Specks(q * 12 + 5)) * smoothstep(1, 0.6, length(p));
                half fade = smoothstep(1, 0.7, length(p)) * smoothstep(0, 0.35, life);
                half white = smoothstep(0.4, 0.66, Flow(q * 5 + bend * 6 + 5));
                return half4(water * lerp(0.95, 1.25, white), saturate(film * lerp(0.4, 0.8, white) + specks * 0.7) * fade);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv.xy * 2 - 1;
                half4 c = _Kind < 0.5 ? Drop(p, i.color.rgb) : Spray(p, i.uv.z, i.color.a, i.color.rgb);
                c.rgb *= lerp(0.35, 1, saturate(dot(_MainLightColor.rgb, half3(0.21, 0.72, 0.07))));
                return c;
            }
            ENDHLSL
        }
    }
}
