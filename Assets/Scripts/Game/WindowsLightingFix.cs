using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Windows player only: tame blown-out whites while keeping some ambient fill.
/// Mac / other platforms are left unchanged.
/// </summary>
public static class WindowsLightingFix
{
    // DirectX often reads brighter than Metal — pull key light / ambient down.
    const float TargetDirectionalIntensity = 0.55f;
    const float TargetAmbientIntensity = 0.85f;
    const float TargetShadowStrength = 0.7f;
    const float FillLightIntensity = 0.08f;
    const float ReflectionIntensity = 0.75f;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
        if (!IsWindowsPlayer())
            return;

        Apply();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (!IsWindowsPlayer())
            return;
        Apply();
    }

    static bool IsWindowsPlayer()
    {
        return Application.platform == RuntimePlatform.WindowsPlayer;
    }

    static void Apply()
    {
        Light[] lights = Object.FindObjectsOfType<Light>();
        Light mainDirectional = RenderSettings.sun;

        for (int i = 0; i < lights.Length; i++)
        {
            Light light = lights[i];
            if (light == null || !light.enabled)
                continue;
            if (light.type != LightType.Directional)
                continue;

            // Skip our own fill light — configured separately.
            if (light.gameObject.name == "WindowsFillLight")
                continue;

            if (mainDirectional == null)
                mainDirectional = light;

            light.intensity = Mathf.Min(light.intensity, TargetDirectionalIntensity);

            if (light.shadows != LightShadows.None)
                light.shadowStrength = Mathf.Min(light.shadowStrength, TargetShadowStrength);
        }

        // Cap ambient / reflections so skybox + HDR does not blow out white plaster.
        RenderSettings.ambientIntensity = Mathf.Min(
            RenderSettings.ambientIntensity,
            TargetAmbientIntensity);
        RenderSettings.reflectionIntensity = Mathf.Min(
            RenderSettings.reflectionIntensity,
            ReflectionIntensity);

        EnsureFillLight(mainDirectional);

        Debug.Log(
            "[WindowsLightingFix] Reduced key/ambient intensity for Windows to reduce overexposure.");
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
            fill = existing.AddComponent<Light>();
        }

        fill.type = LightType.Directional;
        fill.shadows = LightShadows.None;
        fill.color = new Color(0.78f, 0.85f, 0.98f, 1f);
        fill.intensity = FillLightIntensity;
        fill.bounceIntensity = 0f;

        if (mainDirectional != null)
        {
            Vector3 away = -mainDirectional.transform.forward + Vector3.up * 0.4f;
            if (away.sqrMagnitude < 0.001f)
                away = Vector3.up + Vector3.right;
            existing.transform.rotation = Quaternion.LookRotation(away.normalized);
        }
        else
        {
            existing.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
        }
    }
}
