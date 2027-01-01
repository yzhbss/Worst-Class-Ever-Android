using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Threading;
using Cysharp.Threading.Tasks;
using Mirror;
using UnityEngine;
using cfg;

[NetMessageHandler(ENetMessageHandlerType.Unit)]
public class UnitMessageHandler : INetMessageHandler
{
	private sealed class TeacherSlashRecord
	{
		public TeacherSlashFired_S2C shot;

		public double expires;

		public EClassroomState state;

		public int floor;
	}

	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass156_0
	{
		public NetworkWriterPooled writer;

		public uint requestId;
	}

	[CompilerGenerated]
	private sealed class _003CSplitMarkedUnitSpawns_003Ed__156 : IEnumerable<(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes)>, IEnumerable, IEnumerator<(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes)>, IEnumerator, IDisposable
	{
		private int _003C_003E1__state;

		private (UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes) _003C_003E2__current;

		private int _003C_003El__initialThreadId;

		private uint requestId;

		public uint _003C_003E3__requestId;

		private int maxBytes;

		public int _003C_003E3__maxBytes;

		private IReadOnlyList<MarkedUnitSpawn> entries;

		public IReadOnlyList<MarkedUnitSpawn> _003C_003E3__entries;

		private _003C_003Ec__DisplayClass156_0 _003C_003E8__1;

		private int _003CtargetBytes_003E5__2;

		private UnitCreateByMarkSyncMessageResponse_S2C _003Cchunk_003E5__3;

		private IEnumerator<MarkedUnitSpawn> _003C_003E7__wrap3;

		private MarkedUnitSpawn _003Centry_003E5__5;

		private int _003CentryBytes_003E5__6;

		private int _003Ccount_003E5__7;

		(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes) IEnumerator<(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes)>.Current
		{
			[DebuggerHidden]
			get
			{
				return System_002ECollections_002EGeneric_002EIEnumerator_003C_0028UnitCreateByMarkSyncMessageResponse_S2CChunk_002CSystem_002EInt32Bytes_0029_003E_002Eget_Current();
			}
		}

		object IEnumerator.Current
		{
			[DebuggerHidden]
			get
			{
				return _003C_003E2__current;
			}
		}

		[DebuggerHidden]
		public _003CSplitMarkedUnitSpawns_003Ed__156(int _003C_003E1__state)
		{
			this._003C_003E1__state = _003C_003E1__state;
			_003C_003El__initialThreadId = Environment.CurrentManagedThreadId;
		}

		[DebuggerHidden]
		void IDisposable.Dispose()
		{
			int num = _003C_003E1__state;
			if ((uint)(num - -4) > 1u && (uint)(num - 1) > 1u)
			{
				return;
			}
			try
			{
				if (num != -4 && num != 1)
				{
					return;
				}
				try
				{
				}
				finally
				{
					_003C_003Em__Finally2();
				}
			}
			finally
			{
				_003C_003Em__Finally1();
			}
		}

		private bool MoveNext()
		{
			if (PortDllVm.HasHookMethod("MoveNext")) PortDllVm.PrefixByMethod("MoveNext", this, null);
			bool result;
			try
			{
				int num;
				int num2;
				switch (_003C_003E1__state)
				{
				default:
					result = false;
					break;
				case 0:
					_003C_003E1__state = -1;
					_003C_003E8__1.requestId = requestId;
					_003CtargetBytes_003E5__2 = Math.Min(32768, maxBytes);
					_003C_003E8__1.writer = NetworkWriterPool.Get();
					_003C_003E1__state = -3;
					num = _003CSplitMarkedUnitSpawns_003Eg__MeasureHeader_007C156_0(0, ref _003C_003E8__1);
					if (num + 1 > maxBytes)
					{
						throw new InvalidOperationException($"可靠通道上限 {maxBytes} 字节，连清单头都无法容纳。");
					}
					_003Cchunk_003E5__3 = new UnitCreateByMarkSyncMessageResponse_S2C
					{
						RequestId = _003C_003E8__1.requestId,
						Entries = new List<MarkedUnitSpawn>()
					};
					num2 = 0;
					_003C_003E7__wrap3 = entries.GetEnumerator();
					_003C_003E1__state = -4;
					goto IL_026b;
				case 1:
					_003C_003E1__state = -4;
					_003Cchunk_003E5__3.Offset += _003Ccount_003E5__7;
					_003Cchunk_003E5__3.Entries = new List<MarkedUnitSpawn>();
					num = _003CSplitMarkedUnitSpawns_003Eg__MeasureHeader_007C156_0(_003Cchunk_003E5__3.Offset, ref _003C_003E8__1);
					num2 = 0;
					goto IL_0203;
				case 2:
					{
						_003C_003E1__state = -3;
						result = false;
						_003C_003Em__Finally1();
						break;
					}
					IL_0203:
					if (num + 1 + _003CentryBytes_003E5__6 > maxBytes)
					{
						throw new InvalidOperationException($"标记 {_003Centry_003E5__5.MarkUID} 的单条数据超过可靠通道上限 {maxBytes} 字节。");
					}
					_003Cchunk_003E5__3.Entries.Add(_003Centry_003E5__5);
					num2 += _003CentryBytes_003E5__6;
					_003Centry_003E5__5 = default;
					goto IL_026b;
					IL_026b:
					if (_003C_003E7__wrap3.MoveNext())
					{
						_003Centry_003E5__5 = _003C_003E7__wrap3.Current;
						_003C_003E8__1.writer.Reset();
						_003C_003E8__1.writer.Write(_003Centry_003E5__5);
						_003CentryBytes_003E5__6 = _003C_003E8__1.writer.Position;
						_003Ccount_003E5__7 = _003Cchunk_003E5__3.Entries.Count;
						int num3 = Compression.VarUIntSize((ulong)_003Ccount_003E5__7 + 2uL);
						if (_003Ccount_003E5__7 > 0 && num + num3 + num2 + _003CentryBytes_003E5__6 > _003CtargetBytes_003E5__2)
						{
							_003Cchunk_003E5__3.IsLast = false;
							_003C_003E2__current = (Chunk: _003Cchunk_003E5__3, Bytes: num + Compression.VarUIntSize((ulong)_003Ccount_003E5__7 + 1uL) + num2);
							_003C_003E1__state = 1;
							result = true;
							break;
						}
						goto IL_0203;
					}
					_003C_003Em__Finally2();
					_003C_003E7__wrap3 = null;
					_003Cchunk_003E5__3.IsLast = true;
					_003C_003E2__current = (Chunk: _003Cchunk_003E5__3, Bytes: num + Compression.VarUIntSize((ulong)_003Cchunk_003E5__3.Entries.Count + 1uL) + num2);
					_003C_003E1__state = 2;
					result = true;
					break;
				}
			}
			catch
			{
				//try-fault
				((IDisposable)this).Dispose();
				throw;
			}
			return result;
		}

		bool IEnumerator.MoveNext()
		{
			//ILSpy generated this explicit interface implementation from .override directive in MoveNext
			return this.MoveNext();
		}

		private void _003C_003Em__Finally1()
		{
			if (PortDllVm.HasHookMethod("_003C_003Em__Finally1")) PortDllVm.PrefixByMethod("_003C_003Em__Finally1", this, null);
			_003C_003E1__state = -1;
			if (_003C_003E8__1.writer != null)
			{
				((IDisposable)_003C_003E8__1.writer).Dispose();
			}
		
			if (PortDllVm.HasHookMethod("_003C_003Em__Finally1")) PortDllVm.PostfixByMethod("_003C_003Em__Finally1", this, null, null);}

		private void _003C_003Em__Finally2()
		{
			if (PortDllVm.HasHookMethod("_003C_003Em__Finally2")) PortDllVm.PrefixByMethod("_003C_003Em__Finally2", this, null);
			_003C_003E1__state = -3;
			if (_003C_003E7__wrap3 != null)
			{
				_003C_003E7__wrap3.Dispose();
			}
		
			if (PortDllVm.HasHookMethod("_003C_003Em__Finally2")) PortDllVm.PostfixByMethod("_003C_003Em__Finally2", this, null, null);}

		[DebuggerHidden]
		private (UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes) System_002ECollections_002EGeneric_002EIEnumerator_003C_0028UnitCreateByMarkSyncMessageResponse_S2CChunk_002CSystem_002EInt32Bytes_0029_003E_002Eget_Current()
		{
			return _003C_003E2__current;
		}

		[DebuggerHidden]
		void IEnumerator.Reset()
		{
			throw new NotSupportedException();
		}

		[DebuggerHidden]
		IEnumerator<(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes)> IEnumerable<(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes)>.GetEnumerator()
		{
			_003CSplitMarkedUnitSpawns_003Ed__156 obj;
			if (_003C_003E1__state == -2 && _003C_003El__initialThreadId == Environment.CurrentManagedThreadId)
			{
				_003C_003E1__state = 0;
				obj = this;
			}
			else
			{
				obj = new _003CSplitMarkedUnitSpawns_003Ed__156(0);
			}
			obj.requestId = _003C_003E3__requestId;
			obj.entries = _003C_003E3__entries;
			obj.maxBytes = _003C_003E3__maxBytes;
			return obj;
		}

		[DebuggerHidden]
		IEnumerator IEnumerable.GetEnumerator()
		{
			return ((IEnumerable<(UnitCreateByMarkSyncMessageResponse_S2C, int)>)this).GetEnumerator();
		}
	}

	private readonly HashSet<ulong> mConfirmedChalkHits = new HashSet<ulong>();

	private readonly HashSet<ulong> mPredictedChalkEffects = new HashSet<ulong>();

	private uint mMarkedUnitRequestId;

	private List<MarkedUnitSpawn> mMarkedUnitChunks;

	private UniTaskCompletionSource<List<MarkedUnitSpawn>> mMarkedUnitCompletion;

	private readonly Dictionary<ulong, ulong> conveyorRequestWatermarks = new Dictionary<ulong, ulong>();

	private static List<ulong> pendingDoodleQueries;

	private static NetworkConnectionToServer doodleQueryConnection;

	private static bool supportsDoodleBatches;

	private readonly Dictionary<ulong, RadioExercisePoseState> mExercisePoses = new Dictionary<ulong, RadioExercisePoseState>();

	private ulong mExerciseLayoutUID;

	private int mExerciseRound;

	private readonly HashSet<NetworkConnectionToClient> mPendingUnitPoseCatchup = new HashSet<NetworkConnectionToClient>();

	private readonly Dictionary<ulong, (ulong userUID, float stunDuration, int floor, EClassroomState phase, double expires)> taserShots = new Dictionary<ulong, (ulong, float, int, EClassroomState, double)>();

	private readonly List<ulong> staleTaserShots = new List<ulong>();

	private readonly Dictionary<(ulong teacher, uint sequence), TeacherSlashRecord> teacherSlashShots = new Dictionary<(ulong, uint), TeacherSlashRecord>();

	private static bool IsLocalServer => NetworkServer.active;

	private static ulong GetBalloonOperator(NetworkConnectionToClient connection)
	{
		if (PortDllVm.HasHookMethod("GetBalloonOperator")) PortDllVm.PrefixByMethod("GetBalloonOperator", null, new object[] { connection });
		return MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
	}

	private static MouthItemUseComponent GetBalloonMouth(NetworkConnectionToClient connection)
	{
		if (PortDllVm.HasHookMethod("GetBalloonMouth")) PortDllVm.PrefixByMethod("GetBalloonMouth", null, new object[] { connection });
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(GetBalloonOperator(connection))?.GetComponent<MouthItemUseComponent>();
	}

	private void OnBalloonPrepare(NetworkConnectionToClient connection, BalloonPrepare_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBalloonPrepare")) PortDllVm.PrefixByMethod("OnBalloonPrepare", this, new object[] { connection, request });
		GetBalloonMouth(connection)?.PrepareBalloonOnServer(request.press);
	
		if (PortDllVm.HasHookMethod("OnBalloonPrepare")) PortDllVm.PostfixByMethod("OnBalloonPrepare", this, new object[] { connection, request }, null);}

	private void OnBalloonBlowResult(NetworkConnectionToClient connection, BalloonBlowResult_C2S result)
	{
		if (PortDllVm.HasHookMethod("OnBalloonBlowResult")) PortDllVm.PrefixByMethod("OnBalloonBlowResult", this, new object[] { connection, result });
		GetBalloonMouth(connection)?.AcceptBalloonBlow(result.state);
	
		if (PortDllVm.HasHookMethod("OnBalloonBlowResult")) PortDllVm.PostfixByMethod("OnBalloonBlowResult", this, new object[] { connection, result }, null);}

	private void OnBalloonLaunchResult(NetworkConnectionToClient connection, BalloonLaunch_C2S result)
	{
		if (PortDllVm.HasHookMethod("OnBalloonLaunchResult")) PortDllVm.PrefixByMethod("OnBalloonLaunchResult", this, new object[] { connection, result });
		GetBalloonMouth(connection)?.AcceptBalloonLaunch(result, connection);
	
		if (PortDllVm.HasHookMethod("OnBalloonLaunchResult")) PortDllVm.PostfixByMethod("OnBalloonLaunchResult", this, new object[] { connection, result }, null);}

