// Shared by OriginalCartoonSea.shader (sea, rivers) and OriginalCartoonSwamp.shader (defines SWAMP_WATER).
#include "OriginalWaterCommon.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
CBUFFER_START(UnityPerMaterial)
    float4 _MapRect;
    half4 _ShallowColor, _DeepColor, _FoamColor;
    float _FoamReach, _FoamSpeed, _FoamTile, _SurfaceTile, _SurfaceCutoff, _ClearDepth, _TideHeight;
#ifdef SWAMP_WATER
    half4 _SwampColor, _SwampMiddle, _SwampOlive, _SwampEdge, _WeedColor;
    float _EdgeOpacity, _DeepOpacity, _BedTone, _WeedAmount, _WeedSize, _WeedDrift;
#endif
CBUFFER_END
TEXTURE2D(_FoamTex); SAMPLER(sampler_FoamTex);
TEXTURE2D(_ShoreMap); SAMPLER(sampler_ShoreMap);
TEXTURE2D_ARRAY(_WaveMap); SAMPLER(sampler_WaveMap);
// Ripple heights around the player, written by BasePlus/WaterRipple.cs. rect.w is 0 while nothing stirs the water.
TEXTURE2D(_WaterTouchMap); SAMPLER(sampler_WaterTouchMap);
float4 _WaterTouchRect;
struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; };
float Tide() { return sin(_Time.y * 0.7) * _TideHeight; }

Varyings Vert(float4 positionOS : POSITION)
{
    Varyings o;
    o.positionWS = TransformObjectToWorld(positionOS.xyz);
    o.positionWS.y += Tide();
    o.positionCS = TransformWorldToHClip(o.positionWS);
    return o;
}

half TinyShadow(float3 positionWS)
{
    half shadow = GetMainLight(TransformWorldToShadowCoord(positionWS)).shadowAttenuation;
    return lerp(shadow, 1, GetMainLightShadowFade(positionWS));
}

float TinyCloud(float2 p)
{
    return 1 - _TWCloud * smoothstep(0.52, 0.62, TinyFbm(p * 0.022 + _Time.y * 0.018));
}

float3 Wave(float2 p, float size, float2 turn, float pace)
{
    float2 uv = float2(p.x * turn.x - p.y * turn.y, p.x * turn.y + p.y * turn.x) / size;
    float frame = frac(_Time.y * pace / 8) * 64, first = floor(frame);
    float3 w = lerp(SAMPLE_TEXTURE2D_ARRAY(_WaveMap, sampler_WaveMap, uv, first).rgb,
                    SAMPLE_TEXTURE2D_ARRAY(_WaveMap, sampler_WaveMap, uv, fmod(first + 1, 64)).rgb, frame - first) - 0.5;
    return float3(w.x * turn.x + w.y * turn.y, w.y * turn.x - w.x * turn.y, w.z);
}

// Structure follows ameye.dev/notes/stylized-water-shader, fed by this map's baked shore distance.
float2 Distort(float2 uv, float amount)
{
    float t = _Time.y;
    uv.y += amount * 0.1 * (sin(uv.x * 3.5 + t * 0.35) + sin(uv.x * 4.8 + t * 1.05) + sin(uv.x * 7.3 + t * 0.45)) / 3;
    uv.x += amount * (sin(uv.y * 4 + t * 0.5) + sin(uv.y * 6.8 + t * 0.75) + sin(uv.y * 11.3 + t * 0.2)) / 3;
    uv.y += amount * (sin(uv.x * 4.2 + t * 0.64) + sin(uv.x * 6.3 + t * 1.65) + sin(uv.x * 8.2 + t * 0.45)) / 3;
    return uv;
}

half Cut(float value, float cutoff)
{
    float soft = max(fwidth(value), 0.02);
    return smoothstep(cutoff - soft, cutoff + soft, value);
}

