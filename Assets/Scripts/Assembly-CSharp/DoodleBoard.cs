using System.Collections;
using FMOD;
using FMOD.Studio;
using UnityEngine;
using UnityEngine.Rendering.Universal;

public sealed class DoodleBoard : MonoBehaviour
{
	[SerializeField]
	private Animator pageAnimator;

	[SerializeField]
	private Transform drawingPen;

	[SerializeField]
	[Tooltip("笔尖在 Pen 根节点下的局部坐标")]
	private Vector3 penTipLocalPosition;

	[SerializeField]
	[Tooltip("手指握住笔杆的位置，使用 Pen 的局部坐标")]
	private Vector3 penGripLocalPosition;

	private static readonly Quaternion PenModelToGrip = Quaternion.Euler(180f, 0f, 0f);

	private Transform ikGrip;

	private DoodleArmIK drawingArm;

	private bool penInHand;

	private Vector3 restingPenPosition;

	private Quaternion restingPenRotation;

	private Vector3 restingPenScale;

	[SerializeField]
	private AnimationClip pageTurnClip;

	[SerializeField]
	[Tooltip("静止纸面的中心、朝向和宽高，用于镜头和准星定位")]
	private Transform paperFrame;

	[SerializeField]
	private SkinnedMeshRenderer homePaper;

	[SerializeField]
	private SkinnedMeshRenderer prankPaper;

	private static readonly int TurnPageState = Animator.StringToHash("Base Layer.TurnPage");

	private Coroutine pageTurn;

	private EventInstance flipSound;

	private const float FlipDuration = 0.812f;

	private const float FlipAccent = 0.394f;

	private const float HomeFlipPose = 0.455f;

	private const float PrankFlipPose = 0.615f;

	private Renderer borrowedPaper;

	private MaterialPropertyBlock savedPage;

	private Texture2D outgoingCanvas;

	private bool showingPrank;

	private float turnPosition;

	private float turnTarget;

	private bool poseInitialized;

	private MeshRenderer legacySurface;

	private MaterialPropertyBlock original;

	private MaterialPropertyBlock page;

	private (Texture2D texture, float fill, int revealEnd, bool scratch, DoodleItemArtwork artwork) homeAppearance;

	private (Texture2D texture, float fill, int revealEnd, bool scratch, DoodleItemArtwork artwork) prankAppearance;

	private static readonly int BaseMap = Shader.PropertyToID("_BaseMap");

	private static readonly int SketchMap = Shader.PropertyToID("_SketchMap");

	private static readonly int StrokeOrder = Shader.PropertyToID("_StrokeOrder");

	private static readonly int ScratchMask = Shader.PropertyToID("_ScratchMask");

	private static readonly int ScratchEnabled = Shader.PropertyToID("_ScratchEnabled");

	private static readonly int HomeFill = Shader.PropertyToID("_HomeFill");

	private static readonly int Progress = Shader.PropertyToID("_Progress");

	private static readonly int AutoPlay = Shader.PropertyToID("_AutoPlay");

	private static readonly int UsePaperUV = Shader.PropertyToID("_UsePaperUV");

	private static readonly int RevealGrid = Shader.PropertyToID("_RevealGrid");

	private UIBattleMainView hud;

	private float appliedPenScale;

	internal ulong UnitUID { get; private set; }

	internal bool PenInHand => penInHand;

	private Transform DrawingFrame
	{
		get
		{
			if (!(paperFrame != null))
			{
				return base.transform;
			}
			return paperFrame;
		}
	}

	internal float BrushPixelAspect
	{
		get
		{
			Vector3 localScale = DrawingFrame.localScale;
			return Mathf.Abs(localScale.x / localScale.y) * 576f / 768f;
		}
	}

	internal Vector3 SketchCenter => DrawingFrame.position;

	internal bool UsesModelPages
	{
		get
		{
			if (homePaper != null)
			{
				return prankPaper != null;
			}
			return false;
		}
	}

	internal bool IsPageTurning => pageTurn != null;

