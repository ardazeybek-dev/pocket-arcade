using UnityEngine;
using UnityEngine.UI;

public class MenuScreen : MonoBehaviour
{
    Fx fx;
    Transform floaters;
    readonly System.Collections.Generic.List<Vector3> floatVel = new System.Collections.Generic.List<Vector3>();

    void Start()
    {
        fx = GetComponent<Fx>();
        var host = GameHost.I;
        host.Backdrop(Gfx.Hex("FFB35C"), Gfx.Hex("E8473F"));

        // drifting glossy balls behind the UI give the flat menu some depth
        floaters = new GameObject("Floaters").transform;
        floaters.SetParent(transform, false);
        Color[] cols = { Gfx.Hex("FFD166"), Gfx.Hex("06D6A0"), Gfx.Hex("118AB2"), Gfx.Hex("FF7A59"), Gfx.Hex("FFFFFF") };
        for (int i = 0; i < 14; i++)
        {
            float depth = Random.Range(0.35f, 1f);
            var sr = Gfx.SR("f", floaters, Gfx.Ball(cols[i % cols.Length]), new Color(1, 1, 1, 0.35f + 0.5f * depth), -500 + (int)(depth * 100),
                new Vector3(Random.Range(-6f, 6f), Random.Range(-10f, 10f), 0));
            sr.transform.localScale = Vector3.one * Random.Range(0.6f, 2.2f) * depth;
            floatVel.Add(new Vector3(Random.Range(-0.2f, 0.2f), Random.Range(0.25f, 0.8f) * depth, 0));
        }

        var canvas = Ui.MakeCanvas(transform).transform;
        var title = Ui.Label(canvas, "POCKET\nARCADE", 150, new Vector2(0.5f, 1), new Vector2(0, -330), Color.white);
        title.lineSpacing = 0.85f;
        title.rectTransform.sizeDelta = new Vector2(1000, 420);
        title.GetComponent<Shadow>().effectDistance = new Vector2(0, -10);
        Ui.Label(canvas, "Three small games, built in Unity", 42, new Vector2(0.5f, 1), new Vector2(0, -590),
            new Color(1, 1, 1, 0.9f), TextAnchor.MiddleCenter, 1000, false);

        Card(canvas, 0, "Tower Drop", "Stack the blocks as high as you can", "tower", Gfx.Hex("FF7A59"), 170);
        Card(canvas, 1, "Sky Hop", "Bounce up through the clouds", "hop", Gfx.Hex("3E9BFF"), -140);
        Card(canvas, 2, "Ball Sort", "Sort the colours, one tube each", "sort", Gfx.Hex("2FB67C"), -450);

        Ui.Label(canvas, "tap a game to play", 34, new Vector2(0.5f, 0), new Vector2(0, 110), new Color(1, 1, 1, 0.75f),
            TextAnchor.MiddleCenter, 1000, false);
    }

