using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public static class Ui
{
    static Font font;
    public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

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
        t.fontStyle = bold ? FontStyle.Bold : FontStyle.Normal;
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

    public static Button Btn(Transform parent, string s, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg,
        System.Action onClick, int fontSize = 52)
    {
        DropShadow(parent, anchor, pos, size, 0.22f);
        var img = Panel(parent, anchor, pos, size, bg, (int)Mathf.Min(36, size.y / 2 - 4));
        img.name = "Btn " + s;
        var b = img.gameObject.AddComponent<Button>();
        var colors = b.colors;
        colors.pressedColor = new Color(0.85f, 0.85f, 0.85f);
        b.colors = colors;
        b.onClick.AddListener(() => onClick());
        var t = Label(img.transform, s, fontSize, new Vector2(0.5f, 0.5f), Vector2.zero, fg);
        t.GetComponent<Shadow>().enabled = false;
        return b;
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
