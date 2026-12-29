Shader "TinyWorld/BigUnderside"
{
    // 물속에서 올려다본 수면. 위에서는 보이지 않는다
    Properties
    {
        _BrightColor("Overhead", Color) = (0.62,0.95,0.98,1)
        _DeepColor("Far", Color) = (0.05,0.3,0.42,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BrightColor, _DeepColor;
            CBUFFER_END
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
                float3 way = i.positionWS - _WorldSpaceCameraPos;
                float up = way.y / length(way);
                float2 p = i.positionWS.xz;
                float bend = TinyNoise(p * 0.35 + _Time.y * 0.5) + TinyNoise(p * 0.8 - _Time.y * 0.7) * 0.5;
                float window = smoothstep(0.5, 0.86, up + (bend - 0.75) * 0.22);
                float web = abs(TinyNoise(p * 0.55 + _Time.y * 0.4) - TinyNoise(p * 0.7 + 7 - _Time.y * 0.33));
                half3 color = lerp(_DeepColor.rgb, _BrightColor.rgb, window * 0.85 + 0.1);
                color += _BrightColor.rgb * smoothstep(0.1, 0, web) * lerp(0.12, 0.45, window);
                color += _MainLightColor.rgb * pow(saturate(dot(way / length(way), _MainLightPosition.xyz)), 40) * 0.8;
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
    }
}
