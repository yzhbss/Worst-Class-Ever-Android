using System.Collections.Generic;
using Rewired;
using UnityEngine;
using cfg;

public class GuideKeyItemPanel : UIPanel
{
	public class GuideKeyData
	{
		public string ActionKey;

		public bool IsLongPress;

		public string ActionName;

		public string ActionTarget;
	}

	[SerializeField]
	private CircleUIList mCircleUIList;

	[SerializeField]
	private GameObject mRoot;

	private readonly List<GuideKeyData> mGuideKeyData = new List<GuideKeyData>();

	private bool initialized;

	private bool teacherCatchingStudent;

	private bool wasPilotingDrone;

	private bool? lastPrankPage;

	private bool wasInShowtime;

	private bool wasSitting;

	private bool wasOnBed;

	private bool wasExercising;

	private bool wasDoingRadioExercise;

	private bool wasViewingExam;

	private bool wasSwordAvailable;

	private bool hadBackpackAction;

	private bool backpackActionAvailable;

	private bool hadBackpackDrop;

	private bool wasPliersReady;

	private bool showedPliersGrabHint;

	private BedPhase lastBedPhase;

	private void Init()
	{
		if (!initialized)
		{
			initialized = true;
			mCircleUIList.Initialize();
			mCircleUIList.OnBindItem = OnBindItem;
			mCircleUIList.OnItemUpdate = OnItemUpdate;
			MsgCenter.Register(151, RefreshPlayerIdentify);
			MsgCenter.Register<ulong, int>(330, OnHoldItem);
			MsgCenter.Register(331, RefreshPlayerIdentify);
			MsgCenter.Register(332, RefreshPlayerIdentify);
			MsgCenter.Register(60, RefreshPlayerIdentify);
			MsgCenter.Register(161, RefreshPlayerIdentify);
			MsgCenter.Register<EClassroomState>(301, OnClassroomStateChanged);
			MsgCenter.Register<bool>(304, OnTeacherCatchStudent);
			MsgCenter.Register(2016, RefreshPlayerIdentify);
			MsgCenter.Register(2018, RefreshPlayerIdentify);
			MsgCenter.Register(2019, RefreshPlayerIdentify);
		}
	}

	private void UnInit()
	{
		if (initialized)
		{
			initialized = false;
			MsgCenter.UnRegister(151, this);
			MsgCenter.UnRegister(330, this);
			MsgCenter.UnRegister(331, this);
			MsgCenter.UnRegister(332, this);
			MsgCenter.UnRegister(60, this);
			MsgCenter.UnRegister(161, this);
			MsgCenter.UnRegister(301, this);
			MsgCenter.UnRegister(304, this);
			MsgCenter.UnRegister(2016, this);
			MsgCenter.UnRegister(2018, this);
			MsgCenter.UnRegister(2019, this);
			mCircleUIList.UnInitialize();
		}
	}

	private object OnBindItem(GameObject itemObject)
	{
		return itemObject.GetComponent<GuideKeyItem>();
	}

	private void OnItemUpdate(CircleUIListItem item)
	{
		if (item.Index >= 0 && item.Index < mGuideKeyData.Count)
		{
			(item.gameObjectBindScript as GuideKeyItem)?.SetData(mGuideKeyData[item.Index]);
		}
	}

	private void OnHoldItem(ulong unitUID, int itemID)
	{
		RefreshPlayerIdentify();
	}

	private void OnClassroomStateChanged(EClassroomState state)
	{
		RefreshPlayerIdentify();
	}

	private void OnTeacherCatchStudent(bool isCatching)
	{
		teacherCatchingStudent = isCatching;
		RefreshPlayerIdentify();
	}