	internal void ShowPage(bool prank, bool animate, bool playFlipSound = false)
	{
		bool flag = showingPrank != prank;
		if (flag)
		{
			FinishPageReplacement();
		}
		showingPrank = prank;
		if (pageAnimator == null || page == null || !base.isActiveAndEnabled)
		{
			return;
		}
		if (UsesModelPages)
		{
			turnTarget = (prank ? 1f : 0f);
			if (animate & flag)
			{
				BeginPageTurn(playFlipSound);
			}
			else if (flag || (!animate && pageTurn == null && !poseInitialized))
			{
				EndPageTurn();
				SamplePagePose(turnTarget);
				SetPaperVisibility(turning: false);
			}
		}
		else if (animate && flag && !(legacySurface == null))
		{
			pageAnimator.gameObject.SetActive(value: true);
			legacySurface.enabled = false;
			turnPosition = 0f;
			turnTarget = 1f;
			BeginPageTurn(playFlipSound);
		}
	}

	internal bool TurnToNextPicture(DoodleCanvas completed, bool playFlipSound)
	{
		if (!UsesModelPages || !base.isActiveAndEnabled || pageAnimator == null || pageTurnClip == null || page == null)
		{
			return false;
		}
		EndPageTurn();
		completed?.Flush();
		if (savedPage == null)
		{
			savedPage = new MaterialPropertyBlock();
		}
		SkinnedMeshRenderer obj = (showingPrank ? prankPaper : homePaper);
		borrowedPaper = (showingPrank ? homePaper : prankPaper);
		borrowedPaper.GetPropertyBlock(savedPage);
		obj.GetPropertyBlock(page);
		borrowedPaper.SetPropertyBlock(page);
		outgoingCanvas = completed?.Texture;
		turnTarget = (showingPrank ? 1f : 0f);
		turnPosition = 1f - turnTarget;
		BeginPageTurn(playFlipSound);
		return true;
	}

	internal void FinishPageReplacement()
	{
		if (!(borrowedPaper == null))
		{
			EndPageTurn();
			SamplePagePose(turnTarget);
			SetPaperVisibility(turning: false);
		}
	}

	private void RestoreBorrowedPage()
	{
		if (!(borrowedPaper == null))
		{
			borrowedPaper.SetPropertyBlock(savedPage);
			borrowedPaper = null;
			savedPage.Clear();
			if (outgoingCanvas != null)
			{
				Object.Destroy(outgoingCanvas);
			}
			outgoingCanvas = null;
		}
	}

	private void SamplePagePose(float position)
	{
		turnPosition = position;
		pageTurnClip.SampleAnimation(pageAnimator.gameObject, position * pageTurnClip.length);
		poseInitialized = true;
	}

	private void BeginPageTurn(bool playFlipSound)
	{
		StopTurnPlayback();
		pageTurn = StartCoroutine(PlayPageTurn(playFlipSound));
	}

	private IEnumerator PlayPageTurn(bool playFlipSound)
	{
		bool forward = turnTarget == 1f;
		float num = (forward ? turnPosition : (1f - turnPosition));
		float accent = (forward ? 0.455f : 0.385f);
		float elapsed = ((num <= accent) ? Mathf.Lerp(0f, 0.394f, num / accent) : Mathf.Lerp(0.394f, 0.812f, (num - accent) / (1f - accent)));
		if (UsesModelPages)
		{
			SetPaperVisibility(turning: true);
		}
		if (playFlipSound && elapsed < 0.812f && MonoSingletonT<AudioManager>.IsSingletonActive() && MonoSingletonT<AudioManager>.Instance.TryCreateEventInstance(AudioEvents.sfx_flip_sfx, out var eventInstance))
		{
			eventInstance.setTimelinePosition(Mathf.RoundToInt(elapsed * 1000f));
			if (eventInstance.start() == RESULT.OK)
			{
				flipSound = eventInstance;
			}
			else
			{
				eventInstance.release();
			}
		}
		while (true)
		{
			num = ((elapsed < 0.394f) ? Mathf.Lerp(0f, accent, elapsed / 0.394f) : Mathf.Lerp(accent, 1f, (elapsed - 0.394f) / 0.41799998f));
			float num2 = (forward ? num : (1f - num));
			if (UsesModelPages)
			{
				SamplePagePose(num2);
			}
			else
			{
				pageAnimator.Play(TurnPageState, 0, num2);
				pageAnimator.Update(0f);
			}
			yield return null;
			if (elapsed >= 0.812f)
			{
				break;
			}
			elapsed = ((flipSound.isValid() && flipSound.getPlaybackState(out var state) == RESULT.OK) ? ((state != PLAYBACK_STATE.STOPPED) ? ((flipSound.getTimelinePosition(out var position) != RESULT.OK) ? (elapsed + Time.unscaledDeltaTime) : Mathf.Max(elapsed, (float)position * 0.001f)) : 0.812f) : (elapsed + Time.unscaledDeltaTime));
		}
		pageTurn = null;
		if (UsesModelPages)
		{
			StopTurnPlayback();
			SetPaperVisibility(turning: false);
			RestoreBorrowedPage();
		}
		else
		{
			EndPageTurn();
		}
	}

