Shader "TinyWorld/Glow"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1,1,1,1)
        [Enum(Dot,0,Ring,1,Trail,2,SlimeCircle,3,Cloud,4,Bead,5)] _Shape("Shape", Float) = 0
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend("Dst Blend", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha [_DstBlend]
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Shape, _DstBlend;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                o.color = color;
                return o;
            }
            float Band(float r, float at, float width) { return smoothstep(width, width * 0.4, abs(r - at)); }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv * 2 - 1;
                float r = length(p);
                half mask, tone = 1;
                if (_Shape < 0.5) mask = smoothstep(1, 0.55, r) * 0.75 + smoothstep(0.55, 0.1, r) * 0.6;
                else if (_Shape < 1.5) mask = smoothstep(0.6, 0.9, r) * smoothstep(1, 0.93, r);
                else if (_Shape < 2.5) mask = pow(saturate(1 - abs(p.y)), 1.3);
                else if (_Shape < 3.5)
                {
                    float coil = r * 2.7 - (atan2(p.y, p.x) - _Time.y * 0.3) / 6.28318;
                    float lane = abs(frac(coil) - 0.5) * 2;
                    float width = 0.34 + 0.07 * sin(coil * 9);
                    float slime = smoothstep(width, width * 0.7, lane) * smoothstep(0.03, 0.12, r) * smoothstep(0.92, 0.84, r);
                    mask = slime * (0.4 + 0.45 * smoothstep(0, width * 0.8, lane)) + Band(r, 0.95, 0.035) * 0.9 + smoothstep(1, 0, r) * 0.1;
                    mask *= step(r, 1);
                }
                else if (_Shape > 4.5) mask = smoothstep(0.66, 0.56, r) * (0.78 + 0.22 * smoothstep(0.34, 0.26, r));
                else
                {
                    float2 at = p * 2.3 + 30 + i.color.a * float2(17, 11);
                    float lump = TinyNoise(at) * 0.65 + TinyNoise(at * 2.3 + 5) * 0.35;
                    float edge = r + (0.5 - lump) * 0.62;
                    mask = smoothstep(0.7, 0.44, edge);
                    tone = lerp(0.84, 1.04, smoothstep(0.48, 0.3, edge));
                }
                half4 color = _Color * i.color;
                color.rgb *= tone;
                color.a = saturate(color.a * mask);
                return color;
            }
            ENDHLSL
        }
    }
}
