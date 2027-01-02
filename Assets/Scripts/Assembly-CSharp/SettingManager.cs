using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

public class SettingManager : SingletonT<SettingManager>
{
	private const string SETTING_DATA_KEY = "pp_settingKey_{0}";

	internal const float DefaultLookSensitivity = 1.5f;

	internal const float LeftStickDefaultPercent = 2f;

	internal const float RightStickDefaultPercent = 1f;

	private const float LegacyControllerLookScale = 3.3333333f;

	private const float PreviousControllerLookScale = 4.444444f;

	internal const float ControllerLookScale = 2.9629629f;

	private const string ControllerSensitivityKey = "pp_controllerSensitivity_v2";

	private readonly List<string> mMicrophoneDevices = new List<string>();

	public static readonly List<string> languageType = new List<string>
	{
		"UI_Setting_Language_SimplifiedChinese", "UI_Setting_Language_English", "UI_Setting_Language_Japanese", "UI_Setting_Language_Korean", "UI_Setting_Language_Russian", "UI_Setting_Language_French", "UI_Setting_Language_German", "UI_Setting_Language_TraditionalChinese", "UI_Setting_Language_Vietnamese", "UI_Setting_Language_Indonesian",
		"UI_Setting_Language_Thai", "UI_Setting_Language_Malay", "UI_Setting_Language_Filipino", "UI_Setting_Language_Hindi", "UI_Setting_Language_SpanishSpain", "UI_Setting_Language_PortugueseBrazil", "UI_Setting_Language_Polish", "UI_Setting_Language_Italian", "UI_Setting_Language_SpanishLatinAmerica", "UI_Setting_Language_Ukrainian"
	};

	public static readonly List<string> commonType = new List<string> { "UI_Setting_p_commonType_close", "UI_Setting_p_commonType_open" };

	public static readonly List<string> gamepadSprintModes = new List<string> { "Unit_Interact_Press", "Item_ShortChut_Press" };

	public static readonly List<string> antiAliasingType = new List<string> { "UI_Setting_VoiceOutput_Headphones", "TAA" };

	public static readonly List<string> microActiveStateType = new List<string> { "UI_Setting_p_microActiveStateType_hold", "UI_Setting_p_microActiveStateType_aways" };

	public static readonly List<string> echoCancellationType = new List<string> { "UI_Setting_VoiceOutput_Headphones", "UI_Setting_VoiceOutput_Auto" };

	public static readonly List<string> windowsType = new List<string> { "UI_Setting_p_windowsType_window", "UI_Setting_p_windowsType_max", "UI_Setting_p_windowsType_maxwindow" };

	public static readonly List<string> resolutionType = new List<string> { "3840x2160", "2560x1440", "1920x1080", "1600x900", "1280x720" };

	public static readonly List<string> commonQualityType = new List<string> { "UI_Setting_p_commonQualityType_high", "UI_Setting_p_commonQualityType_middle", "UI_Setting_p_commonQualityType_low" };

	public static readonly List<string> frameQualityType = new List<string> { "UI_Setting_p_frameQualityType_custom", "UI_Setting_p_frameQualityType_high", "UI_Setting_p_frameQualityType_middle", "UI_Setting_p_frameQualityType_low" };

	public Dictionary<ESettingType, string> updatingDict = new Dictionary<ESettingType, string>();

	public Dictionary<string, string> settingCache = new Dictionary<string, string>();

	private UniversalRenderPipelineAsset runtimeURP;

	private bool taaEnabled = false;

	public float postProcessWeight = 1f;

	public static bool BlurPlayerNames { get; private set; }

	public static bool HoldGamepadSprint { get; private set; }

	public static bool CameraMotionEnabled { get; private set; } = true;

	internal static bool IsStickDeadZone(ESettingType type)
	{
		if (type != ESettingType.LeftStickDeadZone)
		{
			return type == ESettingType.RightStickDeadZone;
		}
		return true;
	}

	internal static bool TryReadStickDeadZone(ESettingType type, out float percent)
	{
		if (float.TryParse(PlayerPrefs.GetString(string.Format(CultureInfo.InvariantCulture, "pp_settingKey_{0}", (int)type)), NumberStyles.Float, CultureInfo.InvariantCulture, out percent) && !float.IsNaN(percent) && !float.IsInfinity(percent))
		{
			percent = Mathf.Clamp(percent, 0.1f, 10f);
			return true;
		}
		percent = ((type == ESettingType.LeftStickDeadZone) ? 2f : 1f);
		return false;
	}

