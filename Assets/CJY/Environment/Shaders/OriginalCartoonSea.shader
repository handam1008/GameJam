Shader "CJY/Nature/Original Water Cartoon"
{
    Properties
    {
        [NoScaleOffset] _ShoreMap("Shore Distance (R, -4~12 m), Swamp (G), Depth (B, 0~4 m)", 2D) = "white" {}
        [NoScaleOffset] _WaveMap("Waves (slope, crest)", 2DArray) = "gray" {}
        [NoScaleOffset] _FoamTex("Shore Foam (R), Surface Foam (G)", 2D) = "black" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShallowColor("Shallow", Color) = (0.5,0.85,0.88,1)
        _DeepColor("Deep", Color) = (0.18,0.5,0.7,1)
        _FoamColor("Foam", Color) = (1,1,1,1)
        _FoamReach("Foam Reach (m)", Range(0.1,5)) = 2.4
        _FoamSpeed("Foam Speed", Range(0,3)) = 0.9
        _FoamTile("Shore Foam Tile (m)", Range(2,20)) = 8
        _SurfaceTile("Surface Foam Tile (m)", Range(5,60)) = 18
        _SurfaceCutoff("Surface Foam Cutoff", Range(0.1,1)) = 0.6
        _ClearDepth("Clear Water Depth (m)", Range(0.5,10)) = 3.5
        _TideHeight("Tide Height (m)", Range(0,0.15)) = 0.05
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-50" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #include "OriginalCartoonWater.hlsl"
            ENDHLSL
        }
    }
}
