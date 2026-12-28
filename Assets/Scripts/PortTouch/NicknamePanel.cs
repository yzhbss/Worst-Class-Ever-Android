using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 移植版改名面板（局内 / 大厅都能用）。
///
/// 设计要点：
///  · 不依赖 EventSystem 与 GraphicRaycaster，全部用 Input.touches 手工命中判定，
///    因此不会和游戏原有 UI 抢焦点，也不会因 Input System 包缺失而报错；
///  · 输入走系统键盘 TouchScreenKeyboard，调用 Android 原生输入法，中文正常；
///  · 保存时写 PlayerPrefs + nickname.txt，并尝试把新名字即时广播给同房间的人
///    （用反射调用 NameLabelComponent.PortApplyName，没打名称补丁也不会编译失败）。
///
/// 打开方式：触屏 HUD 左上角「名」按钮；或任意脚本里 NicknamePanel.Open()
/// </summary>
public class NicknamePanel : MonoBehaviour
{
    public static bool IsOpen { get; private set; }

    private const float Design = 720f;   // 设计基准短边
    private const float CardW = 660f;    // 卡片设计宽
    private const float CardH = 552f;    // 卡片设计高
    private const float CardHCompact = 262f;  // 键盘弹出时的紧凑高度
    private const int MaxLen = 12;

    private static NicknamePanel _inst;

    private Canvas _canvas;
    private RectTransform _root, _card, _editRect, _toastRect, _cancelRt, _okRt, _closeRt;
    private Image _mask, _cardBg, _editBg;
    private Text _title, _current, _hint, _editText, _toast, _toastShadow, _foot;
    private readonly List<Item> _items = new List<Item>();
    private readonly List<RectTransform> _chips = new List<RectTransform>();
    private bool _compact;

    // 设计尺寸 / 设计坐标 / 设计字号（Build 时登记，Layout 时乘 s）
    private readonly Dictionary<RectTransform, Vector2> _dSize = new Dictionary<RectTransform, Vector2>();
    private readonly Dictionary<RectTransform, Vector2> _dPos = new Dictionary<RectTransform, Vector2>();
    private readonly Dictionary<Text, int> _dFont = new Dictionary<Text, int>();

    private string _edit;
    private string _kbPrev;
    private TouchScreenKeyboard _kb;
    private float _s = 1f;
    private float _hintUntil;
    private string _hintDefault;
    private int _lastW, _lastH;
    private Font _font;
    private Sprite _round;
    private Coroutine _co;

    private class Item
    {
        public RectTransform rt;
        public Image img;
        public Color normal;
        public Color active;
        public System.Action action;
        public int finger = -1;
        public bool pressed;
    }

    // ------------------------------------------------------------ 生命周期

    private void Awake()
    {
        _inst = this;
        Build();
        Layout();
        SetCanvasActive(false);
    }

    private void OnDestroy()
    {
        if (_inst == this) _inst = null;
        IsOpen = false;
    }

    /// <summary>手动创建（TouchBootstrap 已自动调用，重复调用无副作用）。</summary>
    public static void EnsureCreated()
    {
        if (_inst != null) return;
        var go = new GameObject("NicknamePanel");
        Object.DontDestroyOnLoad(go);
        go.AddComponent<NicknamePanel>();
    }

    public static void Open()
    {
        EnsureCreated();
        if (_inst != null) _inst.Show();
    }

    private void Show()
    {
        if (IsOpen) return;
        IsOpen = true;

        _edit = PortNickname.Value;
        _kbPrev = _edit;
        if (_kb != null) { _kb.active = false; _kb = null; }
        SetCompact(false);

        Layout();
        RefreshTexts();
        SetCanvasActive(true);

        if (_mask != null) _mask.color = new Color(0f, 0f, 0f, 0f);
        if (_cardBg != null) _cardBg.transform.localScale = Vector3.one * 0.92f;
        if (_toastRect != null) _toastRect.gameObject.SetActive(false);

        StopCo();
        _co = StartCoroutine(FadeIn());
    }

