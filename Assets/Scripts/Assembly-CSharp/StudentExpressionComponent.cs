using System;
using System.Collections.Generic;
using Mirror;
using UnityEngine;
using cfg;

public class StudentExpressionComponent : UnitComponent
{
	private enum EPlaybackPhase
	{
		None = 0,
		WaitingForEmpty = 1,
		WaitingForExpression = 2,
		Playing = 3,
		Finishing = 4
	}

	private const int SwayDanceExpressionId = 3002;

	private const int FanNoseExpressionId = 3004;

	private const int TRexExpressionId = 3005;

	private const float mDefaultExpressionDuration = 3f;

	private static readonly int mExpressionFinishedHash = Animator.StringToHash("ExpressionFinished");

	private const string mExpressionLayerName = "ExpressionLayer";

	private static readonly int mEmptyStateHash = Animator.StringToHash("ExpressionLayer.Empty");

	private const string mHandExpressionLayerName = "ExpressionHandLayer";

	private static readonly int mHandEmptyStateHash = Animator.StringToHash("ExpressionHandLayer.Empty");

	private const string mOneHandExpressionLayerName = "ExpressionOneHandLayer";

	private static readonly int mOneHandEmptyStateHash = Animator.StringToHash("ExpressionOneHandLayer.Empty");

	private readonly Dictionary<int, int> mTriggerHashes = new Dictionary<int, int>();

	private readonly List<int> mExpressionTriggerHashes = new List<int>();

	private AnimationComponent mAnimationComponent;

	private Animator mAnimator;

	private RuntimeAnimatorController mController;

	private int mHandLayerIndex = -1;

	private int mOneHandLayerIndex = -1;

	private int mFullBodyLayerIndex = -1;

	private int mLayerIndex = -1;

	private int mActiveEmptyStateHash;

	private bool mWaitingForStandingPose;

	private static readonly int mStandingIdleStateHash = Animator.StringToHash("Base Layer.Idle");

	private static readonly int mStandingWalkStateHash = Animator.StringToHash("Base Layer.Walk");

	private static readonly int mCrawlIdleStateHash = Animator.StringToHash("Base Layer.Crawl_Idle");

	private static readonly int mCrawlMoveStateHash = Animator.StringToHash("Base Layer.CrawlMove");

	private int mPendingTriggerHash;

	private EPlaybackPhase mPlaybackPhase;

	private float mRemainingExpressionTime;

	private FsmComponent mFsmComponent;

	private InputComponent mInputComponent;

	private StudentStunComponent mStunComponent;

	private StudentCrawlComponent mCrawlComponent;

	private BeCatchedComponent mBeCatchedComponent;

	private RoleData mRoleData;

	private bool mWasWheelAvailable;

	private UIManager mUIManager;

	private InputManager mInputManager;

	private SceneManager mSceneManager;

	private StudentItemUseComponent mHandItemUseComponent;

	private MouthItemUseComponent mMouthItemUseComponent;

	private uint mExpressionRevision;

	private uint mInterruptEpoch;

	private uint mNetworkPlaybackId;

	private int mNetworkExpressionId;

	private uint mLastServerRequestId;

	private uint mNextRequestId;

	private uint mPendingRequestId;

	private int mRequestedExpressionId;

	private uint mCanceledThroughRequestId;

	private uint mSuppressedPlaybackId;

	private uint mPreparedPlaybackId;

	private uint mPredictedPlaybackId;

	private uint mPredictedInterruptEpoch;

	private bool mHasExpressionState;

	private bool mExpressionQuerySent;

	private const float mExpressionQueryRetryInterval = 1f;

	private float mNextExpressionQueryTime;

	private bool mPreparingItemUse;

	private uint mPendingStopRequestId;

	private bool mHasQueuedExpression;

	private int mQueuedExpressionId;

	private uint mQueuedRequestId;

	private bool mLocalExpressionTriggerIssued;

	private uint mDeferredHostReplyRequestId;

	private int mExpressionAfterCrawl;

	public Expression CurrentExpression { get; private set; }

	public bool IsPlaying => CurrentExpression != null;

	public bool IsAwaitingExpression
	{
		get
		{
			if (mPendingRequestId == 0 && !mHasQueuedExpression)
			{
				return mExpressionAfterCrawl != 0;
			}
			return true;
		}
	}

	private bool HasNetworkExpression
	{
		get
		{
			if (mNetworkPlaybackId != 0)
			{
				return mSuppressedPlaybackId != mNetworkPlaybackId;
			}
			return false;
		}
	}

