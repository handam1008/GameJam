// Scene-local atmosphere supplied by the existing TinyWorld day/night controller.
#ifndef CJY_NATURE_ATMOSPHERE_INCLUDED
#define CJY_NATURE_ATMOSPHERE_INCLUDED
float4 _TWFogColor;
float4 _TWFogParams;
float4 _TWPlayerPos;

half3 CJYNatureFog(half3 color, float3 positionWS)
{
    float d=distance(positionWS,_WorldSpaceCameraPos);
    float f=saturate((d-_TWFogParams.x)/max(0.001,_TWFogParams.y-_TWFogParams.x));
    return lerp(color,_TWFogColor.rgb,f*f*(3.0-2.0*f)*_TWFogParams.z);
}

float CJYNatureHash(float2 p)
{
    p=frac(p*float2(123.34,456.21));
    p+=dot(p,p+45.32);
    return frac(p.x*p.y);
}

void CJYNatureCutNear(float3 positionWS,float4 positionCS,float enabled)
{
    if(enabled>0.5)
    {
        float3 path=_TWPlayerPos.xyz+float3(0,1.4,0)-_WorldSpaceCameraPos;
        float3 offset=positionWS-_WorldSpaceCameraPos;
        float along=clamp(dot(offset,path)/max(dot(path,path),0.01),0.0,0.9);
        clip(distance(offset,path*along)-1.9+CJYNatureHash(floor(positionCS.xy))*0.25);
    }
}
#endif
