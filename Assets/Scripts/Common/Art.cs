using System.Collections.Generic;
using UnityEngine;

/// Loads the hand-drawn sprites in Resources/Art (Kenney, CC0).
public static class Art
{
    static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static Sprite S(string name)
    {
        if (cache.TryGetValue(name, out var s) && s != null) return s;
        s = Resources.Load<Sprite>("Art/" + name);
        if (s == null)
        {
            Debug.LogWarning("Missing art: " + name);
            s = Gfx.White();
        }
        cache[name] = s;
        return s;
    }

    /// Same picture with 9-slice borders (in pixels: left, bottom, right, top), for stretchable frames and buttons.
    public static Sprite Sliced(string name, float l, float b, float r, float t, Vector2? pivot = null)
    {
        string key = name + "#" + l + "," + b + "," + r + "," + t;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var src = S(name);
        s = Sprite.Create(src.texture, src.rect, pivot ?? new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, new Vector4(l, b, r, t));
        s.name = key;
        cache[key] = s;
        return s;
    }

    public static Sprite Sliced(string name, float all) => Sliced(name, all, all, all, all);

    /// Sprite with a custom pivot (e.g. bottom centre for things that stand on the ground).
    public static Sprite Pivot(string name, Vector2 pivot)
    {
        string key = name + "@" + pivot.x + "," + pivot.y;
        if (cache.TryGetValue(key, out var s) && s != null) return s;
        var src = S(name);
        s = Sprite.Create(src.texture, src.rect, pivot, 100f, 0, SpriteMeshType.FullRect);
        s.name = key;
        cache[key] = s;
        return s;
    }

    /// Sprite renderer whose sprite is scaled to a world height, keeping the picture's aspect ratio.
    public static SpriteRenderer Put(string n, Transform parent, Sprite s, int order, Vector3 pos, float height, Color? tint = null)
    {
        var sr = Gfx.SR(n, parent, s, tint ?? Color.white, order, pos);
        float k = height / s.bounds.size.y;
        sr.transform.localScale = new Vector3(k, k, 1);
        return sr;
    }

    /// Ball colours for the sort game: one alien face per colour.
    public static readonly string[] Aliens = { "alienPink_round", "alienYellow_round", "alienBlue_round", "alienGreen_round", "alienBeige_round" };
    public static readonly Color[] AlienTint =
    {
        Gfx.Hex("F48FB1"), Gfx.Hex("FFD54F"), Gfx.Hex("64B5F6"), Gfx.Hex("81C784"), Gfx.Hex("D7C4A3")
    };
}
