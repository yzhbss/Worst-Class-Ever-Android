using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Cysharp.Threading.Tasks;
using FMOD;
using FMOD.Studio;
using FMODUnity;
using Mirror;
using UnityEngine;
using UnityEngine.SceneManagement;
using cfg;

public sealed class DebugPanelContent : IDisposable
{
	private readonly string panelSource;

	private static readonly string[] Tabs = new string[6] { "角色", "道具", "课堂", "NPC", "数据", "渲染" };

	private static readonly string[] EndReasons = new string[3] { "时间耗尽（老师胜）", "抓齐学生（老师胜）", "捣蛋值满（学生胜）" };

	private int endReason;

	[SerializeField]
	private int travelLevelIndex;

	[SerializeField]
	private int tab;

	[SerializeField]
	private Vector2 scroll;

	[SerializeField]
	private float trickDelta = 10f;

	[SerializeField]
	private float energyAmount = 100f;

	[SerializeField]
	private int spawnItemID;

	[SerializeField]
	private int spawnCount = 1;

	[SerializeField]
	private float countdownSeconds = 10f;

	private SkillComponent infiniteEnergyTarget;

	private ClassroomManager pausedClassroom;

	private ulong taskUID;

	private ulong mechanismPreviewUID;

	private double nextClassroomOptionsRefresh;

	private readonly List<(ulong uid, string name, bool camera)> previewCandidates = new List<(ulong, string, bool)>();

	private (ulong uid, string name, bool camera)[] previewOptions = Array.Empty<(ulong, string, bool)>();

	private string[] previewNames = Array.Empty<string>();

	private readonly List<int> floorCandidates = new List<int>();

	private int[] travelFloors = Array.Empty<int>();

	private string[] travelNames = Array.Empty<string>();

	private ELanguage travelLanguage;

	[SerializeField]
	private ulong eatAudioStudentUID;

	private bool spawning;

	private bool openingGiftList;

	private bool overrideGiftListDuration;

	private float giftListDuration = 0.3f;

	private bool confirmClearPlayerPrefs;

	private EventInstance? comboPreview;

	private int comboPreviewTier;

	private bool comboPreviewUsesNewSounds;

	private CancellationTokenSource spawnCancellation;

	private string feedback = "";

	private DebugPanelMessageType feedbackType;

	private readonly List<Unit> tasks = new List<Unit>();

	private readonly List<Unit> panelNpcs = new List<Unit>();

	private readonly List<Unit> npcStudents = new List<Unit>();

	private static bool IsHost
	{
		get
		{
			if (Application.isPlaying && MonoSingletonT<NetManager>.IsSingletonActive())
			{
				return MonoSingletonT<NetManager>.Instance.IsHost();
			}
			return false;
		}
	}

	private static bool RoomReady
	{
		get
		{
			if (IsHost && MonoSingletonT<RoomManager>.IsSingletonActive())
			{
				return MonoSingletonT<UnitManager>.IsSingletonActive();
			}
			return false;
		}
	}

	private static bool ClassroomReady
	{
		get
		{
			if (RoomReady)
			{
				return MonoSingletonT<ClassroomManager>.IsSingletonActive();
			}
			return false;
		}
	}

	internal static bool IsHostCleaningRound
	{
		get
		{
			if (ClassroomReady && MonoSingletonT<ClassroomManager>.Instance.currentFloor == 12)
			{
				EClassroomState curState = MonoSingletonT<ClassroomManager>.Instance.curState;
				return curState == EClassroomState.Prepare || curState == EClassroomState.Classing;
			}
			return false;
		}
	}

	private static Unit LocalPlayer
	{
		get
		{
			if (!Application.isPlaying || !MonoSingletonT<UnitManager>.IsSingletonActive())
			{
				return null;
			}
			return MonoSingletonT<UnitManager>.Instance.localPlayer;
		}
	}

	private static bool LocalTeacher
	{
		get
		{
			if (LocalPlayer != null && LocalPlayer.IsTeacher)
			{
				return LocalPlayer.GetComponent<SkillComponent>() != null;
			}
			return false;
		}
	}

	public DebugPanelContent(string panelSource = "EditorPanel")
	{
		this.panelSource = panelSource;
	}

	public void Dispose()
	{
		StopComboPreview();
		spawnCancellation?.Cancel();
		ResetModes();
	}

	public void Tick()
	{
		if (comboPreviewTier > 0)
		{
			UpdateComboPreview();
		}
		if (pausedClassroom != null && (!ClassroomReady || MonoSingletonT<ClassroomManager>.Instance != pausedClassroom))
		{
			pausedClassroom.DebugPauseCountdown = false;
			pausedClassroom = null;
		}
		if (infiniteEnergyTarget != null && (!LocalTeacher || LocalPlayer.GetComponent<SkillComponent>() != infiniteEnergyTarget))
		{
			infiniteEnergyTarget.DebugInfiniteEnergy = false;
			infiniteEnergyTarget = null;
		}
	}

	private void ResetModes()
	{
		if (infiniteEnergyTarget != null)
		{
			infiniteEnergyTarget.DebugInfiniteEnergy = false;
		}
		if (pausedClassroom != null)
		{
			pausedClassroom.DebugPauseCountdown = false;
		}
		infiniteEnergyTarget = null;
		pausedClassroom = null;
	}

	public void Draw(Action closeForPreview = null)
	{
		DebugPanelGUI.Space(6f);
		DebugPanelGUI.LabelField(((!Application.isPlaying) ? "编辑模式" : (IsHost ? "房主 / Host" : "客户端 / 未开房")) + " · " + UnityEngine.SceneManagement.SceneManager.GetActiveScene().name, DebugPanelStyles.miniLabel);
		DebugPanelGUI.Space(6f);
		int num = GUILayout.Toolbar(Mathf.Clamp(tab, 0, Tabs.Length - 1), Tabs, GUILayout.Height(28f));
		if (num != tab)
		{
			StopComboPreview();
			nextClassroomOptionsRefresh = 0.0;
			scroll = Vector2.zero;
			feedback = "";
		}
		tab = num;
		scroll = DebugPanelGUI.BeginScrollView(scroll);
		DebugPanelGUI.Space(6f);
		switch (tab)
		{
		case 0:
			DrawInvisibility();
			DebugPanelTests.DrawFlashlightEyeTest();
			DebugPanelTests.DrawBalloonScreenTest(closeForPreview);
			DrawTeacher();
			DrawTasks();
			DebugPanelTests.DrawStunTests();
			break;
		case 1:
			DebugPanelTests.DrawHeldItemTest();
			DrawSpecialItems();
			break;
		case 2:
			if (Event.current.type == EventType.Layout && Time.realtimeSinceStartupAsDouble >= nextClassroomOptionsRefresh)
			{
				RefreshClassroomOptions();
				nextClassroomOptionsRefresh = Time.realtimeSinceStartupAsDouble + 0.25;
			}
			DrawMechanismPreview();
			DrawLevelTravel();
			DrawClassroom();
			break;
		case 3:
			DrawNPCs();
			DrawStudentEatAudio();
			break;
		case 4:
			DrawLocalData();
			break;
		case 5:
			DrawLightingTest();
			break;
		}
		DebugPanelGUI.EndScrollView();
		Rect rect = GUILayoutUtility.GetRect(0f, 36f, GUILayout.ExpandWidth(expand: true));
		bool flag = !string.IsNullOrEmpty(GUI.tooltip);
		Color contentColor = GUI.contentColor;
		if (!flag && feedbackType == DebugPanelMessageType.Error)
		{
			GUI.contentColor = new Color(1f, 0.5f, 0.5f);
		}
		GUI.Label(rect, flag ? GUI.tooltip : feedback, DebugPanelStyles.wordWrappedMiniLabel);
		GUI.contentColor = contentColor;
	}

