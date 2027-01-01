using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.Pool;
using UnityEngine.UI;
using libx;

public class ClassroomComputerManager : MonoSingletonT<ClassroomComputerManager>
{
	private const string RenderViewPrefabPath = "Assets/Pack/UI/ComputerRenderer/ClassroomComputerRenderView.prefab";

	private ComputerRenderConfig _renderConfig;

	private readonly object[] controlArguments = new object[7];

	private bool controlHintsDirty;

	private EClassroomState? lastScreenState;

	private int lastBootFrame = -1;

	private static readonly Color[] TetrisColors = new Color[8]
	{
		new Color(0.1f, 0.12f, 0.16f),
		Color.cyan,
		Color.yellow,
		new Color(0.7f, 0.2f, 1f),
		Color.green,
		Color.red,
		Color.blue,
		new Color(1f, 0.5f, 0f)
	};

	public Camera rendererCamera;

	public Canvas rendererCanvas;

	public Image[] desktopIcons;

	public GameObject[] studyAppViews;

	public GameObject snakeAppView;

	public Image[] snakeSegments;

	public Image snakeFood;

	public Image snakeBackground;

	public Text snakeEnd;

	public Text tips;

	public Color desktopIconColor = Color.blue;

	public Color selectedIconColor = Color.green;

	public ComputerStationComponent activeComputer;

	private Transform _renderRoot;

	private ComputerStudyAppConfig[] _studyAppConfigs;

	private AssetRequest _renderViewRequest;

	private Image _defaultFoodImage;

	private Sprite _defaultFoodSprite;

	private Color _defaultFoodColor;

	public Dictionary<ulong, ComputerStationComponent> computers = new Dictionary<ulong, ComputerStationComponent>();

	private readonly HashSet<ulong> _playingGameComputerUIDs = new HashSet<ulong>();

	private readonly Vector2Int[] displayedTetrisPiece = new Vector2Int[4];

	private int displayedTetrisCellCount;

	private readonly Dictionary<ChairComponent, ComputerStationComponent> stationsByChair = new Dictionary<ChairComponent, ComputerStationComponent>();

	private bool chairIndexDirty = true;

	private bool hasUnresolvedChairs;

	private float nextChairRetry;

	public int PlayingGameCount => _playingGameComputerUIDs.Count;

	internal int ChairIndexVersion { get; private set; }

	protected override void Awake()
	{
		base.Awake();
		MsgCenter.Register(151, MarkControlHintsDirty);
		MsgCenter.Register(292, MarkControlHintsDirty);
		MsgCenter.Register<ESettingType, string>(1001, OnSettingApplied);
	}

	private void MarkControlHintsDirty()
	{
		controlHintsDirty = true;
	}

	private void OnSettingApplied(ESettingType type, string value)
	{
		if (type == ESettingType.Language)
		{
			MarkControlHintsDirty();
		}
	}

	protected override void OnUpdate(float dt)
	{
		RefreshStationScreens();
		if (controlHintsDirty && activeComputer != null && MonoSingletonT<InputManager>.Instance.CanReadMappedWorldInput)
		{
			RefreshControlArguments();
			RefreshSnakeView(activeComputer, activeComputer.snake);
			RefreshTetrisView(activeComputer);
			UpdateBreakoutView(activeComputer, refreshBricks: false, refreshLabels: true);
			RefreshGoldMinerView(activeComputer);
		}
	}

	internal static int GetBootFrame(ClassroomManager classroom)
	{
		if (classroom.curState != EClassroomState.Prepare)
		{
			return -1;
		}
		return Mathf.FloorToInt(Mathf.Max(0f, (float)classroom.PhaseElapsedSeconds)) % 4;
	}

	private void RefreshStationScreens()
	{
		if (computers.Count == 0)
		{
			return;
		}
		ClassroomManager instance = MonoSingletonT<ClassroomManager>.Instance;
		if (instance == null)
		{
			return;
		}
		EClassroomState curState = instance.curState;
		int bootFrame = GetBootFrame(instance);
		if (curState == lastScreenState && bootFrame == lastBootFrame)
		{
			return;
		}
		lastScreenState = curState;
		lastBootFrame = bootFrame;
		List<ulong> value;
		using (CollectionPool<List<ulong>, ulong>.Get(out value))
		{
			value.AddRange(computers.Keys);
			foreach (ulong item in value)
			{
				if (computers.TryGetValue(item, out var value2) && value2.IsActive)
				{
					value2.RefreshClassScreen(curState, bootFrame);
				}
			}
		}
	}

