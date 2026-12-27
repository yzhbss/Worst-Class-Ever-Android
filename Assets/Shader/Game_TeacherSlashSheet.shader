Shader "Game/TeacherSlashSheet" {
	Properties {
		_BaseColor ("Trail color and opacity", Vector) = (0.94,0.97,1,0.28)
		_TrailLength ("Center trail length (m at 3m span)", Range(0, 1.5)) = 0.55
		_CenterRetention ("Keep more trail at center", Range(0.5, 3)) = 1.25
		_SideLengthFalloff ("Shorten trail at sides", Range(0.1, 3)) = 0.65
		_TailFalloff ("Fade toward player", Range(0.5, 4)) = 1.65
		_DistortionStrength ("Ripple strength (m)", Range(0, 0.15)) = 0.025
		_DistortionScale ("Ripple density", Range(1, 30)) = 12
		_DistortionSpeed ("Ripple speed", Range(0, 6)) = 1.4
		[HideInInspector] _ArcDepth ("Leading arc depth", Float) = 0.12
		[HideInInspector] _Reveal ("Reveal", Range(0, 1)) = 1
		[HideInInspector] _Dissolve ("Disperse", Range(0, 1)) = 0
		[HideInInspector] _IntersectionFade ("Intersection fade distance", Float) = 0
	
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
			float4 _BaseColor;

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
				col.a = 1.0;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
