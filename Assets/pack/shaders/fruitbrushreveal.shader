Shader "Huajia/Fruit Brush Reveal" {
	Properties {
		[NoScaleOffset] _BaseMap ("Watercolor", 2D) = "white" {}
		[NoScaleOffset] _SketchMap ("Pencil Drawing", 2D) = "white" {}
		[NoScaleOffset] _StrokeOrder ("Brush Order", 2D) = "gray" {}
		[ToggleUI] _AutoPlay ("Auto Play", Float) = 1
		_Duration ("Painting Time (Seconds)", Range(0.5, 5)) = 1.7
		_Progress ("Manual Progress", Range(0, 1)) = 0
		[HideInInspector] _UsePaperUV ("Use drawing canvas", Float) = 0
		[HideInInspector] _ScratchEnabled ("Reveal under the brush", Float) = 0
		[HideInInspector] _ScratchMask ("Painted area", 2D) = "black" {}
		[HideInInspector] _RevealGrid ("Reveal end and canvas size", Vector) = (-1,1,1,0)
		[HideInInspector] _BaseColor ("Paper Tint", Vector) = (1,1,1,1)
		[HideInInspector] _Smoothness ("Smoothness", Float) = 0.0627451
		[HideInInspector] _Metallic ("Metallic", Float) = 0
		[HideInInspector] _Cull ("Cull", Float) = 2
		[HideInInspector] _ZWrite ("Depth Write", Float) = 1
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