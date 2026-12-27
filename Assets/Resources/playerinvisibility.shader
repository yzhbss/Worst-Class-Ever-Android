Shader "School/Player Invisibility" {
	Properties {
		_CloakTint ("轮廓颜色", Vector) = (0.72,0.82,0.86,1)
		_EdgeOpacity ("轮廓强度", Range(0, 0.5)) = 0.22
		_EdgeWidthPixels ("轮廓宽度（像素）", Range(0.5, 8)) = 3
		_DistortionPixels ("折射偏移（1080p 像素）", Range(0, 18)) = 9
		_RefractionStrength ("折射混合强度", Range(0, 1)) = 0.85
		_RippleSpeed ("扰动速度", Range(0, 3)) = 1
		_RippleContrast ("波纹明暗", Range(0, 0.35)) = 0.15
		[HideInInspector] _CloakMask ("原材质透明遮罩", 2D) = "white" {}
		[HideInInspector] _CloakCutoff ("原材质裁剪", Range(0, 1)) = 0
		[HideInInspector] _CloakGroup ("玩家剪影编号", Float) = 0
		[HideInInspector] _CloakVisibility ("玩家剪影可见度", Range(0, 1)) = 1
	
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
				col.a = 1.0;
				return col;
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
