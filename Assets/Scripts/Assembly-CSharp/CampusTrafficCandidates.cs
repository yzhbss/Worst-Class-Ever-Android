using System.Collections.Generic;
using UnityEngine;

internal sealed class CampusTrafficCandidates
{
	private readonly List<(Unit character, Vector3 position, float radius)> characters = new List<(Unit, Vector3, float)>(32);

	private float minX;

	private float maxX;

	private float minZ;

	private float maxZ;

	internal bool IsCurrent { get; private set; }

	internal bool Intersects(float x, float z, float reach)
	{
		if (x + reach >= minX && x - reach <= maxX && z + reach >= minZ)
		{
			return z - reach <= maxZ;
		}
		return false;
	}

	internal void Invalidate()
	{
		IsCurrent = false;
	}

	internal void Clear()
	{
		characters.Clear();
		Invalidate();
	}

	internal List<(Unit character, Vector3 position, float radius)> GetCharacters()
	{
		if (IsCurrent)
		{
			return characters;
		}
		characters.Clear();
		minX = (minZ = float.PositiveInfinity);
		maxX = (maxZ = float.NegativeInfinity);
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		foreach (Unit player in instance.playerList)
		{
			Add(player);
		}
		foreach (Unit npcCharacter in instance.NpcCharacters)
		{
			if (npcCharacter != null && npcCharacter.UnitSubType == EUnitSubType.Student_NPC)
			{
				Add(npcCharacter);
			}
		}
		IsCurrent = true;
		return characters;
	}

	private void Add(Unit unit)
	{
		if (unit != null)
		{
			Transform transform = unit.transform;
			if (transform != null && transform.TryGetComponent<CapsuleCollider>(out var component))
			{
				float extent = Mathf.Max(component.height * 0.5f, component.radius);
				Vector3 position = transform.position;
				float num = Radius(transform, component.center, extent);
				minX = Mathf.Min(minX, position.x - num);
				maxX = Mathf.Max(maxX, position.x + num);
				minZ = Mathf.Min(minZ, position.z - num);
				maxZ = Mathf.Max(maxZ, position.z + num);
				characters.Add((unit, position, num));
			}
			else
			{
				characters.Add((unit, default, float.PositiveInfinity));
			}
		}
	}

	internal static float Radius(Transform t, Vector3 center, float extent)
	{
		Vector3 lossyScale = t.lossyScale;
		float num = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Max(Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z)));
		return (center.magnitude + extent) * num + 0.05f;
	}
}
