using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// One endlessly rising steam blob. Scaling stands in for fading so every puff can share
    /// a single material (keeps batching intact on mobile).
    /// </summary>
    public class SteamPuff : MonoBehaviour
    {
        public float phase;
        public float height = 0.55f;
        public float period = 2.6f;

        private Vector3 origin;
        private Vector3 fullScale;

        private void Awake()
        {
            origin = transform.localPosition;
            fullScale = transform.localScale;
        }

        private void Update()
        {
            float k = Mathf.Repeat(Time.time / period + phase, 1f);
            float sway = Mathf.Sin((k + phase) * Mathf.PI * 2f) * 0.05f;
            transform.localPosition = origin + new Vector3(sway, k * height, 0f);
            transform.localScale = fullScale * (0.3f + 0.9f * Mathf.Sin(k * Mathf.PI));
        }
    }
}
