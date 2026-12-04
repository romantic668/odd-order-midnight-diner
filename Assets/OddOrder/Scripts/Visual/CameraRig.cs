using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Fixed isometric (orthographic) camera that frames the diner for any portrait screen.
    /// It fits a set world width, keeps the front of the kitchen just above the order panel,
    /// and adds a gentle sway and tiny shakes unless motion is reduced.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    [ExecuteAlways]
    public class CameraRig : MonoBehaviour
    {
        [Header("Angle")]
        [Range(20f, 70f)] public float pitch = 40f;
        [Range(-60f, 60f)] public float yaw = 12f;
        public float distance = 18f;

        [Header("Framing")]
        [Tooltip("World point (floor level, front of the kitchen) pinned near the bottom of the screen.")]
        public Vector3 anchorPoint = new Vector3(0f, 0f, -3.6f);
        [Tooltip("Where the anchor sits vertically on screen: 0 = bottom edge, 1 = top edge.")]
        [Range(0f, 0.5f)] public float anchorViewportY = 0.17f;
        [Tooltip("World width that must always be visible (controls zoom on narrow phones).")]
        public float visibleWidth = 5.2f;
        [Tooltip("World height that must always be visible (controls zoom on tablets and landscape).")]
        public float minVisibleHeight = 10.4f;

        [Header("Motion")]
        public float swayAmount = 0.06f;
        public float swaySpeed = 0.18f;

        private Camera cam;
        private float shake;

        private void OnEnable()
        {
            cam = GetComponent<Camera>();
            cam.orthographic = true;
            Frame();
        }

        /// <summary>Adds a brief camera shake (ignored when motion is reduced).</summary>
        public void Shake(float amount = 0.08f)
        {
            if (SaveSystem.ReduceMotion) return;
            shake = Mathf.Max(shake, amount);
        }

        private void LateUpdate()
        {
            Frame();
        }

        private void Frame()
        {
            if (cam == null) return;
            float aspect = Mathf.Max(0.2f, cam.aspect);

            float sizeForWidth = visibleWidth * 0.5f / aspect;
            float size = Mathf.Max(sizeForWidth, minVisibleHeight * 0.5f);
            cam.orthographicSize = size;

            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 forward = rotation * Vector3.forward;
            Vector3 up = rotation * Vector3.up;

            // Put the anchor on the optical axis, then slide the camera up so the anchor lands
            // at the requested height on screen.
            Vector3 position = anchorPoint - forward * distance;
            position += up * ((0.5f - anchorViewportY) * 2f * size);

            if (Application.isPlaying && !SaveSystem.ReduceMotion)
            {
                // Sway only behind menus: during a shift the camera holds still so tap targets never drift.
                var game = GameManager.Instance;
                if (game == null || game.State == GameState.Menu || game.State == GameState.Results)
                {
                    float t = Time.unscaledTime * swaySpeed * Mathf.PI * 2f;
                    position += rotation * new Vector3(Mathf.Sin(t) * swayAmount, Mathf.Cos(t * 0.8f) * swayAmount * 0.6f, 0f);
                }

                if (shake > 0.001f)
                {
                    position += rotation * new Vector3((Mathf.PerlinNoise(Time.unscaledTime * 40f, 0f) - 0.5f) * shake,
                        (Mathf.PerlinNoise(0f, Time.unscaledTime * 40f) - 0.5f) * shake, 0f);
                    shake = Mathf.MoveTowards(shake, 0f, Time.unscaledDeltaTime * 0.35f);
                }
            }
            else
            {
                shake = 0f;
            }

            transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Screen-centre offset in world X for a given depth, so rows can stay centred under the yawed camera.</summary>
        public static float SkewAtDepth(float yawDegrees, float z) => z * Mathf.Tan(yawDegrees * Mathf.Deg2Rad);
    }
}
