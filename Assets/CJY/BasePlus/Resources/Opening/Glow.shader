// 시작 연출의 불똥, 섬광, 도는 프로펠러. 그림 없이 모양을 만든다.
Shader "BasePlus/OpeningGlow"
{
    Properties
    {
        [KeywordEnum(Spark, Flash, Spin)] _Shape ("모양", Float) = 0
        [HDR] _Tint ("색", Color) = (6, 2.4, 0.6, 1)
        _Cover ("뒤를 가리는 정도", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+10" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma shader_feature_local _SHAPE_SPARK _SHAPE_FLASH _SHAPE_SPIN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _Tint;
                float _Cover;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(i.positionOS.xyz);
                o.color = i.color;
                o.uv = i.uv * 2 - 1;
                return o;
            }

            half4 frag(Varyings i) : SV_Target
            {
                float r = length(i.uv);
                #if defined(_SHAPE_SPIN)
                    // 날개가 빨라 원판처럼 번져 보인다. 결을 조금 남겨 돌고 있음을 알린다.
                    float turn = atan2(i.uv.y, i.uv.x);
                    half a = smoothstep(1, 0.94, r) * smoothstep(0.1, 0.2, r) * (0.55 + 0.45 * pow(abs(cos(turn * 1.5)), 6));
                    half3 c = lerp(_Tint.rgb, half3(0.75, 0.6, 0.16), smoothstep(0.885, 0.9, r) * step(r, 0.96));
                    a *= _Tint.a * i.color.a;
                    return half4(c * a, a);
                #elif defined(_SHAPE_FLASH)
                    half a = pow(saturate(1 - r), 3) * i.color.a;
                #else
                    half a = saturate(1 - i.uv.y * i.uv.y) * saturate(1 - i.uv.x * i.uv.x) * i.color.a;
                #endif
                return half4(_Tint.rgb * i.color.rgb * a, a * _Cover);
            }
            ENDHLSL
        }
    }
}