	internal Vector3 GetExpressionCameraRotation()
	{
		int num = CurrentExpression?.Id ?? 0;
		if ((num != 3002 && num != 3004 && num != 3005) || !base.IsActive || mPlaybackPhase == EPlaybackPhase.WaitingForEmpty || mAnimator == null || !mAnimator.isActiveAndEnabled || !mAnimator.isInitialized || mAnimator.runtimeAnimatorController != mController || mLayerIndex < 0 || mLayerIndex >= mAnimator.layerCount)
		{
			return Vector3.zero;
		}
		AnimatorStateInfo animatorStateInfo = mAnimator.GetCurrentAnimatorStateInfo(mLayerIndex);
		bool flag = animatorStateInfo.fullPathHash == mActiveEmptyStateHash;
		float num2 = (flag ? 0f : 1f);
		if (mAnimator.IsInTransition(mLayerIndex))
		{
			AnimatorStateInfo nextAnimatorStateInfo = mAnimator.GetNextAnimatorStateInfo(mLayerIndex);
			float to = ((nextAnimatorStateInfo.fullPathHash == mActiveEmptyStateHash) ? 0f : 1f);
			num2 = Mathf.SmoothStep(num2, to, mAnimator.GetAnimatorTransitionInfo(mLayerIndex).normalizedTime);
			if (flag)
			{
				animatorStateInfo = nextAnimatorStateInfo;
			}
		}
		if (num2 <= 0f)
		{
			return Vector3.zero;
		}
		if (num == 3005)
		{
			float num3 = Mathf.Repeat(animatorStateInfo.normalizedTime, 1f);
			return new Vector3(-1.35f * Mathf.Cos((num3 - 1f / 3f) * 4f * MathF.PI) * num2, 0f, 0f);
		}
		Transform partRoot = base.owner.GetPartRoot(EUnitPartType.HeadPosition);
		if (partRoot == null)
		{
			return Vector3.zero;
		}
		float x = base.owner.transform.InverseTransformPoint(partRoot.position).x;
		float num4 = ((num == 3004) ? Mathf.Clamp((0f - x) * 20f, -1f, 1f) : Mathf.Clamp((0f - x) * 50f, -1.25f, 1.25f));
		return new Vector3(0f, 0f, num4 * num2);
	}

	public override void OnActive()
	{
		base.OnActive();
		UnregisterLifecycleEvents();
		StopLocalExpression();
		ResetExpressionNetwork();
		mFsmComponent = base.owner.GetComponent<FsmComponent>();
		mInputComponent = base.owner.GetComponent<InputComponent>();
		mStunComponent = base.owner.GetComponent<StudentStunComponent>();
		mCrawlComponent = base.owner.GetComponent<StudentCrawlComponent>();
		mBeCatchedComponent = base.owner.GetComponent<BeCatchedComponent>();
		mRoleData = base.owner.GetData<RoleData>();
		mHandItemUseComponent = base.owner.GetComponent<StudentItemUseComponent>();
		mMouthItemUseComponent = base.owner.GetComponent<MouthItemUseComponent>();
		mSceneManager = (MonoSingletonT<SceneManager>.IsSingletonActive() ? MonoSingletonT<SceneManager>.Instance : null);
		if (mSceneManager != null)
		{
			mSceneManager.SceneChanging += OnSceneChanging;
		}
		if (base.owner.isLocalPlayer)
		{
			mUIManager = SingletonT<UIManager>.Instance;
			mInputManager = MonoSingletonT<InputManager>.Instance;
			mUIManager.OperationWindowOpening += OnOperationWindowOpening;
			mInputManager.ApplicationFocusChanged += OnApplicationFocusChanged;
		}
		mWasWheelAvailable = CanOpenWheel();
	}

	public bool CanOpenWheel()
	{
		if (base.IsActive && base.owner != null && base.owner.isActived && !base.owner.IsDead && base.owner.UnitSubType == EUnitSubType.Student)
		{
			InputComponent inputComponent = mInputComponent;
			if (inputComponent == null || !inputComponent.IsControlLocked)
			{
				StudentStunComponent studentStunComponent = mStunComponent;
				if (studentStunComponent == null || !studentStunComponent.isStuned)
				{
					StudentStunComponent studentStunComponent2 = mStunComponent;
					if (studentStunComponent2 == null || !studentStunComponent2.isRecovery)
					{
						if (!base.owner.IsCarryingWithPliers)
						{
							RadioExerciseComponent current = RadioExerciseComponent.Current;
							if (current != null && current.IsActiveExerciseAreaAt(base.owner.Position))
							{
								goto IL_00ac;
							}
						}
						if (mSceneManager != null && mSceneManager.IsChangingScene)
						{
							return false;
						}
						if (base.owner.isLocalPlayer)
						{
							if (Application.isFocused)
							{
								UIManager uIManager = mUIManager;
								if (uIManager == null || !uIManager.HasExpressionBlockingUI)
								{
									InputManager inputManager = mInputManager;
									if ((object)inputManager == null || !inputManager.FrozedAllInput)
									{
										InputManager inputManager2 = mInputManager;
										if ((object)inputManager2 == null || !inputManager2.FrozedPlayerInput)
										{
											InputManager inputManager3 = mInputManager;
											if (((object)inputManager3 == null || !inputManager3.FrozedAllWithoutBase) && !UIPopRebindView2.InKeyBinding && (!(GameRoot.Inst != null) || !GameRoot.Inst.IsLoadingUIVisible))
											{
												goto IL_0151;
											}
										}
									}
								}
							}
							return false;
						}
						goto IL_0151;
					}
				}
			}
		}
		goto IL_00ac;
		IL_00ac:
		return false;
		IL_0151:
		int num = ((mFsmComponent != null) ? mFsmComponent.CurState() : base.owner.CurState());
		if (!IsSupportedWheelState(num))
		{
			return false;
		}
		if (num == 102 || num == 103)
		{
			return IsMountReady(num);
		}
		return mBeCatchedComponent?.catcher == null;
	}

	public bool CanPlayExpression(int expressionId)
	{
		return CanPlayExpression(Tables.TbExpression?.GetOrDefault(expressionId));
	}

	public void OnMainStateChanged(int previousState, int currentState)
	{
		if (base.IsActive)
		{
			if (ShouldInterruptForStateChange(previousState, currentState))
			{
				InterruptForStateChange();
			}
			RefreshStateRules();
		}
	}

