// 필드의 Ground / GrassBlade와 같은 색 규칙으로 비바리움 땅과 풀을 그린다.
Shader "CJY/PlusTerrain"
{
    Properties
    {
        [Enum(Off,0,Back,2)] _Cull("Cull", Float) = 2
        _ShadowTint("Shadow Tint", Color) = (0.43,0.39,0.64,1)
        _Blade("Blade (0 = ground, 1 = grass)", Float) = 0
        _BladeRoot("Blade Root", Color) = (0.306,0.569,0.392,1)
        _BladeTip("Blade Tip", Color) = (0.67,0.81,0.45,1)
        _DryTip("Dry Tip", Color) = (0.9,0.82,0.5,1)
        _GroundGrass("Ground Grass", Color) = (0.55,0.75,0.36,1)
        _SoilLight("Soil Brightness", Float) = 1.45
        _Sway("Sway", Float) = 0
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Cull [_Cull]

        HLSLINCLUDE
        #include "Assets/RYU/Shaders/TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _ShadowTint, _BladeRoot, _BladeTip, _DryTip, _GroundGrass;
            float _Cull, _Sway, _Blade, _SoilLight;
        CBUFFER_END

        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 positionWS : TEXCOORD0;
            half3 normalWS : TEXCOORD1;
            float3 positionOS : TEXCOORD2;
            float4 color : TEXCOORD3;
            float tip : TEXCOORD4;
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            float3 p = v.positionOS.xyz;
            float wave = sin(_Time.y * 1.7 + p.x * 1.1 + p.z * 0.8) + 0.5 * sin(_Time.y * 3.9 + p.x * 2.3 + p.z * 1.9);
            p.xz += float2(0.9, 0.45) * wave * 0.035 * _Sway * v.uv.y;
            o.positionOS = p;
            o.positionWS = TransformObjectToWorld(p);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.color = v.color;
            o.tip = v.uv.y;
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 Frag(Varyings i) : SV_Target
            {
                // TankMesh는 정점 색을 sRGB 그대로 넣는다. 필드처럼 선형으로 바꿔야 색이 바래지 않는다.
                half3 albedo = SRGBToLinear(saturate(i.color.rgb));
                if (_Blade > 0.5)
                {
                    half green = saturate((i.color.g - i.color.r) * 6);
                    half3 tip = lerp(_DryTip.rgb, _BladeTip.rgb, green);
                    albedo = lerp(_BladeRoot.rgb, tip, i.tip);
                }
                else
                {
                    // 풀이 절반쯤 덮이면 필드 풀밭과 같은 색으로 또렷하게 바뀐다.
                    half wet = saturate(i.color.g / 0.5);
                    half lawn = smoothstep(-0.03, 0.05, i.color.g - i.color.r);
                    albedo = lerp(albedo * _SoilLight, _GroundGrass.rgb * lerp(0.75, 1, wet), lawn);
                    float2 g = i.positionOS.xz + i.positionOS.y * float2(0.7, 1.3);
                    float patches = smoothstep(0.45, 0.52, TinyFbm(g * 1.3 + 3.1)) * 0.6 + smoothstep(0.55, 0.6, TinyFbm(g * 3.7)) * 0.4;
                    albedo *= lerp(0.93, 1.05, patches);
                }
                half3 color = TinyToon(albedo, _ShadowTint.rgb, i.positionWS, normalize(i.normalWS), i.positionCS, 0);
                float depth = _Blade > 0.5 ? 0 : i.color.a;
                if (depth > 0.003)
                {
                    float2 q = i.positionOS.xz * 2.4;
                    float t = _Time.y * 0.7;
                    q += float2(sin(q.y * 1.3 + t), cos(q.x * 1.1 - t)) * 0.7;
                    float web = pow(1 - abs(sin(q.x + sin(q.y + t))), 3);
                    color += albedo * smoothstep(0.55, 0.65, web) * 0.25 * saturate(depth * 14);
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
            float4 ShadowVert(Attributes v) : SV_POSITION { return TinyShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS)); }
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
