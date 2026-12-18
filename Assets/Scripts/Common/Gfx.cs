using System.Collections.Generic;
using UnityEngine;

// Procedural sprite factory: every visual in the project is generated at runtime,
// so the build has no imported art and stays tiny.
public static class Gfx
{
    public const float PPU = 100f;
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    static Sprite Make(string key, int w, int h, System.Func<float, float, Color> f, Vector4 border = default)
    {
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        var px = new Color[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                px[y * w + x] = f(x + 0.5f, y + 0.5f);
        tex.SetPixels(px);
        tex.Apply(false, true);
        s = Sprite.Create(tex, new Rect(0, 0, w, h), new Vector2(0.5f, 0.5f), PPU, 0, SpriteMeshType.FullRect, border);
        s.name = key;
        cache[key] = s;
        return s;
    }

    static float RoundBoxSdf(float px, float py, float hx, float hy, float r)
    {
        float qx = Mathf.Abs(px) - hx + r, qy = Mathf.Abs(py) - hy + r;
        float ox = Mathf.Max(qx, 0), oy = Mathf.Max(qy, 0);
        return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
    }

    /// White rounded square meant for 9-slice use (SpriteDrawMode.Sliced / Image.Type.Sliced).
    public static Sprite Rounded(int r)
    {
        int s = r * 2 + 10;   // leaves a stretchable centre strip between the 9-slice borders
        float c = s / 2f;
        return Make("round" + r, s, s, (x, y) =>
        {
            float d = RoundBoxSdf(x - c, y - c, c - 1, c - 1, r);
            return new Color(1, 1, 1, Mathf.Clamp01(0.5f - d));
        }, new Vector4(r + 2, r + 2, r + 2, r + 2));
    }

    /// Soft blurred rounded square (drop shadows), 9-sliced.
    public static Sprite SoftRounded(int r, int blur)
    {
        int s = (r + blur) * 2 + 10;
        float c = s / 2f;
        return Make("soft" + r + "_" + blur, s, s, (x, y) =>
        {
            float d = RoundBoxSdf(x - c, y - c, c - blur - 1, c - blur - 1, r);
            float a = 1f - Mathf.SmoothStep(-blur, blur, d);
            return new Color(1, 1, 1, a);
        }, new Vector4(r + blur + 2, r + blur + 2, r + blur + 2, r + blur + 2));
    }

    public static Sprite Circle(int d = 128)
    {
        float c = d / 2f;
        return Make("circle" + d, d, d, (x, y) =>
        {
            float dist = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
            return new Color(1, 1, 1, Mathf.Clamp01(c - 1 - dist + 0.5f));
        });
    }

    /// Radial glow, alpha falls off smoothly to the edge.
    public static Sprite Glow(int d = 128)
    {
        float c = d / 2f;
        return Make("glow" + d, d, d, (x, y) =>
        {
            float t = Mathf.Clamp01(Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c)) / c);
            float a = (1 - t) * (1 - t);
            return new Color(1, 1, 1, a);
        });
    }

    /// Vertical gradient: opaque white at the top fading to transparent at the bottom.
    public static Sprite FadeDown()
    {
        return Make("fadedown", 4, 256, (x, y) =>
        {
            float t = y / 256f;
            return new Color(1, 1, 1, Mathf.SmoothStep(0, 1, t));
        });
    }

    /// Lit glossy sphere with a baked highlight, rim shading and a soft edge.
    public static Sprite Ball(Color baseColor, int d = 128)
    {
        string key = "ball" + ColorUtility.ToHtmlStringRGB(baseColor) + d;
        float c = d / 2f;
        Vector3 light = new Vector3(-0.45f, 0.6f, 0.66f).normalized;
        return Make(key, d, d, (x, y) =>
        {
            float nx = (x - c) / (c - 1), ny = (y - c) / (c - 1);
            float r2 = nx * nx + ny * ny;
            float r = Mathf.Sqrt(r2);
            float alpha = Mathf.Clamp01((1 - r) * (c - 1) + 0.5f);
            if (alpha <= 0) return Color.clear;
            float nz = Mathf.Sqrt(Mathf.Max(0, 1 - r2));
            var n = new Vector3(nx, ny, nz);
            float diff = Mathf.Max(0, Vector3.Dot(n, light));
            Vector3 h = (light + Vector3.forward).normalized;
            float spec = Mathf.Pow(Mathf.Max(0, Vector3.Dot(n, h)), 40) * 0.9f;
            float shade = 0.45f + 0.65f * diff;
            // bounce light from below keeps the dark side colourful instead of black
            shade += Mathf.Max(0, -ny) * 0.12f * (1 - diff);
            Color col = baseColor * shade;
            col = Color.Lerp(col, Color.white, spec);
            col.a = alpha;
            return col;
        });
    }

    /// Glass tube with open top and round bottom (used by the sorting puzzle).
    public static Sprite Tube(int w = 120, int h = 460)
    {
        return Make("tube" + w + "x" + h, w, h, (x, y) =>
        {
            float hx = w / 2f - 3, r = hx;
            // tall rounded box whose top is pushed out of the texture so it reads as open
            float cy = (h + 40) / 2f;
            float d = RoundBoxSdf(x - w / 2f, y - cy, hx, cy - 3, r);
            float edge = Mathf.Clamp01(1.0f - Mathf.Abs(d + 2.5f) / 2.5f);
            float inside = Mathf.Clamp01(-d);
            float a = inside * 0.10f + edge * 0.75f;
            float u = x / w;
            float stripe = Mathf.Exp(-Mathf.Pow((u - 0.24f) / 0.05f, 2)) * 0.35f * inside;
            float lip = (y > h - 14 && inside > 0) ? 0.25f : 0f;
            return new Color(1, 1, 1, Mathf.Clamp01(a + stripe + lip));
        });
    }

    public static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex.StartsWith("#") ? hex : "#" + hex, out var c);
        return c;
    }

    public static SpriteRenderer SR(string name, Transform parent, Sprite sprite, Color color, int order, Vector3 localPos)
    {
        var go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        var sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = sprite;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    /// Sliced sprite renderer with a world-unit size.
    public static SpriteRenderer Box(string name, Transform parent, Sprite sliced, Color color, int order, Vector3 localPos, Vector2 size)
    {
        var sr = SR(name, parent, sliced, color, order, localPos);
        sr.drawMode = SpriteDrawMode.Sliced;
        sr.size = size;
        return sr;
    }
}
