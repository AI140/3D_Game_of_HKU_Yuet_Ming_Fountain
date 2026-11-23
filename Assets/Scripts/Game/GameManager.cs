using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Scavenger-hunt flow: title → intro camera → timed search → WIN / Time's Up.
/// </summary>
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public enum Phase
    {
        Title,
        Intro,
        Playing,
        Won,
        Lost
    }

    [Header("Rules")]
    [Tooltip("Time limit in seconds (5 minutes).")]
    public float timeLimitSeconds = 300f;
    [Tooltip("Collect radius around each item.")]
    public float collectRadius = 1.5f;
    [Tooltip("If > 0, overrides auto count from FindableItems in the scene.")]
    public int requiredItemCountOverride = 0;
    [Tooltip("Layers that can block line of sight to an item.")]
    public LayerMask occlusionLayers = ~0;

    [Header("References")]
    public CatGameCamera gameCamera;
    public CatPlayerController player;
    public GameHUD hud;
    public Camera visibilityCamera;

    readonly List<FindableItem> _items = new List<FindableItem>();
    Phase _phase = Phase.Title;
    float _timeRemaining;
    FindableItem _focusedItem;
    bool _spaceConsumedThisFrame;

    public Phase CurrentPhase => _phase;
    public int FoundCount
    {
        get
        {
            int n = 0;
            for (int i = 0; i < _items.Count; i++)
            {
                if (_items[i] != null && _items[i].IsFound)
                    n++;
            }
            return n;
        }
    }

    public int RequiredCount
    {
        get
        {
            if (requiredItemCountOverride > 0)
                return requiredItemCountOverride;
            // Unique GameObjects only — avoids double-counting duplicate components.
            return Mathf.Max(1, CountUniqueItems());
        }
    }

    int CountUniqueItems()
    {
        int n = 0;
        for (int i = 0; i < _items.Count; i++)
        {
            FindableItem a = _items[i];
            if (a == null)
                continue;
            bool duplicate = false;
            for (int j = 0; j < i; j++)
            {
                FindableItem b = _items[j];
                if (b != null && b.gameObject == a.gameObject)
                {
                    duplicate = true;
                    break;
                }
            }
            if (!duplicate)
                n++;
        }
        return n;
    }

    public bool IsPromptShowing => _phase == Phase.Playing && _focusedItem != null;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (gameCamera == null)
            gameCamera = FindObjectOfType<CatGameCamera>();
        if (player == null)
            player = FindObjectOfType<CatPlayerController>();
        if (hud == null)
            hud = GetComponent<GameHUD>() ?? gameObject.AddComponent<GameHUD>();
        if (visibilityCamera == null && gameCamera != null)
            visibilityCamera = gameCamera.GetComponent<Camera>();
        if (visibilityCamera == null)
            visibilityCamera = Camera.main;

        EnsureBackgroundMusic();
    }

    void EnsureBackgroundMusic()
    {
        if (BackgroundMusic.Instance != null)
            return;
        BackgroundMusic existing = FindObjectOfType<BackgroundMusic>();
        if (existing != null)
            return;

        GameObject go = new GameObject("BackgroundMusic");
        go.transform.SetParent(transform, false);
        go.AddComponent<AudioSource>();
        go.AddComponent<BackgroundMusic>();
    }

    void Start()
    {
        RefreshItemsFromScene();
        hud.BuildIfNeeded();

        if (player != null)
            player.inputEnabled = false;

        if (gameCamera != null)
        {
            gameCamera.waitForExternalStart = true;
            gameCamera.PrepareEstablishingShot();
        }

        _phase = Phase.Title;
        hud.ShowTitle(RequiredCount);
        hud.SetProgress(0, RequiredCount);
        hud.SetTimer(timeLimitSeconds);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    void Update()
    {
        _spaceConsumedThisFrame = false;

        if (_phase == Phase.Intro)
        {
            if (gameCamera != null && !gameCamera.IsIntroPlaying)
                BeginPlaying();
            return;
        }

        if (_phase != Phase.Playing)
            return;

        _timeRemaining -= Time.deltaTime;
        hud.SetTimer(_timeRemaining);
        hud.SetProgress(FoundCount, RequiredCount);

        _focusedItem = FindBestCollectible();
        hud.SetPrompt(_focusedItem != null, _focusedItem);

        if (FoundCount >= RequiredCount)
        {
            EndWin();
            return;
        }

        if (_timeRemaining <= 0f)
            EndLose();
    }

    /// <summary>
    /// Called by CatPlayerController so Space collect takes priority over free Hit.
    /// </summary>
    public bool TryHandleSpaceCollect()
    {
        if (_spaceConsumedThisFrame)
            return true;
        if (_phase != Phase.Playing || _focusedItem == null)
            return false;

        CollectItem(_focusedItem);
        _spaceConsumedThisFrame = true;
        return true;
    }

    public bool ShouldSuppressFreeHit()
    {
        return _phase != Phase.Playing || IsPromptShowing;
    }

    public void OnStartPressed()
    {
        if (_phase != Phase.Title)
            return;

        hud.ShowPlayingHud();
        hud.SetProgress(FoundCount, RequiredCount);
        hud.SetTimer(timeLimitSeconds);
        hud.SetPrompt(false, null);

        _phase = Phase.Intro;
        if (gameCamera != null)
            gameCamera.BeginIntro();
        else
            BeginPlaying();
    }

    public void RestartGame()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }

    public void RegisterItem(FindableItem item)
    {
        if (item == null || _items.Contains(item))
            return;
        _items.Add(item);
        if (hud != null && _phase != Phase.Title)
            hud.SetProgress(FoundCount, RequiredCount);
    }

    public void UnregisterItem(FindableItem item)
    {
        _items.Remove(item);
    }

    void BeginPlaying()
    {
        _phase = Phase.Playing;
        _timeRemaining = timeLimitSeconds;
        if (player != null)
            player.inputEnabled = true;
        hud.ShowPlayingHud();
        hud.SetProgress(FoundCount, RequiredCount);
        hud.SetTimer(_timeRemaining);
    }

    void EndWin()
    {
        _phase = Phase.Won;
        if (player != null)
            player.inputEnabled = false;
        hud.SetPrompt(false, null);
        hud.ShowWin(FoundCount, RequiredCount);
    }

    void EndLose()
    {
        _phase = Phase.Lost;
        if (player != null)
            player.inputEnabled = false;
        hud.SetPrompt(false, null);
        hud.ShowTimesUp(FoundCount, RequiredCount);
    }

    void CollectItem(FindableItem item)
    {
        if (item == null || item.IsFound)
            return;

        item.MarkFound();
        _focusedItem = null;
        hud.SetPrompt(false, null);
        hud.SetProgress(FoundCount, RequiredCount);
        CollectSfx.PlayFor(item);

        // Light feedback: play the Space / Hit animation if available.
        if (player != null)
            player.PlayCollectReaction();
    }

    void RefreshItemsFromScene()
    {
        _items.Clear();
        FindableItem[] found = FindObjectsOfType<FindableItem>();
        for (int i = 0; i < found.Length; i++)
            RegisterItem(found[i]);
    }

    FindableItem FindBestCollectible()
    {
        if (player == null || visibilityCamera == null)
            return null;

        FindableItem best = null;
        float bestDist = float.MaxValue;
        Vector3 playerPos = player.transform.position;

        for (int i = 0; i < _items.Count; i++)
        {
            FindableItem item = _items[i];
            if (item == null || !item.isActiveAndEnabled || item.IsFound)
                continue;

            Vector3 focus = item.FocusWorldPosition;
            float dist = Vector3.Distance(playerPos, focus);
            if (dist > collectRadius)
                continue;

            if (!IsVisibleOnScreen(focus, item))
                continue;

            if (dist < bestDist)
            {
                bestDist = dist;
                best = item;
            }
        }

        return best;
    }

    bool IsVisibleOnScreen(Vector3 worldPos, FindableItem item)
    {
        Vector3 vp = visibilityCamera.WorldToViewportPoint(worldPos);
        if (vp.z <= 0.05f)
            return false;
        if (vp.x < 0.02f || vp.x > 0.98f || vp.y < 0.02f || vp.y > 0.98f)
            return false;

        Vector3 camPos = visibilityCamera.transform.position;
        Vector3 toItem = worldPos - camPos;
        float dist = toItem.magnitude;
        if (dist < 0.05f)
            return true;

        Vector3 dir = toItem / dist;
        // Ignore tiny epsilon so we don't self-hit the camera collider.
        if (Physics.Raycast(camPos, dir, out RaycastHit hit, dist - 0.05f, occlusionLayers, QueryTriggerInteraction.Ignore))
        {
            if (hit.transform == item.transform || hit.transform.IsChildOf(item.transform))
                return true;
            // Something else is blocking the item.
            return false;
        }

        return true;
    }
}