	protected override void OnInit()
	{
		base.OnInit();
		InitSetting();
	}

	private string GetKeyName(ESettingType type)
	{
		if (type == ESettingType.ControllerSensitivity)
		{
			return "pp_controllerSensitivity_v2";
		}
		using (zstring.Block())
		{
			return zstring.Format("pp_settingKey_{0}", (int)type).Intern();
		}
	}

	public string GetSetting(ESettingType type)
	{
		string keyName = GetKeyName(type);
		if (settingCache.TryGetValue(keyName, out var value) && !string.IsNullOrEmpty(value))
		{
			string text = NormalizeNumericSetting(type, value);
			if (text != value)
			{
				SetSetting(type, text);
			}
			return text;
		}
		string text2 = PlayerPrefs.GetString(keyName);
		if (string.IsNullOrEmpty(text2))
		{
			if (IsStickDeadZone(type))
			{
				TryReadStickDeadZone(type, out var percent);
				if (MonoSingletonT<InputManager>.IsSingletonActive())
				{
					percent = MonoSingletonT<InputManager>.Instance.GetCurrentStickDeadZonePercent(type, percent);
				}
				return percent.ToString("F2", CultureInfo.InvariantCulture);
			}
			text2 = ((type == ESettingType.ControllerSensitivity) ? MigrateControllerSensitivity() : SetAsDefault(type));
		}
		string text3 = NormalizeNumericSetting(type, text2);
		if (text3 != text2)
		{
			SetSetting(type, text3);
		}
		text2 = text3;
		settingCache.SetKeyValue(keyName, text2);
		return text2;
	}

	private string MigrateControllerSensitivity()
	{
		string key = string.Format(CultureInfo.InvariantCulture, "pp_settingKey_{0}", 3);
		float num = 1.5f;
		if (float.TryParse(PlayerPrefs.GetString(key), NumberStyles.Float, CultureInfo.InvariantCulture, out var result) && !float.IsNaN(result) && !float.IsInfinity(result) && result != 1.5f)
		{
			num = Mathf.Clamp(result / 3.3333333f, 0f, 10f);
		}
		string text = num.ToString("0.00#", CultureInfo.InvariantCulture);
		SetSetting(ESettingType.ControllerSensitivity, text);
		return text;
	}

	private string NormalizeNumericSetting(ESettingType type, string value)
	{
		switch (type)
		{
		case ESettingType.GamepadSprintMode:
		case ESettingType.BlurPlayerNames:
		case ESettingType.EchoCancellation:
			if (!(value == "1"))
			{
				return "0";
			}
			return "1";
		case ESettingType.AntiAliasing:
			return "0";   // Android 移植：关闭 TAA（移动端 GLES3 开销过高）
		default:
			return value;
		case ESettingType.FOV:
		case ESettingType.MouseSensitivity:
		case ESettingType.ControllerSensitivity:
		case ESettingType.LeftStickDeadZone:
		case ESettingType.RightStickDeadZone:
		case ESettingType.MaxFrame:
		case ESettingType.RenderScale:
		case ESettingType.MicroEnhanced:
		case ESettingType.MainSound:
		case ESettingType.EffectSound:
		case ESettingType.MusicSound:
		case ESettingType.VoiceSound:
		{
			if (!float.TryParse(value, NumberStyles.Float, CultureInfo.InvariantCulture, out var result) || float.IsNaN(result) || float.IsInfinity(result))
			{
				return SetAsDefault(type);
			}
			if (IsStickDeadZone(type))
			{
				return Mathf.Clamp(result, 0.1f, 10f).ToString("F2", CultureInfo.InvariantCulture);
			}
			if (type == ESettingType.MouseSensitivity || type == ESettingType.ControllerSensitivity)
			{
				if (result < 0f)
				{
					return "0.00";
				}
				if (result > 10f)
				{
					return "10.00";
				}
			}
			return type switch
			{
				ESettingType.MaxFrame => Mathf.FloorToInt(Mathf.Clamp(result, 30f, 60f)).ToString(CultureInfo.InvariantCulture), 
				ESettingType.RenderScale => Mathf.RoundToInt(Mathf.Clamp(result, 60f, 150f)).ToString(CultureInfo.InvariantCulture), 
				_ => value, 
			};
		}
		}
	}

