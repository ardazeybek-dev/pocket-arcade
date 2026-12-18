using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// Sky Hop: endless vertical bouncer. Hold and drag (or arrow keys) to steer.
/// Platform types: normal, moving, crumbling and spring. Sky shifts from day to dusk to night.
public class HopGame : MonoBehaviour
{
    const float G = 32f, JumpV = 17f, SpringV = 27f, R = 0.5f, PW = 1.9f, PH = 0.42f;

    enum Kind { Normal, Moving, Crumble, Spring }

    class Plat
    {
        public Transform t;
        public Kind kind;
        public float vx;
        public bool broken;
        public Transform spring;
    }

    Camera cam;
    Fx fx;
    SpriteRenderer backdrop;
    Transform player, body, pupilL, pupilR, clouds, stars;
    readonly List<SpriteRenderer> starList = new List<SpriteRenderer>();
    readonly List<Plat> plats = new List<Plat>();
    Text scoreText, hintText;

    Vector2 pos, vel;
    float camY, halfW, nextY, maxY, squash, hintTimer = 3.5f;
    int score;
    bool over;
    float overTime;

    static readonly Color[] SkyTop = { Gfx.Hex("3E9BFF"), Gfx.Hex("FF7E5F"), Gfx.Hex("2A2F6B"), Gfx.Hex("0B1026") };
    static readonly Color[] SkyBot = { Gfx.Hex("BFE6FF"), Gfx.Hex("FFD08A"), Gfx.Hex("C0637A"), Gfx.Hex("1E2A52") };

    void Start()
    {
        cam = GameHost.I.cam;
        fx = GetComponent<Fx>();
        halfW = cam.orthographicSize * cam.aspect;
        backdrop = GameHost.I.Backdrop(SkyTop[0], SkyBot[0]);

        stars = new GameObject("Stars").transform;
        stars.SetParent(cam.transform, false);
        stars.localPosition = new Vector3(0, 0, 90);
        for (int i = 0; i < 70; i++)
        {
            var s = Gfx.SR("star", stars, Gfx.Glow(32), new Color(1, 1, 1, 0), -900,
                new Vector3(Random.Range(-halfW - 1, halfW + 1), Random.Range(-10f, 10f), 0));
            s.transform.localScale = Vector3.one * Random.Range(0.25f, 0.7f);
            starList.Add(s);
        }

        clouds = new GameObject("Clouds").transform;
        clouds.SetParent(transform, false);
        for (int i = 0; i < 7; i++) MakeCloud(new Vector3(Random.Range(-halfW, halfW), -8 + i * 5f, 0));

        player = new GameObject("Player").transform;
        player.SetParent(transform, false);
        body = Gfx.SR("body", player, Gfx.Ball(Gfx.Hex("FF8A3D")), Color.white, 50, Vector3.zero).transform;
        body.localScale = Vector3.one * (2 * R / 1.28f) * 1.08f;
        var eyes = new GameObject("eyes").transform;
        eyes.SetParent(player, false);
        Gfx.SR("eyeL", eyes, Gfx.Circle(), Color.white, 51, new Vector3(-0.17f, 0.12f, 0)).transform.localScale = Vector3.one * 0.25f;
        Gfx.SR("eyeR", eyes, Gfx.Circle(), Color.white, 51, new Vector3(0.17f, 0.12f, 0)).transform.localScale = Vector3.one * 0.25f;
        pupilL = Gfx.SR("pL", eyes, Gfx.Circle(), Gfx.Hex("2b1f18"), 52, new Vector3(-0.17f, 0.12f, 0)).transform;
        pupilR = Gfx.SR("pR", eyes, Gfx.Circle(), Gfx.Hex("2b1f18"), 52, new Vector3(0.17f, 0.12f, 0)).transform;
        pupilL.localScale = pupilR.localScale = Vector3.one * 0.12f;
        Gfx.SR("cheek", eyes, Gfx.Glow(64), new Color(1, 0.35f, 0.35f, 0.5f), 51, new Vector3(-0.3f, -0.08f, 0)).transform.localScale = Vector3.one * 0.35f;
        Gfx.SR("cheek", eyes, Gfx.Glow(64), new Color(1, 0.35f, 0.35f, 0.5f), 51, new Vector3(0.3f, -0.08f, 0)).transform.localScale = Vector3.one * 0.35f;

        // first platform sits right under the player
        AddPlat(0, -6f, Kind.Normal);
        pos = new Vector2(0, -6f + PH / 2 + R);
        vel = new Vector2(0, JumpV);
        nextY = -6f;
        camY = 0;
        Spawn();

        var canvas = Ui.MakeCanvas(transform).transform;
        GameHost.I.BackButton(canvas);
        scoreText = Ui.Label(canvas, "0", 120, new Vector2(0.5f, 1), new Vector2(0, -110), Color.white);
        Ui.Label(canvas, "BEST " + GameHost.Best("hop"), 40, new Vector2(1, 1), new Vector2(-200, -95),
            new Color(1, 1, 1, 0.9f), TextAnchor.MiddleRight, 300);
        hintText = Ui.Label(canvas, "HOLD AND DRAG TO STEER", 46, new Vector2(0.5f, 0), new Vector2(0, 200), Color.white);
    }

