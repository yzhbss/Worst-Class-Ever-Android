using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.U2D;
using UnityEngine.UI;
using libx;

public class UIManager : SingletonT<UIManager>
{
	private sealed class UILoadOperation
	{
		public CancellationToken CancellationToken { get; }

		public UILoadOperation(CancellationToken cancellationToken)
		{
			CancellationToken = cancellationToken;
		}
	}

	public Transform m_UIRoot;

	private Dictionary<ECanvasOrderType, int> m_CanvasOrderMap;

	private List<UIWindow> m_ShowUIList;

	private readonly Dictionary<EUIWindowType, GameObject> m_WindowSelects = new Dictionary<EUIWindowType, GameObject>();

	private Dictionary<EUIWindowType, int> m_WindowMsgMap;

	private Dictionary<EUIAtlasType, SpriteAtlas> m_AtlasMap;

	private MultiDictionary<EUIAtlasType, string, Sprite> mSpriteDic;

	private Dictionary<EUIWindowType, UILoadOperation> mViewLoadingMap;

	private List<SpriteAtlas> m_ViewAtlasMap;

	private readonly List<EUIWindowType> ignoreCornerList = new List<EUIWindowType>
	{
		EUIWindowType.BattleMain,
		EUIWindowType.Interection,
		EUIWindowType.PopNotice,
		EUIWindowType.TeacherTrickTips
	};

	private int _curShowingCornerUI;

	private float StandardWidth = 1920f;

	private float StandardHeight = 1080f;

	private float StandardRate;

	private float DeviceRate;

	public Camera m_2DCamera { get; private set; }

	public bool HasExpressionBlockingUI
	{
		get
		{
			if (m_ShowUIList != null)
			{
				for (int i = 0; i < m_ShowUIList.Count; i++)
				{
					UIWindow uIWindow = m_ShowUIList[i];
					if (uIWindow != null && uIWindow.GetVisible() && IsExpressionBlockingWindow(uIWindow.m_WindowType))
					{
						return true;
					}
				}
			}
			if (mViewLoadingMap != null)
			{
				foreach (KeyValuePair<EUIWindowType, UILoadOperation> item in mViewLoadingMap)
				{
					if (!item.Value.CancellationToken.IsCancellationRequested && IsExpressionBlockingWindow(item.Key))
					{
						return true;
					}
				}
			}
			return false;
		}
	}

	public event Action OperationWindowOpening;

	public static bool IsExpressionBlockingWindow(EUIWindowType type)
	{
		if (type != EUIWindowType.None && type != EUIWindowType.BattleMain && type != EUIWindowType.Interection && type != EUIWindowType.TeacherTrickTips && type != EUIWindowType.PopNotice)
		{
			return type != EUIWindowType.Expression;
		}
		return false;
	}

	protected override void OnInit()
	{
		if (SingletonT<UIManager>.Instance != null)
		{
			m_CanvasOrderMap = new Dictionary<ECanvasOrderType, int>();
			m_ShowUIList = new List<UIWindow>();
			m_WindowMsgMap = new Dictionary<EUIWindowType, int>();
			m_ViewAtlasMap = new List<SpriteAtlas>();
			mViewLoadingMap = new Dictionary<EUIWindowType, UILoadOperation>();
			StandardRate = StandardWidth / StandardHeight;
			m_UIRoot = ((GameRoot.Inst != null) ? GameRoot.Inst.UIRoot : null);
			m_2DCamera = ((m_UIRoot != null) ? m_UIRoot.GetComponent<Camera>() : null);
			m_AtlasMap = new Dictionary<EUIAtlasType, SpriteAtlas>();
			mSpriteDic = new MultiDictionary<EUIAtlasType, string, Sprite>();
			RegisterMsg();
			InitAtlas();
		}
	}

	public void RegisterMsg()
	{
		MsgCenter.Register<eCmdType, eClickType, float>(100, GetCmdInput);
	}

	private Transform ResolveUIRoot()
	{
		if (m_UIRoot == null && GameRoot.Inst != null)
		{
			m_UIRoot = GameRoot.Inst.UIRoot;
			if (m_UIRoot == null)
			{
				m_UIRoot = GameRoot.Inst.transform.Find("UIRoot");
			}
			if (m_UIRoot != null && m_2DCamera == null)
			{
				m_2DCamera = m_UIRoot.GetComponent<Camera>();
			}
		}
		return m_UIRoot;
	}

