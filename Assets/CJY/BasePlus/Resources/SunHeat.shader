Shader "BasePlus/SunHeat"
{
    // 태양팽이 둘레에서 이글거리는 바닥. 경계가 어디인지 알 수 있게 가장자리에 밝은 띠를 둔다.
    Properties { [HDR] _Hot ("Hot", Color) = (1.6, 0.85, 0.25, 1) [HDR] _Edge ("Edge", Color) = (1.5, 0.32, 0.08, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Hot, _Edge;
            CBUFFER_END
            struct Middle { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
            Middle Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
            {
                Middle o;
                o.clip = TransformObjectToHClip(position.xyz);
                o.uv = uv;
                return o;
            }
            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Noise(float2 p)
            {
                float2 i = floor(p), f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
            }
            half4 Frag(Middle i) : SV_Target
            {
                float r = length(i.uv);
                float2 way = i.uv / max(r, 0.001);
                float flame = Noise(way * 5 + float2(0, 0) + r * 3 - _Time.y * 1.3) * 0.6 + Noise(i.uv * 7 + _Time.y * 0.7) * 0.4;
                half body = smoothstep(1, 0.15, r) * (0.26 + flame * 0.44);
                half rim = smoothstep(0.8, 0.94, r + (flame - 0.5) * 0.1) * smoothstep(1, 0.95, r) * (0.45 + flame * 0.5);
                half alpha = saturate(body + rim);
                return half4(lerp(_Hot.rgb, _Edge.rgb, smoothstep(0.1, 0.95, r)), alpha);
            }
            ENDHLSL
        }
    }
}