	private static void DrawInvisibility()
	{
		Unit unit = ((Application.isPlaying && MonoSingletonT<UnitManager>.IsSingletonActive()) ? MonoSingletonT<UnitManager>.Instance.localPlayer : null);
		PlayerInvisibilityComponent playerInvisibilityComponent = unit?.GetComponent<PlayerInvisibilityComponent>();
		BeginSection("隐身");
		using (new DebugPanelGUI.DisabledScope(playerInvisibilityComponent == null || !unit.isActived || unit.IsDead))
		{
			bool flag = playerInvisibilityComponent?.IsInvisible ?? false;
			bool flag2 = DebugPanelGUI.ToggleLeft("玩家隐身（房间同步）", flag);
			if (flag2 != flag)
			{
				playerInvisibilityComponent?.SetInvisible(flag2);
			}
		}
		Material material = ((playerInvisibilityComponent != null) ? PlayerInvisibilityVisual.RuntimeMaterial : null);
		if (material != null)
		{
			DebugPanelGUI.LabelField("本机画面预览", DebugPanelStyles.miniLabel);
			DrawCloakSlider(material, "轮廓强度", "_EdgeOpacity", 0f, 0.5f);
			DrawCloakSlider(material, "轮廓宽度", "_EdgeWidthPixels", 0.5f, 8f);
			DrawCloakSlider(material, "背景扭曲", "_DistortionPixels", 0f, 18f);
			DrawCloakSlider(material, "波纹明暗", "_RippleContrast", 0f, 0.35f);
			DrawCloakSlider(material, "扰动速度", "_RippleSpeed", 0f, 3f);
			if (GUILayout.Button("恢复 PlayerSetting 参数"))
			{
				PlayerInvisibilityVisual.ResetPreview();
			}
		}
		EndSection();
	}

	private static void DrawCloakSlider(Material material, string label, string property, float start, float end)
	{
		int num = Mathf.RoundToInt(100f * Mathf.InverseLerp(start, end, material.GetFloat(property)));
		int num2 = DebugPanelGUI.IntSlider(label, num, 0, 100);
		if (num2 != num)
		{
			material.SetFloat(property, Mathf.Lerp(start, end, (float)num2 / 100f));
		}
	}

	private static void BeginSection(string title)
	{
		DebugPanelGUI.BeginVertical(DebugPanelStyles.helpBox);
		DebugPanelGUI.LabelField(title, DebugPanelStyles.boldLabel);
		DebugPanelGUI.Space(3f);
	}

	private static void EndSection()
	{
		DebugPanelGUI.EndVertical();
		DebugPanelGUI.Space(6f);
	}

	private void ActionButton(string label, string tooltip, bool enabled, Func<string> action)
	{
		using (new DebugPanelGUI.DisabledScope(!enabled))
		{
			if (!GUILayout.Button(new GUIContent(label, tooltip), GUILayout.Height(27f)))
			{
				return;
			}
			try
			{
				feedback = $"{DateTime.Now:HH:mm:ss}  {action()}";
				feedbackType = DebugPanelMessageType.Info;
				if (DebugUtil.IsLogEnabled)
				{
					DebugUtil.LogI("[GM] " + feedback);
				}
			}
			catch (ExitGUIException)
			{
				throw;
			}
			catch (Exception ex2)
			{
				feedback = label + "失败：" + ex2.Message;
				feedbackType = DebugPanelMessageType.Error;
				UnityEngine.Debug.LogException(ex2);
			}
		}
	}

	internal static string CancelCleaningTasksOnce(string source)
	{
		if (DebugPerformanceComparison.PauseCleaning)
		{
			return "清扫已暂停，请先恢复清扫。";
		}
		if (!MonoSingletonT<StudentNPCManager>.IsSingletonActive())
		{
			return "当前没有清扫 NPC。";
		}
		DateTime utcNow = DateTime.UtcNow;
		int num = MonoSingletonT<StudentNPCManager>.Instance.DebugCancelCurrentCleaningActions();
		GameRoot.Inst.GetComponent<NetworkQualityLog>()?.RecordCleaningComparison(utcNow, source, num);
		UnityEngine.Debug.Log($"[CleaningTaskCancel] utc={utcNow:O} source={source} cancelled={num}");
		return $"已取消 {num} 个 NPC 的当前任务，清扫继续运行。";
	}

	private void StopComboPreview()
	{
		EventInstance? eventInstance = comboPreview;
		if (eventInstance.HasValue)
		{
			EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
			if (valueOrDefault.isValid())
			{
				valueOrDefault.stop(FMOD.Studio.STOP_MODE.IMMEDIATE);
			}
		}
		comboPreview = null;
		comboPreviewTier = 0;
	}

	private void UpdateComboPreview()
	{
		if (!Application.isPlaying || !MonoSingletonT<AudioManager>.IsSingletonActive() || comboPreviewUsesNewSounds != StudentRadioExerciseComponent.DebugUseNewComboSounds)
		{
			StopComboPreview();
			return;
		}
		EventInstance? eventInstance = comboPreview;
		if (eventInstance.HasValue)
		{
			EventInstance valueOrDefault = eventInstance.GetValueOrDefault();
			if (valueOrDefault.isValid() && valueOrDefault.getPlaybackState(out var state) == RESULT.OK && state != PLAYBACK_STATE.STOPPED)
			{
				return;
			}
			if (++comboPreviewTier > 5)
			{
				StopComboPreview();
				return;
			}
		}
		comboPreview = MonoSingletonT<AudioManager>.Instance.Play(StudentRadioExerciseComponent.GetComboSound(comboPreviewTier));
		if (!comboPreview.HasValue)
		{
			feedback = $"无法播放 ×{comboPreviewTier}，请检查当前加载的 FMOD 音频库。";
			feedbackType = DebugPanelMessageType.Error;
			StopComboPreview();
		}
	}

	private static void DrawDetectorDebug()
	{
		BeginSection("查岗 · 手持检测仪（仅本机）");
		CampusDetectorConfig campusDetectorConfig = (Application.isPlaying ? FlaslightComponent.GetDetectorSettings() : null);
		using (new DebugPanelGUI.DisabledScope(campusDetectorConfig == null))
		{
			Light light = ((campusDetectorConfig != null) ? campusDetectorConfig.detectorBeamPrefab : null);
			FlashlightGlareSource flashlightGlareSource = ((light != null) ? light.GetComponent<FlashlightGlareSource>() : null);
			DetectorOverride("固定向右角度（°）", ref CampusDetectorConfig.DebugYaw, (campusDetectorConfig != null) ? campusDetectorConfig.AimOffset.x : 0f, -20f, 20f, 0.1f);
			DetectorOverride("固定向上角度（°）", ref CampusDetectorConfig.DebugElevation, (campusDetectorConfig != null) ? campusDetectorConfig.AimOffset.y : 0f, -20f, 20f, 0.1f);
			DetectorOverride("光锥全角（°）", ref CampusDetectorConfig.DebugAngle, (campusDetectorConfig != null) ? campusDetectorConfig.detectorAngle : 38f, 5f, 100f, 1f);
			DetectorOverride("光锥长度（米）", ref CampusDetectorConfig.DebugDepth, (campusDetectorConfig != null) ? campusDetectorConfig.detectorRange : 2.2f, 0.1f, 20f, 0.1f);
			DetectorOverride("声光频率（Hz）", ref CampusDetectorConfig.DebugFrequency, (campusDetectorConfig != null) ? campusDetectorConfig.AlarmFrequency : 4.7f, 0.5f, 10f, 0.1f);
			CampusDetectorConfig.DebugAnyStudent = DebugPanelGUI.ToggleLeft("照到任意学生都报警", CampusDetectorConfig.DebugAnyStudent);
			DebugPanelGUI.LabelField("范围内学生描边（粗细为 0 时关闭）", DebugPanelStyles.boldLabel);
			CampusDetectorConfig.OutlinePixels = DetectorSlider("描边粗细（像素）", CampusDetectorConfig.OutlinePixels, 0f, 12f, 0.5f);
			Color outlineColor = CampusDetectorConfig.OutlineColor;
			outlineColor.r = DetectorSlider("描边红 R", outlineColor.r, 0f, 4f, 0.01f);
			outlineColor.g = DetectorSlider("描边绿 G", outlineColor.g, 0f, 4f, 0.01f);
			outlineColor.b = DetectorSlider("描边蓝 B", outlineColor.b, 0f, 4f, 0.01f);
			CampusDetectorConfig.OutlineColor = outlineColor;
			DebugPanelGUI.LabelField("红色光锥", DebugPanelStyles.boldLabel);
			CampusDetectorConfig.Opacity = DetectorSlider("锥体不透明度", CampusDetectorConfig.Opacity, 0f, 1f, 0.01f);
			CampusDetectorConfig.EdgeOpacity = DetectorSlider("锥形侧边亮度", CampusDetectorConfig.EdgeOpacity, 0f, 1f, 0.01f);
			CampusDetectorConfig.ContactOpacity = DetectorSlider("物体交界光晕", CampusDetectorConfig.ContactOpacity, 0f, 1f, 0.01f);
			CampusDetectorConfig.RedIntensity = DetectorSlider("红光亮度", CampusDetectorConfig.RedIntensity, 0f, 4f, 0.05f);
			CampusDetectorConfig.FadeFraction = DetectorSlider("末端渐隐比例", CampusDetectorConfig.FadeFraction, 0f, 1f, 0.005f);
			CampusDetectorConfig.AlarmBoost = DetectorSlider("报警增强倍数", CampusDetectorConfig.AlarmBoost, 1f, 4f, 0.1f);
			DebugPanelGUI.LabelField("场景照明与眩光", DebugPanelStyles.boldLabel);
			DetectorOverride("聚光灯强度", ref CampusDetectorConfig.DebugLightIntensity, (light != null) ? light.intensity : 0f, 0f, 40f, 0.1f);
			DetectorOverride("内锥角（°）", ref CampusDetectorConfig.DebugInnerAngle, (light != null) ? light.innerSpotAngle : 25f, 0f, (campusDetectorConfig != null) ? campusDetectorConfig.DetectorAngle : 38f, 1f);
			DetectorOverride("眩光强度", ref CampusDetectorConfig.DebugGlare, (flashlightGlareSource != null) ? flashlightGlareSource.glareStrength : 1.85f, 0f, 2f, 0.05f);
			DetectorOverride("灯芯半径（米）", ref CampusDetectorConfig.DebugBulbRadius, (flashlightGlareSource != null) ? flashlightGlareSource.bulbRadius : 0.048f, 0.005f, 0.2f, 0.001f);
			if (GUILayout.Button("恢复检测仪默认值", GUILayout.Height(27f)))
			{
				CampusDetectorConfig.ResetDebug();
			}
		}
		DebugPanelGUI.LabelField((campusDetectorConfig == null) ? "老师拿到查岗检测仪后可调节。" : "报警音连续循环，音量跟随闪烁。扫空后保留 0.1 秒。其他玩家只收到报警开关。", DebugPanelStyles.wordWrappedMiniLabel);
		EndSection();
	}

