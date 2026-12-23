using System.Collections.Generic;
using Rewired;
using UnityEngine;
using UnityEngine.UI;
using cfg;

public class UIExpressionView : UIWindow
{
	[SerializeField]
	[Tooltip("轮盘表情槽位，列表数量决定每页容量")]
	private List<ExpressionItem> mExpressionItems = new List<ExpressionItem>();

	[SerializeField]
	[Tooltip("当前选中表情的名称")]
	private Text mCurSelectedNameTxt;

	[SerializeField]
	[Tooltip("循环切换到下一页表情")]
	private Button mNextPageBtn;

	[SerializeField]
	private Image mPageKeyIcon;

	[SerializeField]
	private Text mPageKeyName;

	private IGamepadTemplate mPagePad;

	private IControllerTemplateButton mPageButton;

	[SerializeField]
	[Tooltip("轮盘中心，可不指定；默认使用全部槽位中心的平均位置")]
	private RectTransform mWheelCenter;

	[SerializeField]
	[Min(0f)]
	[Tooltip("轮盘中心不选中表情的半径，单位为屏幕像素")]
	private float mSelectionDeadZone = 35f;

	private static int mRememberedPage;

	private int mCurrentPage;

	private int mOpenedFrame;

	private ExpressionItem mSelectedItem;

	private Unit mPlayer;

	private StudentExpressionComponent mExpressionComponent;

	private InputComponent mInputComponent;

	private InputManager mRuleInputManager;

	private bool mInputRuleApplied;

	private bool mIsClosing;

	private UIBattleMainView mBattleMainView;

	public bool IsClosing => mIsClosing;

	private IGamepadTemplate WheelGamepad
	{
		get
		{
			if (InputManager.currentControllerType != ControllerType.Joystick)
			{
				return null;
			}
			return mRuleInputManager?.ActiveGamepad?.GetTemplate<IGamepadTemplate>();
		}
	}

	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
	private static void ResetRememberedPage()
	{
		mRememberedPage = 0;
	}

	protected override void Initialize()
	{
		base.Initialize();
		base.m_WindowType = EUIWindowType.Expression;
		base.m_CanvasOrder = ECanvasOrderType.Menu;
	}

	protected override void OnActive(IUIParam param)
	{
		base.OnActive(param);
		mPlayer = MonoSingletonT<UnitManager>.Instance.localPlayer;
		mExpressionComponent = mPlayer?.GetComponent<StudentExpressionComponent>();
		mInputComponent = mPlayer?.GetComponent<InputComponent>();
		mIsClosing = false;
		mOpenedFrame = Time.frameCount;
		mCurrentPage = mRememberedPage;
		bool flag = CanUseWheel();
		canvasGroup.alpha = (flag ? 1f : 0f);
		canvasGroup.interactable = flag;
		canvasGroup.blocksRaycasts = flag;
		SelectItem(null);
		if (flag)
		{
			if (mNextPageBtn != null)
			{
				mNextPageBtn.onClick.AddListener(ShowNextPage);
			}
			ApplyInputRule();
			RefreshPage();
			HideCenterPoint();
		}
	}

	protected override void OnPassive()
	{
		mIsClosing = true;
		RestoreCenterPoint();
		RestoreInputRule();
		SelectItem(null);
		mPlayer = null;
		mExpressionComponent = null;
		mInputComponent = null;
		if (mNextPageBtn != null)
		{
			mNextPageBtn.onClick.RemoveListener(ShowNextPage);
		}
		base.OnPassive();
	}

	protected override void OnRecycle()
	{
		mIsClosing = true;
		RestoreCenterPoint();
		RestoreInputRule();
		SelectItem(null);
		mPlayer = null;
		mExpressionComponent = null;
		mInputComponent = null;
		if (mNextPageBtn != null)
		{
			mNextPageBtn.onClick.RemoveListener(ShowNextPage);
		}
		mCurrentPage = 0;
		base.OnRecycle();
	}

