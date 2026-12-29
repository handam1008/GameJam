#ifndef TINY_COMMON_INCLUDED
#define TINY_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _TWFogColor;
float4 _TWFogParams;
float4 _TWPlayerPos;
float _TWCloud;
half4 _TWAmbientSky, _TWAmbientEquator, _TWAmbientGround;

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

// 잊힌 반도의 잿빛. PaleLand가 값을 넣을 때만 바뀌고, 다른 곳에서는 아무 일도 없다.
TEXTURE2D(_TWPaleMap);
float4 _TWPaleRect;     // 왼쪽 아래 xz, 1/크기
float4 _TWPaleHeart;    // 색이 돌아온 가운데 xz, 반지름, 잿빛 세기
float4 _TWPaleSpots[4]; // 잠깐 색이 튀는 자리 xyz, 반지름

// x: 잿빛인 만큼, y: 색이 돌아온 만큼
half2 TinyPaleShare(float3 positionWS)
{
    float2 uv = (positionWS.xz - _TWPaleRect.xy) * _TWPaleRect.zw;
    [branch] if (_TWPaleHeart.w <= 0 || any(uv != saturate(uv))) return 0;
    half land = SAMPLE_TEXTURE2D_LOD(_TWPaleMap, sampler_LinearClamp, uv, 0).r;
    half back = smoothstep(4, -4, distance(positionWS.xz, _TWPaleHeart.xy) + (TinyNoise(positionWS.xz * 0.13) - 0.5) * 11 - _TWPaleHeart.z);
    return half2(land * (1 - back), land * back);
}

half3 TinyPale(half3 color, float3 positionWS)
{
    half pale = TinyPaleShare(positionWS).x * _TWPaleHeart.w;
    [branch] if (pale <= 0) return color;
    for (int i = 0; i < 4; i++) pale *= smoothstep(_TWPaleSpots[i].w * 0.7, _TWPaleSpots[i].w + 0.01, distance(positionWS, _TWPaleSpots[i].xyz));
    return lerp(color, Luminance(color) * half3(0.92, 0.95, 1.04), pale);
}

// 색이 돌아온 땅은 풀빛으로 물든다
half3 TinyAlive(half3 ground, float3 positionWS)
{
    half alive = TinyPaleShare(positionWS).y;
    return lerp(ground, half3(0.13, 0.3, 0.055) * (0.55 + 2.2 * Luminance(ground)), alive * 0.8);
}

half3 TinyFog(half3 color, float3 positionWS)
{
    color = TinyPale(color, positionWS);
    float3 way = positionWS - _WorldSpaceCameraPos;
    float d = length(way);
    float f = saturate((d - _TWFogParams.x) / max(0.001, _TWFogParams.y - _TWFogParams.x));
    f = f * (2 - f) * _TWFogParams.z;
    f *= lerp(1, 0.88, smoothstep(20, 160, positionWS.y));
    half toSun = pow(saturate(dot(way / max(d, 0.001), _MainLightPosition.xyz) * 0.5 + 0.5), 6);
    half3 air = lerp(_TWFogColor.rgb, _TWFogColor.rgb * 0.7 + _MainLightColor.rgb * _TWFogColor.rgb * 0.42, toSun * 0.65);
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

half3 TinyAir(half3 n)
{
    half3 up = _TWAmbientSky.rgb, side = _TWAmbientEquator.rgb, down = _TWAmbientGround.rgb;
    half3 a = lerp(side, n.y > 0 ? up : down, abs(n.y));
    return a * 1.3;
}

half3 TinyLit(half3 albedo, float3 positionWS, half3 n, float4 positionCS, half smooth)
{
    Light light = GetMainLight();
    half shadow = TinyShadow(positionWS) * TinyCloud(positionWS.xz);
    half3 v = GetWorldSpaceNormalizeViewDir(positionWS);
    half nl = saturate(dot(n, light.direction)), nv = saturate(dot(n, v)) + 0.02;
    half3 h = normalize(light.direction + v);
    half nh = saturate(dot(n, h)), vh = saturate(dot(v, h));
    half r = 1 - smooth, a = max(r * r, 0.02), a2 = a * a;
    half d = a2 / max((nh * nh * (a2 - 1) + 1) * (nh * nh * (a2 - 1) + 1), 1e-4);
    half f = 0.04 + 0.96 * pow(1 - vh, 5);
    half g = 0.25 / lerp(nl * nv + 0.05, 1, a);
    half3 sun = light.color * 1.45 * nl * shadow;
    half open = 1;
#if defined(_SCREEN_SPACE_OCCLUSION)
    open = SampleAmbientOcclusion(GetNormalizedScreenSpaceUV(positionCS));
#endif
    half3 color = albedo * (sun + TinyAir(n) * open);
    color += sun * min(d * g * f, 6);
    half3 way = reflect(-v, n);
    half edge = (0.04 + 0.6 * smooth * pow(1 - nv, 5)) * smooth;
    color += TinyAir(way) * 2 * edge * open;
#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = positionWS;
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(positionCS);
    uint lightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(lightCount)
        Light extra = GetAdditionalLight(lightIndex, positionWS);
        color += albedo * extra.color * saturate(dot(n, extra.direction)) * extra.distanceAttenuation;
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
