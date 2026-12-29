Shader "TinyWorld/BigClear"
{
    // 이슬방울, 공기 방울처럼 속이 비치는 것
    Properties
    {
        _BaseColor("Body (A = opacity)", Color) = (0.7,0.95,1,0.25)
        _LowColor("Bottom (A = opacity)", Color) = (0.9,1,1,0.4)
        [HDR] _RimColor("Rim (A = opacity)", Color) = (0.9,1,1,0.8)
        _RimPower("Rim Power", Float) = 2.4
        _Range("Bottom, Top (object Y)", Vector) = (-1,1,0,0)
        _Shine("Shine", Range(0,4)) = 1
        _Film("Rainbow Film", Range(0,1)) = 0
        _Deep("Hide From Above Water", Range(0,1)) = 0
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull [_Cull]
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #include "Assets/RYU/Shaders/TinyCommon.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor, _LowColor, _RimColor;
                float4 _Range;
                float _RimPower, _Shine, _Film, _Deep, _Cull;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float height : TEXCOORD2; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.height = saturate((v.positionOS.y - _Range.x) / max(0.001, _Range.y - _Range.x));
                return o;
            }
            half4 Frag(Varyings i, bool front : SV_IsFrontFace) : SV_Target
            {
                half3 view = GetWorldSpaceNormalizeViewDir(i.positionWS), normal = normalize(i.normalWS) * (front ? 1 : -1);
                Light light = GetMainLight();
                half facing = saturate(dot(normal, view)), rim = pow(1 - facing, _RimPower);
                half4 body = lerp(_LowColor, _BaseColor, smoothstep(0, 0.75, i.height));
                half3 lit = body.rgb * (light.color * 0.55 + _TWAmbientSky.rgb * 1.2);
                float flow = TinyNoise(i.positionWS.xz * 0.16 + i.positionWS.y * 0.12 + _Time.y * 0.12);
                half3 film = 0.5 + 0.5 * cos(6.2832 * (rim * 1.3 + flow * 0.8 + float3(0, 0.33, 0.67)));
                half3 edge = lerp(_RimColor.rgb, film * 1.15, _Film);
                half4 color = half4(lerp(lit, edge, rim), body.a + rim * _RimColor.a);
                half3 middle = normalize(view + light.direction);
                half spark = pow(saturate(dot(normal, middle)), 260) * 3 + smoothstep(0.985, 0.99, dot(normal, normalize(view + half3(-0.55, 0.75, 0.1)))) * 0.8;
                color.rgb += spark * _Shine * light.color;
                color.a = saturate(color.a + spark * _Shine);
                color.a *= lerp(1, step(_WorldSpaceCameraPos.y, -0.6), _Deep);
                color.rgb = TinyFog(color.rgb, i.positionWS);
                return color;
            }
            ENDHLSL
        }
    }
}
