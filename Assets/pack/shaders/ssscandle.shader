Shader "LZWShader/SSScandle" {
	Properties {
		[Header(Main Properties)] _MainTex ("MainTex贴图", 2D) = "white" {}
		_NormalMap ("Normal Map", 2D) = "bump" {}
		_BaseColor ("基础颜色", Vector) = (0.95,0.92,0.85,1)
		[Toggle(_ENABLE_SHADOW_OVERLAY)] _IsShadow ("是否启用阴影？", Float) = 1
		_OcclusionMap ("Occlusion Map遮蔽图", 2D) = "white" {}
		_OcclusionRange ("遮蔽强度", Range(1, 10)) = 1
		_SmoothTex ("光滑度贴图", 2D) = "gray" {}
		_SmoothRange ("光滑度", Range(0, 5)) = 1
		_MetallicTex ("金属度贴图", 2D) = "gray" {}
		_MetallicRange ("金属度", Range(0, 1)) = 1
		[Header(Toon Settings)] _ShadowArea ("阴影范围", Range(0, 1)) = 0.5
		_ShadowSmooth ("阴影柔和度", Range(0, 1)) = 0.4
		[Header(Global Translucent Wax)] [Toggle] _isSSS ("开启透光 (Translucency)", Float) = 1
		[HDR] _SSScol ("内部通透颜色 (Inner Glow Color)", Vector) = (1,0.6,0.25,1)
		_SSSWrap ("透光漫射范围 (Wrap)", Range(0.1, 1)) = 0.6
		_SSSIntensity ("全局透光基础强度", Range(0, 5)) = 1
		_SSSDistortion ("法线透射扰动", Range(0, 1)) = 0.2
		_SSSPow ("背光透射集中度", Range(0.5, 10)) = 2
		[Header(Top Down Gradation)] [Toggle] _UseTopDownGradient ("开启自上而下渐变透光", Float) = 1
		[KeywordEnum(Y_Axis, X_Axis, Z_Axis)] _GradAxis ("渐变基准轴向(解决模型轴向旋转)", Float) = 0
		[Toggle] _InvertGrad ("反转方向 (如果头暗脚亮勾选此项)", Float) = 0
		_SSSGradTopY ("模型顶部本地坐标 (Top Local Coord)", Float) = 1
		_SSSGradBotY ("模型底部本地坐标 (Bottom Local Coord)", Float) = 0
		_SSSGradExp ("渐变过渡硬度 (Power)", Range(0.1, 5)) = 1.5
		_SSSTopBoost ("顶部额外透光加成", Range(1, 10)) = 3
		_SSSBotMin ("底部保底透光比例", Range(0, 1)) = 0.15
		[Header(Debug Settings)] [Toggle] _DebugGradient ("【调试模式】直接看渐变(亮白底暗)", Float) = 0
		[Header(Emission Settings)] [Toggle] _IsHurt ("受伤时候闪一下", Float) = 0
		_EmissionMap ("Emission假光灯贴图", 2D) = "black" {}
		[HDR] _EmissionColor ("Emission假光灯颜色", Vector) = (0,0,0,1)
		[Header(Outline and Fresnel)] [Toggle(_ENABLE_OUTLINE_OVERLAY)] _isOutLine ("是否启用描边？", Float) = 0
		_outLine ("描边", Range(0, 0.005)) = 0
		[HDR] _OutlineColor ("描边颜色", Vector) = (0,0,0,1)
		[Toggle(_ENABLE_FRESNEL_OVERLAY)] _isFresnel ("有无菲涅尔光环？", Float) = 1
		_FresnelPow ("菲涅尔次幂", Range(0.1, 10)) = 2
		[HDR] _FresnelCol ("冰晶/玉石边缘光颜色", Vector) = (1,0.95,0.85,1)
		[Header(Others)] _Cutoff ("CutOff", Range(0, 1)) = 0.5
		[Header(Disapear___________________)] _Disapear ("溶解消散", Range(0, 1)) = 1
		_DisapearRange ("溶解破碎程度", Float) = 50
		_Cuxi ("溶解粗细", Range(0, 1)) = 0
		[HDR] _outCol ("溶解边缘色", Vector) = (1,1,1,1)
	}
	// 运行时自建实现：主贴图 + 卡通光照 + 蜡烛 SSS 透光与菲涅尔（原占位纯白）。
	SubShader {
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			sampler2D _MainTex, _EmissionMap, _OcclusionMap;
			float4 _MainTex_ST, _BaseColor, _SSScol, _EmissionColor, _FresnelCol;
			float _ShadowArea, _ShadowSmooth, _isSSS, _SSSIntensity, _isFresnel, _FresnelPow, _Cutoff, _Disapear;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; float3 normal : NORMAL; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 worldPos : TEXCOORD1; float3 worldNormal : TEXCOORD2; float3 localPos : TEXCOORD3; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
				o.worldNormal = UnityObjectToWorldNormal(v.normal);
				o.localPos = v.vertex.xyz;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 tex = tex2D(_MainTex, i.uv);
				clip(tex.a - _Cutoff * 0.05);
				clip(_Disapear - 0.001);
				float3 n = normalize(i.worldNormal);
				float3 l = normalize(_WorldSpaceLightPos0.xyz);
				float ndl = dot(n, l) * 0.5 + 0.5;
				float shade = smoothstep(_ShadowArea - _ShadowSmooth, _ShadowArea + _ShadowSmooth, ndl);
				fixed3 base = tex.rgb * _BaseColor.rgb * lerp(0.62, 1.0, shade);
				float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
				float back = pow(saturate(dot(-l, -n)), 2.0);
				float grad = saturate((i.localPos.y - 0.0) / max(0.001, 1.0));
				base += _SSScol.rgb * back * _SSSIntensity * _isSSS * (0.35 + 0.65 * grad) * 0.35;
				float fresnel = pow(1.0 - saturate(dot(n, viewDir)), max(0.2, _FresnelPow));
				base += _FresnelCol.rgb * fresnel * 0.25 * _isFresnel;
				base += tex2D(_EmissionMap, i.uv).rgb * _EmissionColor.rgb;
				return fixed4(saturate(base), tex.a * _BaseColor.a);
			}
			ENDCG
		}
	}
	Fallback Off
}
