Shader "WorstClassEver/Skybox/Cleaning Sunset" {
	Properties {
		[NoScaleOffset] _Tex ("校园天空贴图", Cube) = "grey" {}
		_Zenith ("天顶颜色", Vector) = (0.34,0.39,0.64,1)
		_Horizon ("地平线颜色", Vector) = (0.92,0.59,0.53,1)
		_Sunset ("向阳侧地平线颜色", Vector) = (1,0.69,0.34,1)
		_SkyHeight ("天顶渐变高度", Range(0.01, 1)) = 0.75
		_HorizonFocus ("向阳侧聚拢程度", Range(0.1, 32)) = 4
		_CloudThreshold ("云层识别阈值", Range(0, 1)) = 0.24
		_CloudSoftness ("云层过渡宽度", Range(0.001, 1)) = 0.62
		_CloudOpacity ("云层染色强度", Range(0, 1)) = 0.72
		[HDR] _CloudShade ("背光云色", Vector) = (0.64,0.46,0.52,1)
		[HDR] _CloudLight ("向阳云色", Vector) = (1.32,0.68,0.32,1)
		_TextureDark ("贴图暗部亮度", Range(0, 3)) = 0.76
		_TextureLight ("贴图亮部亮度", Range(0, 3)) = 1.06
		[HDR] _SunTint ("日轮与光晕颜色", Vector) = (1,0.52,0.16,1)
		_DiskRadius ("日轮外半径（度）", Range(0.01, 20)) = 1.62062
		_DiskFeather ("日轮软边占比", Range(0, 1)) = 0.25839
		_DiskIntensity ("日轮强度", Range(0, 12)) = 2.3
		_HaloFocus ("光晕聚拢程度", Range(1, 256)) = 56
		_HaloIntensity ("光晕强度", Range(0, 3)) = 0.3
	}
	//DummyShaderTextExporter
	SubShader{
		Tags { "RenderType" = "Opaque" }
		LOD 200

		Pass
		{
			HLSLPROGRAM
			#pragma vertex vert
			#pragma fragment frag

			float4x4 unity_ObjectToWorld;
			float4x4 unity_MatrixVP;

			struct Vertex_Stage_Input
			{
				float4 pos : POSITION;
			};

			struct Vertex_Stage_Output
			{
				float4 pos : SV_POSITION;
			};

			Vertex_Stage_Output vert(Vertex_Stage_Input input)
			{
				Vertex_Stage_Output output;
				output.pos = mul(unity_MatrixVP, mul(unity_ObjectToWorld, input.pos));
				return output;
			}

			float4 frag(Vertex_Stage_Output input) : SV_TARGET
			{
				return float4(1.0, 1.0, 1.0, 1.0); // RGBA
			}

			ENDHLSL
		}
	}
}