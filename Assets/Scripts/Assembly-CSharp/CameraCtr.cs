using Cinemachine;
using UnityEngine;
using UnityEngine.Rendering;

public class CameraCtr : MonoBehaviour
{
	internal delegate void CollectMotion(Camera camera, ref Vector3 localOffset, ref Vector3 localAngles);

	public Transform mousePos;

	[SerializeField]
	private Camera mMainCamera;

	[SerializeField]
	private CinemachineVirtualCamera mVirtualCamera;

	private Vector3 renderBasePosition;

	private Quaternion renderBaseRotation;

	private bool renderMotionApplied;

	private float renderBaseFov;

	private bool savedMainView;

	private Vector3 collapsePosition;

	private Quaternion collapseRotation;

	private float collapseFov;

	public Camera MainCamera => mMainCamera;

	public CinemachineVirtualCamera VirtualCamera => mVirtualCamera;

	internal static event CollectMotion CollectRenderMotion;

	private void OnEnable()
	{
		RenderPipelineManager.beginCameraRendering += BeginRender;
		RenderPipelineManager.endCameraRendering += EndRender;
	}

	private void OnDisable()
	{
		RenderPipelineManager.beginCameraRendering -= BeginRender;
		RenderPipelineManager.endCameraRendering -= EndRender;
		RestoreRenderPose();
	}

	private void BeginRender(ScriptableRenderContext context, Camera camera)
	{
		if (camera != mMainCamera || renderMotionApplied)
		{
			return;
		}
		if (savedMainView)
		{
			CampusDeliveryFeedback activeDelivery = UIScreenFader.ActiveDelivery;
			if ((object)activeDelivery != null && activeDelivery.Closing)
			{
				Transform transform = camera.transform;
				renderBasePosition = transform.position;
				renderBaseRotation = transform.rotation;
				renderBaseFov = camera.fieldOfView;
				renderMotionApplied = true;
				camera.transform.SetPositionAndRotation(collapsePosition, collapseRotation);
				camera.fieldOfView = collapseFov;
				return;
			}
		}
		Transform transform2 = camera.transform;
		collapsePosition = transform2.position;
		collapseRotation = transform2.rotation;
		collapseFov = camera.fieldOfView;
		savedMainView = true;
		if (SettingManager.CameraMotionEnabled)
		{
			Vector3 localOffset = Vector3.zero;
			Vector3 localAngles = Vector3.zero;
			CollectRenderMotion?.Invoke(camera, ref localOffset, ref localAngles);
			if (!(localOffset == Vector3.zero) || !(localAngles == Vector3.zero))
			{
				renderBaseFov = camera.fieldOfView;
				renderBasePosition = transform2.position;
				renderBaseRotation = transform2.rotation;
				transform2.SetPositionAndRotation(renderBasePosition + renderBaseRotation * localOffset, renderBaseRotation * Quaternion.Euler(localAngles));
				renderMotionApplied = true;
			}
		}
	}

	private void EndRender(ScriptableRenderContext context, Camera camera)
	{
		if (camera == mMainCamera)
		{
			RestoreRenderPose();
		}
	}

	private void RestoreRenderPose()
	{
		if (renderMotionApplied && mMainCamera != null)
		{
			mMainCamera.transform.SetPositionAndRotation(renderBasePosition, renderBaseRotation);
			mMainCamera.fieldOfView = renderBaseFov;
		}
		renderMotionApplied = false;
	}

	private void Start()
	{
		Init();
	}

	private void Init()
	{
		SingletonT<SettingManager>.Instance.ApplyCameraAntiAliasing(mMainCamera);
		if (mVirtualCamera != null && !mVirtualCamera.TryGetComponent<SwayDanceCameraEffect>(out var _))
		{
			mVirtualCamera.gameObject.AddComponent<SwayDanceCameraEffect>();
		}
		if (mVirtualCamera != null && !mVirtualCamera.TryGetComponent<RadioExerciseCameraEffect>(out var _))
		{
			mVirtualCamera.gameObject.AddComponent<RadioExerciseCameraEffect>();
		}
		SetTarget();
	}

	private void SetTarget()
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (localPlayer == null)
		{
			DebugUtil.LogE("[CameraCtr][SetTarget]localPlayer is nil");
			return;
		}
		CharacterObject characterObject = localPlayer.model as CharacterObject;
		if (characterObject == null || characterObject.TargetObj == null)
		{
			DebugUtil.LogE("[CameraCtr][SetTarget]playerModel is nil");
			return;
		}
		mVirtualCamera.Follow = characterObject.TargetObj.transform;
		localPlayer.GetComponent<CameraComponent>()?.ReBindCamera(MainCamera, VirtualCamera);
	}
}
