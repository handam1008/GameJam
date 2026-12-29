Shader "TinyWorld/BigLava"
{
    Properties
    {
        [NoScaleOffset] _LavaMap("Cracks, Crust, Heat", 2D) = "gray" {}
        [NoScaleOffset] _LavaNormal("Crust Normal", 2D) = "bump" {}
        _Tile("Tile (m)", Float) = 9
        _Speed("Speed (m per sec)", Float) = 0.7
        [HDR] _Dark("Dull", Color) = (0.5,0.03,0.01,1)
        [HDR] _Hot("Hot", Color) = (2.1,0.36,0.02,1)
        [HDR] _White("Hottest", Color) = (2.4,1.05,0.12,1)
        _Crust("Crust", Color) = (0.045,0.034,0.038,1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        HLSLINCLUDE
        #include "Assets/RYU/Shaders/TinyCommon.hlsl"
        CBUFFER_START(UnityPerMaterial)
            float _Tile, _Speed;
            half4 _Dark, _Hot, _White, _Crust;
        CBUFFER_END
        // uv: 물길을 가로지른 거리와 따라간 거리(m), more: 가장자리까지 거리(m), 가파름, 뜨거움, 흐름(1 강, 0 못)
        struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; float4 more : TEXCOORD1; };
        struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; half3 normalWS : TEXCOORD1; float2 uv : TEXCOORD2; float4 more : TEXCOORD3; };
        Varyings Vert(Attributes v)
        {
            Varyings o;
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            float2 roll = v.uv * 0.33 - float2(0, _Time.y * _Speed * 0.4);
            o.positionWS.y += (TinyNoise(roll) - 0.5) * 0.3 * saturate(v.more.x);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = v.uv;
            o.more = v.more;
            return o;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            TEXTURE2D(_LavaMap); SAMPLER(sampler_LavaMap);
            TEXTURE2D(_LavaNormal);

            half4 Frag(Varyings i) : SV_Target
            {
                float edge = i.more.x, river = i.more.w;
                half steep = saturate(i.more.y), hot = i.more.z;
                float2 uv = i.uv;
                // 가장자리는 느리게, 떨어지는 곳은 빠르게 흐른다
                float pace = _Speed * lerp(0.45, 1, smoothstep(0, 2.6, edge)) * lerp(1, 2.2, steep);
                float2 wander = float2(TinyNoise(uv * 0.09 + _Time.y * 0.015), TinyNoise(uv * 0.09 + 31 - _Time.y * 0.012)) - 0.5;
                float2 flow = lerp(wander * 1.1, float2(wander.x * 0.35, -1), river) * pace;
                const float beat = 0.13;
                float a = frac(_Time.y * beat), b = frac(_Time.y * beat + 0.5);
                float2 size = 1 / _Tile, bend = wander * 1.6;
                float2 ua = (uv + bend + flow * (a - 0.5) / beat) * size, ub = (uv + bend + flow * (b - 0.5) / beat) * size + float2(0.37, 0.61);
                half turn = abs(a * 2 - 1);
                half3 m = lerp(SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, ua).rgb, SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, ub).rgb, turn);
                half2 bump = lerp(SAMPLE_TEXTURE2D(_LavaNormal, sampler_LavaMap, ua).rg, SAMPLE_TEXTURE2D(_LavaNormal, sampler_LavaMap, ub).rg, turn) * 2 - 1;
                half3 wide = lerp(SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, ua.yx * 0.37 + 0.3).rgb, SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, ub.yx * 0.37 + 0.3).rgb, turn);
                half fine = SAMPLE_TEXTURE2D(_LavaMap, sampler_LavaMap, ua * 3.1 + 0.17).r;

                // 덩어리째 식은 곳과 녹아 있는 곳
                half broad = TinyFbm(uv * float2(0.16, 0.07) - float2(0, _Time.y * _Speed * 0.05) * river);
                half shell = saturate(0.52 + (broad - 0.5) * 1.7 + (0.5 - m.b) * 0.5 + (1 - hot) * 0.55 - steep * 0.75);
                shell = saturate(shell + smoothstep(1.5, 0.1, edge) * 0.75);
                half melt = saturate(wide.r * 0.95 + m.r * (0.35 + 0.6 * wide.b) + (1 - m.g) * 0.36 + fine * 0.12);
                half glow = smoothstep(shell * 0.92 - 0.12, shell * 0.92 + 0.42, melt);
                glow = saturate(glow + (1 - shell) * 0.35 * (1 - m.g));
                half pulse = 0.9 + 0.1 * sin(_Time.y * 1.7 + broad * 20);
                half warm = glow * lerp(0.62, 1.12, hot) * pulse;
                half3 fire = _Dark.rgb * smoothstep(0.02, 0.35, warm) + _Hot.rgb * smoothstep(0.25, 0.75, warm) + _White.rgb * smoothstep(0.78, 1.16, warm);

                half3 normal = TinyBump(normalize(i.normalWS), i.positionWS, i.uv, bump * half2(1, 1) * (1 - glow * 0.7) * 1.1);
                half3 crust = _Crust.rgb * lerp(0.55, 1.7, m.g);
                half3 color = TinyLit(crust, i.positionWS, normal, i.positionCS, 0.42) * (1 - glow) + fire;
                // 굳은 껍질 아래에서 비쳐 나오는 열
                color += _Dark.rgb * 0.22 * (1 - glow) * saturate(1.2 - shell);
                return half4(TinyFog(color, i.positionWS), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" } ColorMask R Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment DepthFrag
            half4 DepthFrag(Varyings i) : SV_Target { return i.positionCS.z; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" } Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment NormalFrag
            half4 NormalFrag(Varyings i) : SV_Target { return half4(NormalizeNormalPerPixel(i.normalWS), 0); }
            ENDHLSL
        }
    }
}
