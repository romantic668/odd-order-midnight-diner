using System;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OddOrder
{
    /// <summary>
    /// A tappable station in the scene (ingredient bin, cooker or garnish bar). It only knows
    /// how to look and report taps; the rules live in KitchenController and RecipeRules.
    /// </summary>
    public class KitchenStation : MonoBehaviour, IPointerClickHandler
    {
        public StationDefinition definition;

        [Header("Scene hooks")]
        [Tooltip("Prop that wobbles while the station is working.")]
        public Transform propRoot;
        [Tooltip("Where ingredients fly from and where dishes cook.")]
        public Transform workPoint;
        [Tooltip("Glowing frame shown when this is the next station to tap.")]
        public GameObject highlight;
        [Tooltip("World position of the on-screen name tag.")]
        public Transform tagAnchor;
        [Tooltip("Where a visiting critter sits when it blocks the station.")]
        public Transform perch;

        public bool Hinted { get; set; }
        public bool Working { get; private set; }
        /// <summary>0..1 while a timed action is running.</summary>
        public float WorkProgress { get; private set; }
        public bool Blocked { get; private set; }
        public string BlockerName { get; private set; }

        /// <summary>Called when the player taps a blocked station (e.g. to shoo the raccoon).</summary>
        public Action BlockerPoked;

        private Vector3 propRestPosition;
        private Vector3 propRestScale = Vector3.one;
        private Vector3 highlightRestScale = Vector3.one;
        private float nudge;

        private void Awake()
        {
            if (propRoot != null)
            {
                propRestPosition = propRoot.localPosition;
                propRestScale = propRoot.localScale;
            }
            if (highlight != null)
            {
                highlightRestScale = highlight.transform.localScale;
                highlight.SetActive(false);
            }
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            var game = GameManager.Instance;
            if (game != null && game.Kitchen != null) game.Kitchen.HandleStationTap(this);
        }

        public void SetWorking(bool working, float progress = 0f)
        {
            Working = working;
            WorkProgress = working ? Mathf.Clamp01(progress) : 0f;
        }

        public void SetBlocked(string blockerName, Action onPoked)
        {
            Blocked = true;
            BlockerName = blockerName;
            BlockerPoked = onPoked;
        }

        public void ClearBlocked()
        {
            Blocked = false;
            BlockerName = null;
            BlockerPoked = null;
        }

        /// <summary>Small bounce when the station is used (or a shake when the tap was wrong).</summary>
        public void Nudge(bool wrong = false)
        {
            nudge = wrong ? -1f : 1f;
        }

        public void ResetStation()
        {
            Hinted = false;
            SetWorking(false);
            ClearBlocked();
            nudge = 0f;
        }

        private void Update()
        {
            bool calm = SaveSystem.ReduceMotion;

            if (highlight != null)
            {
                bool show = Hinted && !Blocked;
                if (highlight.activeSelf != show) highlight.SetActive(show);
                if (show)
                {
                    float pulse = calm ? 1f : 1f + Mathf.Sin(Time.unscaledTime * 5f) * 0.04f;
                    highlight.transform.localScale = highlightRestScale * pulse;
                }
            }

            if (propRoot == null) return;

            Vector3 offset = Vector3.zero;
            Vector3 scale = propRestScale;

            if (Working && !calm)
                offset += new Vector3(Mathf.Sin(Time.time * 38f) * 0.008f, Mathf.Abs(Mathf.Sin(Time.time * 19f)) * 0.012f, 0f);

            if (nudge != 0f)
            {
                float amount = Mathf.Abs(nudge);
                if (nudge > 0f)
                {
                    // Squash and stretch for a correct tap.
                    float wave = Mathf.Sin(amount * Mathf.PI) * (calm ? 0.04f : 0.12f);
                    scale = new Vector3(propRestScale.x * (1f + wave), propRestScale.y * (1f - wave), propRestScale.z * (1f + wave));
                }
                else if (!calm)
                {
                    // Side-to-side "nope" shake for a wrong tap.
                    offset.x += Mathf.Sin(amount * Mathf.PI * 6f) * 0.03f * amount;
                }
                nudge = Mathf.MoveTowards(nudge, 0f, Time.deltaTime * 4f);
            }

            propRoot.localPosition = propRestPosition + offset;
            propRoot.localScale = scale;
        }
    }
}