	private void RefreshControlArguments()
	{
		InputManager input = MonoSingletonT<InputManager>.Instance;
		controlHintsDirty = !input.CanReadMappedWorldInput;
		controlArguments[2] = Key(eCmdType.Interect1);
		controlArguments[3] = Key(eCmdType.ThrowItem);
		if (InputManager.currentControllerType == ControllerType.Joystick)
		{
			ActionElementMap actionElementMap = input.GamepadBinding("MoveStick", worldOnly: true, out var controller);
			if (actionElementMap == null)
			{
				actionElementMap = input.GamepadBinding("MoveForward", worldOnly: true, out controller);
			}
			string text = "—";
			if (actionElementMap != null)
			{
				InputManager.GetMoveStickGlyph(controller, actionElementMap, out text);
			}
			controlArguments[1] = text;
			controlArguments[4] = text + " ↔";
			controlArguments[5] = text + " ↓";
			controlArguments[6] = controlArguments[2];
		}
		else
		{
			string text2 = Key(eCmdType.MoveForward);
			string text3 = Key(eCmdType.MoveBack);
			string text4 = Key(eCmdType.MoveLeft);
			string text5 = Key(eCmdType.MoveRight);
			controlArguments[1] = string.Join("/", text2, text4, text3, text5);
			controlArguments[4] = text4 + "/" + text5;
			controlArguments[5] = text3;
			controlArguments[6] = text2;
		}
		if (rendererCanvas == null)
		{
			return;
		}
		TextEx[] componentsInChildren = rendererCanvas.GetComponentsInChildren<TextEx>(includeInactive: true);
		foreach (TextEx textEx in componentsInChildren)
		{
			switch (textEx.Key)
			{
			case "UI_Computer_Tip":
			case "UI_Computer_Tip2":
			case "UI_Computer_Tip3":
				textEx.SetKey(textEx.Key, controlArguments);
				break;
			}
		}
		string Key(eCmdType command)
		{
			if (InputManager.currentControllerType == ControllerType.Joystick)
			{
				ActionElementMap actionElementMap2 = input.GamepadBinding(command.ToString(), worldOnly: true, out var _);
				if (!string.IsNullOrEmpty(actionElementMap2?.elementIdentifierName))
				{
					return "[" + actionElementMap2.elementIdentifierName + "]";
				}
				return "—";
			}
			string text6 = input.BindingName(command);
			if (!string.IsNullOrEmpty(text6) && !(text6 == command.ToString()))
			{
				return text6;
			}
			return "—";
		}
	}

	private string ControlHint(string key, int number = 0)
	{
		controlArguments[0] = number;
		return string.Format(SingletonT<LocalizationMgr>.Instance.GetText(key), controlArguments);
	}

	public Texture GetTetrisStaticTexture()
	{
		EnsureRenderView();
		if (!(_renderConfig != null))
		{
			return null;
		}
		return _renderConfig.tetrisStaticTexture;
	}

	public Texture GetGoldMinerStaticTexture()
	{
		EnsureRenderView();
		if (!(_renderConfig != null))
		{
			return null;
		}
		return _renderConfig.goldMinerStaticTexture;
	}

	public Texture GetBreakoutStaticTexture()
	{
		EnsureRenderView();
		if (!(_renderConfig != null))
		{
			return null;
		}
		return _renderConfig.breakoutStaticTexture;
	}

	public void ActivateComputer(ComputerStationComponent computer)
	{
		if (computer != null && !(computer.config == null))
		{
			EnsureRenderView();
			DeactivateComputer(activeComputer);
			activeComputer = computer;
			RefreshControlArguments();
			RenderTexture orCreateScreenTexture = computer.GetOrCreateScreenTexture();
			ClearRenderTexture(orCreateScreenTexture);
			rendererCamera.targetTexture = orCreateScreenTexture;
			rendererCamera.enabled = true;
			rendererCanvas.enabled = true;
			computer.SetRealtimeScreenTexture(orCreateScreenTexture);
			RefreshDesktopIcons(computer);
			RefreshSnakeView(computer, computer.snake);
			RefreshTetrisView(computer);
			RefreshBreakoutView(computer);
			RefreshGoldMinerView(computer);
		}
	}

