Shader "Hidden/ThrowTrajectory" {
	Properties {
		_Color ("Color", Vector) = (0.55,0.92,1,0.45)
		_IsTrail ("Solid trail", Float) = 1
	}
	// 运行时自建实现：投掷轨迹预览（原占位返回纯色，无顶点色渐隐）。
	SubShader {
		Tags { "RenderType" = "Transparent" "Queue" = "Transparent" "IgnoreProjector" = "True" }
		Blend SrcAlpha OneMinusSrcAlpha
		ZWrite Off
		Cull Off
		Pass {
			Tags { "LightMode" = "SRPDefaultUnlit" }
			CGPROGRAM
			#pragma vertex vert
			#pragma fragment frag
			#include "UnityCG.cginc"
			float4 _Color;
			float _IsTrail;
			struct appdata { float4 vertex : POSITION; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.color = v.color;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 col = _Color * i.color;
				col.a *= lerp(0.8, 1.0, saturate(_IsTrail));
				return col;
			}
			ENDCG
		}
	}
	Fallback Off
}
