using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using cfg;

internal sealed class ClientClassSettingWait
{
	private const double TimeoutSeconds = 20.0;

	private readonly NetworkConnectionToServer connection = NetworkClient.connection;

	private readonly SceneManager sceneManager = MonoSingletonT<SceneManager>.Instance;

	private readonly int sceneVersion;

	private readonly ClassroomManager classroom = MonoSingletonT<ClassroomManager>.Instance;

	private readonly int classroomVersion;

	private readonly double started = Time.realtimeSinceStartupAsDouble;

	private List<ClassroomUnitSpawn> entries = new List<ClassroomUnitSpawn>();

	private Dictionary<ulong, bool> pendingCleaningDrawerStates;

	private Dictionary<ulong, (DoodleState state, float receivedAt)> unboundDoodles;

	private int expectedTotal = -1;

	private bool complete;

	private bool failed;

	private bool cancelled;

	internal ulong SettingUID { get; }

	internal UnitTeleportPositionMessageResponse_S2C? PendingBusTeleport { private get; set; }

	internal bool IsCurrent
	{
		get
		{
			if (!failed)
			{
				return IsSameLoad;
			}
			return false;
		}
	}

	internal bool IsSameLoad
	{
		get
		{
			if (!cancelled && connection != null && NetworkClient.isConnected && NetworkClient.connection == connection && sceneManager != null && sceneManager.SceneChangeVersion == sceneVersion && classroom != null)
			{
				return classroom.ClassroomLoadVersion == classroomVersion;
			}
			return false;
		}
	}

	internal ClientClassSettingWait(in UnitDataNet setting)
	{
		SettingUID = setting.UID;
		sceneVersion = sceneManager.SceneChangeVersion;
		classroomVersion = classroom.ClassroomLoadVersion;
		int? obj = Tables.TbUnit.GetOrDefault(setting.ID)?.SubType;
		if (obj == classroom.GetTableSetSubtype(13))
		{
			unboundDoodles = new Dictionary<ulong, (DoodleState, float)>();
		}
		if (obj == classroom.GetTableSetSubtype(12))
		{
			pendingCleaningDrawerStates = new Dictionary<ulong, bool>();
		}
	}

	internal void CacheUnboundDoodle(DoodleState state)
	{
		if (unboundDoodles != null && IsCurrent)
		{
			unboundDoodles[state.boardUID] = (state, Time.time);
		}
	}

	internal void CacheUnboundDoodle(DoodleRequest edit)
	{
		if (unboundDoodles != null && IsCurrent && unboundDoodles.TryGetValue(edit.boardUID, out (DoodleState, float) value) && DoodleBoardComponent.MergeRemoteEdit(ref value.Item1, edit))
		{
			unboundDoodles[edit.boardUID] = value;
		}
	}

	internal void InitializeDoodleBoard(DoodleBoardComponent board)
	{
		ulong uID = board.owner.UID;
		if (unboundDoodles != null && unboundDoodles.Remove(uID, out (DoodleState, float) value))
		{
			board.ApplyState(value.Item1, value.Item2);
			return;
		}
		board.ApplyState(new DoodleState
		{
			boardUID = uID
		});
	}

	internal void Cancel()
	{
		cancelled = true;
		unboundDoodles = null;
		entries = null;
		pendingCleaningDrawerStates = null;
		PendingBusTeleport = null;
	}

	internal void CacheUnboundDrawerState(DrawerStateMessageResponse_S2C response)
	{
		if (pendingCleaningDrawerStates != null && IsCurrent && response.unitUID != 0L)
		{
			pendingCleaningDrawerStates[response.unitUID] = response.openState;
		}
	}

	internal void ApplyPendingDrawerState(DrawerComponent drawer)
	{
		if (pendingCleaningDrawerStates != null && IsCurrent && pendingCleaningDrawerStates.Remove(drawer.owner.UID, out var value))
		{
			drawer.OnResponseDrawerState(value, 0uL);
		}
	}

	internal void ApplyPendingBusTeleport()
	{
		UnitTeleportPositionMessageResponse_S2C? pendingBusTeleport = PendingBusTeleport;
		PendingBusTeleport = null;
		if (pendingBusTeleport.HasValue && IsCurrent && pendingBusTeleport.Value.unitUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitTeleportPositionMessageResponse(pendingBusTeleport.Value);
		}
	}

	internal void Receive(ClassSettingCreatedMessageResponse_S2C chunk)
	{
		if (IsCurrent && !complete && !failed && chunk.settingUID == SettingUID)
		{
			if (!TryAppend(chunk))
			{
				failed = true;
				entries.Clear();
				NetworkQualityLog.RecordClassroomLayout(SettingUID, "manifest_rejected", 0, 0.0, 0.0, 0, chunk.offset, chunk.total);
				Debug.LogError($"教室清单分包不连续或数量无效，settingUID={SettingUID}，offset={chunk.offset}，total={chunk.total}。");
			}
			else if (complete)
			{
				NetworkQualityLog.RecordClassroomLayout(SettingUID, "manifest_complete", expectedTotal, (Time.realtimeSinceStartupAsDouble - started) * 1000.0);
			}
		}
	}

	private bool TryAppend(ClassSettingCreatedMessageResponse_S2C chunk)
	{
		if (chunk.total < 0 || chunk.total > 16777216 || (expectedTotal >= 0 && chunk.total != expectedTotal) || chunk.offset != entries.Count || chunk.entries == null || chunk.entries.Count > chunk.total - chunk.offset || (chunk.entries.Count == 0 && chunk.total != 0))
		{
			return false;
		}
		expectedTotal = chunk.total;
		entries.AddRange(chunk.entries);
		complete = entries.Count == expectedTotal;
		return true;
	}

	internal async UniTask<List<ClassroomUnitSpawn>> WaitForManifest()
	{
		double deadline = Time.realtimeSinceStartupAsDouble + 20.0;
		while (IsCurrent)
		{
			if (complete)
			{
				List<ClassroomUnitSpawn> result = entries;
				entries = null;
				return result;
			}
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				failed = true;
				NetworkQualityLog.RecordClassroomLayout(SettingUID, "manifest_timeout", entries.Count, 0.0, 0.0, 0, 0, expectedTotal);
				entries.Clear();
				Debug.LogWarning($"等待教室清单收齐超时，settingUID={SettingUID}，total={expectedTotal}。");
				break;
			}
			await UniTask.NextFrame();
		}
		return null;
	}

	internal async UniTask<TableSettingComponent> WaitForSetting()
	{
		double deadline = Time.realtimeSinceStartupAsDouble + 20.0;
		while (IsCurrent)
		{
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				Debug.LogWarning($"等待教室配置单位绑定超时（{20.0}秒），settingUID={SettingUID}");
				return null;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(SettingUID);
			if (unitByUID == null && MonoSingletonT<UnitManager>.Instance.WasUnitRecycled(SettingUID))
			{
				return null;
			}
			if (unitByUID != null && unitByUID.isActived && unitByUID.model != null)
			{
				TableSettingComponent component = unitByUID.GetComponent<TableSettingComponent>();
				if (component != null && component.LoadFailed)
				{
					return null;
				}
				if (component != null && component.loadFinished)
				{
					unboundDoodles = null;
					pendingCleaningDrawerStates = null;
					return component;
				}
			}
			await UniTask.NextFrame();
		}
		return null;
	}
}
