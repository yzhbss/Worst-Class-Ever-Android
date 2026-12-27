Shader "LZWshader/AlphaBlendLit_CustomData" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_NoiseScale ("NoiseScale", Range(0, 20)) = 8
		_Smooth ("Smooth", Range(0, 1)) = 0.5
		[Header(toonLight)] [Toggle] _IsLight ("是否启用卡通阴影？", Float) = 0
		_ShadowInt ("yinyingfanwei", Range(0, 1)) = 0.5
		_ShadowRange ("yinyingbianhua", Range(0, 1)) = 0.5
		_ShadowCol ("yinyingyanse", Vector) = (0,0,0,0)
	
	}
	// 运行时自建实现（AssetRipper 导出为纯白占位，会导致贴图丢失/白模）。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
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
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
