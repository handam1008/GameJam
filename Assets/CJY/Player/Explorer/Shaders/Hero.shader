Shader "CJY/Hero"
{
    // 게임의 Toon 셰이더와 같은 빛·안개를 쓰되, 천과 살갗이 번들거리지 않고 주변 빛에 물들게 한다.
    Properties
    {
        [NoScaleOffset] _BaseMap("Texture", 2D) = "white" {}
        _BaseColor("Color", Color) = (1,1,1,1)
        _TopColor("Top Color (A = amount)", Color) = (1,1,1,0)
        _TopRange("Top Range (object Y)", Vector) = (0,1,0,0)
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,0)
        _Sway("Sway", Float) = 0
        _Flash("Flash", Range(0,1)) = 0
        [NoScaleOffset] _DetailMap("Detail", 2DArray) = "gray" {}
        [NoScaleOffset] _DetailNormal("Detail Normal", 2DArray) = "gray" {}
        _DetailLayer("Detail Layer", Float) = 0
        _DetailScale("Detail Scale", Float) = 0.4
        _Grain("Detail Strength", Range(0,1)) = 1
        _Smooth("Smoothness", Range(0,1)) = 0.12
        _Wrap("Soft Light", Range(0,1)) = 0.35
        _Air("Air Tint", Range(0,1)) = 0.5
        _Lift("Lift Darks", Range(0,0.2)) = 0.035
        _Rich("Saturation", Range(0,2)) = 1.12
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Assets/RYU/Shaders/TinyCommon.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _TopColor, _EmissionColor;
            float4 _TopRange;
            half _Flash, _Grain, _Smooth, _Wrap, _Air, _Lift, _Rich;
            float _Sway, _DetailLayer, _DetailScale;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            float2 mergedHeight : TEXCOORD4;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half4 color : TEXCOORD2;
            float heightOS : TEXCOORD3;
            float2 uv : TEXCOORD4;
            float3 detail : TEXCOORD5;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        float3x3 Turn()
        {
            float4x4 m = GetObjectToWorldMatrix();
            return float3x3(normalize(m._m00_m10_m20), normalize(m._m01_m11_m21), normalize(m._m02_m12_m22));
        }

        float RootHeight(Attributes v)
        {
            return lerp(v.positionOS.y, v.mergedHeight.x, v.mergedHeight.y);
        }

        float3 WorldPosition(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            if (_Sway > 0)
            {
                float bend = RootHeight(v) * _Sway;
                float wave = sin(_Time.y * 1.7 + p.x * 0.35 + p.z * 0.22) + 0.5 * sin(_Time.y * 3.9 + p.x * 1.1 + p.z * 0.9);
                p.xz += float2(0.9, 0.45) * wave * bend * 0.22;
                float2 away = p.xz - _TWPlayerPos.xz;
                float d = length(away);
                p.xz += away / max(d, 0.05) * saturate(1.3 - d) * bend * 0.6;
            }
            return p;
        }

        Varyings Vert(Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_TRANSFER_INSTANCE_ID(v, o);
            o.positionWS = WorldPosition(v);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
        #if defined(_CUTOUT)
            o.color = lerp(0.45, 1, v.color);
        #else
            o.color = v.color;
        #endif
            o.heightOS = RootHeight(v);
            o.uv = v.uv;
            float4x4 m = GetObjectToWorldMatrix();
            o.detail = v.positionOS.xyz * float3(length(m._m00_m10_m20), length(m._m01_m11_m21), length(m._m02_m12_m22)) * _DetailScale;
            return o;
        }

        void CutNear(Varyings i)
        {
        #if defined(_CUTOUT)
            clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.5);
        #endif
        #if defined(_NEARCUT)
            TinyCutNear(i.positionWS, i.positionCS.xy);
        #endif
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma shader_feature_local_fragment _NEARCUT
            #pragma shader_feature_local _CUTOUT
            #pragma shader_feature_local_fragment _TRIPLANAR
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                CutNear(i);
                half3 normal = normalize(i.normalWS);
            #if !defined(_CUTOUT)
                if (!front && _Sway <= 0) normal = -normal;
            #endif
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).rgb;
                half3 albedo = _BaseColor.rgb * i.color.rgb * paint;
                half top = smoothstep(_TopRange.x, _TopRange.y, i.heightOS) * _TopColor.a;
                albedo = lerp(albedo, _TopColor.rgb, top);
            #if defined(_TRIPLANAR)
                float3x3 turn = Turn();
                half3 side = mul(turn, normal);
                albedo *= lerp(1, TinyDetailSides(i.detail, side, _DetailLayer), _Grain) * lerp(0.8, 1.08, TinyFbm(i.positionWS.xz * 0.9 + i.positionWS.y * 1.3));
                normal = normalize(mul(lerp(side, TinyDetailBump(i.detail, side, _DetailLayer), _Grain), turn));
            #else
                albedo = max(0, lerp(Luminance(albedo).xxx, albedo, _Rich));
            #endif
                // 배경에는 새까만 색이 없다. 어두운 천과 머리카락을 배경의 가장 어두운 색까지 올린다.
                albedo = albedo * (1 - _Lift) + _Lift;
                half3 color = TinyLit(albedo, i.positionWS, normal, i.positionCS, _Smooth) + _EmissionColor.rgb * paint;
                Light sun = GetMainLight();
                half facing = dot(normal, sun.direction);
                half wrap = saturate(facing * 0.5 + 0.5);
                color += albedo * sun.color * 1.45 * max(0, wrap * wrap - saturate(facing)) * _Wrap * lerp(0.35, 1, TinyShadow(i.positionWS));
                // 하늘빛이 윤곽을, 땅에 튄 빛이 아래쪽을 물들인다.
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half rim = pow(1 - saturate(dot(normal, view)), 3);
                half luma = Luminance(albedo) * 0.6 + 0.12;
                color += (_TWAmbientSky.rgb * 1.3 * saturate(normal.y * 0.5 + 0.7) + _TWFogColor.rgb * 0.12) * rim * luma * _Air * 1.6;
                half low = saturate(1 - (i.positionWS.y - _TWPlayerPos.y) / 1.6) * saturate(0.6 - normal.y * 0.6);
                color += albedo * _TWAmbientGround.rgb * low * _Air;
                color = lerp(color, _TWFogColor.rgb, 0.045 * _Air);
                color = lerp(color, half3(1.6, 1.5, 1.3), _Flash);
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma shader_feature_local _CUTOUT
            struct ShadowVaryings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            ShadowVaryings ShadowVert(Attributes v)
            {
                ShadowVaryings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TinyShadowClip(WorldPosition(v), TransformObjectToWorldNormal(v.normalOS));
                o.uv = v.uv;
                return o;
            }
            half4 ShadowFrag(ShadowVaryings i) : SV_Target
            {
            #if defined(_CUTOUT)
                clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.5);
            #endif
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma shader_feature_local_fragment _NEARCUT
            #pragma shader_feature_local _CUTOUT
            #pragma multi_compile_instancing
            half4 DepthFrag(Varyings i) : SV_Target { CutNear(i); return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment NormalFrag
            #pragma shader_feature_local_fragment _NEARCUT
            #pragma shader_feature_local _CUTOUT
            #pragma multi_compile_instancing
            half4 NormalFrag(Varyings i) : SV_Target { CutNear(i); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