    void MakeCloud(Vector3 p)
    {
        var c = new GameObject("cloud").transform;
        c.SetParent(clouds, false);
        c.localPosition = p;
        float s = Random.Range(0.8f, 1.5f);
        float a = 1f;
        int order = -800;
        Gfx.SR("c", c, Gfx.Circle(), new Color(1, 1, 1, a), order, new Vector3(0, 0, 0)).transform.localScale = Vector3.one * 1.6f * s;
        Gfx.SR("c", c, Gfx.Circle(), new Color(1, 1, 1, a), order, new Vector3(-0.9f * s, -0.25f * s, 0)).transform.localScale = Vector3.one * 1.1f * s;
        Gfx.SR("c", c, Gfx.Circle(), new Color(1, 1, 1, a), order, new Vector3(0.95f * s, -0.3f * s, 0)).transform.localScale = Vector3.one * 1.0f * s;
        Gfx.Box("c", c, Gfx.Rounded(30), new Color(1, 1, 1, a), order, new Vector3(0, -0.55f * s, 0), new Vector2(3.0f * s, 0.7f * s));
    }

    Color KindColor(Kind k)
    {
        switch (k)
        {
            case Kind.Moving: return Gfx.Hex("4DA3FF");
            case Kind.Crumble: return Gfx.Hex("C48A5A");
            default: return Gfx.Hex("5BC36B");
        }
    }

    void AddPlat(float x, float y, Kind kind)
    {
        var t = new GameObject("plat").transform;
        t.SetParent(transform, false);
        t.localPosition = new Vector3(x, y, 0);
        Color c = KindColor(kind);
        Gfx.Box("shadow", t, Gfx.SoftRounded(14, 12), new Color(0, 0, 0, 0.16f), 9, new Vector3(0.08f, -0.22f, 0), new Vector2(PW + 0.3f, PH + 0.3f));
        Gfx.Box("side", t, Gfx.Rounded(14), c * 0.72f, 10, new Vector3(0, -0.08f, 0), new Vector2(PW, PH));
        Gfx.Box("top", t, Gfx.Rounded(14), c, 11, new Vector3(0, 0.02f, 0), new Vector2(PW, PH - 0.06f));
        Gfx.Box("shine", t, Gfx.Rounded(6), new Color(1, 1, 1, 0.35f), 12, new Vector3(-0.15f, 0.1f, 0), new Vector2(PW - 0.6f, 0.08f));
        var p = new Plat { t = t, kind = kind };
        if (kind == Kind.Crumble)
        {
            Gfx.Box("crack", t, Gfx.Rounded(4), c * 0.55f, 12, new Vector3(0.1f, 0, 0), new Vector2(0.06f, PH - 0.1f)).transform.localRotation = Quaternion.Euler(0, 0, 20);
        }
        if (kind == Kind.Moving) p.vx = Random.Range(1.6f, 2.8f) * (Random.value < 0.5f ? -1 : 1);
        if (kind == Kind.Spring)
        {
            var s = new GameObject("spring").transform;
            s.SetParent(t, false);
            s.localPosition = new Vector3(0.45f, PH / 2, 0);
            Gfx.Box("coil", s, Gfx.Rounded(6), Gfx.Hex("9AA4AE"), 13, new Vector3(0, 0.15f, 0), new Vector2(0.22f, 0.3f));
            Gfx.Box("cap", s, Gfx.Rounded(8), Gfx.Hex("FF4D5E"), 14, new Vector3(0, 0.32f, 0), new Vector2(0.55f, 0.14f));
            p.spring = s;
        }
        plats.Add(p);
    }

