Shader "BasePlus/NetBag"
{
    // 비치는 흰 그물망. uv는 그물코 눈금, 정점색 알파는 테두리(0)에서 끝(1)까지의 자리다.
    Properties
    {
        _Color ("Color", Color) = (1,1,1,1)
        _Fill ("Fill Opacity", Range(0,1)) = 0.14
        _Thread ("Thread Opacity", Range(0,1)) = 0.95
        _Width ("Thread Width", Range(0.02,0.5)) = 0.14
        _Lag ("Lag (object space)", Vector) = (0,-0.2,0,0)
    }
    HLSLINCLUDE
    #include "Assets/RYU/Shaders/TinyCommon.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _Color;
        half _Fill, _Thread, _Width;
        float4 _Lag;
    CBUFFER_END
    struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float2 uv : TEXCOORD0; half4 color : COLOR; };
    struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; half along : TEXCOORD3; };

    Varyings Vert(Attributes v)
    {
        Varyings o;
        float pull = v.color.a * v.color.a * (1.6 - 0.6 * v.color.a);
        o.positionWS = TransformObjectToWorld(v.position.xyz + _Lag.xyz * pull);
        o.positionCS = TransformWorldToHClip(o.positionWS);
        o.normalWS = TransformObjectToWorldNormal(v.normal);
        o.uv = v.uv;
        o.along = v.color.a;
        return o;
    }

    half4 Frag(Varyings i) : SV_Target
    {
        half3 normal = normalize(i.normalWS), view = GetWorldSpaceNormalizeViewDir(i.positionWS);
        half rim = 1 - abs(dot(normal, view));
        // 비스듬히 엇갈리는 두 방향의 실
        float2 cross_ = float2(i.uv.x + i.uv.y, i.uv.x - i.uv.y);
        float2 wide = max(fwidth(cross_), 1e-4), near_ = abs(frac(cross_) - 0.5);
        float2 threads = saturate((_Width * 0.5 + wide * 0.75 - (0.5 - near_)) / (wide * 1.5));
        half thread = max(threads.x, threads.y);
        // 멀어서 그물코가 뭉개질 때는 고르게 흐린 천으로 바꾼다.
        thread = lerp(thread, _Width * 1.8, smoothstep(0.35, 0.9, max(wide.x, wide.y)));
        half alpha = saturate(_Fill + rim * rim * 0.22 + thread * _Thread);
        half shadow = TinyShadow(i.positionWS);
        half3 light = _MainLightColor.rgb * lerp(0.28, 0.62 + 0.12 * dot(normal, _MainLightPosition.xyz), shadow) + _TWAmbientSky.rgb * 0.9;
        half3 color = _Color.rgb * light * lerp(0.86, 1.06, thread);
        return half4(TinyFog(color, i.positionWS), alpha * _Color.a);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+5" }
        ZWrite Off
        Blend SrcAlpha OneMinusSrcAlpha
        // 안쪽 면을 먼저, 바깥 면을 나중에 그린다.
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Back
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            ENDHLSL
        }
    }
}