	public void InitAtlas()
	{
		for (int i = 0; i < 2; i++)
		{
			EUIAtlasType type = (EUIAtlasType)i;
			string atlasPathWithType = GetAtlasPathWithType(type);
			if (string.IsNullOrEmpty(atlasPathWithType))
			{
				continue;
			}
			AssetsMgr.LoadAsync<SpriteAtlas>(atlasPathWithType, (AssetRequest asset) =>
			{
				if (asset.asset != null)
				{
					m_AtlasMap.Add(type, (SpriteAtlas)asset.asset);
				}
			});
		}
		// ===== 移植补丁：Android 重建包后图集取不到 Sprite 时直载原始表情图标 =====
		PortExpressionSpriteCache.WarmAll();
	}

	public Sprite GetSpriteFromAtlas(string spriteName, EUIAtlasType atlas)
	{
		SpriteAtlas value = null;
		Sprite result = null;
		if (!m_AtlasMap.IsNullOrEmpty() && m_AtlasMap.TryGetValue(atlas, out value))
		{
			Sprite cached;
			if (mSpriteDic.TryGetValue(atlas, spriteName, out cached))
			{
				result = cached;
			}
			else
			{
				result = value.GetSprite(spriteName);
				if (result != null)
				{
					mSpriteDic.Add(atlas, spriteName, result);
				}
			}
		}
		if (result == null && atlas == EUIAtlasType.Expression)
		{
			result = PortExpressionSpriteCache.GetOrLoad(spriteName, null);
		}
		if (result != null)
		{
			return result;
		}
		DebugUtil.LogE($"GetSpriteFromAtlas fail spriteName:{spriteName},atlas:{atlas}");
		return null;
	}

	public static string GetAtlasPathWithType(EUIAtlasType type, int subType = 0)
	{
		if (type == EUIAtlasType.Expression)
		{
			return "Assets/Pack/UI/Atlas/Views/Expression.spriteatlas";
		}
		return string.Empty;
	}

	private void LoadAtlas(string path)
	{
		AssetsMgr.LoadAsync<SpriteAtlas>(path, (AssetRequest asset) =>
		{
			if (asset.asset != null)
			{
				m_ViewAtlasMap.Add((SpriteAtlas)asset.asset);
			}
		});
	}

	public async UniTask<UIWindow> ShowUI(EUIWindowType type, IUIParam param = null, CancellationToken cancellationToken = default(CancellationToken))
	{
		cancellationToken.ThrowIfCancellationRequested();
		if (IsExpressionBlockingWindow(type))
		{
			OperationWindowOpening?.Invoke();
		}
		while (true)
		{
			if (!mViewLoadingMap.TryGetValue(type, out var pending) || pending.CancellationToken.IsCancellationRequested)
			{
				break;
			}
			await UniTask.WaitUntil(() => !mViewLoadingMap.TryGetValue(type, out var value2) || value2 != pending || pending.CancellationToken.IsCancellationRequested, PlayerLoopTiming.Update, cancellationToken);
			cancellationToken.ThrowIfCancellationRequested();
		}
		UIWindow uIWindow = m_ShowUIList.Find((UIWindow ui) => ui.m_WindowType == type);
		if (uIWindow != null)
		{
			uIWindow.SetUIParam(param);
			cancellationToken.ThrowIfCancellationRequested();
			if (!uIWindow.GetVisible())
			{
				CheckIfShowCorner(type, 1);
				RememberTopSelection();
				uIWindow.SetVisible(value: true);
				RefreshTopWindow();
			}
			return uIWindow;
		}
		UILoadOperation operation = new UILoadOperation(cancellationToken);
		mViewLoadingMap[type] = operation;
		bool opened = false;
		CheckIfShowCorner(type, 1);
		try
		{
			uIWindow = await _LoadUI(type, param, cancellationToken);
			opened = uIWindow != null;
			return uIWindow;
		}
		finally
		{
			if (mViewLoadingMap.TryGetValue(type, out var value) && value == operation)
			{
				mViewLoadingMap.Remove(type);
			}
			if (!opened)
			{
				CheckIfShowCorner(type, -1);
			}
		}
	}

	public void ShowAllUI()
	{
		if (m_ShowUIList.Count == 0)
		{
			return;
		}
		foreach (UIWindow showUI in m_ShowUIList)
		{
			if (!showUI.GetVisible())
			{
				showUI.gameObject.SetActive(value: true);
			}
		}
	}

	public bool IsUIOpen(EUIWindowType type)
	{
		return m_ShowUIList.Find((UIWindow ui) => ui.m_WindowType == type) != null;
	}

