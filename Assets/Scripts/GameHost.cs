using UnityEngine;
using UnityEngine.EventSystems;

/// Entry point. Owns the camera and swaps between the menu and the mini games.
/// URL options (WebGL): ?game=tower|hop|sort jumps straight into a game, &demo=1 lets a bot play.
public class GameHost : MonoBehaviour
{
    public static GameHost I;
    public static bool Demo;

    public Material lit;
    public Camera cam;

    GameObject current;

    void Awake()
    {
        I = this;
        Application.targetFrameRate = 60;
        if (cam == null) cam = Camera.main;
        if (EventSystem.current == null)
        {
            var es = new GameObject("EventSystem");
            es.AddComponent<EventSystem>();
            es.AddComponent<StandaloneInputModule>();
        }
    }

    void Start()
    {
        Demo = Param("demo") == "1";
        string g = Param("game");
        if (!string.IsNullOrEmpty(g)) Launch(g);
        else ShowMenu();
    }

    public static string Param(string key)
    {
        string url = Application.absoluteURL ?? "";
        int q = url.IndexOf('?');
        if (q < 0) return null;
        foreach (var part in url.Substring(q + 1).Split('&', '#'))
        {
            var kv = part.Split('=');
            if (kv.Length == 2 && kv[0] == key) return kv[1];
        }
        return null;
    }

    public void ShowMenu()
    {
        ResetScene();
        current = new GameObject("Menu");
        current.AddComponent<Fx>();
        current.AddComponent<MenuScreen>();
    }

    public void Launch(string id)
    {
        ResetScene();
        current = new GameObject(id);
        current.AddComponent<Fx>();
        switch (id)
        {
            case "tower": current.AddComponent<TowerGame>(); break;
            case "hop": current.AddComponent<HopGame>(); break;
            case "sort": current.AddComponent<SortGame>(); break;
            default:
                Destroy(current);
                ShowMenu();
                break;
        }
    }

    void ResetScene()
    {
        if (current != null) Destroy(current);
        for (int i = cam.transform.childCount - 1; i >= 0; i--) Destroy(cam.transform.GetChild(i).gameObject);
        cam.transform.position = new Vector3(0, 0, -10);
        cam.transform.rotation = Quaternion.identity;
        cam.orthographic = true;
        cam.orthographicSize = 9.6f;
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.nearClipPlane = 0.1f;
        cam.farClipPlane = 200f;
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.5f, 0.5f, 0.5f);
    }

    /// Camera-attached vertical gradient. Bottom colour is the clear colour, top is a tinted fade sprite.
    public SpriteRenderer Backdrop(Color top, Color bottom, float distance = 100f)
    {
        cam.backgroundColor = bottom;
        var sr = Gfx.SR("Backdrop", cam.transform, Gfx.FadeDown(), top, -1000, new Vector3(0, 0, distance));
        float h = cam.orthographicSize * 2f * 1.6f, w = h * 2f;
        sr.transform.localScale = new Vector3(w / 0.04f, h / 2.56f, 1);
        return sr;
    }

    public void BackButton(Transform canvas)
    {
        // a little wooden sign instead of a floating pill
        var b = Ui.Btn(canvas, "MENU", new Vector2(0, 1), new Vector2(140, -100), new Vector2(210, 100),
            Ui.WoodLight, Ui.Cream, ShowMenu, 44);
        b.transform.parent.localRotation = Quaternion.Euler(0, 0, 3);
    }

    public static int Best(string id) => PlayerPrefs.GetInt("best_" + id, 0);

    public static bool SubmitBest(string id, int score)
    {
        if (score <= Best(id)) return false;
        PlayerPrefs.SetInt("best_" + id, score);
        PlayerPrefs.Save();
        return true;
    }
}
