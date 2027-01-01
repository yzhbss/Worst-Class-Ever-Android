using System;
using UnityEngine;
using UnityEngine.UI;
using WorstClassEver.Modding;

public sealed class ModPanelItem : MonoBehaviour
{
	[SerializeField]
	private TextEx mOrderText;

	[SerializeField]
	private TextEx mNameText;

	[SerializeField]
	private TextEx mMetadataText;

	[SerializeField]
	private TextEx mDescriptionText;

	[SerializeField]
	private RectTransform mLocalTag;

	[SerializeField]
	private ToggleEx mEnabledToggle;

	[SerializeField]
	private Image mSelectedImage;

	[SerializeField]
	private Image mUnselectedImage;

	[SerializeField]
	private TextEx mStatusText;

	[SerializeField]
	private RectTransform mStatusUnderline;

	[SerializeField]
	private Button mStatusButton;

	[SerializeField]
	private Button mUpButton;

	[SerializeField]
	private Button mDownButton;

	[SerializeField]
	private ModPanelHoverTarget mDescriptionHint;

	[SerializeField]
	private ModPanelHoverTarget mStatusHint;

	[SerializeField]
	private ModPanelHoverTarget mToggleHint;

	[SerializeField]
	private Color mLoadedColor = new Color(0.48f, 0.71f, 0.31f);

	[SerializeField]
	private Color mWarningColor = new Color(0.84f, 0.57f, 0.13f);

	[SerializeField]
	private Color mErrorColor = new Color(0.91f, 0.28f, 0.24f);

	[SerializeField]
	private Color mNeutralColor = new Color(0.64f, 0.54f, 0.44f);

	private string description;

	private Action<bool> changed;

	private Action<int> moved;

	private Action removeMissing;

	public Toggle EnabledToggle => mEnabledToggle;

	public Button UpButton => mUpButton;

	public Button DownButton => mDownButton;

	public void Bind(int index, ModInfo info, ModSelection selection, int count, ModListStatus status, ModPanelTooltip tooltip, Action<bool> onChanged, Action<int> onMove, Action onRemove)
	{
		Unbind();
		changed = onChanged;
		moved = onMove;
		removeMissing = (info.Missing ? onRemove : null);
		mOrderText.SetKey(ModText.Key("OrderNumber"), index + 1);
		SetModValue(mNameText, info.Manifest?.nameKey, info.Name);
		Version version = ModGameVersion.Parse(info.Manifest?.supportedGameVersion);
		bool flag = version != null && ModGameVersion.IsOutdated(info);
		mMetadataText.supportRichText = true;
		if (version == null)
		{
			mMetadataText.SetKey(ModText.Key("MetadataAuthorOnly"), info.Manifest?.author ?? "");
		}
		else
		{
			string text = version.ToString(3);
			if (flag)
			{
				text = text + " <color=#D99421>" + ModText.Get("VersionWarning") + "</color>";
			}
			mMetadataText.SetKey(ModText.Key("Metadata"), info.Manifest?.author ?? "", text);
		}
		SetModValue(mDescriptionText, info.Manifest?.descriptionKey, info.Description);
		mLocalTag.gameObject.SetActive(value: true);
		TextEx componentInChildren = mLocalTag.GetComponentInChildren<TextEx>(includeInactive: true);
		if (componentInChildren != null)
		{
			componentInChildren.SetKey(ModText.Key((info.WorkshopId != 0L) ? "WorkshopTag" : "LocalTag"));
		}
		mLocalTag.anchoredPosition = new Vector2(78f + Mathf.Min(630f, mNameText.preferredWidth + 12f), -20f);
		bool flag2 = selection?.enabled ?? false;
		mEnabledToggle.SetIsOnWithoutNotify(flag2);
		mSelectedImage.gameObject.SetActive(flag2);
		mUnselectedImage.gameObject.SetActive(!flag2);
		mEnabledToggle.interactable = selection != null && !info.Missing && (flag2 || string.IsNullOrEmpty(info.Error));
		mUpButton.interactable = selection != null && index > 0;
		mDownButton.interactable = selection != null && index < count - 1;
		mStatusButton.interactable = info.Missing;
		description = info.Description;
		SetStatus(status, tooltip, info.Missing);
		mEnabledToggle.onValueChanged.AddListener(OnToggle);
		mUpButton.onClick.AddListener(OnUp);
		mDownButton.onClick.AddListener(OnDown);
		mStatusButton.onClick.AddListener(OnStatusClick);
	}

	public void SetStatus(ModListStatus status, ModPanelTooltip tooltip, bool missing)
	{
		mStatusText.SetKey(status.TextKey);
		Color color = ((status.Kind == ModStatusKind.Loaded) ? mLoadedColor : mNeutralColor);
		if (status.Severity == ModStatusSeverity.Warning)
		{
			color = mWarningColor;
		}
		else if (status.Severity == ModStatusSeverity.Error)
		{
			color = mErrorColor;
		}
		mStatusText.color = color;
		bool active = (status.Severity != ModStatusSeverity.Normal) | missing;
		mStatusUnderline.gameObject.SetActive(active);
		mStatusUnderline.sizeDelta = new Vector2(Mathf.Min(224f, mStatusText.preferredWidth), 1.2f);
		mStatusUnderline.GetComponent<Image>().color = color;
		string text = status.Tooltip + (missing ? ("\n" + ModText.Get("Hint_RemoveRecord")) : "");
		string focusedText = (string.IsNullOrWhiteSpace(description) ? text : (description + "\n\n" + text));
		mDescriptionHint.Bind(tooltip, description, focusedText);
		mStatusHint.Bind(tooltip, text);
		mToggleHint.Bind(tooltip, text);
	}

	private static void SetModValue(TextEx target, string key, string value)
	{
		if (!string.IsNullOrEmpty(key) && ModText.Data(key, null) != null)
		{
			target.SetKey(key);
			return;
		}
		target.SetKey(ModText.Key("Value"), value);
	}

	private void OnToggle(bool value)
	{
		mSelectedImage.gameObject.SetActive(value);
		mUnselectedImage.gameObject.SetActive(!value);
		changed?.Invoke(value);
	}

	private void OnUp()
	{
		moved?.Invoke(-1);
	}

	private void OnDown()
	{
		moved?.Invoke(1);
	}

	private void OnStatusClick()
	{
		removeMissing?.Invoke();
	}

	public void Unbind()
	{
		mEnabledToggle?.onValueChanged.RemoveListener(OnToggle);
		mUpButton?.onClick.RemoveListener(OnUp);
		mDownButton?.onClick.RemoveListener(OnDown);
		mStatusButton?.onClick.RemoveListener(OnStatusClick);
		mDescriptionHint?.Clear();
		mStatusHint?.Clear();
		mToggleHint?.Clear();
		changed = null;
		moved = null;
		removeMissing = null;
	}

	private void OnDisable()
	{
		Unbind();
	}
}
