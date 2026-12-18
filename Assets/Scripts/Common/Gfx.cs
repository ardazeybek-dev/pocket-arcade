using System.Collections.Generic;
using UnityEngine;

// Small procedural sprites for effects only (particles, glows, soft shadows).
// The game art itself comes from Resources/Art, see Art.cs.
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

    /// Plain white square, tint with SpriteRenderer.color.
    public static Sprite White() => Make("white", 4, 4, (x, y) => Color.white);

    /// Two-colour vertical gradient baked into a thin strip (stretch it with localScale).
    public static Sprite Grad(Color top, Color bottom)
    {
        string key = "grad" + ColorUtility.ToHtmlStringRGBA(top) + ColorUtility.ToHtmlStringRGBA(bottom);
        return Make(key, 2, 256, (x, y) => Color.Lerp(bottom, top, Mathf.SmoothStep(0, 1, y / 256f)));
    }

    static float Hash(float n) => Mathf.Repeat(Mathf.Sin(n * 127.1f) * 43758.5453f, 1f);

    static float Noise1(float x, int seed)
    {
        float i = Mathf.Floor(x), f = x - i;
        float a = Hash(i + seed * 31.7f), b = Hash(i + 1 + seed * 31.7f);
        return Mathf.Lerp(a, b, f * f * (3 - 2 * f));
    }

    /// Rolling hill silhouette, white with a soft lighter crest. Bottom is solid.
    public static Sprite Hills(int seed, float roughness = 1f)
    {
        int w = 512, h = 160;
        return Make("hills" + seed + "_" + roughness, w, h, (x, y) =>
        {
            float u = x / w * 4f;
            float top = 0.55f + 0.25f * Noise1(u * 1.3f, seed) + 0.12f * roughness * Noise1(u * 4.1f, seed + 7) - 0.15f;
            float ty = top * h;
            float a = Mathf.Clamp01(ty - y + 0.5f);
            float crest = Mathf.Clamp01(1 - (ty - y) / 10f) * 0.18f;
            float v = Mathf.Min(1f, 0.86f - Mathf.Clamp01((ty - y) / h) * 0.16f + crest);
            return new Color(v, v, v, a);
        });
    }

    /// Wood planks with grain, colours baked in.
    public static Sprite Wood(Color light, Color dark, int planks = 4, int w = 256, int h = 256)
    {
        string key = "wood" + ColorUtility.ToHtmlStringRGB(light) + ColorUtility.ToHtmlStringRGB(dark) + planks + w + h;
        return Make(key, w, h, (x, y) =>
        {
            float ph = (float)h / planks;
            int plank = Mathf.FloorToInt(y / ph);
            float py = (y - plank * ph) / ph;
            float g = Mathf.Sin((x * 0.045f + Noise1(x * 0.02f + plank * 9, plank) * 6f + py * 3f) * 2.2f) * 0.5f + 0.5f;
            g = Mathf.Pow(g, 3f) * 0.35f + Noise1(x * 0.3f, plank + 3) * 0.12f;
            float tone = Hash(plank * 3.3f) * 0.18f;
            Color c = Color.Lerp(light, dark, Mathf.Clamp01(g + tone));
            float seam = Mathf.Min(py, 1 - py) * ph;
            if (seam < 1.5f) c = Color.Lerp(dark * 0.6f, c, seam / 1.5f);
            c.a = 1;
            return c;
        });
    }

    /// Bevelled block face (light top edge, dark bottom edge), 9-sliced, white so it can be tinted.
    public static Sprite Bevel(int r = 8, int bevel = 6)
    {
        int s = (r + bevel) * 2 + 12;
        float c = s / 2f;
        return Make("bevel" + r + "_" + bevel, s, s, (x, y) =>
        {
            float d = RoundBoxSdf(x - c, y - c, c - 1, c - 1, r);
            float a = Mathf.Clamp01(0.5f - d);
            float inner = Mathf.Clamp01(-d / bevel);
            float shade = 0.82f + 0.18f * inner;
            if (inner < 1f) shade = y > c ? Mathf.Lerp(1.12f, 0.95f, inner) : Mathf.Lerp(0.62f, 0.95f, inner);
            float v = Mathf.Min(1f, shade * 0.9f);
            return new Color(v, v, v, a);
        }, new Vector4(r + bevel + 2, r + bevel + 2, r + bevel + 2, r + bevel + 2));
    }

    /// Fluffy cloud made of overlapping circles with a shaded underside.
    public static Sprite Cloud(int seed)
    {
        int w = 256, h = 128;
        return Make("cloud" + seed, w, h, (x, y) =>
        {
            float best = 9;
            for (int i = 0; i < 5; i++)
            {
                float cx = 40 + i * 44 + (Hash(seed + i) - 0.5f) * 14;
                float cy = 52 + Mathf.Sin(i * 1.7f + seed) * 10 + (i == 2 ? 16 : 0);
                float rr = 30 + Hash(seed * 3 + i) * 16 + (i == 2 ? 10 : 0);
                float dd = (Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - rr);
                best = Mathf.Min(best, dd);
            }
            float flat = 30 - y;               // flat bottom
            float d = Mathf.Max(best, flat);
            float a = Mathf.Clamp01(0.5f - d);
            float v = Mathf.Lerp(0.78f, 1f, Mathf.Clamp01((y - 30) / 60f));
            return new Color(v, v, v, a);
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

    /// Sprite renderer stretched to a world-unit size.
    public static SpriteRenderer Quad(string name, Transform parent, Sprite s, Color c, int order, Vector3 pos, Vector2 size)
    {
        var sr = SR(name, parent, s, c, order, pos);
        var b = s.bounds.size;
        sr.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1);
        return sr;
    }

    /// Texture for the 3D tower blocks: bevelled edges and a faint stone grain.
    public static Texture2D BlockTexture()
    {
        return Make("blocktex", 128, 128, (x, y) =>
        {
            float e = Mathf.Min(Mathf.Min(x, 128 - x), Mathf.Min(y, 128 - y));
            float bevel = Mathf.Clamp01(e / 9f);
            float v = Mathf.Lerp(0.72f, 1f, Mathf.SmoothStep(0, 1, bevel));
            if (e < 9 && (y > 128 - x) == (y > x)) v = Mathf.Lerp(1.08f, 1f, bevel);   // lit upper-left rims
            float grain = (Noise1(x * 0.09f + Noise1(y * 0.05f, 4) * 3f, 2) - 0.5f) * 0.08f + (Hash(x * 7.1f + y * 131.7f) - 0.5f) * 0.05f;
            v = Mathf.Clamp01(v + grain);
            return new Color(v, v, v, 1);
        }).texture;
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
