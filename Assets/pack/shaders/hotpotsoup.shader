Shader "WorstClassEver/URP/HotpotSoup" {
	Properties {
		[Header(Colors)] _BaseColor ("Base Color", Vector) = (0.78,0.18,0.08,1)
		_DeepColor ("Deep Color", Vector) = (0.3,0.05,0.02,1)
		_OilColor ("Oil Color", Vector) = (1,0.5,0.1,1)
		_RimColor ("Rim Color", Vector) = (1,0.42,0.08,1)
		_SpecColor ("Spec Color", Vector) = (1,0.88,0.7,1)
		[Header(Textures)] _NoiseTex ("Noise Texture", 2D) = "white" {}
		[Normal] _NormalMap ("Normal Map", 2D) = "bump" {}
		[Header(Wave)] _WaveTiling ("Wave Tiling", Range(0.1, 20)) = 4
		_WaveSpeed1 ("Wave Speed 1", Vector) = (0.08,0.03,0,0)
		_WaveSpeed2 ("Wave Speed 2", Vector) = (-0.05,0.07,0,0)
		_NormalStrength ("Normal Strength", Range(0, 3)) = 1.2
		_DistortStrength ("Distort Strength", Range(0, 0.2)) = 0.03
		[Header(Oil)] _OilTiling ("Oil Tiling", Range(0.1, 20)) = 6
		_OilIntensity ("Oil Intensity", Range(0, 1)) = 0.65
		[Header(Bubbles)] _BubbleTiling ("Bubble Tiling", Range(1, 50)) = 15
		_BubbleSpeed ("Bubble Speed", Range(0, 5)) = 1.4
		_BubbleThreshold ("Bubble Threshold", Range(0, 1)) = 0.84
		_BubbleSoftness ("Bubble Softness", Range(0.001, 0.2)) = 0.05
		[Header(Lighting)] _Smoothness ("Smoothness", Range(0, 1)) = 0.75
		_SpecIntensity ("Spec Intensity", Range(0, 3)) = 1
		_FresnelPower ("Fresnel Power", Range(0.5, 8)) = 3
		_EmissionIntensity ("Emission Intensity", Range(0, 3)) = 0.7
		[Header(Transparency)] _Alpha ("Alpha", Range(0, 1)) = 0.96
	}
	// 运行时自建实现：动态红油波纹 + 气泡（原占位纯白）。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _NoiseTex;
			float4 _NoiseTex_ST;
			float4 _BaseColor, _DeepColor, _OilColor, _RimColor, _SpecColor;
			float4 _WaveSpeed1, _WaveSpeed2;
			float _WaveTiling, _OilTiling, _OilIntensity, _BubbleTiling, _BubbleSpeed, _BubbleThreshold, _BubbleSoftness;
			float _FresnelPower, _EmissionIntensity, _Alpha, _SpecIntensity;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 worldPos : TEXCOORD1; float3 worldNormal : TEXCOORD2; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _NoiseTex);
				o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				o.worldNormal = UnityObjectToWorldNormal(v.normal);
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				float2 uv = i.uv * _WaveTiling;
				float n1 = tex2D(_NoiseTex, uv + _WaveSpeed1.xy * _Time.y).r;
				float n2 = tex2D(_NoiseTex, uv * (_OilTiling / max(0.1, _WaveTiling)) + _WaveSpeed2.xy * _Time.y).g;
				float wave = saturate(n1 * 0.6 + n2 * 0.4);
				fixed3 col = lerp(_DeepColor.rgb, _BaseColor.rgb, wave);
				float oil = smoothstep(0.55, 0.85, n2) * _OilIntensity;
				col = lerp(col, _OilColor.rgb, oil);
				float bubble = smoothstep(_BubbleThreshold, _BubbleThreshold + max(0.001, _BubbleSoftness),
					tex2D(_NoiseTex, i.uv * _BubbleTiling + float2(0, -_Time.y * _BubbleSpeed * 0.05)).b);
				col += _SpecColor.rgb * bubble * 0.25 * _SpecIntensity;
				float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
				float fresnel = pow(1.0 - saturate(dot(normalize(i.worldNormal), viewDir)), max(0.5, _FresnelPower));
				col += _RimColor.rgb * fresnel * 0.35 * _EmissionIntensity;
				return fixed4(saturate(col), _Alpha);
			}
			ENDCG
		}
	}
	Fallback Off
}
