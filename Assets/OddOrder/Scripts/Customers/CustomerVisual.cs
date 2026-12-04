using System.Collections;
using UnityEngine;

namespace OddOrder
{
    public enum Mood { Neutral, Happy, Delighted, Impatient, Angry }

    /// <summary>
    /// Code-driven character animation for a customer: idle bob, blinking, walking hop,
    /// mood faces and a signature reaction per personality. Works on the procedural
    /// placeholder bodies and on any replacement prefab that fills in the same slots
    /// (every slot is optional).
    /// </summary>
    public class CustomerVisual : MonoBehaviour
    {
        [Header("Rig slots (all optional)")]
        public Transform body;
        public Transform head;
        public Transform[] eyes = new Transform[0];
        public Transform mouth;
        public Transform browLeft;
        public Transform browRight;
        public Transform armLeft;
        public Transform armRight;
        public Transform tail;
        public Transform carryAnchor;
        public Transform bubbleAnchor;
        public Transform speechAnchor;

        [Header("Style")]
        public bool hovers;
        public float hoverHeight = 0.18f;
        public float idleSpeed = 1f;
        public ReactionStyle reaction;
        [Tooltip("Arm is holding a prop (notepad, phone): it keeps its pose instead of swinging.")]
        public bool lockLeftArm;
        public bool lockRightArm;

        public Mood Mood { get; private set; } = Mood.Neutral;
        public bool Walking { get; set; }
        public bool Carrying { get; set; }

        private Vector3 mouthRest = Vector3.one;
        private Vector3[] eyeRest = new Vector3[0];
        private Quaternion headRest = Quaternion.identity;
        private Quaternion armLeftRest = Quaternion.identity;
        private Quaternion armRightRest = Quaternion.identity;
        private Quaternion tailRest = Quaternion.identity;
        private float seed;
        private float nextBlink;
        private float blinkUntil;
        private bool reacting;
        private Vector3 reactionOffset;
        private Vector3 reactionEuler;
        private float reactionScale = 1f;
        private float walkBlend;

        private void Awake() => CaptureRig();

        /// <summary>Call after assigning the rig slots from code.</summary>
        public void CaptureRig()
        {
            seed = Random.value * 10f;
            if (mouth != null) mouthRest = mouth.localScale;
            eyeRest = new Vector3[eyes != null ? eyes.Length : 0];
            for (int i = 0; i < eyeRest.Length; i++) eyeRest[i] = eyes[i] != null ? eyes[i].localScale : Vector3.one;
            if (head != null) headRest = head.localRotation;
            if (armLeft != null) armLeftRest = armLeft.localRotation;
            if (armRight != null) armRightRest = armRight.localRotation;
            if (tail != null) tailRest = tail.localRotation;
            nextBlink = Time.time + Random.Range(1f, 3f);
            ApplyMood();
        }

        public void SetMood(Mood mood)
        {
            if (Mood == mood) return;
            Mood = mood;
            ApplyMood();
        }

        private void ApplyMood()
        {
            if (mouth != null)
            {
                Vector3 s = mouthRest;
                float tilt = 0f;
                switch (Mood)
                {
                    case Mood.Happy: s = Vector3.Scale(mouthRest, new Vector3(1.25f, 2.3f, 1f)); break;
                    case Mood.Delighted: s = Vector3.Scale(mouthRest, new Vector3(1.45f, 3.6f, 1f)); break;
                    case Mood.Impatient: s = Vector3.Scale(mouthRest, new Vector3(0.75f, 0.8f, 1f)); tilt = 12f; break;
                    case Mood.Angry: s = Vector3.Scale(mouthRest, new Vector3(1.05f, 0.7f, 1f)); tilt = -8f; break;
                }
                mouth.localScale = s;
                mouth.localEulerAngles = new Vector3(0f, 0f, tilt);
            }

            float brow = 0f;
            float lift = 0f;
            switch (Mood)
            {
                case Mood.Happy: lift = 0.02f; break;
                case Mood.Delighted: lift = 0.04f; break;
                case Mood.Impatient: brow = 12f; break;
                case Mood.Angry: brow = 26f; lift = -0.02f; break;
            }
            SetBrow(browLeft, -brow, lift);
            SetBrow(browRight, brow, lift);
        }

        private static void SetBrow(Transform brow, float angle, float lift)
        {
            if (brow == null) return;
            brow.localEulerAngles = new Vector3(0f, 0f, angle);
            var hold = brow.GetComponent<RestPose>();
            if (hold == null)
            {
                hold = brow.gameObject.AddComponent<RestPose>();
                hold.position = brow.localPosition;
            }
            brow.localPosition = hold.position + new Vector3(0f, lift, 0f);
        }

        private void Update()
        {
            if (body == null) return;
            bool calm = SaveSystem.ReduceMotion;
            float t = Time.time * idleSpeed + seed;
            float dt = Time.deltaTime;

            walkBlend = Mathf.MoveTowards(walkBlend, Walking ? 1f : 0f, dt * 6f);
            bool upset = Mood == Mood.Impatient || Mood == Mood.Angry;

            // Body: idle breathing, hovering, walking hop, impatient jitter, plus any reaction.
            float bob = Mathf.Sin(t * 2.2f) * 0.018f;
            float hover = hovers ? hoverHeight + Mathf.Sin(t * 1.6f) * (calm ? 0.01f : 0.05f) : 0f;
            float hop = hovers ? 0f : Mathf.Abs(Mathf.Sin(Time.time * 9f)) * 0.09f * walkBlend * (calm ? 0.3f : 1f);
            float jitter = upset && !calm ? Mathf.Sin(Time.time * (Mood == Mood.Angry ? 26f : 15f)) * (Mood == Mood.Angry ? 0.018f : 0.008f) : 0f;

            body.localPosition = new Vector3(jitter, bob + hover + hop, 0f) + reactionOffset;
            float sway = Mathf.Sin(t * 1.3f) * (calm ? 0.5f : 2.2f) + Mathf.Sin(Time.time * 9f) * 5f * walkBlend * (calm ? 0.2f : 1f);
            body.localEulerAngles = new Vector3(7f * walkBlend, 0f, sway) + reactionEuler;
            float breathe = 1f + Mathf.Sin(t * 2.2f) * 0.012f;
            body.localScale = new Vector3(reactionScale / breathe, reactionScale * breathe, reactionScale / breathe);

            if (head != null && !reacting)
                head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(t * 0.9f) * 3f, Mathf.Sin(t * 0.6f) * (calm ? 2f : 7f), 0f);