    void Spawn()
    {
        float top = camY + cam.orthographicSize + 4f;
        while (nextY < top)
        {
            float diff = Mathf.Clamp01(maxY / 450f);
            float gap = Random.Range(1.5f + diff * 0.7f, 2.3f + diff * 1.3f);
            float y = nextY + gap;
            float x = Random.Range(-halfW + PW / 2 + 0.1f, halfW - PW / 2 - 0.1f);
            float r = Random.value;
            Kind k = Kind.Normal;
            if (r < 0.07f) k = Kind.Spring;
            else if (r < 0.07f + 0.12f + diff * 0.2f) k = Kind.Moving;
            AddPlat(x, y, k);
            // crumbling platforms are always extras, so the climb stays possible
            if (Random.value < 0.18f + diff * 0.15f)
            {
                float cx = Mathf.Repeat(x + halfW + Random.Range(2.2f, 2 * halfW - 2.2f), 2 * halfW) - halfW;
                cx = Mathf.Clamp(cx, -halfW + PW / 2, halfW - PW / 2);
                AddPlat(cx, y - gap * 0.5f, Kind.Crumble);
            }
            nextY = y;
        }
    }

    void Update()
    {
        float dt = Mathf.Min(Time.deltaTime, 1f / 30f);
        if (over)
        {
            overTime += dt;
            if (GameHost.Demo && overTime > 2.5f) GameHost.I.Launch("hop");
            return;
        }

        // --- steering ---
        float targetVx = vel.x * Mathf.Pow(0.02f, dt);
        bool held = Input.GetMouseButton(0) && !Ui.PointerOverUi();
        float key = Input.GetAxisRaw("Horizontal");
        if (GameHost.Demo)
        {
            float tx = BotTarget();
            targetVx = Mathf.Clamp((tx - pos.x) * 6f, -11f, 11f);
        }
        else if (held)
        {
            float wx = cam.ScreenToWorldPoint(Input.mousePosition).x;
            targetVx = Mathf.Clamp((wx - pos.x) * 9f, -13f, 13f);
        }
        else if (Mathf.Abs(key) > 0.01f) targetVx = key * 11f;
        vel.x = Mathf.Lerp(vel.x, targetVx, 1 - Mathf.Exp(-14f * dt));

        // --- physics ---
        float prevBottom = pos.y - R;
        vel.y -= G * dt;
        pos += vel * dt;
        if (pos.x > halfW + R) pos.x = -halfW - R;
        if (pos.x < -halfW - R) pos.x = halfW + R;

        foreach (var p in plats)
        {
            if (p.kind == Kind.Moving)
            {
                var lp = p.t.localPosition;
                lp.x += p.vx * dt;
                if (lp.x > halfW - PW / 2) { lp.x = halfW - PW / 2; p.vx = -Mathf.Abs(p.vx); }
                if (lp.x < -halfW + PW / 2) { lp.x = -halfW + PW / 2; p.vx = Mathf.Abs(p.vx); }
                p.t.localPosition = lp;
            }
        }

        if (vel.y < 0)
        {
            foreach (var p in plats)
            {
                if (p.broken) continue;
                var pp = p.t.localPosition;
                float top = pp.y + PH / 2;
                if (prevBottom >= top - 0.05f && pos.y - R <= top && Mathf.Abs(pos.x - pp.x) < PW / 2 + R * 0.55f)
                {
                    if (p.kind == Kind.Crumble)
                    {
                        Crumble(p);
                        continue;
                    }
                    pos.y = top + R;
                    vel.y = p.kind == Kind.Spring ? SpringV : JumpV;
                    squash = 1f;
                    fx.Burst(new Vector3(pos.x, top, 0), new Color(1, 1, 1, 0.9f), 6, 4f, 0.25f, 40, -4f);
                    if (p.kind == Kind.Spring) SpringBoing(p);
                    break;
                }
            }
        }

        // --- visuals ---
        player.localPosition = pos;
        squash = Mathf.MoveTowards(squash, 0, dt * 5f);
        float stretch = Mathf.Clamp(vel.y / 70f, -0.12f, 0.18f) - squash * 0.28f;
        player.localScale = new Vector3(1 - stretch * 0.8f, 1 + stretch, 1);
        Vector3 look = new Vector3(Mathf.Clamp(vel.x / 25f, -0.06f, 0.06f), Mathf.Clamp(vel.y / 200f, -0.05f, 0.05f), 0);
        pupilL.localPosition = new Vector3(-0.17f, 0.12f, 0) + look;
        pupilR.localPosition = new Vector3(0.17f, 0.12f, 0) + look;

        maxY = Mathf.Max(maxY, pos.y + 6f);
        int s = Mathf.FloorToInt(maxY * 10f / 3f);
        if (s != score) { score = s; scoreText.text = score.ToString(); }

        float targetCam = Mathf.Max(camY, pos.y + 1.5f);
        camY = Mathf.Lerp(camY, targetCam, 1 - Mathf.Exp(-8f * dt));
        cam.transform.position = new Vector3(0, camY, -10) + fx.ShakeOffset;
        clouds.localPosition = new Vector3(0, camY * 0.55f, 0);
        RecycleClouds();
        UpdateSky();

        Spawn();
        float bottom = camY - cam.orthographicSize;
        for (int i = plats.Count - 1; i >= 0; i--)
        {
            if (plats[i].t.localPosition.y < bottom - 3f)
            {
                Destroy(plats[i].t.gameObject);
                plats.RemoveAt(i);
            }
        }

        if (hintText != null)
        {
            hintTimer -= dt;
            if (hintTimer < 1f) hintText.color = new Color(1, 1, 1, Mathf.Max(0, hintTimer));
            if (hintTimer <= 0) { Destroy(hintText.gameObject); hintText = null; }
        }

        if (pos.y < bottom - 1.5f) GameOver();
    }

