using UnityEngine;

public class TransformData : IUnitData
{
	public Vector3 Position;

	public Vector3 Rotation;

	public Vector3 HeadRotation;

	protected override void OnRecycle()
	{
		Position = Vector3.zero;
		Rotation = Vector3.zero;
		HeadRotation = Vector3.zero;
	}
}
