Shader "WorstClassEver/URP/HotpotSoup_Boil" {
	Properties {
		[Header(Colors)] _BaseColor ("Base Color", Vector) = (0.78,0.18,0.08,1)
		_DeepColor ("Deep Color", Vector) = (0.3,0.05,0.02,1)
		_OilColor ("Oil Color", Vector) = (1,0.52,0.12,1)
		_RimColor ("Rim Color", Vector) = (1,0.42,0.08,1)
		_SpecColor ("Spec Color", Vector) = (1,0.88,0.7,1)
		_BubbleColor ("Bubble Color", Vector) = (1,0.82,0.55,1)
		[Header(Textures)] _NoiseTex ("Noise Texture", 2D) = "white" {}
		[Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
		[Header(Wave)] _WaveTiling ("Wave Tiling", Range(0.1, 20)) = 4
		_WaveSpeed1 ("Wave Speed 1", Vector) = (0.08,0.03,0,0)
		_WaveSpeed2 ("Wave Speed 2", Vector) = (-0.05,0.07,0,0)
		_NormalStrength ("Normal Strength", Range(0, 3)) = 1.2
		_DistortStrength ("Distort Strength", Range(0, 0.2)) = 0.03
		[Header(Oil)] _OilTiling ("Oil Tiling", Range(0.1, 20)) = 6
		_OilIntensity ("Oil Intensity", Range(0, 1)) = 0.7
		[Header(Boiling Surface)] _SurfaceHeight ("Surface Height", Range(0, 0.08)) = 0.01
		_SurfaceChop ("Surface Chop", Range(0, 3)) = 1
		_BoilArea ("Boil Area", Range(0, 1)) = 0.85
		[Header(Small Bubbles)] _BubbleSmallTiling ("Small Bubble Tiling", Range(1, 60)) = 22
		_BubbleSmallSpeed ("Small Bubble Speed", Range(0, 6)) = 2.2
		_BubbleSmallThreshold ("Small Bubble Threshold", Range(0, 1)) = 0.82
		_BubbleSmallSoftness ("Small Bubble Softness", Range(0.001, 0.2)) = 0.045
		_BubbleSmallIntensity ("Small Bubble Intensity", Range(0, 2)) = 1
		[Header(Big Bubbles)] _BubbleBigTiling ("Big Bubble Tiling", Range(1, 30)) = 9
		_BubbleBigSpeed ("Big Bubble Speed", Range(0, 6)) = 1.3
		_BubbleBigThreshold ("Big Bubble Threshold", Range(0, 1)) = 0.88
		_BubbleBigSoftness ("Big Bubble Softness", Range(0.001, 0.2)) = 0.07
		_BubbleBigIntensity ("Big Bubble Intensity", Range(0, 2)) = 0.9
		[Header(Boiling Emission)] _BubbleEmission ("Bubble Emission", Range(0, 5)) = 1.4
		_BubbleEdgeHighlight ("Bubble Edge Highlight", Range(0, 3)) = 1.2
		_BoilFlicker ("Boil Flicker", Range(0, 3)) = 1
		[Header(Lighting)] _Smoothness ("Smoothness", Range(0, 1)) = 0.78
		_SpecIntensity ("Spec Intensity", Range(0, 3)) = 1.1
		_FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
		_EmissionIntensity ("Emission Intensity", Range(0, 3)) = 0.8
		[Header(Transparency)] _Alpha ("Alpha", Range(0, 1)) = 0.97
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