Shader "TinyWorld/Toon"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Texture", 2D) = "white" {}
        _BaseColor("Color", Color) = (1,1,1,1)
        _TopColor("Top Color (A = amount)", Color) = (1,1,1,0)
        _TopRange("Top Range (object Y)", Vector) = (0,1,0,0)
        _ShadowTint("Shadow Tint", Color) = (0.35,0.3,0.6,1)
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,0)
        _Rim("Rim", Range(0,1)) = 0.5
        _OutlineColor("Outline", Color) = (0.17,0.14,0.31,1)
        _OutlineWidth("Outline Width (px)", Range(0,8)) = 2.2
        _Sway("Sway", Float) = 0
        _Flash("Flash", Range(0,1)) = 0
        [NoScaleOffset] _DetailMap("Detail", 2DArray) = "gray" {}
        _DetailLayer("Detail Layer", Float) = 0
        _DetailScale("Detail Scale", Float) = 0.4
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _TopColor, _ShadowTint, _EmissionColor, _OutlineColor;
            float4 _TopRange;
            half _Rim, _OutlineWidth, _Flash;
            float _Sway, _DetailLayer, _DetailScale;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float2 uv : TEXCOORD0;
            float3 smoothNormalOS : TEXCOORD3;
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
        };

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
            return o;
        }

        void CutNear(Varyings i)
        {
        #if defined(_CUTOUT)
            clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - 0.5);
        #endif
        #if defined(_NEARCUT)
            float3 path = _TWPlayerPos.xyz + float3(0, 1.4, 0) - _WorldSpaceCameraPos;
            float3 offset = i.positionWS - _WorldSpaceCameraPos;
            float along = clamp(dot(offset, path) / max(dot(path, path), 0.01), 0, 0.9);
            clip(distance(offset, path * along) - 1.9 + TinyHash(floor(i.positionCS.xy)) * 0.25);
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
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
                albedo *= TinyDetailSides(i.positionWS * _DetailScale, normal, _DetailLayer);
            #endif
                half3 color = TinyToon(albedo, _ShadowTint.rgb, i.positionWS, normal, i.positionCS, _Rim) + _EmissionColor.rgb * paint;
                color = lerp(color, half3(1.6, 1.5, 1.3), _Flash);
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex OutlineVert
            #pragma fragment OutlineFrag
            #pragma shader_feature_local_fragment _NEARCUT
            #pragma shader_feature_local _CUTOUT
            #pragma multi_compile_instancing

            Varyings OutlineVert(Attributes v)
            {
                Varyings o = Vert(v);
                float3 n = dot(v.smoothNormalOS, v.smoothNormalOS) > 0.01 ? v.smoothNormalOS : v.normalOS;
                float3 normalCS = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(n));
                float2 dir = normalize(normalCS.xy + 1e-5);
                dir.x *= _ScreenParams.y / _ScreenParams.x;
                float fade = saturate(1.15 - o.positionCS.w / 80);
                o.positionCS.xy += dir * (_OutlineWidth * fade * 2 / 1080) * o.positionCS.w;
                return o;
            }

            half4 OutlineFrag(Varyings i) : SV_Target
            {
                CutNear(i);
                return half4(TinyFog(lerp(_OutlineColor.rgb, half3(1.6, 1.5, 1.3), _Flash), i.positionWS), 1);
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
