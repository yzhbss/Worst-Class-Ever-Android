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
			float _FlowTime;
			float _Flush;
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
