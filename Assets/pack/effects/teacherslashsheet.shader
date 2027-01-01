Shader "Game/TeacherSlashSheet" {
	Properties {
		_BaseColor ("Trail color and opacity", Vector) = (0.94,0.97,1,0.28)
		_TrailLength ("Center trail length (m at 3m span)", Range(0, 1.5)) = 0.55
		_CenterRetention ("Keep more trail at center", Range(0.5, 3)) = 1.25
		_SideLengthFalloff ("Shorten trail at sides", Range(0.1, 3)) = 0.65
		_TailFalloff ("Fade toward player", Range(0.5, 4)) = 1.65
		_DistortionStrength ("Ripple strength (m)", Range(0, 0.15)) = 0.025
		_DistortionScale ("Ripple density", Range(1, 30)) = 12
		_DistortionSpeed ("Ripple speed", Range(0, 6)) = 1.4
		[HideInInspector] _ArcDepth ("Leading arc depth", Float) = 0.12
		[HideInInspector] _Reveal ("Reveal", Range(0, 1)) = 1
		[HideInInspector] _Dissolve ("Disperse", Range(0, 1)) = 0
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