using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;

public class ExamPaperComponent : UnitComponent, IInterectComponent, IUnitComponent, IComponent, IRecycle, IDisposable
{
	public ExamPaperData data;

	public ExamPaperConfig config;

	private Collider[] paperColliders;

	private bool[] originalColliderEnabled;

	private bool originalRendererEnabled;

	private bool originalViewEnabled;

	private bool? appliedAvailability;

	private bool hasSnapshot;

	private float nextSnapshotQuery;

	private uint snapshotEpoch;

	private uint requiredPaperRevision;

	private uint requiredPaperEpoch;

	private ExamQuestion[] displayQuestions = Array.Empty<ExamQuestion>();

	private readonly Dictionary<int, int> displayNumbers = new Dictionary<int, int>();

	private readonly List<int> completedNumbers = new List<int>();

	private ExamAnswerFinished_C2S pendingAnswer;

	private PenComponent writingPen;

	private int writingPenVersion;

	private ulong writingSeatUID;

	private bool finishSent;

	private double writeStarted;

	private float writeDuration;

	private uint peekRequest;

	private ulong peekStudent;

	private bool peekConsumed;

	private bool peekSubmitted;

	private bool peekHeld;

	private float peekSubmittedAt;

	private float peekStarted;

	public TableConfig Table { get; private set; }

	public bool HasWriteRequest => pendingAnswer.RequestID != 0;

	private bool IsPaperAvailable
	{
		get
		{
			if (!(Table == null))
			{
				return Table.IsExamDesk;
			}
			return true;
		}
	}

	public Unit SeatOwner => Table?.GetChairUnit()?.GetComponent<ChairComponent>()?.sitter;

	public ulong PaperStudentUID => base.owner.GetData<RoleData>().NetData.ExamPaperStudentUID;

