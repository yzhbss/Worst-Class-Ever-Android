Shader "Huajia/Fruit Brush Reveal" {
	Properties {
		[NoScaleOffset] _BaseMap ("Watercolor", 2D) = "white" {}
		[NoScaleOffset] _SketchMap ("Pencil Drawing", 2D) = "white" {}
		[NoScaleOffset] _StrokeOrder ("Brush Order", 2D) = "gray" {}
		[ToggleUI] _AutoPlay ("Auto Play", Float) = 1
		_Duration ("Painting Time (Seconds)", Range(0.5, 5)) = 1.7
		_Progress ("Manual Progress", Range(0, 1)) = 0
		[HideInInspector] _UsePaperUV ("Use drawing canvas", Float) = 0
		[HideInInspector] _ScratchEnabled ("Reveal under the brush", Float) = 0
		[HideInInspector] _ScratchMask ("Painted area", 2D) = "black" {}
		[HideInInspector] _RevealGrid ("Reveal end and canvas size", Vector) = (-1,1,1,0)
		[HideInInspector] _BaseColor ("Paper Tint", Vector) = (1,1,1,1)
		[HideInInspector] _Smoothness ("Smoothness", Float) = 0.0627451
		[HideInInspector] _Metallic ("Metallic", Float) = 0
		[HideInInspector] _Cull ("Cull", Float) = 2
		[HideInInspector] _ZWrite ("Depth Write", Float) = 1
		[HideInInspector] _Surface ("Surface", Float) = 0
	}
	// 运行时自建实现（原 AssetRipper 导出为纯白占位，导致画室画纸/水彩全部白色）。
	// 逻辑：纸 -> 铅笔线稿 -> 水彩；水彩显露由 _StrokeOrder + _Progress（自动/进度播放）、
	// _ScratchMask（画过的区域）或 _RevealGrid（按列逐渐显露）控制。
	SubShader {
		Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			Cull [_Cull]
			ZWrite [_ZWrite]

			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"

			sampler2D _BaseMap;
			sampler2D _SketchMap;
			sampler2D _StrokeOrder;
			sampler2D _ScratchMask;
			float _AutoPlay;
			float _Duration;
			float _Progress;
			float _UsePaperUV;
			float _ScratchEnabled;
			float4 _RevealGrid;
			float4 _BaseColor;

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
				fixed4 water = tex2D(_BaseMap, uv);
				fixed4 sketch = tex2D(_SketchMap, uv);
				float order = tex2D(_StrokeOrder, uv).r;

				float3 paperColor = float3(0.965, 0.958, 0.940);

				// 动态画布 / 捣蛋道具预览：_BaseMap 已被 SetCanvas 换成完整画面，直接显示
				if (_UsePaperUV > 0.5) {
					float3 res = lerp(paperColor, water.rgb, saturate(water.a)) * _BaseColor.rgb;
					return fixed4(res, 1.0);
				}

				// 线稿层：透明底黑线 -> 纸 + 线稿；不透明白底图也可直接使用
				float3 sketchColor = lerp(paperColor, sketch.rgb, saturate(sketch.a));

				// 水彩显露度 reveal：0 = 只显示线稿/纸，1 = 完全显示水彩
				float reveal = 1.0;
				if (_RevealGrid.x >= 0.0) {
					// 按列从左到右逐渐显露（_RevealGrid.x = 已显露到的列数，_RevealGrid.y = 画布宽）
					float cols = max(_RevealGrid.y, 1.0);
					float x = uv.x * cols;
					reveal = saturate((_RevealGrid.x - x) * 0.5 + 0.5);
				} else if (_ScratchEnabled > 0.5) {
					// 被笔刷/刮开的区域显示水彩
					fixed4 m = tex2D(_ScratchMask, uv);
					reveal = saturate(max(max(m.r, m.g), max(m.b, m.a)));
				} else {
					// 按笔顺逐渐画出水彩；_AutoPlay 时循环播放
					float p = _Progress;
					if (_AutoPlay > 0.5) {
						p = frac(_Time.y / max(0.05, _Duration));
					}
					reveal = smoothstep(0.0, 0.06, p - order);
				}

				float3 paintColor = lerp(paperColor, water.rgb, saturate(water.a));
				float3 result = lerp(sketchColor, paintColor, saturate(reveal));
				result *= _BaseColor.rgb;
				return fixed4(result, 1.0);
			}
			ENDCG
		}
	}
	Fallback "Diffuse"
}
