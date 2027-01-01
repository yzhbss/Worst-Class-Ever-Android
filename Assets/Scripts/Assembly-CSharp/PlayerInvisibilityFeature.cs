using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public sealed class PlayerInvisibilityFeature : ScriptableRendererFeature
{
	private sealed class FirstPersonPass : ScriptableRenderPass
	{
		private readonly Material material;

		private RTHandle result;

		private Unit trackedPlayer;

		private bool wasInvisible;

		private float strength;

		private double enteredAt;

		private int updatedFrame = -1;

		public FirstPersonPass()
		{
			Shader shader = Resources.Load<Shader>("InvisibilityScreen");
			if (shader != null)
			{
				material = CoreUtils.CreateEngineMaterial(shader);
			}
			base.renderPassEvent = (RenderPassEvent)549;
			ConfigureInput(ScriptableRenderPassInput.Color);
		}

		internal bool Prepare(in RenderingData data)
		{
			if (material == null || data.cameraData.cameraType != CameraType.Game || data.cameraData.renderType != CameraRenderType.Base)
			{
				return false;
			}
			Unit unit = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
			CameraComponent cameraComponent = unit?.GetComponent<CameraComponent>();
			if (unit == null || !unit.isActived || !unit.isLocalPlayer || unit.IsDead || cameraComponent == null || cameraComponent.isSpectatorView)
			{
				ResetState();
				return false;
			}
			if (data.cameraData.camera != cameraComponent.MainCamera)
			{
				return false;
			}
			PlayerEffectSetting playerEffectSetting = ConfigManager.PlayerEffectSetting;
			if (!playerEffectSetting.invisibilityScreenEnabled)
			{
				ResetState();
				return false;
			}
			if (trackedPlayer != unit)
			{
				ResetState();
				trackedPlayer = unit;
			}
			PlayerInvisibilityComponent component = unit.GetComponent<PlayerInvisibilityComponent>();
			double num = (NetRuntime.HasSession ? NetRuntime.SessionTime : Time.timeAsDouble);
			double num2 = component?.PotionEndsAt ?? 0.0;
			bool flag = component != null && component.IsInvisible && (num2 <= 0.0 || num2 > num);
			if (updatedFrame != Time.frameCount)
			{
				updatedFrame = Time.frameCount;
				if (flag && !wasInvisible)
				{
					enteredAt = Time.unscaledTimeAsDouble;
				}
				wasInvisible = flag;
				float b = (flag ? playerEffectSetting.invisibilityScreenEnterDuration : playerEffectSetting.invisibilityScreenExitDuration);
				strength = Mathf.MoveTowards(strength, flag ? 1f : 0f, Time.unscaledDeltaTime / Mathf.Max(0.01f, b));
			}
			if (strength <= 0.001f)
			{
				return false;
			}
			float num3 = (float)(Time.unscaledTimeAsDouble - enteredAt);
			float y = (flag ? Mathf.Clamp01(num3 / Mathf.Max(0.01f, playerEffectSetting.invisibilityScreenEnterDuration)) : 1f);
			float num4 = (float)(num2 - num);
			float z = ((flag && num2 > 0.0 && playerEffectSetting.invisibilityScreenWarningSeconds > 0f) ? (1f - Mathf.Clamp01(num4 / playerEffectSetting.invisibilityScreenWarningSeconds)) : 0f);
			material.SetVector("_CloakScreenState", new Vector4(strength, y, z, Time.unscaledTime));
			material.SetVector("_CloakScreenStyle", new Vector4(playerEffectSetting.invisibilityScreenOpacity, playerEffectSetting.invisibilityScreenDistortionPixels, playerEffectSetting.invisibilityScreenRippleSpeed, 0f));
			material.SetVector("_CloakScreenRadii", new Vector4(playerEffectSetting.invisibilityScreenClearRadius, Mathf.Max(playerEffectSetting.invisibilityScreenClearRadius + 0.01f, playerEffectSetting.invisibilityScreenOuterRadius), 0f, 0f));
			material.SetColor("_CloakScreenTint", playerEffectSetting.invisibilityScreenTint);
			return true;
		}

		private void ResetState()
		{
			trackedPlayer = null;
			wasInvisible = false;
			strength = 0f;
			updatedFrame = -1;
		}

		public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
		{
			RenderTextureDescriptor descriptor = data.cameraData.cameraTargetDescriptor;
			descriptor.depthBufferBits = 0;
			descriptor.msaaSamples = 1;
			descriptor.bindMS = false;
			RenderingUtils.ReAllocateIfNeeded(ref result, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "InvisibilityScreenResult");
			material.SetVector("_CloakScreenTexel", new Vector4(1f / (float)descriptor.width, 1f / (float)descriptor.height, (float)descriptor.width / (float)descriptor.height, 0f));
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData data)
		{
			RTHandle cameraColorTargetHandle = data.cameraData.renderer.cameraColorTargetHandle;
			if (cameraColorTargetHandle == null || cameraColorTargetHandle.rt == null || result == null || result.rt == null || material == null)
			{
				return;
			}
			CommandBuffer commandBuffer = CommandBufferPool.Get("Invisibility first-person film");
			try
			{
				Blitter.BlitCameraTexture(commandBuffer, cameraColorTargetHandle, result, material, 0);
				Blitter.BlitCameraTexture(commandBuffer, result, cameraColorTargetHandle);
				context.ExecuteCommandBuffer(commandBuffer);
			}
			finally
			{
				CommandBufferPool.Release(commandBuffer);
			}
		}

		internal void Dispose()
		{
			ResetState();
			result?.Release();
			CoreUtils.Destroy(material);
		}
	}

	private sealed class SilhouettePass : ScriptableRenderPass
	{
		private static readonly ShaderTagId MaskTag = new ShaderTagId("SchoolPlayerCloakMask");

		private static readonly List<ShaderTagId> TransparentTags = new List<ShaderTagId>
		{
			new ShaderTagId("SRPDefaultUnlit"),
			new ShaderTagId("UniversalForward"),
			new ShaderTagId("UniversalForwardOnly")
		};

		private FilteringSettings filtering = new FilteringSettings(RenderQueueRange.transparent);

		private RenderStateBlock foregroundOpacity;

		private RTHandle mask;

		private RTHandle depth;

		public RTHandle Mask => mask;

		public SilhouettePass()
		{
			base.renderPassEvent = (RenderPassEvent)501;
			ConfigureInput(ScriptableRenderPassInput.Depth);
			BlendState defaultValue = BlendState.defaultValue;
			defaultValue.blendState0 = new RenderTargetBlendState(ColorWriteMask.Alpha, BlendMode.Zero, BlendMode.One, BlendMode.Zero, BlendMode.OneMinusSrcAlpha);
			foregroundOpacity = new RenderStateBlock(RenderStateMask.Blend | RenderStateMask.Depth | RenderStateMask.Stencil)
			{
				blendState = defaultValue,
				depthState = new DepthState(writeEnabled: false, CompareFunction.LessEqual),
				stencilReference = 1,
				stencilState = new StencilState(enabled: true, byte.MaxValue, 0, CompareFunction.Equal)
			};
		}

		public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
		{
			RenderTextureDescriptor descriptor = data.cameraData.cameraTargetDescriptor;
			descriptor.msaaSamples = 1;
			descriptor.bindMS = false;
			descriptor.depthBufferBits = 0;
			descriptor.graphicsFormat = GraphicsFormat.R16G16B16A16_SFloat;
			RenderingUtils.ReAllocateIfNeeded(ref mask, in descriptor, FilterMode.Point, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "PlayerCloakSilhouette");
			descriptor.graphicsFormat = GraphicsFormat.None;
			descriptor.depthStencilFormat = ((depth != null && depth.rt != null) ? depth.rt.depthStencilFormat : GraphicsFormatUtility.GetDepthStencilFormat(24, 8));
			RenderingUtils.ReAllocateIfNeeded(ref depth, in descriptor, FilterMode.Point, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "PlayerCloakDepth");
			ConfigureTarget(mask, depth);
			ConfigureClear(ClearFlag.All, Color.clear);
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData data)
		{
			DrawingSettings drawingSettings = CreateDrawingSettings(MaskTag, ref data, SortingCriteria.CommonOpaque);
			context.DrawRenderers(data.cullResults, ref drawingSettings, ref filtering);
			DrawingSettings drawingSettings2 = CreateDrawingSettings(TransparentTags, ref data, SortingCriteria.CommonTransparent);
			context.DrawRenderers(data.cullResults, ref drawingSettings2, ref filtering, ref foregroundOpacity);
		}

		public void Dispose()
		{
			mask?.Release();
			depth?.Release();
		}
	}

	private sealed class CompositePass : ScriptableRenderPass
	{
		private static readonly int MaskID = Shader.PropertyToID("_SchoolPlayerCloakSilhouette");

		private static readonly int TexelID = Shader.PropertyToID("_SchoolPlayerCloakTexelSize");

		private readonly SilhouettePass silhouette;

		private RTHandle sceneCopy;

		public CompositePass(SilhouettePass silhouette)
		{
			this.silhouette = silhouette;
			base.renderPassEvent = (RenderPassEvent)502;
			ConfigureInput(ScriptableRenderPassInput.Depth | ScriptableRenderPassInput.Color);
		}

		public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData data)
		{
			RenderTextureDescriptor descriptor = data.cameraData.cameraTargetDescriptor;
			descriptor.msaaSamples = 1;
			descriptor.bindMS = false;
			descriptor.depthBufferBits = 0;
			RenderingUtils.ReAllocateIfNeeded(ref sceneCopy, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "PlayerCloakScene");
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData data)
		{
			Material runtimeMaterial = PlayerInvisibilityVisual.RuntimeMaterial;
			RTHandle cameraColorTargetHandle = data.cameraData.renderer.cameraColorTargetHandle;
			RTHandle mask = silhouette.Mask;
			if (runtimeMaterial == null || cameraColorTargetHandle == null || cameraColorTargetHandle.rt == null || mask == null || mask.rt == null || sceneCopy == null || sceneCopy.rt == null)
			{
				return;
			}
			CommandBuffer commandBuffer = CommandBufferPool.Get("Player cloak composite");
			try
			{
				Blitter.BlitCameraTexture(commandBuffer, cameraColorTargetHandle, sceneCopy);
				commandBuffer.SetGlobalTexture(MaskID, mask.nameID);
				RenderTextureDescriptor cameraTargetDescriptor = data.cameraData.cameraTargetDescriptor;
				commandBuffer.SetGlobalVector(TexelID, new Vector4(1f / (float)cameraTargetDescriptor.width, 1f / (float)cameraTargetDescriptor.height, cameraTargetDescriptor.width, cameraTargetDescriptor.height));
				Blitter.BlitCameraTexture(commandBuffer, sceneCopy, cameraColorTargetHandle, runtimeMaterial, 1);
				context.ExecuteCommandBuffer(commandBuffer);
			}
			finally
			{
				CommandBufferPool.Release(commandBuffer);
			}
		}

		public void Dispose()
		{
			sceneCopy?.Release();
		}
	}

	private SilhouettePass silhouette;

	private CompositePass composite;

	private FirstPersonPass firstPerson;

	public override void Create()
	{
		Release();
		silhouette = new SilhouettePass();
		composite = new CompositePass(silhouette);
		firstPerson = new FirstPersonPass();
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData data)
	{
		if (firstPerson != null && firstPerson.Prepare(in data))
		{
			renderer.EnqueuePass(firstPerson);
		}
		if (PlayerInvisibilityVisual.HasActiveCloaks && data.cameraData.renderType != CameraRenderType.Overlay && data.cameraData.cameraType != CameraType.Preview)
		{
			renderer.EnqueuePass(silhouette);
			renderer.EnqueuePass(composite);
		}
	}

	protected override void Dispose(bool disposing)
	{
		Release();
	}

	private void Release()
	{
		silhouette?.Dispose();
		composite?.Dispose();
		firstPerson?.Dispose();
	}
}
