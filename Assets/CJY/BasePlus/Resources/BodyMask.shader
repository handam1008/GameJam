Shader "BasePlus/BodyMask"
{
    Properties { _Bit ("Stencil Bit", Integer) = 1 }
    // 화면에는 아무것도 그리지 않고, 캐릭터가 보이는 자리만 스텐실에 적어 마법진(ClearCircle)과 물(WaterBigSea)이 그 위를 덮지 않게 한다.
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    struct Attributes { float4 position : POSITION; float3 normal : NORMAL; float3 smoothNormal : TEXCOORD3; };
    float4 Vert(Attributes v) : SV_POSITION { return TransformObjectToHClip(v.position.xyz); }
    // TinyWorld/Toon의 외곽선만큼 부풀린다.
    float4 HullVert(Attributes v) : SV_POSITION
    {
        float4 clip = TransformObjectToHClip(v.position.xyz);
        float3 n = dot(v.smoothNormal, v.smoothNormal) > 0.01 ? v.smoothNormal : v.normal;
        float2 dir = normalize(mul((float3x3)UNITY_MATRIX_VP, TransformObjectToWorldNormal(n)).xy + 1e-5);
        dir.x *= _ScreenParams.y / _ScreenParams.x;
        clip.xy += dir * (2.4 * saturate(1.15 - clip.w / 80) * 2 / 1080) * clip.w;
        return clip;
    }
    half4 Frag() : SV_Target { return 0; }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+9" }
        ColorMask 0
        ZWrite Off
        ZTest LEqual
        Cull Off
        Offset -1, -1
        Stencil { Ref [_Bit] WriteMask [_Bit] Pass Replace }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex HullVert
            #pragma fragment Frag
            ENDHLSL
        }
    }
}
