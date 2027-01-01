using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using Unity.Profiling;

public static class ExamAuthority
{
	internal struct InspirationGrants
	{
		private readonly Unit user;

		private readonly ExamStudentState state;

		private readonly double now;

		private ExamInspirationDelta delta;

		private List<ExamInspirationNet> additional;

		public InspirationGrants(Unit user)
		{
			this.user = user;
			state = GetStudent(user);
			now = NetworkTime.time;
			delta = new ExamInspirationDelta
			{
				Epoch = Epoch,
				UserUID = user.UID
			};
			additional = null;
		}

		public bool Add(int number, double duration)
		{
			if (!state.Grant(number, now, duration))
			{
				return false;
			}
			ExamInspirationNet examInspirationNet = new ExamInspirationNet
			{
				Number = number,
				ExpiresAt = state.Expires[number],
				Duration = duration
			};
			if (delta.Inspiration.Number == 0)
			{
				delta.Inspiration = examInspirationNet;
			}
			else
			{
				(additional ?? (additional = new List<ExamInspirationNet>())).Add(examInspirationNet);
			}
			delta.Revision = state.Revision;
			return true;
		}

		public void Send()
		{
			if (delta.Inspiration.Number != 0)
			{
				delta.Additional = additional?.ToArray();
				if (user.isLocalPlayer)
				{
					OnInspirationDelta(delta);
				}
				else
				{
					MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(user.UID)?.Send(delta);
				}
			}
		}
	}

	private const int CompletionBonusScore = 5;

	private static readonly ProfilerMarker completeAnswerMarker = new ProfilerMarker("Exam.Progress.CompleteAnswer");

	private static readonly ProfilerMarker studentSnapshotMarker = new ProfilerMarker("Exam.Progress.FullStudentSnapshot");

	private static readonly Dictionary<ulong, ExamStudentState> students = new Dictionary<ulong, ExamStudentState>();

	private static readonly Dictionary<ulong, ExamPaperSnapshot> pendingPapers = new Dictionary<ulong, ExamPaperSnapshot>();

	private static readonly Dictionary<ulong, ExamItemSnapshot> pendingItems = new Dictionary<ulong, ExamItemSnapshot>();

	private static readonly Dictionary<ulong, ExamStudentSnapshot> pendingStudents = new Dictionary<ulong, ExamStudentSnapshot>();

	private static readonly Dictionary<ulong, uint> unboundRevisions = new Dictionary<ulong, uint>();

	private static readonly List<ulong> paperQueries = new List<ulong>();

	private static int queryGeneration;

	public static uint Epoch { get; private set; } = 1u;

