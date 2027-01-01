Shader "School/Player Invisibility" {
	Properties {
		_CloakTint ("轮廓颜色", Vector) = (0.72,0.82,0.86,1)
		_EdgeOpacity ("轮廓强度", Range(0, 0.5)) = 0.22
		_EdgeWidthPixels ("轮廓宽度（像素）", Range(0.5, 8)) = 3
		_DistortionPixels ("折射偏移（1080p 像素）", Range(0, 18)) = 9
		_RefractionStrength ("折射混合强度", Range(0, 1)) = 0.85
		_RippleSpeed ("扰动速度", Range(0, 3)) = 1
		_RippleContrast ("波纹明暗", Range(0, 0.35)) = 0.15
		[HideInInspector] _CloakMask ("原材质透明遮罩", 2D) = "white" {}
		[HideInInspector] _CloakCutoff ("原材质裁剪", Range(0, 1)) = 0
		[HideInInspector] _CloakGroup ("玩家剪影编号", Float) = 0
		[HideInInspector] _CloakVisibility ("玩家剪影可见度", Range(0, 1)) = 1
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