	public void RefreshPlayerIdentify()
	{
		if (!initialized)
		{
			return;
		}
		mGuideKeyData.Clear();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		IPlayerInputContext playerInputContext = MonoSingletonT<InputManager>.Instance.PlayerInputContext;
		bool flag = InputManager.currentControllerType == ControllerType.Joystick;
		string action = (flag ? "Crawl" : "Jump");
		wasPilotingDrone = playerInputContext is DronePilotView;
		lastPrankPage = (playerInputContext as DoodleBoardComponent)?.State.prankPage;
		wasInShowtime = playerInputContext is StudentRadioExerciseComponent;
		wasDoingRadioExercise = localPlayer != null && localPlayer.GetComponent<StudentRadioExerciseComponent>()?.IsParticipating == true;
		(wasPliersReady, showedPliersGrabHint) = GetPliersHintState(localPlayer);
		StudentItemUseComponent component3;
		ExamAnswerItemComponent examAnswerItemComponent;
		int num;
		int num2;
		if (wasInShowtime)
		{
			AddHint("ThrowItem", longPress: false, "Drone_Exit");
		}
		else if (wasPilotingDrone)
		{
			AddHint(flag ? "Crawl" : "ThrowItem", longPress: false, "Drone_Exit");
			AddHint(flag ? "UseItem2" : "Crawl", longPress: false, "Drone_Descend");
			AddHint(flag ? "UseItem" : "Jump", longPress: false, "Drone_Ascend");
			AddHint("Interect1", longPress: true, "Drone_Rescue");
		}
		else
		{
			bool? flag2 = lastPrankPage;
			if (flag2.HasValue)
			{
				bool valueOrDefault = flag2 == true;
				AddHint(action, longPress: false, "UI_GuideKey_CrawlStandUp");
				AddHint("UseItem2", longPress: false, valueOrDefault ? "UI_Setting_p_Back" : "ArtBoard_PrankDrawing");
				AddHint("UseItem", longPress: true, "ArtBoard_Draw");
				if (flag)
				{
					AddHint("RotateCameraX", longPress: false, "Action_Name_Move");
				}
			}
			else if (localPlayer != null)
			{
				if (wasDoingRadioExercise & flag)
				{
					AddHint("RadioExerciseUp", longPress: false, "Unit_RadioExercise_Wheel_Title");
				}
				wasSitting = localPlayer.IsSitting;
				wasOnBed = localPlayer.IsOnBed;
				wasExercising = localPlayer.GetComponent<StudentSportsComponent>()?.Equipment != null;
				wasViewingExam = ExamPaperView.IsViewingPaper;
				wasSwordAvailable = localPlayer.GetComponent<TeacherMeleeComponent>()?.CanAttack ?? false;
				lastBedPhase = localPlayer.GetComponent<StudentBedComponent>()?.Phase ?? BedPhase.None;
				if (!wasViewingExam && localPlayer.GetComponent<TeacherSprintComponent>() != null && ConfigManager.PlayerSetting.sprint.enabled)
				{
					AddHint("Sprint", longPress: true, "UI_GuideKey_TeacherSprint");
				}
				if (localPlayer.IsStudent && wasOnBed)
				{
					AddHint(flag ? "Jump" : "Crawl", longPress: false, (lastBedPhase == BedPhase.FullyLying) ? "UI_GuideKey_BedLean" : "UI_GuideKey_BedLieDown");
					AddHint(action, longPress: false, "UI_GuideKey_BedLeave");
				}
				else if (localPlayer.IsStudent && wasExercising)
				{
					AddHint(action, longPress: false, "UI_GuideKey_SportsLeave");
				}
				else if (localPlayer.IsStudent && localPlayer.IsSitting && (!flag || !wasViewingExam))
				{
					AddHint(action, longPress: false, "UI_GuideKey_CrawlStandUp");
				}
				StudentCrawlComponent component = localPlayer.GetComponent<StudentCrawlComponent>();
				if (localPlayer.IsStudent && !wasOnBed && component != null && component.CanEnterCrawl())
				{
					bool isCrawling = component.IsCrawling;
					AddHint(eCmdType.Crawl.ToString(), longPress: false, isCrawling ? "UI_GuideKey_CrawlStandUp" : "UI_GuideKey_CrawlLieDown");
				}
				MouthItemUseComponent component2 = localPlayer.GetComponent<MouthItemUseComponent>();
				component3 = localPlayer.GetComponent<StudentItemUseComponent>();
				examAnswerItemComponent = component3?.currentHoldUnit?.GetComponent<ExamAnswerItemComponent>();
				if (wasViewingExam)
				{
					AddHint(eCmdType.UseItem.ToString(), longPress: true, "UI_GuideKey_ExamWrite");
					AddHint(flag ? "Crawl" : "ThrowItem", longPress: false, "UI_GuideKey_ExamLeave");
				}
				else
				{
					if (examAnswerItemComponent != null && component2?.currentMouthItem == null && (component2 == null || !component2.BalloonAvailable))
					{
						if (ExamAnswerItemComponent.PaperBallEnabled)
						{
							num = ((!examAnswerItemComponent.IsBook) ? 1 : 0);
							if (num != 0)
							{
								num2 = ((localPlayer.IsTeacher || examAnswerItemComponent.IsFolded) ? 1 : 0);
								goto IL_0476;
							}
						}
						else
						{
							num = 0;
						}
						num2 = 0;
						goto IL_0476;
					}
					if (localPlayer.IsTeacher)
					{
						if (wasSwordAvailable)
						{
							AddHint("UseItem2", longPress: false, "UI_GuideKey_TeacherVerticalSlash");
							AddHint("UseItem", longPress: false, "UI_GuideKey_TeacherHorizontalSlash");
						}
						else
						{
							AddHint("UseItem2", longPress: false, "UI_GuideKey_TeacherEraser");
							AddHint("UseItem", longPress: false, "Unit_Name_RFB");
						}
						if (MonoSingletonT<ClassroomManager>.Instance.GetTeacherHandheldID(localPlayer) != 0)
						{
							foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
							{
								FlaslightComponent component4 = value.GetComponent<FlaslightComponent>();
								if (component4 != null && component4.IsHeldBy(localPlayer) && component4.CanToggleIn(MonoSingletonT<ClassroomManager>.Instance.curState))
								{
									AddHint("ToggleFlashlight", longPress: false, component4.IsDetector ? "UI_GuideKey_TeacherDetector" : "UI_GuideKey_TeacherFlashlight");
									break;
								}
							}
						}
						if (teacherCatchingStudent)
						{
							AddHint("ThrowItem", longPress: false, "Unit_Name_FX");
						}
					}
					else if ((component2 != null && component2.BalloonAvailable) || (component2 != null && component2.currentMouthItem?.UnitSubType == EUnitSubType.BubbleGum))
					{
						AddHint("UseItem", longPress: true, "Unit_Name_CHUIQI");
						if (!component2.BalloonAvailable && component3?.currentHoldUnit != null && !localPlayer.BedBlocksItems)
						{
							int num3;
							if (component3.currentHoldUnit.GetComponent<PlungerComponent>() == null)
							{
								if (localPlayer.IsSitting || localPlayer.IsHalfLying)
								{
									ToiletFoodComponent component5 = component3.currentHoldUnit.GetComponent<ToiletFoodComponent>();
									num3 = ((component5 == null || !component5.IsLeftovers) ? 1 : 0);
								}
								else
								{
									num3 = 0;
								}
							}
							else
							{
								num3 = 1;
							}
							bool flag3 = (byte)num3 != 0;
							AddHint(eCmdType.ThrowItem.ToString(), longPress: false, flag3 ? "item_OperationCmds0" : "Unit_Name_FX");
						}
					}
					else if (component2?.currentMouthItem != null)
					{
						AddItemHints(component2.mouthItemConfig, mouthItem: true);
					}
					else
					{
						ThrowablePeelFoodComponent throwablePeelFoodComponent = component3?.currentHoldUnit?.GetComponent<ThrowablePeelFoodComponent>();
						if (throwablePeelFoodComponent != null)
						{
							AddHint("UseItem", !throwablePeelFoodComponent.IsPeel, throwablePeelFoodComponent.UseHint);
							AddHint("ThrowItem", longPress: false, (localPlayer.IsSitting || localPlayer.IsHalfLying) ? "Unit_Name_FHCT" : "Unit_Name_FX");
						}
						else if (component3?.currentHoldUnit?.GetComponent<HotPotPlateComponent>() != null)
						{
							AddHint("UseItem", longPress: false, "UI_GuideKey_HotPotThrow");
							AddHint("ThrowItem", longPress: false, (localPlayer.IsSitting || localPlayer.IsHalfLying) ? "Unit_Name_FHCT" : "Unit_Name_FX");
						}
						else if (component3 != null && component3.currentHoldUnit?.GetComponent<ToiletFoodComponent>()?.IsLeftovers == true)
						{
							AddHint("ThrowItem", longPress: false, "Unit_Name_FX");
						}
						else if (component3?.currentHoldUnit != null)
						{
							AddItemHints(component3.holdItemConfig, mouthItem: false);
						}
					}
				}
				goto IL_0899;
			}
		}
		goto IL_09ed;
		IL_09ed:
		mRoot.SafeSetActive(mGuideKeyData.Count > 0);
		mCircleUIList.SetElementAmount(mGuideKeyData.Count);
		return;
		IL_0899:
		if (!wasViewingExam && wasPliersReady)
		{
			mGuideKeyData.RemoveAll((GuideKeyData hint) => hint.ActionKey == "UseItem");
			if (showedPliersGrabHint)
			{
				AddHint("UseItem", longPress: false, "Unit_Interact_PliersGrab");
			}
		}
		backpackActionAvailable = false;
		hadBackpackAction = flag && !wasViewingExam && component3 != null && component3.GetGamepadBackpackActionTarget(out backpackActionAvailable) != null;
		if (hadBackpackAction)
		{
			mGuideKeyData.RemoveAll((GuideKeyData hint) => hint.ActionKey == "UseItem2");
			if (backpackActionAvailable)
			{
				AddHint("UseItem2", longPress: false, (component3.currentHoldUnit == null) ? "Backpack_TakeLast" : "Backpack_Store");
			}
		}
		hadBackpackDrop = !wasViewingExam && component3?.GetBackpackDropTarget() != null;
		if (hadBackpackDrop)
		{
			AddHint("ThrowItem", longPress: true, "Unit_Name_FX", "Backpack_Contents");
		}
		if (localPlayer.BedBlocksItems)
		{
			mGuideKeyData.RemoveAll((GuideKeyData hint) => hint.ActionKey == eCmdType.UseItem.ToString() || hint.ActionKey == eCmdType.UseItem2.ToString());
		}
		goto IL_09ed;
		IL_0476:
		bool flag4 = (byte)num2 != 0;
		bool flag5 = flag4 && localPlayer.IsTeacher && !examAnswerItemComponent.IsFolded;
		if (flag4 || localPlayer.IsStudent)
		{
			AddHint("UseItem", !flag4 | flag5, flag4 ? "Exam_ThrowPaperBall" : "Exam_MemorizeQuestion");
		}
		if (num != 0 && !localPlayer.IsTeacher)
		{
			AddHint("UseItem2", longPress: true, examAnswerItemComponent.IsFolded ? "Exam_UnfoldNote" : "Exam_FoldNote");
		}
		AddHint("ThrowItem", longPress: false, localPlayer.IsSitting ? "Unit_Name_FHCT" : "Unit_Name_FX");
		goto IL_0899;
	}

