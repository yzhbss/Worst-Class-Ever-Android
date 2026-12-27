Shader "WorstClassEver/Basic Projectile Trail" {
	Properties {
		_BaseColor ("Trail Color", Vector) = (1,1,1,1)
		_Cutoff ("Alpha Clip Threshold", Range(0, 1)) = 0.001
		_CameraOffset ("Camera Offset", Float) = 0.025
	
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
			float4 _BaseColor;
			float _Cutoff;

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
				col.rgb *= _BaseColor.rgb;
				col.a *= _BaseColor.a;
				clip(col.a - _Cutoff);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
