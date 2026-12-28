#ifndef TINY_COMMON_INCLUDED
#define TINY_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

// Atmosphere.cs가 채우는 전역 값
float4 _TWFogColor;
float4 _TWFogParams;   // x 시작, y 끝, z 최대 농도
float4 _TWPlayerPos;   // 풀이 비켜나는 위치
float _TWCloud;        // 구름 그림자 세기
half4 _TWAmbientSky, _TWAmbientEquator, _TWAmbientGround;

float TinyHash(float2 p)
{
    p = frac(p * float2(123.34, 456.21));
    p += dot(p, p + 45.32);
    return frac(p.x * p.y);
}

float TinyNoise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(TinyHash(i), TinyHash(i + float2(1, 0)), f.x),
                lerp(TinyHash(i + float2(0, 1)), TinyHash(i + float2(1, 1)), f.x), f.y);
}

float TinyFbm(float2 p)
{
    return TinyNoise(p) * 0.55 + TinyNoise(p * 2.1 + 7.3) * 0.3 + TinyNoise(p * 4.3 + 1.7) * 0.15;
}

half3 TinyFog(half3 color, float3 positionWS)
{
    float d = distance(positionWS, _WorldSpaceCameraPos);
    float f = saturate((d - _TWFogParams.x) / max(0.001, _TWFogParams.y - _TWFogParams.x));
    return lerp(color, _TWFogColor.rgb, f * f * (3 - 2 * f) * _TWFogParams.z);
}

// 부드러운 2단 툰 명암. 그늘은 검정이 아니라 shadowTint 색이 된다.
half3 TinyToon(half3 albedo, half3 shadowTint, float3 positionWS, half3 normalWS, float4 positionCS, half rimStrength)
{
    Light light = GetMainLight(TransformWorldToShadowCoord(positionWS));
    float cloud = 1 - _TWCloud * smoothstep(0.52, 0.62, TinyFbm(positionWS.xz * 0.022 + _Time.y * 0.018));
    half x = dot(normalWS, light.direction) * light.shadowAttenuation;
    half band = (smoothstep(0.0, 0.07, x) * 0.82 + smoothstep(0.5, 0.58, x) * 0.18) * cloud;

    half3 color = albedo * lerp(shadowTint, light.color, band);
    half3 ambient = lerp(_TWAmbientEquator.rgb, normalWS.y > 0 ? _TWAmbientSky.rgb : _TWAmbientGround.rgb, abs(normalWS.y));
    color += albedo * ambient;

    half3 view = GetWorldSpaceNormalizeViewDir(positionWS);
    half rim = smoothstep(0.62, 0.72, 1 - saturate(dot(normalWS, view)));
    color += rim * rimStrength * (0.25 + band) * light.color * (albedo * 0.6 + 0.12);

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    uint lightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light extra = GetAdditionalLight(lightIndex, positionWS);
        half e = saturate(dot(normalWS, extra.direction) * 0.6 + 0.4) * extra.distanceAttenuation;
        color += albedo * extra.color * smoothstep(0.02, 0.3, e) * min(e * 1.4, 1.2);
    LIGHT_LOOP_END
#endif
    return color;
}

float3 _LightDirection;

float4 TinyShadowClip(float3 positionWS, float3 normalWS)
{
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, _LightDirection)));
}
#endif
