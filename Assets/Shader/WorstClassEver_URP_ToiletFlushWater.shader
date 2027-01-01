Shader "WorstClassEver/URP/ToiletFlushWater" {
	Properties {
		_WaterColor ("Water tint", Vector) = (0.38,0.44,0.42,1)
		_Opacity ("Water opacity", Range(0, 1)) = 0.42
		_Reflection ("Soft reflections", Range(0, 1)) = 0.35
		_FoamAmount ("Foam amount", Range(0, 1)) = 0.42
		_SwirlSpeed ("Swirl speed", Float) = 1
		_FunnelDepth ("Funnel depth", Float) = 0.018
		_IdleLevelOffset ("Resting level offset", Float) = -0.013
		_WaterDrop ("Current water level drop", Float) = 0
		_VortexCenter ("Drain center", Vector) = (-0.14,-0.12,0,0)
		_Flush ("Flow strength", Range(0, 1)) = 0
		_FlowTime ("Flow time", Float) = 0
		_Drain ("Funnel strength", Range(0, 1)) = 0
		_Curtain ("Inner wall flow", Float) = 0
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