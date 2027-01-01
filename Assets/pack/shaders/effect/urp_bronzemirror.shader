Shader "Custom/URP_BronzeMirror" {
	Properties {
		[Header(Base Texture and Color)] _BaseMap ("Albedo / Base Map (RGB)", 2D) = "white" {}
		_BaseColor ("Base Tint", Vector) = (0.83,0.64,0.35,1)
		[Header(Reflection Distortion)] _ReflectionTex ("Reflection Render Target", 2D) = "white" {}
		_MirrorTint ("Mirror Tint Color", Vector) = (0.9,0.72,0.42,1)
		_ReflectionIntensity ("Reflection Intensity", Range(0, 2)) = 1
		[Header(Normal Distortion)] [NoScaleOffset] _BumpMap ("Normal Map (Distortion)", 2D) = "bump" {}
		_BumpScale ("Normal Distortion Scale", Range(0, 1)) = 0.15
		_DistortionNoise ("Secondary Noise Distort", 2D) = "gray" {}
		_DistortionSpeed ("Noise Speed (XY)", Vector) = (0.02,0.01,0,0)
		[Header(Bronze Corrosion Mask)] _PatinaMap ("Patina / Rust Mask (R:Rust Mask, G:Roughness)", 2D) = "black" {}
		_PatinaColor ("Patina / Verdigris Color", Vector) = (0.25,0.5,0.42,1)
		_PatinaAmount ("Patina Coverage", Range(0, 1)) = 0.2
		[Header(PBR Surface)] _Smoothness ("Smoothness", Range(0, 1)) = 0.85
		_Metallic ("Metallic", Range(0, 1)) = 0.9
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
	Fallback "Universal Render Pipeline/Lit"
}