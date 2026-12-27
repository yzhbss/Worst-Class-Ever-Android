Shader "WorstClassEver/Blackboard Writing" {
	Properties {
		_BaseMap ("Writing Texture", 2D) = "white" {}
		_BaseColor ("Color", Vector) = (1,1,1,1)
		_Cutoff ("Alpha Cutoff", Range(0, 1)) = 0.36
		_WritingProgress ("Progress", Range(0, 1)) = 0
		_WritingOpacity ("Opacity", Range(0, 1)) = 1
		_WritingEdge ("Reveal Softness", Range(0.001, 0.05)) = 0.005
	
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
			sampler2D _BaseMap;
			float4 _BaseMap_ST;
			float4 _BaseColor;
			float _Cutoff;
			float _WritingProgress;
			float _WritingOpacity;
			float _WritingEdge;

			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv;
				fixed4 col = tex2D(_BaseMap, uv);
				col.rgb *= _BaseColor.rgb;
				col.a *= _BaseColor.a;
				float shown = 1.0 - smoothstep(_WritingProgress - _WritingEdge, _WritingProgress + _WritingEdge, uv.x);
				col.a *= shown * _WritingOpacity;
				clip(col.a - _Cutoff);
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
