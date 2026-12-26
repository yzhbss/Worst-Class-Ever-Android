// Copyright (c) 2016 Unity Technologies. MIT license (see license.txt)
Shader "Hidden/TerrainEngine/Details/UniversalPipeline/WavingDoublePass"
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
        Tags {"Queue" = "Geometry+200" "RenderType" = "Grass" "IgnoreProjector" = "True" "RenderPipeline" = "UniversalPipeline" "UniversalMaterialType" = "SimpleLit" }//"DisableBatching"="True"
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
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ LIGHTMAP_SHADOW_MIXING
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ SHADOWS_SHADOWMASK
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ _LIGHT_LAYERS
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ _FORWARD_PLUS
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile _ EVALUATE_SH_MIXED EVALUATE_SH_VERTEX
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _SHADOWS_SOFT
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _LIGHT_COOKIES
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
            #pragma instancing_options renderinglayer

            #pragma vertex WavingGrassVert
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

        // This pass is used when drawing to a _CameraNormalsTexture texture with the forward renderer or the depthNormal prepass with the deferred renderer.
        Pass
        {
            Name "DepthNormalsOnly"
            Tags{"LightMode" = "DepthNormalsOnly"}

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

            // -------------------------------------
            // Unity defined keywords
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_fragment _ _GBUFFER_NORMALS_OCT // forward-only variant

            //--------------------------------------
            // GPU Instancing
            // [Port] removed (terrain detail shader unused; was causing huge shader variant variance): #pragma multi_compile_instancing

            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassInput.hlsl"
            #include "Assets/ShaderPackages/Universal/Shaders/Terrain/WavingGrassDepthNormalsPass.hlsl"
            ENDHLSL
        }
    }
}
