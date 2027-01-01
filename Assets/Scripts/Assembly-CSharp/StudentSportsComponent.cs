using UnityEngine;

public class StudentSportsComponent : UnitComponent
{
	private bool applying;

	private string animationBool;

	public SportsEquipmentComponent Equipment { get; private set; }

	public void Request(SportsEquipmentComponent equipment, bool enter)
	{
		if (equipment != null && base.owner.isLocalPlayer)
		{
			SportsEquipmentRequest_C2S sportsEquipmentRequest_C2S = new SportsEquipmentRequest_C2S
			{
				equipmentUID = equipment.owner.UID,
				playerUID = base.owner.UID,
				expectedVersion = equipment.Version,
				enter = enter
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSportsEquipmentRequest(null, sportsEquipmentRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(sportsEquipmentRequest_C2S);
			}
		}
	}

	public void ApplyEquipment(SportsEquipmentComponent equipment)
	{
		if (equipment.Ready && !(base.owner.transform == null) && !base.owner.IsBeControlled() && !base.owner.IsDead && (Equipment != equipment || base.owner.CurState() != 106))
		{
			base.owner.GetComponent<CameraComponent>()?.CaptureSportsCameraEntry();
			Equipment = equipment;
			animationBool = equipment.Config.animationBool;
			applying = true;
			base.owner.GetComponent<FsmComponent>()?.ForceRestoreState(106);
			applying = false;
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim(animationBool, ESyncAnimType.Bool, "true");
			Transform actPos = equipment.ActPos;
			base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(actPos.position, actPos.eulerAngles);
			base.owner.SetPosition(actPos.position);
			base.owner.SetRotation(actPos.eulerAngles);
			base.owner.GetComponent<CameraComponent>()?.ResetCameraRotation();
		}
	}

	public bool HandleInput(eCmdType command, eClickType click)
	{
		if (Equipment == null)
		{
			return false;
		}
		if (command == eCmdType.Jump && click == eClickType.Release)
		{
			Request(Equipment, enter: false);
		}
		if (command != eCmdType.Jump && command != eCmdType.Crawl)
		{
			return command == eCmdType.Ctrl;
		}
		return true;
	}

	public void ClearEquipment(SportsEquipmentComponent equipment, bool normalExit, Vector3 position)
	{
		if (Equipment != equipment)
		{
			return;
		}
		bool num = base.owner.CurState() == 106;
		if (num)
		{
			base.owner.GetComponent<CameraComponent>()?.CaptureSportsCameraExit();
		}
		ClearAnimation();
		Equipment = null;
		if (num)
		{
			applying = true;
			base.owner.GetComponent<FsmComponent>()?.ForceRestoreState(0);
			applying = false;
			if (base.owner.isLocalPlayer)
			{
				base.owner.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: false);
			}
			if (normalExit)
			{
				Vector3 vector = new Vector3(0f, base.owner.GetComponent<CameraComponent>()?.GetViewWorldYaw() ?? base.owner.transform.eulerAngles.y, 0f);
				base.owner.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(position, vector);
				base.owner.SetPosition(position);
				base.owner.SetRotation(vector);
				base.owner.GetComponent<CameraComponent>()?.AlignReleasedView(vector.y);
			}
		}
	}

	public void OnExerciseExit(int next)
	{
		if (!applying)
		{
			SportsEquipmentComponent equipment = Equipment;
			equipment?.RetryOccupant(base.owner.UID);
			if (equipment != null)
			{
				base.owner.GetComponent<CameraComponent>()?.CaptureSportsCameraExit();
			}
			Equipment = null;
			ClearAnimation();
			if (base.owner.isLocalPlayer && next != 102)
			{
				base.owner.GetComponent<ForceComponent>()?.SetKinematic(isKinematic: false);
			}
			if (NetRuntime.IsServer)
			{
				equipment?.Release(base.owner.UID);
			}
		}
	}

	private void ClearAnimation()
	{
		if (!string.IsNullOrEmpty(animationBool))
		{
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim(animationBool, ESyncAnimType.Bool, "false");
		}
		animationBool = null;
	}

	public override void OnResetData()
	{
		if (Equipment != null)
		{
			Equipment.RetryOccupant(base.owner.UID);
			ClearEquipment(Equipment, normalExit: false, default);
		}
		base.OnResetData();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		OnExerciseExit(0);
		base.OnDisBindObj(obj);
	}

	public override void OnPassive()
	{
		OnExerciseExit(0);
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		Equipment = null;
		animationBool = null;
		applying = false;
		base.owner = null;
		base.OnRecycle();
	}
}
