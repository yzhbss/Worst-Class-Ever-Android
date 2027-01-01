using System;
using System.Globalization;
using UnityEngine;
using cfg;

public sealed class ExamAnswerItemComponent : UnitComponent, IStudentItemComponent, IUnitComponent, IComponent, IRecycle, IDisposable, IHandItemUseSettings
{
	private Transform openedPart;

	private Transform foldedPart;

	private bool openedWasActive;

	private bool foldedWasActive;

	private ExamAnswerItemConfig presentation;

	private Renderer contentRenderer;

	private Material[] originalContentMaterials;

	private Material displayedContentMaterial;

	private static uint nextOperationRequest;

	private uint pendingOperationRequest;

	private uint pendingOperationEpoch;

	private uint operationRevision;

	private float localOperationDeadline;

	private bool waitingForResult;

	private bool throwAfterFolding;

	private bool hasSnapshot;

	private float nextSnapshotQuery;

	private ulong lastReleasedBy;

	private float lastReleaseTime;

	private Unit localFoldingUser;

	private float localFoldStarted;

	private bool localFoldSubmitted;

	private eCmdType localFoldCommand;

	public static bool PaperBallEnabled => false;

	private static float FoldDuration => ConfigManager.GameSetting.ExamPaperFoldDuration;

	private Item Config => Tables.TbItem.GetOrDefault(base.owner.ID);

	public bool IsBook => base.owner.UnitSubType == EUnitSubType.ExamAnswerBook;

	public ExamItemNet State => base.owner.GetData<RoleData>().NetData.ExamItem;

	public bool IsFolded
	{
		get
		{
			if (PaperBallEnabled && !IsBook)
			{
				return State.Folded;
			}
			return false;
		}
	}

	public int QuestionNumber
	{
		get
		{
			if (Config?.Effect == null || Config.Effect.Count <= 0)
			{
				return 0;
			}
			return (int)Config.Effect[0];
		}
	}

	private float Duration
	{
		get
		{
			if (Config?.Effect == null || Config.Effect.Count <= 1)
			{
				return 0f;
			}
			return Config.Effect[1];
		}
	}

	public bool CanThrow
	{
		get
		{
			if (IsFolded)
			{
				return !waitingForResult;
			}
			return false;
		}
	}

