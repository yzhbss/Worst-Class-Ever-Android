using System.Collections.Generic;
using Steamworks;
using Unity.Profiling;
using UnityEngine;

public class SteamAchievementManager : MonoSingletonT<SteamAchievementManager>
{
	private static readonly ProfilerMarker mUpdateMarker = new ProfilerMarker("SteamAchievement.OnUpdate");

	private static readonly ProfilerMarker mGetSteamIdMarker = new ProfilerMarker("SteamAchievement.GetSteamID");

	private static readonly ProfilerMarker mRequestCurrentStatsMarker = new ProfilerMarker("SteamAchievement.RequestCurrentStats");

	private static readonly ProfilerMarker mSetAchievementMarker = new ProfilerMarker("SteamAchievement.SetAchievement");

	private static readonly ProfilerMarker mClearAchievementMarker = new ProfilerMarker("SteamAchievement.ClearAchievement");

	private static readonly ProfilerMarker mStoreStatsMarker = new ProfilerMarker("SteamAchievement.StoreStats");

	private bool mInitialized;

	private ulong mSteamUserId;

	private readonly Dictionary<string, bool> mAchievementCache = new Dictionary<string, bool>();

	private readonly Dictionary<string, bool> mPendingChanges = new Dictionary<string, bool>();

	private readonly Dictionary<string, bool> mUploadingChanges = new Dictionary<string, bool>();

	private readonly List<string> mClearKeys = new List<string>();

	private bool mStoreInFlight;

	private float mStoreStarted;

	private float mNextRead;

	private float mNextAttempt;

	private float mRetryDelay = 30f;

	private Callback<UserStatsReceived_t> mUserStatsReceived;

	private Callback<UserStatsStored_t> mUserStatsStored;

	private Callback<UserAchievementStored_t> mUserAchievementStored;

	private ulong mAchievementParticipantUID;

	private ulong mNextFlashToken;

	private readonly Dictionary<ulong, (ulong Thrower, ulong SteamID, float Expires)> mFlashExplosions = new Dictionary<ulong, (ulong, ulong, float)>();

	private readonly List<ulong> mExpiredFlashTokens = new List<ulong>();

	private readonly Dictionary<ulong, (ulong UID, ulong SteamID)> mServerBananaThrowers = new Dictionary<ulong, (ulong, ulong)>();

	private int? mAchievementParticipantFloor;

	private float? mServerClassInitialSeconds;

	private bool mLocalStudentWasCaught;

	private int mLocalChalkThrows;

	private readonly HashSet<ulong> mPendingChalkHits = new HashSet<ulong>();

	private bool mServerAnyStudentWasCaught;

	private readonly HashSet<ulong> mServerMechanismUsers = new HashSet<ulong>();

	private readonly HashSet<(ulong Rescuer, ulong Rescued)> mServerRescuePairs = new HashSet<(ulong, ulong)>();

	public static bool IsStoreInFlight
	{
		get
		{
			if (MonoSingletonT<SteamAchievementManager>.IsSingletonActive())
			{
				return MonoSingletonT<SteamAchievementManager>.Instance.mStoreInFlight;
			}
			return false;
		}
	}

	protected override void OnInit()
	{
		OnUpdate(0f);
	}

