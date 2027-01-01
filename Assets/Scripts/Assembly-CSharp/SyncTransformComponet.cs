using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Mirror;
using UnityEngine;
using WorstClassEver.Music;
using cfg;

public class SyncTransformComponet : UnitComponent
{
	private enum DropRecoveryState
	{
		Watching = 0,
		Corrected = 1,
		Finished = 2
	}

	private struct PoseOrder
	{
		private uint mBodySequence;

		private uint mHeadSequence;

		private bool mHasHead;

		private bool mAwaitingAnchor;

		public uint Epoch { get; private set; }

		public void RequireAnchor()
		{
			mAwaitingAnchor = true;
		}

		public bool AcceptBody(uint epoch, uint sequence, bool anchor)
		{
			if (epoch == 0)
			{
				return false;
			}
			if (epoch == Epoch)
			{
				if (mAwaitingAnchor || !IsNewerSequence(sequence, mBodySequence))
				{
					return false;
				}
			}
			else
			{
				if (Epoch != 0 && !IsNewerSequence(epoch, Epoch))
				{
					return false;
				}
				if (!anchor)
				{
					return false;
				}
				Epoch = epoch;
				mAwaitingAnchor = false;
				mHasHead = false;
			}
			mBodySequence = sequence;
			return true;
		}

		public bool AcceptHead(uint epoch, uint sequence)
		{
			if (Epoch == 0 || epoch != Epoch || mAwaitingAnchor || (mHasHead && !IsNewerSequence(sequence, mHeadSequence)))
			{
				return false;
			}
			mHasHead = true;
			mHeadSequence = sequence;
			return true;
		}
	}

	private sealed class NpcPoseRecipient
	{
		public uint Epoch;

		public NpcPoseSendState Body;

		public NpcPoseSendState Head;
	}

	private struct NpcPoseSendState
	{
		private uint mSourceSequence;

		private uint mSequence;

		private int mRate;

		private double mLastSentAt;

		private double mNextSendAt;

		public bool TryPrepare(uint sourceSequence, double now, int rate, bool bypass, bool replay, out uint sequence)
		{
			sequence = mSequence;
			bool flag = mRate != 0;
			if (flag && sourceSequence == mSourceSequence)
			{
				return replay;
			}
			double num = 1.0 / (double)rate;
			double num2 = ((mRate == rate) ? mNextSendAt : (mLastSentAt + num));
			if (flag && !bypass && now < num2)
			{
				return false;
			}
			mNextSendAt = ((flag && !bypass && mRate == rate && now < num2 + num) ? (num2 + num) : (now + num));
			mLastSentAt = now;
			mRate = rate;
			mSourceSequence = sourceSequence;
			sequence = ++mSequence;
			return true;
		}
	}

	private struct NpcPosePlayback
	{
		private double mLastSnapshotTime;

		private float mDelay;

		private float mTargetDelay;

		public double RenderTime { get; private set; }

		public void Observe(double snapshotTime, int nearRate, int farRate)
		{
			float num = 1f / (float)nearRate;
			float num2 = 1f / (float)farRate;
			double num3 = snapshotTime - mLastSnapshotTime;
			if (mLastSnapshotTime == 0.0)
			{
				mDelay = (mTargetDelay = Mathf.Max(0.04f, num - 0.02f));
			}
			else if (num3 > 0.0 && num3 < (double)num2 * 2.0)
			{
				// 原先固定减 0.1s：15Hz 快照时 1/15-0.1 为负数 → 渲染时间超前外推，远端角色抖动/看着延迟大。
				// 改为至少保留约一个快照间隔的稳定缓冲，只允许轻微外推。
				mTargetDelay = Mathf.Max(0.04f, Mathf.Clamp((float)num3, num, num2) - 0.02f);
			}
			mLastSnapshotTime = snapshotTime;
		}

		public double GetRenderTime(double timeline, float deltaTime)
		{
			mDelay = Mathf.MoveTowards(mDelay, mTargetDelay, deltaTime * 0.5f);
			RenderTime = Math.Max(RenderTime, timeline - (double)mDelay);
			return RenderTime;
		}
	}

	private LocomotionComponent mLocomotionComp;

	private RoleData mRoleData;

	private double mNextBodySampleAt;

	private double mLastHeadSyncTime;

	private double mBodySettleAt;

	private bool mPlayerPositionStreamActive;

	private double mHeadSettleAt;

	private Vector3 mNpcHeadQuietRotation;

	private Vector3 mLastObservedNpcHeadRotation;

	private bool mNpcHeadSettleDeferred;

	private uint mPositionSequence;

	private uint mHeadSequence;

	private bool mSentHead;

	private uint mPoseEpoch;

	private bool mPendingPoseAnchor;

	private TransformSnapshot? mSettleBlendStart;

	private Rigidbody mDropBody;

	private DropRecoveryState mDropRecoveryState;

	private double mLastDropCheckFixedTime;

	private bool mDropDivergedLastStep;

	private bool mNpcBodyAwaitingSettle;

	private double mNpcMoveStopAt;

	private Vector3? mPendingHeadRotation;

	private Vector3? mHeadBeforeModelReady;

	private long mLastPlayerBodySample;

	private long mLastPlayerHeadSample;

	private (Vector3 Position, Vector3 Rotation)? mQueuedPlayerBody;

	private PoseOrder mServerPoseOrder;

	private PoseOrder mRemotePoseOrder;

	private PoseOrder mServerCaptureHeadOrder;

	private PoseOrder mRemoteCaptureHeadOrder;

	private SyncTransform_S2C? mLastServerBody;

	private SyncHeadTransform_S2C? mLastServerHead;

	private NetworkConnectionToClient mRemotePlayerConnection;

	private uint mLeftoversDropId;

	private uint mNextLeftoversDropId;

	private uint mLeftoversDropRequestId;

	private ulong mLeftoversDropPlayerUID;

	private ConditionalWeakTable<NetworkConnectionToClient, NpcPoseRecipient> mNpcPoseRecipients;

	private NpcPosePlayback mNpcBodyPlayback;

	private NpcPosePlayback mNpcHeadPlayback;

	internal const double PoseSettleDelay = 0.2;

	private const float NpcHeadStillTolerance = 0.25f;

	private const float SyncInterval = 0.1f;

	private const float ItemSyncInterval = 0.2f;

	internal const int PlayerSyncRate = 15;

	internal const int FlightSyncRate = 30;

	private const float ThrowPredictionTimeout = 2f;

	private const float MaxThrowSyncDuration = 10f;

	private const double PlayerSyncInterval = 1.0 / 15.0;

	internal const float PlayerPositionThreshold = 0.1f;

	private const float PlayerCrawlPositionThreshold = 0.04f;

	internal const float PlayerRotationThreshold = 2f;

	internal const float NpcPositionThreshold = 0.15f;

	internal const float NpcRotationThreshold = 6f;

	private const float BusDrawerHeadRotationThreshold = 20f;

	internal const float NpcNearDistance = 15f;

	private const float PositionThreshold = 0.02f;

	private const float RotationThreshold = 0.5f;

	private const float FlightPositionThreshold = 0.005f;

	private const float FlightRotationThreshold = 0.1f;

	private const float FlightVelocityThreshold = 0.1f;

	private const float ItemPositionThreshold = 0.1f;

	private const float ItemRotationThreshold = 10f;

	private const float DropFallSpeedThreshold = 20f;

	private const float DropHeightErrorThreshold = 0.3f;

	private static readonly int DropSupportMask = LayerMask.GetMask("Ground", "Default", "Obstacle", "BlackGround");

	private const float ToiletLeftoverPositionThreshold = 0.2f;

	private const float ToiletLeftoverRotationThreshold = 30f;

	private bool mHasItemPoseProfile;

	private bool mUseFastFlightSync;

	private LinkedListNode<SyncTransformComponet> mItemUpdateNode;

	private double mItemUpdateDue;

	private bool mWaitingOnShelf;

	private static readonly LinkedList<SyncTransformComponet> waitingItems = new LinkedList<SyncTransformComponet>();

	private static LinkedList<SyncTransformComponet> readyItems = new LinkedList<SyncTransformComponet>();

	private static LinkedList<SyncTransformComponet> updatingItems = new LinkedList<SyncTransformComponet>();

	private static readonly GameplayProbe itemUpdateSample = new GameplayProbe("Gameplay.Component.Update.SyncTransformComponet");

	private const float TeleportDistance = 10f;

	private const float SnapshotSeedDelay = 0.12f;

	private const int MaxRemoteSnapshots = 16;

	private Vector3 mLastSyncedPosition;

	private Vector3 mLastSyncedRotation;

	private Vector3 mLastSyncedHeadRotation;

	private Vector3 mCurrentHeadRotation;

	private bool mIsInterpolating;

	private bool mIsHeadInterpolating;

	private readonly SortedList<double, TransformSnapshot> mRemoteSnapshots = new SortedList<double, TransformSnapshot>(16);

	private readonly SortedList<double, TransformSnapshot> mRemoteHeadSnapshots = new SortedList<double, TransformSnapshot>(16);

	private bool mStopSync;

	private bool mStopHeadSync;

	private bool mBlockSyncEnt;

	private bool mHasReceivedServerTick;

	private int mLatestServerTick;

	private static uint sNextThrowPrediction;

	private uint mThrowPrediction;

	private uint mConfirmedThrowPrediction;

	private bool mThrowConfirmed;

	private int mThrowConfirmedTick;

	private float mPredictionStartedAt;

	private Rigidbody mPredictedBody;

	private bool mPredictedBodyWasKinematic;

	private bool mChangedPredictedBody;

	private bool mConveyorPoseDriven;

	private float mFastThrowUntil;

	private float mItemCollisionThrowUntil;

	private uint mFlightId;

	private long mLastFlightSample;

	private bool mSentFlightPose;

	private Vector3 mLastSentFlightVelocity;

	private Vector3 mFlightPosition;

	private Vector3 mFlightVelocity;

	private Quaternion mFlightRotation;

	private float mFlightReceivedAt;

	private bool mHasFlightPosition;

	private Vector3 mFlightCorrection;

	private const float FlightCorrectionTime = 0.12f;

	private GrenadeImpactAudio mGrenadeImpactAudio;

