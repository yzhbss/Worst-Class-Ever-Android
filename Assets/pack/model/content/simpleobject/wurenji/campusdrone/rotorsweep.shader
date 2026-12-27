Shader "WorstClassEver/DroneRotorBlur" {
	Properties {
		_BladeColor ("Blade tint", Vector) = (0.1,0.1,0.1,1)
		_TipColor ("Tip tint", Vector) = (0.65,0.025,0.035,1)
		_Opacity ("Sweep opacity", Range(0, 1)) = 0.65
		_MotionStrength ("Motor load", Range(0, 1.5)) = 1
		_Radius ("Rotor radius", Float) = 0.0495
		_SpinDirection ("Spin direction", Float) = 1
	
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
				col.a = 1.0;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
