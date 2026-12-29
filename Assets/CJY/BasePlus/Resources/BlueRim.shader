Shader "BasePlus/BlueRim"
{
    // 물건 위에 겹쳐 그리는 빛. 가장자리일수록 밝고, 아래에서 위로 빛줄기가 훑고 지나간다.
    Properties { _Color ("Color", Color) = (0.2, 0.6, 1, 1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            ZTest LEqual
            Offset -1, -1
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
            CBUFFER_END
            struct Input { float4 position : POSITION; float3 normal : NORMAL; };
            struct Middle { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; };
            Middle vert(Input v)
            {
                Middle o;
                o.world = TransformObjectToWorld(v.position.xyz);
                o.clip = TransformWorldToHClip(o.world);
                o.normal = TransformObjectToWorldNormal(v.normal);
                return o;
            }
            half4 frag(Middle i) : SV_Target
            {
                float3 view = normalize(GetWorldSpaceViewDir(i.world));
                half rim = pow(1.0 - saturate(dot(normalize(i.normal), view)), 1.6);
                half sweep = smoothstep(0.82, 1.0, frac(i.world.y * 0.28 - _Time.y * 0.35));
                half light = saturate(0.34 + rim * 0.66 + sweep * 0.3);
                return half4(_Color.rgb * (1.0 + rim * 0.6), saturate(_Color.a * light));
            }
            ENDHLSL
        }
    }
}