	private static void ClearRenderTexture(RenderTexture texture)
	{
		if (!(texture == null))
		{
			RenderTexture active = RenderTexture.active;
			RenderTexture.active = texture;
			GL.Clear(clearDepth: true, clearColor: true, Color.white);
			RenderTexture.active = active;
		}
	}

	public void DeactivateComputer(ComputerStationComponent computer)
	{
		if (computer == null)
		{
			return;
		}
		computer.ApplyStaticScreen();
		if (activeComputer == computer)
		{
			activeComputer = null;
			RefreshAppViews(null);
			HideSnakeView();
			if (rendererCamera != null)
			{
				rendererCamera.targetTexture = null;
				rendererCamera.enabled = false;
			}
			if (rendererCanvas != null)
			{
				rendererCanvas.enabled = false;
			}
		}
	}

	public void RefreshDesktopIcons(ComputerStationComponent computer)
	{
		if (computer?.data == null || computer != activeComputer)
		{
			return;
		}
		RefreshAppViews(computer);
		HideSnakeView();
		if (desktopIcons == null)
		{
			return;
		}
		for (int i = 0; i < desktopIcons.Length; i++)
		{
			if (desktopIcons[i] != null)
			{
				Outline outline = desktopIcons[i].GetComponent<Outline>();
				if (outline == null)
				{
					outline = desktopIcons[i].gameObject.AddComponent<Outline>();
					outline.effectDistance = new Vector2(2f, -2f);
					outline.useGraphicAlpha = true;
				}
				outline.effectColor = selectedIconColor;
				outline.enabled = i == computer.data.SelectedIconIndex;
			}
		}
	}

	private void RefreshAppViews(ComputerStationComponent computer)
	{
		ComputerStationData computerStationData = computer?.data;
		if (desktopIcons != null)
		{
			Image[] array = desktopIcons;
			foreach (Image image in array)
			{
				if (image != null)
				{
					image.gameObject.SetActive(computerStationData != null && computerStationData.ForegroundAppID == 0);
				}
			}
		}
		if (_renderConfig?.goldMinerAppView != null)
		{
			_renderConfig.goldMinerAppView.SetActive(computer?.IsGoldMinerForeground ?? false);
		}
		if (_renderConfig?.breakoutAppView != null)
		{
			_renderConfig.breakoutAppView.SetActive(computer?.IsBreakoutForeground ?? false);
		}
		if (_renderConfig?.tetrisAppView != null)
		{
			_renderConfig.tetrisAppView.SetActive(computer?.IsTetrisForeground ?? false);
		}
		if (studyAppViews != null)
		{
			for (int j = 0; j < studyAppViews.Length; j++)
			{
				if (studyAppViews[j] != null)
				{
					studyAppViews[j].SetActive(computerStationData != null && computerStationData.ForegroundAppID == 2 && computerStationData.PageID == j);
				}
			}
		}
		if (snakeAppView != null)
		{
			snakeAppView.SetActive(computerStationData != null && computerStationData.ForegroundAppID == 1);
		}
	}

	public void RefreshGoldMinerView(ComputerStationComponent computer)
	{
		UpdateGoldMinerView(computer, refreshLayout: true);
	}

	internal void UpdateGoldMinerView(ComputerStationComponent computer, bool refreshLayout)
	{
		if (computer == null || computer != activeComputer || !computer.IsGoldMinerForeground || computer.goldMiner == null || _renderConfig?.goldMinerNuggets == null)
		{
			return;
		}
		GoldMinerGame game = computer.goldMiner.game;
		if (refreshLayout)
		{
			RefreshGoldMinerLayout(game);
		}
		else
		{
			int caughtGoldIndex = game.CaughtGoldIndex;
			if (caughtGoldIndex >= 0 && caughtGoldIndex < _renderConfig.goldMinerNuggets.Length)
			{
				Image image = _renderConfig.goldMinerNuggets[caughtGoldIndex];
				if (image != null)
				{
					image.rectTransform.anchoredPosition = game.GetGoldPosition(caughtGoldIndex);
				}
			}
		}
		if (_renderConfig.goldMinerRope != null)
		{
			_renderConfig.goldMinerRope.anchoredPosition = GoldMinerGame.HookOrigin + game.Direction * (game.RopeLength / 2f);
			_renderConfig.goldMinerRope.sizeDelta = new Vector2(3f, game.RopeLength);
			_renderConfig.goldMinerRope.localRotation = Quaternion.Euler(0f, 0f, game.Angle);
		}
		if (_renderConfig.goldMinerHook != null)
		{
			_renderConfig.goldMinerHook.anchoredPosition = game.HookPosition;
			_renderConfig.goldMinerHook.localRotation = Quaternion.Euler(0f, 0f, game.Angle);
		}
	}