    float BotTarget()
    {
        Plat best = null;
        float bestScore = float.MaxValue;
        foreach (var p in plats)
        {
            if (p.broken || p.kind == Kind.Crumble) continue;
            var pp = p.t.localPosition;
            float top = pp.y + PH / 2;
            float dy = top - (pos.y - R);
            // while rising aim for the next step up, while falling take the closest one below the feet
            bool ok = vel.y > 0 ? dy > 0.3f && dy < 4.2f : dy < 0 && dy > -6f;
            if (!ok) continue;
            float sc = vel.y > 0 ? dy + Mathf.Abs(pp.x - pos.x) * 0.15f : -dy * 0.5f + Mathf.Abs(pp.x - pos.x) * 0.3f;
            if (p.kind == Kind.Spring) sc -= 1.5f;
            if (sc < bestScore) { bestScore = sc; best = p; }
        }
        if (best == null) return pos.x;
        return best.t.localPosition.x + (best.kind == Kind.Spring ? 0.45f : 0);
    }

    void Crumble(Plat p)
    {
        p.broken = true;
        Color c = KindColor(Kind.Crumble);
        fx.Burst(p.t.position, c, 12, 5f, 0.3f, 40, -18f, true);
        var t = p.t;
        Vector3 start = t.localPosition;
        float rot = Random.value < 0.5f ? -1 : 1;
        fx.Tween(0.8f, k =>
        {
            if (!t) return;
            t.localPosition = start + new Vector3(0, -k * k * 6f, 0);
            t.localRotation = Quaternion.Euler(0, 0, rot * k * 35f);
            foreach (var sr in t.GetComponentsInChildren<SpriteRenderer>())
            {
                var col = sr.color;
                col.a = Mathf.Min(col.a, 1 - k);
                sr.color = col;
            }
        });
    }

