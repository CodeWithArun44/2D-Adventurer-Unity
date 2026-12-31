using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class StartMenu : MonoBehaviour
{
    static StartMenu current;
    Font font;
    RectTransform title, play;
    Behaviour playerControl;
    bool ready, closing;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatic() { current = null; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    public static void Show()
    {
        if (current != null) return;
        var go = new GameObject("StartMenu", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        DontDestroyOnLoad(go);
        current = go.AddComponent<StartMenu>();
        current.Build();
    }

    void Build()
    {
        var canvas = GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 32000;

        var scaler = GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        font = Resources.Load<Font>("MenuFont");
        if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        var sky = Box("Sky", transform, new Color32(110, 198, 255, 255), Vector2.zero, Vector2.zero);
        sky.anchorMin = Vector2.zero;
        sky.anchorMax = Vector2.one;

        Cloud(-680, 300); Cloud(640, 340); Cloud(-260, -340); Cloud(720, -260);

        // Title is created before the button so it starts behind it
        title = Label("2d-Adventurer", transform, 150, new Color32(60, 225, 100, 255), new Vector2(1700, 220));
        title.gameObject.AddComponent<Outline>().effectDistance = new Vector2(6, -6);

        play = MakeButton("PLAY", new Color32(255, 215, 60, 255), new Color32(80, 45, 10, 255),
            new Vector2(420, 130), 70, Play);
        var controls = MakeButton("CONTROLS", new Color32(55, 120, 220, 255), Color.white,
            new Vector2(360, 85), 40, null);
        var quit = MakeButton("QUIT", new Color32(55, 120, 220, 255), Color.white,
            new Vector2(360, 85), 40, Quit);

        controls.anchoredPosition = new Vector2(0, -170);
        quit.anchoredPosition = new Vector2(0, -275);

        var help = Label("Move: A/D    Jump: Space    Fireball: J / Click\nDash: Shift    Shield: Q    Pause: Esc",
            transform, 34, Color.white, new Vector2(1700, 120));
        help.anchoredPosition = new Vector2(0, -420);
        help.gameObject.SetActive(false);
        controls.GetComponent<Button>().onClick.AddListener(() => help.gameObject.SetActive(!help.gameObject.activeSelf));
    }

    IEnumerator Start()
    {
        play.anchoredPosition = new Vector2(-1400, -30);
        title.anchoredPosition = new Vector2(0, -30);
        title.localScale = Vector3.zero;

        // 1. Play button slides in from the left
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.8f)
        {
            float u = t - 1;
            float eased = 1 + 2.7f * u * u * u + 1.7f * u * u;
            play.anchoredPosition = new Vector2(Mathf.LerpUnclamped(-1400, 0, eased), -30);
            yield return null;
        }
        play.anchoredPosition = new Vector2(0, -30);

        // 2. Title jumps up from behind the button
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.7f)
        {
            title.anchoredPosition = new Vector2(0, Mathf.Lerp(-30, 220, t) + Mathf.Sin(t * Mathf.PI) * 180);
            title.localScale = Vector3.one * Mathf.Lerp(0.3f, 1, t);
            yield return null;
        }

        // 3. Small squash on landing
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / 0.25f)
        {
            float s = Mathf.Sin(t * Mathf.PI) * 0.15f;
            title.localScale = new Vector3(1 + s, 1 - s, 1);
            yield return null;
        }

        title.localScale = Vector3.one;
        ready = true;
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(play.gameObject);
    }

    void Update()
    {
        if (closing) return;

        Time.timeScale = 0f; // keeps the game paused behind the menu
        LockPlayer();
        if (EventSystem.current == null) CreateEventSystem();

        if (!ready) return;
        title.anchoredPosition = new Vector2(0, 220 + Mathf.Sin(Time.unscaledTime * 2) * 10);
        play.localScale = Vector3.one * (1 + Mathf.Sin(Time.unscaledTime * 4) * 0.04f);
    }

    // Stops the player reading clicks while the menu is open
    void LockPlayer()
    {
        if (playerControl == null)
        {
            var player = GameObject.FindWithTag("Player");
            if (player != null) playerControl = player.GetComponent("PlayerController") as Behaviour;
        }
        if (playerControl != null) playerControl.enabled = false;
    }

    static void CreateEventSystem()
    {
        var go = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM
        go.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>().AssignDefaultActions();
#else
        go.AddComponent<StandaloneInputModule>();
#endif
    }

    void Play()
    {
        if (closing) return;
        closing = true;
        StartCoroutine(CloseMenu());
    }

    IEnumerator CloseMenu()
    {
        GetComponent<Canvas>().enabled = false;
        Time.timeScale = 1f;

        // Wait until the PLAY click is over before the player can act
        yield return null;
        yield return null;

        if (playerControl != null) playerControl.enabled = true;
        current = null;
        Destroy(gameObject);
    }

    void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void Cloud(float x, float y)
    {
        var white = new Color32(225, 242, 255, 255);
        Box("Cloud", transform, white, new Vector2(x, y), new Vector2(230, 55));
        Box("CloudTop", transform, white, new Vector2(x - 20, y + 40), new Vector2(120, 45));
    }

    static RectTransform Box(string name, Transform parent, Color color, Vector2 position, Vector2 size)
    {
        var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
        rect.gameObject.AddComponent<Image>().color = color;
        return rect;
    }

    RectTransform Label(string value, Transform parent, int size, Color color, Vector2 box)
    {
        var rect = new GameObject("Text", typeof(RectTransform)).GetComponent<RectTransform>();
        rect.SetParent(parent, false);
        rect.sizeDelta = box;
        var text = rect.gameObject.AddComponent<Text>();
        text.text = value;
        text.font = font;
        text.fontSize = size;
        text.fontStyle = FontStyle.Bold;
        text.color = color;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.raycastTarget = false;
        return rect;
    }

    RectTransform MakeButton(string value, Color back, Color textColor, Vector2 size, int fontSize,
        UnityEngine.Events.UnityAction action)
    {
        var rect = Box(value, transform, back, Vector2.zero, size);
        var button = rect.gameObject.AddComponent<Button>();
        if (action != null) button.onClick.AddListener(action);
        Label(value, rect, fontSize, textColor, size);
        return rect;
    }
}