	public void InitSetting()
	{
		foreach (ESettingType value in Enum.GetValues(typeof(ESettingType)))
		{
			if (value != ESettingType.ActiveFrameQuality)
			{
				string setting = GetSetting(value);
				if (value == ESettingType.GamepadSprintMode)
				{
					HoldGamepadSprint = setting == "1";
				}
				MsgCenter.Broadcast(MsgID.OnSettingChangeApply, value, setting);
				ApplySettingEffect(value, setting, isInit: true);
			}
		}
	}

	public void SetSetting(ESettingType type, string value)
	{
		value = NormalizeNumericSetting(type, value);
		string keyName = GetKeyName(type);
		if (type == ESettingType.GamepadSprintMode)
		{
			HoldGamepadSprint = value == "1";
		}
		PlayerPrefs.SetString(keyName, value);
		settingCache.SetKeyValue(keyName, value);
	}

	public void SetSetting(ESettingType type, int value)
	{
		SetSetting(type, value.ToString(CultureInfo.InvariantCulture));
	}

	public void SetDirtyData(ESettingType type, string value)
	{
		value = NormalizeNumericSetting(type, value);
		updatingDict.SetKeyValue(type, value);
		ApplySetting();
	}

	public void ApplySetting()
	{
		foreach (KeyValuePair<ESettingType, string> item in updatingDict)
		{
			SetSetting(item.Key, item.Value);
			MsgCenter.Broadcast(MsgID.OnSettingChangeApply, item.Key, item.Value);
			ApplySettingEffect(item.Key, item.Value, isInit: false);
		}
		ClearDirtyData();
		PlayerPrefs.Save();
	}

	public void ApplySettingEffect(ESettingType type, string value, bool isInit)
	{
		switch (type)
		{
		case ESettingType.LeftStickDeadZone:
		case ESettingType.RightStickDeadZone:
		{
			if (MonoSingletonT<InputManager>.IsSingletonActive() && TryReadStickDeadZone(type, out var percent))
			{
				MonoSingletonT<InputManager>.Instance.ApplyStickDeadZone(type, percent * 0.01f);
			}
			break;
		}
		case ESettingType.BlurPlayerNames:
			BlurPlayerNames = value == "1";
			if (!isInit)
			{
				MsgCenter.Broadcast(MsgID.PlayerDisplayNamesChanged);
			}
			break;
		case ESettingType.Language:
			if (!isInit && BlurPlayerNames)
			{
				MsgCenter.Broadcast(MsgID.PlayerDisplayNamesChanged);
			}
			break;
		case ESettingType.ReduceCameraShake:
			CameraMotionEnabled = value != "0";
			break;
		case ESettingType.WindowsType:
			SetWindowType(value);
			break;
		case ESettingType.Resolution:
			SetResolution(value);
			break;
		case ESettingType.RenderScale:
			SetRenderScale(int.Parse(NormalizeNumericSetting(type, value), CultureInfo.InvariantCulture));
			if (!isInit)
			{
				SetFrameQualityAsCustom();
			}
			break;
		case ESettingType.AntiAliasing:
			SetTaa(NormalizeNumericSetting(type, value) == "1");
			if (!isInit)
			{
				SetFrameQualityAsCustom();
			}
			break;
		case ESettingType.MaxFrame:
			SetMaxFrame(value);
			break;
		case ESettingType.VSync:
			SetVSync(value);
			break;
		case ESettingType.FrameQuality:
			ChangeFrameQuality(value, isInit);
			break;
		case ESettingType.ShadowQuality:
			ChangeShadowQuality(value, !isInit);
			break;
		case ESettingType.TextureQuality:
			ChangeTextureQuality(value, !isInit);
			break;
		case ESettingType.PlantQuality:
			ChangePlantQuality(value, !isInit);
			break;
		case ESettingType.PostProcessQuality:
			ChangePostProcessQuality(value, !isInit);
			break;
		case ESettingType.Micro:
			ApplyMicrophone(value);
			break;
		case ESettingType.MicroEnhanced:
		{
			if (float.TryParse(value, out var result) && !float.IsNaN(result))
			{
				MonoSingletonT<VoiceManager>.Instance.SetMicrophoneGain(Mathf.Pow(10f, Mathf.Clamp(result, -12f, 12f) / 20f));
			}
			break;
		}
		case ESettingType.MainSound:
		case ESettingType.VoiceSound:
			ApplyRemoteVoiceVolume();
			break;
		case ESettingType.MicroActiveState:
			ChangeMicroActiveState(value);
			break;
		case ESettingType.EchoCancellation:
			YouMeTalkRuntimeBridge.SetEchoCancellationAutomatic(value == "1");
			break;
		}
	}

