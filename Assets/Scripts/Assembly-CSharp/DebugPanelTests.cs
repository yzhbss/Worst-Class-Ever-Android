using System;
using System.Collections.Generic;
using System.Linq;
using Cysharp.Threading.Tasks;
using UnityEngine;
using cfg;

public static class DebugPanelTests
{
	private static float flashlightDistance = 3f;

	private static bool flashlightSweep = true;

	private static int balloonChargeStage = 1;

	private static int heldItemId = 6013;

	private static int customHeldItemId = 6001;

	private static bool spawningHeldItem;

	private static string heldItemFeedback = "";

	public static void DrawFlashlightEyeTest()
	{
		DebugPanelGUI.BeginVertical(DebugPanelStyles.helpBox);
		DebugPanelGUI.LabelField("手电照眼测试（仅本机）", DebugPanelStyles.boldLabel);
		flashlightDistance = Mathf.Clamp(DebugPanelGUI.FloatField("前方距离（米）", flashlightDistance), 1f, 10f);
		bool flag = DebugPanelGUI.ToggleLeft("左右摆动扫过眼睛", flashlightSweep);
		if (flag != flashlightSweep && FlashlightGlareProbe.Instance != null)
		{
			FlashlightGlareProbe.Instance.SweepEnabled = flag;
		}
		flashlightSweep = flag;
		FlashlightGlareFeature.EffectEnabled = DebugPanelGUI.ToggleLeft("启用镜头眩光", FlashlightGlareFeature.EffectEnabled);
		bool flag2 = FlashlightGlareProbe.TryGetCamera(out var _);
		using (new DebugPanelGUI.DisabledScope(!flag2))
		{
			if (GUILayout.Button(new GUIContent((FlashlightGlareProbe.Instance != null) ? "重新生成测试手电" : "前方生成测试手电并扫眼", "仅在本机相机前生成，不创建网络 Unit。25 秒后自动清理。"), GUILayout.Height(28f)))
			{
				FlashlightGlareProbe.Spawn(flashlightDistance, flashlightSweep);
			}
		}
		using (new DebugPanelGUI.DisabledScope(FlashlightGlareProbe.Instance == null))
		{
			using (new DebugPanelGUI.HorizontalScope())
			{
				if (GUILayout.Button("固定直射眼睛"))
				{
					flashlightSweep = false;
					FlashlightGlareProbe.Instance.AimDirectly();
				}
				if (GUILayout.Button("停止并清理"))
				{
					FlashlightGlareProbe.Stop();
				}
			}
		}
		if (!flag2)
		{
			DebugPanelGUI.LabelField("进入对局，有本机角色和游戏相机后可生成。", DebugPanelStyles.wordWrappedMiniLabel);
		}
		FlashlightGlareProbe instance = FlashlightGlareProbe.Instance;
		if (instance != null)
		{
			DebugPanelGUI.LabelField($"测试手电剩余：{instance.RemainingSeconds:0.0} 秒", DebugPanelStyles.miniLabel);
		}
		DebugPanelGUI.LabelField($"有效眩光源：{FlashlightGlareFeature.LastSourceCount}  强度：{FlashlightGlareFeature.LastExposure:0.00}", DebugPanelStyles.miniLabel);
		DebugPanelGUI.EndVertical();
		DebugPanelGUI.Space(6f);
	}

