using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class BlitToRTHandlePass : ScriptableRenderPass
{
	private ProfilingSampler m_ProfilingSampler = new ProfilingSampler("BlitToRTHandle_CopyColor");

	private RTHandle m_InputHandle;

	private RTHandle m_OutputHandle;

	private const string k_OutputName = "_CopyColorTexture";

	private int m_OutputId = Shader.PropertyToID("_CopyColorTexture");

	private Material m_Material;

	public BlitToRTHandlePass(RenderPassEvent evt, Material mat)
	{
		base.renderPassEvent = evt;
		m_Material = mat;
	}

	public void SetInput(RTHandle src)
	{
		m_InputHandle = src;
	}

	public override void Configure(CommandBuffer cmd, RenderTextureDescriptor cameraTextureDescriptor)
	{
		RenderTextureDescriptor descriptor = cameraTextureDescriptor;
		descriptor.depthBufferBits = 0;
		descriptor.msaaSamples = 1;
		RenderingUtils.ReAllocateIfNeeded(ref m_OutputHandle, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "_CopyColorTexture");
		ConfigureTarget(m_OutputHandle);
	}

	public override void Execute(ScriptableRenderContext context, ref RenderingData renderingData)
	{
		CommandBuffer commandBuffer = CommandBufferPool.Get();
		using (new ProfilingScope(commandBuffer, m_ProfilingSampler))
		{
			Blitter.BlitCameraTexture(commandBuffer, m_InputHandle, m_OutputHandle, m_Material, 0);
			commandBuffer.SetGlobalTexture(m_OutputId, m_OutputHandle.nameID);
		}
		context.ExecuteCommandBuffer(commandBuffer);
		commandBuffer.Clear();
		CommandBufferPool.Release(commandBuffer);
	}

	public void Dispose()
	{
		m_InputHandle?.Release();
		m_OutputHandle?.Release();
	}
}
