using System;
using System.Collections.Generic;
using Cinemachine;
using Cysharp.Threading.Tasks;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.UI;

public class ExamPaperView : MonoBehaviour
{
	private sealed class BlankPaper
	{
		internal RenderTexture texture;

		internal Material material;

		internal int users;

		internal ExamPaperLayout.Slot[] layout;

		internal ExamPaperFonts.QuestionText[] questionText;

		private readonly (ELanguage, Font, string, int, int, float) settings;

		private readonly (int, ExamQuestionType, string, string)?[] content;

		internal BlankPaper(ExamPaperView view)
		{
			settings = Settings(view);
			content = Array.ConvertAll(view.questions, Question);
		}

		private static (ELanguage, Font, string, int, int, float) Settings(ExamPaperView view)
		{
			ExamPaperConfig config = view.Controller.config;
			return (SingletonT<LocalizationMgr>.Instance.GetCurrentLanguage(), config.font, view.title, config.questionFontSize, config.answerFontSize, config.answerSpacing);
		}

		private static (int, ExamQuestionType, string, string)? Question(ExamQuestion question)
		{
			if (question == null)
			{
				return null;
			}
			return (question.number, question.type, question.promptLanguageKey, question.answerLanguageKey);
		}

		internal bool Matches(ExamPaperView view)
		{
			if (!settings.Equals(Settings(view)) || content.Length != view.questions.Length)
			{
				return false;
			}
			for (int i = 0; i < content.Length; i++)
			{
				if (!Nullable.Equals<(int, ExamQuestionType, string, string)>(content[i], Question(view.questions[i])))
				{
					return false;
				}
			}
			return true;
		}
	}

	private Renderer paperRenderer;

	private Font font;

	private string title = string.Empty;

	private ExamQuestion[] questions = Array.Empty<ExamQuestion>();

	private static ExamPaperView active;

	private static int menuInputFrame = -1;

	private TargetComponent interactionTarget;

	private bool targetSearchWasPaused;

	private const string PaperCameraName = "ExamPaperInteractionCamera";

	private static CinemachineCore.GetBlendOverrideDelegate previousBlendOverride;

	private static bool blendOverrideInstalled;

	private static RenderTexture texture;

	private static Camera renderCamera;

	private static int enabledViews;

	private const int MaxRendersPerFrame = 2;

	private static readonly ProfilerMarker paperRenderMarker = new ProfilerMarker("Exam.Paper.Render");

	private static int renderQueueFrame = -1;

	private static readonly LinkedList<ExamPaperView> snapshotQueue = new LinkedList<ExamPaperView>();

	private LinkedListNode<ExamPaperView> snapshotQueueNode;

	private bool displayDirty;

	private int lastHighlightedQuestion = -1;

	private Camera interactionCamera;

	private CinemachineVirtualCamera paperCamera;

	private Vector2 lookCenter;

	private Vector2 lookTarget;

	private Vector2 lookCurrent;

	private int lookUpdateFrame = -1;

	private static GameObject renderRoot;

	private static Text heading;

	private static Text[] questionViews;

	private static Text[] answerViews;

	private static Image[] questionHighlights;

	private ExamPaperLayout.Slot[] layout;

	private ExamPaperFonts.QuestionText[] questionText;

	private int layoutQuestionSize;

	private int layoutAnswerSize;

	private float layoutAnswerSpacing;

	private static Material screenMaterial;

	private static Font defaultFont;

	private Material originalMaterial;

	private Renderer displayRenderer;

	private RenderTexture snapshot;

	private Material snapshotMaterial;

	private BlankPaper blankPaper;

	private static readonly List<BlankPaper> blankPapers = new List<BlankPaper>();

	private bool snapshotDirty;

	private int selected;

	private bool writingHeld;

	private bool waitForInputRelease;

	private bool writingProgressVisible;

	private bool previousInputFrozen;

	private StudentExamComponent examSession;

	private const float PaperWidth = 1536f;

	private const float PaperHeight = 1024f;

	private const float ColumnWidth = 688f;

	private const float BodyHeight = 880f;

	private int selectionVersion = -1;

	private int automaticQuestionIndex = -1;

	private float nextQuestionExpiry;

	private bool DemoInspirationEnabled
	{
		get
		{
			ExamPaperComponent controller = Controller;
			if (controller == null)
			{
				return false;
			}
			return controller.config?.enableDemoInspiration == true;
		}
	}

	public ExamPaperState State { get; private set; } = new ExamPaperState();

	public ExamPaperComponent Controller { get; private set; }

	public static bool IsViewingPaper => active != null;

	public bool IsInteracting => active == this;

	private Material StaticPaperMaterial
	{
		get
		{
			if (blankPaper == null)
			{
				return snapshotMaterial;
			}
			return blankPaper.material;
		}
	}

	public static bool HandleMenuInput(eCmdType command, eClickType click)
	{
		if (active == null || (command != eCmdType.Menu && command != eCmdType.UIEscape))
		{
			return false;
		}
		if (click != eClickType.Click || menuInputFrame == Time.frameCount)
		{
			return true;
		}
		menuInputFrame = Time.frameCount;
		active.SuspendPaperInput();
		if (MonoSingletonT<InputManager>.Instance.isCursorShowing || SingletonT<UIManager>.Instance.HasExpressionBlockingUI)
		{
			SingletonT<UIManager>.Instance.GetCmdInput(eCmdType.UIEscape, eClickType.Click, 0f);
		}
		else
		{
			SingletonT<UIManager>.Instance.ShowUI(EUIWindowType.Menu).Forget();
		}
		return true;
	}

