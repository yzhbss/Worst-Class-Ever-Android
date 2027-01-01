Shader "Game/TeacherSlashAir" {
	Properties {
		_BaseColor ("Sword air", Vector) = (0.94,0.97,1,0.9)
		_CoreWidth ("White edge width", Range(0.002, 0.2)) = 0.09
		_SoftWidth ("Soft air width", Range(0.01, 0.4)) = 0.2
		[HideInInspector] _Reveal ("Reveal", Range(0, 1)) = 1
		[HideInInspector] _Dissolve ("Disperse", Range(0, 1)) = 0
		[HideInInspector] _TipRetention ("Tip retention", Range(0, 1)) = 0
		[HideInInspector] _VerticalBlade ("Vertical blade", Float) = 0
		[HideInInspector] _IntersectionFade ("Intersection fade distance", Float) = 0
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