using System;
using System.Collections;
using UnityEngine;

namespace OddOrder
{
    /// <summary>
    /// Lightweight world-space juice: arcs, pops, puffs and sparkles built from a handful of
    /// primitive blobs instead of particle systems. Everything runs on scaled time, so it
    /// freezes cleanly when the game is paused, and ClearAll() wipes it on restart.
    /// </summary>
    public class Fx : MonoBehaviour
    {
        private static Fx instance;
        private Transform bin;

        private static Fx Instance
        {
            get
            {
                if (instance == null)
                {
                    var go = new GameObject("FX");
                    instance = go.AddComponent<Fx>();
                    instance.bin = ArtKit.Group("Transient", go.transform);
                }
                return instance;
            }
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        /// <summary>Stops every running effect and removes its objects.</summary>
        public static void ClearAll()
        {
            if (instance == null) return;
            instance.StopAllCoroutines();
            for (int i = instance.bin.childCount - 1; i >= 0; i--)
                Destroy(instance.bin.GetChild(i).gameObject);
        }

        public static Coroutine Run(IEnumerator routine) => Instance.StartCoroutine(routine);

        public static float EaseOutBack(float t)
        {
            const float c1 = 1.70158f;
            const float c3 = c1 + 1f;
            float u = t - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        public static float EaseOutCubic(float t)
        {
            float u = 1f - t;
            return 1f - u * u * u;
        }

        // ------------------------------------------------------------------ tweens

        /// <summary>Moves a transform along a hop from its current position to a target.</summary>
        public static void Arc(Transform target, Vector3 to, float height, float duration, Action onDone = null)
        {
            if (target == null) { onDone?.Invoke(); return; }
            Run(ArcRoutine(target, () => to, height, duration, onDone));
        }

        /// <summary>Like Arc, but follows a moving destination (for example a customer's hands).</summary>
        public static void ArcTo(Transform target, Transform destination, float height, float duration, Action onDone = null)
        {
            if (target == null || destination == null) { onDone?.Invoke(); return; }
            Vector3 last = destination.position;
            Run(ArcRoutine(target, () =>
            {
                if (destination != null) last = destination.position;
                return last;
            }, height, duration, onDone));
        }

        private static IEnumerator ArcRoutine(Transform target, Func<Vector3> to, float height, float duration, Action onDone)
        {
            Vector3 from = target.position;
            float t = 0f;
            while (t < 1f && target != null)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duration);
                float k = Mathf.Clamp01(t);
                Vector3 p = Vector3.Lerp(from, to(), EaseOutCubic(k));
                p.y += Mathf.Sin(k * Mathf.PI) * height;
                target.position = p;
                yield return null;
            }
            if (target != null) target.position = to();
            onDone?.Invoke();
        }

        /// <summary>Scales in from zero with a little overshoot.</summary>
        public static void PopIn(Transform target, float duration = 0.3f)
        {
            if (target == null) return;
            Vector3 full = target.localScale;
            if (SaveSystem.ReduceMotion) return;
            target.localScale = Vector3.zero;
            Run(ScaleRoutine(target, Vector3.zero, full, duration, true));
        }

        /// <summary>Quick squash-and-stretch bump on an object that is already visible.</summary>
        public static void Punch(Transform target, float amount = 0.2f, float duration = 0.25f)
        {
            if (target == null || SaveSystem.ReduceMotion) return;
            Run(PunchRoutine(target, amount, duration));
        }

