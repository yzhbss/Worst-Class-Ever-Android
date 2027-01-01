using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DistortTunnelPass_Distort : ScriptableRenderPass
{
	private ProfilingSampler m_ProfilingSampler = new ProfilingSampler("DistortTunnelPass_Distort");

	private Material m_Material;

	private RTHandle m_OutputHandle;

	public DistortTunnelPass_Distort(Material mat, RenderPassEvent evt)
	{
		base.renderPassEvent = evt;
		m_Material = mat;
	}

	public void SetRTHandles(ref RTHandle copyColorRT, ref RTHandle tunnelRT, RTHandle dest)
	{
		if (!(m_Material == null))
		{
			m_OutputHandle = dest;
			m_Material.SetTexture(copyColorRT.name, copyColorRT);
			m_Material.SetTexture(tunnelRT.name, tunnelRT);
		}
	}

	public override void OnCameraSetup(CommandBuffer cmd, ref RenderingData renderingData)
	{
		ConfigureTarget(m_OutputHandle);
	}

	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		if (renderingData.cameraData.camera.cameraType == CameraType.Game && !(m_Material == null))
		{
			CommandBuffer commandBuffer = CommandBufferPool.Get();
			using (new ProfilingScope(commandBuffer, m_ProfilingSampler))
			{
				Blitter.BlitCameraTexture(commandBuffer, m_OutputHandle, m_OutputHandle, m_Material, 0);
			}
			context.ExecuteCommandBuffer(commandBuffer);
			commandBuffer.Clear();
			CommandBufferPool.Release(commandBuffer);
		}
	}
}
