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
    Transform meadow;
    Texture2D wood;
    float climbed;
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
        // flat sky plus the Kenney meadow; the meadow is parented to the camera and sinks away as the tower grows
        cam.backgroundColor = new Color32(207, 239, 252, 255);
        meadow = new GameObject("Meadow").transform;
        meadow.SetParent(cam.transform, false);
        backdrop = Gfx.SR("grass", meadow, Art.Pivot("backgroundColorGrass", new Vector2(0.5f, 0)), Color.white, -1000, Vector3.zero);
        // clouds live in the picture's own units (it is 10.24 wide), so they scale with it
        for (int i = 0; i < 3; i++)
            Gfx.SR("cloud", backdrop.transform, Art.S("cloud" + (i + 1)), Color.white, -999,
                new Vector3(-3.2f + i * 3.3f, 8.2f + (i % 2) * 1.6f, 0)).transform.localScale = Vector3.one * 0.75f;
        wood = Art.S("elementWood017").texture;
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
        scoreText = Ui.Title(canvas, "0", 200, new Vector2(0.5f, 1), new Vector2(0, -300), Color.white, Ui.Ink);
        bestText = Ui.Title(canvas, "BEST " + GameHost.Best("tower"), 46, new Vector2(1, 1), new Vector2(-190, -100),
            Ui.Cream, Ui.Ink, TextAnchor.MiddleRight, 300);
        comboText = Ui.Title(canvas, "", 72, new Vector2(0.5f, 1), new Vector2(0, -480), Gfx.Hex("FFD84D"), Ui.Ink);
        hintText = Ui.Title(canvas, "TAP TO DROP THE BLOCK", 50, new Vector2(0.5f, 0), new Vector2(0, 200), Color.white, Ui.Ink);

        ApplyColors(true);
        SpawnNext();
        camY = topY;
        PlaceCamera(true);
        PickAim();
    }

    // natural wooden crates: alternate light and dark planks so each layer reads on its own
    Color BlockColor(int i)
    {
        return (i % 2 == 0) ? Color.white : new Color(0.86f, 0.8f, 0.76f);
    }

    void ApplyColors(bool instant) { }

    /// Keeps the meadow filling the bottom of the view whatever the zoom, sinking as the tower climbs.
    void PlaceMeadow()
    {
        if (!meadow) return;
        float viewH = cam.orthographicSize * 2f, viewW = viewH * cam.aspect;
        float side = Mathf.Max(viewW + 0.5f, viewH * 0.62f);
        meadow.localPosition = new Vector3(0, -cam.orthographicSize - Mathf.Min(climbed, side * 0.9f) - 0.1f, 120f);
        backdrop.transform.localScale = Vector3.one * side / 10.24f;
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
        r.material.mainTexture = wood;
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
        fx.Tween(0.35f, k => { if (r) r.material.color = Color.Lerp(new Color(1f, 0.95f, 0.55f), c, k); });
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
        comboText.color = Gfx.Hex("FFD84D");
        comboText.transform.localScale = Vector3.one;
        fx.Pop(comboText.transform, 0.4f, 0.3f);
        fx.Tween(0.9f, k => { if (comboText) comboText.color = new Color(1f, 0.85f, 0.3f, k < 0.6f ? 1 : 1 - (k - 0.6f) / 0.4f); });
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
        climbed = Mathf.Lerp(climbed, over ? 0f : topY * 0.6f, k);
        PlaceMeadow();
    }

    void GameOver()
    {
        over = true;
        bool record = GameHost.SubmitBest("tower", score);
        var canvas = scoreText.canvas.transform;
        overPanel = new GameObject("Over", typeof(RectTransform));
        Ui.Rect(overPanel, canvas, new Vector2(0.5f, 0.5f), new Vector2(0, -80), new Vector2(800, 520));
        Ui.Board(overPanel.transform, Vector2.zero, new Vector2(800, 540));
        Ui.Title(overPanel.transform, record ? "NEW BEST!" : "GAME OVER", 76, new Vector2(0.5f, 0.5f), new Vector2(0, 160), Ui.Cream, Ui.Ink);
        Ui.Title(overPanel.transform, score + " blocks", 120, new Vector2(0.5f, 0.5f), new Vector2(0, 35), Color.white, Ui.Ink);
        Ui.Title(overPanel.transform, "BEST " + GameHost.Best("tower"), 44, new Vector2(0.5f, 0.5f), new Vector2(0, -70), Ui.Cream, Ui.Ink);
        Ui.Btn(overPanel.transform, "PLAY AGAIN", new Vector2(0.5f, 0.5f), new Vector2(0, -175), new Vector2(520, 116),
            Gfx.Hex("D9603B"), Color.white, () => GameHost.I.Launch("tower"), 54);
        bestText.text = "BEST " + GameHost.Best("tower");
        overPanel.transform.localScale = Vector3.zero;
        fx.Delay(0.5f, () => { if (overPanel) { overPanel.transform.localScale = Vector3.one; fx.Pop(overPanel.transform, 0.6f, 0.4f); } });
        scoreText.gameObject.SetActive(false);
    }
}