	private void RefreshGoldMinerLayout(GoldMinerGame game)
	{
		for (int i = 0; i < _renderConfig.goldMinerNuggets.Length && i < 10; i++)
		{
			Image image = _renderConfig.goldMinerNuggets[i];
			if (image != null)
			{
				image.gameObject.SetActive(game.GoldActive[i]);
				image.rectTransform.anchoredPosition = game.GetGoldPosition(i);
				image.rectTransform.sizeDelta = Vector2.one * (game.GoldRadii[i] * 2f);
			}
			if (_renderConfig.goldMinerItemIcons != null && i < _renderConfig.goldMinerItemIcons.Length && _renderConfig.goldMinerItemIcons[i] != null)
			{
				Image image2 = _renderConfig.goldMinerItemIcons[i];
				image2.sprite = _renderConfig.tetrisItemIcon;
				image2.enabled = game.GoldActive[i] && game.ItemGold[i] && image2.sprite != null;
			}
		}
		if (_renderConfig.goldMinerStatus != null)
		{
			_renderConfig.goldMinerStatus.text = string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Computer_GoldMinerStatus"), game.RemainingGold);
		}
		if (_renderConfig.goldMinerTips != null)
		{
			GoldMinerGame.Phase state = game.State;
			_renderConfig.goldMinerTips.SetLocalizedContent(ControlHint(state switch
			{
				GoldMinerGame.Phase.Ready => "UI_Computer_GoldMinerStart", 
				GoldMinerGame.Phase.Complete => "UI_Computer_GoldMinerRestart", 
				_ => "UI_Computer_GoldMinerFire", 
			}));
		}
	}

	public void RefreshBreakoutView(ComputerStationComponent computer)
	{
		UpdateBreakoutView(computer, refreshBricks: true, refreshLabels: true);
	}

	internal void UpdateBreakoutView(ComputerStationComponent computer, bool refreshBricks, bool refreshLabels)
	{
		if (computer == null || computer != activeComputer || !computer.IsBreakoutForeground || computer.breakout == null || _renderConfig?.breakoutBricks == null)
		{
			return;
		}
		BreakoutGame game = computer.breakout.game;
		if (refreshBricks)
		{
			RefreshBreakoutBricks(game);
		}
		if (_renderConfig.breakoutPaddle != null)
		{
			_renderConfig.breakoutPaddle.anchoredPosition = new Vector2(game.PaddleX, -185f);
		}
		if (_renderConfig.breakoutBall != null)
		{
			_renderConfig.breakoutBall.anchoredPosition = game.BallPosition;
			if (refreshLabels)
			{
				_renderConfig.breakoutBall.gameObject.SetActive(game.IsStarted && !game.IsFinished);
			}
		}
		if (refreshLabels)
		{
			if (_renderConfig.breakoutStatus != null)
			{
				_renderConfig.breakoutStatus.text = string.Format(SingletonT<LocalizationMgr>.Instance.GetText("UI_Computer_BreakoutStatus"), game.Lives, game.RemainingBricks);
			}
			if (_renderConfig.breakoutTips != null)
			{
				string key = (game.IsFinished ? "UI_Computer_BreakoutRestart" : (game.IsLaunched ? "UI_Computer_BreakoutControls" : "UI_Computer_BreakoutLaunch"));
				_renderConfig.breakoutTips.SetLocalizedContent(ControlHint(key));
			}
		}
	}

	private void RefreshBreakoutBricks(BreakoutGame game)
	{
		for (int i = 0; i < _renderConfig.breakoutBricks.Length && i < game.Bricks.Length; i++)
		{
			Image image = _renderConfig.breakoutBricks[i];
			if (image != null)
			{
				image.gameObject.SetActive(game.Bricks[i]);
			}
			if (_renderConfig.breakoutItemIcons != null && i < _renderConfig.breakoutItemIcons.Length && _renderConfig.breakoutItemIcons[i] != null)
			{
				Image image2 = _renderConfig.breakoutItemIcons[i];
				image2.sprite = _renderConfig.tetrisItemIcon;
				image2.enabled = game.Bricks[i] && game.ItemBricks[i] && image2.sprite != null;
			}
		}
	}

