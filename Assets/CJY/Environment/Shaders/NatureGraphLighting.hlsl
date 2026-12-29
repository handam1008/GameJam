#ifndef CJY_NATURE_GRAPH_LIGHTING_INCLUDED
#define CJY_NATURE_GRAPH_LIGHTING_INCLUDED
#include "NatureRamp.hlsl"

// URP Unlit Shader Graph custom function: directional light -> half Lambert -> bands.
// A white Shadow Mask leaves lighting unchanged. Import painted masks with sRGB OFF.
#ifndef SHADERGRAPH_PREVIEW
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

void CJYHalfLambert_float(float3 Albedo, float3 NormalWS, float4 VertexColor,
    float VertexStrength, float3 ShadowColor, float Mask, float Steps,
    float Threshold, float3 ViewWS, float RimStrength, out float3 Color)
{
    float3 lightDirection = normalize(float3(0.4, 0.8, -0.35));
    float3 lightColor = float3(1.0, 0.96, 0.88);
#ifndef SHADERGRAPH_PREVIEW
    Light mainLight = GetMainLight();
    lightDirection = mainLight.direction;
    lightColor = mainLight.color;
#endif
    float3 normal = normalize(NormalWS);
    float halfLambert = saturate(dot(normal, lightDirection) * 0.5 + 0.5);
    halfLambert *= saturate(Mask);
    float bands = CJYNatureBand(saturate(halfLambert-Threshold),Steps,0.026);
    float3 albedoColor = Albedo * lerp(float3(1, 1, 1), VertexColor.rgb, saturate(VertexStrength));
    float3 tint = lerp(ShadowColor, float3(1, 1, 1), bands);
    float rim = CJYNatureRim(dot(normal,normalize(ViewWS)),dot(normal,lightDirection),4.0);
    Color = (albedoColor*tint + (albedoColor*0.77+0.23)*rim*RimStrength)*lightColor;
}

void CJYHalfLambert_half(half3 Albedo, half3 NormalWS, half4 VertexColor,
    half VertexStrength, half3 ShadowColor, half Mask, half Steps,
    half Threshold, half3 ViewWS, half RimStrength, out half3 Color)
{
    float3 result;
    CJYHalfLambert_float(Albedo, NormalWS, VertexColor, VertexStrength, ShadowColor,
        Mask, Steps, Threshold, ViewWS, RimStrength, result);
    Color = result;
}
#endif
