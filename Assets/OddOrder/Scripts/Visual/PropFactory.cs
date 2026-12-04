using UnityEngine;
using static OddOrder.ArtKit;

namespace OddOrder
{
    /// <summary>
    /// PLACEHOLDER ART. Builds every food item, finished dish and station prop from tinted
    /// primitives so the game runs with no imported models. Keys match StationDefinition.propKey
    /// and DishDefinition.propKey; assign a prefab on the definition to override any of them.
    /// </summary>
    public static class PropFactory
    {
        public const string Broth = "broth";
        public const string Noodles = "noodles";
        public const string Potato = "potato";
        public const string Bun = "bun";
        public const string Patty = "patty";
        public const string Cheese = "cheese";
        public const string Garnish = "garnish";
        public const string Stove = "stove";
        public const string Fryer = "fryer";
        public const string Grill = "grill";

        public const string DishSoup = "dish_soup";
        public const string DishNoodles = "dish_noodles";
        public const string DishFries = "dish_fries";
        public const string DishBurger = "dish_burger";

        private static readonly Color BunColor = Palette.Hex("E9A552");
        private static readonly Color PattyColor = Palette.Hex("7C4A30");
        private static readonly Color PotatoColor = Palette.Hex("D8A45C");
        private static readonly Color CheeseColor = Palette.Hex("FFE9A6");
        private static readonly Color NoodleColor = Palette.Hex("FFE2A0");
        private static readonly Color FryColor = Palette.Hex("FFC94D");
        private static readonly Color BrothColor = Palette.Hex("38D6C8");

        // ------------------------------------------------------------------ items

