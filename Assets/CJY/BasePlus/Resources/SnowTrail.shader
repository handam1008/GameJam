Shader "BasePlus/SnowTrail"
{
    // 얼음 달팽이가 남긴 눈자국. 정점 색의 알파가 녹는 정도이고, 녹을수록 가장자리부터 얼룩지며 사라진다.
    Properties { _Snow ("Snow", Color) = (0.95, 0.98, 1, 1) _Shade ("Shade", Color) = (0.56, 0.74, 0.95, 1) }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent-60" }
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Snow, _Shade;
            CBUFFER_END
            struct Input { float4 position : POSITION; float3 normal : NORMAL; half4 color : COLOR; };
            struct Middle { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; half4 color : COLOR; };
            Middle Vert(Input v)
            {
                Middle o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                o.color = v.color;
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
                float grain = Noise(i.world.xz * 3.2) * 0.6 + Noise(i.world.xz * 9) * 0.4;
                half cover = smoothstep(0, 0.22, i.color.a * 1.35 - grain * 0.75);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.world));
                float3 normal = normalize(i.normal + float3(grain - 0.5, 0, Noise(i.world.zx * 6) - 0.5) * 0.7);
                half light = saturate(dot(normal, sun.direction)) * sun.shadowAttenuation;
                half3 color = lerp(_Shade.rgb, _Snow.rgb, smoothstep(0.05, 0.75, light + i.color.r * 0.15));
                // 몸에 눌린 가운데는 얼음처럼 조금 푸르다.
                color = lerp(color, _Shade.rgb * 1.12, (1 - i.color.r) * 0.35);
                half glint = step(0.985, Hash(floor(i.world.xz * 26))) * step(0.4, frac(_Time.y * 0.4 + Hash(floor(i.world.zx * 26)))) * light;
                return half4(color + glint * 0.6, cover * 0.94);
            }
            ENDHLSL
        }
    }
}
