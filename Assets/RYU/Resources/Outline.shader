Shader "TinyWorld/Outline"
{
    Properties
    {
        _Color("Color", Color) = (1,1,1,1)
        _Width("Width (px at 1080p)", Float) = 4
        _Lift("Lift (m)", Float) = 0.35
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZTest Always
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"

            Texture2D<float> _OutlineMask;
            CBUFFER_START(UnityPerMaterial)
                half4 _Color;
                float _Width, _Lift;
            CBUFFER_END

            float4 Vert(uint id : SV_VertexID) : SV_POSITION { return GetFullScreenTriangleVertexPosition(id); }

            float Ring(float2 pixel, float radius)
            {
                float near = 0;
                for (int i = 0; i < 16; i++)
                {
                    float2 way;
                    sincos(i * 0.3927, way.y, way.x);
                    near = max(near, _OutlineMask.Load(int3(clamp(pixel + way * radius, 0, _ScreenSize.xy - 1), 0)));
                }
                return near;
            }

            half4 Frag(float4 position : SV_POSITION) : SV_Target
            {
                float2 pixel = position.xy;
                if (_OutlineMask.Load(int3(pixel, 0)) > 0) discard;
                float size = _Width * _ScreenSize.y / 1080;
                float inner = max(Ring(pixel, size * 0.5), Ring(pixel, size)), outer = Ring(pixel, size + 1);
                float near = max(inner, outer);
                if (near <= 0) discard;
                float gap = LinearEyeDepth(LoadSceneDepth(uint2(pixel)), _ZBufferParams) - LinearEyeDepth(near, _ZBufferParams);
                if (gap < -_Lift) discard;
                return half4(_Color.rgb, _Color.a * (inner > 0 ? 1 : 0.45));
            }
            ENDHLSL
        }
    }
}
