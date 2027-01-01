using System.Collections.Generic;
using Cinemachine;
using Cysharp.Threading.Tasks;
using FMOD;
using FMOD.Studio;
using Mirror;
using UnityEngine;

public sealed class DoodleBoardComponent : UnitComponent, IPlayerInputContext
{
	private DoodlePainting painting = new DoodlePainting();

	private DoodleBoard surface;

	private bool receivedState;

	private float nextQuery;

	private float npcDisplayStartedAt;

	private float nextNpcDisplay;

	private const float ProgressSendInterval = 0.2f;

	private bool progressPending;

	private bool seatOpen;

	private uint? closedLocalRevision;

	private Dictionary<uint, (DoodlePainting work, uint homeRound, uint prankRound)> closingSeats;

	private float nextProgressSend;

	private TableConfig table;

	private AnimationComponent seatedAnimation;

	private ObjectModel penModel;

	private Transform seatedPenGrip;

	private PlayerShrinkComponent seatedShrink;

	private TableSettingConfig layout;

	private DoodlePatternCache patterns;

	private bool ownsPatterns;

	private Unit artist;

	private ulong artistUID;

	private bool watchingCamera;

	private Vector2 centerUV;

	private Vector2? draggedUV;

	private const float CenterViewDuration = 0.2f;

	private double centerViewStartedAt;

	private float centerViewProgress;

	private ulong pendingTurnStudent;

	private Vector2Int? previousPixel;

	private double nextSample;

	private const string BrushSpeedParameter = "BrushSpeed";

	private Vector2? previousBrushUV;

	private float strokeSampleSeconds;

	private float strokeSamplePixels;

	private bool awaitingFirstMotion;

	private EventInstance brushSound;

	private DoodleCanvas ActiveCanvas
	{
		get
		{
			if (!State.prankPage)
			{
				return painting.homeCanvas;
			}
			return painting.prankCanvas;
		}
	}

	internal bool NeedsInitialState
	{
		get
		{
			if (base.IsActive)
			{
				return !receivedState;
			}
			return false;
		}
	}

	internal DoodleState State => painting.state;

	private static byte CompletionPercent => (byte)Mathf.Clamp(ConfigManager.GameSetting.ArtPrankCompletionPercent, 1, 100);

	private bool BrushHeld => draggedUV.HasValue;

	private Vector2 BrushUV => draggedUV ?? centerUV;

	private bool IsLocalStudentPainting
	{
		get
		{
			if (State.studentUID != 0L)
			{
				return MonoSingletonT<UnitManager>.Instance.localPlayer?.UID == State.studentUID;
			}
			return false;
		}
	}

	private static bool IsDrawingTime => MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;

	internal Vector3 SketchCenter => surface.SketchCenter;

	private bool NpcDisplayDue
	{
		get
		{
			if (State.npcFillPerSecond > 0f && NetworkClient.active && !NetworkServer.active)
			{
				return Time.time >= nextNpcDisplay;
			}
			return false;
		}
	}

	internal override bool ShouldRunLateUpdate
	{
		get
		{
			if (artist == null && !watchingCamera && !NpcDisplayDue && (seatedAnimation == null || (!seatedAnimation.HasArtPen && seatedAnimation.owner != MonoSingletonT<UnitManager>.Instance.localPlayer)) && !progressPending && (!(surface != null) || !surface.PenInHand))
			{
				if (NeedsInitialState && NetworkClient.active && !NetworkServer.active)
				{
					return Time.unscaledTime >= nextQuery;
				}
				return false;
			}
			return true;
		}
	}

	private bool HasStudentPainting(ulong uid)
	{
		if (uid != 0L)
		{
			return State.studentUID == uid;
		}
		return false;
	}

	internal float GetNpcSketchSeconds(StudentNPCArtBehaviorPool pool)
	{
		if (painting.npcSketchSeconds <= 0f)
		{
			painting.npcSketchSeconds = pool.SampleSketchSeconds();
		}
		return painting.npcSketchSeconds;
	}

	internal bool CanViewNpcSketch(Unit npc)
	{
		if (NetRuntime.IsAuthority && npc != null && npc.UnitSubType == EUnitSubType.Student_NPC && HasStudentPainting(npc.UID) && !State.prankPage)
		{
			return CanDraw(npc);
		}
		return false;
	}

	internal void SetNpcSketchRate(ulong studentUID, float rate)
	{
		DoodleState state = State;
		if (state.studentUID == studentUID && state.npcFillPerSecond != rate)
		{
			state.npcFillPerSecond = rate;
			state.edit++;
			Publish(state);
		}
	}

	internal void SetNpcSketchFill(float fill)
	{
		DoodleState state = State;
		if (!(fill <= state.homeFill))
		{
			state.homeFill = fill;
			ApplyState(state);
			if (IsDrawingTime && state.IsComplete(prank: false))
			{
				FinishPainting(painting, prank: false);
			}
		}
	}

	private bool CanDraw(Unit student)
	{
		if (IsDrawingTime)
		{
			return CanInteract(student);
		}
		return false;
	}

