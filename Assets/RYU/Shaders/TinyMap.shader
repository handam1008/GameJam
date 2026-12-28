Shader "TinyWorld/Map"
{
    Properties
    {
        [PerRendererData] _MainTex("Unused", 2D) = "white" {}
        _Ground("Ground", 2D) = "white" {}
        _Depth("Water Depth (R), Swamp (G), Shade (B)", 2D) = "black" {}
        _Fog("Explored", 2D) = "black" {}
        _View("View (corner, size)", Vector) = (0,0,1,1)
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
                float _Round;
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
                half3 depth = SAMPLE_TEXTURE2D(_Depth, sampler_Depth, uv).rgb;
                half3 land = SAMPLE_TEXTURE2D(_Ground, sampler_Ground, uv).rgb * lerp(0.55, 1.45, depth.b);
                half3 water = lerp(lerp(_Shallow.rgb, _Deep.rgb, smoothstep(0, 0.7, depth.r)), _Swamp.rgb, depth.g);
                half3 color = lerp(land, water, smoothstep(0.004, 0.03, depth.r));
                half seen = smoothstep(0.15, 0.85, SAMPLE_TEXTURE2D(_Fog, sampler_Fog, uv).r) * all(uv > 0 && uv < 1);
                half4 result = lerp(_Unknown, half4(color, 1), seen);
                float edge = length(i.uv - 0.5);
                result.a *= i.color.a * lerp(1, 1 - smoothstep(0.5 - fwidth(edge) * 1.5, 0.5, edge), _Round);
                return result;
            }
            ENDHLSL
        }
    }
}