	public void ApplyMicrophone(string value)
	{
		VoiceManager instance = MonoSingletonT<VoiceManager>.Instance;
		if (value == "__system_default__" || string.IsNullOrEmpty(value))
		{
			instance.SetMicrophone(null);
			return;
		}
		instance.GetMicrophoneDevices(mMicrophoneDevices);
		string text = value;
		if (int.TryParse(value, out var result))
		{
			text = ((result >= 0 && result < mMicrophoneDevices.Count) ? mMicrophoneDevices[result] : null);
			if (text != null)
			{
				SetSetting(ESettingType.Micro, text);
			}
		}
		instance.SetMicrophone(mMicrophoneDevices.Contains(text) ? text : null);
	}

	public void ApplyRemoteVoiceVolume()
	{
		float num = ((float.TryParse(GetSetting(ESettingType.MainSound), out var result) && !float.IsNaN(result)) ? Mathf.Clamp01(result) : 1f);
		float num2 = ((float.TryParse(GetSetting(ESettingType.VoiceSound), out var result2) && !float.IsNaN(result2)) ? Mathf.Clamp01(result2) : 1f);
		MonoSingletonT<VoiceManager>.Instance.SetPlaybackVolume(num * num2);
	}

	public void ChangeMicroActiveState(string value)
	{
		MonoSingletonT<VoiceManager>.Instance.SetActivationMode((!(value == "0")) ? EVoiceActivationMode.VoiceActivation : EVoiceActivationMode.PushToTalk);
	}

	public void SetMicroActive(bool pressed)
	{
		if (pressed || MonoSingletonT<VoiceManager>.IsSingletonActive())
		{
			MonoSingletonT<VoiceManager>.Instance.SetPushToTalk(pressed);
		}
	}

