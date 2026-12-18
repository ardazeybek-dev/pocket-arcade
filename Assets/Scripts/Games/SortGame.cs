using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

/// Ball Sort: tap a tube to lift its top ball, tap another tube to drop it there.
/// A ball can only land on the same colour or in an empty tube. Every level is generated
/// from a seed and checked with a solver, so it is always solvable.
public class SortGame : MonoBehaviour
{
    const int Cap = 4;
    const float TubeW = 1.2f, TubeH = 4.6f;

    // one Kenney alien face per colour; there are five, so a level never has more than five colours
    static Color[] Palette => Art.AlienTint;
    const int MaxColors = 5;

    Camera cam;
    Fx fx;
    int level, colors;
    List<List<int>> tubes;
    readonly List<List<SpriteRenderer>> balls = new List<List<SpriteRenderer>>();
    readonly List<Transform> tubeViews = new List<Transform>();
    readonly List<Vector2> tubePos = new List<Vector2>();
    readonly Stack<Vector2Int> history = new Stack<Vector2Int>();
    readonly HashSet<int> doneTubes = new HashSet<int>();
    float k = 1f;      // layout scale
    int selected = -1;
    int busy;
    bool won;
    Text movesText;
    int moves;

    List<Vector2Int> demoPlan;
    int demoStep;
    float demoTimer = 1.2f;

    void Start()
    {
        cam = GameHost.I.cam;
        fx = GetComponent<Fx>();
        level = Mathf.Max(1, PlayerPrefs.GetInt("sort_level", 1));
        colors = Mathf.Min(3 + (level - 1) / 2, MaxColors);

        // Kenney meadow picture along the bottom, its flat sky colour above it
        cam.backgroundColor = new Color32(207, 239, 252, 255);
        float w = 2 * cam.orthographicSize * cam.aspect + 0.2f;
        Gfx.Quad("meadow", transform, Art.S("backgroundColorGrass"), Color.white, -900,
            new Vector3(0, -cam.orthographicSize + w / 2 - 0.05f, 0), new Vector2(w, w));
        for (int i = 0; i < 3; i++)
            Art.Put("cloud", transform, Art.S("cloud" + (i + 1)), -890, new Vector3(-3.2f + i * 3.4f, 6.4f - (i % 2) * 1.6f, 0), 1.6f);

        tubes = Generate(level, colors);
        BuildViews();

        var canvas = Ui.MakeCanvas(transform).transform;
        GameHost.I.BackButton(canvas);
        Ui.Title(canvas, "LEVEL " + level, 110, new Vector2(0.5f, 1), new Vector2(0, -250), Ui.Cream, Ui.Ink);
        movesText = Ui.Title(canvas, "0 moves", 48, new Vector2(0.5f, 1), new Vector2(0, -355), Color.white, Ui.Ink);
        Ui.Btn(canvas, "UNDO", new Vector2(0.5f, 0), new Vector2(-200, 150), new Vector2(330, 120),
            Ui.WoodLight, Ui.Cream, Undo, 52);
        Ui.Btn(canvas, "RESTART", new Vector2(0.5f, 0), new Vector2(200, 150), new Vector2(330, 120),
            Ui.WoodLight, Ui.Cream, () => GameHost.I.Launch("sort"), 52);

        if (GameHost.Demo) demoPlan = Solve(tubes, 400000);
    }

    // ---------------- generation + solver ----------------

    static List<List<int>> Generate(int level, int colors)
    {
        var rng = new System.Random(level * 7919 + 17);
        for (int attempt = 0; attempt < 40; attempt++)
        {
            var pool = new List<int>();
            for (int c = 0; c < colors; c++) for (int i = 0; i < Cap; i++) pool.Add(c);
            for (int i = pool.Count - 1; i > 0; i--)
            {
                int j = rng.Next(i + 1);
                (pool[i], pool[j]) = (pool[j], pool[i]);
            }
            var t = new List<List<int>>();
            for (int c = 0; c < colors; c++) t.Add(pool.GetRange(c * Cap, Cap));
            t.Add(new List<int>());
            t.Add(new List<int>());

            bool trivial = false;
            foreach (var tube in t) if (tube.Count == Cap && Uniform(tube)) trivial = true;
            if (trivial) continue;
            if (Solve(t, 150000) != null) return t;
        }
        // extremely unlikely fallback: a lightly mixed, obviously solvable board
        var f = new List<List<int>>();
        for (int c = 0; c < colors; c++) f.Add(new List<int> { c, c, c, (c + 1) % colors });
        f.Add(new List<int>());
        f.Add(new List<int>());
        return f;
    }

