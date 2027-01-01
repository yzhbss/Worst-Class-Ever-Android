using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.Rendering;

[DisallowMultipleComponent]
public sealed class CharacterLayerLayout : MonoBehaviour
{
	[Flags]
	private enum Rule
	{
		RenderTree = 1,
		BodyMesh = 2,
		Collider = 4,
		HitBox = 8
	}

	[Serializable]
	private struct Node
	{
		public Transform target;

		public int parentIndex;

		public int childCount;

		public int appearance;

		public Rule rules;

		public SkinnedMeshRenderer skin;
	}

	[Serializable]
	private struct AppearanceRoots
	{
		public Transform hair;

		public Transform body;

		public Transform cloth;
	}

	[SerializeField]
	[InspectorName("查岗 NPC 蒙皮")]
	internal CampusStudentSkins campusSkins;

	[SerializeField]
	private Node[] nodes;

	[SerializeField]
	private Transform renderRoot;

	[SerializeField]
	private int renderChildCount;

	[SerializeField]
	private AppearanceRoots[] appearances;

	private int cachedAppearance = -1;

	private string hairName;

	private string bodyName;

	private string clothName;

	private HashSet<Transform> configured;

	private Transform configuredBodyMesh;

	private Transform firstHitRoot;

	private Transform secondHitRoot;

	internal bool TryGetAppearance(Transform root, int index, out Transform hair, out Transform body, out Transform cloth)
	{
		hair = (body = (cloth = null));
		if (root != renderRoot || root.childCount < renderChildCount || appearances == null || index < 0 || index >= appearances.Length)
		{
			return false;
		}
		if (cachedAppearance != index)
		{
			cachedAppearance = index;
			hairName = $"Hair{index}";
			bodyName = $"Body{index}";
			clothName = $"Cloth{index}";
		}
		AppearanceRoots appearanceRoots = appearances[index];
		hair = root.Find(hairName);
		body = root.Find(bodyName);
		cloth = root.Find(clothName);
		if (hair == appearanceRoots.hair && body == appearanceRoots.body)
		{
			return cloth == appearanceRoots.cloth;
		}
		return false;
	}

