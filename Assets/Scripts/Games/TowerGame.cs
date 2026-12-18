using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Tower Drop: a block slides over the tower, tap to drop it. The overhang is sliced off
/// and tumbles away with real physics. Perfect drops build a combo that widens the block again.
public class TowerGame : MonoBehaviour
{
    const float BlockH = 0.6f, Range = 3.6f, PerfectTol = 0.12f, MaxSize = 3f;

    Camera cam;
    Fx fx;
    Light sun;
    SpriteRenderer backdrop;
    Text scoreText, hintText, comboText, bestText;
    GameObject overPanel;

    readonly List<Transform> tower = new List<Transform>();
    Transform moving;
    int axis;              // 0 = slides along X, 1 = along Z
    float dir = 1, speed = 4.2f;
    Vector2 size = new Vector2(MaxSize, MaxSize);
    float topY;
    int score, combo;
    bool over;
    float camY, camSize = 8.2f, baseHue;

    // demo bot
    float aim;
    float overTime;

    void Start()
    {
        cam = GameHost.I.cam;
        fx = GetComponent<Fx>();
        baseHue = Random.value;

        cam.orthographic = true;
        cam.orthographicSize = camSize;
        cam.transform.rotation = Quaternion.Euler(30, 45, 0);
        backdrop = GameHost.I.Backdrop(Color.white, Color.white, 120f);
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.52f, 0.5f, 0.55f);

        var lightGo = new GameObject("Sun");
        lightGo.transform.SetParent(transform, false);
        lightGo.transform.rotation = Quaternion.Euler(50, 60, 0);
        sun = lightGo.AddComponent<Light>();
        sun.type = LightType.Directional;
        sun.intensity = 1.05f;
        sun.color = new Color(1f, 0.96f, 0.9f);
        sun.shadows = LightShadows.Soft;
        sun.shadowStrength = 0.45f;
        QualitySettings.shadowDistance = 90f;

        var basis = MakeBlock(new Vector3(0, -5f, 0), new Vector3(MaxSize, 10f, MaxSize), BlockColor(0));
        tower.Add(basis);
        topY = 0;

        var canvas = Ui.MakeCanvas(transform).transform;
        GameHost.I.BackButton(canvas);
        scoreText = Ui.Label(canvas, "0", 190, new Vector2(0.5f, 1), new Vector2(0, -300), Color.white);
        bestText = Ui.Label(canvas, "BEST " + GameHost.Best("tower"), 40, new Vector2(1, 1), new Vector2(-200, -95),
            new Color(1, 1, 1, 0.9f), TextAnchor.MiddleRight, 300);
        comboText = Ui.Label(canvas, "", 64, new Vector2(0.5f, 1), new Vector2(0, -470), Color.white);
        hintText = Ui.Label(canvas, "TAP TO DROP THE BLOCK", 46, new Vector2(0.5f, 0), new Vector2(0, 200), new Color(1, 1, 1, 0.95f));

