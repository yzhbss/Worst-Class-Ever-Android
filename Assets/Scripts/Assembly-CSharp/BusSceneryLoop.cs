using System;
using System.Collections.Generic;
using FMOD;
using FMOD.Studio;
using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class BusSceneryLoop : MonoBehaviour
{
	[Tooltip("按顺序拖入道路段。它们必须是本物体的直接子物体。")]
	public Transform[] segments;

	[Min(0.1f)]
	[Tooltip("每段道路沿本物体 Z 轴的长度。运行前设置。")]
	public float segmentLength = 100f;

	[Min(0f)]
	[Tooltip("模拟车速，单位/秒。设为 0 停车。")]
	public float speed = 10f;

	[Tooltip("模块中心退到这个局部 Z 坐标时回到前方。运行前设置。")]
	public float rearBoundary = -200f;

	[SerializeField]
	[Tooltip("路段实际中心相对于路段根节点的局部 Z 偏移。")]
	private float segmentCenterOffset;

	[Min(0.1f)]
	[Tooltip("前后两端的渐隐过渡长度，使用 OutsideLoop 的局部单位。")]
	public float fadeDistance = 60f;

	[Min(0f)]
	[Tooltip("模块中心到最远景物边缘的 Z 距离。100长的居中路段至少填50；景物超出路段则加大。")]
	public float boundaryPadding = 50f;

	[SerializeField]
	[Tooltip("等校车关卡加载完成并正式上课后再发车。")]
	private bool waitForBusClass;

	[SerializeField]
	[Tooltip("仅停车时启用的站台组。行车碰撞和道路循环控制器放在组外。")]
	private GameObject parkedStation;

	[SerializeField]
	[Tooltip("仅停车时启用的电梯和标识。电梯组放在楼层 HideRoot 外。")]
	private GameObject parkedElevator;

	[FormerlySerializedAs("platformCorridor")]
	[SerializeField]
	[Tooltip("发车后随道路向后移动一次的站台布景。配置为 OutsideLoop 的直接子级。")]
	private Transform departureScenery;

	[FormerlySerializedAs("corridorHideDistance")]
	[SerializeField]
	[Min(0f)]
	[Tooltip("站台布景向后移动多远后隐藏，使用 OutsideLoop 的局部单位。")]
	private float departureHideDistance = 110f;

	[FormerlySerializedAs("corridorColliders")]
	[SerializeField]
	[Tooltip("随站台布景移动、仅停车时启用的碰撞体。")]
	private Collider[] departureColliders = Array.Empty<Collider>();

	private static readonly int WorldToLoopId = Shader.PropertyToID("_BusLoopWorldToLocal");

	private static readonly int RangeId = Shader.PropertyToID("_BusLoopRange");

	private static readonly int EnabledId = Shader.PropertyToID("_BusLoopFadeEnabled");

	private bool fadePublished;

	private Matrix4x4 publishedFadeMatrix;

	private float publishedPadding;

	private float publishedDistance;

	private double distance;

	private double startOffset;

	private float length;

	private float rear;

	private float placementRear;

	private Transform[] parts;

	private Vector3[] parkedLocalPositions;

	private bool[] parkedSegmentActive;

	private bool driving;

	private BusBoardingArea boardingArea;

	private EventInstance outsideAmbience;

	private bool wasOutsideMusicTriggers;

	private bool visibilityDirty = true;

	private Vector3 departureParkedPosition;

	private readonly List<Collider> disabledDepartureColliders = new List<Collider>();

	private void Awake()
	{
		if (departureScenery != null)
		{
			departureParkedPosition = departureScenery.localPosition;
		}
	}

	private void Start()
	{
		if (segments == null || segments.Length < 2 || segmentLength <= 0f)
		{
			UnityEngine.Debug.LogError("请配置至少两段道路，并设置大于零的段长。", this);
			base.enabled = false;
			return;
		}
		HashSet<Transform> hashSet = new HashSet<Transform>();
		parkedLocalPositions = new Vector3[segments.Length];
		parkedSegmentActive = new bool[segments.Length];
		for (int i = 0; i < segments.Length; i++)
		{
			Transform transform = segments[i];
			if (transform == null || transform.parent != base.transform || !hashSet.Add(transform))
			{
				UnityEngine.Debug.LogError("道路段不能重复或为空，且必须放在控制器的直接子级。", this);
				base.enabled = false;
				return;
			}
			parkedLocalPositions[i] = transform.localPosition;
			parkedSegmentActive[i] = transform.gameObject.activeSelf;
		}
		parts = (Transform[])segments.Clone();
		length = segmentLength;
		rear = rearBoundary;
		placementRear = rear - segmentCenterOffset;
		if (waitForBusClass)
		{
			double num = (double)length * (double)parts.Length;
			startOffset = (((double)parkedLocalPositions[0].z - (double)placementRear) % num + num) % num;
		}
		UpdateFadeGlobals();
	}

	private void Update()
	{
		SetDriving(ShouldDrive());
		if (waitForBusClass)
		{
			UpdateOutsideAmbience();
		}
		if (driving)
		{
			distance += (double)Mathf.Max(0f, speed) * (double)Time.deltaTime;
			PlaceSegments();
			MoveDepartureScenery();
			UpdateFadeGlobals();
		}
	}

	private void RestoreParkedSegments(bool loopActive)
	{
		for (int i = 0; i < parts.Length; i++)
		{
			Transform transform = parts[i];
			if (!(transform == null))
			{
				transform.localPosition = parkedLocalPositions[i];
				if (loopActive && transform.gameObject.activeSelf != parkedSegmentActive[i])
				{
					transform.gameObject.SetActive(parkedSegmentActive[i]);
				}
			}
		}
	}

	private bool ShouldDrive()
	{
		if (!waitForBusClass)
		{
			return true;
		}
		if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
		{
			return false;
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (instance.curState != EClassroomState.Classing)
		{
			return false;
		}
		TableSettingComponent currentSetting = instance.currentSetting;
		if (currentSetting != null && currentSetting.loadFinished)
		{
			return currentSetting.owner?.UnitTable?.SubType == instance.GetTableSetSubtype(11);
		}
		return false;
	}

	private void UpdateOutsideAmbience()
	{
		if (!driving || speed <= 0f)
		{
			StopOutsideAmbience();
			boardingArea = null;
			return;
		}
		if (boardingArea == null)
		{
			boardingArea = MonoSingletonT<ClassroomManager>.Instance.currentSetting.owner.model?.GetComponentInChildren<BusBoardingArea>();
		}
		Unit unit = (MonoSingletonT<UnitManager>.IsSingletonActive() ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		if (boardingArea == null || unit?.transform == null)
		{
			StopOutsideAmbience();
			return;
		}
		bool flag = boardingArea.IsListenerOutside(unit);
		float value = (flag ? 1f : 0f);
		EventInstance eventInstance;
		if (outsideAmbience.isValid())
		{
			if (flag != wasOutsideMusicTriggers)
			{
				outsideAmbience.setParameterByName("BusRoofBlend", value);
				wasOutsideMusicTriggers = flag;
			}
		}
		else if (MonoSingletonT<AudioManager>.IsSingletonActive() && MonoSingletonT<AudioManager>.Instance.TryCreateEventInstance(AudioEvents.abient_busOutside, out eventInstance))
		{
			eventInstance.setParameterByName("BusRoofBlend", value, ignoreseekspeed: true);
			if (eventInstance.start() != RESULT.OK)
			{
				eventInstance.release();
				return;
			}
			outsideAmbience = eventInstance;
			wasOutsideMusicTriggers = flag;
		}
	}

	private void StopOutsideAmbience()
	{
		if (outsideAmbience.isValid())
		{
			outsideAmbience.stop(STOP_MODE.ALLOWFADEOUT);
			outsideAmbience.release();
			outsideAmbience.clearHandle();
		}
	}

	private void SetDriving(bool value)
	{
		if (driving != value || visibilityDirty)
		{
			driving = value;
			bool activeInHierarchy = base.gameObject.activeInHierarchy;
			if (waitForBusClass && parts != null)
			{
				distance = 0.0;
				RestoreParkedSegments(activeInHierarchy);
			}
			SetParkedGroupActive(parkedStation, !driving);
			SetParkedGroupActive(parkedElevator, !driving);
			ResetDepartureScenery(driving);
			visibilityDirty = !activeInHierarchy;
		}
	}

	private void ResetDepartureScenery(bool depart)
	{
		if (departureScenery == null)
		{
			return;
		}
		departureScenery.localPosition = departureParkedPosition;
		if (depart)
		{
			Collider[] array = departureColliders;
			foreach (Collider collider in array)
			{
				if (!(collider == null) && collider.enabled)
				{
					collider.enabled = false;
					disabledDepartureColliders.Add(collider);
				}
			}
		}
		else
		{
			foreach (Collider disabledDepartureCollider in disabledDepartureColliders)
			{
				if (disabledDepartureCollider != null)
				{
					disabledDepartureCollider.enabled = true;
				}
			}
			disabledDepartureColliders.Clear();
		}
		SetParkedGroupActive(departureScenery.gameObject, active: true);
	}

	private void MoveDepartureScenery()
	{
		if (!(departureScenery == null) && departureScenery.gameObject.activeSelf)
		{
			if (distance >= (double)departureHideDistance)
			{
				SetParkedGroupActive(departureScenery.gameObject, active: false);
			}
			else
			{
				departureScenery.localPosition = departureParkedPosition + Vector3.back * (float)distance;
			}
		}
	}

	private static void SetParkedGroupActive(GameObject group, bool active)
	{
		if (!(group == null) && group.activeSelf != active)
		{
			Transform parent = group.transform.parent;
			if (parent == null || parent.gameObject.activeInHierarchy)
			{
				group.SetActive(active);
			}
		}
	}

	private void UpdateFadeGlobals()
	{
		Matrix4x4 worldToLocalMatrix = base.transform.worldToLocalMatrix;
		if (!fadePublished || publishedPadding != boundaryPadding || publishedDistance != fadeDistance || !publishedFadeMatrix.Equals(worldToLocalMatrix))
		{
			publishedFadeMatrix = worldToLocalMatrix;
			publishedPadding = boundaryPadding;
			publishedDistance = fadeDistance;
			fadePublished = true;
			float num = length * (float)parts.Length;
			float num2 = Mathf.Max(0f, boundaryPadding);
			float a = Mathf.Max(0.1f, fadeDistance);
			a = Mathf.Min(a, Mathf.Max(0.1f, (num - 2f * num2) * 0.45f));
			Shader.SetGlobalMatrix(WorldToLoopId, worldToLocalMatrix);
			Shader.SetGlobalVector(RangeId, new Vector4(rear + num2, rear + num - num2, a, 0f));
			Shader.SetGlobalFloat(EnabledId, 1f);
		}
	}

	private void OnDisable()
	{
		StopOutsideAmbience();
		boardingArea = null;
		visibilityDirty = true;
		SetDriving(value: false);
		fadePublished = false;
		Shader.SetGlobalFloat(EnabledId, 0f);
	}

	private void OnEnable()
	{
		if (parts != null)
		{
			UpdateFadeGlobals();
		}
	}

	private void PlaceSegments()
	{
		double num = (double)length * (double)parts.Length;
		double num2 = distance % num;
		for (int i = 0; i < parts.Length; i++)
		{
			Transform transform = parts[i];
			if (!(transform == null))
			{
				double num3 = (startOffset + (double)i * (double)length) % num;
				Vector3 localPosition = transform.localPosition;
				localPosition.z = placementRear + (float)((num3 - num2 + num) % num);
				transform.localPosition = localPosition;
				if (waitForBusClass && !transform.gameObject.activeSelf && distance > num3)
				{
					transform.gameObject.SetActive(value: true);
				}
			}
		}
	}
}
