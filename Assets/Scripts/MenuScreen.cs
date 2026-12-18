using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Title screen. The menu is a scene, not a list: each game is a live diorama you tap.
public class MenuScreen : MonoBehaviour
{
    struct Hot { public Rect r; public string id; public Transform t; }

    Fx fx;
    Camera cam;
    readonly List<Hot> hots = new List<Hot>();
    readonly List<(Transform t, float speed)> drifters = new List<(Transform, float)>();
    bool leaving;

    static readonly Color Ink = new Color(0.17f, 0.1f, 0.07f);

    void Start()
    {
        fx = GetComponent<Fx>();
        cam = GameHost.I.cam;
        Landscape();
    }

    // ---------- helpers ----------

    SpriteRenderer Quad(string n, Transform parent, Sprite s, Color c, int order, Vector3 pos, Vector2 size)
    {
        var sr = Gfx.SR(n, parent, s, c, order, pos);
        var b = s.bounds.size;
        sr.transform.localScale = new Vector3(size.x / b.x, size.y / b.y, 1);
        return sr;
    }

    Text WText(string s, Vector3 pos, float height, Color fill, Color edge, int order, Transform parent = null, float rot = 0)
    {
        var c = Ui.WorldCanvas(parent ? parent : transform, order);
        c.transform.localPosition = pos;
        c.transform.localRotation = Quaternion.Euler(0, 0, rot);
        return Ui.Title(c.transform, s, Mathf.RoundToInt(height * 100), new Vector2(0.5f, 0.5f), Vector2.zero, fill, edge);
    }

    Text WSmall(string s, Vector3 pos, float height, Color c, int order, Transform parent = null, float rot = 0)
    {
        var cv = Ui.WorldCanvas(parent ? parent : transform, order);
        cv.transform.localPosition = pos;
        cv.transform.localRotation = Quaternion.Euler(0, 0, rot);
        var t = Ui.Label(cv.transform, s, Mathf.RoundToInt(height * 100), new Vector2(0.5f, 0.5f), Vector2.zero, c);
        t.GetComponent<Shadow>().enabled = false;
        return t;
    }

    static string BestLine(string id)
    {
        if (id == "sort") return "LEVEL " + Mathf.Max(1, PlayerPrefs.GetInt("sort_level", 1));
        int b = GameHost.Best(id);
        return b > 0 ? "BEST " + b : "";
    }

    void Hotspot(string id, Rect r, Transform t) => hots.Add(new Hot { r = r, id = id, t = t });

    Transform Group(string n)
    {
        var g = new GameObject(n).transform;
        g.SetParent(transform, false);
        return g;
    }

    void Sky(Color top, Color bottom)
    {
        cam.backgroundColor = bottom;
        Quad("sky", transform, Gfx.Grad(top, bottom), Color.white, -1000, new Vector3(0, 0, 0), new Vector2(40, 19.4f));
    }

    // ---------- B: one continuous landscape ----------

