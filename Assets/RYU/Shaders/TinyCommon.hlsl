#ifndef TINY_COMMON_INCLUDED
#define TINY_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _TWFogColor;
float4 _TWFogParams;
float4 _TWPlayerPos;
float _TWCloud;
half4 _TWAmbientSky, _TWAmbientEquator, _TWAmbientGround, _TWShadowTint;

// Integer hash: float rounding must not change a cell's value, or the noise tears at cell borders.
float TinyHash(float2 p)
{
    uint2 q = asuint(int2(round(p))) * uint2(1597334673u, 3812015801u);
    uint n = (q.x ^ q.y) * 1597334673u;
    n ^= n >> 16;
    return float((n * 2246822519u) >> 8) / 16777216.0;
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

TEXTURE2D_ARRAY(_DetailMap); SAMPLER(sampler_DetailMap);
TEXTURE2D_ARRAY(_DetailNormal); SAMPLER(sampler_DetailNormal);

half3 TinyDetail(float2 uv, float layer)
{
    half3 paint = SAMPLE_TEXTURE2D_ARRAY(_DetailMap, sampler_DetailMap, uv, layer).rgb * 2;
    return paint * paint;
}

half3 TinySides(half3 normalWS)
{
    half3 side = abs(normalWS);
    side *= side * side;
    return side / (side.x + side.y + side.z);
}

half2 TinyDetailSlope(float2 uv, float layer)
{
    return SAMPLE_TEXTURE2D_ARRAY(_DetailNormal, sampler_DetailNormal, uv, layer).rg * 2 - 1;
}

half3 TinyDetailBump(float3 p, half3 normalWS, float layer)
{
    half3 side = TinySides(normalWS);
    half2 x = TinyDetailSlope(p.zy, layer) * side.x, y = TinyDetailSlope(p.xz, layer) * side.y, z = TinyDetailSlope(p.xy, layer) * side.z;
    return normalize(normalWS + half3(y.x + z.x, x.y + z.y, x.x + y.y));
}

half3 TinyDetailSides(float3 p, half3 normalWS, float layer)
{
    half3 side = TinySides(normalWS);
    return TinyDetail(p.zy, layer) * side.x + TinyDetail(p.xz, layer) * side.y + TinyDetail(p.xy, layer) * side.z;
}

half3 TinyFog(half3 color, float3 positionWS)
{
    float3 way = positionWS - _WorldSpaceCameraPos;
    float d = length(way);
    float f = saturate((d - _TWFogParams.x) / max(0.001, _TWFogParams.y - _TWFogParams.x));
    f = f * (2 - f) * _TWFogParams.z;
    f *= lerp(1, 0.72, smoothstep(20, 160, positionWS.y));
    half toSun = pow(saturate(dot(way / max(d, 0.001), _MainLightPosition.xyz) * 0.5 + 0.5), 6);
    half3 air = lerp(_TWFogColor.rgb, _TWFogColor.rgb * 0.55 + _MainLightColor.rgb * 0.5, toSun * 0.65);
    return lerp(color, air, f);
}

half TinyShadow(float3 positionWS)
{
    half shadow = GetMainLight(TransformWorldToShadowCoord(positionWS)).shadowAttenuation;
    return lerp(shadow, 1, GetMainLightShadowFade(positionWS));
}

float TinyCloud(float2 p)
{
    return 1 - _TWCloud * smoothstep(0.5, 0.62, TinyFbm(p * 0.012 + _Time.y * 0.012));
}

float3 TinyWind(float3 p, float bend)
{
    float gust = TinyNoise(p.xz * 0.045 - _Time.y * float2(0.42, 0.2));
    float wave = sin(_Time.y * 1.6 + p.x * 0.33 + p.z * 0.21) * 0.5 + sin(_Time.y * 3.3 + p.x * 1.1 + p.z * 0.9) * 0.2;
    return float3(0.9, 0, 0.45) * (gust * 0.9 + wave * (0.25 + gust * 0.5)) * bend;
}

void TinyCutNear(float3 positionWS, float2 pixel)
{
    float3 path = _TWPlayerPos.xyz + float3(0, 1.4, 0) - _WorldSpaceCameraPos;
    float3 offset = positionWS - _WorldSpaceCameraPos;
    float along = clamp(dot(offset, path) / max(dot(path, path), 0.01), 0, 0.9);
    clip(distance(offset, path * along) - 1.9 + TinyHash(floor(pixel)) * 0.25);
}

half3 TinyBump(half3 normalWS, float3 positionWS, float2 uv, half2 bump)
{
    float3 px = ddx(positionWS), py = ddy(positionWS);
    float2 ux = ddx(uv), uy = ddy(uv);
    float3 a = cross(py, normalWS), b = cross(normalWS, px);
    float3 t = a * ux.x + b * uy.x, u = a * ux.y + b * uy.y;
    float size = rsqrt(max(max(dot(t, t), dot(u, u)), 1e-12));
    return normalize(normalWS + (t * bump.x + u * bump.y) * size);
}

half3 TinyToon(half3 albedo, half3 shadowTint, float3 positionWS, half3 normalWS, float4 positionCS, half rimStrength)
{
    Light light = GetMainLight();
    half shadow = TinyShadow(positionWS);
    float cloud = TinyCloud(positionWS.xz);
    half x = dot(normalWS, light.direction);
    half core = smoothstep(-0.02, 0.09, x) * shadow;
    half band = (core * 0.8 + smoothstep(0.42, 0.56, x) * shadow * 0.2) * cloud;

    half3 color = albedo * lerp(lerp(shadowTint, _TWShadowTint.rgb, _TWShadowTint.a), light.color, band);
    color += albedo * light.color * half3(0.5, 0.16, 0.05) * core * (1 - core) * 1.6 * cloud;
    half3 ambient = lerp(_TWAmbientEquator.rgb, normalWS.y > 0 ? _TWAmbientSky.rgb : _TWAmbientGround.rgb, abs(normalWS.y));
    color += albedo * ambient;
#if defined(_SCREEN_SPACE_OCCLUSION)
    half open = SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
    color *= lerp(half3(0.62, 0.55, 0.7), 1, smoothstep(0.35, 0.95, open));
#endif

    half3 view = GetWorldSpaceNormalizeViewDir(positionWS);
    half rim = smoothstep(0.6, 0.78, 1 - saturate(dot(normalWS, view)));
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