    static bool Uniform(List<int> tube)
    {
        for (int i = 1; i < tube.Count; i++) if (tube[i] != tube[0]) return false;
        return true;
    }

    static bool Solved(List<List<int>> t)
    {
        foreach (var tube in t)
            if (tube.Count != 0 && (tube.Count != Cap || !Uniform(tube))) return false;
        return true;
    }

    static bool CanMove(List<List<int>> t, int a, int b)
    {
        if (a == b || t[a].Count == 0 || t[b].Count >= Cap) return false;
        return t[b].Count == 0 || t[b][t[b].Count - 1] == t[a][t[a].Count - 1];
    }

    static string Key(List<List<int>> t)
    {
        var parts = new List<string>(t.Count);
        var sb = new StringBuilder();
        foreach (var tube in t)
        {
            sb.Clear();
            foreach (int c in tube) sb.Append((char)('a' + c));
            parts.Add(sb.ToString());
        }
        parts.Sort(System.StringComparer.Ordinal);
        return string.Join("|", parts);
    }

    /// Depth-first search with a visited set. Returns the move list or null.
    static List<Vector2Int> Solve(List<List<int>> start, int nodeLimit)
    {
        var t = new List<List<int>>();
        foreach (var tube in start) t.Add(new List<int>(tube));
        var seen = new HashSet<string>();
        var path = new List<Vector2Int>();
        int nodes = 0;
        return Dfs(t, seen, path, ref nodes, nodeLimit) ? path : null;
    }

    static bool Dfs(List<List<int>> t, HashSet<string> seen, List<Vector2Int> path, ref int nodes, int limit)
    {
        if (Solved(t)) return true;
        if (++nodes > limit) return false;
        if (!seen.Add(Key(t))) return false;
        int n = t.Count;
        // try moves onto matching colours first, empty tubes last
        for (int pass = 0; pass < 2; pass++)
        {
            for (int a = 0; a < n; a++)
            {
                if (t[a].Count == 0) continue;
                if (t[a].Count == Cap && Uniform(t[a])) continue;
                for (int b = 0; b < n; b++)
                {
                    if (!CanMove(t, a, b)) continue;
                    bool toEmpty = t[b].Count == 0;
                    if ((pass == 0) == toEmpty) continue;
                    if (toEmpty && Uniform(t[a])) continue;      // pointless: moves a pure stack into an empty tube
                    int ball = t[a][t[a].Count - 1];
                    t[a].RemoveAt(t[a].Count - 1);
                    t[b].Add(ball);
                    path.Add(new Vector2Int(a, b));
                    if (Dfs(t, seen, path, ref nodes, limit)) return true;
                    path.RemoveAt(path.Count - 1);
                    t[b].RemoveAt(t[b].Count - 1);
                    t[a].Add(ball);
                    if (nodes > limit) return false;
                }
            }
        }
        return false;
    }

    // ---------------- views ----------------

    void BuildViews()
    {
        float halfW = cam.orthographicSize * cam.aspect;
        int n = tubes.Count;
        int rows = n <= 5 ? 1 : 2;
        int perRow = Mathf.CeilToInt(n / (float)rows);
        float spacing = Mathf.Min(2.0f, (2 * halfW - 0.6f) / perRow);
        k = Mathf.Min(1f, spacing * 0.74f / TubeW);
        float[] rowY = rows == 1 ? new[] { -0.6f } : new[] { 2.7f, -3.5f };

        int idx = 0;
        for (int r = 0; r < rows; r++)
        {
            int count = Mathf.Min(perRow, n - idx);
            // wooden shelf the row of tubes stands on
            float shelfW = (count - 1) * spacing + TubeW * k + 0.9f;
            Gfx.Box("shelf", transform, Art.Sliced("elementWood015", 16), Color.white, 5,
                new Vector3(0, rowY[r] - TubeH / 2 * k - 0.22f, 0), new Vector2(shelfW, 0.5f));
            for (int i = 0; i < count; i++, idx++)
            {
                float x = (i - (count - 1) / 2f) * spacing;
                var p = new Vector2(x, rowY[r]);
                tubePos.Add(p);
                var tv = new GameObject("tube" + idx).transform;
                tv.SetParent(transform, false);
                tv.localPosition = p;
                // Kenney glass: frosted pane behind the balls, clear frame in front so they sit inside
                var size = new Vector2(TubeW * k, TubeH * k);
                Gfx.Box("pane", tv, Art.Sliced("elementGlass026", 16), new Color(1, 1, 1, 0.9f), 10, Vector3.zero, size);
                Gfx.Box("frame", tv, Art.Sliced("elementGlass042", 16), Color.white, 30, Vector3.zero, size);
                tubeViews.Add(tv);
                balls.Add(new List<SpriteRenderer>());
            }
        }

        for (int t = 0; t < tubes.Count; t++)
            for (int i = 0; i < tubes[t].Count; i++)
            {
                var sr = Gfx.SR("ball", transform, Art.S(Art.Aliens[tubes[t][i]]), Color.white, 20, SlotPos(t, i));
                sr.transform.localScale = Vector3.one * (0.9f * k / 0.7f);
                balls[t].Add(sr);
            }
        for (int t = 0; t < tubes.Count; t++) if (tubes[t].Count == Cap && Uniform(tubes[t])) doneTubes.Add(t);
    }