	public string SetAsDefault(ESettingType type)
	{
		string text = "";
		int num = 0;
		float num3;
		float num2;
		switch (type)
		{
		case ESettingType.Language:
		{
			CultureInfo installedUICulture = CultureInfo.InstalledUICulture;
			num = Application.systemLanguage switch
			{
				SystemLanguage.Chinese => 0, 
				SystemLanguage.ChineseSimplified => 0, 
				SystemLanguage.ChineseTraditional => 7, 
				SystemLanguage.English => 1, 
				SystemLanguage.Japanese => 2, 
				SystemLanguage.Korean => 3, 
				SystemLanguage.Russian => 4, 
				SystemLanguage.French => 5, 
				SystemLanguage.German => 6, 
				SystemLanguage.Vietnamese => 8, 
				SystemLanguage.Indonesian => 9, 
				SystemLanguage.Thai => 10, 
				SystemLanguage.Spanish => (installedUICulture.Name.StartsWith("es-", StringComparison.OrdinalIgnoreCase) && !installedUICulture.Name.Equals("es-ES", StringComparison.OrdinalIgnoreCase)) ? 18 : 14, 
				SystemLanguage.Portuguese => 15, 
				SystemLanguage.Polish => 16, 
				SystemLanguage.Italian => 17, 
				SystemLanguage.Ukrainian => 19, 
				_ => installedUICulture.TwoLetterISOLanguageName switch
				{
					"ms" => 11, 
					"fil" => 12, 
					"tl" => 12, 
					"hi" => 13, 
					_ => 0, 
				}, 
			};
			text = num.ToString();
			SetSetting(ESettingType.Language, num);
			break;
		}
		case ESettingType.FOV:
			text = "45.00";
			SetSetting(ESettingType.FOV, text);
			break;
		case ESettingType.RightStickDeadZone:
			num3 = 1f;
			goto IL_0287;
		case ESettingType.LeftStickDeadZone:
			num3 = 2f;
			goto IL_0287;
		case ESettingType.MouseSensitivity:
		case ESettingType.ControllerSensitivity:
			text = 1.5f.ToString("F2", CultureInfo.InvariantCulture);
			SetSetting(type, text);
			break;
		case ESettingType.GamepadSprintMode:
		case ESettingType.BlurPlayerNames:
			text = "0";
			SetSetting(type, text);
			break;
		case ESettingType.ReduceCameraShake:
			text = "1";
			SetSetting(ESettingType.ReduceCameraShake, text);
			break;
		case ESettingType.WindowsType:
			text = "1";
			SetSetting(ESettingType.WindowsType, text);
			break;
		case ESettingType.Resolution:
			text = "2";
			SetSetting(ESettingType.Resolution, text);
			break;
		case ESettingType.MaxFrame:
			text = "60";
			SetSetting(ESettingType.MaxFrame, text);
			break;
		case ESettingType.RenderScale:
			text = "75";
			SetSetting(type, text);
			break;
		case ESettingType.AntiAliasing:
			text = "0";
			SetSetting(type, text);
			break;
		case ESettingType.VSync:
			text = "0";
			SetSetting(ESettingType.VSync, text);
			break;
		case ESettingType.FrameQuality:
			// 安卓移植默认高画质预设（1 = High Fidelity，对应 QualitySettings 索引 2）
			text = "1";
			SetSetting(ESettingType.FrameQuality, text);
			break;
		case ESettingType.ActiveFrameQuality:
		{
			text = GetSetting(ESettingType.FrameQuality);
			if (!int.TryParse(text, out var result) || result < 1 || result > 3)
			{
				text = "1";
			}
			SetSetting(ESettingType.ActiveFrameQuality, text);
			break;
		}
		case ESettingType.ShadowQuality:
			text = "1";
			SetSetting(ESettingType.ShadowQuality, text);
			break;
		case ESettingType.TextureQuality:
			text = "1";
			SetSetting(ESettingType.TextureQuality, text);
			break;
		case ESettingType.PlantQuality:
			text = "1";
			SetSetting(ESettingType.PlantQuality, text);
			break;
		case ESettingType.PostProcessQuality:
			text = "1";
			SetSetting(ESettingType.PostProcessQuality, text);
			break;
		case ESettingType.Micro:
			text = "__system_default__";
			SetSetting(ESettingType.Micro, text);
			break;
		case ESettingType.MicroActiveState:
			text = "1";
			SetSetting(ESettingType.MicroActiveState, text);
			break;
		case ESettingType.MicroEnhanced:
			text = "0.00";
			SetSetting(ESettingType.MicroEnhanced, text);
			break;
		case ESettingType.MainSound:
			text = "1.00";
			SetSetting(ESettingType.MainSound, text);
			break;
		case ESettingType.EffectSound:
			text = "1.00";
			SetSetting(ESettingType.EffectSound, text);
			break;
		case ESettingType.MusicSound:
			text = "1.00";
			SetSetting(ESettingType.MusicSound, text);
			break;
		case ESettingType.VoiceSound:
			text = "1.00";
			SetSetting(ESettingType.VoiceSound, text);
			break;
		case ESettingType.EchoCancellation:
			{
				text = "0";
				SetSetting(ESettingType.EchoCancellation, text);
				break;
			}
			IL_0287:
			num2 = num3;
			text = num2.ToString("F2", CultureInfo.InvariantCulture);
			SetSetting(type, text);
			break;
		}
		return text;
	}

	public void SetAllSettingAsDefault()
	{
	}

	public void ClearDirtyData()
	{
		updatingDict.Clear();
	}

	public void ApplySettingWhenChangeScene()
	{
		SetPostprocessWeight();
		SetPlantSetting(GetSetting(ESettingType.PlantQuality));
	}

