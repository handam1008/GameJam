Shader "CJY/Nature/Faceted Toon"
{
    Properties
    {
        [MainColor] _BaseColor("Base Color", Color) = (0.52,0.74,0.38,1)
        [MainTexture] _BaseMap("Base Texture", 2D) = "white" {}
        [Enum(Off,0,Front,1,Back,2)] _Cull("Face Culling", Float) = 0
        [Toggle] _AlphaClip("Alpha Cutout", Float) = 0
        _Cutoff("Alpha Cutoff", Range(0,1)) = 0.5
        _TextureStrength("Texture Color Strength", Range(0,1)) = 1
        _TopColor("Top Color (A = amount)", Color) = (1,1,1,0)
        _TopRange("Top Range (object height)", Vector) = (0,1,0,0)
        _UseTopColor("Use Top Color", Range(0,1)) = 1
        [HDR] _EmissionColor("Emission", Color) = (0,0,0,0)
        _Sway("Vegetation Sway", Float) = 0
        _ShadowColor("Shadow Tint", Color) = (0.46,0.61,0.64,1)
        _ShadowMask("Painted Shadow Mask (linear)", 2D) = "white" {}
        _UseVertexColor("Use Mesh Vertex Colors", Range(0,1)) = 0
        _FacetStrength("Flat Face Normals", Range(0,1)) = 1
        [Toggle] _NearCut("Clear Camera Path To Player", Float) = 0
        _Bands("Light Bands", Range(2,5)) = 3
        _BandSoftness("Band Edge Softness", Range(0.001,0.2)) = 0.035
        _LightBias("Half Lambert Bias", Range(-0.4,0.4)) = 0
        _ShadowStrength("Received Shadow Strength", Range(0,1)) = 0.65
        _AmbientStrength("Ambient Fill", Range(0,1)) = 0.22
        _RimColor("Rim Color", Color) = (0.84,0.94,0.70,1)
        _RimStrength("Rim Strength", Range(0,0.5)) = 0.06
        _RimPower("Rim Power", Range(1,8)) = 4
        _OutlineColor("Ink", Color) = (0.22,0.2,0.36,1)
        _OutlineWidth("Ink at 1080p (px)", Range(0,3)) = 0
        _InkDistance("Fade Ink Beyond (m)", Range(1,80)) = 40
        _BakedDetail("Baked UV3 / UV4", Range(0,1)) = 0
        _Occlusion("Canopy Occlusion", Range(0,1)) = 0.4
        _Variation("Instance Hue Variation", Range(0,0.3)) = 0.08
        _Glint("Sunlit Accents", Range(0,0.5)) = 0
    }

    // URP is selected only when the project runs a Universal Render Pipeline.
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" "RenderPipeline"="UniversalPipeline" }
        LOD 200
        Cull [_Cull]
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "NatureAtmosphere.hlsl"
        half4 _TWAmbientSky, _TWAmbientEquator, _TWAmbientGround, _TWShadowTint;
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor, _ShadowColor, _RimColor, _TopColor, _EmissionColor;
            float4 _TopRange;
            half _AlphaClip, _Cutoff, _TextureStrength, _UseTopColor, _Sway;
            half _UseVertexColor, _Bands, _BandSoftness, _LightBias;
            half _FacetStrength, _NearCut;
            half _ShadowStrength, _AmbientStrength, _RimStrength, _RimPower;
            half4 _OutlineColor;
            half _OutlineWidth, _InkDistance, _BakedDetail, _Occlusion, _Variation, _Cull, _Glint;
        CBUFFER_END
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        TEXTURE2D(_ShadowMask); SAMPLER(sampler_ShadowMask);
        float3 CJYWorldPosition(float3 p, float height)
        {
            float3 ws=TransformObjectToWorld(p);
            float wave=sin(_Time.y*1.7+ws.x*0.35+ws.z*0.22)+0.5*sin(_Time.y*3.9+ws.x*1.1+ws.z*0.9);
            ws.xz+=float2(0.9,0.45)*wave*max(0.0,height)*_Sway*0.22;
            return ws;
        }
        void CJYClip(float2 uv) { if(_AlphaClip>0.5) clip(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).a-_Cutoff); }
        float3 CJYSoftNormal(float3 face, float3 smoothOS)
        {
            return TransformObjectToWorldNormal(lerp(face,smoothOS,_BakedDetail*step(0.1,dot(smoothOS,smoothOS))));
        }
        ENDHLSL
        Pass
        {
            Name "ForwardToon"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "NatureRamp.hlsl"
            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 detail : TEXCOORD2;
                float3 smoothOS : TEXCOORD3;
                float2 mergedHeight : TEXCOORD4;
                half4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half4 color : COLOR;
                half fog : TEXCOORD3;
                float heightOS : TEXCOORD4;
                half3 detail : TEXCOORD5;
                UNITY_VERTEX_INPUT_INSTANCE_ID
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Varyings Vert(Attributes input)
            {
                Varyings o = (Varyings)0;
                UNITY_SETUP_INSTANCE_ID(input);
                UNITY_TRANSFER_INSTANCE_ID(input, o);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.heightOS=lerp(input.positionOS.y,input.mergedHeight.x,input.mergedHeight.y);
                o.positionWS=CJYWorldPosition(input.positionOS.xyz,o.heightOS);
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS = CJYSoftNormal(input.normalOS,input.smoothOS);
                o.detail.xy = input.detail;
                o.detail.z = (CJYNatureHash(TransformObjectToWorld(float3(0,0,0)).xz)-0.5)*2*_Variation;
                o.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                o.color = input.color;
                o.fog = ComputeFogFactor(o.positionCS.z);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                CJYClip(i.uv);
                CJYNatureCutNear(i.positionWS,i.positionCS,_NearCut);
                half3 smoothN = normalize(i.normalWS);
                half3 n = smoothN;
                half3 flat=normalize(cross(ddy(i.positionWS),ddx(i.positionWS)));
                flat*=dot(flat,n)<0 ? -1 : 1;
                n=normalize(lerp(n,flat,_FacetStrength));
                half3 viewDir=GetWorldSpaceNormalizeViewDir(i.positionWS);
                if(_Cull<0.5 && dot(n,viewDir)<0) { n=-n; smoothN=-smoothN; }
                #if defined(_MAIN_LIGHT_SHADOWS_SCREEN)
                    float4 shadowCoord=ComputeScreenPos(TransformWorldToHClip(i.positionWS));
                #else
                    float4 shadowCoord=TransformWorldToShadowCoord(i.positionWS);
                #endif
                Light light = GetMainLight(shadowCoord);
                half mask = SAMPLE_TEXTURE2D(_ShadowMask, sampler_ShadowMask, i.uv).r;
                half nl = dot(n,light.direction);
                half occluded = (1-i.detail.y)*_BakedDetail*_Occlusion;
                half h = saturate(nl*0.5h + 0.5h + _LightBias - 0.29h*occluded)*mask;
                half cast = lerp(1.0h,light.shadowAttenuation,_ShadowStrength);
                half band = CJYNatureBand(h,_Bands,_BandSoftness)*cast;
                half3 paint = SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv).rgb;
                half3 albedo=lerp(half3(1,1,1),paint,_TextureStrength)*_BaseColor.rgb;
                albedo *= lerp(half3(1,1,1), i.color.rgb, _UseVertexColor);
                half top = smoothstep(_TopRange.x,max(_TopRange.y,_TopRange.x+0.001),i.heightOS);
                half tip=smoothstep(0.05h,1.0h,i.detail.x);
                tip=lerp(tip,tip*0.69h+band*0.31h,0.85h);
                top=lerp(top,tip,_BakedDetail);
                albedo=lerp(albedo,_TopColor.rgb,top*_TopColor.a*_UseTopColor);
                albedo*=1+i.detail.z*half3(1.15h,0.34h,-0.85h);
                half3 ambient=lerp(_TWAmbientEquator.rgb,n.y>0?_TWAmbientSky.rgb:_TWAmbientGround.rgb,abs(n.y));
                half3 shade=lerp(_ShadowColor.rgb,_TWShadowTint.rgb,_TWShadowTint.a*0.42h);
                half3 lighting=lerp(shade,light.color,band)+ambient*_AmbientStrength;
                half3 color=albedo*lighting*lerp(half3(1,1,1),half3(0.31h,0.38h,0.67h),occluded);
                half rim=CJYNatureRim(dot(smoothN,viewDir),nl,_RimPower)*cast;
                color+=_RimColor.rgb*light.color*rim*_RimStrength*(0.23h+0.77h*albedo);
                // A small second highlight on waxy leaves and fruit. Filter it
                // away on distant facets before it can sparkle in motion.
                half shine=dot(smoothN,SafeNormalize(light.direction+viewDir));
                half width=clamp(fwidth(shine),0.007h,0.08h);
                half speck=smoothstep(0.956h-width,0.956h+width,shine)*saturate(1-width*12);
                color+=_RimColor.rgb*light.color*speck*_Glint*band*(1-occluded);
                color+=_EmissionColor.rgb*paint;
                return half4(CJYNatureFog(MixFog(color,i.fog),i.positionWS),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "NatureInk"
            Tags { "LightMode"="SRPDefaultUnlit" }
            Cull Front
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.5
            #pragma vertex InkVert
            #pragma fragment InkFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            struct A { float4 pos:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float3 smoothOS:TEXCOORD3; float2 height:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 clipPos:SV_POSITION; float3 ws:TEXCOORD0; float2 uv:TEXCOORD1; half fog:TEXCOORD2; half fade:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
            V InkVert(A i)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.ws=CJYWorldPosition(i.pos.xyz,lerp(i.pos.y,i.height.x,i.height.y));
                o.clipPos=TransformWorldToHClip(o.ws);
                o.uv=TRANSFORM_TEX(i.uv,_BaseMap);
                o.fog=ComputeFogFactor(o.clipPos.z);
                float3 root=TransformObjectToWorld(float3(0,0,0));
                float fade=1-smoothstep(_InkDistance*0.2,_InkDistance,distance(root,_WorldSpaceCameraPos));
                o.fade=fade;
                float2 d=TransformWorldToViewDir(CJYSoftNormal(i.normal,i.smoothOS)).xy;
                d.y*=_ProjectionParams.x;
                d*=rsqrt(max(dot(d,d),0.02));
                d.x*=_ScaledScreenParams.y/_ScaledScreenParams.x;
                o.clipPos.xy+=d*(_OutlineWidth*sqrt(fade)*(2.0/1080.0))*o.clipPos.w;
                if (_OutlineWidth*fade<0.025) o.clipPos=float4(0,0,-2,1);
                return o;
            }
            half4 InkFrag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                CJYClip(i.uv);
                CJYNatureCutNear(i.ws,i.clipPos,_NearCut);
                half3 ink=_OutlineColor.rgb + _BaseColor.rgb*0.046h;
                half3 local=lerp(_BaseColor.rgb,_TopColor.rgb,_TopColor.a*0.44h);
                ink=lerp(local*0.83h,ink,smoothstep(0,0.94h,i.fade));
                return half4(CJYNatureFog(MixFog(ink,i.fog),i.ws),1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            ColorMask 0
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection, _LightPosition;
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv:TEXCOORD0; float2 mergedHeight:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
            V ShadowVert(A i)
            {
                V o = (V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_TRANSFER_INSTANCE_ID(i, o);
                o.uv=TRANSFORM_TEX(i.uv,_BaseMap);
                float3 p=CJYWorldPosition(i.positionOS.xyz,lerp(i.positionOS.y,i.mergedHeight.x,i.mergedHeight.y));
                float3 n = TransformObjectToWorldNormal(i.normalOS);
                #if defined(_CASTING_PUNCTUAL_LIGHT_SHADOW)
                    float3 l = normalize(_LightPosition - p);
                #else
                    float3 l = _LightDirection;
                #endif
                o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(p,n,l)));
                return o;
            }
            half4 ShadowFrag(V i) : SV_Target { UNITY_SETUP_INSTANCE_ID(i); CJYClip(i.uv); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On
            ColorMask R
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex DepthVert
            #pragma fragment DepthFrag
            #pragma multi_compile_instancing
            struct A { float4 positionOS : POSITION; float2 uv:TEXCOORD0; float2 mergedHeight:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS : SV_POSITION; float2 uv:TEXCOORD0; float3 positionWS:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V DepthVert(A i) { V o=(V)0; UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); o.uv=TRANSFORM_TEX(i.uv,_BaseMap); o.positionWS=CJYWorldPosition(i.positionOS.xyz,lerp(i.positionOS.y,i.mergedHeight.x,i.mergedHeight.y)); o.positionCS=TransformWorldToHClip(o.positionWS); return o; }
            half DepthFrag(V i) : SV_Target { CJYClip(i.uv); CJYNatureCutNear(i.positionWS,i.positionCS,_NearCut); return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode"="DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma target 3.0
            #pragma vertex NormalsVert
            #pragma fragment NormalsFrag
            #pragma multi_compile_instancing
            #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/PackNormalsTexture.hlsl"
            struct A { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; float3 smoothOS:TEXCOORD3; float2 mergedHeight:TEXCOORD4; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V { float4 positionCS:SV_POSITION; float3 positionWS:TEXCOORD0; half3 normalWS:TEXCOORD1; float2 uv:TEXCOORD2; UNITY_VERTEX_OUTPUT_STEREO };
            V NormalsVert(A i)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(i);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS=CJYWorldPosition(i.positionOS.xyz,lerp(i.positionOS.y,i.mergedHeight.x,i.mergedHeight.y));
                o.positionCS=TransformWorldToHClip(o.positionWS);
                o.normalWS=CJYSoftNormal(i.normalOS,i.smoothOS);
                o.uv=TRANSFORM_TEX(i.uv,_BaseMap);
                return o;
            }
            half4 NormalsFrag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                CJYClip(i.uv);
                CJYNatureCutNear(i.positionWS,i.positionCS,_NearCut);
                half3 n=normalize(i.normalWS);
                half3 flat=normalize(cross(ddy(i.positionWS),ddx(i.positionWS)));
                flat*=dot(flat,n)<0 ? -1 : 1;
                n=normalize(lerp(n,flat,_FacetStrength));
                if(_Cull<0.5 && dot(n,GetWorldSpaceNormalizeViewDir(i.positionWS))<0) n=-n;
                return half4(PackNormalWSToTexture(n),0);
            }
            ENDHLSL
        }
    }

    // Built-in fallback keeps this scene self-contained without changing project rendering settings.
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200
        Cull [_Cull]
        Pass
        {
            Name "ForwardToon"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "NatureAtmosphere.hlsl"
            #include "Lighting.cginc"
            #include "AutoLight.cginc"
            sampler2D _BaseMap, _ShadowMask;
            float4 _BaseMap_ST;
            half4 _BaseColor, _ShadowColor, _RimColor, _TopColor, _EmissionColor;
            float4 _TopRange;
            half _AlphaClip, _Cutoff, _TextureStrength, _UseTopColor, _Sway;
            half _UseVertexColor, _Bands, _BandSoftness, _LightBias;
            half _FacetStrength, _NearCut;
            half _ShadowStrength, _AmbientStrength, _RimStrength, _RimPower;
            struct A { float4 vertex:POSITION; float3 normal:NORMAL; float2 uv:TEXCOORD0; float2 mergedHeight:TEXCOORD4; half4 color:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct V
            {
                float4 pos:SV_POSITION;
                float3 worldPos:TEXCOORD0;
                half3 normal:TEXCOORD1;
                float2 uv:TEXCOORD2;
                half4 color:COLOR;
                SHADOW_COORDS(3)
                float heightOS:TEXCOORD5;
                UNITY_FOG_COORDS(4)
                UNITY_VERTEX_OUTPUT_STEREO
            };
            V Vert(A v)
            {
                V o=(V)0;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                o.worldPos=mul(unity_ObjectToWorld,v.vertex).xyz;
                o.heightOS=lerp(v.vertex.y,v.mergedHeight.x,v.mergedHeight.y);
                float wave=sin(_Time.y*1.7+o.worldPos.x*0.35+o.worldPos.z*0.22)+0.5*sin(_Time.y*3.9+o.worldPos.x*1.1+o.worldPos.z*0.9);
                o.worldPos.xz+=float2(0.9,0.45)*wave*max(0.0,o.heightOS)*_Sway*0.22;
                o.pos=mul(UNITY_MATRIX_VP,float4(o.worldPos,1));
                o.normal=UnityObjectToWorldNormal(v.normal);
                o.uv=TRANSFORM_TEX(v.uv,_BaseMap);
                o.color=v.color;
                TRANSFER_SHADOW(o);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            half4 Frag(V i):SV_Target
            {
                half4 sample=tex2D(_BaseMap,i.uv);
                if(_AlphaClip>0.5) clip(sample.a-_Cutoff);
                CJYNatureCutNear(i.worldPos,i.pos,_NearCut);
                half3 n=normalize(i.normal);
                half3 flat=normalize(cross(ddy(i.worldPos),ddx(i.worldPos)));
                flat*=dot(flat,n)<0 ? -1 : 1;
                n=normalize(lerp(n,flat,_FacetStrength));
                if(_AlphaClip>0.5 && dot(n,normalize(UnityWorldSpaceViewDir(i.worldPos)))<0) n=-n;
                half3 l=normalize(UnityWorldSpaceLightDir(i.worldPos));
                half attenuation=SHADOW_ATTENUATION(i);
                half h=saturate(dot(n,l)*0.5h+0.5h+_LightBias);
                h*=tex2D(_ShadowMask,i.uv).r*lerp(1.0h,attenuation,_ShadowStrength);
                half count=max(1.0h,round(_Bands)-1.0h);
                half scaled=h*count;
                half band=saturate((floor(scaled)+smoothstep(0.5h-_BandSoftness,0.5h+_BandSoftness,frac(scaled)))/count);
                half3 albedo=lerp(half3(1,1,1),sample.rgb,_TextureStrength)*_BaseColor.rgb*lerp(half3(1,1,1),i.color.rgb,_UseVertexColor);
                albedo=lerp(albedo,_TopColor.rgb,smoothstep(_TopRange.x,max(_TopRange.y,_TopRange.x+0.001),i.heightOS)*_TopColor.a*_UseTopColor);
                half3 lighting=lerp(_ShadowColor.rgb,half3(1,1,1),band)*lerp(_LightColor0.rgb,half3(1,1,1),_AmbientStrength);
                half rim=pow(1.0h-saturate(dot(n,normalize(UnityWorldSpaceViewDir(i.worldPos)))),_RimPower);
                half4 color=half4(albedo*lighting+_RimColor.rgb*rim*_RimStrength+_EmissionColor.rgb*sample.rgb,1);
                UNITY_APPLY_FOG(i.fogCoord,color);
                color.rgb=CJYNatureFog(color.rgb,i.worldPos);
                return color;
            }
            ENDCG
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On
            ZTest LEqual
            CGPROGRAM
            #pragma vertex VertShadow
            #pragma fragment FragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            sampler2D _BaseMap;
            float4 _BaseMap_ST;
            float _AlphaClip,_Cutoff;
            struct V { V2F_SHADOW_CASTER; float2 uv:TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };
            V VertShadow(appdata_base v) { V o; UNITY_SETUP_INSTANCE_ID(v); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o); TRANSFER_SHADOW_CASTER_NORMALOFFSET(o); o.uv=TRANSFORM_TEX(v.texcoord,_BaseMap); return o; }
            float4 FragShadow(V i):SV_Target { if(_AlphaClip>0.5) clip(tex2D(_BaseMap,i.uv).a-_Cutoff); SHADOW_CASTER_FRAGMENT(i) }
            ENDCG
        }
    }
    FallBack "Diffuse"
}