	public bool CanPickUp(Unit user)
	{
		if (user == null || (user.IsTeacher && IsBook))
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		Unit unit = (mountingPointNet.HaveValue ? MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID) : null);
		if (unit != null && unit.isPlayer)
		{
			return unit == user;
		}
		return true;
	}

	public void NotifyMountChanged(MountingPointDataNet previous, MountingPointDataNet next)
	{
		if (previous.MountingUID != 0L && previous.MountingUID != next.MountingUID)
		{
			StudentItemComponent component = base.owner.GetComponent<StudentItemComponent>();
			if (component?.holder?.UID == previous.MountingUID)
			{
				component.holder = null;
			}
		}
		if (NetRuntime.IsServer)
		{
			if (next.MountingUID != 0L)
			{
				lastReleasedBy = 0uL;
			}
			else if (previous.HaveValue && previous.MountingUID != 0L && previous.MountingPoint == EUnitPartType.HandPosition)
			{
				lastReleasedBy = previous.MountingUID;
				lastReleaseTime = Time.time;
			}
		}
	}

	internal void DropIfHeldBy(ulong playerUID)
	{
		if (!NetRuntime.IsServer || playerUID == 0L || !base.owner.isActived || base.owner.IsDead)
		{
			return;
		}
		ref UnitDataNet netData = ref base.owner.GetData<RoleData>().NetData;
		MountingPointDataNet mountingPointNet = netData.MountingPointNet;
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == playerUID && mountingPointNet.MountingPoint == EUnitPartType.HandPosition)
		{
			Transform transform = base.owner.transform;
			if (transform == null)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUID);
				transform = unitByUID?.GetPartRoot(EUnitPartType.HandPosition) ?? unitByUID?.transform;
			}
			base.owner.SetMountingPoint(new MountingPointDataNet
			{
				HaveValue = true,
				IsInteraction = true,
				isSync = true,
				LayerName = "Interaction",
				UseLocalPose = true,
				LocalPosition = ((transform != null) ? transform.position : netData.Position),
				LocalRotation = ((transform != null) ? transform.eulerAngles : netData.Rotation),
				LocalScale = Vector3.one,
				resetLocalScale = true
			});
		}
	}

	public bool AcceptThrowFrom(Unit user)
	{
		if (user == null || user.IsDead || user.IsStun || user.IsBeControlled() || !CanThrow)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		int num;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != user.UID)
		{
			if (mountingPointNet.MountingUID == 0L && lastReleasedBy == user.UID)
			{
				num = ((Time.time - lastReleaseTime <= 2f) ? 1 : 0);
				if (num != 0)
				{
					goto IL_0086;
				}
			}
			else
			{
				num = 0;
			}
			goto IL_008e;
		}
		num = 1;
		goto IL_0086;
		IL_0086:
		lastReleasedBy = 0uL;
		goto IL_008e;
		IL_008e:
		return (byte)num != 0;
	}

	public bool CanChangeMount(Unit user, MountingPointDataNet next)
	{
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (user != null && next.HaveValue && next.MountingUID == 0L && mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID)
		{
			return true;
		}
		if (user == null || !user.isActived || user.IsDead || user.IsStun || user.IsBeControlled())
		{
			return false;
		}
		if (next.MountingUID == user.UID)
		{
			if (next.MountingPoint == EUnitPartType.HandPosition && CanPickUp(user))
			{
				return (base.owner.Position - user.Position).sqrMagnitude <= Mathf.Pow(ConfigManager.LevelInteractionSetting.rayDistance + 1f, 2f);
			}
			return false;
		}
		if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == user.UID)
		{
			if (next.MountingUID != 0L)
			{
				if (next.MountingUID == base.owner.createMountData.MountingUID)
				{
					return next.MountingPoint == base.owner.createMountData.MountingPoint;
				}
				return false;
			}
			return true;
		}
		return false;
	}

	public void OnOwnershipLost()
	{
		CancelLocalFold();
		waitingForResult = false;
		throwAfterFolding = false;
	}

	public void InterruptLocalInput()
	{
		CancelLocalFold();
	}

	private void InitializeState()
	{
		if (!State.Initialized)
		{
			ExamItemNet examItem = new ExamItemNet
			{
				Initialized = true,
				RemainingUses = 1
			};
			if (IsBook)
			{
				examItem.RemainingUses = ((Config?.Effect != null && Config.Effect.Count > 2) ? Mathf.Max(0, (int)Config.Effect[2]) : 0);
			}
			base.owner.GetData<RoleData>().NetData.ExamItem = examItem;
		}
	}

	public ExamItemNet GetSnapshotState()
	{
		InitializeState();
		return State;
	}

	public void ApplySnapshot(ExamItemSnapshot snapshot)
	{
		hasSnapshot = true;
		Apply(snapshot.State);
	}

	public void ClearPendingRequest()
	{
		pendingOperationRequest = 0u;
		ClearLocalFold();
		waitingForResult = false;
		if (throwAfterFolding)
		{
			throwAfterFolding = false;
			StudentItemUseComponent studentItemUseComponent = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentItemUseComponent>();
			Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
			if (CanThrow && studentItemUseComponent?.currentHoldUnit == base.owner && mainCamera != null)
			{
				studentItemUseComponent.DropItemTowards(base.owner, mainCamera.transform.forward * ConfigManager.GameSetting.ThrowForwardImpulse + Vector3.up * ConfigManager.GameSetting.ThrowUpwardImpulse);
			}
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		InitializeState();
		hasSnapshot = NetRuntime.IsServer;
		ExamAuthority.RestorePending(base.owner);
		presentation = obj.GetComponentInChildren<ExamAnswerItemConfig>(includeInactive: true);
		UnitPart[] componentsInChildren = obj.GetComponentsInChildren<UnitPart>(includeInactive: true);
		foreach (UnitPart unitPart in componentsInChildren)
		{
			if (unitPart.PartType == EUnitPartType.Part1)
			{
				openedPart = unitPart.transform;
			}
			else if (unitPart.PartType == EUnitPartType.Part2)
			{
				foldedPart = unitPart.transform;
			}
		}
		openedWasActive = openedPart != null && openedPart.gameObject.activeSelf;
		foldedWasActive = foldedPart != null && foldedPart.gameObject.activeSelf;
		if (!IsBook && presentation != null)
		{
			contentRenderer = presentation.cheatSheetRenderer;
			if (contentRenderer == null && openedPart != null)
			{
				Renderer[] componentsInChildren2 = openedPart.GetComponentsInChildren<Renderer>(includeInactive: true);
				foreach (Renderer renderer in componentsInChildren2)
				{
					if (!(renderer.GetComponent<TextMesh>() != null))
					{
						contentRenderer = renderer;
						break;
					}
				}
			}
			if (contentRenderer != null)
			{
				originalContentMaterials = contentRenderer.sharedMaterials;
			}
		}
		RefreshPresentation();
	}

	private void RefreshPresentation()
	{
		if (!IsBook)
		{
			openedPart?.gameObject.SetActive(!IsFolded);
			foldedPart?.gameObject.SetActive(IsFolded);
		}
		if (!IsBook && presentation != null && contentRenderer != null && originalContentMaterials != null)
		{
			int materialSlot = presentation.materialSlot;
			if (materialSlot >= 0 && materialSlot < originalContentMaterials.Length)
			{
				Material material = presentation.GetQuestionMaterial(QuestionNumber) ?? originalContentMaterials[materialSlot];
				if (material != displayedContentMaterial)
				{
					Material[] array = (Material[])originalContentMaterials.Clone();
					array[materialSlot] = material;
					contentRenderer.sharedMaterials = array;
					displayedContentMaterial = material;
				}
			}
		}
		if (presentation?.questionLabels == null)
		{
			return;
		}
		string text = ((IsBook && QuestionNumber > 0) ? QuestionNumber.ToString(CultureInfo.InvariantCulture) : string.Empty);
		TextMesh[] questionLabels = presentation.questionLabels;
		foreach (TextMesh textMesh in questionLabels)
		{
			if (!(textMesh == null))
			{
				if (textMesh.font == null)
				{
					textMesh.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
				}
				textMesh.text = text;
			}
		}
		if (IsBook)
		{
			presentation.RefreshFontTextures();
		}
	}

	public bool CanRead(Unit user, bool notify = true)
	{
		if (!waitingForResult)
		{
			return CanReadHeldItem(user);
		}
		return false;
	}

	private bool CanReadHeldItem(Unit user)
	{
		InitializeState();
		if (user == null || !user.IsStudent || user.IsDead || user.IsStun || user.IsBeControlled())
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != user.UID)
		{
			return false;
		}
		if (IsFolded)
		{
			return false;
		}
		if (QuestionNumber <= 0 || Duration <= 0f || float.IsInfinity(Duration) || float.IsNaN(Duration))
		{
			return false;
		}
		return State.RemainingUses > 0;
	}

	public bool HandleInput(Unit user, eCmdType command, eClickType click)
	{
		StudentItemUseComponent component = user.GetComponent<StudentItemUseComponent>();
		if (localFoldingUser == user && command == localFoldCommand)
		{
			if (click == eClickType.Release && !localFoldSubmitted && !TrySubmitLocalFold())
			{
				CancelLocalFold();
			}
			return true;
		}
		switch (command)
		{
		case eCmdType.UseItem2:
			if (PaperBallEnabled && click == eClickType.Down && !IsBook && !user.IsTeacher && !waitingForResult)
			{
				BeginLocalFold(user, throwWhenFinished: false);
			}
			return true;
		case eCmdType.ThrowItem:
			if (click == eClickType.Down && !waitingForResult)
			{
				if (user.IsSitting)
				{
					component.ReturnItem();
				}
				else
				{
					component.DropItemInPlace();
				}
			}
			return true;
		default:
			return false;
		case eCmdType.UseItem:
			if (PaperBallEnabled && user.IsTeacher && !IsBook && !IsFolded)
			{
				if (click == eClickType.Down && !waitingForResult)
				{
					BeginLocalFold(user, throwWhenFinished: true);
				}
				return true;
			}
			if (IsFolded)
			{
				if (click == eClickType.Down && CanThrow)
				{
					Camera mainCamera = MonoSingletonT<SceneManager>.Instance.MainCamera;
					if (mainCamera != null)
					{
						component.DropItemTowards(base.owner, mainCamera.transform.forward * ConfigManager.GameSetting.ThrowForwardImpulse + Vector3.up * ConfigManager.GameSetting.ThrowUpwardImpulse);
					}
				}
				return true;
			}
			if (user.IsTeacher)
			{
				return true;
			}
			if (click == eClickType.Down && !CanRead(user))
			{
				return true;
			}
			return false;
		}
	}

	private void BeginLocalOperation()
	{
		if (++nextOperationRequest == 0)
		{
			nextOperationRequest++;
		}
		pendingOperationRequest = nextOperationRequest;
		pendingOperationEpoch = ExamAuthority.Epoch;
		operationRevision = State.Revision;
		localOperationDeadline = Time.unscaledTime + Mathf.Max(FoldDuration, GetUseDuration(EStudentItemUseType.Type1)) + 20f;
	}

	private void SubmitOperation(Unit user, ExamItemOperation operation)
	{
		if (pendingOperationRequest != 0)
		{
			ExamItemNetwork.Request(new ExamItemRequest
			{
				RequestID = pendingOperationRequest,
				ItemUID = base.owner.UID,
				UserUID = user.UID,
				Operation = operation,
				Revision = operationRevision,
				Epoch = pendingOperationEpoch
			});
		}
	}

	public bool AcceptResult(ExamItemResult result)
	{
		if (pendingOperationRequest != 0 && result.RequestID == pendingOperationRequest)
		{
			return result.Epoch == pendingOperationEpoch;
		}
		return false;
	}

	private void BeginLocalFold(Unit user, bool throwWhenFinished)
	{
		if (CanContinueFold(user) && user.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == base.owner)
		{
			user.GetComponent<StudentItemUseComponent>()?.StopUseItem();
			localFoldingUser = user;
			localFoldCommand = (throwWhenFinished ? eCmdType.UseItem : eCmdType.UseItem2);
			localFoldStarted = Time.time;
			localFoldSubmitted = false;
			throwAfterFolding = throwWhenFinished;
			waitingForResult = true;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0.02f);
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(State.Folded ? AudioEvents.sfx_UnFoldPaper_sfx : AudioEvents.sfx_FoldPaper_sfx, base.owner.Position);
			BeginLocalOperation();
		}
	}

	private void ClearLocalFold()
	{
		if (localFoldingUser != null)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		localFoldingUser = null;
		localFoldSubmitted = false;
		localFoldCommand = eCmdType.Direct;
	}

	private void CancelLocalFold()
	{
		if (localFoldingUser != null)
		{
			ClearLocalFold();
			throwAfterFolding = false;
			waitingForResult = false;
			pendingOperationRequest = 0u;
		}
	}

	private bool CanContinueFold(Unit user)
	{
		if (!PaperBallEnabled || user == null || !user.isActived || user.IsDead || user.IsStun || user.IsBeControlled() || user.BedBlocksItems)
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = base.owner.GetData<RoleData>().NetData.MountingPointNet;
		if (mountingPointNet.HaveValue)
		{
			return mountingPointNet.MountingUID == user.UID;
		}
		return false;
	}

	private bool CanContinueLocalFold()
	{
		if (CanContinueFold(localFoldingUser) && localFoldingUser.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == base.owner && Application.isFocused && !MonoSingletonT<InputManager>.Instance.isCursorShowing && !MonoSingletonT<InputManager>.Instance.FrozedPlayerInput)
		{
			return !MonoSingletonT<InputManager>.Instance.FrozedAllInput;
		}
		return false;
	}

	private bool TrySubmitLocalFold()
	{
		if (localFoldingUser == null || localFoldSubmitted || !CanContinueLocalFold() || Time.time - localFoldStarted < FoldDuration)
		{
			return false;
		}
		localFoldSubmitted = true;
		SubmitOperation(localFoldingUser, ExamItemOperation.FinishFold);
		return true;
	}

	private void UpdateFolding()
	{
		if (localFoldingUser != null && !localFoldSubmitted)
		{
			if (!CanContinueLocalFold() || !localFoldingUser.GetComponent<StudentItemUseComponent>().IsUseInputHeld(localFoldCommand))
			{
				CancelLocalFold();
				return;
			}
			float b = Mathf.Clamp01((Time.time - localFoldStarted) / FoldDuration);
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Max(0.02f, b));
			TrySubmitLocalFold();
		}
	}

	public void HandleServer(Unit user, ExamItemRequest request)
	{
		InitializeState();
		if (request.RequestID == 0)
		{
			return;
		}
		if (request.Epoch != ExamAuthority.Epoch || request.Revision != State.Revision || !user.isActived || user.BedBlocksItems)
		{
			SendResult(user, memorized: false, request.RequestID);
			return;
		}
		if (request.Operation == ExamItemOperation.FinishFold)
		{
			if (!CanContinueFold(user) || IsBook || (!user.IsStudent && !user.IsTeacher))
			{
				SendResult(user, memorized: false, request.RequestID);
				return;
			}
			ExamItemNet state = State;
			state.Folded = !state.Folded;
			state.Revision++;
			Apply(state);
			SendResult(user, memorized: false, request.RequestID);
			return;
		}
		if (request.Operation != ExamItemOperation.FinishRead || !CanReadHeldItem(user))
		{
			SendResult(user, memorized: false, request.RequestID);
			return;
		}
		bool flag = ExamAuthority.GetStudent(user).Completed.Contains(QuestionNumber);
		if (!flag && !ExamAuthority.Grant(user, QuestionNumber, Duration))
		{
			SendResult(user, memorized: false, request.RequestID);
			return;
		}
		ExamItemNet state2 = State;
		state2.RemainingUses--;
		state2.Revision++;
		Apply(state2);
		SendResult(user, !flag, request.RequestID, flag);
		if (state2.RemainingUses <= 0)
		{
			MsgCenter.Broadcast(MsgID.OnItemUseCompleted, base.owner.UID, user.UID);
			base.owner.SyncBack();
		}
	}

	private void SendResult(Unit user, bool memorized, uint requestID, bool alreadyAnswered = false)
	{
		ExamItemNetwork.Publish(new ExamItemResult
		{
			RequestID = requestID,
			ItemUID = base.owner.UID,
			UserUID = user.UID,
			State = State,
			Epoch = ExamAuthority.Epoch,
			Memorized = memorized,
			AlreadyAnswered = alreadyAnswered,
			QuestionNumber = QuestionNumber,
			Duration = Duration
		});
	}

	public void Apply(ExamItemNet state)
	{
		if (!State.Initialized || state.Revision >= State.Revision)
		{
			bool num = State.Folded != state.Folded || State.RemainingUses != state.RemainingUses;
			base.owner.GetData<RoleData>().NetData.ExamItem = state;
			ItemData data = base.owner.GetData<ItemData>();
			if (data != null)
			{
				data.CurrentDurability = state.RemainingUses;
			}
			RefreshPresentation();
			if (num && MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == base.owner)
			{
				MsgCenter.Broadcast(MsgID.OnHoldItem, base.owner.UID, base.owner.ID);
			}
		}
	}

	public float GetUseDuration(EStudentItemUseType type)
	{
		return Mathf.Max(0.1f, Config?.UseType1Duration ?? 1.6f);
	}

	public void OnItemStartUse(Unit user, EStudentItemUseType type)
	{
		BeginLocalOperation();
		user.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "true");
	}

	public void OnItemUseSuccess(Unit user, EStudentItemUseType type)
	{
		user.GetComponent<StudentItemUseComponent>()?.StopUseItem(infiniteDura: false, stopUseAction: false);
		StopReadingAnimation(user);
		if (pendingOperationRequest != 0 && pendingOperationEpoch == ExamAuthority.Epoch && CanRead(user))
		{
			waitingForResult = true;
			SubmitOperation(user, ExamItemOperation.FinishRead);
		}
	}

	public void OnItemUsing(Unit user, EStudentItemUseType type)
	{
	}

	public override void OnUpdate(float delta)
	{
		if (pendingOperationRequest != 0 && Time.unscaledTime >= localOperationDeadline)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localFoldingUser != null)
			{
				CancelLocalFold();
			}
			waitingForResult = false;
			throwAfterFolding = false;
			ClearPendingRequest();
			if (localPlayer?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == base.owner)
			{
				localPlayer.GetComponent<StudentItemUseComponent>().StopUseItem();
			}
		}
		UpdateFolding();
		if (!NetRuntime.IsServer && !hasSnapshot && Time.unscaledTime >= nextSnapshotQuery)
		{
			nextSnapshotQuery = Time.unscaledTime + 1f;
			ExamAuthority.Query(new ExamSyncRequest
			{
				ItemUID = base.owner.UID
			});
		}
	}

	public void StopReadingAnimation(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayAnimSync("Eating", ESyncAnimType.Bool, "false");
	}

	public void OnItemStopUse(Unit user, EStudentItemUseType type)
	{
		StopReadingAnimation(user);
		if (!waitingForResult)
		{
			pendingOperationRequest = 0u;
		}
	}

	public void OnItemBeHeld(Unit user)
	{
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: true);
	}

	public void OnStopHeld(Unit user)
	{
		CancelLocalFold();
		OnItemStopUse(user, EStudentItemUseType.Type1);
		user?.GetComponent<AnimationComponent>()?.PlayHoldItemAnim(base.owner, holding: false);
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		CancelLocalFold();
		if (contentRenderer != null && originalContentMaterials != null)
		{
			contentRenderer.sharedMaterials = originalContentMaterials;
		}
		contentRenderer = null;
		originalContentMaterials = null;
		displayedContentMaterial = null;
		if (openedPart != null)
		{
			openedPart.gameObject.SetActive(openedWasActive);
		}
		if (foldedPart != null)
		{
			foldedPart.gameObject.SetActive(foldedWasActive);
		}
		if (presentation?.questionLabels != null)
		{
			TextMesh[] questionLabels = presentation.questionLabels;
			foreach (TextMesh textMesh in questionLabels)
			{
				if (textMesh != null)
				{
					textMesh.text = string.Empty;
				}
			}
		}
		presentation = null;
		openedPart = null;
		foldedPart = null;
	}

	public override void OnRecycle()
	{
		pendingOperationRequest = 0u;
		OnDisBindObj(null);
		waitingForResult = false;
		throwAfterFolding = false;
		hasSnapshot = false;
		nextSnapshotQuery = 0f;
		lastReleasedBy = 0uL;
		base.owner = null;
	}

	public override void OnResetData()
	{
		pendingOperationRequest = 0u;
		ClearLocalFold();
		lastReleasedBy = 0uL;
		waitingForResult = false;
		throwAfterFolding = false;
		base.owner.GetData<RoleData>().NetData.ExamItem = default;
		InitializeState();
		Apply(State);
	}
}
