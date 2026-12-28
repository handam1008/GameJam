Shader "TinyWorld/Ground"
{
    // 풀밭 위에 길, 속성 지역, 거점, 투기장을 노이즈로 자연스럽게 섞어 칠한다.
    Properties
    {
        _BaseColor("Grass", Color) = (0.5,0.7,0.4,1)
        _DarkColor("Grass Dark", Color) = (0.3,0.55,0.4,1)
        _PathColor("Path", Color) = (0.9,0.8,0.6,1)
        _ShadowTint("Shadow Tint", Color) = (0.35,0.3,0.6,1)
        _HillColor("Hill", Color) = (0.6,0.57,0.65,1)
        _ArenaColor("Arena", Color) = (0.4,0.36,0.5,1)
        _Zone0("Zone0 (xz, radius)", Vector) = (0,0,0,0)
        _Zone1("Zone1", Vector) = (0,0,0,0)
        _Zone2("Zone2", Vector) = (0,0,0,0)
        _Zone3("Zone3", Vector) = (0,0,0,0)
        _ZoneColor0("Zone Color0", Color) = (1,0,0,1)
        _ZoneColor1("Zone Color1", Color) = (0,0,1,1)
        _ZoneColor2("Zone Color2", Color) = (0,1,0,1)
        _ZoneColor3("Zone Color3", Color) = (1,1,0,1)
        _Arena("Arena (xz, radius)", Vector) = (0,109,27,0)
        _BaseRadius("Base Radius", Float) = 8
        _PathWidth("Path Width", Float) = 1.9
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        HLSLINCLUDE
        #include "TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor, _DarkColor, _PathColor, _ShadowTint, _HillColor, _ArenaColor;
            float4 _Zone0, _Zone1, _Zone2, _Zone3, _Arena;
            half4 _ZoneColor0, _ZoneColor1, _ZoneColor2, _ZoneColor3;
            float _BaseRadius, _PathWidth;
        CBUFFER_END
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

            float Segment(float2 p, float2 a, float2 b)
            {
                float2 ab = b - a;
                return distance(p, a + ab * saturate(dot(p - a, ab) / dot(ab, ab)));
            }

            half3 Zone(half3 color, float2 p, float4 zone, half3 zoneColor, float wobble, float patches)
            {
                float d = distance(p, zone.xy) + wobble * 5;
                half3 c = zoneColor * lerp(0.82, 1.08, patches);
                color = lerp(color, zoneColor * 0.72, smoothstep(zone.z + 1.6, zone.z + 1.2, d));
                return lerp(color, c, smoothstep(zone.z + 0.4, zone.z, d));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.positionWS.xz;
                float wobble = TinyFbm(p * 0.35) - 0.5;
                float patches = smoothstep(0.45, 0.52, TinyFbm(p * 0.11 + 3.1)) * 0.6 + smoothstep(0.55, 0.6, TinyFbm(p * 0.6)) * 0.4;
                half3 color = lerp(_DarkColor.rgb, _BaseColor.rgb, 0.35 + patches * 0.65);

                float path = min(min(Segment(p, 0, _Zone0.xy), Segment(p, 0, _Zone1.xy)), min(Segment(p, 0, _Zone2.xy), Segment(p, 0, _Zone3.xy)));
                path = min(path, Segment(p, 0, float2(0, 78)));
                path = min(path - _PathWidth, length(p) - _BaseRadius) + wobble * 2.6;
                half3 pathColor = _PathColor.rgb * lerp(0.9, 1.04, smoothstep(0.5, 0.55, TinyFbm(p * 1.3)));

                color = Zone(color, p, _Zone0, _ZoneColor0.rgb, wobble, patches);
                color = Zone(color, p, _Zone1, _ZoneColor1.rgb, wobble, patches);
                color = Zone(color, p, _Zone2, _ZoneColor2.rgb, wobble, patches);
                color = Zone(color, p, _Zone3, _ZoneColor3.rgb, wobble, patches);
                color = lerp(color, _PathColor.rgb * 0.74, smoothstep(0.42, 0.3, path));
                color = lerp(color, pathColor, smoothstep(0.1, 0.0, path));

                // 투기장: 동심원 문양이 새겨진 돌바닥
                float a = distance(p, _Arena.xy);
                float2 toArena = p - _Arena.xy;
                float spokes = abs(frac(atan2(toArena.y, toArena.x) / 6.28318 * 12) - 0.5);
                float rings = abs(frac(a / 5.4) - 0.5);
                half3 stone = _ArenaColor.rgb * lerp(0.92, 1.08, smoothstep(0.5, 0.55, TinyFbm(p * 0.8)));
                stone *= lerp(0.72, 1, saturate(smoothstep(0.02, 0.035, 0.5 - rings) * smoothstep(0.1, 0.16, (0.5 - spokes) * a * 0.4)));
                color = lerp(color, stone, step(77, p.y) * step(abs(p.x), 31));

                color = lerp(color, _HillColor.rgb * lerp(0.9, 1.05, patches), smoothstep(5, 13, i.positionWS.y + wobble * 6));
                return half4(TinyFog(TinyToon(color, _ShadowTint.rgb, i.positionWS, normalize(i.normalWS), i.positionCS, 0), i.positionWS), 1);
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