	internal static bool IsExamInProgress
	{
		get
		{
			if (MonoSingletonT<ClassroomManager>.Instance.currentFloor == 10)
			{
				return MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	public static void ResetRound()
	{
		queryGeneration++;
		paperQueries.Clear();
		students.Clear();
		pendingPapers.Clear();
		pendingItems.Clear();
		pendingStudents.Clear();
		unboundRevisions.Clear();
		if (NetRuntime.IsServer)
		{
			Epoch++;
		}
	}

	public static bool Accept(uint epoch)
	{
		if (epoch < Epoch)
		{
			return false;
		}
		if (epoch > Epoch)
		{
			pendingPapers.Clear();
			pendingItems.Clear();
			pendingStudents.Clear();
			unboundRevisions.Clear();
			Epoch = epoch;
		}
		return true;
	}

	public static void ResetConnection()
	{
		ResetRound();
		Epoch = 1u;
	}

	private static ulong GetProgressKey(ulong uid)
	{
		uint num = MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetPlayerJoinId(uid) ?? 0;
		if (num == 0)
		{
			return uid;
		}
		return UnitUID.Compose(num, 1u);
	}

	public static ExamStudentState GetStudent(Unit user)
	{
		ulong progressKey = GetProgressKey(user.UID);
		if (!students.TryGetValue(progressKey, out var value))
		{
			value = new ExamStudentState();
			students.Add(progressKey, value);
		}
		if (value.UserUID != user.UID)
		{
			value.AssignedPapers.Clear();
			value.AnswerReceipts.Clear();
			value.LastRequestID = 0u;
			value.LastPeekRequestID = 0u;
			value.UserUID = user.UID;
		}
		return value;
	}

	public static void OnStudentSeated(Unit student, ChairComponent chair)
	{
		if (NetRuntime.IsServer && student != null && student.IsStudent && chair != null)
		{
			if (students.TryGetValue(GetProgressKey(student.UID), out var value) && value.DisplayPaperUID != 0L && value.DisplaySeatUID != chair.owner.UID)
			{
				ClearDisplayedPaper(value);
			}
			TableConfig config = chair.config;
			if ((object)config != null && config.IsExamDesk)
			{
				chair.config.GetExamPaperUnit()?.GetComponent<ExamPaperComponent>()?.RefreshSeatProgress();
			}
		}
	}

	public static void BindDisplayedPaper(Unit student, ExamPaperComponent paper)
	{
		if (NetRuntime.IsServer && student != null && paper != null)
		{
			ExamStudentState student2 = GetStudent(student);
			if (student2.DisplayPaperUID != 0L && student2.DisplayPaperUID != paper.owner.UID)
			{
				ClearDisplayedPaper(student2);
			}
			student2.DisplayPaperUID = paper.owner.UID;
			student2.AssignedPapers.Add(paper.owner.UID);
			student2.DisplayPaperStudentUID = student.UID;
			student2.DisplaySeatUID = (paper.Table?.GetChairUnit()?.UID).GetValueOrDefault();
		}
	}

	private static void ClearDisplayedPaper(ExamStudentState state)
	{
		(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.DisplayPaperUID)?.GetComponent<ExamPaperComponent>())?.ClearStudentProgress(state.DisplayPaperStudentUID);
		state.DisplayPaperUID = 0uL;
		state.DisplayPaperStudentUID = 0uL;
		state.DisplaySeatUID = 0uL;
	}

	private static Unit Sender(NetworkConnectionToClient connection)
	{
		ulong uID = ((connection == null || connection == NetworkServer.localConnection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
	}

	public static bool Grant(Unit user, int question, float duration)
	{
		if (!NetRuntime.IsServer || user == null || !user.IsStudent)
		{
			return false;
		}
		InspirationGrants inspirationGrants = new InspirationGrants(user);
		if (!inspirationGrants.Add(question, duration))
		{
			return false;
		}
		inspirationGrants.Send();
		return true;
	}

	private static void EnsureTestInspiration(Unit user, ExamPaperComponent paper)
	{
		if (!paper.config.testUnlimitedInspiration)
		{
			return;
		}
		ExamStudentState student = GetStudent(user);
		InspirationGrants inspirationGrants = new InspirationGrants(user);
		ExamQuestion[] questions = paper.config.questions;
		foreach (ExamQuestion examQuestion in questions)
		{
			if (examQuestion != null)
			{
				int displayNumber = paper.GetDisplayNumber(examQuestion.number);
				if (!student.Completed.Contains(displayNumber) && student.Remaining(displayNumber, NetworkTime.time) <= 0.0)
				{
					inspirationGrants.Add(displayNumber, double.PositiveInfinity);
				}
			}
		}
		inspirationGrants.Send();
	}

	private static void SendStudent(Unit user)
	{
		using (studentSnapshotMarker.Auto())
		{
			ExamStudentState student = GetStudent(user);
			int[] array = new int[student.Completed.Count];
			student.Completed.CopyTo(array);
			List<ExamInspirationNet> list = new List<ExamInspirationNet>();
			foreach (KeyValuePair<int, double> expire in student.Expires)
			{
				if (expire.Value > NetworkTime.time && !student.Completed.Contains(expire.Key))
				{
					student.Durations.TryGetValue(expire.Key, out var value);
					list.Add(new ExamInspirationNet
					{
						Number = expire.Key,
						ExpiresAt = expire.Value,
						Duration = value
					});
				}
			}
			ExamStudentSnapshot examStudentSnapshot = new ExamStudentSnapshot
			{
				Epoch = Epoch,
				UserUID = user.UID,
				Revision = student.Revision,
				LastRequestID = Math.Max(student.LastRequestID, student.LastPeekRequestID),
				Completed = array,
				Inspirations = list.ToArray()
			};
			if (user.isLocalPlayer)
			{
				OnStudentSnapshot(examStudentSnapshot);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(user.UID)?.Send(examStudentSnapshot);
			}
		}
	}

	public static void Query(ExamSyncRequest request)
	{
		if (NetRuntime.IsServer)
		{
			OnQuery(null, request);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(request);
		}
	}

	internal static void QueryPaper(ulong uid, bool retry)
	{
		if (retry)
		{
			Query(new ExamSyncRequest
			{
				PaperUID = uid
			});
		}
		else if (!paperQueries.Contains(uid))
		{
			paperQueries.Add(uid);
			if (paperQueries.Count == 1)
			{
				FlushPaperQueries(queryGeneration).Forget();
			}
		}
	}

	private static async UniTask FlushPaperQueries(int generation)
	{
		NetworkConnection connection = NetRuntime.Connection;
		await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
		if (generation != queryGeneration)
		{
			return;
		}
		try
		{
			if (connection == null || connection != NetRuntime.Connection || !NetRuntime.IsConnected)
			{
				return;
			}
			for (int i = 0; i < paperQueries.Count; i += 32)
			{
				int num = Math.Min(32, paperQueries.Count - i) - 1;
				ulong[] array = null;
				if (num > 0)
				{
					array = new ulong[num];
					paperQueries.CopyTo(i + 1, array, 0, num);
				}
				Query(new ExamSyncRequest
				{
					PaperUID = paperQueries[i],
					OtherPaperUIDs = array
				});
			}
		}
		finally
		{
			paperQueries.Clear();
		}
	}

	public static void OnQuery(NetworkConnectionToClient connection, ExamSyncRequest request)
	{
		if (!NetRuntime.IsServer)
		{
			return;
		}
		Unit unit = Sender(connection);
		if (unit == null)
		{
			return;
		}
		if (unit.IsStudent && request.PaperUID == 0L && request.ItemUID == 0L)
		{
			SendStudent(unit);
		}
		if (request.PaperUID != 0L)
		{
			SendPaperSnapshot(connection, request.PaperUID);
			if (request.OtherPaperUIDs != null)
			{
				ulong[] otherPaperUIDs = request.OtherPaperUIDs;
				foreach (ulong uid in otherPaperUIDs)
				{
					SendPaperSnapshot(connection, uid);
				}
			}
		}
		if (request.ItemUID == 0L)
		{
			return;
		}
		ExamAnswerItemComponent examAnswerItemComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ItemUID)?.GetComponent<ExamAnswerItemComponent>();
		if (examAnswerItemComponent != null)
		{
			ExamItemSnapshot examItemSnapshot = new ExamItemSnapshot
			{
				Epoch = Epoch,
				ItemUID = request.ItemUID,
				State = examAnswerItemComponent.GetSnapshotState()
			};
			if (connection == null)
			{
				OnItemSnapshot(examItemSnapshot);
			}
			else
			{
				connection.Send(examItemSnapshot);
			}
		}
	}

	private static void SendPaperSnapshot(NetworkConnectionToClient connection, ulong uid)
	{
		ExamPaperComponent examPaperComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid)?.GetComponent<ExamPaperComponent>();
		if (examPaperComponent != null && !(examPaperComponent.config == null))
		{
			ExamPaperSnapshot snapshot = examPaperComponent.GetSnapshot();
			if (connection == null)
			{
				OnPaperSnapshot(snapshot);
			}
			else
			{
				connection.Send(snapshot);
			}
		}
	}

	public static void OnStudentSnapshot(ExamStudentSnapshot snapshot)
	{
		if (Accept(snapshot.Epoch) && CanRestoreSnapshot(snapshot.UserUID, snapshot.Revision))
		{
			StudentExamMemoryComponent studentExamMemoryComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(snapshot.UserUID)?.GetComponent<StudentExamMemoryComponent>();
			ExamStudentSnapshot value;
			if (studentExamMemoryComponent != null)
			{
				studentExamMemoryComponent.Apply(snapshot);
			}
			else if (!pendingStudents.TryGetValue(snapshot.UserUID, out value) || value.Revision <= snapshot.Revision)
			{
				pendingStudents[snapshot.UserUID] = snapshot;
			}
		}
	}

	public static void OnPaperSnapshot(ExamPaperSnapshot snapshot)
	{
		if (Accept(snapshot.Epoch) && CanRestoreSnapshot(snapshot.PaperUID, snapshot.Revision))
		{
			ExamPaperComponent examPaperComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(snapshot.PaperUID)?.GetComponent<ExamPaperComponent>();
			ExamPaperSnapshot value;
			if (examPaperComponent != null)
			{
				examPaperComponent.ApplySnapshot(snapshot);
			}
			else if (!pendingPapers.TryGetValue(snapshot.PaperUID, out value) || value.Revision <= snapshot.Revision)
			{
				pendingPapers[snapshot.PaperUID] = snapshot;
			}
		}
	}

	public static void OnItemSnapshot(ExamItemSnapshot snapshot)
	{
		if (Accept(snapshot.Epoch))
		{
			ExamAnswerItemComponent examAnswerItemComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(snapshot.ItemUID)?.GetComponent<ExamAnswerItemComponent>();
			ExamItemSnapshot value;
			if (examAnswerItemComponent != null)
			{
				examAnswerItemComponent.ApplySnapshot(snapshot);
			}
			else if (!pendingItems.TryGetValue(snapshot.ItemUID, out value) || value.State.Revision <= snapshot.State.Revision)
			{
				pendingItems[snapshot.ItemUID] = snapshot;
			}
		}
	}

	public static void RestorePending(Unit unit)
	{
		if (pendingPapers.TryGetValue(unit.UID, out var value))
		{
			pendingPapers.Remove(unit.UID);
			OnPaperSnapshot(value);
		}
		if (pendingItems.TryGetValue(unit.UID, out var value2))
		{
			pendingItems.Remove(unit.UID);
			OnItemSnapshot(value2);
		}
		if (pendingStudents.TryGetValue(unit.UID, out var value3))
		{
			pendingStudents.Remove(unit.UID);
			OnStudentSnapshot(value3);
		}
	}

	public static void OnInspirationDelta(ExamInspirationDelta delta)
	{
		if (Accept(delta.Epoch))
		{
			StudentExamMemoryComponent studentExamMemoryComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(delta.UserUID)?.GetComponent<StudentExamMemoryComponent>();
			if (studentExamMemoryComponent != null)
			{
				studentExamMemoryComponent.Apply(delta);
			}
			else
			{
				RememberUnboundRevision(delta.UserUID, delta.Revision);
			}
		}
	}

	public static void OnPaperDelta(ExamPaperAnswerDelta delta)
	{
		if (Accept(delta.Epoch))
		{
			ExamPaperComponent examPaperComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(delta.PaperUID)?.GetComponent<ExamPaperComponent>();
			if (examPaperComponent != null)
			{
				examPaperComponent.ApplyAnswerDelta(delta);
			}
			else
			{
				RememberUnboundRevision(delta.PaperUID, delta.Revision);
			}
		}
	}

	private static void RememberUnboundRevision(ulong uid, uint revision)
	{
		unboundRevisions.TryGetValue(uid, out var value);
		unboundRevisions[uid] = Math.Max(value, revision);
	}

	private static bool CanRestoreSnapshot(ulong uid, uint revision)
	{
		if (!unboundRevisions.TryGetValue(uid, out var value))
		{
			return true;
		}
		if (revision < value)
		{
			return false;
		}
		unboundRevisions.Remove(uid);
		return true;
	}

	public static void RequestWrite(ExamWriteRequest request)
	{
		if (NetRuntime.IsServer)
		{
			OnWriteRequest(null, request);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(request);
		}
	}

	private static bool CanWrite(Unit user, ExamPaperComponent paper)
	{
		if (IsExamInProgress && user != null && user.isPlayer && user.IsStudent && paper != null)
		{
			return paper.CanBeUsedBy(user);
		}
		return false;
	}

	public static void OnWriteRequest(NetworkConnectionToClient connection, ExamWriteRequest request)
	{
		if (!NetRuntime.IsServer)
		{
			return;
		}
		Unit unit = Sender(connection);
		if (unit == null || !unit.IsStudent)
		{
			return;
		}
		ExamPaperComponent examPaperComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.PaperUID)?.GetComponent<ExamPaperComponent>();
		if (request.Operation == ExamWriteOperation.PeekFinish)
		{
			if (request.Epoch == Epoch && examPaperComponent != null)
			{
				examPaperComponent.HandlePeekRequest(unit, request);
			}
			else
			{
				ReplyPeek(unit, request.PaperUID, request.RequestID, success: false);
			}
		}
		else if (request.Epoch != Epoch)
		{
			SendStudent(unit);
			Reply(unit, request.PaperUID, request.RequestID, ExamWriteStatus.Rejected);
		}
		else if (request.Operation != ExamWriteOperation.Open || !CanWrite(unit, examPaperComponent))
		{
			Reply(unit, request.PaperUID, request.RequestID, ExamWriteStatus.Rejected);
		}
		else
		{
			EnsureTestInspiration(unit, examPaperComponent);
			examPaperComponent.BindStudentProgress(unit, GetStudent(unit).Completed);
		}
	}

	public static void SubmitAnswer(ExamAnswerFinished_C2S answer)
	{
		if (NetRuntime.IsServer)
		{
			OnAnswerFinished(null, answer);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(answer);
		}
	}

	public static void OnAnswerFinished(NetworkConnectionToClient connection, ExamAnswerFinished_C2S answer)
	{
		if (!NetRuntime.IsServer)
		{
			return;
		}
		Unit unit = Sender(connection);
		if (unit == null || !unit.isPlayer || !unit.IsStudent || unit.UID != answer.StudentUID)
		{
			return;
		}
		if (answer.Epoch != Epoch)
		{
			SendStudent(unit);
			return;
		}
		if (!IsExamInProgress)
		{
			Reply(unit, answer.PaperUID, answer.RequestID, ExamWriteStatus.Rejected);
			return;
		}
		ExamStudentState student = GetStudent(unit);
		if (student.AnswerReceipts.TryGetValue(answer.RequestID, out (ulong, int, bool, uint) value) && value.Item1 == answer.PaperUID && value.Item2 == answer.Question)
		{
			Reply(unit, answer.PaperUID, answer.RequestID, ExamWriteStatus.Completed, value.Item3, value.Item2, value.Item4);
			return;
		}
		ExamPaperComponent examPaperComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(answer.PaperUID)?.GetComponent<ExamPaperComponent>();
		ExamQuestion examQuestion = examPaperComponent?.FindDisplayQuestion(answer.Question);
		if (examQuestion == null || !examPaperComponent.IsActive || examPaperComponent.config == null)
		{
			Reply(unit, answer.PaperUID, answer.RequestID, ExamWriteStatus.Rejected);
		}
		else if (!student.TryRecordAnswer(answer.RequestID, answer.PaperUID, answer.Question))
		{
			Reply(unit, answer.PaperUID, answer.RequestID, ExamWriteStatus.Rejected);
		}
		else
		{
			PublishCompletedAnswers(unit, examPaperComponent, student, answer.RequestID, answer.Question, CalculateQuestionScore(examQuestion));
		}
	}

	private static float CalculateQuestionScore(ExamQuestion question)
	{
		int num = question?.score ?? 0;
		if (num <= 0)
		{
			return 0f;
		}
		return GameUtility.CalculateScore(num);
	}

	private static void PublishCompletedAnswers(Unit user, ExamPaperComponent paper, ExamStudentState state, uint request, int number, float score)
	{
		using (completeAnswerMarker.Auto())
		{
			bool flag = !state.CompletionBonusAwarded && HasCompletedPaper(paper, state);
			if (flag)
			{
				state.CompletionBonusAwarded = true;
			}
			if (request != 0)
			{
				state.AnswerReceipts.Add(request, (paper.owner.UID, number, flag, state.Revision));
			}
			ExamPaperComponent examPaperComponent = ((request == 0 || state.DisplayPaperUID == paper.owner.UID) ? paper : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.DisplayPaperUID)?.GetComponent<ExamPaperComponent>());
			if (request == 0)
			{
				paper.BindStudentProgress(user, state.Completed);
				SendStudent(user);
			}
			else if (examPaperComponent != null && examPaperComponent.PaperStudentUID == user.UID)
			{
				examPaperComponent.PublishAnswer(number);
			}
			Reply(user, paper.owner.UID, request, ExamWriteStatus.Completed, flag, number, state.Revision);
			if (flag)
			{
				score += 5f;
			}
			if (score > 0f)
			{
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().AwardExamScore(user.UID, score);
			}
		}
	}

