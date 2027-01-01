using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;

public sealed class StudentExamMemoryComponent : UnitComponent
{
	private readonly Dictionary<int, ExamInspirationNet> inspirations = new Dictionary<int, ExamInspirationNet>();

	private readonly HashSet<int> completed = new HashSet<int>();

	private readonly HashSet<int> notifiedCompleted = new HashSet<int>();

	private readonly Dictionary<int, bool> pendingNotices = new Dictionary<int, bool>();

	private ExamPaperComponent paper;

	private uint epoch;

	private uint revision;

	private uint requiredRevision;

	private uint nextRequest;

	private float nextQuery;

	private bool hasSnapshot;

	private bool playedCompletionSound;

	public bool HasSnapshot
	{
		get
		{
			if (hasSnapshot)
			{
				return epoch == ExamAuthority.Epoch;
			}
			return false;
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		ExamAuthority.RestorePending(base.owner);
	}

	public bool IsCompleted(int number)
	{
		if (!NetRuntime.IsServer)
		{
			return completed.Contains(number);
		}
		return ExamAuthority.GetStudent(base.owner).Completed.Contains(number);
	}

	public void NotifyQuestionCompleted(int number, bool completionBonusAwarded)
	{
		if (base.owner.isLocalPlayer && HasSnapshot && epoch == ExamAuthority.Epoch && IsCompleted(number) && notifiedCompleted.Add(number))
		{
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Exam_QuestionCompleted", number);
			if (completionBonusAwarded)
			{
				MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Exam_CompletionBonus");
			}
		}
	}

	public uint NextRequest()
	{
		return ++nextRequest;
	}

	public void Apply(ExamStudentSnapshot snapshot)
	{
		if (snapshot.Epoch < epoch)
		{
			return;
		}
		SetEpoch(snapshot.Epoch);
		if (snapshot.Revision < revision || snapshot.Revision < requiredRevision)
		{
			return;
		}
		revision = snapshot.Revision;
		PlayerHudDurationSource.Changed(base.owner);
		nextRequest = Math.Max(nextRequest, snapshot.LastRequestID);
		hasSnapshot = true;
		completed.Clear();
		inspirations.Clear();
		if (snapshot.Completed != null)
		{
			int[] array = snapshot.Completed;
			foreach (int item in array)
			{
				completed.Add(item);
			}
		}
		if (snapshot.Inspirations != null)
		{
			ExamInspirationNet[] array2 = snapshot.Inspirations;
			for (int i = 0; i < array2.Length; i++)
			{
				ExamInspirationNet value = array2[i];
				if (!completed.Contains(value.Number))
				{
					inspirations[value.Number] = value;
				}
			}
		}
		RefreshPaperInspiration(paper);
		foreach (KeyValuePair<int, bool> pendingNotice in pendingNotices)
		{
			NotifyQuestionCompleted(pendingNotice.Key, pendingNotice.Value);
		}
		pendingNotices.Clear();
	}

	private void SetEpoch(uint value)
	{
		if (epoch != value)
		{
			ExamPaperComponent examPaperComponent = paper;
			if (examPaperComponent != null && examPaperComponent.HasWriteRequest)
			{
				paper.InterruptWriting();
			}
			epoch = value;
			playedCompletionSound = false;
			PlayerHudDurationSource.Changed(base.owner);
			revision = (requiredRevision = 0u);
			hasSnapshot = false;
			notifiedCompleted.Clear();
			pendingNotices.Clear();
		}
	}

	private bool AcceptNextRevision(uint deltaEpoch, uint next, uint changes = 1u)
	{
		SetEpoch(deltaEpoch);
		if (HasSnapshot && next <= revision)
		{
			return false;
		}
		if (!HasSnapshot || next != revision + changes)
		{
			requiredRevision = Math.Max(requiredRevision, next);
			PlayerHudDurationSource.Changed(base.owner);
			hasSnapshot = false;
			return false;
		}
		revision = next;
		PlayerHudDurationSource.Changed(base.owner);
		return true;
	}

	public void Apply(ExamInspirationDelta delta)
	{
		ExamInspirationNet[] additional = delta.Additional;
		uint changes = (uint)(1 + ((additional != null) ? additional.Length : 0));
		if (!AcceptNextRevision(delta.Epoch, delta.Revision, changes))
		{
			return;
		}
		ApplyInspiration(delta.Inspiration);
		if (delta.Additional != null)
		{
			ExamInspirationNet[] additional2 = delta.Additional;
			foreach (ExamInspirationNet inspiration in additional2)
			{
				ApplyInspiration(inspiration);
			}
		}
	}

	private void ApplyInspiration(ExamInspirationNet inspiration)
	{
		inspirations[inspiration.Number] = inspiration;
		double num = inspiration.ExpiresAt - NetworkTime.time;
		if (num > 0.0)
		{
			paper?.GrantDisplayInspiration(inspiration.Number, (float)num);
		}
		else
		{
			RemovePaperInspiration(inspiration.Number);
		}
	}

	public void ApplyCompleted(ExamWriteResult result)
	{
		SetEpoch(result.Epoch);
		if (result.CompletionBonusAwarded && !playedCompletionSound && base.owner.isLocalPlayer)
		{
			playedCompletionSound = true;
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_TestComplete_sfx);
		}
		if (AcceptNextRevision(result.Epoch, result.Revision))
		{
			completed.Add(result.Question);
			inspirations.Remove(result.Question);
			RemovePaperInspiration(result.Question);
		}
		if (HasSnapshot)
		{
			NotifyQuestionCompleted(result.Question, result.CompletionBonusAwarded);
		}
		else
		{
			pendingNotices[result.Question] = result.CompletionBonusAwarded;
		}
	}

