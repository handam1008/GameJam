#ifndef BIG_SHORE_INCLUDED
#define BIG_SHORE_INCLUDED
// 바다(BigSea)와 모래밭(BigGround)이 같은 파도를 보게 하는 함수들
TEXTURE2D(_ShoreMap);

// x: 물가에서 떨어진 거리(m, 바다 쪽이 +), y: 파도 세기
float2 BigShore(float2 uv, SamplerState s)
{
    float2 map = SAMPLE_TEXTURE2D(_ShoreMap, s, uv).rg;
    return float2(map.r * 32 - 8, map.g);
}

static const float WaveGap = 8.5;

// 파도 번호와 지나간 정도. 정수가 되는 자리가 물마루이고 시간이 갈수록 물가로 온다
float BigWave(float2 p, float shore)
{
    return shore / WaveGap + _Time.y * 0.14 + TinyNoise(p * 0.021) * 1.5 + TinyNoise(p * 0.075 + 5.3) * 0.3;
}

// 물마루가 끊기고 이어지는 정도
float BigWaveShare(float2 p, float index)
{
    return smoothstep(0.28, 0.6, TinyNoise(p * 0.032 + index * float2(17.3, 9.1)));
}
#endif
