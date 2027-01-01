using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[DefaultExecutionOrder(10000)]
public sealed class RuntimeDebugPanel : MonoBehaviour
{
	private GameRoot gameRoot;

	private DebugPanelContent content;

	private bool previousCursorVisible;

	private CursorLockMode previousCursorLock;

	private bool previousInputCursorShowing;

	private bool capturedInputCursor;

	private Rect windowRect;

	private GUISkin panelSkin;

	private Texture2D panelBackground;

	private Texture2D controlBackground;

	private Texture2D buttonBackground;

	private Texture2D hoverBackground;

	private Texture2D activeBackground;

	private Texture2D fieldBackground;

	public static bool IsOpen { get; private set; }

	private void Awake()
	{
		gameRoot = GetComponent<GameRoot>();
	}

	private void Update()
	{
		bool flag = gameRoot != null && gameRoot.AllowOpenDebugPanel;
		if (IsOpen && !flag)
		{
			Close();
		}
		if (Input.GetKeyDown(KeyCode.F1) & flag)
		{
			if (IsOpen)
			{
				Close();
			}
			else
			{
				Open();
			}
		}
		if (!IsOpen && ((Application.isEditor || Debug.isDebugBuild) | flag) && Input.GetKeyDown(KeyCode.I) && Application.isFocused && DebugPanelContent.IsHostCleaningRound && !UIPopRebindView2.InKeyBinding)
		{
			GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
			if (gameObject == null)
			{
				goto IL_00da;
			}
			InputField component = gameObject.GetComponent<InputField>();
			if ((object)component == null || !component.isFocused)
			{
				TMP_InputField component2 = gameObject.GetComponent<TMP_InputField>();
				if ((object)component2 == null || !component2.isFocused)
				{
					goto IL_00da;
				}
			}
		}
		goto IL_0100;
		IL_00da:
		string text = DebugPanelContent.CancelCleaningTasksOnce("HotkeyI");
		MonoSingletonT<GameNotifyManager>.Instance.ShowCommonNotify("已按 I：" + text, null, 2f);
		goto IL_0100;
		IL_0100:
		if (IsOpen)
		{
			content?.Tick();
		}
	}

	private void Open()
	{
		previousCursorVisible = Cursor.visible;
		previousCursorLock = Cursor.lockState;
		capturedInputCursor = MonoSingletonT<InputManager>.IsSingletonActive();
		if (capturedInputCursor)
		{
			previousInputCursorShowing = MonoSingletonT<InputManager>.Instance.isCursorShowing;
		}
		content = new DebugPanelContent("GamePanel");
		IsOpen = true;
		ShowCursor();
	}

	private void LateUpdate()
	{
		if (IsOpen)
		{
			ShowCursor();
		}
	}

	private static void ShowCursor()
	{
		Cursor.lockState = CursorLockMode.None;
		Cursor.visible = true;
		if (MonoSingletonT<InputManager>.IsSingletonActive())
		{
			MonoSingletonT<InputManager>.Instance.isCursorShowing = true;
		}
	}

	private void Close()
	{
		if (IsOpen)
		{
			IsOpen = false;
			content?.Dispose();
			content = null;
			Cursor.lockState = previousCursorLock;
			Cursor.visible = previousCursorVisible;
			if (capturedInputCursor && MonoSingletonT<InputManager>.IsSingletonActive())
			{
				MonoSingletonT<InputManager>.Instance.isCursorShowing = previousInputCursorShowing;
			}
		}
	}

	private void OnDisable()
	{
		Close();
		DebugPerformanceComparison.Reset();
	}

	private void OnGUI()
	{
		if (!IsOpen || content == null)
		{
			return;
		}
		Matrix4x4 matrix = GUI.matrix;
		int depth = GUI.depth;
		GUISkin skin = GUI.skin;
		Color color = GUI.color;
		Color backgroundColor = GUI.backgroundColor;
		Color contentColor = GUI.contentColor;
		float num = Mathf.Min((float)Screen.width / 1280f, (float)Screen.height / 720f);
		if (num <= 0f)
		{
			return;
		}
		GUI.matrix = Matrix4x4.Scale(Vector3.one * num);
		GUI.depth = -10000;
		float num2 = (float)Screen.width / num;
		float num3 = (float)Screen.height / num;
		float num4 = Mathf.Min(1040f, num2 - 32f);
		float height = num3 - 32f;
		windowRect = new Rect((num2 - num4) * 0.5f, 16f, num4, height);
		try
		{
			EnsurePanelSkin();
			GUI.skin = panelSkin;
			GUI.color = Color.white;
			GUI.backgroundColor = Color.white;
			GUI.contentColor = Color.white;
			GUI.DrawTexture(new Rect(0f, 0f, num2, num3), fieldBackground);
			GUI.DrawTexture(windowRect, panelBackground);
			GUI.ModalWindow(GetInstanceID(), windowRect, DrawWindow, "GM / Debug — F1 关闭");
		}
		finally
		{
			GUI.matrix = matrix;
			GUI.depth = depth;
			GUI.skin = skin;
			GUI.color = color;
			GUI.backgroundColor = backgroundColor;
			GUI.contentColor = contentColor;
		}
	}

