// Shader Graph Custom Function, File mode, Name = CJYToonLighting.
// Inputs: PositionWS (Vector3), NormalWS (Vector3), ViewDirectionWS (Vector3),
// Albedo (Vector3), ShadowColor (Vector3), Bands (Float), ShadowMask (Float),
// ShadowStrength (Float), RimStrength (Float). Output: Color (Vector3).
// Normal and view direction must be in World space. ShadowMask is 1 by default.
#ifndef CJY_TOON_LIGHTING_INCLUDED
#define CJY_TOON_LIGHTING_INCLUDED

#if !defined(SHADERGRAPH_PREVIEW)
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#endif

void CJYToonLighting_float(float3 PositionWS, float3 NormalWS, float3 ViewDirectionWS,
    float3 Albedo, float3 ShadowColor, float Bands, float ShadowMask,
    float ShadowStrength, float RimStrength, out float3 Color)
{
    float3 lightDirection;
    float3 lightColor;
    float attenuation;
    #if defined(SHADERGRAPH_PREVIEW)
        lightDirection=normalize(float3(0.4,0.8,0.3));
        lightColor=float3(1,1,1);
        attenuation=1;
    #else
        #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
            float4 shadowCoord=ComputeScreenPos(TransformWorldToHClip(PositionWS));
        #else
            float4 shadowCoord=TransformWorldToShadowCoord(PositionWS);
        #endif
        Light mainLight=GetMainLight(shadowCoord);
        lightDirection=mainLight.direction;
        lightColor=mainLight.color;
        attenuation=mainLight.shadowAttenuation;
    #endif
    float h=saturate(dot(normalize(NormalWS),lightDirection)*0.5+0.5);
    h*=saturate(ShadowMask)*lerp(1.0,attenuation,saturate(ShadowStrength));
    float count=max(1.0,round(Bands)-1.0);
    float band=floor(h*count+0.5)/count;
    float rim=pow(1.0-saturate(dot(normalize(NormalWS),normalize(ViewDirectionWS))),4.0);
    Color=Albedo*lerp(ShadowColor,float3(1,1,1),band)*lerp(lightColor,float3(1,1,1),0.22)
        +float3(0.84,0.94,0.70)*rim*RimStrength;
}

void CJYToonLighting_half(half3 PositionWS, half3 NormalWS, half3 ViewDirectionWS,
    half3 Albedo, half3 ShadowColor, half Bands, half ShadowMask,
    half ShadowStrength, half RimStrength, out half3 Color)
{
    float3 result;
    CJYToonLighting_float(PositionWS,NormalWS,ViewDirectionWS,Albedo,ShadowColor,
        Bands,ShadowMask,ShadowStrength,RimStrength,result);
    Color=(half3)result;
}
#endif
