using UnityEngine;

public sealed class GroundItemMovementComponent : UnitComponent
{
	private static readonly int PlayerBodyLayers = LayerMask.GetMask("Player", "PlayerSelf");

	private bool isThrowing;

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		RefreshCollisionLayers();
	}

	internal void SetThrowing(bool throwing)
	{
		if (isThrowing != throwing)
		{
			isThrowing = throwing;
			RefreshCollisionLayers();
		}
	}

	internal void RefreshCollisionLayers()
	{
		if (base.owner.model != null)
		{
			base.owner.model.SetSolidColliderExclusions(PlayerBodyLayers, !isThrowing);
			MountingPointDataNet mountingPointDataNet = base.owner.GetData<RoleData>()?.NetData.MountingPointNet ?? default(MountingPointDataNet);
			CampusGateLayoutComponent.ActiveLayout?.SetLooseItem(base.owner.model, mountingPointDataNet.MountingUID == 0L && !mountingPointDataNet.IsKinematic && !mountingPointDataNet.IsTrigger);
			CampusTrafficDropCollisions.SetDrop(base.owner.model, mountingPointDataNet.MountingUID == 0L && (mountingPointDataNet.IgnoreCampusTraffic || base.owner.ID == 6124));
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		obj.SetSolidColliderExclusions(PlayerBodyLayers, exclude: false);
		CampusGateLayoutComponent.ActiveLayout?.SetLooseItem(obj, loose: false);
		CampusTrafficDropCollisions.SetDrop(obj, ignore: false);
		base.OnDisBindObj(obj);
	}

	public override void OnRecycle()
	{
		isThrowing = false;
		base.owner = null;
		base.OnRecycle();
	}
}