    Vector3 SlotPos(int tube, int slot)
    {
        var p = tubePos[tube];
        float bottom = p.y - TubeH / 2 * k;
        return new Vector3(p.x, bottom + 0.14f * k + 0.5f * k + slot * 1.02f * k, 0);
    }

    Vector3 LiftPos(int tube)
    {
        var p = tubePos[tube];
        return new Vector3(p.x, p.y + TubeH / 2 * k + 0.75f * k, 0);
    }

    int TubeAt(Vector2 w)
    {
        for (int i = 0; i < tubePos.Count; i++)
        {
            var p = tubePos[i];
            if (Mathf.Abs(w.x - p.x) < TubeW * k * 0.85f && Mathf.Abs(w.y - p.y) < TubeH * k / 2 + 1.0f) return i;
        }
        return -1;
    }

    // ---------------- interaction ----------------

    void Update()
    {
        if (won) return;
        if (GameHost.Demo)
        {
            RunDemo();
            return;
        }
        if (!Ui.Tapped() || busy > 0) return;
        Vector2 w = cam.ScreenToWorldPoint(Input.mousePosition);
        int t = TubeAt(w);
        if (t < 0) { Deselect(); return; }
        Tap(t);
    }

    void RunDemo()
    {
        if (demoPlan == null || busy > 0) return;
        demoTimer -= Time.deltaTime;
        if (demoTimer > 0 || demoStep >= demoPlan.Count) return;
        var m = demoPlan[demoStep];
        if (selected < 0) { Tap(m.x); demoTimer = 0.3f; }
        else { Tap(m.y); demoStep++; demoTimer = 0.45f; }
    }

    void Tap(int t)
    {
        if (selected < 0)
        {
            if (tubes[t].Count == 0 || doneTubes.Contains(t)) { Wobble(t); return; }
            selected = t;
            var b = balls[t][balls[t].Count - 1];
            MoveBall(b, new[] { LiftPos(t) }, 0.12f, null);
            return;
        }
        if (t == selected) { Deselect(); return; }
        if (!CanMove(tubes, selected, t))
        {
            Wobble(t);
            Deselect();
            return;
        }
        DoMove(selected, t, true);
        selected = -1;
    }

    void Deselect()
    {
        if (selected < 0) return;
        int t = selected;
        selected = -1;
        var b = balls[t][balls[t].Count - 1];
        MoveBall(b, new[] { SlotPos(t, balls[t].Count - 1) }, 0.12f, null);
    }

    void DoMove(int a, int b, bool record)
    {
        int ball = tubes[a][tubes[a].Count - 1];
        tubes[a].RemoveAt(tubes[a].Count - 1);
        tubes[b].Add(ball);
        var sr = balls[a][balls[a].Count - 1];
        balls[a].RemoveAt(balls[a].Count - 1);
        balls[b].Add(sr);
        if (record) { history.Push(new Vector2Int(a, b)); moves++; movesText.text = moves + (moves == 1 ? " move" : " moves"); }

        int slot = balls[b].Count - 1;
        Vector3 from = sr.transform.localPosition;
        Vector3 over = LiftPos(b);
        Vector3 mid = new Vector3((from.x + over.x) / 2, Mathf.Max(from.y, over.y) + 0.6f * k, 0);
        MoveBall(sr, new[] { mid, over, SlotPos(b, slot) }, 0.1f, () =>
        {
            fx.Pop(sr.transform, 0.8f, 0.2f);
            CheckTube(b);
        });
    }

