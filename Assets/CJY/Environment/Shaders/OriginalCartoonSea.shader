Shader "CJY/Nature/Original Water Cartoon"
{
    Properties
    {
        _DepthMap("Depth (R), Swamp (G)", 2D) = "white" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShallowColor("Shallow", Color) = (0.5,0.85,0.88,1)
        _DeepColor("Deep", Color) = (0.18,0.5,0.7,1)
        _SwampColor("Swamp", Color) = (0.25,0.42,0.45,1)
        _FoamColor("Foam", Color) = (1,1,1,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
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
            #include "OriginalWaterCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _MapRect;
                half4 _ShallowColor, _DeepColor, _SwampColor, _FoamColor;
            CBUFFER_END
            TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float2 uv = (p - _MapRect.xy) / _MapRect.zw;
                float outside = max(max(-uv.x, uv.x - 1), max(-uv.y, uv.y - 1));
                half2 map = SAMPLE_TEXTURE2D(_DepthMap, sampler_DepthMap, uv).rg;
                float depth = max(map.r * 4, smoothstep(-0.02, 0, outside) * 4);
                float wobble = TinyFbm(p * 0.5 + _Time.y * 0.08) - 0.5;

                half deep = smoothstep(0.7, 0.9, depth + wobble * 0.5) * 0.35 + smoothstep(2.2, 2.5, depth + wobble) * 0.65;
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep);
                color = lerp(color, _SwampColor.rgb, smoothstep(0.4, 0.6, map.g));
                float ripple = TinyNoise(float2(p.x * 0.35 + _Time.y * 0.12, p.y * 1.6 + wobble * 3));
                color = lerp(color, _FoamColor.rgb, smoothstep(0.86, 0.9, ripple) * 0.35);

                float tide = 0.13 + 0.05 * sin(_Time.y * 1.1 + wobble * 6);
                half foam = step(depth + wobble * 0.12, tide) + step(abs(depth + wobble * 0.15 - tide - 0.16), 0.022);
                color = lerp(color, _FoamColor.rgb, saturate(foam) * 0.85);

                color *= saturate(Luminance(GetMainLight().color));
                half alpha = lerp(0.5, 1, smoothstep(0.1, 2, depth));
                alpha = max(alpha, saturate(foam) * 0.8);
                return half4(TinyFog(color, i.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