	public void OnCrawlStateChanged(bool crawling)
	{
		if (base.IsActive && crawling)
		{
			InterruptForStateChange();
		}
	}

	public void InterruptForStateChange()
	{
		InterruptExpressionNetwork();
		if (base.owner != null && base.owner.isLocalPlayer)
		{
			(mInputComponent ?? base.owner.GetComponent<InputComponent>())?.CancelExpressionWheel();
		}
		mWasWheelAvailable = false;
	}

	public void OnItemActionStarted()
	{
		InterruptForStateChange();
	}

	public bool TryPlayExpression(int expressionId)
	{
		return RequestExpression(expressionId);
	}

	private bool TryPlayLocalExpression(int expressionId)
	{
		if (!base.IsActive || base.owner == null || !base.owner.isActived || base.owner.IsDead || base.owner.UnitSubType != EUnitSubType.Student)
		{
			return false;
		}
		Expression expression = Tables.TbExpression?.GetOrDefault(expressionId);
		if (!CanPlayExpression(expression) || !EnsureAnimatorBinding() || !mTriggerHashes.TryGetValue(expressionId, out var value))
		{
			return false;
		}
		StopLocalExpression(resetLayer: true);
		int fullPathHash = mAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
		int num = (mAnimator.IsInTransition(0) ? mAnimator.GetNextAnimatorStateInfo(0).fullPathHash : 0);
		StudentCrawlComponent studentCrawlComponent = mCrawlComponent;
		mWaitingForStandingPose = (studentCrawlComponent != null && studentCrawlComponent.IsCrawling) || fullPathHash == mCrawlIdleStateHash || fullPathHash == mCrawlMoveStateHash || num == mCrawlIdleStateHash || num == mCrawlMoveStateHash;
		switch ((ExpressionDataManager.EExpressionAnimType)expression.Type)
		{
		case ExpressionDataManager.EExpressionAnimType.Pose:
			mLayerIndex = mFullBodyLayerIndex;
			mActiveEmptyStateHash = mEmptyStateHash;
			break;
		case ExpressionDataManager.EExpressionAnimType.SingleHand:
			mLayerIndex = mOneHandLayerIndex;
			mActiveEmptyStateHash = mOneHandEmptyStateHash;
			break;
		default:
			mLayerIndex = mHandLayerIndex;
			mActiveEmptyStateHash = mHandEmptyStateHash;
			break;
		}
		CurrentExpression = expression;
		mRemainingExpressionTime = ((expression.Time > 0f && !float.IsInfinity(expression.Time)) ? expression.Time : 3f);
		mPendingTriggerHash = value;
		mPlaybackPhase = EPlaybackPhase.WaitingForEmpty;
		return true;
	}

	public void StopExpression()
	{
		InterruptExpressionNetwork();
	}

	private void StopLocalExpression(bool resetLayer = false)
	{
		if ((resetLayer || IsPlaying) && mAnimator != null && mAnimator.runtimeAnimatorController == mController && mAnimator.isInitialized)
		{
			ResetExpressionLayer(mHandLayerIndex, mHandEmptyStateHash);
			ResetExpressionLayer(mOneHandLayerIndex, mOneHandEmptyStateHash);
			ResetExpressionLayer(mFullBodyLayerIndex, mEmptyStateHash);
			mAnimator.SetBool(mExpressionFinishedHash, value: false);
			for (int i = 0; i < mExpressionTriggerHashes.Count; i++)
			{
				mAnimator.ResetTrigger(mExpressionTriggerHashes[i]);
			}
		}
		ClearPlaybackState();
	}

	private void ResetExpressionLayer(int layerIndex, int emptyStateHash)
	{
		if (layerIndex >= 0 && layerIndex < mAnimator.layerCount)
		{
			AnimationComponent.TrySetLayerWeight(mAnimator, layerIndex, 0f);
			AnimationComponent.TryPlayStateOnLayer(mAnimator, layerIndex, emptyStateHash);
		}
	}

	private void RequestLocalExpressionExit()
	{
		mRemainingExpressionTime = 0f;
		if (mPlaybackPhase == EPlaybackPhase.WaitingForEmpty)
		{
			StopLocalExpression();
		}
	}