	internal static void HandlePostureBack(InputManager input)
	{
		if (active != null && !active.waitForInputRelease && input.CanReadMappedWorldInput && input.PlayerInputContext == null && !input.FrozedAllWithoutBase && !input.FrozedAllWithoutMove && !SingletonT<UIManager>.Instance.HasExpressionBlockingUI && menuInputFrame != Time.frameCount)
		{
			active.Exit();
		}
	}

	private static CinemachineBlendDefinition PaperBlend(ICinemachineCamera from, ICinemachineCamera to, CinemachineBlendDefinition blend, MonoBehaviour owner)
	{
		if (from?.Name == "ExamPaperInteractionCamera" || to?.Name == "ExamPaperInteractionCamera")
		{
			return new CinemachineBlendDefinition(CinemachineBlendDefinition.Style.EaseInOut, 0.25f);
		}
		if (previousBlendOverride == null)
		{
			return blend;
		}
		return previousBlendOverride(from, to, blend, owner);
	}

	public static bool TryGetHeadRotation(Unit player, out Quaternion rotation)
	{
		rotation = Quaternion.identity;
		if (active == null || player == null || !player.isLocalPlayer || active.paperCamera == null || active.Controller == null || !active.Controller.CanBeUsedBy(player))
		{
			return false;
		}
		active.UpdateLookRotation();
		rotation = active.paperCamera.transform.rotation;
		return true;
	}

	public static bool TryHandleLookInput(Unit player, eCmdType command, float delta, CameraComponent camera)
	{
		if (active == null || player == null || !player.isLocalPlayer)
		{
			return false;
		}
		if (active.Controller?.config == null)
		{
			return false;
		}
		if (!MonoSingletonT<InputManager>.Instance.CanReadMappedWorldInput || SingletonT<UIManager>.Instance.HasExpressionBlockingUI)
		{
			return true;
		}
		Vector2 lookSensitivity = camera.GetLookSensitivity(command);
		switch (command)
		{
		case eCmdType.RotateCameraX:
			active.ApplyLookInput(new Vector2(delta * lookSensitivity.x * ConfigManager.LevelInteractionSetting.examLookSensitivity, 0f));
			break;
		case eCmdType.RotateCameraY:
			active.ApplyLookInput(new Vector2(0f, (0f - delta) * lookSensitivity.y * ConfigManager.LevelInteractionSetting.examLookSensitivity));
			break;
		}
		return true;
	}

	private void ApplyLookInput(Vector2 angleDelta)
	{
		_ = Controller.config;
		Vector2 b = new Vector2(Mathf.Clamp(ConfigManager.LevelInteractionSetting.examLookYawLimit, 1f, 60f), Mathf.Clamp(ConfigManager.LevelInteractionSetting.examLookPitchLimit, 1f, 60f));
		Vector2 vector = new Vector2(Mathf.DeltaAngle(lookCenter.x, lookTarget.x) / b.x, (lookTarget.y - lookCenter.y) / b.y);
		vector = CameraComponent.ApplyLookConeInput(delta: new Vector2(angleDelta.x / b.x, angleDelta.y / b.y), offset: Vector2.ClampMagnitude(vector, 1f), softBoundary: ConfigManager.LevelInteractionSetting.examLookSoftBoundary);
		lookTarget = lookCenter + Vector2.Scale(vector, b);
		lookTarget.y = Mathf.Clamp(lookTarget.y, -89f, 89f);
	}

	private void LateUpdate()
	{
		UpdateLookRotation();
		if (active == this)
		{
			int num = (writingHeld ? selected : (-1));
			if (lastHighlightedQuestion != num)
			{
				lastHighlightedQuestion = num;
				DrawPaper();
			}
		}
		ProcessRenderQueue();
	}

	private static void ProcessRenderQueue()
	{
		if (renderQueueFrame == Time.frameCount)
		{
			return;
		}
		renderQueueFrame = Time.frameCount;
		int num = 2;
		if (active != null && active.displayDirty)
		{
			active.RenderPaper(texture, highlight: true);
			active.displayDirty = false;
			num--;
		}
		while (num > 0 && snapshotQueue.Count > 0)
		{
			ExamPaperView examPaperView = ((active != null && active.snapshotQueueNode != null) ? active : snapshotQueue.First.Value);
			examPaperView.CancelQueuedSnapshot();
			if (examPaperView.isActiveAndEnabled && !(examPaperView.Controller?.config == null) && !(examPaperView.paperRenderer == null) && examPaperView.snapshotDirty && examPaperView.RefreshSnapshot())
			{
				num--;
			}
		}
	}

	private void QueueSnapshot()
	{
		snapshotDirty = true;
		if (base.isActiveAndEnabled && Controller != null && snapshotQueueNode == null)
		{
			snapshotQueueNode = snapshotQueue.AddLast(this);
		}
	}

