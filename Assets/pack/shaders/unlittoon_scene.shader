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
	// 运行时自建实现（AssetRipper 导出为纯白占位，会导致贴图丢失/白模）。
	SubShader {
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
		ZWrite On
		Cull Back
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			float4 _MainTex_ST;

			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv;
				fixed4 col = tex2D(_MainTex, uv);
				col.a = 1.0;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
