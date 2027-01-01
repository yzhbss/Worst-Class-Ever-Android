using UnityEngine;
using UnityEngine.Serialization;

[DisallowMultipleComponent]
public sealed class RadioExerciseAreaConfig : MonoBehaviour
{
	[Tooltip("站位范围读取禁用的 BoxCollider，包含高度。")]
	public BoxCollider area;

	[Tooltip("本关广播操曲目的喇叭声源。")]
	public Transform musicSpeaker;

	[FormerlySerializedAs("headStandRadius")]
	[Min(0.01f)]
	[Tooltip("学生脚底距离白标的最大水平距离（米）。")]
	public float standRadius = 0.45f;

	[Tooltip("真人和 NPC 共用的站位白标，每个点的局部前方朝向领操台。")]
	public Transform[] formationPoints;

	[Tooltip("仅本机可见的站位虚影，模型以一米边长制作。")]
	public MeshRenderer positionHint;

	[Tooltip("蓝色引导框呼吸谷底和峰顶的水平缩放。")]
	public Vector2 guideWidthScale = new Vector2(1.12f, 1.23f);

	[Tooltip("蓝色引导框呼吸谷底和峰顶的垂直缩放。")]
	public Vector2 guideHeightScale = new Vector2(1.9f, 4.1f);

	[Tooltip("学生已站到白标时，脚下虚影的颜色。")]
	public Color arrivedHintColor = new Color(0.32f, 0.95f, 0.52f, 0.62f);

	[Tooltip("当前布局中 4017 领操台实例的根节点。")]
	public AutoSyncObject leaderPlatform;

	[Range(0f, 180f)]
	[Tooltip("领操时相对队列朝向，左右各自允许的最大水平夹角（度）。")]
	public float leaderFacingAngle = 60f;

	[Min(0.01f)]
	[Tooltip("老师脚底与领操台顶面之间允许的高度误差（米）。")]
	public float leaderFeetTolerance = 0.08f;

	public bool Contains(Vector3 feet)
	{
		if (area == null)
		{
			return false;
		}
		Vector3 vector = area.transform.InverseTransformPoint(feet) - area.center;
		Vector3 vector2 = area.size * 0.5f;
		if (Mathf.Abs(vector.x) <= vector2.x && Mathf.Abs(vector.y) <= vector2.y)
		{
			return Mathf.Abs(vector.z) <= vector2.z;
		}
		return false;
	}

	public float ExitFraction(Vector3 inside, Vector3 outside)
	{
		if (area == null)
		{
			return 0f;
		}
		Matrix4x4 worldToLocalMatrix = area.transform.worldToLocalMatrix;
		Vector3 vector = worldToLocalMatrix.MultiplyPoint3x4(inside) - area.center;
		Vector3 vector2 = worldToLocalMatrix.MultiplyVector(outside - inside);
		Vector3 vector3 = area.size * 0.5f;
		float num = 1f;
		for (int i = 0; i < 3; i++)
		{
			if (vector2[i] != 0f)
			{
				float num2 = ((vector2[i] > 0f) ? vector3[i] : (0f - vector3[i]));
				num = Mathf.Min(num, (num2 - vector[i]) / vector2[i]);
			}
		}
		return Mathf.Clamp01(num);
	}
}
