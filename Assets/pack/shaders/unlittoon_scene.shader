Shader "LZWshader/UnlitToon_Scene" {
	Properties {
		[Header(Texture)] _MainTex ("主贴图", 2D) = "white" {}
		_ClothTex ("AO图", 2D) = "black" {}
		_AOrange ("AO图程度", Range(0, 1)) = 0
		_NormTex ("faxiantietu", 2D) = "bump" {}
		_NormRange ("法线深度", Range(0, 1)) = 1
		[Header(Shadow)] _ShadowInt ("yinyingfanwei", Range(0, 1)) = 0.5
		_ShadowRange ("yinyingbianhua", Range(0, 1)) = 0.5
		_ShadowCol ("yinyingyanse", Vector) = (0,0,0,0)
		[Toggle(_ENABLE_SHADOW_OVERLAY)] _IsShadow ("是否接受外部阴影？", Float) = 0
		[Toggle(_ENABLE_SHADOW_GENERATE)] _IsShadowGenerate ("是否产生外部阴影呢？", Float) = 1
		[Header(Diffuse)] [Toggle] _IsDiffuse ("是否启用Diffuse？", Float) = 1
		_EnvUpCol ("upcolor", Vector) = (1,1,1,1)
		_EnvMidCol ("midcolor", Vector) = (0.5,0.5,0.5,0.5)
		_EnvDownCol ("downcolor", Vector) = (0,0,0,0)
		[Header(OutLine)] [Toggle(_ENABLE_OUTLINE_OVERLAY)] _isOutLine ("是否启用描边？", Float) = 0
		_OutlineNoise ("描边杂乱", Range(1, 50)) = 1
		_outline ("outline", Range(0, 0.05)) = 0.001
		_OutlineColor ("描边颜色", Vector) = (0,0,0,1)
		[Header(Lighting)] _SpecularPow ("高光次幂", Range(1, 90)) = 30
		_SpecularCol ("高光颜色", Vector) = (1,1,1,1)
		[Header(Fresnel)] [Toggle] _IsFresnel ("是否有菲涅尔光环", Float) = 0
		_Fresnel ("菲涅尔光", Range(0, 1)) = 1
		_FresnelCol ("菲涅尔光颜色", Vector) = (1,1,1,1)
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
}