	public override void OnLateUpdate(float deltaTime)
	{
		base.OnLateUpdate(deltaTime);
		if (!base.IsActive)
		{
			return;
		}
		if (!NetworkServer.active && !base.owner.isLocalPlayer)
		{
			SceneManager sceneManager = mSceneManager;
			if ((object)sceneManager != null && sceneManager.IsChangingScene)
			{
				return;
			}
		}
		RefreshStateRules();
		if (mExpressionAfterCrawl != 0)
		{
			StudentCrawlComponent studentCrawlComponent = mCrawlComponent;
			if (studentCrawlComponent == null || !studentCrawlComponent.IsCrawling)
			{
				int expressionId = mExpressionAfterCrawl;
				mExpressionAfterCrawl = 0;
				RequestExpression(expressionId);
			}
		}
		UpdateExpressionNetwork();
		if (!IsPlaying)
		{
			return;
		}
		if (mAnimator == null || !mAnimator.isActiveAndEnabled || !mAnimator.isInitialized || mAnimator.runtimeAnimatorController != mController || mAnimationComponent == null || mAnimationComponent.animator != mAnimator || mLayerIndex < 0 || mLayerIndex >= mAnimator.layerCount)
		{
			StopExpression();
			ClearAnimatorBinding();
			return;
		}
		bool flag = mAnimator.IsInTransition(mLayerIndex);
		bool flag2 = mAnimator.GetCurrentAnimatorStateInfo(mLayerIndex).fullPathHash == mActiveEmptyStateHash;
		if (mPlaybackPhase == EPlaybackPhase.WaitingForEmpty)
		{
			if (mWaitingForStandingPose)
			{
				int fullPathHash = mAnimator.GetCurrentAnimatorStateInfo(0).fullPathHash;
				StudentCrawlComponent studentCrawlComponent2 = mCrawlComponent;
				if ((studentCrawlComponent2 != null && studentCrawlComponent2.IsCrawling) || mAnimator.IsInTransition(0) || (fullPathHash != mStandingIdleStateHash && fullPathHash != mStandingWalkStateHash))
				{
					return;
				}
				mWaitingForStandingPose = false;
			}
			if (!flag & flag2)
			{
				AnimationComponent.TrySetLayerWeight(mAnimator, mLayerIndex, 1f);
				mAnimator.SetTrigger(mPendingTriggerHash);
				mPlaybackPhase = EPlaybackPhase.WaitingForExpression;
				OnExpressionTriggerIssued();
			}
			return;
		}
		if (mPlaybackPhase == EPlaybackPhase.Finishing)
		{
			if (!flag & flag2)
			{
				FinishExpressionNetwork();
			}
			return;
		}
		mRemainingExpressionTime = Mathf.Max(0f, mRemainingExpressionTime - deltaTime);
		if (mPlaybackPhase == EPlaybackPhase.WaitingForExpression)
		{
			bool flag3 = flag && mAnimator.GetNextAnimatorStateInfo(mLayerIndex).fullPathHash != mActiveEmptyStateHash;
			if (flag2 && !flag3)
			{
				return;
			}
			mPlaybackPhase = EPlaybackPhase.Playing;
		}
		if (mRemainingExpressionTime <= 0f)
		{
			mAnimator.SetBool(mExpressionFinishedHash, value: true);
			mPlaybackPhase = EPlaybackPhase.Finishing;
		}
		else if (!flag & flag2)
		{
			FinishExpressionNetwork();
		}
	}

	public override void OnBindObj(ObjectModel obj)
	{
		base.OnBindObj(obj);
		StopLocalExpression();
		ClearAnimatorBinding();
		EnsureAnimatorBinding();
	}

	public override void OnDisBindObj(ObjectModel obj)
	{
		StopOwnedExpression();
		ClearAnimatorBinding();
		base.OnDisBindObj(obj);
	}

	public override void OnResetData()
	{
		StopOwnedExpression();
		base.OnResetData();
	}

	public override void OnPassive()
	{
		UnregisterLifecycleEvents();
		StopOwnedExpression();
		ClearAnimatorBinding();
		base.OnPassive();
	}

	public override void OnRecycle()
	{
		UnregisterLifecycleEvents();
		StopOwnedExpression();
		ClearAnimatorBinding();
		mFsmComponent = null;
		mInputComponent = null;
		mStunComponent = null;
		mCrawlComponent = null;
		mBeCatchedComponent = null;
		mRoleData = null;
		mHandItemUseComponent = null;
		mMouthItemUseComponent = null;
		mWasWheelAvailable = false;
		ResetExpressionNetwork();
		base.owner = null;
		base.OnRecycle();
	}

	private bool EnsureAnimatorBinding()
	{
		AnimationComponent animationComponent = base.owner?.GetComponent<AnimationComponent>();
		Animator animator = animationComponent?.animator;
		if (animator == null || !animator.isActiveAndEnabled || !animator.isInitialized || animator.runtimeAnimatorController == null)
		{
			return false;
		}
		if (animator == mAnimator && animator.runtimeAnimatorController == mController && mHandLayerIndex >= 0 && mOneHandLayerIndex >= 0 && mFullBodyLayerIndex >= 0)
		{
			return true;
		}
		StopLocalExpression();
		ClearAnimatorBinding();
		int layerIndex = animator.GetLayerIndex("ExpressionLayer");
		int layerIndex2 = animator.GetLayerIndex("ExpressionHandLayer");
		int layerIndex3 = animator.GetLayerIndex("ExpressionOneHandLayer");
		if (layerIndex < 0 || layerIndex2 < 0 || layerIndex3 < 0 || !animator.HasState(layerIndex, mEmptyStateHash) || !animator.HasState(layerIndex2, mHandEmptyStateHash) || !animator.HasState(layerIndex3, mOneHandEmptyStateHash))
		{
			return false;
		}
		mAnimationComponent = animationComponent;
		mAnimator = animator;
		mController = animator.runtimeAnimatorController;
		mFullBodyLayerIndex = layerIndex;
		mHandLayerIndex = layerIndex2;
		mOneHandLayerIndex = layerIndex3;
		AnimatorControllerParameter[] parameters = animator.parameters;
		IReadOnlyList<Expression> allExpressions = SingletonT<ExpressionDataManager>.Instance.AllExpressions;
		for (int i = 0; i < allExpressions.Count; i++)
		{
			Expression expression = allExpressions[i];
			if (string.IsNullOrEmpty(expression.AnimParam))
			{
				continue;
			}
			int num = Animator.StringToHash(expression.AnimParam);
			for (int j = 0; j < parameters.Length; j++)
			{
				if (parameters[j].nameHash == num && parameters[j].type == AnimatorControllerParameterType.Trigger)
				{
					mTriggerHashes[expression.Id] = num;
					if (!mExpressionTriggerHashes.Contains(num))
					{
						mExpressionTriggerHashes.Add(num);
					}
					break;
				}
			}
		}
		StopLocalExpression(resetLayer: true);
		return true;
	}

