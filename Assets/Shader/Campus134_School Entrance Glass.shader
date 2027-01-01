Shader "Campus134/School Entrance Glass" {
	Properties {
		[NoScaleOffset] _Courtyard ("134 Courtyard", 2D) = "white" {}
		_Glass ("Glass tint", Vector) = (0.93,0.985,1,1)
		_Depth ("School gate depth (m)", Range(4, 40)) = 16.45
		_CaptureInset ("Capture distance beyond glass (m)", Float) = 1.217
		_Pane ("Pane centres (abs X, Y) and half extents", Vector) = (0.745,1.486,0.4775,0.5695)
		_EyeHeight ("Capture height (m)", Float) = 1.44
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