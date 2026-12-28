Shader "TinyWorld/Glass"
{
    // 유리병과 보스 보호막. 가장자리가 빛나고 줄무늬 반사가 있다.
    Properties
    {
        _BaseColor("Body (A = opacity)", Color) = (0.8,0.95,1,0.06)
        [HDR] _RimColor("Rim", Color) = (0.9,1,1,0.7)
        _RimPower("Rim Power", Float) = 2.5
        _Streak("Streak", Range(0,1)) = 0.5
        _Hex("Hex Pattern", Range(0,1)) = 0
        _Hit("Hit", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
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
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _RimColor;
                float _RimPower, _Streak, _Hex, _Hit;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float3 positionOS : TEXCOORD2; };
            Varyings Vert(float4 positionOS : POSITION, float3 normalOS : NORMAL)
            {
                Varyings o;
                o.positionOS = positionOS.xyz;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(normalOS);
                return o;
            }
            float HexEdge(float2 p)
            {
                const float2 s = float2(1, 1.7320508);
                float4 c = floor(float4(p, p - float2(0.5, 1)) / s.xyxy) + 0.5;
                float4 h = float4(p - c.xy * s, p - (c.zw + 0.5) * s);
                float2 q = abs(dot(h.xy, h.xy) < dot(h.zw, h.zw) ? h.xy : h.zw);
                return 0.5 - max(dot(q, s * 0.5), q.x);
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half3 normal = normalize(i.normalWS);
                half fresnel = pow(1 - abs(dot(normal, view)), _RimPower);
                half streak = smoothstep(0.93, 0.97, sin(atan2(normal.z, normal.x) * 2 + 0.6)) * _Streak * 0.35 * step(abs(normal.y), 0.5);
                half4 color = _BaseColor;
                half glow = fresnel + streak;
                if (_Hex > 0)
                {
                    float2 uv = float2(atan2(i.positionOS.z, i.positionOS.x) * 3.2, i.positionOS.y * 9);
                    half edge = smoothstep(0.07, 0.02, HexEdge(uv));
                    half sweep = smoothstep(0.55, 1, sin(i.positionOS.y * 7 - _Time.y * 2.2) * 0.5 + 0.5);
                    glow += edge * _Hex * (0.25 + sweep * 0.75 + _Hit * 1.5);
                    color.a += _Hit * 0.25;
                }
                color.rgb = lerp(color.rgb, _RimColor.rgb, saturate(glow));
                color.a = saturate(color.a + glow * _RimColor.a);
                return color;
            }
            ENDHLSL
        }
    }
}
