using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Standalone players built with batchmode -nographics ship with a zeroed
/// ambient probe and no GeneratedSkyboxReflection cubemap. Editor Play Mode
/// regenerates those from the skybox, which is why lighting looked fine there
/// and in the Nov 24 GUI build, but wrong in later packs.
///
/// SH coefficients below were extracted from the known-good
/// Desktop/Meow's Fountain Scanvenger.app (built 2026-11-24 18:51).
/// </summary>
public static class EnvironmentLightingBootstrap
{
    // Unity SphericalHarmonicsL2 layout: 3 channels * 9 coefficients.
    // Values from old pack RenderSettings.m_AmbientProbe.
    static readonly float[] Nov24AmbientProbe =
    {
        // channel R (DC .. L2)
        0.4510842263698578f,
        0.1279294490814209f,
        0.059688203036785126f,
        0.2640652358531952f,
        0.07213269919157028f,
        0.01280338317155838f,
        -0.01694326288998127f,
        0.06585293263196945f,
        0.12156958878040314f,
        // channel G
        0.4340701997280121f,
        0.13747042417526245f,
        0.038083940744400024f,
        0.17471925914287567f,
        0.058063801378011703f,
        0.008358493447303772f,
        -0.013017866760492325f,
        0.0421362966299057f,
        0.09375180304050446f,
        // channel B
        0.6566132307052612f,
        0.23470374941825867f,
        0.022943243384361267f,
        0.1417517364025116f,
        0.06029369682073593f,
        0.005327682942152023f,
        -0.015601985156536102f,
        0.027653275057673454f,
        0.10012748837471008f,
    };

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    static void Bootstrap()
    {
#if UNITY_EDITOR
        return;
#else
        // Windows keeps its own DirectX compensation in WindowsLightingFix.
        if (Application.platform != RuntimePlatform.OSXPlayer)
            return;

        ApplyNov24Probe("startup");
        DynamicGI.UpdateEnvironment();
        // UpdateEnvironment can briefly clear the probe; re-assert the known-good values.
        ApplyNov24Probe("post-UpdateEnvironment");
#endif
    }

    static void ApplyNov24Probe(string reason)
    {
        SphericalHarmonicsL2 before = RenderSettings.ambientProbe;
        float energyBefore = 0f;
        for (int rgb = 0; rgb < 3; rgb++)
            energyBefore += Mathf.Abs(before[rgb, 0]);

        var restored = new SphericalHarmonicsL2();
        int i = 0;
        for (int rgb = 0; rgb < 3; rgb++)
        {
            for (int c = 0; c < 9; c++, i++)
                restored[rgb, c] = Nov24AmbientProbe[i];
        }

        RenderSettings.ambientMode = AmbientMode.Skybox;
        RenderSettings.ambientProbe = restored;
        RenderSettings.ambientIntensity = 1f;
        RenderSettings.reflectionIntensity = 1f;
        RenderSettings.subtractiveShadowColor = new Color(0.42f, 0.478f, 0.627f, 1f);

        Debug.Log(
            "[EnvironmentLightingBootstrap] Applied Nov24 ambient probe ("
            + reason
            + ") energyBefore="
            + energyBefore);
    }
}
