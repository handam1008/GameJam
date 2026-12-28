Shader "SnailPlus/CareBackdrop"
{
    Properties
    {
        _Top("위", Color) = (0.42,0.5,0.72,1)
        _Middle("가운데", Color) = (0.95,0.8,0.7,1)
        _Bottom("아래", Color) = (0.62,0.5,0.62,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Top, _Middle, _Bottom;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float height : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.height = positionOS.y * 2;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                half4 color = lerp(_Middle, _Top, smoothstep(0.0, 0.5, i.height));
                return lerp(color, _Bottom, smoothstep(0.0, 0.4, -i.height));
            }
            ENDHLSL
        }
    }
}