	private static bool HasCompletedPaper(ExamPaperComponent paper, ExamStudentState state)
	{
		bool result = false;
		ExamQuestion[] questions = paper.config.questions;
		foreach (ExamQuestion examQuestion in questions)
		{
			if (examQuestion != null)
			{
				if (!state.Completed.Contains(paper.GetDisplayNumber(examQuestion.number)))
				{
					return false;
				}
				result = true;
			}
		}
		return result;
	}

	public static void PreparePlayerRemoval(ulong uid)
	{
		if (NetRuntime.IsServer && uid != 0L)
		{
			students.Remove(GetProgressKey(uid));
			IReadOnlyList<Unit> mountedUnits = MonoSingletonT<UnitManager>.Instance.GetMountedUnits(uid);
			for (int num = mountedUnits.Count - 1; num >= 0; num--)
			{
				mountedUnits[num].GetComponent<ExamAnswerItemComponent>()?.DropIfHeldBy(uid);
			}
		}
	}

	public static void ReplyPeek(Unit user, ulong paper, uint request, bool success)
	{
		Reply(user, paper, request, success ? ExamWriteStatus.PeekCompleted : ExamWriteStatus.PeekRejected);
	}

	private static void Reply(Unit user, ulong paper, uint request, ExamWriteStatus status, bool completionBonusAwarded = false, int completedQuestion = -1, uint revision = 0u)
	{
		ExamWriteResult examWriteResult = new ExamWriteResult
		{
			Epoch = Epoch,
			UserUID = user.UID,
			PaperUID = paper,
			RequestID = request,
			Status = status,
			CompletionBonusAwarded = completionBonusAwarded,
			Question = completedQuestion,
			Revision = revision
		};
		if (user.isLocalPlayer)
		{
			OnWriteResult(examWriteResult);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(user.UID)?.Send(examWriteResult);
		}
	}

	public static void OnWriteResult(ExamWriteResult result)
	{
		if (!Accept(result.Epoch) || result.UserUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			return;
		}
		ExamPaperComponent obj = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.PaperUID)?.GetComponent<ExamPaperComponent>();
		if (result.Status == ExamWriteStatus.Completed)
		{
			StudentExamMemoryComponent studentExamMemoryComponent = MonoSingletonT<UnitManager>.Instance.localPlayer?.GetComponent<StudentExamMemoryComponent>();
			if (studentExamMemoryComponent != null)
			{
				studentExamMemoryComponent.ApplyCompleted(result);
			}
			else
			{
				RememberUnboundRevision(result.UserUID, result.Revision);
			}
		}
		obj?.ApplyWriteResult(result);
	}
}