	private void RemovePaperInspiration(int number)
	{
		ExamQuestion examQuestion = paper?.FindDisplayQuestion(number);
		if (examQuestion != null)
		{
			paper.data.State.RemoveInspiration(examQuestion.number);
		}
	}

	public void CollectActiveInspirations(List<ExamInspirationNet> result)
	{
		result.Clear();
		if (!HasSnapshot || epoch != ExamAuthority.Epoch)
		{
			return;
		}
		double time = NetworkTime.time;
		foreach (ExamInspirationNet value in inspirations.Values)
		{
			if (value.ExpiresAt > time)
			{
				result.Add(value);
			}
		}
	}

	public void Attach(ExamPaperComponent value)
	{
		paper = value;
		RefreshPaperInspiration(paper);
		if (paper != null)
		{
			ExamAuthority.RequestWrite(new ExamWriteRequest
			{
				Epoch = ExamAuthority.Epoch,
				PaperUID = paper.owner.UID,
				Operation = ExamWriteOperation.Open
			});
		}
	}

	public void RefreshPaperInspiration(ExamPaperComponent target)
	{
		if (target != paper || paper == null || paper.owner == null || paper.config == null)
		{
			return;
		}
		paper.data.State.ClearInspiration();
		if (!HasSnapshot || epoch != ExamAuthority.Epoch)
		{
			return;
		}
		foreach (ExamInspirationNet value in inspirations.Values)
		{
			double num = value.ExpiresAt - NetworkTime.time;
			if (num > 0.0 && !completed.Contains(value.Number))
			{
				paper.GrantDisplayInspiration(value.Number, (float)num);
			}
		}
	}

	public override void OnUpdate(float delta)
	{
		if (base.owner.isLocalPlayer && !HasSnapshot && !(Time.unscaledTime < nextQuery))
		{
			nextQuery = Time.unscaledTime + 1f;
			ExamAuthority.Query(default);
		}
	}

	public override void OnResetData()
	{
		PlayerHudDurationSource.Changed(base.owner);
		paper = null;
		inspirations.Clear();
		completed.Clear();
		notifiedCompleted.Clear();
		pendingNotices.Clear();
		hasSnapshot = false;
		revision = (requiredRevision = 0u);
		nextQuery = 0f;
	}

	public override void OnPassive()
	{
		paper = null;
	}

	public override void OnRecycle()
	{
		OnResetData();
		epoch = 0u;
		nextRequest = 0u;
		base.owner = null;
	}
}