	private void SetPaperVisibility(bool turning)
	{
		homePaper.enabled = turning || !showingPrank;
		prankPaper.enabled = turning || showingPrank;
	}

	private void StopTurnPlayback()
	{
		if (pageTurn != null)
		{
			StopCoroutine(pageTurn);
		}
		pageTurn = null;
		if (flipSound.hasHandle())
		{
			flipSound.stop(STOP_MODE.IMMEDIATE);
			flipSound.release();
			flipSound.clearHandle();
		}
	}

	private void EndPageTurn()
	{
		RestoreBorrowedPage();
		StopTurnPlayback();
		if (UsesModelPages)
		{
			pageAnimator.enabled = false;
			poseInitialized = false;
		}
		else if (pageAnimator != null)
		{
			pageAnimator.gameObject.SetActive(value: false);
		}
		if (legacySurface != null)
		{
			legacySurface.enabled = true;
		}
	}

	internal bool TryGetPaperUV(Camera camera, out Vector2 uv)
	{
		uv = default;
		if (camera == null)
		{
			return false;
		}
		if (TryProjectPaperUV(camera.ViewportPointToRay(new Vector3(0.5f, 0.5f)), out uv) && uv.x >= 0f && uv.x <= 1f && uv.y >= 0f)
		{
			return uv.y <= 1f;
		}
		return false;
	}

	private bool TryProjectPaperUV(Ray ray, out Vector2 uv)
	{
		uv = default;
		Transform drawingFrame = DrawingFrame;
		if (!new Plane(drawingFrame.forward, drawingFrame.position).Raycast(ray, out var enter))
		{
			return false;
		}
		Vector3 vector = drawingFrame.InverseTransformPoint(ray.GetPoint(enter));
		uv = new Vector2(vector.x + 0.5f, vector.y + 0.5f);
		return true;
	}

	private Vector3 PaperPoint(Vector2 uv)
	{
		return DrawingFrame.TransformPoint(new Vector3(uv.x - 0.5f, uv.y - 0.5f, 0f));
	}

	internal Vector2 DragBrush(Camera camera, Vector2 from, Vector2 canvasPixels)
	{
		if (camera == null || canvasPixels == Vector2.zero)
		{
			return from;
		}
		Vector2 b = camera.WorldToScreenPoint(PaperPoint(from));
		Vector2 a = camera.WorldToScreenPoint(PaperPoint(from + Vector2.right / 768f));
		Vector2 a2 = camera.WorldToScreenPoint(PaperPoint(from + Vector2.up / 576f));
		Rect pixelRect = camera.pixelRect;
		Vector2 vector = new Vector2(Mathf.Clamp(b.x + canvasPixels.x * Vector2.Distance(a, b), pixelRect.xMin, pixelRect.xMax), Mathf.Clamp(b.y + canvasPixels.y * Vector2.Distance(a2, b), pixelRect.yMin, pixelRect.yMax));
		if (!TryProjectPaperUV(camera.ScreenPointToRay(vector), out var uv))
		{
			return from;
		}
		float num = 1f;
		if (uv.x < 0f || uv.x > 1f)
		{
			num = Mathf.InverseLerp(from.x, uv.x, Mathf.Clamp01(uv.x));
		}
		if (uv.y < 0f || uv.y > 1f)
		{
			num = Mathf.Min(num, Mathf.InverseLerp(from.y, uv.y, Mathf.Clamp01(uv.y)));
		}
		return Vector2.Lerp(from, uv, num);
	}

