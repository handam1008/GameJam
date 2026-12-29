Shader "TinyWorld/Danger"
{
    Properties
    {
        [HideInInspector] _MainTex("Sprite", 2D) = "white" {}
        _Edge("Edge", Color) = (0.86, 0.13, 0.05, 1)
        _Glow("Glow", Color) = (1, 0.42, 0.14, 1)
        _Low("Low", Range(0,1)) = 0
        _Hit("Hit", Range(0,1)) = 0
        _Beat("Beat", Range(0,1)) = 0
        _Clock("Clock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" "CanUseSpriteAtlas" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest Always
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Edge, _Glow;
                float _Low, _Hit, _Beat, _Clock;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };

            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float aspect = _ScreenParams.x / _ScreenParams.y;
                float2 p = abs(i.uv * 2 - 1);
                float2 inset = float2((1 - p.x) * aspect, 1 - p.y);
                float side = min(inset.x, inset.y);
                float corner = length(max(0.62 - inset, 0)) - 0.62;
                float gap = min(side, -corner);

                float2 q = float2(i.uv.x * aspect, i.uv.y) * 2.6;
                float2 bend = float2(TinyFbm(q + float2(0, _Clock * 0.16)), TinyFbm(q + float2(5.2, -_Clock * 0.13) + 9));
                float smoke = TinyFbm(q * 1.5 + bend * 2.4 + float2(_Clock * 0.05, -_Clock * 0.09));

                float reach = _Low * (0.3 + 0.07 * _Beat) + _Hit * 0.2;
                float power = saturate(_Low * (0.82 + 0.18 * _Beat) + _Hit * 0.9);
                float d = gap - (smoke - 0.42) * 0.34 * saturate(power * 1.5);
                float mist = 1 - smoothstep(-0.05, max(reach * 1.75, 0.02), d);
                float body = 1 - smoothstep(-0.12, max(reach * 0.85, 0.02), d);
                half3 color = lerp(_Glow.rgb, _Edge.rgb, saturate(body * 1.15));
                color = lerp(color, _Glow.rgb, smoothstep(0.52, 0.74, smoke) * 0.55);
                half alpha = saturate(mist * mist * 0.5 + body * 0.62) * power;
                return half4(color, alpha);
            }
            ENDHLSL
        }
    }
}
