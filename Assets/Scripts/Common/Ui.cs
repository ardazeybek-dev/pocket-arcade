using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class Ui
{
    static Font font;
    static bool custom;
    public static Font Font
    {
        get
        {
            if (font != null) return font;
            font = Resources.Load<Font>("Fonts/LilitaOne");
            custom = font != null;
            if (!custom)
            {
                Debug.LogWarning("Game font missing, falling back to the built-in font");
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }
            return font;
        }
    }

    /// Canvas living in the world (100 UI px = 1 world unit), sorted together with sprites.
    public static Canvas WorldCanvas(Transform parent, int order)
    {
        var go = new GameObject("WorldCanvas", typeof(RectTransform));
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.WorldSpace;
        canvas.sortingOrder = order;
        var rt = (RectTransform)go.transform;
        rt.sizeDelta = new Vector2(100, 100);
        rt.localScale = Vector3.one * 0.01f;
        return canvas;
    }

    /// Chunky game-style text: thick dark outline plus a hard drop shadow.
    public static Text Title(Transform parent, string s, int size, Vector2 anchor, Vector2 pos, Color fill, Color edge,
        TextAnchor align = TextAnchor.MiddleCenter, float width = 1000)
    {
        var t = Label(parent, s, size, anchor, pos, fill, align, width);
        var sh = t.GetComponent<Shadow>();
        sh.effectColor = edge;
        sh.effectDistance = new Vector2(0, -size / 9f);
        var o = t.gameObject.AddComponent<Outline>();
        o.effectColor = edge;
        o.effectDistance = new Vector2(size / 22f, size / 22f);
        return t;
    }

    public static Canvas MakeCanvas(Transform parent, int order = 10)
    {
        var go = new GameObject("Canvas");
        go.transform.SetParent(parent, false);
        var canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    public static RectTransform Rect(GameObject go, Transform parent, Vector2 anchor, Vector2 pos, Vector2 size)
    {
        go.transform.SetParent(parent, false);
        var rt = go.GetComponent<RectTransform>() ?? go.AddComponent<RectTransform>();
        rt.anchorMin = rt.anchorMax = anchor;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;
        return rt;
    }

    public static Text Label(Transform parent, string s, int size, Vector2 anchor, Vector2 pos, Color c,
        TextAnchor align = TextAnchor.MiddleCenter, float width = 1000, bool bold = true)
    {
        var go = new GameObject("Text", typeof(RectTransform));
        Rect(go, parent, anchor, pos, new Vector2(width, size * 1.5f));
        var t = go.AddComponent<Text>();
        t.font = Font;
        t.fontSize = size;
        // the game font has a single heavy weight: never let Unity fake a bold on top of it
        t.fontStyle = bold && !custom ? FontStyle.Bold : FontStyle.Normal;
        t.alignment = align;
        t.color = c;
        t.text = s;
        t.raycastTarget = false;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        var sh = go.AddComponent<Shadow>();
        sh.effectColor = new Color(0, 0, 0, 0.28f);
        sh.effectDistance = new Vector2(0, -Mathf.Max(2, size / 16f));
        return t;
    }

    public static Image Panel(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, Color c, int radius = 36)
    {
        var go = new GameObject("Panel", typeof(RectTransform));
        Rect(go, parent, anchor, pos, size);
        var img = go.AddComponent<Image>();
        img.sprite = Gfx.Rounded(radius);
        img.type = Image.Type.Sliced;
        img.color = c;
        return img;
    }

    public static Image DropShadow(Transform parent, Vector2 anchor, Vector2 pos, Vector2 size, float alpha = 0.25f)
    {
        var go = new GameObject("Shadow", typeof(RectTransform));
        Rect(go, parent, anchor, pos + new Vector2(0, -14), size + new Vector2(40, 40));
        var img = go.AddComponent<Image>();
        img.sprite = Gfx.SoftRounded(36, 24);
        img.type = Image.Type.Sliced;
        img.color = new Color(0, 0, 0, alpha);
        img.raycastTarget = false;
        return img;
    }

    public static readonly Color WoodLight = new Color(0.79f, 0.55f, 0.32f);
    public static readonly Color WoodDark = new Color(0.36f, 0.21f, 0.12f);
    public static readonly Color Cream = new Color(1f, 0.93f, 0.78f);
    public static readonly Color Ink = new Color(0.17f, 0.1f, 0.07f);

    /// Picks the closest of the UI Pack button colours for a requested tint.
    static string BtnColour(Color c)
    {
        if (c.g > c.r && c.g > c.b) return "Green";
        if (c.b > c.r && c.b > c.g) return "Blue";
        if (c.r > 0.6f && c.g > 0.5f) return "Yellow";
        if (c.r > c.g + 0.2f) return "Red";
        return "Grey";
    }

    /// Glossy UI Pack button (it already has its own darker lip at the bottom), outlined label.
    public static Button Btn(Transform parent, string s, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg,
        System.Action onClick, int fontSize = 52)
    {
        var holder = new GameObject("Btn " + s, typeof(RectTransform));
        Rect(holder, parent, anchor, pos, size);
        string col = BtnColour(bg);
        var go = new GameObject("Face", typeof(RectTransform));
        Rect(go, holder.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var img = go.AddComponent<Image>();
        img.sprite = Art.Sliced("btn_" + col, 40, 44, 40, 40);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 1.4f;
        img.color = Color.white;
        var b = go.AddComponent<Button>();
        var colors = b.colors;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        b.colors = colors;
        b.onClick.AddListener(() => onClick());
        Color edge = col == "Yellow" ? Gfx.Hex("8A5A12") : col == "Green" ? Gfx.Hex("1E6B33") : col == "Blue" ? Gfx.Hex("1B4F8A")
            : col == "Red" ? Gfx.Hex("8A1F1F") : Gfx.Hex("4A4A4A");
        var t = Title(img.transform, s, fontSize, new Vector2(0.5f, 0.5f), new Vector2(0, 6), col == "Yellow" ? Color.white : fg, edge);
        t.GetComponent<Shadow>().effectDistance = new Vector2(0, -fontSize / 14f);
        return b;
    }

    /// Wooden board (Kenney physics wood panel) for end-of-round screens. Returns the holder to add text and buttons to.
    public static RectTransform Board(Transform parent, Vector2 pos, Vector2 size)
    {
        var holder = new GameObject("Board", typeof(RectTransform));
        var rt = Rect(holder, parent, new Vector2(0.5f, 0.5f), pos, size);
        DropShadow(holder.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size, 0.4f);
        var frame = new GameObject("Wood", typeof(RectTransform));
        Rect(frame, holder.transform, new Vector2(0.5f, 0.5f), Vector2.zero, size);
        var img = frame.AddComponent<Image>();
        img.sprite = Art.Sliced("elementWood022", 22);
        img.type = Image.Type.Sliced;
        img.pixelsPerUnitMultiplier = 0.4f;
        img.raycastTarget = false;
        return rt;
    }

    public static bool PointerOverUi()
    {
        var es = EventSystem.current;
        if (es == null) return false;
        if (es.IsPointerOverGameObject()) return true;
        for (int i = 0; i < Input.touchCount; i++)
            if (es.IsPointerOverGameObject(Input.GetTouch(i).fingerId)) return true;
        return false;
    }

    /// A tap/click on the play field (ignores taps that land on buttons).
    public static bool Tapped()
    {
        bool down = Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space);
        return down && !PointerOverUi();
    }
}
