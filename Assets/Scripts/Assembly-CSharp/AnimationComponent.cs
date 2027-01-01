using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class AnimationComponent : UnitComponent
{
	private List<AnimCrossFadeData> crossList;

	public Animator animator;

	private bool _isPutting;

	private int holdItemLayer = -1;

	private int sitActionLayer = -1;

	private int campusHoldLayer = -1;

	private PliersCrawlGrip crawlGrip;

	private static readonly int TwoHandsCrawlHash = Animator.StringToHash("HoldItem.TwoHandsCrawl");

	private static readonly int HasHeldItemHash = Animator.StringToHash("HasHeldItem");

	private static readonly int StunHash = Animator.StringToHash("Stun");

	private static readonly int CaughtHash = Animator.StringToHash("Caught");

	private static readonly int PunishedHash = Animator.StringToHash("Punished");

	private static readonly int HoldPoseHash = Animator.StringToHash("HoldPose");

	private static readonly int ArtPenHash = Animator.StringToHash("ArtPen");

	internal static readonly int ArtDrawSpeedHash = Animator.StringToHash("ArtDrawSpeed");

	internal static readonly int IsMovingHash = Animator.StringToHash("IsMoving");

	private ulong heldAnimationItemUID;

	private string heldSingleHandParameter;

	private readonly Dictionary<(int hash, ESyncAnimType type), (int integer, float number, bool boolean)> sentParameters = new Dictionary<(int, ESyncAnimType), (int, float, bool)>();

	private float? sentSpeed;

	private readonly Dictionary<(int hash, ESyncAnimType type), (int integer, float number, bool boolean)> pendingParameters = new Dictionary<(int, ESyncAnimType), (int, float, bool)>();

	internal bool HasArtPen { get; private set; }

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (pendingParameters.Count == 0)
			{
				if (holdItemLayer >= 0)
				{
					if (base.HasInactiveModel)
					{
						if (animator != null)
						{
							return animator.isInitialized;
						}
						return false;
					}
					return true;
				}
				return false;
			}
			return true;
		}
	}

	public override void Init(Unit owner)
	{
		base.Init(owner);
		pendingParameters.Clear();
		crossList = new List<AnimCrossFadeData>();
	}

	public override void OnPassive()
	{
		base.OnPassive();
		crawlGrip?.SetActive(active: false);
		pendingParameters.Clear();
		crossList.Clear();
		sentParameters.Clear();
		sentSpeed = null;
		heldAnimationItemUID = 0uL;
		heldSingleHandParameter = null;
		if (animator != null && campusHoldLayer >= 0)
		{
			animator.SetLayerWeight(campusHoldLayer, 0f);
		}
		if (animator != null && holdItemLayer >= 0)
		{
			animator.SetBool(HasHeldItemHash, value: false);
			animator.SetInteger("HoldPose", 0);
			animator.SetLayerWeight(holdItemLayer, 0f);
		}
	}

	public override void OnResetData()
	{
		base.OnResetData();
		crawlGrip?.SetActive(active: false);
		pendingParameters.Clear();
		heldAnimationItemUID = 0uL;
		heldSingleHandParameter = null;
		if (!(animator == null) && base.owner.IsStudent)
		{
			PlayAnim("IsArtSeat", ESyncAnimType.Bool, "false");
			PlayAnim("ArtPen", ESyncAnimType.Int, "0");
			PlayAnim("IsToilet", ESyncAnimType.Bool, "false");
			PlayAnim("TakePlunger", ESyncAnimType.Bool, "false");
			PlayAnim("PlungerAct", ESyncAnimType.Bool, "false");
			PlayAnim("BroomAct", ESyncAnimType.Bool, "false");
			PlayAnim("TakeBroom", ESyncAnimType.Bool, "false");
			ResetStudentActionLayer("ToiletArmLayer", "Empty");
			ResetStudentActionLayer("ToiletActionLayer");
			ResetStudentActionLayer("ToiletSitLayer");
			if (campusHoldLayer >= 0)
			{
				animator.SetLayerWeight(campusHoldLayer, 0f);
			}
			if (holdItemLayer >= 0)
			{
				PlayAnim("HasHeldItem", ESyncAnimType.Bool, "false");
				PlayAnim("HoldPose", ESyncAnimType.Int, "0");
				animator.SetLayerWeight(holdItemLayer, 0f);
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		ReleaseCrawlGrip();
		animator = obj.GetComponentInChildren<Animator>(includeInactive: true);
		animatorRetryAt = 0f;
		animatorRetryLogged = false;
		if (animator != null)
		{
			// Android 移植：强制 AlwaysAnimate 防止包围盒剔除导致角色停帧；
			// 若控制器缺失/未初始化，尝试修复并 Rebind（男老师模型出现过整套动画不播）。
			try
			{
				PortTeacherAnimPack.Ensure(animator, obj.gameObject);
				animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
				if (animator.runtimeAnimatorController == null)
				{
					TryFixRuntimeController(animator, obj.gameObject);
				}
				if (animator.runtimeAnimatorController != null && !animator.isInitialized)
				{
					animator.Rebind();
				}
			}
			catch (System.Exception)
			{
			}
		}
		HasArtPen = false;
		sentParameters.Clear();
		sentSpeed = null;
		holdItemLayer = ((animator != null) ? animator.GetLayerIndex("HoldItem") : (-1));
		campusHoldLayer = ((base.owner.IsStudent && holdItemLayer >= 0) ? animator.GetLayerIndex("CampusStandHold") : (-1));
		if (campusHoldLayer >= 0)
		{
			animator.SetLayerWeight(campusHoldLayer, 0f);
		}
		sitActionLayer = ((animator != null) ? animator.GetLayerIndex("SitAction") : (-1));
		if (holdItemLayer >= 0)
		{
			animator.SetLayerWeight(holdItemLayer, 0f);
		}
		AnimEventHandler componentInChildren = obj.GetComponentInChildren<AnimEventHandler>();
		if (componentInChildren != null)
		{
			componentInChildren.BindUnit(base.owner);
		}
		ApplyPendingParameters();
	}

	private float animatorRetryAt;

	private bool animatorRetryLogged;

	private static readonly Dictionary<string, RuntimeAnimatorController> s_ctrlCache = new Dictionary<string, RuntimeAnimatorController>();

	/// <summary>Animator 的 runtimeAnimatorController 丢失时，从已加载资源里按模型名找控制器兜底。</summary>
	private static void TryFixRuntimeController(Animator target, GameObject model)
	{
		if (target == null || model == null) return;
		string modelName = model.name;
		string ctrlName = null;
		if (modelName.IndexOf("Teacher2", System.StringComparison.OrdinalIgnoreCase) >= 0) ctrlName = "TeacherAnim2";
		else if (modelName.IndexOf("Teacher", System.StringComparison.OrdinalIgnoreCase) >= 0) ctrlName = "TeacherAnim";
		else if (modelName.IndexOf("Player", System.StringComparison.OrdinalIgnoreCase) >= 0) ctrlName = "PlayerAnim";
		if (ctrlName == null) return;
		RuntimeAnimatorController ctrl;
		if (!s_ctrlCache.TryGetValue(ctrlName, out ctrl) || ctrl == null)
		{
			RuntimeAnimatorController[] all = Resources.FindObjectsOfTypeAll<RuntimeAnimatorController>();
			for (int i = 0; i < all.Length; i++)
			{
				if (all[i] != null && all[i].name == ctrlName) { ctrl = all[i]; break; }
			}
			if (ctrl == null)
			{
				foreach (AssetBundle b in AssetBundle.GetAllLoadedAssetBundles())
				{
					if (b == null) continue;
					RuntimeAnimatorController[] arr;
					try { arr = b.LoadAllAssets<RuntimeAnimatorController>(); }
					catch { arr = null; }
					if (arr == null) continue;
					for (int j = 0; j < arr.Length; j++)
					{
						if (arr[j] != null && arr[j].name == ctrlName) { ctrl = arr[j]; break; }
					}
					if (ctrl != null) break;
				}
			}
			s_ctrlCache[ctrlName] = ctrl;
		}
		if (ctrl != null) target.runtimeAnimatorController = ctrl;
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		base.OnDisBindObj(obj);
		ReleaseCrawlGrip();
		HasArtPen = false;
		pendingParameters.Clear();
		animator = null;
		holdItemLayer = -1;
		sitActionLayer = -1;
		campusHoldLayer = -1;
	}

	public override void OnRecycle()
	{
		base.OnRecycle();
		ReleaseCrawlGrip();
		pendingParameters.Clear();
		sentParameters.Clear();
		sentSpeed = null;
		crossList?.Clear();
		animator = null;
		holdItemLayer = -1;
		sitActionLayer = -1;
		campusHoldLayer = -1;
		heldAnimationItemUID = 0uL;
		heldSingleHandParameter = null;
		_isPutting = false;
		base.owner = null;
	}

	public void ApplyNetworkAnimation(int paramHash, ESyncAnimType type, int intValue, float floatValue, bool boolValue, bool clearBeforeAct)
	{
		if (base.owner == null || !base.owner.isActived || !base.IsActive || base.owner.isLocal || base.owner.IsDead || BroomComponent.IsAnimationBlockedDuringBreak(base.owner, paramHash, type, boolValue))
		{
			return;
		}
		if (IsPersistentParameter(type) && (animator == null || !animator.isInitialized))
		{
			if (paramHash == ArtPenHash && type == ESyncAnimType.Int && intValue != 2)
			{
				pendingParameters.Remove((ArtDrawSpeedHash, ESyncAnimType.Float));
			}
			pendingParameters[(paramHash, type)] = (intValue, floatValue, boolValue);
			return;
		}
		if (paramHash == IsMovingHash && type == ESyncAnimType.Bool && base.owner.UnitSubType == EUnitSubType.Student_NPC)
		{
			SyncTransformComponet component = base.owner.GetComponent<SyncTransformComponet>();
			if (component != null && component.TryDeferNpcMoveStop(boolValue, NetworkClient.connection?.remoteTimeStamp ?? 0.0))
			{
				return;
			}
		}
		PlayAnim(paramHash, type, intValue, floatValue, boolValue, autoExit: false, clearBeforeAct);
	}

	private void ApplyPendingParameters()
	{
		if (pendingParameters.Count == 0)
		{
			return;
		}
		if (base.owner == null || !base.owner.isActived || !base.IsActive || base.owner.isLocal || base.owner.IsDead)
		{
			pendingParameters.Clear();
		}
		else
		{
			if (animator == null || !animator.isInitialized)
			{
				return;
			}
			Dictionary<(int, ESyncAnimType), (int, float, bool)> dictionary = new Dictionary<(int, ESyncAnimType), (int, float, bool)>(pendingParameters);
			pendingParameters.Clear();
			foreach (KeyValuePair<(int, ESyncAnimType), (int, float, bool)> item in dictionary)
			{
				PlayAnim(item.Key.Item1, item.Key.Item2, item.Value.Item1, item.Value.Item2, item.Value.Item3);
			}
		}
	}

	public void PlayHoldItemAnim(Unit item, bool holding, string singleHandParameter = "TakeFood")
	{
		if (!(animator == null))
		{
			ItemHoldPoseConfig itemHoldPoseConfig = ((item?.gameObject != null) ? item.gameObject.GetComponent<ItemHoldPoseConfig>() : null);
			bool flag = holdItemLayer >= 0 && itemHoldPoseConfig != null && itemHoldPoseConfig.holdPose == ItemHoldPose.TwoHands;
			heldAnimationItemUID = ((holding && !flag && item != null) ? item.UID : 0);
			heldSingleHandParameter = ((holding && !flag) ? singleHandParameter : null);
			if (!holding || !flag)
			{
				ClearHoldItemAnim();
				PlayAnimSync(singleHandParameter, ESyncAnimType.Bool, holding.ToString());
			}
			else
			{
				PlayAnimSync(singleHandParameter, ESyncAnimType.Bool, "false");
				PlayAnimSync("HoldPose", ESyncAnimType.Int, 1.ToString());
				PlayAnimSync("HasHeldItem", ESyncAnimType.Bool, "true");
			}
		}
	}

	public void RestoreSeatedHoldAnim()
	{
		if (base.owner.isLocal && !string.IsNullOrEmpty(heldSingleHandParameter))
		{
			Unit unit = base.owner.GetComponent<StudentItemUseComponent>()?.currentHoldUnit;
			if (unit != null && unit.isActived && !unit.IsDead && unit.UID == heldAnimationItemUID)
			{
				PlayAnimSync(heldSingleHandParameter, ESyncAnimType.Bool, "true");
			}
		}
	}

	public void ClearHoldItemAnim()
	{
		if (animator != null && holdItemLayer >= 0 && animator.GetBool(HasHeldItemHash))
		{
			PlayAnimSync("HasHeldItem", ESyncAnimType.Bool, "false");
		}
	}

	public override void OnUpdate(float dt)
	{
		if (animator != null && !animator.isInitialized && Time.unscaledTime >= animatorRetryAt)
		{
			animatorRetryAt = Time.unscaledTime + 1f;
				try
				{
					if (base.owner != null && base.owner.model != null)
					{
						PortTeacherAnimPack.Ensure(animator, base.owner.model.gameObject);
					}
					if (animator.runtimeAnimatorController == null && base.owner != null && base.owner.model != null)
					{
						TryFixRuntimeController(animator, base.owner.model.gameObject);
					}
					if (animator.runtimeAnimatorController != null)
					{
						animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
						animator.Rebind();
						animator.Update(0f);
						if (!animatorRetryLogged)
						{
							animatorRetryLogged = true;
						}
					}
				}
			catch (System.Exception)
			{
			}
		}
		ApplyPendingParameters();
		if (animator == null || !animator.isInitialized || holdItemLayer < 0)
		{
			crawlGrip?.SetActive(active: false);
			return;
		}
		bool flag = animator.GetBool(HasHeldItemHash);
		float layerWeight = animator.GetLayerWeight(holdItemLayer);
		int num;
		if (campusHoldLayer >= 0 && CampusGateLayoutComponent.ActiveLayout != null)
		{
			EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
			if ((curState == EClassroomState.Prepare || curState == EClassroomState.Classing) && !base.owner.GetData<RoleData>().NetData.IsCrawling)
			{
				num = (HasCampusHandItem() ? 1 : 0);
				goto IL_00a5;
			}
		}
		num = 0;
		goto IL_00a5;
		IL_00a5:
		bool flag2 = (byte)num != 0;
		float num2 = ((campusHoldLayer >= 0) ? animator.GetLayerWeight(campusHoldLayer) : 0f);
		if (!flag && layerWeight == 0f && !flag2 && num2 == 0f)
		{
			return;
		}
		if (base.owner.IsDead || base.owner.IsStun || base.owner.BodyActionsBlocked || base.owner.BedBlocksItems || animator.GetBool(StunHash) || animator.GetBool(CaughtHash) || animator.GetBool(PunishedHash))
		{
			crawlGrip?.SetActive(active: false);
			if (layerWeight != 0f)
			{
				animator.SetLayerWeight(holdItemLayer, 0f);
			}
			if (num2 != 0f)
			{
				animator.SetLayerWeight(campusHoldLayer, 0f);
			}
			return;
		}
		bool flag3 = false;
		if (sitActionLayer >= 0)
		{
			flag3 = IsHandAction(animator.GetCurrentAnimatorStateInfo(sitActionLayer));
			if (animator.IsInTransition(sitActionLayer))
			{
				flag3 |= IsHandAction(animator.GetNextAnimatorStateInfo(sitActionLayer));
			}
		}
		float num3 = ((flag2 && !flag3) ? Mathf.MoveTowards(num2, 1f, dt / 0.12f) : 0f);
		if (num2 != num3)
		{
			animator.SetLayerWeight(campusHoldLayer, num3);
		}
		bool flag4 = animator.GetInteger(HoldPoseHash) == 1;
		float target = (((flag & flag4) && !flag3) ? 1f : 0f);
		float num4 = (flag3 ? 0f : Mathf.MoveTowards(layerWeight, target, dt / 0.12f));
		if (num4 != layerWeight)
		{
			animator.SetLayerWeight(holdItemLayer, num4);
		}
		bool flag5 = ((num4 > 0f) & flag4) && (animator.GetCurrentAnimatorStateInfo(holdItemLayer).fullPathHash == TwoHandsCrawlHash || (animator.IsInTransition(holdItemLayer) && animator.GetNextAnimatorStateInfo(holdItemLayer).fullPathHash == TwoHandsCrawlHash));
		if (flag5 && crawlGrip == null)
		{
			crawlGrip = new PliersCrawlGrip(animator);
		}
		crawlGrip?.SetActive(flag5);
	}

	private bool HasCampusHandItem()
	{
		IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(base.owner.UID);
		for (int i = 0; i < mountedUnits.Count; i++)
		{
			Unit unit = mountedUnits[i];
			if (unit.isActived && !unit.IsDead && !unit.backNextFrame)
			{
				EUnitPartType mountingPoint = unit.GetData<RoleData>().NetData.MountingPointNet.MountingPoint;
				if (CampusCarriedItems.IsCarriedInHand(unit, mountingPoint))
				{
					return unit.UnitSubType != EUnitSubType.Pliers;
				}
			}
		}
		return false;
	}

	private void ReleaseCrawlGrip()
	{
		crawlGrip?.Release();
		crawlGrip = null;
	}

	private static bool IsHandAction(AnimatorStateInfo state)
	{
		if (!state.IsName("SitAction.Throw") && !state.IsName("SitAction.DrawerOpen"))
		{
			return state.IsName("SitAction.DrawerClose");
		}
		return true;
	}

	public void PlayAnim(string param, ESyncAnimType paramType = ESyncAnimType.Trigger, string paramValue = "", bool loop = false, bool imm = true, float delay = 0f, float speed = 1f, bool autoExit = false, bool clearBeforeAct = true)
	{
		if (!(animator == null))
		{
			int paramHash = Animator.StringToHash(param);
			if (!TryParseAnimationValue(paramType, paramValue, out var intValue, out var floatValue, out var boolValue))
			{
				DebugUtil.LogE($"param :{param},paramType:{paramType}错误");
			}
			else
			{
				PlayAnim(paramHash, paramType, intValue, floatValue, boolValue, autoExit, clearBeforeAct);
			}
		}
	}

	public void PlayAnim(int paramHash, ESyncAnimType type, int intValue = 0, float floatValue = 0f, bool boolValue = false, bool autoExit = false, bool clearBeforeAct = true)
	{
		if (animator == null)
		{
			return;
		}
		pendingParameters.Remove((paramHash, type));
		if (clearBeforeAct && type == ESyncAnimType.Trigger)
		{
			animator.ResetTrigger(paramHash);
		}
		if (IsPersistentParameter(type) && sentParameters.TryGetValue((paramHash, type), out (int, float, bool) value) && !value.Equals((intValue, floatValue, boolValue)))
		{
			sentParameters.Remove((paramHash, type));
		}
		switch (type)
		{
		case ESyncAnimType.Trigger:
			animator.SetTrigger(paramHash);
			break;
		case ESyncAnimType.Bool:
			animator.SetBool(paramHash, boolValue);
			break;
		case ESyncAnimType.Float:
			animator.SetFloat(paramHash, (paramHash == ArtDrawSpeedHash) ? Mathf.Max(1f, floatValue) : floatValue);
			break;
		case ESyncAnimType.Int:
			animator.SetInteger(paramHash, intValue);
			if (paramHash == ArtPenHash)
			{
				if (HasArtPen && intValue != 2)
				{
					animator.SetFloat(ArtDrawSpeedHash, 1f);
					sentParameters.Remove((ArtDrawSpeedHash, ESyncAnimType.Float));
				}
				HasArtPen = intValue != 0;
			}
			break;
		case ESyncAnimType.State:
			animator.Play(paramHash, 0, 0f);
			break;
		}
	}

	private static bool IsPersistentParameter(ESyncAnimType type)
	{
		if (type != ESyncAnimType.Bool && type != ESyncAnimType.Int)
		{
			return type == ESyncAnimType.Float;
		}
		return true;
	}

	public static bool TryPlayStateOnLayer(Animator target, int layerIndex, int stateHash)
	{
		return TryPlayStateOnLayer(target, layerIndex, stateHash, 0f);
	}

	public static bool TryPlayStateOnLayer(Animator target, int layerIndex, int stateHash, float startSeconds)
	{
		if (!IsAnimationLayerAvailable(target, layerIndex) || !target.HasState(layerIndex, stateHash))
		{
			return false;
		}
		target.PlayInFixedTime(stateHash, layerIndex, startSeconds);
		return true;
	}

	public static bool TrySetLayerWeight(Animator target, int layerIndex, float weight)
	{
		if (!IsAnimationLayerAvailable(target, layerIndex))
		{
			return false;
		}
		target.SetLayerWeight(layerIndex, Mathf.Clamp01(weight));
		return true;
	}

	private static bool IsAnimationLayerAvailable(Animator target, int layerIndex)
	{
		if (target != null && target.runtimeAnimatorController != null && target.isInitialized && layerIndex >= 0)
		{
			return layerIndex < target.layerCount;
		}
		return false;
	}

	internal void SetArtPenPose(ArtPenPose pose)
	{
		int num = (int)pose;
		PlayAnimSync("ArtPen", ESyncAnimType.Int, num.ToString());
	}

	public void PlayAnimSync(string param, ESyncAnimType type = ESyncAnimType.Trigger, string paramValue = "", bool autoExit = false, bool clearBeforeAct = true)
	{
		if (!(animator == null))
		{
			int paramHash = Animator.StringToHash(param);
			if (TryParseAnimationValue(type, paramValue, out var intValue, out var floatValue, out var boolValue))
			{
				PlayAnimSync(paramHash, type, intValue, floatValue, boolValue, autoExit, clearBeforeAct);
			}
		}
	}

	internal void SetArtDrawSpeed(float multiplier)
	{
		if (animator != null)
		{
			PlayAnimSync(ArtDrawSpeedHash, ESyncAnimType.Float, 0, multiplier, boolValue: false, autoExit: false, clearBeforeAct: true);
		}
	}

	private void PlayAnimSync(int paramHash, ESyncAnimType type, int intValue, float floatValue, bool boolValue, bool autoExit, bool clearBeforeAct)
	{
		PlayAnim(paramHash, type, intValue, floatValue, boolValue, autoExit, clearBeforeAct);
		if (!NetRuntime.IsConnected)
		{
			return;
		}
		bool flag = IsPersistentParameter(type);
		if (!flag || !sentParameters.ContainsKey((paramHash, type)))
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				ChangeAnimationResponse_S2C message = new ChangeAnimationResponse_S2C
				{
					UnitUID = base.owner.UID,
					ParamHash = paramHash,
					ParamType = type,
					IntValue = intValue,
					FloatValue = floatValue,
					BoolValue = boolValue,
					ClearBeforeAct = clearBeforeAct
				};
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else
			{
				ChangeAnimationRequest_C2S message2 = new ChangeAnimationRequest_C2S
				{
					UnitUID = base.owner.UID,
					ParamHash = paramHash,
					ParamType = type,
					IntValue = intValue,
					FloatValue = floatValue,
					BoolValue = boolValue,
					ClearBeforeAct = clearBeforeAct
				};
				MonoSingletonT<RoomManager>.Instance.SendToServer(message2);
			}
			if (flag)
			{
				sentParameters[(paramHash, type)] = (intValue, floatValue, boolValue);
			}
		}
	}

	public void PlayCrossFade(string stateName, float duration = 0.1f)
	{
		if (!(animator == null))
		{
			animator.CrossFade(stateName, duration);
		}
	}

	public void PlayCrossFadeSync(string stateName, float duration = 0.1f)
	{
		PlayCrossFade(stateName, duration);
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			ChangeAnimCrossFadeMessageResponse_S2C message = new ChangeAnimCrossFadeMessageResponse_S2C
			{
				unitUID = base.owner.UID,
				stateID = stateName,
				duration = duration
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		else
		{
			ChangeAnimCrossFadeMessageRequest_C2S message2 = new ChangeAnimCrossFadeMessageRequest_C2S
			{
				unitUID = base.owner.UID,
				stateID = stateName,
				duration = duration
			};
			MonoSingletonT<RoomManager>.Instance.SendToServer(message2);
		}
	}

	public bool IsCurClipPlayComplete()
	{
		return false;
	}

	private bool TryParseAnimationValue(ESyncAnimType type, string paramValue, out int intValue, out float floatValue, out bool boolValue)
	{
		intValue = 0;
		floatValue = 0f;
		boolValue = false;
		switch (type)
		{
		case ESyncAnimType.Trigger:
		case ESyncAnimType.State:
			return true;
		case ESyncAnimType.Bool:
			return bool.TryParse(paramValue, out boolValue);
		case ESyncAnimType.Float:
			return float.TryParse(paramValue, out floatValue);
		case ESyncAnimType.Int:
			return int.TryParse(paramValue, out intValue);
		default:
			return false;
		}
	}

	public void StopAnim(string param)
	{
	}

	public void ResetAnim(string param)
	{
		if ((bool)animator)
		{
			animator.ResetTrigger(param);
		}
	}

	public void PlayCarryAnim(bool isCarry, int holdType)
	{
		if (isCarry || !_isPutting)
		{
			string param = holdType switch
			{
				2 => "carry", 
				4 => "twohandtake", 
				_ => "carry", 
			};
			PlayAnimSync("carry", ESyncAnimType.Bool, false.ToString());
			PlayAnimSync("twohandtake", ESyncAnimType.Bool, false.ToString());
			PlayAnimSync(param, ESyncAnimType.Bool, isCarry.ToString());
		}
	}

	public void PlayerPutUpAnim()
	{
		if (!_isPutting)
		{
			PlayAnimSync("putup");
			_isPutting = true;
		}
	}

	public void PlayerThrowAnim()
	{
		if (_isPutting)
		{
			PlayAnimSync("throw");
			_isPutting = false;
		}
	}

	public void ResetAllActionTrigger()
	{
		animator.ResetTrigger("putup");
		animator.ResetTrigger("throw");
		animator.ResetTrigger("singlethrow");
		animator.SetBool("carry", value: false);
		PlayAnimSync("resetBody");
	}

	public float GetAnimSpeed()
	{
		if (animator == null)
		{
			return 0f;
		}
		return animator.speed;
	}

	public void SetAnimSpeed(float speed, bool sync = false)
	{
		if (animator == null)
		{
			return;
		}
		animator.speed = speed;
		if (!sync)
		{
			if (sentSpeed.HasValue && sentSpeed.Value != speed)
			{
				sentSpeed = null;
			}
		}
		else if (NetRuntime.IsConnected && sentSpeed != speed)
		{
			ChangeAnimSpeedMessageRequest_C2S message = new ChangeAnimSpeedMessageRequest_C2S
			{
				unitUID = base.owner.UID,
				animSpeed = speed
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				ChangeAnimSpeedMessageResponse_S2C message2 = new ChangeAnimSpeedMessageResponse_S2C
				{
					unitUID = base.owner.UID,
					animSpeed = speed
				};
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message2);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(message);
			}
			sentSpeed = speed;
		}
	}

	public void ClearAllStudentSitAnim()
	{
		PlayAnim("IsSitting", ESyncAnimType.Bool, "false");
		PlayAnim("IsArtSeat", ESyncAnimType.Bool, "false");
		PlayAnim("ArtPen", ESyncAnimType.Int, "0");
		PlayAnim("IsComputer", ESyncAnimType.Bool, "false");
		PlayAnim("IsToilet", ESyncAnimType.Bool, "false");
		ResetToSitIdleAnim();
	}

	public void ResetCatchAnim(bool clearStun = true)
	{
		PlayAnim("Caught", ESyncAnimType.Bool, "false");
		PlayAnim("Punished", ESyncAnimType.Bool, "false");
		if (clearStun)
		{
			PlayAnim("Stun", ESyncAnimType.Bool, "false");
		}
		ResetStudentActionLayer("CaughtLayer");
	}

	public void ResetToSitIdleAnim()
	{
		ResetAnim("DrawerOpen");
		ResetAnim("DrawerClose");
		ResetAnim("DrawIdle");
		ResetAnim("Throw");
		PlayAnim("Eating", ESyncAnimType.Bool, "false");
		PlayAnim("TakeFood", ESyncAnimType.Bool, "false");
		PlayAnim("Reading", ESyncAnimType.Bool, "false");
		PlayAnim("TakePhone", ESyncAnimType.Bool, "false");
		PlayAnim("TakeBook", ESyncAnimType.Bool, "false");
		PlayAnim("PlayPen", ESyncAnimType.Bool, "false");
		PlayAnim("Write", ESyncAnimType.Bool, "false");
		PlayAnim("TakeKeyboard", ESyncAnimType.Bool, "false");
		PlayAnim("ComputerIdle2", ESyncAnimType.Bool, "false");
		PlayAnim("ComputerIdle3", ESyncAnimType.Bool, "false");
		PlayAnim("ComputerIdle4", ESyncAnimType.Bool, "false");
		ResetStudentActionLayer("SitAction");
		ResetStudentActionLayer("SitComputerAction");
		ResetStudentActionLayer("SitAction2");
	}

	private void ResetStudentActionLayer(string layerName, string stateName = "New State")
	{
		if (animator == null)
		{
			return;
		}
		int layerIndex = animator.GetLayerIndex(layerName);
		if (layerIndex >= 0)
		{
			int num = Animator.StringToHash(layerName + "." + stateName);
			if (animator.HasState(layerIndex, num))
			{
				animator.Play(num, layerIndex, 0f);
			}
		}
	}

	public void ResetTeacherAnim()
	{
		PlayAnim("Reading", ESyncAnimType.Bool, "false");
		PlayAnim("Writing", ESyncAnimType.Bool, "false");
		PlayAnim("Catching", ESyncAnimType.Bool, "false");
	}
}
