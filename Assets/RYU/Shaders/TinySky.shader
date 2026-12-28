Shader "TinyWorld/Sky"
{
    Properties
    {
        [NoScaleOffset] _CloudMap("Clouds (light, shape, overcast)", 2D) = "black" {}
        _TopColor("Top", Color) = (0.3,0.5,0.8,1)
        _MidColor("Mid", Color) = (0.6,0.8,0.9,1)
        _HorizonColor("Horizon", Color) = (1,0.8,0.65,1)
        _CloudColor("Cloud", Color) = (1,0.96,0.9,1)
        _CloudShade("Cloud Shade", Color) = (0.8,0.7,0.85,1)
        _CloudCover("Cloud Cover", Range(0,1)) = 0.5
        [HDR] _SunColor("Sun", Color) = (2,1.7,1.2,1)
        _SunDirection("Sun Direction", Vector) = (0.4,0.6,0.6,0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "TinyCommon.hlsl"
            TEXTURE2D(_CloudMap); SAMPLER(sampler_CloudMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor, _MidColor, _HorizonColor, _CloudColor, _CloudShade, _SunColor;
                float4 _SunDirection;
                float _CloudCover;
            CBUFFER_END
            struct Varyings { float4 positionCS : SV_POSITION; float3 dir : TEXCOORD0; };
            Varyings Vert(float4 positionOS : POSITION)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(positionOS.xyz);
                o.dir = positionOS.xyz;
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir), s = normalize(_SunDirection.xyz);
                float high = saturate(d.y);
                half3 color = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.22, high));
                color = lerp(color, _TopColor.rgb, smoothstep(0.1, 0.8, high));
                float sun = saturate(dot(d, s));
                half3 warm = _SunColor.rgb;
                color += warm * (pow(sun, 6) * 0.1 + pow(sun, 48) * 0.16);
                half disk = smoothstep(0.9982, 0.9988, sun);

                float turn = atan2(d.x, d.z) - atan2(s.x, s.z) + _Time.y * 0.0012;
                float2 uv = float2(0.595 + turn / 6.28318, asin(high) / 1.5708);
                half3 map = SAMPLE_TEXTURE2D_LOD(_CloudMap, sampler_CloudMap, uv, 0).rgb;
                half thick = smoothstep(0.62, 0.95, _CloudCover);
                half shape = map.g * smoothstep(0.02, 0.3, _CloudCover) * (1 - thick);
                half lining = pow(sun, 10);
                half3 cloud = lerp(_CloudShade.rgb, _CloudColor.rgb * 1.08, smoothstep(0.1, 0.72, map.r));
                cloud += warm * lining * (0.18 + 0.4 * smoothstep(0.55, 0.95, map.r));
                color = lerp(color + warm * disk * 2.2 * (1 - shape), cloud, shape * smoothstep(0, 0.05, high));
                half3 lid = lerp(_CloudShade.rgb * 0.82, _CloudColor.rgb, smoothstep(0.25, 0.9, map.b)) + warm * lining * 0.3 * map.b;
                color = lerp(color, lid, thick * smoothstep(0.03, 0.3, high) * lerp(0.55, 0.95, smoothstep(0.2, 0.7, map.b)));

                half haze = exp(-max(d.y, 0) * 14);
                half toSun = pow(saturate(dot(d, s) * 0.5 + 0.5), 6);
                half3 air = lerp(_TWFogColor.rgb, _TWFogColor.rgb * 0.55 + _MainLightColor.rgb * 0.5, toSun * 0.65);
                color = lerp(color, air, haze * 0.8);
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
