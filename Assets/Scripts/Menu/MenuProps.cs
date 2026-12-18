using System.Collections.Generic;
using UnityEngine;

/// Small self-animating dioramas of each game, used by the menu scenes.
/// Every prop is built around its local origin (bottom centre) at roughly 1 unit = 1 "game unit".
public abstract class MenuProp : MonoBehaviour
{
    protected int order;
    protected SpriteRenderer Spr(string n, Sprite s, Color c, int o, Vector3 p, Vector2 scaleOrSize, bool sliced = false)
    {
        var sr = sliced ? Gfx.Box(n, transform, s, c, order + o, p, scaleOrSize) : Gfx.SR(n, transform, s, c, order + o, p);
        if (!sliced) sr.transform.localScale = new Vector3(scaleOrSize.x, scaleOrSize.y, 1);
        return sr;
    }
}

/// A stack of bevelled blocks; a new block slides in and lands, the stack sinks to keep its height.
public class TowerProp : MenuProp
{
    const float H = 0.42f, W = 2.2f;
    readonly List<Transform> blocks = new List<Transform>();
    Transform slider;
    float hue, t, landAt = 1.4f;
    int count;
    public int visible = 6;

    public static TowerProp Make(Transform parent, Vector3 pos, float scale, int order, int visible = 6)
    {
        var go = new GameObject("TowerProp");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * scale;
        var p = go.AddComponent<TowerProp>();
        p.order = order;
        p.visible = visible;
        p.hue = 0.02f;
        // wooden plinth the tower stands on
        Gfx.Box("plinth", go.transform, Art.Sliced("elementWood015", 16), new Color(0.75f, 0.7f, 0.66f), order, new Vector3(0, -0.22f, 0), new Vector2(W + 0.7f, 0.44f));
        for (int i = 0; i < visible; i++) p.AddBlock(0, i * H + H / 2);
        p.slider = p.Block(-2.6f, visible * H + H / 2, p.count);
        p.Sort();
        return p;
    }

    // painted wooden planks, same look as the crates in the game
    Color Col(int i) => (i % 2 == 0) ? Color.white : new Color(0.86f, 0.8f, 0.76f);

    Transform Block(float x, float y, int i)
    {
        var root = new GameObject("b").transform;
        root.SetParent(transform, false);
        root.localPosition = new Vector3(x, y, 0);
        Gfx.Box("face", root, Art.Sliced("elementWood015", 16), Col(i), order + 2, Vector3.zero, new Vector2(W, H));
        return root;
    }

    // higher blocks draw over lower ones, so a block's top strip hides under the block above
    void Sort()
    {
        for (int i = 0; i < blocks.Count; i++)
            foreach (var sr in blocks[i].GetComponentsInChildren<SpriteRenderer>())
                sr.sortingOrder = order + 2 * i + (sr.name == "face" ? 2 : 1);
        foreach (var sr in slider.GetComponentsInChildren<SpriteRenderer>())
            sr.sortingOrder = order + 2 * blocks.Count + (sr.name == "face" ? 2 : 1);
    }

    void AddBlock(float x, float y)
    {
        blocks.Add(Block(x, y, count));
        count++;
    }

    void Update()
    {
        t += Time.deltaTime;
        float k = Mathf.Clamp01(t / landAt);
        float x = Mathf.Lerp(-2.6f, 0f, Fx.EaseOutCubic(k));
        float y = visible * H + H / 2 + (1 - k) * 0.25f;
        slider.localPosition = new Vector3(x, y, 0);
        if (t >= landAt + 0.35f)
        {
            t = 0;
            blocks.Add(slider);
            count++;
            var bottom = blocks[0];
            blocks.RemoveAt(0);
            Destroy(bottom.gameObject);
            slider = Block(-2.6f, visible * H + H / 2, count);
            Sort();
        }
        // the stack sinks smoothly by one block after each landing
        float s = 1 - Mathf.Exp(-8f * Time.deltaTime);
        for (int i = 0; i < blocks.Count; i++)
        {
            var b = blocks[i];
            var lp = b.localPosition;
            b.localPosition = new Vector3(lp.x, Mathf.Lerp(lp.y, i * H + H / 2, s), 0);
        }
    }
}

/// The Sky Hop hero bouncing between three ledges.
public class HopProp : MenuProp
{
    Transform hero;
    Vector3[] ledges;
    int from, to = 1;
    float t;
    const float Hop = 0.75f;

    public static HopProp Make(Transform parent, Vector3 pos, float scale, int order)
    {
        var go = new GameObject("HopProp");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * scale;
        var p = go.AddComponent<HopProp>();
        p.order = order;
        p.ledges = new[] { new Vector3(-1.3f, 0.3f, 0), new Vector3(0.9f, 1.5f, 0), new Vector3(-0.6f, 2.8f, 0) };
        foreach (var l in p.ledges) Ledge(p, l);
        p.hero = Hero(p.transform, order + 6, 0.9f).transform;
        return p;
    }

    static void Ledge(HopProp p, Vector3 at)
    {
        // Jumper Pack grass ledge, its top edge level with the ledge point
        var sr = Gfx.SR("ledge", p.transform, Art.Pivot("ground_grass_small", new Vector2(0.5f, 1f)), Color.white, p.order + 2, at + new Vector3(0, 0.02f, 0));
        sr.transform.localScale = Vector3.one * 1.3f / 2.01f;
    }