	protected override void OnUpdate(float iDt)
	{
		using (mUpdateMarker.Auto())
		{
			if (!SteamManager.Initialized)
			{
				return;
			}
			if (mUserStatsReceived == null)
			{
				mUserStatsReceived = Callback<UserStatsReceived_t>.Create(OnUserStatsReceived);
				mUserStatsStored = Callback<UserStatsStored_t>.Create(OnUserStatsStored);
				mUserAchievementStored = Callback<UserAchievementStored_t>.Create(OnUserAchievementStored);
			}
			float realtimeSinceStartup = Time.realtimeSinceStartup;
			if (!mInitialized)
			{
				if (!(realtimeSinceStartup >= mNextRead))
				{
					return;
				}
				mNextRead = realtimeSinceStartup + 30f;
				if (mSteamUserId == 0L)
				{
					using (mGetSteamIdMarker.Auto())
					{
						mSteamUserId = SteamUser.GetSteamID().m_SteamID;
					}
					if (mSteamUserId == 0L)
					{
						return;
					}
				}
				bool flag;
				using (mRequestCurrentStatsMarker.Auto())
				{
					flag = SteamUserStats.RequestCurrentStats();
				}
				if (!flag)
				{
					DebugUtil.LogE("[SteamAchievementManager] 读取成就失败，30 秒后重试");
				}
				return;
			}
			if (mStoreInFlight && realtimeSinceStartup - mStoreStarted >= 120f)
			{
				mStoreInFlight = false;
				mUploadingChanges.Clear();
				ScheduleRetry();
			}
			if (mStoreInFlight || mPendingChanges.Count == 0 || realtimeSinceStartup < mNextAttempt || SteamTelemetry.IsStoreInFlight)
			{
				return;
			}
			mUploadingChanges.Clear();
			foreach (KeyValuePair<string, bool> mPendingChange in mPendingChanges)
			{
				bool flag2;
				using ((mPendingChange.Value ? mSetAchievementMarker : mClearAchievementMarker).Auto())
				{
					flag2 = (mPendingChange.Value ? SteamUserStats.SetAchievement(mPendingChange.Key) : SteamUserStats.ClearAchievement(mPendingChange.Key));
				}
				if (flag2)
				{
					mAchievementCache[mPendingChange.Key] = mPendingChange.Value;
					mUploadingChanges.Add(mPendingChange.Key, mPendingChange.Value);
				}
			}
			if (mUploadingChanges.Count == 0)
			{
				DebugUtil.LogE("[SteamAchievementManager] 设置成就失败，请核对当前 App 的 API Name 和已发布配置");
				ScheduleRetry();
				return;
			}
			mStoreStarted = realtimeSinceStartup;
			using (mStoreStatsMarker.Auto())
			{
				mStoreInFlight = SteamUserStats.StoreStats();
			}
			if (!mStoreInFlight)
			{
				mUploadingChanges.Clear();
				ScheduleRetry();
			}
		}
	}

	public bool UnlockAchievement(string achievementID)
	{
		if (string.IsNullOrEmpty(achievementID))
		{
			return false;
		}
		if (mPendingChanges.ContainsKey(achievementID))
		{
			mPendingChanges[achievementID] = true;
			return true;
		}
		if (IsAchievementUnlocked(achievementID))
		{
			return true;
		}
		mPendingChanges.Add(achievementID, value: true);
		return true;
	}

	public bool ClearAchievement(string achievementID)
	{
		if (string.IsNullOrEmpty(achievementID) || !SteamManager.Initialized || !mInitialized)
		{
			return false;
		}
		mPendingChanges[achievementID] = false;
		return true;
	}

	public bool ClearAllUnlockedAchievements()
	{
		if (!SteamManager.Initialized || !mInitialized)
		{
			return false;
		}
		mClearKeys.Clear();
		mClearKeys.AddRange(mPendingChanges.Keys);
		foreach (KeyValuePair<string, bool> item in mAchievementCache)
		{
			if (item.Value && !mPendingChanges.ContainsKey(item.Key))
			{
				mClearKeys.Add(item.Key);
			}
		}
		foreach (string mClearKey in mClearKeys)
		{
			mPendingChanges[mClearKey] = false;
		}
		mClearKeys.Clear();
		return true;
	}

	private void RefreshAchievementCache()
	{
		mAchievementCache.Clear();
		uint numAchievements = SteamUserStats.GetNumAchievements();
		for (uint num = 0u; num < numAchievements; num++)
		{
			string achievementName = SteamUserStats.GetAchievementName(num);
			if (!string.IsNullOrEmpty(achievementName) && SteamUserStats.GetAchievement(achievementName, out var pbAchieved))
			{
				mAchievementCache[achievementName] = pbAchieved;
			}
		}
	}

	public bool IsAchievementUnlocked(string achievementID)
	{
		if (string.IsNullOrEmpty(achievementID) || !SteamManager.Initialized || !mInitialized)
		{
			return false;
		}
		if (mAchievementCache.TryGetValue(achievementID, out var value))
		{
			return value;
		}
		if (SteamUserStats.GetAchievement(achievementID, out value))
		{
			mAchievementCache[achievementID] = value;
			return value;
		}
		return false;
	}

	private void ScheduleRetry()
	{
		mNextAttempt = Time.realtimeSinceStartup + mRetryDelay;
		mRetryDelay = Mathf.Min(mRetryDelay * 2f, 300f);
	}

