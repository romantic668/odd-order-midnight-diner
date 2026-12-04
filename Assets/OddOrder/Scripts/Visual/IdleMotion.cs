using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Small looping ambient motion (bob, spin, pulse) for props and details: floating soup,
    /// ceiling fan, orbiting droplets, neon signs. Calms right down when "Reduce flashing
    /// and motion" is on.
    /// </summary>
    public class IdleMotion : MonoBehaviour
    {
        public Vector3 bobOffset = Vector3.zero;
        public float bobSpeed = 1f;
        public Vector3 spinDegreesPerSecond = Vector3.zero;
        public float pulseAmount;
        public float pulseSpeed = 1f;
        public float phase;
        [Tooltip("Keep moving at full strength even when motion is reduced (slow, non-distracting loops only).")]
        public bool ignoreReduceMotion;

        private Vector3 basePosition;
        private Vector3 baseScale;
        private bool captured;

        private void OnEnable()
        {
            if (captured) return;
            basePosition = transform.localPosition;
            baseScale = transform.localScale;
            captured = true;
        }

        private void Update()
        {
            float strength = !ignoreReduceMotion && SaveSystem.ReduceMotion ? 0.15f : 1f;
            float t = Time.time;

            if (bobOffset != Vector3.zero)
                transform.localPosition = basePosition + bobOffset * (Mathf.Sin((t * bobSpeed + phase) * Mathf.PI * 2f) * strength);

            if (spinDegreesPerSecond != Vector3.zero)
                transform.Rotate(spinDegreesPerSecond * (Time.deltaTime * strength), Space.Self);

            if (pulseAmount != 0f)
                transform.localScale = baseScale * (1f + Mathf.Sin((t * pulseSpeed + phase) * Mathf.PI * 2f) * pulseAmount * strength);
        }

        public static IdleMotion Bob(GameObject go, Vector3 offset, float speed, float phase = 0f)
        {
            var m = go.AddComponent<IdleMotion>();
            m.bobOffset = offset;
            m.bobSpeed = speed;
            m.phase = phase;
            return m;
        }

        public static IdleMotion Spin(GameObject go, Vector3 degreesPerSecond)
        {
            var m = go.AddComponent<IdleMotion>();
            m.spinDegreesPerSecond = degreesPerSecond;
            return m;
        }

        public static IdleMotion Pulse(GameObject go, float amount, float speed, float phase = 0f)
        {
            var m = go.AddComponent<IdleMotion>();
            m.pulseAmount = amount;
            m.pulseSpeed = speed;
            m.phase = phase;
            return m;
        }
    }
}
