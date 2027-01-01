using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using WorstClassEver.ModAPI;
using WorstClassEver.Modding;

public class UI_ModSettingsPanel : UI_SettingPanel
{
	public UI_ModSettingRow selector;

	public UI_ModSettingRow dropdownPrefab;

	public UI_ModSettingRow sliderPrefab;

	public ScrollRect settingsScroll;

	public RectTransform popupBounds;

	public Text statusText;

	private static string rememberedPackage;

	private readonly List<UI_ModSettingRow> rows = new List<UI_ModSettingRow>();

	private ModSettingsSession[] sessions;

	private UI_ModSettingRow describedRow;

	private bool hasError;

	private bool failed;

	private bool recovering;

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRememberedSelection()
	{
		rememberedPackage = null;
	}

	public override void SetInfo()
	{
		try
		{
			SetInfoCore();
		}
		catch (Exception exception)
		{
			ShowFailure(exception);
		}
	}

	private void SetInfoCore()
	{
		CommitPending();
		selector.dropdown.Hide();
		sessions = ModSettingsRegistry.Available.ToArray();
		if (sessions.Length == 0)
		{
			ClearRows();
			return;
		}
		int b = Array.FindIndex(sessions, (ModSettingsSession session) => session.PackageKey == rememberedPackage);
		b = Mathf.Max(0, b);
		selector.BindSelector(this, sessions.Select((ModSettingsSession session) => session.Name).ToArray(), b, SelectMod);
		SelectMod(b);
	}

	private void SelectMod(int index)
	{
		try
		{
			SelectModCore(index);
		}
		catch (Exception exception)
		{
			ShowFailure(exception);
		}
	}