	public void RefreshWindowTypeAndResolution()
	{
		if (!int.TryParse(GetSetting(ESettingType.WindowsType), out var result) || result < 0 || result >= windowsType.Count)
		{
			return;
		}
		int result2;
		if (result == 2)
		{
			Resolution currentResolution = Screen.currentResolution;
			Screen.SetResolution(currentResolution.width, currentResolution.height, FullScreenMode.FullScreenWindow);
		}
		else if (int.TryParse(GetSetting(ESettingType.Resolution), out result2) && result2 >= 0 && result2 < resolutionType.Count)
		{
			string[] array = resolutionType[result2].Split('x');
			if (array.Length == 2 && int.TryParse(array[0], out var result3) && int.TryParse(array[1], out var result4))
			{
				FullScreenMode fullscreenMode = ((result != 0) ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
				Screen.SetResolution(result3, result4, fullscreenMode);
			}
		}
	}

	public void SetWindowType(string value)
	{
		RefreshWindowTypeAndResolution();
	}

	public void SetResolution(string value)
	{
		RefreshWindowTypeAndResolution();
	}

	public void SetMaxFrame(string value)
	{
		Application.targetFrameRate = int.Parse(NormalizeNumericSetting(ESettingType.MaxFrame, value), CultureInfo.InvariantCulture);
	}

	public void SetVSync(string value)
	{
		// Android 移植：必须关闭 VSync，targetFrameRate 才能在 120Hz 屏幕上生效
		QualitySettings.vSyncCount = 0;
	}

	private int GetActiveFrameQuality()
	{
		if (!int.TryParse(GetSetting(ESettingType.ActiveFrameQuality), out var result) || result < 1 || result > 3)
		{
			return int.Parse(SetAsDefault(ESettingType.ActiveFrameQuality));
		}
		return result;
	}

	public void ChangeFrameQuality(string value, bool isInit = false)
	{
		if (!int.TryParse(value, out var result))
		{
			return;
		}
		switch (result)
		{
		default:
			return;
		case 0:
			if (!isInit)
			{
				return;
			}
			break;
		case 1:
		case 2:
		case 3:
			break;
		}
		int num = ((result == 0) ? GetActiveFrameQuality() : result);
		int num2 = num switch
		{
			1 => Mathf.Min(2, QualitySettings.names.Length - 1), 
			2 => Mathf.Min(1, QualitySettings.names.Length - 1), 
			3 => 0, 
			_ => -1, 
		};
		if (num2 >= 0)
		{
			QualitySettings.SetQualityLevel(num2, applyExpensiveChanges: true);
			SetSetting(ESettingType.ActiveFrameQuality, num);
			SetVSync(GetSetting(ESettingType.VSync));
			runtimeURP = null;
			CloneCurrentQualitySetting();
			if (result != 0)
			{
				ChangeAllOtherSetting(result);
			}
		}
	}

	public void ChangeAllOtherSetting(int value)
	{
		int value2 = Math.Max(value - 1, 0);
		int num = value switch
		{
			1 => 80, 
			2 => 70, 
			_ => 60, 
		};
		SetRenderScale(num);
		SetSetting(ESettingType.RenderScale, num);
		SetTaa(enabled: false);
		SetSetting(ESettingType.AntiAliasing, 0);
		ChangeShadowQuality(value2.ToString(), isCustomSetting: false);
		ChangeTextureQuality(value2.ToString(), isCustomSetting: false);
		ChangePlantQuality(value2.ToString(), isCustomSetting: false);
		ChangePostProcessQuality(value2.ToString(), isCustomSetting: false);
		SetSetting(ESettingType.ShadowQuality, value2.ToString());
		SetSetting(ESettingType.TextureQuality, value2.ToString());
		SetSetting(ESettingType.PlantQuality, value2.ToString());
		SetSetting(ESettingType.PostProcessQuality, value2.ToString());
		UISettingView uISettingView = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Setting) as UISettingView;
		if (uISettingView != null)
		{
			UI_GraphicsSettingContainer uI_GraphicsSettingContainer = uISettingView.panelList[1] as UI_GraphicsSettingContainer;
			if (uI_GraphicsSettingContainer != null)
			{
				uI_GraphicsSettingContainer.shadowQualityItem.AutoSetValue(value2);
				uI_GraphicsSettingContainer.renderScaleItem.SetInfo(uI_GraphicsSettingContainer);
				uI_GraphicsSettingContainer.antiAliasingItem.AutoSetValue(0);
				uI_GraphicsSettingContainer.textureQualityItem.AutoSetValue(value2);
				uI_GraphicsSettingContainer.plantQualityItem.AutoSetValue(value2);
				uI_GraphicsSettingContainer.postProcessQualityItem.AutoSetValue(value2);
			}
		}
	}

	private void SetRenderScale(int percent)
	{
		CloneCurrentQualitySetting();
		// Android 移植：限制最高渲染分辨率比例，避免高分辨率屏 GPU 压力过大
		runtimeURP.renderScale = Mathf.Clamp(percent, 40, 85) / 100f;
	}

