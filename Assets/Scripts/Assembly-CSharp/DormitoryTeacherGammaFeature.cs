using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class DormitoryTeacherGammaFeature : ScriptableRendererFeature
{
	private sealed class GammaPass : ScriptableRenderPass
	{
		private RTHandle result;

		private readonly Material material;

		public GammaPass(Material material)
		{
			this.material = material;
		}

		public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
		{
			RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
			descriptor.depthBufferBits = 0;
			descriptor.msaaSamples = 1;
			descriptor.bindMS = false;
			RenderingUtils.ReAllocateIfNeeded(ref result, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "DormitoryTeacherGammaResult");
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
		{
			RTHandle cameraColorTargetHandle = renderingData.cameraData.renderer.cameraColorTargetHandle;
			if (cameraColorTargetHandle != null && result != null)
			{
				CommandBuffer commandBuffer = CommandBufferPool.Get("Dormitory teacher gamma");
				Blitter.BlitCameraTexture(commandBuffer, cameraColorTargetHandle, result, material, 0);
				Blitter.BlitCameraTexture(commandBuffer, result, cameraColorTargetHandle);
				context.ExecuteCommandBuffer(commandBuffer);
				CommandBufferPool.Release(commandBuffer);
			}
		}

		public void Dispose()
		{
			result?.Release();
			result = null;
		}
	}

	public Shader shader;

	public DormitoryTeacherGammaSettings settings;

	private Material material;

	private GammaPass pass;

	public override void Create()
	{
		pass?.Dispose();
		pass = null;
		CoreUtils.Destroy(material);
		material = null;
		if (!(shader == null))
		{
			material = CoreUtils.CreateEngineMaterial(shader);
			pass = new GammaPass(material)
			{
				renderPassEvent = RenderPassEvent.AfterRenderingPostProcessing
			};
			pass.ConfigureInput(ScriptableRenderPassInput.Color);
		}
	}

	private bool ShouldRender(in RenderingData data)
	{
		if (!Application.isPlaying || pass == null || settings == null || !settings.effectEnabled || settings.intensity <= 0f || settings.gamma <= 1f || data.cameraData.cameraType != CameraType.Game || data.cameraData.renderType != CameraRenderType.Base || !MonoSingletonT<SceneManager>.IsSingletonActive() || !MonoSingletonT<UnitManager>.IsSingletonActive() || !MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			return false;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (data.cameraData.camera == MonoSingletonT<SceneManager>.Instance.MainCamera && localPlayer != null && localPlayer.IsTeacher && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 8)
		{
			return localPlayer.LastArrivedFloor == 8;
		}
		return false;
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		if (ShouldRender(in renderingData))
		{
			material.SetVector("_DormitoryGamma", new Vector4(Mathf.Clamp(settings.gamma, 1f, 5f), Mathf.Clamp01(settings.intensity), 0f, 0f));
			renderer.EnqueuePass(pass);
		}
	}

	protected override void Dispose(bool disposing)
	{
		pass?.Dispose();
		pass = null;
		CoreUtils.Destroy(material);
		material = null;
	}
}