    /// The Kenney bunny, feet at the root; returns the root.
    public static GameObject Hero(Transform parent, int order, float size)
    {
        var root = new GameObject("Hero");
        root.transform.SetParent(parent, false);
        var sr = Gfx.SR("bunny", root.transform, Art.Pivot("bunny1_jump", new Vector2(0.5f, 0)), Color.white, order, Vector3.zero);
        sr.transform.localScale = Vector3.one * size * 1.6f / 2.01f;
        return root;
    }

    void Update()
    {
        t += Time.deltaTime / Hop;
        if (t >= 1) { t = 0; from = to; to = (to + 1) % ledges.Length; }
        Vector3 a = ledges[from], b = ledges[to];
        float arc = Mathf.Max(0.6f, b.y - a.y + 0.5f);
        var p = Vector3.Lerp(a, b, t) + Vector3.up * (4 * arc * t * (1 - t));
        hero.localPosition = p;
        var sr = hero.GetComponentInChildren<SpriteRenderer>();
        sr.sprite = Art.Pivot(t < 0.1f ? "bunny1_ready" : t < 0.5f ? "bunny1_jump" : "bunny1_stand", new Vector2(0.5f, 0));
        sr.flipX = b.x < a.x;
        float squash = t < 0.1f ? 1 - (0.1f - t) * 1.2f : 1;
        hero.localScale = new Vector3(2 - squash, squash, 1);
    }
}

/// Glass tubes on a rack; balls hop from tube to tube.
public class SortProp : MenuProp
{
    static readonly string[] Cols = { "F2C14E", "E5484D", "2E86DE", "3DBE6E" };
    const int Tubes = 4, Cap = 4;
    const float Gap = 0.95f, BallD = 0.5f;
    readonly List<SpriteRenderer>[] stacks = new List<SpriteRenderer>[Tubes];
    SpriteRenderer flying;
    Vector3 fa, fb;
    int target;
    float t = -0.4f;

    public static SortProp Make(Transform parent, Vector3 pos, float scale, int order)
    {
        var go = new GameObject("SortProp");
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = Vector3.one * scale;
        var p = go.AddComponent<SortProp>();
        p.order = order;
        int[][] fill = { new[] { 0, 1, 0 }, new[] { 1, 2, 1 }, new[] { 2, 0, 2, 1 }, new int[0] };
        for (int i = 0; i < Tubes; i++)
        {
            p.stacks[i] = new List<SpriteRenderer>();
            var x = p.TubeX(i);
            p.Spr("pane", Art.Sliced("elementGlass026", 16), new Color(1, 1, 1, 0.9f), 1, new Vector3(x, 1.15f, 0), new Vector2(0.66f, 2.3f), true);
            p.Spr("frame", Art.Sliced("elementGlass042", 16), Color.white, 5, new Vector3(x, 1.15f, 0), new Vector2(0.66f, 2.3f), true);
            foreach (int c in fill[i]) p.Push(i, c);
        }
        return p;
    }

    float TubeX(int i) => (i - (Tubes - 1) / 2f) * Gap;
    Vector3 Slot(int tube, int k) => new Vector3(TubeX(tube), 0.32f + k * BallD * 1.02f, 0);

    void Push(int tube, int colour)
    {
        var b = Spr("ball", Art.S(Art.Aliens[colour]), Color.white, 3, Slot(tube, stacks[tube].Count), Vector2.one * BallD * 0.96f / 0.7f);
        stacks[tube].Add(b);
    }

    void Update()
    {
        t += Time.deltaTime;
        if (flying == null)
        {
            if (t < 0.5f) return;
            int src = Random.Range(0, Tubes);
            if (stacks[src].Count == 0) return;
            int dst = Random.Range(0, Tubes);
            if (dst == src || stacks[dst].Count >= Cap) return;
            flying = stacks[src][stacks[src].Count - 1];
            stacks[src].RemoveAt(stacks[src].Count - 1);
            fa = flying.transform.localPosition;
            fb = Slot(dst, stacks[dst].Count);
            target = dst;
            t = 0;
            flying.sortingOrder = order + 8;
            return;
        }
        // lift, glide over, drop
        const float up = 0.3f, across = 0.35f, down = 0.25f;
        float lift = 2.75f;
        Vector3 p;
        if (t < up) p = Vector3.Lerp(fa, new Vector3(fa.x, lift, 0), Fx.EaseOutCubic(t / up));
        else if (t < up + across) p = Vector3.Lerp(new Vector3(fa.x, lift, 0), new Vector3(fb.x, lift, 0), Fx.EaseInOut((t - up) / across));
        else if (t < up + across + down) p = Vector3.Lerp(new Vector3(fb.x, lift, 0), fb, ((t - up - across) / down) * ((t - up - across) / down));
        else
        {
            p = fb;
            flying.sortingOrder = order + 3;
            stacks[target].Add(flying);
            flying = null;
            t = 0;
        }
        if (flying) flying.transform.localPosition = p;
    }
}