	public bool IsUIOpenOrLoading(EUIWindowType type)
	{
		if (mViewLoadingMap.TryGetValue(type, out var value) && !value.CancellationToken.IsCancellationRequested)
		{
			return true;
		}
		for (int i = 0; i < m_ShowUIList.Count; i++)
		{
			if (m_ShowUIList[i] != null && m_ShowUIList[i].m_WindowType == type)
			{
				return true;
			}
		}
		return false;
	}

	public UIWindow GetOpenUI(EUIWindowType type)
	{
		return m_ShowUIList.Find((UIWindow ui) => ui.m_WindowType == type);
	}

	public void CloseUI(EUIWindowType type, bool temp = false)
	{
		if (m_ShowUIList.Count == 0)
		{
			return;
		}
		UIWindow uIWindow = m_ShowUIList.Find((UIWindow ui) => ui.m_WindowType == type);
		if (uIWindow == null)
		{
			return;
		}
		bool flag = GetTopInputWindow() == uIWindow;
		if (temp)
		{
			if (!uIWindow.GetVisible())
			{
				return;
			}
			uIWindow.gameObject.SetActive(value: false);
		}
		else
		{
			if (uIWindow.GetVisible() && !uIWindow.isCloseAnimPlayed)
			{
				uIWindow.CloseWindow();
				return;
			}
			m_ShowUIList.Remove(uIWindow);
			m_WindowSelects.Remove(type);
			uIWindow.Back();
			MsgCenter.Broadcast(202, (int)type);
			if (CheckNeedHideOthers(type))
			{
				ShowAllUI();
			}
		}
		CheckIfShowCorner(type, -1);
		if (flag)
		{
			RefreshTopWindow();
		}
	}

	public void CloseAllUI(bool temp = false)
	{
		if (!temp)
		{
			m_CanvasOrderMap.Clear();
		}
		if (m_ShowUIList.Count == 0)
		{
			return;
		}
		for (int num = m_ShowUIList.Count - 1; num >= 0; num--)
		{
			if (temp)
			{
				if (m_ShowUIList[num].m_CanvasOrder != ECanvasOrderType.Special && m_ShowUIList[num].m_CanvasOrder != ECanvasOrderType.PopUp)
				{
					m_ShowUIList[num].gameObject.SetActive(value: false);
				}
			}
			else
			{
				m_ShowUIList[num].Back();
			}
		}
		if (!temp)
		{
			m_ShowUIList.Clear();
			m_WindowSelects.Clear();
			ResetCorserCount();
			RefreshTopWindow();
		}
	}

	public void CloseAllUIWithoutIgnore()
	{
		if (m_ShowUIList.Count == 0)
		{
			return;
		}
		for (int num = m_ShowUIList.Count - 1; num >= 0; num--)
		{
			if (!isInIgnoreList(m_ShowUIList[num].m_WindowType) && m_ShowUIList[num].m_CanvasOrder != ECanvasOrderType.Special && m_ShowUIList[num].m_CanvasOrder != ECanvasOrderType.PopUp)
			{
				m_ShowUIList[num].CloseWindow();
			}
		}
	}