	private static void DetectorOverride(string label, ref float? value, float fallback, float min, float max, float step)
	{
		float num = Mathf.Clamp(value ?? fallback, min, max);
		float num2 = DetectorSlider(label, num, min, max, step);
		if (num != num2)
		{
			value = num2;
		}
	}

	private static float DetectorSlider(string label, float value, float min, float max, float step)
	{
		using (new DebugPanelGUI.HorizontalScope())
		{
			GUILayout.Label(label, GUILayout.Width(DebugPanelGUI.LabelWidth));
			float num = value;
			if (GUILayout.Button("−", GUILayout.Width(48f)))
			{
				num -= step;
			}
			num = GUILayout.HorizontalSlider(num, min, max, GUILayout.ExpandWidth(expand: true));
			if (GUILayout.Button("+", GUILayout.Width(48f)))
			{
				num += step;
			}
			if (num != value)
			{
				num = Mathf.Clamp(Mathf.Round(num / step) * step, min, max);
			}
			GUILayout.Label(num.ToString((step < 0.01f) ? "0.###" : "0.##"), GUILayout.Width(62f));
			return num;
		}
	}

	private void DrawLightingTest()
	{
		DrawDetectorDebug();
		BeginSection("广播操连击音效（仅本机）");
		using (new DebugPanelGUI.DisabledScope(!Application.isPlaying || !MonoSingletonT<AudioManager>.IsSingletonActive() || !RuntimeManager.IsInitialized))
		{
			bool debugUseNewComboSounds = StudentRadioExerciseComponent.DebugUseNewComboSounds;
			bool flag = DebugPanelGUI.ToggleLeft("使用新版连击音效（×1–×5）", debugUseNewComboSounds);
			if (flag != debugUseNewComboSounds)
			{
				StopComboPreview();
				StudentRadioExerciseComponent.DebugUseNewComboSounds = flag;
				comboPreviewUsesNewSounds = flag;
				comboPreviewTier = 1;
				UpdateComboPreview();
			}
		}
		DebugPanelGUI.LabelField("切换时依次试听五档，关闭面板后，关卡使用所选音效。", DebugPanelStyles.wordWrappedMiniLabel);
		EndSection();
		BeginSection("房主 CPU 对照");
		DebugPanelGUI.LabelField("每次勾选一项，关闭面板后继续生效。F3 可对比 5 秒和 60 秒 1% Low。", DebugPanelStyles.wordWrappedMiniLabel);
		using (new DebugPanelGUI.DisabledScope(!RoomReady))
		{
			DebugPerformanceComparison.PauseCleaning = DebugPanelGUI.ToggleLeft("暂停大扫除 NPC 选目标与寻路", DebugPerformanceComparison.PauseCleaning);
			DebugPerformanceComparison.PauseWander = DebugPanelGUI.ToggleLeft("暂停操场 NPC 闲逛", DebugPerformanceComparison.PauseWander);
			DebugPerformanceComparison.PauseEquipment = DebugPanelGUI.ToggleLeft("暂停操场 NPC 器械活动", DebugPerformanceComparison.PauseEquipment);
			DebugPerformanceComparison.PauseRun = DebugPanelGUI.ToggleLeft("暂停操场 NPC 跑道活动", DebugPerformanceComparison.PauseRun);
			DebugPerformanceComparison.PauseItemSamples = DebugPanelGUI.ToggleLeft("暂停普通道具位姿采样", DebugPerformanceComparison.PauseItemSamples);
			DebugPerformanceComparison.PausePhysics = DebugPanelGUI.ToggleLeft("暂停本机 3D 物理模拟（角色移动和碰撞也会受影响）", DebugPerformanceComparison.PausePhysics);
		}
		ActionButton("取消一次当前清扫任务", "在游戏画面按 I 也可触发。等待中和正在跨层的 NPC 继续原行为。", IsHostCleaningRound && MonoSingletonT<StudentNPCManager>.IsSingletonActive() && !DebugPerformanceComparison.PauseCleaning, () => CancelCleaningTasksOnce(panelSource));
		ActionButton("仅记录点击（对照）", "只标记本次点击时间，NPC 继续执行当前任务。", IsHostCleaningRound && !DebugPerformanceComparison.PauseCleaning, () =>
		{
			DateTime utcNow = DateTime.UtcNow;
			GameRoot.Inst.GetComponent<NetworkQualityLog>()?.RecordCleaningComparison(utcNow, panelSource, null);
			UnityEngine.Debug.Log($"[CleaningControlClick] utc={utcNow:O} source={panelSource}");
			return "已记录对照点击。";
		});
		ActionButton("恢复以上开关", "恢复本组测试前的物理模拟模式，并继续 NPC 行为和道具采样。", DebugPerformanceComparison.AnyPaused, () =>
		{
			DebugPerformanceComparison.Reset();
			return "房主 CPU 对照已全部恢复。";
		});
		EndSection();
		BeginSection("r2157 新增背景平面对比（仅本机）");
		DebugPanelGUI.LabelField("只切换 r2157 新增的 61 个平面的渲染，关闭面板后继续生效。", DebugPanelStyles.wordWrappedMiniLabel);
		DebugPanelGUI.LabelField(DebugRevision2157PlanesTest.Active ? "状态：61 个平面渲染已关闭" : "状态：原有渲染状态", DebugPanelStyles.miniLabel);
		ActionButton(DebugRevision2157PlanesTest.Active ? "恢复这 61 个平面的原有状态" : "关闭 r2157 新增的 61 个平面", "仅修改主教室 environment 下经 SVN 核对的 61 个 MeshRenderer；不切换灯光或其他物体。", Application.isPlaying, DebugRevision2157PlanesTest.Toggle);
		EndSection();
		BeginSection("全部透明物体对比（仅本机）");
		DebugPanelGUI.LabelField("扫描已加载场景，包含未激活物体、粒子和拖尾；有任一透明材质就关闭整个物体的渲染。", DebugPanelStyles.wordWrappedMiniLabel);
		DebugPanelGUI.LabelField("关闭面板后继续生效，物体数量输出到日志；不停止游戏逻辑。", DebugPanelStyles.wordWrappedMiniLabel);
		ActionButton(DebugTransparentObjectsTest.Active ? "恢复透明物体的原有状态" : "关闭全部透明材质物体", "按透明渲染队列、材质标签和 Surface 设置识别，不包含仅 Alpha Clip 的不透明材质。", Application.isPlaying, DebugTransparentObjectsTest.Toggle);
		EndSection();
	}

