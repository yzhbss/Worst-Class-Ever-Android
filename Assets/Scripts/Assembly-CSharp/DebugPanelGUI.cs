using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

public static class DebugPanelGUI
{
	private sealed class ControlState
	{
		public string text;

		public bool hasFocus;

		public bool popupExpanded;

		public Vector2 popupScroll;

		public int lastUsedSerial;
	}

	public sealed class DisabledScope : IDisposable
	{
		private readonly bool m_OldEnabled;

		private bool m_Disposed;

		public DisabledScope(bool disabled = true)
		{
			m_OldEnabled = GUI.enabled;
			GUI.enabled = m_OldEnabled && !disabled;
		}

		public void Dispose()
		{
			if (!m_Disposed)
			{
				m_Disposed = true;
				GUI.enabled = m_OldEnabled;
			}
		}
	}

	public sealed class HorizontalScope : IDisposable
	{
		private bool m_Disposed;

		public HorizontalScope()
		{
			GUILayout.BeginHorizontal();
		}

		public HorizontalScope(GUIStyle style, params GUILayoutOption[] options)
		{
			if (style == null)
			{
				GUILayout.BeginHorizontal(options);
			}
			else
			{
				GUILayout.BeginHorizontal(style, options);
			}
		}

		public void Dispose()
		{
			if (!m_Disposed)
			{
				m_Disposed = true;
				GUILayout.EndHorizontal();
			}
		}
	}

	public static float LabelWidth = 150f;

	public const float MaxPopupHeight = 160f;

	private const float MinFieldWidth = 24f;

	private const int TextFieldHint = 710884721;

	private const int PopupHint = 1909716386;

	private static readonly Dictionary<int, ControlState> s_States = new Dictionary<int, ControlState>();

	private static readonly List<int> s_StatesToRemove = new List<int>();

	private static int s_StateSerial;

	private static int s_LastPruneSerial;

	public static void Space(float pixels)
	{
		GUILayout.Space(pixels);
	}

	public static void BeginHorizontal()
	{
		GUILayout.BeginHorizontal();
	}

	public static void BeginHorizontal(GUIStyle style, params GUILayoutOption[] options)
	{
		if (style == null)
		{
			GUILayout.BeginHorizontal(options);
		}
		else
		{
			GUILayout.BeginHorizontal(style, options);
		}
	}

	public static void EndHorizontal()
	{
		GUILayout.EndHorizontal();
	}

	public static void BeginVertical()
	{
		GUILayout.BeginVertical(GUIStyle.none);
	}

	public static void BeginVertical(GUIStyle style)
	{
		GUILayout.BeginVertical(style ?? GUIStyle.none);
	}

	public static void EndVertical()
	{
		GUILayout.EndVertical();
	}

	public static void LabelField(string label, GUIStyle style = null)
	{
		GUILayout.Label(label ?? string.Empty, style ?? GUI.skin.label);
	}

	public static void LabelField(string label, string value)
	{
		using (new HorizontalScope())
		{
			if (!string.IsNullOrEmpty(label))
			{
				GUILayout.Label(label, GUI.skin.label, GUILayout.Width(LabelWidth));
			}
			GUILayout.Label(value ?? string.Empty, DebugPanelStyles.wordWrappedLabel, GUILayout.ExpandWidth(expand: true));
		}
	}

	public static void HelpBox(string message, DebugPanelMessageType type)
	{
		Color contentColor = GUI.contentColor;
		if (type == DebugPanelMessageType.Error)
		{
			GUI.contentColor = contentColor * new Color(1f, 0.45f, 0.45f, 1f);
		}
		GUILayout.Label(message ?? string.Empty, DebugPanelStyles.helpBox);
		GUI.contentColor = contentColor;
	}

	public static Vector2 BeginScrollView(Vector2 scrollPosition)
	{
		return GUILayout.BeginScrollView(scrollPosition);
	}

	public static Vector2 BeginScrollView(Vector2 scrollPosition, params GUILayoutOption[] options)
	{
		return GUILayout.BeginScrollView(scrollPosition, options);
	}

	public static void EndScrollView()
	{
		GUILayout.EndScrollView();
	}