	private void OnUserStatsReceived(UserStatsReceived_t callback)
	{
		if (SteamManager.Initialized && callback.m_nGameID == SteamUtils.GetAppID().m_AppId && mSteamUserId != 0L && callback.m_steamIDUser.m_SteamID == mSteamUserId && !mInitialized && callback.m_eResult == EResult.k_EResultOK)
		{
			mInitialized = true;
			RefreshAchievementCache();
		}
	}

	private void OnUserStatsStored(UserStatsStored_t callback)
	{
		if (!SteamManager.Initialized || callback.m_nGameID != SteamUtils.GetAppID().m_AppId || !mStoreInFlight)
		{
			return;
		}
		mStoreInFlight = false;
		if (callback.m_eResult == EResult.k_EResultOK)
		{
			foreach (KeyValuePair<string, bool> mUploadingChange in mUploadingChanges)
			{
				if (mPendingChanges.TryGetValue(mUploadingChange.Key, out var value) && value == mUploadingChange.Value)
				{
					mPendingChanges.Remove(mUploadingChange.Key);
				}
			}
			mRetryDelay = 30f;
			mNextAttempt = Time.realtimeSinceStartup + 1f;
		}
		else
		{
			if (callback.m_eResult == EResult.k_EResultInvalidParam)
			{
				mInitialized = false;
				mAchievementCache.Clear();
				mNextRead = Time.realtimeSinceStartup + 30f;
			}
			DebugUtil.LogE($"[SteamAchievementManager] 提交失败，保留请求重试：{callback.m_eResult}");
			ScheduleRetry();
		}
		mUploadingChanges.Clear();
	}

	private void OnUserAchievementStored(UserAchievementStored_t callback)
	{
		if (DebugUtil.IsLogEnabled && SteamManager.Initialized && callback.m_nGameID == SteamUtils.GetAppID().m_AppId)
		{
			DebugUtil.LogI("[SteamAchievementManager] 成就已存储：" + callback.m_rgchAchievementName);
		}
	}

	private void OnDestroy()
	{
		mUserStatsReceived?.Dispose();
		mUserStatsStored?.Dispose();
		mUserAchievementStored?.Dispose();
	}