	internal bool TryApply(int modelLayer, int playerLayer, int hitLayer, int appearance, bool local, Unit owner, HashSet<SkinnedMeshRenderer> shadows)
	{
		if (nodes == null || nodes.Length == 0 || nodes[0].target != owner.transform)
		{
			return false;
		}
		Transform partRoot = owner.GetPartRoot(EUnitPartType.RenderRoot);
		if (partRoot != renderRoot || (partRoot != null && !TryGetAppearance(partRoot, appearance, out var _, out var _, out var _)))
		{
			return false;
		}
		Node[] array;
		if (configured == null)
		{
			configured = new HashSet<Transform>();
			array = nodes;
			for (int i = 0; i < array.Length; i++)
			{
				Node node = array[i];
				configured.Add(node.target);
				Rule rule = ((node.parentIndex >= 0) ? nodes[node.parentIndex].rules : ((Rule)0));
				Rule num = node.rules & ~rule;
				if ((num & Rule.BodyMesh) != 0)
				{
					configuredBodyMesh = node.target;
				}
				if ((num & Rule.HitBox) != 0)
				{
					if (firstHitRoot == null)
					{
						firstHitRoot = node.target;
					}
					else
					{
						secondHitRoot = node.target;
					}
				}
			}
		}
		Transform partRoot2 = owner.GetPartRoot(EUnitPartType.HitBox_Body);
		Transform partRoot3 = owner.GetPartRoot(EUnitPartType.HitBox_Head);
		if (((!(firstHitRoot == partRoot2) || !(secondHitRoot == partRoot3)) && (!(firstHitRoot == partRoot3) || !(secondHitRoot == partRoot2))) || configuredBodyMesh != owner.GetPartRoot(EUnitPartType.BodyMesh))
		{
			return false;
		}
		array = nodes;
		for (int i = 0; i < array.Length; i++)
		{
			Node node2 = array[i];
			if (node2.target == null || (node2.parentIndex >= 0 && node2.target.parent != nodes[node2.parentIndex].target))
			{
				return false;
			}
		}
		List<ObjectModel> value;
		using (CollectionPool<List<ObjectModel>, ObjectModel>.Get(out value))
		{
			owner.model.GetComponentsInChildren(includeInactive: true, value);
			foreach (ObjectModel item in value)
			{
				if (item != owner.model && item.UID != owner.UID && configured.Contains(item.transform))
				{
					return false;
				}
			}
			List<Collider> value2;
			using (CollectionPool<List<Collider>, Collider>.Get(out value2))
			{
				HashSet<Transform> value3;
				using (CollectionPool<HashSet<Transform>, Transform>.Get(out value3))
				{
					if (partRoot != null)
					{
						partRoot.GetComponentsInChildren(includeInactive: false, value2);
						foreach (Collider item2 in value2)
						{
							if (item2.GetComponentInParent<ObjectModel>() == owner.model)
							{
								value3.Add(item2.transform);
							}
						}
					}
					for (int j = 0; j < nodes.Length; j++)
					{
						ref Node reference = ref nodes[j];
						Transform target = reference.target;
						bool flag = (reference.rules & Rule.BodyMesh) != 0 || (reference.appearance >= 0 && reference.appearance == appearance);
						bool flag2 = (reference.rules & Rule.HitBox) != 0 && hitLayer >= 0;
						int layer = (flag2 ? hitLayer : ((((j == 0) | flag) || value3.Contains(target)) ? playerLayer : modelLayer));
						SkinnedMeshRenderer component = ((local & flag) ? reference.skin : null);
						if ((local & flag) && component == null)
						{
							target.TryGetComponent<SkinnedMeshRenderer>(out component);
						}
						ApplyNode(target, layer, component, shadows);
						if (target.childCount == reference.childCount)
						{
							continue;
						}
						for (int k = 0; k < target.childCount; k++)
						{
							Transform child = target.GetChild(k);
							if (!configured.Contains(child))
							{
								ApplyAttachment(child, modelLayer, playerLayer, flag2 ? hitLayer : (-1), flag, value3, local, owner.UID, shadows);
							}
						}
					}
					return true;
				}
			}
		}
	}

	private static void ApplyAttachment(Transform t, int modelLayer, int playerLayer, int hitLayer, bool visual, HashSet<Transform> colliderTargets, bool local, ulong uid, HashSet<SkinnedMeshRenderer> shadows)
	{
		if (t.TryGetComponent<ObjectModel>(out var component) && component.UID != uid)
		{
			if (hitLayer >= 0)
			{
				GameUtility.SetLayerRecursively(t.gameObject, hitLayer);
			}
			return;
		}
		int layer = ((hitLayer >= 0) ? hitLayer : ((visual || colliderTargets.Contains(t)) ? playerLayer : modelLayer));
		SkinnedMeshRenderer component2 = null;
		if (local & visual)
		{
			t.TryGetComponent<SkinnedMeshRenderer>(out component2);
		}
		ApplyNode(t, layer, component2, shadows);
		for (int i = 0; i < t.childCount; i++)
		{
			ApplyAttachment(t.GetChild(i), modelLayer, playerLayer, hitLayer, visual, colliderTargets, local, uid, shadows);
		}
	}

	private static void ApplyNode(Transform t, int layer, SkinnedMeshRenderer skin, HashSet<SkinnedMeshRenderer> shadows)
	{
		if (layer >= 0 && t.gameObject.layer != layer)
		{
			t.gameObject.layer = layer;
		}
		if (!(skin == null))
		{
			shadows.Add(skin);
			if (skin.shadowCastingMode != ShadowCastingMode.ShadowsOnly)
			{
				skin.shadowCastingMode = ShadowCastingMode.ShadowsOnly;
			}
		}
	}
}