	private void HideCenterPoint()
	{
		mBattleMainView = SingletonT<UIManager>.Instance.GetOpenUI(EUIWindowType.BattleMain) as UIBattleMainView;
		if (mBattleMainView != null)
		{
			mBattleMainView.SetCenterPointVisible(visible: false);
		}
	}

	private void RestoreCenterPoint()
	{
		UIBattleMainView uIBattleMainView = mBattleMainView;
		mBattleMainView = null;
		if (uIBattleMainView != null)
		{
			uIBattleMainView.SetCenterPointVisible(visible: true);
		}
	}

	private void ApplyInputRule()
	{
		if (!mInputRuleApplied)
		{
			mRuleInputManager = MonoSingletonT<InputManager>.Instance;
			mInputRuleApplied = true;
			mRuleInputManager.ChangeRuleSet(EInputRuleSets.RuleSet0, EInputRule.Rule_Expression, activeState: true, closeAllBefore: true);
		}
	}

	private void RestoreInputRule()
	{
		if (mInputRuleApplied)
		{
			mInputRuleApplied = false;
			InputManager inputManager = mRuleInputManager;
			mRuleInputManager = null;
			if (inputManager != null && !SingletonT<UIManager>.Instance.HasExpressionBlockingUI)
			{
				inputManager.ChangeRuleSet(EInputRuleSets.RuleSet0, EInputRule.Rule_World, activeState: true, closeAllBefore: true);
			}
		}
	}

	protected override void OnLateUpdate(float deltaTime)
	{
		base.OnLateUpdate(deltaTime);
		if (mIsClosing)
		{
			return;
		}
		if (!CanUseWheel())
		{
			CancelWheel();
			return;
		}
		IGamepadTemplate wheelGamepad = WheelGamepad;
		if (wheelGamepad != mPagePad)
		{
			RefreshPageControls(wheelGamepad);
		}
		if (Time.frameCount != mOpenedFrame)
		{
			IControllerTemplateButton controllerTemplateButton = mPageButton;
			if (controllerTemplateButton != null && controllerTemplateButton.justPressed)
			{
				ShowNextPage();
			}
		}
		RefreshAvailability();
		UpdateSelection();
	}

	public void ConfirmSelectionAndClose()
	{
		if (!mIsClosing)
		{
			Expression expression = null;
			Unit unit = mPlayer;
			StudentExpressionComponent studentExpressionComponent = mExpressionComponent;
			if (CanUseWheel())
			{
				RefreshAvailability();
				UpdateSelection();
				expression = ((mSelectedItem != null && mSelectedItem.IsAvailable) ? mSelectedItem.Data : null);
			}
			CloseWindow();
			if (expression != null && unit == MonoSingletonT<UnitManager>.Instance.localPlayer)
			{
				studentExpressionComponent?.TryPlayExpression(expression.Id);
			}
		}
	}

	public override void CloseWindow()
	{
		if (!mIsClosing)
		{
			mIsClosing = true;
			RestoreCenterPoint();
			SelectItem(null);
			base.CloseWindow();
		}
	}

	private bool CanUseWheel()
	{
		if (mPlayer != null && mPlayer == MonoSingletonT<UnitManager>.Instance.localPlayer && mPlayer.isLocalPlayer && mPlayer.isActived && !mPlayer.IsDead && mPlayer.UnitSubType == EUnitSubType.Student && mExpressionComponent != null && mExpressionComponent.owner == mPlayer)
		{
			return mExpressionComponent.CanOpenWheel();
		}
		return false;
	}

	private void CancelWheel()
	{
		if (mPlayer != null && mPlayer == MonoSingletonT<UnitManager>.Instance.localPlayer && mInputComponent != null && mInputComponent.owner == mPlayer)
		{
			mInputComponent.CancelExpressionWheel();
		}
		if (!mIsClosing)
		{
			CloseWindow();
		}
	}