	private void CancelQueuedSnapshot()
	{
		if (snapshotQueueNode != null)
		{
			snapshotQueue.Remove(snapshotQueueNode);
			snapshotQueueNode = null;
		}
	}

	private void UpdateLookRotation()
	{
		if (!(active != this) && !(paperCamera == null) && !(Controller?.config == null) && lookUpdateFrame != Time.frameCount)
		{
			lookUpdateFrame = Time.frameCount;
			ApplyLookInput(Vector2.zero);
			float t = 1f - Mathf.Exp((0f - ConfigManager.LevelInteractionSetting.examLookSmoothSpeed) * Time.unscaledDeltaTime);
			lookCurrent = Vector2.Lerp(lookCurrent, lookTarget, t);
			paperCamera.transform.rotation = Quaternion.Euler(lookCurrent.y, lookCurrent.x, 0f);
		}
	}

	private void RefreshWritingProgress()
	{
		if (writingHeld)
		{
			writingProgressVisible = true;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: true, Mathf.Clamp01(State.Progress));
		}
		else if (writingProgressVisible)
		{
			writingProgressVisible = false;
			MsgCenter.Broadcast(MsgID.OnHoldStateChanged, argument0: false, 0f);
		}
	}

	private void OnEnable()
	{
		layout = null;
		enabledViews++;
		MsgCenter.Register<ESettingType, string>(1001, OnPaperSettingChanged);
		if (NeedsConfiguredSnapshot())
		{
			QueueSnapshot();
		}
	}

	private bool NeedsConfiguredSnapshot()
	{
		if (string.IsNullOrWhiteSpace(title) && State.CompletedCount <= 0)
		{
			return Array.Exists(questions, (ExamQuestion q) => q != null && (q.type == ExamQuestionType.ShortAnswer || ExamPaperText.HasLocalizedPrompt(q)));
		}
		return true;
	}

	private void OnPaperSettingChanged(ESettingType setting, string value)
	{
		if (setting == ESettingType.Language && (!string.IsNullOrWhiteSpace(title) || Array.Exists(questions, ExamPaperText.HasLocalizedContent)))
		{
			layout = null;
			QueueSnapshot();
			DrawPaper();
		}
	}

	private void EnsureDisplay()
	{
		if (font == null)
		{
			font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
		}
		if (renderRoot == null)
		{
			CreateDisplay();
		}
		CaptureRenderer();
		displayRenderer.sharedMaterial = screenMaterial;
	}

	private void CaptureRenderer()
	{
		if (!(displayRenderer != null))
		{
			displayRenderer = paperRenderer;
			originalMaterial = displayRenderer.sharedMaterial;
		}
	}

	private void CreateDisplay()
	{
		texture = new RenderTexture(1536, 1024, 16)
		{
			name = "ExamPaper",
			antiAliasing = 1
		};
		texture.Create();
		renderRoot = new GameObject("ExamPaperRender");
		renderRoot.transform.position = new Vector3(20000f, -20000f, 0f);
		GameObject obj = new GameObject("Camera");
		obj.transform.SetParent(renderRoot.transform, worldPositionStays: false);
		obj.transform.localPosition = new Vector3(0f, 0f, -2f);
		renderCamera = obj.AddComponent<Camera>();
		renderCamera.orthographic = true;
		renderCamera.orthographicSize = 0.512f;
		renderCamera.aspect = 1.5f;
		renderCamera.nearClipPlane = 0.1f;
		renderCamera.farClipPlane = 3f;
		renderCamera.cullingMask = int.MinValue;
		renderCamera.clearFlags = CameraClearFlags.Color;
		renderCamera.backgroundColor = new Color(1f, 0.98f, 0.9f);
		renderCamera.targetTexture = texture;
		renderCamera.enabled = false;
		GameObject gameObject = new GameObject("PaperCanvas", typeof(RectTransform), typeof(Canvas));
		gameObject.layer = 31;
		gameObject.transform.SetParent(renderRoot.transform, worldPositionStays: false);
		Canvas component = gameObject.GetComponent<Canvas>();
		component.renderMode = RenderMode.WorldSpace;
		component.worldCamera = renderCamera;
		RectTransform component2 = gameObject.GetComponent<RectTransform>();
		component2.sizeDelta = new Vector2(1536f, 1024f);
		component2.localScale = Vector3.one * 0.001f;
		heading = CreateText(gameObject.transform, "Title", new Vector2(1456f, 64f), new Vector2(0f, 456f));
		heading.fontSize = 36;
		heading.alignment = TextAnchor.MiddleCenter;
		GameObject obj2 = new GameObject("ColumnDivider", typeof(RectTransform), typeof(Image));
		obj2.layer = 31;
		obj2.transform.SetParent(gameObject.transform, worldPositionStays: false);
		obj2.GetComponent<Image>().color = new Color(0.6f, 0.57f, 0.5f, 0.4f);
		obj2.GetComponent<RectTransform>().sizeDelta = new Vector2(2f, 880f);
		obj2.GetComponent<RectTransform>().anchoredPosition = new Vector2(0f, -32f);
		BuildQuestionViews();
		screenMaterial = new Material(Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Texture"));
		screenMaterial.mainTexture = texture;
		if (screenMaterial.HasProperty("_BaseMap"))
		{
			screenMaterial.SetTexture("_BaseMap", texture);
		}
	}

	public void Bind(ExamPaperComponent controller, ExamPaperConfig config, ExamPaperState state)
	{
		Exit();
		State.AnswerCompleted -= OnAnswerCompleted;
		ReleaseSnapshot();
		Controller = controller;
		State = state;
		State.AnswerCompleted += OnAnswerCompleted;
		selectionVersion = -1;
		questions = config.questions ?? Array.Empty<ExamQuestion>();
		layout = null;
		questionText = null;
		title = config.title;
		paperRenderer = config.paperRenderer;
		font = config.font;
		selected = -1;
		snapshotDirty = NeedsConfiguredSnapshot();
		if (snapshotDirty)
		{
			QueueSnapshot();
		}
	}

	public void Unbind()
	{
		Exit();
		State.AnswerCompleted -= OnAnswerCompleted;
		ReleaseSnapshot();
		snapshotDirty = false;
		layout = null;
		questionText = null;
		Controller = null;
	}

	private void OnAnswerCompleted(int number)
	{
		QueueSnapshot();
		DrawPaper();
	}

	public void RefreshAnswers()
	{
		QueueSnapshot();
		DrawPaper();
	}

	public bool GrantInspiration(int questionNumber)
	{
		if (Controller != null)
		{
			return Controller.GrantInspiration(questionNumber);
		}
		return false;
	}

	private void SuspendPaperInput()
	{
		waitForInputRelease = true;
		writingHeld = false;
		Controller?.InterruptWriting();
		examSession?.SetWriting(writing: false);
		RefreshWritingProgress();
	}

	public void Tick()
	{
		if (active != this || Controller == null)
		{
			return;
		}
		if (SingletonT<UIManager>.Instance.IsUIOpen(EUIWindowType.Interection))
		{
			Controller.OnDisSelect();
		}
		Unit unit = MonoSingletonT<UnitManager>.Instance?.localPlayer;
		if (!Controller.CanBeUsedBy(unit))
		{
			Exit();
			return;
		}
		InputManager instance = MonoSingletonT<InputManager>.Instance;
		if (instance == null || !instance.CanReadMappedWorldInput || instance.PlayerInputContext != null || instance.FrozedAllWithoutBase || instance.FrozedAllWithoutMove || SingletonT<UIManager>.Instance.HasExpressionBlockingUI || menuInputFrame == Time.frameCount)
		{
			SuspendPaperInput();
			return;
		}
		if (waitForInputRelease)
		{
			waitForInputRelease = instance.ReadActionButton("UseItem") || instance.ReadContextButton("ThrowItem", "Crawl") || instance.ReadActionButton("Jump");
			return;
		}
		if (instance.ReadActionButtonDown("ThrowItem") && !instance.ActionFromGamepad(eCmdType.ThrowItem))
		{
			Exit();
			return;
		}
		if (instance.ReadActionButtonUp("Jump") && !instance.JumpStartedOnGamepad)
		{
			Exit();
			unit?.GetComponent<InputComponent>()?.GetCmdInput(eCmdType.Jump, eClickType.Release, 0f);
			return;
		}
		if (DemoInspirationEnabled && Input.GetKeyDown(KeyCode.G))
		{
			ExamQuestion examQuestion = Array.Find(questions, (ExamQuestion q) => q != null && !State.IsCompleted(q.number));
			if (examQuestion != null)
			{
				GrantInspiration(examQuestion.number);
			}
		}
		if (!writingHeld)
		{
			RefreshAutomaticQuestion();
		}
		if (instance.ReadActionButtonDown("UseItem") && Controller.IsProgressReady(unit))
		{
			string text = (State.AreAllCompleted(questions) ? "Exam_PaperCompleted" : ((selected < 0) ? "Exam_NoInspiration" : null));
			if (text != null)
			{
				writingHeld = false;
				MonoSingletonT<GameNotifyManager>.Instance.ShowRejected(text);
			}
			else
			{
				writingHeld = Controller.BeginWriting(questions[selected].number);
			}
			examSession?.SetWriting(writingHeld);
		}
		if (writingHeld && (instance.ReadActionButtonUp("UseItem") || !instance.ReadActionButton("UseItem")))
		{
			writingHeld = false;
			Controller.ReleaseWriting();
			examSession?.SetWriting(writing: false);
		}
		if (writingHeld && State.WritingQuestion >= 0)
		{
			selected = FindQuestionIndex(State.WritingQuestion);
		}
		if (writingHeld && selected >= 0 && selected < questions.Length && Controller.Advance(Time.deltaTime, questions[selected]))
		{
			writingHeld = false;
			examSession?.SetWriting(writing: false);
			RefreshAutomaticQuestion();
			DrawPaper();
		}
		if (writingHeld && !Controller.HasWriteRequest)
		{
			writingHeld = false;
			examSession?.SetWriting(writing: false);
		}
		RefreshWritingProgress();
	}

	public void Enter()
	{
		if (Controller == null || active != null || questions.Length == 0)
		{
			return;
		}
		Unit unit = MonoSingletonT<UnitManager>.Instance?.localPlayer;
		if (!Controller.CanBeUsedBy(unit) || !BeginPaperCamera(unit))
		{
			return;
		}
		if (Controller.Table != null && Controller.Table.IsExamDesk)
		{
			examSession = unit?.GetComponent<StudentExamComponent>();
			if (examSession == null || !examSession.Begin(Controller))
			{
				paperCamera.gameObject.SetActive(value: false);
				examSession = null;
				return;
			}
		}
		unit?.GetComponent<StudentExamMemoryComponent>()?.Attach(Controller);
		active = this;
		waitForInputRelease = true;
		EnsureDisplay();
		interactionTarget = unit?.GetComponent<TargetComponent>();
		if (interactionTarget != null)
		{
			targetSearchWasPaused = interactionTarget.IsSearchPaused;
			interactionTarget.PauseSearch();
			interactionTarget.ClearSelection();
		}
		Controller.OnDisSelect();
		if (MonoSingletonT<InputManager>.Instance != null)
		{
			previousInputFrozen = MonoSingletonT<InputManager>.Instance.FrozedPlayerInput;
			MonoSingletonT<InputManager>.Instance.SetPlayerInputFrozen(frozen: true);
			unit?.GetComponent<InputComponent>()?.ResetMoveDirection();
		}
		SingletonT<UIManager>.Instance.RefreshCursorState();
		RefreshAutomaticQuestion();
		DrawPaper();
	}

	public void Exit()
	{
		if (!(active != this))
		{
			Controller?.InterruptWriting();
			writingHeld = false;
			RefreshWritingProgress();
			active = null;
			StudentExamComponent studentExamComponent = examSession;
			examSession = null;
			studentExamComponent?.End();
			if (interactionTarget != null && !targetSearchWasPaused)
			{
				interactionTarget.ResumeSearch();
			}
			interactionTarget = null;
			if (paperCamera != null)
			{
				paperCamera.gameObject.SetActive(value: false);
			}
			interactionCamera = null;
			if (MonoSingletonT<InputManager>.Instance != null)
			{
				MonoSingletonT<InputManager>.Instance.SetPlayerInputFrozen(previousInputFrozen);
			}
			SingletonT<UIManager>.Instance.RefreshCursorState();
			displayDirty = false;
			if (snapshotQueueNode != null)
			{
				CancelQueuedSnapshot();
				snapshotQueueNode = snapshotQueue.AddFirst(this);
			}
			if (displayRenderer != null)
			{
				displayRenderer.sharedMaterial = ((StaticPaperMaterial != null) ? StaticPaperMaterial : originalMaterial);
			}
			if (renderRoot != null)
			{
				renderRoot.SetActive(value: false);
			}
		}
	}

	private Text CreateText(Transform parent, string name, Vector2 size, Vector2 position)
	{
		GameObject obj = new GameObject(name, typeof(RectTransform), typeof(Text));
		obj.layer = 31;
		obj.transform.SetParent(parent, worldPositionStays: false);
		Text component = obj.GetComponent<Text>();
		component.font = font;
		component.color = Color.black;
		component.horizontalOverflow = HorizontalWrapMode.Wrap;
		component.rectTransform.sizeDelta = size;
		component.rectTransform.anchoredPosition = position;
		return component;
	}

	private Rect QuestionRect(int index)
	{
		ExamPaperLayout.Slot slot = layout[index];
		return new Rect(40 + slot.Column * 768, 104f + slot.Top * 880f, 688f, slot.Height * 880f);
	}

	private void BuildQuestionViews()
	{
		if (heading == null)
		{
			return;
		}
		if (questionViews != null)
		{
			Text[] array = questionViews;
			foreach (Text text in array)
			{
				if (text != null)
				{
					text.gameObject.SetActive(value: false);
					UnityEngine.Object.Destroy(text.gameObject);
				}
			}
		}
		if (answerViews != null)
		{
			Text[] array = answerViews;
			foreach (Text text2 in array)
			{
				if (text2 != null)
				{
					text2.gameObject.SetActive(value: false);
					UnityEngine.Object.Destroy(text2.gameObject);
				}
			}
		}
		if (questionHighlights != null)
		{
			Image[] array2 = questionHighlights;
			foreach (Image image in array2)
			{
				if (image != null)
				{
					image.gameObject.SetActive(value: false);
					UnityEngine.Object.Destroy(image.gameObject);
				}
			}
		}
		questionViews = new Text[questions.Length];
		answerViews = new Text[questions.Length];
		questionHighlights = new Image[questions.Length];
		for (int j = 0; j < questions.Length; j++)
		{
			GameObject obj = new GameObject("WritingHighlight_" + j, typeof(RectTransform), typeof(Image));
			obj.layer = 31;
			obj.transform.SetParent(heading.transform.parent, worldPositionStays: false);
			Image component = obj.GetComponent<Image>();
			component.color = new Color(0.15f, 0.9f, 0.3f, 0.32f);
			component.raycastTarget = false;
			component.enabled = false;
			questionHighlights[j] = component;
			Text text3 = CreateText(heading.transform.parent, "Question_" + j, Vector2.zero, Vector2.zero);
			text3.fontSize = Mathf.Max(1, Controller?.config?.questionFontSize ?? 30);
			text3.resizeTextForBestFit = false;
			text3.horizontalOverflow = HorizontalWrapMode.Wrap;
			questionViews[j] = text3;
			Text text4 = CreateText(heading.transform.parent, "Answer_" + j, Vector2.zero, Vector2.zero);
			text4.fontSize = Mathf.Max(1, Controller?.config?.answerFontSize ?? 30);
			text4.resizeTextForBestFit = false;
			text4.alignment = TextAnchor.UpperCenter;
			answerViews[j] = text4;
		}
	}

	private static void SetTextRect(Text text, Rect rect)
	{
		text.rectTransform.sizeDelta = rect.size;
		text.rectTransform.anchoredPosition = new Vector2(rect.center.x - 768f, 512f - rect.center.y);
	}

	private void DrawPaper()
	{
		if (active == this)
		{
			displayDirty = true;
		}
	}

	private void RenderPaper(RenderTexture target, bool highlight)
	{
		using (paperRenderMarker.Auto())
		{
			Font font = Controller.config.font;
			if (font == null)
			{
				if (defaultFont == null)
				{
					defaultFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
				}
				font = defaultFont;
			}
			if (this.font != font)
			{
				layout = null;
			}
			this.font = font;
			if (renderRoot == null)
			{
				CreateDisplay();
			}
			renderRoot.SetActive(value: true);
			int num = Mathf.Max(1, Controller?.config?.questionFontSize ?? 30);
			int num2 = Mathf.Max(1, Controller?.config?.answerFontSize ?? 30);
			float num3 = Mathf.Max(0f, Controller?.config?.answerSpacing ?? 16f);
			if (layout == null || layoutQuestionSize != num || layoutAnswerSize != num2 || layoutAnswerSpacing != num3)
			{
				questionText = new ExamPaperFonts.QuestionText[questions.Length];
				layout = ExamPaperFonts.BuildLayout(questions, this.font, num, num2, num3, questionText);
				layoutQuestionSize = num;
				layoutAnswerSize = num2;
				layoutAnswerSpacing = num3;
			}
			if (questionViews == null || questionViews.Length != questions.Length)
			{
				BuildQuestionViews();
			}
			heading.font = this.font;
			heading.text = ExamPaperText.ResolveTitle(title);
			for (int i = 0; i < questions.Length; i++)
			{
				ExamQuestion examQuestion = questions[i];
				Text text = questionViews[i];
				Text text2 = answerViews[i];
				text.fontSize = num;
				text2.fontSize = num2;
				questionHighlights[i].enabled = ((examQuestion != null) & highlight) && writingHeld && i == selected;
				text.font = (ExamPaperText.HasLocalizedPrompt(examQuestion) ? this.font : ((ExamPaperFonts.Symbols != null) ? ExamPaperFonts.Symbols : this.font));
				text2.font = ((examQuestion != null && State.IsCompleted(examQuestion.number) && ExamPaperText.HasLocalizedAnswer(examQuestion)) ? this.font : ((ExamPaperFonts.Symbols != null) ? ExamPaperFonts.Symbols : this.font));
				text.color = ((highlight && writingHeld && i == selected) ? new Color(0.08f, 0.45f, 0.15f) : Color.black);
				if (examQuestion == null)
				{
					text.text = "";
					text2.text = "";
					continue;
				}
				Rect rect = QuestionRect(i);
				float num4 = Mathf.Min(12f, rect.height * 0.08f);
				RectTransform rectTransform = questionHighlights[i].rectTransform;
				rectTransform.sizeDelta = new Vector2(rect.width + 8f, rect.height - num4);
				rectTransform.anchoredPosition = new Vector2(rect.center.x - 768f, 512f - rect.y - (rect.height - num4) / 2f);
				bool flag = State.IsCompleted(examQuestion.number);
				ref ExamPaperFonts.QuestionText reference = ref questionText[i];
				ExamPaperText.Content content = (flag ? reference.Completed : reference.Blank);
				text.text = content.Prompt;
				text2.text = content.Answer;
				float num5 = (flag ? reference.CompletedPromptHeight : reference.BlankPromptHeight);
				if (num5 <= 0f)
				{
					SetTextRect(text, new Rect(rect.x, rect.y, rect.width, rect.height - num4));
					num5 = text.preferredHeight + 2f;
					if (flag)
					{
						reference.CompletedPromptHeight = num5;
					}
					else
					{
						reference.BlankPromptHeight = num5;
					}
				}
				float num6 = Mathf.Min(rect.height - num4, num5);
				SetTextRect(text, new Rect(rect.x, rect.y, rect.width, num6));
				float num7 = num6 + num3;
				SetTextRect(text2, new Rect(rect.x, rect.y + num7, rect.width, Mathf.Max(0f, rect.height - num4 - num7)));
			}
			Canvas.ForceUpdateCanvases();
			renderCamera.targetTexture = target;
			try
			{
				renderCamera.Render();
			}
			finally
			{
				renderCamera.targetTexture = texture;
				renderRoot.SetActive(value: false);
			}
		}
	}

	private bool RefreshSnapshot()
	{
		bool result = false;
		BlankPaper blankPaper = null;
		if (State.CompletedCount == 0)
		{
			foreach (BlankPaper blankPaper2 in blankPapers)
			{
				if (blankPaper2.Matches(this))
				{
					blankPaper = blankPaper2;
					break;
				}
			}
			if (blankPaper == null)
			{
				blankPaper = new BlankPaper(this);
				RenderSnapshot();
				blankPaper.texture = snapshot;
				blankPaper.material = snapshotMaterial;
				blankPaper.layout = layout;
				blankPaper.questionText = questionText;
				snapshot = null;
				snapshotMaterial = null;
				blankPapers.Add(blankPaper);
				result = true;
			}
			else if (!blankPaper.texture.IsCreated())
			{
				blankPaper.texture.Create();
				RenderPaper(blankPaper.texture, highlight: false);
				result = true;
			}
			layout = blankPaper.layout;
			questionText = blankPaper.questionText;
			layoutQuestionSize = Mathf.Max(1, Controller.config.questionFontSize);
			layoutAnswerSize = Mathf.Max(1, Controller.config.answerFontSize);
			layoutAnswerSpacing = Mathf.Max(0f, Controller.config.answerSpacing);
			font = ((Controller.config.font != null) ? Controller.config.font : defaultFont);
		}
		else
		{
			RenderSnapshot();
			result = true;
		}
		if (this.blankPaper != blankPaper)
		{
			ReleaseBlankPaper();
			this.blankPaper = blankPaper;
			if (this.blankPaper != null)
			{
				this.blankPaper.users++;
			}
		}
		CaptureRenderer();
		if (active != this)
		{
			displayRenderer.sharedMaterial = StaticPaperMaterial;
		}
		if (this.blankPaper != null)
		{
			ReleasePrivateSnapshot();
		}
		snapshotDirty = false;
		return result;
	}

	private void RenderSnapshot()
	{
		if (snapshot == null)
		{
			snapshot = new RenderTexture(768, 512, 0)
			{
				name = "ExamPaperAnswers"
			};
			snapshot.Create();
		}
		RenderPaper(snapshot, highlight: false);
		if (snapshotMaterial == null)
		{
			snapshotMaterial = new Material(screenMaterial);
		}
		snapshotMaterial.mainTexture = snapshot;
		if (snapshotMaterial.HasProperty("_BaseMap"))
		{
			snapshotMaterial.SetTexture("_BaseMap", snapshot);
		}
	}

	private void ReleaseSnapshot()
	{
		CancelQueuedSnapshot();
		snapshotDirty = false;
		displayDirty = false;
		if (displayRenderer != null)
		{
			displayRenderer.sharedMaterial = originalMaterial;
		}
		displayRenderer = null;
		originalMaterial = null;
		ReleaseBlankPaper();
		ReleasePrivateSnapshot();
	}

	private void ReleaseBlankPaper()
	{
		if (blankPaper != null)
		{
			if (--blankPaper.users == 0)
			{
				blankPapers.Remove(blankPaper);
				blankPaper.texture.Release();
				UnityEngine.Object.Destroy(blankPaper.texture);
				UnityEngine.Object.Destroy(blankPaper.material);
			}
			blankPaper = null;
		}
	}

	private void ReleasePrivateSnapshot()
	{
		if (snapshot != null)
		{
			snapshot.Release();
			UnityEngine.Object.Destroy(snapshot);
		}
		if (snapshotMaterial != null)
		{
			UnityEngine.Object.Destroy(snapshotMaterial);
		}
		snapshot = null;
		snapshotMaterial = null;
	}

	private bool BeginPaperCamera(Unit player)
	{
		if (!blendOverrideInstalled)
		{
			previousBlendOverride = CinemachineCore.GetBlendOverride;
			CinemachineCore.GetBlendOverride = PaperBlend;
			blendOverrideInstalled = true;
		}
		CameraComponent cameraComponent = player?.GetComponent<CameraComponent>();
		interactionCamera = cameraComponent?.MainCamera;
		if (interactionCamera == null)
		{
			interactionCamera = Camera.main;
		}
		if (interactionCamera == null || interactionCamera.GetComponent<CinemachineBrain>() == null || paperRenderer == null)
		{
			return false;
		}
		if (paperCamera == null)
		{
			GameObject gameObject = new GameObject("ExamPaperInteractionCamera");
			gameObject.SetActive(value: false);
			paperCamera = gameObject.AddComponent<CinemachineVirtualCamera>();
		}
		ExamPaperConfig config = Controller.config;
		paperCamera.m_Lens = LensSettings.FromCamera(interactionCamera);
		paperCamera.m_Lens.FieldOfView = ConfigManager.LevelInteractionSetting.examCameraFieldOfView;
		paperCamera.m_Lens.NearClipPlane = 0.01f;
		Transform transform = paperRenderer.transform;
		Vector3 center = paperRenderer.bounds.center;
		Vector3 vector = -transform.forward;
		Mesh mesh = paperRenderer.GetComponent<MeshFilter>()?.sharedMesh;
		Vector3 vector2 = ((mesh != null) ? mesh.bounds.size : Vector3.one);
		float num = transform.TransformVector(Vector3.right * vector2.x).magnitude * 0.5f;
		float num2 = transform.TransformVector(Vector3.up * vector2.y).magnitude * 0.5f;
		Vector3 vector3 = ((player != null) ? Vector3.ProjectOnPlane(player.Position - center, vector) : (-transform.up));
		if (vector3.sqrMagnitude < 0.0001f)
		{
			vector3 = -transform.up;
		}
		float f = Mathf.Clamp(ConfigManager.LevelInteractionSetting.examCameraTiltAngle, 0f, 60f) * (MathF.PI / 180f);
		Vector3 normalized = (vector * Mathf.Cos(f) + vector3.normalized * Mathf.Sin(f)).normalized;
		Quaternion quaternion = Quaternion.LookRotation(-normalized, transform.up);
		Vector3 rhs = quaternion * Vector3.right;
		Vector3 rhs2 = quaternion * Vector3.up;
		float num3 = Mathf.Tan(ConfigManager.LevelInteractionSetting.examCameraFieldOfView * 0.5f * (MathF.PI / 180f));
		float num4 = num3 * interactionCamera.aspect;
		float num5 = 0.01f;
		for (int i = -1; i <= 1; i += 2)
		{
			for (int j = -1; j <= 1; j += 2)
			{
				Vector3 lhs = transform.right * (num * (float)i) + transform.up * (num2 * (float)j);
				float num6 = Vector3.Dot(lhs, normalized);
				num5 = Mathf.Max(num5, num6 + Mathf.Max(Mathf.Abs(Vector3.Dot(lhs, rhs)) / num4, Mathf.Abs(Vector3.Dot(lhs, rhs2)) / num3));
			}
		}
		num5 *= Mathf.Max(1f, ConfigManager.LevelInteractionSetting.examCameraFramingMargin);
		paperCamera.transform.SetPositionAndRotation((config.cameraAnchor != null) ? config.cameraAnchor.position : (center + normalized * num5), (config.cameraAnchor != null) ? config.cameraAnchor.rotation : quaternion);
		Vector3 forward = paperCamera.transform.forward;
		float num7 = ((new Vector2(forward.x, forward.z).sqrMagnitude > 0.0001f) ? (Mathf.Atan2(forward.x, forward.z) * 57.29578f) : (player?.Rotation.y ?? transform.eulerAngles.y));
		float num8 = Mathf.Clamp((0f - Mathf.Asin(Mathf.Clamp(forward.y, -1f, 1f))) * 57.29578f, -89f, 89f);
		lookCenter = (lookTarget = (lookCurrent = new Vector2(num7, num8)));
		lookUpdateFrame = -1;
		paperCamera.transform.rotation = Quaternion.Euler(num8, num7, 0f);
		CinemachineBrain component = interactionCamera.GetComponent<CinemachineBrain>();
		paperCamera.Priority = Mathf.Max((cameraComponent?.VirtualCamera != null) ? cameraComponent.VirtualCamera.Priority : 0, (component.ActiveVirtualCamera != null) ? component.ActiveVirtualCamera.Priority : 0) + 10;
		paperCamera.gameObject.SetActive(value: true);
		return true;
	}

	private int FindQuestionIndex(int number)
	{
		if (number < 0)
		{
			return -1;
		}
		if (selected >= 0)
		{
			ExamQuestion obj = questions[selected];
			if (obj != null && obj.number == number)
			{
				return selected;
			}
		}
		for (int i = 0; i < questions.Length; i++)
		{
			ExamQuestion obj2 = questions[i];
			if (obj2 != null && obj2.number == number)
			{
				return i;
			}
		}
		return -1;
	}

	private void RefreshAutomaticQuestion()
	{
		float time = Time.time;
		if (selectionVersion != State.SelectionVersion || time >= nextQuestionExpiry)
		{
			int number = State.SoonestExpiring(questions, time);
			automaticQuestionIndex = FindQuestionIndex(number);
			nextQuestionExpiry = State.GetInspirationEnd(number);
			selectionVersion = State.SelectionVersion;
		}
		if (selected != automaticQuestionIndex)
		{
			selected = automaticQuestionIndex;
			DrawPaper();
		}
	}

	private void OnApplicationFocus(bool focus)
	{
		if (!focus)
		{
			Exit();
		}
	}

	private void OnDisable()
	{
		MsgCenter.UnRegister(1001, this);
		Exit();
		ReleaseSnapshot();
		if (--enabledViews == 0)
		{
			ReleaseDisplay();
		}
	}

	private static void ReleaseDisplay()
	{
		if (renderRoot != null)
		{
			UnityEngine.Object.Destroy(renderRoot);
		}
		if (texture != null)
		{
			texture.Release();
			UnityEngine.Object.Destroy(texture);
		}
		if (screenMaterial != null)
		{
			UnityEngine.Object.Destroy(screenMaterial);
		}
		renderRoot = null;
		renderCamera = null;
		texture = null;
		screenMaterial = null;
		heading = null;
		questionViews = null;
		answerViews = null;
		questionHighlights = null;
	}

	private void OnDestroy()
	{
		Exit();
		State.AnswerCompleted -= OnAnswerCompleted;
		ReleaseSnapshot();
		if (paperCamera != null)
		{
			UnityEngine.Object.Destroy(paperCamera.gameObject);
		}
	}
}
