Shader "CJY/Nature/Original Swamp Cartoon"
{
    Properties
    {
        [NoScaleOffset] _ShoreMap("Shore Distance (R, -4~12 m), Swamp (G), Depth (B, 0~4 m)", 2D) = "white" {}
        [NoScaleOffset] _WaveMap("Waves (slope, crest)", 2DArray) = "gray" {}
        [NoScaleOffset] _FoamTex("Shore Foam (R), Surface Foam (G)", 2D) = "black" {}
        _MapRect("Map Rect (origin, size)", Vector) = (-240,-172,480,360)
        _ShallowColor("Sky Sheen", Color) = (0.36,0.55,0.48,1)
        [HideInInspector] _DeepColor("Deep", Color) = (0.1,0.46,0.52,1)
        _SwampColor("Swamp Deep", Color) = (0.14,0.36,0.33,1)
        _SwampMiddle("Swamp Green", Color) = (0.24,0.45,0.37,1)
        _SwampOlive("Swamp Olive", Color) = (0.31,0.45,0.33,1)
        _SwampEdge("Swamp Edge", Color) = (0.36,0.44,0.31,1)
        _EdgeOpacity("Opacity Except Deepest", Range(0,1)) = 0.3
        _DeepOpacity("Deepest Opacity", Range(0,1)) = 0.97
        _BedTone("Bed Takes Water Color", Range(0,1)) = 0.85
        _WeedColor("Duckweed", Color) = (0.31,0.75,0,1)
        _WeedAmount("Duckweed Amount", Range(0,1)) = 0.5
        _WeedSize("Duckweed Size (m)", Range(0.05,0.6)) = 0.24
        _WeedDrift("Duckweed Drift (m per s)", Range(0,0.5)) = 0.12
        _FoamColor("Foam", Color) = (1,1,1,1)
        _FoamReach("Foam Reach (m)", Range(0.1,5)) = 2.4
        _FoamSpeed("Foam Speed", Range(0,3)) = 0.9
        _FoamTile("Shore Foam Tile (m)", Range(2,20)) = 8
        [HideInInspector] _SurfaceTile("Surface Foam Tile (m)", Float) = 18
        [HideInInspector] _SurfaceCutoff("Surface Foam Cutoff", Float) = 0.6
        _ClearDepth("Clear Water Depth (m)", Range(0.5,10)) = 3.5
        _TideHeight("Tide Height (m)", Range(0,0.15)) = 0.05
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "Transparent-49" }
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
            #define SWAMP_WATER
            #include "OriginalCartoonWater.hlsl"
            ENDHLSL
        }
    }
}