        /// <summary>A single ingredient as it appears on the plate, in icons and on its station.</summary>
        public static Transform BuildItem(string key, Transform parent, string name = null)
        {
            var root = Group(name ?? "Item_" + key, parent);
            switch (key)
            {
                case Broth:
                    Lathe(root, "Bowl", Vector3.zero, "bowl_small", MeshKit.Bowl(0.2f, 0.14f), Mat(Palette.Cream, Finish.Glossy));
                    Cyl(root, "Broth", new Vector3(0f, 0.105f, 0f), 0.35f, 0.02f, Mat(BrothColor, Finish.Emissive, 0.55f));
                    Ball(root, "Star A", new Vector3(-0.06f, 0.125f, 0.03f), Vector3.one * 0.04f, Mat(Palette.Butter, Finish.Glow, 1.4f));
                    Ball(root, "Star B", new Vector3(0.07f, 0.125f, -0.04f), Vector3.one * 0.03f, Mat(Palette.Butter, Finish.Glow, 1.4f));
                    Ball(root, "Star C", new Vector3(0.01f, 0.125f, 0.09f), Vector3.one * 0.025f, Mat(Palette.Cream, Finish.Glow, 1.4f));
                    break;

                case Cheese:
                    Lathe(root, "Wheel", Vector3.zero, "cheese_wheel", MeshKit.Puck(0.17f, 0.12f), Mat(CheeseColor));
                    Ball(root, "Crater A", new Vector3(-0.06f, 0.115f, 0.04f), new Vector3(0.08f, 0.03f, 0.08f), Mat(CheeseColor.Darker(0.18f)));
                    Ball(root, "Crater B", new Vector3(0.07f, 0.115f, -0.02f), new Vector3(0.06f, 0.03f, 0.06f), Mat(CheeseColor.Darker(0.18f)));
                    Ball(root, "Crater C", new Vector3(0f, 0.115f, -0.09f), new Vector3(0.04f, 0.02f, 0.04f), Mat(CheeseColor.Darker(0.18f)));
                    Ball(root, "Crater D", new Vector3(0.165f, 0.06f, 0.02f), new Vector3(0.03f, 0.06f, 0.06f), Mat(CheeseColor.Darker(0.18f)));
                    break;

                case Noodles:
                    Ball(root, "Nest", new Vector3(0f, 0.08f, 0f), new Vector3(0.38f, 0.17f, 0.38f), Mat(NoodleColor.Darker(0.08f)));
                    for (int i = 0; i < 6; i++)
                    {
                        float yaw = i * 30f + 10f;
                        Capsule(root, "Strand " + i, new Vector3(0f, 0.15f + (i % 2) * 0.012f, 0f), 0.04f, 0.33f - (i % 3) * 0.03f,
                            Mat(NoodleColor), new Vector3(0f, yaw, 90f));
                    }
                    break;

                case Potato:
                    Ball(root, "Potato A", new Vector3(-0.07f, 0.085f, 0.02f), new Vector3(0.24f, 0.17f, 0.18f), Mat(PotatoColor), new Vector3(0f, 25f, 8f));
                    Ball(root, "Potato B", new Vector3(0.09f, 0.075f, -0.03f), new Vector3(0.2f, 0.15f, 0.16f), Mat(PotatoColor.Darker(0.08f)), new Vector3(0f, -30f, -6f));
                    Ball(root, "Eye A", new Vector3(-0.1f, 0.16f, -0.03f), Vector3.one * 0.025f, Mat(PotatoColor.Darker(0.3f)));
                    Ball(root, "Eye B", new Vector3(0.11f, 0.14f, -0.06f), Vector3.one * 0.02f, Mat(PotatoColor.Darker(0.3f)));
                    break;

                case Bun:
                    Lathe(root, "Bottom", Vector3.zero, "bun_bottom", MeshKit.Puck(0.17f, 0.055f), Mat(BunColor.Darker(0.06f)));
                    BunTop(root, 0.06f);
                    break;

                case Patty:
                    PattyDisc(root, 0f);
                    break;

                case Garnish:
                    Cyl(root, "Stem", new Vector3(0f, 0.08f, 0f), 0.02f, 0.16f, Mat(Palette.Leaf.Darker(0.25f)));
                    Ball(root, "Leaf A", new Vector3(-0.08f, 0.12f, 0f), new Vector3(0.18f, 0.035f, 0.09f), Mat(Palette.Leaf), new Vector3(0f, 0f, 28f));
                    Ball(root, "Leaf B", new Vector3(0.08f, 0.14f, 0.01f), new Vector3(0.18f, 0.035f, 0.09f), Mat(Palette.Leaf.Lighter(0.12f)), new Vector3(0f, 0f, -28f));
                    Ball(root, "Leaf C", new Vector3(0f, 0.1f, 0.08f), new Vector3(0.09f, 0.035f, 0.16f), Mat(Palette.Leaf.Darker(0.1f)), new Vector3(-25f, 0f, 0f));
                    Ball(root, "Berry", new Vector3(0f, 0.2f, 0f), Vector3.one * 0.085f, Mat(Palette.Coral, Finish.Emissive, 0.35f));
                    Ball(root, "Spark", new Vector3(0.035f, 0.245f, -0.02f), Vector3.one * 0.03f, Mat(Palette.Cream, Finish.Glow, 1.5f));
                    break;

                default:
                    Ball(root, "Unknown", new Vector3(0f, 0.1f, 0f), Vector3.one * 0.2f, Mat(Palette.Coral));
                    break;
            }
            return root;
        }

        private static void BunTop(Transform root, float y)
        {
            Lathe(root, "Top", new Vector3(0f, y, 0f), "bun_top", MeshKit.Dome(0.18f, 0.13f), Mat(BunColor, Finish.Glossy));
            var seed = Mat(Palette.Cream);
            Vector3[] seeds =
            {
                new Vector3(0f, 0.125f, 0f), new Vector3(0.07f, 0.105f, 0.03f), new Vector3(-0.06f, 0.11f, 0.05f),
                new Vector3(-0.03f, 0.11f, -0.07f), new Vector3(0.05f, 0.105f, -0.07f)
            };
            for (int i = 0; i < seeds.Length; i++)
                Ball(root, "Seed " + i, seeds[i] + new Vector3(0f, y, 0f), new Vector3(0.03f, 0.014f, 0.02f), seed, new Vector3(0f, i * 40f, 0f));
        }

