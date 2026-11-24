using UnityEngine;

/// <summary>
/// Per-item collect SFX when Space finds a scavenger-hunt object.
/// Clips load from Resources/Audio/collect_*.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class CollectSfx : MonoBehaviour
{
    public static CollectSfx Instance { get; private set; }

    public string toyPath = "Audio/collect_zhizhi";
    public string beveragePath = "Audio/collect_bottle";
    public string plugPath = "Audio/collect_electricity";
    public string yellowBagPath = "Audio/collect_magic";

    [Range(0f, 1f)]
    public float volume = 0.85f;

    AudioSource _source;
    AudioClip _toy;
    AudioClip _beverage;
    AudioClip _plug;
    AudioClip _yellowBag;
    bool _ready;
    float _busyUntil;

    public static void EnsureExists()
    {
        if (Instance != null)
        {
            Instance.Setup();
            return;
        }

        CollectSfx existing = Object.FindObjectOfType<CollectSfx>();
        if (existing != null)
        {
            existing.Setup();
            return;
        }

        GameObject go = new GameObject("CollectSfx");
        go.AddComponent<AudioSource>();
        CollectSfx sfx = go.AddComponent<CollectSfx>();
        sfx.Setup();
    }

    void Awake()
    {
        Setup();
    }

    void Setup()
    {
        if (Instance != null && Instance != this)
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            return;
        }

        Instance = this;
        if (_source == null)
            _source = GetComponent<AudioSource>();
        if (_source != null)
        {
            _source.playOnAwake = false;
            _source.loop = false;
            _source.spatialBlend = 0f;
            _source.volume = volume;
        }

        EnsureClipsLoaded();
        _ready = true;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void PlayFor(FindableItem item)
    {
        EnsureExists();
        if (Instance == null || item == null)
            return;
        Instance.PlayClip(Instance.ResolveClip(item));
    }

    /// <summary>Seconds left on the most recent collect one-shot (0 if idle).</summary>
    public static float RemainingSeconds
    {
        get
        {
            if (Instance == null)
                return 0f;
            return Mathf.Max(0f, Instance._busyUntil - Time.unscaledTime);
        }
    }

    void EnsureClipsLoaded()
    {
        if (_toy == null)
            _toy = Resources.Load<AudioClip>(toyPath);
        if (_beverage == null)
            _beverage = Resources.Load<AudioClip>(beveragePath);
        if (_plug == null)
            _plug = Resources.Load<AudioClip>(plugPath);
        if (_yellowBag == null)
            _yellowBag = Resources.Load<AudioClip>(yellowBagPath);
    }

    AudioClip ResolveClip(FindableItem item)
    {
        EnsureClipsLoaded();
        string key = ((item.gameObject != null ? item.gameObject.name : "") + " " + (item.displayName ?? ""))
            .ToLowerInvariant();

        if (key.Contains("toy"))
            return _toy;
        if (key.Contains("beverage") || key.Contains("carton"))
            return _beverage;
        if (key.Contains("plug"))
            return _plug;
        if (key.Contains("yellow") || key.Contains("bag"))
            return _yellowBag;
        return null;
    }

    void PlayClip(AudioClip clip)
    {
        if (!_ready)
            Setup();
        if (_source == null || clip == null)
            return;
        _source.PlayOneShot(clip, volume);
        float end = Time.unscaledTime + Mathf.Max(0.05f, clip.length);
        if (end > _busyUntil)
            _busyUntil = end;
    }
}
