using UnityEngine;

[DisallowMultipleComponent]
public sealed class DroneConfig : MonoBehaviour
{
	[Header("模型引用")]
	[Tooltip("用于倾斜和显示的模型根节点，需为 Unit 根节点的直接子节点。")]
	public Transform modelRoot;

	public Collider hitCollider;

	public DroneRotorVisual rotorVisual;

	[Header("飞行与操控")]
	[Tooltip("航时、范围、速度和救援距离读取此遥控器的 Item 表配置。")]
	public int itemID = 6105;

	public DroneSettings settings = new DroneSettings();

	[Min(0.01f)]
	[Tooltip("飞行扫掠的保守半径；运行时至少覆盖受击碰撞体。")]
	public float collisionRadius = 0.245f;

	[Header("坠落表现")]
	public AudioClip impactSound;

	public int landingEffectID = 100003;

	internal bool IsValid
	{
		get
		{
			if (settings != null && hitCollider != null && hitCollider.transform.IsChildOf(base.transform) && modelRoot != null)
			{
				return modelRoot.parent == base.transform;
			}
			return false;
		}
	}

	internal float GetCollisionRadius()
	{
		Transform transform = hitCollider.transform;
		Vector3 lossyScale = transform.lossyScale;
		lossyScale = new Vector3(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
		Collider collider = hitCollider;
		Vector3 center;
		float num;
		if (!(collider is BoxCollider boxCollider))
		{
			if (!(collider is SphereCollider sphereCollider))
			{
				if (!(collider is CapsuleCollider capsuleCollider))
				{
					if (!(collider is MeshCollider meshCollider) || !(meshCollider.sharedMesh != null))
					{
						return collisionRadius;
					}
					Bounds bounds = meshCollider.sharedMesh.bounds;
					center = bounds.center;
					num = Vector3.Scale(bounds.extents, lossyScale).magnitude;
				}
				else
				{
					center = capsuleCollider.center;
					int direction = capsuleCollider.direction;
					num = Mathf.Max(capsuleCollider.radius * Mathf.Max(lossyScale[(direction + 1) % 3], lossyScale[(direction + 2) % 3]), capsuleCollider.height * lossyScale[direction] * 0.5f);
				}
			}
			else
			{
				center = sphereCollider.center;
				num = sphereCollider.radius * Mathf.Max(lossyScale.x, Mathf.Max(lossyScale.y, lossyScale.z));
			}
		}
		else
		{
			center = boxCollider.center;
			num = Vector3.Scale(boxCollider.size * 0.5f, lossyScale).magnitude;
		}
		float num2 = Vector3.Distance(transform.TransformPoint(center), base.transform.position);
		return Mathf.Max(collisionRadius, num2 + num);
	}
}
