Shader "Hidden/BasePlus/WaterRipple"
{
    // 플레이어 둘레 수면의 높이를 한 걸음 계산한다. R = 지금 높이, G = 바로 전 높이
    Properties { _MainTex ("Height", 2D) = "black" {} }
    SubShader
    {
        Pass
        {
            ZTest Always ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex vert_img
            #pragma fragment Frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            float4 _MainTex_TexelSize;
            float4 _Shift;      // xy = how far the window moved, in uv
            float4 _Pushes[24]; // xy = uv, z = radius in uv, w = height
            int _PushCount;

            float2 Height(float2 uv)
            {
                float2 inside = step(0, uv) * step(uv, 1);
                return tex2Dlod(_MainTex, float4(uv, 0, 0)).rg * inside.x * inside.y;
            }

            float4 Frag(v2f_img i) : SV_Target
            {
                float2 uv = i.uv + _Shift.xy, d = _MainTex_TexelSize.xy;
                float2 h = Height(uv);
                // Nine-point spread keeps the rings round instead of square.
                float near = Height(uv + float2(d.x, 0)).r + Height(uv - float2(d.x, 0)).r + Height(uv + float2(0, d.y)).r + Height(uv - float2(0, d.y)).r;
                float diagonal = Height(uv + d).r + Height(uv - d).r + Height(uv + float2(d.x, -d.y)).r + Height(uv + float2(-d.x, d.y)).r;
                float spread = near * 0.6667 + diagonal * 0.1667 - h.r * 3.3333;
                float next = h.r + (h.r - h.g) * 0.996 + spread * 0.3;
                // A push moves both heights, so it sets the surface off its level without throwing it.
                float push = 0;
                for (int k = 0; k < _PushCount; k++)
                {
                    float2 away = (i.uv - _Pushes[k].xy) / _Pushes[k].z;
                    push += _Pushes[k].w * exp(-dot(away, away));
                }
                // Waves die out before the window's edge.
                float2 rim = min(i.uv, 1 - i.uv);
                float calm = 0.9985 * lerp(0.9, 1, smoothstep(0, 0.12, min(rim.x, rim.y)));
                return float4(clamp((next + push) * calm, -0.3, 0.3), clamp((h.r + push) * calm, -0.3, 0.3), 0, 1);
            }
            ENDHLSL
        }
    }
}
