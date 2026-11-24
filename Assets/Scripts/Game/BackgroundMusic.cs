using UnityEngine;

/// <summary>
/// Loops a background music clip for the whole session.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class BackgroundMusic : MonoBehaviour
{
    public static BackgroundMusic Instance { get; private set; }

    [Header("Clip")]
    [Tooltip("Optional assign in Inspector. If empty, loads Resources/Audio/background_music.")]
    public AudioClip musicClip;
    public string resourcesPath = "Audio/background_music";

    [Header("Playback")]
    [Range(0f, 1f)]
    public float volume = 0.45f;
    public bool playOnStart = true;
    public bool loop = true;
    public bool persistAcrossScenes = false;

    AudioSource _source;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        if (persistAcrossScenes)
            DontDestroyOnLoad(gameObject);

        _source = GetComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = loop;
        _source.volume = volume;
        _source.spatialBlend = 0f; // 2D

        if (musicClip == null && !string.IsNullOrEmpty(resourcesPath))
            musicClip = Resources.Load<AudioClip>(resourcesPath);

        if (musicClip != null)
            _source.clip = musicClip;
    }

    void Start()
    {
        if (playOnStart)
            Play();
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void Play()
    {
        if (_source == null)
            return;
        if (_source.clip == null && musicClip != null)
            _source.clip = musicClip;
        if (_source.clip == null)
        {
            Debug.LogWarning("[BackgroundMusic] No music clip found at Resources/" + resourcesPath);
            return;
        }
        if (!_source.isPlaying)
            _source.Play();
    }

    public void Stop()
    {
        if (_source != null && _source.isPlaying)
            _source.Stop();
    }

    public void SetVolume(float v)
    {
        volume = Mathf.Clamp01(v);
        if (_source != null)
            _source.volume = volume;
    }
}
