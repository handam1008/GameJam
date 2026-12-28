// 유리벽 뒤에 세우는 배경 그림. 네 면이 한 장의 파노라마로 이어진다.
Shader "CJY/PlusBackdrop"
{
    Properties
    {
        _Top("Sky Top", Color) = (0.29,0.47,0.78,1)
        _Horizon("Horizon", Color) = (1,0.82,0.65,1)
        _Far("Far", Color) = (0.6,0.8,0.7,1)
        _Near("Near", Color) = (0.49,0.72,0.42,1)
        _Kind("0 hills, 1 sea, 2 dunes, 3 forest, 4 night", Float) = 0
        _Side("Side", Float) = 0
        _Dim("Brightness", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Horizon, _Far, _Near;
                float _Kind, _Side, _Dim;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION, float2 uv : TEXCOORD0)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.uv = uv;
                return o;
            }
            float Hill(float x, float a, float b, float c) { return sin(x * a) * 0.5 + sin(x * b + 1.7) * 0.3 + sin(x * c + 4.1) * 0.2; }
            float Pines(float x, float n)
            {
                float c = floor(x * n), f = abs(frac(x * n) - 0.5) * 2;
                return (1 - f) * (0.5 + 0.5 * TinyHash(float2(fmod(c, n * 4), n)));
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float s = _Side + i.uv.x, y = i.uv.y, x = s * 1.5707963;
                half3 color = lerp(_Horizon.rgb, _Top.rgb, smoothstep(0.3, 1.0, y));
                float2 cloudAt = float2(s * 3, y * 7);
                if (_Kind < 3.5)
                    color = lerp(color, half3(1, 0.96, 0.9), smoothstep(0.62, 0.66, TinyFbm(cloudAt + _Time.y * 0.01)) * smoothstep(0.5, 0.7, y) * 0.7);
                else
                {
                    float2 g = float2(s * 16, y * 16), c = floor(g);
                    float h = TinyHash(c + 3.3);
                    float2 at = c + 0.3 + 0.4 * float2(TinyHash(c + 9.1), TinyHash(c + 5.7));
                    color += step(0.8, h) * smoothstep(0.1, 0.04, distance(g, at)) * (0.6 + 0.4 * sin(_Time.y * 2 + h * 40)) * smoothstep(0.45, 0.6, y);
                    color = lerp(color, half3(1, 0.93, 0.72), smoothstep(0.062, 0.056, length((float2(s - 0.7, (y - 0.78) * 0.55)))));
                }
                float far = 0.42 + Hill(x, 3, 5, 9) * 0.07, near = 0.27 + Hill(x + 2, 2, 7, 11) * 0.05;
                if (_Kind > 0.5 && _Kind < 1.5) { far = 0.36; near = 0.16 + Hill(x, 2, 5, 9) * 0.03; }
                if (_Kind > 1.5 && _Kind < 2.5) { far = 0.36 + abs(sin(x * 2)) * 0.1; near = 0.24 + abs(sin(x * 3 + 1)) * 0.08; }
                if (_Kind > 2.5) { far = 0.36 + Pines(s, 9) * 0.2; near = 0.2 + Pines(s + 0.03, 6) * 0.26; }
                half3 farColor = _Far.rgb;
                if (_Kind > 0.5 && _Kind < 1.5) farColor = lerp(farColor, 1, smoothstep(0.84, 0.88, TinyNoise(float2(s * 6 + _Time.y * 0.1, y * 60))) * 0.5);
                color = lerp(color, farColor, step(y, far));
                color = lerp(color, _Near.rgb, step(y, near));
                return half4(color * _Dim, 1);
            }
            ENDHLSL
        }
    }
}
