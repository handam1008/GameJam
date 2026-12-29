#ifndef BIG_WEED_INCLUDED
#define BIG_WEED_INCLUDED
// 늪물에 뜬 개구리밥과 터지는 거품. 늪 웅덩이와 늪을 지나는 바다가 함께 쓴다
struct Weed { half cover, tone; half2 slope; };
struct Bubble { half dome, ring; float2 slope; };

// near: 물가에 가까운 정도. 가장자리에 더 많이 모인다
Weed BigWeed(float2 p, half near, float far)
{
    Weed o;
    float2 drift = float2(TinyNoise(p * 0.05 + _Time.y * 0.011), TinyNoise(p * 0.05 + 21 - _Time.y * 0.009)) * 3;
    float2 q = p + drift;
    float patch = TinyFbm(q * 0.17) + near * 0.17;
    half mask = smoothstep(0.545, 0.60, patch + (TinyNoise(q * 1.7) - 0.5) * 0.12);
    // 잎 하나하나: 둥근 알갱이가 빽빽이 모인다
    float2 g = q * 5.2, cell = floor(g), f = frac(g);
    float best = 9; float pick = 0; float2 to = 0;
    for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++)
    {
        float2 c = cell + float2(x, y), at = float2(x, y) + 0.15 + 0.7 * float2(TinyHash(c), TinyHash(c + 57)) - f;
        float d = dot(at, at);
        if (d < best) { best = d; pick = TinyHash(c + 113); to = at; }
    }
    half blur = saturate(far * 0.03 - 0.25);
    half leaf = lerp(smoothstep(0.36, 0.2, best) * step(0.12, pick + mask * 0.5), 0.88, blur);
    o.cover = mask * leaf;
    o.tone = lerp(saturate(0.25 + pick * 0.7 + (0.2 - best) * 0.8), 0.6, blur * 0.7) * lerp(0.75, 1.1, TinyNoise(q * 0.45));
    o.slope = -to * (1 - blur);
    return o;
}

Bubble BigBubbles(float2 p)
{
    Bubble o;
    o.dome = 0; o.ring = 0; o.slope = 0;
    for (int k = 0; k < 2; k++)
    {
        float scale = k == 0 ? 0.42 : 0.95;
        float2 g = p * scale + k * 13.7, cell = floor(g);
        float pace = 0.16 + TinyHash(cell + 3) * 0.12, clock = _Time.y * pace + TinyHash(cell + 7) * 9, age = frac(clock);
        float turn = floor(clock);
        float2 spot = (frac(g) - 0.5 - (float2(TinyHash(cell + turn * 5), TinyHash(cell + 31 + turn * 7)) - 0.5) * 0.5) / scale;
        if (TinyHash(cell + 19 + turn) > 0.55) continue;
        float d = length(spot), size = (k == 0 ? 0.26 : 0.13) * smoothstep(0, 0.55, age);
        half alive = step(age, 0.6);
        half dome = smoothstep(size, size * 0.8, d) * alive;
        o.dome += dome * (0.35 + 0.65 * smoothstep(size * 0.55, size, d) + 0.5 * smoothstep(0.35, 0, length(spot / max(size, 0.01) - float2(-0.35, 0.35))));
        o.slope += dome * spot / max(size, 0.01) * 0.9;
        float wide = (age - 0.6) * 2.4;
        half ring = smoothstep(0.05, 0, abs(d - wide)) * (1 - alive) * saturate((1 - age) * 2.4);
        o.ring += ring;
        o.slope += ring * spot / max(d, 0.01) * 0.4;
    }
    return o;
}
#endif
