using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Builds and drives the scavenger-hunt UI (title, HUD, end screens).
/// All copy is English.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Title")]
    public string titleText = "Meow's Fountain Scavenger";
    [TextArea(3, 6)]
    public string descriptionTemplate =
        "You are a curious Tuxedo Cat visiting HKU Chong Yuet Ming Fountain.\n" +
        "Find {0} hidden item(s) within 5 minutes.";

    Canvas _canvas;
    GameObject _titlePanel;
    GameObject _hudPanel;
    GameObject _endPanel;
    Text _titleDescription;
    Text _promptText;
    Text _progressText;
    Text _timerText;
    Text _endTitle;
    Text _endSubtitle;
    Button _startButton;
    Button _restartButton;
    int _requiredCount = 1;
    bool _showTitle;
    bool _showHud;
    bool _showEnd;
    bool _endIsWin;
    int _endFound;
    int _endTotal;
    string _promptMessage = "";
    bool _promptVisible;
    string _progressMessage = "Found: 0/1";
    string _timerMessage = "5:00";

    public bool IsTitleVisible => _showTitle;

    public void BuildIfNeeded()
    {
        if (_canvas != null)
            return;

        try
        {
            BuildCanvasUi();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[GameHUD] uGUI build failed, using fallback OnGUI. " + ex.Message);
            _canvas = null;
        }
    }

    void BuildCanvasUi()
    {
        Font font = ResolveUiFont();

        GameObject canvasGo = new GameObject("GameCanvas");
        canvasGo.transform.SetParent(transform, false);
        _canvas = canvasGo.AddComponent<Canvas>();
        _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        _canvas.sortingOrder = 500;
        canvasGo.AddComponent<CanvasScaler>();
        canvasGo.AddComponent<GraphicRaycaster>();

        CanvasScaler scaler = canvasGo.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        EnsureEventSystem();

        // Button first so a font failure on labels cannot block Start.
        _titlePanel = CreatePanel(canvasGo.transform, "TitlePanel", new Color(0.05f, 0.07f, 0.1f, 0.82f));
        StretchFull(_titlePanel.GetComponent<RectTransform>());

        _startButton = CreateButton(
            _titlePanel.transform,
            "StartButton",
            "START",
            new Vector2(0.5f, 0.28f),
            new Vector2(320, 90),
            font);
        _startButton.onClick.AddListener(InvokeStart);

        Text title = CreateText(_titlePanel.transform, "Title", titleText, 56, TextAnchor.MiddleCenter, FontStyle.Bold, font);
        RectTransform titleRt = title.GetComponent<RectTransform>();
        titleRt.anchorMin = new Vector2(0.08f, 0.64f);
        titleRt.anchorMax = new Vector2(0.92f, 0.86f);
        titleRt.offsetMin = Vector2.zero;
        titleRt.offsetMax = Vector2.zero;
        title.color = Color.white;

        _titleDescription = CreateText(_titlePanel.transform, "Description", "", 26, TextAnchor.MiddleCenter, FontStyle.Normal, font);
        RectTransform descRt = _titleDescription.GetComponent<RectTransform>();
        descRt.anchorMin = new Vector2(0.14f, 0.40f);
        descRt.anchorMax = new Vector2(0.86f, 0.62f);
        descRt.offsetMin = Vector2.zero;
        descRt.offsetMax = Vector2.zero;
        _titleDescription.color = new Color(0.92f, 0.93f, 0.95f, 1f);
        _titleDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
        _titleDescription.verticalOverflow = VerticalWrapMode.Overflow;

        Text hint = CreateText(
            _titlePanel.transform,
            "StartHint",
            "Click START or press Enter",
            22,
            TextAnchor.MiddleCenter,
            FontStyle.Normal,
            font);
        RectTransform hintRt = hint.GetComponent<RectTransform>();
        hintRt.anchorMin = new Vector2(0.2f, 0.16f);
        hintRt.anchorMax = new Vector2(0.8f, 0.24f);
        hintRt.offsetMin = Vector2.zero;
        hintRt.offsetMax = Vector2.zero;
        hint.color = new Color(0.85f, 0.88f, 0.9f, 1f);

        _hudPanel = CreatePanel(canvasGo.transform, "HudPanel", new Color(0, 0, 0, 0));
        StretchFull(_hudPanel.GetComponent<RectTransform>());
        _hudPanel.SetActive(false);

        _promptText = CreateText(_hudPanel.transform, "SpacePrompt", "Press SPACE to find the item", 30, TextAnchor.UpperLeft, FontStyle.Bold, font);
        SetAnchors(_promptText.GetComponent<RectTransform>(), 0.02f, 0.82f, 0.48f, 0.98f);
        _promptText.color = new Color(1f, 0.95f, 0.55f, 1f);
        _promptText.gameObject.SetActive(false);

        _progressText = CreateText(_hudPanel.transform, "Progress", "Found: 0/1", 28, TextAnchor.UpperRight, FontStyle.Bold, font);
        SetAnchors(_progressText.GetComponent<RectTransform>(), 0.55f, 0.9f, 0.98f, 0.98f);
        _progressText.color = Color.white;

        _timerText = CreateText(_hudPanel.transform, "Timer", "5:00", 28, TextAnchor.UpperCenter, FontStyle.Bold, font);
        SetAnchors(_timerText.GetComponent<RectTransform>(), 0.35f, 0.9f, 0.65f, 0.98f);
        _timerText.color = Color.white;

        _endPanel = CreatePanel(canvasGo.transform, "EndPanel", new Color(0.04f, 0.05f, 0.08f, 0.85f));
        StretchFull(_endPanel.GetComponent<RectTransform>());
        _endPanel.SetActive(false);

        _endTitle = CreateText(_endPanel.transform, "EndTitle", "WIN", 84, TextAnchor.MiddleCenter, FontStyle.Bold, font);
        SetAnchors(_endTitle.GetComponent<RectTransform>(), 0.1f, 0.5f, 0.9f, 0.72f);
        _endTitle.color = Color.white;

        _endSubtitle = CreateText(_endPanel.transform, "EndSubtitle", "", 30, TextAnchor.MiddleCenter, FontStyle.Normal, font);
        SetAnchors(_endSubtitle.GetComponent<RectTransform>(), 0.15f, 0.38f, 0.85f, 0.5f);
        _endSubtitle.color = new Color(0.9f, 0.9f, 0.92f, 1f);

        _restartButton = CreateButton(
            _endPanel.transform,
            "RestartButton",
            "PLAY AGAIN",
            new Vector2(0.5f, 0.25f),
            new Vector2(300, 80),
            font);
        _restartButton.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RestartGame();
        });
    }

    void Update()
    {
        if (_showTitle &&
            (Input.GetKeyDown(KeyCode.Return) ||
             Input.GetKeyDown(KeyCode.KeypadEnter) ||
             Input.GetKeyDown(KeyCode.Space)))
        {
            InvokeStart();
        }
    }

    void OnGUI()
    {
        // Reliable fallback if uGUI canvas failed to build.
        if (_canvas != null)
            return;

        float w = Screen.width;
        float h = Screen.height;

        if (_showTitle)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.75f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(42 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold,
                wordWrap = true
            };
            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(22 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };

            GUI.Label(new Rect(w * 0.1f, h * 0.18f, w * 0.8f, h * 0.16f), titleText, titleStyle);
            GUI.Label(
                new Rect(w * 0.15f, h * 0.36f, w * 0.7f, h * 0.22f),
                string.Format(descriptionTemplate, Mathf.Max(1, _requiredCount)),
                bodyStyle);

            float bw = Mathf.Min(360f, w * 0.4f);
            float bh = Mathf.Max(64f, h * 0.08f);
            Rect btn = new Rect((w - bw) * 0.5f, h * 0.66f, bw, bh);
            GUI.backgroundColor = new Color(0.2f, 0.75f, 0.45f, 1f);
            if (GUI.Button(btn, "START"))
                InvokeStart();
            GUI.backgroundColor = Color.white;

            GUIStyle hint = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(18 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter
            };
            GUI.Label(new Rect(0, h * 0.78f, w, 40f), "or press Enter / Space", hint);
        }
        else if (_showHud)
        {
            GUIStyle hudStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(24 * (h / 1080f)),
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(w * 0.55f, 16f, w * 0.43f, 40f), _progressMessage, hudStyle);
            GUI.Label(new Rect(w * 0.35f, 16f, w * 0.3f, 40f), _timerMessage, new GUIStyle(hudStyle)
            {
                alignment = TextAnchor.UpperCenter
            });
            if (_promptVisible)
            {
                GUI.color = new Color(1f, 0.95f, 0.55f, 1f);
                GUI.Label(new Rect(16f, 16f, w * 0.45f, 50f), _promptMessage, hudStyle);
                GUI.color = Color.white;
            }
        }
        else if (_showEnd)
        {
            GUI.color = new Color(0f, 0f, 0f, 0.8f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(64 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter,
                fontStyle = FontStyle.Bold
            };
            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = Mathf.RoundToInt(24 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter
            };

            string title = _endIsWin ? "WIN" : "Time's Up";
            GUI.Label(new Rect(0, h * 0.28f, w, h * 0.16f), title, titleStyle);
            string sub = _endIsWin
                ? "You found " + _endFound + "/" + _endTotal + " item(s)!"
                : "Found " + _endFound + "/" + _endTotal + ". Try again!";
            GUI.Label(new Rect(w * 0.1f, h * 0.46f, w * 0.8f, 50f), sub, bodyStyle);

            float bw = Mathf.Min(360f, w * 0.4f);
            float bh = Mathf.Max(64f, h * 0.08f);
            if (GUI.Button(new Rect((w - bw) * 0.5f, h * 0.62f, bw, bh), "PLAY AGAIN"))
            {
                if (GameManager.Instance != null)
                    GameManager.Instance.RestartGame();
            }
        }
    }

    public void ShowTitle(int requiredCount)
    {
        _requiredCount = Mathf.Max(1, requiredCount);
        _showTitle = true;
        _showHud = false;
        _showEnd = false;
        BuildIfNeeded();
        if (_titleDescription != null)
            _titleDescription.text = string.Format(descriptionTemplate, _requiredCount);
        if (_titlePanel != null)
            _titlePanel.SetActive(true);
        if (_hudPanel != null)
            _hudPanel.SetActive(false);
        if (_endPanel != null)
            _endPanel.SetActive(false);
        SetPrompt(false, null);
    }

    public void ShowPlayingHud()
    {
        _showTitle = false;
        _showHud = true;
        _showEnd = false;
        BuildIfNeeded();
        if (_titlePanel != null)
            _titlePanel.SetActive(false);
        if (_endPanel != null)
            _endPanel.SetActive(false);
        if (_hudPanel != null)
            _hudPanel.SetActive(true);
    }

    public void SetPrompt(bool visible, FindableItem item)
    {
        _promptVisible = visible;
        _promptMessage = visible ? "Press SPACE to find the item" : "";

        if (_promptText == null)
            return;
        _promptText.gameObject.SetActive(visible);
        if (visible)
            _promptText.text = _promptMessage;
    }

    public void SetProgress(int found, int total)
    {
        _progressMessage = "Found: " + found + "/" + total;
        if (_progressText != null)
            _progressText.text = _progressMessage;
    }

    public void SetTimer(float secondsRemaining)
    {
        secondsRemaining = Mathf.Max(0f, secondsRemaining);
        int total = Mathf.CeilToInt(secondsRemaining);
        int m = total / 60;
        int s = total % 60;
        _timerMessage = string.Format("{0}:{1:00}", m, s);
        if (_timerText == null)
            return;
        _timerText.text = _timerMessage;
        _timerText.color = secondsRemaining <= 30f
            ? new Color(1f, 0.45f, 0.4f, 1f)
            : Color.white;
    }

    public void ShowWin(int found, int total)
    {
        _showTitle = false;
        _showHud = false;
        _showEnd = true;
        _endIsWin = true;
        _endFound = found;
        _endTotal = total;
        BuildIfNeeded();
        if (_titlePanel != null)
            _titlePanel.SetActive(false);
        if (_hudPanel != null)
            _hudPanel.SetActive(false);
        if (_endPanel != null)
            _endPanel.SetActive(true);
        if (_endTitle != null)
        {
            _endTitle.text = "WIN";
            _endTitle.color = new Color(0.55f, 0.95f, 0.65f, 1f);
        }
        if (_endSubtitle != null)
            _endSubtitle.text = "You found " + found + "/" + total + " item(s)!";
    }

    public void ShowTimesUp(int found, int total)
    {
        _showTitle = false;
        _showHud = false;
        _showEnd = true;
        _endIsWin = false;
        _endFound = found;
        _endTotal = total;
        BuildIfNeeded();
        if (_titlePanel != null)
            _titlePanel.SetActive(false);
        if (_hudPanel != null)
            _hudPanel.SetActive(false);
        if (_endPanel != null)
            _endPanel.SetActive(true);
        if (_endTitle != null)
        {
            _endTitle.text = "Time's Up";
            _endTitle.color = new Color(1f, 0.75f, 0.45f, 1f);
        }
        if (_endSubtitle != null)
            _endSubtitle.text = "Found " + found + "/" + total + ". Try again!";
    }

    void InvokeStart()
    {
        if (GameManager.Instance != null)
            GameManager.Instance.OnStartPressed();
    }

    static void EnsureEventSystem()
    {
        if (Object.FindObjectOfType<UnityEngine.EventSystems.EventSystem>() != null)
            return;
        new GameObject(
            "EventSystem",
            typeof(UnityEngine.EventSystems.EventSystem),
            typeof(UnityEngine.EventSystems.StandaloneInputModule));
    }

    static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        StretchFull(rt);
        go.AddComponent<CanvasRenderer>();
        Image img = go.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = color.a > 0.01f;
        return go;
    }

    static Text CreateText(
        Transform parent,
        string name,
        string content,
        int size,
        TextAnchor anchor,
        FontStyle style,
        Font font)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<RectTransform>();
        go.AddComponent<CanvasRenderer>();
        Text text = go.AddComponent<Text>();
        text.text = content;
        text.fontSize = size;
        text.alignment = anchor;
        text.fontStyle = style;
        text.color = Color.white;
        text.raycastTarget = false;
        if (font != null)
            text.font = font;
        return text;
    }

    static Font ResolveUiFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        if (font == null)
            font = Font.CreateDynamicFontFromOSFont("Helvetica", 16);
        return font;
    }

    static Button CreateButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchorCenter,
        Vector2 size,
        Font font)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.anchorMin = anchorCenter;
        rt.anchorMax = anchorCenter;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        go.AddComponent<CanvasRenderer>();

        Image img = go.AddComponent<Image>();
        img.color = new Color(0.15f, 0.78f, 0.48f, 1f);
        img.raycastTarget = true;

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 1f, 0.95f, 1f);
        colors.pressedColor = new Color(0.75f, 0.85f, 0.8f, 1f);
        btn.colors = colors;

        Text text = CreateText(go.transform, "Label", label, 36, TextAnchor.MiddleCenter, FontStyle.Bold, font);
        StretchFull(text.GetComponent<RectTransform>());
        text.color = Color.white;
        text.raycastTarget = false;

        return btn;
    }

    static void StretchFull(RectTransform rt)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }

    static void SetAnchors(RectTransform rt, float xMin, float yMin, float xMax, float yMax)
    {
        rt.anchorMin = new Vector2(xMin, yMin);
        rt.anchorMax = new Vector2(xMax, yMax);
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
    }
}
