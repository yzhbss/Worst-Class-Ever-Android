using UnityEngine;

[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
public sealed class PliersArmFollow : MonoBehaviour
{
	private sealed class Arm
	{
		private readonly Transform upper;

		private readonly Transform forearm;

		private readonly Transform wrist;

		private readonly Transform palm;

		private Quaternion upperRotation;

		private Quaternion forearmRotation;

		private Quaternion palmRotation;

		private Vector3 palmPosition;

		private bool applied;

		public Arm(Transform root, string side)
		{
			upper = root.Find("gupen/spine1/spine2/shoulder." + side + "/upper_arm." + side);
			forearm = ((upper != null) ? upper.Find("forearm." + side) : null);
			wrist = ((forearm != null) ? forearm.Find("forearm." + side + "_end") : null);
			palm = root.Find("shouzhang2." + side);
		}

		public void Apply(Vector3 rest, Vector3 center, Quaternion tilt)
		{
			if (upper == null || forearm == null || wrist == null || palm == null)
			{
				return;
			}
			upperRotation = upper.localRotation;
			forearmRotation = forearm.localRotation;
			palmRotation = palm.localRotation;
			palmPosition = palm.localPosition;
			applied = true;
			Vector3 vector = center + tilt * (wrist.position - rest) - upper.position;
			Vector3 vector2 = forearm.position - upper.position;
			float magnitude = vector2.magnitude;
			float num = Vector3.Distance(wrist.position, forearm.position);
			if (vector.sqrMagnitude > 1E-06f && magnitude > 0.0001f && num > 0.0001f)
			{
				Vector3 normalized = vector.normalized;
				float num2 = Mathf.Clamp(vector.magnitude, Mathf.Max(Mathf.Abs(magnitude - num), 0.0001f), magnitude + num);
				float num3 = (magnitude * magnitude - num * num + num2 * num2) / (2f * num2);
				Vector3 vector3 = Vector3.ProjectOnPlane(vector2, normalized);
				if (vector3.sqrMagnitude < 1E-08f)
				{
					vector3 = Vector3.Cross(normalized, (Mathf.Abs(normalized.y) < 0.9f) ? Vector3.up : Vector3.right);
				}
				Vector3 toDirection = normalized * num3 + vector3.normalized * Mathf.Sqrt(Mathf.Max(0f, magnitude * magnitude - num3 * num3));
				upper.rotation = Quaternion.FromToRotation(vector2, toDirection) * upper.rotation;
				forearm.rotation = Quaternion.FromToRotation(wrist.position - forearm.position, upper.position + normalized * num2 - forearm.position) * forearm.rotation;
			}
			palm.SetPositionAndRotation(center + tilt * (palm.position - rest), tilt * palm.rotation);
		}

		public void Restore()
		{
			if (applied)
			{
				if (upper != null)
				{
					upper.localRotation = upperRotation;
				}
				if (forearm != null)
				{
					forearm.localRotation = forearmRotation;
				}
				if (palm != null)
				{
					palm.SetLocalPositionAndRotation(palmPosition, palmRotation);
				}
				applied = false;
			}
		}
	}

	private Animator animator;

	private Arm left;

	private Arm right;

	private Transform grip;

	private Vector3 restCenter;

	private Vector3 carriedCenter;

	private Vector3 gripPosition;

	private Quaternion tilt;

	private Quaternion gripRotation;

	private bool gripApplied;

	public void SetPose(Animator source, Transform handGrip, Vector3 rest, Vector3 center, Quaternion rotation)
	{
		if (animator != source || grip != handGrip)
		{
			Restore();
			animator = source;
			grip = handGrip;
			Transform transform = source.transform.Find("Role00/Root");
			left = ((transform != null) ? new Arm(transform, "L") : null);
			right = ((transform != null) ? new Arm(transform, "R") : null);
		}
		restCenter = rest;
		carriedCenter = center;
		tilt = rotation;
		base.enabled = true;
	}

	private void Update()
	{
		Restore();
	}

	private void LateUpdate()
	{
		if (!(animator == null) && animator.isActiveAndEnabled && (!(restCenter == carriedCenter) || !(tilt == Quaternion.identity)))
		{
			Vector3 position = default;
			Quaternion rotation = Quaternion.identity;
			if (grip != null)
			{
				gripPosition = grip.localPosition;
				gripRotation = grip.localRotation;
				position = carriedCenter + tilt * (grip.position - restCenter);
				rotation = tilt * grip.rotation;
				gripApplied = true;
			}
			left?.Apply(restCenter, carriedCenter, tilt);
			right?.Apply(restCenter, carriedCenter, tilt);
			if (gripApplied)
			{
				grip.SetPositionAndRotation(position, rotation);
			}
		}
	}

	private void Restore()
	{
		left?.Restore();
		right?.Restore();
		if (gripApplied && grip != null)
		{
			grip.SetLocalPositionAndRotation(gripPosition, gripRotation);
		}
		gripApplied = false;
	}

	private void OnDisable()
	{
		Restore();
	}
}
