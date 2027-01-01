using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DistortTunnelPass_Tunnel : ScriptableRenderPass
{
	private ProfilingSampler m_ProfilingSampler = new ProfilingSampler("DistortTunnelPass_Tunnel");

	private RTHandle m_OutputHandle;

	private Renderer m_TunnelObject;

	public DistortTunnelPass_Tunnel(RenderPassEvent evt)
	{
		base.renderPassEvent = evt;
		SetTunnelObject();
	}

	private void SetTunnelObject()
	{
		if (!(m_TunnelObject != null))
		{
			GameObject gameObject = GameObject.Find("Tunnel");
			if (gameObject != null)
			{
				m_TunnelObject = gameObject.GetComponent<Renderer>();
			}
		}
	}

	public void SetRTHandles(ref RTHandle dest)
	{
		m_OutputHandle = dest;
	}

	public override void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescripor)
	{
		ConfigureTarget(m_OutputHandle);
	}

	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		if (renderingData.cameraData.camera.cameraType == CameraType.Game && (bool)m_TunnelObject)
		{
			CommandBuffer commandBuffer = CommandBufferPool.Get();
			using (new ProfilingScope(commandBuffer, m_ProfilingSampler))
			{
				commandBuffer.DrawRenderer(m_TunnelObject, m_TunnelObject.sharedMaterial, 0, 0);
			}
			context.ExecuteCommandBuffer(commandBuffer);
			commandBuffer.Clear();
			CommandBufferPool.Release(commandBuffer);
		}
	}
}