// x = foam along edges, y = foam drifting on open water.
half2 Foam(float2 p, float rim, float reach, half open)
{
    float2 drift = _Time.y * _FoamSpeed * float2(0.012, 0.008);
    float chips = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, Distort(p / _FoamTile + drift, 0.03)).r;
    float sheet = SAMPLE_TEXTURE2D(_FoamTex, sampler_FoamTex, Distort(p / _SurfaceTile + drift * 0.6, 0.05)).g;
    // The cutoff climbs with distance: solid at the edge, then cracks, then loose pieces.
    float away = saturate(rim / reach);
    half edge = Cut(chips, lerp(-0.1, 1.05, pow(away, 0.65)));
    return half2(edge, Cut(sheet, _SurfaceCutoff) * open);
}

float2 TouchSlope(float2 p)
{
    float2 uv = (p - _WaterTouchRect.xy) * _WaterTouchRect.z, rim = min(uv, 1 - uv);
    if (_WaterTouchRect.w < 0.5 || min(rim.x, rim.y) < 0.01) return 0;
    const float2 d = float2(1.0 / 384, 0);
    float2 rise = float2(SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv + d.xy, 0).r - SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv - d.xy, 0).r,
                         SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv + d.yx, 0).r - SAMPLE_TEXTURE2D_LOD(_WaterTouchMap, sampler_WaterTouchMap, uv - d.yx, 0).r);
    return clamp(rise * 30, -0.8, 0.8);
}

#ifdef SWAMP_WATER
// Duckweed floating on the swamp: a few plain dots that the water squashes. x = cover, y = the dot's own shade.
half2 Weed(float2 p, float soft)
{
    const float cell = 1.7;
    float t = _Time.y;
    float2 q = p - float2(0.8, 0.6) * _WeedDrift * t;
    q += 0.22 * float2(sin(p.y * 0.45 + t * 0.31) + sin(p.y * 0.21 - t * 0.17), sin(p.x * 0.4 - t * 0.27) + sin(p.x * 0.19 + t * 0.2));
    float2 corner = floor(q / cell - 0.5);
    // Short moving waves smear the outline.
    float2 smear = 0.024 * float2(sin(p.y * 9 + t * 1.3) + sin(p.x * 5 - t * 0.9), sin(p.x * 8 - t * 1.1) + sin(p.y * 6 + t * 0.7));
    half2 best = 0;
    for (int k = 0; k < 4; k++)
    {
        float2 id = corner + float2(k & 1, k >> 1);
        float a = TinyHash(id), b = TinyHash(id + 57), c = TinyHash(id + 113);
        float2 middle = (id + 0.5 + (float2(a, b) - 0.5) * 0.9) * cell + 0.03 * sin(t * 0.9 + 6.28 * float2(b, c));
        float2 world = p + middle - q;
        float bank = SAMPLE_TEXTURE2D_LOD(_ShoreMap, sampler_ShoreMap, (world - _MapRect.xy) / _MapRect.zw, 0).r * 16 - 4;
        // Gathers along the banks in patches, sparse in the middle. A leaf grows and shrinks, it never pops.
        float crowd = _WeedAmount * lerp(1.3, 0.4, smoothstep(1.5, 8, bank)) * smoothstep(0.35, 0.75, TinyNoise(world * 0.12 + 3.1));
        float size = _WeedSize * lerp(0.5, 1, c * c) * smoothstep(b - 0.12, b + 0.06, crowd) * smoothstep(0.4, 1.1, bank) * step(0.01, crowd);
        if (size < 0.01) continue;
        // Leaves make way for the player.
        float2 away = world - _TWPlayerPos.xz;
        float gap = length(away);
        middle += away / max(gap, 0.05) * saturate(0.9 - gap) * 0.35 * step(_TWPlayerPos.y, 0);
        half cover = smoothstep(size + soft, size - soft, length(q + smear - middle));
        if (cover > best.x) best = half2(cover, b);
    }
    return best;
}
#endif

