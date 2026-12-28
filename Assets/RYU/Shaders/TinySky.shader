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
            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                half3 color = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.2, d.y));
                color = lerp(color, _TopColor.rgb, smoothstep(0.15, 0.75, d.y));
                float sun = dot(d, normalize(_SunDirection.xyz));
                color += _SunColor.rgb * (smoothstep(0.9975, 0.9985, sun) + pow(saturate(sun), 90) * 0.22 + pow(saturate(sun), 8) * 0.1);

                if (d.y > 0.02)
                {
                    float2 uv = d.xz / (d.y + 0.42) * 1.9 + _Time.y * float2(0.012, 0.004);
                    uv += float2(TinyNoise(uv * 2.3), TinyNoise(uv * 2.3 + 11)) * 0.45;
                    float n = TinyFbm(uv);
                    float lit = TinyFbm(uv + _SunDirection.xz * 0.14);
                    float fade = smoothstep(0.03, 0.16, d.y);
                    half3 cloud = lerp(_CloudShade.rgb, _CloudColor.rgb, smoothstep(-0.02, 0.05, n - lit + 0.02));
                    color = lerp(color, cloud, smoothstep(0, 0.05, n - lerp(0.72, 0.34, _CloudCover)) * fade * 0.92);
                }
                return half4(color, 1);
            }
            ENDHLSL
        }
    }
}
