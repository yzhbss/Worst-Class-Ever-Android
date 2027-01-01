Shader "Unlit/CommonLit" {
	Properties {
		[Header(Main_______________________)] _MainTex ("MainTex贴图", 2D) = "white" {}
		_NormalMap ("Normal Map", 2D) = "bump" {}
		_NormalRange ("法线贴图强度控制", Range(0, 2)) = 0
		_OcclusionMap ("Occlusion Map遮蔽图", 2D) = "white" {}
		_OcclusionRange ("遮蔽强度", Range(1, 10)) = 1
		_BaseColor ("上点颜色？", Vector) = (1,1,1,1)
		[Toggle(_ENABLE_SHADOW_OVERLAY)] _IsShadow ("是否启用阴影？", Float) = 1
		_SmoothTex ("光滑度贴图", 2D) = "gray" {}
		_SmoothRange ("光滑度", Range(0, 5)) = 1
		_MetallicTex ("金属度贴图", 2D) = "gray" {}
		_MetallicRange ("金属度", Range(0, 1)) = 1
		[Header(Emission___________________)] [Toggle] _IsHurt ("受伤时候闪一下", Float) = 0
		_EmissionMap ("Emission假光灯贴图", 2D) = "black" {}
		[HDR] _EmissionColor ("Emission假光灯颜色", Vector) = (0,0,0,1)
		[Header(OutLineAndFresnel__________)] [Toggle(_ENABLE_FRESNEL_OVERLAY)] _isFresnel ("有无菲涅尔光环？", Float) = 0
		_FresnelPow ("菲涅尔次幂", Range(0.1, 10)) = 1
		[HDR] _FresnelCol ("菲涅尔颜色", Vector) = (1,1,1,1)
		[Header(Others_____________________)] _Cutoff ("CutOff", Range(0, 1)) = 0.5
		[Header(Disapear___________________)] _Disapear ("溶解消散", Range(0, 1)) = 1
		_DisapearRange ("溶解破碎程度", Float) = 50
		_Cuxi ("溶解粗细", Range(0, 0.1)) = 0
		[HDR] _outCol ("溶解边缘色", Vector) = (1,1,1,1)
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType"="Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;
			float4 _MainTex_ST;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct Vertex_Stage_Output
			{
				float2 uv : TEXCOORD0;
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.uv = (input.uv.xy * _MainTex_ST.xy) + _MainTex_ST.zw;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			Texture2D<float4> _MainTex;
			SamplerState sampler_MainTex;

			struct Fragment_Stage_Input
			{
				float2 uv : TEXCOORD0;
			};

			float4 frag(Fragment_Stage_Input input) : SV_TARGET
			{
				return _MainTex.Sample(sampler_MainTex, input.uv.xy);
			}

			ENDHLSL
		}
	}
	Fallback "Universal Render Pipeline/Lit"
}