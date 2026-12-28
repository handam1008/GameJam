Shader "TinyWorld/Water"
{
    // 물웅덩이와 용암 겸용. 셀 무늬가 흐른다.
    Properties
    {
        _BaseColor("Deep", Color) = (0.2,0.5,0.9,1)
        _LineColor("Lines", Color) = (0.8,0.95,1,1)
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,0)
        _Scale("Scale", Float) = 0.8
        _Speed("Speed", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _LineColor, _EmissionColor;
                float _Scale, _Speed;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }
            float Cells(float2 p)
            {
                float2 g = floor(p), f = frac(p);
                float a = 8, b = 8;
                for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
                {
                    float2 o = float2(x, y);
                    float2 h = float2(TinyHash(g + o), TinyHash(g + o + 31.7));
                    float d = length(o + 0.5 + 0.4 * sin(_Time.y * _Speed + 6.28 * h) - f);
                    if (d < a) { b = a; a = d; } else if (d < b) b = d;
                }
                return b - a;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz + i.positionWS.y * 0.7;
                float cells = Cells(p * _Scale);
                half lines = smoothstep(0.13, 0.07, cells);
                half3 color = lerp(_BaseColor.rgb, _LineColor.rgb, lines * 0.8 + (1 - smoothstep(0, 0.5, cells)) * 0.2);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                color += pow(1 - saturate(dot(normalize(i.normalWS), view)), 4) * 0.35;
                color += _EmissionColor.rgb * (0.35 + lines);
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
