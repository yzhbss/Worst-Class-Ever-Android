using UnityEngine;

public class LocomotionComponent : UnitComponent
{
	private TransformData mTransformData;

	private RoleData mRoleData;

	private Transform sceneTransform;

	private Quaternion sampledRotation;

	private Vector3 sampledEulerAngles;

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (base.owner.IsOnCampusShelf)
			{
				return base.owner.transform?.hasChanged ?? false;
			}
			Transform transform = sceneTransform;
			if ((object)transform == null || CampusGateLayoutComponent.ActiveLayout == null)
			{
				if (!base.HasInactiveModel)
				{
					return true;
				}
				transform = base.owner.transform;
			}
			else if (base.owner.model == null)
			{
				return false;
			}
			if (mTransformData == null && mRoleData == null)
			{
				return false;
			}
			transform.GetPositionAndRotation(out var position, out var rotation);
			Vector3 eulerAngles = GetEulerAngles(rotation);
			if (mTransformData == null || (position.Equals(mTransformData.Position) && eulerAngles.Equals(mTransformData.Rotation)))
			{
				if (mRoleData != null)
				{
					if (position.Equals(mRoleData.NetData.Position))
					{
						return !eulerAngles.Equals(mRoleData.NetData.Rotation);
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	public override void Init(Unit unit)
	{
		base.Init(unit);
		mTransformData = base.owner.GetData<TransformData>();
		mRoleData = base.owner.GetData<RoleData>();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		Transform transform = base.owner.transform;
		sceneTransform = ((obj is AutoSyncObject) ? transform : null);
		if (transform != null)
		{
			transform.position = mTransformData.Position;
			transform.eulerAngles = mTransformData.Rotation;
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		sceneTransform = null;
		base.OnDisBindObj(obj);
	}

	public void SetPosition(Vector3 position)
	{
		if (base.owner.transform != null && base.owner.transform.position != position)
		{
			base.owner.transform.position = position;
			RoleData roleData = mRoleData;
			if (roleData != null && roleData.NetData.ToiletFoodLeftovers)
			{
				base.owner.GetComponent<ToiletFoodComponent>()?.OnLooseItemMoved(position);
			}
		}
		if (mTransformData != null)
		{
			mTransformData.Position = position;
			if (base.owner.IsOnCampusShelf && base.owner.transform != null)
			{
				base.owner.transform.hasChanged = true;
			}
		}
	}

	public void SetRotation(Vector3 rotation)
	{
		if (base.owner.transform != null && base.owner.transform.eulerAngles != rotation)
		{
			base.owner.transform.eulerAngles = rotation;
		}
		if (mTransformData != null)
		{
			mTransformData.Rotation = rotation;
			if (base.owner.IsOnCampusShelf && base.owner.transform != null)
			{
				base.owner.transform.hasChanged = true;
			}
		}
	}

	internal void RecordHeadRotation(Vector3 rotation)
	{
		if (!base.owner.IsStun)
		{
			mTransformData.HeadRotation = rotation;
		}
	}

	public void SetHeadRotation(Vector3 rotation)
	{
		if (!base.owner.IsStun)
		{
			Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
			if (partRoot != null && partRoot.eulerAngles != rotation)
			{
				partRoot.eulerAngles = rotation;
			}
			mTransformData.HeadRotation = rotation;
		}
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		mTransformData = null;
		mRoleData = null;
		sceneTransform = null;
	}

	private Vector3 GetEulerAngles(Quaternion rotation)
	{
		if (!rotation.Equals(sampledRotation))
		{
			sampledRotation = rotation;
			sampledEulerAngles = rotation.eulerAngles;
		}
		return sampledEulerAngles;
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		Transform transform = base.owner.transform;
		if (!(transform == null) && (mTransformData != null || mRoleData != null))
		{
			transform.GetPositionAndRotation(out var position, out var rotation);
			Vector3 eulerAngles = GetEulerAngles(rotation);
			if (mTransformData != null)
			{
				mTransformData.Position = position;
				mTransformData.Rotation = eulerAngles;
			}
			if (mRoleData != null)
			{
				mRoleData.NetData.Position = position;
				mRoleData.NetData.Rotation = eulerAngles;
			}
			if (base.owner.IsOnCampusShelf)
			{
				transform.hasChanged = false;
			}
		}
	}
}