	protected override void OnUpdate(float dt)
	{
		base.OnUpdate(dt);
		IPlayerInputContext playerInputContext = MonoSingletonT<InputManager>.Instance.PlayerInputContext;
		if (playerInputContext is DronePilotView != wasPilotingDrone || (playerInputContext as DoodleBoardComponent)?.State.prankPage != lastPrankPage || playerInputContext is StudentRadioExerciseComponent != wasInShowtime)
		{
			RefreshPlayerIdentify();
		}
		else if (!wasPilotingDrone && !lastPrankPage.HasValue && !wasInShowtime)
		{
			Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
			bool available = false;
			StudentItemUseComponent studentItemUseComponent = localPlayer?.GetComponent<StudentItemUseComponent>();
			bool flag = InputManager.currentControllerType == ControllerType.Joystick && !ExamPaperView.IsViewingPaper && studentItemUseComponent?.GetGamepadBackpackActionTarget(out available) != null;
			bool flag2 = studentItemUseComponent?.GetBackpackDropTarget() != null;
			var (flag3, flag4) = GetPliersHintState(localPlayer);
			if ((localPlayer != null && localPlayer.GetComponent<StudentRadioExerciseComponent>()?.IsParticipating == true) != wasDoingRadioExercise || (localPlayer != null && (localPlayer.IsSitting != wasSitting || localPlayer.IsOnBed != wasOnBed || localPlayer.GetComponent<StudentSportsComponent>()?.Equipment != null != wasExercising || ExamPaperView.IsViewingPaper != wasViewingExam || (localPlayer.GetComponent<TeacherMeleeComponent>()?.CanAttack ?? false) != wasSwordAvailable || flag != hadBackpackAction || available != backpackActionAvailable || flag2 != hadBackpackDrop || flag3 != wasPliersReady || flag4 != showedPliersGrabHint || (localPlayer.GetComponent<StudentBedComponent>()?.Phase ?? BedPhase.None) != lastBedPhase)))
			{
				RefreshPlayerIdentify();
			}
		}
	}