	public void RefreshTetrisView(ComputerStationComponent computer)
	{
		UpdateTetrisView(computer, fullBoard: true);
	}

	internal void UpdateTetrisView(ComputerStationComponent computer, bool fullBoard)
	{
		if (computer != activeComputer || computer == null || !computer.IsTetrisForeground || _renderConfig?.tetrisCells == null || computer.tetris == null)
		{
			return;
		}
		TetrisGame game = computer.tetris.game;
		Image[] cells = _renderConfig.tetrisCells;
		if (fullBoard)
		{
			for (int i = 0; i < 20; i++)
			{
				for (int j = 0; j < 10; j++)
				{
					DrawBoardCell(j, i);
				}
			}
		}
		else
		{
			for (int k = 0; k < displayedTetrisCellCount; k++)
			{
				Vector2Int vector2Int = displayedTetrisPiece[k];
				DrawBoardCell(vector2Int.x, vector2Int.y);
			}
		}
		displayedTetrisCellCount = 0;
		if (game.IsRunning)
		{
			for (int l = 0; l < 4; l++)
			{
				Vector2Int cell = game.GetCell(l);
				if (cell.y >= 0 && cell.y < 20)
				{
					displayedTetrisPiece[displayedTetrisCellCount++] = cell;
					DrawCell(cell.x, cell.y, game.ColorIndex, l == game.ItemCellIndex);
				}
			}
		}
		if (fullBoard)
		{
			if (_renderConfig.tetrisStatus != null)
			{
				_renderConfig.tetrisStatus.SetLocalizedContent(ControlHint(game.IsDead ? "UI_Computer_TetrisGameOver" : "UI_Computer_TetrisLines", game.Lines));
			}
			if (_renderConfig.tetrisTips != null)
			{
				_renderConfig.tetrisTips.SetLocalizedContent(ControlHint("UI_Computer_TetrisInteractControls"));
			}
		}
		void DrawBoardCell(int x, int y)
		{
			bool flag = game.Board[x, y] != 0;
			DrawCell(x, y, flag ? game.ColorIndex : 0, flag && game.ItemCells[x, y]);
		}
		void DrawCell(int x, int y, int color, bool item)
		{
			int num = y * 10 + x;
			if (num < cells.Length && !(cells[num] == null))
			{
				cells[num].color = TetrisColors[color];
				RefreshTetrisItem(num, item);
			}
		}
	}

	private void RefreshTetrisItem(int index, bool visible)
	{
		Image[] tetrisItemCells = _renderConfig.tetrisItemCells;
		if (tetrisItemCells != null && index >= 0 && index < tetrisItemCells.Length && !(tetrisItemCells[index] == null))
		{
			tetrisItemCells[index].sprite = _renderConfig.tetrisItemIcon;
			tetrisItemCells[index].enabled = visible && _renderConfig.tetrisItemIcon != null;
		}
	}

	public void RefreshSnakeView(ComputerStationComponent computer, SnakeComponent snake)
	{
		if (computer == null || computer != activeComputer)
		{
			return;
		}
		if (snakeSegments == null || snake == null || !computer.IsSnakeForeground)
		{
			HideSnakeView();
			return;
		}
		if (snakeBackground != null)
		{
			snakeBackground.enabled = true;
		}
		if (tips != null)
		{
			tips.gameObject.SetActive(value: true);
		}
		IReadOnlyList<Vector2Int> body = snake.GetBody();
		for (int i = 0; i < snakeSegments.Length; i++)
		{
			Image image = snakeSegments[i];
			if (!(image == null) && (image.enabled = i < body.Count))
			{
				image.rectTransform.anchoredPosition = ToSnakePosition(body[i]);
			}
		}
		if (snakeFood != null)
		{
			RefreshFoodIcon(snake.IsItemFood);
			snakeFood.enabled = !snake.IsDead;
			snakeFood.rectTransform.anchoredPosition = ToSnakePosition(snake.GetFood());
		}
		if (snakeEnd != null)
		{
			if (snake.IsDead)
			{
				snakeEnd.SetLocalizedContent(ControlHint("UI_Computer_Tip4", snake.data.Score));
			}
			snakeEnd.gameObject.SetActive(snake.IsDead);
		}
	}

