using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

[ExecuteAlways]
public class PlanarReflection : MonoBehaviour
{
	public LayerMask reflectionMask = -1;

	public float clipPlaneOffset = 0.07f;

	[Range(0.1f, 1f)]
	public float renderScale = 0.5f;

	private Camera _reflectionCamera;

	private RenderTexture _reflectionRT;

	private Renderer _renderer;

	private MaterialPropertyBlock _propBlock;

	private static readonly int ReflectionTexID = Shader.PropertyToID("_ReflectionTex");

	private void OnEnable()
	{
		_renderer = GetComponentInChildren<Renderer>();
		_propBlock = new MaterialPropertyBlock();
		RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
	}

	private void OnDisable()
	{
		RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
		Cleanup();
	}

	private void Cleanup()
	{
		if ((bool)_reflectionRT)
		{
			RenderTexture.ReleaseTemporary(_reflectionRT);
			_reflectionRT = null;
		}
		if ((bool)_reflectionCamera)
		{
			Object.DestroyImmediate(_reflectionCamera.gameObject);
			_reflectionCamera = null;
		}
	}

	private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
	{
		if ((!(_reflectionCamera != null) || !(camera == _reflectionCamera)) && camera.cameraType != CameraType.Reflection && camera.cameraType != CameraType.Preview && (bool)_renderer && _renderer.isVisible)
		{
			Vector3 position = base.transform.position;
			Vector3 forward = base.transform.forward;
			Vector3 rhs = camera.transform.position - position;
			if (!(Vector3.Dot(forward, rhs) <= camera.nearClipPlane + 0.02f))
			{
				CreateResources(camera);
				UpdateReflectionCamera(camera, position, forward);
				UniversalRenderPipeline.RenderSingleCamera(context, _reflectionCamera);
				_renderer.GetPropertyBlock(_propBlock);
				_propBlock.SetTexture(ReflectionTexID, _reflectionRT);
				_renderer.SetPropertyBlock(_propBlock);
			}
		}
	}

	private void CreateResources(Camera srcCam)
	{
		int num = Mathf.Max((int)((float)srcCam.pixelWidth * renderScale), 64);
		int num2 = Mathf.Max((int)((float)srcCam.pixelHeight * renderScale), 64);
		if (!_reflectionRT || _reflectionRT.width != num || _reflectionRT.height != num2)
		{
			if ((bool)_reflectionRT)
			{
				RenderTexture.ReleaseTemporary(_reflectionRT);
			}
			_reflectionRT = RenderTexture.GetTemporary(num, num2, 16, RenderTextureFormat.ARGB32);
		}
		if (!_reflectionCamera)
		{
			GameObject gameObject = new GameObject("PlanarReflectionCam_" + GetInstanceID(), typeof(Camera), typeof(UniversalAdditionalCameraData));
			gameObject.hideFlags = HideFlags.HideAndDontSave;
			_reflectionCamera = gameObject.GetComponent<Camera>();
			_reflectionCamera.enabled = false;
		}
	}

	private void UpdateReflectionCamera(Camera srcCam, Vector3 pos, Vector3 normal)
	{
		_reflectionCamera.CopyFrom(srcCam);
		UniversalAdditionalCameraData component = _reflectionCamera.GetComponent<UniversalAdditionalCameraData>();
		if (component != null)
		{
			component.SetRenderer(1);
			component.renderShadows = false;
			component.requiresDepthOption = CameraOverrideOption.Off;
			component.requiresColorOption = CameraOverrideOption.Off;
			component.renderPostProcessing = false;
			component.dithering = false;
		}
		_reflectionCamera.cullingMask = reflectionMask;
		_reflectionCamera.targetTexture = _reflectionRT;
		float w = 0f - Vector3.Dot(normal, pos) - clipPlaneOffset;
		Vector4 plane = new Vector4(normal.x, normal.y, normal.z, w);
		Matrix4x4 matrix = Matrix4x4.zero;
		CalculateReflectionMatrix(ref matrix, plane);
		_reflectionCamera.worldToCameraMatrix = srcCam.worldToCameraMatrix * matrix;
		_reflectionCamera.ResetProjectionMatrix();
		Vector4 clipPlane = CameraSpacePlane(_reflectionCamera, pos, normal, 1f);
		Matrix4x4 projectionMatrix = srcCam.CalculateObliqueMatrix(clipPlane);
		if (!float.IsNaN(projectionMatrix.m00) && !float.IsInfinity(projectionMatrix.m00))
		{
			_reflectionCamera.projectionMatrix = projectionMatrix;
		}
	}

	private static void CalculateReflectionMatrix(ref Matrix4x4 matrix, Vector4 plane)
	{
		matrix.m00 = 1f - 2f * plane[0] * plane[0];
		matrix.m01 = -2f * plane[0] * plane[1];
		matrix.m02 = -2f * plane[0] * plane[2];
		matrix.m03 = -2f * plane[3] * plane[0];
		matrix.m10 = -2f * plane[1] * plane[0];
		matrix.m11 = 1f - 2f * plane[1] * plane[1];
		matrix.m12 = -2f * plane[1] * plane[2];
		matrix.m13 = -2f * plane[3] * plane[1];
		matrix.m20 = -2f * plane[2] * plane[0];
		matrix.m21 = -2f * plane[2] * plane[1];
		matrix.m22 = 1f - 2f * plane[2] * plane[2];
		matrix.m23 = -2f * plane[3] * plane[2];
		matrix.m30 = 0f;
		matrix.m31 = 0f;
		matrix.m32 = 0f;
		matrix.m33 = 1f;
	}

	private Vector4 CameraSpacePlane(Camera cam, Vector3 pos, Vector3 normal, float sideSign)
	{
		Vector3 point = pos + normal * clipPlaneOffset;
		Matrix4x4 worldToCameraMatrix = cam.worldToCameraMatrix;
		Vector3 lhs = worldToCameraMatrix.MultiplyPoint(point);
		Vector3 rhs = worldToCameraMatrix.MultiplyVector(normal).normalized * sideSign;
		return new Vector4(rhs.x, rhs.y, rhs.z, 0f - Vector3.Dot(lhs, rhs));
	}
}
