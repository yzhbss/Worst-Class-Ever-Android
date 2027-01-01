using cfg;

public class RoleDataComponent : UnitComponent
{
	private RoleData mRoleData;

	public override void Init(Unit owner)
	{
		base.Init(owner);
		InitAttrs();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		UnInitAttrs();
	}

	private void InitAttrs()
	{
		mRoleData = base.owner.GetData<RoleData>();
		mRoleData.UnitTable = Tables.TbUnit.Get(base.owner.ID);
		MonoSingletonT<UnitManager>.Instance.RegisterNpcTarget(base.owner);
	}

	private void UnInitAttrs()
	{
		mRoleData = null;
	}
}