	private void DrawLocalData()
	{
		BeginSection("UI 弹窗测试");
		if (Application.isPlaying && GameRoot.Inst != null)
		{
			SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Login);
		}
		else
			_ = 0;
		overrideGiftListDuration = DebugPanelGUI.ToggleLeft("覆盖运行实例动画时长（不保存 Prefab）", overrideGiftListDuration);
		giftListDuration = DebugPanelGUI.FloatField("动画时长（秒）", giftListDuration);
		if (!overrideGiftListDuration)
		{
			_ = 1;
		}
		else if (IsFinite(giftListDuration))
		{
			_ = giftListDuration > 0f;
		}
		else
			_ = 0;
		EndSection();
		BeginSection("清理 PlayerPrefs");
		DebugPanelGUI.LabelField("删除本地设置，不可撤销。建议退出运行后清理。", DebugPanelStyles.wordWrappedMiniLabel);
		confirmClearPlayerPrefs = DebugPanelGUI.ToggleLeft("我确认清空全部 PlayerPrefs", confirmClearPlayerPrefs);
		ActionButton("清空 PlayerPrefs", "删除全部本地设置并保存；不删除独立存档或云数据。运行中的缓存需重启后刷新。", confirmClearPlayerPrefs, () =>
		{
			confirmClearPlayerPrefs = false;
			PlayerPrefs.DeleteAll();
			PlayerPrefs.Save();
			return "已清空并保存 PlayerPrefs；运行中的内存设置未重置，请重新启动游戏验证。";
		});
		EndSection();
	}

	private async UniTaskVoid ShowGiftListAsync()
	{
		if (openingGiftList)
		{
			return;
		}
		openingGiftList = true;
		try
		{
			UIWindow uIWindow = await SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.GiftList, null, GameRoot.Inst.GetCancellationTokenOnDestroy());
			if (uIWindow != null && overrideGiftListDuration)
			{
				UIAppearAnimation component = uIWindow.GetComponent<UIAppearAnimation>();
				if (component != null)
				{
					component.ReplayWithDuration(giftListDuration);
				}
			}
			feedback = ((uIWindow != null) ? "愿望单已弹出，关闭后可再次测试。" : "愿望单加载失败，请检查日志。");
			feedbackType = ((!(uIWindow != null)) ? DebugPanelMessageType.Error : DebugPanelMessageType.Info);
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			feedback = "愿望单弹出失败：" + ex2.Message;
			feedbackType = DebugPanelMessageType.Error;
			UnityEngine.Debug.LogException(ex2);
		}
		finally
		{
			openingGiftList = false;
		}
	}

	private void RefreshClassroomOptions()
	{
		UnitManager unitManager = ((Application.isPlaying && MonoSingletonT<UnitManager>.IsSingletonActive()) ? MonoSingletonT<UnitManager>.Instance : null);
		previewCandidates.Clear();
		if (unitManager != null)
		{
			foreach (ulong classroomMechanismUID in unitManager.ClassroomMechanismUIDs)
			{
				IClassroomMechanism previewableMechanism = GetPreviewableMechanism(unitManager, classroomMechanismUID);
				if (previewableMechanism != null)
				{
					previewCandidates.Add((classroomMechanismUID, previewableMechanism.owner.gameObject.name, previewableMechanism is SurveillanceCameraComponent));
				}
			}
		}
		previewCandidates.Sort(((ulong uid, string name, bool camera) a, (ulong uid, string name, bool camera) b) => a.uid.CompareTo(b.uid));
		if (!previewCandidates.SequenceEqual(previewOptions))
		{
			previewOptions = previewCandidates.ToArray();
			previewNames = Array.ConvertAll(previewOptions, ((ulong uid, string name, bool camera) option) => string.Format("{0} · {1} · {2}", option.camera ? "监控" : "广播", option.name, option.uid));
		}
		floorCandidates.Clear();
		List<ClassroomItem> list = ((Application.isPlaying && ClassroomConfig.Active != null) ? ClassroomConfig.Active.classroomTransList : null);
		if (list != null)
		{
			foreach (ClassroomItem item in list)
			{
				if (item != null && item.floorIndex > 0 && item.studentPos != null)
				{
					floorCandidates.Add(item.floorIndex);
				}
			}
		}
		floorCandidates.Sort();
		ELanguage language = ((floorCandidates.Count > 0) ? SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage() : ELanguage.zh);
		if (language != travelLanguage || !floorCandidates.SequenceEqual(travelFloors))
		{
			travelLanguage = language;
			travelFloors = floorCandidates.ToArray();
			travelNames = Array.ConvertAll(travelFloors, (int floor) =>
			{
				string classroomNameKey = ClassroomManager.GetClassroomNameKey(floor);
				string text = SingletonT<LocalizationMgr>.Instance.GetText(classroomNameKey, language);
				return (!string.IsNullOrEmpty(text) && !(text == classroomNameKey)) ? $"{floor}F · {text}" : $"第 {floor} 层";
			});
		}
	}

	private void DrawLevelTravel()
	{
		ClassroomManager classroom = (ClassroomReady ? MonoSingletonT<ClassroomManager>.Instance : null);
		BeginSection("电梯入口");
		using (new DebugPanelGUI.DisabledScope(classroom == null))
		{
			bool flag = DebugPanelGUI.ToggleLeft("开放后室红盖（仅房主）", classroom != null && classroom.DebugBackroomsElevatorUnlocked);
			if (classroom != null && flag != classroom.DebugBackroomsElevatorUnlocked)
			{
				classroom.SetDebugBackroomsElevatorUnlocked(flag);
			}
		}
		EndSection();
		BeginSection("选关直达（跳过电梯）");
		if (travelFloors.Length == 0)
		{
			DebugPanelGUI.LabelField("进入房间后显示场景中已配置的关卡。", DebugPanelStyles.miniLabel);
			EndSection();
			return;
		}
		travelLevelIndex = DebugPanelGUI.Popup("目标关卡", Mathf.Clamp(travelLevelIndex, 0, travelFloors.Length - 1), travelNames);
		int targetFloor = travelFloors[travelLevelIndex];
		bool flag2 = classroom != null && classroom.curState == EClassroomState.BeforeClass && !classroom.IsAssigningClassRoles && LocalPlayer != null && LocalPlayer.isActived && !LocalPlayer.IsDead && LocalPlayer.transform != null;
		ActionButton("直接前往", "仅传送本机玩家到目标关卡出生点，同步楼层和位置；不需要进入电梯。", flag2, () =>
		{
			TravelToLevel(targetFloor);
			return $"已直达 {targetFloor} 层，可按铃开始调试。";
		});
		ActionButton("前往并准备开课", "直达后使用最近的上课铃走正式准备流程，加载该关卡布局；编辑器内允许单人调试。", flag2, () =>
		{
			TravelToLevel(targetFloor);
			classroom.ClassPrepare(0uL, allowSinglePlayerDebug: true);
			return (classroom.curState != EClassroomState.Prepare) ? $"已直达 {targetFloor} 层，未进入准备阶段，请检查目标关卡的上课铃配置。" : $"已直达 {targetFloor} 层并进入开课准备。";
		});
		if (!flag2)
		{
			DebugPanelGUI.LabelField("仅房主在课间可用；请先结束当前课堂并回到课间。", DebugPanelStyles.wordWrappedMiniLabel);
		}
		EndSection();
	}

	private static void TravelToLevel(int floor)
	{
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (!ClassroomReady || instance.curState != EClassroomState.BeforeClass || instance.IsAssigningClassRoles)
		{
			throw new InvalidOperationException("只有房主可在课间使用选关直达。");
		}
		Unit localPlayer = LocalPlayer;
		if (localPlayer == null || !localPlayer.isActived || localPlayer.IsDead || localPlayer.transform == null)
		{
			throw new InvalidOperationException("本机玩家不可用。");
		}
		if (ClassroomConfig.Active == null || ClassroomConfig.Active.GetClassroomByFloor(floor)?.studentPos == null)
		{
			throw new InvalidOperationException($"第 {floor} 层的出生点已不可用。");
		}
		(Vector3, Vector3) playerRoomInitPosition = MonoSingletonT<RoomManager>.Instance.GetPlayerRoomInitPosition(0, floor);
		Vector3 position = localPlayer.Position;
		float y = localPlayer.transform.eulerAngles.y;
		UnitTeleportPositionMessageResponse_S2C unitTeleportPositionMessageResponse_S2C = new UnitTeleportPositionMessageResponse_S2C
		{
			unitUID = localPlayer.UID,
			position = playerRoomInitPosition.Item1,
			rotation = playerRoomInitPosition.Item2,
			floor = floor
		};
		MonoSingletonT<RoomManager>.Instance.GetUnitMessageHandler().OnUnitTeleportPositionMessageResponse(unitTeleportPositionMessageResponse_S2C);
		MonoSingletonT<RoomManager>.Instance.BroadcastToAllExceptHost(unitTeleportPositionMessageResponse_S2C);
		localPlayer.GetComponent<InputComponent>()?.ResetAfterTeleport();
		CameraComponent component = localPlayer.GetComponent<CameraComponent>();
		component?.ResetCameraRotation();
		component?.RefreshCameraPos();
		component?.ApplyElevatorTransfer(playerRoomInitPosition.Item1 - position, Mathf.DeltaAngle(y, playerRoomInitPosition.Item2.y));
	}

	private static IClassroomMechanism GetPreviewableMechanism(UnitManager units, ulong uid)
	{
		Unit unit = units?.GetUnitByUID(uid);
		if (unit == null || unit.IsDead || !unit.isActived || unit.gameObject == null)
		{
			return null;
		}
		IClassroomMechanism component = unit.GetComponent<IClassroomMechanism>();
		if (component == null || !component.CanPreviewAvailability)
		{
			return null;
		}
		return component;
	}

	private void DrawMechanismPreview()
	{
		BeginSection("机关");
		ActionButton("开启所有机关", "上课期间由房主一键开启本关所有监控和广播，跳过共享次数与交互距离校验。", ClassroomReady && MonoSingletonT<ClassroomManager>.Instance.curState == EClassroomState.Classing, ActivateAllMechanisms);
		if (previewOptions.Length == 0)
		{
			DebugPanelGUI.LabelField("当前场景没有可预览的机关。", DebugPanelStyles.miniLabel);
			EndSection();
			return;
		}
		int index = Array.FindIndex(previewOptions, ((ulong uid, string name, bool camera) option) => option.uid == mechanismPreviewUID);
		index = DebugPanelGUI.Popup("选择机关", Mathf.Max(0, index), previewNames);
		mechanismPreviewUID = previewOptions[index].uid;
		ActionButton("触发可用预览", $"在本机播放可用时的半透明呼吸效果，持续 {15f:0} 秒。", enabled: true, () =>
		{
			(((Application.isPlaying && MonoSingletonT<UnitManager>.IsSingletonActive()) ? GetPreviewableMechanism(MonoSingletonT<UnitManager>.Instance, mechanismPreviewUID) : null) ?? throw new InvalidOperationException("机关已不可预览。")).PreviewAvailability();
			return "正在预览 " + previewNames[index] + "，可关闭面板查看。";
		});
		EndSection();
	}

	private static string ActivateAllMechanisms()
	{
		UnitManager instance = MonoSingletonT<UnitManager>.Instance;
		Unit teacher = (from unit in instance.playerList
			where unit != null && !unit.IsDead && unit.isPlayer && unit.IsTeacher && unit.isActived && (unit.GetComponent<TrickVoiceSenseComponent>()?.IsActive ?? false)
			orderby unit.UID
			select unit).FirstOrDefault();
		int num = 0;
		ulong[] array = instance.ClassroomMechanismUIDs.OrderBy((ulong uid) => uid).ToArray();
		foreach (ulong uID in array)
		{
			Unit unitByUID = instance.GetUnitByUID(uID);
			if (unitByUID != null && !unitByUID.IsDead)
			{
				IClassroomMechanism component = unitByUID.GetComponent<IClassroomMechanism>();
				if (component != null && component.TryDebugActivate(teacher))
				{
					num++;
				}
			}
		}
		if (num <= 0)
		{
			return "当前没有待开启的机关。";
		}
		return $"已开启 {num} 个机关。";
	}

	private void DrawClassroom()
	{
		ClassroomManager classroom = ((Application.isPlaying && MonoSingletonT<ClassroomManager>.IsSingletonActive()) ? MonoSingletonT<ClassroomManager>.Instance : null);
		if (classroom == null)
		{
			DebugPanelGUI.LabelField("进入游戏后可用。");
			return;
		}
		if (!ClassroomReady)
		{
			DebugPanelGUI.LabelField("课堂操作仅房主可用。", DebugPanelStyles.miniLabel);
		}
		float b = (classroom.preparing ? classroom.prepareTimeCount : (classroom.classing ? classroom.classTimeCount : classroom.finishTimeCount));
		DebugPanelGUI.LabelField($"{classroom.curState} · {Mathf.Max(0f, b):F1}s");
		BeginSection("流程");
		using (new DebugPanelGUI.HorizontalScope())
		{
			DrawStateButton("准备", EClassroomState.Prepare);
			DrawStateButton("上课", EClassroomState.Classing);
			ActionButton("重置", "跳过结算，重置课堂并回到课间。", ClassroomReady, () =>
			{
				classroom.ResetClassState();
				classroom.ChangeState(EClassroomState.BeforeClass);
				return "已重置课堂。";
			});
		}
		EndSection();
		DrawQuickEnd(classroom);
		DrawCountdown(classroom);
		BeginSection("考试");
		ActionButton("获取所有灵感（1～12题，999秒）", "为本地学生刷新所有未完成题目的灵感。", ClassroomReady && (LocalPlayer?.IsStudent ?? false), () =>
		{
			ExamAuthority.InspirationGrants inspirationGrants = new ExamAuthority.InspirationGrants(LocalPlayer);
			int num = 0;
			for (int i = 1; i <= 12; i++)
			{
				if (inspirationGrants.Add(i, 999.0))
				{
					num++;
				}
			}
			inspirationGrants.Send();
			return (num <= 0) ? "第 1～12 题均已完成。" : $"已获得 {num} 题的灵感，持续 999 秒。";
		});
		EndSection();
		using (new DebugPanelGUI.DisabledScope(!ClassroomReady))
		{
			classroom.DebugFastEating = DebugPanelGUI.ToggleLeft("测试进食（每口 0.1 秒）", classroom.DebugFastEating);
		}
		BeginSection("捣蛋值");
		DebugPanelGUI.ProgressBar((classroom.StudentTargetScore > 0f) ? Mathf.Clamp01(classroom.currentTrickCount / classroom.StudentTargetScore) : 0f, $"{classroom.currentTrickCount:F1} / {classroom.StudentTargetScore:F1}");
		using (new DebugPanelGUI.DisabledScope(!ClassroomReady || classroom.curState != EClassroomState.Classing))
		{
			bool flag = DebugPanelGUI.ToggleLeft("把导弹分数上限设置为 1000", classroom.DebugUseTargetScore1000);
			if (flag != classroom.DebugUseTargetScore1000)
			{
				classroom.SetDebugTargetScore1000(flag);
			}
			classroom.DebugFreezeTrickCount = DebugPanelGUI.ToggleLeft("冻结捣蛋值", classroom.DebugFreezeTrickCount);
		}
		if (classroom.DebugFreezeTrickCount)
		{
			DebugPanelGUI.LabelField("已冻结当前捣蛋值，关闭面板后继续生效，本局结束时自动解除。", DebugPanelStyles.miniLabel);
		}
		using (new DebugPanelGUI.HorizontalScope())
		{
			trickDelta = DebugPanelGUI.FloatField("增减量", trickDelta);
			bool enabled = ClassroomReady && !classroom.DebugFreezeTrickCount && IsFinite(trickDelta) && classroom.StudentTargetScore > 0f;
			ActionButton("应用", "负数扣除，最低归零；达到上限会触发学生胜利。", enabled, () => ChangeTrick(classroom, Mathf.Max(0f, classroom.currentTrickCount + trickDelta)));
		}
		EndSection();
	}

	private void DrawQuickEnd(ClassroomManager classroom)
	{
		BeginSection("结束本局");
		endReason = DebugPanelGUI.Popup("结束方式", endReason, EndReasons);
		bool enabled = ClassroomReady && classroom.curState == EClassroomState.Classing && classroom.classing && (endReason != 2 || !classroom.DebugFreezeTrickCount);
		ActionButton("执行结束", "走真实胜利判定并同步结算，可能写入统计。抓齐学生需要空闲老师和足够的罚站柱。", enabled, () =>
		{
			switch (endReason)
			{
			case 0:
				classroom.DebugPauseCountdown = false;
				classroom.SetDebugCountdownRemaining(0f);
				return "倒计时已耗尽，等待下一次游戏更新结算。";
			case 1:
				return CaptureAllStudents();
			default:
				if (classroom.StudentTargetScore <= 0f)
				{
					throw new InvalidOperationException("捣蛋目标尚未就绪。");
				}
				return ChangeTrick(classroom, classroom.StudentTargetScore);
			}
		});
		EndSection();
	}

	private static string CaptureAllStudents()
	{
		if (!ClassroomReady || !NetRuntime.IsServer || MonoSingletonT<ClassroomManager>.Instance.curState != EClassroomState.Classing)
		{
			throw new InvalidOperationException("仅房主可在正式上课期间模拟抓齐学生。");
		}
		List<Unit> source = MonoSingletonT<UnitManager>.Instance.playerList.Where((Unit unit3) => unit3?.isPlayer ?? false).ToList();
		List<Unit> list = source.Where((Unit unit3) => unit3.IsStudent).ToList();
		if (list.Count == 0)
		{
			throw new InvalidOperationException("当前没有真人学生，不能触发抓齐胜利。");
		}
		List<Unit> list2 = list.Where((Unit unit3) => unit3.CurState() != 103).ToList();
		if (list2.Count == 0)
		{
			MonoSingletonT<ClassroomManager>.Instance.CheckIfAllStudengPunished();
			return "所有真人学生已在罚站，已重新请求正常抓齐判定（约 0.5 秒后结算）。";
		}
		Unit unit = source.FirstOrDefault((Unit unit3) => unit3.IsTeacher && unit3.isActived && !unit3.IsDead && !unit3.IsStun && unit3.model != null && unit3.transform != null && unit3.GetPartRoot(EUnitPartType.Part1) != null && unit3.GetComponent<CatchComponent>() != null && unit3.CurrentCatchUnit == null);
		if (unit == null)
		{
			throw new InvalidOperationException("需要一位模型已加载、未眩晕且未抱着学生的真人老师。");
		}
		foreach (Unit item in list2)
		{
			BeCatchedComponent component = item.GetComponent<BeCatchedComponent>();
			if (!item.isActived || item.IsDead || item.IsStun || item.model == null || item.transform == null || component == null || component.catcher != null || item.GetComponent<FsmComponent>() == null)
			{
				throw new InvalidOperationException($"学生 UID={item.UID} 尚未就绪、正在眩晕或已被抱住，请先恢复 / 释放。");
			}
		}
		List<Unit> list3 = (from unit3 in AllUnits()
			where unit3.isActived && unit3.model != null && unit3.transform != null && unit3.GetPartRoot(EUnitPartType.Part1) != null && unit3.GetComponent<PunishPillarComponent>() != null && unit3.GetComponent<PunishPillarComponent>().bindStudent == null
			select unit3).ToList();
		if (list3.Count < list2.Count)
		{
			throw new InvalidOperationException($"空闲罚站柱不足：需要 {list2.Count} 个，当前 {list3.Count} 个；未执行抓取。");
		}
		SkillMessageHandler skillMessageHandler = MonoSingletonT<RoomManager>.Instance.GetSkillMessageHandler();
		NetworkConnectionToClient connectByPlayerUID = MonoSingletonT<RoomManager>.Instance.GetConnectByPlayerUID(MonoSingletonT<UnitManager>.Instance.localPlayerUID);
		int num = 0;
		foreach (Unit item2 in list2)
		{
			skillMessageHandler.OnUseSkillMessageRequest(connectByPlayerUID, new UseSkillMessageRequest_C2S
			{
				skillID = 3,
				userUID = unit.UID,
				targetUID = item2.UID
			});
			Unit unit2 = list3[num];
			skillMessageHandler.OnTeacherBindStudentMessageRequest(connectByPlayerUID, new TeacherBindStudentMessageRequest_C2S
			{
				teacherUID = unit.UID,
				studentUID = item2.UID,
				pillarUID = unit2.UID
			});
			if (unit2.GetComponent<PunishPillarComponent>().bindStudent != item2)
			{
				throw new InvalidOperationException($"已绑定 {num}/{list2.Count} 名学生，UID={item2.UID} 绑定失败，请检查当前状态。");
			}
			num++;
		}
		MonoSingletonT<ClassroomManager>.Instance.CheckIfAllStudengPunished();
		return $"已通过抓取 / 绑柱消息绑定 {num} 名真人学生并同步全房间；等待状态同步及正常抓齐判定（约 0.5 秒）。";
	}

	private void DrawCountdown(ClassroomManager classroom)
	{
		BeginSection("倒计时");
		bool flag = ClassroomReady && (classroom.preparing || classroom.classing || classroom.finishing);
		using (new DebugPanelGUI.DisabledScope(!flag))
		{
			bool flag2 = DebugPanelGUI.ToggleLeft("暂停计时", classroom != null && classroom.DebugPauseCountdown);
			if (classroom != null && flag2 != classroom.DebugPauseCountdown)
			{
				classroom.DebugPauseCountdown = flag2;
				pausedClassroom = (flag2 ? classroom : null);
				feedback = (flag2 ? "课堂倒计时已暂停。" : "课堂倒计时已继续。");
				feedbackType = DebugPanelMessageType.Info;
			}
		}
		using (new DebugPanelGUI.HorizontalScope())
		{
			countdownSeconds = DebugPanelGUI.FloatField("剩余秒数", countdownSeconds);
			ActionButton("设置", "同步全房间的当前阶段剩余秒数。关闭面板时解除暂停。", flag && IsFinite(countdownSeconds) && countdownSeconds >= 0f, () => SetCountdown(classroom, countdownSeconds));
		}
		EndSection();
	}

	private static string SetCountdown(ClassroomManager classroom, float seconds)
	{
		if (!ClassroomReady || !IsFinite(seconds) || seconds < 0f || (!classroom.preparing && !classroom.classing && !classroom.finishing))
		{
			throw new InvalidOperationException("当前没有有效倒计时。");
		}
		classroom.SetDebugCountdownRemaining(seconds);
		return $"当前倒计时已设为 {seconds:F1} 秒。";
	}

	private void DrawStateButton(string label, EClassroomState state)
	{
		ActionButton(label, "跳转阶段并同步房间；重复点击会重置计时，不分配老师或传送玩家。", ClassroomReady, () =>
		{
			ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
			if (instance.curState == state)
			{
				float debugCountdownRemaining = ((state == EClassroomState.Prepare) ? ConfigManager.LevelSceneSetting.maxPrepareTimeCount : instance.ClassDuration);
				instance.SetDebugCountdownRemaining(debugCountdownRemaining);
				return $"已重置 {state} 阶段倒计时。";
			}
			instance.ChangeState(state);
			return $"课堂已切换到 {state}。";
		});
	}

	private static string ChangeTrick(ClassroomManager classroom, float target)
	{
		if (!IsFinite(target))
		{
			throw new ArgumentException("捣蛋值必须为有限数值。");
		}
		classroom.AddTrickCount(MonoSingletonT<UnitManager>.Instance.localPlayerUID, target - classroom.currentTrickCount, applyScoreMultiplier: false);
		return $"捣蛋值指令已执行，当前值 {classroom.currentTrickCount:F1}。";
	}

	private void DrawNPCs()
	{
		List<Unit> list = panelNpcs;
		CollectUnits(list, (Unit unit) => unit.GetComponent<StudentNPCComponent>() != null);
		BeginSection("NPC");
		int num = list.Count((Unit unit) => unit.GetComponent<StudentNPCComponent>().IsSitting);
		int num2 = list.Count((Unit unit) => unit.GetComponent<StudentNPCComponent>().CurrentBehavior != null);
		DebugPanelGUI.LabelField($"总数 {list.Count}    已就座 {num}    行为中 {num2}");
		using (new DebugPanelGUI.DisabledScope(!Application.isPlaying))
		{
			bool flag = DebugPanelGUI.ToggleLeft("显示状态文字", StudentNPCComponent.IsStateDebugVisible);
			if (flag != StudentNPCComponent.IsStateDebugVisible)
			{
				StudentNPCComponent.SetStateDebugVisible(flag);
			}
		}
		ActionButton("所有 NPC 回座位", "为未分配座位的 NPC 安排座位；包含 0–5 秒随机延迟。", RoomReady && MonoSingletonT<StudentNPCManager>.IsSingletonActive() && list.Count > 0, () =>
		{
			MonoSingletonT<StudentNPCManager>.Instance.ReturnToSeats();
			return "已请求分配座位；已分配座位的 NPC 会跳过，请观察就座数量。";
		});
		EndSection();
	}

	private void DrawStudentEatAudio()
	{
		List<Unit> list = npcStudents;
		list.Clear();
		foreach (Unit panelNpc in panelNpcs)
		{
			if (panelNpc.IsStudent)
			{
				list.Add(panelNpc);
			}
		}
		BeginSection("音效");
		if (list.Count == 0)
		{
			DebugPanelGUI.HelpBox("暂无 NPC。", DebugPanelMessageType.Info);
			EndSection();
			return;
		}
		int num = list.FindIndex((Unit unit) => unit.UID == eatAudioStudentUID);
		if (num < 0)
		{
			num = 0;
		}
		string[] options = list.Select((Unit unit) => string.Format("{0} · UID {1}", unit.UnitTable?.Name ?? "Student", unit.UID)).ToArray();
		num = DebugPanelGUI.Popup("目标", num, options);
		Unit student = list[num];
		eatAudioStudentUID = student.UID;
		ActionButton("播放 Eat 音效", "在所选 student 的世界坐标播放 StudentEat_sfx（3D）。", Application.isPlaying && MonoSingletonT<AudioManager>.IsSingletonActive(), () =>
		{
			MonoSingletonT<AudioManager>.Instance.PlayOneShot(AudioEvents.sfx_StudentEat_sfx, student.Position);
			student.GetComponent<StudentNPCComponent>().ShowStateDebugText("eat audio", 2f);
			return string.Format("已在 {0}（UID {1}）位置播放 Eat 3D 音效。", student.UnitTable?.Name ?? "Student", student.UID);
		});
		EndSection();
	}

	private void DrawTeacher()
	{
		BeginSection("学生搞笑盾牌测试");
		Unit localPlayer = LocalPlayer;
		BeCatchedComponent beCatchedComponent = ((localPlayer != null && localPlayer.IsStudent) ? LocalPlayer.GetComponent<BeCatchedComponent>() : null);
		using (new DebugPanelGUI.DisabledScope(beCatchedComponent == null))
		{
			bool flag = DebugPanelGUI.ToggleLeft("测试抓 NPC 当盾牌", beCatchedComponent?.DebugNpcShieldEnabled ?? false);
			if (beCatchedComponent != null && flag != beCatchedComponent.DebugNpcShieldEnabled)
			{
				beCatchedComponent.DebugNpcShieldEnabled = flag;
				if (!flag && beCatchedComponent.ShieldTarget != null)
				{
					beCatchedComponent.RequestNpcShield(beCatchedComponent.ShieldTarget, release: true);
				}
			}
		}
		DebugPanelGUI.LabelField("学生瞄准 NPC 按 E 抓起，仅按 Q 主动放下；持盾时按 E 不放下。趴下自动横放，站起恢复竖放。关闭面板后仍可测试。", DebugPanelStyles.wordWrappedMiniLabel);
		EndSection();
		BeginSection("老师体力");
		if (!LocalTeacher)
		{
			DebugPanelGUI.LabelField("仅本机老师可用。", DebugPanelStyles.miniLabel);
		}
		SkillComponent skill = (LocalTeacher ? LocalPlayer.GetComponent<SkillComponent>() : null);
		using (new DebugPanelGUI.DisabledScope(!LocalTeacher))
		{
			bool flag2 = DebugPanelGUI.ToggleLeft("无限体力", skill != null && skill.DebugInfiniteEnergy);
			if (skill != null && flag2 != skill.DebugInfiniteEnergy)
			{
				skill.DebugInfiniteEnergy = flag2;
				infiniteEnergyTarget = (flag2 ? skill : null);
				if (flag2)
				{
					SetEnergy(ConfigManager.TeacherSetting.maxSkillEnergy);
				}
				feedback = (flag2 ? "无限体力已开启，关闭面板或退出游戏后解除。" : "无限体力已关闭。");
				feedbackType = DebugPanelMessageType.Info;
			}
			bool flag3 = DebugPanelGUI.ToggleLeft("右键无冷却（无限 CD）", skill != null && skill.DebugRightSkillNoCooldown);
			if (skill != null && flag3 != skill.DebugRightSkillNoCooldown)
			{
				skill.DebugRightSkillNoCooldown = flag3;
				feedback = (flag3 ? "右键无冷却已开启，当前 CD 已清空；关闭面板后仍生效。" : "右键已恢复正常冷却。");
				feedbackType = DebugPanelMessageType.Info;
			}
		}
		if (skill != null)
		{
			DebugPanelGUI.ProgressBar(Mathf.Clamp01(skill.currentSkillEnergy / ConfigManager.TeacherSetting.maxSkillEnergy), $"体力 {skill.currentSkillEnergy:F1} / {ConfigManager.TeacherSetting.maxSkillEnergy:F0}");
		}
		using (new DebugPanelGUI.HorizontalScope())
		{
			energyAmount = DebugPanelGUI.FloatField("目标体力", energyAmount);
			ActionButton("设置", "设置绝对体力值：0 清空，100 回满。", LocalTeacher && IsFinite(energyAmount) && energyAmount >= 0f && energyAmount <= ConfigManager.TeacherSetting.maxSkillEnergy, () => SetEnergy(energyAmount));
		}
		ActionButton("清空体力", "关闭无限体力并清空老师体力，走正常的虚弱特效触发流程。", LocalTeacher, () =>
		{
			skill.DebugInfiniteEnergy = false;
			infiniteEnergyTarget = null;
			return SetEnergy(0f);
		});
		EndSection();
	}

	private static string SetEnergy(float target)
	{
		if (!LocalTeacher || !IsFinite(target))
		{
			throw new InvalidOperationException("老师或体力参数无效。");
		}
		SkillComponent component = LocalPlayer.GetComponent<SkillComponent>();
		component.AddSkillEnergy(Mathf.Clamp(target, 0f, ConfigManager.TeacherSetting.maxSkillEnergy) - component.currentSkillEnergy);
		return $"老师体力已更新为 {component.currentSkillEnergy:F1}。";
	}

	private static void CollectUnits(List<Unit> results, Func<Unit, bool> matches)
	{
		results.Clear();
		if (!Application.isPlaying || !MonoSingletonT<UnitManager>.IsSingletonActive() || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return;
		}
		foreach (Unit value in MonoSingletonT<UnitManager>.Instance.unitsDict.Values)
		{
			if (value != null && !value.IsDead && matches(value))
			{
				results.Add(value);
			}
		}
		results.Sort((Unit a, Unit b) => a.UID.CompareTo(b.UID));
	}

	private void DrawTasks()
	{
		BeginSection("教学任务");
		CollectUnits(tasks, IsTeachingTask);
		int num = tasks.FindIndex((Unit unit2) => unit2.UID == taskUID);
		string[] options = new string[1] { "当前准星目标" }.Concat(tasks.Select((Unit unit2) => $"{TaskName(unit2)} · {unit2.UnitTable?.Name} · UID {unit2.UID}")).ToArray();
		int num2 = DebugPanelGUI.Popup("目标", num + 1, options);
		taskUID = ((num2 > 0) ? tasks[num2 - 1].UID : 0);
		Unit unit = LocalPlayer?.GetComponent<TargetComponent>()?.curSelectTarget;
		Unit task = ((num2 > 0) ? tasks[num2 - 1] : (IsTeachingTask(unit) ? unit : null));
		BlackBoardComponent board = task?.GetComponent<BlackBoardComponent>();
		TeachingPlanComponent plan = task?.GetComponent<TeachingPlanComponent>();
		if (task != null)
		{
			float b = ((board != null) ? board.coolDown : plan.coolDown);
			float num3 = ((board != null) ? board.useTimeCount : plan.useTimeCount);
			float num4 = ((board != null) ? ConfigManager.LevelInteractionSetting.blackboardHoldTime : plan.config.holdTime);
			DebugPanelGUI.LabelField("进度 / 冷却", $"{num3:F1} / {num4:F1}s · 冷却 {Mathf.Max(0f, b):F1}s");
		}
		using (new DebugPanelGUI.HorizontalScope())
		{
			ActionButton("完成", "跳过耗时及冷却，执行完成奖励、冷却重置和交互清理。", LocalTeacher && task != null, () => CompleteTask(task));
			ActionButton("清冷却", "立即允许再次交互，不发放奖励。", LocalTeacher && task != null, () =>
			{
				if (board != null)
				{
					board.coolDown = 0f;
				}
				else
				{
					plan.coolDown = 0f;
				}
				return TaskName(task) + "冷却已清除。";
			});
		}
		EndSection();
	}

	private static bool IsTeachingTask(Unit unit)
	{
		if (unit != null && !unit.IsDead)
		{
			if (!(unit.GetComponent<BlackBoardComponent>()?.config != null))
			{
				return unit.GetComponent<TeachingPlanComponent>()?.config != null;
			}
			return true;
		}
		return false;
	}

	private static string TaskName(Unit unit)
	{
		if (unit.GetComponent<BlackBoardComponent>() == null)
		{
			return "读教案";
		}
		return "写板书";
	}

	private static string CompleteTask(Unit unit)
	{
		if (!LocalTeacher || !IsTeachingTask(unit))
		{
			throw new InvalidOperationException("教学任务已失效。");
		}
		BlackBoardComponent component = unit.GetComponent<BlackBoardComponent>();
		if (component != null)
		{
			component.UseSuccess();
		}
		else
		{
			unit.GetComponent<TeachingPlanComponent>().UseSuccess();
		}
		MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		return "已完成" + TaskName(unit) + "，奖励已发放并进入正常冷却。";
	}

	private void DrawSpecialItems()
	{
		BeginSection("特殊道具 · 地面生成");
		if (!RoomReady)
		{
			DebugPanelGUI.HelpBox("仅房主可生成。", DebugPanelMessageType.Info);
		}
		List<cfg.Unit> specialItemConfigs = DebugPanelTests.GetSpecialItemConfigs(handOnly: false);
		if (specialItemConfigs.Count == 0)
		{
			DebugPanelGUI.HelpBox("特殊道具配置尚未加载。", DebugPanelMessageType.Info);
			EndSection();
			return;
		}
		int b = specialItemConfigs.FindIndex((cfg.Unit config) => config.Id == spawnItemID);
		b = DebugPanelGUI.Popup("道具种类", Mathf.Max(0, b), specialItemConfigs.Select((cfg.Unit config) => $"{config.Name} · {config.Id}").ToArray());
		spawnItemID = specialItemConfigs[b].Id;
		spawnCount = DebugPanelGUI.IntSlider("生成数量", spawnCount, 1, 10);
		using (new DebugPanelGUI.DisabledScope(!RoomReady || LocalPlayer?.transform == null || spawning))
		{
			if (GUILayout.Button(new GUIContent(spawning ? "生成中…" : "生成", "在玩家前方地面生成，并同步房间。"), GUILayout.Height(27f)))
			{
				SpawnSpecialItemAsync(spawnItemID, spawnCount).Forget();
			}
		}
		EndSection();
	}

	private async UniTaskVoid SpawnSpecialItemAsync(int id, int count)
	{
		if (spawning || !RoomReady || LocalPlayer?.transform == null)
		{
			return;
		}
		spawning = true;
		CancellationTokenSource cancellation = (spawnCancellation = new CancellationTokenSource());
		Unit player = LocalPlayer;
		ulong uid = player.UID;
		int completed = 0;
		try
		{
			List<Vector3> list = new List<Vector3>();
			Vector3 vector5 = Vector3.ProjectOnPlane(player.transform.forward, Vector3.up).normalized;
			if (vector5.sqrMagnitude < 0.01f)
			{
				vector5 = Vector3.forward;
			}
			Vector3 vector6 = Vector3.Cross(Vector3.up, vector5);
			int num = Mathf.Min(count, 3);
			for (int i = 0; i < count; i++)
			{
				if (!Physics.Raycast(player.Position + vector5 * (0.8f + (float)(i / num) * 0.45f) + vector6 * (((float)(i % num) - (float)(num - 1) * 0.5f) * 0.45f) + Vector3.up * 1.5f, Vector3.down, out var hitInfo, 5f, ConstantDefine.GroundLayerMask, QueryTriggerInteraction.Ignore) || Vector3.Dot(hitInfo.normal, Vector3.up) < 0.7f)
				{
					throw new InvalidOperationException("玩家前方没有可放置的地面，请换一个空旷位置。");
				}
				list.Add(hitInfo.point + Vector3.up * 0.08f);
			}
			feedback = "正在创建特殊道具并加载模型…";
			feedbackType = DebugPanelMessageType.Info;
			foreach (Vector3 item2 in list)
			{
				cancellation.Token.ThrowIfCancellationRequested();
				if (!RoomReady || LocalPlayer != player || player.UID != uid || player.IsDead)
				{
					throw new InvalidOperationException("房间或玩家已切换，已停止后续生成。");
				}
				Unit item = MonoSingletonT<UnitManager>.Instance.CreateCommonUnitDirectly(id, item2);
				if (item == null)
				{
					throw new InvalidOperationException("道具单位创建失败。");
				}
				await item.GetComponent<ModelComponent>().LoadModel(fromPool: true).AttachExternalCancellation(cancellation.Token);
				if (!RoomReady || item.IsDead || item.model == null)
				{
					throw new InvalidOperationException($"道具 {item.UID} 模型未就绪，请检查资源加载错误。");
				}
				completed++;
			}
			feedback = $"已生成 {completed} 个 {Tables.TbUnit.Get(id).Name}，可在玩家前方拾取。";
		}
		catch (OperationCanceledException)
		{
		}
		catch (Exception ex2)
		{
			feedback = $"已完成 {completed}/{count} 个。{ex2.Message}";
			feedbackType = DebugPanelMessageType.Error;
			UnityEngine.Debug.LogException(ex2);
		}
		finally
		{
			if (spawnCancellation == cancellation)
			{
				spawnCancellation = null;
				spawning = false;
			}
			cancellation.Dispose();
		}
	}

	private static List<Unit> AllUnits()
	{
		if (!Application.isPlaying || !MonoSingletonT<UnitManager>.IsSingletonActive() || MonoSingletonT<UnitManager>.Instance.unitsDict == null)
		{
			return new List<Unit>();
		}
		return (from unit in MonoSingletonT<UnitManager>.Instance.unitsDict.Values
			where unit != null && !unit.IsDead
			orderby unit.UID
			select unit).ToList();
	}

	private static bool IsFinite(float value)
	{
		if (!float.IsNaN(value))
		{
			return !float.IsInfinity(value);
		}
		return false;
	}
}
