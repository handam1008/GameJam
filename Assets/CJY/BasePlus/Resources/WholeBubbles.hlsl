#ifndef WHOLE_BUBBLES_INCLUDED
#define WHOLE_BUBBLES_INCLUDED
#include "Assets/CHO/Asset/BigMap/Shaders/BigWeed.hlsl"

// 늪 거품. BigBubbles는 칸마다 자기 거품만 그려서, 칸보다 크게 퍼지는 고리가 네모나게 잘린다.
// 옆 칸에서 넘어오는 고리까지 그려서 끝까지 둥글게 퍼진다.
Bubble WholeBubbles(float2 p)
{
    Bubble o;
    o.dome = 0; o.ring = 0; o.slope = 0;
    for (int k = 0; k < 2; k++)
    {
        float scale = k == 0 ? 0.42 : 0.95;
        float2 g = p * scale + k * 13.7, home = floor(g);
        for (int n = 0; n < 9; n++)
        {
            float2 cell = home + float2(n % 3, n / 3) - 1;
            float clock = _Time.y * (0.16 + TinyHash(cell + 3) * 0.12) + TinyHash(cell + 7) * 9, age = frac(clock), turn = floor(clock);
            if (TinyHash(cell + 19 + turn) > 0.55) continue;
            float2 spot = (g - cell - 0.5 - (float2(TinyHash(cell + turn * 5), TinyHash(cell + 31 + turn * 7)) - 0.5) * 0.5) / scale;
            float d = length(spot);
            if (age <= 0.6)
            {
                float size = max((k == 0 ? 0.26 : 0.13) * smoothstep(0, 0.55, age), 0.0001);
                half dome = smoothstep(size, size * 0.8, d);
                o.dome += dome * (0.35 + 0.65 * smoothstep(size * 0.55, size, d) + 0.5 * smoothstep(0.35, 0, length(spot / max(size, 0.01) - float2(-0.35, 0.35))));
                o.slope += dome * spot / max(size, 0.01) * 0.9;
            }
            else
            {
                half ring = smoothstep(0.05, 0, abs(d - (age - 0.6) * 2.4)) * saturate((1 - age) * 2.4);
                o.ring += ring;
                o.slope += ring * spot / max(d, 0.01) * 0.4;
            }
        }
    }
    return o;
}
#endif
