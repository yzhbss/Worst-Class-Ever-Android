Shader "WorstClassEver/134/Plane Tree Breeze" {
	Properties {
		_BaseMap ("Leaf cards", 2D) = "white" {}
		_BaseColor ("Leaf tint", Vector) = (0.67,0.746,0.724,1)
		_Cutoff ("Alpha cutoff", Range(0, 1)) = 0.44
		_ShadowDensity ("Shadow density", Range(0, 1)) = 0.306
		_Sway ("Branch travel (m)", Range(0, 0.28)) = 0.158
		_Flutter ("Leaf flutter (m)", Range(0, 0.06)) = 0.032
		_WindSpeed ("Breeze speed", Range(0, 2)) = 1.02
		_Phase ("Time offset (s)", Float) = 0
		_Transmission ("Backlighting", Range(0, 0.45)) = 0.14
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