	public ulong RecordServerFlashExplosion(ulong throwerUID, ulong expectedSteamID = 0uL)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return 0uL;
		}
		float realtimeSinceStartup = Time.realtimeSinceStartup;
		mExpiredFlashTokens.Clear();
		foreach (KeyValuePair<ulong, (ulong, ulong, float)> mFlashExplosion in mFlashExplosions)
		{
			if (mFlashExplosion.Value.Item3 < realtimeSinceStartup)
			{
				mExpiredFlashTokens.Add(mFlashExplosion.Key);
			}
		}
		foreach (ulong mExpiredFlashToken in mExpiredFlashTokens)
		{
			mFlashExplosions.Remove(mExpiredFlashToken);
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(throwerUID);
		if (unitByUID == null || !unitByUID.isPlayer || throwerUID == 0L || (expectedSteamID != 0L && unitByUID.GetData<RoleData>().NetData.SteamID != expectedSteamID))
		{
			return 0uL;
		}
		ulong num = ++mNextFlashToken;
		mFlashExplosions[num] = (throwerUID, unitByUID.GetData<RoleData>().NetData.SteamID, realtimeSinceStartup + 30f);
		return num;
	}

	public void ReportLocalTeacherBlinded(ulong token)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (token != 0L && NetRuntime.IsConnected && localPlayer != null && localPlayer.isPlayer && localPlayer.IsTeacher)
		{
			if (MonoSingletonT<NetManager>.Instance.IsHost())
			{
				RecordServerFlashBlind(token, localPlayer.UID);
				return;
			}
			MonoSingletonT<RoomManager>.Instance.SendToServer(new FlashbangBlinded_C2S
			{
				achievementToken = token
			});
		}
	}

	public void RecordServerFlashBlind(ulong token, ulong teacherUID)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || !mFlashExplosions.TryGetValue(token, out (ulong, ulong, float) value))
		{
			return;
		}
		if (Time.realtimeSinceStartup > value.Item3)
		{
			mFlashExplosions.Remove(token);
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(teacherUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(value.Item1);
		if (unitByUID != null && unitByUID.isPlayer && unitByUID.IsTeacher && unitByUID2 != null && unitByUID2.isPlayer && unitByUID2.GetData<RoleData>().NetData.SteamID == value.Item2)
		{
			mFlashExplosions.Remove(token);
			BroadcastUnLockAchievement("SDLS", value.Item1, 0uL);
		}
	}

	public void RecordServerBananaThrown(ulong bananaUID, ulong throwerUID)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && bananaUID != 0L)
		{
			mServerBananaThrowers.Remove(bananaUID);
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(throwerUID);
			if (throwerUID != 0L && unitByUID != null && unitByUID.isPlayer)
			{
				mServerBananaThrowers[bananaUID] = (throwerUID, unitByUID.GetData<RoleData>().NetData.SteamID);
			}
		}
	}

	public void RecordServerBananaSlip(ulong bananaUID, ulong slippedUID)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(slippedUID);
		if (slippedUID != 0L && unitByUID != null && unitByUID.isPlayer && unitByUID.IsStudent)
		{
			BroadcastUnLockAchievement("JXLS", slippedUID, 0uL);
		}
		if (mServerBananaThrowers.TryGetValue(bananaUID, out (ulong, ulong) value))
		{
			mServerBananaThrowers.Remove(bananaUID);
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(value.Item1);
			if (unitByUID != null && unitByUID.isPlayer && unitByUID.IsTeacher && unitByUID2 != null && unitByUID2.isPlayer && unitByUID2.GetData<RoleData>().NetData.SteamID == value.Item2)
			{
				BroadcastUnLockAchievement("LSDX", value.Item1, value.Item2);
			}
		}
	}

	public void RecordServerInkHit(ulong throwerUID, ulong targetUID, ulong expectedSteamID = 0uL)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && throwerUID != 0L && targetUID != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(throwerUID);
			Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(targetUID);
			if (unitByUID != null && unitByUID.isPlayer && unitByUID2 != null && unitByUID2.isPlayer && unitByUID2.IsTeacher && (expectedSteamID == 0L || unitByUID.GetData<RoleData>().NetData.SteamID == expectedSteamID))
			{
				BroadcastUnLockAchievement("MSHL", throwerUID, 0uL);
			}
		}
	}

	public static void ForgetBananaAchievementOwner(ulong bananaUID)
	{
		if (MonoSingletonT<SteamAchievementManager>.IsSingletonActive())
		{
			MonoSingletonT<SteamAchievementManager>.Instance.mServerBananaThrowers.Remove(bananaUID);
		}
	}

	public void RecordLocalChalkThrown(ulong teacherUID, ulong chalkUID, bool classInProgress)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (classInProgress && NetRuntime.IsConnected && localPlayer != null && localPlayer.isPlayer && localPlayer.IsTeacher && localPlayer.UID == teacherUID && chalkUID != 0L && mPendingChalkHits.Add(chalkUID))
		{
			mLocalChalkThrows++;
		}
	}

	public void ReceiveChalkHitConfirmation(ChalkHitConfirmed_S2C message)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (NetRuntime.IsConnected && localPlayer != null && localPlayer.isPlayer && localPlayer.IsTeacher && message.ChalkUID != 0L && message.PlayerUID == localPlayer.UID && message.SteamID != 0L && message.SteamID == localPlayer.GetData<RoleData>().NetData.SteamID)
		{
			mPendingChalkHits.Remove(message.ChalkUID);
		}
	}

	public void RecordServerTeacherMechanismUsed(ulong teacherUID)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && mServerClassInitialSeconds.HasValue)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(teacherUID);
			if (unitByUID != null && unitByUID.isPlayer && unitByUID.IsTeacher)
			{
				mServerMechanismUsers.Add(unitByUID.GetData<RoleData>().NetData.SteamID);
			}
		}
	}

	public void RecordServerStudentCaught(ulong studentUID, bool classInProgress)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && classInProgress)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(studentUID);
			if (unitByUID != null && unitByUID.isPlayer && unitByUID.IsStudent)
			{
				mServerAnyStudentWasCaught = true;
			}
		}
	}

	public void RecordLocalStudentCaught(ulong studentUID, bool classInProgress)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (classInProgress && NetRuntime.IsConnected && localPlayer != null && localPlayer.isPlayer && localPlayer.IsStudent && localPlayer.UID == studentUID)
		{
			mLocalStudentWasCaught = true;
		}
	}

	public void RecordLocalClassParticipation(ulong playerUID)
	{
		mAchievementParticipantUID = playerUID;
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		mAchievementParticipantFloor = ((localPlayer != null && localPlayer.UID == playerUID) ? localPlayer.LastArrivedFloor : ((int?)null));
	}

	public static void ResetLocalClassParticipation()
	{
		if (MonoSingletonT<SteamAchievementManager>.IsSingletonActive())
		{
			MonoSingletonT<SteamAchievementManager>.Instance.mAchievementParticipantUID = 0uL;
			MonoSingletonT<SteamAchievementManager>.Instance.mAchievementParticipantFloor = null;
			MonoSingletonT<SteamAchievementManager>.Instance.mServerClassInitialSeconds = null;
			MonoSingletonT<SteamAchievementManager>.Instance.mLocalStudentWasCaught = false;
			MonoSingletonT<SteamAchievementManager>.Instance.mLocalChalkThrows = 0;
			MonoSingletonT<SteamAchievementManager>.Instance.mPendingChalkHits.Clear();
			MonoSingletonT<SteamAchievementManager>.Instance.mServerAnyStudentWasCaught = false;
			MonoSingletonT<SteamAchievementManager>.Instance.mServerMechanismUsers.Clear();
			MonoSingletonT<SteamAchievementManager>.Instance.mServerRescuePairs.Clear();
		}
	}

	public void RecordLocalClassAchievements(ClassEndMessageResponse_S2C result)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (!NetRuntime.IsConnected || localPlayer == null || !localPlayer.isPlayer)
		{
			ResetLocalClassParticipation();
			return;
		}
		bool num = CanUnlockFirstGame(result, mAchievementParticipantUID, localPlayer.UID, localPlayer.GetData<RoleData>().NetData.SteamID);
		int? num2 = mAchievementParticipantFloor;
		bool flag = mLocalStudentWasCaught;
		bool flag2 = mLocalChalkThrows > 0 && mPendingChalkHits.Count == 0;
		ResetLocalClassParticipation();
		if (!num)
		{
			return;
		}
		UnlockAchievement("KXDYK");
		ClassFinishPlayerScore[] playerScores = result.playerScores;
		for (int i = 0; i < playerScores.Length; i++)
		{
			ClassFinishPlayerScore classFinishPlayerScore = playerScores[i];
			if (classFinishPlayerScore.uid != localPlayer.UID || classFinishPlayerScore.steamID != localPlayer.GetData<RoleData>().NetData.SteamID)
			{
				continue;
			}
			if (classFinishPlayerScore.isTeacher & flag2)
			{
				UnlockAchievement("BFBZ");
			}
			if (classFinishPlayerScore.isTeacher == result.isTeacherWin)
			{
				UnlockAchievement(classFinishPlayerScore.isTeacher ? "LSSLS" : "XSDJ");
				if (!classFinishPlayerScore.isTeacher && !flag)
				{
					UnlockAchievement("ZBDW");
				}
				if (!classFinishPlayerScore.isTeacher && result.studentScore > 0f && classFinishPlayerScore.score >= result.studentScore * 0.5f)
				{
					UnlockAchievement("CJDFW");
				}
				if (num2 == 1)
				{
					UnlockAchievement("CCKT");
				}
				else if (num2 == 2)
				{
					UnlockAchievement("PTYK");
				}
				else if (num2 == 3)
				{
					UnlockAchievement("TDSK");
				}
				else if (num2 == 4)
				{
					UnlockAchievement("JTKT");
				}
				else if (num2 == 5)
				{
					UnlockAchievement("WJSJ");
				}
				else if (num2 == 6)
				{
					UnlockAchievement("CSJS");
				}
				else if (num2 == 7)
				{
					UnlockAchievement("HGJS");
				}
				else if (num2 == 8)
				{
					UnlockAchievement("SSKT");
				}
				else if (num2 == 9)
				{
					UnlockAchievement("ZZCKT");
				}
				else if (num2 == 10)
				{
					UnlockAchievement("KCKT");
				}
			}
			break;
		}
	}

	public static bool CanUnlockFirstGame(ClassEndMessageResponse_S2C result, ulong participantUID, ulong localUID, ulong localSteamID)
	{
		if (participantUID == 0L || participantUID != localUID || localSteamID == 0L || result.playerScores == null)
		{
			return false;
		}
		ClassFinishPlayerScore[] playerScores = result.playerScores;
		for (int i = 0; i < playerScores.Length; i++)
		{
			ClassFinishPlayerScore classFinishPlayerScore = playerScores[i];
			if (classFinishPlayerScore.uid == localUID && classFinishPlayerScore.steamID == localSteamID)
			{
				return true;
			}
		}
		return false;
	}

	public void RecordServerClassStarted(float initialSeconds)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			mServerClassInitialSeconds = initialSeconds;
			mServerMechanismUsers.Clear();
			mServerAnyStudentWasCaught = false;
			mServerRescuePairs.Clear();
		}
	}

	public void RecordServerClassAchievements(ClassEndMessageResponse_S2C result, float remainingSeconds, SteamMatchOutcome? outcome = null)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost())
		{
			return;
		}
		float? num = mServerClassInitialSeconds;
		ClassFinishPlayerScore[] playerScores;
		if (num.HasValue && result.isTeacherWin && result.playerScores != null)
		{
			playerScores = result.playerScores;
			for (int i = 0; i < playerScores.Length; i++)
			{
				ClassFinishPlayerScore classFinishPlayerScore = playerScores[i];
				if (classFinishPlayerScore.isTeacher && classFinishPlayerScore.uid != 0L && classFinishPlayerScore.steamID != 0L && !mServerMechanismUsers.Contains(classFinishPlayerScore.steamID))
				{
					BroadcastUnLockAchievement("LPJX", classFinishPlayerScore.uid, classFinishPlayerScore.steamID);
				}
			}
		}
		mServerMechanismUsers.Clear();
		bool flag = mServerAnyStudentWasCaught;
		mServerAnyStudentWasCaught = false;
		mServerClassInitialSeconds = null;
		mServerRescuePairs.Clear();
		if (!num.HasValue || result.playerScores == null)
		{
			return;
		}
		if (result.isTeacherWin)
		{
			float num2 = num.Value - remainingSeconds;
			bool flag2 = outcome == SteamMatchOutcome.TeacherCatch && num.Value > 0f && remainingSeconds >= 0f && num2 >= 0f && num2 <= 180f;
			if (outcome != SteamMatchOutcome.TeacherCatch && outcome != SteamMatchOutcome.TeacherTimeout)
			{
				return;
			}
			playerScores = result.playerScores;
			for (int i = 0; i < playerScores.Length; i++)
			{
				ClassFinishPlayerScore classFinishPlayerScore2 = playerScores[i];
				if (classFinishPlayerScore2.isTeacher && classFinishPlayerScore2.uid != 0L && classFinishPlayerScore2.steamID != 0L)
				{
					BroadcastUnLockAchievement((outcome == SteamMatchOutcome.TeacherCatch) ? "QTZB" : "SDXK", classFinishPlayerScore2.uid, classFinishPlayerScore2.steamID);
					if (flag2)
					{
						BroadcastUnLockAchievement("SFZQC", classFinishPlayerScore2.uid, classFinishPlayerScore2.steamID);
					}
				}
			}
			return;
		}
		RecordLastFreeStudent(result);
		if (!flag)
		{
			playerScores = result.playerScores;
			for (int i = 0; i < playerScores.Length; i++)
			{
				ClassFinishPlayerScore classFinishPlayerScore3 = playerScores[i];
				if (!classFinishPlayerScore3.isTeacher && classFinishPlayerScore3.uid != 0L && classFinishPlayerScore3.steamID != 0L)
				{
					BroadcastUnLockAchievement("WRBB", classFinishPlayerScore3.uid, classFinishPlayerScore3.steamID);
				}
			}
		}
		float num3 = num.Value - remainingSeconds;
		if (!(num.Value > 0f) || !(remainingSeconds >= 0f) || !(num3 >= 0f) || !(num3 <= 180f))
		{
			return;
		}
		playerScores = result.playerScores;
		for (int i = 0; i < playerScores.Length; i++)
		{
			ClassFinishPlayerScore classFinishPlayerScore4 = playerScores[i];
			if (!classFinishPlayerScore4.isTeacher && classFinishPlayerScore4.uid != 0L && classFinishPlayerScore4.steamID != 0L)
			{
				BroadcastUnLockAchievement("TQXK", classFinishPlayerScore4.uid, classFinishPlayerScore4.steamID);
			}
		}
	}

	private void RecordLastFreeStudent(ClassEndMessageResponse_S2C result)
	{
		ulong num = 0uL;
		ClassFinishPlayerScore[] playerScores = result.playerScores;
		for (int i = 0; i < playerScores.Length; i++)
		{
			ClassFinishPlayerScore classFinishPlayerScore = playerScores[i];
			if (classFinishPlayerScore.isTeacher)
			{
				continue;
			}
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(classFinishPlayerScore.uid);
			if (unitByUID == null || !unitByUID.isPlayer || !unitByUID.IsStudent || classFinishPlayerScore.steamID == 0L)
			{
				return;
			}
			if (unitByUID.CurState() == 103)
			{
				continue;
			}
			MountingPointDataNet mountingPointNet = unitByUID.GetData<RoleData>().NetData.MountingPointNet;
			if (mountingPointNet.HaveValue && mountingPointNet.MountingUID != 0L)
			{
				Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(mountingPointNet.MountingUID);
				if (unitByUID2 == null)
				{
					return;
				}
				if (unitByUID2.IsTeacher || unitByUID2.GetComponent<PunishPillarComponent>() != null)
				{
					continue;
				}
			}
			if (num != 0L)
			{
				return;
			}
			num = classFinishPlayerScore.uid;
		}
		if (num != 0L)
		{
			BroadcastUnLockAchievement("JDFP", num, 0uL);
		}
	}

	public void RecordServerTrickScore(ulong playerUID, float previousScore, float currentScore, float targetScore, float remainingSeconds, bool classInProgress)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost() && classInProgress && playerUID != 0L)
		{
			Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUID);
			if (unitByUID != null && unitByUID.isPlayer && unitByUID.IsStudent && remainingSeconds >= 0f && remainingSeconds <= 30f && targetScore > 0f && previousScore < targetScore && currentScore >= targetScore && currentScore > previousScore)
			{
				BroadcastUnLockAchievement("YSDF", playerUID, 0uL);
			}
		}
	}

	public void RecordServerStudentRescue(ulong rescuerUID, ulong rescuedUID, bool rescueSucceeded, bool classInProgress)
	{
		if (!MonoSingletonT<NetManager>.Instance.IsHost() || !classInProgress || !rescueSucceeded || rescuerUID == 0L || rescuedUID == 0L || rescuerUID == rescuedUID)
		{
			return;
		}
		Unit unitByUID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(rescuerUID);
		Unit unitByUID2 = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(rescuedUID);
		if (unitByUID == null || unitByUID2 == null || !unitByUID.isPlayer || !unitByUID2.isPlayer || !unitByUID.IsStudent || !unitByUID2.IsStudent)
		{
			return;
		}
		BroadcastUnLockAchievement("TXBP", rescuerUID, 0uL);
		ulong steamID = unitByUID.GetData<RoleData>().NetData.SteamID;
		ulong steamID2 = unitByUID2.GetData<RoleData>().NetData.SteamID;
		(ulong, ulong) item = (steamID, steamID2);
		(ulong, ulong) item2 = (steamID2, steamID);
		if (!mServerRescuePairs.Add(item))
		{
			return;
		}
		if (mServerRescuePairs.Contains(item2))
		{
			BroadcastUnLockAchievement("HBHZ", rescuerUID, 0uL);
			BroadcastUnLockAchievement("HBHZ", rescuedUID, 0uL);
		}
		int num = 0;
		foreach (var mServerRescuePair in mServerRescuePairs)
		{
			if (mServerRescuePair.Rescuer == steamID)
			{
				num++;
			}
		}
		if (num == 3)
		{
			BroadcastUnLockAchievement("JCW", rescuerUID, 0uL);
		}
	}

	public void ReceiveServerAchievement(UnLockAchievement_S2C message)
	{
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		if (NetRuntime.IsConnected && localPlayer != null && localPlayer.isPlayer && message.PlayerUID != 0L && message.PlayerUID == localPlayer.UID && message.SteamID != 0L && message.SteamID == localPlayer.GetData<RoleData>().NetData.SteamID && !string.IsNullOrEmpty(message.Key))
		{
			UnlockAchievement(message.Key);
		}
	}

	public void BroadcastUnLockAchievement(string key, ulong playerUID = 0uL, ulong steamID = 0uL)
	{
		if (MonoSingletonT<NetManager>.Instance.IsHost())
		{
			if (steamID == 0L)
			{
				steamID = MonoSingletonT<UnitManager>.Instance.GetUnitByUID(playerUID)?.GetData<RoleData>().NetData.SteamID ?? 0;
			}
			if (playerUID != 0L && steamID != 0L)
			{
				UnLockAchievement_S2C message = new UnLockAchievement_S2C
				{
					Key = key,
					PlayerUID = playerUID,
					SteamID = steamID
				};
				ReceiveServerAchievement(message);
				MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(message);
			}
		}
	}
}
