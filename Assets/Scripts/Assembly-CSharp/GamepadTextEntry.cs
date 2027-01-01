using System;
using System.Collections.Generic;
using System.Globalization;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Steamworks;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public sealed class GamepadTextEntry : MonoBehaviour
{
	[StructLayout(LayoutKind.Auto)]
	[CompilerGenerated]
	private struct _003C_003Ec__DisplayClass26_1
	{
		public int c;
	}

	private static GamepadTextEntry current;

	private static int closedFrame = -10;

	private static int consumedBackFrame = -10;

	private InputFieldEx field;

	private UIWindow window;

	private EventSystem events;

	private Callback<GamepadTextInputDismissed_t> steamCallback;

	private bool previousNavigation;

	private string draft;

	private Text preview;

	private readonly List<List<Button>> rows = new List<List<Button>>();

	private readonly List<List<Text>> letters = new List<List<Text>>();

	private bool uppercase;

	private bool symbols;

	private const int Columns = 10;

	private static readonly string[] Alphabet = new string[4] { "1234567890", "qwertyuiop", "asdfghjkl-", "zxcvbnm.,_" };

	private static readonly string[] Punctuation = new string[4] { "!@#$%^&*()", "-_+=[]{}<>", ".,:;/?'\"|\\", "~`" };

	private static readonly Color PanelColor = new Color32(254, 249, 234, byte.MaxValue);

	private static readonly Color TextColor = new Color32(47, 44, 37, byte.MaxValue);

	private string Title
	{
		get
		{
			if (!(field.placeholder is TextEx textEx) || string.IsNullOrEmpty(textEx.Key))
			{
				if (!(field.placeholder is Text text))
				{
					return string.Empty;
				}
				return text.text;
			}
			return T(textEx.Key);
		}
	}

	internal static InputFieldEx ActiveField
	{
		get
		{
			if (!(current != null))
			{
				return null;
			}
			return current.field;
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetSession()
	{
		current = null;
		closedFrame = (consumedBackFrame = -10);
	}

	internal static void Open(InputFieldEx owner)
	{
		if (current != null || Time.frameCount <= closedFrame + 1 || EventSystem.current == null)
		{
			return;
		}
		UIWindow componentInParent = owner.GetComponentInParent<UIWindow>();
		if (!(componentInParent == null))
		{
			GameObject obj = new GameObject("Gamepad Text Entry", typeof(RectTransform), typeof(Image));
			RectTransform obj2 = (RectTransform)obj.transform;
			obj2.SetParent(componentInParent.transform, worldPositionStays: false);
			Place(obj2, 0f, 0f, 1f, 1f);
			obj.GetComponent<Image>().color = new Color(0f, 0f, 0f, 0.56f);
			GamepadTextEntry gamepadTextEntry = (current = obj.AddComponent<GamepadTextEntry>());
			gamepadTextEntry.field = owner;
			gamepadTextEntry.window = componentInParent;
			gamepadTextEntry.events = EventSystem.current;
			gamepadTextEntry.draft = owner.text;
			if (!gamepadTextEntry.OpenSteamKeyboard())
			{
				gamepadTextEntry.BuildKeyboard();
			}
		}
	}

	private bool OpenSteamKeyboard()
	{
		if (!SteamManager.Initialized || !SteamUtils.IsOverlayEnabled())
		{
			return false;
		}
		steamCallback = Callback<GamepadTextInputDismissed_t>.Create(OnSteamDismissed);
		uint unCharMax = (uint)((field.characterLimit > 0) ? field.characterLimit : Math.Max(1024, draft.Length));
		if (SteamUtils.ShowGamepadTextInput(EGamepadTextInputMode.k_EGamepadTextInputModeNormal, EGamepadTextInputLineMode.k_EGamepadTextInputLineModeSingleLine, Title, unCharMax, draft))
		{
			previousNavigation = events.sendNavigationEvents;
			events.sendNavigationEvents = false;
			return true;
		}
		steamCallback.Dispose();
		steamCallback = null;
		return false;
	}

	private void OnSteamDismissed(GamepadTextInputDismissed_t result)
	{
		string pchText = null;
		if (result.m_bSubmitted && !SteamUtils.GetEnteredGamepadTextInput(out pchText, SteamUtils.GetEnteredGamepadTextLength() + 1))
		{
			pchText = null;
		}
		Finish(pchText, restoreFocus: true);
	}

	private void BuildKeyboard()
	{
		RectTransform panel = Box("Keyboard", (RectTransform)base.transform, 0.12f, 0.15f, 0.88f, 0.85f, PanelColor);
		Label(panel, Title, 0.03f, 0.89f, 0.97f, 0.98f);
		RectTransform rectTransform = Box("Value", panel, 0.025f, 0.75f, 0.975f, 0.885f, Color.white);
		rectTransform.gameObject.AddComponent<RectMask2D>();
		preview = Label(rectTransform, draft, 0.02f, 0.02f, 0.98f, 0.98f);
		preview.alignment = TextAnchor.MiddleRight;
		preview.horizontalOverflow = HorizontalWrapMode.Overflow;
		for (int i = 0; i < Punctuation.Length; i++)
		{
			int row = i;
			List<Button> list = new List<Button>();
			List<Text> list2 = new List<Text>();
			rows.Add(list);
			letters.Add(list2);
			for (int j = 0; j < Math.Max(Punctuation[i].Length, Alphabet[i].Length); j++)
			{
				int col = j;
				Button item = Key(panel, row, col, 10, string.Empty, () =>
				{
					Append(letters[row][col].text);
				}, out var label);
				list.Add(item);
				list2.Add(label);
			}
		}
		List<Button> actions = new List<Button>();
		rows.Add(actions);
		ActionKey("Aa", () =>
		{
			uppercase = !uppercase;
			symbols = false;
			RefreshKeys();
		});
		ActionKey("#+=", () =>
		{
			symbols = !symbols;
			RefreshKeys();
		});
		ActionKey(T("UI_Gamepad_Space"), () =>
		{
			Append(" ");
		});
		ActionKey(T("UI_Gamepad_Backspace"), Backspace);
		ActionKey(T("UI_Gamepad_Paste"), () =>
		{
			Append(GUIUtility.systemCopyBuffer);
		});
		ActionKey(T("UI_Gamepad_Clear"), () =>
		{
			SetDraft(string.Empty);
		});
		List<Button> list3 = new List<Button>();
		rows.Add(list3);
		list3.Add(Key(panel, rows.Count - 1, 0, 2, T("UI_Mod_Cancel"), () =>
		{
			Finish(null, restoreFocus: true);
		}, out var label2));
		list3.Add(Key(panel, rows.Count - 1, 1, 2, T("Action_Name_Confirm"), () =>
		{
			Finish(draft, restoreFocus: true);
		}, out label2));
		RefreshKeys();
		events.SetSelectedGameObject(rows[0][0].gameObject);
		void ActionKey(string caption, Action pressed)
		{
			actions.Add(Key(panel, rows.Count - 1, actions.Count, 6, caption, pressed, out var _));
		}
	}

	private void RefreshKeys()
	{
		string[] array = (symbols ? Punctuation : Alphabet);
		for (int i = 0; i < letters.Count; i++)
		{
			string text = ((i < array.Length) ? array[i] : string.Empty);
			if (uppercase && !symbols)
			{
				text = text.ToUpperInvariant();
			}
			for (int j = 0; j < letters[i].Count; j++)
			{
				rows[i][j].gameObject.SetActive(j < text.Length);
				if (j < text.Length)
				{
					letters[i][j].text = text[j].ToString();
				}
			}
		}
		List<List<Button>> list = new List<List<Button>>();
		foreach (List<Button> row2 in rows)
		{
			List<Button> list2 = row2.FindAll((Button key) => key.gameObject.activeSelf);
			if (list2.Count > 0)
			{
				list.Add(list2);
			}
		}
		for (int num = 0; num < list.Count; num++)
		{
			List<Button> row = list[num];
			int c;
			_003C_003Ec__DisplayClass26_1 CS_0024_003C_003E8__locals0 = default;
			for (c = 0; c < row.Count; c++)
			{
				row[c].navigation = new Navigation
				{
					mode = Navigation.Mode.Explicit,
					selectOnLeft = ((c > 0) ? row[c - 1] : null),
					selectOnRight = ((c + 1 < row.Count) ? row[c + 1] : null),
					selectOnUp = ((num > 0) ? Neighbour(list[num - 1]) : null),
					selectOnDown = ((num + 1 < list.Count) ? Neighbour(list[num + 1]) : null)
				};
			}
			Button Neighbour(List<Button> other)
			{
				return other.FindLast((Button key) => ((RectTransform)key.transform).anchorMin.x <= System.Runtime.CompilerServices.Unsafe.As<_003C_003Ec__DisplayClass26_1, float>(ref CS_0024_003C_003E8__locals0)) ?? other[0];
			}
		}
	}

	private void Append(string value)
	{
		if (string.IsNullOrEmpty(value))
		{
			return;
		}
		string text = draft + value.Replace("\r", "").Replace("\n", "").Replace("\t", " ");
		if (field.characterLimit > 0 && text.Length > field.characterLimit)
		{
			int num = field.characterLimit;
			if (char.IsHighSurrogate(text[num - 1]) && char.IsLowSurrogate(text[num]))
			{
				num--;
			}
			text = text.Substring(0, num);
		}
		SetDraft(text);
	}

	private void Backspace()
	{
		int[] array = StringInfo.ParseCombiningCharacters(draft);
		if (array.Length != 0)
		{
			SetDraft(draft.Substring(0, array[^1]));
		}
	}

	private void SetDraft(string value)
	{
		draft = value;
		preview.SetLocalizedContent(value);
	}

	private Button Key(RectTransform panel, int row, int column, int count, string caption, Action pressed, out Text label)
	{
		float num = 0.73f - (float)row * 0.12f;
		RectTransform rectTransform = Box("Key", panel, 0.024f + 0.952f * (float)column / (float)count, num - 0.108f, 0.018f + 0.952f * (float)(column + 1) / (float)count, num, Color.white);
		Button button = rectTransform.gameObject.AddComponent<Button>();
		button.targetGraphic = rectTransform.GetComponent<Image>();
		ColorBlock colors = button.colors;
		colors.normalColor = new Color32(228, 226, 208, byte.MaxValue);
		Color highlightedColor = (colors.selectedColor = new Color32(117, 197, 222, byte.MaxValue));
		colors.highlightedColor = highlightedColor;
		colors.pressedColor = new Color32(86, 171, 197, byte.MaxValue);
		colors.fadeDuration = 0f;
		button.colors = colors;
		button.onClick.AddListener(() =>
		{
			pressed();
		});
		label = Label(rectTransform, caption, 0.02f, 0f, 0.98f, 1f);
		return button;
	}

	private static string T(string key)
	{
		return SingletonT<LocalizationMgr>.Instance.GetText(key);
	}

	private Text Label(RectTransform parent, string value, float x1, float y1, float x2, float y2)
	{
		GameObject obj = new GameObject("Label", typeof(RectTransform), typeof(Text));
		RectTransform obj2 = (RectTransform)obj.transform;
		obj2.SetParent(parent, worldPositionStays: false);
		Place(obj2, x1, y1, x2, y2);
		Text component = obj.GetComponent<Text>();
		component.font = field.textComponent.font;
		component.color = TextColor;
		component.supportRichText = false;
		component.raycastTarget = false;
		component.alignment = TextAnchor.MiddleCenter;
		component.SetLocalizedContent(value);
		component.resizeTextForBestFit = true;
		component.resizeTextMinSize = 12;
		int resizeTextMaxSize = (component.fontSize = 32);
		component.resizeTextMaxSize = resizeTextMaxSize;
		component.horizontalOverflow = HorizontalWrapMode.Wrap;
		return component;
	}

	private static RectTransform Box(string name, RectTransform parent, float x1, float y1, float x2, float y2, Color color)
	{
		GameObject gameObject = new GameObject(name, typeof(RectTransform), typeof(Image));
		RectTransform obj = (RectTransform)gameObject.transform;
		obj.SetParent(parent, worldPositionStays: false);
		Place(obj, x1, y1, x2, y2);
		gameObject.GetComponent<Image>().color = color;
		return obj;
	}

	private static void Place(RectTransform rect, float x1, float y1, float x2, float y2)
	{
		rect.anchorMin = new Vector2(x1, y1);
		rect.anchorMax = new Vector2(x2, y2);
		Vector2 offsetMin = (rect.offsetMax = Vector2.zero);
		rect.offsetMin = offsetMin;
	}

	internal static bool HandleBack()
	{
		if (current == null)
		{
			return Time.frameCount == consumedBackFrame;
		}
		if (!current.OwnsTopWindow())
		{
			current.Finish(null, restoreFocus: false);
			return false;
		}
		if (current.steamCallback == null)
		{
			current.Finish(null, restoreFocus: true);
		}
		return true;
	}

	internal static bool RestoreSelection()
	{
		if (current == null)
		{
			return false;
		}
		if (current.events == null || !current.OwnsTopWindow())
		{
			return false;
		}
		GameObject currentSelectedGameObject = current.events.currentSelectedGameObject;
		if (current.steamCallback == null && (currentSelectedGameObject == null || !currentSelectedGameObject.transform.IsChildOf(current.transform)))
		{
			current.events.SetSelectedGameObject(current.rows[0][0].gameObject);
		}
		return true;
	}

	internal static void CancelFor(InputFieldEx owner)
	{
		if (current != null && current.field == owner)
		{
			current.Finish(null, restoreFocus: false);
		}
	}

	private bool OwnsTopWindow()
	{
		UIWindow topInputWindow = SingletonT<UIManager>.Instance.GetTopInputWindow();
		if (!(topInputWindow == null))
		{
			return topInputWindow == window;
		}
		return true;
	}

	private void LateUpdate()
	{
		if (field == null || !field.IsInteractable() || !OwnsTopWindow())
		{
			Finish(null, restoreFocus: false);
		}
	}

	private void Finish(string value, bool restoreFocus)
	{
		if (current != this)
		{
			return;
		}
		if (restoreFocus && OwnsTopWindow())
		{
			consumedBackFrame = Time.frameCount;
		}
		Release();
		base.gameObject.SetActive(value: false);
		UnityEngine.Object.Destroy(base.gameObject);
		if (restoreFocus && !(field == null) && field.isActiveAndEnabled && field.IsInteractable() && OwnsTopWindow())
		{
			if (events != null)
			{
				events.SetSelectedGameObject(field.gameObject);
			}
			if (value != null)
			{
				field.text = value;
				field.onEndEdit.Invoke(field.text);
			}
		}
	}

	private void Release()
	{
		current = null;
		closedFrame = Time.frameCount;
		if (steamCallback != null)
		{
			if (events != null)
			{
				events.sendNavigationEvents = previousNavigation;
			}
			steamCallback.Dispose();
			steamCallback = null;
		}
	}

	private void OnDisable()
	{
		if (current == this)
		{
			Release();
			UnityEngine.Object.Destroy(base.gameObject);
		}
	}
}
