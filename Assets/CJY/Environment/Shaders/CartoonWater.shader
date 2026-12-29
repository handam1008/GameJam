Shader "CJY/Nature/Cartoon Water"
{
    Properties
    {
        _ShallowColor("Shallow Mint", Color) = (0.25,0.77,0.73,1)
        _DeepColor("Deep Teal", Color) = (0.06,0.37,0.52,1)
        _FoamColor("Foam", Color) = (0.80,0.98,0.92,0.9)
        _HighlightColor("Drawn Highlights", Color) = (0.59,0.91,0.88,1)
        _DepthMap("Baked World Depth (R), Swamp (G)", 2D) = "white" {}
        _MapRect("World Map Rect (origin XZ, size XZ)", Vector) = (-660,-473,1320,990)
        [Toggle] _UseDepthMap("Use Baked World Depth", Float) = 0
        _DepthScale("Baked Depth Scale (meters)", Float) = 4
        _SwampColor("Swamp Water", Color) = (0.29,0.53,0.47,1)
        _DepthRange("Depth Color Distance", Float) = 3
        _FallbackDepth("Depth Without Camera Texture", Float) = 1.2
        [Toggle] _UseDepth("Use Camera Depth Texture", Float) = 0
        _ShoreMask("Optional Painted Shore Mask", 2D) = "black" {}
        _UseShoreMask("Painted Shore Strength", Range(0,1)) = 0
        _FoamWidth("Intersection Foam Width", Range(0.01,2)) = 0.4
        _FoamAmount("Drifting Foam", Range(0,1)) = 0.18
        _PatternScale("Pattern Scale", Range(0.1,5)) = 0.8
        _FlowSpeed("Flow Speed", Range(0,3)) = 0.55
        _ColorBands("Color Bands", Range(2,8)) = 4
        _WaveAmplitude("Wave Height", Range(0,0.3)) = 0.035
        _WaveSpeed("Wave Speed", Range(0,3)) = 0.65
        _Opacity("Opacity", Range(0,1)) = 0.9
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Name "CartoonWater"
            Tags { "LightMode"="UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "CartoonWaterCommon.hlsl"
            #include "NatureAtmosphere.hlsl"
            TEXTURE2D(_ShoreMask); SAMPLER(sampler_ShoreMask);
            TEXTURE2D(_DepthMap); SAMPLER(sampler_DepthMap);
            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor, _DeepColor, _FoamColor, _HighlightColor, _SwampColor;
                float4 _MapRect;
                float _UseDepthMap,_DepthScale;
                float4 _ShoreMask_ST;
                float _DepthRange, _FallbackDepth, _UseDepth, _UseShoreMask;
                float _FoamWidth, _FoamAmount, _PatternScale, _FlowSpeed, _ColorBands;
                float _WaveAmplitude, _WaveSpeed, _Opacity;
            CBUFFER_END
            struct A { float4 positionOS:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 positionCS:SV_POSITION;
                float3 positionWS:TEXCOORD0;
                float2 uv:TEXCOORD1;
                float eyeDepth:TEXCOORD2;
                half fog:TEXCOORD3;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V Vert(A i)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS=CJYWaterDisplace(TransformObjectToWorld(i.positionOS.xyz),_Time.y,_WaveAmplitude,_WaveSpeed);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.eyeDepth=-TransformWorldToView(o.positionWS).z;
                o.uv=TRANSFORM_TEX(i.uv,_ShoreMask);
                o.fog=ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float depth=_FallbackDepth;
                [branch] if(_UseDepth>0.5)
                {
                    float raw=SampleSceneDepth(GetNormalizedScreenSpaceUV(i.positionCS));
                    float sceneEye=LinearEyeDepth(raw,_ZBufferParams);
                    if(unity_OrthoParams.w>0.5)
                    {
                        #if UNITY_REVERSED_Z
                            raw=1.0-raw;
                        #endif
                        sceneEye=lerp(_ProjectionParams.y,_ProjectionParams.z,raw);
                    }
                    depth=max(0.0,sceneEye-i.eyeDepth);
                }
                float swamp=0;
                if(_UseDepthMap>0.5)
                {
                    float2 mapUV=(i.positionWS.xz-_MapRect.xy)/max(_MapRect.zw,float2(0.01,0.01));
                    float outside=max(max(-mapUV.x,mapUV.x-1),max(-mapUV.y,mapUV.y-1));
                    half2 map=SAMPLE_TEXTURE2D(_DepthMap,sampler_DepthMap,mapUV).rg;
                    depth=max(map.r*_DepthScale,smoothstep(-0.02,0,outside)*_DepthScale);
                    swamp=smoothstep(0.4,0.6,map.g);
                }
                float mask=SAMPLE_TEXTURE2D(_ShoreMask,sampler_ShoreMask,i.uv).r*_UseShoreMask;
                half4 color=CJYWaterColor(i.positionWS,GetWorldSpaceNormalizeViewDir(i.positionWS),depth,mask,_Time.y,
                    _ShallowColor,_DeepColor,_FoamColor,_HighlightColor,_DepthRange,_FoamWidth,_FoamAmount,
                    _PatternScale,_FlowSpeed,_ColorBands,_Opacity);
                color.rgb=lerp(color.rgb,_SwampColor.rgb,swamp*0.45);
                color.rgb=MixFog(color.rgb,i.fog);
                color.rgb=CJYNatureFog(color.rgb,i.positionWS);
                return color;
            }
            ENDHLSL
        }
    }
    SubShader
    {
        Tags { "RenderType"="Transparent" "Queue"="Transparent" }
        Pass
        {
            Name "CartoonWater"
            Tags { "LightMode"="ForwardBase" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "CartoonWaterCommon.hlsl"
            #include "NatureAtmosphere.hlsl"
            UNITY_DECLARE_DEPTH_TEXTURE(_CameraDepthTexture);
            sampler2D _ShoreMask,_DepthMap;
            half4 _SwampColor;
            float4 _MapRect;
            float _UseDepthMap,_DepthScale;
            float4 _ShoreMask_ST;
            half4 _ShallowColor,_DeepColor,_FoamColor,_HighlightColor;
            float _DepthRange,_FallbackDepth,_UseDepth,_UseShoreMask;
            float _FoamWidth,_FoamAmount,_PatternScale,_FlowSpeed,_ColorBands;
            float _WaveAmplitude,_WaveSpeed,_Opacity;
            struct A { float4 vertex:POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 pos:SV_POSITION;
                float3 worldPos:TEXCOORD0;
                float2 uv:TEXCOORD1;
                float4 screenPos:TEXCOORD2;
                float eyeDepth:TEXCOORD3;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V Vert(A v)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.worldPos=CJYWaterDisplace(mul(unity_ObjectToWorld,v.vertex).xyz,_Time.y,_WaveAmplitude,_WaveSpeed);
                o.pos=mul(UNITY_MATRIX_VP,float4(o.worldPos,1));
                o.eyeDepth=-mul(UNITY_MATRIX_V,float4(o.worldPos,1)).z;
                o.screenPos=ComputeScreenPos(o.pos);
                o.uv=TRANSFORM_TEX(v.uv,_ShoreMask);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                float depth=_FallbackDepth;
                [branch] if(_UseDepth>0.5)
                {
                    float raw=SAMPLE_DEPTH_TEXTURE_PROJ(_CameraDepthTexture,UNITY_PROJ_COORD(i.screenPos));
                    float sceneEye=LinearEyeDepth(raw);
                    if(unity_OrthoParams.w>0.5)
                    {
                        #if defined(UNITY_REVERSED_Z)
                            raw=1.0-raw;
                        #endif
                        sceneEye=lerp(_ProjectionParams.y,_ProjectionParams.z,raw);
                    }
                    depth=max(0.0,sceneEye-i.eyeDepth);
                }
                float swamp=0;
                if(_UseDepthMap>0.5)
                {
                    float2 mapUV=(i.worldPos.xz-_MapRect.xy)/max(_MapRect.zw,float2(0.01,0.01));
                    float outside=max(max(-mapUV.x,mapUV.x-1),max(-mapUV.y,mapUV.y-1));
                    half2 map=tex2D(_DepthMap,mapUV).rg;
                    depth=max(map.r*_DepthScale,smoothstep(-0.02,0,outside)*_DepthScale);
                    swamp=smoothstep(0.4,0.6,map.g);
                }
                float mask=tex2D(_ShoreMask,i.uv).r*_UseShoreMask;
                half4 color=CJYWaterColor(i.worldPos,normalize(UnityWorldSpaceViewDir(i.worldPos)),depth,mask,_Time.y,
                    _ShallowColor,_DeepColor,_FoamColor,_HighlightColor,_DepthRange,_FoamWidth,_FoamAmount,
                    _PatternScale,_FlowSpeed,_ColorBands,_Opacity);
                color.rgb=lerp(color.rgb,_SwampColor.rgb,swamp*0.45);
                UNITY_APPLY_FOG(i.fogCoord,color);
                color.rgb=CJYNatureFog(color.rgb,i.worldPos);
                return color;
            }
            ENDCG
        }
    }
    FallBack Off
}
