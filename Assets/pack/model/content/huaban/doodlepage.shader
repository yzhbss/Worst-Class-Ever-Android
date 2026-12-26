Shader "WorstClassEver/Doodle Page" {
	Properties {
		_BaseMap ("Painting", 2D) = "white" {}
		[HideInInspector] _UsePaperUV ("Use paper UV", Float) = 0
		_HomeFill ("Filled fraction", Range(0, 1)) = 1
		[HideInInspector] _RevealGrid ("Reveal end and canvas size", Vector) = (-1,1,1,0)
	}
	// 运行时自建实现（原 AssetRipper 导出为纯白占位，导致画室画板/画纸整片白色看不到画）。
	// 自包含 CG（不依赖 URP 库），在 URP 下由 SRPDefaultUnlit 通道渲染。
	SubShader {
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			Cull Back
			ZWrite On

			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _BaseMap;
			float4 _BaseMap_ST;
			float _UsePaperUV;
			float _HomeFill;
			float4 _RevealGrid;

			struct appdata {
				float4 vertex : POSITION;
				float2 uv : TEXCOORD0;
			};

			struct v2f {
				float4 pos : SV_POSITION;
				float2 uv : TEXCOORD0;
			};

			v2f vert (appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = v.uv;
				return o;
			}

			fixed4 frag (v2f i) : SV_Target {
				float2 uv = i.uv;
				fixed4 col = tex2D(_BaseMap, uv);

				float cols = max(_RevealGrid.y, 1.0);
				// paper = 1 表示仍是空白纸（尚未显露/绘制），0 表示已显露
				float paper = 0.0;
				if (_RevealGrid.x >= 0.0) {
					// 前台画：按列从左到右逐渐显露（_RevealGrid.x = 已显露到的列数）
					float x = uv.x * cols;
					paper = saturate((x - _RevealGrid.x) * 0.5 + 0.5);
				} else if (_HomeFill < 0.999) {
					// 玩家画页：按已画比例从左到右填充
					float x = uv.x * cols;
					paper = saturate((x - _HomeFill * cols) * 0.5 + 0.5);
				}

				float3 paperColor = float3(0.965, 0.958, 0.940);
				float shown = (1.0 - paper) * saturate(col.a);
				float3 result = lerp(paperColor, col.rgb, shown);
				return fixed4(result, 1.0);
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
