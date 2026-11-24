using UnityEngine;

namespace Yueming.Water
{
    [DefaultExecutionOrder(-1000)]
    [DisallowMultipleComponent]
    public sealed class YuemingWaterFrameRate : MonoBehaviour
    {
        [SerializeField, Range(30, 120)]
        private int targetFrameRate = 60;

        [SerializeField]
        private bool disableVSync = true;

        private void Awake()
        {
            ApplyFrameRate();
        }

        private void OnValidate()
        {
            if (Application.isPlaying)
                ApplyFrameRate();
        }

        private void ApplyFrameRate()
        {
            if (disableVSync)
                QualitySettings.vSyncCount = 0;

            Application.targetFrameRate = targetFrameRate;
        }
    }
}
