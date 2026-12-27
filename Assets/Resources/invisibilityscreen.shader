Shader "Hidden/School/InvisibilityScreen" {
	Properties {
	}
	// 运行时自建实现：原 AssetRipper 导出为纯色占位，会让隐身第一视角整屏变黑/白。
	SubShader {
		Tags { "RenderType" = "Opaque" }
		ZWrite Off
		ZTest Always
		Cull Off

		Pass {
			Name "InvisibilityFirstPersonFilm"
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

			TEXTURE2D(_BlitTexture);
			SAMPLER(sampler_BlitTexture);
			float4 _BlitScaleBias;
			float4 _CloakScreenState;   // x=strength, y=enterProgress, z=warning, w=time
			float4 _CloakScreenStyle;   // x=opacity, y=distortionPixels, z=rippleSpeed
			float4 _CloakScreenRadii;   // x=clearRadius, y=outerRadius
			float4 _CloakScreenTexel;   // xy=1/w,1/h  z=aspect
			float4 _CloakScreenTint;

			struct Attributes {
				float4 positionOS : POSITION;
				float2 texcoord : TEXCOORD0;
			};
			struct Varyings {
				float4 positionCS : SV_POSITION;
				float2 uv : TEXCOORD0;
			};

			Varyings vert(Attributes IN) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
				o.uv = IN.texcoord * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}

			half4 frag(Varyings i) : SV_TARGET {
				float strength = saturate(_CloakScreenState.x);
				float enter = saturate(_CloakScreenState.y);
				float warning = saturate(_CloakScreenState.z);
				float t = _CloakScreenState.w;
				float opacity = saturate(_CloakScreenStyle.x);
				float distPx = _CloakScreenStyle.y;
				float rippleSpeed = _CloakScreenStyle.z;
				float clearR = max(0.001, _CloakScreenRadii.x);
				float outerR = max(clearR + 0.01, _CloakScreenRadii.y);
				float aspect = max(0.1, _CloakScreenTexel.z);

				float2 centered = (i.uv - 0.5) * float2(aspect, 1.0);
				float dist = length(centered);
				float ring = smoothstep(clearR, outerR, dist);
				float2 dir = centered / max(dist, 0.0001);

				float wave = sin(dist * 26.0 - t * rippleSpeed * 5.0) * 0.6
				           + sin((centered.x - centered.y) * 18.0 + t * rippleSpeed * 3.0) * 0.4;
				float2 offsetPx = dir * wave * distPx * ring * strength * enter;
				float2 uv = saturate(i.uv + offsetPx * _CloakScreenTexel.xy);

				half3 scene = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, uv).rgb;
				half3 tint = _CloakScreenTint.rgb;
				float luma = dot(scene, half3(0.299, 0.587, 0.114));
				half3 tinted = tint * (0.28 + 0.72 * luma);

				// 保留中心清晰区，外围做淡色折射与轻微脉动，绝不把画面刷成纯黑或纯白
				float veil = ring * opacity * strength * enter * 0.34;
				half3 col = lerp(scene, tinted, saturate(veil));
				float pulse = warning * (0.5 + 0.5 * sin(t * 8.0)) * ring * 0.22;
				col += tint * pulse * strength;
				return half4(saturate(col), 1.0);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
