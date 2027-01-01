using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.Rendering.Universal.Internal;

public class DepthBlitFeature : ScriptableRendererFeature
{
	public RenderPassEvent evt_Depth = RenderPassEvent.AfterRenderingOpaques;

	public RenderPassEvent evt_Edge = RenderPassEvent.AfterRenderingOpaques;

	public UniversalRendererData rendererDataAsset;

	public Shader copyDepthShader;

	private Material m_CopyDepthMaterial;

	public Material m_DepthEdgeMaterial;

	private RTHandle m_DepthRTHandle;

	private const string k_DepthRTName = "_MyDepthTexture";

	private CopyDepthPass m_CopyDepthPass;

	private DepthOnlyPass m_DepthOnlyPass;

	private DepthBlitEdgePass m_DepthEdgePass;

	private bool CanCopyDepth(ref CameraData cameraData)
	{
		bool num = cameraData.cameraTargetDescriptor.msaaSamples > 1;
		bool flag = SystemInfo.copyTextureSupport != CopyTextureSupport.None;
		bool flag2 = RenderingUtils.SupportsRenderTextureFormat(RenderTextureFormat.Depth);
		bool flag3 = !num && (flag2 | flag);
		bool flag4 = num && SystemInfo.supportsMultisampledTextures != 0;
		if (IsGLESDevice() & flag4)
		{
			return false;
		}
		return flag3 | flag4;
	}

	private bool IsGLESDevice()
	{
		if (SystemInfo.graphicsDeviceType != GraphicsDeviceType.OpenGLES3)
		{
			return SystemInfo.graphicsDeviceType == GraphicsDeviceType.OpenGLES2;
		}
		return true;
	}

	public override void AddRenderPasses(ScriptableRenderer renderer, ref RenderingData renderingData)
	{
		CameraData cameraData = renderingData.cameraData;
		if (renderingData.cameraData.cameraType != CameraType.Game)
		{
			return;
		}
		if (CanCopyDepth(ref cameraData))
		{
			if (m_CopyDepthMaterial == null)
			{
				m_CopyDepthMaterial = CoreUtils.CreateEngineMaterial(copyDepthShader);
			}
			if (m_CopyDepthPass == null)
			{
				m_CopyDepthPass = new CopyDepthPass(evt_Depth, m_CopyDepthMaterial);
			}
			renderer.EnqueuePass(m_CopyDepthPass);
		}
		else
		{
			if (m_DepthOnlyPass == null)
			{
				m_DepthOnlyPass = new DepthOnlyPass(evt_Depth, RenderQueueRange.opaque, rendererDataAsset.opaqueLayerMask);
			}
			renderer.EnqueuePass(m_DepthOnlyPass);
		}
		renderer.EnqueuePass(m_DepthEdgePass);
	}

	public override void SetupRenderPasses(ScriptableRenderer renderer, in RenderingData renderingData)
	{
		CameraData cameraData = renderingData.cameraData;
		if (renderingData.cameraData.cameraType == CameraType.Game)
		{
			RenderTextureDescriptor descriptor = renderingData.cameraData.cameraTargetDescriptor;
			descriptor.graphicsFormat = GraphicsFormat.None;
			descriptor.msaaSamples = 1;
			RenderingUtils.ReAllocateIfNeeded(ref m_DepthRTHandle, in descriptor, FilterMode.Bilinear, TextureWrapMode.Clamp, isShadowMap: false, 1, 0f, "_MyDepthTexture");
			if (CanCopyDepth(ref cameraData))
			{
				m_CopyDepthPass.Setup(renderer.cameraDepthTargetHandle, m_DepthRTHandle);
			}
			else
			{
				m_DepthOnlyPass.Setup(descriptor, m_DepthRTHandle);
			}
			m_DepthEdgePass.SetRTHandle(ref m_DepthRTHandle, renderer.cameraColorTargetHandle);
		}
	}

	public override void Create()
	{
		m_DepthEdgePass = new DepthBlitEdgePass(m_DepthEdgeMaterial, evt_Edge);
	}

	protected override void Dispose(bool disposing)
	{
		m_DepthRTHandle?.Release();
		CoreUtils.Destroy(m_CopyDepthMaterial);
		m_DepthEdgePass = null;
		m_CopyDepthPass = null;
		m_DepthOnlyPass = null;
	}
}