	internal void UpdateDrawingAim(Camera camera, Vector2 uv)
	{
		Transform drawingFrame = DrawingFrame;
		Vector3 vector = PaperPoint(uv);
		Vector3 vector2 = camera.WorldToScreenPoint(vector);
		if (ikGrip != null && drawingPen != null)
		{
			PrepareAimedPen();
			if (vector2.z > camera.nearClipPlane)
			{
				Vector3 vector3 = drawingPen.TransformPoint(penTipLocalPosition);
				Vector3 position = vector2;
				position.z = Mathf.Clamp(camera.WorldToScreenPoint(vector3).z, camera.nearClipPlane, vector2.z);
				Vector3 offset = camera.ScreenToWorldPoint(position) - vector3;
				MoveAimedPen(offset);
			}
		}
		if (hud == null)
		{
			hud = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.BattleMain) as UIBattleMainView;
		}
		if (!(hud == null))
		{
			float num = (int)ConfigManager.DoodleBrushSetting.BrushRadius;
			Vector2 a = camera.WorldToScreenPoint(vector + drawingFrame.TransformVector(Vector3.up * (num / 576f)));
			hud.SetDrawingAim(vector2, Vector2.one * (2f * Vector2.Distance(a, vector2)));
		}
	}

	internal void EndDrawingView(Camera camera = null)
	{
		if (penInHand && camera != null && camera.TryGetComponent<UniversalAdditionalCameraData>(out var component) && component.antialiasing == AntialiasingMode.TemporalAntiAliasing)
		{
			component.resetHistory = true;
		}
		ReleaseDrawingArm();
		if (hud != null)
		{
			hud.ResetDrawingAim();
		}
		hud = null;
	}

	internal void PositionDrawingPen(Transform grip, float playerScale = 1f, bool useArmIK = false)
	{
		bool flag = useArmIK && grip != null && drawingPen != null;
		if (!flag || ikGrip != grip)
		{
			ReleaseDrawingArm();
		}
		if (drawingPen == null)
		{
			return;
		}
		if (grip == null)
		{
			if (penInHand)
			{
				drawingPen.SetLocalPositionAndRotation(restingPenPosition, restingPenRotation);
				drawingPen.localScale = restingPenScale;
				penInHand = false;
			}
			return;
		}
		if (!penInHand)
		{
			restingPenPosition = drawingPen.localPosition;
			restingPenRotation = drawingPen.localRotation;
			restingPenScale = drawingPen.localScale;
			appliedPenScale = 1f;
			penInHand = true;
		}
		if (playerScale != appliedPenScale)
		{
			drawingPen.localScale = restingPenScale * playerScale;
			appliedPenScale = playerScale;
		}
		if (!flag)
		{
			PlacePenInHand(grip);
		}
		else if (ikGrip != grip)
		{
			ikGrip = grip;
			drawingArm = grip.GetComponentInParent<DoodleArmIK>(includeInactive: true);
		}
	}

	private void PlacePenInHand(Transform grip)
	{
		drawingPen.rotation = grip.rotation * PenModelToGrip;
		drawingPen.position = grip.position - drawingPen.TransformVector(penGripLocalPosition);
	}

	private void PrepareAimedPen()
	{
		if (drawingArm != null)
		{
			drawingArm.PrepareGrip();
		}
		PlacePenInHand(ikGrip);
	}

	private void MoveAimedPen(Vector3 offset)
	{
		drawingPen.position += offset;
		if (drawingArm != null)
		{
			drawingArm.MoveWithPen(offset);
		}
	}

	private void ReleaseDrawingArm()
	{
		if (drawingArm != null)
		{
			drawingArm.ReleaseGrip();
		}
		drawingArm = null;
		ikGrip = null;
	}

	private void OnEnable()
	{
		if (UnitUID != 0L && UsesModelPages)
		{
			ShowPage(showingPrank, animate: false);
		}
	}

	private void OnDisable()
	{
		PositionDrawingPen(null);
		EndPageTurn();
		EndDrawingView();
	}

	internal void Bind(ulong uid)
	{
		UnitUID = uid;
		showingPrank = false;
		poseInitialized = false;
		if (!UsesModelPages && TryGetComponent<MeshRenderer>(out legacySurface))
		{
			original = new MaterialPropertyBlock();
			legacySurface.GetPropertyBlock(original);
		}
		page = new MaterialPropertyBlock();
	}

	internal void SetCanvas(bool prank, Texture2D canvas, float fill = 1f, int revealEnd = -1, bool scratch = false, DoodleItemArtwork artwork = null)
	{
		bool usesModelPages = UsesModelPages;
		if (!usesModelPages && showingPrank != prank)
		{
			return;
		}
		Renderer renderer = ((!usesModelPages) ? ((Renderer)legacySurface) : ((Renderer)(prank ? prankPaper : homePaper)));
		if (renderer == null || page == null)
		{
			return;
		}
		ref(Texture2D, float, int, bool, DoodleItemArtwork) reference = ref usesModelPages & prank ? ref prankAppearance : ref homeAppearance;
		(Texture2D, float, int, bool, DoodleItemArtwork) tuple = reference;
		Texture2D item = tuple.Item1;
		float item2 = tuple.Item2;
		int item3 = tuple.Item3;
		bool item4 = tuple.Item4;
		DoodleItemArtwork item5 = tuple.Item5;
		bool flag = scratch;
		if (item == canvas && item2 == fill && item3 == revealEnd && item4 == flag && item5 == artwork)
		{
			return;
		}
		bool num = renderer == borrowedPaper;
		MaterialPropertyBlock materialPropertyBlock = (num ? savedPage : page);
		if (!num)
		{
			renderer.GetPropertyBlock(materialPropertyBlock);
		}
		if (scratch)
		{
			Material sharedMaterial = renderer.sharedMaterial;
			materialPropertyBlock.SetTexture(BaseMap, (artwork != null) ? artwork.painting : sharedMaterial.GetTexture(BaseMap));
			materialPropertyBlock.SetTexture(SketchMap, (artwork != null) ? artwork.sketch : sharedMaterial.GetTexture(SketchMap));
			materialPropertyBlock.SetTexture(ScratchMask, canvas);
		}
		else if (canvas == null)
		{
			Material sharedMaterial2 = renderer.sharedMaterial;
			materialPropertyBlock.SetTexture(BaseMap, (usesModelPages && artwork != null) ? artwork.painting : sharedMaterial2.GetTexture(BaseMap));
			if (usesModelPages)
			{
				materialPropertyBlock.SetTexture(SketchMap, (artwork != null) ? artwork.sketch : sharedMaterial2.GetTexture(SketchMap));
				materialPropertyBlock.SetTexture(StrokeOrder, (artwork != null && artwork.strokeOrder != null) ? artwork.strokeOrder : sharedMaterial2.GetTexture(StrokeOrder));
			}
			materialPropertyBlock.SetFloat(AutoPlay, 0f);
			materialPropertyBlock.SetFloat(Progress, fill);
		}
		else
		{
			materialPropertyBlock.SetTexture(BaseMap, canvas);
		}
		materialPropertyBlock.SetFloat(ScratchEnabled, scratch ? 1f : 0f);
		materialPropertyBlock.SetFloat(HomeFill, fill);
		materialPropertyBlock.SetFloat(UsePaperUV, (usesModelPages && !scratch && canvas != null) ? 1f : 0f);
		materialPropertyBlock.SetVector(RevealGrid, new Vector4(revealEnd, 768f, 576f, 0f));
		if (!num)
		{
			renderer.SetPropertyBlock(materialPropertyBlock);
		}
		reference = (canvas, fill, revealEnd, scratch, artwork);
	}

	internal void Unbind()
	{
		PositionDrawingPen(null);
		EndPageTurn();
		EndDrawingView();
		if (legacySurface != null)
		{
			legacySurface.SetPropertyBlock(original);
		}
		if (UsesModelPages)
		{
			homePaper.SetPropertyBlock(null);
			prankPaper.SetPropertyBlock(null);
			homePaper.enabled = true;
			prankPaper.enabled = true;
		}
		homeAppearance = default;
		prankAppearance = default;
		legacySurface = null;
		original = null;
		page = null;
		UnitUID = 0uL;
	}
}