	private static int NpcPoseFloor
	{
		get
		{
			if (!MonoSingletonT<ClassroomManager>.IsSingletonActive())
			{
				return -1;
			}
			return MonoSingletonT<ClassroomManager>.Instance.currentFloor;
		}
	}

	private static int NpcBodyNearRate => GetNpcPoseRate(NpcPoseFloor, head: false, near: true);

	private static int NpcBodyFarRate => GetNpcPoseRate(NpcPoseFloor, head: false, near: false);

	private static int NpcHeadNearRate => GetNpcPoseRate(NpcPoseFloor, head: true, near: true);

	private static int NpcHeadFarRate => GetNpcPoseRate(NpcPoseFloor, head: true, near: false);

	private bool IsIdleShelfItem
	{
		get
		{
			if (base.owner.IsOnCampusShelf && mStopSync && !mPendingPoseAnchor && mThrowPrediction == 0 && mItemCollisionThrowUntil <= 0f)
			{
				return !HasLeftoversDrop;
			}
			return false;
		}
	}

	internal override bool ReceivesUpdate
	{
		get
		{
			if (mHasItemPoseProfile)
			{
				return !base.owner.isLocal;
			}
			return true;
		}
	}

	internal override bool ReceivesLateUpdate => !base.owner.isLocal;

	private bool IsServerDrop => mRoleData?.NetData.MountingPointNet.ServerSimulatedDrop ?? false;

	private bool IsWornBackpack
	{
		get
		{
			RoleData roleData = mRoleData;
			if (roleData == null)
			{
				return false;
			}
			return roleData.NetData.MountingPointNet.MountingPoint == EUnitPartType.BackpackWear;
		}
	}

	private double SnapshotInterval
	{
		get
		{
			if (!IsServerDrop)
			{
				if (!base.owner.isPlayer)
				{
					return mHasItemPoseProfile ? 0.2f : 0.1f;
				}
				return 1.0 / 15.0;
			}
			return 1.0 / 30.0;
		}
	}

	internal bool HasLeftoversDrop
	{
		get
		{
			if (mLeftoversDropId == 0)
			{
				return mLeftoversDropRequestId != 0;
			}
			return true;
		}
	}

	private bool IsLeftoversDropAuthor => mLeftoversDropPlayerUID == MonoSingletonT<UnitManager>.Instance.localPlayerUID;

	private bool HasLocalBodyAuthority
	{
		get
		{
			if (mLeftoversDropRequestId == 0)
			{
				if (mLeftoversDropId == 0)
				{
					return base.owner.isLocal;
				}
				return IsLeftoversDropAuthor;
			}
			return false;
		}
	}

	internal bool IsRemoteLeftoversDrop
	{
		get
		{
			if (mLeftoversDropId != 0 && mLeftoversDropRequestId == 0)
			{
				return !IsLeftoversDropAuthor;
			}
			return false;
		}
	}

	internal SyncTransform_S2C? LeftoversDropServerPose
	{
		get
		{
			if (mLeftoversDropId == 0)
			{
				return null;
			}
			return mLastServerBody;
		}
	}

	private bool IsCaptureBodyBlocked
	{
		get
		{
			if (base.owner != null && base.owner.IsStudent)
			{
				int num = base.owner.CurState();
				if (num != 102 && num != 103 && !base.owner.IsOnCaptureMount)
				{
					return IsCaptureHolder(base.owner.GetComponent<BeCatchedComponent>()?.catcher);
				}
				return true;
			}
			return false;
		}
	}

	internal bool IsNpc
	{
		get
		{
			if (!base.owner.isPlayer)
			{
				return base.owner.UnitSubType == EUnitSubType.Student_NPC;
			}
			return false;
		}
	}

	private float UnitRotationThreshold
	{
		get
		{
			if (!base.owner.isPlayer)
			{
				if (!IsNpc)
				{
					return 0.5f;
				}
				return 6f;
			}
			return 2f;
		}
	}

	internal bool AwaitingTeleportAck { get; set; }

	internal override bool ShouldRunUpdate
	{
		get
		{
			if (IsIdleShelfItem)
			{
				return false;
			}
			if (mThrowPrediction != 0 || mItemCollisionThrowUntil > 0f || mHasFlightPosition || mIsInterpolating)
			{
				return true;
			}
			if (!HasLocalBodyAuthority)
			{
				return !base.HasInactiveModel;
			}
			if (!base.owner.isPlayer && !mHasItemPoseProfile && CampusGateLayoutComponent.ActiveLayout != null && (base.owner.model is AutoSyncObject || base.owner.UnitSubType == EUnitSubType.Student_NPC) && !mPendingPoseAnchor && mFastThrowUntil <= 0f && !HasLeftoversDrop && !IsServerDrop && !mConveyorPoseDriven)
			{
				RoleData roleData = mRoleData;
				if (roleData != null && roleData.NetData.SourceConveyorUID == 0)
				{
					if (!mStopSync && !mBlockSyncEnt)
					{
						return NetworkTime.localTime >= mNextBodySampleAt;
					}
					return false;
				}
			}
			return true;
		}
	}

