Shader "Bus/Scenery Dither Unlit" {
	Properties {
		_BaseMap ("Base Map (RGBA)", 2D) = "white" {}
		_BaseColor ("Tint", Vector) = (1,1,1,1)
		_Cutoff ("Alpha Cutoff", Range(0.01, 1)) = 0.35
		[Enum(UnityEngine.Rendering.CullMode)] _Cull ("Render Face (Off = Both)", Float) = 0
	}
	// 运行时自建实现：巴士窗外风景（原占位返回纯白）。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull [_Cull]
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
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _BaseMap);
				o.color = v.color;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 tex = tex2D(_BaseMap, i.uv);
				clip(tex.a - _Cutoff * 0.15);
				return fixed4(tex.rgb * _BaseColor.rgb * i.color.rgb, tex.a * _BaseColor.a * i.color.a);
			}
			ENDCG
		}
	}
	Fallback Off
}