	private void EnsurePanelSkin()
	{
		if (panelSkin != null)
		{
			return;
		}
		panelBackground = CreateBackground(new Color32(32, 35, 42, byte.MaxValue));
		controlBackground = CreateBackground(new Color32(43, 48, 59, byte.MaxValue));
		buttonBackground = CreateButtonBackground(new Color32(53, 83, 122, byte.MaxValue), new Color32(139, 170, 210, byte.MaxValue));
		hoverBackground = CreateButtonBackground(new Color32(69, 112, 166, byte.MaxValue), new Color32(190, 217, 250, byte.MaxValue));
		activeBackground = CreateButtonBackground(new Color32(31, 100, 175, byte.MaxValue), new Color32(130, 201, byte.MaxValue, byte.MaxValue));
		fieldBackground = CreateBackground(new Color32(19, 22, 28, byte.MaxValue));
		panelSkin = Object.Instantiate(GUI.skin);
		panelSkin.hideFlags = HideFlags.HideAndDontSave;
		GUIStyle[] array = new GUIStyle[7] { panelSkin.label, panelSkin.button, panelSkin.box, panelSkin.window, panelSkin.textField, panelSkin.textArea, panelSkin.toggle };
		foreach (GUIStyle gUIStyle in array)
		{
			gUIStyle.fontSize = 16;
			GUIStyleState[] array2 = new GUIStyleState[8] { gUIStyle.normal, gUIStyle.hover, gUIStyle.active, gUIStyle.focused, gUIStyle.onNormal, gUIStyle.onHover, gUIStyle.onActive, gUIStyle.onFocused };
			for (int j = 0; j < array2.Length; j++)
			{
				array2[j].textColor = new Color32(240, 243, 248, byte.MaxValue);
			}
		}
		SetBackgrounds(panelSkin.window, panelBackground, panelBackground, panelBackground);
		panelSkin.window.padding = new RectOffset(16, 16, 32, 16);
		SetBackgrounds(panelSkin.box, controlBackground, controlBackground, controlBackground);
		panelSkin.box.padding = new RectOffset(10, 10, 8, 8);
		SetBackgrounds(panelSkin.button, buttonBackground, hoverBackground, activeBackground);
		panelSkin.button.border = new RectOffset(1, 1, 1, 1);
		panelSkin.button.margin = new RectOffset(4, 4, 4, 4);
		panelSkin.button.padding = new RectOffset(10, 10, 4, 4);
		panelSkin.button.fontStyle = FontStyle.Bold;
		panelSkin.button.alignment = TextAnchor.MiddleCenter;
		SetBackgrounds(panelSkin.textField, fieldBackground, fieldBackground, fieldBackground);
		SetBackgrounds(panelSkin.textArea, fieldBackground, fieldBackground, fieldBackground);
	}

	private static Texture2D CreateButtonBackground(Color32 fill, Color32 border)
	{
		Texture2D texture2D = new Texture2D(5, 5, TextureFormat.RGBA32, mipChain: false);
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		texture2D.filterMode = FilterMode.Point;
		texture2D.wrapMode = TextureWrapMode.Clamp;
		Color32[] array = new Color32[25];
		for (int i = 0; i < 5; i++)
		{
			for (int j = 0; j < 5; j++)
			{
				array[i * 5 + j] = ((j == 0 || i == 0 || j == 4 || i == 4) ? border : fill);
			}
		}
		texture2D.SetPixels32(array);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private static Texture2D CreateBackground(Color32 color)
	{
		Texture2D texture2D = new Texture2D(1, 1, TextureFormat.RGBA32, mipChain: false);
		texture2D.hideFlags = HideFlags.HideAndDontSave;
		texture2D.SetPixel(0, 0, color);
		texture2D.Apply(updateMipmaps: false, makeNoLongerReadable: true);
		return texture2D;
	}

	private static void SetBackgrounds(GUIStyle style, Texture2D normal, Texture2D hover, Texture2D active)
	{
		Color textColor = style.normal.textColor;
		style.normal = new GUIStyleState
		{
			background = normal,
			textColor = textColor
		};
		style.hover = new GUIStyleState
		{
			background = hover,
			textColor = textColor
		};
		style.active = new GUIStyleState
		{
			background = active,
			textColor = textColor
		};
		style.focused = new GUIStyleState
		{
			background = hover,
			textColor = textColor
		};
		style.onNormal = new GUIStyleState
		{
			background = active,
			textColor = textColor
		};
		style.onHover = new GUIStyleState
		{
			background = active,
			textColor = textColor
		};
		style.onActive = new GUIStyleState
		{
			background = active,
			textColor = textColor
		};
		style.onFocused = new GUIStyleState
		{
			background = active,
			textColor = textColor
		};
		style.border = new RectOffset();
	}

	private void OnDestroy()
	{
		Close();
		if (panelSkin != null)
		{
			Object.Destroy(panelSkin);
		}
		if (panelBackground != null)
		{
			Object.Destroy(panelBackground);
		}
		if (controlBackground != null)
		{
			Object.Destroy(controlBackground);
		}
		if (buttonBackground != null)
		{
			Object.Destroy(buttonBackground);
		}
		if (hoverBackground != null)
		{
			Object.Destroy(hoverBackground);
		}
		if (activeBackground != null)
		{
			Object.Destroy(activeBackground);
		}
		if (fieldBackground != null)
		{
			Object.Destroy(fieldBackground);
		}
	}

	private void DrawWindow(int id)
	{
		content.Draw(Close);
	}
}
