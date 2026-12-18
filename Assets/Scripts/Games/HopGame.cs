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
    Transform player, clouds, stars;
    SpriteRenderer bunny;
    float bunnyK;
    readonly List<SpriteRenderer> scenery = new List<SpriteRenderer>();
    readonly List<SpriteRenderer> starList = new List<SpriteRenderer>();
    readonly List<Plat> plats = new List<Plat>();
    Text scoreText, hintText;

    Vector2 pos, vel;
    float camY, halfW, nextY, maxY, squash, hintTimer = 3.5f;
    int score;
    bool over;
    float overTime;

    // flat sky colours (day, dusk, night, deep night) and the tint laid over the hand-drawn scenery
    static readonly Color[] Sky = { Gfx.Hex("BFE8FB"), Gfx.Hex("FFC49B"), Gfx.Hex("7A5EA8"), Gfx.Hex("1D2350") };
    static readonly Color[] Tint = { Color.white, Gfx.Hex("FFE0CC"), Gfx.Hex("B9A6D9"), Gfx.Hex("5A6198") };
    Transform farLayer, midLayer, nearLayer;

    void Start()
    {
        cam = GameHost.I.cam;
        fx = GetComponent<Fx>();
        halfW = cam.orthographicSize * cam.aspect;
        cam.backgroundColor = Sky[0];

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

        // Jumper Pack parallax layers: each is a square picture whose hills fill its lower part
        float side = 2 * halfW + 2.5f;
        farLayer = Layer("Clouds band", "bg_layer2", -960, -4.6f, side);
        midLayer = Layer("Far hills", "bg_layer3", -955, -6.0f, side);
        nearLayer = Layer("Near hills", "bg_layer4", -950, -7.2f, side);

        clouds = new GameObject("Clouds").transform;
        clouds.SetParent(transform, false);
        for (int i = 0; i < 7; i++) MakeCloud(new Vector3(Random.Range(-halfW, halfW), -6 + i * 5f, 0));

        // the bunny's feet sit at the bottom of the collision circle
        player = new GameObject("Player").transform;
        player.SetParent(transform, false);
        bunny = Gfx.SR("bunny", player, Art.Pivot("bunny1_jump", new Vector2(0.5f, 0)), Color.white, 50, new Vector3(0, -R, 0));
        bunnyK = 1.35f / 2.01f;   // bunny1_stand is 201 px tall; all poses share one scale
        bunny.transform.localScale = Vector3.one * bunnyK;

        // first platform sits right under the player
        AddPlat(0, -6f, Kind.Normal);
        pos = new Vector2(0, -6f + PH / 2 + R);
        vel = new Vector2(0, JumpV);
        nextY = -6f;
        camY = 0;
        Spawn();

        var canvas = Ui.MakeCanvas(transform).transform;
        GameHost.I.BackButton(canvas);
        scoreText = Ui.Title(canvas, "0", 130, new Vector2(0.5f, 1), new Vector2(0, -115), Color.white, Ui.Ink);
        Ui.Title(canvas, "BEST " + GameHost.Best("hop"), 46, new Vector2(1, 1), new Vector2(-190, -100),
            Ui.Cream, Ui.Ink, TextAnchor.MiddleRight, 300);
        hintText = Ui.Title(canvas, "HOLD AND DRAG TO STEER", 50, new Vector2(0.5f, 0), new Vector2(0, 200), Color.white, Ui.Ink);
    }

    void MakeCloud(Vector3 p)
    {
        var c = new GameObject("cloud").transform;
        c.SetParent(clouds, false);
        c.localPosition = p;
        float s = Random.Range(1.6f, 2.6f);
        var sr = Art.Put("c", c, Art.S("cloud" + new[] { 1, 2, 3, 5 }[Random.Range(0, 4)]), -800, Vector3.zero, s);
        if (Random.value < 0.5f) sr.flipX = true;
    }

    Transform Layer(string n, string sprite, int order, float y, float side)
    {
        var t = new GameObject(n).transform;
        t.SetParent(transform, false);
        var sr = Gfx.Quad("img", t, Art.S(sprite), Color.white, order, new Vector3(0, y, 0), new Vector2(side, side));
        scenery.Add(sr);
        return t;
    }

    static string PlatSprite(Kind k) => k == Kind.Moving ? "ground_wood" : k == Kind.Crumble ? "ground_stone_broken" : "ground_grass";

    void AddPlat(float x, float y, Kind kind)
    {
        var t = new GameObject("plat").transform;
        t.SetParent(transform, false);
        t.localPosition = new Vector3(x, y, 0);
        // Jumper Pack ledge (380 x 94 px): its walkable top edge lines up with PH / 2
        float h = PW * 94f / 380f;
        Gfx.Quad("ledge", t, Art.S(PlatSprite(kind)), Color.white, 11, new Vector3(0, PH / 2 - h / 2 + 0.02f, 0), new Vector2(PW, h));
        var p = new Plat { t = t, kind = kind };
        if (kind == Kind.Moving) p.vx = Random.Range(1.6f, 2.8f) * (Random.value < 0.5f ? -1 : 1);
        if (kind == Kind.Spring)
        {
            var s = new GameObject("spring").transform;
            s.SetParent(t, false);
            s.localPosition = new Vector3(0.45f, PH / 2 - 0.03f, 0);
            var sr = Gfx.SR("coil", s, Art.Pivot("spring", new Vector2(0.5f, 0)), Color.white, 13, Vector3.zero);
            sr.transform.localScale = Vector3.one * 0.58f;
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
            // the screen wraps around, so take the shorter way to the target
            float period = 2 * halfW + 2 * R, dx = tx - pos.x;
            if (dx > period / 2) dx -= period;
            if (dx < -period / 2) dx += period;
            targetVx = Mathf.Clamp(dx * 6f, -11f, 11f);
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
                    botPlat = null;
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
        // pose: crouched right after a bounce, stretched while rising, standing while falling
        string pose = squash > 0.55f ? "bunny1_ready" : vel.y > 2f ? "bunny1_jump" : "bunny1_stand";
        bunny.sprite = Art.Pivot(pose, new Vector2(0.5f, 0));
        if (Mathf.Abs(vel.x) > 0.6f) bunny.flipX = vel.x < 0;
        float stretch = Mathf.Clamp(vel.y / 90f, -0.06f, 0.1f) - squash * 0.12f;
        bunny.transform.localScale = new Vector3(bunnyK * (1 - stretch * 0.8f), bunnyK * (1 + stretch), 1);

        maxY = Mathf.Max(maxY, pos.y + 6f);
        int s = Mathf.FloorToInt(maxY * 10f / 3f);
        if (s != score) { score = s; scoreText.text = score.ToString(); }

        float targetCam = Mathf.Max(camY, pos.y + 1.5f);
        camY = Mathf.Lerp(camY, targetCam, 1 - Mathf.Exp(-8f * dt));
        cam.transform.position = new Vector3(0, camY, -10) + fx.ShakeOffset;
        clouds.localPosition = new Vector3(0, camY * 0.55f, 0);
        farLayer.localPosition = new Vector3(0, camY * 0.9f, 0);
        midLayer.localPosition = new Vector3(0, camY * 0.8f, 0);
        nearLayer.localPosition = new Vector3(0, camY * 0.65f, 0);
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

    float WrapDist(float dx)
    {
        float period = 2 * halfW + 2 * R;
        dx = Mathf.Repeat(dx + period / 2, period) - period / 2;
        return Mathf.Abs(dx);
    }

    Plat botPlat;   // the ledge the demo bot committed to at its last bounce

    float BotTarget()
    {
        if (botPlat != null && (botPlat.broken || !botPlat.t)) botPlat = null;
        if (botPlat != null && vel.y < 0 && pos.y - R < botPlat.t.localPosition.y + PH / 2 - 0.2f) botPlat = null;   // missed it
        if (botPlat == null && vel.y > 0)
        {
            // pick once per jump: the highest ledge we can still reach, not too far sideways
            float bestUp = float.MaxValue;
            foreach (var p in plats)
            {
                if (p.broken || p.kind == Kind.Crumble) continue;
                var pp = p.t.localPosition;
                float dy = pp.y + PH / 2 - (pos.y - R);
                float reach = vel.y * vel.y / (2 * G) - 0.4f;
                if (dy < 0.3f || dy > reach) continue;
                float sc = -dy + WrapDist(pp.x - pos.x) * 0.6f + (p.kind == Kind.Moving ? 0.8f : 0) - (p.kind == Kind.Spring ? 1.5f : 0);
                if (sc < bestUp) { bestUp = sc; botPlat = p; }
            }
        }
        if (botPlat != null) return botPlat.t.localPosition.x + (botPlat.kind == Kind.Spring ? 0.45f : 0);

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
            float sc = vel.y > 0 ? dy + WrapDist(pp.x - pos.x) * 0.15f : -dy * 0.5f + WrapDist(pp.x - pos.x) * 0.3f;
            if (p.kind == Kind.Spring) sc -= 1.5f;
            if (sc < bestScore) { bestScore = sc; best = p; }
        }
        if (best == null) return pos.x;
        return best.t.localPosition.x + (best.kind == Kind.Spring ? 0.45f : 0);
    }

    void Crumble(Plat p)
    {
        p.broken = true;
        Color c = Gfx.Hex("9AA0A6");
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
        var coil = s.GetComponentInChildren<SpriteRenderer>();
        coil.sprite = Art.Pivot("spring_out", new Vector2(0.5f, 0));
        fx.Tween(0.35f, k =>
        {
            if (!s) return;
            float e = Mathf.Sin(k * Mathf.PI * 3) * (1 - k);
            s.localScale = new Vector3(1, 1 + e * 0.3f, 1);
        }, () => { if (coil) coil.sprite = Art.Pivot("spring", new Vector2(0.5f, 0)); });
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
        // clear day for the first ~300 points, then a quick warm dusk (short, so no muddy in-between), purple, night
        float t = h < 90 ? 0 : h < 110 ? (h - 90) / 20f : h < 170 ? 1 + (h - 110) / 60f : Mathf.Min(3, 2 + (h - 170) / 70f);
        int i = Mathf.Min(2, Mathf.FloorToInt(t));
        float f = t - i;
        cam.backgroundColor = Color.Lerp(Sky[i], Sky[i + 1], f);
        Color tint = Color.Lerp(Tint[i], Tint[i + 1], f);
        foreach (var sr in scenery) sr.color = tint;
        float starA = Mathf.Clamp01(t - 1.4f);
        float time = Time.time;
        for (int k = 0; k < starList.Count; k++)
        {
            float tw = 0.65f + 0.35f * Mathf.Sin(time * 2f + k * 1.7f);
            starList[k].color = new Color(1, 1, 1, starA * tw);
        }
        foreach (var sr in clouds.GetComponentsInChildren<SpriteRenderer>()) sr.color = tint;
    }

    void GameOver()
    {
        over = true;
        bunny.sprite = Art.Pivot("bunny1_hurt", new Vector2(0.5f, 0));
        fx.Shake(cam.transform, 0.25f, 0.3f);
        bool record = GameHost.SubmitBest("hop", score);
        var canvas = scoreText.canvas.transform;
        var panel = new GameObject("Over", typeof(RectTransform));
        Ui.Rect(panel, canvas, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(800, 620));
        Ui.Board(panel.transform, Vector2.zero, new Vector2(800, 620));
        Ui.Title(panel.transform, record ? "NEW BEST!" : "YOU FELL!", 76, new Vector2(0.5f, 0.5f), new Vector2(0, 200), Ui.Cream, Ui.Ink);
        Ui.Title(panel.transform, score.ToString(), 150, new Vector2(0.5f, 0.5f), new Vector2(0, 60), Color.white, Ui.Ink);
        Ui.Title(panel.transform, "BEST " + GameHost.Best("hop"), 44, new Vector2(0.5f, 0.5f), new Vector2(0, -60), Ui.Cream, Ui.Ink);
        Ui.Btn(panel.transform, "PLAY AGAIN", new Vector2(0.5f, 0.5f), new Vector2(0, -180), new Vector2(520, 116),
            Gfx.Hex("F07B32"), Color.white, () => GameHost.I.Launch("hop"), 54);
        panel.transform.localScale = Vector3.zero;
        fx.Delay(0.35f, () => { if (panel) { panel.transform.localScale = Vector3.one; fx.Pop(panel.transform, 0.6f, 0.4f); } });
    }
}