	internal bool CanInteract(Unit student)
	{
		if (!base.IsActive || MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.ClassFinish || surface == null || !surface.isActiveAndEnabled || student == null || !student.isActived || !student.IsStudent || student.IsDead || student.IsBeControlled() || student.BedBlocksItems || student.IsControllingRemoteDevice)
		{
			return false;
		}
		if (closedLocalRevision != State.revision && student.IsSitting && student.currentSitUnit != null && table != null && student.currentSitUnit == table.GetChairUnit())
		{
			return table.DrawerOccupant == student;
		}
		return false;
	}

	internal bool CanAimAtPaper(Unit player)
	{
		if (CanInteract(player) && player.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == null)
		{
			TargetComponent component = player.GetComponent<TargetComponent>();
			if (component == null)
			{
				return false;
			}
			return !component.IsSearchPaused;
		}
		return false;
	}

	private bool TryAimAtPaper(Unit player, Camera camera)
	{
		if (!CanAimAtPaper(player) || !surface.TryGetPaperUV(camera, out var uv))
		{
			return false;
		}
		if ((!BrushHeld || !surface.IsPageTurning) && MonoSingletonT<TargetManager>.Instance.SearchInterectTarget(out var _) != base.owner)
		{
			return false;
		}
		centerUV = uv;
		return true;
	}

	internal bool TryUseFromSeat(Unit player, eCmdType command)
	{
		switch (command)
		{
		case eCmdType.UseItem2:
			if (!CanInteract(player))
			{
				return false;
			}
			RequestPageTurn(player.UID);
			return true;
		case eCmdType.UseItem:
			if (!MonoSingletonT<InputManager>.Instance.PrimaryPressStartedWithBubbleGum && TryAimAtPaper(player, MonoSingletonT<SceneManager>.Instance.MainCamera))
			{
				EnterDrawing(player);
				return HandleButton(command, eClickType.Down);
			}
			goto default;
		default:
			return false;
		}
	}

	private void EnterDrawing(Unit player)
	{
		artist = player;
		artistUID = player.UID;
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		SetPenPose(ArtPenPose.Holding);
		instance.PlayerInputContext = this;
		instance.UseInputSuspended += ExitDrawing;
		if (NetRuntime.IsAuthority)
		{
			ShowStudentPainting(player);
		}
		RefreshPage();
		player.GetComponent<TargetComponent>()?.ClearSelection();
	}

	public bool HandleButton(eCmdType command, eClickType click)
	{
		if (!CanAimAtPaper(artist))
		{
			ExitDrawing();
			return false;
		}
		switch (command)
		{
		case eCmdType.Interect1:
			return true;
		case eCmdType.UseItem:
			if (MonoSingletonT<InputManager>.Instance.PrimaryPressStartedWithBubbleGum)
			{
				return false;
			}
			switch (click)
			{
			case eClickType.Down:
				if (!IsDrawingTime)
				{
					MonoSingletonT<GameNotifyManager>.Instance.ShowRejected("ArtBoard_AfterClassStart");
					return true;
				}
				if (BrushHeld)
				{
					return true;
				}
				draggedUV = centerUV;
				centerViewStartedAt = Time.unscaledTimeAsDouble;
				centerViewProgress = 0f;
				previousBrushUV = BrushUV;
				awaitingFirstMotion = true;
				SetPenPose(ArtPenPose.Drawing);
				nextSample = 0.0;
				SampleDrawing();
				break;
			case eClickType.Release:
				if (BrushHeld)
				{
					SampleDrawing(finishStroke: true);
				}
				ResetStroke();
				FlushProgress();
				break;
			}
			return true;
		default:
			return false;
		case eCmdType.UseItem2:
			if (click == eClickType.Down)
			{
				RequestPageTurn(artistUID);
			}
			return true;
		}
	}

	public void HandleAxis(eCmdType command, float delta)
	{
		if (BrushHeld && (command == eCmdType.RotateCameraX || command == eCmdType.RotateCameraY))
		{
			DoodleBrushSettings doodleBrushSetting = ConfigManager.DoodleBrushSetting;
			InputManager instance = MonoSingletonT<InputManager>.Instance;
			float num = (instance.LookAxisFromGamepad(command) ? instance.GetGamepadLookGain(command) : doodleBrushSetting.mouseSensitivityMultiplier);
			Vector2 vector5 = ((command == eCmdType.RotateCameraX) ? Vector2.right : Vector2.up);
			draggedUV = surface.DragBrush(MonoSingletonT<SceneManager>.Instance.MainCamera, draggedUV.Value, vector5 * (delta * num * doodleBrushSetting.cursorPixelsPerInputUnit));
		}
		else
		{
			MsgCenter.Broadcast(150, command, delta);
		}
	}

