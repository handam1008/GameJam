Shader "WaterTouch/Body"
{
    // 물에 잠긴 몸을 물 위에 한 번 더 그린다. 이미 그려진 화면을 살짝 흔들어 가져오므로 캐릭터의 원래 색이 그대로 비친다.
    Properties
    {
        _Tint("Water Tint", Color) = (0.3, 0.72, 0.7, 1)
        _Level("Water Level", Float) = -0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-40" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                float _Level;
            CBUFFER_END
            TEXTURE2D(_WaterTouchMap); SAMPLER(sampler_WaterTouchMap);
            float4 _WaterTouchRect;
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
                float depth = _Level - i.positionWS.y;
                clip(depth);
                float near = 6 / max(6, distance(i.positionWS, _WorldSpaceCameraPos));
                float2 sway = float2(sin(i.positionWS.y * 8 + _Time.y * 3.1), sin(i.positionWS.x * 6 + _Time.y * 2.3) * 0.5);
                // The ripples overhead bend the body too.
                float2 uv = (i.positionWS.xz - _WaterTouchRect.xy) * _WaterTouchRect.z, d = float2(1.0 / 384, 0);
                float h = SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv, 0).r;
                float2 bend = float2(SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv + d.xy, 0).r - h,
                                     SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv + d.yx, 0).r - h) * 16;
                sway += clamp(bend, -0.6, 0.6) * 5 * _WaterTouchRect.w;
                half3 body = SampleSceneColor(GetNormalizedScreenSpaceUV(i.positionCS) + sway * 0.0045 * near * saturate(depth * 3));
                // Three flat steps of water color, deeper is stronger.
                half band = floor(saturate(depth / 1.5) * 3) / 3;
                half bright = lerp(0.35, 1, saturate(dot(_MainLightColor.rgb, half3(0.21, 0.72, 0.07))));
                half3 color = lerp(body * lerp(1, _Tint.rgb * 1.3, 0.6), _Tint.rgb * bright, 0.12 + band * 0.3);
                return half4(color, smoothstep(0, 0.06, depth) * lerp(0.85, 0.5, band));
            }
            ENDHLSL
        }
    }
}
