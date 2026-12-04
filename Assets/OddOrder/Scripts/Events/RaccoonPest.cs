using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using static OddOrder.ArtKit;

namespace OddOrder
{
    /// <summary>
    /// The little raccoon that sits on a station during a raccoon raid. Tapping it (or the
    /// station underneath) counts towards shooing it away.
    /// </summary>
    public class RaccoonPest : MonoBehaviour, IPointerClickHandler
    {
        private KitchenStation station;
        private Transform model;
        private Transform tail;
        private float flinch;
        private bool leaving;

        public static RaccoonPest Spawn(KitchenStation station, Color fur)
        {
            Transform perch = station.perch != null ? station.perch : station.transform;
            var go = new GameObject("Raccoon Pest");
            go.transform.SetPositionAndRotation(perch.position, perch.rotation);

            var pest = go.AddComponent<RaccoonPest>();
            pest.station = station;
            pest.Build(fur);

            var collider = go.AddComponent<SphereCollider>();
            collider.center = new Vector3(0f, 0.3f, 0f);
            collider.radius = 0.42f;

            Fx.PopIn(pest.model, 0.3f);
            Fx.Puff(perch.position + Vector3.up * 0.2f, Palette.Cream, 4);
            return pest;
        }

        /// <summary>PLACEHOLDER ART: a small sitting raccoon made of primitives. Faces +Z.</summary>
        private void Build(Color furColor)
        {
            model = Group("Model", transform);
            var fur = Mat(furColor);
            var dark = Mat(furColor.Darker(0.55f));
            var pale = Mat(Palette.Hex("DCD8E4"));

            Ball(model, "Body", new Vector3(0f, 0.2f, 0f), new Vector3(0.42f, 0.4f, 0.4f), fur);
            Ball(model, "Belly", new Vector3(0f, 0.19f, 0.13f), new Vector3(0.26f, 0.28f, 0.16f), pale);
            Ball(model, "Head", new Vector3(0f, 0.5f, 0.05f), new Vector3(0.44f, 0.34f, 0.36f), fur);
            Ball(model, "Mask", new Vector3(0f, 0.52f, 0.14f), new Vector3(0.4f, 0.13f, 0.22f), dark);
            Ball(model, "Snout", new Vector3(0f, 0.44f, 0.21f), new Vector3(0.16f, 0.11f, 0.13f), pale);
            Ball(model, "Nose", new Vector3(0f, 0.46f, 0.275f), Vector3.one * 0.05f, Mat(Palette.Ink, Finish.Glossy));
            for (int side = -1; side <= 1; side += 2)
            {
                Ball(model, "Ear", new Vector3(side * 0.16f, 0.67f, 0.03f), new Vector3(0.13f, 0.14f, 0.07f), fur);
                Ball(model, "Eye", new Vector3(side * 0.09f, 0.53f, 0.225f), Vector3.one * 0.065f, Mat(Color.white, Finish.Glossy));
                Ball(model, "Pupil", new Vector3(side * 0.09f, 0.53f, 0.25f), Vector3.one * 0.035f, Mat(Palette.Ink));
                Ball(model, "Paw", new Vector3(side * 0.13f, 0.24f, 0.2f), Vector3.one * 0.1f, dark);
            }

            tail = Group("Tail", model, new Vector3(0f, 0.12f, -0.17f));
            tail.localEulerAngles = new Vector3(-35f, 0f, 0f);
            for (int i = 0; i < 4; i++)
                Ball(tail, "Tail " + i, new Vector3(0f, 0.06f + i * 0.1f, 0f), new Vector3(0.16f - i * 0.015f, 0.13f, 0.16f - i * 0.015f), i % 2 == 0 ? fur : dark);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (leaving || station == null) return;
            var game = GameManager.Instance;
            if (game != null && game.Kitchen != null) game.Kitchen.HandleStationTap(station);
        }

        public void Flinch()
        {
            flinch = 1f;
            Fx.Puff(transform.position + Vector3.up * 0.35f, Palette.Cream, 2, 0.14f);
        }

        public void RunAway()
        {
            if (leaving) return;
            leaving = true;
            var collider = GetComponent<Collider>();
            if (collider != null) collider.enabled = false;
            StartCoroutine(RunAwayRoutine());
        }

        private IEnumerator RunAwayRoutine()
        {
            Fx.Puff(transform.position + Vector3.up * 0.2f, Palette.Cream, 4);
            Vector3 from = transform.position;
            // Hops off the counter towards the camera side and vanishes.
            Vector3 to = from + new Vector3(Random.Range(-0.6f, 0.6f), -0.9f, -1.6f);
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.45f;
                float k = Mathf.Clamp01(t);
                Vector3 p = Vector3.Lerp(from, to, k);
                p.y += Mathf.Sin(k * Mathf.PI) * 0.6f;
                transform.position = p;
                transform.localScale = Vector3.one * Mathf.Lerp(1f, 0.4f, k);
                yield return null;
            }
            Destroy(gameObject);
        }

        private void Update()
        {
            if (model == null) return;
            bool calm = SaveSystem.ReduceMotion;
            float t = Time.time;
            float bounce = calm ? 0f : Mathf.Abs(Mathf.Sin(t * 5f)) * 0.03f;
            float shake = flinch > 0f && !calm ? Mathf.Sin(t * 50f) * 0.03f * flinch : 0f;
            model.localPosition = new Vector3(shake, bounce + flinch * 0.12f, 0f);
            model.localEulerAngles = new Vector3(0f, Mathf.Sin(t * 2.2f) * (calm ? 4f : 18f), 0f);
            if (tail != null) tail.localEulerAngles = new Vector3(-35f, Mathf.Sin(t * 6f) * (calm ? 5f : 25f), 0f);
            flinch = Mathf.MoveTowards(flinch, 0f, Time.deltaTime * 3f);
        }
    }
}
