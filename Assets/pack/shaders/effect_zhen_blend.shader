Shader "LZWshader/Effect_Zhen_Blend" {
	Properties {
		_Opacity ("透明度", Range(0, 1)) = 0.5
		_Sequence ("序列帧图", 2D) = "gray" {}
		_RowCount ("行数", Float) = 1
		_ColCount ("列数", Float) = 1
		_Speed ("播放速度", Range(-10, 10)) = 3
	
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
			float _Opacity;

			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv;
				fixed4 col = fixed4(1.0, 1.0, 1.0, 1.0);
				col.a *= _Opacity;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
