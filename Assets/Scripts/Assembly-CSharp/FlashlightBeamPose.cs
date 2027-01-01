using UnityEngine;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
[RequireComponent(typeof(Light))]
[DefaultExecutionOrder(10000)]
public sealed class FlashlightBeamPose : MonoBehaviour
{
	[Tooltip("Local beam offset in camera-space metres, independent of FBX bone scale.")]
	[SerializeField]
	private Vector3 localViewOffset = new Vector3(0f, -0.03f, 0.18f);

	[Tooltip("Visible bulb/glare offset. World illumination uses the view anchor on all clients.")]
	[SerializeField]
	[Min(0f)]
	private float muzzleForwardOffset = 0.03f;

	[SerializeField]
	[Min(0.01f)]
	private float wallClearance = 0.035f;

	[Tooltip("Seconds used to return the light after an obstruction clears. Does not delay camera rotation.")]
	[SerializeField]
	[Min(0f)]
	private float wallReleaseTime = 0.1f;

	private Transform _view;

	private Transform _remoteViewOrigin;

	private FlashlightGlareSource _glareSource;

	private Transform _muzzle;

	private Transform _holderRoot;

	private Transform _itemRoot;

	private CameraComponent _localView;

	private Vector3 _originalPosition;

	private Quaternion _originalRotation;

	private bool _hasOriginalPose;

	private bool _hasClearanceDistance;

	private float _clearanceDistance;

	private int _clearanceUpdateFrame = -1;

	private readonly RaycastHit[] _hits = new RaycastHit[32];

	public void Bind(Transform view, Transform muzzle, Transform holderRoot, Transform itemRoot, CameraComponent localView, Transform remoteViewOrigin = null)
	{
		if (!_hasOriginalPose)
		{
			_originalPosition = base.transform.localPosition;
			_originalRotation = base.transform.localRotation;
			_hasOriginalPose = true;
		}
		_hasClearanceDistance = false;
		_clearanceUpdateFrame = -1;
		_view = view;
		_muzzle = muzzle;
		_holderRoot = holderRoot;
		_itemRoot = itemRoot;
		_localView = localView;
		_remoteViewOrigin = remoteViewOrigin;
		_glareSource = GetComponent<FlashlightGlareSource>();
		_glareSource?.BindOwner(holderRoot, itemRoot, muzzle, muzzleForwardOffset);
		UpdatePose();
	}

	public void ClearBinding()
	{
		RestorePose();
		_view = null;
		_muzzle = null;
		_holderRoot = null;
		_itemRoot = null;
		_localView = null;
		_remoteViewOrigin = null;
		_glareSource?.ClearOwner();
		_glareSource = null;
	}

	private void OnEnable()
	{
		RenderPipelineManager.beginCameraRendering += OnBeginCameraRendering;
	}

	private void OnDisable()
	{
		RenderPipelineManager.beginCameraRendering -= OnBeginCameraRendering;
		RestorePose();
	}

	private void LateUpdate()
	{
		UpdatePose();
	}

	private void OnBeginCameraRendering(ScriptableRenderContext context, Camera camera)
	{
		Camera camera2 = ((_localView != null && !_localView.isSpectatorView) ? _localView.MainCamera : null);
		if (camera == camera2 || (camera2 == null && camera.cameraType == CameraType.Game))
		{
			UpdatePose();
		}
	}

	private void UpdatePose()
	{
		if (!(_view == null) && _hasOriginalPose)
		{
			Camera camera = ((_localView != null && !_localView.isSpectatorView) ? _localView.MainCamera : null);
			Quaternion quaternion = ((camera != null) ? camera.transform.rotation : _view.rotation);
			Vector3 vector = ((camera != null) ? camera.transform.position : ((_remoteViewOrigin != null) ? _remoteViewOrigin.position : _view.position));
			Vector3 desiredPosition = vector + quaternion * localViewOffset;
			base.transform.SetPositionAndRotation(KeepBeforeWall(vector, desiredPosition), quaternion);
		}
	}

	private Vector3 KeepBeforeWall(Vector3 origin, Vector3 desiredPosition)
	{
		Vector3 vector = desiredPosition - origin;
		float magnitude = vector.magnitude;
		if (magnitude < 0.0001f)
		{
			return desiredPosition;
		}
		Vector3 vector2 = vector / magnitude;
		float num = magnitude;
		int num2 = Physics.SphereCastNonAlloc(origin, wallClearance, vector2, _hits, magnitude, -5, QueryTriggerInteraction.Ignore);
		for (int i = 0; i < num2; i++)
		{
			RaycastHit raycastHit = _hits[i];
			if (!(raycastHit.transform == null) && !IsSelf(raycastHit.transform))
			{
				num = Mathf.Min(num, Mathf.Max(0f, raycastHit.distance - wallClearance));
			}
		}
		if (!_hasClearanceDistance)
		{
			_clearanceDistance = num;
			_hasClearanceDistance = true;
		}
		else
		{
			float deltaTime = ((_clearanceUpdateFrame == Time.frameCount) ? 0f : Time.unscaledDeltaTime);
			_clearanceDistance = AdvanceClearanceDistance(_clearanceDistance, num, deltaTime, wallReleaseTime);
		}
		_clearanceUpdateFrame = Time.frameCount;
		return origin + vector2 * _clearanceDistance;
	}

	private static float AdvanceClearanceDistance(float previous, float safeDistance, float deltaTime, float releaseTime)
	{
		if (safeDistance <= previous || releaseTime <= 0.0001f)
		{
			return safeDistance;
		}
		float t = 1f - Mathf.Exp((0f - Mathf.Max(0f, deltaTime)) / releaseTime);
		return Mathf.Lerp(previous, safeDistance, t);
	}

	private bool IsSelf(Transform other)
	{
		if (!(_holderRoot != null) || !other.IsChildOf(_holderRoot))
		{
			if (_itemRoot != null)
			{
				return other.IsChildOf(_itemRoot);
			}
			return false;
		}
		return true;
	}

	private void RestorePose()
	{
		_hasClearanceDistance = false;
		_clearanceUpdateFrame = -1;
		if (_hasOriginalPose)
		{
			base.transform.SetLocalPositionAndRotation(_originalPosition, _originalRotation);
		}
	}
}
