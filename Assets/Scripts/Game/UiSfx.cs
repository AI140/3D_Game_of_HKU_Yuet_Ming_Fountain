using UnityEngine;

/// <summary>
/// Shared UI button SFX (click + hover) loaded from Resources/Audio.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class UiSfx : MonoBehaviour
{
    public static UiSfx Instance { get; private set; }

    public string clickResourcesPath = "Audio/ui_click";
    public string hoverResourcesPath = "Audio/ui_hover";

    [Range(0f, 1f)]
    public float volume = 0.7f;

    AudioSource _source;
    AudioClip _click;
    AudioClip _hover;

    public static void EnsureExists()
    {
        if (Instance != null)
            return;
        GameObject go = new GameObject("UiSfx");
        go.AddComponent<AudioSource>();
        go.AddComponent<UiSfx>();
    }

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;

        _source = GetComponent<AudioSource>();
        _source.playOnAwake = false;
        _source.loop = false;
        _source.spatialBlend = 0f;
        _source.volume = volume;

        _click = Resources.Load<AudioClip>(clickResourcesPath);
        _hover = Resources.Load<AudioClip>(hoverResourcesPath);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void PlayClick()
    {
        EnsureExists();
        if (Instance != null)
            Instance.PlayClip(Instance._click);
    }

    public static void PlayHover()
    {
        EnsureExists();
        if (Instance != null)
            Instance.PlayClip(Instance._hover);
    }

    void PlayClip(AudioClip clip)
    {
        if (_source == null || clip == null)
            return;
        _source.PlayOneShot(clip, volume);
    }
}
