Shader "TinyWorld/Sky"
{
    Properties
    {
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
            float Puff(float2 p)
            {
                float v = 0, a = 0.5;
                for (int k = 0; k < 5; k++) { v += a * TinyFbm(p); p = mul(float2x2(1.6, 1.2, -1.2, 1.6), p) + 3.7; a *= 0.5; }
                return v;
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

                float2 p = d.xz / (d.y + 0.12) * 0.55;
                float n = Puff(p), lit = Puff(p + s.xz * 0.09);
                half edge = lerp(0.62, 0.3, _CloudCover);
                half shape = smoothstep(edge, edge + 0.22, n) * smoothstep(0.02, 0.2, high);
                half3 cloud = lerp(_CloudColor.rgb * 1.05, _CloudShade.rgb, saturate((lit - 0.45) * 2.2));
                cloud += warm * pow(sun, 10) * 0.2;
                color = lerp(color + warm * disk * 2.2 * (1 - shape), cloud, shape * 0.9);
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
