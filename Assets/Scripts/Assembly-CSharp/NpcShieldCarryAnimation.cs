using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(10000)]
[DisallowMultipleComponent]
[AddComponentMenu("")]
public sealed class NpcShieldCarryAnimation : MonoBehaviour
{
	private sealed class BonePose
	{
		public Transform target;

		public Vector3 position;

		public Quaternion rotation;

		public Vector3 beforePosition;

		public Quaternion beforeRotation;

		public bool palmRoot;
	}

	private readonly List<BonePose> bones = new List<BonePose>();

	private readonly Dictionary<Transform, Transform> poseCopies = new Dictionary<Transform, Transform>();

	private Animator animator;

	private NpcShieldPoseSettings settings;

	private RuntimeAnimatorController controller;

	private GameObject poseRoot;

	private Transform chest;

	private NpcShieldHandPose sampledPose;

	private float sampledTime;

	private bool carrying;

	private bool applied;

	private bool needsSample;

	private float weight;

	public void Begin(Animator targetAnimator, NpcShieldPoseSettings targetSettings)
	{
		if (!carrying || !(animator == targetAnimator) || !(settings == targetSettings))
		{
			End();
			animator = targetAnimator;
			settings = targetSettings;
			controller = animator.runtimeAnimatorController;
			carrying = true;
			needsSample = true;
		}
	}

	private void Update()
	{
		RestoreUnderlyingPose();
	}

	private void LateUpdate()
	{
		if (!carrying)
		{
			return;
		}
		if (animator == null || settings == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController != controller)
		{
			End();
			return;
		}
		RestoreUnderlyingPose();
		if (needsSample || sampledPose != settings.handPose || !Mathf.Approximately(sampledTime, settings.handPoseTime))
		{
			SamplePose();
		}
		if (bones.Count == 0 || chest == null)
		{
			return;
		}
		weight = ((settings.handBlendTime <= 0f) ? 1f : Mathf.MoveTowards(weight, 1f, Time.deltaTime / settings.handBlendTime));
		foreach (BonePose bone in bones)
		{
			if (!(bone.target == null))
			{
				bone.beforePosition = bone.target.localPosition;
				bone.beforeRotation = bone.target.localRotation;
				if (bone.palmRoot)
				{
					bone.target.SetPositionAndRotation(Vector3.Lerp(bone.target.position, chest.TransformPoint(bone.position), weight), Quaternion.Slerp(bone.target.rotation, chest.rotation * bone.rotation, weight));
					continue;
				}
				bone.target.localPosition = Vector3.Lerp(bone.beforePosition, bone.position, weight);
				bone.target.localRotation = Quaternion.Slerp(bone.beforeRotation, bone.rotation, weight);
			}
		}
		applied = true;
	}

	private void SamplePose()
	{
		RestoreUnderlyingPose();
		DestroySampleRig();
		bones.Clear();
		sampledPose = settings.handPose;
		sampledTime = settings.handPoseTime;
		needsSample = false;
		weight = 0f;
		if (sampledPose == NpcShieldHandPose.None || controller == null)
		{
			return;
		}
		string text = sampledPose.ToString();
		string text2 = "Role00|" + (text.StartsWith("Double") ? "18" : "19") + text;
		AnimationClip animationClip = null;
		AnimationClip[] animationClips = controller.animationClips;
		foreach (AnimationClip animationClip2 in animationClips)
		{
			if (!(animationClip2.name != text2))
			{
				animationClip = animationClip2;
				break;
			}
		}
		if (animationClip == null)
		{
			Debug.LogWarning("[NpcShield] 找不到持握动作：" + text2, this);
			return;
		}
		poseRoot = new GameObject("NpcShield_AnimationSample_Private")
		{
			hideFlags = HideFlags.HideAndDontSave
		};
		poseCopies[animator.transform] = poseRoot.transform;
		CopyTransformTree(animator.transform, poseRoot.transform);
		animationClip.SampleAnimation(poseRoot, Mathf.Clamp(sampledTime, 0f, animationClip.length));
		chest = FindBone("spine2");
		if (!(chest == null))
		{
			Transform sampledChest = poseCopies[chest];
			string[] array = ((!text.StartsWith("Single")) ? new string[2] { ".L", ".R" } : new string[1] { ".R" });
			foreach (string text3 in array)
			{
				AddBranch(FindBone("shoulder" + text3), null);
				AddBranch(FindBone("shouzhang2" + text3), sampledChest);
			}
			DestroySampleRig();
		}
	}

	private void CopyTransformTree(Transform source, Transform copy)
	{
		copy.localPosition = source.localPosition;
		copy.localRotation = source.localRotation;
		copy.localScale = source.localScale;
		foreach (Transform item in source)
		{
			if (!(item.GetComponent<ObjectModel>() != null) && !(item.GetComponent<NpcShieldPoseSettings>() != null))
			{
				GameObject gameObject = new GameObject(item.name)
				{
					hideFlags = HideFlags.HideAndDontSave
				};
				gameObject.transform.SetParent(copy, worldPositionStays: false);
				poseCopies[item] = gameObject.transform;
				CopyTransformTree(item, gameObject.transform);
			}
		}
	}

	private Transform FindBone(string boneName)
	{
		foreach (KeyValuePair<Transform, Transform> poseCopy in poseCopies)
		{
			if (poseCopy.Key.name == boneName)
			{
				return poseCopy.Key;
			}
		}
		return null;
	}

	private void AddBranch(Transform root, Transform sampledChest)
	{
		if (root == null || !poseCopies.TryGetValue(root, out var value))
		{
			return;
		}
		bones.Add(new BonePose
		{
			target = root,
			palmRoot = (sampledChest != null),
			position = ((sampledChest != null) ? sampledChest.InverseTransformPoint(value.position) : value.localPosition),
			rotation = ((sampledChest != null) ? (Quaternion.Inverse(sampledChest.rotation) * value.rotation) : value.localRotation)
		});
		foreach (Transform item in root)
		{
			AddBranch(item, null);
		}
	}

	private void RestoreUnderlyingPose()
	{
		if (!applied)
		{
			return;
		}
		foreach (BonePose bone in bones)
		{
			if (!(bone.target == null))
			{
				bone.target.localPosition = bone.beforePosition;
				bone.target.localRotation = bone.beforeRotation;
			}
		}
		applied = false;
	}

	private void DestroySampleRig()
	{
		if (poseRoot != null)
		{
			Object.Destroy(poseRoot);
		}
		poseRoot = null;
		poseCopies.Clear();
	}

	public void End()
	{
		RestoreUnderlyingPose();
		DestroySampleRig();
		bones.Clear();
		chest = null;
		animator = null;
		settings = null;
		controller = null;
		carrying = false;
		weight = 0f;
	}

	private void OnDisable()
	{
		End();
	}

	private void OnDestroy()
	{
		End();
	}
}