	private void OnOperationWindowOpening()
	{
		InterruptForStateChange();
	}

	private void OnApplicationFocusChanged(bool hasFocus)
	{
		if (!hasFocus)
		{
			InterruptForStateChange();
		}
	}

	private void OnSceneChanging()
	{
		InterruptForStateChange();
	}

	private void UnregisterLifecycleEvents()
	{
		if (mUIManager != null)
		{
			mUIManager.OperationWindowOpening -= OnOperationWindowOpening;
		}
		if (mInputManager != null)
		{
			mInputManager.ApplicationFocusChanged -= OnApplicationFocusChanged;
		}
		if (mSceneManager != null)
		{
			mSceneManager.SceneChanging -= OnSceneChanging;
		}
		mUIManager = null;
		mInputManager = null;
		mSceneManager = null;
	}

	private static bool IsSupportedType(int type)
	{
		if (type != 1 && type != 2)
		{
			return type == 3;
		}
		return true;
	}

	private bool CanPlayExpression(Expression expression)
	{
		if (expression != null && CanOpenWheel())
		{
			if (expression.Type == 3)
			{
				StudentRadioExercisePoseComponent component = base.owner.GetComponent<StudentRadioExercisePoseComponent>();
				if (component != null && component.IsParticipating)
				{
					goto IL_002d;
				}
			}
			int state = ((mFsmComponent != null) ? mFsmComponent.CurState() : base.owner.CurState());
			return IsTypeAllowedForPose(expression.Type, state);
		}
		goto IL_002d;
		IL_002d:
		return false;
	}

	private bool IsMountReady(int state)
	{
		Unit unit = mBeCatchedComponent?.catcher;
		if (unit == null || !unit.isActived || unit.IsDead || mRoleData == null || base.owner.transform == null)
		{
			return false;
		}
		if ((state == 102 && !unit.IsTeacher) || (state == 103 && unit.UnitSubType != EUnitSubType.PunishPillar))
		{
			return false;
		}
		MountingPointDataNet mountingPointNet = mRoleData.NetData.MountingPointNet;
		if (!mountingPointNet.HaveValue || mountingPointNet.MountingUID != unit.UID || mountingPointNet.MountingPoint == EUnitPartType.None)
		{
			return false;
		}
		Transform partRoot = unit.GetPartRoot(mountingPointNet.MountingPoint);
		if (partRoot != null)
		{
			return base.owner.transform.parent == partRoot;
		}
		return false;
	}

	private void RefreshStateRules()
	{
		bool flag = CanOpenWheel();
		if (!flag && (mWasWheelAvailable || IsPlaying || HasNetworkExpression || IsAwaitingExpression))
		{
			InterruptForStateChange();
		}
		else if ((IsPlaying && !CanPlayExpression(CurrentExpression)) || (HasNetworkExpression && mPredictedPlaybackId == 0 && !IsPlaying && !CanPlayExpression(mNetworkExpressionId)) || (IsAwaitingExpression && !CanPlayExpression((mExpressionAfterCrawl != 0) ? mExpressionAfterCrawl : mRequestedExpressionId)))
		{
			StopUnavailableExpression();
		}
		mWasWheelAvailable = flag;
	}

	private static bool IsSupportedWheelState(int state)
	{
		if (state != 0 && state != 1 && state != 104 && state != 100 && state != 102)
		{
			return state == 103;
		}
		return true;
	}

	private static bool IsTypeAllowedForPose(int type, int state)
	{
		if (!IsSupportedType(type) || !IsSupportedWheelState(state))
		{
			return false;
		}
		if (type == 3 && state != 0)
		{
			return state == 1;
		}
		return true;
	}

	private static bool ShouldInterruptForStateChange(int previousState, int currentState)
	{
		if (previousState == currentState)
		{
			return false;
		}
		if (!IsBoundPose(previousState) && !IsBoundPose(currentState))
		{
			return !IsSupportedWheelState(currentState);
		}
		return true;
	}

	private static bool IsBoundPose(int state)
	{
		if (state != 100 && state != 102)
		{
			return state == 103;
		}
		return true;
	}

	private void StopOwnedExpression()
	{
		if (IsPlaying || HasNetworkExpression || IsAwaitingExpression)
		{
			StopExpression();
		}
	}

	private void ClearPlaybackState()
	{
		CurrentExpression = null;
		mLayerIndex = -1;
		mActiveEmptyStateHash = 0;
		mWaitingForStandingPose = false;
		mPendingTriggerHash = 0;
		mPlaybackPhase = EPlaybackPhase.None;
		mRemainingExpressionTime = 0f;
	}

	private void ClearAnimatorBinding()
	{
		mAnimationComponent = null;
		mAnimator = null;
		mController = null;
		mHandLayerIndex = -1;
		mOneHandLayerIndex = -1;
		mFullBodyLayerIndex = -1;
		mLayerIndex = -1;
		mTriggerHashes.Clear();
		mExpressionTriggerHashes.Clear();
	}

