Shader "Custom/Outline" {
	Properties {
		[HDR] _OutlineColor ("Outline Color", Vector) = (1,1,1,1)
		_OutlineWidth ("Outline Width", Range(0, 0.01)) = 0.004
		[HideInInspector] _OutlineMask ("Outline Mask", 2D) = "black" {}
	}
	// 运行时自建实现：全屏描边叠加（采样 Mask 边缘，直接 Blend 到相机画面，不采样 _BlitTexture）。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Overlay" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		ZTest Always
		Cull Off
		Pass {
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _OutlineMask;
			float4 _OutlineMask_ST;
			float4 _OutlineColor;
			float _OutlineWidth;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _OutlineMask);
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 d = float2(_OutlineWidth * 8.0, _OutlineWidth * 8.0);
				float c = tex2D(_OutlineMask, i.uv).a;
				float l = tex2D(_OutlineMask, i.uv - float2(d.x, 0)).a;
				float r = tex2D(_OutlineMask, i.uv + float2(d.x, 0)).a;
				float u = tex2D(_OutlineMask, i.uv + float2(0, d.y)).a;
				float dn = tex2D(_OutlineMask, i.uv - float2(0, d.y)).a;
				float edge = saturate(abs(r - l) + abs(u - dn) + abs(c - 0.5) * 0.05);
				return fixed4(_OutlineColor.rgb, saturate(edge * _OutlineColor.a));
			}
			ENDCG
		}
	}
	Fallback Off
}
