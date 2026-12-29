#ifndef CJY_NATURE_RAMP_INCLUDED
#define CJY_NATURE_RAMP_INCLUDED

// Shared by instanced vegetation and the Unlit Shader Graph. Keep the first
// break near the terminator, with a smaller, warm final step like TinyToon.
float CJYNatureBand(float h, float bands, float softness)
{
    float w = clamp(max(softness, fwidth(h)*0.65), 0.002, 0.105);
    float first = smoothstep(0.51-w,0.51+w,h);
    float last = smoothstep(0.795-w,0.795+w,h);
    if (bands < 2.5) return first;
    if (bands < 3.5) return first*0.67 + last*0.33;
    float n = round(bands)-1;
    float x = saturate((h-0.23)*1.3)*n;
    float edge=min(w*n,0.48);
    return saturate((floor(x)+smoothstep(0.5-edge,0.5+edge,frac(x)))/n);
}

float CJYNatureRim(float nv, float nl, float power)
{
    float x=1-saturate(nv);
    float w=clamp(fwidth(x)*0.8,0.045,0.20);
    float edge=0.59+power*0.037;
    return smoothstep(edge-w,edge+w,x)*smoothstep(-0.15,0.54,nl);
}
#endif
