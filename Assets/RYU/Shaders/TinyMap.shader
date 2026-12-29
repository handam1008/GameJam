Shader "TinyWorld/Map"
{
    Properties
    {
        [PerRendererData] _MainTex("Unused", 2D) = "white" {}
        _Ground("Ground", 2D) = "white" {}
        _Depth("Water Depth (R), Swamp (G), Shade (B)", 2D) = "black" {}
        _Fog("Explored", 2D) = "black" {}
        _View("View (corner, size)", Vector) = (0,0,1,1)
        _Illustrated("Illustrated atlas", Float) = 0
        _Round("Round", Float) = 0
        _Shallow("Shallow Water", Color) = (0.5,0.8,0.8,1)
        _Deep("Deep Water", Color) = (0.25,0.5,0.6,1)
        _Swamp("Swamp Water", Color) = (0.25,0.4,0.35,1)
        _Unknown("Unexplored", Color) = (0.13,0.12,0.18,0.9)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" }
        Cull Off ZWrite Off ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _View;
                half4 _Shallow, _Deep, _Swamp, _Unknown;
                float _Round, _Illustrated;
            CBUFFER_END
            TEXTURE2D(_Ground); SAMPLER(sampler_Ground);
            TEXTURE2D(_Depth); SAMPLER(sampler_Depth);
            TEXTURE2D(_Fog); SAMPLER(sampler_Fog);
            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; half4 color : COLOR; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.uv = v.uv;
                o.color = v.color;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = _View.xy + i.uv * _View.zw;
                half3 color = SAMPLE_TEXTURE2D(_Ground, sampler_Ground, uv).rgb;
                if (_Illustrated < 0.5)
                {
                    half3 depth = SAMPLE_TEXTURE2D(_Depth, sampler_Depth, uv).rgb;
                    half3 water = lerp(lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0, 0.7, depth.r)), _Swamp.rgb, depth.g);
                    color = lerp(color * lerp(0.55, 1.45, depth.b), water, smoothstep(0.004, 0.03, depth.r));
                }

                float fog = SAMPLE_TEXTURE2D(_Fog, sampler_Fog, uv).r;
                float border = min(min(uv.x, uv.y), min(1 - uv.x, 1 - uv.y));
                float seen = smoothstep(0.12, 0.88, fog) * smoothstep(0, fwidth(border) + 0.0001, border);
                half3 sea = lerp(half3(0.009, 0.029, 0.085), half3(0.018, 0.087, 0.222), saturate(uv.y));
                float2 grid = abs(frac(uv * 12 + 0.5) - 0.5);
                float2 width = max(fwidth(uv) * 12, 0.0001);
                sea += 0.012 * (1 - saturate(min(grid.x / width.x, grid.y / width.y)));
                half4 result = half4(lerp(sea, color, seen), 1);
                result.rgb += half3(0.12, 0.39, 0.40) * (4 * seen * (1 - seen));
                float edge = length(i.uv - 0.5);
                float rim = lerp(min(min(i.uv.x, i.uv.y), min(1 - i.uv.x, 1 - i.uv.y)), 0.5 - edge, _Round);
                float pixels = rim / max(fwidth(rim), 0.00001);
                result.rgb = lerp(half3(0.025, 0.022, 0.074), result.rgb, smoothstep(3, 5, pixels));
                result.rgb = lerp(result.rgb, half3(1, 0.72, 0.30), 1 - smoothstep(0.5, 1.5, abs(pixels - 2.2)));
                result.a *= i.color.a * lerp(1, 1 - smoothstep(0.5 - fwidth(edge) * 1.5, 0.5, edge), _Round);
                return result;
            }
            ENDHLSL
        }
    }
}
