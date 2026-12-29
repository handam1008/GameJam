Shader "TinyWorld/Glow"
{
    Properties
    {
        [HDR] _Color("Color", Color) = (1,1,1,1)
        [Enum(Dot,0,Ring,1,Trail,2,SlimeCircle,3,Spark,4)] _Shape("Shape", Float) = 0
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
                half mask;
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
                else mask = saturate(0.045 / (abs(p.x * p.y) + 0.02) - 0.35) * smoothstep(1, 0.2, r);
                half4 color = _Color * i.color;
                color.a = saturate(color.a * mask);
                return color;
            }
            ENDHLSL
        }
    }
}
