Shader "Bus/Scenery Dither Unlit" {
	Properties {
		_BaseMap ("Base Map (RGBA)", 2D) = "white" {}
		_BaseColor ("Tint", Vector) = (1,1,1,1)
		_Cutoff ("Alpha Cutoff", Range(0.01, 1)) = 0.35
		[Enum(UnityEngine.Rendering.CullMode)] _Cull ("Render Face (Off = Both)", Float) = 0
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