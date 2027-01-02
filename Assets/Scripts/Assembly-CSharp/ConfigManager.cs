using System;
using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using UnityEngine;
using WorstClassEver.Modding;
using cfg;
using libx;

public class ConfigManager : SingletonT<ConfigManager>
{
	private static readonly GameplayProbe.Group LoadSettingSamples = new GameplayProbe.Group("Config.Resources.Load.");

	private const string CFG_PATH = "Assets/Pack/Data/Config/{0}.json";

	private static readonly Dictionary<Type, ScriptableObject> settingCache = new Dictionary<Type, ScriptableObject>();

	private const string DoodleBrushPath = "Config/DoodleBrushSettings";

	private static ResourceRequest pendingDoodleBrush;

	public static GameSetting GameSetting
	{
		get
		{
			if (Application.isPlaying && Tables.TbGameSetting != null)
			{
				return Tables.TbGameSetting.Data;
			}
			throw new InvalidOperationException("GameSetting JSON must be loaded before gameplay settings are read.");
		}
	}

	public static MovementSetting MovementSetting => LoadSetting<MovementSetting>("Config/MovementSetting");

	public static BusStudentSlopeSetting BusStudentSlopeSetting => LoadSetting<BusStudentSlopeSetting>("Config/BusStudentSlopeSetting", useDefault: false, required: false);

	public static PlayerEffectSetting PlayerEffectSetting => LoadSetting<PlayerEffectSetting>("Config/PlayerEffectSetting");

	public static SprintSetting SprintSetting => LoadSetting<SprintSetting>("Config/SprintSetting");

	public static TeacherSetting TeacherSetting => LoadSetting<TeacherSetting>("Config/TeacherSetting");

	public static WeaponEffectSetting WeaponEffectSetting => LoadSetting<WeaponEffectSetting>("Config/WeaponEffectSetting");

	public static CombatFeedbackSetting CombatFeedbackSetting => LoadSetting<CombatFeedbackSetting>("Config/CombatFeedbackSetting");

	public static RadioExerciseShakeSetting RadioExerciseShakeSetting => LoadSetting<RadioExerciseShakeSetting>("Config/RadioExerciseShakeSetting");

	public static LevelSceneSetting LevelSceneSetting => LoadSetting<LevelSceneSetting>("Config/LevelSceneSetting");

	public static LevelInteractionSetting LevelInteractionSetting => LoadSetting<LevelInteractionSetting>("Config/LevelInteractionSetting");

	public static NpcReleaseSetting NpcReleaseSetting => LoadSetting<NpcReleaseSetting>("Config/NpcReleaseSetting");

	public static NpcLookSetting NpcLookSetting => LoadSetting<NpcLookSetting>("Config/NpcLookSetting");

	public static PlayerSetting PlayerSetting
	{
		get
		{
			if (!(GameRoot.Inst != null) || !(GameRoot.Inst.playerSetting != null))
			{
				return LoadSetting<PlayerSetting>("Config/PlayerSetting");
			}
			return GameRoot.Inst.playerSetting;
		}
	}

	public static RadioExerciseSetting RadioExerciseSetting
	{
		get
		{
			if (!(GameRoot.Inst != null) || !(GameRoot.Inst.radioExerciseSetting != null))
			{
				return LoadSetting<RadioExerciseSetting>("Config/RadioExerciseSetting");
			}
			return GameRoot.Inst.radioExerciseSetting;
		}
	}

	public static RoomRuleConfig RoomRuleConfig
	{
		get
		{
			if (!(GameRoot.Inst != null) || !(GameRoot.Inst.RoomRuleConfig != null))
			{
				return LoadSetting<RoomRuleConfig>("Config/RoomRuleConfig");
			}
			return GameRoot.Inst.RoomRuleConfig;
		}
	}

	public static TaserSettings TaserSetting => LoadSetting<TaserSettings>("Config/TaserSettings", useDefault: true);

	public static ThrowTrajectorySettings ThrowTrajectorySetting => LoadSetting<ThrowTrajectorySettings>("Config/ThrowTrajectorySettings", useDefault: false, required: false);

