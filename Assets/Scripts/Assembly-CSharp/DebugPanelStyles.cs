using UnityEngine;

public static class DebugPanelStyles
{
	private static GUISkin s_Skin;

	private static GUIStyle s_HelpBox;

	private static GUIStyle s_BoldLabel;

	private static GUIStyle s_MiniLabel;

	private static GUIStyle s_WordWrappedLabel;

	private static GUIStyle s_WordWrappedMiniLabel;

	private static GUIStyle s_CenteredLabel;

	public static GUIStyle helpBox
	{
		get
		{
			EnsureStyles();
			return s_HelpBox;
		}
	}

	public static GUIStyle boldLabel
	{
		get
		{
			EnsureStyles();
			return s_BoldLabel;
		}
	}

	public static GUIStyle miniLabel
	{
		get
		{
			EnsureStyles();
			return s_MiniLabel;
		}
	}

	public static GUIStyle wordWrappedLabel
	{
		get
		{
			EnsureStyles();
			return s_WordWrappedLabel;
		}
	}

	public static GUIStyle wordWrappedMiniLabel
	{
		get
		{
			EnsureStyles();
			return s_WordWrappedMiniLabel;
		}
	}

	public static GUIStyle centeredLabel
	{
		get
		{
			EnsureStyles();
			return s_CenteredLabel;
		}
	}

	private static void EnsureStyles()
	{
		GUISkin skin = GUI.skin;
		if (!(skin == null) && (!(s_Skin == skin) || s_HelpBox == null))
		{
			s_Skin = skin;
			s_HelpBox = new GUIStyle(skin.box);
			s_HelpBox.wordWrap = true;
			s_BoldLabel = new GUIStyle(skin.label);
			s_BoldLabel.fontStyle = FontStyle.Bold;
			s_MiniLabel = new GUIStyle(skin.label);
			s_MiniLabel.fontSize = Mathf.Max(8, skin.label.fontSize - 2);
			s_WordWrappedLabel = new GUIStyle(skin.label);
			s_WordWrappedLabel.wordWrap = true;
			s_WordWrappedMiniLabel = new GUIStyle(s_MiniLabel);
			s_WordWrappedMiniLabel.wordWrap = true;
			s_CenteredLabel = new GUIStyle(skin.label);
			s_CenteredLabel.alignment = TextAnchor.MiddleCenter;
			s_CenteredLabel.wordWrap = true;
			s_CenteredLabel.clipping = TextClipping.Clip;
		}
	}
}
