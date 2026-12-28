Shader "TinyWorld/TankLiquid"
{
    Properties
    {
        _Shallow("Shallow", Color) = (0.36, 0.8, 0.9, 0.42)
        _Deep("Deep", Color) = (0.05, 0.32, 0.55, 0.88)
        _Sky("Sky Reflection", Color) = (0.82, 0.95, 1, 1)
        _Ripple("Ripple", Range(0,1)) = 0.35
        _Speed("Ripple Speed", Float) = 1
        _Gloss("Gloss", Float) = 180
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite On
            Cull Back
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _Shallow, _Deep, _Sky;
                float _Ripple, _Speed, _Gloss;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalOS : TEXCOORD1;
                float3 positionOS : TEXCOORD2;
                float4 color : TEXCOORD3;
                float2 flow : TEXCOORD4;
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionOS = v.positionOS.xyz;
                o.positionWS = TransformObjectToWorld(o.positionOS);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalOS = v.normalOS;
                o.color = v.color;
                o.flow = clamp(v.uv, -2, 2);
                return o;
            }

            float Height(float2 p, float t) { return TinyNoise(p * 2.6 + t * 0.6) * 0.6 + TinyNoise(p * 5.7 - t * 0.9) * 0.4; }

            float3 Bump(float2 p, float t)
            {
                float e = 0.06, h = Height(p, t);
                return float3(h - Height(p + float2(e, 0), t), h, h - Height(p + float2(0, e), t));
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float t = _Time.y * _Speed;
                float a = frac(t * 0.5), b = frac(t * 0.5 + 0.5);
                float3 ripple = lerp(Bump(i.positionOS.xz - i.flow * a, t), Bump(i.positionOS.xz - i.flow * b + 7.3, t), abs(1 - 2 * a));
                float up = saturate(i.normalOS.y);
                float3 n = normalize(i.normalOS) + float3(ripple.x, 0, ripple.z) * _Ripple * (2 + length(i.flow) * 3) * up;
                n = TransformObjectToWorldNormal(normalize(n));
                float3 view = GetWorldSpaceNormalizeViewDir(i.positionWS);
                Light light = GetMainLight(TransformWorldToShadowCoord(i.positionWS));

                float depth = i.color.r * 2;
                float4 body = lerp(_Shallow, _Deep, 1 - exp(-depth * 2.4));
                float shade = lerp(0.6, 1, light.shadowAttenuation);
                float3 color = body.rgb * (light.color * (0.45 + 0.35 * saturate(dot(n, light.direction))) * shade + _TWAmbientSky.rgb);
                float fresnel = 0.04 + 0.75 * pow(1 - saturate(dot(n, view)), 4);
                color = lerp(color, _Sky.rgb, fresnel * up);
                float spec = pow(saturate(dot(n, normalize(light.direction + view))), _Gloss) * light.shadowAttenuation;
                color += light.color * spec * 1.6;
                float foam = saturate(i.color.g * 1.2 - 0.7 + ripple.y * 0.95) * step(0.02, i.color.g) * up;
                float shore = saturate(1 - depth * 9) * step(0.001, depth) * smoothstep(0.5, 0.75, ripple.y) * 0.5 * up;
                foam = max(foam, shore * step(0.5, _Speed));
                color = lerp(color, 0.97, foam);
                float alpha = saturate(max(max(body.a, fresnel * up), foam) + spec);
                return half4(TinyFog(color, i.positionWS), alpha);
            }
            ENDHLSL
        }
    }
}
