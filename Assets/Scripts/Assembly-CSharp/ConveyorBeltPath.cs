using System.Collections.Generic;
using UnityEngine;

public sealed class ConveyorBeltPath
{
	private readonly ConveyorBelt config;

	private readonly List<Vector3> path = new List<Vector3>();

	private readonly List<float> distances = new List<float>();

	private Matrix4x4 pathMatrix;

	private int revision = -1;

	private readonly HashSet<int> sectionStarts = new HashSet<int>();

	public float Length
	{
		get
		{
			EnsurePath();
			if (distances.Count <= 0)
			{
				return 0f;
			}
			return distances[distances.Count - 1];
		}
	}

	public IReadOnlyList<Vector3> Points
	{
		get
		{
			EnsurePath();
			return path;
		}
	}

	public float SlotSpacing => Mathf.Max(0f, config.speed) * Mathf.Max(0.05f, ConfigManager.LevelSceneSetting.conveyorSpawnInterval);

	public int SlotCount => CalculateSlotCount(Length, SlotSpacing, config.useSlotCountAsRefillLimit ? int.MaxValue : config.maxItemsOnBelt);

	public bool IsSectionStart(int index)
	{
		EnsurePath();
		return sectionStarts.Contains(index);
	}

	public int GetSectionIndex(float distance)
	{
		EnsurePath();
		int num = 0;
		foreach (int sectionStart in sectionStarts)
		{
			if (sectionStart > 0 && distance >= distances[sectionStart])
			{
				num++;
			}
		}
		return num;
	}

	public ConveyorBeltPath(ConveyorBelt config)
	{
		this.config = config;
	}

	public float GetSlotDistance(int index)
	{
		return SlotSpacing * (float)index;
	}

	public static int CalculateSlotCount(float length, float spacing, int maxCount)
	{
		if (length < 0.0001f || spacing <= 0f || maxCount <= 0)
		{
			return 0;
		}
		float num = length / spacing;
		if (num >= (float)maxCount)
		{
			return maxCount;
		}
		int num2 = Mathf.FloorToInt(num);
		if (Mathf.Approximately((float)(num2 + 1) * spacing, length))
		{
			num2++;
		}
		return Mathf.Max(1, num2);
	}

	public Quaternion EvaluateRotation(Vector3 direction)
	{
		Quaternion quaternion = config.transform.rotation;
		if (config.faceMovement && direction.sqrMagnitude > 1E-05f)
		{
			Vector3 upwards = ((Mathf.Abs(Vector3.Dot(direction, config.transform.up)) > 0.99f) ? config.transform.right : config.transform.up);
			quaternion = Quaternion.LookRotation(direction, upwards);
		}
		return quaternion * Quaternion.Euler(config.itemRotation);
	}

	public void RebuildPath()
	{
		path.Clear();
		distances.Clear();
		pathMatrix = config.transform.localToWorldMatrix;
		revision = config.PathRevision;
		sectionStarts.Clear();
		BuildSection(config.startPoint, config.waypoints, config.endPoint);
		if (config.additionalSections == null)
		{
			return;
		}
		foreach (ConveyorBelt.PathSection additionalSection in config.additionalSections)
		{
			if (additionalSection != null)
			{
				BuildSection(additionalSection.startPoint, additionalSection.waypoints, additionalSection.endPoint);
			}
		}
	}

	private void BuildSection(Vector3 start, List<Vector3> middle, Vector3 end)
	{
		int num = (middle?.Count ?? 0) + 2;
		sectionStarts.Add(path.Count);
		distances.Add((distances.Count == 0) ? 0f : distances[distances.Count - 1]);
		path.Add(pathMatrix.MultiplyPoint3x4(start));
		for (int i = 0; i < num - 1; i++)
		{
			Vector3 vector = GetControlPoint(Mathf.Max(0, i - 1));
			Vector3 vector2 = GetControlPoint(i);
			Vector3 vector3 = GetControlPoint(i + 1);
			Vector3 vector4 = GetControlPoint(Mathf.Min(num - 1, i + 2));
			int num2 = ((!config.smoothPath) ? 1 : Mathf.Clamp(config.samplesPerSegment, 4, 64));
			for (int j = 1; j <= num2; j++)
			{
				float num3 = (float)j / (float)num2;
				Vector3 point = (config.smoothPath ? (0.5f * (2f * vector2 + (-vector + vector3) * num3 + (2f * vector - 5f * vector2 + 4f * vector3 - vector4) * num3 * num3 + (-vector + 3f * vector2 - 3f * vector3 + vector4) * num3 * num3 * num3)) : vector3);
				AddSample(pathMatrix.MultiplyPoint3x4(point));
			}
		}
		Vector3 GetControlPoint(int index)
		{
			if (index != 0)
			{
				if (index > (middle?.Count ?? 0))
				{
					return end;
				}
				return middle[index - 1];
			}
			return start;
		}
	}

	private Vector3 GetControlPoint(int index)
	{
		if (index == 0)
		{
			return config.startPoint;
		}
		int num = config.waypoints?.Count ?? 0;
		if (index > num)
		{
			return config.endPoint;
		}
		return config.waypoints[index - 1];
	}

	private void AddSample(Vector3 point)
	{
		float num = ((path.Count == 0) ? 0f : Vector3.Distance(path[path.Count - 1], point));
		if (path.Count <= 0 || !(num < 1E-05f))
		{
			distances.Add((path.Count == 0) ? 0f : (distances[distances.Count - 1] + num));
			path.Add(point);
		}
	}

	private void EnsurePath()
	{
		if (revision != config.PathRevision || pathMatrix != config.transform.localToWorldMatrix)
		{
			RebuildPath();
		}
	}

	public Vector3 EvaluatePosition(float distance, out Vector3 direction)
	{
		EnsurePath();
		direction = config.transform.forward;
		if (path.Count < 2)
		{
			return config.transform.TransformPoint(config.startPoint);
		}
		distance = Mathf.Clamp(distance, 0f, distances[distances.Count - 1]);
		int num = 1;
		int num2 = distances.Count - 1;
		while (num < num2)
		{
			int num3 = (num + num2) / 2;
			if (distances[num3] <= distance)
			{
				num = num3 + 1;
			}
			else
			{
				num2 = num3;
			}
		}
		direction = (path[num] - path[num - 1]).normalized;
		float t = Mathf.InverseLerp(distances[num - 1], distances[num], distance);
		return Vector3.Lerp(path[num - 1], path[num], t);
	}
}