	internal override bool ShouldRunLateUpdate
	{
		get
		{
			if (base.owner.IsOnCampusShelf || base.HasInactiveModel)
			{
				if (!base.owner.isLocal && !mStopHeadSync)
				{
					if (!mHeadBeforeModelReady.HasValue)
					{
						if (mIsHeadInterpolating)
						{
							return mRemoteHeadSnapshots.Count > 0;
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

	internal static uint LocalRepositionVersion { get; private set; }

	private bool UsesRemotePlayerTimeline
	{
		get
		{
			if (NetworkServer.active)
			{
				Unit unit = base.owner;
				if (unit != null && unit.isPlayer && !base.owner.isLocal)
				{
					return mRemotePlayerConnection != null;
				}
			}
			return false;
		}
	}

	internal static void UpdateScheduledItems(float dt)
	{
		if (waitingItems.First == null && readyItems.First == null && updatingItems.First == null)
		{
			return;
		}
		double localTime = NetworkTime.localTime;
		while (true)
		{
			LinkedListNode<SyncTransformComponet> first = waitingItems.First;
			if (first == null || !(first.Value.mItemUpdateDue <= localTime))
			{
				break;
			}
			waitingItems.RemoveFirst();
			readyItems.AddLast(first);
		}
		LinkedList<SyncTransformComponet> linkedList = readyItems;
		LinkedList<SyncTransformComponet> linkedList2 = updatingItems;
		updatingItems = linkedList;
		readyItems = linkedList2;
		while (true)
		{
			LinkedListNode<SyncTransformComponet> first2 = updatingItems.First;
			if (first2 == null)
			{
				break;
			}
			updatingItems.RemoveFirst();
			SyncTransformComponet value = first2.Value;
			if (value.IsIdleShelfItem)
			{
				value.mWaitingOnShelf = true;
				continue;
			}
			if (value.mFastThrowUntil > 0f || value.mThrowPrediction != 0 || value.mItemCollisionThrowUntil > 0f || value.IsRemoteLeftoversDrop)
			{
				goto IL_0108;
			}
			if (value.IsServerDrop)
			{
				Rigidbody rigidbody = value.owner.GetComponent<ForceComponent>()?.rigidBody;
				if ((object)rigidbody != null && !rigidbody.IsSleeping())
				{
					goto IL_0108;
				}
			}
			value.mItemUpdateDue = localTime + 0.20000000298023224;
			waitingItems.AddLast(first2);
			goto IL_0132;
			IL_0108:
			readyItems.AddLast(first2);
			goto IL_0132;
			IL_0132:
			if (value.owner.backNextFrame)
			{
				continue;
			}
			if (GameplayProbe.Enabled)
			{
				using (itemUpdateSample.Auto(value.owner))
				{
					value.OnUpdate(dt);
				}
			}
			else
			{
				value.OnUpdate(dt);
			}
		}
	}

	private void WakeItemUpdate()
	{
		if (mItemUpdateNode?.List == waitingItems)
		{
			waitingItems.Remove(mItemUpdateNode);
		}
		else if (!mWaitingOnShelf)
		{
			return;
		}
		mWaitingOnShelf = false;
		readyItems.AddLast(mItemUpdateNode);
	}

	internal void CancelScheduledItemUpdate()
	{
		mWaitingOnShelf = false;
		mItemUpdateNode?.List?.Remove(mItemUpdateNode);
	}

	internal bool IsLeftoversDropSender(ulong sender, uint dropId)
	{
		if (mLeftoversDropId != 0 && mLeftoversDropId == dropId && mLeftoversDropPlayerUID == sender)
		{
			return !mStopSync;
		}
		return false;
	}

	internal bool CanApplyBodyPose(SyncTransform_S2C pose)
	{
		if (!pose.IsLeftoversDrop)
		{
			if (!HasLeftoversDrop)
			{
				return !base.owner.isLocal;
			}
			return false;
		}
		if (mLeftoversDropId != 0 && pose.FlightId == mLeftoversDropId)
		{
			return !IsLeftoversDropAuthor;
		}
		return false;
	}

	internal bool BlocksHotPotPlatePose(bool flightSnapshot = false)
	{
		if (base.owner.UnitSubType == EUnitSubType.HotPotPlate)
		{
			if (!flightSnapshot)
			{
				return base.owner.GetData<RoleData>().NetData.HotPotPlate.Flight.ThrowerUID != 0;
			}
			return true;
		}
		return false;
	}

	private static bool IsCaptureHolder(Unit holder)
	{
		if (holder != null)
		{
			if (!holder.IsTeacher)
			{
				return holder.UnitSubType == EUnitSubType.PunishPillar;
			}
			return true;
		}
		return false;
	}

	internal static bool IsNpcPoseNear(Vector3 npc, Vector3 viewer)
	{
		return (npc - viewer).sqrMagnitude <= 225f;
	}

	internal static int GetNpcPoseRate(int floor, bool head, bool near)
	{
		if (ClassroomManager.IsPlaygroundFloor(floor) || floor == 15 || floor == 12)
		{
			if (!head)
			{
				if (!near)
				{
					return 2;
				}
				return 3;
			}
			if (!near)
			{
				return 3;
			}
			return 5;
		}
		if (!head)
		{
			if (!near)
			{
				return 3;
			}
			return 5;
		}
		if (!near)
		{
			return 5;
		}
		return 10;
	}

	internal bool AcceptServerBody(uint epoch, uint sequence, bool anchor)
	{
		if (!AwaitingTeleportAck && !IsCaptureBodyBlocked && (anchor || !mStopSync) && !IsWornBackpack)
		{
			return mServerPoseOrder.AcceptBody(epoch, sequence, anchor);
		}
		return false;
	}

	internal bool AcceptServerHead(uint epoch, uint sequence)
	{
		if (!mStopHeadSync)
		{
			if (!IsCaptureBodyBlocked)
			{
				return mServerPoseOrder.AcceptHead(epoch, sequence);
			}
			return mServerCaptureHeadOrder.AcceptBody(epoch, sequence, anchor: true);
		}
		return false;
	}

	internal void RememberServerBody(SyncTransform_S2C pose)
	{
		mLastServerBody = pose;
	}

	internal void RememberServerHead(SyncHeadTransform_S2C pose)
	{
		mLastServerHead = pose;
	}

	internal void SetRemotePlayerConnection(NetworkConnectionToClient connection)
	{
		object obj;
		if (NetworkServer.active)
		{
			Unit unit = base.owner;
			if (unit != null && unit.isPlayer && !base.owner.isLocal && connection != NetworkServer.localConnection)
			{
				obj = connection;
				goto IL_0034;
			}
		}
		obj = null;
		goto IL_0034;
		IL_0034:
		NetworkConnectionToClient networkConnectionToClient = (NetworkConnectionToClient)obj;
		if (mRemotePlayerConnection != networkConnectionToClient)
		{
			mRemotePlayerConnection = networkConnectionToClient;
			ClearBodySnapshots();
			ClearHeadSnapshots();
		}
	}

	private NpcPoseRecipient GetNpcPoseRecipient(NetworkConnectionToClient connection, uint epoch)
	{
		if (mNpcPoseRecipients == null)
		{
			mNpcPoseRecipients = new ConditionalWeakTable<NetworkConnectionToClient, NpcPoseRecipient>();
		}
		NpcPoseRecipient value = mNpcPoseRecipients.GetValue(connection, (NetworkConnectionToClient _) => new NpcPoseRecipient());
		if (value.Epoch != epoch)
		{
			value.Epoch = epoch;
			value.Body = (value.Head = default);
		}
		return value;
	}

	internal void SendNpcBodyTo(NetworkConnectionToClient connection, SyncTransform_S2C pose, bool near, bool critical, bool replay = false)
	{
		if (!IsCaptureBodyBlocked && GetNpcPoseRecipient(connection, pose.PoseEpoch).Body.TryPrepare(pose.Sequence, NetworkTime.localTime, near ? NpcBodyNearRate : NpcBodyFarRate, critical || pose.IsFlightSnapshot, replay, out var sequence))
		{
			pose.Sequence = sequence;
			connection.Send(pose, (!critical) ? 1 : 0);
			if (!critical && !pose.IsFlightSnapshot)
			{
				NetworkQualityLog.RecordNpcPoseTier(head: false, near);
			}
		}
	}

	internal void SendNpcHeadTo(NetworkConnectionToClient connection, SyncHeadTransform_S2C pose, bool near, bool critical, bool replay = false)
	{
		if (GetNpcPoseRecipient(connection, pose.PoseEpoch).Head.TryPrepare(pose.Sequence, NetworkTime.localTime, near ? NpcHeadNearRate : NpcHeadFarRate, critical, replay, out var sequence))
		{
			pose.Sequence = sequence;
			connection.Send(pose, (!critical) ? 1 : 0);
			if (!critical)
			{
				NetworkQualityLog.RecordNpcPoseTier(head: true, near);
			}
		}
	}

	internal void SendCatchupPose(NetworkConnectionToClient connection)
	{
		if (IsCaptureBodyBlocked || BlocksHotPotPlatePose() || (!base.owner.isPlayer && (mStopSync || mBlockSyncEnt || mConveyorPoseDriven)))
		{
			return;
		}
		SyncTransform_S2C? syncTransform_S2C = mLastServerBody;
		if (!syncTransform_S2C.HasValue)
		{
			return;
		}
		SyncTransform_S2C valueOrDefault = syncTransform_S2C.GetValueOrDefault();
		valueOrDefault.IsCritical = true;
		if (IsNpc)
		{
			SendNpcBodyTo(connection, valueOrDefault, near: true, critical: true, replay: true);
		}
		else
		{
			connection.Send(valueOrDefault);
		}
		SyncHeadTransform_S2C? syncHeadTransform_S2C = mLastServerHead;
		if (!syncHeadTransform_S2C.HasValue)
		{
			return;
		}
		SyncHeadTransform_S2C valueOrDefault2 = syncHeadTransform_S2C.GetValueOrDefault();
		if (valueOrDefault2.PoseEpoch == valueOrDefault.PoseEpoch)
		{
			if (IsNpc)
			{
				SendNpcHeadTo(connection, valueOrDefault2, near: true, critical: true, replay: true);
			}
			else
			{
				connection.Send(valueOrDefault2);
			}
		}
	}

	private static long PlayerSampleTick(double now)
	{
		return (long)(now * 15.0);
	}

	private static bool ShouldSamplePose(double now, ref long previousTick, int syncRate)
	{
		long num = (long)(now * (double)syncRate);
		if (num <= previousTick)
		{
			return false;
		}
		previousTick = num;
		return true;
	}

	private void SetThrowCollisionUntil(float until)
	{
		if (until > 0f)
		{
			mDropRecoveryState = DropRecoveryState.Finished;
			WakeItemUpdate();
		}
		if (mItemCollisionThrowUntil > 0f != until > 0f)
		{
			base.owner.GetComponent<GroundItemMovementComponent>()?.SetThrowing(until > 0f);
		}
		mItemCollisionThrowUntil = until;
	}

	internal uint NextLeftoversDropId()
	{
		if (++mNextLeftoversDropId == 0)
		{
			mNextLeftoversDropId++;
		}
		return mNextLeftoversDropId;
	}

	internal void PredictLeftoversDrop(ToiletLeftoversDrop_C2S request, Vector3 impulse)
	{
		mLeftoversDropRequestId = request.RequestID;
		base.owner.ClearMountingPos(resetScale: true, sendMsg: false);
		ApplyLeftoversLaunchPose(request.Position, request.Rotation);
		base.owner.GetComponent<ForceComponent>()?.AddForce(impulse, ForceMode.Impulse);
	}

	internal void ApplyLeftoversDropStart(ToiletLeftoversDrop_S2C drop, Vector3 localImpulse = default(Vector3))
	{
		mLeftoversDropId = drop.DropID;
		mLeftoversDropPlayerUID = drop.PlayerUID;
		bool isLeftoversDropAuthor = IsLeftoversDropAuthor;
		if (isLeftoversDropAuthor && mLeftoversDropRequestId == drop.RequestID)
		{
			mLeftoversDropRequestId = 0u;
		}
		mFastThrowUntil = 0f;
		SetThrowCollisionUntil(0f);
		mHasFlightPosition = false;
		bool flag = isLeftoversDropAuthor && drop.RequestID != 0;
		int num;
		if (mLeftoversDropRequestId == 0)
		{
			num = ((!flag) ? 1 : 0);
			if (num != 0)
			{
				base.owner.ClearMountingPos(resetScale: true, sendMsg: false);
				if (isLeftoversDropAuthor)
				{
					ApplyLeftoversLaunchPose(drop.Position, drop.Rotation);
					base.owner.GetComponent<ForceComponent>()?.AddForce(localImpulse, ForceMode.Impulse);
				}
			}
		}
		else
		{
			num = 0;
		}
		mServerPoseOrder = (mRemotePoseOrder = default);
		InvalidatePoseStream(publishAnchor: true);
		if (num != 0 && !isLeftoversDropAuthor)
		{
			QueueItemPoseInterpolation(drop.Position, drop.Rotation);
		}
	}

	private void ApplyLeftoversLaunchPose(Vector3 position, Vector3 rotation)
	{
		base.owner.SetPosition(position);
		base.owner.SetRotation(rotation);
		Rigidbody rigidbody = base.owner.GetComponent<ForceComponent>()?.rigidBody;
		if (!(rigidbody == null))
		{
			rigidbody.position = position;
			rigidbody.rotation = Quaternion.Euler(rotation);
		}
	}

	internal void CancelLeftoversDropPrediction(uint requestId)
	{
		if (requestId != 0 && mLeftoversDropRequestId == requestId)
		{
			Rigidbody rigidbody = base.owner.GetComponent<ForceComponent>()?.rigidBody;
			if (rigidbody != null && !rigidbody.isKinematic)
			{
				rigidbody.velocity = Vector3.zero;
				rigidbody.angularVelocity = Vector3.zero;
			}
			if (mLeftoversDropId == 0)
			{
				EndLeftoversDrop();
				return;
			}
			mLeftoversDropRequestId = 0u;
			mPendingPoseAnchor = HasLocalBodyAuthority;
			WakeItemUpdate();
			ClearBodySnapshots();
		}
	}

	internal void EndLeftoversDrop()
	{
		if (HasLeftoversDrop)
		{
			mLeftoversDropRequestId = (mLeftoversDropId = 0u);
			mLeftoversDropPlayerUID = 0uL;
			mServerPoseOrder = (mRemotePoseOrder = default);
			InvalidatePoseStream(publishAnchor: false);
		}
	}

	internal void ApplyLeftoversDropPose(SyncTransform_S2C pose)
	{
		if (mRemotePoseOrder.AcceptBody(pose.PoseEpoch, pose.Sequence, pose.IsCritical) && !mStopSync && !mBlockSyncEnt && mLeftoversDropRequestId == 0)
		{
			QueueItemPoseInterpolation(pose.Position, pose.Rotation);
		}
	}

	public uint BeginFastThrow(Vector3 position, Vector3 force, ForceMode mode, uint flightId = 0u)
	{
		mGrenadeImpactAudio?.BeginThrow();
		mFlightId = ((flightId != 0) ? flightId : (mFlightId + 1));
		if (mFlightId == 0)
		{
			mFlightId = 1u;
		}
		mFastThrowUntil = Time.unscaledTime + 10f;
		SetThrowCollisionUntil(mFastThrowUntil);
		mLastFlightSample = -1L;
		mSentFlightPose = false;
		mStopSync = false;
		mBlockSyncEnt = false;
		mConveyorPoseDriven = false;
		InvalidatePoseStream(publishAnchor: true);
		mHasFlightPosition = false;
		mFlightCorrection = Vector3.zero;
		if (base.owner.isLocal || mThrowPrediction != 0 || base.owner.transform == null)
		{
			return mFlightId;
		}
		Rigidbody rigidbody = base.owner.GetComponent<ForceComponent>()?.rigidBody;
		mFlightPosition = position;
		mFlightVelocity = ((mode == ForceMode.Impulse && rigidbody != null) ? (force / Mathf.Max(0.001f, rigidbody.mass)) : force);
		mFlightReceivedAt = Time.unscaledTime;
		mFlightRotation = base.owner.transform.rotation;
		mHasFlightPosition = true;
		base.owner.SetPosition(position);
		if (rigidbody != null && !MonoSingletonT<NetManager>.Instance.IsHost())
		{
			mPredictedBody = rigidbody;
			mPredictedBodyWasKinematic = rigidbody.isKinematic;
			mChangedPredictedBody = true;
			rigidbody.isKinematic = true;
			rigidbody.position = position;
		}
		return mFlightId;
	}

	public uint PredictThrow(Vector3 position, Vector3 force, ForceMode mode)
	{
		ForceComponent component = base.owner.GetComponent<ForceComponent>();
		if (component?.rigidBody == null || base.owner.transform == null)
		{
			return 0u;
		}
		if (++sNextThrowPrediction == 0)
		{
			sNextThrowPrediction++;
		}
		mGrenadeImpactAudio?.BeginThrow();
		mThrowPrediction = sNextThrowPrediction;
		mThrowConfirmed = false;
		mPredictionStartedAt = Time.unscaledTime;
		SetThrowCollisionUntil(mPredictionStartedAt + 2f);
		mRemoteSnapshots.Clear();
		mIsInterpolating = false;
		mPredictedBody = component.rigidBody;
		mPredictedBodyWasKinematic = mPredictedBody.isKinematic;
		mChangedPredictedBody = true;
		mPredictedBody.isKinematic = false;
		base.owner.MarkStudyItemPhysicsChanged();
		base.owner.SetPosition(position);
		mPredictedBody.position = position;
		component.AddForce(force, mode);
		return mThrowPrediction;
	}

	public bool ConfirmThrow(uint predictionId, int serverTick)
	{
		if (predictionId != 0 && predictionId == mConfirmedThrowPrediction)
		{
			return true;
		}
		if (predictionId == 0 || predictionId != mThrowPrediction)
		{
			return false;
		}
		mConfirmedThrowPrediction = predictionId;
		mThrowConfirmed = true;
		mThrowConfirmedTick = serverTick;
		if (base.owner.isLocal)
		{
			mThrowPrediction = 0u;
		}
		return true;
	}

	public override void OnPassive()
	{
		CancelScheduledItemUpdate();
		AwaitingTeleportAck = false;
		if (base.owner.isPlayer && base.owner.isLocal)
		{
			NetworkLoop.OnLateUpdate = (Action)Delegate.Remove(NetworkLoop.OnLateUpdate, new Action(FlushPlayerBody));
		}
		mQueuedPlayerBody = null;
		mGrenadeImpactAudio?.EndThrow();
		RestorePredictedBody();
		mThrowPrediction = 0u;
		mConfirmedThrowPrediction = 0u;
		mThrowConfirmed = false;
		mStopSync = false;
		mStopHeadSync = false;
		mBlockSyncEnt = false;
		mFastThrowUntil = 0f;
		SetThrowCollisionUntil(0f);
		mHasFlightPosition = false;
		mRemoteSnapshots.Clear();
		mRemoteHeadSnapshots.Clear();
		mNpcMoveStopAt = 0.0;
		mIsInterpolating = false;
		mIsHeadInterpolating = false;
		mRemotePlayerConnection = null;
		mServerCaptureHeadOrder = (mRemoteCaptureHeadOrder = default);
		base.OnPassive();
	}

	public override void Init(Unit unit)
	{
		base.Init(unit);
		mRoleData = unit.GetData<RoleData>();
		Item item = ((!base.owner.isPlayer && !IsNpc) ? Tables.TbItem.GetOrDefault(base.owner.ID) : null);
		mHasItemPoseProfile = item != null;
		mUseFastFlightSync = item != null && item.UseFastFlightSync == true;
	}

	public override void OnActive()
	{
		base.OnActive();
		mLocomotionComp = base.owner.GetComponent<LocomotionComponent>();
		ResetSyncState(resetOrdering: true);
		if (!ReceivesUpdate)
		{
			if (mItemUpdateNode == null)
			{
				mItemUpdateNode = new LinkedListNode<SyncTransformComponet>(this);
			}
			if (mItemUpdateNode.List == null)
			{
				readyItems.AddLast(mItemUpdateNode);
			}
		}
		if (base.owner.isPlayer && base.owner.isLocal)
		{
			NetworkLoop.OnLateUpdate = (Action)Delegate.Combine(NetworkLoop.OnLateUpdate, new Action(FlushPlayerBody));
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		EUnitSubType unitSubType = base.owner.UnitSubType;
		mDropBody = ((unitSubType == EUnitSubType.Food || unitSubType == EUnitSubType.Smoke) ? obj.GetComponent<Rigidbody>() : null);
		if (base.owner.UnitSubType == EUnitSubType.Smoke || base.owner.UnitSubType == EUnitSubType.Flashbang)
		{
			mGrenadeImpactAudio = obj.gameObject.GetOrAddComponent<GrenadeImpactAudio>();
		}
		mLocomotionComp = base.owner.GetComponent<LocomotionComponent>();
		UnitDataNet? unitDataNet = base.owner.GetData<RoleData>()?.NetData;
		if (mPositionSequence == 0)
		{
			mLastSyncedPosition = unitDataNet?.Position ?? obj.transform.position;
			mLastSyncedRotation = unitDataNet?.Rotation ?? obj.transform.eulerAngles;
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
		if (mHeadSequence == 0)
		{
			mLastSyncedHeadRotation = ((partRoot != null) ? partRoot.eulerAngles : Vector3.zero);
		}
		mCurrentHeadRotation = mLastSyncedHeadRotation;
		ResetSyncState();
		WakeItemUpdate();
		if (base.owner.isPlayer && base.owner.isLocal)
		{
			mPendingPoseAnchor = true;
		}
		if (unitDataNet.HasValue && unitDataNet.Value.IgnoreSync && mItemCollisionThrowUntil <= 0f)
		{
			SetStopSyncState(isStop: true);
		}
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		mDropBody = null;
		mQueuedPlayerBody = null;
		mGrenadeImpactAudio?.EndThrow();
		mGrenadeImpactAudio = null;
		base.OnDisBindObj(obj);
	}

	public override void OnUpdate(float iDt)
	{
		base.OnUpdate(iDt);
		if (BlocksHotPotPlatePose())
		{
			return;
		}
		if (mThrowPrediction != 0 && Time.unscaledTime - mPredictionStartedAt > 2f)
		{
			mThrowPrediction = 0u;
			RestorePredictedBody();
		}
		if (mItemCollisionThrowUntil > 0f && Time.unscaledTime >= mItemCollisionThrowUntil)
		{
			SetThrowCollisionUntil(0f);
		}
		if (mHasFlightPosition && mThrowPrediction == 0 && !base.owner.isLocal && !IsCaptureBodyBlocked && !mStopSync && !mConveyorPoseDriven && base.owner.transform != null && Time.unscaledTime < mFastThrowUntil)
		{
			if (mPredictedBody != null)
			{
				mPredictedBody.isKinematic = true;
			}
			RenderProjectileFlight(!mHasItemPoseProfile || mUseFastFlightSync);
		}
		if (mIsInterpolating && base.owner.transform != null && !IsCaptureBodyBlocked && !mStopSync && !mBlockSyncEnt && !HasLocalBodyAuthority && mRemoteSnapshots.Count > 0 && NetRuntime.HasSession)
		{
			RenderRemoteTransform();
		}
		if (HasLocalBodyAuthority && (mLeftoversDropId == 0 || !mStopSync) && NetRuntime.IsConnected)
		{
			TrySendTransformSync();
		}
	}

	private void RenderProjectileFlight(bool fast)
	{
		mFlightCorrection *= Mathf.Exp((0f - Time.unscaledDeltaTime) / 0.12f);
		Vector3 vector5 = GetFlightPosition(fast) + mFlightCorrection;
		mGrenadeImpactAudio?.PlayVisualContact(vector5, Time.unscaledDeltaTime);
		mLocomotionComp?.SetPosition(vector5);
		float num = (fast ? 50f : 15f);
		Quaternion quaternion = Quaternion.Slerp(base.owner.transform.rotation, mFlightRotation, 1f - Mathf.Exp((0f - Time.unscaledDeltaTime) * num));
		mLocomotionComp?.SetRotation(quaternion.eulerAngles);
	}

	public override void OnLateUpdate(float iDt)
	{
		base.OnLateUpdate(iDt);
		if (base.owner == null || base.owner.isLocal || mStopHeadSync || !NetRuntime.HasSession)
		{
			return;
		}
		Vector3? vector5 = mHeadBeforeModelReady;
		if (vector5.HasValue)
		{
			Vector3 valueOrDefault = vector5.GetValueOrDefault();
			if (base.owner.GetPartRoot(EUnitPartType.HeadPosition) != null)
			{
				mHeadBeforeModelReady = null;
				mCurrentHeadRotation = valueOrDefault;
				mLocomotionComp?.SetHeadRotation(valueOrDefault);
			}
		}
		if (mIsHeadInterpolating && mRemoteHeadSnapshots.Count > 0)
		{
			RenderRemoteHeadTransform();
		}
	}

	private void TrySendTransformSync()
	{
		if (IsCaptureBodyBlocked || IsWornBackpack)
		{
			mQueuedPlayerBody = null;
			return;
		}
		bool isPlayer = base.owner.isPlayer;
		if (!isPlayer)
		{
			SetConveyorPoseDriven(IsConveyorPoseDrivenOnHost());
			if (mConveyorPoseDriven)
			{
				return;
			}
		}
		if (mThrowPrediction != 0 && !mThrowConfirmed)
		{
			return;
		}
		Transform transform = base.owner.transform;
		if (transform == null)
		{
			return;
		}
		double localTime = NetworkTime.localTime;
		if (mPendingPoseAnchor)
		{
			SendPoseAnchor(localTime);
			return;
		}
		if (mStopSync || mBlockSyncEnt)
		{
			return;
		}
		bool flag = mLeftoversDropId == 0 && !isPlayer && Time.unscaledTime < mFastThrowUntil;
		ForceComponent forceComponent = (flag ? base.owner.GetComponent<ForceComponent>() : null);
		if (flag && mSentFlightPose)
		{
			Rigidbody rigidbody = forceComponent?.rigidBody;
			if ((object)rigidbody != null && rigidbody.IsSleeping())
			{
				flag = false;
			}
		}
		if (mLeftoversDropId == 0 && !isPlayer && !flag && mFastThrowUntil > 0f)
		{
			mFastThrowUntil = 0f;
			SetThrowCollisionUntil(0f);
			SendCurrentPoseAnchor(localTime);
			return;
		}
		bool flag2 = flag && !mHasItemPoseProfile;
		bool flag3 = flag && (mUseFastFlightSync | flag2);
		if (isPlayer)
		{
			if (!ShouldSamplePose(localTime, ref mLastPlayerBodySample, 15))
			{
				return;
			}
		}
		else if (flag3 || IsServerDrop)
		{
			if (!ShouldSamplePose(localTime, ref mLastFlightSample, 30))
			{
				return;
			}
		}
		else
		{
			if (localTime < mNextBodySampleAt)
			{
				return;
			}
			mNextBodySampleAt = localTime + SnapshotInterval;
			if (!mHasItemPoseProfile && mBodySettleAt > localTime)
			{
				mNextBodySampleAt = Math.Min(mNextBodySampleAt, mBodySettleAt);
			}
			if (mHasItemPoseProfile && DebugPerformanceComparison.PauseItemSamples && !flag && !HasLeftoversDrop)
			{
				if (mBodySettleAt > 0.0 && localTime >= mBodySettleAt)
				{
					SendCurrentPoseAnchor(localTime);
				}
				return;
			}
		}
		Vector3 position = transform.position;
		Vector3 eulerAngles = transform.eulerAngles;
		Vector3 vector5 = ((!flag) ? Vector3.zero : (forceComponent?.Velocity ?? Vector3.zero));
		bool num = mHasItemPoseProfile && !flag3 && !IsServerDrop;
		bool flag4 = !isPlayer && base.owner.UnitSubType == EUnitSubType.Student_NPC;
		float num2;
		if (!isPlayer)
		{
			num2 = (flag4 ? 0.15f : 0.02f);
		}
		else
		{
			StudentCrawlComponent component = base.owner.GetComponent<StudentCrawlComponent>();
			num2 = ((component != null && component.IsCrawling) ? 0.04f : 0.1f);
		}
		float num3 = num2;
		float num4 = (isPlayer ? 2f : (flag4 ? 6f : 0.5f));
		int num5;
		float num6;
		if (num)
		{
			RoleData data = base.owner.GetData<RoleData>();
			if (data == null)
			{
				num5 = 0;
			}
			else
			{
				num5 = (data.NetData.ToiletFoodLeftovers ? 1 : 0);
				if (num5 != 0)
				{
					num6 = 0.2f;
					goto IL_02d8;
				}
			}
			num6 = 0.1f;
			goto IL_02d8;
		}
		if (flag2)
		{
			num3 = 0.005f;
			num4 = 0.1f;
		}
		goto IL_02fe;
		IL_02fe:
		float sqrMagnitude = (position - mLastSyncedPosition).sqrMagnitude;
		float num7 = num3 * num3;
		float num8 = (mHasItemPoseProfile ? Quaternion.Angle(transform.rotation, Quaternion.Euler(mLastSyncedRotation)) : CalculateRotationDelta(eulerAngles, mLastSyncedRotation));
		bool flag5 = sqrMagnitude > num7;
		bool flag6 = flag5 || num8 > num4 || (flag2 && (!mSentFlightPose || (vector5 - mLastSentFlightVelocity).sqrMagnitude >= 0.010000001f));
		if (flag6 && !isPlayer && !flag4 && !flag && mPositionSequence != 0 && HasSameEncodedBodyPose(position, eulerAngles, mLastSyncedPosition, mLastSyncedRotation))
		{
			flag6 = false;
		}
		bool flag7 = !flag6 && mBodySettleAt > 0.0 && localTime >= mBodySettleAt;
		if (isPlayer)
		{
			mPlayerPositionStreamActive |= flag5;
			if (mPlayerPositionStreamActive)
			{
				flag7 = HasSameEncodedPosition(position, mLastSyncedPosition);
				flag6 = !flag7;
			}
		}
		if (flag6 || flag7)
		{
			if (mPoseEpoch == 0)
			{
				SendPoseAnchor(localTime);
			}
			else if (isPlayer && !flag7)
			{
				mQueuedPlayerBody = (position, eulerAngles);
			}
			else
			{
				SendBodyPose(position, eulerAngles, localTime, flag7, flag, vector5);
			}
		}
		return;
		IL_02d8:
		num3 = num6;
		num4 = ((num5 != 0) ? 30f : 10f);
		goto IL_02fe;
	}

	private static bool HasSameEncodedPosition(Vector3 position, Vector3 previousPosition)
	{
		if (SyncTransformCompression.QuantizeHorizontalPosition(position.x) == SyncTransformCompression.QuantizeHorizontalPosition(previousPosition.x) && SyncTransformCompression.QuantizeVerticalPosition(position.y) == SyncTransformCompression.QuantizeVerticalPosition(previousPosition.y))
		{
			return SyncTransformCompression.QuantizeHorizontalPosition(position.z) == SyncTransformCompression.QuantizeHorizontalPosition(previousPosition.z);
		}
		return false;
	}

	private static bool HasSameEncodedBodyPose(Vector3 position, Vector3 rotation, Vector3 previousPosition, Vector3 previousRotation)
	{
		if (HasSameEncodedPosition(position, previousPosition) && SyncTransformCompression.QuantizeRotation(rotation.x) == SyncTransformCompression.QuantizeRotation(previousRotation.x) && SyncTransformCompression.QuantizeRotation(rotation.y) == SyncTransformCompression.QuantizeRotation(previousRotation.y))
		{
			return SyncTransformCompression.QuantizeRotation(rotation.z) == SyncTransformCompression.QuantizeRotation(previousRotation.z);
		}
		return false;
	}

	private void FlushPlayerBody()
	{
		if (IsCaptureBodyBlocked)
		{
			mQueuedPlayerBody = null;
			return;
		}
		(Vector3, Vector3)? tuple = mQueuedPlayerBody;
		mQueuedPlayerBody = null;
		if (tuple.HasValue)
		{
			(Vector3, Vector3) valueOrDefault = tuple.GetValueOrDefault();
			if (!mPendingPoseAnchor && !mStopSync && !mBlockSyncEnt && !(base.owner?.transform == null) && NetRuntime.IsConnected)
			{
				SendBodyPose(valueOrDefault.Item1, valueOrDefault.Item2, NetworkTime.localTime, critical: false, flight: false, default);
			}
		}
	}

	private bool IsConveyorPoseDrivenOnHost()
	{
		ulong num = base.owner.GetData<RoleData>()?.NetData.SourceConveyorUID ?? 0;
		if (num == 0L || !MonoSingletonT<UnitManager>.IsSingletonActive())
		{
			return false;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(num);
		if (unitByUID == null)
		{
			return false;
		}
		return unitByUID.GetComponent<ConveyorBeltComponent>()?.DrivesItemPose(base.owner) == true;
	}

	internal void SetConveyorPoseDriven(bool driven)
	{
		if (mConveyorPoseDriven != driven)
		{
			mConveyorPoseDriven = driven;
			if (driven)
			{
				InvalidatePoseStream(publishAnchor: false);
			}
			else if (base.owner.isLocal && !mStopSync)
			{
				mPendingPoseAnchor = true;
				WakeItemUpdate();
			}
		}
	}

	private Vector3 GetFlightPosition(bool fast)
	{
		float max = (fast ? 0.1f : 0.2f);
		float num = Mathf.Clamp(Time.unscaledTime - mFlightReceivedAt, 0f, max);
		return mFlightPosition + mFlightVelocity * num;
	}

	private void ReceiveFlightPosition(Vector3 position, Vector3 velocity, bool fast)
	{
		Vector3 vector5 = (mHasFlightPosition ? (GetFlightPosition(fast) + mFlightCorrection) : base.owner.transform.position);
		float num = Mathf.Clamp((float)(NetworkTime.rtt * 0.5), 0f, 0.15f);
		mFlightPosition = position + velocity * num;
		mFlightVelocity = velocity;
		mFlightReceivedAt = Time.unscaledTime;
		mFlightCorrection = vector5 - mFlightPosition;
		mHasFlightPosition = true;
		mIsInterpolating = false;
		mRemoteSnapshots.Clear();
		Rigidbody rigidbody = base.owner.GetComponent<ForceComponent>()?.rigidBody;
		if (rigidbody != null && !base.owner.isLocal)
		{
			if (!mChangedPredictedBody)
			{
				mPredictedBody = rigidbody;
				mPredictedBodyWasKinematic = rigidbody.isKinematic;
				mChangedPredictedBody = true;
			}
			rigidbody.isKinematic = true;
		}
	}

	public void ForceSendTransformSync()
	{
		if (base.owner != null && base.owner.isLocal && !(base.owner.transform == null) && NetRuntime.IsConnected)
		{
			mPendingPoseAnchor = true;
			WakeItemUpdate();
			mQueuedPlayerBody = null;
		}
	}

	private void SendCurrentPoseAnchor(double now)
	{
		bool flag = mLeftoversDropId == 0 && !base.owner.isPlayer && Time.unscaledTime < mFastThrowUntil;
		Vector3 velocity = ((!flag) ? Vector3.zero : (base.owner.GetComponent<ForceComponent>()?.Velocity ?? Vector3.zero));
		SendBodyPose(base.owner.transform.position, base.owner.transform.eulerAngles, now, critical: true, flag, velocity);
	}

	private void SendBodyPose(Vector3 position, Vector3 rotation, double now, bool critical, bool flight, Vector3 velocity)
	{
		SendTransformSyncRequest(position, rotation, critical, flight, velocity);
		RecordBodySend(position, rotation, now, critical, flight, velocity);
	}

	private void RecordBodySend(Vector3 position, Vector3 rotation, double now, bool critical, bool flight, Vector3 velocity)
	{
		mLastSyncedPosition = position;
		mLastSyncedRotation = rotation;
		mNextBodySampleAt = now + SnapshotInterval;
		mBodySettleAt = ((!flight && !critical) ? (now + 0.2) : 0.0);
		if (critical)
		{
			mPlayerPositionStreamActive = false;
		}
		if (flight)
		{
			mSentFlightPose = true;
			mLastSentFlightVelocity = velocity;
		}
	}

	private void SendPoseAnchor(double now)
	{
		mQueuedPlayerBody = null;
		uint serverTick = (uint)NetRuntime.GetServerTick();
		mPoseEpoch = ((mPoseEpoch == 0 || IsNewerSequence(serverTick, mPoseEpoch)) ? serverTick : (mPoseEpoch + 1));
		if (mPoseEpoch == 0)
		{
			mPoseEpoch = 1u;
		}
		mPositionSequence = (mHeadSequence = 0u);
		mPendingPoseAnchor = false;
		mSentHead = false;
		mHeadSettleAt = 0.0;
		mLastPlayerBodySample = PlayerSampleTick(now);
		if (!IsCaptureBodyBlocked)
		{
			SendCurrentPoseAnchor(now);
		}
		if (mPendingHeadRotation.HasValue)
		{
			Vector3 value = mPendingHeadRotation.Value;
			mPendingHeadRotation = null;
			TrySendHeadTransformSync(value, force: true);
		}
	}

	public void TrySendHeadTransformSync(Vector3? rotation = null, bool force = false)
	{
		if (mStopHeadSync || base.owner == null || !base.owner.isLocal || !NetRuntime.IsConnected || base.owner.transform == null)
		{
			return;
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
		if (partRoot == null)
		{
			return;
		}
		Vector3 vector5 = rotation ?? partRoot.eulerAngles;
		bool isNpc = IsNpc;
		float num;
		if (isNpc && Dance.IsBusTrickMusicPlaying && PlaygroundBroadcastComponent.IsBusClassroom)
		{
			StudentNPCComponent component = base.owner.GetComponent<StudentNPCComponent>();
			if (component != null && component.IsLookingAtDrawerItemThisFrame)
			{
				num = 20f;
				goto IL_00a9;
			}
		}
		num = UnitRotationThreshold;
		goto IL_00a9;
		IL_032b:
		mLastSyncedHeadRotation = vector5;
		double localTime;
		mLastHeadSyncTime = localTime;
		bool flag;
		bool flag2;
		if (isNpc)
		{
			mNpcHeadQuietRotation = vector5;
			mNpcHeadSettleDeferred = false;
			NetworkQualityLog.RecordNpcHeadSend(flag, flag2 && !force && mSentHead);
		}
		mSentHead = true;
		mHeadSettleAt = ((!flag) ? (localTime + 0.2) : 0.0);
		return;
		IL_00a9:
		float num2 = num;
		bool flag3 = CalculateRotationDelta(vector5, mLastSyncedHeadRotation) > num2;
		if (mPendingPoseAnchor || mPoseEpoch == 0)
		{
			if (((force || base.owner.isPlayer) | flag3) || mSentHead)
			{
				mPendingPoseAnchor = true;
				WakeItemUpdate();
				mPendingHeadRotation = vector5;
				if (IsCaptureBodyBlocked)
				{
					SendPoseAnchor(NetworkTime.localTime);
				}
			}
			return;
		}
		localTime = NetworkTime.localTime;
		if (isNpc)
		{
			mLastObservedNpcHeadRotation = vector5;
			if (mHeadSettleAt > 0.0 && CalculateRotationDelta(vector5, mNpcHeadQuietRotation) > 0.25f)
			{
				mNpcHeadQuietRotation = vector5;
				mHeadSettleAt = localTime + 0.2;
			}
		}
		if (!force && (base.owner.isPlayer ? (!ShouldSamplePose(localTime, ref mLastPlayerHeadSample, 15)) : (localTime - mLastHeadSyncTime < 0.10000000149011612)))
		{
			return;
		}
		bool flag4 = base.owner.isPlayer && !mSentHead;
		flag2 = !flag3 && mHeadSettleAt > 0.0 && localTime >= mHeadSettleAt;
		if (!force && !flag4 && !flag3 && !flag2)
		{
			if (isNpc && mHeadSettleAt > 0.0 && !mNpcHeadSettleDeferred && localTime >= mLastHeadSyncTime + 0.2)
			{
				mNpcHeadSettleDeferred = true;
				NetworkQualityLog.RecordNpcHeadSettleDeferred();
			}
			return;
		}
		flag = (force || !mSentHead) | flag2;
		if (!flag && base.owner.isPlayer && !IsCaptureBodyBlocked && !mStopSync && !mBlockSyncEnt)
		{
			(Vector3, Vector3)? tuple = mQueuedPlayerBody;
			if (tuple.HasValue)
			{
				(Vector3, Vector3) valueOrDefault = tuple.GetValueOrDefault();
				mQueuedPlayerBody = null;
				SyncPlayerPose_C2S syncPlayerPose_C2S = new SyncPlayerPose_C2S(CreateBodyRequest(valueOrDefault.Item1, valueOrDefault.Item2, critical: false, flight: false, default), CreateHeadRequest(vector5, critical: false));
				if (MonoSingletonT<NetManager>.Instance.IsHost())
				{
					MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSyncPlayerPoseRequest(null, syncPlayerPose_C2S);
				}
				else
				{
					MonoSingletonT<RoomManager>.Instance.SendToServer(syncPlayerPose_C2S, 1);
				}
				RecordBodySend(valueOrDefault.Item1, valueOrDefault.Item2, localTime, critical: false, flight: false, default);
				goto IL_032b;
			}
		}
		SendHeadTransformSyncRequest(vector5, flag);
		goto IL_032b;
	}

	internal void FinishPendingNpcHeadSync()
	{
		if (mHeadSettleAt > 0.0 && IsNpc)
		{
			TrySendHeadTransformSync(mLastObservedNpcHeadRotation);
		}
	}

	private static float CalculateRotationDelta(Vector3 rotation1, Vector3 rotation2)
	{
		if (rotation1.Equals(rotation2))
		{
			return 0f;
		}
		float num = Mathf.Abs(Mathf.DeltaAngle(rotation1.x, rotation2.x));
		float num2 = Mathf.Abs(Mathf.DeltaAngle(rotation1.y, rotation2.y));
		float num3 = Mathf.Abs(Mathf.DeltaAngle(rotation1.z, rotation2.z));
		if (num2 > num)
		{
			num = num2;
		}
		if (num3 > num)
		{
			num = num3;
		}
		return num;
	}

	private void SendTransformSyncRequest(Vector3 position, Vector3 rotation, bool critical, bool flight, Vector3 velocity)
	{
		if (!IsCaptureBodyBlocked)
		{
			SyncTransform_C2S syncTransform_C2S = CreateBodyRequest(position, rotation, critical, flight, velocity);
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSyncTransformRequest(null, syncTransform_C2S);
			}
			else
			{
				MonoSingletonT<RoomManager>.Instance.SendToServer(syncTransform_C2S, (!syncTransform_C2S.IsCritical) ? 1 : 0);
			}
		}
	}

	private SyncTransform_C2S CreateBodyRequest(Vector3 position, Vector3 rotation, bool critical, bool flight, Vector3 velocity)
	{
		return new SyncTransform_C2S
		{
			UnitID = (uint)base.owner.ID,
			UnitUID = base.owner.UID,
			Sequence = ++mPositionSequence,
			PoseEpoch = mPoseEpoch,
			FlightId = (flight ? mFlightId : mLeftoversDropId),
			Position = position,
			Rotation = rotation,
			RigidVelocity = velocity,
			IsCritical = critical,
			IsFlightSnapshot = flight,
			IsLeftoversDrop = (mLeftoversDropId != 0)
		};
	}

	private void SendHeadTransformSyncRequest(Vector3 rotation, bool critical)
	{
		SyncHeadTransform_C2S syncHeadTransform_C2S = CreateHeadRequest(rotation, critical);
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnSyncHeadTransformRequest(null, syncHeadTransform_C2S);
		}
		else
		{
			MonoSingletonT<RoomManager>.Instance.SendToServer(syncHeadTransform_C2S, (!critical) ? 1 : 0);
		}
	}

	private SyncHeadTransform_C2S CreateHeadRequest(Vector3 rotation, bool critical)
	{
		return new SyncHeadTransform_C2S
		{
			UnitID = (uint)base.owner.ID,
			UnitUID = base.owner.UID,
			Sequence = ++mHeadSequence,
			PoseEpoch = mPoseEpoch,
			IsCritical = critical,
			Rotation = rotation
		};
	}

	public void ApplyTransformImmediately(Vector3 position, Vector3 rotation)
	{
		Unit unit = base.owner;
		if (unit != null && unit.isLocalPlayer)
		{
			LocalRepositionVersion++;
		}
		InvalidatePoseStream(publishAnchor: true);
		ApplySnapshotImmediately(position, rotation);
	}

	private void InvalidatePoseStream(bool publishAnchor)
	{
		WakeItemUpdate();
		mQueuedPlayerBody = null;
		mServerPoseOrder.RequireAnchor();
		mRemotePoseOrder.RequireAnchor();
		mLastServerBody = null;
		mLastServerHead = null;
		mPendingPoseAnchor = publishAnchor && base.owner != null && HasLocalBodyAuthority;
		mPendingHeadRotation = null;
		mBodySettleAt = (mHeadSettleAt = 0.0);
		mPlayerPositionStreamActive = false;
		ClearBodySnapshots();
		ClearHeadSnapshots();
	}

	internal void ApplySnapshotImmediately(Vector3 position, Vector3 rotation)
	{
		ClearBodySnapshots();
		mLocomotionComp?.SetPosition(position);
		mLocomotionComp?.SetRotation(rotation);
	}

	private void ResetDropRecovery()
	{
		mLastDropCheckFixedTime = -1.0;
		mDropDivergedLastStep = false;
		mDropRecoveryState = ((mItemCollisionThrowUntil > 0f) ? DropRecoveryState.Finished : DropRecoveryState.Watching);
	}

	private bool TryGetAbnormalDropSupport(Vector3 target, out RaycastHit support)
	{
		support = default;
		if (mRemoteSnapshots.Count != 1 || mDropBody.isKinematic || !mDropBody.useGravity || mDropBody.velocity.y >= -20f || target.y - mDropBody.position.y <= 0.3f || HasLeftoversDrop || mConveyorPoseDriven)
		{
			return false;
		}
		RoleData data = base.owner.GetData<RoleData>();
		if (data == null || !data.NetData.IsInteraction || data.NetData.ToiletFoodLeftovers)
		{
			return false;
		}
		ref MountingPointDataNet mountingPointNet = ref data.NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != 0L || !mountingPointNet.isSync || mountingPointNet.UseLocalPose || mountingPointNet.IsTrigger)
		{
			return false;
		}
		if (Physics.Raycast(target + Vector3.up * 0.1f, Vector3.down, out support, 0.3f, DropSupportMask, QueryTriggerInteraction.Ignore) && support.normal.y > 0.5f && support.rigidbody != mDropBody)
		{
			if (!(support.rigidbody == null))
			{
				return support.rigidbody.isKinematic;
			}
			return true;
		}
		return false;
	}

	private void CheckDroppedItemFall(TransformSnapshot target)
	{
		double fixedTimeAsDouble = Time.fixedTimeAsDouble;
		if (fixedTimeAsDouble == mLastDropCheckFixedTime)
		{
			return;
		}
		mLastDropCheckFixedTime = fixedTimeAsDouble;
		if (!TryGetAbnormalDropSupport(target.position, out var support))
		{
			mDropDivergedLastStep = false;
			return;
		}
		if (!mDropDivergedLastStep)
		{
			mDropDivergedLastStep = true;
			return;
		}
		mDropDivergedLastStep = false;
		string text = $"帧={Time.frameCount} UnitID={base.owner.ID} UID={base.owner.UID} 刚体位置={mDropBody.position:F3} " + $"网络落点={target.position:F3} 速度={mDropBody.velocity:F2} 角速度={mDropBody.angularVelocity:F2} " + "承托面=" + support.collider.name + " 层=" + LayerMask.LayerToName(support.collider.gameObject.layer);
		if (mDropRecoveryState == DropRecoveryState.Corrected)
		{
			mDropRecoveryState = DropRecoveryState.Finished;
			Debug.LogWarning("[道具异常掉落] 同次放下纠正后再次下坠。" + text, mDropBody);
			return;
		}
		mDropBody.position = target.position;
		mDropBody.rotation = target.rotation;
		mDropBody.velocity = Vector3.zero;
		mDropBody.angularVelocity = Vector3.zero;
		mDropRecoveryState = DropRecoveryState.Corrected;
		Debug.LogError("[道具异常掉落] 客户端刚体已回正并清零速度。" + text, mDropBody);
	}

	private void ClearBodySnapshots()
	{
		mRemoteSnapshots.Clear();
		mSettleBlendStart = null;
		mNpcBodyAwaitingSettle = false;
		ApplyNpcMoveStop();
		mNpcBodyPlayback = default;
		mHasReceivedServerTick = false;
		mLatestServerTick = 0;
		mIsInterpolating = false;
	}

	public void ApplyTransformSync(Vector3 position, Vector3 rotation, uint sequence, int serverTick, bool critical, Vector3 velocity = default(Vector3), double serverTime = 0.0, uint poseEpoch = 0u, bool flight = false, uint flightId = 0u)
	{
		if (base.owner == null || IsCaptureBodyBlocked || BlocksHotPotPlatePose(flight) || (!critical && mStopSync) || IsWornBackpack)
		{
			return;
		}
		if (base.owner.UnitSubType == EUnitSubType.HotPotIngredient)
		{
			HotPotIngredientNet hotPotIngredient = base.owner.GetData<RoleData>().NetData.HotPotIngredient;
			if (hotPotIngredient.InPot || hotPotIngredient.HolderUID != 0L)
			{
				return;
			}
		}
		if (mConveyorPoseDriven)
		{
			if (ConveyorBeltComponent.HasWorldConveyorMount(base.owner))
			{
				return;
			}
			SetConveyorPoseDriven(driven: false);
		}
		if (flight && (mStopSync || flightId == 0 || (mFlightId != 0 && (flightId != mFlightId || mFastThrowUntil <= 0f))))
		{
			return;
		}
		bool flag = mThrowPrediction != 0;
		if (flag && (!mThrowConfirmed || (serverTick != mThrowConfirmedTick && !IsNewerTick(serverTick, mThrowConfirmedTick))))
		{
			return;
		}
		uint epoch = mRemotePoseOrder.Epoch;
		if (!mRemotePoseOrder.AcceptBody(poseEpoch, sequence, critical))
		{
			return;
		}
		if (poseEpoch != epoch)
		{
			ClearHeadSnapshots();
		}
		if (flight != mItemCollisionThrowUntil > 0f)
		{
			SetThrowCollisionUntil(flight ? (Time.unscaledTime + 10f) : 0f);
		}
		if (flag)
		{
			mThrowPrediction = 0u;
			if (Time.unscaledTime >= mFastThrowUntil)
			{
				RestorePredictedBody();
			}
			mRemoteSnapshots.Clear();
			mHasReceivedServerTick = false;
		}
		if (flight && mFastThrowUntil > 0f && base.owner.transform != null)
		{
			ReceiveFlightPosition(position, velocity, !mHasItemPoseProfile || mUseFastFlightSync);
			mFlightRotation = Quaternion.Euler(rotation);
			return;
		}
		if (!flight && mFastThrowUntil > 0f)
		{
			mFastThrowUntil = 0f;
			mHasFlightPosition = false;
		}
		bool flag2 = mHasItemPoseProfile && !IsServerDrop && !flight && !mStopSync && !mBlockSyncEnt;
		bool flag3 = flag2 && poseEpoch == epoch;
		bool isNpc = IsNpc;
		bool flag4 = critical && ((base.owner.isPlayer | isNpc) || IsServerDrop) && !flight && !mStopSync && !mBlockSyncEnt && poseEpoch == epoch;
		if ((critical && !flag3 && !flag4) || base.owner.transform == null || (base.owner.UnitSubType == EUnitSubType.Student_NPC && base.owner.IsSitting))
		{
			ApplySnapshotImmediately(position, rotation);
		}
		else if (Vector3.Distance(base.owner.transform.position, position) > 10f)
		{
			ApplySnapshotImmediately(position, rotation);
		}
		else if (!NetRuntime.HasSession || (serverTick <= 0 && serverTime <= 0.0))
		{
			ApplySnapshotImmediately(position, rotation);
		}
		else
		{
			if (mHasReceivedServerTick && serverTick > 0 && !IsNewerTick(serverTick, mLatestServerTick) && serverTick != mLatestServerTick)
			{
				return;
			}
			if (serverTick > 0)
			{
				mLatestServerTick = ((mHasReceivedServerTick && !IsNewerTick(serverTick, mLatestServerTick)) ? mLatestServerTick : serverTick);
				mHasReceivedServerTick = true;
			}
			if (flag2)
			{
				QueueItemPoseInterpolation(position, rotation);
				return;
			}
			double snapshotTime = GetSnapshotTime(serverTime, serverTick);
			if (isNpc)
			{
				mNpcBodyAwaitingSettle = !flag4;
				if (mNpcBodyAwaitingSettle)
				{
					mNpcBodyPlayback.Observe(snapshotTime, NpcBodyNearRate, NpcBodyFarRate);
				}
			}
			double localTime = NetworkTime.localTime;
			TransformSnapshot transformSnapshot = new TransformSnapshot(snapshotTime, localTime, position, Quaternion.Euler(rotation), Vector3.one);
			TransformSnapshot transformSnapshot2 = new TransformSnapshot(snapshotTime - 0.11999999731779099, localTime, base.owner.transform.position, base.owner.transform.rotation, Vector3.one);
			if (flag4 && (mRemoteSnapshots.Count == 0 || mRemoteSnapshots.Keys[mRemoteSnapshots.Count - 1] <= (isNpc ? mNpcBodyPlayback.RenderTime : GetRemotePoseTimeline())))
			{
				mSettleBlendStart = transformSnapshot2;
			}
			PrepareSnapshotHistory(mRemoteSnapshots, transformSnapshot, transformSnapshot2, isNpc ? (1.0 / (double)NpcBodyFarRate) : 0.0);
			InsertRemoteSnapshot(transformSnapshot);
			mIsInterpolating = true;
		}
	}

	private void QueueItemPoseInterpolation(Vector3 position, Vector3 rotation)
	{
		if (base.owner.transform == null)
		{
			ApplySnapshotImmediately(position, rotation);
			return;
		}
		double localTime = NetworkTime.localTime;
		mRemoteSnapshots.Clear();
		mRemoteSnapshots.Add(localTime, new TransformSnapshot(localTime, localTime, base.owner.transform.position, base.owner.transform.rotation, Vector3.one));
		mRemoteSnapshots.Add(localTime + 0.20000000298023224, new TransformSnapshot(localTime + 0.20000000298023224, localTime, position, Quaternion.Euler(rotation), Vector3.one));
		mIsInterpolating = true;
	}

	private void RenderRemoteTransform()
	{
		double num = (((mHasItemPoseProfile && !IsServerDrop) || IsRemoteLeftoversDrop) ? NetworkTime.localTime : GetRemotePoseTimeline());
		if (IsNpc)
		{
			num = mNpcBodyPlayback.GetRenderTime(num, Time.unscaledDeltaTime);
		}
		SnapshotInterpolation.StepInterpolation(mRemoteSnapshots, num, out var fromSnapshot, out var toSnapshot, out var t);
		TransformSnapshot transformSnapshot = TransformSnapshot.Interpolate(fromSnapshot, toSnapshot, t);
		TransformSnapshot? transformSnapshot2 = mSettleBlendStart;
		if (transformSnapshot2.HasValue)
		{
			TransformSnapshot valueOrDefault = transformSnapshot2.GetValueOrDefault();
			double num2 = (NetworkTime.localTime - valueOrDefault.localTime) / SnapshotInterval;
			if (num2 < 1.0)
			{
				transformSnapshot = TransformSnapshot.Interpolate(valueOrDefault, transformSnapshot, num2);
			}
			else
			{
				mSettleBlendStart = null;
			}
		}
		if (mDropBody != null && mDropRecoveryState != DropRecoveryState.Finished && NetRuntime.IsClientOnly)
		{
			CheckDroppedItemFall(transformSnapshot);
		}
		mLocomotionComp?.SetPosition(transformSnapshot.position);
		mLocomotionComp?.SetRotation(transformSnapshot.rotation.eulerAngles);
		if (mNpcMoveStopAt > 0.0 && num >= mNpcMoveStopAt && !mSettleBlendStart.HasValue && ((!mNpcBodyAwaitingSettle && num >= mRemoteSnapshots.Keys[mRemoteSnapshots.Count - 1]) || num >= mNpcMoveStopAt + 0.2))
		{
			ApplyNpcMoveStop();
		}
	}

	internal bool TryDeferNpcMoveStop(bool moving, double serverTime)
	{
		mNpcMoveStopAt = 0.0;
		if (moving || serverTime <= 0.0 || !mIsInterpolating || mStopSync || mBlockSyncEnt || base.owner.IsSitting || IsCaptureBodyBlocked)
		{
			return false;
		}
		mNpcMoveStopAt = serverTime + 0.10000000149011612;
		return true;
	}

	private void ApplyNpcMoveStop()
	{
		if (!(mNpcMoveStopAt <= 0.0))
		{
			mNpcMoveStopAt = 0.0;
			base.owner.GetComponent<AnimationComponent>()?.PlayAnim(AnimationComponent.IsMovingHash, ESyncAnimType.Bool);
		}
	}

	private void InsertRemoteSnapshot(TransformSnapshot snapshot)
	{
		InsertSnapshot(mRemoteSnapshots, snapshot);
	}

	public void ApplyHeadTransformSync(Vector3 rotation, uint sequence, double serverTime = 0.0, uint poseEpoch = 0u, int serverTick = 0)
	{
		if (base.owner == null || base.owner.isLocal || mStopHeadSync || !(IsCaptureBodyBlocked ? mRemoteCaptureHeadOrder.AcceptBody(poseEpoch, sequence, anchor: true) : mRemotePoseOrder.AcceptHead(poseEpoch, sequence)))
		{
			return;
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
		if (partRoot == null)
		{
			mHeadBeforeModelReady = rotation;
			return;
		}
		mHeadBeforeModelReady = null;
		mIsHeadInterpolating = true;
		double snapshotTime = GetSnapshotTime(serverTime, serverTick);
		if (IsNpc)
		{
			mNpcHeadPlayback.Observe(snapshotTime, NpcHeadNearRate, NpcHeadFarRate);
		}
		TransformSnapshot transformSnapshot = new TransformSnapshot(snapshotTime, NetworkTime.localTime, Vector3.zero, Quaternion.Euler(rotation), Vector3.one);
		PrepareSnapshotHistory(mRemoteHeadSnapshots, transformSnapshot, new TransformSnapshot(snapshotTime - 0.11999999731779099, NetworkTime.localTime, Vector3.zero, partRoot.rotation, Vector3.one), IsNpc ? (1.0 / (double)NpcHeadFarRate) : 0.0);
		InsertHeadSnapshot(transformSnapshot);
	}

	private void RenderRemoteHeadTransform()
	{
		double num = GetRemotePoseTimeline();
		if (IsNpc)
		{
			num = mNpcHeadPlayback.GetRenderTime(num, Time.unscaledDeltaTime);
		}
		SnapshotInterpolation.StepInterpolation(mRemoteHeadSnapshots, num, out var fromSnapshot, out var toSnapshot, out var t);
		mCurrentHeadRotation = TransformSnapshot.Interpolate(fromSnapshot, toSnapshot, t).rotation.eulerAngles;
		mLocomotionComp?.SetHeadRotation(mCurrentHeadRotation);
	}

	private void InsertHeadSnapshot(TransformSnapshot snapshot)
	{
		InsertSnapshot(mRemoteHeadSnapshots, snapshot);
	}

	private double GetRemotePoseTimeline()
	{
		if (!UsesRemotePlayerTimeline)
		{
			return NetworkTime.time;
		}
		return mRemotePlayerConnection.remoteTimeline;
	}

	private void PrepareSnapshotHistory(SortedList<double, TransformSnapshot> snapshots, TransformSnapshot incoming, TransformSnapshot initialBaseline, double npcMaxInterval)
	{
		double num = ((npcMaxInterval > 0.0) ? npcMaxInterval : ((double)(mHasItemPoseProfile ? 0.2f : 0.1f)));
		if (snapshots.Count == 1 && incoming.remoteTime - snapshots.Keys[0] >= num * 2.0)
		{
			snapshots.Clear();
			initialBaseline = new TransformSnapshot(incoming.remoteTime - ((npcMaxInterval > 0.0) ? npcMaxInterval : SnapshotInterval), initialBaseline.localTime, initialBaseline.position, initialBaseline.rotation, initialBaseline.scale);
		}
		if (snapshots.Count == 0)
		{
			InsertSnapshot(snapshots, initialBaseline);
		}
	}

	private static void InsertSnapshot(SortedList<double, TransformSnapshot> snapshots, TransformSnapshot snapshot)
	{
		if (!(snapshot.remoteTime <= 0.0))
		{
			snapshots[snapshot.remoteTime] = snapshot;
			while (snapshots.Count > 16)
			{
				snapshots.RemoveAt(0);
			}
		}
	}

	private double GetSnapshotTime(double serverTime, int serverTick)
	{
		double snapshotInterval = SnapshotInterval;
		if (UsesRemotePlayerTimeline)
		{
			return mRemotePlayerConnection.remoteTimeStamp + snapshotInterval;
		}
		if (serverTime > 0.0)
		{
			return serverTime + snapshotInterval;
		}
		if (serverTick > 0)
		{
			return (double)((float)serverTick * NetRuntime.TickDelta) + snapshotInterval;
		}
		return NetworkTime.time + snapshotInterval;
	}

	private static bool IsNewerTick(int tick, int previous)
	{
		return tick - previous > 0;
	}

	private static bool IsNewerSequence(uint sequence, uint previous)
	{
		return (int)(sequence - previous) > 0;
	}

	private void ClearHeadSnapshots()
	{
		mHeadBeforeModelReady = null;
		mRemoteHeadSnapshots.Clear();
		mNpcHeadPlayback = default;
		mIsHeadInterpolating = false;
	}

	private void ResetSyncState(bool resetOrdering = false)
	{
		ResetDropRecovery();
		mQueuedPlayerBody = null;
		RestorePredictedBody();
		mThrowPrediction = 0u;
		mConfirmedThrowPrediction = 0u;
		mThrowConfirmed = false;
		mThrowConfirmedTick = 0;
		mStopSync = false;
		mStopHeadSync = false;
		mBlockSyncEnt = false;
		mHasFlightPosition = false;
		mIsInterpolating = false;
		mIsHeadInterpolating = false;
		mRemoteSnapshots.Clear();
		mSettleBlendStart = null;
		mNpcBodyAwaitingSettle = false;
		ApplyNpcMoveStop();
		mRemoteHeadSnapshots.Clear();
		mNpcBodyPlayback = (mNpcHeadPlayback = default);
		mHasReceivedServerTick = false;
		mLatestServerTick = 0;
		double localTime = NetworkTime.localTime;
		mNextBodySampleAt = localTime + SnapshotInterval;
		mLastHeadSyncTime = localTime;
		mBodySettleAt = (mHeadSettleAt = 0.0);
		mPlayerPositionStreamActive = false;
		mLastPlayerBodySample = (mLastPlayerHeadSample = PlayerSampleTick(localTime));
		if (resetOrdering)
		{
			mFastThrowUntil = 0f;
			SetThrowCollisionUntil(0f);
			AwaitingTeleportAck = false;
			mLeftoversDropId = (mNextLeftoversDropId = (mLeftoversDropRequestId = 0u));
			mLeftoversDropPlayerUID = 0uL;
			mRemotePlayerConnection = null;
			mNpcPoseRecipients = null;
			mConveyorPoseDriven = false;
			mLastServerBody = null;
			mLastServerHead = null;
			mPoseEpoch = 0u;
			mPendingPoseAnchor = base.owner.isPlayer;
			mPendingHeadRotation = null;
			mHeadBeforeModelReady = null;
			mServerPoseOrder = (mRemotePoseOrder = default);
			mServerCaptureHeadOrder = (mRemoteCaptureHeadOrder = default);
			mPositionSequence = (mHeadSequence = 0u);
			mFlightId = 0u;
		}
		mSentHead = false;
	}

	private void RestorePredictedBody()
	{
		if (mChangedPredictedBody && mPredictedBody != null)
		{
			mPredictedBody.isKinematic = mPredictedBodyWasKinematic;
			if (!mPredictedBodyWasKinematic)
			{
				base.owner?.MarkStudyItemPhysicsChanged();
			}
		}
		mPredictedBody = null;
		mChangedPredictedBody = false;
	}

	public void SetStopSyncState(bool isStop, bool poseChanged = false)
	{
		bool num = mStopSync != isStop;
		mStopSync = isStop;
		if (num | poseChanged)
		{
			ResetDropRecovery();
			if (mLeftoversDropId != 0)
			{
				ClearBodySnapshots();
				mBodySettleAt = 0.0;
				mPendingPoseAnchor = !isStop && HasLocalBodyAuthority;
				WakeItemUpdate();
			}
			else
			{
				InvalidatePoseStream(!isStop && (mPoseEpoch != 0 || mPendingPoseAnchor));
			}
		}
		if (isStop)
		{
			mBodySettleAt = 0.0;
			mGrenadeImpactAudio?.EndThrow();
			mFastThrowUntil = 0f;
			SetThrowCollisionUntil(0f);
			mHasFlightPosition = false;
			mRemoteSnapshots.Clear();
			mIsInterpolating = false;
		}
		if (isStop && mChangedPredictedBody)
		{
			mThrowPrediction = 0u;
			mPredictedBody = null;
			mChangedPredictedBody = false;
		}
	}

	public void SetStopHeadSyncState(bool isStopHead)
	{
		mStopHeadSync = isStopHead;
		if (isStopHead)
		{
			mHeadSettleAt = 0.0;
		}
	}

	public void SetBlockSyncEnt(bool isStop)
	{
		mBlockSyncEnt = isStop;
	}
}
