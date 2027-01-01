using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 运行时程序化 UGUI 控件工厂：圆角九宫格 Sprite、卡片、按钮、文本、输入框、滚动列表。
/// 不依赖任何预制体或图集，保证在安卓 IL2CPP 下与游戏本体画面风格一致。
/// </summary>
public static class PortUiKit
{
    private static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();

    /// <summary>以父物体左上角为原点放置矩形。</summary>
    public static RectTransform Place(RectTransform rt, float x, float y, float w, float h)
    {
        rt.anchorMin = new Vector2(0f, 1f);
        rt.anchorMax = new Vector2(0f, 1f);
        rt.pivot = new Vector2(0f, 1f);
        rt.anchoredPosition = new Vector2(x, -y);
        rt.sizeDelta = new Vector2(w, h);
        return rt;
    }

    public static GameObject Node(Transform parent, string name, float x, float y, float w, float h)
    {
        var go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        Place(go.GetComponent<RectTransform>(), x, y, w, h);
        return go;
    }

    /// <summary>生成带描边的圆角九宫格 Sprite（缓存复用）。</summary>
    public static Sprite RoundedSprite(string key, Color fill, Color border, int size = 64, int radius = 12, int borderPx = 3)
    {
        Sprite cached;
        if (Sprites.TryGetValue(key, out cached) && cached != null) return cached;

        var tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Bilinear;
        tex.wrapMode = TextureWrapMode.Clamp;
        var pixels = new Color[size * size];
        float r = Mathf.Min(radius, size * 0.45f);
        float inner = Mathf.Max(0f, r - borderPx);
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = Mathf.Max(r - x, 0f, x - (size - 1 - r));
                float dy = Mathf.Max(r - y, 0f, y - (size - 1 - r));
                float dist = Mathf.Sqrt(dx * dx + dy * dy);
                Color c;
                if (dist > r + 0.5f) c = new Color(0f, 0f, 0f, 0f);
                else if (dist > inner && borderPx > 0) c = border;
                else c = fill;
                pixels[y * size + x] = c;
            }
        }
        tex.SetPixels(pixels);
        tex.Apply(false, false);
        int pad = Mathf.RoundToInt(r + 2);
        var sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f, 0,
            SpriteMeshType.FullRect, new Vector4(pad, pad, pad, pad));
        Sprites[key] = sprite;
        return sprite;
    }

    public static Image MakeImage(Transform parent, string name, float x, float y, float w, float h, Sprite sprite, Color color)
    {
        var go = Node(parent, name, x, y, w, h);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.type = sprite != null && sprite.border.magnitude > 0.01f ? Image.Type.Sliced : Image.Type.Simple;
        img.color = color;
        img.raycastTarget = false;
        return img;
    }

    public static Text MakeText(Transform parent, string name, float x, float y, float w, float h,
        string content, int fontSize = 18, Color? color = null, TextAnchor align = TextAnchor.MiddleLeft,
        bool bold = false, bool wrap = false)
    {
        var go = Node(parent, name, x, y, w, h);
        var txt = go.AddComponent<Text>();
        txt.font = TouchHud.UiFont;
        txt.fontSize = fontSize;
        txt.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
        txt.text = content ?? "";
        txt.color = color ?? Palette.Text;
        txt.alignment = align;
        txt.horizontalOverflow = wrap ? HorizontalWrapMode.Wrap : HorizontalWrapMode.Overflow;
        txt.verticalOverflow = VerticalWrapMode.Truncate;
        txt.raycastTarget = false;
        return txt;
    }

    public static Button MakeButton(Transform parent, string name, float x, float y, float w, float h,
        string label, UnityEngine.Events.UnityAction onClick, bool active = false, bool danger = false, int fontSize = 18)
    {
        Sprite sp = danger ? Palette.BtnDanger : (active ? Palette.BtnActive : Palette.BtnNormal);
        var img = MakeImage(parent, name, x, y, w, h, sp, Color.white);
        img.raycastTarget = true;
        var btn = img.GetComponent<Button>();
        if (btn == null) btn = img.gameObject.AddComponent<Button>();
        btn.targetGraphic = img;
        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.06f, 1.04f, 0.98f, 1f);
        colors.pressedColor = new Color(0.88f, 0.84f, 0.76f, 1f);
        colors.selectedColor = Color.white;
        btn.colors = colors;
        btn.onClick.AddListener(() => { if (onClick != null) onClick(); });
        MakeText(img.transform, "Label", 4f, 2f, w - 8f, h - 4f, label, fontSize,
            active ? Palette.AccentText : (danger ? Palette.DangerText : Palette.Text),
            TextAnchor.MiddleCenter, active || danger);
        return btn;
    }

    public static InputField MakeInput(Transform parent, string name, float x, float y, float w, float h, string initial)
    {
        var go = Node(parent, name, x, y, w, h);
        var img = go.AddComponent<Image>();
        img.sprite = Palette.InputBg;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        var field = go.AddComponent<InputField>();
        field.targetGraphic = img;
        var text = MakeText(go.transform, "Text", 10f, 2f, w - 20f, h - 4f, initial, 17, Palette.Text, TextAnchor.MiddleLeft);
        text.verticalOverflow = VerticalWrapMode.Overflow;
        field.textComponent = text;
        field.text = initial ?? "";
        field.characterLimit = 512;
        return field;
    }

    public static Slider MakeSlider(Transform parent, string name, float x, float y, float w, float h, float min, float max, float value)
    {
        var go = Node(parent, name, x, y, w, h);
        var img = go.AddComponent<Image>();
        img.sprite = Palette.InputBg;
        img.type = Image.Type.Sliced;
        img.color = Color.white;
        var slider = go.AddComponent<Slider>();
        slider.minValue = min;
        slider.maxValue = max;
        slider.value = value;
        var fill = Node(go.transform, "FillArea", 0f, h * 0.35f, w, h * 0.3f);
        var fillImg = fill.AddComponent<Image>();
        fillImg.sprite = Palette.BtnActive;
        fillImg.type = Image.Type.Sliced;
        fillImg.color = Color.white;
        slider.fillRect = fill.GetComponent<RectTransform>();
        var handle = Node(go.transform, "Handle", -10f, 0f, 20f, h);
        var handleImg = handle.AddComponent<Image>();
        handleImg.sprite = Palette.BtnDanger;
        handleImg.type = Image.Type.Sliced;
        handleImg.color = Color.white;
        slider.handleRect = handle.GetComponent<RectTransform>();
        slider.targetGraphic = handleImg;
        return slider;
    }

    /// <summary>创建一个带裁剪视口和可拖动滚动条的纵向滚动区域，返回 Content 的 Transform。</summary>
    public static Transform MakeScrollView(Transform parent, string name, float x, float y, float w, float h)
    {
        const float barW = 14f;
        var root = Node(parent, name, x, y, w, h);
        var rootImg = root.AddComponent<Image>();
        rootImg.sprite = Palette.InputBg;
        rootImg.type = Image.Type.Sliced;
        rootImg.color = new Color(0.98f, 0.96f, 0.92f, 1f);
        rootImg.raycastTarget = true;

        var viewportGo = Node(root.transform, "Viewport", 2f, 2f, w - barW - 6f, h - 4f);
        var viewportImg = viewportGo.AddComponent<Image>();
        viewportImg.color = new Color(1f, 1f, 1f, 0.001f);
        viewportImg.raycastTarget = true;
        var mask = viewportGo.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        var contentGo = Node(viewportGo.transform, "Content", 0f, 0f, w - barW - 6f, h - 4f);
        var scroll = root.AddComponent<ScrollRect>();
        scroll.viewport = viewportGo.GetComponent<RectTransform>();
        scroll.content = contentGo.GetComponent<RectTransform>();
        scroll.horizontal = false;
        scroll.vertical = true;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40f;

        // 显式滚动条：手指可直接拖动滑块，列表项多时也能滚动到末尾
        var barGo = Node(root.transform, "Scrollbar", w - barW - 3f, 3f, barW, h - 6f);
        var barImg = barGo.AddComponent<Image>();
        barImg.color = new Color(0.86f, 0.80f, 0.68f, 0.85f);
        barImg.raycastTarget = true;
        var bar = barGo.AddComponent<Scrollbar>();
        bar.direction = Scrollbar.Direction.BottomToTop;
        var handleGo = Node(barGo.transform, "Handle", 2f, 2f, barW - 4f, 36f);
        var handleImg = handleGo.AddComponent<Image>();
        handleImg.sprite = Palette.BtnActive;
        handleImg.type = Image.Type.Sliced;
        handleImg.raycastTarget = true;
        bar.handleRect = handleGo.GetComponent<RectTransform>();
        bar.targetGraphic = handleImg;
        scroll.verticalScrollbar = bar;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        return contentGo.transform;
    }

    public static void ClearChildren(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--)
            Object.Destroy(parent.GetChild(i).gameObject);
    }

    public static class Palette
    {
        public static readonly Color Cream = new Color(0.992f, 0.965f, 0.910f, 0.98f);
        public static readonly Color Paper = new Color(0.985f, 0.950f, 0.880f, 1f);
        public static readonly Color Brown = new Color(0.55f, 0.41f, 0.28f, 1f);
        public static readonly Color Header = new Color(0.46f, 0.33f, 0.22f, 1f);
        public static readonly Color Text = new Color(0.29f, 0.21f, 0.15f, 1f);
        public static readonly Color AccentText = new Color(0.76f, 0.42f, 0.12f, 1f);
        public static readonly Color DangerText = new Color(0.72f, 0.20f, 0.17f, 1f);

        public static Sprite CardBg { get { return RoundedSprite("card", Cream, Brown, 64, 14, 3); } }
        public static Sprite HeaderBg { get { return RoundedSprite("header", Header, Brown, 64, 14, 2); } }
        public static Sprite BtnNormal { get { return RoundedSprite("btn", Paper, new Color(0.62f, 0.48f, 0.34f, 1f), 64, 14, 2); } }
        public static Sprite BtnActive { get { return RoundedSprite("btn_on", new Color(0.99f, 0.88f, 0.66f, 1f), new Color(0.80f, 0.48f, 0.16f, 1f), 64, 14, 3); } }
        public static Sprite BtnDanger { get { return RoundedSprite("btn_dan", new Color(0.98f, 0.86f, 0.82f, 1f), new Color(0.76f, 0.30f, 0.24f, 1f), 64, 14, 2); } }
        public static Sprite InputBg { get { return RoundedSprite("input", new Color(1f, 0.99f, 0.96f, 1f), new Color(0.70f, 0.58f, 0.44f, 1f), 64, 12, 2); } }
        public static Sprite ItemBg { get { return RoundedSprite("item", new Color(1f, 0.98f, 0.93f, 1f), new Color(0.80f, 0.69f, 0.55f, 1f), 64, 10, 2); } }
    }
}