	private void SampleDrawing(bool finishStroke = false)
	{
		if (!IsDrawingTime || !HasStudentPainting(artistUID) || surface.IsPageTurning || State.IsComplete(State.prankPage))
		{
			return;
		}
		Vector2Int vector2Int = Pixel(BrushUV);
		double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
		if (previousPixel == vector2Int || (!finishStroke && unscaledTimeAsDouble < nextSample))
		{
			return;
		}
		DoodleCanvas activeCanvas = ActiveCanvas;
		if (activeCanvas == null)
		{
			return;
		}
		DoodleBrushSettings doodleBrushSetting = ConfigManager.DoodleBrushSetting;
		Vector2Int vector2Int2 = previousPixel ?? vector2Int;
		DoodleStroke stroke = new DoodleStroke
		{
			x0 = (ushort)vector2Int2.x,
			y0 = (ushort)vector2Int2.y,
			x1 = (ushort)vector2Int.x,
			y1 = (ushort)vector2Int.y,
			radius = doodleBrushSetting.BrushRadius,
			contrast = Mathf.Clamp(doodleBrushSetting.bristleContrast, 0f, 0.35f),
			style = (byte)doodleBrushSetting.brushStyle
		};
		bool num = activeCanvas.Draw(stroke);
		previousPixel = vector2Int;
		double num2 = 1.0 / (double)Mathf.Clamp(doodleBrushSetting.samplesPerSecond, 1, 60);
		nextSample = ((unscaledTimeAsDouble - nextSample < num2) ? nextSample : unscaledTimeAsDouble) + num2;
		if (!num)
		{
			return;
		}
		DoodleState state = State;
		float coverage = activeCanvas.Coverage;
		if (state.prankPage)
		{
			if (coverage <= state.prankFill)
			{
				return;
			}
			state.prankFill = coverage;
		}
		else
		{
			if (coverage <= state.homeFill)
			{
				return;
			}
			state.homeFill = coverage;
		}
		SubmitEdit(state);
	}

	private static DoodleRequest MakeRequest(DoodleState state)
	{
		return new DoodleRequest
		{
			boardUID = state.boardUID,
			revision = state.revision,
			edit = state.edit,
			prankPage = state.prankPage,
			fill = (state.prankPage ? state.prankFill : state.homeFill)
		};
	}

	private void SubmitEdit(DoodleState next)
	{
		bool num = next.prankPage != State.prankPage;
		if (num)
		{
			FlushProgress();
		}
		next.edit++;
		if (NetRuntime.IsAuthority)
		{
			next.completionPercent = CompletionPercent;
		}
		ApplyState(next);
		progressPending = true;
		bool flag = IsDrawingTime && next.IsComplete(next.prankPage);
		if ((num | flag) || Time.unscaledTime >= nextProgressSend)
		{
			FlushProgress();
		}
		if (flag && NetRuntime.IsAuthority)
		{
			FinishPainting(painting, next.prankPage);
		}
	}

