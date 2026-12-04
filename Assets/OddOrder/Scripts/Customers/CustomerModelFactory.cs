using System.Collections.Generic;
using UnityEngine;
using static OddOrder.ArtKit;

namespace OddOrder
{
    /// <summary>
    /// PLACEHOLDER ART. Builds the five customer bodies from tinted primitives and wires up a
    /// CustomerVisual so they blink, bob and react. Models face +Z with their feet at y = 0.
    /// Assign CustomerDefinition.modelPrefab to replace any of them with final art.
    /// </summary>
    public static class CustomerModelFactory
    {
        public static CustomerVisual Build(CustomerDefinition def, Transform parent)
        {
            if (def.modelPrefab != null)
            {
                var instance = Object.Instantiate(def.modelPrefab, parent, false);
                var existing = instance.GetComponentInChildren<CustomerVisual>();
                if (existing == null)
                {
                    existing = instance.AddComponent<CustomerVisual>();
                    existing.body = instance.transform;
                }
                EnsureAnchors(existing, instance.transform, 1.8f);
                existing.reaction = def.reaction;
                existing.CaptureRig();
                return existing;
            }

            var root = Group("Model_" + def.look, parent);
            var visual = root.gameObject.AddComponent<CustomerVisual>();
            visual.body = Group("Body", root);
            visual.reaction = def.reaction;

            float top;
            switch (def.look)
            {
                case CustomerLook.Alien: top = BuildAlien(def, visual); break;
                case CustomerLook.Raccoon: top = BuildRaccoon(def, visual); break;
                case CustomerLook.Critic: top = BuildCritic(def, visual); break;
                case CustomerLook.Influencer: top = BuildInfluencer(def, visual); break;
                default: top = BuildGhost(def, visual); break;
            }

            EnsureAnchors(visual, root, top);
            visual.CaptureRig();
            return visual;
        }

        private static void EnsureAnchors(CustomerVisual visual, Transform root, float top)
        {
            if (visual.bubbleAnchor == null) visual.bubbleAnchor = Group("Bubble Anchor", root, new Vector3(0f, top + 0.12f, 0f));
            if (visual.speechAnchor == null) visual.speechAnchor = Group("Speech Anchor", root, new Vector3(0f, 0.55f, 0f));
            if (visual.carryAnchor == null)
                visual.carryAnchor = Group("Carry Anchor", visual.body != null ? visual.body : root, new Vector3(0f, 0.72f, 0.42f));
        }

        // ------------------------------------------------------------- shared parts

        private static Transform Eye(Transform head, Vector3 position, float size, Color pupilColor, List<Transform> eyes, float pupilScale = 0.55f)
        {
            var eye = Group("Eye", head, position);
            Ball(eye, "White", Vector3.zero, new Vector3(size, size, size * 0.6f), Mat(Color.white, Finish.Glossy));
            Ball(eye, "Pupil", new Vector3(0f, 0f, size * 0.24f), new Vector3(size * pupilScale, size * pupilScale, size * 0.3f), Mat(pupilColor, Finish.Glossy));
            Ball(eye, "Glint", new Vector3(size * 0.12f, size * 0.14f, size * 0.36f), Vector3.one * size * 0.16f, Mat(Color.white, Finish.Glow, 1.3f));
            eyes.Add(eye);
            return eye;
        }

        private static void Face(CustomerVisual visual, Transform head, float eyeY, float eyeZ, float spacing, float eyeSize, Color pupil,
            float mouthY, float mouthZ, Color browColor)
        {
            var eyes = new List<Transform>();
            Eye(head, new Vector3(-spacing, eyeY, eyeZ), eyeSize, pupil, eyes);
            Eye(head, new Vector3(spacing, eyeY, eyeZ), eyeSize, pupil, eyes);
            visual.eyes = eyes.ToArray();

            visual.mouth = Ball(head, "Mouth", new Vector3(0f, mouthY, mouthZ), new Vector3(0.11f, 0.028f, 0.04f), Mat(Palette.Ink)).transform;
            var brow = Mat(browColor);
            visual.browLeft = Box(head, "Brow L", new Vector3(-spacing, eyeY + eyeSize * 0.78f, eyeZ + 0.01f), new Vector3(eyeSize * 0.95f, 0.022f, 0.03f), brow).transform;
            visual.browRight = Box(head, "Brow R", new Vector3(spacing, eyeY + eyeSize * 0.78f, eyeZ + 0.01f), new Vector3(eyeSize * 0.95f, 0.022f, 0.03f), brow).transform;
        }

