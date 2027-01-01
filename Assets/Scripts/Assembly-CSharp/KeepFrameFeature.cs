using System;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class KeepFrameFeature : ScriptableRendererFeature
{
	private class CopyFramePass : ScriptableRenderPass
	{
		private RTHandle source { get; set; }

		private RTHandle destination { get; set; }

		public void Setup(RTHandle source, RTHandle destination)
		{
			this.source = source;
			this.destination = destination;
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
		{
			if (renderingData.cameraData.camera.cameraType == CameraType.Game)
			{
				CommandBuffer commandBuffer = CommandBufferPool.Get("CopyFramePass");
				Blit(commandBuffer, source, destination);
				context.ExecuteCommandBuffer(commandBuffer);
				CommandBufferPool.Release(commandBuffer);
			}
		}
	}

	private class DrawOldFramePass : ScriptableRenderPass
	{
		private Material m_DrawOldFrameMaterial;

		private RTHandle m_Handle;

		private string m_TextureName;

		public void Setup(Material drawOldFrameMaterial, RTHandle handle, string textureName)
		{
			m_DrawOldFrameMaterial = drawOldFrameMaterial;
			m_TextureName = textureName;
			m_Handle = handle;
		}

		public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
		{
			if (m_DrawOldFrameMaterial != null)
			{
				CommandBuffer commandBuffer = CommandBufferPool.Get("DrawOldFramePass");
				commandBuffer.SetGlobalTexture(m_TextureName, m_Handle);
				RTHandle cameraColorTargetHandle = renderingData.cameraData.renderer.cameraColorTargetHandle;
				Vector2 vector = (cameraColorTargetHandle.useScaling ? new Vector2(cameraColorTargetHandle.rtHandleProperties.rtHandleScale.x, cameraColorTargetHandle.rtHandleProperties.rtHandleScale.y) : Vector2.one);
				Blitter.BlitTexture(commandBuffer, cameraColorTargetHandle, vector, m_DrawOldFrameMaterial, 0);
				context.ExecuteCommandBuffer(commandBuffer);
				CommandBufferPool.Release(commandBuffer);
			}
		}
	}

	[Serializable]
	public class Settings
	{
		[Tooltip("The material that is used when the old frame is redrawn at the start of the new frame (before opaques).")]
		public Material displayMaterial;

		[Tooltip("The name of the texture used for referencing the copied frame. (Defaults to _FrameCopyTex if empty)")]
		public string textureName;
	}

	private CopyFramePass m_CopyFrame;

	private DrawOldFramePass m_DrawOldFrame;

	private RTHandle m_OldFrameHandle;

	public Settings settings = new Settings();

	public override void Create()
	{
		m_CopyFrame = new CopyFramePass();
		m_CopyFrame.renderPassEvent = RenderPassEvent.AfterRenderingTransparents;
		m_DrawOldFrame = new DrawOldFramePass();
		m_DrawOldFrame.renderPassEvent = RenderPassEvent.BeforeRenderingOpaques;
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		renderer.EnqueuePass(m_CopyFrame);
		renderer.EnqueuePass(m_DrawOldFrame);
	}

	public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
	{
		RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
		descriptor.msaaSamples = 1;
		descriptor.depthBufferBits = 0;
		string textureName = (string.IsNullOrEmpty(settings.textureName) ? "_FrameCopyTex" : settings.textureName);
		RenderingUtils.ReAllocateIfNeeded(ref m_OldFrameHandle, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, textureName);
		m_DrawOldFrame.ConfigureClear(ClearFlag.None, Color.red);
		m_CopyFrame.Setup(renderer.cameraColorTargetHandle, m_OldFrameHandle);
		m_DrawOldFrame.Setup(settings.displayMaterial, m_OldFrameHandle, textureName);
	}

	protected override void Dispose(bool disposing)
	{
		m_OldFrameHandle?.Release();
	}
}
