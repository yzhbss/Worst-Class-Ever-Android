using System;
using UnityEngine;

[DisallowMultipleComponent]
[AddComponentMenu("Debug/NPC Shield Pose Settings")]
public sealed class NpcShieldPoseSettings : MonoBehaviour
{
	[Header("运行时修改立即生效：X 左右，Y 高低，Z 前后")]
	[Tooltip("相对携带者的位置：X 正数向右，Y 正数向上，Z 正数向前。")]
	public Vector3 standingPosition = new Vector3(0f, 0.7f, 0.46f);

	public Vector3 crawlingPosition = new Vector3(0.1f, 0.37f, 0.8f);

	[Header("盾牌专用旋转（角度）")]
	public Vector3 standingRotation = Vector3.zero;

	public Vector3 crawlingRotation = new Vector3(0f, 0f, 90f);

	[Header("盾牌视角跟随：只叠加偏移，不改变上面的基础位置")]
	public bool viewFollow = true;

	[Range(0f, 1f)]
	public float pitchPositionFollow = 0.5f;

	[Range(0f, 1f)]
	public float pitchRotationFollow = 0.18f;

	public float maxFollowPitch = 60f;

	public float maxFollowTilt = 12f;

	public float maxFollowRaise = 0.4f;

	[Min(0f)]
	public float crawlingMaxFollowRaise = 0.2f;

	public float maxFollowLower = 0.3f;

	public float crawlingMinCenterHeight = 0.28f;

	public float viewFollowSmoothTime = 0.08f;

	public float handBlendTime = 0.15f;

	public float handPoseTime = 0.5f;

	[Tooltip("以双眼中点为基准，偏移按 NPC 身体朝向旋转；Z 负数往后脑方向移。没有眼部挂点时从原头部挂点上移后定位。")]
	public Vector3 headHitboxOffset = new Vector3(0f, 0f, -0.04f);

	[Header("持盾手部动作：运行时切换可比较，不影响下半身")]
	public NpcShieldHandPose handPose;

	private NpcShieldCarryAnimation carryAnimation;

	private PliersArmFollow pliersArms;

	public Vector2 CalculateViewFollow(float viewPitch, bool crawling)
	{
		if (!viewFollow || float.IsNaN(viewPitch) || float.IsInfinity(viewPitch))
		{
			return Vector2.zero;
		}
		Vector3 vector = (crawling ? crawlingPosition : standingPosition);
		float num = Mathf.Clamp(maxFollowPitch, 0f, 80f);
		float num2 = Mathf.Clamp(Mathf.DeltaAngle(0f, viewPitch), 0f - num, num);
		float num3 = Mathf.Max(0f, vector.z + 0.25f);
		float height = (0f - Mathf.Tan(num2 * (MathF.PI / 180f))) * num3 * Mathf.Clamp01(pitchPositionFollow);
		height = ClampFollowHeight(height, crawling);
		float num4 = Mathf.Clamp(maxFollowTilt, 0f, 30f);
		float y = Mathf.Clamp(num2 * Mathf.Clamp01(pitchRotationFollow), 0f - num4, num4);
		return new Vector2(height, y);
	}

	internal float ClampFollowHeight(float height, bool crawling)
	{
		float b = (crawling ? Mathf.Min(maxFollowLower, crawlingPosition.y - crawlingMinCenterHeight) : maxFollowLower);
		float b2 = (crawling ? crawlingMaxFollowRaise : maxFollowRaise);
		return Mathf.Clamp(height, 0f - Mathf.Max(0f, b), Mathf.Max(0f, b2));
	}

	public void BeginCarry(Animator animator)
	{
		if (!(animator == null))
		{
			if (carryAnimation == null)
			{
				carryAnimation = base.gameObject.AddComponent<NpcShieldCarryAnimation>();
			}
			carryAnimation.Begin(animator, this);
		}
	}

	public void FollowWithPliers(Animator animator, Transform grip, Vector3 restCenter, Vector3 center, Quaternion tilt)
	{
		if (animator == null)
		{
			if (pliersArms != null)
			{
				pliersArms.enabled = false;
			}
			return;
		}
		if (pliersArms == null)
		{
			pliersArms = base.gameObject.AddComponent<PliersArmFollow>();
		}
		pliersArms.SetPose(animator, grip, restCenter, center, tilt);
	}

	public void EndCarry()
	{
		if (pliersArms != null)
		{
			pliersArms.enabled = false;
		}
		if (carryAnimation != null)
		{
			carryAnimation.End();
		}
	}
}