	private void ResetExpressionNetwork()
	{
		mExpressionRevision = 0u;
		mInterruptEpoch = 0u;
		mNetworkPlaybackId = 0u;
		mNetworkExpressionId = 0;
		mLastServerRequestId = 0u;
		mNextRequestId = 0u;
		mPendingRequestId = 0u;
		mRequestedExpressionId = 0;
		mCanceledThroughRequestId = 0u;
		mSuppressedPlaybackId = 0u;
		mPreparedPlaybackId = 0u;
		mPredictedPlaybackId = 0u;
		mPredictedInterruptEpoch = 0u;
		mHasExpressionState = NetworkServer.active;
		mExpressionQuerySent = false;
		mNextExpressionQueryTime = 0f;
		mPreparingItemUse = false;
		mPendingStopRequestId = 0u;
		mHasQueuedExpression = false;
		mQueuedExpressionId = 0;
		mQueuedRequestId = 0u;
		mLocalExpressionTriggerIssued = false;
		mDeferredHostReplyRequestId = 0u;
		mExpressionAfterCrawl = 0;
	}

	private bool RequestExpression(int expressionId)
	{
		if (base.owner == null || !base.owner.isLocalPlayer || mPreparingItemUse || !CanPlayExpression(expressionId) || !IsNetworkReady() || !EnsureAnimatorBinding() || !mTriggerHashes.ContainsKey(expressionId))
		{
			return false;
		}
		StudentCrawlComponent studentCrawlComponent = mCrawlComponent;
		if (studentCrawlComponent != null && studentCrawlComponent.IsCrawling)
		{
			mExpressionAfterCrawl = expressionId;
			mCrawlComponent.SetCrawling(crawling: false);
			return true;
		}
		mNextRequestId = NextExpressionSequence(mNextRequestId);
		mPendingRequestId = mNextRequestId;
		mRequestedExpressionId = expressionId;
		if (NetworkServer.active)
		{
			bool result = HandleExpressionRequest(CreatePlayRequest(expressionId, mNextRequestId));
			mPendingRequestId = 0u;
			return result;
		}
		uint num = (mPredictedPlaybackId = mNextRequestId);
		mPredictedInterruptEpoch = mInterruptEpoch;
		mPreparedPlaybackId = num;
		mLocalExpressionTriggerIssued = false;
		mHasQueuedExpression = true;
		mQueuedExpressionId = expressionId;
		mQueuedRequestId = num;
		PrepareItemUseForExpression();
		if (mPredictedPlaybackId != num || !TryPlayLocalExpression(expressionId))
		{
			mPredictedPlaybackId = 0u;
			mPendingRequestId = 0u;
			mHasQueuedExpression = false;
			return false;
		}
		TrySendQueuedExpression();
		return true;
	}

	private ExpressionRequest_C2S CreatePlayRequest(int expressionId, uint requestId)
	{
		return new ExpressionRequest_C2S
		{
			Command = EExpressionCommand.Play,
			RequestId = requestId,
			InterruptEpoch = mInterruptEpoch,
			ExpressionId = expressionId
		};
	}

	public bool HandleExpressionRequest(ExpressionRequest_C2S request)
	{
		if (!NetworkServer.active || !base.IsActive || base.owner == null || !base.owner.isActived || !base.owner.IsStudent || request.Command == EExpressionCommand.Query)
		{
			return false;
		}
		if ((request.Command != EExpressionCommand.Play && request.Command != EExpressionCommand.Stop) || !IsNewerExpressionSequence(request.RequestId, mLastServerRequestId))
		{
			return false;
		}
		mLastServerRequestId = request.RequestId;
		if (request.Command == EExpressionCommand.Stop)
		{
			if (mNetworkPlaybackId != 0 && IsNewerExpressionSequence(mNetworkPlaybackId, request.CancelThroughRequestId))
			{
				return false;
			}
			EndAuthoritativeExpression(invalidateRequests: true, request.RequestId);
			return true;
		}
		Expression expression = Tables.TbExpression?.GetOrDefault(request.ExpressionId);
		if (request.InterruptEpoch != mInterruptEpoch || !CanPlayExpression(expression) || string.IsNullOrEmpty(expression.AnimParam))
		{
			return false;
		}
		StudentCrawlComponent studentCrawlComponent = mCrawlComponent;
		if (studentCrawlComponent != null && studentCrawlComponent.IsCrawling)
		{
			mCrawlComponent.SetCrawling(crawling: false);
		}
		PrepareItemUseForExpression();
		if (request.InterruptEpoch != mInterruptEpoch || !CanPlayExpression(expression))
		{
			return false;
		}
		mNetworkExpressionId = request.ExpressionId;
		mNetworkPlaybackId = request.RequestId;
		mPreparedPlaybackId = request.RequestId;
		mSuppressedPlaybackId = 0u;
		mExpressionRevision = NextExpressionSequence(mExpressionRevision);
		StopLocalExpression();
		if (base.owner.isLocalPlayer)
		{
			mLocalExpressionTriggerIssued = false;
			mDeferredHostReplyRequestId = request.RequestId;
		}
		TryApplyExpressionVisual();
		if (!base.owner.isLocalPlayer)
		{
			BroadcastExpressionState(request.RequestId);
		}
		return true;
	}

