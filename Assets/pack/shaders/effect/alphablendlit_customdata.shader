Shader "LZWshader/AlphaBlendLit_CustomData" {
	Properties {
		_MainTex ("Texture", 2D) = "white" {}
		_NoiseScale ("NoiseScale", Range(0, 20)) = 8
		_Smooth ("Smooth", Range(0, 1)) = 0.5
		[Header(toonLight)] [Toggle] _IsLight ("是否启用卡通阴影？", Float) = 0
		_ShadowInt ("yinyingfanwei", Range(0, 1)) = 0.5
		_ShadowRange ("yinyingbianhua", Range(0, 1)) = 0.5
		_ShadowCol ("yinyingyanse", Vector) = (0,0,0,0)
	}
	// 运行时自建实现：支持粒子顶点色与程序化软边（原占位返回纯白，特效不可见）。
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
			sampler2D _MainTex;
			float4 _MainTex_ST;
			float4 _ShadowCol;
			float _Smooth, _NoiseScale;
			struct appdata { float4 vertex : POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; fixed4 color : COLOR; };
			v2f vert(appdata v) {
				v2f o;
				o.pos = UnityObjectToClipPos(v.vertex);
				o.uv = TRANSFORM_TEX(v.uv, _MainTex);
				o.color = v.color;
				return o;
			}
			fixed4 frag(v2f i) : SV_Target {
				fixed4 tex = tex2D(_MainTex, i.uv);
				float2 p = (i.uv - 0.5) * 2.0;
				float r = length(p);
				float soft = lerp(0.12, 0.88, saturate(_Smooth));
				float puff = 1.0 - smoothstep(1.0 - soft, 1.0, r);
				fixed3 col = tex.rgb * i.color.rgb * lerp(fixed3(1,1,1), _ShadowCol.rgb, saturate(_ShadowCol.a));
				return fixed4(col, saturate(tex.a * puff * i.color.a));
			}
			ENDCG
		}
	}
	Fallback Off
}
