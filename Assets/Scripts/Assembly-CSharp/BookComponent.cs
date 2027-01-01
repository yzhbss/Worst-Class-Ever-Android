using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public class BookComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public EBookState curState;

	private ulong stateChairUID;

	private ulong registeredChairUID;

	private static readonly Dictionary<ulong, int> standingBooksByChair = new Dictionary<ulong, int>();

	private Rigidbody[] rigidbodies;

	private BookPageView pageView;

	private uint stateRequestID;

	private Vector3 deskWorldScale;

	private bool hasDeskWorldScale;

	public ulong HolderUID { get; private set; }

	internal override bool ShouldRunFixedUpdate => base.owner.PendingStudyItemPhysics;

	internal static bool HasStandingBook(ulong chairUID)
	{
		return standingBooksByChair.ContainsKey(chairUID);
	}

	private void RegisterStandingChair(ulong chairUID)
	{
		if (registeredChairUID == chairUID)
		{
			return;
		}
		if (registeredChairUID != 0L)
		{
			int num = standingBooksByChair[registeredChairUID] - 1;
			if (num == 0)
			{
				standingBooksByChair.Remove(registeredChairUID);
			}
			else
			{
				standingBooksByChair[registeredChairUID] = num;
			}
		}
		registeredChairUID = chairUID;
		if (chairUID != 0L)
		{
			standingBooksByChair.TryGetValue(chairUID, out var value);
			standingBooksByChair[chairUID] = value + 1;
		}
	}

	public bool IsStandingOnChair(ulong chairUID)
	{
		if (base.IsActive && base.owner.isActived && !base.owner.IsDead && chairUID != 0L && curState == EBookState.Stand)
		{
			return stateChairUID == chairUID;
		}
		return false;
	}

	public bool CanBeHeldBy(Unit user)
	{
		if (user != null && base.IsActive && !base.owner.IsDead)
		{
			if (HolderUID != 0L)
			{
				return HolderUID == user.UID;
			}
			return true;
		}
		return false;
	}

	public BookStateChangeMessageResponse_S2C CreateState()
	{
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		return new BookStateChangeMessageResponse_S2C
		{
			subject = netData.BookSubject,
			page = netData.BookPage,
			bookUID = base.owner.UID,
			chairUID = stateChairUID,
			holderUID = HolderUID,
			mount = netData.MountingPointNet,
			State = curState
		};
	}

	public override void OnActive()
	{
		HolderUID = 0uL;
		stateChairUID = 0uL;
		curState = EBookState.Normal;
		RegisterStandingChair(0uL);
		stateRequestID = 0u;
		hasDeskWorldScale = false;
	}

	public override void OnPassive()
	{
		RegisterStandingChair(0uL);
	}

	public override void OnRecycle()
	{
		RegisterStandingChair(0uL);
		HolderUID = 0uL;
		stateChairUID = 0uL;
		rigidbodies = null;
		hasDeskWorldScale = false;
	}

	public override void OnUpdate(float dt)
	{
		if (NetRuntime.IsServer && HolderUID != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(HolderUID);
			if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead)
			{
				OnResponseChangeState(EBookState.Normal, 0uL, 0uL);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateState());
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		rigidbodies = obj.GetComponentsInChildren<Rigidbody>(includeInactive: true);
		KeepKinematic();
		pageView = obj.GetComponentInChildren<BookPageView>() ?? obj.GetComponentInChildren<BookPageView>(includeInactive: true);
		ApplyBookPose(curState, HolderUID != 0);
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		if (netData.BookPage > 0)
		{
			ApplyPage(netData.BookSubject, netData.BookPage, animate: false);
		}
		else
		{
			ApplyPage(MonoSingletonT<ClassroomManager>.Instance.BookSubject, 1, animate: false);
		}
		base.owner.GetComponent<SyncTransformComponet>()?.SetBlockSyncEnt(isStop: true);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		pageView = null;
		rigidbodies = null;
		base.OnDisBindObj(obj);
	}

	public override void OnFixedUpdate(float dt)
	{
		base.OnFixedUpdate(dt);
		base.owner.PendingStudyItemPhysics = false;
		KeepKinematic();
	}

	private void KeepKinematic()
	{
		if (rigidbodies == null)
		{
			return;
		}
		RoleData data = base.owner.GetData<RoleData>();
		if (data != null)
		{
			data.NetData.MountingPointNet.IsKinematic = true;
		}
		Rigidbody[] array = rigidbodies;
		foreach (Rigidbody rigidbody in array)
		{
			if (rigidbody != null && !rigidbody.isKinematic)
			{
				rigidbody.isKinematic = true;
			}
		}
	}

	public void OnResponseChangeState(EBookState state, ulong chairUID = 0uL, ulong holderUID = 0uL, MountingPointDataNet? confirmedMount = null)
	{
		KeepKinematic();
		HolderUID = holderUID;
		stateChairUID = chairUID;
		foreach (Unit npcCharacter in MonoSingletonT<UnitManager>.Instance.NpcCharacters)
		{
			if (npcCharacter != null && npcCharacter.UID != holderUID && (npcCharacter.isLocalPlayer || (NetRuntime.IsServer && npcCharacter.UnitSubType == EUnitSubType.Student_NPC)))
			{
				StudentItemUseComponent component = npcCharacter.GetComponent<StudentItemUseComponent>();
				if (component?.currentHoldUnit == base.owner)
				{
					component.ClearHandItem(backItem: false, stopUseAction: false);
					npcCharacter.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBook", ESyncAnimType.Bool, "false");
				}
			}
		}
		StudentItemComponent component2 = base.owner.GetComponent<StudentItemComponent>();
		if (component2 != null)
		{
			component2.holder = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(holderUID);
		}
		ApplyBookPose(state, holderUID != 0);
		if (confirmedMount.HasValue && confirmedMount.Value.HaveValue)
		{
			ApplyMount(confirmedMount.Value);
		}
		else
		{
			ApplyPlacement(state, chairUID, holderUID);
		}
	}

	public bool IsStaleStateResponse(ulong requesterUID, uint requestID)
	{
		if (requesterUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID && requestID != 0)
		{
			return (int)(stateRequestID - requestID) > 0;
		}
		return false;
	}

	private void ApplyMount(MountingPointDataNet mount)
	{
		if (!base.owner.GetData<RoleData>().NetData.MountingPointNet.Matches(mount))
		{
			base.owner.SetMountingPoint(mount, sendMsg: false);
		}
	}

	private void ApplyPlacement(EBookState state, ulong chairUID, ulong holderUID)
	{
		if (!hasDeskWorldScale && base.owner.transform != null)
		{
			deskWorldScale = base.owner.transform.lossyScale;
			hasDeskWorldScale = true;
		}
		if (state == EBookState.Stand && chairUID != 0L)
		{
			ApplyStandPose(chairUID, holderUID != 0);
		}
		else if (state == EBookState.Normal && holderUID == 0L)
		{
			MountingPointDataNet mount = base.owner.createMountData;
			if (!mount.HaveValue || (mount.MountingUID == 0L && !mount.UseLocalPose))
			{
				mount = new MountingPointDataNet
				{
					HaveValue = true,
					MountingPoint = EUnitPartType.None,
					LayerName = "Interaction",
					UseLocalPose = true,
					LocalPosition = base.owner.createPosition,
					LocalRotation = base.owner.createRotation,
					LocalScale = (hasDeskWorldScale ? deskWorldScale : Vector3.one)
				};
			}
			mount.IsKinematic = true;
			mount.IsInteraction = true;
			mount.isSync = false;
			ApplyMount(mount);
		}
		else if (state == EBookState.Normal && holderUID != 0L)
		{
			ApplyMount(new MountingPointDataNet
			{
				HaveValue = true,
				IsInteraction = false,
				IsKinematic = true,
				IsTrigger = false,
				LayerName = "IngorePhysics",
				MountingPoint = EUnitPartType.HandPosition,
				MountingUID = holderUID,
				resetLocalScale = true,
				isSync = false
			});
		}
	}

	private void ApplyBookPose(EBookState state, bool isHeld)
	{
		curState = state;
		RegisterStandingChair(IsStandingOnChair(stateChairUID) ? stateChairUID : 0);
		pageView?.SetStanding(isHeld || state != EBookState.Normal);
	}

	private void ApplyStandPose(ulong chairUID, bool isHeld)
	{
		Transform transform = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(chairUID)?.GetComponent<ChairComponent>()?.config?.bookStandPos;
		if (!(transform == null))
		{
			ApplyMount(new MountingPointDataNet
			{
				HaveValue = true,
				MountingUID = 0uL,
				MountingPoint = EUnitPartType.None,
				IsInteraction = true,
				IsKinematic = true,
				IsTrigger = isHeld,
				LayerName = "Interaction",
				isSync = false,
				UseLocalPose = true,
				LocalPosition = transform.position,
				LocalRotation = transform.eulerAngles,
				LocalScale = ((base.owner.transform != null) ? base.owner.transform.lossyScale : Vector3.one)
			});
		}
	}

	public void ChangeBookState(EBookState state, ulong chairUID, Unit user, bool isHeld)
	{
		if (user != null)
		{
			KeepKinematic();
			if (NetRuntime.IsClientOnly)
			{
				HolderUID = (isHeld ? user.UID : 0);
			}
			ApplyBookPose(state, isHeld);
			ApplyPlacement(state, chairUID, isHeld ? user.UID : 0);
			if (++stateRequestID == 0)
			{
				stateRequestID++;
			}
			BookStateChangeMessageRequest_C2S bookStateChangeMessageRequest_C2S = new BookStateChangeMessageRequest_C2S
			{
				bookUID = base.owner.UID,
				chairUID = chairUID,
				userUID = user.UID,
				isHeld = isHeld,
				State = state,
				requestID = stateRequestID
			};
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBookStateChangeMessageRequest(connectByPlayerUID, bookStateChangeMessageRequest_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(bookStateChangeMessageRequest_C2S);
			}
		}
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType useType)
	{
		if (useType == EStudentItemUseType.Type1)
		{
			RequestTurnPage(user);
		}
	}

	public void RequestTurnPage(Unit user)
	{
		if (CanTurnPage(user) && !(pageView == null) && pageView.isActiveAndEnabled && !pageView.IsTurning)
		{
			UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
			if (++stateRequestID == 0)
			{
				stateRequestID++;
			}
			BookStateChangeMessageRequest_C2S bookStateChangeMessageRequest_C2S = new BookStateChangeMessageRequest_C2S
			{
				turnPage = true,
				requestID = stateRequestID,
				userUID = user.UID,
				bookUID = base.owner.UID,
				expectedPage = netData.BookPage
			};
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnBookStateChangeMessageRequest(null, bookStateChangeMessageRequest_C2S);
				return;
			}
			ApplyPage(netData.BookSubject, netData.BookPage % 4 + 1, animate: true);
			MonoSingletonT<RoomManager>.Instance.SendToServer(bookStateChangeMessageRequest_C2S);
		}
	}

	private bool CanTurnPage(Unit user)
	{
		if (user != null && user.isActived && user.IsSitting && !user.IsDead && !user.IsStun && HolderUID == user.UID)
		{
			return curState == EBookState.Stand;
		}
		return false;
	}

	internal bool TryTurnPage(Unit user, int expectedPage)
	{
		if (!NetRuntime.IsServer || !CanTurnPage(user))
		{
			return false;
		}
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		if (netData.BookPage != expectedPage)
		{
			return false;
		}
		ApplyPage(netData.BookSubject, netData.BookPage % 4 + 1, animate: true);
		return true;
	}

	internal void ApplyTurnPage(BookStateChangeMessageResponse_S2C response)
	{
		if (!IsStaleStateResponse(response.requesterUID, response.requestID))
		{
			UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
			if (netData.BookPage != response.page || netData.BookSubject != response.subject)
			{
				ApplyPage(response.subject, response.page, response.requesterUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID);
			}
		}
	}

	public void ApplyPage(EBookSubject subject, int page, bool animate)
	{
		if (page >= 1 && page <= 4)
		{
			RoleData data = base.owner.GetData<RoleData>();
			data.NetData.BookSubject = subject;
			data.NetData.BookPage = page;
			pageView?.ShowPage(subject, page, animate);
		}
	}

	public void ReleaseStandingBook(Unit user)
	{
		if (user != null && user.IsSitting && HolderUID == user.UID)
		{
			if (user.currentSitUnit?.GetComponent<ChairComponent>()?.config?.bookStandPos != null)
			{
				ChangeBookState(EBookState.Stand, user.currentSitUnit.UID, user, isHeld: false);
			}
			StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
			component?.ClearHandItem(backItem: false, stopUseAction: false);
			component?.StopUseItem(infiniteDura: false, stopUseAction: false);
			user.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBook", ESyncAnimType.Bool, "false");
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType useType)
	{
	}

	public void OnItemBeHeld(Unit user)
	{
		if (!CanBeHeldBy(user))
		{
			return;
		}
		if (!user.IsSitting)
		{
			HoldInHand(user);
			return;
		}
		if (user?.currentSitUnit?.GetComponent<ChairComponent>() != null && user.currentSitUnit.GetComponent<ChairComponent>().config != null && user.currentSitUnit.GetComponent<ChairComponent>().config.bookStandPos != null)
		{
			ChangeBookState(EBookState.Stand, user.currentSitUnit.UID, user, isHeld: true);
		}
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBook", ESyncAnimType.Bool, "true");
	}

	public void HoldInHand(Unit user)
	{
		if (CanBeHeldBy(user))
		{
			ChangeBookState(EBookState.Normal, 0uL, user, isHeld: true);
		}
	}

	internal void OnStoredInBackpack()
	{
		if (HolderUID != 0L || stateChairUID != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(HolderUID);
			if (unitByUID != null && unitByUID.isLocalPlayer)
			{
				unitByUID.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBook", ESyncAnimType.Bool, "false");
			}
			HolderUID = 0uL;
			stateChairUID = 0uL;
			ApplyBookPose(EBookState.Normal, isHeld: false);
		}
	}

	public void OnStopHeld(Unit user)
	{
		if (user != null && HolderUID == user.UID)
		{
			ChangeBookState(EBookState.Normal, 0uL, user, isHeld: false);
			StudentItemComponent component = base.owner.GetComponent<StudentItemComponent>();
			if (component?.holder == user)
			{
				component.holder = null;
			}
			user?.GetComponent<AnimationComponent>()?.PlayAnimSync("TakeBook", ESyncAnimType.Bool, "false");
		}
	}
}
