using UnityEngine;

public class ToiletDrawerComponent : DrawerComponent
{
	private Transform cover;

	private Vector3 openLocalPosition;

	private Vector3 closedLocalPosition;

	private bool hasMovementParts;

	private bool? settledOpenState;

	internal override bool ShouldRunFixedUpdate
	{
		get
		{
			if (hasMovementParts)
			{
				return settledOpenState != openState;
			}
			return false;
		}
	}

	protected override void BindMovementParts(ObjectModel obj)
	{
		ClearMovementParts();
		cover = obj.GetPart(EUnitPartType.Part1);
		Transform part = obj.GetPart(EUnitPartType.Part2);
		Transform part2 = obj.GetPart(EUnitPartType.Part3);
		if (cover == null || cover.parent == null || part == null || part2 == null)
		{
			Debug.LogError($"抽屉 {base.owner.UID} 的移动节点配置不完整：Part1 为盖板，Part2 为打开位置，Part3 为关闭位置。", obj);
			return;
		}
		openLocalPosition = cover.parent.InverseTransformPoint(part.position);
		closedLocalPosition = cover.parent.InverseTransformPoint(part2.position);
		hasMovementParts = true;
		settledOpenState = openState;
		cover.localPosition = (openState ? openLocalPosition : closedLocalPosition);
	}

	public override void OnFixedUpdate(float iDt)
	{
		if (hasMovementParts && !(cover == null))
		{
			Vector3 vector = (openState ? openLocalPosition : closedLocalPosition);
			Vector3 vector2 = Vector3.Lerp(cover.localPosition, vector, iDt * 5f);
			if ((vector2 - vector).sqrMagnitude < 1E-06f)
			{
				vector2 = vector;
				settledOpenState = openState;
			}
			else
			{
				settledOpenState = null;
			}
			cover.localPosition = vector2;
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		if (hasMovementParts && cover != null)
		{
			cover.localPosition = closedLocalPosition;
		}
		ClearMovementParts();
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		ClearMovementParts();
		base.OnRecycle();
	}

	private void ClearMovementParts()
	{
		cover = null;
		openLocalPosition = Vector3.zero;
		closedLocalPosition = Vector3.zero;
		hasMovementParts = false;
		settledOpenState = null;
	}
}
