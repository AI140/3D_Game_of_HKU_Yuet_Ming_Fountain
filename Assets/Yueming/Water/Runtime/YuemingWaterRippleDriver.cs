using UnityEngine;

namespace Yueming.Water
{
    /// <summary>
    /// Keeps waterfall impact ripples centered in world space and adds a soft pulse
    /// so the lower pool reads as living water even when the prefab is rotated/offset.
    /// </summary>
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-500)]
    public sealed class YuemingWaterRippleDriver : MonoBehaviour
    {
        [SerializeField] private Transform impactSource;
        [SerializeField] private Renderer[] waterRenderers;
        [SerializeField, Range(0f, 0.35f)] private float pulseAmount = 0.12f;
        [SerializeField, Range(0.05f, 2f)] private float pulseSpeed = 0.55f;

        private MaterialPropertyBlock _block;
        private float[] _baseRippleStrength;
        private static readonly int ImpactCenterId = Shader.PropertyToID("_ImpactCenter");
        private static readonly int RippleStrengthId = Shader.PropertyToID("_RippleStrength");

        private void Awake()
        {
            EnsureTargets();
            _block = new MaterialPropertyBlock();
            CacheBaseStrength();
        }

        private void OnEnable()
        {
            EnsureTargets();
            if (_block == null)
                _block = new MaterialPropertyBlock();
            CacheBaseStrength();
        }

        private void LateUpdate()
        {
            if (waterRenderers == null || waterRenderers.Length == 0)
                return;

            Vector3 impact = impactSource != null
                ? impactSource.position
                : transform.position;
            Vector4 impactCenter = new Vector4(impact.x, 0f, impact.z, 0f);
            float pulse = 1f + Mathf.Sin(Time.time * pulseSpeed * Mathf.PI * 2f) * pulseAmount;

            for (int i = 0; i < waterRenderers.Length; i++)
            {
                Renderer renderer = waterRenderers[i];
                if (renderer == null)
                    continue;

                renderer.GetPropertyBlock(_block);
                _block.SetVector(ImpactCenterId, impactCenter);

                float baseStrength = _baseRippleStrength != null && i < _baseRippleStrength.Length
                    ? _baseRippleStrength[i]
                    : -1f;
                if (baseStrength >= 0f)
                    _block.SetFloat(RippleStrengthId, baseStrength * pulse);

                renderer.SetPropertyBlock(_block);
            }
        }

        private void EnsureTargets()
        {
            if (impactSource == null)
            {
                Transform foam = transform.Find("05_LowerPool_Impact_Foam");
                if (foam != null)
                    impactSource = foam;
            }

            if (waterRenderers != null && waterRenderers.Length > 0)
                return;

            var list = new System.Collections.Generic.List<Renderer>(4);
            CollectRenderer(list, "02_LowerPool_Water");
            CollectRenderer(list, "06_Lower_Outward_Ripples");
            CollectRenderer(list, "05_LowerPool_Impact_Foam");
            waterRenderers = list.ToArray();
        }

        private void CollectRenderer(System.Collections.Generic.List<Renderer> list, string childName)
        {
            Transform child = transform.Find(childName);
            if (child == null)
                return;
            Renderer renderer = child.GetComponent<Renderer>();
            if (renderer != null)
                list.Add(renderer);
        }

        private void CacheBaseStrength()
        {
            if (waterRenderers == null)
            {
                _baseRippleStrength = null;
                return;
            }

            _baseRippleStrength = new float[waterRenderers.Length];
            for (int i = 0; i < waterRenderers.Length; i++)
            {
                Renderer renderer = waterRenderers[i];
                if (renderer == null || renderer.sharedMaterial == null ||
                    !renderer.sharedMaterial.HasProperty(RippleStrengthId))
                {
                    _baseRippleStrength[i] = -1f;
                    continue;
                }

                _baseRippleStrength[i] = renderer.sharedMaterial.GetFloat(RippleStrengthId);
            }
        }
    }
}