        private static void PattyDisc(Transform root, float y)
        {
            Lathe(root, "Patty", new Vector3(0f, y, 0f), "patty", MeshKit.Puck(0.175f, 0.07f), Mat(PattyColor));
            for (int i = -1; i <= 1; i++)
                Box(root, "Grill Mark " + i, new Vector3(i * 0.075f, y + 0.07f, 0f), new Vector3(0.022f, 0.008f, 0.26f - Mathf.Abs(i) * 0.06f), Mat(PattyColor.Darker(0.4f)));
        }

        // ----------------------------------------------------------------- dishes

        public static Transform BuildPlate(Transform parent)
        {
            var plate = Lathe(parent, "Plate", Vector3.zero, "plate", MeshKit.Plate(0.3f), Mat(Palette.Cream, Finish.Glossy), 24);
            return plate.transform;
        }

        /// <summary>The finished dish, sitting on a plate with its base at y = 0.</summary>
        public static Transform BuildDish(string key, Transform parent)
        {
            var root = Group("Dish_" + key, parent);
            BuildPlate(root);
            const float top = 0.03f;

            switch (key)
            {
                case DishSoup:
                {
                    // Zero gravity: the bowl hovers above the plate with droplets in orbit.
                    var floaty = Group("Floating Bowl", root, new Vector3(0f, top + 0.14f, 0f));
                    IdleMotion.Bob(floaty.gameObject, new Vector3(0f, 0.035f, 0f), 0.55f);
                    Lathe(floaty, "Bowl", Vector3.zero, "bowl_small", MeshKit.Bowl(0.2f, 0.14f), Mat(Palette.Cream, Finish.Glossy));
                    Cyl(floaty, "Broth", new Vector3(0f, 0.105f, 0f), 0.35f, 0.02f, Mat(BrothColor, Finish.Emissive, 0.6f));
                    Ball(floaty, "Moon Cheese", new Vector3(0.03f, 0.13f, 0.01f), new Vector3(0.13f, 0.07f, 0.13f), Mat(CheeseColor));
                    var orbit = Group("Orbit", floaty, new Vector3(0f, 0.12f, 0f));
                    IdleMotion.Spin(orbit.gameObject, new Vector3(0f, 70f, 0f));
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 120f * Mathf.Deg2Rad;
                        Ball(orbit, "Droplet " + i, new Vector3(Mathf.Cos(a) * 0.3f, 0.05f + i * 0.04f, Mathf.Sin(a) * 0.3f),
                            Vector3.one * (0.06f - i * 0.01f), Mat(BrothColor, Finish.Emissive, 0.7f));
                    }
                    Ball(root, "Shadow Glow", new Vector3(0f, top + 0.01f, 0f), new Vector3(0.36f, 0.02f, 0.36f), Mat(Palette.Teal, Finish.GlowAdd, 0.5f));
                    break;
                }

                case DishNoodles:
                {
                    // Inside-out: a crispy fried nest with the broth sitting on top as a friendly blob.
                    Ball(root, "Crispy Nest", new Vector3(0f, top + 0.07f, 0f), new Vector3(0.42f, 0.16f, 0.42f), Mat(Palette.Hex("E8A54A")));
                    for (int i = 0; i < 7; i++)
                        Capsule(root, "Strand " + i, new Vector3(0f, top + 0.13f + (i % 2) * 0.012f, 0f), 0.04f, 0.4f - (i % 3) * 0.04f,
                            Mat(Palette.Hex("F6C261")), new Vector3(0f, i * 26f, 90f));
                    var blob = Group("Broth Blob", root, new Vector3(0f, top + 0.15f, 0f));
                    IdleMotion.Pulse(blob.gameObject, 0.05f, 0.7f);
                    Lathe(blob, "Blob", Vector3.zero, "ghost_blob", MeshKit.Dome(0.13f, 0.17f), Mat(Palette.TealPale, Finish.Emissive, 0.3f));
                    Ball(blob, "Eye L", new Vector3(-0.045f, 0.09f, -0.105f), new Vector3(0.03f, 0.045f, 0.02f), Mat(Palette.Ink));
                    Ball(blob, "Eye R", new Vector3(0.045f, 0.09f, -0.105f), new Vector3(0.03f, 0.045f, 0.02f), Mat(Palette.Ink));
                    break;
                }

                case DishFries:
                {
                    Lathe(root, "Carton", new Vector3(0f, top, 0f), "fry_carton", MeshKit.Taper(0.14f, 0.2f, 0.2f), Mat(Palette.Coral), 4, new Vector3(0f, 45f, 0f));
                    Box(root, "Stripe", new Vector3(0f, top + 0.1f, -0.125f), new Vector3(0.2f, 0.05f, 0.01f), Mat(Palette.Cream), new Vector3(-16f, 0f, 0f));
                    var fry = Mat(FryColor);
                    var fryDark = Mat(FryColor.Darker(0.12f));
                    for (int i = 0; i < 9; i++)
                    {
                        float x = (i % 3 - 1) * 0.075f + (i / 3 - 1) * 0.01f;
                        float z = (i / 3 - 1) * 0.07f;
                        Box(root, "Fry " + i, new Vector3(x, top + 0.24f + (i % 4) * 0.018f, z), new Vector3(0.035f, 0.24f, 0.035f),
                            i % 2 == 0 ? fry : fryDark, new Vector3((i / 3 - 1) * 9f, i * 17f, (i % 3 - 1) * -11f));
                    }
                    Ball(root, "Cheese Drip A", new Vector3(-0.04f, top + 0.345f, -0.02f), new Vector3(0.14f, 0.05f, 0.12f), Mat(CheeseColor, Finish.Glossy));
                    Ball(root, "Cheese Drip B", new Vector3(0.07f, top + 0.33f, 0.04f), new Vector3(0.09f, 0.05f, 0.09f), Mat(CheeseColor, Finish.Glossy));
                    break;
                }

                case DishBurger:
                {
                    Lathe(root, "Bun Bottom", new Vector3(0f, top, 0f), "bun_bottom", MeshKit.Puck(0.17f, 0.055f), Mat(BunColor.Darker(0.06f)));
                    PattyDisc(root, top + 0.055f);
                    Box(root, "Moon Cheese", new Vector3(0f, top + 0.135f, 0f), new Vector3(0.3f, 0.02f, 0.3f), Mat(CheeseColor), new Vector3(0f, 45f, 0f));
                    BunTop(root, top + 0.145f);
                    Cyl(root, "Pick", new Vector3(0f, top + 0.33f, 0f), 0.014f, 0.16f, Mat(Palette.Wood));
                    var comet = Ball(root, "Comet", new Vector3(0f, top + 0.42f, 0f), Vector3.one * 0.07f, Mat(Palette.Coral, Finish.Glow, 1.5f));
                    IdleMotion.Pulse(comet, 0.15f, 1.1f);
                    Ball(root, "Comet Tail", new Vector3(0.05f, top + 0.44f, 0f), new Vector3(0.1f, 0.03f, 0.03f), Mat(Palette.Amber, Finish.Glow, 1.4f), new Vector3(0f, 0f, 20f));
                    break;
                }

                default:
                    Ball(root, "Unknown", new Vector3(0f, top + 0.1f, 0f), Vector3.one * 0.2f, Mat(Palette.Coral));
                    break;
            }
            return root;
        }