	public ExpressionState_S2C CreateExpressionState(uint replyRequestId = 0u, bool accepted = true)
	{
		return new ExpressionState_S2C
		{
			UnitUID = base.owner.UID,
			Revision = mExpressionRevision,
			InterruptEpoch = mInterruptEpoch,
			ExpressionId = mNetworkExpressionId,
			PlaybackId = mNetworkPlaybackId,
			LastRequestId = mLastServerRequestId,
			ReplyRequestId = replyRequestId,
			Accepted = accepted
		};
	}

	public void ApplyExpressionState(ExpressionState_S2C state)
	{
		if (NetworkServer.active || !base.IsActive || base.owner == null || state.UnitUID != base.owner.UID)
		{
			return;
		}
		bool flag = !mHasExpressionState;
		uint num = mInterruptEpoch;
		bool flag2 = false;
		if (base.owner.isLocalPlayer)
		{
			if (IsNewerExpressionSequence(state.LastRequestId, mNextRequestId))
			{
				mNextRequestId = state.LastRequestId;
			}
			if (mPendingRequestId != 0 && state.ReplyRequestId == mPendingRequestId)
			{
				mPendingRequestId = 0u;
			}
			if (mPendingStopRequestId != 0 && state.ReplyRequestId == mPendingStopRequestId)
			{
				flag2 = true;
				mPendingStopRequestId = 0u;
			}
		}
		bool num2 = mPredictedPlaybackId != 0 && state.ReplyRequestId == mPredictedPlaybackId;
		bool flag3 = !mHasExpressionState || IsNewerExpressionSequence(state.Revision, mExpressionRevision);
		bool flag4 = state.PlaybackId != mNetworkPlaybackId;
		if (flag3)
		{
			mHasExpressionState = true;
			mExpressionRevision = state.Revision;
			mInterruptEpoch = state.InterruptEpoch;
			mNetworkExpressionId = state.ExpressionId;
			mNetworkPlaybackId = state.PlaybackId;
		}
		if (num2)
		{
			bool num3 = state.Accepted && state.PlaybackId == mPredictedPlaybackId && state.Revision == mExpressionRevision && state.InterruptEpoch == mInterruptEpoch;
			mPredictedPlaybackId = 0u;
			if (num3)
			{
				mSuppressedPlaybackId = ((!IsPlaying) ? mNetworkPlaybackId : 0u);
				return;
			}
			StopLocalExpression();
			mSuppressedPlaybackId = mNetworkPlaybackId;
		}
		else
		{
			if (!flag3)
			{
				return;
			}
			if (mPredictedPlaybackId != 0)
			{
				if (mHasQueuedExpression && mQueuedRequestId == mPredictedPlaybackId && (flag | flag2))
				{
					mPredictedInterruptEpoch = mInterruptEpoch;
				}
				bool flag5 = state.LastRequestId == mPredictedPlaybackId || IsNewerExpressionSequence(state.LastRequestId, mPredictedPlaybackId);
				if (mPredictedInterruptEpoch != mInterruptEpoch || (flag5 && state.PlaybackId != mPredictedPlaybackId))
				{
					mCanceledThroughRequestId = mNextRequestId;
					mPredictedPlaybackId = 0u;
					mPendingRequestId = 0u;
					mHasQueuedExpression = false;
					StopLocalExpression();
					mSuppressedPlaybackId = mNetworkPlaybackId;
				}
			}
			else if (mNetworkPlaybackId == 0 && IsPlaying && mInterruptEpoch == num)
			{
				RequestLocalExpressionExit();
			}
			else
			{
				if (flag4)
				{
					StopLocalExpression();
					mSuppressedPlaybackId = 0u;
				}
				if (mNetworkPlaybackId == 0)
				{
					StopLocalExpression();
				}
				else if (base.owner.isLocalPlayer && mCanceledThroughRequestId != 0 && !IsNewerExpressionSequence(mNetworkPlaybackId, mCanceledThroughRequestId))
				{
					mSuppressedPlaybackId = mNetworkPlaybackId;
					StopLocalExpression();
				}
				else if (base.owner.isLocalPlayer && !CanPlayExpression(mNetworkExpressionId))
				{
					InterruptExpressionNetwork();
				}
				else
				{
					TryApplyExpressionVisual();
				}
			}
		}
	}

	private void InterruptExpressionNetwork()
	{
		mExpressionAfterCrawl = 0;
		bool flag = mPendingRequestId != 0;
		mPendingRequestId = 0u;
		mHasQueuedExpression = false;
		mPredictedPlaybackId = 0u;
		mLocalExpressionTriggerIssued = false;
		mCanceledThroughRequestId = mNextRequestId;
		StopLocalExpression();
		mSuppressedPlaybackId = mNetworkPlaybackId;
		if (NetworkServer.active)
		{
			if (base.IsActive && base.owner != null && base.owner.isActived)
			{
				EndAuthoritativeExpression(invalidateRequests: true);
			}
		}
		else if (base.owner != null && base.owner.isLocalPlayer && mHasExpressionState && IsNetworkReady() && mPendingStopRequestId == 0)
		{
			uint num = mNextRequestId;
			if (num != 0 && (flag || mNetworkPlaybackId != 0))
			{
				mCanceledThroughRequestId = num;
				mNextRequestId = NextExpressionSequence(mNextRequestId);
				mPendingStopRequestId = mNextRequestId;
				MonoSingletonT<RoomManager>.Instance.SendToServer(new ExpressionRequest_C2S
				{
					Command = EExpressionCommand.Stop,
					RequestId = mNextRequestId,
					InterruptEpoch = mInterruptEpoch,
					CancelThroughRequestId = num
				});
			}
		}
	}