        ApplyColors(true);
        SpawnNext();
        camY = topY;
        PlaceCamera(true);
        PickAim();
    }

    Color BlockColor(int i)
    {
        float h = Mathf.Repeat(baseHue + i * 0.022f, 1f);
        return Color.HSVToRGB(h, 0.55f, 0.96f);
    }

    void ApplyColors(bool instant)
    {
        float h = Mathf.Repeat(baseHue + score * 0.022f + 0.5f, 1f);
        Color top = Color.HSVToRGB(Mathf.Repeat(h + 0.04f, 1), 0.28f, 0.98f);
        Color bottom = Color.HSVToRGB(h, 0.5f, 0.62f);
        if (instant)
        {
            backdrop.color = top;
            cam.backgroundColor = bottom;
        }
        else
        {
            Color t0 = backdrop.color, b0 = cam.backgroundColor;
            fx.Tween(0.6f, k => { if (backdrop) backdrop.color = Color.Lerp(t0, top, k); cam.backgroundColor = Color.Lerp(b0, bottom, k); });
        }
    }

    Transform MakeBlock(Vector3 pos, Vector3 scale, Color c)
    {
        var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "Block";
        go.transform.SetParent(transform, false);
        go.transform.position = pos;
        go.transform.localScale = scale;
        var r = go.GetComponent<Renderer>();
        r.sharedMaterial = GameHost.I.lit;
        r.material.color = c;
        return go.transform;
    }

    void SpawnNext()
    {
        var prev = tower[tower.Count - 1].position;
        float y = topY + BlockH / 2f;
        Vector3 p = axis == 0 ? new Vector3(prev.x - Range, y, prev.z) : new Vector3(prev.x, y, prev.z - Range);
        dir = 1;
        moving = MakeBlock(p, new Vector3(size.x, BlockH, size.y), BlockColor(score + 1));
    }

    void Update()
    {
        PlaceCamera(false);

        if (over)
        {
            overTime += Time.deltaTime;
            if (overTime > 0.6f && (Ui.Tapped() || (GameHost.Demo && overTime > 2.5f))) GameHost.I.Launch("tower");
            return;
        }

        if (moving == null) return;
        var prev = tower[tower.Count - 1].position;
        Vector3 p = moving.position;
        float center = axis == 0 ? prev.x : prev.z;
        float v = (axis == 0 ? p.x : p.z) + dir * speed * Time.deltaTime;
        if (v > center + Range) { v = center + Range; dir = -1; }
        if (v < center - Range) { v = center - Range; dir = 1; }
        if (axis == 0) p.x = v; else p.z = v;
        moving.position = p;

        bool drop = Ui.Tapped();
        if (GameHost.Demo)
        {
            drop = false;
            float delta = v - center;
            if (Mathf.Abs(delta - aim) < speed * Time.deltaTime * 0.6f) drop = true;
        }
        if (drop) Drop();
    }

    void PickAim()
    {
        float s = axis == 0 ? size.x : size.y;
        aim = Random.value < 0.65f ? 0f : Random.Range(0.25f, Mathf.Min(0.7f, s * 0.35f)) * (Random.value < 0.5f ? -1 : 1);
    }

    void Drop()
    {
        var prevT = tower[tower.Count - 1];
        var prev = prevT.position;
        var p = moving.position;
        float delta = axis == 0 ? p.x - prev.x : p.z - prev.z;
        float s = axis == 0 ? size.x : size.y;
        var mr = moving.GetComponent<Renderer>();
        Color c = mr.material.color;

        if (hintText != null) { Destroy(hintText.gameObject); hintText = null; }

        if (Mathf.Abs(delta) <= PerfectTol)
        {
            combo++;
            if (axis == 0) p.x = prev.x; else p.z = prev.z;
            if (combo >= 3)
            {
                if (axis == 0) size.x = Mathf.Min(MaxSize, size.x + 0.2f);
                else size.y = Mathf.Min(MaxSize, size.y + 0.2f);
            }
            moving.position = p;
            moving.localScale = new Vector3(size.x, BlockH, size.y);
            Flash(mr, c);
            ShowCombo(combo >= 2 ? "PERFECT x" + combo : "PERFECT");
        }
        else
        {
            combo = 0;
            float overlap = s - Mathf.Abs(delta);
            if (overlap <= 0)
            {
                var rb = moving.gameObject.AddComponent<Rigidbody>();
                rb.angularVelocity = Random.insideUnitSphere * 2f;
                Destroy(moving.gameObject, 4f);
                moving = null;
                GameOver();
                return;
            }
            float sign = Mathf.Sign(delta);
            float newCenter = (axis == 0 ? prev.x : prev.z) + delta / 2f;
            float cutCenter = newCenter + sign * (overlap / 2f + Mathf.Abs(delta) / 2f);
            if (axis == 0) size.x = overlap; else size.y = overlap;

            Vector3 np = p;
            if (axis == 0) np.x = newCenter; else np.z = newCenter;
            moving.position = np;
            moving.localScale = new Vector3(size.x, BlockH, size.y);

            Vector3 cp = p, cs;
            if (axis == 0) { cp.x = cutCenter; cs = new Vector3(Mathf.Abs(delta), BlockH, size.y); }
            else { cp.z = cutCenter; cs = new Vector3(size.x, BlockH, Mathf.Abs(delta)); }
            var cut = MakeBlock(cp, cs, c);
            var crb = cut.gameObject.AddComponent<Rigidbody>();
            crb.linearVelocity = (axis == 0 ? Vector3.right : Vector3.forward) * sign * 1.5f;
            crb.angularVelocity = (axis == 0 ? Vector3.forward * -sign : Vector3.right * sign) * 3f;
            Destroy(cut.gameObject, 4f);
        }

        tower.Add(moving);
        score++;
        topY += BlockH;
        scoreText.text = score.ToString();
        fx.Pop(scoreText.transform, 1.35f, 0.25f);
        ApplyColors(false);
        axis = 1 - axis;
        speed = Mathf.Min(9f, speed + 0.12f);
        SpawnNext();
        PickAim();
    }

    void Flash(Renderer r, Color c)
    {
        fx.Tween(0.35f, k => { if (r) r.material.color = Color.Lerp(Color.white, c, k); });
        var t = r.transform;
        Vector3 s0 = t.localScale;
        fx.Tween(0.25f, k =>
        {
            if (!t) return;
            float bump = Mathf.Sin(k * Mathf.PI) * 0.08f;
            t.localScale = new Vector3(s0.x * (1 + bump), s0.y, s0.z * (1 + bump));
        });
    }

    void ShowCombo(string s)
    {
        comboText.text = s;
        comboText.color = Color.white;
        comboText.transform.localScale = Vector3.one;
        fx.Pop(comboText.transform, 0.4f, 0.3f);
        fx.Tween(0.9f, k => { if (comboText) comboText.color = new Color(1, 1, 1, k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f); });
    }

    void PlaceCamera(bool instant)
    {
        float targetY = over ? topY * 0.5f : topY;
        float targetSize = over ? Mathf.Max(8.2f, topY * 0.75f + 5f) : 8.2f;
        float k = instant ? 1 : 1 - Mathf.Exp(-4f * Time.deltaTime);
        camY = Mathf.Lerp(camY, targetY, k);
        camSize = Mathf.Lerp(camSize, targetSize, k);
        cam.orthographicSize = camSize;
        var look = new Vector3(0, camY - 1.2f, 0);
        cam.transform.position = look - cam.transform.forward * 50f;
    }

    void GameOver()
    {
        over = true;
        bool record = GameHost.SubmitBest("tower", score);
        var canvas = scoreText.canvas.transform;
        overPanel = new GameObject("Over", typeof(RectTransform));
        Ui.Rect(overPanel, canvas, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(800, 520));
        Ui.DropShadow(overPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 520), 0.3f);
        Ui.Panel(overPanel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 520), new Color(1, 1, 1, 0.96f), 44);
        var dark = Gfx.Hex("2b1f18");
        var t1 = Ui.Label(overPanel.transform, record ? "NEW BEST!" : "GAME OVER", 70, new Vector2(0.5f, 0.5f), new Vector2(0, 160), dark);
        t1.GetComponent<Shadow>().enabled = false;
        var t2 = Ui.Label(overPanel.transform, score + " blocks", 110, new Vector2(0.5f, 0.5f), new Vector2(0, 30), BlockColor(score) * 0.85f);
        t2.GetComponent<Shadow>().enabled = false;
        var t3 = Ui.Label(overPanel.transform, "BEST " + GameHost.Best("tower"), 40, new Vector2(0.5f, 0.5f), new Vector2(0, -70), Gfx.Hex("8a7a70"));
        t3.GetComponent<Shadow>().enabled = false;
        Ui.Btn(overPanel.transform, "PLAY AGAIN", new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(520, 110),
            Gfx.Hex("FF7A59"), Color.white, () => GameHost.I.Launch("tower"), 48);
        bestText.text = "BEST " + GameHost.Best("tower");
        overPanel.transform.localScale = Vector3.zero;
        fx.Delay(0.5f, () => { if (overPanel) { overPanel.transform.localScale = Vector3.one; fx.Pop(overPanel.transform, 0.6f, 0.4f); } });
        scoreText.gameObject.SetActive(false);
    }
}
