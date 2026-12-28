// 정점 색 지형/풀. 정점 알파 = 물속 깊이(코스틱), uv.y = 바람에 흔들리는 정도
Shader "CJY/VivariumTerrain"
{
    Properties
    {
        [Enum(Off,0,Back,2)] _Cull("Cull", Float) = 2
        _Sway("Sway", Float) = 0
        _Grain("Grain", Range(0,1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Cull; float _Sway; float _Grain;
        CBUFFER_END
        struct A { float4 p : POSITION; float3 n : NORMAL; float4 c : COLOR; float2 uv : TEXCOORD0; };
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 os : TEXCOORD2; float4 c : COLOR; float fog : TEXCOORD3; };

        V Vert(A i)
        {
            V o;
            float3 p = i.p.xyz;
            p.xz += float2(sin(_Time.y * 1.9 + p.x * 1.3 + p.z), cos(_Time.y * 1.5 + p.z * 1.7)) * 0.05 * _Sway * i.uv.y;
            o.os = p; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws);
            o.n = TransformObjectToWorldNormal(i.n); o.c = i.c; o.fog = ComputeFogFactor(o.cs.z);
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            float Hash(float3 p) { p = frac(p * 0.3183 + 0.1); p *= 17; return frac(p.x * p.y * p.z * (p.x + p.y + p.z)); }
            float Noise(float3 x)
            {
                float3 i = floor(x), f = frac(x); f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1,0,0)), f.x), lerp(Hash(i + float3(0,1,0)), Hash(i + float3(1,1,0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0,0,1)), Hash(i + float3(1,0,1)), f.x), lerp(Hash(i + float3(0,1,1)), Hash(i + 1), f.x), f.y), f.z);
            }

            half4 Frag(V i) : SV_Target
            {
                float3 n = normalize(i.n);
                float grain = Noise(i.os * 9 + 40) * 0.6 + Noise(i.os * 23 + 80) * 0.4;
                float3 albedo = i.c.rgb * lerp(1, 0.6 + grain * 0.8, _Grain * 2);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float3 lit = l.color * saturate(dot(n, l.direction)) * l.shadowAttenuation + SampleSH(n);
                float depth = i.c.a;
                if (depth > 0.003)
                {
                    // 물결에 굴절된 빛 무늬
                    float2 q = i.os.xz * 2.4; float t = _Time.y * 0.7;
                    q += float2(sin(q.y * 1.3 + t), cos(q.x * 1.1 - t)) * 0.7;
                    float web = pow(1 - abs(sin(q.x + sin(q.y + t))), 3) + pow(1 - abs(sin(q.y * 1.2 + cos(q.x - t * 1.2))), 3);
                    lit += web * 0.4 * l.color * l.shadowAttenuation * saturate(depth * 14) * exp(-depth * 2.5);
                }
                return half4(MixFog(albedo * lit, i.fog), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            V ShadowVert(A i)
            {
                V o = Vert(i);
                o.cs = TransformWorldToHClip(ApplyShadowBias(o.ws, o.n, _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            half4 ShadowFrag(V i) : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half DepthFrag(V i) : SV_Target { return i.cs.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(V i) : SV_Target { return half4(normalize(i.n), 0); }
            ENDHLSL
        }
    }
}
