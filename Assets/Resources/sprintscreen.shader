Shader "Hidden/School/SprintScreen" {
	Properties {
	}
	// 运行时自建实现：冲刺边缘模糊 + 起步脉冲（原占位返回纯白/黑，会让冲刺时黑屏）。
	SubShader {
		Tags { "RenderType" = "Opaque" }
		ZWrite Off
		ZTest Always
		Cull Off
		Pass {
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
			TEXTURE2D(_BlitTexture);
			SAMPLER(sampler_BlitTexture);
			float4 _BlitScaleBias;
			float4 _SprintTexel;    // xy=1/w,1/h  z=aspect  w=time
			float4 _SprintBlur;     // x=strength  y=pixels  z=clearRadius  w=outerRadius
			float4 _SprintPulse;    // x=pulse  y=exposure  z=tint  w=centerVisibility
			float4 _SprintPulseColor;

			struct Attributes { float4 positionOS : POSITION; float2 texcoord : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
			Varyings vert(Attributes IN) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
				o.uv = IN.texcoord * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}
			half4 frag(Varyings i) : SV_TARGET {
				float aspect = max(0.1, _SprintTexel.z);
				float2 centered = (i.uv - 0.5) * float2(aspect, 1.0);
				float dist = length(centered);
				float clearR = max(0.001, _SprintBlur.z);
				float outerR = max(clearR + 0.01, _SprintBlur.w);
				float ring = smoothstep(clearR, outerR, dist) * saturate(_SprintBlur.x);
				float2 d = _SprintTexel.xy * _SprintBlur.y * ring;
				half3 sharp = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, i.uv).rgb;
				half3 blur = (
					SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + float2( d.x, 0))).rgb +
					SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + float2(-d.x, 0))).rgb +
					SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + float2(0,  d.y))).rgb +
					SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, saturate(i.uv + float2(0, -d.y))).rgb
				) * 0.25;
				half3 col = lerp(sharp, blur, saturate(ring * 0.75));
				float pulse = saturate(_SprintPulse.x);
				float centerVis = saturate(1.0 - ring * (1.0 - saturate(_SprintPulse.w)));
				col += _SprintPulseColor.rgb * saturate(_SprintPulse.z) * pulse * 0.35;
				col = lerp(col, col * saturate(_SprintPulse.y), pulse * (1.0 - centerVis) * 0.2);
				return half4(saturate(col), 1.0);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
