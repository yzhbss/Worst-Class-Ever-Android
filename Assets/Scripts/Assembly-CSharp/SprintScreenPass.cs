using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class SprintScreenPass : ScriptableRenderPass
{
	public RTHandle Source;

	private RTHandle result;

	private readonly Material material;

	public bool Ready => material != null;

	public SprintScreenPass()
	{
		Shader shader = Resources.Load<Shader>("SprintScreen");
		if (shader != null)
		{
			material = CoreUtils.CreateEngineMaterial(shader);
		}
		base.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
		ConfigureInput(ScriptableRenderPassInput.Color);
	}

	public bool ShouldRender(in RenderingData data)
	{
		if (!Ready || data.cameraData.cameraType != CameraType.Game || data.cameraData.renderType != CameraRenderType.Base)
		{
			return false;
		}
		SprintSettings settings = SprintScreenEffect.Settings;
		if (settings != null && settings.enabled && data.cameraData.camera == SprintScreenEffect.Camera)
		{
			if (!settings.edgeBlur || !(SprintScreenEffect.Strength > 0.001f))
			{
				if (settings.entryPulse)
				{
					return SprintScreenEffect.Pulse > 0.001f;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
	{
		RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
		descriptor.depthBufferBits = 0;
		descriptor.msaaSamples = 1;
		descriptor.bindMS = false;
		RenderingUtils.ReAllocateIfNeeded(ref result, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "SprintScreenResult");
		material.SetVector("_SprintTexel", new Vector4(1f / (float)descriptor.width, 1f / (float)descriptor.height, (float)descriptor.width / (float)descriptor.height, Time.unscaledTime));
	}

	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		if (Source != null && result != null && ShouldRender(in renderingData))
		{
			SprintSettings settings = SprintScreenEffect.Settings;
			SprintSetting sprintSetting = ConfigManager.SprintSetting;
			float x = (settings.edgeBlur ? (SprintScreenEffect.Strength * sprintSetting.edgeBlurIntensity) : 0f);
			float num = (settings.entryPulse ? (SprintScreenEffect.Pulse * sprintSetting.entryPulseIntensity) : 0f);
			float num2 = Mathf.Max(1f, num);
			material.SetVector("_SprintBlur", new Vector4(x, ConfigManager.SprintSetting.edgeBlurPixels, ConfigManager.SprintSetting.edgeBlurClearRadius, Mathf.Max(ConfigManager.SprintSetting.edgeBlurClearRadius + 0.01f, ConfigManager.SprintSetting.edgeBlurOuterRadius)));
			material.SetVector("_SprintPulse", new Vector4(Mathf.Clamp01(num), sprintSetting.entryPulseExposure * num2, sprintSetting.entryPulseTint * num2, sprintSetting.entryPulseCenterVisibility));
			material.SetColor("_SprintPulseColor", settings.entryPulseColor);
			CommandBuffer commandBuffer = CommandBufferPool.Get("Sprint edge blur and entry pulse");
			Blitter.BlitCameraTexture(commandBuffer, Source, result, material, 0);
			Blitter.BlitCameraTexture(commandBuffer, result, Source);
			context.ExecuteCommandBuffer(commandBuffer);
			CommandBufferPool.Release(commandBuffer);
		}
	}

	public void Dispose()
	{
		result?.Release();
		result = null;
		CoreUtils.Destroy(material);
	}
}
