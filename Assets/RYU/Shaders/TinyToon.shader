Shader "TinyWorld/Toon"
{
    Properties
    {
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
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _TopColor, _ShadowTint, _EmissionColor, _OutlineColor;
            float4 _TopRange;
            half _Rim, _OutlineWidth, _Flash;
            float _Sway;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            half4 color : COLOR;
            float3 smoothNormalOS : TEXCOORD3;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            half4 color : TEXCOORD2;
            float heightOS : TEXCOORD3;
        };

        float3 WorldPosition(float3 positionOS)
        {
            float3 p = TransformObjectToWorld(positionOS);
            if (_Sway > 0)
            {
                float bend = positionOS.y * _Sway;
                float wave = sin(_Time.y * 1.7 + p.x * 0.35 + p.z * 0.22) + 0.5 * sin(_Time.y * 3.9 + p.x * 1.1 + p.z * 0.9);
                p.xz += float2(0.9, 0.45) * wave * bend * 0.22;
                float2 away = p.xz - _TWPlayerPos.xz;
                float d = length(away);
                p.xz += away / max(d, 0.05) * saturate(1.3 - d) * bend * 1.1;
            }
            return p;
        }

        Varyings Vert(Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            o.positionWS = WorldPosition(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.color = v.color;
            o.heightOS = v.positionOS.y;
            return o;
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 normal = normalize(i.normalWS);
                if (!front && _Sway <= 0) normal = -normal;
                half3 albedo = _BaseColor.rgb * i.color.rgb;
                half top = smoothstep(_TopRange.x, _TopRange.y, i.heightOS) * _TopColor.a;
                albedo = lerp(albedo, _TopColor.rgb, top);
                half3 color = TinyToon(albedo, _ShadowTint.rgb, i.positionWS, normal, i.positionCS, _Rim) + _EmissionColor.rgb;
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
            #pragma multi_compile_instancing

            Varyings OutlineVert(Attributes v)
            {
                Varyings o = Vert(v);
                float3 n = dot(v.smoothNormalOS, v.smoothNormalOS) > 0.01 ? v.smoothNormalOS : v.normalOS;
                float3 normalCS = mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(n));
                float2 dir = normalize(normalCS.xy + 1e-5);
                dir.x *= _ScreenParams.y / _ScreenParams.x;
                // 멀어지면 가늘어져 배경이 지저분해지지 않는다.
                float fade = saturate(1.15 - o.positionCS.w / 80);
                o.positionCS.xy += dir * (_OutlineWidth * fade * 2 / 1080) * o.positionCS.w;
                return o;
            }

            half4 OutlineFrag(Varyings i) : SV_Target
            {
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
            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                UNITY_SETUP_INSTANCE_ID(v);
                return TinyShadowClip(WorldPosition(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
            }
            half4 ShadowFrag() : SV_Target { return 0; }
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
            #pragma multi_compile_instancing
            half4 DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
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
            #pragma multi_compile_instancing
            half4 NormalFrag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
