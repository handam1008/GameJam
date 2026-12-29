Shader "TinyWorld/Leaf"
{
    Properties
    {
        [NoScaleOffset] _BaseMap("Leaf (A = shape)", 2D) = "white" {}
        _RootColor("Shaded Leaves", Color) = (0.2,0.4,0.2,1)
        _TipColor("Sunny Leaves", Color) = (0.6,0.8,0.3,1)
        _Range("Height Shade (from, to, amount)", Vector) = (0,1,0,0)
        _Sway("Sway", Float) = 0.12
        _Glow("Light Through Leaves", Range(0,2)) = 0.7
        _Cutoff("Cutoff", Range(0,1)) = 0.42
        [Toggle] _NearCut("Clear Camera Path To Player", Float) = 1
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Cull Off
        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            half4 _RootColor, _TipColor;
            float4 _Range;
            float _Sway;
            half _Glow, _Cutoff, _NearCut;
        CBUFFER_END
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; half4 color : COLOR; float2 uv : TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half3 leaf : TEXCOORD3; };
        float3 Place(Attributes v)
        {
            float3 p = TransformObjectToWorld(v.positionOS.xyz);
            float bend = _Sway * v.color.g * saturate(v.positionOS.y);
            p += TinyWind(p, bend);
            p.y += sin(_Time.y * 2.7 + v.color.b * 40 + p.x) * bend * 0.12;
            float2 away = p.xz - _TWPlayerPos.xz;
            float d = length(away);
            p.xz += away / max(d, 0.05) * saturate(1.2 - d) * saturate(1.4 - abs(p.y - _TWPlayerPos.y)) * 0.35 * saturate(v.positionOS.y * 2);
            return p;
        }
        Varyings Vert(Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            o.positionWS = Place(v);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = v.uv;
            half high = lerp(1, smoothstep(_Range.x, _Range.y, v.positionOS.y), _Range.z);
            float3 root = TransformObjectToWorld(float3(0, 0, 0));
            o.leaf = half3(v.color.r * high, v.color.b, TinyHash(floor(root.xz * 3.1)));
            return o;
        }
        half4 Leaf(Varyings i)
        {
            if (_NearCut > 0.5) TinyCutNear(i.positionWS, i.positionCS.xy);
            half4 leaf = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv);
            clip(leaf.a - _Cutoff);
            return leaf;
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
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Varyings i) : SV_Target
            {
                half3 paint = Leaf(i).rgb;
                half3 normal = normalize(i.normalWS);
                Light light = GetMainLight();
                half shadow = TinyShadow(i.positionWS);
                float cloud = TinyCloud(i.positionWS.xz);
                half x = dot(normal, light.direction);
                half shade = i.leaf.x + (i.leaf.y - 0.5) * 0.16;

                half3 color = lerp(_RootColor.rgb, _TipColor.rgb, saturate(shade * 0.8)) * paint * paint * lerp(0.75, 1.15, i.leaf.y);
                color = lerp(color, color.gbr * half3(0.95, 1, 0.6), (i.leaf.z - 0.5) * 0.12);
                half open = lerp(0.35, 1, saturate(i.leaf.x * 1.15));
                half3 lit = color * (light.color * 1.45 * saturate(x * 0.8 + 0.2) * shadow * cloud * lerp(0.6, 1, open) + TinyAir(normal) * open);
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                half through = pow(saturate(dot(-view, light.direction) * 0.5 + 0.5), 3) * shadow * cloud * open;
                lit += color * light.color * half3(1.1, 1.15, 0.4) * through * _Glow;
                half shine = pow(saturate(dot(normal, normalize(view + light.direction))), 24);
                lit += light.color * shine * 0.06 * shadow * cloud;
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
            struct Shade { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
            Shade ShadowVert(Attributes v)
            {
                Shade o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionCS = TinyShadowClip(Place(v), _LightDirection);
                o.uv = v.uv;
                return o;
            }
            half4 ShadowFrag(Shade i) : SV_Target { clip(SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, i.uv).a - _Cutoff); return 0; }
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
            half4 DepthFrag(Varyings i) : SV_Target { Leaf(i); return i.positionCS.z; }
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
            half4 NormalFrag(Varyings i) : SV_Target { Leaf(i); return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
