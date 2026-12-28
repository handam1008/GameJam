// 비바리움 액체. 정점 색 r = 깊이, g = 거품(빠른 물살), uv = 흐르는 속도
Shader "CJY/VivariumLiquid"
{
    Properties
    {
        _Shallow("Shallow", Color) = (0.36, 0.8, 0.9, 0.42)
        _Deep("Deep", Color) = (0.05, 0.32, 0.55, 0.88)
        _Sky("Sky Reflection", Color) = (0.82, 0.95, 1, 1)
        _Ripple("Ripple", Range(0,1)) = 0.35
        _Speed("Ripple Speed", Float) = 1
        _Gloss("Gloss", Float) = 180
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-20" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow, _Deep, _Sky; float _Ripple, _Speed, _Gloss;
            CBUFFER_END
            struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 os : TEXCOORD2; float4 c : COLOR; float2 flow : TEXCOORD3; float fog : TEXCOORD4; };

            V Vert(A i)
            {
                V o;
                o.os = i.p.xyz; o.ws = TransformObjectToWorld(o.os); o.cs = TransformWorldToHClip(o.ws);
                o.n = i.n; o.c = i.c; o.flow = clamp(i.uv, -2, 2); o.fog = ComputeFogFactor(o.cs.z);
                return o;
            }

            float Hash(float2 p) { p = frac(p * float2(123.34, 456.21)); p += dot(p, p + 45.32); return frac(p.x * p.y); }
            float Noise(float2 x)
            {
                float2 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1,0)), f.x), lerp(Hash(i + float2(0,1)), Hash(i + 1), f.x), f.y);
            }
            float Height(float2 p, float t) { return Noise(p * 2.6 + t * 0.6) * 0.6 + Noise(p * 5.7 - t * 0.9) * 0.4; }
            float3 Bump(float2 p, float t)
            {
                float e = 0.06, h = Height(p, t);
                return float3(h - Height(p + float2(e, 0), t), h, h - Height(p + float2(0, e), t));
            }

            half4 Frag(V i) : SV_Target
            {
                float t = _Time.y * _Speed;
                // 흐름 방향으로 밀리는 두 겹의 물결을 번갈아 섞음
                float a = frac(t * 0.5), b = frac(t * 0.5 + 0.5), mixK = abs(1 - 2 * a);
                float3 r = lerp(Bump(i.os.xz - i.flow * a, t), Bump(i.os.xz - i.flow * b + 7.3, t), mixK);
                float up = saturate(i.n.y);
                float3 nOS = normalize(normalize(i.n) + float3(r.x, 0, r.z) * _Ripple * (2 + length(i.flow) * 3) * up);
                float3 n = TransformObjectToWorldNormal(nOS);
                float3 view = normalize(GetWorldSpaceViewDir(i.ws));
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws));

                float depth = i.c.r * 2;
                float k = 1 - exp(-depth * 2.4);
                float4 c = lerp(_Shallow, _Deep, k);
                float sh = lerp(0.6, 1, l.shadowAttenuation);
                float3 col = c.rgb * (l.color * (0.45 + 0.35 * saturate(dot(n, l.direction))) * sh + SampleSH(n) * 0.35);
                float fres = 0.04 + 0.75 * pow(1 - saturate(dot(n, view)), 4);
                col = lerp(col, _Sky.rgb, fres * up);
                float spec = pow(saturate(dot(n, normalize(l.direction + view))), _Gloss) * l.shadowAttenuation;
                col += l.color * spec * 1.6;
                float foam = saturate(i.c.g * 1.2 - 0.7 + r.y * 0.95) * step(0.02, i.c.g) * up;
                float shore = saturate(1 - depth * 9) * step(0.001, depth) * smoothstep(0.5, 0.75, r.y) * 0.5 * up;
                foam = max(foam, shore * step(1.5, _Speed + 1));
                col = lerp(col, 0.97, foam);
                float alpha = saturate(max(max(c.a, fres * up), foam) + spec);
                return half4(MixFog(col, i.fog), alpha);
            }
            ENDHLSL
        }
    }
}
