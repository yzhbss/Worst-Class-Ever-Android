using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;

public static class ClassroomNotify
{
	private struct Item
	{
		public string text;

		public float duration;
	}

	private const float MinInterval = 3f;

	private const float StateDuration = 4f;

	private const float IdentifyDuration = 4f;

	private const float GoalDuration = 5f;

	private const float HitDuration = 3f;

	private static readonly Queue<Item> s_Queue = new Queue<Item>();

	private static bool s_Pumping;

	private static bool s_CampusTeacherGoalQueued;

	private static float s_LastShowTime = -999f;

	private static bool IsLocalTeacher
	{
		get
		{
			if (MonoSingletonT<UnitManager>.Instance != null && MonoSingletonT<UnitManager>.Instance.localPlayer != null)
			{
				return MonoSingletonT<UnitManager>.Instance.localPlayer.IsTeacher;
			}
			return false;
		}
	}

	private static int PrepareSeconds
	{
		get
		{
			if (GameRoot.Inst == null)
			{
				return 0;
			}
			return Mathf.CeilToInt(MonoSingletonT<ClassroomManager>.Instance.prepareTimeCount);
		}
	}

	public static void ElevatorArrived()
	{
		Show(SingletonT<LocalizationMgr>.Instance.GetText("ElevatorArrive"));
	}

	public static void ClassroomStateChanged(EClassroomState state)
	{
		if (state != EClassroomState.Classing)
		{
			s_CampusTeacherGoalQueued = false;
		}
		if (MonoSingletonT<ClassroomManager>.Instance.currentFloor == 15 && (state == EClassroomState.Prepare || state == EClassroomState.Classing))
		{
			if (IsLocalTeacher)
			{
				CampusGateGoal(isTeacher: true);
			}
			return;
		}
		switch (state)
		{
		case EClassroomState.BeforeClass:
			Show(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_RecessStarted"));
			break;
		case EClassroomState.Prepare:
			if (!MonoSingletonT<ClassroomManager>.Instance.IsRadioExerciseClass)
			{
				if (MonoSingletonT<ClassroomManager>.Instance.currentFloor == 12)
				{
					Show(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_CleaningStarting"));
				}
				else if (!IsLocalTeacher)
				{
					Show(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_ClassStarting"), PrepareSeconds));
				}
			}
			break;
		case EClassroomState.Classing:
			ShowGoalTip();
			break;
		}
	}

	public static void IdentifyChanged(bool isTeacher)
	{
		Show(isTeacher ? SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_IdentityTeacher") : SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_IdentityStudent"));
	}

	public static void CampusGateGoal(bool isTeacher)
	{
		if (isTeacher)
		{
			if (s_CampusTeacherGoalQueued)
			{
				return;
			}
			s_CampusTeacherGoalQueued = true;
		}
		string key = (isTeacher ? "UI_Notify_CampusGateTeacherGoal" : "UI_Notify_CampusGateStudentGoal");
		Show(SingletonT<LocalizationMgr>.Instance.GetText(key), 5f);
	}

	public static void LocalStudentCaught()
	{
		Show(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_StudentCaught"), 3f);
	}

	public static void LocalStudentPunished()
	{
		Show(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_StudentPunished"), 3f);
	}

	public static void LocalStudentReleased(bool rescuedFromPillar = false)
	{
		MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice(rescuedFromPillar ? "UI_Notify_StudentRescued" : "UI_Notify_StudentReleased");
	}

	public static void TeacherCaughtWrongTarget(float energyCost)
	{
		Show(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_WrongTarget"), Mathf.RoundToInt(energyCost)), 3f);
	}

	public static void TeacherCaughtTrueTarget(int recoveredEnergy)
	{
		Show(string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_TrueTarget"), recoveredEnergy), 3f);
	}

	public static void OnEnterClassroomHud()
	{
		if (!(MonoSingletonT<ClassroomManager>.Instance == null) && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.BeforeClass)
		{
			ShowAfterCoverAsync().Forget();
		}
	}

	private static async UniTaskVoid ShowAfterCoverAsync()
	{
		await UniTask.WaitUntil(() => GameRoot.Inst == null || !GameRoot.Inst.IsLoadingUIVisible);
		Show(SingletonT<LocalizationMgr>.Instance.GetText("UI_Notify_Recess"));
	}

	private static void ShowGoalTip()
	{
		string key = (IsLocalTeacher ? "UI_Notify_TeacherGoal" : "UI_Notify_StudentGoal");
		Show(SingletonT<LocalizationMgr>.Instance.GetText(key), 5f);
	}

	private static void Show(string text, float duration = 4f)
	{
		if (!string.IsNullOrEmpty(text))
		{
			s_Queue.Enqueue(new Item
			{
				text = text,
				duration = duration
			});
			if (!s_Pumping)
			{
				PumpAsync().Forget();
			}
		}
	}

	private static async UniTaskVoid PumpAsync()
	{
		s_Pumping = true;
		try
		{
			while (s_Queue.Count > 0)
			{
				float num = 3f - (Time.unscaledTime - s_LastShowTime);
				if (num > 0f)
				{
					await UniTask.Delay(TimeSpan.FromSeconds(num), ignoreTimeScale: true);
				}
				Item item = s_Queue.Dequeue();
				if (!string.IsNullOrEmpty(item.text))
				{
					s_LastShowTime = Time.unscaledTime;
					MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify(item.text, null, item.duration);
				}
			}
		}
		finally
		{
			s_Pumping = false;
		}
	}
}
