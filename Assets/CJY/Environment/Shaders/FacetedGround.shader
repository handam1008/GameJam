Shader "CJY/Nature/Faceted Ground"
{
    Properties
    {
        [NoScaleOffset] _GroundMap("Biome color / lava mask (A)", 2D) = "white" {}
        _MapRect("World map origin / size", Vector) = (-660,-473,1320,990)
        _ShadowColor("Cool shadow tint", Color) = (0.68,0.74,0.78,1)
        _RockColor("Cliff color", Color) = (0.59,0.61,0.58,1)
        [HDR] _LavaColor("Lava glow", Color) = (1.5,0.65,0.16,1)
        _Bands("Light bands", Range(2,5)) = 3
        _ColorSteps("Palette steps (legacy)", Range(5,32)) = 18
        _FacetStrength("Flat face normals", Range(0,1)) = 0.45
        _AmbientStrength("Ambient fill", Range(0,1)) = 0.18
        _ShadowStrength("Cast shadow strength", Range(0,1)) = 0.55
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry" }
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_GroundMap); SAMPLER(sampler_GroundMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _MapRect;
            half4 _ShadowColor, _RockColor, _LavaColor;
            float _Bands, _ColorSteps, _FacetStrength, _AmbientStrength, _ShadowStrength;
        CBUFFER_END
        half4 _TWFogColor;
        float4 _TWFogParams;
        half4 _TWAmbientSky, _TWAmbientEquator, _TWAmbientGround;
        float3 _LightDirection;
        float3 _LightPosition;
        struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; UNITY_VERTEX_INPUT_INSTANCE_ID UNITY_VERTEX_OUTPUT_STEREO };
        Varyings Vert(Attributes v)
        {
            Varyings o = (Varyings)0;
            UNITY_SETUP_INSTANCE_ID(v); UNITY_TRANSFER_INSTANCE_ID(v,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            return o;
        }
        half3 FaceNormal(Varyings i)
        {
            half3 n = normalize(i.normalWS);
            half3 flat = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
            flat *= dot(flat,n) < 0 ? -1 : 1;
            return normalize(lerp(n,flat,_FacetStrength));
        }
        ENDHLSL
        Pass
        {
            Name "Forward"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float2 uv = (i.positionWS.xz-_MapRect.xy)/_MapRect.zw;
                half4 map = SAMPLE_TEXTURE2D(_GroundMap,sampler_GroundMap,uv);
                half3 n = FaceNormal(i);
                // Keep the authored biome and road colors. Per-channel posterization
                // creates unrelated contour lines across the continuous height map.
                half steep = 1-smoothstep(0.42,0.76,normalize(i.normalWS).y);
                half3 base = map.rgb * lerp(1,0.94,steep);
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                    float4 shadowCoord=TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light light = GetMainLight(shadowCoord);
                // Terrain needs its slope cue. Half-Lambert pushed almost all
                // upward-facing hills into the same brightest band.
                half diffuse = saturate(dot(n,light.direction));
                half count=max(1,round(_Bands)-1);
                half scaled=diffuse*count;
                half edge=max(0.04,fwidth(scaled));
                half band=saturate((floor(scaled)+smoothstep(0.5-edge,0.5+edge,frac(scaled)))/count);
                band=lerp(diffuse,band,0.65);
                half3 lighting=lerp(_ShadowColor.rgb,half3(1.02,1.01,0.99),band);
                half3 ambient=lerp(_TWAmbientEquator.rgb,n.y>0?_TWAmbientSky.rgb:_TWAmbientGround.rgb,abs(n.y));
                half3 lit=base*(lighting*lerp(half3(1,1,1),light.color,0.22)+ambient*_AmbientStrength);
                // A cool wash under the trees ties them to the meadow without
                // drawing contour steps across the original ground texture.
                half cast=(1-light.shadowAttenuation)*_ShadowStrength;
                lit*=lerp(half3(1,1,1), half3(0.25,0.36,0.68),cast);
                lit+=half3(0.012,0.009,0.045)*cast;
                lit += map.a*map.rgb*_LavaColor.rgb*(0.9+0.1*sin(_Time.y*1.2));
                float fog = saturate((distance(i.positionWS,_WorldSpaceCameraPos)-_TWFogParams.x)/max(1,_TWFogParams.y-_TWFogParams.x));
                lit = lerp(lit,_TWFogColor.rgb,fog*fog*(3-2*fog)*_TWFogParams.z);
                return half4(lit,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            Varyings ShadowVert(Attributes v)
            {
                Varyings o=Vert(v);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                float3 direction=normalize(_LightPosition-o.positionWS);
                #else
                float3 direction=_LightDirection;
                #endif
                o.positionCS=ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(o.positionWS,o.normalWS,direction)));
                return o;
            }
            half4 DepthFrag(Varyings i):SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            half4 DepthFrag(Varyings i):SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex Vert
            #pragma fragment Normals
            #pragma multi_compile_instancing
            half4 Normals(Varyings i):SV_Target { return half4(FaceNormal(i),0); }
            ENDHLSL
        }
    }
}
