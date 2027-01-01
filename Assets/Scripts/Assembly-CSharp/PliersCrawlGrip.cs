using UnityEngine;
using UnityEngine.Animations;

internal sealed class PliersCrawlGrip
{
	private const string Root = "Role00/Root/";

	private const string Chest = "Role00/Root/gupen/spine1/spine2/";

	private ParentConstraint left;

	private ParentConstraint right;

	public PliersCrawlGrip(Animator animator)
	{
		AnimationClip animationClip = null;
		AnimationClip[] animationClips = animator.runtimeAnimatorController.animationClips;
		foreach (AnimationClip animationClip2 in animationClips)
		{
			if (animationClip2.name == "Role00|24Qianzi_Crawl")
			{
				animationClip = animationClip2;
				break;
			}
		}
		if (animationClip == null)
		{
			return;
		}
		GameObject gameObject = new GameObject("PliersCrawlSample")
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		try
		{
			string[] array = new string[2] { "L", "R" };
			foreach (string text in array)
			{
				if (!CopyPath(animator.transform, gameObject.transform, WristPath(text)) || !CopyPath(animator.transform, gameObject.transform, "Role00/Root/shouzhang2." + text))
				{
					return;
				}
			}
			animationClip.SampleAnimation(gameObject, 0f);
			left = BindHand(animator.transform, gameObject.transform, "L");
			right = BindHand(animator.transform, gameObject.transform, "R");
		}
		finally
		{
			Object.Destroy(gameObject);
		}
	}

	private static string WristPath(string side)
	{
		return "Role00/Root/gupen/spine1/spine2/shoulder." + side + "/upper_arm." + side + "/forearm." + side + "/forearm." + side + "_end";
	}

	private static bool CopyPath(Transform source, Transform copy, string path)
	{
		string[] array = path.Split('/');
		foreach (string text in array)
		{
			source = source.Find(text);
			if (source == null)
			{
				return false;
			}
			Transform transform = copy.Find(text);
			if (transform == null)
			{
				transform = new GameObject(text).transform;
				transform.SetParent(copy, worldPositionStays: false);
				transform.SetLocalPositionAndRotation(source.localPosition, source.localRotation);
				transform.localScale = source.localScale;
			}
			copy = transform;
		}
		return true;
	}

	private static ParentConstraint BindHand(Transform model, Transform sample, string side)
	{
		string n = WristPath(side);
		string n2 = "Role00/Root/shouzhang2." + side;
		Transform transform = sample.Find(n2);
		Transform transform2 = sample.Find(n);
		ParentConstraint parentConstraint = model.Find(n2).gameObject.AddComponent<ParentConstraint>();
		parentConstraint.AddSource(new ConstraintSource
		{
			sourceTransform = model.Find(n),
			weight = 1f
		});
		parentConstraint.SetTranslationOffset(0, transform2.InverseTransformPoint(transform.position));
		parentConstraint.SetRotationOffset(0, (Quaternion.Inverse(transform2.rotation) * transform.rotation).eulerAngles);
		parentConstraint.weight = 1f;
		parentConstraint.locked = true;
		parentConstraint.constraintActive = true;
		return parentConstraint;
	}

	public void SetActive(bool active)
	{
		if (left != null && left.enabled != active)
		{
			left.enabled = active;
		}
		if (right != null && right.enabled != active)
		{
			right.enabled = active;
		}
	}

	public void Release()
	{
		SetActive(active: false);
		if (left != null)
		{
			Object.Destroy(left);
		}
		if (right != null)
		{
			Object.Destroy(right);
		}
	}
}