        private static Transform Arm(Transform body, string name, Vector3 shoulder, float length, Material sleeve, Material hand)
        {
            var arm = Group(name, body, shoulder);
            Capsule(arm, "Sleeve", new Vector3(0f, -length * 0.5f, 0f), 0.11f, length, sleeve);
            Ball(arm, "Hand", new Vector3(0f, -length, 0f), Vector3.one * 0.12f, hand);
            return arm;
        }

        private static void Feet(Transform body, Material material)
        {
            Ball(body, "Foot L", new Vector3(-0.13f, 0.05f, 0.04f), new Vector3(0.18f, 0.1f, 0.26f), material);
            Ball(body, "Foot R", new Vector3(0.13f, 0.05f, 0.04f), new Vector3(0.18f, 0.1f, 0.26f), material);
        }

        // --------------------------------------------------------------- characters

        private static float BuildAlien(CustomerDefinition def, CustomerVisual v)
        {
            var skin = Mat(def.primaryColor);
            var skinLight = Mat(def.primaryColor.Lighter(0.18f));
            var body = v.body;

            Capsule(body, "Torso", new Vector3(0f, 0.5f, 0f), 0.52f, 0.78f, skin);
            Ball(body, "Badge", new Vector3(0f, 0.56f, 0.24f), new Vector3(0.16f, 0.16f, 0.05f), Mat(def.accentColor, Finish.Emissive, 0.6f));
            Lathe(body, "Collar", new Vector3(0f, 0.83f, 0f), "alien_collar", MeshKit.Puck(0.24f, 0.07f), Mat(Palette.Steel, Finish.Glossy));
            Feet(body, Mat(def.primaryColor.Darker(0.2f)));

            var head = Group("Head", body, new Vector3(0f, 1.18f, 0f));
            v.head = head;
            Ball(head, "Skull", Vector3.zero, new Vector3(0.68f, 0.56f, 0.6f), skinLight);

            // Big glossy alien eyes instead of the standard white ones.
            var eyes = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = Group("Eye", head, new Vector3(side * 0.16f, 0.03f, 0.235f));
                eye.localEulerAngles = new Vector3(0f, side * 18f, side * -14f);
                Ball(eye, "Lens", Vector3.zero, new Vector3(0.18f, 0.23f, 0.11f), Mat(Palette.Ink, Finish.Glossy));
                Ball(eye, "Glint", new Vector3(0.035f, 0.05f, 0.05f), Vector3.one * 0.045f, Mat(Color.white, Finish.Glow, 1.4f));
                eyes.Add(eye);
            }
            v.eyes = eyes.ToArray();
            v.mouth = Ball(head, "Mouth", new Vector3(0f, -0.15f, 0.265f), new Vector3(0.1f, 0.026f, 0.04f), Mat(Palette.Ink)).transform;

            Cyl(head, "Antenna", new Vector3(0f, 0.37f, 0f), 0.03f, 0.22f, skin);
            var bulb = Ball(head, "Antenna Bulb", new Vector3(0f, 0.51f, 0f), Vector3.one * 0.11f, Mat(def.accentColor, Finish.Glow, 1.6f));
            IdleMotion.Pulse(bulb, 0.18f, 0.8f);

            v.armLeft = Arm(body, "Arm L", new Vector3(-0.3f, 0.78f, 0f), 0.36f, skin, skinLight);
            v.armRight = Arm(body, "Arm R", new Vector3(0.3f, 0.78f, 0f), 0.36f, skin, skinLight);
            v.idleSpeed = 0.8f;
            return 1.72f;
        }