	private void RefreshFoodIcon(bool isItemFood)
	{
		if (_defaultFoodImage != snakeFood)
		{
			_defaultFoodImage = snakeFood;
			_defaultFoodSprite = snakeFood.sprite;
			_defaultFoodColor = snakeFood.color;
		}
		Sprite sprite = ((!isItemFood) ? null : _renderConfig?.tetrisItemIcon);
		snakeFood.sprite = ((sprite != null) ? sprite : _defaultFoodSprite);
		snakeFood.color = ((sprite != null) ? Color.white : _defaultFoodColor);
	}

	private void HideSnakeView()
	{
		if (tips != null)
		{
			tips.gameObject.SetActive(value: false);
		}
		if (snakeEnd != null)
		{
			snakeEnd.gameObject.SetActive(value: false);
		}
		if (snakeSegments != null)
		{
			for (int i = 0; i < snakeSegments.Length; i++)
			{
				if (snakeSegments[i] != null)
				{
					snakeSegments[i].enabled = false;
				}
			}
		}
		if (snakeFood != null)
		{
			snakeFood.enabled = false;
		}
		if (snakeBackground != null)
		{
			snakeBackground.enabled = false;
		}
	}

	private Vector2 ToSnakePosition(Vector2Int position)
	{
		Vector2 obj = ((rendererCanvas != null) ? rendererCanvas.GetComponent<RectTransform>().rect.size : new Vector2(512f, 512f));
		Vector2 vector = ((snakeSegments != null && snakeSegments.Length != 0 && snakeSegments[0] != null) ? snakeSegments[0].rectTransform.rect.size : new Vector2(24f, 24f));
		Vector2 vector2 = (obj - vector) * 0.5f;
		return new Vector2(Mathf.Lerp(0f - vector2.x, vector2.x, (float)position.x / (float)(SnakeComponent.BoardWidth - 1)), Mathf.Lerp(0f - vector2.y, vector2.y, (float)position.y / (float)(SnakeComponent.BoardHeight - 1)));
	}

