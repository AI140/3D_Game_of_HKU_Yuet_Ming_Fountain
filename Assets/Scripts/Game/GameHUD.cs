using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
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
        "Find <color=#{1}>{0}</color> hidden items within <color=#{1}>3</color> minutes.";
    // Matches Pastel yellow CTA button accent.
    const string AccentYellowHex = "F5C542";
    [TextArea(2, 4)]
    public string controlsHint =
        "Move with WASD · Look with Arrow Keys · Press SPACE to find items";
    [Tooltip("Seconds for title logo / panel / START to fade out after Start.")]
    public float titleFadeOutSeconds = 0.55f;
    [Tooltip("FPS for the transparent win celebration clip (Resources/UI/WinFx).")]
    public float winFxFps = 20f;
    [Tooltip("Loop the win FX while the WIN panel stays open.")]
    public bool winFxLoop = true;
    [Tooltip("FPS for the transparent Time's Up clip (Resources/UI/LoseFx).")]
    public float loseFxFps = 20f;
    [Tooltip("Loop the lose FX while the fail panel stays open.")]
    public bool loseFxLoop = true;

    // Soft pink close to PastelPop coral CTA (button ~244,141,147), lightened for the card.
    static readonly Color EndCardPink = new Color(252f / 255f, 210f / 255f, 214f / 255f, 0.6f);
    static readonly Color EndCardBlue = new Color(0.72f, 0.86f, 1f, 0.6f);

    Canvas _canvas;
    GameObject _titlePanel;
    CanvasGroup _titleCanvasGroup;
    GameObject _hudPanel;
    GameObject _endPanel;
    Image _endFxImage;
    RectTransform _endFxRt;
    Sprite[] _winFxFrames;
    Sprite[] _loseFxFrames;
    const float EndFxBaseW = 420f * 1.5f;
    const float EndFxBaseH = 236f * 1.5f;
    Sprite[] _activeEndFxFrames;
    float _activeEndFxFps = 20f;
    bool _activeEndFxLoop;
    Coroutine _endFxCoroutine;
    Text _titleDescription;
    Text _titleFindCount; // yellow accent digit only (Outline/Shadow on this alone)
    Text _promptText;
    Text _progressText;
    Text _timerText;
    Text _endTitle;
    Text _endSubtitle;
    GameObject _winItemsRoot;
    Image[] _winItemIconImages;
    GameObject _endCard;
    Image _endCardImage;
    GameObject _starCover;
    Button _startButton;
    Button _restartButton;
    Image _restartButtonImage;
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
    Sprite _btnLoseRestart;
    Sprite _btnLoseRestartHover;
    Sprite _btnLoseRestartPressed;
    Sprite _panelMain;
    Sprite _panelPopup;
    Sprite _panelVictory;
    Sprite _winItemSlot;
    Sprite _winItemFrame;
    Sprite _notFoundIcon;
    Sprite[] _winItemIcons;
    Sprite[] _winItemCardSprites;
    Sprite _chipHud;
    Sprite _chipTimer;
    Sprite _chipTimerUrgent;
    Sprite _chipProgress;
    Sprite _dotEmpty;
    Sprite _dotFound;
    Image _timerChipImage;
    Image _progressChipImage;
    Image[] _progressDots;
    RectTransform _spacePromptRoot;
    const int ProgressDotCount = 4;
    const float HudChipOpacity = 1f;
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
    string _timerMessage = "3:00";

    public bool IsTitleVisible => _showTitle;

    static string FormatDescriptionPlain(int requiredCount)
    {
        return "You are a curious Tuxedo Cat visiting HKU Chong Yuet Ming Fountain.\n" +
               "Find " + requiredCount + " hidden items within 3 minutes.";
    }

    void SetDescriptionCounts(int requiredCount)
    {
        if (_titleFindCount != null)
            _titleFindCount.text = Mathf.Max(1, requiredCount).ToString();
    }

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

        // Pastel Pop — flat panels (no colored header bar), yellow START, coral PLAY AGAIN.
        // nine_slice_px in metadata is [L,T,R,B]; Unity border is (L,B,R,T).
        Vector4 fillBorder = new Vector4(26f, 26f, 26f, 26f);
        Vector4 floatBorder = new Vector4(22f, 26f, 26f, 22f);
        Vector4 ctaBorder = new Vector4(40f, 42f, 40f, 40f);
        Vector4 primaryBorder = new Vector4(32f, 34f, 32f, 32f);

        // Floating panels (soft drop shadow) for intro; victory panel for win screen.
        _panelMain = LoadUiSprite("UI/PastelPop/Panels/panel_floating_9slice", floatBorder)
                     ?? LoadUiSprite("UI/PastelPop/Panels/panel_standard_9slice", fillBorder)
                     ?? LoadUiSprite("UI/PastelPop/Panels/panel_standard_fill_9slice", fillBorder);
        _panelPopup = _panelMain;
        // Coral-header victory panel (peach bar recolored to match PLAY AGAIN).
        _panelVictory = LoadUiSprite("UI/PastelPop/Panels/panel_victory_coral", Vector4.zero)
                        ?? LoadUiSprite("UI/PastelPop/Panels/panel_victory", Vector4.zero)
                        ?? _panelMain;
        _winItemSlot = LoadUiSprite("UI/PastelPop/Cards/card_daily_reward_default", Vector4.zero)
                       ?? LoadUiSprite("UI/PastelPop/Cards/card_reward", Vector4.zero)
                       ?? LoadUiSprite("UI/PastelPop/HUD/notification_container_mint_9slice", new Vector4(48f, 36f, 48f, 36f))
                       ?? _panelMain;
        _winItemCardSprites = null;
        _winItemIcons = new[]
        {
            LoadUiSprite("UI/WinItems/win_item_toy", Vector4.zero),
            LoadUiSprite("UI/WinItems/win_item_beverage", Vector4.zero),
            LoadUiSprite("UI/WinItems/win_item_plug", Vector4.zero),
            LoadUiSprite("UI/WinItems/win_item_yellowbag", Vector4.zero)
        };
        _notFoundIcon = LoadUiSprite("UI/WinItems/win_item_not_found", Vector4.zero);

        _btnPrimary = LoadUiSprite("UI/PastelPop/Buttons/button_cta_yellow_default", ctaBorder)
                      ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_yellow_lg_default", primaryBorder);
        _btnPrimaryHover = LoadUiSprite("UI/PastelPop/Buttons/button_cta_yellow_hover", ctaBorder)
                           ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_yellow_lg_hover", primaryBorder);
        _btnPrimaryPressed = LoadUiSprite("UI/PastelPop/Buttons/button_cta_yellow_pressed", ctaBorder)
                             ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_yellow_lg_pressed", primaryBorder);

        _btnSecondary = LoadUiSprite("UI/PastelPop/Buttons/button_primary_blue_lg_default", primaryBorder);
        // Same CTA capsule style as yellow START, coral color.
        _btnRestart = LoadUiSprite("UI/PastelPop/Buttons/button_cta_coral_default", ctaBorder)
                      ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_coral_lg_default", primaryBorder)
                      ?? _btnPrimary;
        _btnRestartHover = LoadUiSprite("UI/PastelPop/Buttons/button_cta_coral_hover", ctaBorder)
                           ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_coral_lg_hover", primaryBorder);
        _btnRestartPressed = LoadUiSprite("UI/PastelPop/Buttons/button_cta_coral_pressed", ctaBorder)
                             ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_coral_lg_pressed", primaryBorder);
        _btnLoseRestart = LoadUiSprite("UI/PastelPop/Buttons/button_primary_blue_lg_default", primaryBorder)
                          ?? _btnSecondary
                          ?? _btnPrimary;
        _btnLoseRestartHover = LoadUiSprite("UI/PastelPop/Buttons/button_primary_blue_lg_hover", primaryBorder)
                               ?? _btnLoseRestart;
        _btnLoseRestartPressed = LoadUiSprite("UI/PastelPop/Buttons/button_primary_blue_lg_pressed", primaryBorder)
                                 ?? _btnLoseRestart;

        // Pastel Pop HUD: white clock timer + light-blue wave/flag counter.
        Vector4 notifBorder = new Vector4(48f, 36f, 48f, 36f);
        _chipHud = LoadUiSprite("UI/PastelPop/HUD/notification_container_blue_9slice", notifBorder)
                   ?? LoadUiSprite("UI/PastelPop/Popups/toast_default", new Vector4(40f, 40f, 40f, 40f))
                   ?? _panelMain;
        _chipTimer = LoadUiSprite("UI/PastelPop/HUD/hud_timer")
                     ?? _chipHud;
        _chipTimerUrgent = LoadUiSprite("UI/PastelPop/HUD/hud_timer_urgent")
                           ?? _chipTimer;
        _chipProgress = LoadUiSprite("UI/PastelPop/HUD/hud_wave_blue")
                        ?? LoadUiSprite("UI/PastelPop/HUD/hud_wave")
                        ?? _chipHud;
        _dotEmpty = LoadUiSprite("UI/PastelPop/HUD/hud_dot_empty");
        _dotFound = LoadUiSprite("UI/PastelPop/HUD/hud_dot_found");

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

        _winFxFrames = LoadFxFrames("UI/WinFx");
        _loseFxFrames = LoadFxFrames("UI/LoseFx");
    }

    static Sprite[] LoadFxFrames(string resourcesFolder)
    {
        Texture2D[] textures = Resources.LoadAll<Texture2D>(resourcesFolder);
        if (textures == null || textures.Length == 0)
        {
            Sprite[] sprites = Resources.LoadAll<Sprite>(resourcesFolder);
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

        // Pastel Pop intro card: story + control keys (light blue, 60% opacity)
        GameObject card = CreateSpritePanel(
            _titlePanel.transform,
            "TitleCard",
            _panelMain,
            new Color(0.72f, 0.86f, 1f, 0.6f));
        RectTransform cardRt = card.GetComponent<RectTransform>();
        // Raised ~1/3 of the former title↔card gap (logo letterbox leaves space above 0.52).
        cardRt.anchorMin = new Vector2(0.14f, 0.18f);
        cardRt.anchorMax = new Vector2(0.86f, 0.54f);
        cardRt.offsetMin = Vector2.zero;
        cardRt.offsetMax = Vector2.zero;

        Font storyFont = _titleFont != null ? _titleFont : _bodyFont;
        Color storyColor = new Color(0.22f, 0.28f, 0.42f, 1f);

        // Line 1: intro sentence
        _titleDescription = CreateText(
            card.transform,
            "Description",
            "You are a curious Tuxedo Cat visiting HKU Chong Yuet Ming Fountain.",
            32,
            TextAnchor.MiddleCenter,
            FontStyle.Normal,
            storyFont);
        SetAnchors(_titleDescription.GetComponent<RectTransform>(), 0.06f, 0.72f, 0.94f, 0.92f);
        _titleDescription.color = storyColor;
        _titleDescription.horizontalOverflow = HorizontalWrapMode.Wrap;
        _titleDescription.verticalOverflow = VerticalWrapMode.Overflow;

        // Line 2: HLG segments — story color matches intro; Outline/Shadow only on yellow digits.
        BuildFindLineRow(card.transform, storyFont, storyColor);

        BuildControlsGuide(card.transform);

        // Same intro font (Titan One) as description.
        Font uiFont = _titleFont != null ? _titleFont : _bodyFont;
        _startButton = CreateKenneyButton(
            _titlePanel.transform,
            "StartButton",
            "START",
            // Raised with the card so card↔START gap is ~2/3 of the previous spacing.
            new Vector2(0.5f, 0.11f),
            new Vector2(340, 96),
            _btnPrimary,
            uiFont,
            40,
            _btnPrimaryHover,
            _btnPrimaryPressed,
            labelColor: new Color(0.12f, 0.12f, 0.14f, 1f));
        _startButton.onClick.AddListener(InvokeStart);

        _hudPanel = CreatePanel(canvasGo.transform, "HudPanel", new Color(0, 0, 0, 0));
        StretchFull(_hudPanel.GetComponent<RectTransform>());
        _hudPanel.SetActive(false);

        Font hudFont = _titleFont != null ? _titleFont : _bodyFont;

        // "Press" + intro-style SPACE keycap, follows cat head (upper-left).
        BuildSpacePrompt(_hudPanel.transform, hudFont);

        // Top bar: timer left of progress. Distance from top = previous × 1.2 (0.065 → 0.078).
        const float hudTopY = 1f - 0.065f * 1.2f; // was 0.935
        _timerChipImage = CreateCenteredHudChip(
            _hudPanel.transform, "TimerChip", _chipTimer,
            new Vector2(0.68f, hudTopY), new Vector2(300f, 78f),
            new Color(1f, 1f, 1f, HudChipOpacity));
        _timerText = CreateText(_timerChipImage.transform, "Timer", "3:00", 34, TextAnchor.MiddleCenter, FontStyle.Normal, hudFont);
        StretchLabelInParent(_timerText, xNudge: 18f, yNudge: 0f, byGeometry: false);
        _timerText.color = Color.black;

        // Progress — light-blue wave + flag, 4 dots; sits to the right of the timer.
        _progressChipImage = CreateCenteredHudChip(
            _hudPanel.transform, "ProgressChip", _chipProgress,
            new Vector2(0.88f, hudTopY), new Vector2(280f, 78f),
            new Color(1f, 1f, 1f, HudChipOpacity));
        _progressText = CreateText(_hudPanel.transform, "Progress", "", 1, TextAnchor.MiddleCenter, FontStyle.Normal, hudFont);
        _progressText.gameObject.SetActive(false);
        BuildProgressDots(_progressChipImage.transform);

        _endPanel = CreatePanel(canvasGo.transform, "EndPanel", new Color(0.55f, 0.72f, 0.92f, 0.45f));
        StretchFull(_endPanel.GetComponent<RectTransform>());
        _endPanel.SetActive(false);

        // Cream floating panel + WIN FX + PLAY AGAIN — stack vertically centered.
        Font endFont = _titleFont != null ? _titleFont : _bodyFont;
        Color endStoryColor = new Color(0.18f, 0.18f, 0.20f, 1f);
        const float buttonH = 96f;
        // Stack uses fail-page FX size (1/4 overlap). Win FX is enlarged separately in LayoutEndFx.
        const float cardHNorm = 0.40f;
        // Was 0.18–0.82 (width 0.64); shorten horizontally by 1/3 → width 0.64×2/3.
        const float endCardHalfW = 0.64f * (2f / 3f) * 0.5f;
        const float cardToButtonGapNorm = 0.055f;
        float endFxAboveNorm = (EndFxBaseH * (3f / 4f)) / 1080f;
        float buttonNorm = buttonH / 1080f;
        float stackH = endFxAboveNorm + cardHNorm + cardToButtonGapNorm + buttonNorm;
        float stackBottom = (1f - stackH) * 0.5f;
        float cardMinY = stackBottom + buttonNorm + cardToButtonGapNorm;
        float cardMaxY = cardMinY + cardHNorm;
        float restartY = stackBottom + buttonNorm * 0.5f;

        // End card tint swapped at ShowWin / ShowTimesUp (pink vs intro blue).
        _endCard = CreateSpritePanel(
            _endPanel.transform,
            "EndCard",
            _panelMain,
            EndCardPink);
        RectTransform endCardRt = _endCard.GetComponent<RectTransform>();
        endCardRt.anchorMin = new Vector2(0.5f - endCardHalfW, cardMinY);
        endCardRt.anchorMax = new Vector2(0.5f + endCardHalfW, cardMaxY);
        endCardRt.offsetMin = Vector2.zero;
        endCardRt.offsetMax = Vector2.zero;
        _endCardImage = _endCard.GetComponent<Image>();
        if (_panelMain != null)
        {
            _endCardImage.type = Image.Type.Sliced;
            _endCardImage.preserveAspect = false;
        }
        _endCardImage.raycastTarget = false;

        // Dynamic WIN / Time's Up title — default = fail layout (1/4 overlap); win overrides in LayoutEndFx.
        GameObject endFxGo = new GameObject("EndFx", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
        endFxGo.transform.SetParent(_endPanel.transform, false);
        _endFxRt = endFxGo.GetComponent<RectTransform>();
        _endFxRt.anchorMin = new Vector2(0.5f, cardMaxY);
        _endFxRt.anchorMax = new Vector2(0.5f, cardMaxY);
        _endFxRt.pivot = new Vector2(0.5f, 0f);
        LayoutEndFx(isWin: false);
        _endFxImage = endFxGo.GetComponent<Image>();
        _endFxImage.color = Color.white;
        _endFxImage.preserveAspect = true;
        _endFxImage.raycastTarget = false;
        _endFxImage.enabled = false;
        endFxGo.SetActive(false);

        _starCover = null;

        // Fallback title (Time's Up / no FX). Hidden on win when FX plays.
        _endTitle = CreateText(_endCard.transform, "EndTitle", "WIN", 48, TextAnchor.MiddleCenter, FontStyle.Normal, endFont);
        SetAnchors(_endTitle.GetComponent<RectTransform>(), 0.08f, 0.78f, 0.92f, 0.96f);
        _endTitle.color = endStoryColor;
        _endTitle.raycastTarget = false;
        _endTitle.gameObject.SetActive(false);

        _endSubtitle = CreateText(_endCard.transform, "EndSubtitle", "", 28, TextAnchor.MiddleCenter, FontStyle.Normal, endFont);
        SetAnchors(_endSubtitle.GetComponent<RectTransform>(), 0.08f, 0.10f, 0.92f, 0.90f);
        _endSubtitle.color = endStoryColor;
        _endSubtitle.horizontalOverflow = HorizontalWrapMode.Wrap;
        _endSubtitle.verticalOverflow = VerticalWrapMode.Overflow;
        _endSubtitle.gameObject.SetActive(false);

        BuildWinItemsGrid(_endCard.transform);

        _restartButton = CreateKenneyButton(
            _endPanel.transform,
            "RestartButton",
            "PLAY AGAIN",
            new Vector2(0.5f, restartY),
            new Vector2(340, buttonH),
            _btnRestart,
            endFont,
            40,
            _btnRestartHover,
            _btnRestartPressed,
            labelColor: new Color(0.12f, 0.12f, 0.14f, 1f));
        _restartButtonImage = _restartButton != null ? _restartButton.targetGraphic as Image : null;
        _restartButton.onClick.AddListener(() =>
        {
            if (GameManager.Instance != null)
                GameManager.Instance.RestartGame();
        });
    }

    void BuildWinItemsGrid(Transform endCard)
    {
        Font countFont = _titleFont != null ? _titleFont : _bodyFont;
        _winItemsRoot = new GameObject("WinItems", typeof(RectTransform));
        _winItemsRoot.transform.SetParent(endCard, false);
        RectTransform rootRt = _winItemsRoot.GetComponent<RectTransform>();
        // Bottom inset 1.5× prior (0.06→0.09). Side inset matches tight right ×1 margin.
        SetAnchors(rootRt, 0.05f, 0.09f, 0.95f, 0.78f);

        string[] names = { "Toy", "Beverage", "Plug", "YellowBag" };
        // 2×2 — each cell centers [frame][×1] as one unit so
        // left-icon↔panel-left == right-×1↔panel-right.
        Vector2[] mins =
        {
            new Vector2(0f, 0.5f), new Vector2(0.5f, 0.5f),
            new Vector2(0f, 0f), new Vector2(0.5f, 0f)
        };
        Vector2[] maxs =
        {
            new Vector2(0.5f, 1f), new Vector2(1f, 1f),
            new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f)
        };

        const float frameSize = 168f;
        const float countWidth = 72f;
        const float gap = 12f;
        const float clusterW = frameSize + gap + countWidth;
        _winItemIconImages = new Image[4];
        for (int i = 0; i < 4; i++)
        {
            Sprite icon = (_winItemIcons != null && i < _winItemIcons.Length) ? _winItemIcons[i] : null;

            GameObject cell = new GameObject("Item_" + names[i], typeof(RectTransform));
            cell.transform.SetParent(_winItemsRoot.transform, false);
            RectTransform cellRt = cell.GetComponent<RectTransform>();
            cellRt.anchorMin = mins[i];
            cellRt.anchorMax = maxs[i];
            cellRt.offsetMin = Vector2.zero;
            cellRt.offsetMax = Vector2.zero;

            GameObject cluster = new GameObject("Cluster", typeof(RectTransform));
            cluster.transform.SetParent(cell.transform, false);
            RectTransform clusterRt = cluster.GetComponent<RectTransform>();
            clusterRt.anchorMin = new Vector2(0.5f, 0.5f);
            clusterRt.anchorMax = new Vector2(0.5f, 0.5f);
            clusterRt.pivot = new Vector2(0.5f, 0.5f);
            clusterRt.anchoredPosition = Vector2.zero;
            clusterRt.sizeDelta = new Vector2(clusterW, frameSize);

            GameObject frame = new GameObject("Frame", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            frame.transform.SetParent(cluster.transform, false);
            RectTransform frameRt = frame.GetComponent<RectTransform>();
            frameRt.anchorMin = new Vector2(0f, 0.5f);
            frameRt.anchorMax = new Vector2(0f, 0.5f);
            frameRt.pivot = new Vector2(0f, 0.5f);
            frameRt.anchoredPosition = Vector2.zero;
            frameRt.sizeDelta = new Vector2(frameSize, frameSize);

            Image frameImg = frame.GetComponent<Image>();
            frameImg.raycastTarget = false;
            frameImg.color = Color.white;
            if (_winItemFrame != null)
            {
                frameImg.sprite = _winItemFrame;
                frameImg.type = Image.Type.Sliced;
                frameImg.fillCenter = false;
            }
            else
            {
                // No frame sprite: keep a layout container only (no Outline ghost border).
                frameImg.color = new Color(1f, 1f, 1f, 0f);
                frameImg.enabled = false;
            }

            GameObject iconGo = new GameObject("Icon", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            iconGo.transform.SetParent(frame.transform, false);
            RectTransform iconRt = iconGo.GetComponent<RectTransform>();
            iconRt.anchorMin = Vector2.zero;
            iconRt.anchorMax = Vector2.one;
            iconRt.offsetMin = new Vector2(14f, 14f);
            iconRt.offsetMax = new Vector2(-14f, -14f);
            Image iconImg = iconGo.GetComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.preserveAspect = true;
            iconImg.color = Color.white;
            if (icon != null)
            {
                iconImg.sprite = icon;
                iconImg.type = Image.Type.Simple;
            }
            else
            {
                iconImg.enabled = false;
            }
            _winItemIconImages[i] = iconImg;

            Text count = CreateText(cluster.transform, "Count", "× 1", 48, TextAnchor.MiddleLeft, FontStyle.Normal, countFont);
            count.color = new Color(0.12f, 0.12f, 0.14f, 1f);
            count.raycastTarget = false;
            RectTransform countRt = count.GetComponent<RectTransform>();
            countRt.anchorMin = new Vector2(0f, 0.5f);
            countRt.anchorMax = new Vector2(0f, 0.5f);
            countRt.pivot = new Vector2(0f, 0.5f);
            countRt.anchoredPosition = new Vector2(frameSize + gap, 0f);
            countRt.sizeDelta = new Vector2(countWidth, 56f);
        }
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

    void LateUpdate()
    {
        UpdateSpacePromptFollow();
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
                FormatDescriptionPlain(Mathf.Max(1, _requiredCount)),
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
                GUI.Label(new Rect(16f, 16f, w * 0.45f, 50f), "Press SPACE", hudStyle);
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
                ? "You found " + _endFound + "/" + _endTotal + " items!"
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
        StopEndFx();
        SetDescriptionCounts(_requiredCount);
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
        StopEndFx();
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
        _promptMessage = visible ? "Press SPACE" : "";

        if (_spacePromptRoot != null)
            _spacePromptRoot.gameObject.SetActive(visible);
        if (_promptText != null && visible)
            _promptText.text = "Press";
    }

    public void SetProgress(int found, int total)
    {
        int n = Mathf.Max(1, total);
        int f = Mathf.Clamp(found, 0, n);
        _progressMessage = "Found: " + f + "/" + n;
        if (_progressText != null)
            _progressText.text = _progressMessage;
        RefreshProgressDots(f, n);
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
        bool urgent = secondsRemaining <= 30f;
        // Intro-matching Titan One; black digits on white timer (urgent → dark red).
        _timerText.color = urgent ? new Color(0.55f, 0.12f, 0.12f, 1f) : Color.black;
        if (_timerChipImage != null)
        {
            _timerChipImage.color = new Color(1f, 1f, 1f, HudChipOpacity);
            Sprite frame = urgent && _chipTimerUrgent != null ? _chipTimerUrgent : _chipTimer;
            if (frame != null)
                _timerChipImage.sprite = frame;
        }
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

        ApplyEndSkin(true);
        LayoutEndFx(isWin: true);
        RefreshEndItemIcons(null); // all found icons

        Color storyColor = new Color(0.18f, 0.18f, 0.20f, 1f);
        bool hasFx = _winFxFrames != null && _winFxFrames.Length > 0;
        if (_endTitle != null)
        {
            _endTitle.text = hasFx ? "" : "WIN";
            _endTitle.fontSize = 48;
            _endTitle.color = storyColor;
            _endTitle.gameObject.SetActive(!hasFx);
        }
        if (_endSubtitle != null)
            _endSubtitle.gameObject.SetActive(false);
        if (_starCover != null)
            _starCover.SetActive(true);
        if (_winItemsRoot != null)
            _winItemsRoot.SetActive(true);
        if (hasFx)
            PlayEndFx(_winFxFrames, winFxFps, winFxLoop);
        else
            StopEndFx();
        EndResultSfx.PlayWin();
    }

    public void ShowTimesUp(int found, int total)
    {
        bool[] slotFound = GameManager.Instance != null
            ? GameManager.Instance.GetSlotFoundFlags()
            : new bool[4];
        ShowTimesUp(found, total, slotFound);
    }

    public void ShowTimesUp(int found, int total, bool[] slotFound)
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

        ApplyEndSkin(false);
        LayoutEndFx(isWin: false);
        RefreshEndItemIcons(slotFound);

        Color storyColor = new Color(0.18f, 0.18f, 0.20f, 1f);
        bool hasFx = _loseFxFrames != null && _loseFxFrames.Length > 0;
        if (_endTitle != null)
        {
            _endTitle.text = hasFx ? "" : "Time's Up";
            _endTitle.fontSize = 36;
            _endTitle.color = storyColor;
            _endTitle.gameObject.SetActive(!hasFx);
        }
        if (_endSubtitle != null)
            _endSubtitle.gameObject.SetActive(false);
        if (_winItemsRoot != null)
            _winItemsRoot.SetActive(true);
        if (_starCover != null)
            _starCover.SetActive(true);
        if (hasFx)
            PlayEndFx(_loseFxFrames, loseFxFps, loseFxLoop);
        else
            StopEndFx();
        EndResultSfx.PlayLose();
    }

    void LayoutEndFx(bool isWin)
    {
        if (_endFxRt == null)
            return;
        // Win: ×1.2 and ~2/5 overlap. Fail: original size and 1/4 overlap.
        float scale = isWin ? 1.2f : 1f;
        float overlap = isWin ? (2f / 5f) : (1f / 4f);
        float w = EndFxBaseW * scale;
        float h = EndFxBaseH * scale;
        _endFxRt.sizeDelta = new Vector2(w, h);
        _endFxRt.anchoredPosition = new Vector2(0f, -h * overlap);
    }

    void ApplyEndSkin(bool isWin)
    {
        if (_endCardImage != null)
            _endCardImage.color = isWin ? EndCardPink : EndCardBlue;

        if (_restartButtonImage == null && _restartButton != null)
            _restartButtonImage = _restartButton.targetGraphic as Image;

        Sprite normal = isWin ? _btnRestart : _btnLoseRestart;
        Sprite hover = isWin ? _btnRestartHover : _btnLoseRestartHover;
        Sprite pressed = isWin ? _btnRestartPressed : _btnLoseRestartPressed;
        if (_restartButtonImage != null && normal != null)
        {
            _restartButtonImage.sprite = normal;
            _restartButtonImage.type = Image.Type.Sliced;
            _restartButtonImage.color = Color.white;
        }
        if (_restartButton != null)
        {
            SpriteState state = _restartButton.spriteState;
            state.highlightedSprite = hover;
            state.pressedSprite = pressed;
            _restartButton.spriteState = state;
            _restartButton.transition = (hover != null || pressed != null)
                ? Selectable.Transition.SpriteSwap
                : Selectable.Transition.ColorTint;
        }
    }

    void RefreshEndItemIcons(bool[] slotFound)
    {
        if (_winItemIconImages == null)
            return;
        for (int i = 0; i < _winItemIconImages.Length; i++)
        {
            Image img = _winItemIconImages[i];
            if (img == null)
                continue;
            bool found = slotFound == null || (i < slotFound.Length && slotFound[i]);
            Sprite sprite = found
                ? (_winItemIcons != null && i < _winItemIcons.Length ? _winItemIcons[i] : null)
                : _notFoundIcon;
            if (sprite != null)
            {
                img.enabled = true;
                img.sprite = sprite;
                img.type = Image.Type.Simple;
                img.preserveAspect = true;
            }
            else
            {
                img.enabled = false;
            }
        }
    }

    void PlayEndFx(Sprite[] frames, float fps, bool loop)
    {
        if (frames == null || frames.Length == 0 || _endFxImage == null)
            return;

        StopEndFx();
        _activeEndFxFrames = frames;
        _activeEndFxFps = fps;
        _activeEndFxLoop = loop;
        _endFxImage.gameObject.SetActive(true);
        _endFxImage.enabled = true;
        _endFxImage.raycastTarget = false;
        _endFxImage.transform.SetAsLastSibling();
        BringRestartButtonToFront();
        _endFxCoroutine = StartCoroutine(PlayEndFxRoutine());
    }

    void BringRestartButtonToFront()
    {
        if (_restartButton == null)
            return;
        _restartButton.interactable = true;
        _restartButton.transform.SetAsLastSibling();
        if (_restartButtonImage != null)
            _restartButtonImage.raycastTarget = true;
    }

    void StopEndFx()
    {
        if (_endFxCoroutine != null)
        {
            StopCoroutine(_endFxCoroutine);
            _endFxCoroutine = null;
        }
        _activeEndFxFrames = null;
        if (_endFxImage != null)
        {
            _endFxImage.enabled = false;
            _endFxImage.sprite = null;
            _endFxImage.gameObject.SetActive(false);
        }
    }

    IEnumerator PlayEndFxRoutine()
    {
        float frameTime = 1f / Mathf.Max(1f, _activeEndFxFps);
        do
        {
            if (_activeEndFxFrames == null || _activeEndFxFrames.Length == 0)
                yield break;
            for (int i = 0; i < _activeEndFxFrames.Length; i++)
            {
                if (_endFxImage == null)
                    yield break;
                _endFxImage.sprite = _activeEndFxFrames[i];
                yield return new WaitForSecondsRealtime(frameTime);
            }
        } while (_activeEndFxLoop && _showEnd);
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

    void BuildFindLineRow(Transform card, Font storyFont, Color storyColor)
    {
        GameObject row = new GameObject("DescriptionFind", typeof(RectTransform));
        row.transform.SetParent(card, false);
        SetAnchors(row.GetComponent<RectTransform>(), 0.04f, 0.52f, 0.96f, 0.72f);

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = true;
        hlg.spacing = 2f;
        hlg.padding = new RectOffset(0, 0, 0, 0);

        Color accent = new Color(0xF5 / 255f, 0xC5 / 255f, 0x42 / 255f, 1f);
        CreateFindSegment(row.transform, "FindPrefix", "Find ", 32, storyFont, storyColor, accented: false);
        _titleFindCount = CreateFindSegment(row.transform, "FindCount", "4", 38, storyFont, accent, accented: true);
        CreateFindSegment(row.transform, "FindMid", " hidden items within ", 32, storyFont, storyColor, accented: false);
        CreateFindSegment(row.transform, "FindMinutes", "3", 38, storyFont, accent, accented: true);
        CreateFindSegment(row.transform, "FindSuffix", " minutes.", 32, storyFont, storyColor, accented: false);
    }

    static Text CreateFindSegment(
        Transform parent,
        string name,
        string content,
        int fontSize,
        Font font,
        Color color,
        bool accented)
    {
        Text text = CreateText(parent, name, content, fontSize, TextAnchor.MiddleCenter, FontStyle.Normal, font);
        text.color = color;
        text.supportRichText = false;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.alignByGeometry = false;

        ContentSizeFitter fit = text.gameObject.AddComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (accented)
        {
            Outline outline = text.gameObject.AddComponent<Outline>();
            outline.effectColor = new Color(0.05f, 0.05f, 0.08f, 1f);
            outline.effectDistance = new Vector2(2.2f, -2.2f);
            Shadow shadow = text.gameObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0.05f, 0.05f, 0.08f, 0.95f);
            shadow.effectDistance = new Vector2(-2.2f, 2.2f);
        }

        return text;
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

        // Match intro description font (Titan One).
        Font labelFont = _titleFont != null ? _titleFont : _bodyFont;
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

        Text titleText = CreateText(col.transform, "Label", title, 22, TextAnchor.MiddleCenter, FontStyle.Normal, labelFont);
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
        // Filled triangles read thicker than thin arrow glyphs.
        string top = isArrows ? "▲" : "W";
        string bl = isArrows ? "◀" : "A";
        string bm = isArrows ? "▼" : "S";
        string br = isArrows ? "▶" : "D";

        int keySize = isArrows ? 32 : 30;
        CreateSquareKey(pad.transform, top, 1, 1, 3, 2, keySize);
        CreateSquareKey(pad.transform, bl, 0, 0, 3, 2, keySize);
        CreateSquareKey(pad.transform, bm, 1, 0, 3, 2, keySize);
        CreateSquareKey(pad.transform, br, 2, 0, 3, 2, keySize);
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

        Text titleText = CreateText(col.transform, "Label", title, 22, TextAnchor.MiddleCenter, FontStyle.Normal, labelFont);
        SetAnchors(titleText.GetComponent<RectTransform>(), 0.05f, 0.78f, 0.95f, 1f);
        titleText.color = labelColor;

        CreateKeyCap(
            col.transform,
            "Key_SPACE",
            "SPACE",
            new Vector2(0.08f, 0.18f),
            new Vector2(0.92f, 0.62f),
            28,
            KeyCapStyle.White);
    }

    void CreateSquareKey(Transform pad, string label, int col, int row, int cols, int rows, int fontSize = 24)
    {
        float gap = 0.06f;
        float cellW = 1f / cols;
        float cellH = 1f / rows;
        Vector2 min = new Vector2(col * cellW + gap * 0.5f, row * cellH + gap * 0.5f);
        Vector2 max = new Vector2((col + 1) * cellW - gap * 0.5f, (row + 1) * cellH - gap * 0.5f);
        CreateKeyCap(pad, "Key_" + label, label, min, max, fontSize, KeyCapStyle.White);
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
        // Blank keycap frame + intro font glyph (avoid baked letter sprites so fonts match).
        Sprite keySprite = LoadSquareKeySprite(KeyCapStyle.White)
                           ?? LoadUiSprite("UI/PastelPop/Buttons/button_primary_blue_lg_default", new Vector4(32f, 34f, 32f, 32f));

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
            img.type = Image.Type.Sliced;
            img.color = Color.white;
        }
        else
        {
            img.color = new Color(0.96f, 0.97f, 1f, 1f);
        }

        // Same intro font for WASD / SPACE; arrows stay filled triangles + bold.
        bool isArrow = label == "▲" || label == "▼" || label == "◀" || label == "▶";
        Font keyFont = isArrow
            ? (_bodyFont != null ? _bodyFont : _titleFont)
            : (_titleFont != null ? _titleFont : _bodyFont);
        FontStyle glyphStyle = isArrow ? FontStyle.Bold : FontStyle.Normal;
        Text text = CreateText(go.transform, "Label", label, fontSize, TextAnchor.MiddleCenter, glyphStyle, keyFont);
        // Stretch-fill the keycap; Titan One metrics are uneven with alignByGeometry.
        StretchLabelInParent(text, xNudge: 0f, yNudge: 4f, byGeometry: false);
        text.color = new Color(0.12f, 0.12f, 0.14f, 1f);
        text.raycastTarget = false;
    }

    static void StretchLabelInParent(Text text, float xNudge = 0f, float yNudge = 0f, bool byGeometry = true)
    {
        if (text == null)
            return;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.alignByGeometry = byGeometry;
        RectTransform rt = text.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(xNudge, yNudge);
        rt.offsetMax = new Vector2(xNudge, yNudge);
        rt.pivot = new Vector2(0.5f, 0.5f);
    }

    static void CenterLabelInParent(Text text, float xNudge = 0f, float yNudge = 0f, bool byGeometry = true)
    {
        if (text == null)
            return;
        text.alignment = TextAnchor.MiddleCenter;
        text.horizontalOverflow = HorizontalWrapMode.Overflow;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.alignByGeometry = byGeometry;
        RectTransform rt = text.GetComponent<RectTransform>();
        // Center-anchored so nudges are true pixel offsets from the button midpoint.
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = new Vector2(320f, 80f);
        rt.anchoredPosition = new Vector2(xNudge, yNudge);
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
            case "↑":
            case "▲": return "arrow_up";
            case "↓":
            case "▼": return "arrow_down";
            case "←":
            case "◀": return "arrow_left";
            case "→":
            case "▶": return "arrow_right";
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

    Image CreateHudChip(Transform parent, string name, Sprite sprite, Vector2 min, Vector2 max, Color tint)
    {
        GameObject chip = CreateSpritePanel(parent, name, sprite, tint);
        RectTransform rt = chip.GetComponent<RectTransform>();
        rt.anchorMin = min;
        rt.anchorMax = max;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return chip.GetComponent<Image>();
    }

    void BuildSpacePrompt(Transform hud, Font hudFont)
    {
        GameObject root = new GameObject("SpacePrompt", typeof(RectTransform));
        root.transform.SetParent(hud, false);
        _spacePromptRoot = root.GetComponent<RectTransform>();
        _spacePromptRoot.anchorMin = new Vector2(0.5f, 0.5f);
        _spacePromptRoot.anchorMax = new Vector2(0.5f, 0.5f);
        // Anchor point = cat head tip; prompt sits upper-left of that point.
        _spacePromptRoot.pivot = new Vector2(1f, 0f);
        _spacePromptRoot.sizeDelta = new Vector2(315f, 66f); // 210×44 × 1.5

        HorizontalLayoutGroup hlg = root.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 12f;
        hlg.padding = new RectOffset(0, 0, 0, 0);

        const float rowH = 60f; // key height × 1.5
        _promptText = CreateText(root.transform, "PressLabel", "Press", 33, TextAnchor.MiddleCenter, FontStyle.Normal, hudFont);
        _promptText.color = new Color(0.12f, 0.12f, 0.14f, 1f);
        _promptText.alignByGeometry = false;
        LayoutElement pressLe = _promptText.gameObject.AddComponent<LayoutElement>();
        pressLe.preferredWidth = 108f;
        pressLe.preferredHeight = rowH;
        pressLe.minHeight = rowH;
        pressLe.flexibleWidth = 0f;
        pressLe.flexibleHeight = 0f;
        Outline pressOutline = _promptText.gameObject.AddComponent<Outline>();
        pressOutline.effectColor = new Color(1f, 1f, 1f, 0.85f);
        pressOutline.effectDistance = new Vector2(1.8f, -1.8f);

        GameObject keyHost = new GameObject("SpaceKeyHost", typeof(RectTransform), typeof(LayoutElement));
        keyHost.transform.SetParent(root.transform, false);
        LayoutElement keyLe = keyHost.GetComponent<LayoutElement>();
        keyLe.preferredWidth = 180f;
        keyLe.preferredHeight = rowH;
        keyLe.minHeight = rowH;
        keyLe.flexibleWidth = 0f;
        keyLe.flexibleHeight = 0f;
        CreateKeyCap(
            keyHost.transform,
            "Key_SPACE",
            "SPACE",
            Vector2.zero,
            Vector2.one,
            30,
            KeyCapStyle.White);

        root.SetActive(false);
    }

    void UpdateSpacePromptFollow()
    {
        if (!_promptVisible || _spacePromptRoot == null || _canvas == null)
            return;

        CatPlayerController player = null;
        if (GameManager.Instance != null)
            player = GameManager.Instance.player;
        if (player == null)
            player = UnityEngine.Object.FindObjectOfType<CatPlayerController>();
        if (player == null)
            return;

        Camera cam = Camera.main;
        if (cam == null)
            return;

        Renderer rend = player.GetComponentInChildren<Renderer>();
        Vector3 head = rend != null
            ? new Vector3(rend.bounds.center.x, rend.bounds.max.y, rend.bounds.center.z)
            : player.transform.position + Vector3.up * 0.4f;
        // Upper-left of the cat head in camera view (nudge farther UL).
        Vector3 world = head - cam.transform.right * 0.28f + Vector3.up * 0.14f;
        Vector3 screen = cam.WorldToScreenPoint(world);
        if (screen.z <= 0.05f)
        {
            if (_spacePromptRoot.gameObject.activeSelf)
                _spacePromptRoot.gameObject.SetActive(false);
            return;
        }

        if (!_spacePromptRoot.gameObject.activeSelf)
            _spacePromptRoot.gameObject.SetActive(true);

        RectTransform canvasRt = _canvas.transform as RectTransform;
        Vector2 local;
        if (RectTransformUtility.ScreenPointToLocalPointInRectangle(canvasRt, screen, null, out local))
            _spacePromptRoot.anchoredPosition = local;
    }

    Image CreateCenteredHudChip(
        Transform parent,
        string name,
        Sprite sprite,
        Vector2 anchorCenter,
        Vector2 size,
        Color tint)
    {
        GameObject chip = CreateSpritePanel(parent, name, sprite, tint);
        RectTransform rt = chip.GetComponent<RectTransform>();
        rt.anchorMin = anchorCenter;
        rt.anchorMax = anchorCenter;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.sizeDelta = size;
        rt.anchoredPosition = Vector2.zero;
        Image img = chip.GetComponent<Image>();
        // Wave / timer art is not 9-slice — keep simple stretched sprite.
        if (sprite != null && (name == "TimerChip" || name == "ProgressChip"))
            img.type = Image.Type.Simple;
        return img;
    }

    void BuildProgressDots(Transform progressChip)
    {
        _progressDots = new Image[ProgressDotCount];
        GameObject row = new GameObject("Dots", typeof(RectTransform));
        row.transform.SetParent(progressChip, false);
        RectTransform rowRt = row.GetComponent<RectTransform>();
        // Sit to the right of the flag on hud_wave_blue.
        rowRt.anchorMin = new Vector2(0.30f, 0.18f);
        rowRt.anchorMax = new Vector2(0.94f, 0.82f);
        rowRt.offsetMin = Vector2.zero;
        rowRt.offsetMax = Vector2.zero;

        HorizontalLayoutGroup hlg = row.AddComponent<HorizontalLayoutGroup>();
        hlg.childAlignment = TextAnchor.MiddleCenter;
        hlg.childControlWidth = true;
        hlg.childControlHeight = true;
        hlg.childForceExpandWidth = false;
        hlg.childForceExpandHeight = false;
        hlg.spacing = 8f;
        hlg.padding = new RectOffset(4, 4, 0, 0);

        for (int i = 0; i < ProgressDotCount; i++)
        {
            GameObject dotGo = new GameObject("Dot" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            dotGo.transform.SetParent(row.transform, false);
            Image img = dotGo.GetComponent<Image>();
            img.sprite = _dotEmpty != null ? _dotEmpty : _dotFound;
            img.preserveAspect = true;
            img.raycastTarget = false;
            img.color = Color.white;
            LayoutElement le = dotGo.AddComponent<LayoutElement>();
            le.preferredWidth = 28f;
            le.preferredHeight = 28f;
            le.flexibleWidth = 0f;
            _progressDots[i] = img;
        }
        RefreshProgressDots(0, ProgressDotCount);
    }

    void RefreshProgressDots(int found, int total)
    {
        if (_progressDots == null)
            return;
        int slots = Mathf.Min(ProgressDotCount, Mathf.Max(1, total));
        for (int i = 0; i < _progressDots.Length; i++)
        {
            Image img = _progressDots[i];
            if (img == null)
                continue;
            bool show = i < slots;
            img.gameObject.SetActive(show);
            if (!show)
                continue;
            bool filled = i < found;
            // Prefer yellow found sprite; if missing, tint the empty circle AccentYellow.
            if (filled && _dotFound != null)
            {
                img.sprite = _dotFound;
                img.color = Color.white;
            }
            else
            {
                img.sprite = _dotEmpty != null ? _dotEmpty : _dotFound;
                img.color = filled
                    ? new Color(0xF5 / 255f, 0xC5 / 255f, 0x42 / 255f, 1f)
                    : Color.white;
            }
        }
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
        Color? labelColor = null,
        float labelXNudge = 0f,
        float labelYNudge = 0f)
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
        // Stretch to button bounds + MiddleCenter — no pixel nudges (those pushed START to bottom-right).
        StretchLabelInParent(text, xNudge: labelXNudge, yNudge: labelYNudge, byGeometry: false);
        text.color = labelColor ?? Color.white;
        text.raycastTarget = false;

        WireButtonSfx(btn);
        return btn;
    }

    static void WireButtonSfx(Button btn)
    {
        if (btn == null)
            return;
        UiSfx.EnsureExists();
        btn.onClick.AddListener(UiSfx.PlayClick);

        EventTrigger trigger = btn.gameObject.GetComponent<EventTrigger>();
        if (trigger == null)
            trigger = btn.gameObject.AddComponent<EventTrigger>();
        EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
        enter.callback.AddListener(_ => UiSfx.PlayHover());
        trigger.triggers.Add(enter);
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
