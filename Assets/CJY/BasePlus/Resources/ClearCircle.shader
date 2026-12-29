Shader "BasePlus/ClearCircle"
{
    // 담을 수 있는 것 밑의 마법진. 풀이나 땅에 가려진 부분도 조금 옅게 비쳐 보이지만, BodyMask가 적어 둔 캐릭터 위에는 그리지 않는다. 무늬는 TinyWorld/Glow의 마법진과 같다.
    Properties { [HDR] _Color ("Color", Color) = (1, 1, 1, 1) }
    HLSLINCLUDE
    #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
    CBUFFER_START(UnityPerMaterial)
        half4 _Color;
    CBUFFER_END
    struct Middle { float4 clip : SV_POSITION; float2 uv : TEXCOORD0; };
    Middle Vert(float4 position : POSITION, float2 uv : TEXCOORD0)
    {
        Middle o;
        o.clip = TransformObjectToHClip(position.xyz);
        o.uv = uv;
        return o;
    }
    float Band(float r, float at, float width) { return smoothstep(width, width * 0.4, abs(r - at)); }
    // 밝은 선과 그 밑의 어두운 테두리를 굵기만 바꿔 같은 무늬로 그린다.
    half Lines(float r, float star, float ticks, float wide)
    {
        return Band(r, 0.93, 0.03 * wide) + Band(r, 0.75, 0.018 * wide) + Band(r, 0.84, 0.05) * ticks * 0.8 + Band(star, 0, 0.02 * wide) * step(r, 0.74);
    }
    half4 Circle(float2 uv, half strength)
    {
        float2 p = uv * 2 - 1;
        float r = length(p);
        float angle = atan2(p.y, p.x) + _Time.y * 0.8;
        float ticks = step(0.5, frac(angle / 6.28318 * 24));
        float star = 1;
        for (int k = 0; k < 2; k++)
        {
            float s = cos(fmod(abs(k * 1.0472 - angle) + 1.0472, 2.0944) - 1.0472) * r;
            star = min(star, abs(s - 0.36));
        }
        half light = saturate(Lines(r, star, ticks, 1.5) + smoothstep(1, 0, r) * 0.22);
        half shade = saturate(Lines(r, star, ticks, 3.2)) * 0.6;
        half alpha = light + shade * (1 - light);
        half3 color = lerp(half3(0.09, 0.07, 0.16), _Color.rgb, light / max(alpha, 0.001));
        return half4(color, alpha * saturate(_Color.a) * step(r, 1) * strength);
    }
    ENDHLSL
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Transparent" "Queue"="Transparent+10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            ZTest LEqual
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Middle i) : SV_Target { return Circle(i.uv, 1); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="SRPDefaultUnlit" }
            ZTest Greater
            Stencil { Ref 1 ReadMask 1 Comp NotEqual }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            half4 Frag(Middle i) : SV_Target { return Circle(i.uv, 0.85); }
            ENDHLSL
        }
    }
}