    void MoveBall(SpriteRenderer sr, Vector3[] points, float segTime, System.Action done)
    {
        busy++;
        sr.sortingOrder = 40;
        var t = sr.transform;
        Vector3 start = t.localPosition;
        var pts = new List<Vector3> { start };
        pts.AddRange(points);
        float total = segTime * points.Length;
        fx.Tween(total, u =>
        {
            if (!t) return;
            float f = Fx.EaseInOut(u) * points.Length;
            int i = Mathf.Min(points.Length - 1, Mathf.FloorToInt(f));
            float local = f - i;
            t.localPosition = Vector3.Lerp(pts[i], pts[i + 1], local);
        }, () =>
        {
            busy--;
            if (sr) sr.sortingOrder = 20;
            done?.Invoke();
        });
    }

    void Wobble(int t)
    {
        var tv = tubeViews[t];
        Vector3 basePos = tubePos[t];
        fx.Tween(0.3f, u =>
        {
            if (tv) tv.localPosition = basePos + new Vector3(Mathf.Sin(u * Mathf.PI * 6) * 0.12f * (1 - u), 0, 0);
        });
    }

    void CheckTube(int t)
    {
        if (tubes[t].Count == Cap && Uniform(tubes[t]) && !doneTubes.Contains(t))
        {
            doneTubes.Add(t);
            Color c = Palette[tubes[t][0]];
            fx.Burst(LiftPos(t), c, 18, 7f, 0.28f, 60);
            var tv = tubeViews[t];
            var cap = Gfx.Box("cap", tv, Art.Sliced("elementWood014", 14), Color.white, 31, new Vector3(0, TubeH / 2 * k + 0.08f, 0), new Vector2(TubeW * k * 1.15f, 0.36f));
            fx.Pop(cap.transform, 0.2f, 0.35f);
        }
        if (Solved(tubes) && !won) Win();
    }

    void Undo()
    {
        if (busy > 0 || won || history.Count == 0) return;
        if (selected >= 0) Deselect();
        var m = history.Pop();
        int ball = tubes[m.y][tubes[m.y].Count - 1];
        tubes[m.y].RemoveAt(tubes[m.y].Count - 1);
        tubes[m.x].Add(ball);
        var sr = balls[m.y][balls[m.y].Count - 1];
        balls[m.y].RemoveAt(balls[m.y].Count - 1);
        balls[m.x].Add(sr);
        if (doneTubes.Remove(m.y))
        {
            var cap = tubeViews[m.y].Find("cap");
            if (cap) Destroy(cap.gameObject);
        }
        moves++;
        movesText.text = moves + " moves";
        MoveBall(sr, new[] { SlotPos(m.x, balls[m.x].Count - 1) }, 0.15f, null);
    }

    void Win()
    {
        won = true;
        PlayerPrefs.SetInt("sort_level", level + 1);
        PlayerPrefs.Save();
        for (int i = 0; i < 6; i++)
        {
            int ci = i;
            fx.Delay(0.1f * i, () => fx.Burst(new Vector3(Random.Range(-4f, 4f), Random.Range(2f, 6f), 0), Palette[ci % colors], 22, 9f, 0.3f, 60, -14f, true));
        }
        var canvas = movesText.canvas.transform;
        var panel = new GameObject("Win", typeof(RectTransform));
        Ui.Rect(panel, canvas, new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(800, 520));
        Ui.Board(panel.transform, Vector2.zero, new Vector2(800, 520));
        Ui.Title(panel.transform, "LEVEL CLEAR!", 82, new Vector2(0.5f, 0.5f), new Vector2(0, 140), Ui.Cream, Ui.Ink);
        Ui.Title(panel.transform, moves + " moves", 52, new Vector2(0.5f, 0.5f), new Vector2(0, 35), Color.white, Ui.Ink);
        Ui.Btn(panel.transform, "NEXT LEVEL", new Vector2(0.5f, 0.5f), new Vector2(0, -120), new Vector2(520, 120),
            Gfx.Hex("3BA55C"), Color.white, () => GameHost.I.Launch("sort"), 54);
        panel.transform.localScale = Vector3.zero;
        fx.Delay(0.6f, () => { if (panel) { panel.transform.localScale = Vector3.one; fx.Pop(panel.transform, 0.6f, 0.4f); } });
        if (GameHost.Demo) fx.Delay(2.6f, () => GameHost.I.Launch("sort"));
    }
}
