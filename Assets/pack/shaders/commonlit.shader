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
			float4 _BaseColor;
			sampler2D _EmissionMap;
			float4 _EmissionColor;
			float _Cutoff;
			float _Disapear;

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
				col.rgb *= _BaseColor.rgb;
				col.a *= _BaseColor.a;
				col.rgb += tex2D(_EmissionMap, uv).rgb * _EmissionColor.rgb;
				if (_Disapear < 0.999) clip(frac(sin(dot(floor(uv * 32.0), float2(12.9898, 78.233))) * 43758.5453) - _Disapear);
				clip(col.a - _Cutoff);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