	public static void DrawBalloonScreenTest(Action closeForPreview)
	{
		Unit unit = ((Application.isPlaying && MonoSingletonT<UnitManager>.IsSingletonActive()) ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		InkScreenComponent inkScreenComponent = ((unit != null && unit.isActived && !unit.IsDead) ? unit.GetComponent<InkScreenComponent>() : null);
		DebugPanelGUI.BeginVertical(DebugPanelStyles.helpBox);
		DebugPanelGUI.LabelField("气球糊屏测试（仅本机）", DebugPanelStyles.boldLabel);
		if (inkScreenComponent != null)
		{
			BalloonSettings balloon = ConfigManager.PlayerSetting.balloon;
			int maxChargeStage = balloon.MaxChargeStage;
			using (new DebugPanelGUI.DisabledScope(maxChargeStage < 1))
			{
				balloonChargeStage = DebugPanelGUI.IntSlider("蓄力档位", balloonChargeStage, 1, Mathf.Max(1, maxChargeStage));
				float hitEffectDuration = balloon.GetHitEffectDuration(balloonChargeStage);
				using (new DebugPanelGUI.DisabledScope(hitEffectDuration <= 0f || !BalloonComponent.CanShowHitEffects))
				{
					if (GUILayout.Button($"糊住自己（{hitEffectDuration:0.##} 秒）", GUILayout.Height(27f)))
					{
						inkScreenComponent.ApplyBalloonHit(hitEffectDuration);
						closeForPreview?.Invoke();
					}
				}
			}
		}
		else
		{
			DebugPanelGUI.LabelField("进入对局后用本机角色预览。", DebugPanelStyles.miniLabel);
		}
		DebugPanelGUI.EndVertical();
		DebugPanelGUI.Space(6f);
	}

	public static void DrawHeldItemTest()
	{
		Unit unit = ((Application.isPlaying && MonoSingletonT<UnitManager>.IsSingletonActive()) ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		bool flag = unit != null && unit.isActived && !unit.IsDead && unit.transform != null && unit.GetComponent<StudentItemUseComponent>() != null && NetRuntime.IsConnected;
		DebugPanelGUI.Space(6f);
		DebugPanelGUI.BeginVertical(DebugPanelStyles.helpBox);
		DebugPanelGUI.LabelField("手持道具", DebugPanelStyles.boldLabel);
		List<cfg.Unit> specialItemConfigs = GetSpecialItemConfigs(handOnly: true);
		if (specialItemConfigs.Count == 0)
		{
			DebugPanelGUI.LabelField("暂无可选特殊道具，可以在下面输入配置 ID。", DebugPanelStyles.miniLabel);
		}
		else
		{
			int b = specialItemConfigs.FindIndex((cfg.Unit config) => config.Id == heldItemId);
			b = DebugPanelGUI.Popup("道具种类", Mathf.Max(0, b), specialItemConfigs.Select((cfg.Unit config) => $"{config.Name} · {config.Id}").ToArray());
			heldItemId = specialItemConfigs[b].Id;
			using (new DebugPanelGUI.DisabledScope(!flag || spawningHeldItem))
			{
				if (GUILayout.Button(new GUIContent(spawningHeldItem ? "生成中…" : "生成并拿起", "生成所选特殊道具并直接拿起。仅本机学生可用。"), GUILayout.Height(27f)))
				{
					SpawnHeldItemAsync(unit, heldItemId).Forget();
				}
			}
		}
		DebugPanelGUI.Space(4f);
		customHeldItemId = DebugPanelGUI.IntField("自定义配置 ID", customHeldItemId);
		cfg.Unit unit2 = Tables.TbUnit?.GetOrDefault(customHeldItemId);
		if (unit2 != null)
		{
			DebugPanelGUI.LabelField("道具：" + unit2.Name, DebugPanelStyles.miniLabel);
		}
		using (new DebugPanelGUI.DisabledScope(!flag || spawningHeldItem || customHeldItemId <= 0))
		{
			if (GUILayout.Button(new GUIContent(spawningHeldItem ? "生成中…" : "按 ID 生成并拿起", "输入 Item / Unit 表的配置 ID，不受上方道具列表限制。仅支持有拿取逻辑的道具。"), GUILayout.Height(27f)))
			{
				SpawnHeldItemAsync(unit, customHeldItemId).Forget();
			}
		}
		if (!flag)
		{
			DebugPanelGUI.LabelField("仅本机学生可用。", DebugPanelStyles.miniLabel);
		}
		if (!string.IsNullOrEmpty(heldItemFeedback))
		{
			DebugPanelGUI.LabelField(heldItemFeedback, DebugPanelStyles.wordWrappedMiniLabel);
		}
		DebugPanelGUI.EndVertical();
	}

	public static List<cfg.Unit> GetSpecialItemConfigs(bool handOnly)
	{
		if (Tables.TbUnit == null || Tables.TbItem == null)
		{
			return new List<cfg.Unit>();
		}
		return (from config in Tables.TbUnit.DataList.Where((cfg.Unit config) =>
			{
				if (config.Type != 6 || string.IsNullOrEmpty(config.ModelPath))
				{
					return false;
				}
				Item orDefault = Tables.TbItem.GetOrDefault(config.Id);
				if (orDefault == null)
				{
					return false;
				}
				bool num = config.SubType == 620;
				bool flag = config.SubType == 613 && orDefault.MountPos == 15;
				if ((!num && (orDefault.Effect.Count == 0 || (!orDefault.UseType1 && !orDefault.UseType2))) || (handOnly && orDefault.MountPos != 1 && !flag))
				{
					return false;
				}
				switch ((EUnitSubType)config.SubType)
				{
				case EUnitSubType.Food:
					if (config.Id != 6013 && config.Id != 6020)
					{
						return config.Id == 6101;
					}
					return true;
				case EUnitSubType.BubbleGum:
				case EUnitSubType.Phone:
				case EUnitSubType.Smoke:
				case EUnitSubType.Flashbang:
				case EUnitSubType.Ink:
				case EUnitSubType.Taser:
				case EUnitSubType.InvisibilityPotion:
				case EUnitSubType.ShrinkPotion:
				case EUnitSubType.FakeClassBell:
				case EUnitSubType.Drone:
				case EUnitSubType.Pliers:
					return true;
				default:
					return false;
				}
			})
			orderby config.Id
			select config).ToList();
	}

	private static async UniTaskVoid SpawnHeldItemAsync(Unit player, int id)
	{
		if (spawningHeldItem)
		{
			return;
		}
		Item item = Tables.TbItem?.GetOrDefault(id);
		cfg.Unit unit = Tables.TbUnit?.GetOrDefault(id);
		if (item == null || unit == null || string.IsNullOrEmpty(unit.ModelPath))
		{
			heldItemFeedback = $"道具 {id} 的 Item、Unit 或模型配置不完整。";
			return;
		}
		bool isMouthTaser = unit.SubType == 613 && item.MountPos == 15;
		if (item.MountPos != 1 && !isMouthTaser)
		{
			heldItemFeedback = $"道具 {id} 不是手持道具。";
			return;
		}
		spawningHeldItem = true;
		ulong playerUID = player.UID;
		Unit item2 = null;
		ulong itemUID = 0uL;
		bool held = false;
		try
		{
			item2 = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitDirectly(id, player.Position + Vector3.up);
			itemUID = item2.UID;
			await item2.GetComponent<ModelComponent>().LoadModel(fromPool: true);
			if (!Application.isPlaying || !NetRuntime.IsConnected || !MonoSingletonT<UnitManager>.IsSingletonActive() || player.UID != playerUID || !player.isActived || player.IsDead || MonoSingletonT<UnitManager>.Instance.localPlayer != player || item2.UID != itemUID || !item2.isActived || item2.transform == null)
			{
				heldItemFeedback = "生成中断，玩家或道具已失效。";
				return;
			}
			if (isMouthTaser)
			{
				held = player.GetComponent<MouthItemUseComponent>()?.TryEquipMouthItem(item2) ?? false;
			}
			else
			{
				StudentItemUseComponent component = player.GetComponent<StudentItemUseComponent>();
				if (component == null || item2.GetComponent<IStudentItemComponent>() == null)
				{
					heldItemFeedback = $"道具 {id} 没有可用的手持逻辑。";
					return;
				}
				component.StopUseItem();
				component.HoldItem(item2);
				held = component.currentHoldUnit == item2;
				if (held)
				{
					StudentItemComponent component2 = item2.GetComponent<StudentItemComponent>();
					if (component2 != null)
					{
						component2.holder = player;
					}
					item2.GetComponent<IStudentItemComponent>().OnItemBeHeld(player);
				}
			}
			if (!held)
			{
				heldItemFeedback = $"当前状态无法拿起道具 {id}。";
			}
			else
			{
				heldItemFeedback = $"已生成并拿起道具 {id}，UID={itemUID}。";
			}
		}
		catch (Exception ex)
		{
			heldItemFeedback = "生成道具失败：" + ex.Message;
			Debug.LogException(ex);
		}
		finally
		{
			if (!held && Application.isPlaying && NetRuntime.IsConnected && item2 != null && item2.UID == itemUID && item2.isActived)
			{
				item2.SyncBack();
			}
			spawningHeldItem = false;
		}
	}

	public static void DrawStunTests()
	{
		Unit unit = ((Application.isPlaying && MonoSingletonT<UnitManager>.IsSingletonActive()) ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		bool flag = unit != null && unit.isActived && !unit.IsDead;
		bool num = flag && unit.IsTeacher && (ConfigManager.PlayerSetting.balloon.testAllowFreeUse || (MonoSingletonT<ClassroomManager>.IsSingletonActive() && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing));
		DebugPanelGUI.Space(6f);
		DebugPanelGUI.BeginVertical(DebugPanelStyles.helpBox);
		DebugPanelGUI.LabelField("角色状态", DebugPanelStyles.boldLabel);
		using (new DebugPanelGUI.DisabledScope(!num && (!flag || !unit.IsStudent)))
		{
			if (GUILayout.Button(new GUIContent("击晕自己", "按本机角色触发眩晕。老师需在上课期间，或开启气球自由使用测试。"), GUILayout.Height(27f)))
			{
				if (unit.IsTeacher)
				{
					unit.GetComponent<TeacherStunComponent>()?.GetStun();
				}
				else
				{
					unit.GetComponent<StudentStunComponent>()?.GetStun(EStunType.Banana);
				}
				DebugUtil.LogI("[DebugPanel] 已触发本机眩晕。");
			}
		}
		DebugPanelGUI.EndVertical();
	}
}