half4 Frag(Varyings i) : SV_Target
{
    float2 p = i.positionWS.xz;
    float3 way = i.positionWS - _WorldSpaceCameraPos;
    float far = length(way), t = _Time.y;
    float3 view = -way / far;
    float2 uv = (p - _MapRect.xy) / _MapRect.zw;
    float outside = max(max(-uv.x, uv.x - 1), max(-uv.y, uv.y - 1));
    half3 map = SAMPLE_TEXTURE2D_LOD(_ShoreMap, sampler_ShoreMap, uv, 0).rgb;
    float open = smoothstep(-0.02, 0, outside);
    // Meters from the real waterline. The rising tide pushes the line about 2.5 times its height up the beach.
    float shore = max(lerp(map.r * 16 - 4, 12, open) + Tide() * 2.5, 0);
    // The swamp is drawn over the sea with its own material and fades into it along the border.
    half region = smoothstep(0.4, 0.6, map.g) * (1 - open);
#ifdef SWAMP_WATER
    clip(region - 0.01);
    const half swamp = 1;
#else
    clip(0.99 - region);
    region = 1;
    const half swamp = 0;
#endif

    // Ripples bend everything seen on and through the water, so the rings show as warped color, not as drawn lines.
    // Uneven reading keeps the rings from looking like perfect circles.
    float2 lap = float2(TinyNoise(p * 1.1 + t * 0.25), TinyNoise(p * 1.1 + 31.7 - t * 0.2)) - 0.5;
    float2 touch = TouchSlope(p + lap * 0.7) * lerp(0.35, 1.25, TinyNoise(p * 0.7 + 5.3)), bent = p + touch * 1.1;

    // Two blended wave samples give the normal.
    float3 broad = Wave(bent, 19, float2(0.75, -0.66), 1), fine = Wave(bent, 7.3, float2(0.34, 0.94), 1.3);
    float calm = lerp(1, 0.35, swamp);
    float2 slope = (broad.xy * 0.7 + fine.xy * 0.4) * calm;
    slope += touch;
    float3 normal = normalize(float3(-slope.x, 1, -slope.y));

    // World-space (vertical) depth, and refraction that ignores anything in front of the water.
    float2 screen = GetNormalizedScreenSpaceUV(i.positionCS);
    float eye = -TransformWorldToView(i.positionWS).z, drop = far / max(eye, 0.01) * saturate(view.y);
    float straight = max(LinearEyeDepth(SampleSceneDepth(screen), _ZBufferParams) - eye, 0);
    float2 shifted = screen + (slope + touch * 1.8) * 0.06 * saturate(straight) / (1 + far * 0.04);
    float behind = LinearEyeDepth(SampleSceneDepth(shifted), _ZBufferParams) - eye;
    if (behind < 0) { shifted = screen; behind = straight; }
    float under = behind * drop;

    // Foam on the beach and around anything standing in the water, breathing in and out.
    float rim = min(shore, straight * drop * 5);
    float breath = 0.5 + 0.5 * sin(t * _FoamSpeed + TinyNoise(p * 0.09) * 9);
    float reach = _FoamReach * lerp(0.55, 1, breath);
    half still = (1 - smoothstep(45, 110, far)) * (1 - swamp);
    half2 foam = Foam(p + touch * 0.6, rim, reach, still);

    // The same foam throws a soft shadow on the bed, which is what makes it float.
    float2 cast = bent + _MainLightPosition.xz / max(_MainLightPosition.y, 0.35) * min(under, 1.2) * 0.45;
    half2 dark = Foam(cast, rim, reach, still);

    half shade = TinyShadow(i.positionWS) * TinyCloud(p);
    half bright = saturate(Luminance(_MainLightColor.rgb)) * lerp(0.78, 1, shade);

    // Shallow to deep color over the scene underneath.
    float wobble = TinyFbm(bent * 0.12 + t * 0.02) - 0.5;
    float fade = exp(-under / _ClearDepth * 1.6);
    half3 tint = lerp(_DeepColor.rgb, _ShallowColor.rgb, fade);
#ifdef SWAMP_WATER
    // Swamp: brown at the bank, olive, green, then teal. Only the deepest part hides the bed.
    // Uneven patches, so the bank never reads as an outline of constant width.
    float blot = TinyFbm(p * 0.075 + 4.7) - 0.5;
    float murk = saturate(shore / 11 * 0.65 + (1 - fade) * 0.45 + wobble * 0.08 + blot * 0.55 * smoothstep(0, 3, shore));
    float wet = smoothstep(-0.3, 3.2, shore + blot * 3);
    half3 mire = lerp(_SwampEdge.rgb, _SwampOlive.rgb, smoothstep(0.02, 0.2, murk));
    mire = lerp(mire, _SwampMiddle.rgb, smoothstep(0.12, 0.42, murk));
    mire = lerp(mire, _SwampColor.rgb, smoothstep(0.4, 0.85, murk));
    tint = mire;
    float solid = lerp(_EdgeOpacity * wet, _DeepOpacity, smoothstep(0.4, 0.85, murk));
#else
    float solid = lerp(0.2, 0.9, 1 - fade);
#endif
    tint *= bright;
    tint *= 1 + (broad.z + fine.z * 0.5) * 0.12 * calm;
    half3 bed = SampleSceneColor(shifted);
#ifdef SWAMP_WATER
    // At the bank it is just the same ground, damp. Further in the bed keeps its light and dark but takes the swamp's color.
    bed *= lerp(1, half3(0.86, 0.86, 0.8), smoothstep(0, 3, shore));
    bed = lerp(bed, mire * bright * clamp(sqrt(Luminance(bed) / (0.17 * bright + 0.001)), 0.7, 1.6), _BedTone * lerp(0.12, 1, wet));
#else
    bed *= lerp(1, saturate(_ShallowColor.rgb * 1.35), saturate(under));
#endif
    bed *= 1 - 0.35 * max(dark.x, dark.y) * saturate(under * 4);
    half3 color = lerp(bed, tint, solid);
    color *= 1 - 0.12 * max(dark.x, dark.y) * saturate(under * 4);

    // Horizon color at grazing angles.
    half horizon = pow(1 - saturate(dot(normalize(lerp(float3(0, 1, 0), normal, 0.4)), view)), 4);
    color = lerp(color, lerp(_ShallowColor.rgb * bright, _TWFogColor.rgb, 0.5), horizon * 0.55 * (1 - swamp * 0.5));

    // Soft bands of the water's own light and deep color along the ripples.
    float lean = dot(touch, normalize(view.xz + 0.0001));
#ifdef SWAMP_WATER
    half3 low = _SwampColor.rgb, high = _SwampMiddle.rgb * 1.35;
#else
    half3 low = _DeepColor.rgb, high = _ShallowColor.rgb * 1.2;
#endif
    color = lerp(color, low * bright, smoothstep(0.02, 0.3, -lean) * 0.32);
    color = lerp(color, high * bright, smoothstep(0.02, 0.3, lean) * 0.36);

    // Hard-edged sun glints.
    half gleam = pow(saturate(dot(normal, normalize(view + _MainLightPosition.xyz))), 260);
    color += smoothstep(0.45, 0.55, gleam) * 0.35 * shade * bright * (1 - swamp);

    half cover = max(foam.x * 0.96, foam.y * 0.8);
#ifdef SWAMP_WATER
    // Still water: foam only in places, and no white outline from afar.
    cover *= lerp(0.12, 1, smoothstep(0.42, 0.66, TinyNoise(p * 0.13 + 9.2))) * (1 - 0.85 * smoothstep(25, 75, far));
#endif
    color = lerp(color, _FoamColor.rgb * bright, cover);

#ifdef SWAMP_WATER
    UNITY_BRANCH
    if (_WeedAmount > 0)
    {
        float soft = 0.006 + far * 0.0012;
        half close = 1 - smoothstep(70, 130, far);
        half drop = Weed(cast + _MainLightPosition.xz * 0.12 + touch * 0.2, soft * 6).x;
        color *= 1 - 0.16 * drop * close;
        half2 leaf = Weed(p + touch * 0.2, soft);
        half3 green = _WeedColor.rgb * lerp(0.85, 1.08, leaf.y) * bright;
        color = lerp(color, green, leaf.x * close);
    }
#endif
    return half4(TinyFog(color, i.positionWS), region);
}
