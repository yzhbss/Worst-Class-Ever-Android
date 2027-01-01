using System;
using UnityEngine;
using UnityEngine.AI;

[DisallowMultipleComponent]
public sealed class CampusRetractableGateConfig : MonoBehaviour
{
	[Serializable]
	private struct SwitchMeshes
	{
		public Mesh whenOpen;

		public Mesh whenClosed;
	}

	[Header("门体")]
	[SerializeField]
	private SkinnedMeshRenderer gateMesh;

	[SerializeField]
	private BoxCollider blocker;

	[SerializeField]
	private NavMeshObstacle navObstacle;

	[SerializeField]
	[Min(0.01f)]
	private float headTravel = 4.5f;

	[SerializeField]
	[Min(0.05f)]
	private float speed = 0.85f;

	[SerializeField]
	private SkinnedMeshRenderer replacementGateMesh;

	[SerializeField]
	[Min(0f)]
	[Tooltip("新版门体沿模型本地 X 轴收缩的距离。0 表示使用原门体。")]
	private float replacementTravel;

	[Header("开关")]
	[SerializeField]
	private BoxCollider switchCollider;

	[SerializeField]
	[Tooltip("场景中的开关外观。运行时挂到原交互碰撞体上，沿用门的交互与选中描边。")]
	private Transform switchVisual;

	[SerializeField]
	private Renderer[] switchIndicators;

	[SerializeField]
	private Material openIndicator;

	[SerializeField]
	private Material closeIndicator;

	[SerializeField]
	[Tooltip("开关两侧的文字网格。开门时显示关门操作，关门时显示开门操作。")]
	private SwitchMeshes[] switchMeshes;

	[Header("学生寻路")]
	[SerializeField]
	private Vector3 npcStreetApproach;

	[SerializeField]
	private Vector3 npcCampusApproach;

	private Vector3 closedBlockerCenter;

	private Vector3 closedBlockerSize;

	private SkinnedMeshRenderer motionMesh;

	private float motionTravel;

	private int retractShape;

	private int characterMask;

	internal BoxCollider SwitchCollider => switchCollider;

	internal Vector3 MovingHeadPosition => blocker.transform.TransformPoint(blocker.center + Vector3.forward * (blocker.size.z * 0.5f));

	internal Vector3 OpenPassageWidth => blocker.transform.TransformVector(Vector3.forward * motionTravel);

	internal float TravelDuration
	{
		get
		{
			InitializeMotion();
			return motionTravel * blocker.transform.TransformVector(Vector3.forward).magnitude / speed;
		}
	}

	internal Vector3 NpcApproach(bool inside)
	{
		return base.transform.TransformPoint(inside ? npcCampusApproach : npcStreetApproach);
	}

	private void Awake()
	{
		InitializeMotion();
	}

	private void InitializeMotion()
	{
		if (!(motionMesh != null))
		{
			if (switchVisual != null)
			{
				switchVisual.SetParent(switchCollider.transform, worldPositionStays: true);
			}
			motionMesh = gateMesh;
			motionTravel = headTravel;
			closedBlockerCenter = blocker.center;
			closedBlockerSize = blocker.size;
			if (replacementTravel > 0f && replacementGateMesh != null && replacementGateMesh.sharedMesh != null && replacementGateMesh.sharedMesh.GetBlendShapeIndex("Retract") >= 0)
			{
				motionMesh = replacementGateMesh;
				Bounds bounds = ReplacementBounds();
				closedBlockerCenter = bounds.center;
				closedBlockerSize = bounds.size + new Vector3(0.02f, 0f, 0.02f);
				motionTravel = Mathf.Abs(blocker.transform.InverseTransformVector(motionMesh.transform.TransformVector(Vector3.right * replacementTravel)).z);
				gateMesh.enabled = false;
			}
			retractShape = motionMesh.sharedMesh.GetBlendShapeIndex("Retract");
			characterMask = LayerMask.GetMask("Player", "PlayerSelf", "IgnoreChairCollision", "HitBox", "HitBox_Self");
		}
	}

	private Bounds ReplacementBounds()
	{
		Bounds bounds = motionMesh.sharedMesh.bounds;
		Matrix4x4 matrix4x = blocker.transform.worldToLocalMatrix * motionMesh.transform.localToWorldMatrix;
		Bounds result = new Bounds(matrix4x.MultiplyPoint3x4(bounds.center), Vector3.zero);
		for (int i = 0; i < 8; i++)
		{
			Vector3 b = new Vector3(((i & 1) == 0) ? (-1f) : 1f, ((i & 2) == 0) ? (-1f) : 1f, ((i & 4) == 0) ? (-1f) : 1f);
			result.Encapsulate(matrix4x.MultiplyPoint3x4(bounds.center + Vector3.Scale(bounds.extents, b)));
		}
		return result;
	}

	internal void SetOpening(float progress)
	{
		SetPhysicalOpening(progress);
		SetNavigationOpening(progress);
	}

	internal void SetPhysicalOpening(float progress)
	{
		InitializeMotion();
		motionMesh.SetBlendShapeWeight(retractShape, progress * 100f);
		Bounds bounds = OpeningBounds(progress);
		blocker.center = bounds.center;
		blocker.size = bounds.size;
	}

	private Bounds OpeningBounds(float progress)
	{
		Vector3 vector = Vector3.forward * (motionTravel * progress);
		return new Bounds(closedBlockerCenter - vector * 0.5f, closedBlockerSize - vector);
	}

	internal void SetNavigationOpening(float progress)
	{
		Bounds bounds = OpeningBounds(progress);
		navObstacle.transform.position = blocker.transform.TransformPoint(bounds.center);
		navObstacle.size = bounds.size;
		navObstacle.enabled = motionMesh != gateMesh || progress < 1f;
	}

	internal bool IsClosingPathOccupied(float current, float next)
	{
		float num = (current - next) * motionTravel;
		if (num <= 0f)
		{
			return false;
		}
		float num2 = closedBlockerCenter.z + closedBlockerSize.z * 0.5f - current * motionTravel;
		Vector3 position = closedBlockerCenter;
		position.z = num2 + num * 0.5f;
		Vector3 a = closedBlockerSize * 0.5f;
		a.z = num * 0.5f + 0.12f;
		return Physics.CheckBox(blocker.transform.TransformPoint(position), Vector3.Scale(a, blocker.transform.lossyScale), blocker.transform.rotation, characterMask, QueryTriggerInteraction.Collide);
	}

	internal void SetSwitch(bool opening)
	{
		Material sharedMaterial = (opening ? openIndicator : closeIndicator);
		Renderer[] array = switchIndicators;
		foreach (Renderer renderer in array)
		{
			if (!renderer)
			{
				continue;
			}
			renderer.sharedMaterial = sharedMaterial;
			if (this.switchMeshes == null || !renderer.TryGetComponent<MeshFilter>(out var component))
			{
				continue;
			}
			SwitchMeshes[] array2 = this.switchMeshes;
			for (int j = 0; j < array2.Length; j++)
			{
				SwitchMeshes switchMeshes = array2[j];
				if ((bool)switchMeshes.whenOpen && (bool)switchMeshes.whenClosed && (!(component.sharedMesh != switchMeshes.whenOpen) || !(component.sharedMesh != switchMeshes.whenClosed)))
				{
					component.sharedMesh = (opening ? switchMeshes.whenOpen : switchMeshes.whenClosed);
					break;
				}
			}
		}
	}
}
