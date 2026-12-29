// 시작 연출의 화염과 연기. 연속 그림 한 장(8x8)을 쓴다: R 열기, G 햇빛을 받는 정도, A 짙기
Shader "BasePlus/Blast"
{
    Properties
    {
        [MainTexture] _BaseMap ("연속 그림", 2D) = "black" {}
        _Heat ("불의 세기", Float) = 1
        _Smoke ("연기 색", Color) = (0.13, 0.12, 0.115, 1)
        _Soft ("닿는 곳을 흐리는 거리", Float) = 0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend One OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                float4 _Smoke;
                float _Heat, _Soft;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; float blend : TEXCOORD1; };
            struct Varyings { float4 positionCS : SV_POSITION; half4 color : COLOR; float4 uv : TEXCOORD0; float2 more : TEXCOORD1; };

            Varyings vert(Attributes i)
            {
                Varyings o;
                float3 world = TransformObjectToWorld(i.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(world);
                o.color = i.color;
                o.uv = i.uv;
                o.more = float2(i.blend, -TransformWorldToView(world).z);
                return o;
            }

            // 식은 검붉은색 → 주황 → 누런 흰색
            half3 Fire(half heat)
            {
                half3 c = half3(0.9, 0.09, 0.012) * smoothstep(0.02, 0.3, heat);
                c = lerp(c, half3(2.6, 0.62, 0.08), smoothstep(0.18, 0.5, heat));
                return lerp(c, half3(5.2, 2.9, 1.0), smoothstep(0.45, 0.95, heat));
            }

            half4 frag(Varyings i) : SV_Target
            {
                half4 t = lerp(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.xy), SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv.zw), i.more.x);
                float behind = LinearEyeDepth(SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS)), _ZBufferParams);
                half a = t.a * i.color.a * saturate((behind - i.more.y) / _Soft);
                Light sun = GetMainLight();
                half3 light = sun.color * (0.08 + 1.05 * t.g * t.g) + SampleSH(half3(0, 1, 0)) * (0.45 + 0.4 * t.g);
                half3 c = _Smoke.rgb * i.color.rgb * light + Fire(t.r) * _Heat;
                return half4(c * a, a);
            }
            ENDHLSL
        }
    }
}