	private async UniTask<UIWindow> _LoadUI(EUIWindowType type, IUIParam param, CancellationToken cancellationToken)
	{
		string bundleName = "Assets/Pack/UI/Prefabs/{0}/UI_{1}_p.prefab";
		string text = type.ToString();
		bundleName = string.Format(bundleName, text, text);
		ResolveUIRoot();
		MonoObject monoObject = await ObjectManager.Get((int)type, bundleName, m_UIRoot, (bool success, MonoObject monoObject2) =>
		{
			if (success && monoObject2 is UIWindow uIWindow)
			{
				if (!isInIgnoreList(type))
				{
					RememberTopSelection();
				}
				uIWindow.SetUIParam(param);
			}
		}, null, cancellationToken);
		try
		{
			cancellationToken.ThrowIfCancellationRequested();
			if (monoObject == null)
			{
				DebugUtil.LogE($"Load UI fail:::{type}, path:{bundleName}");
				return null;
			}
			Canvas component = monoObject.GetComponent<Canvas>();
			if (component == null)
			{
				DebugUtil.LogE("Canvas Lost:::" + type);
				monoObject.Back();
				return null;
			}
			UIWindow openUI = GetOpenUI(type);
			if (openUI != null && openUI != monoObject)
			{
				DebugUtil.LogE($"Duplicate UI window detected, destroy the newer one. type:{type}");
				UnityEngine.Object.Destroy(monoObject.gameObject);
				return openUI;
			}
			if (m_UIRoot != null && monoObject.transform.parent != m_UIRoot)
			{
				DebugUtil.LogE($"UI window parent fixed to UIRoot. type:{type}");
				monoObject.transform.SetParent(m_UIRoot, worldPositionStays: false);
			}
			if (component.renderMode == RenderMode.ScreenSpaceCamera)
			{
				component.worldCamera = null;
				component.renderMode = RenderMode.ScreenSpaceOverlay;
			}
			else if (component.renderMode == RenderMode.WorldSpace)
			{
				component.worldCamera = m_2DCamera;
			}
			UIWindow component2 = monoObject.GetComponent<UIWindow>();
			if (component2.isCloseAnimPlayed)
			{
				m_WindowSelects.Remove(type);
				component2.Back();
				RefreshTopWindow();
				return null;
			}
			component.sortingOrder = _AllocCanvasOrder(component2.m_CanvasOrder);
			if (CheckNeedChangeScale(type))
			{
				CanvasScaler component3 = monoObject.GetComponent<CanvasScaler>();
				if (component3 != null)
				{
					DeviceRate = (float)Screen.width / (float)Screen.height;
					if (StandardRate <= DeviceRate)
					{
						component3.matchWidthOrHeight = 1f;
					}
					else
					{
						component3.matchWidthOrHeight = 0f;
					}
				}
			}
			if (CheckNeedHideOthers(type))
			{
				CloseAllUI(temp: true);
			}
			cancellationToken.ThrowIfCancellationRequested();
			m_ShowUIList.Add(component2);
			UIWindow topInputWindow = GetTopInputWindow();
			if (topInputWindow == component2 || topInputWindow == null)
			{
				RefreshTopWindow();
			}
			return component2;
		}
		catch
		{
			if (monoObject != null && !m_ShowUIList.Contains(monoObject as UIWindow))
			{
				monoObject.Back();
			}
			throw;
		}
	}

	private int _AllocCanvasOrder(ECanvasOrderType type)
	{
		int num = 0;
		num = ((!m_CanvasOrderMap.ContainsKey(type)) ? ((int)type) : ((_GetShowUICountByOrder(type) != 0) ? (m_CanvasOrderMap[type] + 1) : ((int)type)));
		m_CanvasOrderMap[type] = num;
		return num;
	}

	private int _GetShowUICountByOrder(ECanvasOrderType type)
	{
		if (m_ShowUIList.Count == 0)
		{
			return 0;
		}
		return m_ShowUIList.FindAll((UIWindow x) => x.m_CanvasOrder == type)?.Count ?? 0;
	}

	public bool CheckNeedHideOthers(EUIWindowType type)
	{
		if (type == EUIWindowType.Login)
		{
			return true;
		}
		return false;
	}

	private bool CheckNeedChangeScale(EUIWindowType type)
	{
		return false;
	}

	public void WriteMsgForWindow(EUIWindowType type, int msg)
	{
		m_WindowMsgMap[type] = msg;
	}

	public int ReadWindowsMsg(EUIWindowType type, bool clean = true)
	{
		int value = 0;
		if (m_WindowMsgMap.TryGetValue(type, out value) && clean)
		{
			m_WindowMsgMap[type] = 0;
		}
		return value;
	}

	public void CheckIfShowCorner(EUIWindowType type, int count)
	{
		if (!ignoreCornerList.Contains(type))
		{
			_curShowingCornerUI += count;
			RefreshCursorState();
		}
	}

	public void RefreshCursorState()
	{
		if (_curShowingCornerUI > 0)
		{
			MonoSingletonT<InputManager>.Instance.SetCursorState(CursorLockMode.Confined);
		}
		else
		{
			MonoSingletonT<InputManager>.Instance.SetCursorState(CursorLockMode.Locked);
		}
	}

	public bool isInIgnoreList(EUIWindowType type)
	{
		return ignoreCornerList.Contains(type);
	}

	public void ResetCorserCount()
	{
		_curShowingCornerUI = 0;
		MonoSingletonT<InputManager>.Instance.SetCursorState(CursorLockMode.Locked);
	}

	public void GetCmdInput(eCmdType cmdType, eClickType clickType, float holdTime)
	{
		if (cmdType != eCmdType.UIEscape || clickType != eClickType.Click || GamepadTextEntry.HandleBack())
		{
			return;
		}
		UIWindow topInputWindow = GetTopInputWindow();
		if (topInputWindow == null)
		{
			return;
		}
		GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
		if (gameObject != null && !gameObject.transform.IsChildOf(topInputWindow.transform))
		{
			gameObject = null;
		}
		Dropdown dropdown = ((gameObject != null) ? gameObject.GetComponentInParent<Dropdown>() : null);
		if (dropdown != null && dropdown.transform.Find("Dropdown List") != null)
		{
			dropdown.Hide();
			return;
		}
		if (gameObject != null)
		{
			TMP_Dropdown componentInParent = gameObject.GetComponentInParent<TMP_Dropdown>();
			if ((object)componentInParent != null && componentInParent.IsExpanded)
			{
				componentInParent.Hide();
				return;
			}
		}
		topInputWindow.UIBack();
	}