	private void OnBalloonFlightResult(NetworkConnectionToClient connection, BalloonFlight_C2S result)
	{
		if (PortDllVm.HasHookMethod("OnBalloonFlightResult")) PortDllVm.PrefixByMethod("OnBalloonFlightResult", this, new object[] { connection, result });
		BalloonComponent obj = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.state.balloonUID)?.GetComponent<BalloonComponent>();
		if (obj != null && obj.AcceptFlightState(GetBalloonOperator(connection), result.state))
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(result.state, connection, includeHost: false, 1);
		}
	
		if (PortDllVm.HasHookMethod("OnBalloonFlightResult")) PortDllVm.PostfixByMethod("OnBalloonFlightResult", this, new object[] { connection, result }, null);}

	private void OnBalloonBurstResult(NetworkConnectionToClient connection, BalloonBurst_C2S result)
	{
		if (PortDllVm.HasHookMethod("OnBalloonBurstResult")) PortDllVm.PrefixByMethod("OnBalloonBurstResult", this, new object[] { connection, result });
		(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.burst.balloonUID)?.GetComponent<BalloonComponent>())?.AcceptBurst(GetBalloonOperator(connection), result.burst, connection);
	
		if (PortDllVm.HasHookMethod("OnBalloonBurstResult")) PortDllVm.PostfixByMethod("OnBalloonBurstResult", this, new object[] { connection, result }, null);}

	private void OnBalloonBlowState(BalloonBlowState_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnBalloonBlowState")) PortDllVm.PrefixByMethod("OnBalloonBlowState", this, new object[] { message });
		if (!NetworkServer.active)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.playerUID)?.GetComponent<MouthItemUseComponent>()?.ApplyBalloonState(message);
		}
	
		if (PortDllVm.HasHookMethod("OnBalloonBlowState")) PortDllVm.PostfixByMethod("OnBalloonBlowState", this, new object[] { message }, null);}

	private void OnBalloonBurst(BalloonBurst_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnBalloonBurst")) PortDllVm.PrefixByMethod("OnBalloonBurst", this, new object[] { message });
		if (!NetworkServer.active)
		{
			BalloonComponent.ApplyBurst(message);
		}
	
		if (PortDllVm.HasHookMethod("OnBalloonBurst")) PortDllVm.PostfixByMethod("OnBalloonBurst", this, new object[] { message }, null);}

	private void OnBalloonLaunch(BalloonLaunch_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnBalloonLaunch")) PortDllVm.PrefixByMethod("OnBalloonLaunch", this, new object[] { message });
		if (!NetworkServer.active)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.balloonUID)?.GetComponent<BalloonComponent>()?.BeginFlight(message);
		}
	
		if (PortDllVm.HasHookMethod("OnBalloonLaunch")) PortDllVm.PostfixByMethod("OnBalloonLaunch", this, new object[] { message }, null);}

	private void OnBalloonFlightState(BalloonFlightState_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnBalloonFlightState")) PortDllVm.PrefixByMethod("OnBalloonFlightState", this, new object[] { message });
		if (!NetworkServer.active)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.balloonUID)?.GetComponent<BalloonComponent>()?.ApplyFlightState(message);
		}
	
		if (PortDllVm.HasHookMethod("OnBalloonFlightState")) PortDllVm.PostfixByMethod("OnBalloonFlightState", this, new object[] { message }, null);}

	internal void OnBlackboardWritingRequest(NetworkConnectionToClient connection, BlackboardWritingRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBlackboardWritingRequest")) PortDllVm.PrefixByMethod("OnBlackboardWritingRequest", this, new object[] { connection, request });
		if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			ulong uID = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
			BlackBoardComponent blackBoardComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID)?.GetComponent<BlackBoardComponent>();
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
			if (blackBoardComponent != null && !blackBoardComponent.TryApplyWriting(unitByUID, request, connection) && !request.progressOnly)
			{
				connection?.Send(blackBoardComponent.CreateWritingState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBlackboardWritingRequest")) PortDllVm.PostfixByMethod("OnBlackboardWritingRequest", this, new object[] { connection, request }, null);}

	private void OnBlackboardWritingQuery(NetworkConnectionToClient connection, BlackboardWritingQuery_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBlackboardWritingQuery")) PortDllVm.PrefixByMethod("OnBlackboardWritingQuery", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null)
		{
			BlackBoardComponent blackBoardComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID)?.GetComponent<BlackBoardComponent>();
			if (blackBoardComponent != null && blackBoardComponent.IsActive)
			{
				connection.Send(blackBoardComponent.CreateWritingState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBlackboardWritingQuery")) PortDllVm.PostfixByMethod("OnBlackboardWritingQuery", this, new object[] { connection, request }, null);}

	private void OnBlackboardWritingState(BlackboardWritingState_S2C state)
	{
		if (PortDllVm.HasHookMethod("OnBlackboardWritingState")) PortDllVm.PrefixByMethod("OnBlackboardWritingState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.unitUID)?.GetComponent<BlackBoardComponent>()?.ApplyWritingState(state);
		}
	
		if (PortDllVm.HasHookMethod("OnBlackboardWritingState")) PortDllVm.PostfixByMethod("OnBlackboardWritingState", this, new object[] { state }, null);}

	private void OnCampusSpeakerQuery(NetworkConnectionToClient connection, CampusSpeakerQuery_C2S request)
	{
		if (NetRuntime.IsServer && connection != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			CampusSpeakerComponent campusSpeakerComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID)?.GetComponent<CampusSpeakerComponent>();
			if (campusSpeakerComponent != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, campusSpeakerComponent.Snapshot());
			}
		}
	}

	private void OnCampusSpeakerState(CampusSpeakerState_S2C snapshot)
	{
		if (NetRuntime.IsClientOnly)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(snapshot.itemUID)?.GetComponent<CampusSpeakerComponent>()?.ApplyState(snapshot);
		}
	}

	private void OnCampusGateSet(NetworkConnectionToClient connection, CampusGateSet_C2S request)
	{
		if (!NetRuntime.IsServer || connection == null || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			return;
		}
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		if (playerUIDByConnection == 0L)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUIDByConnection);
		if (unitByUID != null && unitByUID.isPlayer)
		{
			CampusRetractableGateComponent campusRetractableGateComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.layoutUID)?.GetComponent<CampusRetractableGateComponent>();
			if (campusRetractableGateComponent != null && campusRetractableGateComponent.Ready && !campusRetractableGateComponent.TrySetOpen(unitByUID, request.open, request.revision, request.hitPoint))
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, campusRetractableGateComponent.CreateState());
			}
		}
	}

	private void OnCampusGateQuery(NetworkConnectionToClient connection, CampusGateQuery_C2S request)
	{
		if (NetRuntime.IsServer && connection != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			CampusRetractableGateComponent campusRetractableGateComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.layoutUID)?.GetComponent<CampusRetractableGateComponent>();
			if (campusRetractableGateComponent != null && campusRetractableGateComponent.Ready)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, campusRetractableGateComponent.CreateState());
			}
		}
	}

	private void OnCampusGateState(CampusGateState_S2C snapshot)
	{
		if (NetRuntime.IsClientOnly)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(snapshot.layoutUID)?.GetComponent<CampusRetractableGateComponent>()?.ApplyState(snapshot);
		}
	}

	private void OnClassroomBackDoorToggle(NetworkConnectionToClient connection, ClassroomBackDoorToggle_C2S message)
	{
		if (PortDllVm.HasHookMethod("OnClassroomBackDoorToggle")) PortDllVm.PrefixByMethod("OnClassroomBackDoorToggle", this, new object[] { connection, message });
		if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
			ClassroomBackDoorComponent classroomBackDoorComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ClassroomBackDoorComponent>();
			if (classroomBackDoorComponent != null && classroomBackDoorComponent.IsActive && !classroomBackDoorComponent.TrySetOpen(unitByUID, message.open, message.hitPoint) && connection != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, classroomBackDoorComponent.CreateState(instant: false));
			}
		}
	
		if (PortDllVm.HasHookMethod("OnClassroomBackDoorToggle")) PortDllVm.PostfixByMethod("OnClassroomBackDoorToggle", this, new object[] { connection, message }, null);}

	private void OnClassroomBackDoorQuery(NetworkConnectionToClient connection, ClassroomBackDoorQuery_C2S message)
	{
		if (PortDllVm.HasHookMethod("OnClassroomBackDoorQuery")) PortDllVm.PrefixByMethod("OnClassroomBackDoorQuery", this, new object[] { connection, message });
		if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null && connection != null)
		{
			ClassroomBackDoorComponent classroomBackDoorComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ClassroomBackDoorComponent>();
			if (classroomBackDoorComponent != null && classroomBackDoorComponent.IsActive && classroomBackDoorComponent.Config != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, classroomBackDoorComponent.CreateState(instant: true));
			}
		}
	
		if (PortDllVm.HasHookMethod("OnClassroomBackDoorQuery")) PortDllVm.PostfixByMethod("OnClassroomBackDoorQuery", this, new object[] { connection, message }, null);}

	private void OnClassroomBackDoorState(ClassroomBackDoorState_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnClassroomBackDoorState")) PortDllVm.PrefixByMethod("OnClassroomBackDoorState", this, new object[] { message });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ClassroomBackDoorComponent>()?.ApplyState(message);
		}
	
		if (PortDllVm.HasHookMethod("OnClassroomBackDoorState")) PortDllVm.PostfixByMethod("OnClassroomBackDoorState", this, new object[] { message }, null);}

	public void OnHotPotPlateState(HotPotPlateState_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnHotPotPlateState")) PortDllVm.PrefixByMethod("OnHotPotPlateState", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.ItemUID)?.GetComponent<HotPotPlateComponent>()?.Apply(response);
	
		if (PortDllVm.HasHookMethod("OnHotPotPlateState")) PortDllVm.PostfixByMethod("OnHotPotPlateState", this, new object[] { response }, null);}

	public void OnHotPotState(HotPotState_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnHotPotState")) PortDllVm.PrefixByMethod("OnHotPotState", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.ItemUID)?.GetComponent<HotPotIngredientComponent>()?.Apply(response);
	
		if (PortDllVm.HasHookMethod("OnHotPotState")) PortDllVm.PostfixByMethod("OnHotPotState", this, new object[] { response }, null);}

	public void RegisterClientMessageHandlers()
	{
		if (PortDllVm.HasHookMethod("RegisterClientMessageHandlers")) PortDllVm.PrefixByMethod("RegisterClientMessageHandlers", this, null);
		NetworkClient.RegisterHandler<CampusGateState_S2C>(OnCampusGateState);
		NetworkClient.RegisterHandler<CampusSpeakerState_S2C>(OnCampusSpeakerState);
		NetworkClient.RegisterHandler<TeacherExhaustionState_S2C>(OnTeacherExhaustionState);
		NetworkClient.RegisterHandler<TeacherSlashFired_S2C>(TeacherSlashProjectile.ApplyFire);
		NetworkClient.RegisterHandler<TeacherSlashEnded_S2C>(TeacherSlashProjectile.ApplyEnd);
		NetworkClient.RegisterHandler<TaserFired_S2C>(TaserProjectile.ApplyFire);
		RegisterDroneClient();
		NetworkClient.RegisterHandler<TaserHit_S2C>(TaserProjectile.ApplyHit);
		ExamAuthority.ResetConnection();
		NetworkClient.RegisterHandler<ExamItemResult>(ExamItemNetwork.OnResult);
		NetworkClient.RegisterHandler<ExamStudentSnapshot>(ExamAuthority.OnStudentSnapshot);
		NetworkClient.RegisterHandler<ExamPaperSnapshot>(ExamAuthority.OnPaperSnapshot);
		NetworkClient.RegisterHandler<ExamPaperAnswerDelta>(ExamAuthority.OnPaperDelta);
		NetworkClient.RegisterHandler<ExamInspirationDelta>(ExamAuthority.OnInspirationDelta);
		NetworkClient.RegisterHandler<ExamItemSnapshot>(ExamAuthority.OnItemSnapshot);
		NetworkClient.RegisterHandler<ExamWriteResult>(ExamAuthority.OnWriteResult);
		NetworkClient.RegisterHandler<BroomSweepItemFound_S2C>(BroomComponent.OnSweepItemFound);
		NetworkClient.RegisterHandler<ToiletState_S2C>(OnToiletState);
		NetworkClient.RegisterHandler<ToiletLeftoversDrop_S2C>(OnToiletLeftoversDropStarted);
		NetworkClient.RegisterHandler<BedState_S2C>(OnBedState);
		NetworkClient.RegisterHandler<IceBoxState_S2C>(OnIceBoxState);
		NetworkClient.RegisterHandler<LightGroupState_S2C>(OnLightGroupState);
		NetworkClient.RegisterHandler<SportsEquipmentState_S2C>(OnSportsEquipmentState);
		NetworkClient.RegisterHandler<ItemDispenserResult_S2C>(OnItemDispenserResult);
		NetworkClient.RegisterHandler<PlaygroundBroadcastState_S2C>(OnPlaygroundBroadcastState);
		NetworkClient.RegisterHandler<HotPotState_S2C>(OnHotPotState);
		NetworkClient.RegisterHandler<HotPotPlateState_S2C>(OnHotPotPlateState);
		NetworkClient.RegisterHandler<ConveyorReturn_S2C>(ApplyConveyorReturn);
		NetworkClient.RegisterHandler<ConveyorItemBorn_S2C>(OnConveyorItemBorn);
		NetworkClient.RegisterHandler<ConveyorBeltState_S2C>(OnConveyorBeltState);
		NetworkClient.RegisterHandler<ConveyorBeltPhase_S2C>(OnConveyorBeltPhase);
		NetworkClient.RegisterHandler<FlashlightStateResponse_S2C>(OnFlashlightStateResponse);
		NetworkClient.RegisterHandler<StudentCrawlResponse_S2C>(OnStudentCrawlResponse);
		NetworkClient.RegisterHandler<RadioExercisePoseState>(ApplyRadioExercisePose);
		NetworkClient.RegisterHandler((PlayerInvisibilityState_S2C state) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.UnitUID)?.GetComponent<PlayerInvisibilityComponent>()?.ApplyInvisible(state.Invisible, state.PotionEndsAt);
		});
		NetworkClient.RegisterHandler((CloakRescueState_S2C state) =>
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.UnitUID);
			if (unitByUID != null && !unitByUID.isLocalPlayer)
			{
				unitByUID.GetComponent<PlayerInvisibilityComponent>()?.ApplyRescueState(state.Rescuing);
			}
		});
		NetworkClient.RegisterHandler((SpeedPotionState_S2C message) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.UnitUID)?.GetComponent<PlayerSpeedBoostComponent>()?.ApplyState(message.State);
		});
		NetworkClient.RegisterHandler((ShrinkPotionState_S2C message) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.UnitUID)?.GetComponent<PlayerShrinkComponent>()?.ApplyState(message.EndsAt);
		});
		NetworkClient.RegisterHandler((PlayerSizeRelocation_S2C message) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.UnitUID)?.GetComponent<PlayerShrinkComponent>()?.ApplyRelocationMessage(message);
		});
		NetworkClient.RegisterHandler<PhoneLightStateResponse_S2C>(OnPhoneLightStateResponse);
		NetworkClient.RegisterHandler<FlashbangExploded_S2C>(FlashbangComponent.ApplyExplosion);
		NetworkClient.RegisterHandler<FakeClassBellRang_S2C>(FakeClassBellComponent.ApplyRing);
		NetworkClient.RegisterHandler<InkFlight_S2C>(InkComponent.ApplyFlight);
		NetworkClient.RegisterHandler<InkPoseMessage>(InkComponent.ApplyPose);
		NetworkClient.RegisterHandler<InkHitMessage>(InkComponent.ApplyHit);
		NetworkClient.RegisterHandler<BananaPeeled_S2C>(OnBananaPeeled);
		NetworkClient.RegisterHandler<BananaSlip_S2C>(ThrowablePeelFoodComponent.ApplySlip);
		NetworkClient.RegisterHandler<BananaHazard_S2C>(ThrowablePeelFoodComponent.ApplyHazard);
		NetworkClient.RegisterHandler<CorridorReturn_S2C>(CorridorReturnComponent.ApplyReturn);
		NetworkClient.RegisterHandler<BalloonBlowState_S2C>(OnBalloonBlowState);
		NetworkClient.RegisterHandler<BalloonBurst_S2C>(OnBalloonBurst);
		NetworkClient.RegisterHandler<BalloonLaunch_S2C>(OnBalloonLaunch);
		NetworkClient.RegisterHandler<BalloonFlightState_S2C>(OnBalloonFlightState);
		NetworkClient.RegisterHandler<ElevatorState_S2C>(OnElevatorState);
		NetworkClient.RegisterHandler<ElevatorButtonAnimation_S2C>(OnElevatorButtonAnimation);
		NetworkClient.RegisterHandler<ElevatorTip_S2C>(OnElevatorTip);
		NetworkClient.RegisterHandler((InteractionRejected_S2C message) =>
		{
			MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(message.key);
		});
		NetworkClient.RegisterHandler<ElevatorTransfer_S2C>(OnElevatorTransfer);
		NetworkClient.RegisterHandler<CampusTrafficState_S2C>(CampusCrosswalkComponent.ReceiveTrafficState);
		NetworkClient.RegisterHandler<CampusTrafficHit>(CampusCarComponent.ReceiveHit);
		NetworkClient.RegisterHandler<CampusGateAlarm_S2C>(CampusScannerComponent.ShowAlarm);
		NetworkClient.RegisterHandler<CampusDetectorAlarm>(FlaslightComponent.ReceiveDetectorAlarm);
		NetworkClient.RegisterHandler<ClassroomBackDoorState_S2C>(OnClassroomBackDoorState);
		NetworkClient.RegisterHandler<BlackboardWritingState_S2C>(OnBlackboardWritingState);
		NetworkClient.RegisterHandler<DoodleState>(OnDoodleState);
		NetworkClient.RegisterHandler<DoodleRequest>(OnDoodleEdit);
		NetworkClient.RegisterHandler<DoodleCloseSeat>(OnDoodleSeatClosing);
		NetworkClient.RegisterHandler<DoodleStateBatch>(OnDoodleStateBatch);
		NetworkClient.RegisterHandler<DoodleItemGranted_S2C>(DoodleBoardComponent.OnItemGranted);
		NetworkClient.RegisterHandler<SyncTransform_S2C>(OnSyncTransformResponse);
		NetworkClient.RegisterHandler<SyncPlayerPose_S2C>(OnSyncPlayerPoseResponse);
		NetworkClient.RegisterHandler<UnitStateMessageResponse_S2C>(OnUnitStateMessageResponse);
		NetworkClient.RegisterHandler<UnitBornMessageResponse_S2C>(OnCreateUnitMessageResponse);
		NetworkClient.RegisterHandler<StudentNpcBorn_S2C>(OnStudentNpcBorn);
		NetworkClient.RegisterHandler<ClassroomDrawerItemBorn_S2C>(OnClassroomDrawerItemBorn);
		NetworkClient.RegisterHandler<UnitDestroyMessageResponse_S2C>(OnUnitDestroyMessageResponse);
		NetworkClient.RegisterHandler<UnitMountingPointChange_S2C>(OnUnitMountingPointChange);
		NetworkClient.RegisterHandler<UnitCreateByMarkSyncMessageResponse_S2C>(OnUnitCreateByMarkSyncMessageResponse);
		NetworkClient.RegisterHandler<DrawerStateMessageResponse_S2C>(OnDrawerStateMessageResponse);
		NetworkClient.RegisterHandler<DrawerAddItemResponse_S2C>(OnDrawerAddItemResponse);
		NetworkClient.RegisterHandler<ChairSittedMessageResponse_S2C>(OnChairSittedMessageResponse);
		NetworkClient.RegisterHandler<BookStateChangeMessageResponse_S2C>(OnBookStateChangeMessageResponse);
		NetworkClient.RegisterHandler<SyncHeadTransform_S2C>(OnSyncHeadTransformResponse);
		NetworkClient.RegisterHandler<UseItemMessageResponse_S2C>(OnUseItemMessageResponse);
		NetworkClient.RegisterHandler<FoodOpened_S2C>(OnFoodOpened);
		NetworkClient.RegisterHandler<UnitTeleportPositionMessageResponse_S2C>(OnUnitTeleportPositionMessageResponse);
		NetworkClient.RegisterHandler<BubbleGumScaleResponse_C2S>(OnBubbleGumScaleResponse);
		NetworkClient.RegisterHandler<BubbleInMouseResponse_S2C>(OnBubbleInMouseResponse);
		NetworkClient.RegisterHandler<SurveillanceCameraState_S2C>(OnSurveillanceCameraState);
		NetworkClient.RegisterHandler<SpawnFxSyncResponse_S2C>(OnSpawnFxSyncResponse);
		NetworkClient.RegisterHandler<RecycleFxSyncResponse_S2C>(OnRecycleFxSyncResponse);
		NetworkClient.RegisterHandler<SpawnFxEffectResponse_S2C>(OnSpawnFxEffectResponse);
		NetworkClient.RegisterHandler<RecycleFxEffectResponse_S2C>(OnRecycleFxEffectResponse);
		NetworkClient.RegisterHandler<SmokeActiveResponse_S2C>(OnSmokeActiveResponse);
		NetworkClient.RegisterHandler<TeacherBookReadingResponse_S2C>(OnTeacherBookReadingResponse);
		NetworkClient.RegisterHandler<StudentGetStunResponse_S2C>(OnStudentGetStunResponse);
		NetworkClient.RegisterHandler<ChalkHitConfirmed_S2C>(OnChalkHitConfirmed);
		NetworkClient.RegisterHandler<UnitAddForceMessageResponse_S2C>(OnUnitAddForceMessageResponse);
	
		if (PortDllVm.HasHookMethod("RegisterClientMessageHandlers")) PortDllVm.PostfixByMethod("RegisterClientMessageHandlers", this, null, null);}

	public void UnRegisterClientMessageHandlers()
	{
		if (PortDllVm.HasHookMethod("UnRegisterClientMessageHandlers")) PortDllVm.PrefixByMethod("UnRegisterClientMessageHandlers", this, null);
		NetworkClient.UnregisterHandler<CampusGateState_S2C>();
		NetworkClient.UnregisterHandler<CampusSpeakerState_S2C>();
		NetworkClient.UnregisterHandler<TeacherExhaustionState_S2C>();
		NetworkClient.UnregisterHandler<TeacherSlashFired_S2C>();
		NetworkClient.UnregisterHandler<TeacherSlashEnded_S2C>();
		TeacherSlashProjectile.ClearAll();
		NetworkClient.UnregisterHandler<TaserFired_S2C>();
		UnregisterDroneClient();
		NetworkClient.UnregisterHandler<TaserHit_S2C>();
		TaserProjectile.ClearAll();
		NetworkClient.UnregisterHandler<IceBoxState_S2C>();
		NetworkClient.UnregisterHandler<ExamItemResult>();
		NetworkClient.UnregisterHandler<ExamStudentSnapshot>();
		NetworkClient.UnregisterHandler<ExamPaperSnapshot>();
		NetworkClient.UnregisterHandler<ExamPaperAnswerDelta>();
		NetworkClient.UnregisterHandler<ExamInspirationDelta>();
		NetworkClient.UnregisterHandler<ExamItemSnapshot>();
		NetworkClient.UnregisterHandler<ExamWriteResult>();
		NetworkClient.UnregisterHandler<BroomSweepItemFound_S2C>();
		NetworkClient.UnregisterHandler<ToiletState_S2C>();
		NetworkClient.UnregisterHandler<ToiletLeftoversDrop_S2C>();
		NetworkClient.UnregisterHandler<BedState_S2C>();
		NetworkClient.UnregisterHandler<LightGroupState_S2C>();
		NetworkClient.UnregisterHandler<SportsEquipmentState_S2C>();
		NetworkClient.UnregisterHandler<ItemDispenserResult_S2C>();
		NetworkClient.UnregisterHandler<PlaygroundBroadcastState_S2C>();
		NetworkClient.UnregisterHandler<HotPotState_S2C>();
		NetworkClient.UnregisterHandler<HotPotPlateState_S2C>();
		NetworkClient.UnregisterHandler<ConveyorReturn_S2C>();
		NetworkClient.UnregisterHandler<ConveyorItemBorn_S2C>();
		NetworkClient.UnregisterHandler<ConveyorBeltState_S2C>();
		NetworkClient.UnregisterHandler<ConveyorBeltPhase_S2C>();
		NetworkClient.UnregisterHandler<FlashlightStateResponse_S2C>();
		NetworkClient.UnregisterHandler<StudentCrawlResponse_S2C>();
		NetworkClient.UnregisterHandler<RadioExercisePoseState>();
		NetworkClient.UnregisterHandler<PlayerInvisibilityState_S2C>();
		NetworkClient.UnregisterHandler<CloakRescueState_S2C>();
		NetworkClient.UnregisterHandler<SpeedPotionState_S2C>();
		NetworkClient.UnregisterHandler<ShrinkPotionState_S2C>();
		NetworkClient.UnregisterHandler<PlayerSizeRelocation_S2C>();
		NetworkClient.UnregisterHandler<PhoneLightStateResponse_S2C>();
		NetworkClient.UnregisterHandler<FlashbangExploded_S2C>();
		NetworkClient.UnregisterHandler<FakeClassBellRang_S2C>();
		NetworkClient.UnregisterHandler<InkFlight_S2C>();
		NetworkClient.UnregisterHandler<InkPoseMessage>();
		NetworkClient.UnregisterHandler<InkHitMessage>();
		NetworkClient.UnregisterHandler<BananaPeeled_S2C>();
		NetworkClient.UnregisterHandler<BananaSlip_S2C>();
		NetworkClient.UnregisterHandler<BananaHazard_S2C>();
		NetworkClient.UnregisterHandler<CorridorReturn_S2C>();
		NetworkClient.UnregisterHandler<BalloonBlowState_S2C>();
		NetworkClient.UnregisterHandler<BalloonBurst_S2C>();
		NetworkClient.UnregisterHandler<BalloonLaunch_S2C>();
		NetworkClient.UnregisterHandler<BalloonFlightState_S2C>();
		NetworkClient.UnregisterHandler<ElevatorState_S2C>();
		NetworkClient.UnregisterHandler<ElevatorButtonAnimation_S2C>();
		NetworkClient.UnregisterHandler<ElevatorTip_S2C>();
		NetworkClient.UnregisterHandler<InteractionRejected_S2C>();
		NetworkClient.UnregisterHandler<ElevatorTransfer_S2C>();
		NetworkClient.UnregisterHandler<CampusTrafficState_S2C>();
		NetworkClient.UnregisterHandler<CampusTrafficHit>();
		NetworkClient.UnregisterHandler<CampusGateAlarm_S2C>();
		NetworkClient.UnregisterHandler<CampusDetectorAlarm>();
		NetworkClient.UnregisterHandler<ClassroomBackDoorState_S2C>();
		NetworkClient.UnregisterHandler<BlackboardWritingState_S2C>();
		NetworkClient.UnregisterHandler<DoodleState>();
		NetworkClient.UnregisterHandler<DoodleRequest>();
		NetworkClient.UnregisterHandler<DoodleCloseSeat>();
		NetworkClient.UnregisterHandler<DoodleStateBatch>();
		NetworkClient.UnregisterHandler<DoodleItemGranted_S2C>();
		ResetDoodleQueries();
		NetworkClient.UnregisterHandler<SyncTransform_S2C>();
		NetworkClient.UnregisterHandler<SyncPlayerPose_S2C>();
		NetworkClient.UnregisterHandler<UnitStateMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<UnitBornMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<StudentNpcBorn_S2C>();
		NetworkClient.UnregisterHandler<ClassroomDrawerItemBorn_S2C>();
		NetworkClient.UnregisterHandler<UnitDestroyMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<UnitMountingPointChange_S2C>();
		NetworkClient.UnregisterHandler<UnitCreateByMarkSyncMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<DrawerStateMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<DrawerAddItemResponse_S2C>();
		NetworkClient.UnregisterHandler<ChairSittedMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<BookStateChangeMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<SyncHeadTransform_S2C>();
		NetworkClient.UnregisterHandler<UseItemMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<FoodOpened_S2C>();
		NetworkClient.UnregisterHandler<UnitTeleportPositionMessageResponse_S2C>();
		NetworkClient.UnregisterHandler<BubbleGumScaleResponse_C2S>();
		NetworkClient.UnregisterHandler<BubbleInMouseResponse_S2C>();
		NetworkClient.UnregisterHandler<SurveillanceCameraState_S2C>();
		NetworkClient.UnregisterHandler<SpawnFxSyncResponse_S2C>();
		NetworkClient.UnregisterHandler<RecycleFxSyncResponse_S2C>();
		NetworkClient.UnregisterHandler<SpawnFxEffectResponse_S2C>();
		NetworkClient.UnregisterHandler<RecycleFxEffectResponse_S2C>();
		NetworkClient.UnregisterHandler<SmokeActiveResponse_S2C>();
		NetworkClient.UnregisterHandler<TeacherBookReadingResponse_S2C>();
		NetworkClient.UnregisterHandler<StudentGetStunResponse_S2C>();
		NetworkClient.UnregisterHandler<ChalkHitConfirmed_S2C>();
		mConfirmedChalkHits.Clear();
		mPredictedChalkEffects.Clear();
		NetworkClient.UnregisterHandler<UnitAddForceMessageResponse_S2C>();
	
		if (PortDllVm.HasHookMethod("UnRegisterClientMessageHandlers")) PortDllVm.PostfixByMethod("UnRegisterClientMessageHandlers", this, null, null);}

	internal void PlayPredictedChalkImpact(ulong chalkUID, Vector3 position, bool hitStudent)
	{
		if (PortDllVm.HasHookMethod("PlayPredictedChalkImpact")) PortDllVm.PrefixByMethod("PlayPredictedChalkImpact", this, new object[] { chalkUID, position, hitStudent });
		if (chalkUID != 0L && !mConfirmedChalkHits.Contains(chalkUID) && mPredictedChalkEffects.Add(chalkUID))
		{
			SpawnChalkImpactEffect(chalkUID, position, hitStudent);
		}
	
		if (PortDllVm.HasHookMethod("PlayPredictedChalkImpact")) PortDllVm.PostfixByMethod("PlayPredictedChalkImpact", this, new object[] { chalkUID, position, hitStudent }, null);}

	private static void SpawnChalkImpactEffect(ulong chalkUID, Vector3 position, bool hitStudent)
	{
		if (PortDllVm.HasHookMethod("SpawnChalkImpactEffect")) PortDllVm.PrefixByMethod("SpawnChalkImpactEffect", null, new object[] { chalkUID, position, hitStudent });
		SingletonT<FxManager>.Instance.SpawnFx(hitStudent ? 100002 : 100003, position, Vector3.zero, chalkUID);
	
		if (PortDllVm.HasHookMethod("SpawnChalkImpactEffect")) PortDllVm.PostfixByMethod("SpawnChalkImpactEffect", null, new object[] { chalkUID, position, hitStudent }, null);}

	public void OnChalkHitConfirmed(ChalkHitConfirmed_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnChalkHitConfirmed")) PortDllVm.PrefixByMethod("OnChalkHitConfirmed", this, new object[] { response });
		if (response.ChalkUID == 0L || !mConfirmedChalkHits.Add(response.ChalkUID))
		{
			return;
		}
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.ChalkUID)?.BackNextFrame();
		bool flag = response.UnitUID != 0;
		if (flag)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UnitUID)?.GetComponent<StudentStunComponent>()?.DealStunEffect(EStunType.Chalk);
			if (response.PlayerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
			{
				ConfigManager.CombatFeedbackSetting.lightHit.Play();
				MonoSingletonT<SteamAchievementManager>.Instance.ReceiveChalkHitConfirmation(response);
			}
		}
		if (!mPredictedChalkEffects.Remove(response.ChalkUID))
		{
			SpawnChalkImpactEffect(response.ChalkUID, response.Position, flag);
		}
		MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_ChalkHit_sfx, response.Position);
	
		if (PortDllVm.HasHookMethod("OnChalkHitConfirmed")) PortDllVm.PostfixByMethod("OnChalkHitConfirmed", this, new object[] { response }, null);}

	private void OnSyncTransformResponse(SyncTransform_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSyncTransformResponse")) PortDllVm.PrefixByMethod("OnSyncTransformResponse", this, new object[] { response });
		if ((!response.IsLeftoversDrop && MonoSingletonT<UnitManager>.Instance.IsUnitLocal(response.UnitUID)) || MonoSingletonT<UnitManager>.Instance.unitsDict.IsNullOrEmpty())
		{
			return;
		}
		Unit valueOrDefault = MonoSingletonT<UnitManager>.Instance.unitsDict.GetValueOrDefault(response.UnitUID);
		if (valueOrDefault == null)
		{
			if (response.IsCritical && !response.IsFlightSnapshot && !MonoSingletonT<UnitManager>.Instance.WasUnitRecycled(response.UnitUID))
			{
				DebugUtil.LogE($"收到位置同步但找不到对应单位: UID={response.UnitUID} ID:{response.UnitID}");
			}
			return;
		}
		SyncTransformComponet component = valueOrDefault.GetComponent<SyncTransformComponet>();
		if (component != null && component.CanApplyBodyPose(response))
		{
			if (response.IsLeftoversDrop)
			{
				component.ApplyLeftoversDropPose(response);
			}
			else
			{
				component.ApplyTransformSync(response.Position, response.Rotation, response.Sequence, response.ServerTick, response.IsCritical, response.RigidVelocity, response.ServerTime, response.PoseEpoch, response.IsFlightSnapshot, response.FlightId);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnSyncTransformResponse")) PortDllVm.PostfixByMethod("OnSyncTransformResponse", this, new object[] { response }, null);}

	private void OnSyncPlayerPoseResponse(SyncPlayerPose_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSyncPlayerPoseResponse")) PortDllVm.PrefixByMethod("OnSyncPlayerPoseResponse", this, new object[] { response });
		OnSyncTransformResponse(response.Body);
		OnSyncHeadTransformResponse(response.Head);
	
		if (PortDllVm.HasHookMethod("OnSyncPlayerPoseResponse")) PortDllVm.PostfixByMethod("OnSyncPlayerPoseResponse", this, new object[] { response }, null);}

	public void OnSyncHeadTransformResponse(SyncHeadTransform_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSyncHeadTransformResponse")) PortDllVm.PrefixByMethod("OnSyncHeadTransformResponse", this, new object[] { response });
		if (!MonoSingletonT<UnitManager>.Instance.unitsDict.IsNullOrEmpty() && !MonoSingletonT<UnitManager>.Instance.IsUnitLocal(response.UnitUID))
		{
			(MonoSingletonT<UnitManager>.Instance.unitsDict.GetValueOrDefault(response.UnitUID)?.GetComponent<SyncTransformComponet>())?.ApplyHeadTransformSync(response.Rotation, response.Sequence, 0.0, response.PoseEpoch, response.ServerTick);
		}
	
		if (PortDllVm.HasHookMethod("OnSyncHeadTransformResponse")) PortDllVm.PostfixByMethod("OnSyncHeadTransformResponse", this, new object[] { response }, null);}

	public void OnUnitStateMessageResponse(UnitStateMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUnitStateMessageResponse")) PortDllVm.PrefixByMethod("OnUnitStateMessageResponse", this, new object[] { response });
		if (MonoSingletonT<UnitManager>.Instance.IsUnitLocal(response.UnitUID) && !response.forceOnLocal)
		{
			return;
		}
		Unit valueOrDefault = MonoSingletonT<UnitManager>.Instance.unitsDict.GetValueOrDefault(response.UnitUID);
		if (valueOrDefault == null)
		{
			DebugUtil.LogE($"收到位置同步但找不到对应单位: UID={response.UnitUID}");
			return;
		}
		FsmComponent component = valueOrDefault.GetComponent<FsmComponent>();
		if (component != null)
		{
			bool num = response.forceOnLocal && valueOrDefault.CurState() == response.StateID && valueOrDefault.GetData<RoleData>().NetData.UnitCurState == response.StateID;
			bool flag = response.StateID == 103 && valueOrDefault.CurState() == 103;
			if (!num && !flag)
			{
				if (response.forceOnLocal)
				{
					component.ForceRestoreState(response.StateID, response.FSMChangeStateParam);
				}
				else
				{
					component.ChangeStateNet(response.StateID, response.FSMChangeStateParam);
				}
			}
		}
		valueOrDefault.GetData<RoleData>().NetData.UnitCurState = response.StateID;
	
		if (PortDllVm.HasHookMethod("OnUnitStateMessageResponse")) PortDllVm.PostfixByMethod("OnUnitStateMessageResponse", this, new object[] { response }, null);}

	public void OnCreateUnitMessageResponse(UnitBornMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnCreateUnitMessageResponse")) PortDllVm.PrefixByMethod("OnCreateUnitMessageResponse", this, new object[] { response });
		if (MonoSingletonT<UnitManager>.Instance.unitsDict.ContainsKey(response.unitUID))
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID).GetComponent<ModelComponent>()?.LoadModel(response.netData.FromPool);
			}
		}
		else
		{
			MonoSingletonT<UnitManager>.Instance.CreateUnitAuto(response.netData);
		}
	
		if (PortDllVm.HasHookMethod("OnCreateUnitMessageResponse")) PortDllVm.PostfixByMethod("OnCreateUnitMessageResponse", this, new object[] { response }, null);}

	private static void OnStudentNpcBorn(StudentNpcBorn_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnStudentNpcBorn")) PortDllVm.PrefixByMethod("OnStudentNpcBorn", null, new object[] { message });
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		if (message.UnitUID != 0L && !instance.ExitUnit(message.UnitUID) && !instance.WasUnitRecycled(message.UnitUID))
		{
			UnitDataNet netData = instance.CreateUnitNetData(2002, message.Position, message.Rotation, null, message.UnitUID, syncMsg: false);
			netData.BodyMeshIndex = message.BodyMeshIndex;
			instance.CreateUnitAuto(netData);
		}
	
		if (PortDllVm.HasHookMethod("OnStudentNpcBorn")) PortDllVm.PostfixByMethod("OnStudentNpcBorn", null, new object[] { message }, null);}

	private void OnClassroomDrawerItemBorn(ClassroomDrawerItemBorn_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnClassroomDrawerItemBorn")) PortDllVm.PrefixByMethod("OnClassroomDrawerItemBorn", this, new object[] { message });
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		if (message.drawerUID == 0L || message.unitUID == 0L || (message.slot > 3 && message.slot != byte.MaxValue) || instance.unitsDict.ContainsKey(message.unitUID) || instance.WasUnitRecycled(message.unitUID))
		{
			return;
		}
		cfg.Unit orDefault = Tables.TbUnit.GetOrDefault(message.itemID);
		if (orDefault == null || orDefault.Type != 6)
		{
			return;
		}
		MountingPointDataNet mountingPointDataNet = DrawerComponent.CreateClassroomItemMount(message);
		bool flag = TryResolveClassroomDrawerItemPose(message, out var position, out var rotation);
		UnitDataNet data = instance.CreateUnitNetData(message.itemID, position, rotation, null, message.unitUID, syncMsg: false);
		data.MountingPointNet = mountingPointDataNet;
		data.DrawerReturnMount = mountingPointDataNet;
		data.IgnoreSync = true;
		data.UseToiletFoodLogic = message.useToiletFoodLogic;
		Unit unit = instance.CreateCommonUnit(data, isLocal: false, loadModelImmediately: false);
		if (unit != null)
		{
			unit.resolveClassroomDrawerScaleOnBind = mountingPointDataNet.UseDrawerGrid;
			if (flag)
			{
				unit.GetComponent<ModelComponent>().LoadModel(data.FromPool).Forget();
			}
			else
			{
				LoadClassroomDrawerItemWhenReady(unit, message, mountingPointDataNet).Forget();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnClassroomDrawerItemBorn")) PortDllVm.PostfixByMethod("OnClassroomDrawerItemBorn", this, new object[] { message }, null);}

	private static bool TryResolveClassroomDrawerItemPose(ClassroomDrawerItemBorn_S2C message, out Vector3 position, out Vector3 rotation)
	{
		position = (rotation = Vector3.zero);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.drawerUID);
		if (unitByUID != null && unitByUID.isActived)
		{
			DrawerComponent component = unitByUID.GetComponent<DrawerComponent>();
			if (component != null)
			{
				return component.TryResolveClassroomItemPose(message, out position, out rotation);
			}
		}
		return false;
	}

	private static async UniTask LoadClassroomDrawerItemWhenReady(Unit unit, ClassroomDrawerItemBorn_S2C message, MountingPointDataNet initialMount)
	{
		NetworkConnectionToServer connection = NetworkClient.connection;
		SceneManager sceneManager = MonoSingletonT<SceneManager>.Instance;
		int sceneVersion = sceneManager.SceneChangeVersion;
		double deadline = Time.realtimeSinceStartupAsDouble + 20.0;
		while (connection != null && connection == NetworkClient.connection && NetworkClient.isConnected && sceneManager.SceneChangeVersion == sceneVersion && unit.isActived && !unit.IsDead && unit.UID == message.unitUID)
		{
			RoleData data = unit.GetData<RoleData>();
			bool flag = data.NetData.MountingPointNet.Matches(initialMount);
			bool flag2 = TryResolveClassroomDrawerItemPose(message, out var position, out var rotation);
			if (flag2 || !flag)
			{
				if (flag2)
				{
					data.NetData.BornPosition = position;
				}
				if (flag2 & flag)
				{
					data.NetData.Position = position;
					data.NetData.Rotation = rotation;
					unit.SetPosition(position);
					unit.SetRotation(rotation);
				}
				await unit.GetComponent<ModelComponent>().LoadModel(data.NetData.FromPool);
				break;
			}
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				UnityEngine.Debug.LogWarning($"[ClassroomDrawerSpawn] 抽屉挂点未就绪，drawer={message.drawerUID} unit={message.unitUID}");
				break;
			}
			await UniTask.NextFrame();
		}
	}

	public void OnUnitDestroyMessageResponse(UnitDestroyMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUnitDestroyMessageResponse")) PortDllVm.PrefixByMethod("OnUnitDestroyMessageResponse", this, new object[] { response });
		mPredictedChalkEffects.Remove(response.unitUID);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
		if (unitByUID == null)
		{
			return;
		}
		unitByUID.GetComponent<PliersComponent>()?.NotifyDestroyed();
		if (response.nextFrameBack)
		{
			unitByUID.BackNextFrame();
			return;
		}
		if (unitByUID.GetComponent<StudentItemComponent>() != null)
		{
			UnitManager instance = MonoSingletonT<UnitManager>.Instance;
			MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
			Unit unitByUID2 = instance.GetUnitByUID(mountingPointNet.MountingUID);
			StudentItemUseComponent studentItemUseComponent = unitByUID2?.GetComponent<StudentItemUseComponent>();
			if (studentItemUseComponent?.currentHoldUnit == unitByUID)
			{
				studentItemUseComponent.ClearHandItem(backItem: false, stopUseAction: false);
			}
			if (unitByUID2 != instance.localPlayer)
			{
				StudentItemUseComponent studentItemUseComponent2 = instance.localPlayer?.GetComponent<StudentItemUseComponent>();
				if (studentItemUseComponent2?.currentHoldUnit == unitByUID)
				{
					studentItemUseComponent2.ClearHandItem(backItem: false, stopUseAction: false);
				}
			}
		}
		unitByUID.Back();
	
		if (PortDllVm.HasHookMethod("OnUnitDestroyMessageResponse")) PortDllVm.PostfixByMethod("OnUnitDestroyMessageResponse", this, new object[] { response }, null);}

	private void OnUnitMountingPointChange(UnitMountingPointChange_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUnitMountingPointChange")) PortDllVm.PrefixByMethod("OnUnitMountingPointChange", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UnitUID);
		if (unitByUID == null || (response.RequesterUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID && unitByUID.IsStaleMountResponse(response.RequestID)))
		{
			return;
		}
		MountingPointDataNet mountingPointDataNet = response.MountingPointDataNet;
		if (unitByUID.UnitSubType == EUnitSubType.Broom && mountingPointDataNet.HaveValue && mountingPointDataNet.MountingPoint == EUnitPartType.StudentSnake && BroomComponent.IsBlockedDuringBreak(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointDataNet.MountingUID)))
		{
			return;
		}
		SyncTransformComponet component = unitByUID.GetComponent<SyncTransformComponet>();
		MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		int num;
		if (localPlayer != null && response.RequesterUID == localPlayer.UID && mountingPointNet.MountingUID == localPlayer.UID)
		{
			EUnitPartType mountingPoint = mountingPointNet.MountingPoint;
			if ((mountingPoint == EUnitPartType.HandPosition || mountingPoint == EUnitPartType.StudentSnake) && BackpackComponent.UsesQuickSlots(localPlayer))
			{
				num = ((BackpackComponent.FindWorn(localPlayer) != null) ? 1 : 0);
				goto IL_00e3;
			}
		}
		num = 0;
		goto IL_00e3;
		IL_00e3:
		bool flag = (byte)num != 0;
		bool reconcileHeldItem = (unitByUID.ID == 6124 || (component != null && component.HasLeftoversDrop) || (mountingPointDataNet.MountingUID == 0L && mountingPointDataNet.UseLocalPose && localPlayer?.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == unitByUID) || mountingPointDataNet.MountingPoint == EUnitPartType.BackpackContents || mountingPointNet.MountingPoint == EUnitPartType.BackpackContents || mountingPointDataNet.BackpackOrder != 0 || mountingPointNet.BackpackOrder != 0) | flag;
		if (response.RequesterUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID)
		{
			component?.CancelLeftoversDropPrediction(response.RequestID);
		}
		if (mountingPointDataNet.MountingUID != 0L)
		{
			component?.EndLeftoversDrop();
		}
		unitByUID.GetData<RoleData>().NetData.DrawerReturnMount = response.DrawerReturnMount;
		if (response.LocalPlayerUID != MonoSingletonT<UnitManager>.Instance.localPlayerUID || !unitByUID.GetData<RoleData>().NetData.MountingPointNet.Matches(mountingPointDataNet))
		{
			unitByUID.SetMountingPoint(mountingPointDataNet, sendMsg: false);
		}
		localPlayer?.GetComponent<StudentItemUseComponent>()?.ReconcileItemMount(unitByUID, mountingPointDataNet, reconcileHeldItem);
		if (PortDllVm.HasHookMethod("OnUnitMountingPointChange")) PortDllVm.PostfixByMethod("OnUnitMountingPointChange", this, new object[] { response }, null);
	}

	internal async UniTask<List<MarkedUnitSpawn>> RequestMarkedUnits(CancellationToken cancellationToken)
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (mMarkedUnitCompletion != null)
		{
			throw new InvalidOperationException("已有场景标记单位清单正在接收。");
		}
		UniTaskCompletionSource<List<MarkedUnitSpawn>> uniTaskCompletionSource = (mMarkedUnitCompletion = new UniTaskCompletionSource<List<MarkedUnitSpawn>>());
		mMarkedUnitChunks = new List<MarkedUnitSpawn>();
		try
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(new UnitCreateByMarkSyncMessageRequest_C2S
			{
				RequestId = ++mMarkedUnitRequestId
			});
			return await uniTaskCompletionSource.Task.AttachExternalCancellation(cancellationToken);
		}
		finally
		{
			mMarkedUnitCompletion = null;
			mMarkedUnitChunks = null;
		}
	}

	private void OnUnitCreateByMarkSyncMessageResponse(UnitCreateByMarkSyncMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUnitCreateByMarkSyncMessageResponse")) PortDllVm.PrefixByMethod("OnUnitCreateByMarkSyncMessageResponse", this, new object[] { response });
		if (mMarkedUnitCompletion == null || response.RequestId != mMarkedUnitRequestId)
		{
			return;
		}
		if (response.Entries == null)
		{
			mMarkedUnitCompletion.TrySetException(new InvalidOperationException("房主未能发送场景标记单位清单。"));
			return;
		}
		if (response.Offset != mMarkedUnitChunks.Count)
		{
			mMarkedUnitCompletion.TrySetException(new InvalidOperationException($"场景标记单位清单批次不连续，预期偏移 {mMarkedUnitChunks.Count}，收到 {response.Offset}。"));
			return;
		}
		mMarkedUnitChunks.AddRange(response.Entries);
		if (response.IsLast)
		{
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[MarkedUnitSpawn] Received request={response.RequestId} entries={mMarkedUnitChunks.Count}");
			}
			mMarkedUnitCompletion.TrySetResult(mMarkedUnitChunks);
		}
	
		if (PortDllVm.HasHookMethod("OnUnitCreateByMarkSyncMessageResponse")) PortDllVm.PostfixByMethod("OnUnitCreateByMarkSyncMessageResponse", this, new object[] { response }, null);}

	private void OnDrawerAddItemResponse(DrawerAddItemResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnDrawerAddItemResponse")) PortDllVm.PrefixByMethod("OnDrawerAddItemResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.drawerUID)?.GetComponent<DrawerComponent>()?.ApplyAddItemResult(response);
	
		if (PortDllVm.HasHookMethod("OnDrawerAddItemResponse")) PortDllVm.PostfixByMethod("OnDrawerAddItemResponse", this, new object[] { response }, null);}

	public void OnDrawerStateMessageResponse(DrawerStateMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnDrawerStateMessageResponse")) PortDllVm.PrefixByMethod("OnDrawerStateMessageResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
		if (unitByUID == null)
		{
			if (response.rejectedRequestID == 0L)
			{
				MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler()?.CacheUnboundDrawerState(response);
			}
			return;
		}
		DrawerComponent component = unitByUID.GetComponent<DrawerComponent>();
		if (component != null && (response.rejectedRequestID == 0L || response.rejectedRequestID == component.LastStateRequest))
		{
			component.OnResponseDrawerState(response.openState, 0uL);
		}
	
		if (PortDllVm.HasHookMethod("OnDrawerStateMessageResponse")) PortDllVm.PostfixByMethod("OnDrawerStateMessageResponse", this, new object[] { response }, null);}

	public void OnChairSittedMessageResponse(ChairSittedMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnChairSittedMessageResponse")) PortDllVm.PrefixByMethod("OnChairSittedMessageResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.chairUID);
		if (unitByUID == null)
		{
			return;
		}
		ChairComponent component = unitByUID.GetComponent<ChairComponent>();
		if (component == null)
		{
			return;
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.playerUID);
		if (!response.isSit || (unitByUID2 != null && !(component.sitPosTrans == null)))
		{
			if (response.isSit && unitByUID2 != null)
			{
				component.OnResponseSitChair(unitByUID2);
			}
			else
			{
				component.OnResponseUnitStand();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnChairSittedMessageResponse")) PortDllVm.PostfixByMethod("OnChairSittedMessageResponse", this, new object[] { response }, null);}

	public void OnBookStateChangeMessageResponse(BookStateChangeMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnBookStateChangeMessageResponse")) PortDllVm.PrefixByMethod("OnBookStateChangeMessageResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.bookUID);
		if (unitByUID == null)
		{
			return;
		}
		BookComponent component = unitByUID.GetComponent<BookComponent>();
		if (component != null)
		{
			if (response.turnPage)
			{
				component.ApplyTurnPage(response);
			}
			else if (!component.IsStaleStateResponse(response.requesterUID, response.requestID))
			{
				component.ApplyPage(response.subject, response.page, animate: false);
				component.OnResponseChangeState(response.State, response.chairUID, response.holderUID, response.mount);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBookStateChangeMessageResponse")) PortDllVm.PostfixByMethod("OnBookStateChangeMessageResponse", this, new object[] { response }, null);}

	private void OnFoodOpened(FoodOpened_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnFoodOpened")) PortDllVm.PrefixByMethod("OnFoodOpened", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.itemUID)?.GetComponent<FoodComponent>()?.ApplyOpened();
	
		if (PortDllVm.HasHookMethod("OnFoodOpened")) PortDllVm.PostfixByMethod("OnFoodOpened", this, new object[] { response }, null);}

	public void OnUseItemMessageResponse(UseItemMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUseItemMessageResponse")) PortDllVm.PrefixByMethod("OnUseItemMessageResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.itemUID)?.GetComponent<StudentItemComponent>()?.OnResponseUseItem(response.foodBitesTaken);
	
		if (PortDllVm.HasHookMethod("OnUseItemMessageResponse")) PortDllVm.PostfixByMethod("OnUseItemMessageResponse", this, new object[] { response }, null);}

	public void OnUnitTeleportPositionMessageResponse(UnitTeleportPositionMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUnitTeleportPositionMessageResponse")) PortDllVm.PrefixByMethod("OnUnitTeleportPositionMessageResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
		if (DebugUtil.IsLogEnabled)
		{
			UnitStateStudentPunished.TraceBinding(unitByUID, $"teleport-response floor={response.floor} position={response.position}", includeStack: true);
		}
		if (unitByUID == null)
		{
			return;
		}
		ClassroomConfig obj = ((unitByUID.isLocalPlayer && response.floor > 0) ? ClassroomConfig.Active : null);
		obj?.PrepareFloorForTransfer(response.floor);
		if (unitByUID.isLocalPlayer)
		{
			unitByUID.GetComponent<FsmComponent>()?.ForceExitState();
			unitByUID.GetComponent<InputComponent>()?.ForceStopMove();
		}
		unitByUID.GetComponent<ProjectileComponent>()?.ClearTrailForTeleport();
		if (response.floor > 0)
		{
			unitByUID.RecordElevatorArrival(response.floor);
		}
		unitByUID.GetComponent<SyncTransformComponet>()?.ApplyTransformImmediately(response.position, response.rotation);
		if (unitByUID.isLocalPlayer && response.floor > 0)
		{
			MonoSingletonT<ClassroomManager>.Instance.currentFloor = response.floor;
		}
		unitByUID.SetPosition(response.position);
		unitByUID.SetRotation(response.rotation);
		Rigidbody rigidbody = unitByUID.GetComponent<ForceComponent>()?.rigidBody;
		if (rigidbody != null)
		{
			if (!rigidbody.isKinematic)
			{
				rigidbody.velocity = Vector3.zero;
				rigidbody.angularVelocity = Vector3.zero;
			}
			rigidbody.position = response.position;
			rigidbody.rotation = Quaternion.Euler(response.rotation);
		}
		obj?.CompleteFloorTransfer(response.floor);
		if (unitByUID.isLocalPlayer)
		{
			unitByUID.GetComponent<SyncTransformComponet>()?.ForceSendTransformSync();
		}
	
		if (PortDllVm.HasHookMethod("OnUnitTeleportPositionMessageResponse")) PortDllVm.PostfixByMethod("OnUnitTeleportPositionMessageResponse", this, new object[] { response }, null);}

	private void OnSurveillanceCameraState(SurveillanceCameraState_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSurveillanceCameraState")) PortDllVm.PrefixByMethod("OnSurveillanceCameraState", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance?.GetUnitByUID(response.unitUID)?.GetComponent<SurveillanceCameraComponent>()?.ApplyNetworkState(response);
	
		if (PortDllVm.HasHookMethod("OnSurveillanceCameraState")) PortDllVm.PostfixByMethod("OnSurveillanceCameraState", this, new object[] { response }, null);}

	public void OnBubbleGumScaleResponse(BubbleGumScaleResponse_C2S response)
	{
		if (PortDllVm.HasHookMethod("OnBubbleGumScaleResponse")) PortDllVm.PrefixByMethod("OnBubbleGumScaleResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<BubbleGumComponent>()?.ResponseScaleChanged(response.curScale);
	
		if (PortDllVm.HasHookMethod("OnBubbleGumScaleResponse")) PortDllVm.PostfixByMethod("OnBubbleGumScaleResponse", this, new object[] { response }, null);}

	public void OnBubbleInMouseResponse(BubbleInMouseResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnBubbleInMouseResponse")) PortDllVm.PrefixByMethod("OnBubbleInMouseResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<BubbleGumComponent>()?.OnResponseInMouse();
	
		if (PortDllVm.HasHookMethod("OnBubbleInMouseResponse")) PortDllVm.PostfixByMethod("OnBubbleInMouseResponse", this, new object[] { response }, null);}

	public void OnSpawnFxSyncResponse(SpawnFxSyncResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSpawnFxSyncResponse")) PortDllVm.PrefixByMethod("OnSpawnFxSyncResponse", this, new object[] { response });
		if (MonoSingletonT<UnitManager>.Instance.localPlayerUID != response.CreaterUID)
		{
			SingletonT<FxManager>.Instance.SpawnFx(response.EffectId, response.BornPosition, response.BornRotation, response.CreaterUID);
		}
	
		if (PortDllVm.HasHookMethod("OnSpawnFxSyncResponse")) PortDllVm.PostfixByMethod("OnSpawnFxSyncResponse", this, new object[] { response }, null);}

	private void OnRecycleFxSyncResponse(RecycleFxSyncResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnRecycleFxSyncResponse")) PortDllVm.PrefixByMethod("OnRecycleFxSyncResponse", this, new object[] { response });
		SingletonT<FxManager>.Instance.RecycleFx(response.CfgID, response.OwerUID);
	
		if (PortDllVm.HasHookMethod("OnRecycleFxSyncResponse")) PortDllVm.PostfixByMethod("OnRecycleFxSyncResponse", this, new object[] { response }, null);}

	public void OnSpawnFxEffectResponse(SpawnFxEffectResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSpawnFxEffectResponse")) PortDllVm.PrefixByMethod("OnSpawnFxEffectResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.FromUID);
		if (unitByUID == null || (response.EffectId == 100005 && unitByUID.isLocalPlayer))
		{
			return;
		}
		Transform partRoot = unitByUID.GetPartRoot(response.PartType);
		if (response.EffectId != 100007 || response.PartType != EUnitPartType.StudentEatEffect || !(partRoot == null))
		{
			EffectComponent component = unitByUID.GetComponent<EffectComponent>();
			if (component != null)
			{
				int effectId = response.EffectId;
				float power = response.Power;
				Vector3 offset = response.Offset;
				float duration = response.duration;
				FlashFaceTiming flashTiming = response.flashTiming;
				component.AddEffect(effectId, power, offset, partRoot, duration, loopStart: false, null, null, flashTiming);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnSpawnFxEffectResponse")) PortDllVm.PostfixByMethod("OnSpawnFxEffectResponse", this, new object[] { response }, null);}

	public void OnRecycleFxEffectResponse(RecycleFxEffectResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnRecycleFxEffectResponse")) PortDllVm.PrefixByMethod("OnRecycleFxEffectResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.FromUID)?.GetComponent<EffectComponent>()?.RemoveEffect(response.EffectId);
	
		if (PortDllVm.HasHookMethod("OnRecycleFxEffectResponse")) PortDllVm.PostfixByMethod("OnRecycleFxEffectResponse", this, new object[] { response }, null);}

	public void OnSmokeActiveResponse(SmokeActiveResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnSmokeActiveResponse")) PortDllVm.PrefixByMethod("OnSmokeActiveResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<SmokeComponent>()?.OnResponseThrowSmoke();
	
		if (PortDllVm.HasHookMethod("OnSmokeActiveResponse")) PortDllVm.PostfixByMethod("OnSmokeActiveResponse", this, new object[] { response }, null);}

	public void OnTeacherBookReadingResponse(TeacherBookReadingResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnTeacherBookReadingResponse")) PortDllVm.PrefixByMethod("OnTeacherBookReadingResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<TeachingPlanComponent>()?.OnResponseChangeHoldState(response.isReading);
	
		if (PortDllVm.HasHookMethod("OnTeacherBookReadingResponse")) PortDllVm.PostfixByMethod("OnTeacherBookReadingResponse", this, new object[] { response }, null);}

	private void OnBananaPeeled(BananaPeeled_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnBananaPeeled")) PortDllVm.PrefixByMethod("OnBananaPeeled", this, new object[] { message });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.itemUID)?.GetComponent<ThrowablePeelFoodComponent>()?.ApplyPeel();
	
		if (PortDllVm.HasHookMethod("OnBananaPeeled")) PortDllVm.PostfixByMethod("OnBananaPeeled", this, new object[] { message }, null);}

	public void OnStudentGetStunResponse(StudentGetStunResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnStudentGetStunResponse")) PortDllVm.PrefixByMethod("OnStudentGetStunResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<StudentStunComponent>()?.OnResponseStunState(response.isStun, response.stunType, response.horizontalSlashStunReduction);
	
		if (PortDllVm.HasHookMethod("OnStudentGetStunResponse")) PortDllVm.PostfixByMethod("OnStudentGetStunResponse", this, new object[] { response }, null);}

	public void OnUnitAddForceMessageResponse(UnitAddForceMessageResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnUnitAddForceMessageResponse")) PortDllVm.PrefixByMethod("OnUnitAddForceMessageResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
		if (unitByUID != null)
		{
			SyncTransformComponet component = unitByUID.GetComponent<SyncTransformComponet>();
			if (response.isThrow)
			{
				unitByUID.GetComponent<StudentItemComponent>()?.ApplyThrown();
				unitByUID.GetComponent<ForceComponent>()?.IgnoreThrowerCollisions(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.throwerUID));
				unitByUID.GetComponent<ThrowablePeelFoodComponent>()?.ApplyThrown();
				component?.BeginFastThrow(response.startPos, response.force, response.forceMode, response.flightId);
			}
			if ((component == null || !component.ConfirmThrow(response.predictionId, response.serverTick)) && unitByUID.isLocal)
			{
				unitByUID.GetComponent<ForceComponent>()?.AddForce(response.force, response.forceMode);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUnitAddForceMessageResponse")) PortDllVm.PostfixByMethod("OnUnitAddForceMessageResponse", this, new object[] { response }, null);}

	private void OnPhoneLightStateResponse(PhoneLightStateResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnPhoneLightStateResponse")) PortDllVm.PrefixByMethod("OnPhoneLightStateResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.UnitUID)?.GetComponent<PhoneComponent>()?.ApplyLightState(response);
	
		if (PortDllVm.HasHookMethod("OnPhoneLightStateResponse")) PortDllVm.PostfixByMethod("OnPhoneLightStateResponse", this, new object[] { response }, null);}

	private static void OnConveyorItemBorn(ConveyorItemBorn_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnConveyorItemBorn")) PortDllVm.PrefixByMethod("OnConveyorItemBorn", null, new object[] { message });
		if (NetworkServer.active || !MonoSingletonT<UnitManager>.IsSingletonActive() || message.beltUID == 0L || message.unitUID == 0L || message.pathDistance < 0f || float.IsNaN(message.pathDistance) || float.IsInfinity(message.pathDistance))
		{
			return;
		}
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		if (instance.GetUnitByUID(message.unitUID) != null || instance.WasUnitRecycled(message.unitUID))
		{
			return;
		}
		TbUnit tbUnit = Tables.TbUnit;
		if (tbUnit != null && tbUnit.GetOrDefault(message.itemID)?.Type == 6)
		{
			bool flag = TryResolveConveyorSpawnPose(message, out var position, out var rotation);
			UnitDataNet data = instance.CreateUnitNetData(message.itemID, position, rotation, null, message.unitUID, syncMsg: false);
			ConveyorBeltComponent.ApplyItemSpawnDefaults(ref data, message.beltUID);
			data.UseToiletFoodLogic = message.useToiletFoodLogic;
			Unit unit = instance.CreateCommonUnit(data, isLocal: false, flag);
			if (unit != null && !flag)
			{
				LoadConveyorItemWhenReady(unit, message, data.MountingPointNet).Forget();
			}
		}
	
		if (PortDllVm.HasHookMethod("OnConveyorItemBorn")) PortDllVm.PostfixByMethod("OnConveyorItemBorn", null, new object[] { message }, null);}

	private static bool TryResolveConveyorSpawnPose(ConveyorItemBorn_S2C message, out Vector3 position, out Vector3 rotation)
	{
		position = (rotation = Vector3.zero);
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.beltUID);
		if (unitByUID != null && unitByUID.isActived)
		{
			ConveyorBeltComponent component = unitByUID.GetComponent<ConveyorBeltComponent>();
			if (component != null)
			{
				return component.TryResolveItemSpawnPose(message.pathDistance, out position, out rotation);
			}
		}
		return false;
	}

	private static async UniTask LoadConveyorItemWhenReady(Unit unit, ConveyorItemBorn_S2C message, MountingPointDataNet initialMount)
	{
		NetworkConnectionToServer connection = NetworkClient.connection;
		SceneManager sceneManager = MonoSingletonT<SceneManager>.Instance;
		int sceneVersion = sceneManager.SceneChangeVersion;
		double deadline = Time.realtimeSinceStartupAsDouble + 20.0;
		while (connection != null && connection == NetworkClient.connection && NetworkClient.isConnected && sceneManager.SceneChangeVersion == sceneVersion && unit.isActived && !unit.IsDead && unit.UID == message.unitUID)
		{
			if (TryResolveConveyorSpawnPose(message, out var position, out var rotation))
			{
				RoleData data = unit.GetData<RoleData>();
				data.NetData.BornPosition = position;
				MountingPointDataNet mountingPointNet = data.NetData.MountingPointNet;
				if (mountingPointNet.Matches(initialMount) || mountingPointNet.MountingUID != 0L)
				{
					data.NetData.Position = position;
					data.NetData.Rotation = rotation;
					unit.SetPosition(position);
					unit.SetRotation(rotation);
				}
				await unit.GetComponent<ModelComponent>().LoadModel(data.NetData.FromPool);
				break;
			}
			if (Time.realtimeSinceStartupAsDouble >= deadline)
			{
				UnityEngine.Debug.LogWarning($"[ConveyorItemSpawn] 传送带路径未就绪，belt={message.beltUID} unit={message.unitUID}");
				break;
			}
			await UniTask.NextFrame();
		}
	}

	private static void OnConveyorBeltState(ConveyorBeltState_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnConveyorBeltState")) PortDllVm.PrefixByMethod("OnConveyorBeltState", null, new object[] { message });
		if (!NetworkServer.active && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.phase.beltUID)?.GetComponent<ConveyorBeltComponent>()?.ApplyNetworkState(message);
		}
	
		if (PortDllVm.HasHookMethod("OnConveyorBeltState")) PortDllVm.PostfixByMethod("OnConveyorBeltState", null, new object[] { message }, null);}

	private static void OnConveyorBeltPhase(ConveyorBeltPhase_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnConveyorBeltPhase")) PortDllVm.PrefixByMethod("OnConveyorBeltPhase", null, new object[] { message });
		if (!NetworkServer.active && MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.beltUID)?.GetComponent<ConveyorBeltComponent>()?.ApplyNetworkPhase(message);
		}
	
		if (PortDllVm.HasHookMethod("OnConveyorBeltPhase")) PortDllVm.PostfixByMethod("OnConveyorBeltPhase", null, new object[] { message }, null);}

	public void OnConveyorReturn(NetworkConnectionToClient connection, ConveyorReturn_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnConveyorReturn")) PortDllVm.PrefixByMethod("OnConveyorReturn", this, new object[] { connection, request });
		if (!NetRuntime.IsAuthority || (!IsFromLocalHost(connection) && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) != request.playerUID) || request.requestID == 0L)
		{
			return;
		}
		conveyorRequestWatermarks.TryGetValue(request.playerUID, out var value);
		if (request.requestID > value)
		{
			conveyorRequestWatermarks[request.playerUID] = request.requestID;
		}
		if (request.queryOnly || request.requestID <= value)
		{
			SendConveyorSnapshot(connection, request);
			return;
		}
		ConveyorReturn_S2C conveyorReturn_S2C = new ConveyorReturn_S2C
		{
			requestID = request.requestID,
			playerUID = request.playerUID,
			itemUID = request.itemUID
		};
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.playerUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.takeOutUID);
		int num;
		if (request.takeOutUID != 0L)
		{
			if (unitByUID3 != null && unitByUID3 != unitByUID2 && unitByUID3.isActived && !unitByUID3.IsDead && unitByUID3.transform != null)
			{
				RoleData data = unitByUID3.GetData<RoleData>();
				if (data != null && data.NetData.IsInteraction && unitByUID3.GetComponent<StudentItemComponent>() != null)
				{
					BookComponent component = unitByUID3.GetComponent<BookComponent>();
					if (component == null || component.CanBeHeldBy(unitByUID))
					{
						Item orDefault = Tables.TbItem.GetOrDefault(unitByUID3.ID);
						if (orDefault != null && orDefault.MountPos == 1)
						{
							num = (SeatInteractionUtility.CanInteract(unitByUID, unitByUID3) ? 1 : 0);
							goto IL_0184;
						}
					}
				}
			}
			num = 0;
		}
		else
		{
			num = 1;
		}
		goto IL_0184;
		IL_0184:
		ulong valueOrDefault = (unitByUID2?.GetData<RoleData>()?.NetData.SourceConveyorUID).GetValueOrDefault();
		ConveyorBeltComponent conveyorBeltComponent = ((valueOrDefault == 0L) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(valueOrDefault)?.GetComponent<ConveyorBeltComponent>());
		if (num != 0 && unitByUID != null && unitByUID.isPlayer && unitByUID.IsStudent && !unitByUID.IsStun && !unitByUID.IsBeControlled() && conveyorBeltComponent != null)
		{
			conveyorReturn_S2C.success = conveyorBeltComponent.TryReturnItem(unitByUID, unitByUID2, out conveyorReturn_S2C.mount, unitByUID3);
		}
		if (conveyorReturn_S2C.success)
		{
			conveyorReturn_S2C.takeOutUID = request.takeOutUID;
			if (unitByUID3 != null)
			{
				EUnitSubType unitSubType = unitByUID3.UnitSubType;
				if (unitSubType != EUnitSubType.Book && unitSubType != EUnitSubType.Pen)
				{
					unitByUID3.SetMountingPoint(new MountingPointDataNet
					{
						HaveValue = true,
						MountingUID = unitByUID.UID,
						MountingPoint = EUnitPartType.HandPosition,
						IsKinematic = true,
						IsInteraction = false,
						resetLocalScale = true,
						LayerName = "IngorePhysics",
						isSync = false
					});
					unitByUID3.GetComponent<StudentItemComponent>().holder = unitByUID;
				}
			}
			ApplyConveyorReturn(conveyorReturn_S2C);
			if (NetRuntime.IsConnected)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(conveyorReturn_S2C);
			}
		}
		else if (IsFromLocalHost(connection))
		{
			ApplyConveyorReturn(conveyorReturn_S2C);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToClient(connection, conveyorReturn_S2C);
		}
	
		if (PortDllVm.HasHookMethod("OnConveyorReturn")) PortDllVm.PostfixByMethod("OnConveyorReturn", this, new object[] { connection, request }, null);}

	private static void ApplyConveyorReturn(ConveyorReturn_S2C result)
	{
		if (PortDllVm.HasHookMethod("ApplyConveyorReturn")) PortDllVm.PrefixByMethod("ApplyConveyorReturn", null, new object[] { result });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.playerUID);
		StudentItemUseComponent studentItemUseComponent = unitByUID?.GetComponent<StudentItemUseComponent>();
		if (unitByUID != null && unitByUID.isLocalPlayer && (studentItemUseComponent == null || !studentItemUseComponent.AcceptConveyorResponse(result)))
		{
			return;
		}
		if (result.isSnapshot)
		{
			ApplyConveyorSnapshot(result, unitByUID, studentItemUseComponent);
			return;
		}
		studentItemUseComponent?.CompleteConveyorReturn(result.itemUID, result.success);
		if (!result.success)
		{
			return;
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.itemUID);
		if (unitByUID2 == null || !unitByUID2.isActived)
		{
			return;
		}
		StudentItemComponent component = unitByUID2.GetComponent<StudentItemComponent>();
		if (component != null)
		{
			component.holder = null;
		}
		unitByUID2.SetMountingPoint(result.mount, sendMsg: false);
		SyncTransformComponet component2 = unitByUID2.GetComponent<SyncTransformComponet>();
		component2?.SetBlockSyncEnt(isStop: false);
		if (result.mount.MountingUID == 0L)
		{
			component2?.ApplyTransformImmediately(result.mount.LocalPosition, result.mount.LocalRotation);
			unitByUID2.SetPosition(result.mount.LocalPosition);
			unitByUID2.SetRotation(result.mount.LocalRotation);
			component2?.ForceSendTransformSync();
		}
		Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.takeOutUID);
		if (unitByUID3 == null || !unitByUID3.isActived || unitByUID3.IsDead || unitByUID == null || !unitByUID.isLocalPlayer)
		{
			return;
		}
		BookComponent component3 = unitByUID3.GetComponent<BookComponent>();
		if (component3 == null || component3.CanBeHeldBy(unitByUID))
		{
			unitByUID.GetComponent<StudentItemUseComponent>()?.HoldItem(unitByUID3);
			if (unitByUID.GetComponent<StudentItemUseComponent>()?.currentHoldUnit == unitByUID3)
			{
				unitByUID3.GetComponent<StudentItemComponent>().holder = unitByUID;
				unitByUID3.GetComponent<IStudentItemComponent>()?.OnItemBeHeld(unitByUID);
			}
		}
	
		if (PortDllVm.HasHookMethod("ApplyConveyorReturn")) PortDllVm.PostfixByMethod("ApplyConveyorReturn", null, new object[] { result }, null);}

	private void SendConveyorSnapshot(NetworkConnectionToClient connection, ConveyorReturn_C2S request)
	{
		if (PortDllVm.HasHookMethod("SendConveyorSnapshot")) PortDllVm.PrefixByMethod("SendConveyorSnapshot", this, new object[] { connection, request });
		ConveyorReturn_S2C conveyorReturn_S2C = new ConveyorReturn_S2C
		{
			requestID = request.requestID,
			isSnapshot = true,
			playerUID = request.playerUID,
			itemUID = request.itemUID
		};
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		conveyorReturn_S2C.itemExists = unitByUID != null && unitByUID.isActived && !unitByUID.IsDead;
		if (conveyorReturn_S2C.itemExists)
		{
			conveyorReturn_S2C.mount = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
			if (conveyorReturn_S2C.mount.MountingUID == 0L && unitByUID.transform != null)
			{
				conveyorReturn_S2C.mount.UseLocalPose = true;
				conveyorReturn_S2C.mount.LocalPosition = unitByUID.Position;
				conveyorReturn_S2C.mount.LocalRotation = unitByUID.transform.eulerAngles;
				conveyorReturn_S2C.mount.LocalScale = unitByUID.transform.localScale;
			}
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.takeOutUID);
		MountingPointDataNet valueOrDefault = (unitByUID2?.GetData<RoleData>()?.NetData.MountingPointNet).GetValueOrDefault();
		if (unitByUID2 != null && unitByUID2.isActived && !unitByUID2.IsDead && valueOrDefault.HaveValue && valueOrDefault.MountingUID == request.playerUID && valueOrDefault.MountingPoint != EUnitPartType.Mouth)
		{
			conveyorReturn_S2C.takeOutUID = unitByUID2.UID;
			conveyorReturn_S2C.heldMount = valueOrDefault;
		}
		if (IsFromLocalHost(connection))
		{
			ApplyConveyorReturn(conveyorReturn_S2C);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToClient(connection, conveyorReturn_S2C);
		}
	
		if (PortDllVm.HasHookMethod("SendConveyorSnapshot")) PortDllVm.PostfixByMethod("SendConveyorSnapshot", this, new object[] { connection, request }, null);}

	private static void ApplyConveyorSnapshot(ConveyorReturn_S2C result, Unit player, StudentItemUseComponent itemUse)
	{
		if (PortDllVm.HasHookMethod("ApplyConveyorSnapshot")) PortDllVm.PrefixByMethod("ApplyConveyorSnapshot", null, new object[] { result, player, itemUse });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.itemUID);
		bool flag = result.itemExists && result.mount.HaveValue && result.mount.MountingUID == result.playerUID && result.mount.MountingPoint != EUnitPartType.Mouth;
		if (result.itemExists && unitByUID != null && unitByUID.isActived)
		{
			unitByUID.SetMountingPoint(result.mount, sendMsg: false);
			StudentItemComponent component = unitByUID.GetComponent<StudentItemComponent>();
			if (component != null)
			{
				component.holder = (flag ? player : null);
			}
			if (result.mount.MountingUID == 0L)
			{
				SyncTransformComponet component2 = unitByUID.GetComponent<SyncTransformComponet>();
				component2?.SetBlockSyncEnt(isStop: false);
				component2?.ApplyTransformImmediately(result.mount.LocalPosition, result.mount.LocalRotation);
			}
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.takeOutUID);
		if (unitByUID2 != null && unitByUID2.isActived)
		{
			unitByUID2.SetMountingPoint(result.heldMount, sendMsg: false);
			StudentItemComponent component3 = unitByUID2.GetComponent<StudentItemComponent>();
			if (component3 != null)
			{
				component3.holder = player;
			}
		}
		itemUse?.ReconcileConveyorReturn(result.itemUID, flag ? unitByUID : unitByUID2);
	
		if (PortDllVm.HasHookMethod("ApplyConveyorSnapshot")) PortDllVm.PostfixByMethod("ApplyConveyorSnapshot", null, new object[] { result, player, itemUse }, null);}

	internal static void QueueDoodleQuery(ulong uid, bool retry)
	{
		if (PortDllVm.HasHookMethod("QueueDoodleQuery")) PortDllVm.PrefixByMethod("QueueDoodleQuery", null, new object[] { uid, retry });
		NetworkConnectionToServer connection = NetworkClient.connection;
		if (connection == null)
		{
			return;
		}
		if (connection != doodleQueryConnection)
		{
			ResetDoodleQueries();
			doodleQueryConnection = connection;
		}
		if (retry && !supportsDoodleBatches)
		{
			connection.Send(new DoodleQuery
			{
				boardUID = uid
			});
			return;
		}
		if (pendingDoodleQueries == null)
		{
			pendingDoodleQueries = new List<ulong>(32);
			FlushDoodleQueries(pendingDoodleQueries, connection).Forget();
		}
		pendingDoodleQueries.Add(uid);
	
		if (PortDllVm.HasHookMethod("QueueDoodleQuery")) PortDllVm.PostfixByMethod("QueueDoodleQuery", null, new object[] { uid, retry }, null);}

	private static void ResetDoodleQueries()
	{
		if (PortDllVm.HasHookMethod("ResetDoodleQueries")) PortDllVm.PrefixByMethod("ResetDoodleQueries", null, null);
		pendingDoodleQueries = null;
		doodleQueryConnection = null;
		supportsDoodleBatches = false;
	
		if (PortDllVm.HasHookMethod("ResetDoodleQueries")) PortDllVm.PostfixByMethod("ResetDoodleQueries", null, null, null);}

	private static async UniTask FlushDoodleQueries(List<ulong> queries, NetworkConnectionToServer connection)
	{
		await UniTask.Yield(PlayerLoopTiming.LastPostLateUpdate);
		if (queries != pendingDoodleQueries)
		{
			return;
		}
		pendingDoodleQueries = null;
		if (connection != NetworkClient.connection || !NetworkClient.isConnected || !connection.isAuthenticated)
		{
			return;
		}
		queries.RemoveAll((ulong uid) =>
		{
			DoodleBoardComponent doodleBoard = GetDoodleBoard(uid);
			return doodleBoard == null || !doodleBoard.NeedsInitialState;
		});
		for (int num = 0; num < queries.Count; num += 32)
		{
			int num2 = Math.Min(32, queries.Count - num) - 1;
			DoodleQuery message = new DoodleQuery
			{
				boardUID = queries[num]
			};
			if (num2 > 0)
			{
				message.otherBoards = new ulong[num2];
				queries.CopyTo(num + 1, message.otherBoards, 0, num2);
			}
			connection.Send(message);
		}
	}

	private static DoodleBoardComponent GetDoodleBoard(ulong uid)
	{
		if (PortDllVm.HasHookMethod("GetDoodleBoard")) PortDllVm.PrefixByMethod("GetDoodleBoard", null, new object[] { uid });
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uid)?.GetComponent<DoodleBoardComponent>();
	}

	private static void OnDoodleSeatClosing(DoodleCloseSeat seat)
	{
		if (PortDllVm.HasHookMethod("OnDoodleSeatClosing")) PortDllVm.PrefixByMethod("OnDoodleSeatClosing", null, new object[] { seat });
		GetDoodleBoard(seat.boardUID)?.FlushClosingSeat(seat);
		NetworkClient.Send(seat);
	
		if (PortDllVm.HasHookMethod("OnDoodleSeatClosing")) PortDllVm.PostfixByMethod("OnDoodleSeatClosing", null, new object[] { seat }, null);}

	private static void OnDoodleSeatClosed(NetworkConnectionToClient connection, DoodleCloseSeat seat)
	{
		if (PortDllVm.HasHookMethod("OnDoodleSeatClosed")) PortDllVm.PrefixByMethod("OnDoodleSeatClosed", null, new object[] { connection, seat });
		if (seat.studentUID != 0L && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) == seat.studentUID)
		{
			GetDoodleBoard(seat.boardUID)?.ConfirmClosedSeat(seat);
		}
	
		if (PortDllVm.HasHookMethod("OnDoodleSeatClosed")) PortDllVm.PostfixByMethod("OnDoodleSeatClosed", null, new object[] { connection, seat }, null);}

	internal void OnDoodleRequest(NetworkConnectionToClient connection, DoodleRequest request)
	{
		if (PortDllVm.HasHookMethod("OnDoodleRequest")) PortDllVm.PrefixByMethod("OnDoodleRequest", this, new object[] { connection, request });
		DoodleBoardComponent doodleBoard = GetDoodleBoard(request.boardUID);
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		if (doodleBoard != null && doodleBoard.IsActive && playerUIDByConnection != 0L)
		{
			doodleBoard.AcceptEdit(request, playerUIDByConnection, connection);
		}
	
		if (PortDllVm.HasHookMethod("OnDoodleRequest")) PortDllVm.PostfixByMethod("OnDoodleRequest", this, new object[] { connection, request }, null);}

	private static void OnDoodleState(DoodleState state)
	{
		if (PortDllVm.HasHookMethod("OnDoodleState")) PortDllVm.PrefixByMethod("OnDoodleState", null, new object[] { state });
		DoodleBoardComponent doodleBoard = GetDoodleBoard(state.boardUID);
		if (doodleBoard != null)
		{
			doodleBoard.ApplyState(state);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().CacheUnboundDoodle(state);
		}
	
		if (PortDllVm.HasHookMethod("OnDoodleState")) PortDllVm.PostfixByMethod("OnDoodleState", null, new object[] { state }, null);}

	private static void OnDoodleEdit(DoodleRequest edit)
	{
		if (PortDllVm.HasHookMethod("OnDoodleEdit")) PortDllVm.PrefixByMethod("OnDoodleEdit", null, new object[] { edit });
		DoodleBoardComponent doodleBoard = GetDoodleBoard(edit.boardUID);
		if (doodleBoard != null)
		{
			doodleBoard.ApplyRemoteEdit(edit);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.GetClassroomMessageHandler().CacheUnboundDoodle(edit);
		}
	
		if (PortDllVm.HasHookMethod("OnDoodleEdit")) PortDllVm.PostfixByMethod("OnDoodleEdit", null, new object[] { edit }, null);}

	private static void OnDoodleStateBatch(DoodleStateBatch batch)
	{
		if (PortDllVm.HasHookMethod("OnDoodleStateBatch")) PortDllVm.PrefixByMethod("OnDoodleStateBatch", null, new object[] { batch });
		supportsDoodleBatches = true;
		foreach (DoodleState state in batch.states)
		{
			OnDoodleState(state);
		}
	
		if (PortDllVm.HasHookMethod("OnDoodleStateBatch")) PortDllVm.PostfixByMethod("OnDoodleStateBatch", null, new object[] { batch }, null);}

	private static void OnDoodleQuery(NetworkConnectionToClient connection, DoodleQuery query)
	{
		if (PortDllVm.HasHookMethod("OnDoodleQuery")) PortDllVm.PrefixByMethod("OnDoodleQuery", null, new object[] { connection, query });
		if (query.otherBoards == null)
		{
			if (TryGetDoodleState(query.boardUID, out var state))
			{
				connection.Send(state);
			}
			return;
		}
		DoodleState[] array = new DoodleState[query.otherBoards.Length + 1];
		int num = 0;
		if (TryGetDoodleState(query.boardUID, out array[num]))
		{
			num++;
		}
		ulong[] otherBoards = query.otherBoards;
		for (int i = 0; i < otherBoards.Length; i++)
		{
			if (TryGetDoodleState(otherBoards[i], out array[num]))
			{
				num++;
			}
		}
		connection.Send(new DoodleStateBatch
		{
			states = new ArraySegment<DoodleState>(array, 0, num)
		});
	
		if (PortDllVm.HasHookMethod("OnDoodleQuery")) PortDllVm.PostfixByMethod("OnDoodleQuery", null, new object[] { connection, query }, null);}

	private static bool TryGetDoodleState(ulong uid, out DoodleState state)
	{
		DoodleBoardComponent doodleBoard = GetDoodleBoard(uid);
		state = default;
		if (doodleBoard == null || !doodleBoard.IsActive)
		{
			return false;
		}
		state = doodleBoard.State;
		state.boardUID = uid;
		return true;
	}

	public void OnBedRequest(NetworkConnectionToClient connection, BedRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBedRequest")) PortDllVm.PrefixByMethod("OnBedRequest", this, new object[] { connection, request });
		if (!NetRuntime.IsServer || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			return;
		}
		ulong num = (IsFromLocalHost(connection) ? request.playerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		BedComponent bedComponent = BedManager.Find(request.bedUID);
		if (bedComponent == null)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		if (!bedComponent.Execute(unitByUID, request))
		{
			if (request.action == BedAction.Enter && bedComponent.OccupantUID != 0L && bedComponent.OccupantUID != num)
			{
				MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(unitByUID, "Tips_PositionOccupied");
			}
			if (connection != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, bedComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBedRequest")) PortDllVm.PostfixByMethod("OnBedRequest", this, new object[] { connection, request }, null);}

	private void OnBedQuery(NetworkConnectionToClient connection, BedQuery_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBedQuery")) PortDllVm.PrefixByMethod("OnBedQuery", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			BedComponent bedComponent = BedManager.Find(request.bedUID);
			if (bedComponent != null && bedComponent.Ready)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, bedComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBedQuery")) PortDllVm.PostfixByMethod("OnBedQuery", this, new object[] { connection, request }, null);}

	private void OnBedState(BedState_S2C state)
	{
		if (PortDllVm.HasHookMethod("OnBedState")) PortDllVm.PrefixByMethod("OnBedState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			BedManager.Find(state.bedUID)?.Apply(state);
		}
	
		if (PortDllVm.HasHookMethod("OnBedState")) PortDllVm.PostfixByMethod("OnBedState", this, new object[] { state }, null);}

	private static Unit DroneSender(NetworkConnectionToClient connection)
	{
		if (PortDllVm.HasHookMethod("DroneSender")) PortDllVm.PrefixByMethod("DroneSender", null, new object[] { connection });
		ulong uID = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
	}

	private static PlayerDroneComponent DroneFor(ulong pilot)
	{
		if (PortDllVm.HasHookMethod("DroneFor")) PortDllVm.PrefixByMethod("DroneFor", null, new object[] { pilot });
		return MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pilot)?.GetComponent<PlayerDroneComponent>();
	}

	private static void RegisterDroneServer()
	{
		if (PortDllVm.HasHookMethod("RegisterDroneServer")) PortDllVm.PrefixByMethod("RegisterDroneServer", null, null);
		NetworkServer.RegisterHandler((NetworkConnectionToClient c, DroneDeployRequest_C2S m) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(m.itemUID)?.GetComponent<DroneItemComponent>()?.HandleDeploy(DroneSender(c), m);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient c, DronePose_C2S m, int channel) =>
		{
			DroneSender(c)?.GetComponent<PlayerDroneComponent>()?.ReceivePilotPose(c, m, channel);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient c, ExitDrone_C2S m) =>
		{
			DroneSender(c)?.GetComponent<PlayerDroneComponent>()?.EndServer(m.token);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient c, DroneInteract_C2S m) =>
		{
			DroneSender(c)?.GetComponent<PlayerDroneComponent>()?.Interaction.Receive(m);
		});
	
		if (PortDllVm.HasHookMethod("RegisterDroneServer")) PortDllVm.PostfixByMethod("RegisterDroneServer", null, null, null);}

	private static void RegisterDroneClient()
	{
		if (PortDllVm.HasHookMethod("RegisterDroneClient")) PortDllVm.PrefixByMethod("RegisterDroneClient", null, null);
		NetworkClient.RegisterHandler((DroneLaunched_S2C m) =>
		{
			DroneFor(m.pilot)?.ApplyLaunch(m.flight);
		});
		NetworkClient.RegisterHandler((DronePose_S2C m, int channel) =>
		{
			DroneFor(m.pilot)?.ApplyPose(m, channel);
		});
		NetworkClient.RegisterHandler((DroneEnded_S2C m) =>
		{
			DroneFor(m.pilot)?.ApplyEnd(m);
		});
	
		if (PortDllVm.HasHookMethod("RegisterDroneClient")) PortDllVm.PostfixByMethod("RegisterDroneClient", null, null, null);}

	private static void UnregisterDroneServer()
	{
		if (PortDllVm.HasHookMethod("UnregisterDroneServer")) PortDllVm.PrefixByMethod("UnregisterDroneServer", null, null);
		NetworkServer.UnregisterHandler<DroneDeployRequest_C2S>();
		NetworkServer.UnregisterHandler<DronePose_C2S>();
		NetworkServer.UnregisterHandler<ExitDrone_C2S>();
		NetworkServer.UnregisterHandler<DroneInteract_C2S>();
	
		if (PortDllVm.HasHookMethod("UnregisterDroneServer")) PortDllVm.PostfixByMethod("UnregisterDroneServer", null, null, null);}

	private static void UnregisterDroneClient()
	{
		if (PortDllVm.HasHookMethod("UnregisterDroneClient")) PortDllVm.PrefixByMethod("UnregisterDroneClient", null, null);
		NetworkClient.UnregisterHandler<DroneLaunched_S2C>();
		NetworkClient.UnregisterHandler<DronePose_S2C>();
		NetworkClient.UnregisterHandler<DroneEnded_S2C>();
	
		if (PortDllVm.HasHookMethod("UnregisterDroneClient")) PortDllVm.PostfixByMethod("UnregisterDroneClient", null, null, null);}

	internal static void RequestMechanismState(ulong unitUID, ref double nextRequestAt)
	{
		double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
		if (NetworkClient.isConnected)
		{
			NetworkConnectionToServer connection = NetworkClient.connection;
			if (connection != null && connection.isAuthenticated && !(unscaledTimeAsDouble < nextRequestAt))
			{
				nextRequestAt = unscaledTimeAsDouble + 2.0;
				MonoSingletonT<RoomManager>.Instance.SendToServer(new MechanismStateQuery_C2S
				{
					unitUID = unitUID
				});
			}
		}
	}

	private void OnMechanismStateQuery(NetworkConnectionToClient connection, MechanismStateQuery_C2S message)
	{
		if (PortDllVm.HasHookMethod("OnMechanismStateQuery")) PortDllVm.PrefixByMethod("OnMechanismStateQuery", this, new object[] { connection, message });
		if (IsLocalServer && (MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetPlayerUIDByConnection(connection) ?? 0) != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID);
			if (unitByUID != null && unitByUID.isActived)
			{
				unitByUID.GetComponent<ElevatorComponent>()?.SendCurrentState(connection);
				unitByUID.GetComponent<SurveillanceCameraComponent>()?.SendCurrentState(connection);
				unitByUID.GetComponent<ConveyorBeltComponent>()?.SendCurrentState(connection);
				unitByUID.GetComponent<RadioBroadcastComponent>()?.SendCurrentState(connection);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnMechanismStateQuery")) PortDllVm.PostfixByMethod("OnMechanismStateQuery", this, new object[] { connection, message }, null);}

	public void OnElevatorButton(NetworkConnectionToClient connectionToClient, ElevatorButton_C2S message)
	{
		if (PortDllVm.HasHookMethod("OnElevatorButton")) PortDllVm.PrefixByMethod("OnElevatorButton", this, new object[] { connectionToClient, message });
		if (IsLocalServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient);
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUIDByConnection);
			if (unitByUID != null && unitByUID.isPlayer && unitByUID.isActived && !unitByUID.IsDead)
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ElevatorComponent>()?.TryPress(unitByUID, message.buttonType);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnElevatorButton")) PortDllVm.PostfixByMethod("OnElevatorButton", this, new object[] { connectionToClient, message }, null);}

	private void OnElevatorButtonAnimation(ElevatorButtonAnimation_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnElevatorButtonAnimation")) PortDllVm.PrefixByMethod("OnElevatorButtonAnimation", this, new object[] { message });
		if (!NetworkServer.active)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ElevatorComponent>()?.PlayButtonAnimation(message.buttonType);
		}
	
		if (PortDllVm.HasHookMethod("OnElevatorButtonAnimation")) PortDllVm.PostfixByMethod("OnElevatorButtonAnimation", this, new object[] { message }, null);}

	private void OnElevatorTip(ElevatorTip_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnElevatorTip")) PortDllVm.PrefixByMethod("OnElevatorTip", this, new object[] { message });
		ElevatorComponent.DisplayButtonTip(message.text);
	
		if (PortDllVm.HasHookMethod("OnElevatorTip")) PortDllVm.PostfixByMethod("OnElevatorTip", this, new object[] { message }, null);}

	private void OnElevatorState(ElevatorState_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnElevatorState")) PortDllVm.PrefixByMethod("OnElevatorState", this, new object[] { message });
		if (!IsLocalServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ElevatorComponent>()?.ApplyNetworkState(message);
		}
	
		if (PortDllVm.HasHookMethod("OnElevatorState")) PortDllVm.PostfixByMethod("OnElevatorState", this, new object[] { message }, null);}

	private void OnElevatorTransfer(ElevatorTransfer_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnElevatorTransfer")) PortDllVm.PrefixByMethod("OnElevatorTransfer", this, new object[] { message });
		if (!IsLocalServer)
		{
			ElevatorComponent.ApplyTransfer(message);
		}
	
		if (PortDllVm.HasHookMethod("OnElevatorTransfer")) PortDllVm.PostfixByMethod("OnElevatorTransfer", this, new object[] { message }, null);}

	private void OnElevatorPreviewReady(NetworkConnectionToClient connection, ElevatorPreviewReady_C2S message)
	{
		if (IsLocalServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
			if (playerUIDByConnection != 0L)
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.unitUID)?.GetComponent<ElevatorComponent>()?.ConfirmPreview(playerUIDByConnection, message.trip, message.failed);
			}
		}
	}

	public void OnTeacherExhaustion(NetworkConnectionToClient connection, TeacherExhaustionRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnTeacherExhaustion")) PortDllVm.PrefixByMethod("OnTeacherExhaustion", this, new object[] { connection, request });
		if (NetRuntime.IsServer)
		{
			ulong num = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
			if (unitByUID != null && unitByUID.IsTeacher)
			{
				bool flag = request.exhausted && !unitByUID.IsDead && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing;
				unitByUID.GetComponent<TeacherExhaustionComponent>()?.Apply(flag);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new TeacherExhaustionState_S2C
				{
					teacherUID = num,
					exhausted = flag
				});
			}
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherExhaustion")) PortDllVm.PostfixByMethod("OnTeacherExhaustion", this, new object[] { connection, request }, null);}

	private void OnTeacherExhaustionState(TeacherExhaustionState_S2C message)
	{
		if (PortDllVm.HasHookMethod("OnTeacherExhaustionState")) PortDllVm.PrefixByMethod("OnTeacherExhaustionState", this, new object[] { message });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(message.teacherUID);
		if (unitByUID != null && unitByUID.IsTeacher && !unitByUID.isLocalPlayer)
		{
			unitByUID.GetComponent<TeacherExhaustionComponent>()?.Apply(message.exhausted);
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherExhaustionState")) PortDllVm.PostfixByMethod("OnTeacherExhaustionState", this, new object[] { message }, null);}

	public void OnFlashlightStateRequest(NetworkConnectionToClient connectionToClient, FlashlightStateRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnFlashlightStateRequest")) PortDllVm.PrefixByMethod("OnFlashlightStateRequest", this, new object[] { connectionToClient, request });
		if (NetRuntime.IsServer)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
			FlaslightComponent flaslightComponent = unitByUID?.GetComponent<FlaslightComponent>();
			bool flag = flaslightComponent != null && unitByUID.isActived && !unitByUID.backNextFrame;
			if (!flag || request.teacherUID == 0L || flaslightComponent.IssuedTeacherUID != request.teacherUID)
			{
				connectionToClient?.Send(new FlashlightStateResponse_S2C
				{
					unitUID = request.unitUID,
					active = (flag && unitByUID.GetData<RoleData>().NetData.FlashlightOn)
				});
			}
			else
			{
				flaslightComponent.ApplyLightState(request.active);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(new FlashlightStateResponse_S2C
				{
					unitUID = request.unitUID,
					active = request.active
				}, connectionToClient, includeHost: false);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnFlashlightStateRequest")) PortDllVm.PostfixByMethod("OnFlashlightStateRequest", this, new object[] { connectionToClient, request }, null);}

	private void OnFlashlightStateResponse(FlashlightStateResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnFlashlightStateResponse")) PortDllVm.PrefixByMethod("OnFlashlightStateResponse", this, new object[] { response });
		MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID)?.GetComponent<FlaslightComponent>()?.ApplyLightState(response.active);
	
		if (PortDllVm.HasHookMethod("OnFlashlightStateResponse")) PortDllVm.PostfixByMethod("OnFlashlightStateResponse", this, new object[] { response }, null);}

	private void OnIceBoxRequest(NetworkConnectionToClient connection, IceBoxRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnIceBoxRequest")) PortDllVm.PrefixByMethod("OnIceBoxRequest", this, new object[] { connection, request });
		if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.boxUID)?.GetComponent<IceBoxComponent>()?.HandleRequest(request);
		}
	
		if (PortDllVm.HasHookMethod("OnIceBoxRequest")) PortDllVm.PostfixByMethod("OnIceBoxRequest", this, new object[] { connection, request }, null);}

	private void OnIceBoxQuery(NetworkConnectionToClient connection, IceBoxQuery_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnIceBoxQuery")) PortDllVm.PrefixByMethod("OnIceBoxQuery", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null)
		{
			IceBoxComponent iceBoxComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.boxUID)?.GetComponent<IceBoxComponent>();
			if (iceBoxComponent != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, iceBoxComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnIceBoxQuery")) PortDllVm.PostfixByMethod("OnIceBoxQuery", this, new object[] { connection, request }, null);}

	private void OnIceBoxState(IceBoxState_S2C state)
	{
		if (PortDllVm.HasHookMethod("OnIceBoxState")) PortDllVm.PrefixByMethod("OnIceBoxState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.boxUID)?.GetComponent<IceBoxComponent>()?.Apply(state);
		}
	
		if (PortDllVm.HasHookMethod("OnIceBoxState")) PortDllVm.PostfixByMethod("OnIceBoxState", this, new object[] { state }, null);}

	public void OnItemDispenserRequest(NetworkConnectionToClient connection, ItemDispenserRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnItemDispenserRequest")) PortDllVm.PrefixByMethod("OnItemDispenserRequest", this, new object[] { connection, request });
		if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null && (IsFromLocalHost(connection) || MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) == request.playerUID))
		{
			(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.dispenserUID)?.GetComponent<ItemDispenserComponent>())?.CommitDispense(request.playerUID, request.requestID);
		}
	
		if (PortDllVm.HasHookMethod("OnItemDispenserRequest")) PortDllVm.PostfixByMethod("OnItemDispenserRequest", this, new object[] { connection, request }, null);}

	private void OnItemDispenserResult(ItemDispenserResult_S2C result)
	{
		if (PortDllVm.HasHookMethod("OnItemDispenserResult")) PortDllVm.PrefixByMethod("OnItemDispenserResult", this, new object[] { result });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(result.dispenserUID)?.GetComponent<ItemDispenserComponent>()?.ApplyDispensed(result);
		}
	
		if (PortDllVm.HasHookMethod("OnItemDispenserResult")) PortDllVm.PostfixByMethod("OnItemDispenserResult", this, new object[] { result }, null);}

	private void OnLightGroupRequest(NetworkConnectionToClient connection, LightGroupRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnLightGroupRequest")) PortDllVm.PrefixByMethod("OnLightGroupRequest", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
			LightSwitchComponent lightSwitchComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID)?.GetComponent<LightSwitchComponent>();
			if (lightSwitchComponent != null && lightSwitchComponent.Ready && !lightSwitchComponent.TrySetState(unitByUID, request))
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, lightSwitchComponent.Group.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnLightGroupRequest")) PortDllVm.PostfixByMethod("OnLightGroupRequest", this, new object[] { connection, request }, null);}

	private void OnLightGroupQuery(NetworkConnectionToClient connection, LightGroupQuery_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnLightGroupQuery")) PortDllVm.PrefixByMethod("OnLightGroupQuery", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null)
		{
			LightGroupComponent lightGroupComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID)?.GetComponent<LightGroupComponent>();
			if (lightGroupComponent != null && lightGroupComponent.Ready)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, lightGroupComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnLightGroupQuery")) PortDllVm.PostfixByMethod("OnLightGroupQuery", this, new object[] { connection, request }, null);}

	private void OnLightGroupState(LightGroupState_S2C state)
	{
		if (PortDllVm.HasHookMethod("OnLightGroupState")) PortDllVm.PrefixByMethod("OnLightGroupState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.unitUID)?.GetComponent<LightGroupComponent>()?.ApplyState(state);
		}
	
		if (PortDllVm.HasHookMethod("OnLightGroupState")) PortDllVm.PostfixByMethod("OnLightGroupState", this, new object[] { state }, null);}

	public void OnPlaygroundBroadcastRequest(NetworkConnectionToClient connection, PlaygroundBroadcastRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnPlaygroundBroadcastRequest")) PortDllVm.PrefixByMethod("OnPlaygroundBroadcastRequest", this, new object[] { connection, request });
		if (NetRuntime.IsServer && MonoSingletonT<RoomManager>.Instance.CurrentRoom != null && (IsFromLocalHost(connection) || MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) == request.playerUID))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.playerUID);
			(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.pillarUID)?.GetComponent<PlaygroundBroadcastComponent>())?.CommitPlayerSwitch(unitByUID, request.expectedVersion);
		}
	
		if (PortDllVm.HasHookMethod("OnPlaygroundBroadcastRequest")) PortDllVm.PostfixByMethod("OnPlaygroundBroadcastRequest", this, new object[] { connection, request }, null);}

	private void OnPlaygroundBroadcastQuery(NetworkConnectionToClient connection, PlaygroundBroadcastQuery_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnPlaygroundBroadcastQuery")) PortDllVm.PrefixByMethod("OnPlaygroundBroadcastQuery", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null)
		{
			PlaygroundBroadcastComponent playgroundBroadcastComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.pillarUID)?.GetComponent<PlaygroundBroadcastComponent>();
			if (playgroundBroadcastComponent != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, playgroundBroadcastComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnPlaygroundBroadcastQuery")) PortDllVm.PostfixByMethod("OnPlaygroundBroadcastQuery", this, new object[] { connection, request }, null);}

	private void OnPlaygroundBroadcastState(PlaygroundBroadcastState_S2C state)
	{
		if (PortDllVm.HasHookMethod("OnPlaygroundBroadcastState")) PortDllVm.PrefixByMethod("OnPlaygroundBroadcastState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.pillarUID)?.GetComponent<PlaygroundBroadcastComponent>()?.Apply(state);
		}
	
		if (PortDllVm.HasHookMethod("OnPlaygroundBroadcastState")) PortDllVm.PostfixByMethod("OnPlaygroundBroadcastState", this, new object[] { state }, null);}

	internal void ForgetRadioExercisePose(ulong studentUID)
	{
		mExercisePoses.Remove(studentUID);
	}

	public void OnRadioExercisePoseRequest(NetworkConnectionToClient connection, RadioExercisePoseState state)
	{
		RadioExerciseComponent current = RadioExerciseComponent.Current;
		if (current == null || current.LayoutUID != state.layoutUID || current.Round != state.round || state.round == 0 || state.generation <= 0 || state.revision <= 0)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.studentUID);
		if (unitByUID == null || !unitByUID.isActived || !unitByUID.IsStudent)
		{
			return;
		}
		int num;
		if (unitByUID.UnitSubType != EUnitSubType.Student_NPC)
		{
			if (!unitByUID.isPlayer)
			{
				return;
			}
			num = (((connection == null) ? unitByUID.isLocalPlayer : (MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) == unitByUID.UID)) ? 1 : 0);
		}
		else
		{
			if (connection != null)
			{
				return;
			}
			num = (unitByUID.isLocal ? 1 : 0);
		}
		if (num != 0)
		{
			if (state.layoutUID != mExerciseLayoutUID || state.round != mExerciseRound)
			{
				mExercisePoses.Clear();
				mExerciseLayoutUID = state.layoutUID;
				mExerciseRound = state.round;
			}
			if (!mExercisePoses.TryGetValue(state.studentUID, out var value) || state.generation > value.generation || (state.generation == value.generation && state.revision > value.revision))
			{
				mExercisePoses[state.studentUID] = state;
			}
			ApplyRadioExercisePose(state);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(state, connection, includeHost: false);
		}
	}

	public void OnRadioExercisePoseQuery(NetworkConnectionToClient connection, RadioExercisePoseQuery_C2S query)
	{
		if (!mExercisePoses.TryGetValue(query.studentUID, out var value) || value.layoutUID != query.layoutUID || value.round != query.round)
		{
			value = new RadioExercisePoseState
			{
				studentUID = query.studentUID,
				layoutUID = query.layoutUID,
				round = query.round
			};
		}
		if (connection == null)
		{
			ApplyRadioExercisePose(value);
		}
		else
		{
			connection.Send(value);
		}
	}

	private static void ApplyRadioExercisePose(RadioExercisePoseState state)
	{
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.studentUID);
		if (unitByUID != null && unitByUID.isActived)
		{
			unitByUID.GetComponent<StudentRadioExercisePoseComponent>()?.Receive(state);
		}
	}

	public void RegisterServerMessageHandlers()
	{
		if (PortDllVm.HasHookMethod("RegisterServerMessageHandlers")) PortDllVm.PrefixByMethod("RegisterServerMessageHandlers", this, null);
		NetworkServer.RegisterHandler<CampusGateSet_C2S>(OnCampusGateSet);
		NetworkServer.RegisterHandler<CampusGateQuery_C2S>(OnCampusGateQuery);
		NetworkServer.RegisterHandler<CampusSpeakerQuery_C2S>(OnCampusSpeakerQuery);
		NetworkServer.RegisterHandler<TeacherExhaustionRequest_C2S>(OnTeacherExhaustion);
		ClearTeacherSlashShots();
		TeacherSlashProjectile.ClearAll();
		NetworkServer.RegisterHandler<TeacherSlashFire_C2S>(OnTeacherSlashFire);
		NetworkServer.RegisterHandler<TeacherSlashEnd_C2S>(OnTeacherSlashEnd);
		NetworkServer.RegisterHandler<TeacherSlashDroneHit_C2S>(OnTeacherSlashDroneHit);
		TaserProjectile.ClearAll();
		ClearTaserShots();
		NetworkServer.RegisterHandler<TaserFire_C2S>(OnTaserFire);
		NetworkServer.RegisterHandler<TaserImpact_C2S>(OnTaserImpact);
		RegisterDroneServer();
		NetworkServer.RegisterHandler((NetworkConnectionToClient connection, RingFakeClassBell_C2S request) =>
		{
			ulong uID = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID)?.GetComponent<FakeClassBellComponent>()?.TryRing(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID));
		});
		NetworkServer.RegisterHandler<ExamItemRequest>(ExamItemNetwork.OnRequest);
		NetworkServer.RegisterHandler<ExamSyncRequest>(ExamAuthority.OnQuery);
		NetworkServer.RegisterHandler<ExamWriteRequest>(ExamAuthority.OnWriteRequest);
		NetworkServer.RegisterHandler<ExamAnswerFinished_C2S>(ExamAuthority.OnAnswerFinished);
		NetworkServer.RegisterHandler<BroomSweep_C2S>(OnBroomSweep);
		NetworkServer.RegisterHandler<ToiletRequest_C2S>(OnToiletRequest);
		NetworkServer.RegisterHandler<ToiletLeftoversDrop_C2S>(OnToiletLeftoversDrop);
		NetworkServer.RegisterHandler<BedRequest_C2S>(OnBedRequest);
		NetworkServer.RegisterHandler<IceBoxQuery_C2S>(OnIceBoxQuery);
		NetworkServer.RegisterHandler<IceBoxRequest_C2S>(OnIceBoxRequest);
		NetworkServer.RegisterHandler<LightGroupQuery_C2S>(OnLightGroupQuery);
		NetworkServer.RegisterHandler<LightGroupRequest_C2S>(OnLightGroupRequest);
		NetworkServer.RegisterHandler<SportsEquipmentRequest_C2S>(OnSportsEquipmentRequest);
		NetworkServer.RegisterHandler<PlaygroundBroadcastRequest_C2S>(OnPlaygroundBroadcastRequest);
		NetworkServer.RegisterHandler<PlaygroundBroadcastQuery_C2S>(OnPlaygroundBroadcastQuery);
		NetworkServer.RegisterHandler<ItemDispenserRequest_C2S>(OnItemDispenserRequest);
		NetworkServer.RegisterHandler<SportsEquipmentQuery_C2S>(OnSportsEquipmentQuery);
		NetworkServer.RegisterHandler<BedQuery_C2S>(OnBedQuery);
		NetworkServer.RegisterHandler<HotPotThrow_C2S>(OnHotPotThrow);
		NetworkServer.RegisterHandler<HotPotRequest_C2S>(OnHotPotRequest);
		NetworkServer.RegisterHandler<ConveyorReturn_C2S>(OnConveyorReturn);
		NetworkServer.RegisterHandler<FlashlightStateRequest_C2S>(OnFlashlightStateRequest);
		NetworkServer.RegisterHandler((NetworkConnectionToClient sender, CampusDetectorAlarm state) =>
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(state, sender);
		});
		NetworkServer.RegisterHandler<StudentCrawlRequest_C2S>(OnStudentCrawlRequest);
		NetworkServer.RegisterHandler<RadioExercisePoseState>(OnRadioExercisePoseRequest);
		NetworkServer.RegisterHandler<RadioExercisePoseQuery_C2S>(OnRadioExercisePoseQuery);
		NetworkServer.RegisterHandler<PlayerInvisibilityRequest_C2S>(OnPlayerInvisibilityRequest);
		NetworkServer.RegisterHandler((NetworkConnectionToClient connection, CloakRescueRequest_C2S request) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection))?.GetComponent<PlayerInvisibilityComponent>()?.ApplyRescueState(request.Rescuing);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient connection, DrinkInvisibilityPotion_C2S request) =>
		{
			OnDrinkPotion<InvisibilityPotionComponent>(connection, request.ItemUID);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient connection, DrinkSpeedPotion_C2S request) =>
		{
			OnDrinkPotion<SpeedPotionComponent>(connection, request.ItemUID);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient connection, DrinkShrinkPotion_C2S request) =>
		{
			OnDrinkPotion<ShrinkPotionComponent>(connection, request.ItemUID);
		});
		NetworkServer.RegisterHandler((NetworkConnectionToClient connection, PlayerSizeRestored_C2S result) =>
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection))?.GetComponent<PlayerShrinkComponent>()?.HandleRestoreResult(result, connection);
		});
		NetworkServer.RegisterHandler<PhoneLightStateRequest_C2S>(OnPhoneLightStateRequest);
		NetworkServer.RegisterHandler<FlashbangThrow_C2S>(OnFlashbangThrow);
		NetworkServer.RegisterHandler<FlashbangBlinded_C2S>(OnFlashbangBlinded);
		NetworkServer.RegisterHandler<InkThrow_C2S>(OnInkThrow);
		NetworkServer.RegisterHandler<InkPoseMessage>(OnInkPose);
		NetworkServer.RegisterHandler<InkHitMessage>(OnInkHit);
		NetworkServer.RegisterHandler<BananaPeel_C2S>(OnBananaPeel);
		NetworkServer.RegisterHandler<BananaStep_C2S>(OnBananaStep);
		NetworkServer.RegisterHandler<CorridorReturn_C2S>(OnCorridorReturn);
		NetworkServer.RegisterHandler<ElevatorButton_C2S>(OnElevatorButton);
		NetworkServer.RegisterHandler<ElevatorPreviewReady_C2S>(OnElevatorPreviewReady);
		NetworkServer.RegisterHandler<BalloonPrepare_C2S>(OnBalloonPrepare);
		NetworkServer.RegisterHandler<BalloonBlowResult_C2S>(OnBalloonBlowResult);
		NetworkServer.RegisterHandler<BalloonLaunch_C2S>(OnBalloonLaunchResult);
		NetworkServer.RegisterHandler<BalloonFlight_C2S>(OnBalloonFlightResult);
		NetworkServer.RegisterHandler<BalloonBurst_C2S>(OnBalloonBurstResult);
		NetworkServer.RegisterHandler<SyncTransform_C2S>(OnSyncTransformRequest);
		NetworkServer.RegisterHandler<SyncPlayerPose_C2S>(OnSyncPlayerPoseRequest);
		NetworkServer.RegisterHandler<UnitStateMessageRequest_C2S>(OnUnitStateMessageRequest);
		NetworkServer.RegisterHandler<UnitBornMessageRequest_C2S>(OnCreateUnitMessageRequest);
		NetworkServer.RegisterHandler<UnitDestroyMessageRequest_C2S>(OnUnitDestroyMessageRequest);
		NetworkServer.RegisterHandler<UnitMountingPointChange_C2S>(OnUnitMountingPointChangeRequest);
		NetworkServer.RegisterHandler<UnitCreateByMarkSyncMessageRequest_C2S>(OnUnitCreateByMarkSyncMessageRequest);
		NetworkServer.RegisterHandler<UnitPoseCatchup_C2S>(OnUnitPoseCatchup);
		NetworkServer.RegisterHandler<MechanismStateQuery_C2S>(OnMechanismStateQuery);
		NetworkServer.RegisterHandler<DrawerStateMessageRequest_C2S>(OnDrawerStateMessageRequest);
		NetworkServer.RegisterHandler<DrawerAddItemRequest_C2S>(OnDrawerAddItemRequest);
		NetworkServer.RegisterHandler<ChairSittedMessageRequest_C2S>(OnChairSittedMessageRequest);
		NetworkServer.RegisterHandler<BookStateChangeMessageRequest_C2S>(OnBookStateChangeMessageRequest);
		NetworkServer.RegisterHandler<SyncHeadTransform_C2S>(OnSyncHeadTransformRequest);
		NetworkServer.RegisterHandler<UseItemMessageRequest_C2S>(OnUseItemMessageRequest);
		NetworkServer.RegisterHandler<UnitTeleportPositionMessageRequest_C2S>(OnUnitTeleportPositionMessageRequest);
		NetworkServer.RegisterHandler<UnitAddForceMessageRequest_C2S>(OnUnitAddForceMessageRequest);
		NetworkServer.RegisterHandler<BubbleGumScaleRequest_C2S>(OnBubbleGumScaleRequest);
		NetworkServer.RegisterHandler<BubbleInMouseRequest_C2S>(OnBubbleInMouseRequest);
		NetworkServer.RegisterHandler<SpawnFxSyncRequest_C2S>(OnSpawnFxSyncRequest);
		NetworkServer.RegisterHandler<RecycleFxSyncRequest_C2S>(OnRecycleFxSyncRequest);
		NetworkServer.RegisterHandler<SpawnFxEffectRequest_C2S>(OnSpawnFxEffectRequest);
		NetworkServer.RegisterHandler<RecycleFxEffectRequest_C2S>(OnRecycleFxEffectRequest);
		NetworkServer.RegisterHandler<SmokeActiveRequest_C2S>(OnSmokeActiveRequest);
		NetworkServer.RegisterHandler<ItemUseCompleted_C2S>(OnItemUseCompleted);
		NetworkServer.RegisterHandler<FoodOpenRequest_C2S>(OnFoodOpenRequest);
		NetworkServer.RegisterHandler<TeacherBookReadingRequest_C2S>(OnTeacherBookReadingRequest);
		NetworkServer.RegisterHandler<StudentGetStunRequest_C2S>(OnStudentGetStunRequest);
		NetworkServer.RegisterHandler<ChalkHitRequest_C2S>(OnChalkHitRequest);
		NetworkServer.RegisterHandler<ClassroomBackDoorToggle_C2S>(OnClassroomBackDoorToggle);
		NetworkServer.RegisterHandler<CampusTrafficHit>(CampusCarComponent.OnPlayerHit);
		NetworkServer.RegisterHandler<CampusTrafficQuery_C2S>(CampusCrosswalkComponent.SendTrafficState);
		NetworkServer.RegisterHandler<ClassroomBackDoorQuery_C2S>(OnClassroomBackDoorQuery);
		NetworkServer.RegisterHandler<BlackboardWritingRequest_C2S>(OnBlackboardWritingRequest);
		NetworkServer.RegisterHandler<DoodleRequest>(OnDoodleRequest);
		NetworkServer.RegisterHandler<DoodleCloseSeat>(OnDoodleSeatClosed);
		NetworkServer.RegisterHandler<DoodleQuery>(OnDoodleQuery);
		NetworkServer.RegisterHandler<BlackboardWritingQuery_C2S>(OnBlackboardWritingQuery);
	
		if (PortDllVm.HasHookMethod("RegisterServerMessageHandlers")) PortDllVm.PostfixByMethod("RegisterServerMessageHandlers", this, null, null);}

	public void UnRegisterServerMessageHandlers()
	{
		if (PortDllVm.HasHookMethod("UnRegisterServerMessageHandlers")) PortDllVm.PrefixByMethod("UnRegisterServerMessageHandlers", this, null);
		NetworkServer.UnregisterHandler<CampusGateSet_C2S>();
		NetworkServer.UnregisterHandler<CampusGateQuery_C2S>();
		NetworkServer.UnregisterHandler<CampusSpeakerQuery_C2S>();
		NetworkServer.UnregisterHandler<TeacherExhaustionRequest_C2S>();
		NetworkServer.UnregisterHandler<TeacherSlashFire_C2S>();
		NetworkServer.UnregisterHandler<TeacherSlashEnd_C2S>();
		NetworkServer.UnregisterHandler<TeacherSlashDroneHit_C2S>();
		ClearTeacherSlashShots();
		TeacherSlashProjectile.ClearAll();
		NetworkServer.UnregisterHandler<TaserFire_C2S>();
		NetworkServer.UnregisterHandler<TaserImpact_C2S>();
		UnregisterDroneServer();
		NetworkServer.UnregisterHandler<RingFakeClassBell_C2S>();
		TaserProjectile.ClearAll();
		ClearTaserShots();
		conveyorRequestWatermarks.Clear();
		NetworkServer.UnregisterHandler<IceBoxQuery_C2S>();
		NetworkServer.UnregisterHandler<IceBoxRequest_C2S>();
		NetworkServer.UnregisterHandler<ExamItemRequest>();
		NetworkServer.UnregisterHandler<ExamSyncRequest>();
		NetworkServer.UnregisterHandler<ExamWriteRequest>();
		NetworkServer.UnregisterHandler<ExamAnswerFinished_C2S>();
		NetworkServer.UnregisterHandler<BroomSweep_C2S>();
		NetworkServer.UnregisterHandler<ToiletRequest_C2S>();
		NetworkServer.UnregisterHandler<ToiletLeftoversDrop_C2S>();
		NetworkServer.UnregisterHandler<BedRequest_C2S>();
		NetworkServer.UnregisterHandler<LightGroupQuery_C2S>();
		NetworkServer.UnregisterHandler<LightGroupRequest_C2S>();
		NetworkServer.UnregisterHandler<SportsEquipmentRequest_C2S>();
		NetworkServer.UnregisterHandler<PlaygroundBroadcastRequest_C2S>();
		NetworkServer.UnregisterHandler<PlaygroundBroadcastQuery_C2S>();
		NetworkServer.UnregisterHandler<ItemDispenserRequest_C2S>();
		NetworkServer.UnregisterHandler<SportsEquipmentQuery_C2S>();
		NetworkServer.UnregisterHandler<BedQuery_C2S>();
		NetworkServer.UnregisterHandler<HotPotThrow_C2S>();
		NetworkServer.UnregisterHandler<HotPotRequest_C2S>();
		NetworkServer.UnregisterHandler<ConveyorReturn_C2S>();
		NetworkServer.UnregisterHandler<FlashlightStateRequest_C2S>();
		NetworkServer.UnregisterHandler<CampusDetectorAlarm>();
		NetworkServer.UnregisterHandler<StudentCrawlRequest_C2S>();
		NetworkServer.UnregisterHandler<RadioExercisePoseState>();
		NetworkServer.UnregisterHandler<RadioExercisePoseQuery_C2S>();
		mExercisePoses.Clear();
		mExerciseLayoutUID = 0uL;
		mExerciseRound = 0;
		NetworkServer.UnregisterHandler<PlayerInvisibilityRequest_C2S>();
		NetworkServer.UnregisterHandler<CloakRescueRequest_C2S>();
		NetworkServer.UnregisterHandler<DrinkInvisibilityPotion_C2S>();
		NetworkServer.UnregisterHandler<DrinkSpeedPotion_C2S>();
		NetworkServer.UnregisterHandler<DrinkShrinkPotion_C2S>();
		NetworkServer.UnregisterHandler<PlayerSizeRestored_C2S>();
		NetworkServer.UnregisterHandler<PhoneLightStateRequest_C2S>();
		NetworkServer.UnregisterHandler<FlashbangThrow_C2S>();
		NetworkServer.UnregisterHandler<FlashbangBlinded_C2S>();
		NetworkServer.UnregisterHandler<InkThrow_C2S>();
		NetworkServer.UnregisterHandler<InkPoseMessage>();
		NetworkServer.UnregisterHandler<InkHitMessage>();
		NetworkServer.UnregisterHandler<BananaPeel_C2S>();
		NetworkServer.UnregisterHandler<BananaStep_C2S>();
		NetworkServer.UnregisterHandler<CorridorReturn_C2S>();
		NetworkServer.UnregisterHandler<ElevatorButton_C2S>();
		NetworkServer.UnregisterHandler<ElevatorPreviewReady_C2S>();
		NetworkServer.UnregisterHandler<BalloonPrepare_C2S>();
		NetworkServer.UnregisterHandler<BalloonBlowResult_C2S>();
		NetworkServer.UnregisterHandler<BalloonLaunch_C2S>();
		NetworkServer.UnregisterHandler<BalloonFlight_C2S>();
		NetworkServer.UnregisterHandler<BalloonBurst_C2S>();
		NetworkServer.UnregisterHandler<SyncTransform_C2S>();
		NetworkServer.UnregisterHandler<SyncPlayerPose_C2S>();
		NetworkServer.UnregisterHandler<UnitStateMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<UnitBornMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<UnitDestroyMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<UnitMountingPointChange_C2S>();
		NetworkServer.UnregisterHandler<UnitCreateByMarkSyncMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<UnitPoseCatchup_C2S>();
		NetworkServer.UnregisterHandler<MechanismStateQuery_C2S>();
		mPendingUnitPoseCatchup.Clear();
		NetworkServer.UnregisterHandler<DrawerStateMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<DrawerAddItemRequest_C2S>();
		NetworkServer.UnregisterHandler<ChairSittedMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<BookStateChangeMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<SyncHeadTransform_C2S>();
		NetworkServer.UnregisterHandler<UseItemMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<UnitTeleportPositionMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<UnitAddForceMessageRequest_C2S>();
		NetworkServer.UnregisterHandler<BubbleGumScaleRequest_C2S>();
		NetworkServer.UnregisterHandler<BubbleInMouseRequest_C2S>();
		NetworkServer.UnregisterHandler<SpawnFxSyncRequest_C2S>();
		NetworkServer.UnregisterHandler<RecycleFxSyncRequest_C2S>();
		NetworkServer.UnregisterHandler<SpawnFxEffectRequest_C2S>();
		NetworkServer.UnregisterHandler<RecycleFxEffectRequest_C2S>();
		NetworkServer.UnregisterHandler<SmokeActiveRequest_C2S>();
		NetworkServer.UnregisterHandler<ItemUseCompleted_C2S>();
		NetworkServer.UnregisterHandler<FoodOpenRequest_C2S>();
		NetworkServer.UnregisterHandler<TeacherBookReadingRequest_C2S>();
		NetworkServer.UnregisterHandler<StudentGetStunRequest_C2S>();
		NetworkServer.UnregisterHandler<ChalkHitRequest_C2S>();
		NetworkServer.UnregisterHandler<ClassroomBackDoorToggle_C2S>();
		NetworkServer.UnregisterHandler<CampusTrafficHit>();
		NetworkServer.UnregisterHandler<CampusTrafficQuery_C2S>();
		NetworkServer.UnregisterHandler<ClassroomBackDoorQuery_C2S>();
		NetworkServer.UnregisterHandler<BlackboardWritingRequest_C2S>();
		NetworkServer.UnregisterHandler<DoodleRequest>();
		NetworkServer.UnregisterHandler<DoodleCloseSeat>();
		NetworkServer.UnregisterHandler<DoodleQuery>();
		NetworkServer.UnregisterHandler<BlackboardWritingQuery_C2S>();
	
		if (PortDllVm.HasHookMethod("UnRegisterServerMessageHandlers")) PortDllVm.PostfixByMethod("UnRegisterServerMessageHandlers", this, null, null);}

	private void OnHotPotThrow(NetworkConnectionToClient connection, HotPotThrow_C2S message)
	{
		if (PortDllVm.HasHookMethod("OnHotPotThrow")) PortDllVm.PrefixByMethod("OnHotPotThrow", this, new object[] { connection, message });
		HotPotRequest_C2S request = message.Request;
		if (request.Operation == HotPotOperation.Throw && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) == request.UserUID)
		{
			(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ItemUID)?.GetComponent<HotPotPlateComponent>())?.ProcessRequest(connection, request, message.Flight).Forget();
		}
	
		if (PortDllVm.HasHookMethod("OnHotPotThrow")) PortDllVm.PostfixByMethod("OnHotPotThrow", this, new object[] { connection, message }, null);}

	public void OnHotPotRequest(NetworkConnectionToClient connection, HotPotRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnHotPotRequest")) PortDllVm.PrefixByMethod("OnHotPotRequest", this, new object[] { connection, request });
		HandleHotPotRequest(connection, request, ignoreCampusTraffic: false);
	}

	internal void DropHotPotForTraffic(HotPotRequest_C2S request)
	{
		HandleHotPotRequest(null, request, ignoreCampusTraffic: true);
	}

	private void HandleHotPotRequest(NetworkConnectionToClient connection, HotPotRequest_C2S request, bool ignoreCampusTraffic)
	{
		if (!IsFromLocalHost(connection) && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) != request.UserUID)
		{
			return;
		}
		HotPotPlateComponent hotPotPlateComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ItemUID)?.GetComponent<HotPotPlateComponent>();
		if (hotPotPlateComponent != null)
		{
			HotPotRequest_C2S request2 = request;
			bool ignoreCampusTraffic2 = ignoreCampusTraffic;
			hotPotPlateComponent.ProcessRequest(connection, request2, default, ignoreCampusTraffic2).Forget();
			return;
		}
		HotPotIngredientComponent hotPotIngredientComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ItemUID)?.GetComponent<HotPotIngredientComponent>();
		if (hotPotIngredientComponent != null && !hotPotIngredientComponent.Execute(request, ignoreCampusTraffic))
		{
			HotPotState_S2C hotPotState_S2C = new HotPotState_S2C
			{
				ItemUID = request.ItemUID,
				RequestUserUID = request.UserUID,
				Rejected = true,
				State = hotPotIngredientComponent.State
			};
			if (connection != null)
			{
				connection.Send(hotPotState_S2C);
			}
			else
			{
				hotPotIngredientComponent.Apply(hotPotState_S2C);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnHotPotRequest")) PortDllVm.PostfixByMethod("OnHotPotRequest", this, new object[] { connection, request }, null);}

	private static bool IsFromLocalHost(NetworkConnectionToClient connectionToClient)
	{
		if (PortDllVm.HasHookMethod("IsFromLocalHost")) PortDllVm.PrefixByMethod("IsFromLocalHost", null, new object[] { connectionToClient });
		if (connectionToClient != null)
		{
			return connectionToClient == NetworkServer.localConnection;
		}
		return true;
	}

	private void OnPlayerInvisibilityRequest(NetworkConnectionToClient connection, PlayerInvisibilityRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnPlayerInvisibilityRequest")) PortDllVm.PrefixByMethod("OnPlayerInvisibilityRequest", this, new object[] { connection, request });
		ulong num = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		if (num != 0L)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num)?.GetComponent<PlayerInvisibilityComponent>()?.SetInvisible(request.Invisible);
		}
	
		if (PortDllVm.HasHookMethod("OnPlayerInvisibilityRequest")) PortDllVm.PostfixByMethod("OnPlayerInvisibilityRequest", this, new object[] { connection, request }, null);}

	private void OnDrinkPotion<T>(NetworkConnectionToClient connection, ulong itemUID) where T : StudentPotionComponent
	{
		if (PortDllVm.HasHookMethod("OnDrinkPotion")) PortDllVm.PrefixByMethod("OnDrinkPotion", this, new object[] { connection, itemUID });
		ulong uID = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(itemUID);
		if (unitByUID2 != null && unitByUID2.GetComponent<ToiletFoodComponent>() == null)
		{
			unitByUID2.GetComponent<T>()?.DrinkIfHeldBy(unitByUID);
		}
	
		if (PortDllVm.HasHookMethod("OnDrinkPotion")) PortDllVm.PostfixByMethod("OnDrinkPotion", this, new object[] { connection, itemUID }, null);}

	public void OnSyncTransformRequest(NetworkConnectionToClient connectionToClient, SyncTransform_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSyncTransformRequest")) PortDllVm.PrefixByMethod("OnSyncTransformRequest", this, new object[] { connectionToClient, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		if (unitByUID == null)
		{
			if (request.IsCritical && !MonoSingletonT<UnitManager>.Instance.WasUnitRecycled(request.UnitUID))
			{
				DebugUtil.LogE($"收到无效的位置同步请求: UID={request.UnitUID} ID:{request.UnitID}");
			}
			return;
		}
		SyncTransformComponet component = unitByUID.GetComponent<SyncTransformComponet>();
		if (component == null || component.BlocksHotPotPlatePose(request.IsFlightSnapshot))
		{
			return;
		}
		bool flag;
		if (request.IsLeftoversDrop)
		{
			ulong sender = (IsFromLocalHost(connectionToClient) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
			flag = !request.IsFlightSnapshot && component.IsLeftoversDropSender(sender, request.FlightId);
		}
		else
		{
			flag = !component.HasLeftoversDrop && IsUnitPoseSender(connectionToClient, unitByUID);
		}
		if (flag && component.AcceptServerBody(request.PoseEpoch, request.Sequence, request.IsCritical))
		{
			SyncTransform_S2C syncTransform_S2C = new SyncTransform_S2C
			{
				UnitID = (uint)unitByUID.ID,
				UnitUID = request.UnitUID,
				Sequence = request.Sequence,
				PoseEpoch = request.PoseEpoch,
				ServerTick = NetRuntime.GetServerTick(),
				PositionX = request.PositionX,
				PositionY = request.PositionY,
				PositionZ = request.PositionZ,
				RotationX = request.RotationX,
				RotationY = request.RotationY,
				RotationZ = request.RotationZ,
				RigidVelocityX = request.RigidVelocityX,
				RigidVelocityY = request.RigidVelocityY,
				RigidVelocityZ = request.RigidVelocityZ,
				Flags = request.Flags,
				FlightId = request.FlightId
			};
			component.SetRemotePlayerConnection(connectionToClient);
			component.RememberServerBody(syncTransform_S2C);
			if (component.IsNpc)
			{
				MonoSingletonT<RoomManager>.Instance.CurrentRoom?.BroadcastNpcPose(component, syncTransform_S2C.Position, connectionToClient, request.IsCritical, syncTransform_S2C);
			}
			else if (unitByUID.isPlayer)
			{
				MonoSingletonT<RoomManager>.Instance.CurrentRoom?.BroadcastPlayerPose(syncTransform_S2C, connectionToClient, (!request.IsCritical) ? 1 : 0);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(syncTransform_S2C, connectionToClient, includeHost: false, (!request.IsCritical) ? 1 : 0);
			}
			OnSyncTransformResponse(syncTransform_S2C);
		}
	
		if (PortDllVm.HasHookMethod("OnSyncTransformRequest")) PortDllVm.PostfixByMethod("OnSyncTransformRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnSyncHeadTransformRequest(NetworkConnectionToClient connectionToClient, SyncHeadTransform_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSyncHeadTransformRequest")) PortDllVm.PrefixByMethod("OnSyncHeadTransformRequest", this, new object[] { connectionToClient, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		SyncTransformComponet syncTransformComponet = unitByUID?.GetComponent<SyncTransformComponet>();
		if (syncTransformComponet == null || !IsUnitPoseSender(connectionToClient, unitByUID) || !syncTransformComponet.AcceptServerHead(request.PoseEpoch, request.Sequence))
		{
			return;
		}
		SyncHeadTransform_S2C syncHeadTransform_S2C = new SyncHeadTransform_S2C
		{
			UnitID = (uint)unitByUID.ID,
			UnitUID = request.UnitUID,
			Sequence = request.Sequence,
			PoseEpoch = request.PoseEpoch,
			ServerTick = NetRuntime.GetServerTick(),
			RotationX = request.RotationX,
			RotationY = request.RotationY,
			RotationZ = request.RotationZ
		};
		syncTransformComponet.SetRemotePlayerConnection(connectionToClient);
		syncTransformComponet.RememberServerHead(syncHeadTransform_S2C);
		if (syncTransformComponet.IsNpc)
		{
			Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
			if (currentRoom != null)
			{
				Vector3 position = unitByUID.Position;
				bool isCritical = request.IsCritical;
				SyncHeadTransform_S2C? head = syncHeadTransform_S2C;
				currentRoom.BroadcastNpcPose(syncTransformComponet, position, connectionToClient, isCritical, null, head);
			}
		}
		else if (unitByUID.isPlayer)
		{
			MonoSingletonT<RoomManager>.Instance.CurrentRoom?.BroadcastPlayerPose(syncHeadTransform_S2C, connectionToClient, (!request.IsCritical) ? 1 : 0);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(syncHeadTransform_S2C, connectionToClient, includeHost: false, (!request.IsCritical) ? 1 : 0);
		}
		OnSyncHeadTransformResponse(syncHeadTransform_S2C);
	
		if (PortDllVm.HasHookMethod("OnSyncHeadTransformRequest")) PortDllVm.PostfixByMethod("OnSyncHeadTransformRequest", this, new object[] { connectionToClient, request }, null);}

	internal void OnSyncPlayerPoseRequest(NetworkConnectionToClient connection, SyncPlayerPose_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSyncPlayerPoseRequest")) PortDllVm.PrefixByMethod("OnSyncPlayerPoseRequest", this, new object[] { connection, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		if (unitByUID == null || !unitByUID.isPlayer || !IsUnitPoseSender(connection, unitByUID))
		{
			return;
		}
		SyncTransformComponet component = unitByUID.GetComponent<SyncTransformComponet>();
		if (component == null)
		{
			return;
		}
		bool flag = component.AcceptServerBody(request.PoseEpoch, request.BodySequence, anchor: false);
		bool flag2 = component.AcceptServerHead(request.PoseEpoch, request.HeadSequence);
		if (!flag && !flag2)
		{
			return;
		}
		component.SetRemotePlayerConnection(connection);
		SyncPlayerPose_S2C message = new SyncPlayerPose_S2C
		{
			Pose = request,
			UnitID = (uint)unitByUID.ID,
			ServerTick = NetRuntime.GetServerTick()
		};
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (flag & flag2)
		{
			currentRoom?.BroadcastPlayerPose(message, connection, 1);
		}
		if (flag)
		{
			SyncTransform_S2C body = message.Body;
			component.RememberServerBody(body);
			if (!flag2)
			{
				currentRoom?.BroadcastPlayerPose(body, connection, 1);
			}
			OnSyncTransformResponse(body);
		}
		if (flag2)
		{
			SyncHeadTransform_S2C head = message.Head;
			component.RememberServerHead(head);
			if (!flag)
			{
				currentRoom?.BroadcastPlayerPose(head, connection, 1);
			}
			OnSyncHeadTransformResponse(head);
		}
	
		if (PortDllVm.HasHookMethod("OnSyncPlayerPoseRequest")) PortDllVm.PostfixByMethod("OnSyncPlayerPoseRequest", this, new object[] { connection, request }, null);}

	private static bool IsUnitPoseSender(NetworkConnectionToClient connection, Unit unit)
	{
		if (PortDllVm.HasHookMethod("IsUnitPoseSender")) PortDllVm.PrefixByMethod("IsUnitPoseSender", null, new object[] { connection, unit });
		if (IsFromLocalHost(connection))
		{
			return unit.isLocal;
		}
		if (unit.isLocal)
		{
			return false;
		}
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		if (playerUIDByConnection == 0L)
		{
			return false;
		}
		if (!unit.isPlayer)
		{
			return UnitUID.GetJoinId(playerUIDByConnection) == UnitUID.GetJoinId(unit.UID);
		}
		return playerUIDByConnection == unit.UID;
	}

	public void OnUnitStateMessageRequest(NetworkConnectionToClient connectionToClient, UnitStateMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUnitStateMessageRequest")) PortDllVm.PrefixByMethod("OnUnitStateMessageRequest", this, new object[] { connectionToClient, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		if (unitByUID == null)
		{
			DebugUtil.LogE($"收到无效的位置的fsm状态请求: UID={request.UnitUID}");
		}
		else if ((!unitByUID.IsStudent || (request.forceOnLocal && IsFromLocalHost(connectionToClient)) || (request.StateID != 103 && unitByUID.GetComponent<BeCatchedComponent>()?.catcher?.GetComponent<PunishPillarComponent>()?.BoundStudentUID != unitByUID.UID)) && (IsFromLocalHost(connectionToClient) || (request.StateID != 107 && (!unitByUID.IsOnBed || (request.StateID != 0 && request.StateID != 1)))))
		{
			UnitStateMessageResponse_S2C unitStateMessageResponse_S2C = new UnitStateMessageResponse_S2C
			{
				UnitUID = request.UnitUID,
				StateID = request.StateID,
				FSMChangeStateParam = request.FSMChangeStateParam,
				forceOnLocal = request.forceOnLocal
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(unitStateMessageResponse_S2C, connectionToClient, includeHost: false);
			OnUnitStateMessageResponse(unitStateMessageResponse_S2C);
		}
	
		if (PortDllVm.HasHookMethod("OnUnitStateMessageRequest")) PortDllVm.PostfixByMethod("OnUnitStateMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnCreateUnitMessageRequest(NetworkConnectionToClient connectionToClient, UnitBornMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnCreateUnitMessageRequest")) PortDllVm.PrefixByMethod("OnCreateUnitMessageRequest", this, new object[] { connectionToClient, request });
		Room currentRoom = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		ulong num = currentRoom?.GetPlayerUIDByConnection(connectionToClient) ?? 0;
		if (num != 0L && request.unitUID == request.netData.UID && request.netData.ID != 6124 && UnitUID.GetSequence(request.unitUID) > 1 && UnitUID.GetJoinId(request.unitUID) == currentRoom.GetJoinIdBySeatIndex(currentRoom.GetPlayerSeatIndex(num)))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
			if (unitByUID != null && (unitByUID.isPlayer || unitByUID.ID != request.netData.ID))
			{
				DebugUtil.LogE($"客户端实体 UID 冲突，拒绝创建:{request.unitUID}");
			}
			else if (Tables.TbUnit.Get(request.netData.ID) != null)
			{
				UnitBornMessageResponse_S2C unitBornMessageResponse_S2C = new UnitBornMessageResponse_S2C
				{
					unitUID = request.unitUID,
					netData = request.netData
				};
				OnCreateUnitMessageResponse(unitBornMessageResponse_S2C);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(unitBornMessageResponse_S2C, connectionToClient, includeHost: false);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnCreateUnitMessageRequest")) PortDllVm.PostfixByMethod("OnCreateUnitMessageRequest", this, new object[] { connectionToClient, request }, null);}

	internal void OnBroomSweep(NetworkConnectionToClient connection, BroomSweep_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBroomSweep")) PortDllVm.PrefixByMethod("OnBroomSweep", this, new object[] { connection, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.userUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.broomUID);
		Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.leftoversUID);
		if (unitByUID2 != null && unitByUID2.UnitSubType == EUnitSubType.Broom && BroomComponent.CanSweep(unitByUID, unitByUID2) && (unitByUID.isPlayer || IsFromLocalHost(connection)) && BroomComponent.IsSweepableLeftovers(unitByUID3))
		{
			Vector3 position = unitByUID3.Position;
			OnUnitDestroyMessageRequest(null, new UnitDestroyMessageRequest_C2S
			{
				unitUID = request.leftoversUID
			});
			if (unitByUID.isPlayer && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing)
			{
				BroomComponent.SpawnSweepReward(position, request.userUID);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBroomSweep")) PortDllVm.PostfixByMethod("OnBroomSweep", this, new object[] { connection, request }, null);}

	public void OnUnitDestroyMessageRequest(NetworkConnectionToClient connectionToClient, UnitDestroyMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUnitDestroyMessageRequest")) PortDllVm.PrefixByMethod("OnUnitDestroyMessageRequest", this, new object[] { connectionToClient, request });
		if (!IsFromLocalHost(connectionToClient))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
			if (unitByUID?.GetComponent<ExamAnswerItemComponent>() != null || (unitByUID != null && unitByUID.ID == 6124))
			{
				return;
			}
			if (unitByUID?.GetComponent<IServerConsumedItem>() != null)
			{
				ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient);
				MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
				if (playerUIDByConnection == 0L || !mountingPointNet.HaveValue || mountingPointNet.MountingUID != playerUIDByConnection)
				{
					return;
				}
			}
		}
		UnitDestroyMessageResponse_S2C unitDestroyMessageResponse_S2C = new UnitDestroyMessageResponse_S2C
		{
			unitUID = request.unitUID,
			nextFrameBack = request.nextFrameBack
		};
		OnUnitDestroyMessageResponse(unitDestroyMessageResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitDestroyMessageResponse_S2C);
	
		if (PortDllVm.HasHookMethod("OnUnitDestroyMessageRequest")) PortDllVm.PostfixByMethod("OnUnitDestroyMessageRequest", this, new object[] { connectionToClient, request }, null);}

	private void OnUnitMountingPointChangeRequest(NetworkConnectionToClient connectionToClient, UnitMountingPointChange_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUnitMountingPointChangeRequest")) PortDllVm.PrefixByMethod("OnUnitMountingPointChangeRequest", this, new object[] { connectionToClient, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		if (unitByUID == null)
		{
			return;
		}
		HotPotPlateComponent component = unitByUID.GetComponent<HotPotPlateComponent>();
		if (component != null && component.IsInFlight)
		{
			return;
		}
		if (!IsFromLocalHost(connectionToClient))
		{
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
			MountingPointDataNet dropMount = request.MountingPointDataNet;
			dropMount.IgnoreCampusTraffic = false;
			request.MountingPointDataNet = dropMount;
			Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(dropMount.MountingUID);
			BackpackComponent backpackComponent = unitByUID3?.GetComponent<BackpackComponent>();
			MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
			if (CampusCarriedItems.IsCarryPoint(dropMount.MountingPoint) && ((request.ExpectedParentUID != 0L && request.ExpectedParentUID != mountingPointNet.MountingUID) || (MonoSingletonT<ClassroomManager>.Instance.currentFloor == 15 && (unitByUID2 == null || unitByUID2.IsStun || unitByUID2.BodyActionsBlocked))))
			{
				SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, rejectedBackpackPickup: true);
				return;
			}
			if (unitByUID.ID == 6124 && (unitByUID2 == null || (mountingPointNet.MountingPoint == EUnitPartType.HandPosition && mountingPointNet.MountingUID != unitByUID2.UID) || (dropMount.MountingUID == 0L && mountingPointNet.MountingPoint != EUnitPartType.HandPosition)))
			{
				SendMountCorrection(connectionToClient, unitByUID, request.RequestID);
				return;
			}
			BackpackComponent component2 = unitByUID.GetComponent<BackpackComponent>();
			bool flag = mountingPointNet.MountingPoint == EUnitPartType.BackpackContents;
			bool flag2 = backpackComponent != null && dropMount.MountingPoint == EUnitPartType.BackpackContents;
			bool flag3 = false;
			int num;
			if (unitByUID2 != null && unitByUID3 == unitByUID2)
			{
				EUnitPartType mountingPoint = dropMount.MountingPoint;
				num = ((mountingPoint == EUnitPartType.HandPosition || mountingPoint == EUnitPartType.StudentSnake) ? 1 : 0);
			}
			else
			{
				num = 0;
			}
			uint order = 0u;
			if (num != 0)
			{
				if (unitByUID2.IsStun && BackpackComponent.UsesQuickSlots(unitByUID2))
				{
					SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, rejectedBackpackPickup: true);
					return;
				}
				Unit unitByUID4 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
				bool flag4 = BackpackComponent.TryGetPickupOrder(unitByUID2, unitByUID, out order);
				flag3 = order != 0 || !flag4;
				if (!flag4 || (flag3 && !flag && ((unitByUID4 != null && unitByUID4.isPlayer && unitByUID4 != unitByUID2) || BackpackComponent.HasOtherHeldItem(unitByUID2, unitByUID) || BackpackComponent.GetEquippedMouthSlot(unitByUID2) != null)))
				{
					if (!flag4)
					{
						MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(unitByUID2, "Backpack_Full");
					}
					SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, flag3);
					return;
				}
				dropMount.BackpackOrder = order;
				request.MountingPointDataNet = dropMount;
			}
			bool flag5 = false;
			if (unitByUID2 != null && unitByUID3 == unitByUID2 && dropMount.MountingPoint == EUnitPartType.Mouth && BackpackComponent.UsesQuickSlots(unitByUID2) && BackpackComponent.IsSlotMouthItem(unitByUID))
			{
				BackpackComponent backpackComponent2 = BackpackComponent.FindWorn(unitByUID2);
				if (backpackComponent2 != null)
				{
					flag5 = true;
					flag3 = true;
					if (!backpackComponent2.TryGetMouthSlotMount(unitByUID2, unitByUID, out var mount))
					{
						if (backpackComponent2.Capacity > 0 && !backpackComponent2.HasRoomFor(unitByUID))
						{
							MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(unitByUID2, "Backpack_Full");
						}
						SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, rejectedBackpackPickup: true);
						return;
					}
					dropMount.BackpackOrder = mount.BackpackOrder;
					if (!mount.Matches(dropMount))
					{
						SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, rejectedBackpackPickup: true);
						return;
					}
				}
				else
				{
					dropMount.BackpackOrder = 0u;
				}
				request.MountingPointDataNet = dropMount;
			}
			bool flag6 = backpackComponent == null;
			if (flag2)
			{
				MountingPointDataNet mountingPointDataNet = backpackComponent.StorageMount(unitByUID);
				dropMount.BackpackOrder = mountingPointDataNet.BackpackOrder;
				request.MountingPointDataNet = dropMount;
				flag6 = (backpackComponent.CanStore(unitByUID2, unitByUID) || backpackComponent.CanPickUpIntoBag(unitByUID2, unitByUID)) && mountingPointDataNet.Matches(dropMount);
			}
			BackpackComponent backpackComponent3 = ((!flag) ? null : MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID)?.GetComponent<BackpackComponent>());
			bool flag7 = true;
			if (component2 != null)
			{
				flag7 = ((dropMount.HaveValue && dropMount.MountingUID == 0L && dropMount.MountingPoint == EUnitPartType.None) ? component2.TryGetDropMount(unitByUID2, out dropMount) : component2.CanWearMount(unitByUID2, dropMount));
				request.MountingPointDataNet = dropMount;
			}
			if (dropMount.MountingPoint == EUnitPartType.CampusShopShelf || (dropMount.MountingPoint == EUnitPartType.BackpackWear && component2 == null) || (dropMount.MountingPoint == EUnitPartType.BackpackContents && backpackComponent == null) || !flag7 || !flag6 || (flag && !flag5 && (BackpackComponent.IsSlotMouthItem(unitByUID) || backpackComponent3 == null || !backpackComponent3.CanWithdraw(unitByUID2, unitByUID) || !StudentItemUseComponent.HandMount(unitByUID2, unitByUID, order).Matches(dropMount))))
			{
				if (flag2 && backpackComponent.Capacity > 0 && !backpackComponent.HasRoomFor(unitByUID))
				{
					string key = ((unitByUID3.GetData<RoleData>().NetData.MountingPointNet.MountingUID == unitByUID2?.UID) ? "Backpack_Full" : "Backpack_OtherFull");
					MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(unitByUID2, key);
				}
				SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, flag3 | flag2);
				return;
			}
			BroomStorageComponent broomStorageComponent = unitByUID3?.GetComponent<BroomStorageComponent>();
			if (broomStorageComponent != null && (!broomStorageComponent.CanStore(unitByUID2, unitByUID) || !broomStorageComponent.StorageMount.Matches(dropMount)))
			{
				SendMountCorrection(connectionToClient, unitByUID, request.RequestID);
				return;
			}
			if (!flag && !flag5 && backpackComponent == null)
			{
				IItemMountHandler component3 = unitByUID.GetComponent<IItemMountHandler>();
				if (component3 != null && !component3.CanChangeMount(unitByUID2, dropMount))
				{
					SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, flag3);
					return;
				}
			}
			if (!flag && backpackComponent == null)
			{
				StudentItemComponent component4 = unitByUID.GetComponent<StudentItemComponent>();
				if (component4 != null && !component4.CanChangeDrawerMount(unitByUID2, dropMount))
				{
					SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, flag3);
					return;
				}
			}
			DrawerComponent drawerComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(dropMount.MountingUID)?.GetComponent<DrawerComponent>();
			if (drawerComponent != null && !drawerComponent.ContainsGeneratedItem(unitByUID.UID))
			{
				SendMountCorrection(connectionToClient, unitByUID, request.RequestID);
				return;
			}
			if (backpackComponent == null)
			{
				ExamAnswerItemComponent component5 = unitByUID.GetComponent<ExamAnswerItemComponent>();
				if (component5 != null && !component5.CanChangeMount(unitByUID2, dropMount))
				{
					SendMountCorrection(connectionToClient, unitByUID, request.RequestID);
					return;
				}
			}
			if (unitByUID2 != null && dropMount.HaveValue && dropMount.MountingUID == unitByUID2.UID && !SeatInteractionUtility.CanInteract(unitByUID2, unitByUID))
			{
				SendMountCorrection(connectionToClient, unitByUID, request.RequestID, rejectedLeftoversDrop: false, flag3);
				return;
			}
		}
		MountingPointDataNet mountingPointDataNet2 = request.MountingPointDataNet;
		RoleData data = unitByUID.GetData<RoleData>();
		MountingPointDataNet mountingPointNet2 = data.NetData.MountingPointNet;
		MountingPointDataNet drawerReturnMount = data.NetData.DrawerReturnMount;
		bool flag8 = drawerReturnMount.HaveValue && mountingPointDataNet2.MountingUID == drawerReturnMount.MountingUID;
		if (flag8)
		{
			mountingPointDataNet2 = drawerReturnMount;
		}
		unitByUID.SetMountingPoint(mountingPointDataNet2, sendMsg: false);
		UnitMountingPointChange_S2C message = default;
		message.RequestID = request.RequestID;
		message.RequesterUID = (IsFromLocalHost(connectionToClient) ? request.LocalPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
		message.LocalPlayerUID = (flag8 ? 0 : message.RequesterUID);
		message.UnitUID = request.UnitUID;
		message.MountingPointDataNet = data.NetData.MountingPointNet;
		message.DrawerReturnMount = data.NetData.DrawerReturnMount;
		if (!IsFromLocalHost(connectionToClient) && mountingPointNet2.Matches(message.MountingPointDataNet) && drawerReturnMount.Matches(message.DrawerReturnMount))
		{
			connectionToClient.Send(message);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
	
		if (PortDllVm.HasHookMethod("OnUnitMountingPointChangeRequest")) PortDllVm.PostfixByMethod("OnUnitMountingPointChangeRequest", this, new object[] { connectionToClient, request }, null);}

	private static void SendMountCorrection(NetworkConnectionToClient connection, Unit unit, uint requestID, bool rejectedLeftoversDrop = false, bool rejectedBackpackPickup = false)
	{
		if (PortDllVm.HasHookMethod("SendMountCorrection")) PortDllVm.PrefixByMethod("SendMountCorrection", null, new object[] { connection, unit, requestID, rejectedLeftoversDrop });
		UnitDataNet netData = unit.GetData<RoleData>().NetData;
		MountingPointDataNet mountingPointNet = netData.MountingPointNet;
		Transform transform = unit.transform;
		SyncTransformComponet component = unit.GetComponent<SyncTransformComponet>();
		if (mountingPointNet.MountingUID == 0L && transform != null && (((unit.UnitSubType == EUnitSubType.Backpack || (unit.UnitSubType == EUnitSubType.Broom && mountingPointNet.UseLocalPose)) | rejectedLeftoversDrop | rejectedBackpackPickup) || (component != null && component.HasLeftoversDrop) || unit.GetComponent<IServerConsumedItem>() != null))
		{
			if (!mountingPointNet.HaveValue)
			{
				mountingPointNet.HaveValue = true;
				mountingPointNet.IsInteraction = netData.IsInteraction;
				mountingPointNet.LayerName = LayerMask.LayerToName(transform.gameObject.layer);
				mountingPointNet.IsKinematic = transform.TryGetComponent<Rigidbody>(out var component2) && component2.isKinematic;
				mountingPointNet.IsTrigger = transform.TryGetComponent<Collider>(out var component3) && component3.isTrigger;
				mountingPointNet.isSync = true;
			}
			mountingPointNet.UseLocalPose = true;
			mountingPointNet.LocalPosition = component?.LeftoversDropServerPose?.Position ?? transform.position;
			mountingPointNet.LocalRotation = component?.LeftoversDropServerPose?.Rotation ?? transform.eulerAngles;
			mountingPointNet.LocalScale = transform.lossyScale;
		}
		connection.Send(new UnitMountingPointChange_S2C
		{
			RequestID = requestID,
			RequesterUID = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection),
			LocalPlayerUID = 0uL,
			UnitUID = unit.UID,
			MountingPointDataNet = mountingPointNet,
			DrawerReturnMount = netData.DrawerReturnMount
		});
	
		if (PortDllVm.HasHookMethod("SendMountCorrection")) PortDllVm.PostfixByMethod("SendMountCorrection", null, new object[] { connection, unit, requestID, rejectedLeftoversDrop }, null);}

	public async void OnUnitCreateByMarkSyncMessageRequest(NetworkConnectionToClient connectionToClient, UnitCreateByMarkSyncMessageRequest_C2S request)
	{
		Room room = MonoSingletonT<RoomManager>.Instance.CurrentRoom;
		if (!IsCurrentConnection())
		{
			return;
		}
		UnitManager units = MonoSingletonT<UnitManager>.Instance;
		await UniTask.WaitUntil(() => !IsCurrentConnection() || units.syncUnitOver);
		if (!IsCurrentConnection())
		{
			return;
		}
		int num = NetworkMessages.MaxMessageSize(0);
		try
		{
			int num2 = 0;
			long num3 = 0L;
			int num4 = 0;
			foreach (var (message, num5) in SplitMarkedUnitSpawns(request.RequestId, units.MarkedUnitSpawns, num))
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connectionToClient, message);
				num2++;
				num3 += num5;
				num4 = Math.Max(num4, num5);
			}
			if (DebugUtil.IsLogEnabled)
			{
				DebugUtil.LogI($"[MarkedUnitSpawn] Sent request={request.RequestId} entries={units.MarkedUnitSpawns.Count} " + $"chunks={num2} bytes={num3} largestChunkBytes={num4} reliableLimit={num}");
			}
			mPendingUnitPoseCatchup.Add(connectionToClient);
		}
		catch (InvalidOperationException ex)
		{
			UnityEngine.Debug.LogError("场景标记单位同步失败：" + ex.Message);
			MonoSingletonT<RoomManager>.Instance.SendToClient(connectionToClient, new UnitCreateByMarkSyncMessageResponse_S2C
			{
				RequestId = request.RequestId,
				IsLast = true
			});
		}
		bool IsCurrentConnection()
		{
			if (connectionToClient != null && room != null && room == MonoSingletonT<RoomManager>.Instance.CurrentRoom && NetworkServer.connections.TryGetValue(connectionToClient.connectionId, out var value))
			{
				return value == connectionToClient;
			}
			return false;
		}
	}

	private void OnUnitPoseCatchup(NetworkConnectionToClient connection, UnitPoseCatchup_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUnitPoseCatchup")) PortDllVm.PrefixByMethod("OnUnitPoseCatchup", this, new object[] { connection, request });
		if (!mPendingUnitPoseCatchup.Remove(connection))
		{
			return;
		}
		ulong num = MonoSingletonT<RoomManager>.Instance.CurrentRoom?.GetPlayerUIDByConnection(connection) ?? 0;
		if (num == 0L || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && value.UID != num)
			{
				value.GetComponent<SyncTransformComponet>()?.SendCatchupPose(connection);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnUnitPoseCatchup")) PortDllVm.PostfixByMethod("OnUnitPoseCatchup", this, new object[] { connection, request }, null);}

	internal void ForgetUnitPoseCatchup(NetworkConnectionToClient connection)
	{
		if (PortDllVm.HasHookMethod("ForgetUnitPoseCatchup")) PortDllVm.PrefixByMethod("ForgetUnitPoseCatchup", this, new object[] { connection });
		mPendingUnitPoseCatchup.Remove(connection);
	
		if (PortDllVm.HasHookMethod("ForgetUnitPoseCatchup")) PortDllVm.PostfixByMethod("ForgetUnitPoseCatchup", this, new object[] { connection }, null);}

	[IteratorStateMachine(typeof(_003CSplitMarkedUnitSpawns_003Ed__156))]
	internal static IEnumerable<(UnitCreateByMarkSyncMessageResponse_S2C Chunk, int Bytes)> SplitMarkedUnitSpawns(uint requestId, IReadOnlyList<MarkedUnitSpawn> entries, int maxBytes)
	{
		//yield-return decompiler failed: Could not find currentField
		return new _003CSplitMarkedUnitSpawns_003Ed__156(-2)
		{
			_003C_003E3__requestId = requestId,
			_003C_003E3__entries = entries,
			_003C_003E3__maxBytes = maxBytes
		};
	}

	private void OnDrawerAddItemRequest(NetworkConnectionToClient connectionToClient, DrawerAddItemRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnDrawerAddItemRequest")) PortDllVm.PrefixByMethod("OnDrawerAddItemRequest", this, new object[] { connectionToClient, request });
		AddDrawerItemAndReplyAsync(connectionToClient, request).Forget();
	
		if (PortDllVm.HasHookMethod("OnDrawerAddItemRequest")) PortDllVm.PostfixByMethod("OnDrawerAddItemRequest", this, new object[] { connectionToClient, request }, null);}

	private async UniTask AddDrawerItemAndReplyAsync(NetworkConnectionToClient connectionToClient, DrawerAddItemRequest_C2S request)
	{
		ulong itemUID = 0uL;
		try
		{
			if (NetRuntime.IsServer && connectionToClient != null)
			{
				DrawerComponent drawerComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.drawerUID)?.GetComponent<DrawerComponent>();
				if (drawerComponent != null)
				{
					itemUID = (await drawerComponent.AddItemOnServerAsync(request.itemID, 0uL))?.UID ?? 0;
				}
			}
		}
		catch (Exception exception)
		{
			UnityEngine.Debug.LogException(exception);
		}
		if (NetworkServer.active && connectionToClient != null && NetworkServer.connections.TryGetValue(connectionToClient.connectionId, out var value) && value == connectionToClient)
		{
			MonoSingletonT<RoomManager>.Instance.SendToClient(connectionToClient, new DrawerAddItemResponse_S2C
			{
				drawerUID = request.drawerUID,
				requestID = request.requestID,
				itemUID = itemUID
			});
		}
	}

	public void OnDrawerStateMessageRequest(NetworkConnectionToClient connectionToClient, DrawerStateMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnDrawerStateMessageRequest")) PortDllVm.PrefixByMethod("OnDrawerStateMessageRequest", this, new object[] { connectionToClient, request });
		if (!IsFromLocalHost(connectionToClient))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
			DrawerComponent drawerComponent = unitByUID2?.GetComponent<DrawerComponent>();
			if (drawerComponent == null)
			{
				return;
			}
			if (!SeatInteractionUtility.CanInteract(unitByUID, unitByUID2) || (request.openState && (!unitByUID.IsStudent || !drawerComponent.CanPlayerInteract(unitByUID))))
			{
				connectionToClient.Send(new DrawerStateMessageResponse_S2C
				{
					unitUID = request.unitUID,
					openState = drawerComponent.openState,
					rejectedRequestID = request.requestID
				});
				return;
			}
			drawerComponent.OnResponseDrawerState(request.openState, unitByUID.UID);
		}
		DrawerStateMessageResponse_S2C message = new DrawerStateMessageResponse_S2C
		{
			unitUID = request.unitUID,
			openState = request.openState
		};
		if (IsFromLocalHost(connectionToClient))
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(message, connectionToClient, includeHost: false);
		}
	
		if (PortDllVm.HasHookMethod("OnDrawerStateMessageRequest")) PortDllVm.PostfixByMethod("OnDrawerStateMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnChairSittedMessageRequest(NetworkConnectionToClient connectionToClient, ChairSittedMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnChairSittedMessageRequest")) PortDllVm.PrefixByMethod("OnChairSittedMessageRequest", this, new object[] { connectionToClient, request });
		ulong num = (IsFromLocalHost(connectionToClient) ? request.playerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
		if (request.isSit && num != request.playerUID)
		{
			return;
		}
		if (request.isSit)
		{
			if (ChairComponent.IsClassFinishSitBlocked())
			{
				return;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.playerUID);
			if (unitByUID == null || unitByUID.IsDead || unitByUID.IsStun || unitByUID.IsOnBed || unitByUID.BodyActionsBlocked)
			{
				return;
			}
		}
		ChairSittedMessageResponse_S2C chairSittedMessageResponse_S2C = new ChairSittedMessageResponse_S2C
		{
			playerUID = request.playerUID,
			chairUID = request.chairUID,
			isSit = request.isSit
		};
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.chairUID);
		if (unitByUID2 == null)
		{
			return;
		}
		ChairComponent component = unitByUID2.GetComponent<ChairComponent>();
		if (component == null)
		{
			return;
		}
		if (component.isSitted && request.isSit)
		{
			Unit sitter = component.sitter;
			if (sitter == null || sitter.UID != num)
			{
				MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num), "Tips_PositionOccupied");
			}
		}
		else if (request.isSit || (component.sitter != null && (request.playerUID == 0L || component.sitter.UID == request.playerUID) && (IsFromLocalHost(connectionToClient) || component.sitter.UID == num)))
		{
			OnChairSittedMessageResponse(chairSittedMessageResponse_S2C);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(chairSittedMessageResponse_S2C);
		}
	
		if (PortDllVm.HasHookMethod("OnChairSittedMessageRequest")) PortDllVm.PostfixByMethod("OnChairSittedMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnBookStateChangeMessageRequest(NetworkConnectionToClient connectionToClient, BookStateChangeMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBookStateChangeMessageRequest")) PortDllVm.PrefixByMethod("OnBookStateChangeMessageRequest", this, new object[] { connectionToClient, request });
		BookComponent bookComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.bookUID)?.GetComponent<BookComponent>();
		if (bookComponent == null)
		{
			return;
		}
		ulong num = (IsFromLocalHost(connectionToClient) ? request.userUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		if (request.turnPage)
		{
			bool flag = request.requestID != 0 && bookComponent.TryTurnPage(unitByUID, request.expectedPage);
			BookStateChangeMessageResponse_S2C message = bookComponent.CreateState();
			message.turnPage = true;
			message.requestID = request.requestID;
			message.requesterUID = num;
			if (flag)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
			else if (!IsFromLocalHost(connectionToClient))
			{
				connectionToClient.Send(message);
			}
		}
		else if (!bookComponent.CanBeHeldBy(unitByUID))
		{
			if (!IsFromLocalHost(connectionToClient))
			{
				BookStateChangeMessageResponse_S2C message2 = bookComponent.CreateState();
				message2.requesterUID = num;
				message2.requestID = request.requestID;
				MonoSingletonT<RoomManager>.Instance.SendToClient(connectionToClient, message2);
			}
		}
		else
		{
			BookStateChangeMessageResponse_S2C bookStateChangeMessageResponse_S2C = bookComponent.CreateState();
			bookComponent.OnResponseChangeState(request.State, request.chairUID, request.isHeld ? num : 0);
			BookStateChangeMessageResponse_S2C message3 = bookComponent.CreateState();
			message3.requesterUID = num;
			message3.requestID = request.requestID;
			if (!IsFromLocalHost(connectionToClient) && message3.State == bookStateChangeMessageResponse_S2C.State && message3.holderUID == bookStateChangeMessageResponse_S2C.holderUID && message3.chairUID == bookStateChangeMessageResponse_S2C.chairUID && message3.subject == bookStateChangeMessageResponse_S2C.subject && message3.page == bookStateChangeMessageResponse_S2C.page && bookStateChangeMessageResponse_S2C.mount.Matches(message3.mount))
			{
				connectionToClient.Send(message3);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message3);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBookStateChangeMessageRequest")) PortDllVm.PostfixByMethod("OnBookStateChangeMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnUseItemMessageRequest(NetworkConnectionToClient connectionToClient, UseItemMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUseItemMessageRequest")) PortDllVm.PrefixByMethod("OnUseItemMessageRequest", this, new object[] { connectionToClient, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		if (unitByUID == null || unitByUID.GetComponent<IServerConsumedItem>() != null || unitByUID.GetComponent<ExamAnswerItemComponent>() != null || unitByUID.GetComponent<HotPotPlateComponent>() != null)
		{
			return;
		}
		FoodComponent component = unitByUID.GetComponent<FoodComponent>();
		UnitDataNet netData = unitByUID.GetData<RoleData>().NetData;
		UseItemMessageResponse_S2C useItemMessageResponse_S2C = new UseItemMessageResponse_S2C
		{
			itemUID = request.itemUID,
			foodBitesTaken = ((component != null) ? netData.FoodBitesTaken : 0)
		};
		if (IsFromLocalHost(connectionToClient))
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(useItemMessageResponse_S2C);
			return;
		}
		ulong num = 0uL;
		float num2 = 0f;
		if (component != null)
		{
			Item orDefault = Tables.TbItem.GetOrDefault(unitByUID.ID);
			if (orDefault == null || request.foodBitesTaken != netData.FoodBitesTaken + 1 || unitByUID.GetComponent<StudentItemComponent>() == null || netData.BananaPeeled || netData.ToiletFoodLeftovers || (float)netData.FoodBitesTaken >= orDefault.Durability)
			{
				return;
			}
			bool flag = MonoSingletonT<ClassroomManager>.Instance.currentFloor == 10;
			if (flag || component is ThrowablePeelFoodComponent)
			{
				num = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient);
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
				MountingPointDataNet mountingPointNet = netData.MountingPointNet;
				if (!unitByUID.isActived || unitByUID.IsDead || unitByUID2 == null || !unitByUID2.isActived || unitByUID2.IsDead || (flag && !unitByUID2.IsStudent) || !mountingPointNet.HaveValue || mountingPointNet.MountingUID != num || (component is ThrowablePeelFoodComponent && mountingPointNet.MountingPoint != EUnitPartType.HandPosition))
				{
					return;
				}
			}
			if (flag)
			{
				float durability = orDefault.Durability - (float)netData.FoodBitesTaken;
				num2 = component.GetBiteScore(durability);
			}
			useItemMessageResponse_S2C.foodBitesTaken++;
		}
		OnUseItemMessageResponse(useItemMessageResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(useItemMessageResponse_S2C, connectionToClient, includeHost: false);
		if (num2 != 0f)
		{
			MonoSingletonT<ClassroomManager>.Instance.AddTrickCount(num, num2);
		}
	
		if (PortDllVm.HasHookMethod("OnUseItemMessageRequest")) PortDllVm.PostfixByMethod("OnUseItemMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnUnitTeleportPositionMessageRequest(NetworkConnectionToClient connectionToClient, UnitTeleportPositionMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUnitTeleportPositionMessageRequest")) PortDllVm.PrefixByMethod("OnUnitTeleportPositionMessageRequest", this, new object[] { connectionToClient, request });
		UnitTeleportPositionMessageResponse_S2C unitTeleportPositionMessageResponse_S2C = new UnitTeleportPositionMessageResponse_S2C
		{
			unitUID = request.unitUID,
			position = request.position,
			rotation = request.rotation,
			floor = request.floor
		};
		OnUnitTeleportPositionMessageResponse(unitTeleportPositionMessageResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitTeleportPositionMessageResponse_S2C);
	
		if (PortDllVm.HasHookMethod("OnUnitTeleportPositionMessageRequest")) PortDllVm.PostfixByMethod("OnUnitTeleportPositionMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnUnitAddForceMessageRequest(NetworkConnectionToClient connectionToClient, UnitAddForceMessageRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnUnitAddForceMessageRequest")) PortDllVm.PrefixByMethod("OnUnitAddForceMessageRequest", this, new object[] { connectionToClient, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
		if (request.isThrow)
		{
			ExamAnswerItemComponent examAnswerItemComponent = unitByUID?.GetComponent<ExamAnswerItemComponent>();
			if (examAnswerItemComponent != null)
			{
				ulong num = (IsFromLocalHost(connectionToClient) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
				if (request.throwerUID != num || !examAnswerItemComponent.AcceptThrowFrom(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num)))
				{
					return;
				}
			}
		}
		if (unitByUID == null)
		{
			return;
		}
		HotPotPlateComponent component = unitByUID.GetComponent<HotPotPlateComponent>();
		if (component != null && component.IsInFlight)
		{
			return;
		}
		if (unitByUID.GetData<RoleData>().NetData.DrawerReturnMount.HaveValue)
		{
			StudentItemComponent component2 = unitByUID.GetComponent<StudentItemComponent>();
			if (component2 != null)
			{
				ulong uID = (IsFromLocalHost(connectionToClient) ? request.throwerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
				if (!component2.AcceptReleasedForce(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID)))
				{
					return;
				}
			}
		}
		ApplyUnitForce(connectionToClient, unitByUID, request);
	}

	internal void ApplyForcedDrop(Unit unit, Vector3 lateralVelocity)
	{
		ApplyUnitForce(null, unit, new UnitAddForceMessageRequest_C2S
		{
			unitUID = unit.UID,
			startPos = unit.Position,
			force = Vector3.up * 5f + lateralVelocity,
			forceMode = ForceMode.VelocityChange
		});
	}

	private void ApplyUnitForce(NetworkConnectionToClient connectionToClient, Unit unit, UnitAddForceMessageRequest_C2S request)
	{
		ForceComponent component = unit.GetComponent<ForceComponent>();
		if (component == null)
		{
			return;
		}
		SyncTransformComponet component2 = unit.GetComponent<SyncTransformComponet>();
		component2.SetStopSyncState(isStop: false);
		uint flightId = 0u;
		if (request.isThrow)
		{
			ulong num = (IsFromLocalHost(connectionToClient) ? request.throwerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
			if (num != 0L && num == request.throwerUID)
			{
				unit.GetComponent<StudentItemComponent>()?.RecordRefillCooldownOnThrow(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num));
			}
			unit.ClearMountingPos(resetScale: true, sendMsg: false);
			unit.GetComponent<StudentItemComponent>()?.ApplyThrown();
			component.IgnoreThrowerCollisions(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.throwerUID));
			unit.GetComponent<ThrowablePeelFoodComponent>()?.ApplyThrown();
			if (unit.GetComponent<BananaComponent>() != null)
			{
				ulong throwerUID = ((connectionToClient == null || connectionToClient == NetworkServer.localConnection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
				MonoSingletonT<SteamAchievementManager>.Instance.RecordServerBananaThrown(unit.UID, throwerUID);
			}
			flightId = component2.BeginFastThrow(request.startPos, request.force, request.forceMode);
			if (unit.GetComponent<ExamAnswerItemComponent>() != null)
			{
				MsgCenter.Broadcast(MsgID.OnItemUseCompleted, unit.UID, request.throwerUID);
			}
		}
		if (unit.isLocal)
		{
			unit.SetPosition(request.startPos);
			if (component.rigidBody != null)
			{
				component.rigidBody.position = request.startPos;
			}
			component.AddForce(request.force, request.forceMode);
		}
		if (!unit.isLocal || request.predictionId != 0 || request.isThrow)
		{
			UnitAddForceMessageResponse_S2C message = new UnitAddForceMessageResponse_S2C
			{
				isThrow = request.isThrow,
				throwerUID = request.throwerUID,
				predictionId = request.predictionId,
				flightId = flightId,
				serverTick = NetRuntime.GetServerTick(),
				force = request.force,
				forceMode = request.forceMode,
				startPos = request.startPos,
				unitUID = request.unitUID
			};
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
	
		if (PortDllVm.HasHookMethod("OnUnitAddForceMessageRequest")) PortDllVm.PostfixByMethod("OnUnitAddForceMessageRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnBubbleGumScaleRequest(NetworkConnectionToClient connectionToClient, BubbleGumScaleRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBubbleGumScaleRequest")) PortDllVm.PrefixByMethod("OnBubbleGumScaleRequest", this, new object[] { connectionToClient, request });
		BubbleGumScaleResponse_C2S bubbleGumScaleResponse_C2S = new BubbleGumScaleResponse_C2S
		{
			unitUID = request.unitUID,
			curScale = request.curScale
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(bubbleGumScaleResponse_C2S, connectionToClient, includeHost: false);
		if (!IsFromLocalHost(connectionToClient))
		{
			OnBubbleGumScaleResponse(bubbleGumScaleResponse_C2S);
		}
	
		if (PortDllVm.HasHookMethod("OnBubbleGumScaleRequest")) PortDllVm.PostfixByMethod("OnBubbleGumScaleRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnBubbleInMouseRequest(NetworkConnectionToClient connectionToClient, BubbleInMouseRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBubbleInMouseRequest")) PortDllVm.PrefixByMethod("OnBubbleInMouseRequest", this, new object[] { connectionToClient, request });
		BubbleInMouseResponse_S2C bubbleInMouseResponse_S2C = new BubbleInMouseResponse_S2C
		{
			unitUID = request.unitUID
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(bubbleInMouseResponse_S2C, connectionToClient, includeHost: false);
		if (!IsFromLocalHost(connectionToClient))
		{
			OnBubbleInMouseResponse(bubbleInMouseResponse_S2C);
		}
	
		if (PortDllVm.HasHookMethod("OnBubbleInMouseRequest")) PortDllVm.PostfixByMethod("OnBubbleInMouseRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnSpawnFxSyncRequest(NetworkConnectionToClient connectionToClient, SpawnFxSyncRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSpawnFxSyncRequest")) PortDllVm.PrefixByMethod("OnSpawnFxSyncRequest", this, new object[] { connectionToClient, request });
		SpawnFxSyncResponse_S2C message = new SpawnFxSyncResponse_S2C
		{
			EffectId = request.EffectId,
			CreaterUID = request.CreaterUID,
			Power = request.Power,
			BornPosition = request.BornPosition,
			BornRotation = request.BornRotation
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAll(message);
	
		if (PortDllVm.HasHookMethod("OnSpawnFxSyncRequest")) PortDllVm.PostfixByMethod("OnSpawnFxSyncRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnRecycleFxSyncRequest(NetworkConnectionToClient connectionToClient, RecycleFxSyncRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnRecycleFxSyncRequest")) PortDllVm.PrefixByMethod("OnRecycleFxSyncRequest", this, new object[] { connectionToClient, request });
		RecycleFxSyncResponse_S2C message = new RecycleFxSyncResponse_S2C
		{
			CfgID = request.CfgID,
			OwerUID = request.OwerUID
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAll(message);
	
		if (PortDllVm.HasHookMethod("OnRecycleFxSyncRequest")) PortDllVm.PostfixByMethod("OnRecycleFxSyncRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnSpawnFxEffectRequest(NetworkConnectionToClient connectionToClient, SpawnFxEffectRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSpawnFxEffectRequest")) PortDllVm.PrefixByMethod("OnSpawnFxEffectRequest", this, new object[] { connectionToClient, request });
		if (request.EffectId == 100005)
		{
			ulong num = ((connectionToClient == NetworkServer.localConnection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
			if (num == 0L || request.FromUID != num || !request.flashTiming.IsValid)
			{
				return;
			}
		}
		SpawnFxEffectResponse_S2C message = new SpawnFxEffectResponse_S2C
		{
			FromUID = request.FromUID,
			EffectId = request.EffectId,
			Power = request.Power,
			BornPosition = request.BornPosition,
			Offset = request.Offset,
			duration = request.duration,
			PartType = request.PartType,
			flashTiming = request.flashTiming
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAll(message);
	
		if (PortDllVm.HasHookMethod("OnSpawnFxEffectRequest")) PortDllVm.PostfixByMethod("OnSpawnFxEffectRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnRecycleFxEffectRequest(NetworkConnectionToClient connectionToClient, RecycleFxEffectRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnRecycleFxEffectRequest")) PortDllVm.PrefixByMethod("OnRecycleFxEffectRequest", this, new object[] { connectionToClient, request });
		RecycleFxEffectResponse_S2C message = new RecycleFxEffectResponse_S2C
		{
			EffectId = request.EffectId,
			FromUID = request.FromUID
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAll(message);
	
		if (PortDllVm.HasHookMethod("OnRecycleFxEffectRequest")) PortDllVm.PostfixByMethod("OnRecycleFxEffectRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnCorridorReturn(NetworkConnectionToClient connectionToClient, CorridorReturn_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnCorridorReturn")) PortDllVm.PrefixByMethod("OnCorridorReturn", this, new object[] { connectionToClient, request });
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || (connectionToClient != null && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient) != request.playerUID))
		{
			return;
		}
		CorridorReturnComponent corridorReturnComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.playerUID)?.GetComponent<CorridorReturnComponent>();
		if (corridorReturnComponent != null)
		{
			CorridorReturn_S2C returnResult = corridorReturnComponent.GetReturnResult();
			CorridorReturnComponent.ApplyReturn(returnResult);
			if (returnResult.success)
			{
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(returnResult);
			}
			else if (connectionToClient != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connectionToClient, returnResult);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnCorridorReturn")) PortDllVm.PostfixByMethod("OnCorridorReturn", this, new object[] { connectionToClient, request }, null);}

	private void OnBananaStep(NetworkConnectionToClient connection, BananaStep_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBananaStep")) PortDllVm.PrefixByMethod("OnBananaStep", this, new object[] { connection, request });
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID)?.GetComponent<ThrowablePeelFoodComponent>())?.TryConsume(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUIDByConnection), request.version);
	
		if (PortDllVm.HasHookMethod("OnBananaStep")) PortDllVm.PostfixByMethod("OnBananaStep", this, new object[] { connection, request }, null);}

	public void OnBananaPeel(NetworkConnectionToClient connectionToClient, BananaPeel_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnBananaPeel")) PortDllVm.PrefixByMethod("OnBananaPeel", this, new object[] { connectionToClient, request });
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || (connectionToClient != null && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient) != request.userUID))
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.userUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		if (unitByUID != null && unitByUID.isActived && unitByUID2 != null && unitByUID2.isActived)
		{
			ThrowablePeelFoodComponent component = unitByUID2.GetComponent<ThrowablePeelFoodComponent>();
			MountingPointDataNet mountingPointNet = unitByUID2.GetData<RoleData>().NetData.MountingPointNet;
			if (component != null && mountingPointNet.HaveValue && mountingPointNet.MountingUID == unitByUID.UID && mountingPointNet.MountingPoint == EUnitPartType.HandPosition)
			{
				component.ApplyPeel();
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new BananaPeeled_S2C
				{
					itemUID = unitByUID2.UID
				});
			}
		}
	
		if (PortDllVm.HasHookMethod("OnBananaPeel")) PortDllVm.PostfixByMethod("OnBananaPeel", this, new object[] { connectionToClient, request }, null);}

	internal void OnInkThrow(NetworkConnectionToClient connectionToClient, InkThrow_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnInkThrow")) PortDllVm.PrefixByMethod("OnInkThrow", this, new object[] { connectionToClient, request });
		ulong num = (IsFromLocalHost(connectionToClient) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || num == 0L || num != request.userUID)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		if (unitByUID != null && unitByUID.isActived && !unitByUID.IsDead && unitByUID.isPlayer && unitByUID.IsStudent && !(unitByUID.transform == null) && unitByUID2 != null && unitByUID2.isActived && !(unitByUID2.transform == null) && unitByUID2.GetData<RoleData>().NetData.MountingPointNet.MountingUID == num && (request.start - unitByUID.transform.position).sqrMagnitude <= 100f)
		{
			InkComponent component = unitByUID2.GetComponent<InkComponent>();
			if (component != null)
			{
				unitByUID2.GetComponent<StudentItemComponent>()?.RecordRefillCooldownOnThrow(unitByUID);
				component.StartServerFlight(unitByUID, request);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnInkThrow")) PortDllVm.PostfixByMethod("OnInkThrow", this, new object[] { connectionToClient, request }, null);}

	private void OnInkPose(NetworkConnectionToClient connection, InkPoseMessage pose)
	{
		if (PortDllVm.HasHookMethod("OnInkPose")) PortDllVm.PrefixByMethod("OnInkPose", this, new object[] { connection, pose });
		ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		InkComponent obj = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(pose.itemUID)?.GetComponent<InkComponent>();
		if (obj != null && obj.AcceptServerPose(playerUIDByConnection, pose))
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(pose, connection, includeHost: false, 1);
		}
	
		if (PortDllVm.HasHookMethod("OnInkPose")) PortDllVm.PostfixByMethod("OnInkPose", this, new object[] { connection, pose }, null);}

	internal void OnInkHit(NetworkConnectionToClient connection, InkHitMessage hit)
	{
		if (PortDllVm.HasHookMethod("OnInkHit")) PortDllVm.PrefixByMethod("OnInkHit", this, new object[] { connection, hit });
		ulong sender = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		InkComponent obj = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(hit.itemUID)?.GetComponent<InkComponent>();
		if (obj != null && obj.TryRelayHit(sender, hit))
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(hit, connection, includeHost: false);
			InkComponent.ApplyHit(hit);
		}
	
		if (PortDllVm.HasHookMethod("OnInkHit")) PortDllVm.PostfixByMethod("OnInkHit", this, new object[] { connection, hit }, null);}

	private void OnFlashbangThrow(NetworkConnectionToClient connectionToClient, FlashbangThrow_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnFlashbangThrow")) PortDllVm.PrefixByMethod("OnFlashbangThrow", this, new object[] { connectionToClient, request });
		if (MonoSingletonT<NetManager>.Instance.IsHost() && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient) == request.userUID)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.userUID);
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
			if (unitByUID != null && unitByUID.isActived && unitByUID.isPlayer && unitByUID.IsStudent && unitByUID2 != null && unitByUID2.isActived)
			{
				unitByUID2.GetComponent<FlashbangComponent>()?.StartFuse(unitByUID.UID);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnFlashbangThrow")) PortDllVm.PostfixByMethod("OnFlashbangThrow", this, new object[] { connectionToClient, request }, null);}

	private void OnFlashbangBlinded(NetworkConnectionToClient connection, FlashbangBlinded_C2S message)
	{
		if (PortDllVm.HasHookMethod("OnFlashbangBlinded")) PortDllVm.PrefixByMethod("OnFlashbangBlinded", this, new object[] { connection, message });
		ulong teacherUID = ((connection == NetworkServer.localConnection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		MonoSingletonT<SteamAchievementManager>.Instance.RecordServerFlashBlind(message.achievementToken, teacherUID);
	
		if (PortDllVm.HasHookMethod("OnFlashbangBlinded")) PortDllVm.PostfixByMethod("OnFlashbangBlinded", this, new object[] { connection, message }, null);}

	public void OnSmokeActiveRequest(NetworkConnectionToClient connectionToClient, SmokeActiveRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSmokeActiveRequest")) PortDllVm.PrefixByMethod("OnSmokeActiveRequest", this, new object[] { connectionToClient, request });
		SmokeActiveResponse_S2C smokeActiveResponse_S2C = new SmokeActiveResponse_S2C
		{
			unitUID = request.unitUID
		};
		OnSmokeActiveResponse(smokeActiveResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(smokeActiveResponse_S2C);
	
		if (PortDllVm.HasHookMethod("OnSmokeActiveRequest")) PortDllVm.PostfixByMethod("OnSmokeActiveRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnItemUseCompleted(NetworkConnectionToClient connectionToClient, ItemUseCompleted_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnItemUseCompleted")) PortDllVm.PrefixByMethod("OnItemUseCompleted", this, new object[] { connectionToClient, request });
		if (MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID)?.GetComponent<ExamAnswerItemComponent>() == null && MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID)?.GetComponent<HotPotPlateComponent>() == null && MonoSingletonT<NetManager>.Instance.IsHost() && (connectionToClient == null || MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient) == request.userUID))
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.userUID);
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
			StudentItemComponent studentItemComponent = unitByUID2?.GetComponent<StudentItemComponent>();
			if (unitByUID != null && unitByUID.isActived && !unitByUID.IsDead && unitByUID2 != null && unitByUID2.isActived && studentItemComponent != null && (unitByUID2.GetComponent<IServerConsumedItem>() == null || (IsFromLocalHost(connectionToClient) && !(unitByUID2.GetData<ItemData>().CurrentDurability > 0f))))
			{
				studentItemComponent.RecordRefillCooldownOnUse(unitByUID);
				MsgCenter.Broadcast(MsgID.OnItemUseCompleted, request.itemUID, request.userUID);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnItemUseCompleted")) PortDllVm.PostfixByMethod("OnItemUseCompleted", this, new object[] { connectionToClient, request }, null);}

	public void OnFoodOpenRequest(NetworkConnectionToClient connectionToClient, FoodOpenRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnFoodOpenRequest")) PortDllVm.PrefixByMethod("OnFoodOpenRequest", this, new object[] { connectionToClient, request });
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || (connectionToClient != null && MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient) != request.userUID))
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.userUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		if (unitByUID == null || !unitByUID.isActived || unitByUID.IsDead || !unitByUID.IsStudent || unitByUID2 == null || !unitByUID2.isActived)
		{
			return;
		}
		FoodComponent component = unitByUID2.GetComponent<FoodComponent>();
		if (component != null)
		{
			MountingPointDataNet mountingPointNet = unitByUID2.GetData<RoleData>().NetData.MountingPointNet;
			if (mountingPointNet.HaveValue && mountingPointNet.MountingUID == unitByUID.UID)
			{
				component.ApplyOpened();
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new FoodOpened_S2C
				{
					itemUID = unitByUID2.UID
				});
			}
		}
	
		if (PortDllVm.HasHookMethod("OnFoodOpenRequest")) PortDllVm.PostfixByMethod("OnFoodOpenRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnTeacherBookReadingRequest(NetworkConnectionToClient connectionToClient, TeacherBookReadingRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnTeacherBookReadingRequest")) PortDllVm.PrefixByMethod("OnTeacherBookReadingRequest", this, new object[] { connectionToClient, request });
		TeacherBookReadingResponse_S2C teacherBookReadingResponse_S2C = new TeacherBookReadingResponse_S2C
		{
			unitUID = request.unitUID,
			isReading = request.isReading
		};
		OnTeacherBookReadingResponse(teacherBookReadingResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(teacherBookReadingResponse_S2C, connectionToClient, includeHost: false);
	
		if (PortDllVm.HasHookMethod("OnTeacherBookReadingRequest")) PortDllVm.PostfixByMethod("OnTeacherBookReadingRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnChalkHitRequest(NetworkConnectionToClient connectionToClient, ChalkHitRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnChalkHitRequest")) PortDllVm.PrefixByMethod("OnChalkHitRequest", this, new object[] { connectionToClient, request });
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || (request.StunType != EStunType.Chalk && request.StunType != EStunType.Sword))
		{
			return;
		}
		ulong num = ((connectionToClient == null || connectionToClient == NetworkServer.localConnection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient));
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.TeacherUID);
		if (unitByUID == null || !unitByUID.IsTeacher || num != request.TeacherUID)
		{
			return;
		}
		if (request.StunType == EStunType.Chalk)
		{
			ConfirmChalkImpact(unitByUID, request);
			return;
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		if (unitByUID2 != null && !unitByUID2.IsTeacher)
		{
			float sqrMagnitude = (unitByUID2.Position - request.Position).sqrMagnitude;
			if (!(sqrMagnitude <= 9f))
			{
				UnityEngine.Debug.LogWarning($"近战命中位置校验失败：目标UID={request.UnitUID}，距离={Mathf.Sqrt(sqrMagnitude)}，允许距离=3");
			}
			else
			{
				unitByUID2.GetComponent<StudentStunComponent>()?.GetStun(EStunType.Sword, request.HorizontalSlashStunReduction);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnChalkHitRequest")) PortDllVm.PostfixByMethod("OnChalkHitRequest", this, new object[] { connectionToClient, request }, null);}

	private void ConfirmChalkImpact(Unit teacher, ChalkHitRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("ConfirmChalkImpact")) PortDllVm.PrefixByMethod("ConfirmChalkImpact", this, new object[] { teacher, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ChalkUID);
		ProjectileComponent projectileComponent = unitByUID?.GetComponent<ProjectileComponent>();
		if (projectileComponent == null || unitByUID.backNextFrame || projectileComponent.netData.CreaterUID != teacher.UID || !SphereSweep.IsFinite(request.Position))
		{
			return;
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		ulong num = ((unitByUID2 != null && unitByUID2.IsStudent) ? unitByUID2.UID : 0);
		DroneComponent droneComponent = null;
		if (request.UnitUID != 0L && num == 0L)
		{
			droneComponent = unitByUID2?.GetComponent<DroneComponent>();
			if (droneComponent == null || !droneComponent.IsFlying || droneComponent.PilotUID == teacher.UID)
			{
				OnUnitDestroyMessageRequest(null, new UnitDestroyMessageRequest_C2S
				{
					unitUID = unitByUID.UID,
					nextFrameBack = true
				});
				return;
			}
		}
		unitByUID.BackNextFrame();
		droneComponent?.Hit(teacher.UID);
		ChalkHitConfirmed_S2C chalkHitConfirmed_S2C = new ChalkHitConfirmed_S2C
		{
			ChalkUID = unitByUID.UID,
			UnitUID = num,
			Position = request.Position,
			PlayerUID = teacher.UID,
			SteamID = teacher.GetData<RoleData>().NetData.SteamID
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(chalkHitConfirmed_S2C);
		OnChalkHitConfirmed(chalkHitConfirmed_S2C);
	
		if (PortDllVm.HasHookMethod("ConfirmChalkImpact")) PortDllVm.PostfixByMethod("ConfirmChalkImpact", this, new object[] { teacher, request }, null);}

	public void OnStudentGetStunRequest(NetworkConnectionToClient connectionToClient, StudentGetStunRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnStudentGetStunRequest")) PortDllVm.PrefixByMethod("OnStudentGetStunRequest", this, new object[] { connectionToClient, request });
		StudentGetStunResponse_S2C studentGetStunResponse_S2C = new StudentGetStunResponse_S2C
		{
			unitUID = request.unitUID,
			isStun = request.isStun,
			stunType = request.stunType
		};
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(studentGetStunResponse_S2C, connectionToClient, includeHost: false);
		OnStudentGetStunResponse(studentGetStunResponse_S2C);
	
		if (PortDllVm.HasHookMethod("OnStudentGetStunRequest")) PortDllVm.PostfixByMethod("OnStudentGetStunRequest", this, new object[] { connectionToClient, request }, null);}

	private void OnPhoneLightStateRequest(NetworkConnectionToClient connectionToClient, PhoneLightStateRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnPhoneLightStateRequest")) PortDllVm.PrefixByMethod("OnPhoneLightStateRequest", this, new object[] { connectionToClient, request });
		if (!NetRuntime.IsServer || connectionToClient == null || request.HolderUID == 0L || MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient) != request.HolderUID)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.UnitUID);
		PhoneComponent phoneComponent = unitByUID?.GetComponent<PhoneComponent>();
		if (phoneComponent == null)
		{
			return;
		}
		MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
		int num;
		if (request.RequestID != 0)
		{
			if (!request.Active)
			{
				num = ((phoneComponent.LightHolderUID == request.HolderUID) ? 1 : 0);
			}
			else
			{
				if (mountingPointNet.MountingUID != request.HolderUID)
				{
					num = 0;
					goto IL_00ab;
				}
				num = ((mountingPointNet.MountingPoint == EUnitPartType.HandPosition) ? 1 : 0);
			}
			if (num != 0)
			{
				phoneComponent.ApplyLightState(request.Active, request.HolderUID);
			}
		}
		else
		{
			num = 0;
		}
		goto IL_00ab;
		IL_00ab:
		PhoneLightStateResponse_S2C message = new PhoneLightStateResponse_S2C
		{
			UnitUID = request.UnitUID,
			HolderUID = phoneComponent.LightHolderUID,
			RequesterUID = request.HolderUID,
			RequestID = request.RequestID,
			Active = (phoneComponent.LightHolderUID != 0)
		};
		if (num != 0)
		{
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
		}
		else
		{
			connectionToClient.Send(message);
		}
	
		if (PortDllVm.HasHookMethod("OnPhoneLightStateRequest")) PortDllVm.PostfixByMethod("OnPhoneLightStateRequest", this, new object[] { connectionToClient, request }, null);}

	public void OnSportsEquipmentRequest(NetworkConnectionToClient connection, SportsEquipmentRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSportsEquipmentRequest")) PortDllVm.PrefixByMethod("OnSportsEquipmentRequest", this, new object[] { connection, request });
		if (!NetRuntime.IsServer || MonoSingletonT<RoomManager>.Instance.CurrentRoom == null)
		{
			return;
		}
		SportsEquipmentComponent sportsEquipmentComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.equipmentUID)?.GetComponent<SportsEquipmentComponent>();
		ulong num = (IsFromLocalHost(connection) ? request.playerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		if (num != request.playerUID)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		if (sportsEquipmentComponent != null && !sportsEquipmentComponent.Execute(unitByUID, request))
		{
			if (request.enter && sportsEquipmentComponent.OccupantUID != 0L && sportsEquipmentComponent.OccupantUID != num)
			{
				MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(unitByUID, "Tips_PositionOccupied");
			}
			if (connection != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, sportsEquipmentComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnSportsEquipmentRequest")) PortDllVm.PostfixByMethod("OnSportsEquipmentRequest", this, new object[] { connection, request }, null);}

	private void OnSportsEquipmentQuery(NetworkConnectionToClient connection, SportsEquipmentQuery_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnSportsEquipmentQuery")) PortDllVm.PrefixByMethod("OnSportsEquipmentQuery", this, new object[] { connection, request });
		if (NetRuntime.IsServer && connection != null)
		{
			SportsEquipmentComponent sportsEquipmentComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.equipmentUID)?.GetComponent<SportsEquipmentComponent>();
			if (sportsEquipmentComponent != null)
			{
				MonoSingletonT<RoomManager>.Instance.SendToClient(connection, sportsEquipmentComponent.CreateState());
			}
		}
	
		if (PortDllVm.HasHookMethod("OnSportsEquipmentQuery")) PortDllVm.PostfixByMethod("OnSportsEquipmentQuery", this, new object[] { connection, request }, null);}

	private void OnSportsEquipmentState(SportsEquipmentState_S2C state)
	{
		if (PortDllVm.HasHookMethod("OnSportsEquipmentState")) PortDllVm.PrefixByMethod("OnSportsEquipmentState", this, new object[] { state });
		if (!NetRuntime.IsServer)
		{
			MonoSingletonT<UnitManager>.Instance.GetUnitByUID(state.equipmentUID)?.GetComponent<SportsEquipmentComponent>()?.Apply(state);
		}
	
		if (PortDllVm.HasHookMethod("OnSportsEquipmentState")) PortDllVm.PostfixByMethod("OnSportsEquipmentState", this, new object[] { state }, null);}

	public void OnStudentCrawlRequest(NetworkConnectionToClient connectionToClient, StudentCrawlRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnStudentCrawlRequest")) PortDllVm.PrefixByMethod("OnStudentCrawlRequest", this, new object[] { connectionToClient, request });
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		if (connectionToClient != null)
		{
			ulong playerUIDByConnection = MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connectionToClient);
			if (playerUIDByConnection == 0L || playerUIDByConnection != request.unitUID)
			{
				return;
			}
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
		StudentCrawlComponent studentCrawlComponent = unitByUID?.GetComponent<StudentCrawlComponent>();
		if (unitByUID != null && unitByUID.isActived && unitByUID.IsStudent && studentCrawlComponent != null)
		{
			bool flag = studentCrawlComponent.CanEnterCrawl();
			bool flag2 = request.crawling & flag;
			if (!request.hasStandUpPosition || SphereSweep.IsFinite(request.standUpPosition))
			{
				StudentCrawlResponse_S2C studentCrawlResponse_S2C = new StudentCrawlResponse_S2C
				{
					unitUID = request.unitUID,
					crawling = flag2,
					hasStandUpPosition = ((request.hasStandUpPosition && !flag2) & flag),
					standUpPosition = request.standUpPosition
				};
				OnStudentCrawlResponse(studentCrawlResponse_S2C);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(studentCrawlResponse_S2C, connectionToClient, includeHost: false);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnStudentCrawlRequest")) PortDllVm.PostfixByMethod("OnStudentCrawlRequest", this, new object[] { connectionToClient, request }, null);}

	private void OnStudentCrawlResponse(StudentCrawlResponse_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnStudentCrawlResponse")) PortDllVm.PrefixByMethod("OnStudentCrawlResponse", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
		StudentCrawlComponent studentCrawlComponent = unitByUID?.GetComponent<StudentCrawlComponent>();
		if (unitByUID != null && unitByUID.isActived)
		{
			studentCrawlComponent?.ApplyServerCrawling(response);
		}
	
		if (PortDllVm.HasHookMethod("OnStudentCrawlResponse")) PortDllVm.PostfixByMethod("OnStudentCrawlResponse", this, new object[] { response }, null);}

	private static ulong GetTaserSender(NetworkConnectionToClient connection)
	{
		if (PortDllVm.HasHookMethod("GetTaserSender")) PortDllVm.PrefixByMethod("GetTaserSender", null, new object[] { connection });
		if (!IsFromLocalHost(connection))
		{
			return MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection);
		}
		return MonoSingletonT<UnitManager>.Instance.localPlayerUID;
	}

	public void OnTaserFire(NetworkConnectionToClient connection, TaserFire_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnTaserFire")) PortDllVm.PrefixByMethod("OnTaserFire", this, new object[] { connection, request });
		if (!NetRuntime.IsServer)
		{
			return;
		}
		ulong taserSender = GetTaserSender(connection);
		TaserFired_S2C shot = request.shot;
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		double unscaledTimeAsDouble = Time.unscaledTimeAsDouble;
		foreach (KeyValuePair<ulong, (ulong, float, int, EClassroomState, double)> taserShot in taserShots)
		{
			if (taserShot.Value.Item3 != instance.currentFloor || taserShot.Value.Item4 != instance.curState || taserShot.Value.Item5 < unscaledTimeAsDouble)
			{
				staleTaserShots.Add(taserShot.Key);
			}
		}
		foreach (ulong staleTaserShot in staleTaserShots)
		{
			taserShots.Remove(staleTaserShot);
		}
		staleTaserShots.Clear();
		if (taserShots.ContainsKey(shot.itemUID))
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(taserSender);
		TaserComponent taserComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(shot.itemUID)?.GetComponent<TaserComponent>();
		if (!IsValidTaserShot(shot) || taserComponent == null || !taserComponent.TryConsumeShot(unitByUID))
		{
			if (!IsFromLocalHost(connection))
			{
				connection.Send(new TaserFired_S2C
				{
					itemUID = shot.itemUID,
					userUID = taserSender
				});
			}
		}
		else
		{
			shot.accepted = true;
			shot.userUID = taserSender;
			taserShots.Add(shot.itemUID, (taserSender, shot.stunDuration, instance.currentFloor, instance.curState, unscaledTimeAsDouble + (double)(shot.range / shot.speed) + 30.0));
			TaserProjectile.ApplyFire(shot);
			MonoSingletonT<RoomManager>.Instance.BroadcastToAllExcept(shot, connection, includeHost: false);
			taserComponent.CompleteShot(unitByUID);
		}
	
		if (PortDllVm.HasHookMethod("OnTaserFire")) PortDllVm.PostfixByMethod("OnTaserFire", this, new object[] { connection, request }, null);}

	private static bool IsValidTaserShot(TaserFired_S2C shot)
	{
		if (PortDllVm.HasHookMethod("IsValidTaserShot")) PortDllVm.PrefixByMethod("IsValidTaserShot", null, new object[] { shot });
		if (SphereSweep.IsFinite(shot.origin) && SphereSweep.IsFinite(shot.direction) && shot.direction.sqrMagnitude > 0.01f && shot.speed > 0f && shot.speed <= 200f && shot.range > 0f && shot.range <= 100f && shot.radius > 0f && shot.radius <= 0.2f && shot.stunDuration > 0f)
		{
			return !float.IsInfinity(shot.stunDuration);
		}
		return false;
	}

	public void OnTaserImpact(NetworkConnectionToClient connection, TaserImpact_C2S impact)
	{
		if (PortDllVm.HasHookMethod("OnTaserImpact")) PortDllVm.PrefixByMethod("OnTaserImpact", this, new object[] { connection, impact });
		if (!NetRuntime.IsServer || !taserShots.TryGetValue(impact.itemUID, out (ulong, float, int, EClassroomState, double) value) || value.Item1 != GetTaserSender(connection) || !SphereSweep.IsFinite(impact.position))
		{
			return;
		}
		taserShots.Remove(impact.itemUID);
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (value.Item3 != instance.currentFloor || value.Item4 != instance.curState || value.Item5 < Time.unscaledTimeAsDouble)
		{
			return;
		}
		float stunDuration = 0f;
		if (impact.collided)
		{
			if (impact.droneToken != 0L)
			{
				MonoSingletonT<UnitManager>.Instance.GetUnitByUID(impact.dronePilotUID)?.GetComponent<PlayerDroneComponent>()?.ApplyReportedHit(impact.droneToken, value.Item1);
			}
			if (TaserProjectile.TryStun(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(impact.targetUID), value.Item2))
			{
				stunDuration = value.Item2;
			}
		}
		TaserHit_S2C message = new TaserHit_S2C
		{
			itemUID = impact.itemUID,
			userUID = value.Item1,
			targetUID = impact.targetUID,
			position = impact.position,
			collided = impact.collided,
			stunDuration = stunDuration
		};
		TaserProjectile.ApplyHit(message);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
	
		if (PortDllVm.HasHookMethod("OnTaserImpact")) PortDllVm.PostfixByMethod("OnTaserImpact", this, new object[] { connection, impact }, null);}

	private void ClearTaserShots()
	{
		if (PortDllVm.HasHookMethod("ClearTaserShots")) PortDllVm.PrefixByMethod("ClearTaserShots", this, null);
		taserShots.Clear();
	
		if (PortDllVm.HasHookMethod("ClearTaserShots")) PortDllVm.PostfixByMethod("ClearTaserShots", this, null, null);}

	private static Unit TeacherSlashSender(NetworkConnectionToClient connection)
	{
		if (PortDllVm.HasHookMethod("TeacherSlashSender")) PortDllVm.PrefixByMethod("TeacherSlashSender", null, new object[] { connection });
		ulong uID = (IsFromLocalHost(connection) ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
		if (unitByUID == null || !unitByUID.IsTeacher)
		{
			return null;
		}
		return unitByUID;
	}

	public void OnTeacherSlashFire(NetworkConnectionToClient connection, TeacherSlashFire_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnTeacherSlashFire")) PortDllVm.PrefixByMethod("OnTeacherSlashFire", this, new object[] { connection, request });
		if (NetRuntime.IsServer)
		{
			Unit unit = TeacherSlashSender(connection);
			if (request.eraser)
			{
				unit?.GetComponent<SkillComponent>()?.HandleEraserFire(request);
			}
			else
			{
				unit?.GetComponent<TeacherMeleeComponent>()?.HandleSlashFire(request);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherSlashFire")) PortDllVm.PostfixByMethod("OnTeacherSlashFire", this, new object[] { connection, request }, null);}

	public void RememberTeacherSlashShot(TeacherSlashFired_S2C shot)
	{
		if (PortDllVm.HasHookMethod("RememberTeacherSlashShot")) PortDllVm.PrefixByMethod("RememberTeacherSlashShot", this, new object[] { shot });
		if (!NetRuntime.IsServer)
		{
			return;
		}
		List<(ulong, uint)> list = new List<(ulong, uint)>();
		foreach (KeyValuePair<(ulong, uint), TeacherSlashRecord> teacherSlashShot in teacherSlashShots)
		{
			if (teacherSlashShot.Value.expires < Time.timeAsDouble || teacherSlashShot.Value.floor != MonoSingletonT<ClassroomManager>.Instance.currentFloor || teacherSlashShot.Value.state != MonoSingletonT<ClassroomManager>.Instance.curState)
			{
				list.Add(teacherSlashShot.Key);
			}
		}
		foreach (var item in list)
		{
			teacherSlashShots.Remove(item);
		}
		teacherSlashShots[(shot.teacherUID, shot.sequence)] = new TeacherSlashRecord
		{
			shot = shot,
			expires = Time.timeAsDouble + (double)(shot.range / Mathf.Max(0.1f, shot.speed)) + 3.0,
			state = MonoSingletonT<ClassroomManager>.Instance.curState,
			floor = MonoSingletonT<ClassroomManager>.Instance.currentFloor
		};
	
		if (PortDllVm.HasHookMethod("RememberTeacherSlashShot")) PortDllVm.PostfixByMethod("RememberTeacherSlashShot", this, new object[] { shot }, null);}

	private bool TryGetTeacherSlash(Unit teacher, uint sequence, out TeacherSlashRecord record)
	{
		record = null;
		if (teacher != null && sequence != 0 && teacherSlashShots.TryGetValue((teacher.UID, sequence), out record) && record.expires >= Time.timeAsDouble && record.state == MonoSingletonT<ClassroomManager>.Instance.curState)
		{
			return record.floor == MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		}
		return false;
	}

	public void OnTeacherSlashEnd(NetworkConnectionToClient connection, TeacherSlashEnd_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnTeacherSlashEnd")) PortDllVm.PrefixByMethod("OnTeacherSlashEnd", this, new object[] { connection, request });
		if (!NetRuntime.IsServer)
		{
			return;
		}
		Unit unit = TeacherSlashSender(connection);
		if (!TryGetTeacherSlash(unit, request.sequence, out var record) || !SphereSweep.IsFinite(request.position))
		{
			return;
		}
		if (!record.shot.eraser)
		{
			Vector3 vector5 = request.position - record.shot.origin;
			float num = Vector3.Dot(vector5, record.shot.direction);
			if (num < -3f || num > record.shot.range + 3f || (vector5 - record.shot.direction * num).sqrMagnitude > 9f)
			{
				return;
			}
		}
		teacherSlashShots.Remove((unit.UID, request.sequence));
		if (record.shot.eraser && request.collided && request.hitCharacter && request.eraserTargetUIDs != null)
		{
			ulong[] eraserTargetUIDs = request.eraserTargetUIDs;
			foreach (ulong uID in eraserTargetUIDs)
			{
				Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(uID);
				if (unitByUID != null && unitByUID.isActived && !unitByUID.IsDead && unitByUID.IsStudent)
				{
					unitByUID.GetComponent<StudentStunComponent>()?.GetStun(EStunType.Sword);
				}
			}
		}
		TeacherSlashEnded_S2C message = new TeacherSlashEnded_S2C
		{
			teacherUID = unit.UID,
			sequence = request.sequence,
			position = request.position,
			collided = request.collided,
			hitCharacter = request.hitCharacter
		};
		TeacherSlashProjectile.ApplyEnd(message);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
	
		if (PortDllVm.HasHookMethod("OnTeacherSlashEnd")) PortDllVm.PostfixByMethod("OnTeacherSlashEnd", this, new object[] { connection, request }, null);}

	public void OnTeacherSlashDroneHit(NetworkConnectionToClient connection, TeacherSlashDroneHit_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnTeacherSlashDroneHit")) PortDllVm.PrefixByMethod("OnTeacherSlashDroneHit", this, new object[] { connection, request });
		if (NetRuntime.IsServer)
		{
			Unit unit = TeacherSlashSender(connection);
			if (TryGetTeacherSlash(unit, request.sequence, out var record) && !record.shot.eraser && request.token != 0L && request.pilotUID != unit.UID)
			{
				(MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.pilotUID)?.GetComponent<PlayerDroneComponent>())?.ApplyReportedHit(request.token, unit.UID);
			}
		}
	
		if (PortDllVm.HasHookMethod("OnTeacherSlashDroneHit")) PortDllVm.PostfixByMethod("OnTeacherSlashDroneHit", this, new object[] { connection, request }, null);}

	private void ClearTeacherSlashShots()
	{
		if (PortDllVm.HasHookMethod("ClearTeacherSlashShots")) PortDllVm.PrefixByMethod("ClearTeacherSlashShots", this, null);
		teacherSlashShots.Clear();
	
		if (PortDllVm.HasHookMethod("ClearTeacherSlashShots")) PortDllVm.PostfixByMethod("ClearTeacherSlashShots", this, null, null);}

	private void OnToiletLeftoversDrop(NetworkConnectionToClient connection, ToiletLeftoversDrop_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnToiletLeftoversDrop")) PortDllVm.PrefixByMethod("OnToiletLeftoversDrop", this, new object[] { connection, request });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.ItemUID);
		if (unitByUID == null)
		{
			connection.Send(new ToiletLeftoversDrop_S2C
			{
				ItemUID = request.ItemUID,
				RequestID = request.RequestID
			});
		}
		else if (!TryStartLeftoversDrop(connection, unitByUID, request) && !IsFromLocalHost(connection))
		{
			SendMountCorrection(connection, unitByUID, request.RequestID, rejectedLeftoversDrop: true);
		}
	
		if (PortDllVm.HasHookMethod("OnToiletLeftoversDrop")) PortDllVm.PostfixByMethod("OnToiletLeftoversDrop", this, new object[] { connection, request }, null);}

	internal bool TryStartLeftoversDrop(NetworkConnectionToClient connection, Unit item, ToiletLeftoversDrop_C2S request)
	{
		if (PortDllVm.HasHookMethod("TryStartLeftoversDrop")) PortDllVm.PrefixByMethod("TryStartLeftoversDrop", this, new object[] { connection, item, request });
		bool flag = IsFromLocalHost(connection);
		ulong num = (flag ? MonoSingletonT<UnitManager>.Instance.localPlayerUID : MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection));
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		ToiletComponent toiletComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.SeatUID)?.GetComponent<ToiletComponent>();
		SyncTransformComponet component = item.GetComponent<SyncTransformComponet>();
		float toiletLeftoverDropImpulse = ConfigManager.LevelInteractionSetting.toiletLeftoverDropImpulse;
		if (num != 0L && (flag || request.RequestID != 0) && !(toiletLeftoverDropImpulse <= 0f) && component != null && unitByUID != null && unitByUID.LastArrivedFloor == 6 && unitByUID.IsStudent && toiletComponent?.sitter == unitByUID && !(toiletComponent.sitPosTrans == null) && ToiletInteractionUtility.CanInteract(unitByUID, item) && ToiletInteractionUtility.IsHeldBy(item, unitByUID))
		{
			ToiletFoodComponent component2 = item.GetComponent<ToiletFoodComponent>();
			if (component2 != null && component2.IsLeftovers)
			{
				Transform sitPosTrans = toiletComponent.sitPosTrans;
				Vector3 normalized = Vector3.ProjectOnPlane(sitPosTrans.forward, Vector3.up).normalized;
				Vector3 direction = request.Direction;
				if (!(Mathf.Abs(direction.sqrMagnitude - 1f) < 0.01f) || !(Mathf.Abs(direction.y) < 0.01f) || !(Vector3.Dot(direction, normalized) >= 0.93f) || !((request.Position - sitPosTrans.position).sqrMagnitude <= 9f) || !(request.Rotation.sqrMagnitude <= 388800f))
				{
					return false;
				}
				ToiletLeftoversDrop_S2C toiletLeftoversDrop_S2C = new ToiletLeftoversDrop_S2C
				{
					ItemUID = item.UID,
					PlayerUID = num,
					RequestID = request.RequestID,
					DropID = component.NextLeftoversDropId(),
					Position = request.Position,
					Rotation = request.Rotation
				};
				component.ApplyLeftoversDropStart(toiletLeftoversDrop_S2C, flag ? (direction * toiletLeftoverDropImpulse) : Vector3.zero);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(toiletLeftoversDrop_S2C);
				return true;
			}
		}
		return false;
	}

	private void OnToiletLeftoversDropStarted(ToiletLeftoversDrop_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnToiletLeftoversDropStarted")) PortDllVm.PrefixByMethod("OnToiletLeftoversDropStarted", this, new object[] { response });
		SyncTransformComponet syncTransformComponet = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.ItemUID)?.GetComponent<SyncTransformComponet>();
		if (response.DropID == 0)
		{
			syncTransformComponet?.CancelLeftoversDropPrediction(response.RequestID);
		}
		else
		{
			syncTransformComponet?.ApplyLeftoversDropStart(response);
		}
	
		if (PortDllVm.HasHookMethod("OnToiletLeftoversDropStarted")) PortDllVm.PostfixByMethod("OnToiletLeftoversDropStarted", this, new object[] { response }, null);}

	public void OnToiletRequest(NetworkConnectionToClient connection, ToiletRequest_C2S request)
	{
		if (PortDllVm.HasHookMethod("OnToiletRequest")) PortDllVm.PrefixByMethod("OnToiletRequest", this, new object[] { connection, request });
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.userUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.unitUID);
		if (!ToiletInteractionUtility.CanInteract(unitByUID, unitByUID2))
		{
			return;
		}
		Unit unitByUID3 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(request.itemUID);
		ToiletComponent component = unitByUID2.GetComponent<ToiletComponent>();
		if (request.operation == ToiletOperation.Door)
		{
			unitByUID2.GetComponent<ToiletDoorComponent>()?.SetOpenOnServer(!unitByUID2.GetData<RoleData>().NetData.ToiletDoorOpen);
		}
		else
		{
			if (!ToiletInteractionUtility.IsHeldBy(unitByUID3, unitByUID))
			{
				return;
			}
			if (request.operation == ToiletOperation.Leftovers)
			{
				ToiletFoodComponent component2 = unitByUID3.GetComponent<ToiletFoodComponent>();
				if (unitByUID3 == unitByUID2 && component2 != null && !component2.IsLeftovers && unitByUID.IsStudent && (IsFromLocalHost(connection) || MonoSingletonT<RoomManager>.Instance.GetPlayerUIDByConnection(connection) == unitByUID.UID))
				{
					unitByUID3.GetComponent<StudentPotionComponent>()?.DrinkIfHeldBy(unitByUID);
					if (!component2.HasLeftoversVisual)
					{
						unitByUID3.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(unitByUID);
						OnUnitDestroyMessageRequest(null, new UnitDestroyMessageRequest_C2S
						{
							unitUID = unitByUID3.UID
						});
					}
					else
					{
						component2.ApplyLeftovers();
						MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(new ToiletState_S2C
						{
							unitUID = unitByUID3.UID,
							operation = ToiletOperation.Leftovers
						});
						unitByUID3.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(unitByUID);
					}
				}
			}
			else
			{
				if (component == null || component.Config == null)
				{
					return;
				}
				if (request.operation == ToiletOperation.Insert)
				{
					if (component.IsClogged || component.FlushPoint == null || unitByUID3.transform == null || !unitByUID.IsStudent || !ToiletComponent.CanInsert(unitByUID3))
					{
						if (component.IsClogged)
						{
							MonoSingletonT<GameNotifyManager>.Instance.RejectForPlayer(unitByUID, "Unit_Toilet_Clogged");
						}
						return;
					}
					Vector3 lossyScale = unitByUID3.transform.lossyScale;
					Vector3 lossyScale2 = component.FlushPoint.lossyScale;
					ToiletState_S2C toiletState_S2C = new ToiletState_S2C
					{
						unitUID = unitByUID2.UID,
						userUID = unitByUID.UID,
						itemUID = unitByUID3.UID,
						operation = ToiletOperation.InsertStarted,
						mountingPoint = new MountingPointDataNet
						{
							HaveValue = true,
							IsInteraction = false,
							IsKinematic = true,
							IsTrigger = true,
							LayerName = "IngorePhysics",
							MountingUID = unitByUID2.UID,
							MountingPoint = EUnitPartType.Part5,
							UseLocalPose = true,
							LocalPosition = Vector3.zero,
							LocalRotation = Vector3.zero,
							LocalScale = new Vector3(lossyScale.x / lossyScale2.x, lossyScale.y / lossyScale2.y, lossyScale.z / lossyScale2.z),
							isSync = false
						},
						flushEndTime = NetworkTime.time + (double)ToiletComponent.InsertFlushDuration
					};
					unitByUID3.GetComponent<StudentItemComponent>()?.NotifyUseCompleted(unitByUID);
					OnToiletState(toiletState_S2C);
					MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(toiletState_S2C);
					return;
				}
				PlungerComponent component3 = unitByUID3.GetComponent<PlungerComponent>();
				if (component3 == null)
				{
					return;
				}
				if (request.operation == ToiletOperation.CancelUnclog)
				{
					component3.CancelServerUse();
				}
				else if (component.IsClogged)
				{
					if (request.operation == ToiletOperation.StartUnclog)
					{
						component3.BeginServerUse(unitByUID, component);
					}
					else if (request.operation == ToiletOperation.Unclog && component3.CompleteServerUse(unitByUID, component))
					{
						component.FlushOnServer(unitByUID);
					}
				}
			}
		}
	
		if (PortDllVm.HasHookMethod("OnToiletRequest")) PortDllVm.PostfixByMethod("OnToiletRequest", this, new object[] { connection, request }, null);}

	public void OnToiletState(ToiletState_S2C response)
	{
		if (PortDllVm.HasHookMethod("OnToiletState")) PortDllVm.PrefixByMethod("OnToiletState", this, new object[] { response });
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.unitUID);
		if (response.operation == ToiletOperation.Leftovers)
		{
			unitByUID?.GetComponent<ToiletFoodComponent>()?.ApplyLeftovers();
			return;
		}
		if (response.operation == ToiletOperation.Door)
		{
			unitByUID?.GetComponent<ToiletDoorComponent>()?.ApplyOpen(response.value, sound: true);
			return;
		}
		ToiletComponent toiletComponent = unitByUID?.GetComponent<ToiletComponent>();
		bool flag = toiletComponent?.IsClogged ?? false;
		if (response.operation == ToiletOperation.InsertStarted)
		{
			StudentItemUseComponent studentItemUseComponent = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.userUID)?.GetComponent<StudentItemUseComponent>();
			if (response.itemUID != 0L && studentItemUseComponent?.currentHoldUnit?.UID == response.itemUID)
			{
				studentItemUseComponent.StopUseItem();
				studentItemUseComponent.ClearHandItem(backItem: false);
			}
			toiletComponent?.ApplyInsertStarted(response);
			return;
		}
		if (response.operation == ToiletOperation.Insert)
		{
			if (toiletComponent == null || !toiletComponent.ApplyInsertResult(response))
			{
				return;
			}
		}
		else
		{
			if (response.operation != ToiletOperation.Unclog)
			{
				return;
			}
			toiletComponent?.SetClogged(clogged: false, response.flush);
		}
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(response.userUID);
		if (response.operation == ToiletOperation.Insert && response.value && !flag && unitByUID2 != null && unitByUID2.isLocalPlayer)
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_toiletClogged_sfx);
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_ToiletBecameClogged");
		}
		if (((response.operation == ToiletOperation.Unclog && !response.value) & flag) && unitByUID2 != null && unitByUID2.isLocalPlayer)
		{
			MonoSingletonT<GameNotifyManager>.Instance.QueueLocalizedNotice("Tips_ToiletUnclogged");
		}
	
		if (PortDllVm.HasHookMethod("OnToiletState")) PortDllVm.PostfixByMethod("OnToiletState", this, new object[] { response }, null);}

	[CompilerGenerated]
	internal static int _003CSplitMarkedUnitSpawns_003Eg__MeasureHeader_007C156_0(int offset, ref _003C_003Ec__DisplayClass156_0 P_1)
	{
		P_1.writer.Reset();
		NetworkMessages.Pack(new UnitCreateByMarkSyncMessageResponse_S2C
		{
			RequestId = P_1.requestId,
			Offset = offset
		}, P_1.writer);
		return P_1.writer.Position - 1;
	}
}