	private static (bool ready, bool showHint) GetPliersHintState(Unit player)
	{
		if (player == null || player.GetComponent<BeCatchedComponent>()?.CanStartPliersGrab() != true)
		{
			return (ready: false, showHint: false);
		}
		Unit target = player.GetComponent<TargetComponent>()?.curSelectTarget;
		return (ready: true, showHint: player.IsSitting || !BeCatchedComponent.CanGrabNpcShield(player, target));
	}

	private void AddItemHints(Item item, bool mouthItem)
	{
		if (item?.OperationCmds == null)
		{
			return;
		}
		foreach (List<string> operationCmd in item.OperationCmds)
		{
			if (operationCmd == null || operationCmd.Count != 3)
			{
				continue;
			}
			string text = operationCmd[0];
			if (!mouthItem || !(text != "UseItem") || !(text != "UseItem2"))
			{
				bool flag = operationCmd[1] == "1";
				if (mouthItem)
				{
					flag |= ((text == "UseItem") ? (item.UseType1Duration > 0f) : (item.UseType2Duration > 0f));
				}
				AddHint(text, flag, operationCmd[2]);
			}
		}
	}

	private void AddHint(string action, bool longPress, string name, string target = null)
	{
		mGuideKeyData.Add(new GuideKeyData
		{
			ActionKey = action,
			IsLongPress = longPress,
			ActionName = name,
			ActionTarget = target
		});
	}

	protected override void OnActive()
	{
		base.OnActive();
		Init();
		Unit localPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		teacherCatchingStudent = localPlayer != null && localPlayer.GetComponent<FsmComponent>()?.CurState() == 202;
		RefreshPlayerIdentify();
	}

	protected override void OnPassive()
	{
		base.OnPassive();
		UnInit();
		teacherCatchingStudent = false;
	}
}