	private void ShowNextPage()
	{
		if (!mIsClosing && CanUseWheel())
		{
			int count = mExpressionItems.Count;
			int count2 = SingletonT<ExpressionDataManager>.Instance.AllExpressions.Count;
			if (count != 0 && count2 > count)
			{
				int num = (count2 - 1) / count + 1;
				mCurrentPage = (mCurrentPage + 1) % num;
				RefreshPage();
			}
		}
	}

	private void RefreshPage()
	{
		SelectItem(null);
		IReadOnlyList<Expression> allExpressions = SingletonT<ExpressionDataManager>.Instance.AllExpressions;
		int count = mExpressionItems.Count;
		int num = ((count > 0 && allExpressions.Count > 0) ? ((allExpressions.Count - 1) / count + 1) : 0);
		mCurrentPage = ((num > 0) ? Mathf.Clamp(mCurrentPage, 0, num - 1) : 0);
		mRememberedPage = mCurrentPage;
		int num2 = mCurrentPage * count;
		for (int i = 0; i < count; i++)
		{
			ExpressionItem expressionItem = mExpressionItems[i];
			if (!(expressionItem == null))
			{
				int num3 = num2 + i;
				bool flag = num3 < allExpressions.Count;
				expressionItem.SetData(flag ? allExpressions[num3] : null);
				expressionItem.gameObject.SetActive(flag);
			}
		}
		RefreshAvailability();
		if (mCurSelectedNameTxt != null)
		{
			mCurSelectedNameTxt.SetLocalizedContent(string.Empty);
		}
		if (mNextPageBtn != null)
		{
			mNextPageBtn.interactable = count > 0 && allExpressions.Count > count;
		}
		RefreshPageControls(WheelGamepad);
	}

	private void RefreshPageControls(IGamepadTemplate pad)
	{
		mPagePad = pad;
		Joystick joystick = mRuleInputManager?.ActiveGamepad;
		ControllerMap worldMap = ((pad == null) ? null : ReInput.players.GetPlayer(0).controllers.maps.GetMap(ControllerType.Joystick, joystick.id, 0, 0));
		mPageButton = AvailablePageButton(pad?.rightStick?.press, worldMap) ?? AvailablePageButton(pad?.rightShoulder1, worldMap);
		IControllerElementTarget controllerElementTarget = mPageButton?.source.target;
		bool flag = controllerElementTarget != null && mNextPageBtn != null && mNextPageBtn.interactable;
		Sprite sprite = (flag ? joystick.GetElementIdentifierById(controllerElementTarget.elementIdentifierId) : null)?.glyph as Sprite;
		if (mPageKeyIcon != null)
		{
			mPageKeyIcon.sprite = sprite;
			mPageKeyIcon.gameObject.SetActive(sprite != null);
		}
		if (mPageKeyName != null)
		{
			bool flag2 = flag && sprite == null;
			mPageKeyName.gameObject.SetActive(flag2);
			if (flag2)
			{
				mPageKeyName.SetLocalizedContent(controllerElementTarget.descriptiveName);
			}
		}
	}

	private static IControllerTemplateButton AvailablePageButton(IControllerTemplateButton button, ControllerMap worldMap)
	{
		IControllerElementTarget controllerElementTarget = button?.source?.target;
		if (controllerElementTarget == null || !controllerElementTarget.hasTarget || worldMap == null)
		{
			return null;
		}
		foreach (ActionElementMap item in worldMap.ElementMapsWithAction("ShowAnimations"))
		{
			if (item.enabled && item.elementIdentifierId == controllerElementTarget.elementIdentifierId)
			{
				return null;
			}
		}
		return button;
	}

	private void RefreshAvailability()
	{
		for (int i = 0; i < mExpressionItems.Count; i++)
		{
			ExpressionItem expressionItem = mExpressionItems[i];
			if (!(expressionItem == null))
			{
				Expression data = expressionItem.Data;
				bool available = data != null && !string.IsNullOrEmpty(data.AnimParam) && mExpressionComponent != null && mExpressionComponent.CanPlayExpression(data.Id);
				expressionItem.SetAvailable(available);
			}
		}
	}

