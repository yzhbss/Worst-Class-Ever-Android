Shader "LZWShader/AlphaBlend_SoftEdge" {
	Properties {
		_MainTex ("Smoke Texture", 2D) = "white" {}
		_BaseColor ("Color", Vector) = (1,1,1,1)
		_SoftEdge ("软边", Range(0, 1)) = 0.5
		_Alpha ("Alpha", Range(0, 1)) = 0.238
		_AlphaContrast ("Alpha Contrast", Range(0.01, 10)) = 5.92
	}
	// 运行时自建实现：支持粒子顶点色（Color over Lifetime）、程序化圆形软边与烟雾浓度。
	// 原占位 shader 直接返回纯白，且上轮通用模板漏掉了顶点色与软边，导致烟雾弹看不见。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex;
			float4 _MainTex_ST;
			float4 _BaseColor;
			float _SoftEdge;
			float _Alpha;
			float _AlphaContrast;

			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 tex = tex2D(_MainTex, i.uv);
				float2 p = (i.uv - 0.5) * 2.0;
				float r = length(p);
				float ang = atan2(p.y, p.x);
				float wobble = 0.07 * sin(ang * 5.0 + r * 4.0) + 0.05 * cos(ang * 3.0 - r * 6.0);
				float soft = lerp(0.14, 0.92, saturate(_SoftEdge));
				float puff = 1.0 - smoothstep(1.0 - soft, 1.0, r + wobble);
				float density = saturate(_Alpha * (0.45 + _AlphaContrast * 0.14));
				float alpha = tex.a * puff * i.color.a * _BaseColor.a * density;
				fixed3 col = tex.rgb * _BaseColor.rgb * i.color.rgb * fixed3(0.92, 0.93, 0.96);
				return fixed4(col, saturate(alpha));
			}
			ENDCG
		}
	}
	Fallback Off
}
