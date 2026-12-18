using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// Lightweight sprite particle bursts + small tween helpers. One instance per game root.
public class Fx : MonoBehaviour
{
    class P
    {
        public SpriteRenderer sr;
        public Vector3 v;
        public float life, max, size, spin, gravity;
    }

    readonly List<P> live = new List<P>();
    readonly Stack<SpriteRenderer> pool = new Stack<SpriteRenderer>();
    Transform shakeTarget;
    float shakeTime, shakeAmp;
    Vector3 shakeBase;

    public void Burst(Vector3 pos, Color c, int n, float speed, float size, int order, float gravity = -18f, bool squares = false)
    {
        for (int i = 0; i < n; i++)
        {
            SpriteRenderer sr = pool.Count > 0 ? pool.Pop() : null;
            if (sr == null)
            {
                sr = Gfx.SR("p", transform, null, Color.white, order, Vector3.zero);
            }
            sr.gameObject.SetActive(true);
            sr.sprite = squares ? Gfx.Rounded(6) : Gfx.Circle(64);
            sr.drawMode = SpriteDrawMode.Simple;
            sr.sortingOrder = order;
            float h, s, vv;
            Color.RGBToHSV(c, out h, out s, out vv);
            var col = Color.HSVToRGB(Mathf.Repeat(h + Random.Range(-0.03f, 0.03f), 1), s, Mathf.Clamp01(vv * Random.Range(0.85f, 1.15f)));
            sr.color = col;
            sr.transform.position = pos;
            float ang = Random.Range(0f, Mathf.PI * 2);
            float sp = speed * Random.Range(0.35f, 1f);
            var p = new P
            {
                sr = sr,
                v = new Vector3(Mathf.Cos(ang), Mathf.Sin(ang) * 0.8f + 0.5f, 0) * sp,
                max = Random.Range(0.5f, 0.95f),
                size = size * Random.Range(0.6f, 1.2f),
                spin = Random.Range(-540f, 540f),
                gravity = gravity
            };
            p.life = p.max;
            live.Add(p);
        }
    }

    public void Shake(Transform t, float amp, float time)
    {
        if (shakeTarget != t || shakeTime <= 0) shakeBase = t.localPosition;
        shakeTarget = t;
        shakeAmp = amp;
        shakeTime = time;
    }

    public Vector3 ShakeOffset { get; private set; }

    void Update()
    {
        float dt = Time.deltaTime;
        for (int i = live.Count - 1; i >= 0; i--)
        {
            var p = live[i];
            p.life -= dt;
            if (p.life <= 0)
            {
                p.sr.gameObject.SetActive(false);
                pool.Push(p.sr);
                live.RemoveAt(i);
                continue;
            }
            p.v.y += p.gravity * dt;
            p.v *= 1f - 1.5f * dt;
            p.sr.transform.position += p.v * dt;
            p.sr.transform.Rotate(0, 0, p.spin * dt);
            float k = p.life / p.max;
            p.sr.transform.localScale = Vector3.one * p.size * Mathf.Sqrt(k);
            var c = p.sr.color;
            c.a = Mathf.Clamp01(k * 2f);
            p.sr.color = c;
        }

        if (shakeTime > 0)
        {
            shakeTime -= dt;
            float a = shakeAmp * Mathf.Clamp01(shakeTime * 4);
            ShakeOffset = new Vector3(Random.Range(-a, a), Random.Range(-a, a), 0);
        }
        else ShakeOffset = Vector3.zero;
    }

    // ---------- tweens ----------
    public static float EaseOutBack(float t)
    {
        const float c1 = 1.70158f, c3 = c1 + 1;
        return 1 + c3 * Mathf.Pow(t - 1, 3) + c1 * Mathf.Pow(t - 1, 2);
    }

    public static float EaseOutCubic(float t) => 1 - Mathf.Pow(1 - t, 3);
    public static float EaseInOut(float t) => t < 0.5f ? 4 * t * t * t : 1 - Mathf.Pow(-2 * t + 2, 3) / 2;

    public Coroutine Tween(float dur, System.Action<float> step, System.Action done = null)
    {
        return StartCoroutine(TweenCo(dur, step, done));
    }

    IEnumerator TweenCo(float dur, System.Action<float> step, System.Action done)
    {
        float t = 0;
        while (t < dur)
        {
            step(t / dur);
            yield return null;
            t += Time.deltaTime;
        }
        step(1);
        done?.Invoke();
    }

    public void Pop(Transform t, float from = 0.6f, float dur = 0.35f)
    {
        if (t == null) return;
        Vector3 target = t.localScale;
        Tween(dur, k => { if (t) t.localScale = target * Mathf.LerpUnclamped(from, 1, EaseOutBack(k)); });
    }

    public void Delay(float s, System.Action a)
    {
        StartCoroutine(DelayCo(s, a));
    }

    IEnumerator DelayCo(float s, System.Action a)
    {
        yield return new WaitForSeconds(s);
        a();
    }
}