	private void FinishExpressionNetwork()
	{
		mSuppressedPlaybackId = ((mPredictedPlaybackId != 0) ? mPredictedPlaybackId : mNetworkPlaybackId);
		StopLocalExpression();
		if (NetworkServer.active && mNetworkPlaybackId != 0)
		{
			EndAuthoritativeExpression(invalidateRequests: false);
		}
	}

	private void StopUnavailableExpression()
	{
		if (NetworkServer.active)
		{
			FinishExpressionNetwork();
		}
		else
		{
			InterruptExpressionNetwork();
		}
	}

	private void EndAuthoritativeExpression(bool invalidateRequests, uint replyRequestId = 0u)
	{
		if (invalidateRequests)
		{
			mInterruptEpoch = NextExpressionSequence(mInterruptEpoch);
		}
		mNetworkExpressionId = 0;
		mNetworkPlaybackId = 0u;
		mSuppressedPlaybackId = 0u;
		mPendingRequestId = 0u;
		mDeferredHostReplyRequestId = 0u;
		mExpressionRevision = NextExpressionSequence(mExpressionRevision);
		StopLocalExpression();
		BroadcastExpressionState(replyRequestId);
	}

	private void BroadcastExpressionState(uint replyRequestId)
	{
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(CreateExpressionState(replyRequestId));
	}

	private void PrepareItemUseForExpression()
	{
		mPreparingItemUse = true;
		try
		{
			if (base.owner.isLocalPlayer)
			{
				mHandItemUseComponent?.InterruptForExpression();
				mMouthItemUseComponent?.InterruptForExpression();
			}
			else if (NetworkServer.active)
			{
				MouthItemUseComponent mouthItemUseComponent = mMouthItemUseComponent;
				if (mouthItemUseComponent != null && mouthItemUseComponent.BalloonAvailable)
				{
					mMouthItemUseComponent.InterruptForExpression();
				}
			}
		}
		finally
		{
			mPreparingItemUse = false;
		}
	}

	private void TryApplyExpressionVisual()
	{
		if (mPredictedPlaybackId != 0 || mNetworkPlaybackId == 0 || mSuppressedPlaybackId == mNetworkPlaybackId || IsPlaying)
		{
			return;
		}
		StudentCrawlComponent studentCrawlComponent = mCrawlComponent;
		if ((studentCrawlComponent == null || !studentCrawlComponent.IsCrawling) && CanPlayExpression(mNetworkExpressionId))
		{
			uint num = mNetworkPlaybackId;
			if (base.owner.isLocalPlayer && !NetworkServer.active && mPreparedPlaybackId != num)
			{
				mPreparedPlaybackId = num;
				PrepareItemUseForExpression();
			}
			if (mNetworkPlaybackId == num && mSuppressedPlaybackId != num && CanPlayExpression(mNetworkExpressionId))
			{
				TryPlayLocalExpression(mNetworkExpressionId);
			}
		}
	}

	private void UpdateExpressionNetwork()
	{
		if (base.owner.isLocalPlayer && !mHasExpressionState && IsNetworkReady() && (!mExpressionQuerySent || Time.unscaledTime >= mNextExpressionQueryTime))
		{
			mExpressionQuerySent = true;
			mNextExpressionQueryTime = Time.unscaledTime + 1f;
			MonoSingletonT<RoomManager>.Instance.SendToServer(new ExpressionRequest_C2S
			{
				Command = EExpressionCommand.Query
			});
		}
		TrySendQueuedExpression();
		TryApplyExpressionVisual();
	}

	private void OnExpressionTriggerIssued()
	{
		mLocalExpressionTriggerIssued = true;
		if (NetworkServer.active && base.owner.isLocalPlayer && mDeferredHostReplyRequestId != 0 && mDeferredHostReplyRequestId == mNetworkPlaybackId)
		{
			uint replyRequestId = mDeferredHostReplyRequestId;
			mDeferredHostReplyRequestId = 0u;
			BroadcastExpressionState(replyRequestId);
		}
		TrySendQueuedExpression();
	}

	private void TrySendQueuedExpression()
	{
		if (!NetworkServer.active && mHasQueuedExpression && mHasExpressionState && mPendingStopRequestId == 0 && mLocalExpressionTriggerIssued && IsNetworkReady())
		{
			int expressionId = mQueuedExpressionId;
			uint num = mQueuedRequestId;
			if (mPredictedPlaybackId == num && CanPlayExpression(expressionId))
			{
				mHasQueuedExpression = false;
				mPredictedInterruptEpoch = mInterruptEpoch;
				MonoSingletonT<RoomManager>.Instance.SendToServer(CreatePlayRequest(expressionId, num));
			}
		}
	}

	private static bool IsNetworkReady()
	{
		if (!NetworkServer.active)
		{
			if (NetworkClient.isConnected)
			{
				return NetworkClient.ready;
			}
			return false;
		}
		return true;
	}

	private static uint NextExpressionSequence(uint sequence)
	{
		uint num = sequence + 1;
		if (num != 0)
		{
			return num;
		}
		return 1u;
	}

	private static bool IsNewerExpressionSequence(uint sequence, uint previous)
	{
		if (sequence != 0)
		{
			if (previous != 0)
			{
				return (int)(sequence - previous) > 0;
			}
			return true;
		}
		return false;
	}
}
