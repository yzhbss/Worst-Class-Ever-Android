Shader "Hidden/School/ThreatBlur" {
	Properties {
	}
	// 运行时自建实现：老师威胁视野边缘模糊（原占位返回纯白，会全屏发白/黑）。
	SubShader {
		Tags { "RenderType" = "Opaque" }
		ZWrite Off
		ZTest Always
		Cull Off

		// Pass 0：水平模糊
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_BlitTexture); SAMPLER(sampler_BlitTexture);
			float4 _BlitScaleBias;
			float4 _ThreatBlurTexel;
			float4 _ThreatBlurSettings;
			struct Attributes { float4 positionOS : POSITION; float2 texcoord : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
			Varyings vert(Attributes IN) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
				o.uv = IN.texcoord * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}
			half4 frag(Varyings i) : SV_TARGET {
				float2 d = float2(_ThreatBlurTexel.x * max(1.0, _ThreatBlurSettings.y), 0);
				half3 c = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, i.uv).rgb * 0.28;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + d)).rgb * 0.18;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv - d)).rgb * 0.18;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + d * 2.0)).rgb * 0.18;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv - d * 2.0)).rgb * 0.18;
				return half4(c, 1.0);
			}
			ENDHLSL
		}

		// Pass 1：垂直模糊
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_BlitTexture); SAMPLER(sampler_BlitTexture);
			float4 _BlitScaleBias;
			float4 _ThreatBlurTexel;
			float4 _ThreatBlurSettings;
			struct Attributes { float4 positionOS : POSITION; float2 texcoord : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
			Varyings vert(Attributes IN) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
				o.uv = IN.texcoord * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}
			half4 frag(Varyings i) : SV_TARGET {
				float2 d = float2(0, _ThreatBlurTexel.y * max(1.0, _ThreatBlurSettings.y));
				half3 c = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, i.uv).rgb * 0.28;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + d)).rgb * 0.18;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv - d)).rgb * 0.18;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + d * 2.0)).rgb * 0.18;
				c += SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv - d * 2.0)).rgb * 0.18;
				return half4(c, 1.0);
			}
			ENDHLSL
		}

		// Pass 2：中心清晰 + 外围模糊合成
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_BlitTexture); SAMPLER(sampler_BlitTexture);
			TEXTURE2D(_ThreatBlurTexture); SAMPLER(sampler_ThreatBlurTexture);
			float4 _BlitScaleBias;
			float4 _ThreatBlurTexel;
			float4 _ThreatBlurSettings; // x=intensity y=blurRadius z=clearRadius w=blurredRadius
			struct Attributes { float4 positionOS : POSITION; float2 texcoord : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
			Varyings vert(Attributes IN) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
				o.uv = IN.texcoord * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}
			half4 frag(Varyings i) : SV_TARGET {
				float clearR = max(0.001, _ThreatBlurSettings.z);
				float outerR = max(clearR + 0.01, _ThreatBlurSettings.w);
				float2 centered = (i.uv - 0.5) * float2(max(0.1, _ThreatBlurTexel.z), 1.0);
				float ring = smoothstep(clearR, outerR, length(centered)) * saturate(_ThreatBlurSettings.x);
				half3 sharp = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, i.uv).rgb;
				half3 blur = SAMPLE_TEXTURE2D(_ThreatBlurTexture, sampler_ThreatBlurTexture, i.uv).rgb;
				return half4(lerp(sharp, blur, saturate(ring)), 1.0);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