	internal void FlushProgress()
	{
		if (progressPending)
		{
			progressPending = false;
			nextProgressSend = Time.unscaledTime + 0.2f;
			DoodleRequest message = MakeRequest(State);
			if (NetRuntime.IsServer)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else if (NetworkClient.isConnected)
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(message);
			}
		}
	}

	private static void SetPageFill(ref DoodleState state, bool prank, float fill)
	{
		if (prank)
		{
			state.prankFill = Mathf.Max(state.prankFill, fill);
		}
		else
		{
			state.homeFill = Mathf.Max(state.homeFill, fill);
		}
	}

	internal void ApplyRemoteEdit(DoodleRequest edit)
	{
		DoodleState state = State;
		if (MergeRemoteEdit(ref state, edit))
		{
			ApplyState(state);
		}
	}

	internal static bool MergeRemoteEdit(ref DoodleState state, DoodleRequest edit)
	{
		if (edit.revision != state.revision || edit.edit <= state.edit)
		{
			return false;
		}
		state.edit = edit.edit;
		state.prankPage = edit.prankPage;
		SetPageFill(ref state, edit.prankPage, edit.fill);
		return true;
	}

	internal void AcceptEdit(DoodleRequest edit, ulong studentUID, NetworkConnectionToClient sender)
	{
		if (MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.ClassFinish || !(edit.fill >= 0f) || !(edit.fill <= 1f))
		{
			return;
		}
		DoodlePainting doodlePainting;
		if (seatOpen && HasStudentPainting(studentUID) && State.revision == edit.revision)
		{
			doodlePainting = painting;
		}
		else
		{
			if (closingSeats == null || !closingSeats.TryGetValue(edit.revision, out (DoodlePainting, uint, uint) value) || value.Item1.state.studentUID != studentUID || !(edit.prankPage ? (value.Item1.state.prankRound == value.Item3) : (value.Item1.state.homeRound == value.Item2)))
			{
				return;
			}
			(doodlePainting, _, _) = value;
		}
		DoodleState state = doodlePainting.state;
		DoodleBoardComponent doodleBoardComponent = ((doodlePainting == painting) ? this : doodlePainting.board);
		bool flag = state.boardUID == edit.boardUID && state.revision == edit.revision;
		if (flag && edit.edit <= state.edit)
		{
			return;
		}
		float num = (edit.prankPage ? state.prankFill : state.homeFill);
		if ((!IsDrawingTime && (!seatOpen || !flag || state.prankPage == edit.prankPage || edit.fill != num)) || edit.fill < num || (!flag && edit.fill == num))
		{
			return;
		}
		SetPageFill(ref state, edit.prankPage, edit.fill);
		if (flag)
		{
			state.edit = edit.edit;
			state.prankPage = edit.prankPage;
		}
		byte completionPercent = CompletionPercent;
		bool flag2 = state.completionPercent != completionPercent;
		state.completionPercent = completionPercent;
		if (doodleBoardComponent != null)
		{
			doodleBoardComponent.ApplyState(state);
		}
		else
		{
			doodlePainting.state = state;
		}
		if (doodleBoardComponent != null)
		{
			if (!flag | flag2)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(state);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(edit, sender, includeHost: false);
			}
		}
		if (IsDrawingTime && state.IsComplete(edit.prankPage))
		{
			FinishPainting(doodlePainting, edit.prankPage);
		}
	}

	private void ExitDrawing()
	{
		if (artist == null)
		{
			return;
		}
		if (BrushHeld && surface != null && IsDrawingTime)
		{
			SampleDrawing(finishStroke: true);
		}
		ResetBrushMotion();
		ActiveCanvas?.Flush();
		SetPenPose(ArtPenPose.None);
		FlushProgress();
		if (surface != null)
		{
			surface.EndDrawingView(MonoSingletonT<SceneManager>.IsSingletonActive() ? MonoSingletonT<SceneManager>.Instance.MainCamera : null);
			surface.PositionDrawingPen(null);
		}
		artist = null;
		artistUID = 0uL;
		previousPixel = null;
		draggedUV = null;
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			InputManager instance = MonoSingletonT<InputManager>.Instance;
			instance.UseInputSuspended -= ExitDrawing;
			if (instance.PlayerInputContext == this)
			{
				instance.PlayerInputContext = null;
			}
		}
	}

	public override void OnPassive()
	{
		WatchCamera(watch: false);
		pendingTurnStudent = 0uL;
		FlushProgress();
		ExitDrawing();
		if (surface != null)
		{
			surface.PositionDrawingPen(null);
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		ReleaseSurface();
		surface = obj.GetComponentInChildren<DoodleBoard>(includeInactive: true);
		table = obj.GetComponentInParent<TableConfig>();
		layout = ((table != null) ? table.GetComponentInParent<TableSettingConfig>() : null);
		if (surface != null)
		{
			ownsPatterns = layout == null;
			patterns = (ownsPatterns ? new DoodlePatternCache() : layout.DrawingPatterns);
			surface.Bind(base.owner.UID);
			RefreshPage();
		}
		if (table != null)
		{
			table.DrawingBoard = this;
			ShowStudentPainting(table.DrawerOccupant);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ReleaseSurface();
	}

	private void ReleaseSurface()
	{
		WatchCamera(watch: false);
		pendingTurnStudent = 0uL;
		FlushProgress();
		ExitDrawing();
		if (surface != null)
		{
			surface.Unbind();
		}
		if (ownsPatterns)
		{
			patterns?.Clear();
		}
		patterns = null;
		ownsPatterns = false;
		surface = null;
		if (table != null && table.DrawingBoard == this)
		{
			table.DrawingBoard = null;
		}
		table = null;
		seatedAnimation = null;
		penModel = null;
		seatedPenGrip = null;
		seatedShrink = null;
		layout = null;
	}

	public override void OnRecycle()
	{
		ReleaseSurface();
		DetachPainting();
		painting = new DoodlePainting();
		receivedState = false;
		seatOpen = false;
		closedLocalRevision = null;
		closingSeats?.Clear();
		nextQuery = 0f;
		nextProgressSend = 0f;
		progressPending = false;
	}

	public override void OnLateUpdate(float deltaTime)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (NpcDisplayDue)
		{
			float num = Mathf.Min(State.CompletionFill, State.homeFill + (Time.time - npcDisplayStartedAt) * State.npcFillPerSecond);
			surface?.SetCanvas(prank: false, null, num, -1, scratch: false, GetPageArtwork(prank: false));
			nextNpcDisplay = ((num >= State.CompletionFill) ? float.PositiveInfinity : (Time.time + 0.1f));
		}
		bool flag = localPlayer != null && seatedAnimation?.owner == localPlayer;
		WatchCamera(flag);
		if (artist != null && (!flag || artist != localPlayer || artistUID != artist.UID || MonoSingletonT<InputManager>.Instance.PlayerInputContext != this || !MonoSingletonT<InputManager>.Instance.CanReadGameplayInput || !CanAimAtPaper(artist)))
		{
			ExitDrawing();
		}
		if (BrushHeld && centerViewProgress < 1f)
		{
			float t = (float)((Time.unscaledTimeAsDouble - centerViewStartedAt) / 0.20000000298023224);
			float num2 = Mathf.SmoothStep(0f, 1f, t);
			float fraction = (num2 - centerViewProgress) / (1f - centerViewProgress);
			artist.GetComponent<CameraComponent>()?.BlendSeatedLookToward(SketchCenter, fraction);
			centerViewProgress = num2;
		}
		if (artist == null)
		{
			AnimationComponent animationComponent = seatedAnimation;
			if ((animationComponent != null && animationComponent.HasArtPen) || (surface != null && surface.PenInHand))
			{
				UpdateDrawingPen();
			}
		}
		if (progressPending && Time.unscaledTime >= nextProgressSend)
		{
			FlushProgress();
		}
		if (NeedsInitialState && Time.unscaledTime >= nextQuery && NetworkClient.isConnected && !NetRuntime.IsServer)
		{
			NetworkConnectionToServer connection = NetworkClient.connection;
			if (connection != null && connection.isAuthenticated)
			{
				UnitMessageHandler.QueueDoodleQuery(base.owner.UID, nextQuery > 0f);
				nextQuery = Time.unscaledTime + 2f;
			}
		}
	}

	private void WatchCamera(bool watch)
	{
		if (watchingCamera != watch)
		{
			watchingCamera = watch;
			if (watch)
			{
				CinemachineCore.CameraUpdatedEvent.AddListener(OnCameraUpdated);
			}
			else
			{
				CinemachineCore.CameraUpdatedEvent.RemoveListener(OnCameraUpdated);
			}
		}
	}

	private void OnCameraUpdated(CinemachineBrain brain)
	{
		Camera outputCamera = brain.OutputCamera;
		if (outputCamera == null || outputCamera != MonoSingletonT<SceneManager>.Instance.MainCamera)
		{
			return;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		if (!instance.CanReadGameplayInput || (instance.PlayerInputContext != null && instance.PlayerInputContext != this) || !TryAimAtPaper(localPlayer, outputCamera))
		{
			ExitDrawing();
			return;
		}
		if (artist == null)
		{
			int num;
			if (IsDrawingTime && instance.IsUseActionPressed(eCmdType.UseItem))
			{
				MouthItemUseComponent component = localPlayer.GetComponent<MouthItemUseComponent>();
				num = ((component == null || component.currentMouthItem?.UnitSubType != EUnitSubType.BubbleGum) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			EnterDrawing(localPlayer);
			if (num != 0)
			{
				HandleButton(eCmdType.UseItem, eClickType.Down);
			}
		}
		UpdateDrawingPen();
		surface.UpdateDrawingAim(outputCamera, BrushUV);
		if (BrushHeld)
		{
			SampleDrawing();
			UpdateBrushMotion();
		}
		ActiveCanvas?.Flush();
	}

	private void UpdateDrawingPen()
	{
		if (surface == null || !surface.isActiveAndEnabled)
		{
			return;
		}
		Unit unit = seatedAnimation?.owner;
		Animator animator = seatedAnimation?.animator;
		if (animator != null && animator.isInitialized && unit != null && unit.isActived && unit.IsSitting && !unit.IsDead && seatedAnimation.HasArtPen && animator.GetBool(SeatedPoseState.Ready) && table != null && table.DrawerOccupant == unit)
		{
			if (penModel != unit.model || seatedPenGrip == null)
			{
				penModel = unit.model;
				seatedPenGrip = unit.GetPartRoot(EUnitPartType.PlayerAnim_Pen);
			}
			surface.PositionDrawingPen(seatedPenGrip, seatedShrink?.ScaleFactor ?? 1f, unit == artist);
		}
		else
		{
			surface.PositionDrawingPen(null);
		}
	}

	internal static Vector2Int Pixel(Vector2 uv)
	{
		return new Vector2Int(Mathf.RoundToInt(Mathf.Clamp01(uv.x) * 767f), Mathf.RoundToInt(Mathf.Clamp01(uv.y) * 575f));
	}

	private void EnsureLocalCanvas()
	{
		if (ActiveCanvas != null || artist == null || !HasStudentPainting(artistUID))
		{
			return;
		}
		bool prankPage = State.prankPage;
		DoodleItemArtwork pageArtwork = GetPageArtwork(prankPage);
		DoodlePropPattern doodlePropPattern = patterns.Get(prankPage ? State.subject : 0, pageArtwork);
		if (doodlePropPattern != null)
		{
			DoodleCanvas doodleCanvas = new DoodleCanvas(doodlePropPattern, surface.UsesModelPages && pageArtwork != null, surface.BrushPixelAspect);
			if (prankPage)
			{
				painting.prankCanvas = doodleCanvas;
			}
			else
			{
				painting.homeCanvas = doodleCanvas;
			}
		}
	}

	private void RequestPageTurn(ulong studentUID)
	{
		if (HasStudentPainting(studentUID))
		{
			TurnPage();
		}
		else
		{
			pendingTurnStudent = ((pendingTurnStudent == studentUID) ? 0 : studentUID);
		}
	}

	private void TurnPage()
	{
		if (BrushHeld)
		{
			SampleDrawing(finishStroke: true);
		}
		DoodleState state = State;
		state.prankPage = !state.prankPage;
		SubmitEdit(state);
	}

	private void FinishPainting(DoodlePainting work, bool prank)
	{
		DoodleState state = work.state;
		int num = (prank ? state.subject : 0);
		DoodleBrushSettings doodleBrushSetting = ConfigManager.DoodleBrushSetting;
		if (prank)
		{
			if (num > 0)
			{
				StudentItemWeights.RefreshRefillCooldown(state.studentUID, num, "完成画稿");
				if (table != null)
				{
					GrantPaintingItem(table, num, state.studentUID).Forget();
				}
			}
			state.prankRound++;
			state.prankFill = 0f;
			state.subject = DoodlePropPattern.ChooseSubject(doodleBrushSetting, state.studentUID, num);
		}
		else
		{
			int num2 = doodleBrushSetting.ChooseHomePicture(state.homePicture);
			if (num2 == 0)
			{
				return;
			}
			state.homeRound++;
			work.npcSketchSeconds = 0f;
			state.homePicture = num2;
			state.homeFill = 0f;
		}
		state.npcFillPerSecond = 0f;
		state.revision++;
		state.completionPercent = CompletionPercent;
		state.edit = 0u;
		DoodleBoardComponent doodleBoardComponent = ((work == painting) ? this : work.board);
		if (doodleBoardComponent != null)
		{
			doodleBoardComponent.Publish(state);
		}
		else
		{
			if (prank)
			{
				work.ClearPrankCanvas();
			}
			else
			{
				work.ClearHomeCanvas();
			}
			work.state = state;
		}
		if (num < 0)
		{
			MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(state.studentUID, Mathf.Max(0f, ConfigManager.GameSetting.ArtPrankPictureTrickCount));
		}
	}

	private async UniTask GrantPaintingItem(TableConfig seat, int itemID, ulong studentUID)
	{
		ulong boardUID = base.owner.UID;
		Unit unit = null;
		for (int layer = 0; layer < 2; layer++)
		{
			DrawerComponent storage = seat.GetDrawerUnit(layer == 1)?.GetComponent<DrawerComponent>();
			if (storage != null && storage.HasStorageCapacity())
			{
				unit = await storage.AddItemOnServerAsync(itemID, 0uL, base.owner.ID);
				if (unit != null)
				{
					break;
				}
				if (seat == null || table != seat)
				{
					return;
				}
				Unit unit2 = base.owner;
				if (unit2 == null || unit2.UID != boardUID || !storage.IsActive || storage.HasStorageCapacity())
				{
					return;
				}
			}
		}
		if (unit != null && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			StudentItemWeights.OnRefillItemSpawned(studentUID, itemID);
			DoodleItemGranted_S2C doodleItemGranted_S2C = new DoodleItemGranted_S2C
			{
				studentUID = studentUID
			};
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer != null && localPlayer.UID == studentUID)
			{
				OnItemGranted(doodleItemGranted_S2C);
			}
			else if (NetworkServer.active && MonoSingletonT<RoomManager>.IsSingletonActive())
			{
				MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetConnectByPlayerUID(studentUID)?.Send(doodleItemGranted_S2C);
			}
		}
	}

	internal static void OnItemGranted(DoodleItemGranted_S2C notice)
	{
		if (MonoSingletonT<UnitManager>.IsSingletonActive() && MonoSingletonT<UnitManager>.Instance.localPlayer?.UID == notice.studentUID)
		{
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_DoodleItemReward");
			if (MonoSingletonT<AudioManager>.IsSingletonActive())
			{
				MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_findinTrash);
			}
		}
	}

	private void Publish(DoodleState next)
	{
		next.boardUID = base.owner.UID;
		ApplyState(next);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(next);
	}

	internal void ShowStudentPainting(Unit student)
	{
		seatedAnimation = student?.GetComponent<AnimationComponent>();
		seatedShrink = student?.GetComponent<PlayerShrinkComponent>();
		penModel = null;
		seatedPenGrip = null;
		if (!NetRuntime.IsAuthority || table == null || student == null || !student.IsStudent || student.UID == 0L || (seatOpen && student.UID == State.studentUID))
		{
			return;
		}
		if (student.UID == State.studentUID)
		{
			seatOpen = true;
			DoodleState state = State;
			state.revision++;
			state.edit = 0u;
			Publish(state);
			return;
		}
		DoodlePainting doodlePainting = ((layout != null) ? layout.GetStudentPainting(student.UID) : new DoodlePainting());
		if (doodlePainting.state.boardUID == 0L)
		{
			doodlePainting.state.homePicture = ConfigManager.DoodleBrushSetting.ChooseHomePicture();
		}
		doodlePainting.state.studentUID = student.UID;
		doodlePainting.state.completionPercent = CompletionPercent;
		if (doodlePainting.state.subject == 0)
		{
			doodlePainting.state.subject = DoodlePropPattern.ChooseSubject(ConfigManager.DoodleBrushSetting, student.UID);
		}
		doodlePainting.board?.DisplayPainting(new DoodlePainting());
		DisplayPainting(doodlePainting);
	}

	internal void CloseSeat(ulong uid, bool disconnected = false)
	{
		if (pendingTurnStudent == uid)
		{
			pendingTurnStudent = 0uL;
		}
		AnimationComponent animationComponent = seatedAnimation;
		if (animationComponent != null && animationComponent.owner?.UID == uid)
		{
			seatedAnimation = null;
		}
		if (!HasStudentPainting(uid))
		{
			return;
		}
		if (artist != null && artistUID == uid)
		{
			ExitDrawing();
		}
		if (!seatOpen)
		{
			return;
		}
		seatOpen = false;
		if (disconnected)
		{
			return;
		}
		NetworkConnectionToClient networkConnectionToClient = MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetConnectByPlayerUID(uid);
		if (networkConnectionToClient != null && networkConnectionToClient != NetworkServer.localConnection)
		{
			if (closingSeats == null)
			{
				closingSeats = new Dictionary<uint, (DoodlePainting, uint, uint)>();
			}
			closingSeats[State.revision] = (painting, State.homeRound, State.prankRound);
			networkConnectionToClient.Send(new DoodleCloseSeat
			{
				boardUID = base.owner.UID,
				studentUID = uid,
				revision = State.revision
			});
		}
	}

	internal void FlushClosingSeat(DoodleCloseSeat seat)
	{
		if (HasStudentPainting(seat.studentUID) && State.revision == seat.revision)
		{
			closedLocalRevision = seat.revision;
			if (artist != null)
			{
				ExitDrawing();
			}
			else
			{
				FlushProgress();
			}
		}
	}

	internal void ConfirmClosedSeat(DoodleCloseSeat seat)
	{
		if (closingSeats != null && closingSeats.TryGetValue(seat.revision, out (DoodlePainting, uint, uint) value) && value.Item1.state.studentUID == seat.studentUID)
		{
			closingSeats.Remove(seat.revision);
		}
	}

	private void DetachPainting()
	{
		if (painting.board == this)
		{
			painting.board = null;
		}
		else
		{
			painting.ClearCanvas();
		}
	}

	private void DisplayPainting(DoodlePainting next)
	{
		CloseSeat(State.studentUID);
		surface?.FinishPageReplacement();
		FlushProgress();
		nextProgressSend = 0f;
		uint revision = State.revision + 1;
		DetachPainting();
		painting = next;
		seatOpen = next.state.studentUID != 0;
		if (layout != null && next.state.studentUID != 0L)
		{
			next.board = this;
		}
		next.state.npcFillPerSecond = 0f;
		next.state.boardUID = base.owner.UID;
		next.state.revision = revision;
		next.state.edit = 0u;
		ResetStroke();
		RefreshArtist(studentChanged: true);
		RefreshPage();
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(State);
	}

	internal void ApplyState(DoodleState next, float? receivedAt = null)
	{
		if (next.revision < State.revision)
		{
			return;
		}
		if (next.revision == State.revision && next.edit < State.edit)
		{
			next.edit = State.edit;
			next.prankPage = State.prankPage;
			next.homeFill = Mathf.Max(State.homeFill, next.homeFill);
			next.prankFill = Mathf.Max(State.prankFill, next.prankFill);
		}
		receivedState = true;
		if (next.npcFillPerSecond > 0f && NetworkClient.active && !NetworkServer.active)
		{
			npcDisplayStartedAt = receivedAt ?? Time.time;
			nextNpcDisplay = Time.time;
		}
		bool flag = State.prankFill != next.prankFill;
		bool flag2 = State.homeFill != next.homeFill || (State.npcFillPerSecond > 0f && next.npcFillPerSecond == 0f);
		bool flag3 = State.prankPage != next.prankPage;
		bool flag4 = State.revision != next.revision;
		bool flag5 = State.studentUID != next.studentUID;
		if (flag5)
		{
			surface?.FinishPageReplacement();
		}
		if (flag4 | flag5)
		{
			FlushProgress();
		}
		if (flag3 && !flag4 && !flag5 && surface != null && (!NetworkServer.active || NetworkClient.active))
		{
			surface.ShowPage(next.prankPage, animate: true, IsLocalStudentPainting);
		}
		if (flag4 | flag3 | flag5)
		{
			progressPending = false;
		}
		if (flag5 && !NetRuntime.IsAuthority)
		{
			DetachPainting();
			if (layout != null && next.studentUID != 0L)
			{
				painting = layout.GetStudentPainting(next.studentUID);
				DoodleBoardComponent board = painting.board;
				if (board != null && board != this)
				{
					board.ExitDrawing();
					board.surface?.FinishPageReplacement();
					board.painting = new DoodlePainting
					{
						state = painting.state
					};
					board.RefreshPage();
				}
				painting.board = this;
			}
			else
			{
				painting = new DoodlePainting();
			}
		}
		bool flag6 = painting.state.homeRound != next.homeRound || painting.state.homePicture != next.homePicture;
		bool flag7 = painting.state.prankRound != next.prankRound || painting.state.subject != next.subject;
		bool flag8 = (next.prankPage ? (next.prankRound > State.prankRound) : (next.homeRound > State.homeRound));
		if (((!flag5 && !flag3) & flag8) && surface != null && (!NetworkServer.active || NetworkClient.active) && surface.TurnToNextPicture(ActiveCanvas, IsLocalStudentPainting))
		{
			if (next.prankPage)
			{
				painting.prankCanvas = null;
			}
			else
			{
				painting.homeCanvas = null;
			}
		}
		if (flag6)
		{
			painting.ClearHomeCanvas();
		}
		if (flag7)
		{
			painting.ClearPrankCanvas();
		}
		if (flag4 && painting.state.studentUID == next.studentUID)
		{
			if (painting.homeCanvas != null)
			{
				next.homeFill = Mathf.Max(next.homeFill, painting.homeCanvas.Coverage);
			}
			if (painting.prankCanvas != null)
			{
				next.prankFill = Mathf.Max(next.prankFill, painting.prankCanvas.Coverage);
			}
		}
		if ((flag4 | flag5 | flag3) || (next.prankPage ? flag7 : flag6))
		{
			previousPixel = null;
			nextSample = 0.0;
			ResetBrushMotion(resetDrawSpeed: true);
		}
		painting.state = next;
		if (flag4 | flag5 | flag3 | flag7 | flag6)
		{
			RefreshPage();
		}
		else if (surface != null)
		{
			if (flag2 && painting.homeCanvas == null)
			{
				RefreshPageContent(prank: false);
			}
			if (flag && painting.prankCanvas == null)
			{
				RefreshPageContent(prank: true);
			}
		}
		RefreshArtist(flag5);
	}

	private void ResetStroke()
	{
		ResetBrushMotion();
		if (BrushHeld)
		{
			SetPenPose(ArtPenPose.Holding);
		}
		draggedUV = null;
		previousPixel = null;
	}

	private void UpdateBrushMotion()
	{
		if (surface.IsPageTurning || !HasStudentPainting(artistUID) || ActiveCanvas == null)
		{
			ResetBrushMotion(resetDrawSpeed: true);
			return;
		}
		Vector2 brushUV = BrushUV;
		Vector2 vector5 = brushUV - (previousBrushUV ?? brushUV);
		previousBrushUV = brushUV;
		float unscaledDeltaTime = Time.unscaledDeltaTime;
		if (unscaledDeltaTime <= 0f)
		{
			return;
		}
		float magnitude = new Vector2(vector5.x * 767f, vector5.y * 575f).magnitude;
		DoodleBrushSettings doodleBrushSetting = ConfigManager.DoodleBrushSetting;
		strokeSamplePixels += magnitude;
		strokeSampleSeconds += unscaledDeltaTime;
		if (strokeSampleSeconds >= 0.2f || (awaitingFirstMotion && magnitude > 0f))
		{
			float t = doodleBrushSetting.NormalizeBrushSpeed(strokeSamplePixels / strokeSampleSeconds);
			float artDrawSpeed = Mathf.Max(1f, Mathf.Round(Mathf.Lerp(0.5f, 2f, t) * 4f) * 0.25f);
			seatedAnimation?.SetArtDrawSpeed(artDrawSpeed);
			strokeSamplePixels = (strokeSampleSeconds = 0f);
			awaitingFirstMotion = false;
		}
		float num = doodleBrushSetting.NormalizeBrushSpeed(magnitude / unscaledDeltaTime);
		EventInstance eventInstance;
		if (brushSound.hasHandle())
		{
			brushSound.setParameterByName("BrushSpeed", num);
		}
		else if (!(num <= 0f) && MonoSingletonT<AudioManager>.IsSingletonActive() && MonoSingletonT<AudioManager>.Instance.TryCreateEventInstance(AudioEvents.sfx_pain_sfx, out eventInstance))
		{
			if (eventInstance.setParameterByName("BrushSpeed", num, ignoreseekspeed: true) == RESULT.OK && eventInstance.start() == RESULT.OK)
			{
				brushSound = eventInstance;
			}
			else
			{
				eventInstance.release();
			}
		}
	}

	private void ResetBrushMotion(bool resetDrawSpeed = false)
	{
		if (resetDrawSpeed && BrushHeld && previousBrushUV.HasValue)
		{
			seatedAnimation?.SetArtDrawSpeed(1f);
			awaitingFirstMotion = true;
		}
		strokeSamplePixels = (strokeSampleSeconds = 0f);
		previousBrushUV = null;
		if (brushSound.hasHandle())
		{
			brushSound.stop(STOP_MODE.ALLOWFADEOUT);
			brushSound.release();
			brushSound.clearHandle();
		}
	}

	private void SetPenPose(ArtPenPose pose)
	{
		artist?.GetComponent<AnimationComponent>()?.SetArtPenPose(pose);
	}

	private void RefreshArtist(bool studentChanged)
	{
		if (((artist != null) & studentChanged) && State.studentUID != artistUID)
		{
			ExitDrawing();
		}
		if (pendingTurnStudent != 0L)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer?.UID != pendingTurnStudent || !CanInteract(localPlayer))
			{
				pendingTurnStudent = 0uL;
			}
			else if (HasStudentPainting(pendingTurnStudent))
			{
				pendingTurnStudent = 0uL;
				TurnPage();
			}
		}
	}

	private DoodleItemArtwork GetPageArtwork(bool prank)
	{
		if (!prank)
		{
			return ConfigManager.DoodleBrushSetting.GetHomePicture(State.homePicture);
		}
		return ConfigManager.DoodleBrushSetting.FindArtwork(State.subject);
	}

	private void RefreshPage()
	{
		if (!(surface == null))
		{
			surface.ShowPage(State.prankPage, animate: false);
			EnsureLocalCanvas();
			RefreshPageContent(prank: false);
			RefreshPageContent(prank: true);
		}
	}

	private void RefreshPageContent(bool prank)
	{
		if ((!NetworkServer.active || NetworkClient.active) && (surface.UsesModelPages || State.prankPage == prank))
		{
			DoodleCanvas doodleCanvas = (prank ? painting.prankCanvas : painting.homeCanvas);
			DoodleItemArtwork pageArtwork = GetPageArtwork(prank);
			if (doodleCanvas != null)
			{
				doodleCanvas.Flush();
				surface.SetCanvas(prank, doodleCanvas.Texture, 1f, -1, doodleCanvas.IsScratchMask, pageArtwork);
			}
			else if (!prank)
			{
				surface.SetCanvas(prank: false, null, State.homeFill, -1, scratch: false, pageArtwork);
			}
			else
			{
				bool scratch = surface.UsesModelPages && pageArtwork != null;
				DoodlePropPattern doodlePropPattern = ((State.prankFill > 0f) ? patterns.Get(State.subject, pageArtwork) : null);
				surface.SetCanvas(prank: true, doodlePropPattern?.PreviewTexture ?? Texture2D.whiteTexture, 1f, doodlePropPattern?.RevealEnd(State.prankFill) ?? 0, scratch, pageArtwork);
			}
		}
	}
}
