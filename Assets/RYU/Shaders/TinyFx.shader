Shader "TinyWorld/Fx"
{
    Properties
    {
        _MainTex("Sheet", 2D) = "white" {}
        [HDR] _Color("Color", Color) = (1,1,1,1)
        _Shade("Shade", Color) = (0.62,0.52,0.78,1)
        [Enum(Sheet,0,Shock,1,Snail,2,Trail,3)] _Shape("Shape", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "TinyCommon.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            CBUFFER_START(UnityPerMaterial)
                float4 _MainTex_ST;
                half4 _Color, _Shade;
                float _Shape;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float4 uv : TEXCOORD0; half4 color : TEXCOORD1; float depth : TEXCOORD2; };

            Varyings Vert(float4 positionOS : POSITION, float4 uv : TEXCOORD0, half4 color : COLOR)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                o.color = color;
                o.depth = o.positionCS.w;
                return o;
            }

            half Cut(float inside)
            {
                return saturate(inside / max(fwidth(inside), 1e-4) + 0.5);
            }

            half2 Shock(float2 p, float age, float seed)
            {
                float r = length(p);
                float2 way = p / max(r, 1e-4);
                float rough = TinyFbm(way * 3.1 + seed * 40 + 20);
                float fine = TinyNoise(way * 11 + seed * 90 + 60);
                float outer = 0.93 + (rough - 0.5) * 0.1;
                float width = lerp(0.3, 0.035, sqrt(age)) * (0.45 + rough * 1.1);
                float body = min(outer - r, r - (outer - width));
                float torn = fine * 0.65 + rough * 0.35 - smoothstep(0.35, 1, age) * 0.95;
                half shape = Cut(min(body, (torn + 0.12) * 0.2));
                return half2(lerp(0.5, 1, Cut(r - (outer - width * 0.42))), shape);
            }

            half2 Snail(float2 p, float age, float seed)
            {
                float r = length(p);
                float angle = atan2(p.y, p.x) / 6.28318;
                float coil = r * 2.6 - angle - age * 0.5;
                float lane = abs(frac(coil) - 0.5) * 2;
                float along = floor(coil) + angle;
                float rough = TinyNoise(float2(along * 14, seed * 50 + 9));
                float drawn = saturate(age * 5);
                float inner = min((0.4 + rough * 0.16 - lane) * 0.16, min(r - 0.09, 0.8 * drawn - r));
                float rim = 0.045 * (0.6 + rough * 0.8) - abs(r - 0.92 * drawn);
                float gone = TinyFbm(p * 4 + seed * 30 + 30) - smoothstep(0.72, 1, age) * 1.05;
                half shape = Cut(min(max(inner, rim), (gone + 0.02) * 0.25));
                return half2(lerp(0.4, 0.75, Cut(rim)), shape);
            }

            half2 Trail(float2 uv)
            {
                float side = abs(uv.y * 2 - 1);
                float torn = TinyNoise(float2(uv.x * 9, uv.y * 3 + 40)) * uv.x;
                return half2(lerp(0.5, 1, Cut(0.4 - uv.x * 0.4 - side)), Cut(0.92 - torn * 1.2 - side));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                half2 shape;
                if (_Shape < 0.5) shape = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).ra;
                else if (_Shape < 1.5) shape = Shock(i.uv.xy * 2 - 1, i.uv.z, i.uv.w);
                else if (_Shape > 2.5) shape = Trail(i.uv.xy);
                else shape = Snail(i.uv.xy * 2 - 1, i.uv.z, i.uv.w);
                half3 base = i.color.rgb * _Color.rgb;
                half3 dark = base * _Shade.rgb;
                half cool = saturate(i.color.b * 2.5);
                half3 pale = half3(1, lerp(0.8, 0.97, cool), lerp(0.32, 0.89, cool)) * _Color.rgb;
                half3 light = lerp(base, pale, 0.72 * saturate(max(base.r, max(base.g, base.b)) * 2.2));
                half3 color = shape.x < 0.5 ? lerp(dark, base, shape.x * 2) : lerp(base, light, shape.x * 2 - 1);
                half near = _Shape < 0.5 ? saturate((i.depth - 0.8) * 0.8) : 1;
                return half4(color, shape.y * i.color.a * _Color.a * near);
            }
            ENDHLSL
        }
    }
}
