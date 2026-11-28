using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Windows player only: lift ambient fill and soften shadow crush.
/// Mac / other platforms are left unchanged.
/// </summary>
public static class WindowsLightingFix
{
    const float TargetShadowStrength = 0.68f;
    const float TargetAmbientIntensity = 1.45f;
    const float FillLightIntensity = 0.3f;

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

            if (mainDirectional == null)
                mainDirectional = light;

            if (light.shadows != LightShadows.None)
                light.shadowStrength = Mathf.Min(light.shadowStrength, TargetShadowStrength);
        }

        RenderSettings.ambientIntensity = Mathf.Max(
            RenderSettings.ambientIntensity,
            TargetAmbientIntensity);

        EnsureFillLight(mainDirectional);

        Debug.Log(
            "[WindowsLightingFix] Softened directional shadows and raised ambient for Windows.");
    }

    static void EnsureFillLight(Light mainDirectional)
    {
        GameObject existing = GameObject.Find("WindowsFillLight");
        if (existing != null)
            return;

        GameObject go = new GameObject("WindowsFillLight");
        Light fill = go.AddComponent<Light>();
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
            go.transform.rotation = Quaternion.LookRotation(away.normalized);
        }
        else
        {
            go.transform.rotation = Quaternion.Euler(35f, 200f, 0f);
        }
    }
}
