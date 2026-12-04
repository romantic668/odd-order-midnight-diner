using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Controls the diner's mood lighting and the power-outage dim. Mains-powered lights fade
    /// down while battery-powered neon stays on, so the kitchen gets moody but never unreadable.
    /// </summary>
    public class DinerLighting : MonoBehaviour
    {
        [Header("Mains power (dimmed in an outage)")]
        public Light keyLight;
        public Light[] warmLights = new Light[0];
        [Tooltip("Glowing bulbs, halos and lit signs that switch off with the power.")]
        public GameObject[] poweredGlows = new GameObject[0];

        [Header("Battery powered (stay on)")]
        public Light[] accentLights = new Light[0];
        [Tooltip("Objects only shown during an outage, e.g. emergency strips.")]
        public GameObject[] emergencyGlows = new GameObject[0];

        [Header("Ambient colours")]
        public Color ambientSky = new Color(0.42f, 0.36f, 0.5f);
        public Color ambientEquator = new Color(0.36f, 0.28f, 0.34f);
        public Color ambientGround = new Color(0.22f, 0.16f, 0.2f);
        public Color outageSky = new Color(0.16f, 0.24f, 0.42f);
        public Color outageEquator = new Color(0.1f, 0.16f, 0.3f);
        public Color outageGround = new Color(0.05f, 0.07f, 0.14f);

        [Tooltip("Seconds for a full fade between powered and dimmed.")]
        public float fadeSeconds = 0.8f;

        private float keyIntensity;
        private float[] warmIntensity = new float[0];
        private float[] accentIntensity = new float[0];
        private float power = 1f;
        private float target = 1f;
        private float flickerUntil;
        private bool captured;

        /// <summary>Current power level, 0..1.</summary>
        public float Power => power;

        private void Awake() => Capture();

        private void Capture()
        {
            if (captured) return;
            captured = true;
            if (keyLight != null) keyIntensity = keyLight.intensity;
            warmIntensity = new float[warmLights.Length];
            for (int i = 0; i < warmLights.Length; i++) warmIntensity[i] = warmLights[i] != null ? warmLights[i].intensity : 0f;
            accentIntensity = new float[accentLights.Length];
            for (int i = 0; i < accentLights.Length; i++) accentIntensity[i] = accentLights[i] != null ? accentLights[i].intensity : 0f;
        }

        /// <summary>1 = fully lit, lower = dimmed. Never goes fully dark so the kitchen stays readable.</summary>
        public void SetPower(float level, bool instant = false)
        {
            Capture();
            float clamped = Mathf.Clamp(level, 0.12f, 1f);
            // A short flicker sells the outage, unless the player asked for no flashing.
            if (!instant && !SaveSystem.ReduceMotion && !Mathf.Approximately(clamped, target))
                flickerUntil = Time.time + 0.45f;
            target = clamped;
            if (instant)
            {
                power = target;
                flickerUntil = 0f;
                Apply(power);
            }
        }

        private void Update()
        {
            if (!captured) Capture();
            bool changing = !Mathf.Approximately(power, target);
            bool flickering = Time.time < flickerUntil;
            if (!changing && !flickering) return;

            power = Mathf.MoveTowards(power, target, Time.deltaTime / Mathf.Max(0.05f, fadeSeconds));
            float shown = power;
            if (flickering)
                shown *= Mathf.PerlinNoise(Time.time * 12f, 0.3f) > 0.5f ? 1f : 0.7f; // gentle: 2-3 dips, never strobing
            Apply(shown);
        }

        private void Apply(float level)
        {
            if (keyLight != null) keyLight.intensity = keyIntensity * level;
            for (int i = 0; i < warmLights.Length; i++)
                if (warmLights[i] != null) warmLights[i].intensity = warmIntensity[i] * level;

            // Neon gets a touch brighter in the dark so it carries the scene.
            float dim = 1f - Mathf.InverseLerp(0.12f, 1f, level);
            for (int i = 0; i < accentLights.Length; i++)
                if (accentLights[i] != null) accentLights[i].intensity = accentIntensity[i] * (1f + dim * 0.6f);

            RenderSettings.ambientSkyColor = Color.Lerp(ambientSky, outageSky, dim);
            RenderSettings.ambientEquatorColor = Color.Lerp(ambientEquator, outageEquator, dim);
            RenderSettings.ambientGroundColor = Color.Lerp(ambientGround, outageGround, dim);

            bool powered = level > 0.6f;
            for (int i = 0; i < poweredGlows.Length; i++)
                if (poweredGlows[i] != null && poweredGlows[i].activeSelf != powered) poweredGlows[i].SetActive(powered);
            for (int i = 0; i < emergencyGlows.Length; i++)
                if (emergencyGlows[i] != null && emergencyGlows[i].activeSelf == powered) emergencyGlows[i].SetActive(!powered);
        }
    }
}
