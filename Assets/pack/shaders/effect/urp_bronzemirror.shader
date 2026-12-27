Shader "Custom/URP_BronzeMirror" {
	Properties {
		[Header(Base Texture and Color)] _BaseMap ("Albedo / Base Map (RGB)", 2D) = "white" {}
		_BaseColor ("Base Tint", Vector) = (0.83,0.64,0.35,1)
		[Header(Reflection Distortion)] _ReflectionTex ("Reflection Render Target", 2D) = "white" {}
		_MirrorTint ("Mirror Tint Color", Vector) = (0.9,0.72,0.42,1)
		_ReflectionIntensity ("Reflection Intensity", Range(0, 2)) = 1
		[Header(Normal Distortion)] [NoScaleOffset] _BumpMap ("Normal Map (Distortion)", 2D) = "bump" {}
		_BumpScale ("Normal Distortion Scale", Range(0, 1)) = 0.15
		_DistortionNoise ("Secondary Noise Distort", 2D) = "gray" {}
		_DistortionSpeed ("Noise Speed (XY)", Vector) = (0.02,0.01,0,0)
		[Header(Bronze Corrosion Mask)] _PatinaMap ("Patina / Rust Mask (R:Rust Mask, G:Roughness)", 2D) = "black" {}
		_PatinaColor ("Patina / Verdigris Color", Vector) = (0.25,0.5,0.42,1)
		_PatinaAmount ("Patina Coverage", Range(0, 1)) = 0.2
		[Header(PBR Surface)] _Smoothness ("Smoothness", Range(0, 1)) = 0.85
		_Metallic ("Metallic", Range(0, 1)) = 0.9
	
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
				col.a = 1.0;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
