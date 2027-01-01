Shader "WorstClassEver/DroneRotorBlur" {
	Properties {
		_BladeColor ("Blade tint", Vector) = (0.1,0.1,0.1,1)
		_TipColor ("Tip tint", Vector) = (0.65,0.025,0.035,1)
		_Opacity ("Sweep opacity", Range(0, 1)) = 0.65
		_MotionStrength ("Motor load", Range(0, 1.5)) = 1
		_Radius ("Rotor radius", Float) = 0.0495
		_SpinDirection ("Spin direction", Float) = 1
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