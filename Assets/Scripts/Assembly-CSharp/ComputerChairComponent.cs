using System.Collections.Generic;
using UnityEngine;

public class ComputerChairComponent : ChairComponent
{
	private bool _isBound;

	public override void OnActive()
	{
		base.OnActive();
		ClearChairData();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		_isBound = false;
		config = null;
		sitPosTrans = null;
		if (!(obj == null))
		{
			Transform part = obj.GetPart(EUnitPartType.Part1);
			Transform part2 = obj.GetPart(EUnitPartType.Part2);
			Transform part3 = obj.GetPart(EUnitPartType.Part3);
			if (!(part == null) && !(part2 == null) && !(part3 == null))
			{
				config = obj.GetComponentInParent<TableConfig>();
				openPos = part.position;
				closePos = part2.position;
				sitPosTrans = part3;
				_targetPos = (isSitted ? openPos : closePos);
				_isBound = true;
				base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
			}
		}
	}

	public override void GetInterectShow(ref List<InterectData> interectDatas)
	{
		interectDatas.Clear();
		if (_isBound && !isSitted && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
		{
			base.GetInterectShow(ref interectDatas);
		}
	}

	public override void Interect(eCmdType cmdType, eClickType eClickType, float holdTime)
	{
		if (_isBound && !isSitted && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
		{
			base.Interect(cmdType, eClickType, holdTime);
		}
	}

	public override void UnitStand()
	{
		Unit unit = sitter;
		base.UnitStand();
		if (unit != null && unit.currentSitUnit == base.owner)
		{
			unit.lastSitUnit = base.owner;
			unit.currentSitUnit = null;
		}
	}

	public override void OnFixedUpdate(float iDt)
	{
		if (_isBound && base.owner != null && !(base.owner.transform == null))
		{
			MoveChairTowardsTarget(iDt);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		ClearChairData();
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		ClearChairData();
		base.owner = null;
	}

	private void ClearChairData()
	{
		_isBound = false;
		config = null;
		playerAnimTrans = null;
		sitPosTrans = null;
		npcSitPosTrans = null;
		sitter = null;
		isSitted = false;
		closePos = Vector3.zero;
		openPos = Vector3.zero;
		_targetPos = Vector3.zero;
	}
}
