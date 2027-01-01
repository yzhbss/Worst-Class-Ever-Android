using UnityEngine;

public sealed class DoodleArmIK : MonoBehaviour
{
	[SerializeField]
	private Transform upperArm;

	[SerializeField]
	private Transform palm;

	private Vector3 upperPosition;

	private Vector3 palmPosition;

	private bool applied;

	private Animator animator;

	private static readonly int FixedDrawingGrip = Animator.StringToHash("FixedDrawingGrip");

	private void Awake()
	{
		animator = GetComponent<Animator>();
	}

	private void OnEnable()
	{
		animator.SetBool(FixedDrawingGrip, value: true);
	}

	internal void PrepareGrip()
	{
		RestorePose();
		if (!base.enabled && base.gameObject.activeInHierarchy)
		{
			base.enabled = true;
			if (animator.isActiveAndEnabled && animator.isInitialized)
			{
				animator.Update(0f);
			}
		}
	}

	internal void ReleaseGrip()
	{
		if (base.enabled)
		{
			base.enabled = false;
			if (animator.isActiveAndEnabled && animator.isInitialized)
			{
				animator.Update(0f);
			}
		}
	}

	internal void MoveWithPen(Vector3 offset)
	{
		if (base.gameObject.activeInHierarchy && !(upperArm == null) && !(palm == null))
		{
			upperPosition = upperArm.localPosition;
			palmPosition = palm.localPosition;
			applied = true;
			upperArm.position += offset;
			palm.position += offset;
		}
	}

	private void Update()
	{
		RestorePose();
	}

	private void OnDisable()
	{
		RestorePose();
		if (animator != null)
		{
			animator.SetBool(FixedDrawingGrip, value: false);
		}
	}

	private void RestorePose()
	{
		if (applied)
		{
			applied = false;
			if (upperArm != null)
			{
				upperArm.localPosition = upperPosition;
			}
			if (palm != null)
			{
				palm.localPosition = palmPosition;
			}
		}
	}
}
