using UnityEngine;

public class EyeFollowComponent : UnitComponent
{
	public Transform eye_L;

	public Transform eye_R;

	private Transform head;

	private Vector3 currentV3_L;

	private Vector3 currentV3_R;

	private bool studentNpc;

	private Quaternion showtimeLeftRotation;

	private Quaternion showtimeRightRotation;

	private bool showtimeGazeApplied;

	private float nextDistanceCheck;

	private static readonly float FollowDot = Mathf.Cos(1.2217305f);

	public const float DeltaSpeed = 0.2f;

	public const float FollowDistance = 3f;

	public const float FollowAngle = 70f;

	public Transform targetTransform;

	public Transform overrideTransform;

	public Transform defaultEyeTarget;

	internal override bool ShouldRunLateUpdate
	{
		get
		{
			if (base.HasInactiveModel)
			{
				if (!base.owner.isLocalPlayer && eye_L != null)
				{
					return eye_R != null;
				}
				return false;
			}
			return true;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		RestoreShowtimeGaze();
		base.OnBindObj(obj);
		eye_L = obj.GetPart(EUnitPartType.Eye_L);
		eye_R = obj.GetPart(EUnitPartType.Eye_R);
		defaultEyeTarget = obj.GetPart(EUnitPartType.EyeTarget);
		head = obj.GetPart(EUnitPartType.HeadPosition);
		studentNpc = base.owner.UnitSubType == EUnitSubType.Student_NPC;
		nextDistanceCheck = 0f;
		currentV3_L = ((eye_L != null) ? eye_L.up : Vector3.up);
		currentV3_R = ((eye_R != null) ? eye_R.up : Vector3.up);
	}

	public override void OnLateUpdate(float iDt)
	{
		if (base.owner.isLocalPlayer || eye_L == null || eye_R == null)
		{
			return;
		}
		Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
		if (mainCamera == null)
		{
			return;
		}
		targetTransform = ((overrideTransform != null) ? overrideTransform : mainCamera.transform);
		bool flag = Time.time < nextDistanceCheck;
		if (!flag)
		{
			Vector3 vector = targetTransform.position - base.owner.Position;
			flag = vector.x * vector.x + vector.z * vector.z >= 9f;
			if (studentNpc & flag)
			{
				nextDistanceCheck = Time.time + 0.15f + (float)(base.owner.UID % 7) * 0.01f;
			}
		}
		if (flag || IsOutsideFollowAngle(targetTransform.position))
		{
			targetTransform = defaultEyeTarget;
		}
		FollowTarget(targetTransform, 0.2f);
	}

	internal void ApplyShowtimeGaze(Vector3 lensPosition)
	{
		if (!(eye_L == null) && !(eye_R == null))
		{
			if (!showtimeGazeApplied)
			{
				showtimeLeftRotation = eye_L.localRotation;
				showtimeRightRotation = eye_R.localRotation;
				showtimeGazeApplied = true;
			}
			AimEyeAtLens(eye_L, lensPosition);
			AimEyeAtLens(eye_R, lensPosition);
		}
	}

	private static void AimEyeAtLens(Transform eye, Vector3 lensPosition)
	{
		Vector3 toDirection = lensPosition - eye.position;
		if (toDirection.sqrMagnitude > 1E-06f)
		{
			eye.rotation = Quaternion.FromToRotation(eye.up, toDirection) * eye.rotation;
		}
	}

	internal void RestoreShowtimeGaze()
	{
		if (showtimeGazeApplied)
		{
			if (eye_L != null)
			{
				eye_L.localRotation = showtimeLeftRotation;
			}
			if (eye_R != null)
			{
				eye_R.localRotation = showtimeRightRotation;
			}
			showtimeGazeApplied = false;
		}
	}

	private void FollowTarget(Transform target, float step)
	{
		Vector3 target2 = ((target != null) ? (target.position - eye_L.position).normalized : eye_L.up);
		Vector3 target3 = ((target != null) ? (target.position - eye_R.position).normalized : eye_R.up);
		if (target2.sqrMagnitude > 0.0001f)
		{
			currentV3_L = Vector3.MoveTowards(currentV3_L, target2, step);
		}
		if (target3.sqrMagnitude > 0.0001f)
		{
			currentV3_R = Vector3.MoveTowards(currentV3_R, target3, step);
		}
		eye_L.up = currentV3_L;
		eye_R.up = currentV3_R;
	}

	private bool IsOutsideFollowAngle(Vector3 targetPosition)
	{
		Vector3 lhs = ((head != null) ? head.forward : base.owner.transform.forward);
		Vector3 vector = targetPosition - ((head != null) ? head.position : base.owner.Position);
		if (!studentNpc)
		{
			return Vector3.Dot(lhs, vector.normalized) < FollowDot;
		}
		lhs.y = 0f;
		if (lhs.sqrMagnitude < 0.0001f)
		{
			lhs = base.owner.transform.forward;
			lhs.y = 0f;
		}
		vector.y = 0f;
		if (vector.sqrMagnitude > 1E-06f)
		{
			return Vector3.Dot(lhs.normalized, vector.normalized) < FollowDot;
		}
		return false;
	}

	public override void OnRecycle()
	{
		RestoreShowtimeGaze();
		eye_L = (eye_R = (head = (overrideTransform = (targetTransform = (defaultEyeTarget = null)))));
		nextDistanceCheck = 0f;
	}

	public void SetEyeFollowTransform(Transform transform)
	{
		overrideTransform = transform;
		nextDistanceCheck = 0f;
	}
}