        private static float BuildRaccoon(CustomerDefinition def, CustomerVisual v)
        {
            var fur = Mat(def.primaryColor);
            var pale = Mat(def.secondaryColor);
            var dark = Mat(def.primaryColor.Darker(0.55f));
            var body = v.body;

            Capsule(body, "Torso", new Vector3(0f, 0.46f, 0f), 0.56f, 0.74f, fur);
            Ball(body, "Belly", new Vector3(0f, 0.44f, 0.19f), new Vector3(0.36f, 0.42f, 0.2f), pale);
            Feet(body, dark);

            var head = Group("Head", body, new Vector3(0f, 1.06f, 0f));
            v.head = head;
            Ball(head, "Skull", Vector3.zero, new Vector3(0.7f, 0.54f, 0.56f), fur);
            for (int side = -1; side <= 1; side += 2)
            {
                Ball(head, "Ear", new Vector3(side * 0.25f, 0.27f, 0f), new Vector3(0.2f, 0.22f, 0.1f), fur);
                Ball(head, "Ear Inner", new Vector3(side * 0.25f, 0.27f, 0.035f), new Vector3(0.11f, 0.13f, 0.05f), dark);
            }
            Ball(head, "Mask", new Vector3(0f, 0.045f, 0.13f), new Vector3(0.64f, 0.2f, 0.36f), dark);
            Ball(head, "Snout", new Vector3(0f, -0.1f, 0.25f), new Vector3(0.27f, 0.18f, 0.2f), pale);
            Ball(head, "Nose", new Vector3(0f, -0.06f, 0.355f), Vector3.one * 0.075f, Mat(Palette.Ink, Finish.Glossy));
            Face(v, head, 0.055f, 0.27f, 0.15f, 0.125f, Palette.Ink, -0.17f, 0.325f, def.secondaryColor);
            v.mouth.localScale = new Vector3(0.08f, 0.022f, 0.03f);

            var tail = Group("Tail", body, new Vector3(0f, 0.3f, -0.24f));
            tail.localEulerAngles = new Vector3(-48f, 0f, 0f);
            v.tail = tail;
            float[] sizes = { 0.2f, 0.23f, 0.22f, 0.19f, 0.14f };
            for (int i = 0; i < sizes.Length; i++)
                Ball(tail, "Tail " + i, new Vector3(0f, 0.08f + i * 0.13f, 0f), new Vector3(sizes[i], 0.16f, sizes[i]), i % 2 == 0 ? fur : dark);

            v.armLeft = Arm(body, "Arm L", new Vector3(-0.31f, 0.72f, 0.02f), 0.32f, fur, dark);
            v.armRight = Arm(body, "Arm R", new Vector3(0.31f, 0.72f, 0.02f), 0.32f, fur, dark);
            v.idleSpeed = 1.5f;
            return 1.45f;
        }

        private static float BuildCritic(CustomerDefinition def, CustomerVisual v)
        {
            var suit = Mat(def.primaryColor);
            var skinColor = Palette.Hex("F2CBA8");
            var skin = Mat(skinColor);
            var ink = Mat(Palette.Ink);
            var body = v.body;

            Capsule(body, "Torso", new Vector3(0f, 0.5f, 0f), 0.5f, 0.8f, suit);
            Ball(body, "Shirt", new Vector3(0f, 0.62f, 0.19f), new Vector3(0.2f, 0.4f, 0.14f), Mat(Palette.Cream));
            Ball(body, "Bow L", new Vector3(-0.075f, 0.8f, 0.245f), new Vector3(0.13f, 0.1f, 0.05f), Mat(def.accentColor));
            Ball(body, "Bow R", new Vector3(0.075f, 0.8f, 0.245f), new Vector3(0.13f, 0.1f, 0.05f), Mat(def.accentColor));
            Ball(body, "Bow Knot", new Vector3(0f, 0.8f, 0.26f), Vector3.one * 0.055f, Mat(def.accentColor.Darker(0.2f)));
            Feet(body, ink);

            var head = Group("Head", body, new Vector3(0f, 1.18f, 0f));
            v.head = head;
            Ball(head, "Skull", Vector3.zero, new Vector3(0.56f, 0.56f, 0.54f), skin);
            Lathe(head, "Hat Brim", new Vector3(0f, 0.19f, 0f), "hat_brim", MeshKit.Puck(0.34f, 0.035f), ink, 24);
            Lathe(head, "Hat Crown", new Vector3(0f, 0.22f, 0f), "hat_crown", MeshKit.Dome(0.24f, 0.2f), ink, 24);
            Cyl(head, "Hat Band", new Vector3(0f, 0.245f, 0f), 0.49f, 0.045f, Mat(def.accentColor));

            Face(v, head, 0.02f, 0.245f, 0.12f, 0.11f, Palette.Ink, -0.185f, 0.24f, Palette.Ink);
            Ball(head, "Nose", new Vector3(0f, -0.045f, 0.28f), new Vector3(0.07f, 0.08f, 0.07f), Mat(skinColor.Darker(0.1f)));
            Ball(head, "Moustache L", new Vector3(-0.075f, -0.11f, 0.265f), new Vector3(0.15f, 0.05f, 0.05f), Mat(def.secondaryColor), new Vector3(0f, 0f, 16f));
            Ball(head, "Moustache R", new Vector3(0.075f, -0.11f, 0.265f), new Vector3(0.15f, 0.05f, 0.05f), Mat(def.secondaryColor), new Vector3(0f, 0f, -16f));
            Lathe(head, "Monocle", new Vector3(0.12f, 0.02f, 0.3f), "monocle", MeshKit.Ring(0.085f, 0.062f), Mat(Palette.Amber, Finish.Glow, 1.2f), 20, new Vector3(90f, 0f, 0f));

            v.armLeft = Arm(body, "Arm L", new Vector3(-0.3f, 0.8f, 0f), 0.36f, suit, skin);
            v.armRight = Arm(body, "Arm R", new Vector3(0.3f, 0.8f, 0f), 0.36f, suit, skin);
            // Notepad, held out in front so the critic can judge you properly.
            v.armLeft.localEulerAngles = new Vector3(-55f, 0f, 0f);
            v.lockLeftArm = true;
            Box(v.armLeft, "Notepad", new Vector3(0.04f, -0.4f, 0.04f), new Vector3(0.17f, 0.02f, 0.22f), Mat(Palette.Cream));
            Box(v.armLeft, "Notepad Spine", new Vector3(0.04f, -0.4f, 0.14f), new Vector3(0.17f, 0.03f, 0.03f), Mat(def.accentColor));
            v.idleSpeed = 0.7f;
            return 1.62f;
        }