	private void EnsureRenderView()
	{
		if (rendererCamera != null && rendererCanvas != null && desktopIcons != null)
		{
			Transform transform = rendererCamera.transform.parent;
			if (transform == null || transform.GetComponent<Camera>() != null)
			{
				GameObject gameObject = new GameObject("ClassroomComputerRenderRoot");
				gameObject.transform.SetParent(base.transform, worldPositionStays: false);
				rendererCamera.transform.SetParent(gameObject.transform, worldPositionStays: false);
				rendererCanvas.transform.SetParent(gameObject.transform, worldPositionStays: false);
				transform = (_renderRoot = gameObject.transform);
			}
			if (transform != null && rendererCanvas.transform.parent != transform)
			{
				rendererCanvas.transform.SetParent(transform, worldPositionStays: false);
			}
			rendererCamera.transform.localPosition = new Vector3(0f, 0f, -1f);
			rendererCamera.transform.localRotation = Quaternion.identity;
			rendererCanvas.transform.localPosition = Vector3.zero;
			rendererCanvas.transform.localRotation = Quaternion.identity;
			rendererCanvas.worldCamera = rendererCamera;
		}
		else if (!TryCreatePrefabRenderView())
		{
			GameObject gameObject2 = new GameObject("ClassroomComputerRenderView");
			gameObject2.transform.SetParent(base.transform, worldPositionStays: false);
			_renderRoot = gameObject2.transform;
			GameObject gameObject3 = new GameObject("RendererCamera");
			gameObject3.transform.SetParent(_renderRoot, worldPositionStays: false);
			rendererCamera = gameObject3.AddComponent<Camera>();
			rendererCamera.orthographic = true;
			rendererCamera.orthographicSize = 0.256f;
			rendererCamera.aspect = 1f;
			rendererCamera.nearClipPlane = 0.01f;
			rendererCamera.farClipPlane = 2f;
			rendererCamera.clearFlags = CameraClearFlags.Color;
			rendererCamera.backgroundColor = Color.white;
			rendererCamera.cullingMask = int.MinValue;
			rendererCamera.transform.localPosition = new Vector3(0f, 0f, -1f);
			rendererCamera.transform.localRotation = Quaternion.identity;
			rendererCamera.enabled = false;
			GameObject gameObject4 = new GameObject("ComputerRendererCanvas", typeof(RectTransform), typeof(Canvas));
			gameObject4.transform.SetParent(_renderRoot, worldPositionStays: false);
			rendererCanvas = gameObject4.GetComponent<Canvas>();
			rendererCanvas.renderMode = RenderMode.WorldSpace;
			rendererCanvas.worldCamera = rendererCamera;
			rendererCanvas.sortingOrder = 0;
			RectTransform component = rendererCanvas.GetComponent<RectTransform>();
			gameObject4.transform.localPosition = Vector3.zero;
			gameObject4.transform.localRotation = Quaternion.identity;
			component.sizeDelta = new Vector2(512f, 512f);
			component.localScale = Vector3.one * 0.001f;
			Stretch(CreateImage("DesktopBackground", gameObject4.transform, Color.white).rectTransform);
			desktopIcons = new Image[5];
			for (int i = 0; i < desktopIcons.Length; i++)
			{
				Image image = CreateImage("Icon_" + i, gameObject4.transform, Color.white);
				RectTransform rectTransform = image.rectTransform;
				rectTransform.anchorMin = new Vector2(0f, 1f);
				rectTransform.anchorMax = new Vector2(0f, 1f);
				rectTransform.pivot = new Vector2(0f, 1f);
				rectTransform.sizeDelta = new Vector2(64f, 64f);
				rectTransform.anchoredPosition = new Vector2(32f, -32f - (float)i * 96f);
				desktopIcons[i] = image;
			}
			snakeBackground = CreateImage("SnakeBackground", gameObject4.transform, new Color(0.08f, 0.08f, 0.08f));
			Stretch(snakeBackground.rectTransform);
			snakeBackground.enabled = false;
			snakeSegments = new Image[128];
			for (int j = 0; j < snakeSegments.Length; j++)
			{
				Image image2 = CreateImage("SnakeSegment_" + j, gameObject4.transform, new Color(0.2f, 0.85f, 0.25f));
				image2.rectTransform.sizeDelta = new Vector2(24f, 24f);
				image2.enabled = false;
				snakeSegments[j] = image2;
			}
			snakeFood = CreateImage("SnakeFood", gameObject4.transform, new Color(0.95f, 0.2f, 0.2f));
			snakeFood.rectTransform.sizeDelta = new Vector2(20f, 20f);
			snakeFood.enabled = false;
			rendererCanvas.enabled = false;
		}
	}