        /// <summary>Topper added when the optional photo garnish is used.</summary>
        public static Transform BuildGarnishTopper(Transform parent)
        {
            var root = Group("Garnish Topper", parent);
            var item = BuildItem(Garnish, root);
            item.localScale = Vector3.one * 0.9f;
            var sparkle = Ball(root, "Sparkle", new Vector3(0f, 0.3f, 0f), Vector3.one * 0.05f, Mat(Palette.Butter, Finish.Glow, 1.6f));
            IdleMotion.Pulse(sparkle, 0.35f, 1.4f);
            return root;
        }

        // ----------------------------------------------------------- station props

        /// <summary>The prop that sits on a station's worktop. Base at y = 0, footprint about 0.8 x 0.7.</summary>
        public static Transform BuildStationProp(string key, Color accent, Transform parent)
        {
            var root = Group("Prop_" + key, parent);
            var steel = Mat(Palette.Steel, Finish.Glossy);
            var steelDark = Mat(Palette.SteelDark, Finish.Glossy);
            var charcoal = Mat(Palette.Charcoal);

            switch (key)
            {
                case Broth:
                {
                    Lathe(root, "Pot", Vector3.zero, "stock_pot", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.26f, 0f), new Vector2(0.28f, 0.3f), new Vector2(0.3f, 0.32f),
                        new Vector2(0.25f, 0.32f), new Vector2(0.24f, 0.05f), new Vector2(0f, 0.05f)
                    }, steelDark, 24);
                    Cyl(root, "Broth", new Vector3(0f, 0.27f, 0f), 0.5f, 0.02f, Mat(BrothColor, Finish.Emissive, 0.6f));
                    Ball(root, "Handle L", new Vector3(-0.31f, 0.24f, 0f), new Vector3(0.08f, 0.04f, 0.1f), steel);
                    Ball(root, "Handle R", new Vector3(0.31f, 0.24f, 0f), new Vector3(0.08f, 0.04f, 0.1f), steel);
                    Cyl(root, "Ladle", new Vector3(0.1f, 0.4f, 0.05f), 0.025f, 0.36f, Mat(Palette.Wood), new Vector3(18f, 0f, -24f));
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i * 1.7f;
                        var star = Ball(root, "Star " + i, new Vector3(Mathf.Cos(a) * 0.12f, 0.285f, Mathf.Sin(a) * 0.12f), Vector3.one * 0.035f, Mat(Palette.Butter, Finish.Glow, 1.5f));
                        IdleMotion.Pulse(star, 0.3f, 0.6f, i * 0.25f);
                    }
                    AddSteam(root, new Vector3(0f, 0.34f, 0f), 3);
                    break;
                }

                case Noodles:
                {
                    Lathe(root, "Basket", Vector3.zero, "basket", MeshKit.Bowl(0.34f, 0.16f, 0.04f), Mat(Palette.Wood), 16);
                    PlaceItem(Noodles, root, new Vector3(-0.1f, 0.07f, 0.06f), 0.75f, 0f);
                    PlaceItem(Noodles, root, new Vector3(0.12f, 0.08f, 0.02f), 0.7f, 40f);
                    PlaceItem(Noodles, root, new Vector3(0f, 0.16f, -0.06f), 0.72f, 80f);
                    break;
                }

                case Potato:
                {
                    var wood = Mat(Palette.Wood);
                    var woodDark = Mat(Palette.WoodDark);
                    Box(root, "Crate Base", new Vector3(0f, 0.02f, 0f), new Vector3(0.66f, 0.04f, 0.52f), woodDark);
                    Box(root, "Crate Front", new Vector3(0f, 0.11f, -0.25f), new Vector3(0.66f, 0.16f, 0.03f), wood);
                    Box(root, "Crate Back", new Vector3(0f, 0.11f, 0.25f), new Vector3(0.66f, 0.16f, 0.03f), wood);
                    Box(root, "Crate Left", new Vector3(-0.32f, 0.11f, 0f), new Vector3(0.03f, 0.16f, 0.5f), wood);
                    Box(root, "Crate Right", new Vector3(0.32f, 0.11f, 0f), new Vector3(0.03f, 0.16f, 0.5f), wood);
                    PlaceItem(Potato, root, new Vector3(-0.14f, 0.08f, -0.06f), 0.95f, 0f);
                    PlaceItem(Potato, root, new Vector3(0.14f, 0.08f, 0.06f), 0.9f, 70f);
                    PlaceItem(Potato, root, new Vector3(0.02f, 0.17f, 0f), 0.85f, 140f);
                    break;
                }

                case Bun:
                {
                    Box(root, "Tray", new Vector3(0f, 0.02f, 0f), new Vector3(0.7f, 0.04f, 0.52f), Mat(Palette.Paper));
                    Box(root, "Tray Rim", new Vector3(0f, 0.045f, -0.25f), new Vector3(0.7f, 0.03f, 0.03f), Mat(accent));
                    PlaceItem(Bun, root, new Vector3(-0.17f, 0.04f, -0.05f), 0.9f, 0f);
                    PlaceItem(Bun, root, new Vector3(0.17f, 0.04f, -0.05f), 0.9f, 30f);
                    PlaceItem(Bun, root, new Vector3(0f, 0.04f, 0.13f), 0.9f, 60f);
                    break;
                }

                case Patty:
                {
                    Box(root, "Cooler", new Vector3(0f, 0.07f, 0f), new Vector3(0.68f, 0.14f, 0.52f), Mat(accent.Darker(0.15f)));
                    Box(root, "Liner", new Vector3(0f, 0.145f, 0f), new Vector3(0.6f, 0.02f, 0.44f), Mat(Palette.Paper));
                    PlaceItem(Patty, root, new Vector3(-0.15f, 0.155f, -0.04f), 0.9f, 0f);
                    PlaceItem(Patty, root, new Vector3(0.15f, 0.155f, -0.04f), 0.9f, 50f);
                    PlaceItem(Patty, root, new Vector3(0.0f, 0.225f, 0.03f), 0.9f, 100f);
                    break;
                }

                case Cheese:
                {
                    Lathe(root, "Board", Vector3.zero, "cheese_board", MeshKit.Puck(0.33f, 0.04f), Mat(Palette.Wood), 24);
                    PlaceItem(Cheese, root, new Vector3(-0.06f, 0.04f, 0.02f), 1.15f, 0f);
                    PlaceItem(Cheese, root, new Vector3(0.14f, 0.04f, -0.14f), 0.55f, 45f);
                    var glow = Ball(root, "Moon Glow", new Vector3(-0.06f, 0.14f, 0.02f), Vector3.one * 0.62f, Mat(Palette.Butter, Finish.GlowAdd, 0.22f));
                    IdleMotion.Pulse(glow, 0.06f, 0.35f);
                    break;
                }

                case Garnish:
                {
                    Box(root, "Planter", new Vector3(0f, 0.07f, 0f), new Vector3(0.62f, 0.14f, 0.3f), Mat(accent));
                    Box(root, "Soil", new Vector3(0f, 0.142f, 0f), new Vector3(0.56f, 0.01f, 0.24f), Mat(Palette.WoodDark));
                    PlaceItem(Garnish, root, new Vector3(-0.19f, 0.14f, 0f), 1f, 0f);
                    PlaceItem(Garnish, root, new Vector3(0f, 0.14f, 0f), 1.15f, 60f);
                    PlaceItem(Garnish, root, new Vector3(0.19f, 0.14f, 0f), 1f, 120f);
                    break;
                }

                case Stove:
                {
                    Box(root, "Cooktop", new Vector3(0f, 0.03f, 0f), new Vector3(0.8f, 0.06f, 0.66f), charcoal);
                    Lathe(root, "Burner", new Vector3(0f, 0.062f, 0f), "burner_ring", MeshKit.Ring(0.25f, 0.17f), Mat(Palette.Coral, Finish.Glow, 1.5f), 24);
                    Lathe(root, "Pan", new Vector3(0f, 0.07f, 0f), "sauce_pan", new[]
                    {
                        new Vector2(0f, 0f), new Vector2(0.23f, 0f), new Vector2(0.26f, 0.17f), new Vector2(0.235f, 0.17f),
                        new Vector2(0.215f, 0.04f), new Vector2(0f, 0.04f)
                    }, steel, 24);
                    Box(root, "Pan Handle", new Vector3(0.38f, 0.2f, 0f), new Vector3(0.3f, 0.035f, 0.05f), Mat(Palette.Ink));
                    Box(root, "Knob A", new Vector3(-0.2f, 0.04f, -0.31f), new Vector3(0.07f, 0.07f, 0.05f), Mat(accent));
                    Box(root, "Knob B", new Vector3(0.2f, 0.04f, -0.31f), new Vector3(0.07f, 0.07f, 0.05f), Mat(accent));
                    break;
                }

                case Fryer:
                {
                    Box(root, "Body", new Vector3(0f, 0.12f, 0f), new Vector3(0.74f, 0.24f, 0.62f), steel);
                    Box(root, "Oil", new Vector3(0f, 0.243f, 0.02f), new Vector3(0.6f, 0.01f, 0.46f), Mat(Palette.Amber, Finish.Emissive, 0.35f));
                    var basket = Mat(Palette.SteelDark, Finish.Glossy);
                    for (int i = -2; i <= 2; i++)
                        Box(root, "Basket Wire " + i, new Vector3(i * 0.11f, 0.26f, 0.02f), new Vector3(0.018f, 0.02f, 0.44f), basket);
                    Box(root, "Basket Rim Front", new Vector3(0f, 0.27f, -0.2f), new Vector3(0.5f, 0.03f, 0.02f), basket);
                    Box(root, "Basket Rim Back", new Vector3(0f, 0.27f, 0.24f), new Vector3(0.5f, 0.03f, 0.02f), basket);
                    Box(root, "Basket Handle", new Vector3(0f, 0.33f, -0.34f), new Vector3(0.06f, 0.04f, 0.3f), Mat(Palette.Ink), new Vector3(-20f, 0f, 0f));
                    Box(root, "Badge", new Vector3(0f, 0.12f, -0.315f), new Vector3(0.3f, 0.08f, 0.01f), Mat(accent, Finish.Emissive, 0.3f));
                    break;
                }

                case Grill:
                {
                    Box(root, "Body", new Vector3(0f, 0.06f, 0f), new Vector3(0.8f, 0.12f, 0.64f), charcoal);
                    Box(root, "Embers", new Vector3(0f, 0.123f, 0f), new Vector3(0.7f, 0.01f, 0.54f), Mat(Palette.Coral, Finish.Glow, 1.25f));
                    for (int i = -4; i <= 4; i++)
                        Box(root, "Bar " + i, new Vector3(i * 0.08f, 0.14f, 0f), new Vector3(0.035f, 0.025f, 0.56f), steelDark);
                    Box(root, "Grease Tray", new Vector3(0f, 0.05f, -0.335f), new Vector3(0.5f, 0.05f, 0.03f), Mat(accent));
                    break;
                }

                default:
                    Box(root, "Unknown", new Vector3(0f, 0.1f, 0f), Vector3.one * 0.3f, Mat(accent));
                    break;
            }
            return root;
        }

        private static void PlaceItem(string key, Transform parent, Vector3 position, float scale, float yaw)
        {
            var item = BuildItem(key, parent);
            item.localPosition = position;
            item.localScale = Vector3.one * scale;
            item.localEulerAngles = new Vector3(0f, yaw, 0f);
        }

        /// <summary>A few soft blobs that drift upwards forever. Cheap stand-in for a particle system.</summary>
        public static void AddSteam(Transform parent, Vector3 origin, int puffs)
        {
            var steam = Group("Steam", parent, origin);
            var material = Mat(Palette.Cream, Finish.GlowSoft, 0.28f);
            for (int i = 0; i < puffs; i++)
            {
                var puff = Ball(steam, "Puff " + i, new Vector3((i - 1) * 0.07f, 0f, (i % 2) * 0.05f), Vector3.one * 0.16f, material);
                var rise = puff.AddComponent<SteamPuff>();
                rise.phase = i / (float)puffs;
            }
        }
    }
}