	private void UpdateSelection()
	{
		Camera camera = ((canvas.renderMode == RenderMode.ScreenSpaceOverlay) ? null : canvas.worldCamera);
		IGamepadTemplate wheelGamepad = WheelGamepad;
		Vector2 vector5 = (TouchInputBridge.HasPointerPosition ? TouchInputBridge.PointerPosition : (Vector2)Input.mousePosition);
		if (wheelGamepad == null && mNextPageBtn != null && mNextPageBtn.gameObject.activeInHierarchy && RectTransformUtility.RectangleContainsScreenPoint((RectTransform)mNextPageBtn.transform, vector5, camera))
		{
			SelectItem(null);
			return;
		}
		Vector2 zero = Vector2.zero;
		int num = 0;
		for (int i = 0; i < mExpressionItems.Count; i++)
		{
			ExpressionItem expressionItem = mExpressionItems[i];
			if (!(expressionItem == null))
			{
				zero += GetScreenCenter((RectTransform)expressionItem.transform, camera);
				num++;
			}
		}
		if (num == 0)
		{
			SelectItem(null);
			return;
		}
		zero = ((mWheelCenter != null) ? GetScreenCenter(mWheelCenter, camera) : (zero / num));
		Vector2 lhs = wheelGamepad?.rightStick.value ?? (vector5 - zero);
		float num2 = ((wheelGamepad != null) ? 0.3f : mSelectionDeadZone);
		if (lhs.sqrMagnitude <= num2 * num2)
		{
			SelectItem(null);
			return;
		}
		lhs.Normalize();
		ExpressionItem expressionItem2 = null;
		float num3 = -2f;
		for (int j = 0; j < mExpressionItems.Count; j++)
		{
			ExpressionItem expressionItem3 = mExpressionItems[j];
			if (expressionItem3 == null)
			{
				continue;
			}
			RectTransform rect = (RectTransform)expressionItem3.transform;
			if (wheelGamepad == null && expressionItem3.isActiveAndEnabled && expressionItem3.Data != null && expressionItem3.IsHovered && RectTransformUtility.RectangleContainsScreenPoint(rect, vector5, camera))
			{
				SelectItem(expressionItem3);
				return;
			}
			Vector2 vector6 = GetScreenCenter(rect, camera) - zero;
			if (!(vector6.sqrMagnitude <= 0.0001f))
			{
				float num4 = Vector2.Dot(lhs, vector6.normalized);
				if (num4 > num3)
				{
					num3 = num4;
					expressionItem2 = expressionItem3;
				}
			}
		}
		SelectItem((expressionItem2 != null && expressionItem2.isActiveAndEnabled && expressionItem2.Data != null) ? expressionItem2 : null);
	}

	private static Vector2 GetScreenCenter(RectTransform rect, Camera uiCamera)
	{
		return RectTransformUtility.WorldToScreenPoint(uiCamera, rect.TransformPoint(rect.rect.center));
	}

	private void SelectItem(ExpressionItem item)
	{
		if (mSelectedItem == item)
		{
			if (item == null && mCurSelectedNameTxt != null && mCurSelectedNameTxt.text.Length > 0)
			{
				mCurSelectedNameTxt.SetLocalizedContent(string.Empty);
			}
			return;
		}
		if (mSelectedItem != null)
		{
			mSelectedItem.SetSelected(selected: false);
		}
		mSelectedItem = item;
		if (mSelectedItem != null)
		{
			mSelectedItem.SetSelected(selected: true);
		}
		if (mCurSelectedNameTxt != null)
		{
			mCurSelectedNameTxt.SetLocalizedContent((item != null) ? SingletonT<LocalizationMgr>.Instance.GetText(item.Data.Name) : string.Empty);
		}
	}
}