    void Card(Transform canvas, int index, string name, string desc, string id, Color accent, float y)
    {
        var anchor = new Vector2(0.5f, 0.5f);
        var size = new Vector2(900, 270);
        var holder = new GameObject("Card " + id, typeof(RectTransform));
        var rt = Ui.Rect(holder, canvas, anchor, new Vector2(0, y), size);

        Ui.DropShadow(holder.transform, anchor, Vector2.zero, size, 0.28f);
        var bg = Ui.Panel(holder.transform, anchor, Vector2.zero, size, Color.white, 40);
        var btn = bg.gameObject.AddComponent<Button>();
        btn.onClick.AddListener(() => GameHost.I.Launch(id));
        var colors = btn.colors;
        colors.pressedColor = new Color(0.9f, 0.9f, 0.9f);
        btn.colors = colors;

        var icon = Ui.Panel(bg.transform, new Vector2(0, 0.5f), new Vector2(150, 0), new Vector2(210, 210), accent, 34);
        icon.raycastTarget = false;
        BuildIcon(icon.transform, id);

        var t = Ui.Label(bg.transform, name, 64, new Vector2(0, 0.5f), new Vector2(300 + 250, 40), Gfx.Hex("2b1f18"), TextAnchor.MiddleLeft, 500);
        t.GetComponent<Shadow>().enabled = false;
        var d = Ui.Label(bg.transform, desc, 34, new Vector2(0, 0.5f), new Vector2(300 + 250, -30), Gfx.Hex("7a6a60"), TextAnchor.MiddleLeft, 500, false);
        d.GetComponent<Shadow>().enabled = false;
        int best = GameHost.Best(id);
        string bestText = id == "sort" ? "LEVEL " + Mathf.Max(1, PlayerPrefs.GetInt("sort_level", 1)) : (best > 0 ? "BEST " + best : "NEW");
        var b = Ui.Label(bg.transform, bestText, 30, new Vector2(0, 0.5f), new Vector2(300 + 250, -85), accent, TextAnchor.MiddleLeft, 500);
        b.GetComponent<Shadow>().enabled = false;

        // staggered pop-in
        rt.localScale = Vector3.zero;
        fx.Delay(0.08f + index * 0.09f, () => { rt.localScale = Vector3.one; fx.Pop(rt, 0.5f, 0.45f); });
    }

    static Image IconPart(Transform parent, Sprite sprite, Vector2 pos, Vector2 size, Color c, bool sliced)
    {
        var go = new GameObject("i", typeof(RectTransform));
        Ui.Rect(go, parent, new Vector2(0.5f, 0.5f), pos, size);
        var img = go.AddComponent<Image>();
        img.sprite = sprite;
        img.color = c;
        img.raycastTarget = false;
        if (sliced) img.type = Image.Type.Sliced;
        return img;
    }

    static void BuildIcon(Transform icon, string id)
    {
        if (id == "tower")
        {
            Color[] c = { Gfx.Hex("FFE3B3"), Gfx.Hex("FFC58A"), Gfx.Hex("FFA766") };
            for (int i = 0; i < 3; i++)
                IconPart(icon, Gfx.Rounded(10), new Vector2((i - 1) * 6, -55 + i * 46), new Vector2(140 - i * 22, 40), c[i], true);
        }
        else if (id == "hop")
        {
            IconPart(icon, Gfx.Rounded(10), new Vector2(0, -62), new Vector2(130, 26), Gfx.Hex("8EE07A"), true);
            IconPart(icon, Gfx.Ball(Gfx.Hex("FF8A3D")), new Vector2(0, 12), new Vector2(110, 110), Color.white, false);
            IconPart(icon, Gfx.Circle(), new Vector2(-18, 24), new Vector2(30, 30), Color.white, false);
            IconPart(icon, Gfx.Circle(), new Vector2(18, 24), new Vector2(30, 30), Color.white, false);
            IconPart(icon, Gfx.Circle(), new Vector2(-15, 24), new Vector2(14, 14), Gfx.Hex("2b1f18"), false);
            IconPart(icon, Gfx.Circle(), new Vector2(21, 24), new Vector2(14, 14), Gfx.Hex("2b1f18"), false);
        }
        else
        {
            IconPart(icon, Gfx.Tube(), new Vector2(0, 0), new Vector2(72, 176), new Color(1, 1, 1, 0.95f), false);
            Color[] c = { Gfx.Hex("FFD166"), Gfx.Hex("EF476F"), Gfx.Hex("118AB2") };
            for (int i = 0; i < 3; i++)
                IconPart(icon, Gfx.Ball(c[i]), new Vector2(0, -60 + i * 46), new Vector2(50, 50), Color.white, false);
        }
    }

    void Update()
    {
        if (floaters == null) return;
        int i = 0;
        foreach (Transform t in floaters)
        {
            var p = t.localPosition + floatVel[i] * Time.deltaTime;
            if (p.y > 12) p = new Vector3(Random.Range(-6f, 6f), -12, 0);
            t.localPosition = p;
            i++;
        }
    }
}
