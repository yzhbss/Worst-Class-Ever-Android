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
	// 运行时自建实现：Pass0 角色本体、Pass1 全屏折射合成、Pass2 剪影遮罩。
	// 原 AssetRipper 导出为纯白占位（且缺少 SchoolPlayerCloakMask / 合成 Pass），会导致隐身白模与黑屏。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }

		// Pass 0：隐身角色本体——极淡的冷色薄影，静止几乎全透，移动略显形
		Pass {
			Name "CloakBody"
			Tags { "LightMode" = "SRPDefaultUnlit" }
			Blend SrcAlpha OneMinusSrcAlpha
			ZWrite Off
			Cull Off
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _CloakMask;
			float4 _CloakMask_ST;
			float _CloakCutoff;
			float _CloakVisibility;
			float4 _CloakTint;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv * _CloakMask_ST.xy + _CloakMask_ST.zw;
				o.color = v.color;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 mask = tex2D(_CloakMask, i.uv);
				clip(mask.a - _CloakCutoff);
				float vis = saturate(_CloakVisibility);
				float alpha = (1.0 - vis) * 0.12 * i.color.a;
				fixed3 col = _CloakTint.rgb * (0.45 + 0.55 * mask.rgb) * i.color.rgb;
				return fixed4(col, alpha);
			}
			ENDCG
		}

		// Pass 1：全屏合成（CompositePass 以 pass index 1 调用）
		Pass {
			Name "CloakComposite"
			Tags { "LightMode" = "PlayerCloakComposite" }
			ZWrite Off
			ZTest Always
			Cull Off
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _BlitTexture;
			float4 _BlitScaleBias;
			sampler2D _SchoolPlayerCloakSilhouette;
			float4 _SchoolPlayerCloakTexelSize; // xy = 1/w,1/h
			float4 _CloakTint;
			float _EdgeOpacity;
			float _EdgeWidthPixels;
			float _DistortionPixels;
			float _RefractionStrength;
			float _RippleSpeed;
			float _RippleContrast;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 texel = _SchoolPlayerCloakTexelSize.xy;
				float2 stepUV = texel * max(0.5, _EdgeWidthPixels);
				float aC = tex2D(_SchoolPlayerCloakSilhouette, i.uv).a;
				float aL = tex2D(_SchoolPlayerCloakSilhouette, saturate(i.uv - float2(stepUV.x, 0))).a;
				float aR = tex2D(_SchoolPlayerCloakSilhouette, saturate(i.uv + float2(stepUV.x, 0))).a;
				float aU = tex2D(_SchoolPlayerCloakSilhouette, saturate(i.uv + float2(0, stepUV.y))).a;
				float aD = tex2D(_SchoolPlayerCloakSilhouette, saturate(i.uv - float2(0, stepUV.y))).a;
				float2 grad = float2(aR - aL, aU - aD);
				float edge = saturate(length(grad) * 1.4);
				float2 disp = grad * _DistortionPixels * texel * _RefractionStrength;
				float ripple = sin((i.uv.x + i.uv.y) * 90.0 - _Time.y * _RippleSpeed * 5.0)
				             * _RippleContrast * saturate(aC) * 0.5;
				float2 uv = saturate(i.uv + disp + ripple * texel * 4.0);
				fixed3 scene = tex2D(_BlitTexture, uv).rgb;
				fixed3 col = lerp(scene, _CloakTint.rgb, saturate(edge * _EdgeOpacity + aC * 0.04));
				return fixed4(saturate(col), 1.0);
			}
			ENDCG
		}

		// Pass 2：剪影遮罩（SilhouettePass 以 SchoolPlayerCloakMask 标签调用）
		Pass {
			Name "CloakMask"
			Tags { "LightMode" = "SchoolPlayerCloakMask" }
			Blend One One
			ZWrite Off
			Cull Off
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _CloakMask;
			float4 _CloakMask_ST;
			float _CloakCutoff;
			float _CloakGroup;
			float _CloakVisibility;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv * _CloakMask_ST.xy + _CloakMask_ST.zw;
				o.color = v.color;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 mask = tex2D(_CloakMask, i.uv);
				clip(mask.a - _CloakCutoff);
				float vis = saturate(_CloakVisibility);
				float silhouette = (1.0 - vis) * mask.a * i.color.a;
				return float4(_CloakGroup / 255.0, vis, 0.0, silhouette);
			}
			ENDCG
		}
	}
	Fallback Off
}
