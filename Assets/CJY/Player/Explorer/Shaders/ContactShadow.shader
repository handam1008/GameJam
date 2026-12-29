Shader "CJY/ContactShadow"
{
    // 화면 깊이로 땅의 위치를 되찾아 발 둘레만 어둡게 곱한다. 울퉁불퉁한 땅과 풀 밑동에도 그대로 붙는다.
    Properties
    {
        _Tint ("Shade", Color) = (0.36, 0.34, 0.46, 1)
        _FootAmount ("Feet", Range(0, 1)) = 0.8
        _BodyAmount ("Body", Range(0, 1)) = 0.42
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-200" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend DstColor Zero
            ZWrite Off ZTest Always Cull Front
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _Tint;
                half _FootAmount, _BodyAmount;
                float4 _Left, _Right, _Body;
            CBUFFER_END

            float4 Vert(float4 positionOS : POSITION) : SV_POSITION { return TransformObjectToHClip(positionOS.xyz); }

            half Spot(float3 p, float4 at, float spread, float tall)
            {
                float3 d = p - at.xyz;
                return at.w * exp(-dot(d.xz, d.xz) / spread) * smoothstep(tall, tall * 0.25, abs(d.y));
            }

            half4 Frag(float4 positionCS : SV_POSITION) : SV_Target
            {
                float2 uv = GetNormalizedScreenSpaceUV(positionCS);
                float depth = SampleSceneDepth(uv);
            #if !UNITY_REVERSED_Z
                depth = lerp(UNITY_NEAR_CLIP_VALUE, 1, depth);
            #endif
                float3 p = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                half feet = max(Spot(p, _Left, 0.11, 0.3), Spot(p, _Right, 0.11, 0.3)) * _FootAmount;
                half shade = 1 - (1 - feet) * (1 - Spot(p, _Body, 0.75, 0.7) * _BodyAmount);
                return half4(lerp(half3(1, 1, 1), _Tint.rgb, shade), 1);
            }
            ENDHLSL
        }
    }
}