        private static IEnumerator ScaleRoutine(Transform target, Vector3 from, Vector3 to, float duration, bool overshoot)
        {
            float t = 0f;
            while (t < 1f && target != null)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duration);
                float k = Mathf.Clamp01(t);
                target.localScale = Vector3.LerpUnclamped(from, to, overshoot ? EaseOutBack(k) : EaseOutCubic(k));
                yield return null;
            }
            if (target != null) target.localScale = to;
        }

        private static IEnumerator PunchRoutine(Transform target, float amount, float duration)
        {
            Vector3 rest = target.localScale;
            float t = 0f;
            while (t < 1f && target != null)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duration);
                float wave = Mathf.Sin(Mathf.Clamp01(t) * Mathf.PI * 2f) * (1f - Mathf.Clamp01(t)) * amount;
                target.localScale = new Vector3(rest.x * (1f + wave), rest.y * (1f - wave), rest.z * (1f + wave));
                yield return null;
            }
            if (target != null) target.localScale = rest;
        }

        /// <summary>Shrinks to nothing, then destroys the object.</summary>
        public static void ShrinkAndDestroy(GameObject target, float duration = 0.25f)
        {
            if (target == null) return;
            Run(ShrinkRoutine(target, duration));
        }

        private static IEnumerator ShrinkRoutine(GameObject target, float duration)
        {
            Vector3 from = target.transform.localScale;
            float t = 0f;
            while (t < 1f && target != null)
            {
                t += Time.deltaTime / Mathf.Max(0.01f, duration);
                target.transform.localScale = Vector3.Lerp(from, Vector3.zero, Mathf.Clamp01(t));
                yield return null;
            }
            if (target != null) Destroy(target);
        }

        // ----------------------------------------------------------------- bursts

        /// <summary>Soft blobs that swell, drift up and vanish: steam, smoke, dust.</summary>
        public static void Puff(Vector3 position, Color color, int count = 5, float size = 0.22f)
        {
            if (SaveSystem.ReduceMotion) count = Mathf.Max(1, count / 2);
            var material = ArtKit.Mat(color, Finish.GlowSoft, 0.4f);
            for (int i = 0; i < count; i++)
            {
                var blob = ArtKit.Ball(Instance.bin, "Puff", position, Vector3.zero, material);
                Vector3 drift = new Vector3(UnityEngine.Random.Range(-0.25f, 0.25f), UnityEngine.Random.Range(0.5f, 0.9f), UnityEngine.Random.Range(-0.25f, 0.25f));
                Run(BurstRoutine(blob.transform, drift, size * UnityEngine.Random.Range(0.7f, 1.2f), UnityEngine.Random.Range(0.5f, 0.8f), 0f, i * 0.04f));
            }
        }

        /// <summary>Bright little sparks that fly outwards: tips, perfect serves, garnish.</summary>
        public static void Sparkle(Vector3 position, Color color, int count = 8, float spread = 0.9f)
        {
            if (SaveSystem.ReduceMotion) count = Mathf.Max(2, count / 3);
            var material = ArtKit.Mat(color, Finish.Glow, 1.5f);
            for (int i = 0; i < count; i++)
            {
                var spark = ArtKit.Ball(Instance.bin, "Spark", position, Vector3.zero, material);
                Vector3 dir = UnityEngine.Random.onUnitSphere;
                dir.y = Mathf.Abs(dir.y) + 0.4f;
                Run(BurstRoutine(spark.transform, dir * spread, UnityEngine.Random.Range(0.05f, 0.09f), UnityEngine.Random.Range(0.35f, 0.6f), 2.4f, 0f));
            }
        }

        /// <summary>A little fountain of tip coins: gold discs that pop up, spin and fall back past the counter.</summary>
        public static void Coins(Vector3 position, int count = 4)
        {
            if (SaveSystem.ReduceMotion) count = Mathf.Max(1, count / 2);
            var material = ArtKit.Mat(Palette.Amber, Finish.Glow, 0.9f);
            for (int i = 0; i < count; i++)
            {
                var coin = ArtKit.Cyl(Instance.bin, "Coin", position, 0.2f, 0.035f, material);
                coin.transform.rotation = Quaternion.Euler(UnityEngine.Random.Range(0f, 360f), 0f, UnityEngine.Random.Range(0f, 360f));
                var velocity = new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), UnityEngine.Random.Range(2.2f, 3.2f), UnityEngine.Random.Range(-0.5f, 0.3f));
                Run(CoinRoutine(coin.transform, velocity, i * 0.05f));
            }
        }

        private static IEnumerator CoinRoutine(Transform coin, Vector3 velocity, float delay)
        {
            if (coin != null) coin.gameObject.SetActive(false);
            if (delay > 0f) yield return new WaitForSeconds(delay);
            if (coin != null) coin.gameObject.SetActive(true);
            float t = 0f;
            Vector3 spin = new Vector3(UnityEngine.Random.Range(360f, 720f), 0f, UnityEngine.Random.Range(-240f, 240f));
            while (t < 0.9f && coin != null)
            {
                t += Time.deltaTime;
                velocity.y -= 9f * Time.deltaTime;
                coin.position += velocity * Time.deltaTime;
                coin.Rotate(spin * Time.deltaTime, Space.Self);
                if (t > 0.65f) coin.localScale = Vector3.one * Mathf.Max(0f, 1f - (t - 0.65f) / 0.25f);
                yield return null;
            }
            if (coin != null) Destroy(coin.gameObject);
        }

        private static IEnumerator BurstRoutine(Transform blob, Vector3 velocity, float size, float life, float gravity, float delay)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);
            float t = 0f;
            while (t < 1f && blob != null)
            {
                t += Time.deltaTime / life;
                float k = Mathf.Clamp01(t);
                velocity.y -= gravity * Time.deltaTime;
                blob.position += velocity * Time.deltaTime;
                // Swell quickly, then shrink away: reads as a fade without per-object materials.
                float scale = k < 0.25f ? k / 0.25f : 1f - (k - 0.25f) / 0.75f;
                blob.localScale = Vector3.one * (size * Mathf.Max(0f, scale));
                yield return null;
            }
            if (blob != null) Destroy(blob.gameObject);
        }
    }
}
