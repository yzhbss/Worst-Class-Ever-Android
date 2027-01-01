using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class DistortTunnelRendererFeature : ScriptableRendererFeature
{
	public RenderPassEvent passEvent = RenderPassEvent.AfterRenderingSkybox;

	public Shader distortShader;

	private Material m_DistortMaterial;

	private DistortTunnelPass_CopyColor m_CopyColorPass;

	private DistortTunnelPass_Tunnel m_TunnelPass;

	private DistortTunnelPass_Distort m_DistortPass;

	private RTHandle m_CopyColorTexHandle;

	private const string k_CopyColorTexName = "_TunnelDistortBgTexture";

	private RTHandle m_TunnelTexHandle;

	private const string k_TunnelTexName = "_TunnelDistortTexture";

	public override void Create()
	{
		m_CopyColorPass = new DistortTunnelPass_CopyColor(passEvent);
		m_TunnelPass = new DistortTunnelPass_Tunnel(passEvent);
		m_DistortMaterial = CoreUtils.CreateEngineMaterial(distortShader);
		m_DistortPass = new DistortTunnelPass_Distort(m_DistortMaterial, passEvent);
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		if (renderingData.cameraData.cameraType == CameraType.Game)
		{
			renderer.EnqueuePass(m_CopyColorPass);
			renderer.EnqueuePass(m_TunnelPass);
			renderer.EnqueuePass(m_DistortPass);
		}
	}

	public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
	{
		if (renderingData.cameraData.cameraType == CameraType.Game)
		{
			RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
			descriptor.depthBufferBits = 0;
			descriptor.msaaSamples = 1;
			RenderingUtils.ReAllocateIfNeeded(ref m_CopyColorTexHandle, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "_TunnelDistortBgTexture");
			RenderingUtils.ReAllocateIfNeeded(ref m_TunnelTexHandle, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "_TunnelDistortTexture");
			m_CopyColorPass.SetRTHandles(renderer.cameraColorTargetHandle, ref m_CopyColorTexHandle);
			m_TunnelPass.SetRTHandles(ref m_TunnelTexHandle);
			m_DistortPass.SetRTHandles(ref m_CopyColorTexHandle, ref m_TunnelTexHandle, renderer.cameraColorTargetHandle);
		}
	}

	protected override void Dispose(bool disposing)
	{
		CoreUtils.Destroy(m_DistortMaterial);
		m_DistortPass = null;
		m_TunnelPass = null;
		m_CopyColorPass = null;
		m_CopyColorTexHandle?.Release();
		m_TunnelTexHandle?.Release();
	}
}
