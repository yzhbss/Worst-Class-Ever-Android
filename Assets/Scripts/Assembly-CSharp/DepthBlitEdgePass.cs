using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DepthBlitEdgePass : ScriptableRenderPass
{
	private ProfilingSampler m_ProfilingSampler = new ProfilingSampler("DepthBlitEdgePass");

	private RTHandle m_DepthHandle;

	private RTHandle m_OutputHandle;

	private Material m_Material;

	public DepthBlitEdgePass(Material mat, RenderPassEvent evt)
	{
		base.renderPassEvent = evt;
		m_Material = mat;
	}

	public void SetRTHandle(ref RTHandle depthHandle, RTHandle outputHandle)
	{
		m_DepthHandle = depthHandle;
		m_OutputHandle = outputHandle;
	}

	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		if (renderingData.cameraData.camera.cameraType == CameraType.Game)
		{
			CommandBuffer commandBuffer = CommandBufferPool.Get();
			using (new ProfilingScope(commandBuffer, m_ProfilingSampler))
			{
				Blitter.BlitCameraTexture(commandBuffer, m_DepthHandle, m_OutputHandle, m_Material, 0);
			}
			context.ExecuteCommandBuffer(commandBuffer);
			commandBuffer.Clear();
			CommandBufferPool.Release(commandBuffer);
		}
	}
}
