Shader "TinyWorld/Rock"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Paint", 2D) = "gray" {}
        [NoScaleOffset] _BumpMap("Normal", 2D) = "gray" {}
        _BaseColor("Color", Color) = (0.6,0.6,0.6,1)
        _CapColor("Top Cover (A = amount)", Color) = (0.4,0.55,0.25,0)
        _CapEdge("Top Cover Start", Range(0,1)) = 0.6
        _ShadowTint("Shadow Tint", Color) = (0.35,0.3,0.6,1)
        _Bump("Normal Strength", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_BumpMap); SAMPLER(sampler_BumpMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _CapColor, _ShadowTint;
            half _CapEdge, _Bump;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half2 shade : TEXCOORD3; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = v.uv;
            o.shade = v.color.ra;
            return o;
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Varyings i) : SV_Target
            {
                TinyCutNear(i.positionWS, i.positionCS.xy);
                half3 paint = lerp(1, SAMPLE_TEXTURE2D_BIAS(_BaseMap, sampler_BaseMap, i.uv, 2.5).rgb * 2, 0.75);
                half2 bump = SAMPLE_TEXTURE2D_BIAS(_BumpMap, sampler_BumpMap, i.uv, 2.5).rg * 2 - 1;
                half3 flat = normalize(i.normalWS);
                half3 normal = TinyBump(flat, i.positionWS, i.uv, bump * _Bump);
                half tone = Luminance(paint);
                half3 color = _BaseColor.rgb * paint * paint;
                half cap = smoothstep(_CapEdge, _CapEdge + 0.16, normal.y + (tone - 1) * 0.35 + (TinyFbm(i.positionWS.xz * 1.3) - 0.5) * 0.3) * _CapColor.a * i.shade.y;
                color = lerp(color, _CapColor.rgb * lerp(0.75, 1.15, saturate(tone - 0.4)), cap) * i.shade.x;
                half3 lit = TinyToon(color, _ShadowTint.rgb, i.positionWS, normalize(lerp(normal, flat, cap * 0.5)), i.positionCS, 0.18);
                return half4(TinyFog(lit, i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            float4 ShadowVert(Attributes v) : SV_POSITION { UNITY_SETUP_INSTANCE_ID(v); return TinyShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS)); }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            half4 DepthFrag(Varyings i) : SV_Target { TinyCutNear(i.positionWS, i.positionCS.xy); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment NormalFrag
            #pragma multi_compile_instancing
            half4 NormalFrag(Varyings i) : SV_Target { TinyCutNear(i.positionWS, i.positionCS.xy); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
