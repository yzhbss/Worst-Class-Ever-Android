using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class ThreatBlurFeature : ScriptableRendererFeature
{
	private sealed class BlurPass : ScriptableRenderPass
	{
		public RTHandle Source;

		private RTHandle horizontal;

		private RTHandle vertical;

		private RTHandle result;

		private readonly Material material;

		private static readonly int BlurTexture = Shader.PropertyToID("_ThreatBlurTexture");

		public BlurPass(Material material)
		{
			this.material = material;
		}

		public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
		{
			RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
			descriptor.depthBufferBits = 0;
			descriptor.msaaSamples = 1;
			descriptor.bindMS = false;
			RenderingUtils.ReAllocateIfNeeded(ref result, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "ThreatBlurResult");
			descriptor.width = Mathf.Max(1, descriptor.width / 2);
			descriptor.height = Mathf.Max(1, descriptor.height / 2);
			RenderingUtils.ReAllocateIfNeeded(ref horizontal, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "ThreatBlurHorizontal");
			RenderingUtils.ReAllocateIfNeeded(ref vertical, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "ThreatBlurVertical");
			material.SetVector("_ThreatBlurTexel", new Vector4(1f / (float)descriptor.width, 1f / (float)descriptor.height, (float)descriptor.width / (float)descriptor.height, 0f));
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
		{
			if (Source != null)
			{
				CommandBuffer commandBuffer = CommandBufferPool.Get("Threat blur");
				Blitter.BlitCameraTexture(commandBuffer, Source, horizontal, material, 0);
				Blitter.BlitCameraTexture(commandBuffer, horizontal, vertical, material, 1);
				commandBuffer.SetGlobalTexture(BlurTexture, vertical.nameID);
				Blitter.BlitCameraTexture(commandBuffer, Source, result, material, 2);
				Blitter.BlitCameraTexture(commandBuffer, result, Source);
				context.ExecuteCommandBuffer(commandBuffer);
				CommandBufferPool.Release(commandBuffer);
			}
		}

		public void Dispose()
		{
			horizontal?.Release();
			vertical?.Release();
			result?.Release();
		}
	}

	public Shader shader;

	[Tooltip("边缘模糊程度，越大越模糊")]
	[Range(0.5f, 6f)]
	public float blurRadius = 3f;

	[Tooltip("中心完全清晰的半径，以屏幕高度为单位")]
	[Range(0f, 0.5f)]
	public float clearRadius = 0.18f;

	[Tooltip("达到完全模糊的位置，与清晰半径之间平滑过渡")]
	[Range(0.2f, 1f)]
	public float blurredRadius = 0.65f;

	private Material material;

	private BlurPass pass;

	private SprintScreenPass sprintPass;

	public static float Intensity { get; set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetIntensity()
	{
		Intensity = 0f;
	}

	public override void Create()
	{
		sprintPass?.Dispose();
		sprintPass = new SprintScreenPass();
		pass?.Dispose();
		pass = null;
		CoreUtils.Destroy(material);
		material = null;
		if (!(shader == null))
		{
			material = CoreUtils.CreateEngineMaterial(shader);
			pass = new BlurPass(material)
			{
				renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing
			};
			pass.ConfigureInput(ScriptableRenderPassInput.Color);
		}
	}

	private bool ShouldRender(in RenderingData data)
	{
		if (!MonoSingletonT<SceneManager>.IsSingletonActive())
		{
			return false;
		}
		if (pass != null && Intensity > 0.001f && data.cameraData.cameraType == CameraType.Game && data.cameraData.renderType == CameraRenderType.Base && data.cameraData.camera == MonoSingletonT<SceneManager>.Instance.MainCamera)
		{
			UnitManager instance = MonoSingletonT<UnitManager>.Instance;
			if ((object)instance != null && instance.localPlayer?.IsTeacher == true)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
		}
		return false;
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		if (ShouldRender(in renderingData))
		{
			material.SetVector("_ThreatBlurSettings", new Vector4(Mathf.Clamp01(Intensity), blurRadius, clearRadius, Mathf.Max(clearRadius + 0.01f, blurredRadius)));
			renderer.EnqueuePass(pass);
		}
		if (sprintPass != null && sprintPass.ShouldRender(in renderingData))
		{
			renderer.EnqueuePass(sprintPass);
		}
	}

	public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
	{
		if (ShouldRender(in renderingData))
		{
			pass.Source = renderer.cameraColorTargetHandle;
		}
		if (sprintPass != null && sprintPass.ShouldRender(in renderingData))
		{
			sprintPass.Source = renderer.cameraColorTargetHandle;
		}
	}

	protected override void Dispose(bool disposing)
	{
		sprintPass?.Dispose();
		sprintPass = null;
		pass?.Dispose();
		pass = null;
		CoreUtils.Destroy(material);
		material = null;
	}
}