    void Landscape()
    {
        // Kenney meadow (sky, clouds and trees are painted into it); flat sky colour above, grass colour below
        cam.backgroundColor = new Color32(207, 239, 252, 255);
        float side = 2 * cam.orthographicSize * cam.aspect + 0.4f;
        Gfx.SR("meadow", transform, Art.Pivot("backgroundColorGrass", new Vector2(0.5f, 0)), Color.white, -900, new Vector3(0, -7.4f, 0))
            .transform.localScale = Vector3.one * side / 10.24f;
        Quad("grass", transform, Gfx.White(), new Color32(35, 191, 118, 255), -901, new Vector3(0, -9.0f, 0), new Vector2(40, 3.4f));
        for (int i = 0; i < 4; i++)
        {
            var cl = Art.Put("cloud", transform, Art.S("cloud" + new[] { 1, 2, 3, 5 }[i]), -980 + i,
                new Vector3(-6 + i * 4.2f, 2.2f + (i % 2) * 2.6f, 0), 1.3f + 0.3f * (i % 2));
            drifters.Add((cl.transform, 0.15f + 0.05f * i));
        }
        Art.Put("tree", transform, Art.Pivot("treeLong", new Vector2(0.5f, 0)), -880, new Vector3(-4.6f, -3.3f, 0), 2.6f);
        Art.Put("tree", transform, Art.Pivot("tree", new Vector2(0.5f, 0)), -879, new Vector3(-3.7f, -3.5f, 0), 1.8f);
        Art.Put("bush", transform, Art.Pivot("bush1", new Vector2(0.5f, 0)), -878, new Vector3(4.4f, -3.6f, 0), 0.8f);

        // SKY HOP: ledges floating in the sky on the left
        var hop = Group("hop");
        HopProp.Make(hop, new Vector3(-2.4f, 0.4f, 0), 1.15f, 100);
        WText("SKY HOP", new Vector3(-1.6f, 6.55f, 0), 0.95f, Color.white, Ink, 300, hop, 4);
        WSmall(BestLine("hop"), new Vector3(-1.6f, 5.85f, 0), 0.42f, Ink, 300, hop, 4);
        Hotspot("hop", new Rect(-5.4f, 0.0f, 5.2f, 6.8f), hop);

        // TOWER DROP: on the near ridge, right side
        var tower = Group("tower");
        Quad("towerShadow", tower, Gfx.Glow(), new Color(0, 0, 0, 0.35f), 90, new Vector3(2.4f, -3.0f, 0), new Vector2(3.6f, 0.7f));
        TowerProp.Make(tower, new Vector3(2.4f, -3.0f, 0), 0.95f, 100, 7);
        WText("TOWER DROP", new Vector3(2.3f, 1.4f, 0), 0.95f, Color.white, Ink, 300, tower, -3);
        WSmall(BestLine("tower"), new Vector3(2.3f, 0.6f, 0), 0.42f, Ink, 300, tower, -3);
        Hotspot("tower", new Rect(0.2f, -3.2f, 5.2f, 5.2f), tower);

        // BALL SORT: a picnic table in the foreground
        var sort = Group("sort");
        Gfx.Box("tableTop", sort, Art.Sliced("elementWood022", 22), Color.white, 150, new Vector3(0, -7.4f, 0), new Vector2(11.4f, 3.6f));
        Gfx.Box("tableEdge", sort, Art.Sliced("elementWood015", 16), new Color(0.82f, 0.78f, 0.74f), 151, new Vector3(0, -9.25f, 0), new Vector2(11.4f, 0.8f));
        Quad("tableShade", sort, Gfx.FadeDown(), new Color(0, 0, 0, 0.25f), 152, new Vector3(0, -6.0f, 0), new Vector2(14, 1.0f));
        Quad("rackShadow", sort, Gfx.Glow(), new Color(0, 0, 0, 0.35f), 160, new Vector3(0, -7.85f, 0), new Vector2(5.4f, 0.8f));
        SortProp.Make(sort, new Vector3(0, -7.75f, 0), 1.3f, 200);
        WText("BALL SORT", new Vector3(-3.0f, -8.6f, 0), 0.8f, Gfx.Hex("FFE7B8"), Ink, 300, sort, 0);
        WSmall(BestLine("sort"), new Vector3(3.2f, -8.6f, 0), 0.42f, Gfx.Hex("FFE7B8"), 300, sort);
        Hotspot("sort", new Rect(-5.4f, -9.6f, 10.8f, 4.6f), sort);

        WText("POCKET ARCADE", new Vector3(0, 7.9f, 0), 1.25f, Gfx.Hex("FFD84D"), Ink, 400);
    }

    // ---------- loop ----------

    void Update()
    {
        float halfW = cam.orthographicSize * cam.aspect + 3;
        foreach (var (t, s) in drifters)
        {
            var p = t.localPosition + Vector3.right * s * Time.deltaTime;
            if (p.x > halfW) p.x = -halfW;
            t.localPosition = p;
        }

        if (leaving || !Input.GetMouseButtonDown(0)) return;
        Vector2 w = cam.ScreenToWorldPoint(Input.mousePosition);
        foreach (var h in hots)
        {
            if (!h.r.Contains(w)) continue;
            leaving = true;
            var t = h.t;
            var s0 = t.localScale;
            fx.Tween(0.16f, k => { if (t) t.localScale = s0 * (1 + Mathf.Sin(k * Mathf.PI) * 0.05f); },
                () => GameHost.I.Launch(h.id));
            return;
        }
    }
}
