Shader "TinyWorld/TankTerrain"
{
    Properties
    {
        [Enum(Off,0,Back,2)] _Cull("Cull", Float) = 2
        _ShadowTint("Shadow Tint", Color) = (0.35,0.3,0.6,1)
        _Sway("Sway", Float) = 0
        _Grain("Grain", Range(0,1)) = 0.22
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _ShadowTint;
            float _Cull, _Sway, _Grain;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float4 color : COLOR;
            float2 uv : TEXCOORD0;
        };

        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
            float4 color : TEXCOORD3;
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            float3 p = v.positionOS.xyz;
            p.xz += float2(sin(_Time.y * 1.9 + p.x * 1.3 + p.z), cos(_Time.y * 1.5 + p.z * 1.7)) * 0.05 * _Sway * v.uv.y;
            o.positionOS = p;
            o.positionWS = TransformObjectToWorld(p);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.color = v.color;
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "Forward"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 Frag(Varyings i) : SV_Target
            {
                float2 g = i.positionOS.xz + i.positionOS.y * float2(0.7, 1.3);
                float grain = TinyNoise(g * 9) * 0.6 + TinyNoise(g * 23) * 0.4;
                half3 albedo = i.color.rgb * lerp(1, 0.6 + grain * 0.8, _Grain * 2);
                half3 color = TinyToon(albedo, _ShadowTint.rgb, i.positionWS, normalize(i.normalWS), i.positionCS, 0);
                float depth = i.color.a;
                if (depth > 0.003)
                {
                    float2 q = i.positionOS.xz * 2.4;
                    float t = _Time.y * 0.7;
                    q += float2(sin(q.y * 1.3 + t), cos(q.x * 1.1 - t)) * 0.7;
                    float web = pow(1 - abs(sin(q.x + sin(q.y + t))), 3) + pow(1 - abs(sin(q.y * 1.2 + cos(q.x - t * 1.2))), 3);
                    Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                    color += albedo * web * 0.4 * light.color * light.shadowAttenuation * saturate(depth * 14) * exp(-depth * 2.5);
                }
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
            float4 ShadowVert(Attributes v) : SV_POSITION
            {
                return TinyShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS));
            }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