        private static float BuildInfluencer(CustomerDefinition def, CustomerVisual v)
        {
            var hoodie = Mat(def.primaryColor);
            var hair = Mat(def.secondaryColor);
            var skinColor = Palette.Hex("C98C62");
            var skin = Mat(skinColor);
            var body = v.body;

            Capsule(body, "Torso", new Vector3(0f, 0.5f, 0f), 0.5f, 0.78f, hoodie);
            Ball(body, "Hood", new Vector3(0f, 0.85f, -0.03f), new Vector3(0.46f, 0.18f, 0.42f), Mat(def.primaryColor.Darker(0.12f)));
            Ball(body, "Star Badge", new Vector3(0.1f, 0.6f, 0.235f), new Vector3(0.1f, 0.1f, 0.04f), Mat(def.accentColor, Finish.Emissive, 0.5f));
            Feet(body, Mat(Palette.Cream));

            var head = Group("Head", body, new Vector3(0f, 1.17f, 0f));
            v.head = head;
            Ball(head, "Skull", Vector3.zero, new Vector3(0.56f, 0.55f, 0.54f), skin);
            Ball(head, "Hair Back", new Vector3(0f, 0.07f, -0.07f), new Vector3(0.62f, 0.52f, 0.5f), hair);
            Ball(head, "Fringe", new Vector3(0f, 0.21f, 0.15f), new Vector3(0.5f, 0.18f, 0.24f), hair);
            Ball(head, "Bun L", new Vector3(-0.25f, 0.32f, -0.02f), Vector3.one * 0.25f, hair);
            Ball(head, "Bun R", new Vector3(0.25f, 0.32f, -0.02f), Vector3.one * 0.25f, hair);
            Face(v, head, -0.005f, 0.245f, 0.12f, 0.12f, Palette.Hex("3A2A52"), -0.165f, 0.245f, def.secondaryColor.Darker(0.35f));
            Ball(head, "Blush L", new Vector3(-0.2f, -0.09f, 0.205f), new Vector3(0.09f, 0.05f, 0.03f), Mat(Palette.CoralPale));
            Ball(head, "Blush R", new Vector3(0.2f, -0.09f, 0.205f), new Vector3(0.09f, 0.05f, 0.03f), Mat(Palette.CoralPale));

            v.armLeft = Arm(body, "Arm L", new Vector3(-0.3f, 0.78f, 0f), 0.36f, hoodie, skin);
            v.armRight = Arm(body, "Arm R", new Vector3(0.3f, 0.78f, 0f), 0.36f, hoodie, skin);
            // Phone with a ring light, always up and ready for a photo.
            v.armRight.localEulerAngles = new Vector3(-115f, 0f, -18f);
            v.lockRightArm = true;
            var phone = Group("Phone", v.armRight, new Vector3(0f, -0.42f, 0.02f));
            phone.localEulerAngles = new Vector3(115f, 0f, 0f);
            Box(phone, "Case", Vector3.zero, new Vector3(0.12f, 0.21f, 0.025f), Mat(Palette.Ink));
            Box(phone, "Screen", new Vector3(0f, 0f, -0.014f), new Vector3(0.1f, 0.18f, 0.005f), Mat(def.accentColor, Finish.Glow, 1.3f));
            var ring = Lathe(phone, "Ring Light", new Vector3(0f, 0f, 0.02f), "ring_light", MeshKit.Ring(0.15f, 0.115f), Mat(Palette.Cream, Finish.Glow, 1.6f), 20, new Vector3(90f, 0f, 0f));
            IdleMotion.Pulse(ring, 0.05f, 0.9f);
            v.idleSpeed = 1.25f;
            return 1.66f;
        }

