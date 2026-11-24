using UnityEngine;

/// <summary>
/// Win / lose end-screen SFX from Resources/Audio/end_win and end_lose.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class EndResultSfx : MonoBehaviour
{
    public static EndResultSfx Instance { get; private set; }

    public string winResourcesPath = "Audio/end_win";
    public string loseResourcesPath = "Audio/end_lose";

    [Range(0f, 1f)]
    public float volume = 0.85f;

    AudioSource _source;
    AudioClip _win;
    AudioClip _lose;

    public static void EnsureExists()
    {
        if (Instance != null)
            return;
        GameObject go = new GameObject("EndResultSfx");
        go.AddComponent<AudioSource>();
        go.AddComponent<EndResultSfx>();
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

        _win = Resources.Load<AudioClip>(winResourcesPath);
        _lose = Resources.Load<AudioClip>(loseResourcesPath);
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void PlayWin()
    {
        EnsureExists();
        if (Instance != null)
            Instance.PlayClip(Instance._win);
    }

    public static void PlayLose()
    {
        EnsureExists();
        if (Instance != null)
            Instance.PlayClip(Instance._lose);
    }

    void PlayClip(AudioClip clip)
    {
        if (_source == null || clip == null)
            return;
        _source.PlayOneShot(clip, volume);
    }
}
