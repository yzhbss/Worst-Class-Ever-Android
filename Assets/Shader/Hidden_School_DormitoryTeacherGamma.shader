Shader "Hidden/School/DormitoryTeacherGamma" {
	Properties {
	}
	// 运行时自建实现：宿舍老师视野伽马提亮（原占位返回纯白，会全屏白/黑）。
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
			TEXTURE2D(_BlitTexture); SAMPLER(sampler_BlitTexture);
			float4 _BlitScaleBias;
			float4 _DormitoryGamma; // x=gamma y=intensity
			struct Attributes { float4 positionOS : POSITION; float2 texcoord : TEXCOORD0; };
			struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; };
			Varyings vert(Attributes IN) {
				Varyings o;
				o.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
				o.uv = IN.texcoord * _BlitScaleBias.xy + _BlitScaleBias.zw;
				return o;
			}
			half4 frag(Varyings i) : SV_TARGET {
				half3 scene = SAMPLE_TEXTURE2D(_BlitTexture, sampler_BlitTexture, i.uv).rgb;
				float gamma = clamp(_DormitoryGamma.x, 1.0, 5.0);
				float intensity = saturate(_DormitoryGamma.y);
				half3 lifted = pow(max(scene, 0.0001), half3(1.0 / gamma));
				return half4(saturate(lerp(scene, lifted, intensity)), 1.0);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