	public static BedCameraSettings BedCameraSetting => LoadSetting<BedCameraSettings>("Config/BedCameraSettings");

	public static DoodleBrushSettings DoodleBrushSetting => LoadSetting<DoodleBrushSettings>("Config/DoodleBrushSettings");

	internal static async UniTask PreloadDoodleBrushAsync()
	{
		Type type = typeof(DoodleBrushSettings);
		if (settingCache.TryGetValue(type, out var value) && value != null)
		{
			return;
		}
		ResourceRequest request = pendingDoodleBrush ?? (pendingDoodleBrush = Resources.LoadAsync<DoodleBrushSettings>("Config/DoodleBrushSettings"));
		try
		{
			DoodleBrushSettings doodleBrushSettings = (DoodleBrushSettings)(await request);
			if (doodleBrushSettings == null)
			{
				doodleBrushSettings = PortConfigBundle.Load<DoodleBrushSettings>("DoodleBrushSettings");
			}
			if (doodleBrushSettings == null)
			{
				// 资源缺失时退回类型默认值并记录错误，避免加载流程被异常中断导致「进入场景失败」
				doodleBrushSettings = ScriptableObject.CreateInstance<DoodleBrushSettings>();
				doodleBrushSettings.hideFlags = HideFlags.HideAndDontSave;
				Debug.LogError("[Port] 缺少配置资源 Resources/Config/DoodleBrushSettings，已使用默认值");
			}
			settingCache[type] = doodleBrushSettings;
		}
		finally
		{
			if (pendingDoodleBrush == request)
			{
				pendingDoodleBrush = null;
			}
		}
	}

	private static T LoadSetting<T>(string path, bool useDefault = false, bool required = true) where T : ScriptableObject
	{
		if (settingCache.TryGetValue(typeof(T), out var value) && value != null)
		{
			return (T)value;
		}
		T val;
		using (LoadSettingSamples.Begin(typeof(T)))
		{
			val = Resources.Load<T>(path);
		}
		if ((val == null) & useDefault)
		{
			val = ScriptableObject.CreateInstance<T>();
			val.hideFlags = HideFlags.HideAndDontSave;
		}
		if (val == null)
		{
			// Android 构建的 Resources 索引会漏掉部分 Config 资产，改从独立配置包按资产名读取
			string name = path.Substring(path.LastIndexOf('/') + 1);
			val = PortConfigBundle.Load<T>(name);
		}
		if (val == null)
		{
			if (required)
			{
				// 移植版：配置资源仍缺失时退回类型默认值（与代码内字段初始值一致）并记录错误，
				// 不再抛异常中断场景加载（原版会直接「进入场景失败」）。
				val = ScriptableObject.CreateInstance<T>();
				val.hideFlags = HideFlags.HideAndDontSave;
				Debug.LogError("[Port] 缺少配置资源 Resources/" + path + "，已使用默认值");
			}
			else
			{
				return null;
			}
		}
		settingCache[typeof(T)] = val;
		return val;
	}

	protected override void OnInit()
	{
		base.OnInit();
		LoadAllCfgs();
	}

	private void LoadAllCfgs()
	{
		new Tables(Load);
		StudentItemWeights.PrepareSettings(Tables.TbGameSetting.Data);
		RandomUtil.PrepareFixedWeights(Tables.TbRandomPool);
	}

	private JSONNode Load(string cfgName)
	{
		string logicalPath = $"Assets/Pack/Data/Config/{cfgName}.json";
		if (ModRuntime.TryReadJsonOverride(logicalPath, out var text, out var _))
		{
			return JSON.Parse(text);
		}
		string text2 = ReadBaseJson(logicalPath);
		if (text2 == null)
		{
			DebugUtil.LogE("Load Cfg Failed:" + cfgName);
			return null;
		}
		return JSON.Parse(text2);
	}

	internal static string ReadBaseJson(string logicalPath)
	{
		AssetRequest assetRequest = null;
		using (zstring.Block())
		{
			assetRequest = AssetsMgr.Load<TextAsset>(logicalPath);
		}
		try
		{
			return (assetRequest.asset as TextAsset)?.text;
		}
		finally
		{
			AssetsMgr.Unload(assetRequest);
		}
	}
}
