Shader "Campus/134/Backpack" {
	Properties {
		_BaseMap ("织物", 2D) = "white" {}
		[NoScaleOffset] _MeshMap ("网眼", 2D) = "white" {}
		_BaseColor ("整体颜色", Vector) = (1,1,1,1)
		[HideInInspector] _Cull ("Cull", Float) = 2
		[HideInInspector] _ZWrite ("ZWrite", Float) = 1
		[HideInInspector] _Surface ("Surface", Float) = 0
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