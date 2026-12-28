// 필드 바다(TinySea)의 얕은 물·깊은 물·거품 규칙을 비바리움 물에 그대로 쓴다.
Shader "CJY/PlusWater"
{
    Properties
    {
        _ShallowColor("Shallow", Color) = (0.532,0.823,0.824,1)
        _DeepColor("Deep", Color) = (0.266,0.576,0.881,1)
        _FoamColor("Foam", Color) = (1,0.957,0.878,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 positionOS : TEXCOORD1; float4 color : TEXCOORD2; float2 flow : TEXCOORD3; float up : TEXCOORD4; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(o.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color;
                o.flow = clamp(v.uv, -2, 2);
                o.up = v.normalOS.y;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionOS.xz;
                float depth = i.color.r * 2;
                float up = saturate(i.up);
                float wobble = TinyFbm(p * 1.6 + _Time.y * 0.1) - 0.5;
                half deep = smoothstep(0.25, 0.33, depth + wobble * 0.25) * 0.45 + smoothstep(0.62, 0.72, depth + wobble * 0.3) * 0.4;
                half3 color = lerp(_ShallowColor.rgb, _DeepColor.rgb, deep);
                float2 q = p - i.flow * frac(_Time.y * 0.5) * 0.4;
                float ripple = TinyNoise(float2(q.x * 1.3 + _Time.y * 0.2, q.y * 5 + wobble * 3));
                color = lerp(color, _FoamColor.rgb, smoothstep(0.84, 0.88, ripple) * 0.4 * up);
                float tide = 0.05 + 0.015 * sin(_Time.y * 1.1 + wobble * 6);
                half foam = step(0.002, depth) * step(depth + wobble * 0.04, tide);
                foam = max(foam, smoothstep(0.55, 0.65, i.color.g + wobble * 0.5)) * up;
                color = lerp(color, _FoamColor.rgb, foam * 0.85);
                half alpha = max(lerp(0.5, 0.9, smoothstep(0.05, 0.9, depth)), foam * 0.8);
                return half4(TinyFog(color, i.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
