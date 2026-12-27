Shader "Hidden/School/FlashlightGlare" {
	Properties {
	}
	// 运行时自建实现：手电镜头眩光（原占位返回纯白，会全屏白/黑）。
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
			float4 _FlashlightGlareViewport;
			float4 _FlashlightGlareSources[4];
			float4 _FlashlightGlareColors[4];
			float4 _FlashlightGlareSettings; // x=veil y=halo z=maxVeil w=aspect
			int _FlashlightGlareCount;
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
				float aspect = max(0.1, _FlashlightGlareSettings.w);
				float3 glow = 0;
				int count = clamp(_FlashlightGlareCount, 0, 4);
				[unroll]
				for (int k = 0; k < 4; k++) {
					if (k >= count) break;
					float4 src = _FlashlightGlareSources[k];
					float2 d = (i.uv - src.xy) * float2(aspect, 1.0);
					float r = length(d);
					float halo = exp(-r * 6.0) * saturate(src.z);
					float streak = exp(-abs(d.y) * 42.0) * exp(-abs(d.x) * 4.0) * 0.35 * saturate(src.z);
					glow += _FlashlightGlareColors[k].rgb * (halo * _FlashlightGlareSettings.y + streak * _FlashlightGlareSettings.x);
				}
				return half4(saturate(scene + glow * saturate(_FlashlightGlareSettings.z)), 1.0);
			}
			ENDHLSL
		}
	}
	Fallback Off
}