    void SpringBoing(Plat p)
    {
        var s = p.spring;
        fx.Tween(0.35f, k =>
        {
            if (!s) return;
            float e = Mathf.Sin(k * Mathf.PI * 3) * (1 - k);
            s.localScale = new Vector3(1, 1 + e * 0.9f + 0.4f * (1 - k), 1);
        });
        fx.Shake(cam.transform, 0.12f, 0.2f);
    }

    void RecycleClouds()
    {
        float bottom = camY - cam.orthographicSize - 3f;
        foreach (Transform c in clouds)
        {
            float wy = c.localPosition.y + clouds.localPosition.y;
            if (wy < bottom)
            {
                float maxLocal = float.MinValue;
                foreach (Transform o in clouds) maxLocal = Mathf.Max(maxLocal, o.localPosition.y);
                c.localPosition = new Vector3(Random.Range(-halfW, halfW), maxLocal + Random.Range(4f, 7f), 0);
            }
        }
    }

    void UpdateSky()
    {
        // 0 at start, 1 at dusk (~120 m), 2 night (~260 m), 3 deep space (~420 m)
        float h = Mathf.Max(0, maxY - 6f);
        float t = h < 120 ? h / 120f : h < 260 ? 1 + (h - 120) / 140f : Mathf.Min(3, 2 + (h - 260) / 160f);
        int i = Mathf.Min(2, Mathf.FloorToInt(t));
        float f = t - i;
        backdrop.color = Color.Lerp(SkyTop[i], SkyTop[i + 1], f);
        cam.backgroundColor = Color.Lerp(SkyBot[i], SkyBot[i + 1], f);
        float starA = Mathf.Clamp01(t - 1.4f);
        float time = Time.time;
        for (int k = 0; k < starList.Count; k++)
        {
            float tw = 0.65f + 0.35f * Mathf.Sin(time * 2f + k * 1.7f);
            starList[k].color = new Color(1, 1, 1, starA * tw);
        }
        // clouds are opaque (overlapping translucent circles would show seams), so they are tinted into the sky instead of faded
        Color sky = Color.Lerp(cam.backgroundColor, backdrop.color, 0.35f);
        Color cloudCol = Color.Lerp(Color.white, sky, 0.12f + Mathf.Clamp01(t - 1.2f) * 0.6f);
        foreach (var sr in clouds.GetComponentsInChildren<SpriteRenderer>()) sr.color = cloudCol;
    }

    void GameOver()
    {
        over = true;
        fx.Shake(cam.transform, 0.25f, 0.3f);
        bool record = GameHost.SubmitBest("hop", score);
        var canvas = scoreText.canvas.transform;
        var panel = new GameObject("Over", typeof(RectTransform));
        Ui.Rect(panel, canvas, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 620));
        Ui.DropShadow(panel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 620), 0.3f);
        Ui.Panel(panel.transform, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 620), new Color(1, 1, 1, 0.96f), 44);
        var dark = Gfx.Hex("2b1f18");
        Ui.Label(panel.transform, record ? "NEW BEST!" : "YOU FELL!", 70, new Vector2(0.5f, 0.5f), new Vector2(0, 210), dark).GetComponent<Shadow>().enabled = false;
        Ui.Label(panel.transform, score.ToString(), 140, new Vector2(0.5f, 0.5f), new Vector2(0, 70), Gfx.Hex("3E9BFF")).GetComponent<Shadow>().enabled = false;
        Ui.Label(panel.transform, "BEST " + GameHost.Best("hop"), 40, new Vector2(0.5f, 0.5f), new Vector2(0, -50), Gfx.Hex("8a7a70")).GetComponent<Shadow>().enabled = false;
        Ui.Btn(panel.transform, "PLAY AGAIN", new Vector2(0.5f, 0.5f), new Vector2(0, -170), new Vector2(520, 110),
            Gfx.Hex("FF8A3D"), Color.white, () => GameHost.I.Launch("hop"), 48);
        panel.transform.localScale = Vector3.zero;
        fx.Delay(0.35f, () => { if (panel) { panel.transform.localScale = Vector3.one; fx.Pop(panel.transform, 0.6f, 0.4f); } });
    }
}