	private void SelectModCore(int index)
	{
		if (sessions == null || index < 0 || index >= sessions.Length)
		{
			return;
		}
		CommitPending();
		if (EventSystem.current != null)
		{
			SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.Setting, selector.dropdown.gameObject);
		}
		ClearRows();
		rememberedPackage = sessions[index].PackageKey;
		failed = false;
		hasError = false;
		foreach (ModSettingEntry entry in sessions[index].Entries)
		{
			UI_ModSettingRow uI_ModSettingRow = UnityEngine.Object.Instantiate((entry.Definition.Options != null) ? dropdownPrefab : sliderPrefab, settingsScroll.content);
			rows.Add(uI_ModSettingRow);
			uI_ModSettingRow.Bind(this, entry);
		}
		if (!hasError)
		{
			statusText.text = string.Empty;
		}
		describedRow = null;
		ResetScrollToTop();
		RebuildNavigation();
	}

	public void CommitPending()
	{
		try
		{
			CommitPendingCore();
		}
		catch (Exception exception)
		{
			ShowFailure(exception);
		}
	}

	private void CommitPendingCore()
	{
		UI_ModSettingRow[] array = rows.ToArray();
		foreach (UI_ModSettingRow uI_ModSettingRow in array)
		{
			if (!failed)
			{
				if (uI_ModSettingRow != null)
				{
					uI_ModSettingRow.CommitPending();
				}
				continue;
			}
			break;
		}
	}

	private void ClearRows()
	{
		UI_ModSettingRow[] array = rows.ToArray();
		rows.Clear();
		describedRow = null;
		UI_ModSettingRow[] array2 = array;
		foreach (UI_ModSettingRow uI_ModSettingRow in array2)
		{
			if (uI_ModSettingRow != null)
			{
				Cleanup(uI_ModSettingRow.Detach);
			}
		}
		array2 = array;
		foreach (UI_ModSettingRow row in array2)
		{
			if (!(row == null))
			{
				Cleanup(() =>
				{
					row.dropdown?.Hide();
				});
				Cleanup(() =>
				{
					row.gameObject.SetActive(value: false);
				});
				Cleanup(() =>
				{
					UnityEngine.Object.Destroy(row.gameObject);
				});
			}
		}
	}

	private static void Cleanup(Action action)
	{
		try
		{
			action();
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Mods] 设置控件清理失败：" + ex);
		}
	}

	public void ReportRowFailure(UI_ModSettingRow row, Exception exception)
	{
		if (row != null && rows.Contains(row))
		{
			ShowFailure(exception);
		}
	}

	public void ShowFailure(Exception exception)
	{
		if (recovering || failed)
		{
			return;
		}
		failed = true;
		recovering = true;
		try
		{
			Debug.LogWarning("[Mods] 隔离当前模组设置界面异常 " + rememberedPackage + ": " + exception);
			ClearRows();
			hasError = false;
			if (statusText != null)
			{
				statusText.text = string.Empty;
			}
			base.FirstNavigationControl = ((selector != null) ? selector.dropdown : null);
			if (base.FirstNavigationControl != null)
			{
				base.FirstNavigationControl.navigation = new Navigation
				{
					mode = Navigation.Mode.Explicit
				};
			}
			if (base.isActiveAndEnabled && EventSystem.current != null && base.FirstNavigationControl != null)
			{
				Cleanup(() =>
				{
					SingletonT<UIManager>.Instance.SwitchSelectObject(EUIWindowType.Setting, base.FirstNavigationControl.gameObject);
				});
			}
		}
		catch (Exception ex)
		{
			Debug.LogWarning("[Mods] 设置异常恢复失败：" + ex);
		}
		finally
		{
			recovering = false;
		}
	}

	public override void RebuildNavigation()
	{
		try
		{
			RebuildNavigationCore();
		}
		catch (Exception exception)
		{
			ShowFailure(exception);
		}
	}

	private void RebuildNavigationCore()
	{
		List<Selectable> list = new List<Selectable> { selector.dropdown };
		foreach (UI_ModSettingRow row in rows)
		{
			if (row.dropdown != null)
			{
				list.Add(row.dropdown);
			}
			else
			{
				list.Add(row.slider);
			}
		}
		for (int i = 0; i < list.Count; i++)
		{
			list[i].navigation = new Navigation
			{
				mode = Navigation.Mode.Explicit,
				selectOnUp = ((i > 0) ? list[i - 1] : null),
				selectOnDown = ((i + 1 < list.Count) ? list[i + 1] : null)
			};
		}
		base.FirstNavigationControl = selector.dropdown;
	}

	public void ReportChange(ModSettingEntry entry, string errorKey)
	{
		try
		{
			ReportChangeCore(entry, errorKey);
		}
		catch (Exception exception)
		{
			ShowFailure(exception);
		}
	}

	private void ReportChangeCore(ModSettingEntry entry, string errorKey)
	{
		if (IsFatalError(errorKey))
		{
			ShowFailure(new InvalidOperationException(errorKey));
			return;
		}
		hasError = errorKey != null;
		if (hasError)
		{
			SetStatus(SingletonT<LocalizationMgr>.Instance.GetText(errorKey));
		}
		else
		{
			ShowDescription(entry);
		}
	}

	internal static bool IsFatalError(string errorKey)
	{
		switch (errorKey)
		{
		default:
			return errorKey == "UI_ModSettings_Unavailable";
		case "UI_ModSettings_ChangeFailed":
		case "UI_ModSettings_RollbackFailed":
		case "UI_ModSettings_ReadFailed":
			return true;
		}
	}

	private void ShowDescription(ModSettingEntry entry)
	{
		string text = (string.IsNullOrEmpty(entry.Definition.DescriptionKey) ? string.Empty : SingletonT<LocalizationMgr>.Instance.GetText(entry.Definition.DescriptionKey));
		string text2 = ((entry.Definition.ApplyMode == ModSettingApplyMode.NextLevel) ? "UI_ModSettings_NextLevel" : ((entry.Definition.ApplyMode == ModSettingApplyMode.Restart) ? "UI_ModSettings_Restart" : null));
		SetStatus((text2 == null) ? text : (text + "  " + SingletonT<LocalizationMgr>.Instance.GetText(text2)));
	}

	private void SetStatus(string text)
	{
		SingletonT<LocalizationMgr>.Instance.ApplyLocalizedTextStyle(statusText, text);
		statusText.text = text;
	}

	protected override void OnUpdate(float deltaTime)
	{
		try
		{
			UpdateSettings(deltaTime);
		}
		catch (Exception exception)
		{
			ShowFailure(exception);
		}
	}

	private void UpdateSettings(float deltaTime)
	{
		base.OnUpdate(deltaTime);
		if (!failed && !hasError && !(EventSystem.current == null))
		{
			GameObject currentSelectedGameObject = EventSystem.current.currentSelectedGameObject;
			UI_ModSettingRow uI_ModSettingRow = ((currentSelectedGameObject != null) ? currentSelectedGameObject.GetComponentInParent<UI_ModSettingRow>() : null);
			if (uI_ModSettingRow != describedRow && uI_ModSettingRow != null && uI_ModSettingRow.Entry != null)
			{
				describedRow = uI_ModSettingRow;
				ShowDescription(uI_ModSettingRow.Entry);
			}
		}
	}

	private void OnDisable()
	{
		CommitPending();
	}
}