	internal UIWindow GetTopInputWindow()
	{
		UIWindow uIWindow = null;
		if (m_ShowUIList == null)
		{
			return null;
		}
		for (int num = m_ShowUIList.Count - 1; num >= 0; num--)
		{
			UIWindow uIWindow2 = m_ShowUIList[num];
			if (!(uIWindow2 == null) && uIWindow2.isActiveAndEnabled && !isInIgnoreList(uIWindow2.m_WindowType) && (uIWindow == null || uIWindow2.GetCanvasOrder() > uIWindow.GetCanvasOrder()))
			{
				uIWindow = uIWindow2;
			}
		}
		return uIWindow;
	}

	public bool HasWindowSelect(EUIWindowType type)
	{
		return m_WindowSelects.ContainsKey(type);
	}

	internal GameObject GetSavedSelection(EUIWindowType type)
	{
		if (!m_WindowSelects.TryGetValue(type, out var value))
		{
			return null;
		}
		return value;
	}

	private void RememberTopSelection()
	{
		UIWindow topInputWindow = GetTopInputWindow();
		GameObject gameObject = GamepadTextEntry.ActiveField?.gameObject ?? EventSystem.current?.currentSelectedGameObject;
		if (topInputWindow != null && gameObject != null && gameObject.transform.IsChildOf(topInputWindow.transform))
		{
			m_WindowSelects[topInputWindow.m_WindowType] = gameObject;
		}
	}

	public void AddSelectObject(EUIWindowType type, GameObject selectObj)
	{
		if (!isInIgnoreList(type))
		{
			m_WindowSelects[type] = selectObj;
			UIWindow topInputWindow = GetTopInputWindow();
			if ((object)topInputWindow != null && topInputWindow.m_WindowType == type)
			{
				SelectObject(selectObj);
			}
		}
	}

	public void SwitchSelectObject(EUIWindowType type, GameObject selectObj)
	{
		if (m_WindowSelects.ContainsKey(type))
		{
			m_WindowSelects[type] = selectObj;
			UIWindow topInputWindow = GetTopInputWindow();
			if ((object)topInputWindow != null && topInputWindow.m_WindowType == type)
			{
				SelectObject(selectObj);
			}
		}
	}

	private static void SelectObject(GameObject target)
	{
		EventSystem current = EventSystem.current;
		if (current != null && current.currentSelectedGameObject != target && !current.alreadySelecting)
		{
			current.SetSelectedGameObject(target);
		}
	}

	private static bool CanFocus(GameObject target, UIWindow window)
	{
		if (target != null && target.transform.IsChildOf(window.transform) && target.TryGetComponent<Selectable>(out var component) && component.isActiveAndEnabled && component.IsInteractable())
		{
			return component.navigation.mode != Navigation.Mode.None;
		}
		return false;
	}

	private void RefreshTopWindow()
	{
		UIWindow topInputWindow = GetTopInputWindow();
		MonoSingletonT<InputManager>.Instance.ApplyWindowInput((topInputWindow != null) ? topInputWindow.m_WindowType : EUIWindowType.None);
		RestoreSelection(topInputWindow);
	}

	private void RestoreSelection(UIWindow top)
	{
		if (GamepadTextEntry.RestoreSelection())
		{
			return;
		}
		GameObject gameObject = EventSystem.current?.currentSelectedGameObject;
		if (top == null)
		{
			if (gameObject != null && gameObject.GetComponentInParent<UIWindow>(includeInactive: true) != null)
			{
				SelectObject(null);
			}
		}
		else
		{
			if (CanFocus(gameObject, top))
			{
				return;
			}
			if (!top.canvasGroup.interactable)
			{
				SelectObject(null);
				return;
			}
			if (!m_WindowSelects.TryGetValue(top.m_WindowType, out var value))
			{
				SelectObject(null);
				return;
			}
			if (!CanFocus(value, top))
			{
				value = top.FindDefaultSelectable();
			}
			if (!CanFocus(value, top))
			{
				value = null;
			}
			m_WindowSelects[top.m_WindowType] = value;
			SelectObject(value);
		}
	}

	public void ActiveSelectObject()
	{
		RestoreSelection(GetTopInputWindow());
	}
}