	public static float FloatField(string label, float value, GUIStyle style = null)
	{
		style = style ?? GUI.skin.textField;
		string valueText = value.ToString("G", CultureInfo.InvariantCulture);
		if (float.TryParse(DrawTextField(label, style, valueText), NumberStyles.Float, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return value;
	}

	public static int IntField(string label, int value, GUIStyle style = null)
	{
		style = style ?? GUI.skin.textField;
		string valueText = value.ToString(CultureInfo.InvariantCulture);
		if (int.TryParse(DrawTextField(label, style, valueText), NumberStyles.Integer, CultureInfo.InvariantCulture, out var result))
		{
			return result;
		}
		return value;
	}

	public static int IntSlider(string label, int value, int leftValue, int rightValue)
	{
		if (leftValue > rightValue)
		{
			int num = leftValue;
			leftValue = rightValue;
			rightValue = num;
		}
		int num2 = Mathf.Clamp(value, leftValue, rightValue);
		using (new HorizontalScope())
		{
			if (!string.IsNullOrEmpty(label))
			{
				GUILayout.Label(label, GUI.skin.label, GUILayout.Width(LabelWidth));
			}
			num2 = Mathf.RoundToInt(GUILayout.HorizontalSlider(num2, leftValue, rightValue, GUILayout.ExpandWidth(expand: true)));
			GUILayout.Label(num2.ToString(CultureInfo.InvariantCulture), GUI.skin.label, GUILayout.Width(40f));
			return num2;
		}
	}

	public static bool ToggleLeft(string label, bool value)
	{
		return GUILayout.Toggle(value, label ?? string.Empty, GUI.skin.toggle, GUILayout.ExpandWidth(expand: false));
	}

	public static int Popup(string label, int selectedIndex, string[] options)
	{
		if (options == null || options.Length == 0)
		{
			using (new DisabledScope())
			{
				GUILayout.Label(label ?? string.Empty, GUI.skin.label);
				return selectedIndex;
			}
		}
		selectedIndex = Mathf.Clamp(selectedIndex, 0, options.Length - 1);
		string text = options[selectedIndex] ?? string.Empty;
		GUIContent content = new GUIContent(string.IsNullOrEmpty(label) ? text : (label + ": " + text));
		Rect rect = GUILayoutUtility.GetRect(content, GUI.skin.button, GUILayout.Height(28f), GUILayout.ExpandWidth(expand: true));
		int controlID = GUIUtility.GetControlID(1909716386, FocusType.Passive, rect);
		GUI.SetNextControlName("DebugPanelGUI.Popup." + controlID.ToString(CultureInfo.InvariantCulture));
		ControlState state = GetState(controlID);
		if (GUI.Button(rect, content, GUI.skin.button))
		{
			state.popupExpanded = !state.popupExpanded;
			state.popupScroll = Vector2.zero;
		}
		if (!state.popupExpanded)
		{
			return selectedIndex;
		}
		GUILayout.BeginVertical(GUI.skin.box);
		float height = Mathf.Min(160f, (float)options.Length * 30f + 8f);
		state.popupScroll = GUILayout.BeginScrollView(state.popupScroll, GUILayout.Height(height), GUILayout.ExpandWidth(expand: true));
		for (int i = 0; i < options.Length; i++)
		{
			bool num = i == selectedIndex;
			string text2 = (num ? ("> " + (options[i] ?? string.Empty)) : (options[i] ?? string.Empty));
			Color backgroundColor = GUI.backgroundColor;
			if (num)
			{
				GUI.backgroundColor = new Color(0.55f, 0.75f, 1f, 1f);
			}
			bool num2 = GUILayout.Button(text2, GUI.skin.button, GUILayout.Height(28f), GUILayout.ExpandWidth(expand: true));
			GUI.backgroundColor = backgroundColor;
			if (num2)
			{
				if (i != selectedIndex)
				{
					selectedIndex = i;
					GUI.changed = true;
				}
				state.popupExpanded = false;
			}
		}
		GUILayout.EndScrollView();
		GUILayout.EndVertical();
		return selectedIndex;
	}

	public static void ProgressBar(float value, string label, float height = 22f)
	{
		value = Mathf.Clamp01(value);
		if (height <= 0f)
		{
			height = 22f;
		}
		Rect rect = GUILayoutUtility.GetRect(0f, height, GUILayout.ExpandWidth(expand: true));
		if (Event.current != null && Event.current.type == EventType.Repaint)
		{
			GUI.Box(rect, GUIContent.none, GUI.skin.box);
			if (value > 0f)
			{
				Color color = GUI.color;
				GUI.color = new Color(0.25f, 0.6f, 0.95f, 1f);
				GUI.Box(new Rect(rect.x, rect.y, rect.width * value, rect.height), GUIContent.none, GUI.skin.box);
				GUI.color = color;
			}
			if (!string.IsNullOrEmpty(label))
			{
				GUI.Label(rect, label, DebugPanelStyles.centeredLabel);
			}
		}
	}

	private static string DrawTextField(string label, GUIStyle style, string valueText)
	{
		if (string.IsNullOrEmpty(label))
		{
			return DrawTextFieldCore(style, valueText);
		}
		using (new HorizontalScope())
		{
			GUILayout.Label(label, GUI.skin.label, GUILayout.Width(LabelWidth));
			return DrawTextFieldCore(style, valueText);
		}
	}

	private static string DrawTextFieldCore(GUIStyle style, string valueText)
	{
		Rect rect = GUILayoutUtility.GetRect(new GUIContent(valueText), style, GUILayout.ExpandWidth(expand: true), GUILayout.MinWidth(24f));
		int controlID = GUIUtility.GetControlID(710884721, FocusType.Keyboard, rect);
		ControlState state = GetState(controlID);
		string text = ((state.hasFocus && state.text != null) ? state.text : valueText);
		string text2 = "DebugPanelGUI.TextField." + controlID.ToString(CultureInfo.InvariantCulture);
		GUI.SetNextControlName(text2);
		text = GUI.TextField(rect, text, style);
		state.text = ((state.hasFocus = GUI.GetNameOfFocusedControl() == text2) ? text : valueText);
		return text;
	}

	private static ControlState GetState(int id)
	{
		if (!s_States.TryGetValue(id, out var value))
		{
			value = new ControlState();
			s_States.Add(id, value);
		}
		value.lastUsedSerial = ++s_StateSerial;
		if ((s_StateSerial & 0x3FF) == 0)
		{
			PruneStates();
		}
		return value;
	}

	private static void PruneStates()
	{
		s_StatesToRemove.Clear();
		foreach (KeyValuePair<int, ControlState> s_State in s_States)
		{
			if (s_State.Value.lastUsedSerial <= s_LastPruneSerial)
			{
				s_StatesToRemove.Add(s_State.Key);
			}
		}
		for (int i = 0; i < s_StatesToRemove.Count; i++)
		{
			s_States.Remove(s_StatesToRemove[i]);
		}
		s_LastPruneSerial = s_StateSerial;
	}
}
