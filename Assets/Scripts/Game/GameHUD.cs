using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Scavenger-hunt UI: custom title logo + Pastel Pop panels/buttons
/// (https://nibstudio.itch.io/pastel-pop-ui-kit), with Kenney fallbacks.
/// </summary>
public class GameHUD : MonoBehaviour
{
    [Header("Title")]
    public string titleText = "Meow's Fountain Scavenger";
    [TextArea(3, 6)]
    public string descriptionTemplate =
        "You are a curious Tuxedo Cat visiting HKU Chong Yuet Ming Fountain.\n" +
        "Find {0} hidden item(s) within 5 minutes.";
    [TextArea(2, 4)]
    public string controlsHint =
        "Move with WASD · Look with Arrow Keys · Press SPACE to find items";
    [Tooltip("Seconds for title logo / panel / START to fade out after Start.")]
    public float titleFadeOutSeconds = 0.55f;
    [Tooltip("FPS for the transparent win celebration clip (Resources/UI/WinFx).")]
    public float winFxFps = 20f;
    [Tooltip("Loop the win FX while the WIN panel stays open.")]
    public bool winFxLoop = true;

    Canvas _canvas;
    GameObject _titlePanel;
    CanvasGroup _titleCanvasGroup;
    GameObject _hudPanel;
    GameObject _endPanel;
    Image _winFxImage;
    Sprite[] _winFxFrames;
    Coroutine _winFxCoroutine;
    Text _titleDescription;
    Text _promptText;
    Text _progressText;
    Text _timerText;
    Text _endTitle;
    Text _endSubtitle;
    Button _startButton;
    Button _restartButton;
    Font _titleFont;
    Font _bodyFont;
    Sprite _titleLogo;
    Sprite _btnPrimary;
    Sprite _btnPrimaryHover;
    Sprite _btnPrimaryPressed;
    Sprite _btnSecondary;
    Sprite _btnRestart;
    Sprite _btnRestartHover;
    Sprite _btnRestartPressed;
    Sprite _panelMain;
    Sprite _panelPopup;
    Sprite _chipHud;
    Sprite _chipTimer;
    Sprite _chipProgress;
    // legacy Kenney names kept as soft fallbacks
    Sprite _btnGreen;
    Sprite _btnBlue;
    Sprite _btnYellow;
    Sprite _panelGrey;
    int _requiredCount = 1;
    bool _showTitle;
    bool _showHud;
    bool _showEnd;
    bool _titleFadingOut;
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
            LoadStyleAssets();
            BuildCanvasUi();
        }
        catch (System.Exception ex)
        {
            Debug.LogWarning("[GameHUD] uGUI build failed, using fallback OnGUI. " + ex.Message);
            _canvas = null;
        }
    }

    void LoadStyleAssets()
    {
        _titleFont = Resources.Load<Font>("UI/Fonts/TitanOne-Regular");
        _bodyFont = Resources.Load<Font>("UI/Fonts/Baloo2-Variable");
        if (_bodyFont == null)
            _bodyFont = Resources.Load<Font>("UI/Fonts/Kenney Future");
        if (_titleFont == null)
            _titleFont = ResolveFallbackFont();
        if (_bodyFont == null)
            _bodyFont = _titleFont;

        _titleLogo = LoadUiSprite("UI/Title/MeowsFountainScavenger_Title");

        // Pastel Pop — blue intro panel, yellow START, coral PLAY AGAIN.
        // nine_slice_px in metadata is [L,T,R,B]; Unity border is (L,B,R,T).
        Vector4 modalBorder = new Vector4(26f, 26f, 26f, 60f);
        Vector4 ctaBorder = new Vector4(40f, 42f, 40f, 40f);
        Vector4 primaryBorder = new Vector4(32f, 34f, 32f, 32f);

        _panelMain = LoadUiSprite("UI/PastelPop/Panels/panel_modal_blue_9slice", modalBorder);
        _panelPopup = LoadUiSprite("UI/PastelPop/Panels/panel_modal_yellow_9slice", modalBorder)
                      ?? LoadUiSprite("UI/PastelPop/Panels/panel_modal_coral_9slice", modalBorder)
                      ?? _panelMain;

        _btnPrimary = LoadUiSprite("UI/PastelPop/Buttons/button_cta_yellow_default", ctaBorder)
                      ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_yellow_lg_default", primaryBorder);
        _btnPrimaryHover = LoadUiSprite("UI/PastelPop/Buttons/button_cta_yellow_hover", ctaBorder)
                           ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_yellow_lg_hover", primaryBorder);
        _btnPrimaryPressed = LoadUiSprite("UI/PastelPop/Buttons/button_cta_yellow_pressed", ctaBorder)
                             ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_yellow_lg_pressed", primaryBorder);

        _btnSecondary = LoadUiSprite("UI/PastelPop/Buttons/button_primary_blue_lg_default", primaryBorder);
        _btnRestart = LoadUiSprite("UI/PastelPop/Buttons/button_primary_coral_lg_default", primaryBorder)
                      ?? _btnPrimary;
        _btnRestartHover = LoadUiSprite("UI/PastelPop/Buttons/button_primary_coral_lg_hover", primaryBorder);
        _btnRestartPressed = LoadUiSprite("UI/PastelPop/Buttons/button_primary_coral_lg_pressed", primaryBorder);

        _chipTimer = LoadUiSprite("UI/PastelPop/HUD/hud_timer");
        _chipProgress = LoadUiSprite("UI/PastelPop/HUD/hud_counter_blank")
                        ?? LoadUiSprite("UI/PastelPop/HUD/hud_counter_coin");
        _chipHud = LoadUiSprite("UI/PastelPop/Popups/toast_info")
                   ?? LoadUiSprite("UI/PastelPop/Panels/panel_modal_peach_9slice", modalBorder)
                   ?? _btnSecondary;

        // Kenney fallbacks
        _btnGreen = LoadUiSprite("UI/Kenney/Green/button_rectangle_depth_gloss")
                    ?? LoadUiSprite("UI/Kenney/Green/button_rectangle_depth_flat");
        _btnBlue = LoadUiSprite("UI/Kenney/Blue/button_rectangle_depth_flat");
        _btnYellow = LoadUiSprite("UI/Kenney/Yellow/button_rectangle_depth_gloss");
        _panelGrey = LoadUiSprite("UI/Kenney/Grey/button_rectangle_depth_flat");

        if (_btnPrimary == null)
            _btnPrimary = _btnYellow ?? _btnGreen;
        if (_btnSecondary == null)
            _btnSecondary = _btnBlue ?? _btnPrimary;
        if (_btnRestart == null)
            _btnRestart = _btnPrimary;
        if (_panelMain == null)
            _panelMain = _panelGrey ?? _btnBlue;
        if (_panelPopup == null)
            _panelPopup = _panelMain;
        if (_chipHud == null)
            _chipHud = _btnYellow ?? _btnBlue;
        if (_chipTimer == null)
            _chipTimer = _btnSecondary ?? _chipHud;
        if (_chipProgress == null)
            _chipProgress = _btnSecondary ?? _chipHud;

        _winFxFrames = LoadWinFxFrames();
    }

    static Sprite[] LoadWinFxFrames()
    {
        Texture2D[] textures = Resources.LoadAll<Texture2D>("UI/WinFx");
        if (textures == null || textures.Length == 0)
        {
            // Also try Sprite imports if Unity already converted them.
            Sprite[] sprites = Resources.LoadAll<Sprite>("UI/WinFx");
            if (sprites == null || sprites.Length == 0)
                return System.Array.Empty<Sprite>();
            System.Array.Sort(sprites, (a, b) => string.CompareOrdinal(a.name, b.name));
            return sprites;
        }

        System.Array.Sort(textures, (a, b) => string.CompareOrdinal(a.name, b.name));
        var list = new System.Collections.Generic.List<Sprite>(textures.Length);
        for (int i = 0; i < textures.Length; i++)
        {
            Texture2D tex = textures[i];
            if (tex == null)
                continue;
            list.Add(Sprite.Create(
                tex,
                new Rect(0f, 0f, tex.width, tex.height),
                new Vector2(0.5f, 0.5f),
                100f,
                0,
                SpriteMeshType.FullRect));
        }
        return list.ToArray();
    }

    static Sprite LoadUiSprite(string resourcesPath, Vector4? borderOverride = null)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcesPath);
        if (sprite != null && borderOverride == null)
            return sprite;

        Texture2D tex = Resources.Load<Texture2D>(resourcesPath);
        if (tex == null)
            return sprite;

        Vector4 border;
        if (borderOverride.HasValue)
            border = borderOverride.Value;
        else
        {
            float b = Mathf.Min(tex.width, tex.height) * 0.28f;
            border = new Vector4(b, b, b, b);
        }

        return Sprite.Create(
            tex,
            new Rect(0f, 0f, tex.width, tex.height),
            new Vector2(0.5f, 0.5f),
            100f,
            0,
            SpriteMeshType.FullRect,
            border);
    }

    void BuildCanvasUi()
    {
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

        // Soft pastel wash behind everything (lets the fountain show through a bit).
        _titlePanel = CreatePanel(canvasGo.transform, "TitlePanel", new Color(0.55f, 0.72f, 0.92f, 0.35f));
        StretchFull(_titlePanel.GetComponent<RectTransform>());
        _titleCanvasGroup = _titlePanel.AddComponent<CanvasGroup>();
        _titleCanvasGroup.alpha = 1f;
        _titleCanvasGroup.interactable = true;
        _titleCanvasGroup.blocksRaycasts = true;

        // Custom logo title image (nudged slightly downward)
        if (_titleLogo != null)
        {
            GameObject logoGo = new GameObject("TitleLogo", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            logoGo.transform.SetParent(_titlePanel.transform, false);
            Image logoImg = logoGo.GetComponent<Image>();
            logoImg.sprite = _titleLogo;
            logoImg.preserveAspect = true;
            logoImg.raycastTarget = false;
            RectTransform logoRt = logoGo.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.12f, 0.50f);
            logoRt.anchorMax = new Vector2(0.88f, 0.90f);
            logoRt.offsetMin = Vector2.zero;
            logoRt.offsetMax = Vector2.zero;
        }
        else
        {
            Text title = CreateText(_titlePanel.transform, "Title", titleText, 52, TextAnchor.MiddleCenter, FontStyle.Normal, _titleFont);
            SetAnchors(title.GetComponent<RectTransform>(), 0.08f, 0.66f, 0.92f, 0.88f);
            title.color = new Color(0.25f, 0.4f, 0.75f, 1f);
        }

        // Pastel Pop intro card: story + control keys
        GameObject card = CreateSpritePanel(
            _titlePanel.transform,
            "TitleCard",
            _panelMain,
            new Color(1f, 1f, 1f, 0.95f));
        RectTransform cardRt = card.GetComponent<RectTransform>();
        cardRt.anchorMin = new Vector2(0.14f, 0.16f);
        cardRt.anchorMax = new Vector2(0.86f, 0.52f);
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;

        Font storyFont = _titleFont != null ? _titleFont : _bodyFont;
        _titleDescription = CreateText(card.transform, "Description", "", 34, TextAnchor.UpperCenter, FontStyle.Normal, storyFont);
        SetAnchors(_titleDescription.GetComponent<RectTransform>(), 0.07f, 0.52f, 0.93f, 0.90f);
        _titleDescription.color = new Color(0.22f, 0.28f, 0.42f, 1f);
        _titleDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
        _titleDescription.verticalOverflow = VerticalWrapMode.Overflow;
        _titleDescription.lineSpacing = 1.05f;

        BuildControlsGuide(card.transform);

        _startButton = CreateKenneyButton(
            _titlePanel.transform,
            "StartButton",
            "START",
            new Vector2(0.5f, 0.08f),
            new Vector2(340, 96),
            _btnPrimary,
            _bodyFont,
            36,
            _btnPrimaryHover,
            _btnPrimaryPressed,
            labelColor: new Color(0.12f, 0.12f, 0.14f, 1f));
        _startButton.onClick.AddListener(InvokeStart);

        _hudPanel = CreatePanel(canvasGo.transform, "HudPanel", new Color(0, 0, 0, 0));
        StretchFull(_hudPanel.GetComponent<RectTransform>());
        _hudPanel.SetActive(false);

        CreateHudChip(_hudPanel.transform, "PromptChip", _chipHud, new Vector2(0.02f, 0.86f), new Vector2(0.42f, 0.98f));
        _promptText = CreateText(_hudPanel.transform, "SpacePrompt", "Press SPACE to find the item", 26, TextAnchor.MiddleLeft, FontStyle.Normal, _bodyFont);
        SetAnchors(_promptText.GetComponent<RectTransform>(), 0.04f, 0.86f, 0.40f, 0.98f);
        _promptText.color = new Color(0.25f, 0.28f, 0.35f, 1f);
        _promptText.gameObject.SetActive(false);

        CreateHudChip(_hudPanel.transform, "TimerChip", _chipTimer, new Vector2(0.38f, 0.88f), new Vector2(0.62f, 0.98f));
        _timerText = CreateText(_hudPanel.transform, "Timer", "5:00", 28, TextAnchor.MiddleCenter, FontStyle.Normal, _bodyFont);
        SetAnchors(_timerText.GetComponent<RectTransform>(), 0.38f, 0.88f, 0.62f, 0.98f);
        _timerText.color = new Color(0.2f, 0.25f, 0.35f, 1f);

        CreateHudChip(_hudPanel.transform, "ProgressChip", _chipProgress, new Vector2(0.68f, 0.88f), new Vector2(0.98f, 0.98f));
        _progressText = CreateText(_hudPanel.transform, "Progress", "Found: 0/1", 26, TextAnchor.MiddleCenter, FontStyle.Normal, _bodyFont);
        SetAnchors(_progressText.GetComponent<RectTransform>(), 0.68f, 0.88f, 0.98f, 0.98f);
        _progressText.color = new Color(0.2f, 0.25f, 0.35f, 1f);

        _endPanel = CreatePanel(canvasGo.transform, "EndPanel", new Color(0.55f, 0.72f, 0.92f, 0.45f));
        StretchFull(_endPanel.GetComponent<RectTransform>());
        _endPanel.SetActive(false);

        // Compact success card (less copy) — slightly lower on screen.
        GameObject endCard = CreateSpritePanel(
            _endPanel.transform,
            "EndCard",
            _panelPopup != null ? _panelPopup : _panelMain,
            Color.white);
        RectTransform endCardRt = endCard.GetComponent<RectTransform>();
        endCardRt.anchorMin = new Vector2(0.30f, 0.10f);
        endCardRt.anchorMax = new Vector2(0.70f, 0.46f);
        endCardRt.offsetMin = Vector2.zero;
        endCardRt.offsetMax = Vector2.zero;

        // Win FX at half size, sitting just above the success card.
        GameObject winFxGo = new GameObject("WinFx", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        winFxGo.transform.SetParent(_endPanel.transform, false);
        RectTransform winFxRt = winFxGo.GetComponent<RectTransform>();
        winFxRt.anchorMin = new Vector2(0.5f, 0.46f);
        winFxRt.anchorMax = new Vector2(0.5f, 0.46f);
        winFxRt.pivot = new Vector2(0.5f, 0f);
        // Source frames are 720x405; half size ≈ 360x203
        winFxRt.sizeDelta = new Vector2(360f, 203f);
        winFxRt.anchoredPosition = new Vector2(0f, 12f);
        _winFxImage = winFxGo.GetComponent<Image>();
        _winFxImage.color = Color.white;
        _winFxImage.preserveAspect = true;
        _winFxImage.raycastTarget = false;
        _winFxImage.enabled = false;
        winFxGo.SetActive(false);

        _endTitle = CreateText(endCard.transform, "EndTitle", "WIN", 48, TextAnchor.MiddleCenter, FontStyle.Normal, _titleFont);
        SetAnchors(_endTitle.GetComponent<RectTransform>(), 0.08f, 0.58f, 0.92f, 0.92f);
        _endTitle.color = new Color(0.25f, 0.55f, 0.4f, 1f);

        _endSubtitle = CreateText(endCard.transform, "EndSubtitle", "", 24, TextAnchor.MiddleCenter, FontStyle.Normal, _bodyFont);
        SetAnchors(_endSubtitle.GetComponent<RectTransform>(), 0.08f, 0.36f, 0.92f, 0.62f);
        _endSubtitle.color = new Color(0.28f, 0.32f, 0.4f, 1f);

        _restartButton = CreateKenneyButton(
            endCard.transform,
            "RestartButton",
            "PLAY AGAIN",
            new Vector2(0.5f, 0.18f),
            new Vector2(260, 72),
            _btnRestart,
            _bodyFont,
            26,
            _btnRestartHover,
            _btnRestartPressed,
            labelColor: new Color(0.12f, 0.12f, 0.14f, 1f));
        _restartButton.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RestartGame();
        });
    }

    void Update()
    {
        if (_showTitle &&
            !_titleFadingOut &&
            (Input.GetKeyDown(KeyCode.Return) ||
             Input.GetKeyDown(KeyCode.KeypadEnter) ||
             Input.GetKeyDown(KeyCode.Space)))
        {
            InvokeStart();
        }
    }

    void OnGUI()
    {
        if (_canvas != null)
            return;

        float w = Screen.width;
        float h = Screen.height;

        if (_showTitle)
        {
            GUI.color = new Color(0.1f, 0.18f, 0.32f, 0.75f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _titleFont,
                fontSize = Mathf.RoundToInt(44 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = _bodyFont,
                fontSize = Mathf.RoundToInt(22 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };

            GUIStyle storyStyle = new GUIStyle(bodyStyle)
            {
                font = _titleFont != null ? _titleFont : _bodyFont,
                fontSize = Mathf.RoundToInt(30 * (h / 1080f))
            };

            GUI.Label(new Rect(w * 0.1f, h * 0.22f, w * 0.8f, h * 0.14f), titleText, titleStyle);
            GUI.Label(
                new Rect(w * 0.12f, h * 0.38f, w * 0.76f, h * 0.16f),
                string.Format(descriptionTemplate, Mathf.Max(1, _requiredCount)),
                storyStyle);
            GUI.Label(
                new Rect(w * 0.12f, h * 0.54f, w * 0.76f, h * 0.08f),
                controlsHint,
                bodyStyle);

            float bw = Mathf.Min(360f, w * 0.4f);
            float bh = Mathf.Max(64f, h * 0.08f);
            GUI.backgroundColor = new Color(0.25f, 0.8f, 0.45f, 1f);
            if (GUI.Button(new Rect((w - bw) * 0.5f, h * 0.70f, bw, bh), "START"))
                InvokeStart();
            GUI.backgroundColor = Color.white;
        }
        else if (_showHud)
        {
            GUIStyle hudStyle = new GUIStyle(GUI.skin.label)
            {
                font = _bodyFont,
                fontSize = Mathf.RoundToInt(24 * (h / 1080f)),
                fontStyle = FontStyle.Bold
            };
            GUI.Label(new Rect(w * 0.55f, 16f, w * 0.43f, 40f), _progressMessage, hudStyle);
            GUI.Label(new Rect(w * 0.35f, 16f, w * 0.3f, 40f), _timerMessage, new GUIStyle(hudStyle)
            {
                alignment = TextAnchor.UpperCenter,
                font = _titleFont
            });
            if (_promptVisible)
            {
                GUI.color = new Color(1f, 0.92f, 0.4f, 1f);
                GUI.Label(new Rect(16f, 16f, w * 0.45f, 50f), _promptMessage, hudStyle);
                GUI.color = Color.white;
            }
        }
        else if (_showEnd)
        {
            GUI.color = new Color(0.08f, 0.12f, 0.22f, 0.8f);
            GUI.DrawTexture(new Rect(0, 0, w, h), Texture2D.whiteTexture);
            GUI.color = Color.white;

            GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
            {
                font = _titleFont,
                fontSize = Mathf.RoundToInt(64 * (h / 1080f)),
                alignment = TextAnchor.MiddleCenter
            };
            GUIStyle bodyStyle = new GUIStyle(GUI.skin.label)
            {
                font = _bodyFont,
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
        _titleFadingOut = false;
        BuildIfNeeded();
        StopWinFx();
        if (_titleDescription != null)
            _titleDescription.text = string.Format(descriptionTemplate, _requiredCount);
        if (_titlePanel != null)
            _titlePanel.SetActive(true);
        if (_titleCanvasGroup != null)
        {
            _titleCanvasGroup.alpha = 1f;
            _titleCanvasGroup.interactable = true;
            _titleCanvasGroup.blocksRaycasts = true;
        }
        if (_startButton != null)
            _startButton.interactable = true;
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
        StopWinFx();
        if (_titlePanel != null)
            _titlePanel.SetActive(false);
        if (_titleCanvasGroup != null)
        {
            _titleCanvasGroup.alpha = 1f;
            _titleCanvasGroup.interactable = true;
            _titleCanvasGroup.blocksRaycasts = true;
        }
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
        Transform chip = _hudPanel != null ? _hudPanel.transform.Find("PromptChip") : null;
        if (chip != null)
            chip.gameObject.SetActive(visible);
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
            ? new Color(1f, 0.85f, 0.55f, 1f)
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
            // Win FX already contains the "WIN!" badge — hide duplicate title text.
            bool hasFx = _winFxFrames != null && _winFxFrames.Length > 0;
            _endTitle.text = hasFx ? "" : "WIN";
            _endTitle.color = new Color(0.2f, 0.55f, 0.35f, 1f);
        }
        if (_endSubtitle != null)
            _endSubtitle.text = "You found " + found + "/" + total + " item(s)!";
        PlayWinFx();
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
        StopWinFx();
        if (_titlePanel != null)
            _titlePanel.SetActive(false);
        if (_hudPanel != null)
            _hudPanel.SetActive(false);
        if (_endPanel != null)
            _endPanel.SetActive(true);
        if (_endTitle != null)
        {
            _endTitle.text = "Time's Up";
            _endTitle.color = new Color(0.75f, 0.4f, 0.2f, 1f);
        }
        if (_endSubtitle != null)
            _endSubtitle.text = "Found " + found + "/" + total + ". Try again!";
    }

    void PlayWinFx()
    {
        if (_winFxFrames == null || _winFxFrames.Length == 0 || _winFxImage == null)
            return;

        StopWinFx();
        _winFxImage.gameObject.SetActive(true);
        _winFxImage.enabled = true;
        // Keep FX above the card visually, but not covering the PLAY AGAIN button.
        _winFxImage.transform.SetAsLastSibling();
        _winFxCoroutine = StartCoroutine(PlayWinFxRoutine());
    }

    void StopWinFx()
    {
        if (_winFxCoroutine != null)
        {
            StopCoroutine(_winFxCoroutine);
            _winFxCoroutine = null;
        }
        if (_winFxImage != null)
        {
            _winFxImage.enabled = false;
            _winFxImage.sprite = null;
            _winFxImage.gameObject.SetActive(false);
        }
    }

    IEnumerator PlayWinFxRoutine()
    {
        float frameTime = 1f / Mathf.Max(1f, winFxFps);
        do
        {
            for (int i = 0; i < _winFxFrames.Length; i++)
            {
                if (_winFxImage == null)
                    yield break;
                _winFxImage.sprite = _winFxFrames[i];
                yield return new WaitForSecondsRealtime(frameTime);
            }
        } while (winFxLoop && _showEnd && _endIsWin);
    }

    void InvokeStart()
    {
        if (_titleFadingOut || !_showTitle)
            return;
        StartCoroutine(FadeOutTitleThenStart());
    }

    IEnumerator FadeOutTitleThenStart()
    {
        _titleFadingOut = true;
        if (_startButton != null)
            _startButton.interactable = false;
        if (_titleCanvasGroup != null)
        {
            _titleCanvasGroup.interactable = false;
            _titleCanvasGroup.blocksRaycasts = false;
        }

        float duration = Mathf.Max(0.05f, titleFadeOutSeconds);
        float t = 0f;
        float startAlpha = _titleCanvasGroup != null ? _titleCanvasGroup.alpha : 1f;
        while (t < duration)
        {
            t += Time.unscaledDeltaTime;
            float a = Mathf.Lerp(startAlpha, 0f, Mathf.Clamp01(t / duration));
            if (_titleCanvasGroup != null)
                _titleCanvasGroup.alpha = a;
            yield return null;
        }

        if (_titleCanvasGroup != null)
            _titleCanvasGroup.alpha = 0f;

        if (GameManager.Instance != null)
            GameManager.Instance.OnStartPressed();
        _titleFadingOut = false;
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

    void BuildControlsGuide(Transform card)
    {
        GameObject root = new GameObject("ControlsGuide", typeof(RectTransform));
        root.transform.SetParent(card, false);
        RectTransform rootRt = root.GetComponent<RectTransform>();
        rootRt.anchorMin = new Vector2(0.04f, 0.06f);
        rootRt.anchorMax = new Vector2(0.96f, 0.50f);
        rootRt.offsetMin = Vector2.zero;
        rootRt.offsetMax = Vector2.zero;

        Font labelFont = _bodyFont != null ? _bodyFont : _titleFont;
        Color labelColor = new Color(0.35f, 0.42f, 0.55f, 1f);

        // Keyboard-style clusters: Move (WASD) | Look (arrows) | Find (SPACE)
        BuildKeyClusterColumn(root.transform, "MoveCol", 0.00f, 0.36f, "Move", labelFont, labelColor, isArrows: false);
        BuildKeyClusterColumn(root.transform, "LookCol", 0.36f, 0.72f, "Look", labelFont, labelColor, isArrows: true);
        BuildSpaceColumn(root.transform, "FindCol", 0.72f, 1.00f, "Find", labelFont, labelColor);
    }

    void BuildKeyClusterColumn(
        Transform parent,
        string name,
        float xMin,
        float xMax,
        string title,
        Font labelFont,
        Color labelColor,
        bool isArrows)
    {
        GameObject col = new GameObject(name, typeof(RectTransform));
        col.transform.SetParent(parent, false);
        RectTransform colRt = col.GetComponent<RectTransform>();
        colRt.anchorMin = new Vector2(xMin, 0f);
        colRt.anchorMax = new Vector2(xMax, 1f);
        colRt.offsetMin = Vector2.zero;
        colRt.offsetMax = Vector2.zero;

        Text titleText = CreateText(col.transform, "Label", title, 20, TextAnchor.MiddleCenter, FontStyle.Normal, labelFont);
        SetAnchors(titleText.GetComponent<RectTransform>(), 0.05f, 0.78f, 0.95f, 1f);
        titleText.color = labelColor;

        GameObject pad = new GameObject("KeyPad", typeof(RectTransform));
        pad.transform.SetParent(col.transform, false);
        RectTransform padRt = pad.GetComponent<RectTransform>();
        padRt.anchorMin = new Vector2(0.12f, 0.02f);
        padRt.anchorMax = new Vector2(0.88f, 0.76f);
        padRt.offsetMin = Vector2.zero;
        padRt.offsetMax = Vector2.zero;

        // 3x2 grid: top-center key, bottom row of three
        //   . [W/↑] .
        // [A/←][S/↓][D/→]
        string top = isArrows ? "↑" : "W";
        string bl = isArrows ? "←" : "A";
        string bm = isArrows ? "↓" : "S";
        string br = isArrows ? "→" : "D";

        CreateSquareKey(pad.transform, top, 1, 1, 3, 2);
        CreateSquareKey(pad.transform, bl, 0, 0, 3, 2);
        CreateSquareKey(pad.transform, bm, 1, 0, 3, 2);
        CreateSquareKey(pad.transform, br, 2, 0, 3, 2);
    }

    void BuildSpaceColumn(
        Transform parent,
        string name,
        float xMin,
        float xMax,
        string title,
        Font labelFont,
        Color labelColor)
    {
        GameObject col = new GameObject(name, typeof(RectTransform));
        col.transform.SetParent(parent, false);
        RectTransform colRt = col.GetComponent<RectTransform>();
        colRt.anchorMin = new Vector2(xMin, 0f);
        colRt.anchorMax = new Vector2(xMax, 1f);
        colRt.offsetMin = Vector2.zero;
        colRt.offsetMax = Vector2.zero;

        Text titleText = CreateText(col.transform, "Label", title, 20, TextAnchor.MiddleCenter, FontStyle.Normal, labelFont);
        SetAnchors(titleText.GetComponent<RectTransform>(), 0.05f, 0.78f, 0.95f, 1f);
        titleText.color = labelColor;

        // Black/white spacebar (same keyboard prompt style as WASD / arrows)
        CreateKeyCap(
            col.transform,
            "Key_SPACE",
            "SPACE",
            new Vector2(0.08f, 0.18f),
            new Vector2(0.92f, 0.62f),
            22,
            KeyCapStyle.White);
    }

    void CreateSquareKey(Transform pad, string label, int col, int row, int cols, int rows)
    {
        float gap = 0.06f;
        float cellW = 1f / cols;
        float cellH = 1f / rows;
        Vector2 min = new Vector2(col * cellW + gap * 0.5f, row * cellH + gap * 0.5f);
        Vector2 max = new Vector2((col + 1) * cellW - gap * 0.5f, (row + 1) * cellH - gap * 0.5f);
        CreateKeyCap(pad, "Key_" + label, label, min, max, 22, KeyCapStyle.White);
    }

    enum KeyCapStyle
    {
        Blue,
        Yellow,
        White
    }

    void CreateKeyCap(
        Transform parent,
        string name,
        string label,
        Vector2 anchorMin,
        Vector2 anchorMax,
        int fontSize,
        KeyCapStyle style)
    {
        // Prefer Resources/UI/Keys (BW prompts), then Asset Store white keyboard names, then Kenney.
        string keyId = SanitizeKeyResourceName(label);
        Sprite keySprite = LoadUiSprite("UI/Keys/" + keyId, Vector4.zero)
                           ?? LoadAssetStoreKeyboardSprite(keyId)
                           ?? LoadSquareKeySprite(KeyCapStyle.White);
        // Resources/UI/Keys sprites already paint the glyph — no Text overlay.
        bool glyphBakedIn = Resources.Load<Texture2D>("UI/Keys/" + keyId) != null;

        GameObject go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        go.transform.SetParent(parent, false);
        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        Image img = go.GetComponent<Image>();
        img.raycastTarget = false;
        if (keySprite != null)
        {
            img.sprite = keySprite;
            img.type = Image.Type.Simple;
            img.preserveAspect = true;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.96f, 0.97f, 1f, 1f);
        }

        if (!glyphBakedIn)
        {
            Font keyFont = _bodyFont != null ? _bodyFont : _titleFont;
            Text text = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, FontStyle.Normal, keyFont);
            StretchFull(text.GetComponent<RectTransform>());
            text.color = new Color(0.12f, 0.12f, 0.14f, 1f);
            text.raycastTarget = false;
        }
    }

    /// <summary>
    /// Optional: if user imports
    /// https://assetstore.unity.com/packages/2d/gui/icons/pc-console-buttons-icons-321984
    /// copy white keyboard PNGs into Resources/UI/Keys or keep default folder names below.
    /// </summary>
    static Sprite LoadAssetStoreKeyboardSprite(string keyId)
    {
        // From PC & Console Buttons Icons (white keyboard set), if copied into Resources.
        string[] candidates =
        {
            "UI/Keys/Keyboard White/" + keyId,
            "UI/Keys/KeyboardWhite/" + keyId,
            "UI/Keys/keyboard_white_" + keyId,
            "UI/PCConsoleButtons/Keyboard White/" + keyId,
            "UI/PCConsoleButtons/KeyboardWhite/" + keyId
        };
        for (int i = 0; i < candidates.Length; i++)
        {
            Sprite sp = LoadUiSprite(candidates[i], Vector4.zero);
            if (sp != null)
                return sp;
        }
        return null;
    }

    Sprite LoadSquareKeySprite(KeyCapStyle style)
    {
        // BW fallback frame only (text overlay supplies the glyph).
        return LoadUiSprite("UI/Kenney/Grey/button_rectangle_depth_flat")
               ?? LoadUiSprite("UI/Kenney/Blue/button_rectangle_border")
               ?? _panelGrey;
    }

    static string SanitizeKeyResourceName(string label)
    {
        switch (label)
        {
            case "↑": return "arrow_up";
            case "↓": return "arrow_down";
            case "←": return "arrow_left";
            case "→": return "arrow_right";
            case "SPACE": return "space";
            default: return label.ToLowerInvariant();
        }
    }

    static GameObject CreateSpritePanel(Transform parent, string name, Sprite sprite, Color color)
    {
        GameObject go = CreatePanel(parent, name, color);
        Image img = go.GetComponent<Image>();
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.pixelsPerUnitMultiplier = 1.2f;
        }
        img.raycastTarget = true;
        return go;
    }

    void CreateHudChip(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max)
    {
        GameObject chip = CreateSpritePanel(parent, name, sprite, Color.white);
        RectTransform rt = chip.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        if (name == "PromptChip")
            chip.SetActive(false);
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

    static Font ResolveFallbackFont()
    {
        Font font = Resources.GetBuiltinResource<Font>("Arial.ttf");
        if (font == null)
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        if (font == null)
            font = Font.CreateDynamicFontFromOSFont("Arial", 16);
        return font;
    }

    static Button CreateKenneyButton(
        Transform parent,
        string name,
        string label,
        Vector2 anchorCenter,
        Vector2 size,
        Sprite sprite,
        Font font,
        int fontSize,
        Sprite hoverSprite = null,
        Sprite pressedSprite = null,
        Color? labelColor = null)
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
        img.raycastTarget = true;
        if (sprite != null)
        {
            img.sprite = sprite;
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.2f, 0.75f, 0.45f, 1f);
        }

        Button btn = go.AddComponent<Button>();
        btn.targetGraphic = img;
        ColorBlock colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = Color.white;
        colors.pressedColor = Color.white;
        btn.colors = colors;

        if (hoverSprite != null || pressedSprite != null)
        {
            SpriteState state = btn.spriteState;
            if (hoverSprite != null)
                state.highlightedSprite = hoverSprite;
            if (pressedSprite != null)
                state.pressedSprite = pressedSprite;
            btn.spriteState = state;
            btn.transition = Selectable.Transition.SpriteSwap;
        }

        Text text = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, FontStyle.Normal, font);
        StretchFull(text.GetComponent<RectTransform>());
        text.color = labelColor ?? Color.white;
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
