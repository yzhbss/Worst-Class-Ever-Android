using UnityEngine;

public sealed class RadioExercisePlatformComponent : UnitComponent
{
	private BoxCollider platformSurface;

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		Transform part = obj.GetPart(EUnitPartType.Part1);
		platformSurface = ((part != null) ? part.GetComponent<BoxCollider>() : null);
	}

	internal bool TryGetStandPose(out Pose pose)
	{
		pose = default;
		if (!base.IsActive || platformSurface == null || !platformSurface.enabled)
		{
			return false;
		}
		Transform transform = platformSurface.transform;
		Vector3 position = platformSurface.center + Vector3.up * (platformSurface.size.y * 0.5f);
		pose = new Pose(transform.TransformPoint(position), transform.rotation);
		return true;
	}

	internal bool ContainsFeet(Vector3 feet, float tolerance)
	{
		if (!base.IsActive || platformSurface == null)
		{
			return false;
		}
		Ray ray = new Ray(feet + Vector3.up * tolerance, Vector3.down);
		RaycastHit hitInfo;
		return platformSurface.Raycast(ray, out hitInfo, tolerance * 2f);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		platformSurface = null;
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		platformSurface = null;
		base.owner = null;
		base.OnRecycle();
	}
}