	public void OnSelect(Unit unit, RaycastHit hit)
	{
		if ((CanInteract() || CanPeek(unit)) && !SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Interection, new UIInterectData
			{
				Target = base.owner
			}).Forget();
			MsgCenter.Broadcast(310, argument0: true);
		}
	}

	public void OnDisSelect()
	{
		CancelPeek();
		SingletonT<UIManager>.Instance.CloseUI(EUIWindowType.Interection);
		MsgCenter.Broadcast(310, argument0: false);
	}

	public void OnUse(bool use, bool local)
	{
	}

	public bool IsProgressReady(Unit player)
	{
		if (player != null && hasSnapshot && snapshotEpoch == ExamAuthority.Epoch)
		{
			return base.owner.GetData<RoleData>().NetData.ExamPaperStudentUID == player.UID;
		}
		return false;
	}

	public override void Init(Unit unit)
	{
		base.Init(unit);
		data = unit.GetData<ExamPaperData>();
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		config = obj.GetComponentInChildren<ExamPaperConfig>(includeInactive: true);
		CacheQuestionNumbers();
		Table = obj.GetComponentInParent<TableConfig>();
		data.State.ReplaceCompleted(base.owner.GetData<RoleData>().NetData.ExamPaperCompletedQuestions);
		hasSnapshot = NetRuntime.IsServer || (hasSnapshot && snapshotEpoch == ExamAuthority.Epoch);
		ExamAuthority.RestorePending(base.owner);
		paperColliders = obj.GetComponentsInChildren<Collider>(includeInactive: true);
		originalColliderEnabled = new bool[paperColliders.Length];
		for (int i = 0; i < paperColliders.Length; i++)
		{
			originalColliderEnabled[i] = paperColliders[i].enabled;
		}
		originalRendererEnabled = config != null && config.paperRenderer != null && config.paperRenderer.enabled;
		originalViewEnabled = config != null && config.view != null && config.view.enabled;
		appliedAvailability = null;
		if (config != null && config.view != null)
		{
			config.view.Bind(this, config, data.State);
		}
		RefreshAvailability();
	}

	private void RefreshAvailability()
	{
		if (config == null)
		{
			return;
		}
		bool isPaperAvailable = IsPaperAvailable;
		if (appliedAvailability == isPaperAvailable)
		{
			return;
		}
		appliedAvailability = isPaperAvailable;
		if (!isPaperAvailable)
		{
			config.view?.Exit();
		}
		if (config.paperRenderer != null)
		{
			config.paperRenderer.enabled = isPaperAvailable && originalRendererEnabled;
		}
		if (config.view != null)
		{
			config.view.enabled = isPaperAvailable && originalViewEnabled;
		}
		for (int i = 0; i < paperColliders.Length; i++)
		{
			if (paperColliders[i] != null)
			{
				paperColliders[i].enabled = isPaperAvailable && originalColliderEnabled[i];
			}
		}
		if (isPaperAvailable)
		{
			RefreshSeatProgress();
		}
	}

	private void RestorePresentation()
	{
		if (config != null)
		{
			if (config.paperRenderer != null)
			{
				config.paperRenderer.enabled = originalRendererEnabled;
			}
			if (config.view != null)
			{
				config.view.enabled = originalViewEnabled;
			}
		}
		if (paperColliders != null)
		{
			for (int i = 0; i < paperColliders.Length; i++)
			{
				if (paperColliders[i] != null)
				{
					paperColliders[i].enabled = originalColliderEnabled[i];
				}
			}
		}
		paperColliders = null;
		originalColliderEnabled = null;
		appliedAvailability = null;
		displayQuestions = Array.Empty<ExamQuestion>();
		displayNumbers.Clear();
	}

	private bool CanInteract()
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (config?.view != null && !config.view.IsInteracting)
		{
			return CanBeUsedBy(localPlayer);
		}
		return false;
	}

	public bool CanBeUsedBy(Unit player)
	{
		if (!base.IsActive || !IsPaperAvailable || config == null || player == null || !player.isActived || !player.IsStudent || player.IsDead || player.IsStun || player.BodyActionsBlocked || player.BedBlocksItems)
		{
			return false;
		}
		if (Table == null)
		{
			return true;
		}
		Unit chairUnit = Table.GetChairUnit();
		if (chairUnit == null || !player.IsSitting || player.currentSitUnit != chairUnit || SeatOwner != player)
		{
			return false;
		}
		if (!(Table.examPaperObject == null))
		{
			return Table.GetExamPaperUnit() == base.owner;
		}
		return true;
	}

	public void GetInterectShow(ref List<InterectData> entries)
	{
		entries.Clear();
		if (CanInteract())
		{
			entries.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Exam_ViewPaper")));
		}
		else if (CanPeek(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			entries.Add(new InterectData(eCmdType.Interect1, SingletonT<LocalizationMgr>.Instance.GetText("Exam_PeekPaper"), hold: false, holdCheck: true));
		}
	}

	public void Interect(eCmdType command, eClickType click, float holdTime)
	{
		if (!HandlePeekInput(command, click) && command == eCmdType.Interect1 && click == eClickType.Down && CanInteract())
		{
			config.view?.Enter();
		}
	}

	public override void OnUpdate(float delta)
	{
		base.OnUpdate(delta);
		if (!base.IsActive)
		{
			return;
		}
		RefreshAvailability();
		if (appliedAvailability == true || peekRequest != 0)
		{
			if (NetRuntime.IsServer && Table != null && appliedAvailability == true && (!hasSnapshot || snapshotEpoch != ExamAuthority.Epoch))
			{
				RefreshSeatProgress();
			}
			UpdatePeek();
			if (!NetRuntime.IsServer && appliedAvailability == true && (!hasSnapshot || snapshotEpoch != ExamAuthority.Epoch) && Time.unscaledTime >= nextSnapshotQuery)
			{
				ExamAuthority.QueryPaper(base.owner.UID, nextSnapshotQuery > 0f);
				nextSnapshotQuery = Time.unscaledTime + 1f;
			}
			if (appliedAvailability == true)
			{
				config.view?.Tick();
			}
		}
	}

	public void RefreshSeatProgress()
	{
		if (NetRuntime.IsServer && IsPaperAvailable && !(Table == null) && !(config == null))
		{
			Unit unit = SeatOwner;
			if (unit != null && (!unit.isActived || !unit.IsStudent))
			{
				unit = null;
			}
			UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
			ulong num = unit?.UID ?? 0;
			if (!hasSnapshot || snapshotEpoch != ExamAuthority.Epoch || (unit != null && netData.ExamPaperStudentUID != num))
			{
				BindStudentProgress(unit, (unit != null) ? ExamAuthority.GetStudent(unit).Completed : null);
			}
		}
	}

	public bool GrantInspiration(int number)
	{
		int displayNumber = GetDisplayNumber(number);
		if (!IsPaperAvailable || config == null || displayNumber < 1)
		{
			return false;
		}
		if (NetRuntime.IsServer)
		{
			return ExamAuthority.Grant(MonoSingletonT<UnitManager>.Instance.localPlayer, displayNumber, config.testUnlimitedInspiration ? float.PositiveInfinity : config.inspirationSeconds);
		}
		return false;
	}

	private void CacheQuestionNumbers()
	{
		displayNumbers.Clear();
		ExamQuestion[] array = config?.questions ?? Array.Empty<ExamQuestion>();
		List<int> questionOrder = ExamPaperLayout.GetQuestionOrder(array);
		displayQuestions = new ExamQuestion[questionOrder.Count];
		for (int i = 0; i < questionOrder.Count; i++)
		{
			ExamQuestion examQuestion = array[questionOrder[i]];
			displayQuestions[i] = examQuestion;
			if (!displayNumbers.TryGetValue(examQuestion.number, out var value) || questionOrder[i] < questionOrder[value - 1])
			{
				displayNumbers[examQuestion.number] = i + 1;
			}
		}
	}

	public ExamQuestion FindDisplayQuestion(int displayNumber)
	{
		if (displayNumber <= 0 || displayNumber > displayQuestions.Length)
		{
			return null;
		}
		return displayQuestions[displayNumber - 1];
	}

	public int GetDisplayNumber(int internalNumber)
	{
		if (!displayNumbers.TryGetValue(internalNumber, out var value))
		{
			return -1;
		}
		return value;
	}

	public bool IsDisplayQuestionCompleted(int displayNumber)
	{
		ExamQuestion examQuestion = FindDisplayQuestion(displayNumber);
		if (examQuestion != null)
		{
			return data.State.IsCompleted(examQuestion.number);
		}
		return false;
	}

	public bool GrantDisplayInspiration(int displayNumber, float duration)
	{
		ExamQuestion examQuestion = FindDisplayQuestion(displayNumber);
		if (examQuestion != null)
		{
			return data.State.Grant(examQuestion.number, Time.time, duration);
		}
		return false;
	}

	public void CompleteDisplayAnswer(int displayNumber)
	{
		ExamQuestion examQuestion = FindDisplayQuestion(displayNumber);
		if (examQuestion != null)
		{
			data.State.Complete(examQuestion.number);
		}
	}

	public bool BeginWriting(int number)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		StudentExamMemoryComponent studentExamMemoryComponent = localPlayer?.GetComponent<StudentExamMemoryComponent>();
		int displayNumber = GetDisplayNumber(number);
		if (displayNumber < 1 || HasWriteRequest || studentExamMemoryComponent == null || !studentExamMemoryComponent.HasSnapshot || !IsProgressReady(localPlayer) || !ExamAuthority.IsExamInProgress || !CanBeUsedBy(localPlayer) || !localPlayer.IsSitting || localPlayer.currentSitUnit == null)
		{
			return false;
		}
		PenComponent penComponent = localPlayer.GetComponent<StudentItemUseComponent>()?.currentHoldUnit?.GetComponent<PenComponent>();
		if (penComponent == null || !penComponent.CanWriteExamWith(localPlayer) || !data.State.Begin(number, Time.time))
		{
			return false;
		}
		writingPen = penComponent;
		writingPenVersion = penComponent.HoldVersion;
		writingSeatUID = localPlayer.currentSitUnit.UID;
		pendingAnswer = new ExamAnswerFinished_C2S
		{
			Epoch = ExamAuthority.Epoch,
			StudentUID = localPlayer.UID,
			PaperUID = base.owner.UID,
			RequestID = studentExamMemoryComponent.NextRequest(),
			Question = displayNumber
		};
		finishSent = false;
		writeStarted = Time.timeAsDouble;
		writeDuration = Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.examWriteSeconds);
		return true;
	}

	public void InterruptWriting()
	{
		pendingAnswer = default;
		writingPen = null;
		finishSent = false;
		data.State.Interrupt();
	}

	public void ApplyWriteResult(ExamWriteResult result)
	{
		if (result.Status == ExamWriteStatus.PeekCompleted || result.Status == ExamWriteStatus.PeekRejected)
		{
			if (result.RequestID == peekRequest)
			{
				FinishLocalPeek();
			}
		}
		else if (HasWriteRequest && result.Epoch == pendingAnswer.Epoch && result.UserUID == pendingAnswer.StudentUID && result.RequestID == pendingAnswer.RequestID)
		{
			InterruptWriting();
		}
	}

	public void ReleaseWriting()
	{
		if (!TrySubmitWriting())
		{
			InterruptWriting();
		}
	}

	private bool TrySubmitWriting()
	{
		if (!HasWriteRequest)
		{
			return false;
		}
		if (finishSent)
		{
			return true;
		}
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (pendingAnswer.Epoch != ExamAuthority.Epoch || !ExamAuthority.IsExamInProgress || !CanBeUsedBy(localPlayer) || localPlayer.UID != pendingAnswer.StudentUID || !localPlayer.IsSitting || localPlayer.currentSitUnit?.UID != writingSeatUID || writingPen == null || writingPen.HoldVersion != writingPenVersion || localPlayer.GetComponent<StudentItemUseComponent>()?.currentHoldUnit != writingPen.owner || !writingPen.CanWriteExamWith(localPlayer))
		{
			InterruptWriting();
			return false;
		}
		if (Time.timeAsDouble - writeStarted < (double)writeDuration)
		{
			return false;
		}
		finishSent = true;
		ExamAuthority.SubmitAnswer(pendingAnswer);
		return true;
	}

	public bool Advance(float delta, ExamQuestion question)
	{
		if (question == null)
		{
			return false;
		}
		if (data.State.IsCompleted(question.number))
		{
			return true;
		}
		if (!HasWriteRequest)
		{
			return false;
		}
		float predictedProgress = (float)((Time.timeAsDouble - writeStarted) / (double)writeDuration);
		data.State.SetPredictedProgress(predictedProgress);
		return TrySubmitWriting();
	}

	public ExamPaperSnapshot GetSnapshot()
	{
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		return new ExamPaperSnapshot
		{
			Epoch = ExamAuthority.Epoch,
			PaperUID = base.owner.UID,
			StudentUID = netData.ExamPaperStudentUID,
			Revision = netData.ExamPaperRevision,
			Completed = (netData.ExamPaperCompletedQuestions?.ToArray() ?? data.State.GetCompletedQuestions())
		};
	}

	public void ApplySnapshot(ExamPaperSnapshot snapshot)
	{
		RoleData roleData = base.owner.GetData<RoleData>();
		if (snapshot.Epoch >= snapshotEpoch && (snapshot.Epoch != requiredPaperEpoch || snapshot.Revision >= requiredPaperRevision) && (snapshot.Epoch != snapshotEpoch || snapshot.Revision >= roleData.NetData.ExamPaperRevision))
		{
			if (snapshot.Epoch != snapshotEpoch || roleData.NetData.ExamPaperStudentUID != snapshot.StudentUID)
			{
				CancelPeeksForOwnerChange();
				InterruptWriting();
				data.State.ClearInspiration();
			}
			snapshotEpoch = snapshot.Epoch;
			hasSnapshot = true;
			ref List<int> examPaperCompletedQuestions = ref roleData.NetData.ExamPaperCompletedQuestions;
			List<int> list = examPaperCompletedQuestions ?? (examPaperCompletedQuestions = new List<int>(displayQuestions.Length));
			list.Clear();
			if (snapshot.Completed != null)
			{
				list.AddRange(snapshot.Completed);
			}
			roleData.NetData.ExamPaperStudentUID = snapshot.StudentUID;
			roleData.NetData.ExamPaperRevision = snapshot.Revision;
			if (data.State.ReplaceCompleted(snapshot.Completed))
			{
				config?.view?.RefreshAnswers();
			}
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			if (localPlayer != null && snapshot.StudentUID == localPlayer.UID)
			{
				localPlayer.GetComponent<StudentExamMemoryComponent>()?.RefreshPaperInspiration(this);
			}
		}
	}

	public void ApplyAnswerDelta(ExamPaperAnswerDelta delta)
	{
		RoleData roleData = base.owner.GetData<RoleData>();
		if (snapshotEpoch == delta.Epoch && hasSnapshot && delta.Revision <= roleData.NetData.ExamPaperRevision)
		{
			return;
		}
		if (!hasSnapshot || delta.Epoch != snapshotEpoch || delta.StudentUID != PaperStudentUID || delta.Revision != roleData.NetData.ExamPaperRevision + 1)
		{
			if (requiredPaperEpoch != delta.Epoch)
			{
				requiredPaperRevision = 0u;
			}
			requiredPaperEpoch = delta.Epoch;
			requiredPaperRevision = Math.Max(requiredPaperRevision, delta.Revision);
			hasSnapshot = false;
		}
		else
		{
			RecordPaperAnswer(delta);
		}
	}

	private void RecordPaperAnswer(ExamPaperAnswerDelta delta)
	{
		RoleData roleData = base.owner.GetData<RoleData>();
		roleData.NetData.ExamPaperRevision = delta.Revision;
		ref List<int> examPaperCompletedQuestions = ref roleData.NetData.ExamPaperCompletedQuestions;
		(examPaperCompletedQuestions ?? (examPaperCompletedQuestions = new List<int>(displayQuestions.Length))).Add(delta.InternalQuestion);
		data.State.Complete(delta.InternalQuestion);
	}

	public void PublishAnswer(int displayNumber)
	{
		ExamQuestion examQuestion = FindDisplayQuestion(displayNumber);
		if (examQuestion != null && !data.State.IsCompleted(examQuestion.number))
		{
			RoleData roleData = base.owner.GetData<RoleData>();
			ExamPaperAnswerDelta examPaperAnswerDelta = new ExamPaperAnswerDelta
			{
				Epoch = ExamAuthority.Epoch,
				StudentUID = PaperStudentUID,
				PaperUID = base.owner.UID,
				Revision = roleData.NetData.ExamPaperRevision + 1,
				InternalQuestion = examQuestion.number
			};
			RecordPaperAnswer(examPaperAnswerDelta);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(examPaperAnswerDelta);
		}
	}

	public void BindStudentProgress(Unit student, HashSet<int> completed)
	{
		if (!NetRuntime.IsServer)
		{
			return;
		}
		if (student != null)
		{
			ExamAuthority.BindDisplayedPaper(student, this);
		}
		completedNumbers.Clear();
		if (completed != null && completed.Count > 0)
		{
			for (int i = 0; i < displayQuestions.Length; i++)
			{
				if (completed.Contains(i + 1))
				{
					completedNumbers.Add(displayQuestions[i].number);
				}
			}
		}
		UnitDataNet netData = base.owner.GetData<RoleData>().NetData;
		ulong num = student?.UID ?? 0;
		if (!hasSnapshot || snapshotEpoch != ExamAuthority.Epoch || netData.ExamPaperStudentUID != num || !MatchesCompleted())
		{
			ExamPaperSnapshot examPaperSnapshot = new ExamPaperSnapshot
			{
				Epoch = ExamAuthority.Epoch,
				PaperUID = base.owner.UID,
				StudentUID = num,
				Revision = netData.ExamPaperRevision + 1,
				Completed = completedNumbers.ToArray()
			};
			ApplySnapshot(examPaperSnapshot);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(examPaperSnapshot);
		}
	}

	private bool MatchesCompleted()
	{
		if (data.State.CompletedCount != completedNumbers.Count)
		{
			return false;
		}
		foreach (int completedNumber in completedNumbers)
		{
			if (!data.State.IsCompleted(completedNumber))
			{
				return false;
			}
		}
		return true;
	}

	public void ClearStudentProgress(ulong expectedStudentUID)
	{
		if (NetRuntime.IsServer && expectedStudentUID != 0L && PaperStudentUID == expectedStudentUID)
		{
			BindStudentProgress(null, null);
		}
	}

	public bool CompleteAnswer(int questionNumber)
	{
		if (!IsPaperAvailable || data == null || !displayNumbers.ContainsKey(questionNumber))
		{
			return false;
		}
		return data.State.Complete(questionNumber);
	}

	public void CompleteRandomNpcAnswer(Unit npc)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || !base.IsActive || !IsPaperAvailable || config?.questions == null || Table == null || !Table.IsExamDesk || npc == null || npc.UnitSubType != EUnitSubType.Student_NPC || !npc.isActived || npc.IsDead || npc.IsStun || npc.IsBeControlled() || SeatOwner != npc || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
		{
			return;
		}
		RefreshSeatProgress();
		int num = -1;
		int num2 = 0;
		ExamQuestion[] questions = config.questions;
		foreach (ExamQuestion examQuestion in questions)
		{
			if (examQuestion != null && !data.State.IsCompleted(examQuestion.number) && UnityEngine.Random.Range(0, ++num2) == 0)
			{
				num = examQuestion.number;
			}
		}
		if (num >= 0)
		{
			ExamStudentState student = ExamAuthority.GetStudent(npc);
			int displayNumber = GetDisplayNumber(num);
			if (student.Completed.Add(displayNumber))
			{
				PublishAnswer(displayNumber);
			}
		}
	}

	public override void OnPassive()
	{
		ResetPeek();
		config?.view?.Exit();
		base.OnPassive();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		ResetPeek();
		config?.view?.Unbind();
		RestorePresentation();
		config = null;
		Table = null;
		base.OnDisBindObj(obj);
	}

	public override void OnResetData()
	{
		ResetPeek();
		base.owner.GetData<RoleData>().NetData.ExamPaperCompletedQuestions = null;
		base.owner.GetData<RoleData>().NetData.ExamPaperStudentUID = 0uL;
		base.owner.GetData<RoleData>().NetData.ExamPaperRevision = 0u;
		hasSnapshot = false;
		requiredPaperEpoch = (requiredPaperRevision = 0u);
		nextSnapshotQuery = 0f;
		InterruptWriting();
		data.State = new ExamPaperState();
		if (config != null)
		{
			config.view?.Bind(this, config, data.State);
		}
		base.OnResetData();
	}

	public override void OnRecycle()
	{
		ResetPeek();
		config?.view?.Unbind();
		RestorePresentation();
		config = null;
		Table = null;
		data = null;
		base.OnRecycle();
		hasSnapshot = false;
		nextSnapshotQuery = 0f;
		snapshotEpoch = 0u;
		requiredPaperEpoch = (requiredPaperRevision = 0u);
		pendingAnswer = default;
		writingPen = null;
		finishSent = false;
	}

	public bool CanPeek(Unit player)
	{
		if (base.IsActive && IsPaperAvailable && config != null && Table != null && player != null && player.isActived && player.isPlayer && player.IsStudent && !player.IsDead && !player.IsStun && !player.BodyActionsBlocked && !player.BedBlocksItems && hasSnapshot && snapshotEpoch == ExamAuthority.Epoch && PaperStudentUID != 0L && PaperStudentUID != player.UID && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			return (player.Position - base.owner.Position).sqrMagnitude <= Mathf.Pow(ConfigManager.LevelInteractionSetting.rayDistance + 0.5f, 2f);
		}
		return false;
	}

	private bool HandlePeekInput(eCmdType command, eClickType click)
	{
		if (command != eCmdType.Interect1)
		{
			return false;
		}
		if (click == eClickType.Release)
		{
			bool result = peekRequest != 0 || peekConsumed;
			TrySubmitPeek();
			peekHeld = false;
			CancelPeek();
			return result;
		}
		if (!CanPeek(MonoSingletonT<UnitManager>.Instance.localPlayer))
		{
			return false;
		}
		if (click == eClickType.Down && !peekConsumed && peekRequest == 0)
		{
			StudentExamMemoryComponent component = MonoSingletonT<UnitManager>.Instance.localPlayer.GetComponent<StudentExamMemoryComponent>();
			if (component == null || !component.HasSnapshot)
			{
				return true;
			}
			peekRequest = component.NextRequest();
			peekHeld = true;
			peekSubmitted = false;
			peekStudent = PaperStudentUID;
			peekStarted = Time.unscaledTime;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, 0f);
		}
		return true;
	}

	private void FinishLocalPeek()
	{
		if (peekRequest != 0)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
		peekRequest = 0u;
		peekSubmitted = false;
		peekConsumed = peekHeld;
	}

	private void TrySubmitPeek()
	{
		if (peekRequest != 0 && !peekSubmitted && peekHeld && !(config == null) && !(Time.unscaledTime - peekStarted < Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.examPeekSeconds)) && CanPeek(MonoSingletonT<UnitManager>.Instance.localPlayer) && PaperStudentUID == peekStudent)
		{
			peekSubmitted = true;
			peekSubmittedAt = Time.unscaledTime;
			ExamAuthority.RequestWrite(new ExamWriteRequest
			{
				Epoch = ExamAuthority.Epoch,
				PaperUID = base.owner.UID,
				RequestID = peekRequest,
				Operation = ExamWriteOperation.PeekFinish,
				PeekStudentUID = peekStudent
			});
		}
	}

	private void CancelPeek(bool force = false)
	{
		peekHeld = false;
		if (peekSubmitted && !force)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
			return;
		}
		FinishLocalPeek();
		peekConsumed = false;
	}

	public void HandlePeekRequest(Unit user, ExamWriteRequest request)
	{
		if (!NetRuntime.IsServer || request.Operation != ExamWriteOperation.PeekFinish)
		{
			return;
		}
		ExamStudentState student = ExamAuthority.GetStudent(user);
		if (request.RequestID == 0 || request.RequestID <= student.LastPeekRequestID)
		{
			return;
		}
		student.LastPeekRequestID = request.RequestID;
		RefreshSeatProgress();
		if (!CanPeek(user) || PaperStudentUID != request.PeekStudentUID)
		{
			ExamAuthority.ReplyPeek(user, base.owner.UID, request.RequestID, success: false);
			return;
		}
		float num = Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.examPeekInspirationSeconds);
		double time = NetworkTime.time;
		List<int> examPaperCompletedQuestions = base.owner.GetData<RoleData>().NetData.ExamPaperCompletedQuestions;
		ExamAuthority.InspirationGrants inspirationGrants = new ExamAuthority.InspirationGrants(user);
		if (examPaperCompletedQuestions != null)
		{
			foreach (int item in examPaperCompletedQuestions)
			{
				int displayNumber = GetDisplayNumber(item);
				if (displayNumber > 0 && !student.Completed.Contains(displayNumber) && student.Remaining(displayNumber, time) < (double)num)
				{
					inspirationGrants.Add(displayNumber, num);
				}
			}
		}
		inspirationGrants.Send();
		ExamAuthority.ReplyPeek(user, base.owner.UID, request.RequestID, success: true);
	}

	private void UpdatePeek()
	{
		if (peekRequest == 0)
		{
			return;
		}
		if (peekSubmitted)
		{
			if (Time.unscaledTime - peekSubmittedAt > 10f)
			{
				CancelPeek(force: true);
			}
		}
		else if (!CanPeek(MonoSingletonT<UnitManager>.Instance.localPlayer) || PaperStudentUID != peekStudent || MonoSingletonT<InputManager>.Instance.isCursorShowing || MonoSingletonT<InputManager>.Instance.FrozedPlayerInput)
		{
			CancelPeek();
		}
		else
		{
			TrySubmitPeek();
		}
		if (peekRequest != 0 && peekHeld)
		{
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Clamp01((Time.unscaledTime - peekStarted) / Mathf.Max(0.1f, ConfigManager.LevelInteractionSetting.examPeekSeconds)));
		}
	}

	private void ResetPeek()
	{
		CancelPeek(force: true);
	}

	private void CancelPeeksForOwnerChange()
	{
		ResetPeek();
	}
}
