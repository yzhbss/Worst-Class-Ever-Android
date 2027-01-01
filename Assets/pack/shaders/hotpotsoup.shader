Shader "WorstClassEver/URP/HotpotSoup" {
	Properties {
		[Header(Colors)] _BaseColor ("Base Color", Vector) = (0.78,0.18,0.08,1)
		_DeepColor ("Deep Color", Vector) = (0.3,0.05,0.02,1)
		_OilColor ("Oil Color", Vector) = (1,0.5,0.1,1)
		_RimColor ("Rim Color", Vector) = (1,0.42,0.08,1)
		_SpecColor ("Spec Color", Vector) = (1,0.88,0.7,1)
		[Header(Textures)] _NoiseTex ("Noise Texture", 2D) = "white" {}
		[Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
		[Header(Wave)] _WaveTiling ("Wave Tiling", Range(0.1, 20)) = 4
		_WaveSpeed1 ("Wave Speed 1", Vector) = (0.08,0.03,0,0)
		_WaveSpeed2 ("Wave Speed 2", Vector) = (-0.05,0.07,0,0)
		_NormalStrength ("Normal Strength", Range(0, 3)) = 1.2
		_DistortStrength ("Distort Strength", Range(0, 0.2)) = 0.03
		[Header(Oil)] _OilTiling ("Oil Tiling", Range(0.1, 20)) = 6
		_OilIntensity ("Oil Intensity", Range(0, 1)) = 0.65
		[Header(Bubbles)] _BubbleTiling ("Bubble Tiling", Range(1, 50)) = 15
		_BubbleSpeed ("Bubble Speed", Range(0, 5)) = 1.4
		_BubbleThreshold ("Bubble Threshold", Range(0, 1)) = 0.84
		_BubbleSoftness ("Bubble Softness", Range(0.001, 0.2)) = 0.05
		[Header(Lighting)] _Smoothness ("Smoothness", Range(0, 1)) = 0.75
		_SpecIntensity ("Spec Intensity", Range(0, 3)) = 1
		_FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
		_EmissionIntensity ("Emission Intensity", Range(0, 3)) = 0.7
		[Header(Transparency)] _Alpha ("Alpha", Range(0, 1)) = 0.96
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
}