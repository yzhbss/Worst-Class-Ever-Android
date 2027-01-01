using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class FlashlightGlareFeature : ScriptableRendererFeature
{
	private sealed class SourceState
	{
		public float exposure;

		public int frame;
	}

	private sealed class GlarePass : ScriptableRenderPass
	{
		public RTHandle Source;

		private RTHandle result;

		private readonly Material material;

		private readonly FlashlightGlareFeature owner;

		private readonly ProfilingSampler sampler = new ProfilingSampler("Flashlight eye glare");

		public GlarePass(Material material, FlashlightGlareFeature owner)
		{
			this.material = material;
			this.owner = owner;
		}

		public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
		{
			RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
			descriptor.depthBufferBits = 0;
			descriptor.msaaSamples = 1;
			descriptor.bindMS = false;
			material.SetVector("_FlashlightGlareViewport", new Vector4(descriptor.width, descriptor.height, 1f / (float)Mathf.Max(1, descriptor.width), 1f / (float)Mathf.Max(1, descriptor.height)));
			RenderingUtils.ReAllocateIfNeeded(ref result, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "FlashlightGlareResult");
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
		{
			if (Source == null || material == null)
			{
				return;
			}
			owner.RefreshWorldPositions();
			material.SetMatrix("_FlashlightGlareViewProjection", renderingData.cameraData.GetGPUProjectionMatrix() * renderingData.cameraData.GetViewMatrix());
			CommandBuffer commandBuffer = CommandBufferPool.Get("Flashlight eye glare");
			try
			{
				using (new ProfilingScope(commandBuffer, sampler))
				{
					Blitter.BlitCameraTexture(commandBuffer, Source, result, material, 0);
					Blitter.BlitCameraTexture(commandBuffer, result, Source);
				}
				context.ExecuteCommandBuffer(commandBuffer);
			}
			finally
			{
				CommandBufferPool.Release(commandBuffer);
			}
		}

		public void Dispose()
		{
			result?.Release();
		}
	}

	public Shader shader;

	[Range(0f, 2f)]
	public float intensity = 1f;

	[Range(0f, 1f)]
	public float veilStrength = 0.22f;

	[Range(0f, 2f)]
	public float haloStrength = 0.75f;

	[Range(0f, 0.6f)]
	public float maximumVeil = 0.35f;

	[Min(0.01f)]
	public float attackTime = 0.08f;

	[Min(0.01f)]
	public float releaseTime = 0.15f;

	private const int MaxSources = 4;

	private Material material;

	private GlarePass pass;

	private int preparedFrame = -1;

	private int sourceCount;

	private readonly Vector4[] positions = new Vector4[4];

	private readonly Vector4[] colors = new Vector4[4];

	private readonly Vector4[] worldPositions = new Vector4[4];

	private readonly FlashlightGlareSource[] selectedSources = new FlashlightGlareSource[4];

	private readonly Dictionary<int, SourceState> states = new Dictionary<int, SourceState>();

	private readonly List<int> staleSources = new List<int>();

	public static bool EffectEnabled { get; set; } = true;

	public static float LastExposure { get; private set; }

	public static int LastSourceCount { get; private set; }

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetEffect()
	{
		EffectEnabled = true;
		LastExposure = 0f;
		LastSourceCount = 0;
	}

	public override void Create()
	{
		pass?.Dispose();
		pass = null;
		CoreUtils.Destroy(material);
		material = null;
		states.Clear();
		preparedFrame = -1;
		if (!(shader == null))
		{
			material = CoreUtils.CreateEngineMaterial(shader);
			pass = new GlarePass(material, this)
			{
				renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing
			};
			pass.ConfigureInput(ScriptableRenderPassInput.Color);
		}
	}

	private static bool IsMainView(in RenderingData data)
	{
		if (Application.isPlaying && data.cameraData.cameraType == CameraType.Game && data.cameraData.renderType == CameraRenderType.Base && MonoSingletonT<SceneManager>.IsSingletonActive())
		{
			return data.cameraData.camera == MonoSingletonT<SceneManager>.Instance.MainCamera;
		}
		return false;
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		if (IsMainView(in renderingData))
		{
			Prepare(renderingData.cameraData.camera);
			if (pass != null && sourceCount > 0)
			{
				renderer.EnqueuePass(pass);
			}
		}
	}

	public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
	{
		if (pass != null && sourceCount > 0 && IsMainView(in renderingData))
		{
			pass.Source = renderer.cameraColorTargetHandle;
		}
	}

	private void Prepare(Camera camera)
	{
		float num = ((preparedFrame == Time.frameCount) ? 0f : Time.unscaledDeltaTime);
		preparedFrame = Time.frameCount;
		sourceCount = 0;
		LastSourceCount = 0;
		LastExposure = 0f;
		for (int i = 0; i < 4; i++)
		{
			positions[i] = (colors[i] = (worldPositions[i] = Vector4.zero));
			selectedSources[i] = null;
		}
		if (!EffectEnabled || material == null || intensity <= 0f)
		{
			states.Clear();
			return;
		}
		Transform viewerRoot = ((!MonoSingletonT<UnitManager>.IsSingletonActive()) ? null : MonoSingletonT<UnitManager>.Instance.localPlayer?.transform);
		IReadOnlyList<FlashlightGlareSource> sources = FlashlightGlareSource.Sources;
		for (int j = 0; j < sources.Count; j++)
		{
			FlashlightGlareSource flashlightGlareSource = sources[j];
			if (flashlightGlareSource == null)
			{
				continue;
			}
			int instanceID = flashlightGlareSource.GetInstanceID();
			if (!states.TryGetValue(instanceID, out var value))
			{
				value = (states[instanceID] = new SourceState());
			}
			value.frame = Time.frameCount;
			if (!flashlightGlareSource.Evaluate(camera, viewerRoot, out var screenSource, out var color, value.exposure > 0f))
			{
				value.exposure = 0f;
				continue;
			}
			float w = screenSource.w;
			float b = ((w > value.exposure) ? attackTime : releaseTime);
			value.exposure = Mathf.Lerp(value.exposure, w, 1f - Mathf.Exp((0f - num) / Mathf.Max(0.01f, b)));
			screenSource.w = value.exposure * intensity;
			if (!(screenSource.w < 0.001f))
			{
				LastExposure = Mathf.Max(LastExposure, screenSource.w);
				LastSourceCount++;
				InsertSource(screenSource, color, flashlightGlareSource);
			}
		}
		staleSources.Clear();
		foreach (KeyValuePair<int, SourceState> state in states)
		{
			if (state.Value.frame != Time.frameCount)
			{
				staleSources.Add(state.Key);
			}
		}
		for (int k = 0; k < staleSources.Count; k++)
		{
			states.Remove(staleSources[k]);
		}
		if (sourceCount != 0)
		{
			material.SetInt("_FlashlightGlareCount", sourceCount);
			material.SetVectorArray("_FlashlightGlareSources", positions);
			material.SetVectorArray("_FlashlightGlareColors", colors);
			material.SetVector("_FlashlightGlareSettings", new Vector4(veilStrength, haloStrength, maximumVeil, (float)camera.pixelWidth / (float)Mathf.Max(1, camera.pixelHeight)));
		}
	}

	private void InsertSource(Vector4 screen, Color color, FlashlightGlareSource source)
	{
		int num = Mathf.Min(sourceCount, 3);
		if (sourceCount != 4 || !(screen.w <= positions[num].w))
		{
			while (num > 0 && screen.w > positions[num - 1].w)
			{
				positions[num] = positions[num - 1];
				colors[num] = colors[num - 1];
				selectedSources[num] = selectedSources[num - 1];
				num--;
			}
			positions[num] = screen;
			colors[num] = new Vector4(color.r, color.g, color.b, 1f);
			selectedSources[num] = source;
			sourceCount = Mathf.Min(4, sourceCount + 1);
		}
	}

	private void RefreshWorldPositions()
	{
		for (int i = 0; i < sourceCount; i++)
		{
			FlashlightGlareSource flashlightGlareSource = selectedSources[i];
			if (flashlightGlareSource == null || !flashlightGlareSource.isActiveAndEnabled)
			{
				positions[i].w = 0f;
				continue;
			}
			Vector3 visibleBulbPosition = flashlightGlareSource.VisibleBulbPosition;
			worldPositions[i] = new Vector4(visibleBulbPosition.x, visibleBulbPosition.y, visibleBulbPosition.z, 1f);
		}
		material.SetVectorArray("_FlashlightGlareWorldPositions", worldPositions);
		material.SetVectorArray("_FlashlightGlareSources", positions);
	}

	protected override void Dispose(bool disposing)
	{
		pass?.Dispose();
		pass = null;
		CoreUtils.Destroy(material);
		material = null;
		states.Clear();
	}
}