        private static float BuildGhost(CustomerDefinition def, CustomerVisual v)
        {
            var sheet = Mat(def.primaryColor, Finish.Ghost, 0.84f);
            var body = v.body;

            Lathe(body, "Sheet", Vector3.zero, "ghost_sheet", new[]
            {
                new Vector2(0f, 0.04f), new Vector2(0.28f, 0f), new Vector2(0.36f, 0.1f), new Vector2(0.34f, 0.5f),
                new Vector2(0.31f, 0.85f), new Vector2(0.26f, 1.06f), new Vector2(0.15f, 1.21f), new Vector2(0f, 1.26f)
            }, sheet, 24);
            for (int i = 0; i < 6; i++)
            {
                float a = i * Mathf.PI / 3f;
                Ball(body, "Hem " + i, new Vector3(Mathf.Cos(a) * 0.29f, 0.05f, Mathf.Sin(a) * 0.29f), new Vector3(0.2f, 0.16f, 0.2f), sheet);
            }
            Lathe(body, "Scarf", new Vector3(0f, 0.74f, 0f), "ghost_scarf", MeshKit.Puck(0.345f, 0.07f), Mat(def.accentColor), 24);
            Box(body, "Scarf Tail", new Vector3(0.2f, 0.62f, 0.27f), new Vector3(0.1f, 0.24f, 0.04f), Mat(def.accentColor), new Vector3(0f, 0f, -12f));

            var head = Group("Face", body, new Vector3(0f, 0.98f, 0f));
            v.head = head;
            var eyes = new List<Transform>();
            for (int side = -1; side <= 1; side += 2)
            {
                var eye = Group("Eye", head, new Vector3(side * 0.11f, 0.03f, 0.25f));
                Ball(eye, "Lens", Vector3.zero, new Vector3(0.09f, 0.13f, 0.06f), Mat(Palette.Ink, Finish.Glossy));
                Ball(eye, "Glint", new Vector3(0.015f, 0.03f, 0.03f), Vector3.one * 0.03f, Mat(Color.white, Finish.Glow, 1.4f));
                eyes.Add(eye);
                Ball(head, "Blush", new Vector3(side * 0.19f, -0.07f, 0.215f), new Vector3(0.08f, 0.045f, 0.03f), Mat(Palette.CoralPale));
            }
            v.eyes = eyes.ToArray();
            v.mouth = Ball(head, "Mouth", new Vector3(0f, -0.1f, 0.275f), new Vector3(0.07f, 0.03f, 0.04f), Mat(Palette.Ink)).transform;

            v.armLeft = Group("Arm L", body, new Vector3(-0.33f, 0.66f, 0.06f));
            Ball(v.armLeft, "Nub", new Vector3(0f, -0.04f, 0f), new Vector3(0.16f, 0.2f, 0.16f), sheet);
            v.armRight = Group("Arm R", body, new Vector3(0.33f, 0.66f, 0.06f));
            Ball(v.armRight, "Nub", new Vector3(0f, -0.04f, 0f), new Vector3(0.16f, 0.2f, 0.16f), sheet);

            v.hovers = true;
            v.hoverHeight = 0.2f;
            v.idleSpeed = 0.75f;
            return 1.62f;
        }
    }
}
