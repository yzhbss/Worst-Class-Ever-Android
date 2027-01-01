using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DistortTunnelPass_CopyColor : ScriptableRenderPass
{
	private ProfilingSampler m_ProfilingSampler = new ProfilingSampler("DistortTunnelPass_CopyColor");

	private RTHandle m_Source;

	private RTHandle m_OutputHandle;

	public DistortTunnelPass_CopyColor(RenderPassEvent evt)
	{
		base.renderPassEvent = evt;
	}

	public void SetRTHandles(RTHandle src, ref RTHandle dest)
	{
		m_Source = src;
		m_OutputHandle = dest;
	}

	public override void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescripor)
	{
		ConfigureTarget(m_OutputHandle);
	}

	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		if (renderingData.cameraData.camera.cameraType == CameraType.Game)
		{
			CommandBuffer commandBuffer = CommandBufferPool.Get();
			using (new ProfilingScope(commandBuffer, m_ProfilingSampler))
			{
				Blitter.BlitCameraTexture(commandBuffer, m_Source, m_OutputHandle);
			}
			context.ExecuteCommandBuffer(commandBuffer);
			commandBuffer.Clear();
			CommandBufferPool.Release(commandBuffer);
		}
	}
}