    private void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (_kb != null) { _kb.active = false; _kb = null; }
        ResetPointers();
    }

    private void SetCanvasActive(bool v)
    {
        if (_canvas != null) _canvas.enabled = v;
        if (!v) ResetPointers();
    }

    private void ResetPointers()
    {
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            it.finger = -1;
            it.pressed = false;
            if (it.img != null) it.img.color = it.normal;
        }
    }

    // ------------------------------------------------------------ 构建 UI

    private void Build()
    {
        _font = ResolveFont();
        _round = MakeRoundedSprite(64, 20);

        var canvasGo = new GameObject("NicknameCanvas", typeof(RectTransform));
        canvasGo.transform.SetParent(transform, false);
        _canvas = canvasGo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 2000;
        _canvas.enabled = false;
        // 只用来吃掉点击、防止穿透到下层游戏 UI；自己的按钮判定不依赖它
        canvasGo.AddComponent<GraphicRaycaster>();
        _root = canvasGo.GetComponent<RectTransform>();

        // 半透明遮罩
        var maskGo = new GameObject("Mask", typeof(RectTransform));
        maskGo.transform.SetParent(_root, false);
        var maskRt = maskGo.GetComponent<RectTransform>();
        maskRt.anchorMin = Vector2.zero;
        maskRt.anchorMax = Vector2.one;
        maskRt.offsetMin = Vector2.zero;
        maskRt.offsetMax = Vector2.zero;
        _mask = maskGo.AddComponent<Image>();
        _mask.color = new Color(0f, 0f, 0f, 0.76f);
        _mask.raycastTarget = true;   // 拦住点击，避免点到下层的游戏按钮

        // 卡片
        _card = NewRect("Card", _root, 0f, 0f, CardW, CardH);
        _cardBg = _card.gameObject.AddComponent<Image>();
        _cardBg.sprite = _round;
        _cardBg.type = Image.Type.Sliced;
        _cardBg.color = new Color(0.101f, 0.110f, 0.137f, 0.99f);
        _cardBg.raycastTarget = false;

        _title = NewText("Title", _card, 0f, 30f, 470f, 54f, 40, Color.white, TextAnchor.MiddleLeft, FontStyle.Bold);
        _title.text = "玩家名称";

        _closeRt = NewButton("Close", _card, 270f, 28f, 62f, 62f, new Color(1f, 1f, 1f, 0.08f), Close);
        NewLabel(_closeRt, 36, new Color(1f, 1f, 1f, 0.72f), FontStyle.Normal).text = "\u00D7";

        _current = NewText("Current", _card, 0f, 92f, 560f, 36f, 27, new Color(1f, 1f, 1f, 0.46f), TextAnchor.MiddleLeft);

        // 输入区（点它调系统键盘）
        _editRect = NewRect("EditArea", _card, 0f, 142f, 560f, 96f);
        _editBg = _editRect.gameObject.AddComponent<Image>();
        _editBg.sprite = _round;
        _editBg.type = Image.Type.Sliced;
        _editBg.color = new Color(1f, 1f, 1f, 0.09f);
        _editBg.raycastTarget = false;
        _items.Add(new Item
        {
            rt = _editRect,
            img = _editBg,
            normal = _editBg.color,
            active = new Color(1f, 1f, 1f, 0.17f),
            action = OpenKeyboard
        });
        _editText = NewLabel(_editRect, 38, Color.white, FontStyle.Bold);

        _hint = NewText("Hint", _card, 0f, 250f, 560f, 30f, 23, new Color(1f, 1f, 1f, 0.44f), TextAnchor.MiddleCenter);
        _hintDefault = "点输入框调出键盘 · 最多 12 个字";

        // 预设名：两行三列
        string[] presets = { "同学", "转学生", "同桌", "课代表", "班长", "随机" };
        for (int i = 0; i < presets.Length; i++)
        {
            string p = presets[i];
            int row = i / 3, col = i % 3;
            float x = (col - 1) * 186f;
            float y = 294f + row * 62f;
            var rt = NewButton("Chip_" + p, _card, x, y, 170f, 52f, new Color(1f, 1f, 1f, 0.10f), delegate { OnPreset(p); });
            NewLabel(rt, 25, new Color(1f, 1f, 1f, 0.86f)).text = p;
            _chips.Add(rt);
        }

        // 取消 / 保存
        _cancelRt = NewButton("Cancel", _card, -142f, 432f, 250f, 68f, new Color(1f, 1f, 1f, 0.12f), Close);
        NewLabel(_cancelRt, 30, new Color(1f, 1f, 1f, 0.88f)).text = "取消";

        _okRt = NewButton("Save", _card, 142f, 432f, 250f, 68f, new Color(0.18f, 0.58f, 0.96f, 1f), Save);
        NewLabel(_okRt, 30, Color.white, FontStyle.Bold).text = "保存";

        _foot = NewText("Foot", _card, 0f, 514f, 600f, 28f, 21, new Color(1f, 1f, 1f, 0.34f), TextAnchor.MiddleCenter);
        _foot.text = "改完会立刻同步给同一房间的队友";

        // 轻提示
        _toastRect = NewRect("Toast", _root, 0f, 0f, 600f, 84f);
        _toastRect.anchorMin = _toastRect.anchorMax = new Vector2(0.5f, 0f);
        _toastRect.pivot = new Vector2(0.5f, 0f);
        var toastBg = _toastRect.gameObject.AddComponent<Image>();
        toastBg.sprite = _round;
        toastBg.type = Image.Type.Sliced;
        toastBg.color = new Color(0f, 0f, 0f, 0.84f);
        toastBg.raycastTarget = false;
        _toastShadow = NewLabel(_toastRect, 26, new Color(0f, 0f, 0f, 0.55f));
        _toast = NewLabel(_toastRect, 26, Color.white);
        _toastRect.gameObject.SetActive(false);
    }

    private Font ResolveFont()
    {
        // 与触屏 HUD 共用一套字体解析（优先系统 CJK 字体）
        return TouchHud.UiFont;
    }

    /// <summary>按设计坐标建元素（anchor 与 pivot 都固定左上 + 顶部中心），并登记设计值。</summary>
    private RectTransform NewRect(string name, Transform parent, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(w, h);
        rt.anchoredPosition = new Vector2(x, -y);
        _dSize[rt] = new Vector2(w, h);
        _dPos[rt] = new Vector2(x, -y);
        return rt;
    }

    /// <summary>段落文字（自己做布局定位）。</summary>
    private Text NewText(string name, Transform parent, float x, float y, float w, float h,
                         int size, Color color, TextAnchor anchor, FontStyle style = FontStyle.Normal)
    {
        var rt = NewRect(name, parent, x, y, w, h);
        var t = rt.gameObject.AddComponent<Text>();
        t.font = _font;
        t.color = color;
        t.alignment = anchor;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.supportRichText = false;
        _dFont[t] = size;
        t.fontSize = size;
        return t;
    }

    /// <summary>铺满父节点的文字（按钮、输入框里用）。</summary>
    private Text NewLabel(Transform parent, int size, Color color, FontStyle style = FontStyle.Normal)
    {
        var go = new GameObject("L", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        var t = go.AddComponent<Text>();
        t.font = _font;
        t.color = color;
        t.alignment = TextAnchor.MiddleCenter;
        t.fontStyle = style;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Wrap;
        t.verticalOverflow = VerticalWrapMode.Truncate;
        t.resizeTextForBestFit = true;
        t.resizeTextMinSize = 8;
        t.resizeTextMaxSize = size;
        t.supportRichText = false;
        _dFont[t] = size;
        t.fontSize = size;
        return t;
    }

    private RectTransform NewButton(string name, Transform parent, float x, float y, float w, float h,
                                    Color color, System.Action action)
    {
        var rt = NewRect(name, parent, x, y, w, h);
        var img = rt.gameObject.AddComponent<Image>();
        img.sprite = _round;
        img.type = Image.Type.Sliced;
        img.color = color;
        img.raycastTarget = false;
        _items.Add(new Item
        {
            rt = rt,
            img = img,
            normal = color,
            active = new Color(color.r, color.g, color.b, Mathf.Min(1f, color.a + 0.30f)),
            action = action
        });
        return rt;
    }

    private static Sprite MakeRoundedSprite(int size, int radius)
    {
        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color32[size * size];
        float r = radius;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(r - x, x - (size - 1 - r), 0f);
                float dy = Mathf.Max(r - y, y - (size - 1 - r), 0f);
                float d = Mathf.Sqrt(dx * dx + dy * dy);
                float a = Mathf.Clamp01(r - d + 0.5f);
                px[y * size + x] = new Color32(255, 255, 255, (byte)(a * 255));
            }
        }
        tex.SetPixels32(px);
        tex.Apply();
        return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f,
                             0, SpriteMeshType.FullRect, new Vector4(radius, radius, radius, radius));
    }

    // ------------------------------------------------------------ 布局

    private void Layout()
    {
        _lastW = Screen.width;
        _lastH = Screen.height;

        float unit = Mathf.Min(Screen.width, Screen.height);
        _s = Mathf.Max(0.45f, unit / Design);

        float cw = Mathf.Min(Screen.width * 0.92f, CardW * _s);
        float ch = (_compact ? CardHCompact : CardH) * _s;

        _card.sizeDelta = new Vector2(cw, ch);
        _card.anchoredPosition = new Vector2(0f, -Mathf.Min(Screen.height * 0.08f, 90f * _s));
        _card.localScale = Vector3.one;

        // 卡片内元素：设计值 × s
        var keys = new List<RectTransform>(_dSize.Keys);
        for (int i = 0; i < keys.Count; i++)
        {
            var rt = keys[i];
            if (rt == null || rt == _card) continue;
            rt.sizeDelta = _dSize[rt] * _s;
            if (_dPos.ContainsKey(rt)) rt.anchoredPosition = _dPos[rt] * _s;
        }

        foreach (var kv in _dFont)
        {
            if (kv.Key == null) continue;
            kv.Key.fontSize = Mathf.Max(8, Mathf.RoundToInt(kv.Value * _s));
        }

        // 紧凑模式：只留输入框 + 两个按钮，垂直居中排布
        if (_compact)
        {
            if (_editRect != null) _editRect.anchoredPosition = new Vector2(0f, -44f * _s);
            if (_cancelRt != null) _cancelRt.anchoredPosition = new Vector2(-142f * _s, -172f * _s);
            if (_okRt != null) _okRt.anchoredPosition = new Vector2(142f * _s, -172f * _s);
        }

        // 轻提示单独摆（锚点在底部中心）
        if (_toastRect != null)
        {
            _toastRect.sizeDelta = new Vector2(Mathf.Min(Screen.width * 0.88f, 640f * _s), 84f * _s);
            _toastRect.anchoredPosition = new Vector2(0f, 120f * _s);
        }
        if (_toastShadow != null) _toastShadow.rectTransform.anchoredPosition = new Vector2(1f * _s, -1f * _s);
        if (_toast != null) _toast.rectTransform.anchoredPosition = Vector2.zero;
    }

    // ------------------------------------------------------------ 每帧

    private void Update()
    {
        if (!IsOpen)
        {
            // 面板已关但还在播 toast 时，让 canvas 留一会儿
            if (_co == null && _canvas != null && _canvas.enabled) SetCanvasActive(false);
            return;
        }

        if (Screen.width != _lastW || Screen.height != _lastH) Layout();

        // 返回键：先收键盘，没有键盘就关面板
        if (Input.GetKeyDown(KeyCode.Escape))
        {
            if (_kb != null) { _kb.active = false; _kb = null; }
            else { Close(); return; }
        }

        TickKeyboard();
        FitForKeyboard();
        TickPointer();
        TickHint();
    }

    /// <summary>键盘弹出时切换紧凑布局，并按剩余空间缩放，保证按钮可用。</summary>
    private void FitForKeyboard()
    {
        if (_card == null) return;

        bool kbOpen = _kb != null && TouchScreenKeyboard.visible;
        if (!kbOpen)
        {
            SetCompact(false);
            if (Mathf.Abs(_card.localScale.x - 1f) > 0.001f) _card.localScale = Vector3.one;
            return;
        }

        float kbH = 0f;
        try { kbH = TouchScreenKeyboard.area.height; } catch { kbH = 0f; }
        if (kbH <= 1f) { SetCompact(false); return; }

        float top = Mathf.Abs(_card.anchoredPosition.y);
        float avail = Screen.height - kbH - top - 10f * _s;

        // 放不下整张卡片就收成紧凑模式（隐藏标题/当前名/预设名/说明）
        SetCompact(avail < CardH * _s);

        float h = _card.sizeDelta.y;
        if (h <= 0f) return;
        float k = Mathf.Clamp(avail / h, 0.5f, 1f);
        _card.localScale = new Vector3(k, k, 1f);
    }

    private void SetCompact(bool on)
    {
        if (_compact == on) return;
        _compact = on;

        if (_title != null) _title.gameObject.SetActive(!on);
        if (_closeRt != null) _closeRt.gameObject.SetActive(!on);
        if (_current != null) _current.gameObject.SetActive(!on);
        if (_hint != null) _hint.gameObject.SetActive(!on);
        if (_foot != null) _foot.gameObject.SetActive(!on);
        for (int i = 0; i < _chips.Count; i++)
            if (_chips[i] != null) _chips[i].gameObject.SetActive(!on);

        Layout();
    }

    private void TickPointer()
    {
        if (Application.isMobilePlatform)
        {
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                switch (t.phase)
                {
                    case TouchPhase.Began: PointerDown(t.fingerId, t.position); break;
                    case TouchPhase.Ended:
                    case TouchPhase.Canceled: PointerUp(t.fingerId, t.position); break;
                }
            }
        }
        else
        {
            if (Input.GetMouseButtonDown(0)) PointerDown(-1, Input.mousePosition);
            else if (Input.GetMouseButtonUp(0)) PointerUp(-1, Input.mousePosition);
        }
    }

    private void PointerDown(int id, Vector2 pos)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.finger >= 0 || it.rt == null) continue;
            if (RectTransformUtility.RectangleContainsScreenPoint(it.rt, pos, null))
            {
                it.finger = id;
                it.pressed = true;
                if (it.img != null) it.img.color = it.active;
                return;
            }
        }
    }

    private void PointerUp(int id, Vector2 pos)
    {
        for (int i = 0; i < _items.Count; i++)
        {
            var it = _items[i];
            if (it.finger != id) continue;

            bool hit = it.rt != null && RectTransformUtility.RectangleContainsScreenPoint(it.rt, pos, null);
            it.finger = -1;
            it.pressed = false;
            if (it.img != null) it.img.color = it.normal;
            if (hit && it.action != null) it.action();
            return;
        }
    }

    // ------------------------------------------------------------ 键盘

    private void OpenKeyboard()
    {
        if (!TouchScreenKeyboard.isSupported)
        {
            Hint("此设备不支持系统键盘，请点下面的预设名", 2.5f);
            return;
        }
        _kbPrev = _edit;
        _kb = TouchScreenKeyboard.Open(_edit ?? string.Empty, TouchScreenKeyboardType.Default,
                                       false, false, false, false, "输入昵称", MaxLen);
    }

    private void TickKeyboard()
    {
        if (_kb == null) return;

        string txt = _kb.text;
        if (txt != null && txt != _edit)
        {
            _edit = txt;
            RefreshEditText();
        }

        var st = _kb.status;
        if (st == TouchScreenKeyboard.Status.Canceled || st == TouchScreenKeyboard.Status.LostFocus)
        {
            _edit = _kbPrev;
            _kb = null;
            RefreshEditText();
        }
        else if (st == TouchScreenKeyboard.Status.Done)
        {
            string done = _kb.text;
            if (done != null) _edit = done;
            _kb = null;
            _edit = Trim(_edit);
            RefreshEditText();
        }
    }

    // ------------------------------------------------------------ 行为

    private void OnPreset(string preset)
    {
        _edit = (preset == "随机") ? ("同学" + Random.Range(1000, 10000)) : preset;
        _kbPrev = _edit;
        RefreshEditText();
    }

    private void Save()
    {
        string n = Trim(_edit);
        if (string.IsNullOrEmpty(n))
        {
            Hint("名字不能为空，可以点「随机」", 2.2f);
            return;
        }

        _edit = n;
        PortNickname.Value = n;      // 写 PlayerPrefs + nickname.txt

        bool live = TrySyncInRoom(n);
        Close();
        ShowToast(live ? "已保存：" + n + " · 队友已同步" : "已保存：" + n + " · 进房间后生效");
    }

    /// <summary>局内改名：直接把新名字广播给同房间的人（反射，避免编译期依赖补丁）。</summary>
    private static bool TrySyncInRoom(string name)
    {
        try
        {
            // NameLabelComponent 挂在玩家 Unit 上（不是 MonoBehaviour），只能从本地玩家取
            var um = MonoSingletonT<UnitManager>.Instance;
            Unit player = um != null ? um.localPlayer : null;
            if (player == null) return false;

            NameLabelComponent label = player.GetComponent<NameLabelComponent>();
            if (label == null) return false;

            if (_applyNameMethod == null)
            {
                _applyNameMethod = typeof(NameLabelComponent).GetMethod("PortApplyName");
                if (_applyNameMethod == null) return false;   // 名称补丁没打，只保存不广播
            }

            object r = _applyNameMethod.Invoke(label, new object[] { name });
            return r is bool && (bool)r;
        }
        catch (System.Exception e)
        {
        }
        return false;
    }

    private static System.Reflection.MethodInfo _applyNameMethod;

    private void RefreshTexts()
    {
        if (_current != null) _current.text = "当前：" + PortNickname.Value;
        RefreshEditText();
        if (_hint != null) { _hint.text = _hintDefault; _hint.color = new Color(1f, 1f, 1f, 0.44f); }
        _hintUntil = 0f;
    }

    private void RefreshEditText()
    {
        if (_editText == null) return;
        string s = _edit ?? string.Empty;
        bool empty = string.IsNullOrEmpty(s);
        _editText.text = empty ? "点这里输入" : s;
        _editText.color = empty ? new Color(1f, 1f, 1f, 0.30f) : Color.white;
    }

    private void Hint(string msg, float seconds)
    {
        if (_hint == null) return;
        _hint.text = msg;
        _hint.color = new Color(1f, 0.62f, 0.36f, 0.95f);
        _hintUntil = Time.unscaledTime + seconds;
    }

    private void TickHint()
    {
        if (_hintUntil > 0f && Time.unscaledTime > _hintUntil)
        {
            _hintUntil = 0f;
            if (_hint != null) { _hint.text = _hintDefault; _hint.color = new Color(1f, 1f, 1f, 0.44f); }
        }
    }

    private void ShowToast(string msg)
    {
        if (_toast == null) return;
        _toast.text = msg;
        if (_toastShadow != null) _toastShadow.text = msg;
        _toastRect.gameObject.SetActive(true);

        StopCo();
        _co = StartCoroutine(ToastRoutine());
    }

    private IEnumerator ToastRoutine()
    {
        yield return new WaitForSecondsRealtime(2.4f);
        if (_toastRect != null) _toastRect.gameObject.SetActive(false);
        _co = null;
        SetCanvasActive(false);
    }

    private IEnumerator FadeIn()
    {
        float t = 0f;
        while (t < 0.14f)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / 0.14f);
            if (_mask != null) _mask.color = new Color(0f, 0f, 0f, Mathf.Lerp(0f, 0.76f, k));
            if (_cardBg != null) _cardBg.transform.localScale = Vector3.one * Mathf.Lerp(0.92f, 1f, k);
            yield return null;
        }
        if (_mask != null) _mask.color = new Color(0f, 0f, 0f, 0.76f);
        if (_cardBg != null) _cardBg.transform.localScale = Vector3.one;
        _co = null;
    }

    private void StopCo()
    {
        if (_co != null) { StopCoroutine(_co); _co = null; }
    }

    private static string Trim(string s)
    {
        s = (s ?? string.Empty).Replace("\r", string.Empty).Replace("\n", string.Empty).Trim();
        if (s.Length > MaxLen) s = s.Substring(0, MaxLen);
        return s;
    }
}
