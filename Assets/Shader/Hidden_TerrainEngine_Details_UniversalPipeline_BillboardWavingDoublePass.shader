// Copyright (c) 2016 Unity Technologies. MIT license (see license.txt)
Shader "Hidden/TerrainEngine/Details/UniversalPipeline/BillboardWavingDoublePass"
{
    Properties
    {
        _WavingTint ("Fade Color", Color) = (.7,.6,.5, 0)
        _MainTex ("Base (RGB) Alpha (A)", 2D) = "white" {}
        _WaveAndDistance ("Wave and distance", Vector) = (12, 3.6, 1, 1)
        _Cutoff ("Cutoff", float) = 0.5
    }
    SubShader
    {
        Tags {"Queue" = "Geometry+200" "RenderType" = "GrassBillBoard" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "SimpleLit" }//"DisableBatching"="True"
        Cull Off
        LOD 200

        Pass
        {
            AlphaToMask On

            HLSLPROGRAM
            #pragma target 2.0

            // -------------------------------------
            // Universal Pipeline keywords
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ SHADOWS_SHADOWMASK
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ _FORWARD_PLUS
            #include_with_pragmas "Assets/ShaderPackages/Core/ShaderLibrary/FoveatedRenderingKeywords.hlsl"

            // -------------------------------------
            // Unity defined keywords
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ DIRLIGHTMAP_COMBINED
            // [Port] LIGHTMAP_ON removed: terrain detail shaders are unused, avoids variant explosion when lightmap variants are kept
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fog
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ DEBUG_DISPLAY

            //--------------------------------------
            // GPU Instancing
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_instancing

            #pragma vertex WavingGrassBillboardVert
            #pragma fragment LitPassFragmentGrass
            #define _ALPHATEST_ON

            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassInput.hlsl"
            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags{"LightMode" = "DepthOnly"}

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex DepthOnlyVertex
            #pragma fragment DepthOnlyFragment

            // -------------------------------------
            // Material Keywords
            #define _ALPHATEST_ON
            #pragma shader_feature_local_fragment _GLOSSINESS_FROM_BASE_ALPHA

            //--------------------------------------
            // GPU Instancing
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_instancing

            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassInput.hlsl"
            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassPasses.hlsl"
            ENDHLSL
        }

        Pass
        {
            Name "DepthNormals"
            Tags{"LightMode" = "DepthNormals"}

            ZWrite On
            Cull Off

            HLSLPROGRAM
            #pragma target 2.0

            #pragma vertex DepthNormalOnlyVertex
            #pragma fragment DepthNormalOnlyFragment

            // -------------------------------------
            // Material Keywords
            #define _ALPHATEST_ON
            #pragma shader_feature_local_fragment _GLOSSINESS_FROM_BASE_ALPHA

            //--------------------------------------
            // GPU Instancing
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_instancing

            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassInput.hlsl"
            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
