using System;
using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
public class ConeCollisionVolume : MonoBehaviour
{
	[Header("锥体（世界空间）")]
	[Tooltip("锥顶在物体位置；轴向为 Forward，从锥顶指向锥内")]
	[SerializeField]
	private float mHeight = 5f;

	[Tooltip("圆锥全角（度），例如 60 表示左右各 30°")]
	[SerializeField]
	private float mFullAngle = 60f;

	[SerializeField]
	private Vector3 mLocalDirection = Vector3.forward;

	[Header("检测")]
	[SerializeField]
	private LayerMask mLayerMask = -1;

	[SerializeField]
	private QueryTriggerInteraction mQueryTriggers = QueryTriggerInteraction.Collide;

	[Header("可视化（编辑器内 3D 锥体网格）")]
	[SerializeField]
	private bool mShowMeshVisual = true;

	[SerializeField]
	private Color mFillColor = new Color(1f, 0.55f, 0.1f, 0.22f);

	[SerializeField]
	private int mMeshSegments = 24;

	private readonly Collider[] mOverlapBuffer = new Collider[32];

	private readonly HashSet<ulong> mInsideUnitUids = new HashSet<ulong>();

	private readonly HashSet<ulong> mSeenThisFrame = new HashSet<ulong>();

	private readonly List<ulong> mExitBuffer = new List<ulong>(16);

	private float mCheckTimer;

	private ConeCollisionMeshVisualizer mMeshVisualizer;

	public float Height
	{
		get
		{
			return mHeight;
		}
		set
		{
			mHeight = Mathf.Max(0f, value);
			SyncMeshVisual();
		}
	}

	public float FullAngle
	{
		get
		{
			return mFullAngle;
		}
		set
		{
			mFullAngle = Mathf.Clamp(value, 0f, 179f);
			SyncMeshVisual();
		}
	}

	public event Action<Unit> UnitEntered;

	public event Action<Unit> UnitStay;

	public event Action<Unit> UnitExited;

	private void OnEnable()
	{
		mInsideUnitUids.Clear();
		mSeenThisFrame.Clear();
		mExitBuffer.Clear();
		SyncMeshVisual();
	}

	private void OnDisable()
	{
		FlushAllExits();
	}

	private void OnDestroy()
	{
		FlushAllExits();
	}

	private void OnValidate()
	{
		SyncMeshVisual();
	}

	public void GetConeWorldPose(out Vector3 apex, out Vector3 axis)
	{
		apex = base.transform.position;
		axis = base.transform.TransformDirection(mLocalDirection);
	}

	public void FlushAllExits()
	{
		if (mInsideUnitUids.Count == 0)
		{
			return;
		}
		mExitBuffer.Clear();
		foreach (ulong mInsideUnitUid in mInsideUnitUids)
		{
			mExitBuffer.Add(mInsideUnitUid);
		}
		mInsideUnitUids.Clear();
		mSeenThisFrame.Clear();
		for (int i = 0; i < mExitBuffer.Count; i++)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mExitBuffer[i]);
			if (unitByUID != null)
			{
				UnitExited?.Invoke(unitByUID);
				OnUnitExitCone(unitByUID);
			}
		}
		mExitBuffer.Clear();
	}

	public void TickOverlap()
	{
		if (mHeight <= 0f || mFullAngle <= 0f)
		{
			return;
		}
		GetConeWorldPose(out var apex, out var axis);
		int num = ConeCollision3D.OverlapNonAlloc(apex, axis, mHeight, mFullAngle, mOverlapBuffer, mLayerMask, mQueryTriggers);
		mExitBuffer.Clear();
		foreach (ulong mInsideUnitUid in mInsideUnitUids)
		{
			mExitBuffer.Add(mInsideUnitUid);
		}
		mSeenThisFrame.Clear();
		for (int i = 0; i < num; i++)
		{
			Unit unit = ConeCollision3D.TryGetUnit(mOverlapBuffer[i]);
			if (unit != null)
			{
				mSeenThisFrame.Add(unit.UID);
				mExitBuffer.Remove(unit.UID);
				if (mInsideUnitUids.Add(unit.UID))
				{
					UnitEntered?.Invoke(unit);
					OnUnitEnterCone(unit);
				}
				else
				{
					UnitStay?.Invoke(unit);
					OnUnitStayCone(unit);
				}
			}
		}
		for (int j = 0; j < mExitBuffer.Count; j++)
		{
			ulong num2 = mExitBuffer[j];
			mInsideUnitUids.Remove(num2);
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num2);
			if (unitByUID != null)
			{
				UnitExited?.Invoke(unitByUID);
				OnUnitExitCone(unitByUID);
			}
		}
	}

	public bool ContainsPoint(Vector3 worldPoint)
	{
		GetConeWorldPose(out var apex, out var axis);
		return ConeCollision3D.ContainsPoint(worldPoint, apex, axis, mHeight, mFullAngle);
	}

	protected virtual void OnUnitEnterCone(Unit unit)
	{
	}

	protected virtual void OnUnitStayCone(Unit unit)
	{
	}

	protected virtual void OnUnitExitCone(Unit unit)
	{
	}

	private void SyncMeshVisual()
	{
		if (!mShowMeshVisual || !ConeCollision3D.IsEditorVisual)
		{
			if (mMeshVisualizer != null)
			{
				mMeshVisualizer.gameObject.SetActive(value: false);
			}
			return;
		}
		if (mMeshVisualizer == null)
		{
			Transform transform = base.transform.Find("ConeCollisionVisual");
			if (transform != null)
			{
				mMeshVisualizer = transform.GetComponent<ConeCollisionMeshVisualizer>();
			}
		}
		if (mMeshVisualizer == null)
		{
			GameObject gameObject = new GameObject("ConeCollisionVisual");
			gameObject.transform.SetParent(base.transform, worldPositionStays: false);
			gameObject.transform.localPosition = Vector3.zero;
			gameObject.transform.localRotation = Quaternion.identity;
			gameObject.transform.localScale = Vector3.one;
			mMeshVisualizer = gameObject.AddComponent<ConeCollisionMeshVisualizer>();
		}
		mMeshVisualizer.gameObject.SetActive(value: true);
		mMeshVisualizer.transform.localRotation = Quaternion.FromToRotation(Vector3.forward, mLocalDirection.normalized);
		mMeshVisualizer.Apply(mHeight, mFullAngle, mFillColor, mMeshSegments);
	}
}
