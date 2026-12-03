using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

/// <summary>
/// Windows player only. Mac Metal already matches the reference look with the
/// scene defaults; DirectX crushes soft shadows to near-black and warms the key.
///
/// Target from Mac reference screenshot analysis:
/// - shadowed terracotta tiles keep ~60% luminance of lit tiles (not black)
/// - plaster stays cool-white in shade (lavender fill, not yellow)
/// - soft translucent shadows with tile texture still readable
/// </summary>
public static class WindowsLightingFix
{
    // Reference shadow/lit ≈ 0.60. DX needs a lower strength than Metal for that.
    const float TargetShadowStrength = 0.35f;
    const float TargetAmbientIntensity = 2.0f;
    const float TargetReflectionIntensity = 1.2f;
    const float FillLightIntensity = 0.55f;
    const float KeyColorCoolAmount = 0.75f;

    static readonly Color FillLightColor = new Color(0.88f, 0.92f, 1f, 1f);
    static bool _hooked;

    /// <summary>Called from GameManager so the fix cannot be stripped / skipped.</summary>
    public static void EnsureApplied()
    {
        if (!IsWindowsPlayer())
            return;

        Apply();
        if (_hooked)
            return;

        _hooked = true;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        EnsureApplied();
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsWindowsPlayer())
            return;
        Apply();
    }

    static bool IsWindowsPlayer()
    {
#if UNITY_EDITOR
        // Editor on Mac must not alter lighting while iterating.
        return false;
#else
        return Application.platform == RuntimePlatform.WindowsPlayer;
#endif
    }

    static void Apply()
    {
        QualitySettings.shadows = ShadowQuality.All;

        Light[] lights = Object.FindObjectsOfType<Light>();
        Light mainDirectional = RenderSettings.sun;

        for (int i = 0; i < lights.Length; i++)
        {
            Light light = lights[i];
            if (light == null || !light.enabled)
                continue;
            if (light.type != LightType.Directional)
                continue;
            if (light.gameObject.name == "WindowsFillLight")
                continue;

            if (mainDirectional == null)
                mainDirectional = light;

            light.color = Color.Lerp(light.color, Color.white, KeyColorCoolAmount);

            if (light.shadows != LightShadows.None)
            {
                light.shadows = LightShadows.Soft;
                light.shadowStrength = TargetShadowStrength;
            }
        }

        // Force cool ambient fill so shaded plaster cannot fall to black.
        RenderSettings.ambientMode = AmbientMode.Trilight;
        RenderSettings.ambientSkyColor = new Color(0.62f, 0.68f, 0.86f, 1f);
        RenderSettings.ambientEquatorColor = new Color(0.48f, 0.5f, 0.58f, 1f);
        RenderSettings.ambientGroundColor = new Color(0.28f, 0.26f, 0.24f, 1f);
        RenderSettings.ambientIntensity = TargetAmbientIntensity;
        RenderSettings.reflectionIntensity = Mathf.Max(
            RenderSettings.reflectionIntensity,
            TargetReflectionIntensity);
        RenderSettings.subtractiveShadowColor = new Color(0.58f, 0.62f, 0.75f, 1f);

        EnsureFillLight(mainDirectional);

        Debug.Log(
            "[WindowsLightingFix] Applied Mac-reference parity: shadowStrength="
            + TargetShadowStrength
            + " ambient="
            + TargetAmbientIntensity);
    }

    static void EnsureFillLight(Light mainDirectional)
    {
        GameObject existing = GameObject.Find("WindowsFillLight");
        Light fill;
        if (existing != null)
        {
            fill = existing.GetComponent<Light>();
            if (fill == null)
                fill = existing.AddComponent<Light>();
        }
        else
        {
            existing = new GameObject("WindowsFillLight");
            Object.DontDestroyOnLoad(existing);
            fill = existing.AddComponent<Light>();
        }

        fill.type = LightType.Directional;
        fill.shadows = LightShadows.None;
        fill.color = FillLightColor;
        fill.intensity = FillLightIntensity;
        fill.bounceIntensity = 0f;

        if (mainDirectional != null)
        {
            Vector3 away = -mainDirectional.transform.forward + Vector3.up * 0.85f;
            if (away.sqrMagnitude < 0.001f)
                away = Vector3.up + Vector3.right;
            existing.transform.rotation = Quaternion.LookRotation(away.normalized);
        }
        else
        {
            existing.transform.rotation = Quaternion.Euler(50f, 210f, 0f);
        }
    }
}
