Shader "TinyWorld/Ground"
{
    Properties
    {
        _GroundMap("Ground (A = lava)", 2D) = "white" {}
        [NoScaleOffset] _SplatMap("Dirt, Sand, Paving, Pebble", 2D) = "black" {}
        [NoScaleOffset] _DetailMap("Detail", 2DArray) = "gray" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShadowTint("Shadow Tint", Color) = (0.35,0.3,0.6,1)
        _RockColor("Rock", Color) = (0.6,0.57,0.65,1)
        [HDR] _LavaColor("Lava Glow", Color) = (1,0.5,0.2,1)
        _Shell("Shell Mountain (xz, radius)", Vector) = (0,116.8,60,0)
        _WaterLevel("Water Level", Float) = -0.6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float4 _MapRect, _Shell;
            half4 _ShadowTint, _RockColor, _LavaColor;
            float _WaterLevel;
        CBUFFER_END
        TEXTURE2D(_GroundMap); SAMPLER(sampler_GroundMap);
        TEXTURE2D(_SplatMap); SAMPLER(sampler_SplatMap);
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                half3 normal = normalize(i.normalWS);
                float2 uv = (p - _MapRect.xy) / _MapRect.zw;
                half4 map = SAMPLE_TEXTURE2D(_GroundMap, sampler_GroundMap, uv);
                half4 splat = SAMPLE_TEXTURE2D(_SplatMap, sampler_SplatMap, uv);
                float2 turned = float2(p.x * 0.83 - p.y * 0.56, p.x * 0.56 + p.y * 0.83);
                half3 detail = (TinyDetail(p / 3.4, 0) + TinyDetail(turned / 7.9, 0)) * 0.5 * saturate(1 - dot(splat, 1));
                detail += TinyDetail(turned / 5.2, 1) * splat.r;
                detail += (TinyDetail(p / 11, 2) + TinyDetail(turned / 5.3, 2)) * 0.5 * splat.g;
                detail += TinyDetail(turned / 3.6, 3) * splat.b;
                detail += TinyDetail(p / 4.6, 5) * splat.a;
                detail = max(0.35, 1 + (detail - 1) * 1.7);
                float patches = smoothstep(0.45, 0.52, TinyFbm(p * 0.3 + 3.1)) * 0.6 + smoothstep(0.55, 0.6, TinyFbm(p * 1.1)) * 0.4;
                half3 color = map.rgb * detail * lerp(0.86, 0.98, patches);

                float wobble = TinyFbm(p * 0.35) - 0.5;
                half outsideShell = smoothstep(_Shell.z, _Shell.z + 2, distance(p, _Shell.xy));
                half steep = smoothstep(0.8, 0.74, normal.y + wobble * 0.12) * outsideShell;
                half3 layers = TinyDetailSides(i.positionWS / 6.5, normal, 4);
                color = lerp(color, lerp(map.rgb, _RockColor.rgb, 0.6) * layers, steep);
                color *= lerp(0.8, 1, smoothstep(_WaterLevel + 0.05, _WaterLevel + 0.3, i.positionWS.y + wobble * 0.2));

                half3 lit = TinyToon(color, _ShadowTint.rgb, i.positionWS, normal, i.positionCS, 0);
                half pulse = 0.75 + 0.25 * sin(_Time.y * 1.3 + TinyFbm(p * 0.4) * 12);
                lit += map.a * map.rgb * _LavaColor.rgb * pulse;
                return half4(TinyFog(lit, i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" } ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            float4 ShadowVert(Attributes v) : SV_POSITION { return TinyShadowClip(TransformObjectToWorld(v.positionOS.xyz), TransformObjectToWorldNormal(v.normalOS)); }
            half4 ShadowFrag() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
