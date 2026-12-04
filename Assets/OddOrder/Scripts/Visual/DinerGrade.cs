using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace OddOrder
{
    /// <summary>
    /// The diner's colour grade: a warm, slightly contrasty "late night, neon on, kitchen still glowing" look built
    /// from URP post-processing (colour adjustments, a soft vignette and, on devices with enough memory, a gentle bloom
    /// so the neon and bulbs glow). It is created at run time so the generated scene does not have to change, and it
    /// follows <see cref="DinerLighting"/> so a power cut also turns the grade cool and dark.
    /// </summary>
    public class DinerGrade : MonoBehaviour
    {
        [Header("Normal power")]
        public Color warmFilter = new Color(1f, 0.955f, 0.9f);
        public float postExposure = 0.12f;
        public float contrast = 14f;
        public float saturation = 10f;
        public float vignette = 0.24f;
        public float bloomIntensity = 0.32f;

        [Header("Power outage")]
        public Color coolFilter = new Color(0.72f, 0.84f, 1.05f);
        public float outageVignette = 0.42f;
        public float outageSaturation = -14f;

        private Volume volume;
        private VolumeProfile profile;
        private ColorAdjustments adjust;
        private Vignette vig;
        private Bloom bloom;
        private DinerLighting lighting;
        private float shownDim = -1f;

        private void Start()
        {
            var cam = Camera.main != null ? Camera.main : FindFirstObjectByType<Camera>();
            if (cam == null) return;
            var data = cam.GetUniversalAdditionalCameraData();
            if (data == null) return;
            data.renderPostProcessing = true;

            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            adjust = profile.Add<ColorAdjustments>();
            adjust.active = true;
            vig = profile.Add<Vignette>();
            vig.active = true;
            vig.smoothness.Override(0.55f);
            vig.rounded.Override(false);
            vig.color.Override(new Color(0.05f, 0.03f, 0.1f));

            // Bloom is the only costly effect on a phone, so very low-memory devices go without it.
            if (SystemInfo.systemMemorySize >= 3000)
            {
                bloom = profile.Add<Bloom>();
                bloom.active = true;
                bloom.threshold.Override(1.05f);
                bloom.scatter.Override(0.6f);
                bloom.tint.Override(new Color(1f, 0.9f, 0.8f));
                bloom.highQualityFiltering.Override(false);
            }

            var go = new GameObject("Diner Grade Volume");
            go.transform.SetParent(transform, false);
            volume = go.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10f;
            volume.sharedProfile = profile;

            lighting = FindFirstObjectByType<DinerLighting>();
            Apply(0f);
        }

        private void Update()
        {
            if (profile == null) return;
            float dim = lighting != null ? 1f - Mathf.InverseLerp(0.12f, 1f, lighting.Power) : 0f;
            if (Mathf.Approximately(dim, shownDim)) return;
            Apply(dim);
        }

        private void Apply(float dim)
        {
            shownDim = dim;
            adjust.postExposure.Override(Mathf.Lerp(postExposure, postExposure - 0.25f, dim));
            adjust.contrast.Override(contrast);
            adjust.saturation.Override(Mathf.Lerp(saturation, outageSaturation, dim));
            adjust.colorFilter.Override(Color.Lerp(warmFilter, coolFilter, dim));
            vig.intensity.Override(Mathf.Lerp(vignette, outageVignette, dim));
            if (bloom != null) bloom.intensity.Override(Mathf.Lerp(bloomIntensity, bloomIntensity * 1.4f, dim));
        }

        private void OnDestroy()
        {
            if (profile != null) Destroy(profile);
        }
    }
}