	private static Image CreateImage(string name, Transform parent, Color color)
	{
		GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Image));
		obj.transform.SetParent(parent, worldPositionStays: false);
		Image component = obj.GetComponent<Image>();
		component.color = color;
		return component;
	}

	private bool TryCreatePrefabRenderView()
	{
		_renderViewRequest = AssetsMgr.Load<GameObject>("Assets/Pack/UI/ComputerRenderer/ClassroomComputerRenderView.prefab");
		GameObject gameObject = _renderViewRequest?.asset as GameObject;
		if (gameObject == null)
		{
			if (_renderViewRequest != null)
			{
				AssetsMgr.Unload(_renderViewRequest);
				_renderViewRequest = null;
			}
			return false;
		}
		GameObject gameObject2 = Object.Instantiate(gameObject, base.transform, worldPositionStays: false);
		ComputerRenderConfig component = gameObject2.GetComponent<ComputerRenderConfig>();
		if (component == null || component.rendererCamera == null || component.rendererCanvas == null || component.desktopIcons == null || component.snakeSegments == null)
		{
			Object.Destroy(gameObject2);
			AssetsMgr.Unload(_renderViewRequest);
			_renderViewRequest = null;
			return false;
		}
		_renderConfig = component;
		_renderRoot = gameObject2.transform;
		rendererCamera = component.rendererCamera;
		rendererCanvas = component.rendererCanvas;
		desktopIcons = component.desktopIcons;
		studyAppViews = component.studyAppViews;
		_studyAppConfigs = component.studyAppConfigs;
		snakeAppView = component.snakeAppView;
		snakeSegments = component.snakeSegments;
		snakeBackground = component.snakeBackground;
		snakeFood = component.snakeFood;
		snakeEnd = component.snakeEnd;
		tips = component.tips;
		RefreshAppViews(null);
		if (tips != null)
		{
			tips.gameObject.SetActive(value: false);
		}
		if (snakeEnd != null)
		{
			snakeEnd.gameObject.SetActive(value: false);
		}
		rendererCanvas.worldCamera = rendererCamera;
		rendererCamera.enabled = false;
		rendererCanvas.enabled = false;
		return true;
	}

	private static void Stretch(RectTransform rect)
	{
		rect.anchorMin = Vector2.zero;
		rect.anchorMax = Vector2.one;
		rect.offsetMin = Vector2.zero;
		rect.offsetMax = Vector2.zero;
	}

	private static void SetLayerRecursively(GameObject target, int layer)
	{
		target.layer = layer;
		foreach (Transform item in target.transform)
		{
			SetLayerRecursively(item.gameObject, layer);
		}
	}

	private void OnDestroy()
	{
		MsgCenter.UnRegister(151, this);
		MsgCenter.UnRegister(292, this);
		MsgCenter.UnRegister(1001, this);
		if (activeComputer != null)
		{
			activeComputer.ApplyStaticScreen();
		}
		activeComputer = null;
		if (snakeFood != null && _defaultFoodImage == snakeFood)
		{
			snakeFood.sprite = _defaultFoodSprite;
			snakeFood.color = _defaultFoodColor;
		}
		_defaultFoodImage = null;
		_defaultFoodSprite = null;
		if (_renderRoot != null)
		{
			Object.Destroy(_renderRoot.gameObject);
			_renderRoot = null;
		}
		if (_renderViewRequest != null)
		{
			AssetsMgr.Unload(_renderViewRequest);
			_renderViewRequest = null;
		}
	}

	public RenderTexture GetSharedScreenTexture()
	{
		return activeComputer?.GetOrCreateScreenTexture();
	}

	public ComputerStudyAppConfig GetStudyAppConfig(int pageID)
	{
		if (_studyAppConfigs == null)
		{
			EnsureRenderView();
		}
		if (_studyAppConfigs == null || pageID < 0 || pageID >= _studyAppConfigs.Length)
		{
			return null;
		}
		return _studyAppConfigs[pageID];
	}

	public void Register(ComputerStationComponent computer)
	{
		if (computer?.owner != null)
		{
			InvalidateChairIndex();
			computers[computer.owner.UID] = computer;
			SetComputerForeground(computer.owner.UID, (computer.data != null) ? computer.data.ForegroundAppID : 0);
		}
	}

	public void Unregister(ComputerStationComponent computer)
	{
		if (computer?.owner != null)
		{
			DeactivateComputer(computer);
			computers.Remove(computer.owner.UID);
			InvalidateChairIndex();
			if (_playingGameComputerUIDs.Remove(computer.owner.UID))
			{
				MsgCenter.Broadcast(MsgID.OnPlayingGameComputerCountChanged, _playingGameComputerUIDs.Count);
			}
		}
	}

	internal void InvalidateChairIndex()
	{
		chairIndexDirty = true;
		ChairIndexVersion++;
	}

	public ComputerStationComponent FindByChair(ChairComponent chair, bool immediate = true)
	{
		if (chair?.owner == null)
		{
			return null;
		}
		if (chairIndexDirty || (hasUnresolvedChairs && !stationsByChair.ContainsKey(chair) && (immediate || Time.unscaledTime >= nextChairRetry)))
		{
			stationsByChair.Clear();
			hasUnresolvedChairs = false;
			foreach (ComputerStationComponent value2 in computers.Values)
			{
				ChairComponent chairComponent = value2?.chair;
				if (chairComponent?.owner != null)
				{
					stationsByChair.TryAdd(chairComponent, value2);
				}
				else
				{
					hasUnresolvedChairs = true;
				}
			}
			nextChairRetry = Time.unscaledTime + 0.1f;
			chairIndexDirty = false;
		}
		if (!stationsByChair.TryGetValue(chair, out var value))
		{
			return null;
		}
		return value;
	}

	public void SetComputerForeground(ulong computerUID, int foregroundAppID)
	{
		if (computerUID != 0L && ((foregroundAppID == 1 || foregroundAppID == 3 || foregroundAppID == 4 || foregroundAppID == 5) ? _playingGameComputerUIDs.Add(computerUID) : _playingGameComputerUIDs.Remove(computerUID)))
		{
			MsgCenter.Broadcast(MsgID.OnPlayingGameComputerCountChanged, _playingGameComputerUIDs.Count);
		}
	}
}