            // Arms: relaxed swing, or held forward while carrying a plate.
            float swing = Mathf.Sin(Time.time * 9f) * 28f * walkBlend + Mathf.Sin(t * 1.7f) * 4f;
            if (armLeft != null)
                armLeft.localRotation = armLeftRest * Quaternion.Euler(lockLeftArm ? swing * 0.12f : Carrying ? -70f : swing, 0f, 0f);
            if (armRight != null)
                armRight.localRotation = armRightRest * Quaternion.Euler(lockRightArm ? -swing * 0.12f : Carrying ? -70f : -swing, 0f, 0f);

            if (tail != null)
                tail.localRotation = tailRest * Quaternion.Euler(0f, Mathf.Sin(t * (upset ? 7f : 3f)) * (calm ? 6f : 22f), 0f);

            UpdateBlink();
        }

        private void UpdateBlink()
        {
            if (eyes == null || eyes.Length == 0) return;
            float now = Time.time;
            if (now >= nextBlink)
            {
                blinkUntil = now + 0.11f;
                nextBlink = now + Random.Range(2.2f, 5f);
            }
            bool closed = now < blinkUntil;
            for (int i = 0; i < eyes.Length; i++)
            {
                if (eyes[i] == null) continue;
                Vector3 rest = eyeRest[i];
                eyes[i].localScale = closed ? new Vector3(rest.x, rest.y * 0.12f, rest.z) : rest;
            }
        }

        /// <summary>Plays the personality's signature happy reaction, or a head-shake if not positive.</summary>
        public void PlayReaction(bool positive)
        {
            if (!isActiveAndEnabled) return;
            StopReaction();
            StartCoroutine(positive ? HappyRoutine() : UpsetRoutine());
        }

        private void StopReaction()
        {
            StopAllCoroutines();
            reacting = false;
            reactionOffset = Vector3.zero;
            reactionEuler = Vector3.zero;
            reactionScale = 1f;
        }

        private IEnumerator HappyRoutine()
        {
            reacting = true;
            bool calm = SaveSystem.ReduceMotion;
            float duration = calm ? 0.5f : 0.95f;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / duration;
                float k = Mathf.Clamp01(t);
                float arc = Mathf.Sin(k * Mathf.PI);

                if (calm)
                {
                    // Reduced motion: one gentle bounce for every personality.
                    reactionOffset = new Vector3(0f, arc * 0.08f, 0f);
                }
                else
                {
                    switch (reaction)
                    {
                        case ReactionStyle.Levitate:
                            reactionOffset = new Vector3(0f, arc * 0.55f, 0f);
                            reactionEuler = new Vector3(0f, k * 360f, 0f);
                            break;
                        case ReactionStyle.Scamper:
                            reactionOffset = new Vector3(Mathf.Sin(k * Mathf.PI * 6f) * 0.12f, Mathf.Abs(Mathf.Sin(k * Mathf.PI * 6f)) * 0.14f, 0f);
                            reactionEuler = new Vector3(0f, 0f, Mathf.Sin(k * Mathf.PI * 6f) * 10f);
                            break;
                        case ReactionStyle.Nod:
                            reactionOffset = new Vector3(0f, arc * 0.05f, 0f);
                            if (head != null) head.localRotation = headRest * Quaternion.Euler(Mathf.Sin(k * Mathf.PI * 5f) * 16f, 0f, 0f);
                            break;
                        case ReactionStyle.Pose:
                            reactionOffset = new Vector3(0f, arc * 0.22f, 0f);
                            reactionEuler = new Vector3(0f, arc * 28f, arc * -12f);
                            reactionScale = 1f + arc * 0.08f;
                            break;
                        case ReactionStyle.Wobble:
                            reactionOffset = new Vector3(0f, arc * 0.3f, 0f);
                            reactionEuler = new Vector3(0f, 0f, Mathf.Sin(k * Mathf.PI * 4f) * 16f);
                            reactionScale = 1f + Mathf.Sin(k * Mathf.PI * 4f) * 0.1f;
                            break;
                    }
                }
                yield return null;
            }
            StopReaction();
        }

        private IEnumerator UpsetRoutine()
        {
            reacting = true;
            bool calm = SaveSystem.ReduceMotion;
            float t = 0f;
            while (t < 1f)
            {
                t += Time.deltaTime / 0.7f;
                float k = Mathf.Clamp01(t);
                if (head != null)
                    head.localRotation = headRest * Quaternion.Euler(10f, Mathf.Sin(k * Mathf.PI * 4f) * (calm ? 8f : 24f), 0f);
                reactionScale = 1f - Mathf.Sin(k * Mathf.PI) * 0.05f;
                yield return null;
            }
            StopReaction();
        }
    }
}