	private void SetTaa(bool enabled)
	{
		// Android 移植：强制关闭 TAA/抗锯齿，移动端性能优先
		enabled = false;
		taaEnabled = false;
		CloneCurrentQualitySetting();
		runtimeURP.msaaSampleCount = 1;
		if (MonoSingletonT<SceneManager>.IsSingletonActive())
		{
			ApplyCameraAntiAliasing(MonoSingletonT<SceneManager>.Instance.MainCamera);
		}
	}

	public void ApplyCameraAntiAliasing(Camera camera)
	{
		if (!(camera == null))
		{
			UniversalAdditionalCameraData universalAdditionalCameraData = camera.GetUniversalAdditionalCameraData();
			if (taaEnabled && universalAdditionalCameraData.antialiasing != AntialiasingMode.TemporalAntiAliasing)
			{
				universalAdditionalCameraData.resetHistory = true;
			}
			universalAdditionalCameraData.antialiasing = (taaEnabled ? AntialiasingMode.TemporalAntiAliasing : AntialiasingMode.None);
		}
	}

	public void CloneCurrentQualitySetting()
	{
		if (!(runtimeURP != null))
		{
			UniversalRenderPipelineAsset original = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
			if (original == null)
			{
				Debug.LogError("[Port] GraphicsSettings.currentRenderPipeline 为空，跳过 URP 克隆");
				return;
			}
			runtimeURP = UnityEngine.Object.Instantiate(original);
			GraphicsSettings.renderPipelineAsset = runtimeURP;
			QualitySettings.renderPipeline = runtimeURP;
		}
	}

	public void ChangeShadowQuality(string value, bool isCustomSetting)
	{
		if (isCustomSetting)
		{
			SetFrameQualityAsCustom();
		}
		if (int.TryParse(value, out var result))
		{
			// Android 移植：降低阴影距离（移动端 1024 阴影贴图在 28m/2 级联下过糊过深）
			var (shadowDistance, shadowCascadeCount) = result switch
			{
				0 => (20f, 2), 
				1 => (15f, 1), 
				_ => (11f, 1), 
			};
			CloneCurrentQualitySetting();
			runtimeURP.shadowDistance = shadowDistance;
			runtimeURP.shadowCascadeCount = shadowCascadeCount;
		}
	}

	public void ChangeTextureQuality(string value, bool isCustomSetting)
	{
		if (isCustomSetting)
		{
			SetFrameQualityAsCustom();
		}
		if (int.TryParse(value, out var result))
		{
			QualitySettings.globalTextureMipmapLimit = result;
		}
	}

	public void ChangePlantQuality(string value, bool isCustomSetting)
	{
		if (isCustomSetting)
		{
			SetFrameQualityAsCustom();
		}
		SetPlantSetting(value);
	}

	public void ChangePostProcessQuality(string value, bool isCustomSetting)
	{
	}

	public void SetFrameQualityAsCustom()
	{
		if (GetSetting(ESettingType.FrameQuality) == "0")
		{
			return;
		}
		GetActiveFrameQuality();
		SetSetting(ESettingType.FrameQuality, "0");
		UISettingView uISettingView = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.Setting) as UISettingView;
		if (uISettingView != null)
		{
			UI_GraphicsSettingContainer uI_GraphicsSettingContainer = uISettingView.panelList[1] as UI_GraphicsSettingContainer;
			if (uI_GraphicsSettingContainer != null)
			{
				uI_GraphicsSettingContainer.frameQualityItem.AutoSetValue(0);
			}
		}
	}

	public void SetPostprocessWeight()
	{
	}

	public void SetPlantSetting(string plantSetting)
	{
		if (int.TryParse(plantSetting, out var result))
		{
			ChangeActiveTerrainSet(result);
		}
	}

	public void ChangeActiveTerrainSet(int index)
	{
		Terrain[] activeTerrains = Terrain.activeTerrains;
		foreach (Terrain terrain in activeTerrains)
		{
			switch (index)
			{
			case 0:
				terrain.detailObjectDensity = 1f;
				terrain.detailObjectDistance = 80f;
				terrain.treeDistance = 500f;
				break;
			case 1:
				terrain.detailObjectDensity = 0.6f;
				terrain.detailObjectDistance = 50f;
				terrain.treeDistance = 300f;
				break;
			case 2:
				terrain.detailObjectDensity = 0f;
				terrain.detailObjectDistance = 0f;
				terrain.treeDistance = 150f;
				break;
			}
		}
	}
}
