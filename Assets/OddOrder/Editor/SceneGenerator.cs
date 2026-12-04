using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using OddOrder.UI;
using static OddOrder.ArtKit;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// Builds Assets/OddOrder/Scenes/MidnightDiner.unity from code: the diner environment
    /// (PLACEHOLDER ART made of primitives), every kitchen station, lighting, camera, the game
    /// systems and the UI canvas, all wired together. Re-run it any time; it replaces the scene.
    /// Layout numbers live in the constants below so the diner is easy to re-arrange.
    /// </summary>
    public static class SceneGenerator
    {
        // Camera angle. Rows of stations are shifted sideways with depth so they stay centred on screen.
        private const float Pitch = 40f;
        private const float Yaw = 12f;

        // Depth (z) of each band of the diner, front (camera side) to back.
        private const float IngredientRowZ = -3.0f;
        private const float CookerRowZ = -1.0f;
        private const float RowDepth = 0.8f;
        private const float WorktopHeight = 0.9f;
        private const float CounterFrontZ = 0.1f;
        private const float CounterBackZ = 0.75f;
        private const float CounterHeight = 1.0f;
        private const float SlotZ = 1.5f;
        private const float AisleZ = 2.4f;
        private const float TableZ = 3.6f;
        private const float WallZ = 5.0f;
        private const float DoorX = 3.4f;

        private const float IngredientSpacing = 0.87f;
        private const float CookerSpacing = 1.02f;
        private const float SlotSpacing = 1.5f;

        private static float CentreX(float z) => CameraRig.SkewAtDepth(Yaw, z);

        public static void Generate(GameDatabase db)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            // Switching scenes unloads unreferenced ScriptableObjects; always work on freshly loaded ones.
            db = ArtAssets.ReloadDatabase(db);

            // ------------------------------------------------------------ render settings
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = false;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.reflectionIntensity = 0f;
            RenderSettings.subtractiveShadowColor = new Color(0.3f, 0.26f, 0.42f);

            // ------------------------------------------------------------------- objects
            var dinerRoot = new GameObject("Diner").transform;
            var layout = dinerRoot.gameObject.AddComponent<DinerLayout>();

            BuildFloors(Group("Floor", dinerRoot));
            BuildBackWall(Group("Back Wall", dinerRoot), out var neonGlows, out var neonLights);
            BuildDining(Group("Dining Area", dinerRoot), layout);
            var emergency = new List<GameObject>();
            BuildServingCounter(Group("Serving Counter", dinerRoot), layout, emergency);
            BuildKitchen(Group("Kitchen", dinerRoot), db, layout, emergency);

            var lighting = BuildLighting(Group("Lighting", dinerRoot), emergency, neonLights);
            layout.lighting = lighting;
            _ = neonGlows;

            var camera = BuildCamera(out var rig);
            var game = BuildGameSystems(db, layout, rig);
            BuildInterface(camera, game);

            EditorSceneManager.MarkSceneDirty(scene);
            ArtAssets.EnsureFolder(ArtAssets.SceneFolder);
            EditorSceneManager.SaveScene(scene, ArtAssets.ScenePath);
            AssetDatabase.SaveAssets();
        }

        // ======================================================================= floors

        private static void BuildFloors(Transform root)
        {
            // Kitchen: teal checker. Dining room: warm plum checker. Two meshes each = four draw calls.
            Checker(root, "Kitchen Tiles A", -11f, 11f, -8f, CounterFrontZ, 0.8f, 0, Mat(Palette.Hex("21505A")));
            Checker(root, "Kitchen Tiles B", -11f, 11f, -8f, CounterFrontZ, 0.8f, 1, Mat(Palette.Hex("2B6470")));
            Checker(root, "Dining Tiles A", -11f, 13f, CounterFrontZ, WallZ + 0.2f, 0.98f, 0, Mat(Palette.Hex("5A3B4E")));
            Checker(root, "Dining Tiles B", -11f, 13f, CounterFrontZ, WallZ + 0.2f, 0.98f, 1, Mat(Palette.Hex("6B475A")));

            // Rubber mat where the cook stands, and a welcome mat at the door.
            Box(root, "Kitchen Mat", new Vector3(CentreX(-2f), 0.012f, -2f), new Vector3(7.5f, 0.02f, 0.9f), Mat(Palette.Hex("1A3A44")));
            Box(root, "Door Mat", new Vector3(DoorX, 0.012f, WallZ - 0.55f), new Vector3(1.1f, 0.02f, 0.6f), Mat(Palette.CoralDeep));
            Box(root, "Door Mat Stripe", new Vector3(DoorX, 0.024f, WallZ - 0.55f), new Vector3(0.9f, 0.01f, 0.12f), Mat(Palette.Butter));
        }

        private static void Checker(Transform parent, string name, float x0, float x1, float z0, float z1, float tile, int parity, Material material)
        {
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var triangles = new List<int>();
            int columns = Mathf.CeilToInt((x1 - x0) / tile);
            int rows = Mathf.CeilToInt((z1 - z0) / tile);
            for (int i = 0; i < columns; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    if (((i + j) & 1) != parity) continue;
                    float ax = x0 + i * tile, bx = Mathf.Min(ax + tile, x1);
                    float az = z0 + j * tile, bz = Mathf.Min(az + tile, z1);
                    int v = vertices.Count;
                    vertices.Add(new Vector3(ax, 0f, az));
                    vertices.Add(new Vector3(ax, 0f, bz));
                    vertices.Add(new Vector3(bx, 0f, bz));
                    vertices.Add(new Vector3(bx, 0f, az));
                    for (int n = 0; n < 4; n++) normals.Add(Vector3.up);
                    triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
                    triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 3);
                }
            }

            var mesh = new Mesh { name = "Floor_" + name.Replace(' ', '_') };
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateBounds();
            mesh = ArtAssets.PersistMesh(mesh);

            var go = Part(mesh, parent, name, Vector3.zero, Vector3.one, material);
            go.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
        }

        // ==================================================================== back wall

        private static void BuildBackWall(Transform root, out List<GameObject> glows, out List<Light> lights)
        {
            glows = new List<GameObject>();
            lights = new List<Light>();

            var wall = Mat(Palette.Hex("4A3566"));
            var wallDark = Mat(Palette.Hex("3A2A52"));
            var wainscot = Mat(Palette.Hex("1F6F73"));
            var trim = Mat(Palette.Cream);
            float z = WallZ;

            Box(root, "Wall", new Vector3(1f, 3.6f, z + 0.15f), new Vector3(26f, 7.2f, 0.3f), wall);
            Box(root, "Wall Upper Band", new Vector3(1f, 5.6f, z - 0.01f), new Vector3(26f, 3.2f, 0.02f), wallDark);
            Box(root, "Wainscot", new Vector3(1f, 0.55f, z - 0.03f), new Vector3(26f, 1.1f, 0.06f), wainscot);
            Box(root, "Chair Rail", new Vector3(1f, 1.13f, z - 0.05f), new Vector3(26f, 0.07f, 0.1f), trim);
            Box(root, "Skirting", new Vector3(1f, 0.07f, z - 0.05f), new Vector3(26f, 0.14f, 0.1f), Mat(Palette.Hex("17494D")));

            // Vertical wainscot slats give the wall some rhythm without textures.
            for (int i = 0; i < 26; i++)
                Box(root, "Slat " + i, new Vector3(-5.5f + i * 0.5f, 0.6f, z - 0.065f), new Vector3(0.04f, 0.92f, 0.02f), Mat(Palette.Hex("1A5F63")));

            // Neon strip along the chair rail: battery powered, so it stays lit in an outage.
            var strip = Box(root, "Neon Strip", new Vector3(1f, 1.22f, z - 0.06f), new Vector3(26f, 0.035f, 0.03f), Mat(Palette.Coral, Finish.Glow, 1.5f));
            glows.Add(strip);

            // ---- windows onto the night
            float[] windowX = { -1.35f, 1.15f };
            for (int i = 0; i < windowX.Length; i++)
            {
                var w = Group("Window " + (i + 1), root, new Vector3(windowX[i], 2.05f, z - 0.04f));
                Box(w, "Frame", Vector3.zero, new Vector3(1.7f, 1.4f, 0.08f), trim);
                Box(w, "Night Sky", new Vector3(0f, 0f, -0.03f), new Vector3(1.52f, 1.22f, 0.04f), Mat(Palette.Night, Finish.Emissive, 0.5f));
                Box(w, "Bar V", new Vector3(0f, 0f, -0.055f), new Vector3(0.05f, 1.22f, 0.02f), trim);
                Box(w, "Bar H", new Vector3(0f, 0f, -0.055f), new Vector3(1.52f, 0.05f, 0.02f), trim);
                Box(w, "Sill", new Vector3(0f, -0.74f, -0.08f), new Vector3(1.86f, 0.07f, 0.2f), trim);
                var star = Mat(Palette.Cream, Finish.Glow, 1.5f);
                for (int s = 0; s < 7; s++)
                {
                    float sx = Mathf.Sin(s * 2.4f + i) * 0.62f;
                    float sy = Mathf.Cos(s * 1.7f + i * 2f) * 0.46f;
                    var dot = Ball(w, "Star " + s, new Vector3(sx, sy, -0.052f), Vector3.one * (0.03f + (s % 3) * 0.012f), star);
                    IdleMotion.Pulse(dot, 0.35f, 0.3f + s * 0.07f, s * 0.31f);
                }
                if (i == 1)
                {
                    Ball(w, "Moon", new Vector3(0.38f, 0.28f, -0.05f), new Vector3(0.36f, 0.36f, 0.03f), Mat(Palette.Butter, Finish.Glow, 1.4f));
                    Ball(w, "Moon Halo", new Vector3(0.38f, 0.28f, -0.06f), new Vector3(0.8f, 0.8f, 0.02f), Mat(Palette.Butter, Finish.GlowAdd, 0.3f));
                }
                // A small planter on each sill.
                Box(w, "Planter", new Vector3(-0.5f, -0.63f, -0.1f), new Vector3(0.4f, 0.14f, 0.14f), Mat(Palette.Coral));
                for (int p = 0; p < 3; p++)
                    Ball(w, "Leaf " + p, new Vector3(-0.62f + p * 0.12f, -0.5f + (p % 2) * 0.05f, -0.1f), new Vector3(0.14f, 0.2f, 0.12f), Mat(Palette.Leaf.Darker(p * 0.08f)));
            }

            // ---- neon sign between the windows (visible on taller phones; decoration only)
            var sign = Group("Neon Sign", root, new Vector3(-0.1f, 3.55f, z - 0.05f));
            Box(sign, "Board", Vector3.zero, new Vector3(4.3f, 1.25f, 0.08f), Mat(Palette.Hex("231B38")));
            Box(sign, "Board Edge", new Vector3(0f, 0f, 0.01f), new Vector3(4.42f, 1.37f, 0.06f), Mat(Palette.Teal, Finish.Glow, 1.3f));
            var title = NeonText(sign, "Title", "ODD ORDER", new Vector3(0f, 0.16f, -0.06f), 7.2f, Palette.Coral.Lighter(0.25f));
            title.characterSpacing = 6f;
            NeonText(sign, "Subtitle", "midnight diner  -  open late", new Vector3(0f, -0.36f, -0.06f), 2.6f, Palette.Teal.Lighter(0.35f));
            var halo = Ball(sign, "Halo", new Vector3(0f, 0f, -0.1f), new Vector3(5.6f, 2.3f, 0.05f), Mat(Palette.Coral, Finish.GlowAdd, 0.16f));
            IdleMotion.Pulse(halo, 0.03f, 0.25f);
            glows.Add(sign.gameObject);

            // ---- menu board
            var board = Group("Menu Board", root, new Vector3(-3.4f, 2.1f, z - 0.05f));
            Box(board, "Frame", Vector3.zero, new Vector3(1.5f, 1.3f, 0.07f), Mat(Palette.Wood));
            Box(board, "Slate", new Vector3(0f, 0f, -0.03f), new Vector3(1.34f, 1.14f, 0.03f), Mat(Palette.Hex("22303A")));
            Color[] chalk = { Palette.Butter, Palette.TealPale, Palette.CoralPale, Palette.Cream };
            for (int line = 0; line < 4; line++)
            {
                Box(board, "Chalk Dish " + line, new Vector3(-0.16f, 0.36f - line * 0.24f, -0.05f), new Vector3(0.72f, 0.05f, 0.01f), Mat(chalk[line], Finish.Glow, 0.9f));
                Box(board, "Chalk Price " + line, new Vector3(0.46f, 0.36f - line * 0.24f, -0.05f), new Vector3(0.2f, 0.05f, 0.01f), Mat(Palette.Cream, Finish.Glow, 0.8f));
            }

            // ---- door (customers appear here)
            var door = Group("Door", root, new Vector3(DoorX, 0f, z - 0.04f));
            Box(door, "Frame", new Vector3(0f, 1.2f, 0f), new Vector3(1.36f, 2.4f, 0.1f), trim);
            Box(door, "Leaf", new Vector3(0f, 1.14f, -0.03f), new Vector3(1.14f, 2.24f, 0.08f), Mat(Palette.TealDeep));
            Ball(door, "Porthole Rim", new Vector3(0f, 1.62f, -0.07f), new Vector3(0.62f, 0.62f, 0.04f), trim);
            Ball(door, "Porthole", new Vector3(0f, 1.62f, -0.085f), new Vector3(0.5f, 0.5f, 0.04f), Mat(Palette.Night, Finish.Emissive, 0.6f));
            Box(door, "Push Plate", new Vector3(-0.38f, 1.05f, -0.075f), new Vector3(0.12f, 0.4f, 0.02f), Mat(Palette.Steel, Finish.Glossy));
            var open = Group("Open Sign", door, new Vector3(0f, 2.62f, -0.04f));
            Box(open, "Plate", Vector3.zero, new Vector3(0.96f, 0.34f, 0.06f), Mat(Palette.Hex("231B38")));
            NeonText(open, "Text", "OPEN", new Vector3(0f, 0f, -0.04f), 2.6f, Palette.Butter);
            glows.Add(open.gameObject);

            // ---- jukebox in the corner
            var juke = Group("Jukebox", root, new Vector3(-2.75f, 0f, z - 0.42f));
            Box(juke, "Body", new Vector3(0f, 0.6f, 0f), new Vector3(0.9f, 1.2f, 0.5f), Mat(Palette.CoralDeep));
            Cyl(juke, "Arch", new Vector3(0f, 1.2f, 0f), 0.9f, 0.5f, Mat(Palette.CoralDeep), new Vector3(90f, 0f, 0f));
            Cyl(juke, "Arch Glow", new Vector3(0f, 1.2f, -0.02f), 0.72f, 0.5f, Mat(Palette.Butter, Finish.Glow, 1.3f), new Vector3(90f, 0f, 0f));
            Box(juke, "Grille", new Vector3(0f, 0.45f, -0.26f), new Vector3(0.66f, 0.56f, 0.02f), Mat(Palette.Hex("231B38")));
            for (int bar = 0; bar < 4; bar++)
            {
                var tube = Box(juke, "Tube " + bar, new Vector3(-0.24f + bar * 0.16f, 0.45f, -0.275f), new Vector3(0.06f, 0.46f, 0.02f),
                    Mat(bar % 2 == 0 ? Palette.Teal : Palette.Amber, Finish.Glow, 1.4f));
                IdleMotion.Pulse(tube, 0.12f, 0.9f, bar * 0.2f);
            }
            Box(juke, "Selector", new Vector3(0f, 0.9f, -0.26f), new Vector3(0.6f, 0.12f, 0.02f), Mat(Palette.Cream, Finish.Glow, 1.1f));

            // Battery-powered accent lights that carry the scene during an outage.
            lights.Add(PointLight(root, "Neon Light Coral", new Vector3(1.6f, 2.2f, z - 1.3f), Palette.Coral, 5f, 7.5f));
            lights.Add(PointLight(root, "Neon Light Teal", new Vector3(-2.4f, 1.5f, z - 1.1f), Palette.Teal, 4f, 6f));
        }

        private static TextMeshPro NeonText(Transform parent, string name, string text, Vector3 position, float size, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var label = go.AddComponent<TextMeshPro>();
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.rectTransform.sizeDelta = new Vector2(6f, 1.4f);
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return label;
        }

        // ======================================================================= dining

        private static void BuildDining(Transform root, DinerLayout layout)
        {
            var seats = new List<Transform>();
            float[] tableX = { -0.6f, 1.2f };
            for (int i = 0; i < tableX.Length; i++)
            {
                var table = Group("High Table " + (i + 1), root, new Vector3(tableX[i], 0f, TableZ));
                Lathe(table, "Foot", Vector3.zero, "table_foot", MeshKit.Taper(0.3f, 0.07f, 0.1f), Mat(Palette.SteelDark, Finish.Glossy));
                Cyl(table, "Leg", new Vector3(0f, 0.55f, 0f), 0.09f, 0.95f, Mat(Palette.Steel, Finish.Glossy));
                Lathe(table, "Top", new Vector3(0f, 1.0f, 0f), "table_top", MeshKit.Puck(0.42f, 0.07f), Mat(i == 0 ? Palette.Coral : Palette.Teal, Finish.Glossy), 28);
                Lathe(table, "Top Rim", new Vector3(0f, 0.985f, 0f), "table_rim", MeshKit.Puck(0.44f, 0.03f), Mat(Palette.Cream), 28);
                // Little candle so the back of the room glows.
                Cyl(table, "Candle Jar", new Vector3(0f, 1.12f, 0.05f), 0.11f, 0.1f, Mat(Palette.Amber, Finish.Emissive, 0.7f));
                var flame = Ball(table, "Candle Glow", new Vector3(0f, 1.2f, 0.05f), Vector3.one * 0.26f, Mat(Palette.Amber, Finish.GlowAdd, 0.4f));
                IdleMotion.Pulse(flame, 0.1f, 1.3f, i * 0.4f);

                seats.Add(Spot(root, $"Seat {i * 2 + 1}", new Vector3(tableX[i] - 0.62f, 0f, TableZ + 0.02f), 150f));
                seats.Add(Spot(root, $"Seat {i * 2 + 2}", new Vector3(tableX[i] + 0.62f, 0f, TableZ + 0.02f), 210f));
            }
            layout.seats = seats.ToArray();

            // The visiting critic's corner: a small booth table by the door.
            var corner = Group("Critic Corner", root, new Vector3(2.6f, 0f, TableZ + 0.2f));
            Cyl(corner, "Side Table Leg", new Vector3(0.52f, 0.4f, 0.1f), 0.07f, 0.8f, Mat(Palette.Steel, Finish.Glossy));
            Lathe(corner, "Side Table Top", new Vector3(0.52f, 0.8f, 0.1f), "side_table_top", MeshKit.Puck(0.26f, 0.05f), Mat(Palette.Butter, Finish.Glossy), 24);
            Box(corner, "Reserved Card", new Vector3(0.52f, 0.9f, 0.1f), new Vector3(0.16f, 0.1f, 0.02f), Mat(Palette.Cream), new Vector3(-15f, 0f, 0f));
            layout.criticSpot = Spot(root, "Critic Spot", new Vector3(2.6f, 0f, TableZ + 0.2f), 200f);

            // A tall plant to soften the corner.
            var plant = Group("Plant", root, new Vector3(-2.0f, 0f, WallZ - 0.45f));
            Lathe(plant, "Pot", Vector3.zero, "plant_pot", MeshKit.Taper(0.2f, 0.28f, 0.42f), Mat(Palette.Coral));
            for (int leaf = 0; leaf < 6; leaf++)
            {
                float angle = leaf * 60f;
                var blade = Ball(plant, "Leaf " + leaf, new Vector3(Mathf.Sin(angle * Mathf.Deg2Rad) * 0.16f, 0.82f + (leaf % 2) * 0.16f, Mathf.Cos(angle * Mathf.Deg2Rad) * 0.16f),
                    new Vector3(0.16f, 0.72f, 0.3f), Mat(Palette.Leaf.Darker(0.1f + (leaf % 3) * 0.08f)), new Vector3(18f, angle, 0f));
                IdleMotion.Bob(blade, new Vector3(0f, 0.012f, 0f), 0.5f, leaf * 0.17f);
            }

            layout.doorPoint = Spot(root, "Door Point", new Vector3(DoorX, 0f, WallZ - 0.3f), 180f);
            layout.aislePoint = Spot(root, "Aisle Point", new Vector3(DoorX, 0f, AisleZ), 180f);
        }

        private static Transform Spot(Transform parent, string name, Vector3 position, float yaw)
        {
            var t = Group(name, parent, position);
            t.localEulerAngles = new Vector3(0f, yaw, 0f);
            return t;
        }

        // ============================================================== serving counter

        private static void BuildServingCounter(Transform root, DinerLayout layout, List<GameObject> emergency)
        {
            float depth = CounterBackZ - CounterFrontZ;
            float midZ = (CounterFrontZ + CounterBackZ) * 0.5f;
            float midX = CentreX(midZ);
            const float length = 15f;

            Box(root, "Body", new Vector3(midX, 0.48f, midZ), new Vector3(length, 0.96f, depth - 0.06f), Mat(Palette.Hex("B5523F")));
            Box(root, "Kick", new Vector3(midX, 0.06f, midZ), new Vector3(length, 0.12f, depth), Mat(Palette.Hex("3A2A3A")));
            Box(root, "Top", new Vector3(midX, CounterHeight - 0.03f, midZ), new Vector3(length, 0.06f, depth + 0.1f), Mat(Palette.Cream, Finish.Glossy));
            Box(root, "Top Trim", new Vector3(midX, CounterHeight - 0.085f, CounterFrontZ - 0.055f), new Vector3(length, 0.05f, 0.02f), Mat(Palette.Teal, Finish.Emissive, 0.25f));
            Box(root, "Guest Trim", new Vector3(midX, CounterHeight - 0.085f, CounterBackZ + 0.055f), new Vector3(length, 0.05f, 0.02f), Mat(Palette.Teal));

            // Padded panels on the kitchen side read as "diner" even at phone size.
            for (int i = -7; i <= 7; i++)
                Box(root, "Panel " + i, new Vector3(midX + i * 1.0f, 0.5f, CounterFrontZ + 0.02f), new Vector3(0.86f, 0.62f, 0.03f), Mat(Palette.Hex("C9644E")));

            // Emergency strip under the counter lip (only lit during an outage).
            var strip = Box(root, "Emergency Strip", new Vector3(midX, CounterHeight - 0.14f, CounterFrontZ - 0.05f), new Vector3(length, 0.035f, 0.02f), Mat(Palette.Teal, Finish.Glow, 1.6f));
            strip.SetActive(false);
            emergency.Add(strip);

            // Customer standing spots, facing the camera.
            float slotMid = CentreX(SlotZ);
            var slots = new Transform[3];
            for (int i = 0; i < 3; i++)
            {
                float x = slotMid + (i - 1) * SlotSpacing;
                slots[i] = Spot(root, "Counter Slot " + (i + 1), new Vector3(x, 0f, SlotZ), 180f + Yaw);
                // A floor decal shows where guests queue.
                Lathe(root, "Slot Marker " + (i + 1), new Vector3(x, 0.006f, SlotZ), "slot_marker", MeshKit.Ring(0.42f, 0.34f), Mat(Palette.Butter.Darker(0.25f)), 28)
                    .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
            }
            layout.counterSlots = slots;

            // Counter-top dressing, placed between the guests so it never hides a face.
            float top = CounterHeight;
            float between1 = slotMid - SlotSpacing * 0.5f;
            float between2 = slotMid + SlotSpacing * 0.5f;

            var jar = Group("Tip Jar", root, new Vector3(between2, top, midZ + 0.08f));
            Lathe(jar, "Glass", Vector3.zero, "tip_jar", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.1f, 0f), new Vector2(0.115f, 0.18f), new Vector2(0.09f, 0.22f), new Vector2(0.075f, 0.22f),
                new Vector2(0.095f, 0.17f), new Vector2(0.085f, 0.02f), new Vector2(0f, 0.02f)
            }, Mat(Palette.TealPale, Finish.Ghost, 0.5f));
            for (int coin = 0; coin < 4; coin++)
                Cyl(jar, "Coin " + coin, new Vector3((coin % 2) * 0.03f - 0.015f, 0.03f + coin * 0.022f, (coin % 3) * 0.02f - 0.02f), 0.085f, 0.014f, Mat(Palette.Amber, Finish.Glossy), new Vector3(coin * 9f, coin * 40f, 0f));
            Box(jar, "Label", new Vector3(0f, 0.1f, -0.112f), new Vector3(0.11f, 0.06f, 0.005f), Mat(Palette.Cream));

            var bell = Group("Service Bell", root, new Vector3(between1, top, midZ - 0.05f));
            Cyl(bell, "Base", new Vector3(0f, 0.012f, 0f), 0.2f, 0.024f, Mat(Palette.Ink));
            Lathe(bell, "Dome", new Vector3(0f, 0.024f, 0f), "bell_dome", MeshKit.Dome(0.085f, 0.07f), Mat(Palette.Amber, Finish.Glossy));
            Ball(bell, "Button", new Vector3(0f, 0.1f, 0f), Vector3.one * 0.03f, Mat(Palette.Steel, Finish.Glossy));

            var sauces = Group("Sauces", root, new Vector3(between1 + 0.34f, top, midZ + 0.12f));
            Bottle(sauces, "Ketchup", new Vector3(0f, 0f, 0f), Palette.Coral);
            Bottle(sauces, "Mustard", new Vector3(0.13f, 0f, 0.03f), Palette.Amber);

            var napkins = Group("Napkins", root, new Vector3(between2 - 0.36f, top, midZ + 0.1f));
            Box(napkins, "Holder", new Vector3(0f, 0.07f, 0f), new Vector3(0.2f, 0.14f, 0.09f), Mat(Palette.Steel, Finish.Glossy));
            Box(napkins, "Paper", new Vector3(0f, 0.1f, 0f), new Vector3(0.17f, 0.15f, 0.05f), Mat(Palette.Cream));
        }

        private static void Bottle(Transform parent, string name, Vector3 position, Color color)
        {
            var bottle = Group(name, parent, position);
            Lathe(bottle, "Body", Vector3.zero, "sauce_bottle", new[]
            {
                new Vector2(0f, 0f), new Vector2(0.045f, 0f), new Vector2(0.045f, 0.13f), new Vector2(0.02f, 0.17f), new Vector2(0.012f, 0.22f), new Vector2(0f, 0.22f)
            }, Mat(color, Finish.Glossy), 14);
        }

        // ====================================================================== kitchen

        private static void BuildKitchen(Transform root, GameDatabase db, DinerLayout layout, List<GameObject> emergency)
        {
            var stations = new List<KitchenStation>();

            // Front row (closest to the player): the six ingredient bins.
            string[] ingredientOrder = { "broth", "noodles", "potato", "patty", "bun", "cheese" };
            var ingredientRow = Group("Ingredient Row", root);
            float ingredientMid = CentreX(IngredientRowZ);
            BuildCabinet(ingredientRow, ingredientMid, IngredientRowZ, emergency);
            for (int i = 0; i < ingredientOrder.Length; i++)
            {
                var definition = db.FindStation(ingredientOrder[i]);
                if (definition == null) continue;
                float x = ingredientMid + (i - (ingredientOrder.Length - 1) * 0.5f) * IngredientSpacing;
                stations.Add(BuildStation(ingredientRow, definition, new Vector3(x, 0f, IngredientRowZ), IngredientSpacing));
            }

            // Second row: cookers either side of the pass, plus the garnish bar.
            string[] cookerOrder = { "stove", "fryer", null, "grill", "garnish" };
            var cookerRow = Group("Cooker Row", root);
            float cookerMid = CentreX(CookerRowZ);
            BuildCabinet(cookerRow, cookerMid, CookerRowZ, emergency);
            for (int i = 0; i < cookerOrder.Length; i++)
            {
                float x = cookerMid + (i - (cookerOrder.Length - 1) * 0.5f) * CookerSpacing;
                if (cookerOrder[i] == null)
                {
                    layout.prepTray = BuildPass(cookerRow, new Vector3(x, WorktopHeight, CookerRowZ));
                    continue;
                }
                var definition = db.FindStation(cookerOrder[i]);
                if (definition == null) continue;
                stations.Add(BuildStation(cookerRow, definition, new Vector3(x, 0f, CookerRowZ), CookerSpacing));
            }

            // Any extra stations added to the database later get a spot at the end of the cooker row.
            int extra = 0;
            foreach (var definition in db.stations)
            {
                if (definition == null || stations.Any(s => s.definition == definition)) continue;
                float x = cookerMid + (3 + extra) * CookerSpacing;
                stations.Add(BuildStation(cookerRow, definition, new Vector3(x, 0f, CookerRowZ), CookerSpacing));
                extra++;
            }

            layout.stations = stations.ToArray();

            // Extractor hood lights are not needed: the pendants and key light cover the kitchen.
            var rail = Group("Utensil Rail", root, new Vector3(cookerMid + 3.6f, 0f, CookerRowZ));
            Box(rail, "Crate", new Vector3(0f, WorktopHeight + 0.14f, 0f), new Vector3(0.6f, 0.28f, 0.5f), Mat(Palette.Wood));
            Box(rail, "Crate Label", new Vector3(0f, WorktopHeight + 0.14f, -0.255f), new Vector3(0.3f, 0.12f, 0.01f), Mat(Palette.Cream));
        }

        private static void BuildCabinet(Transform row, float midX, float z, List<GameObject> emergency)
        {
            const float length = 15f;
            Box(row, "Cabinet", new Vector3(midX, 0.47f, z), new Vector3(length, 0.8f, RowDepth - 0.06f), Mat(Palette.Hex("2A7C80")));
            Box(row, "Kick", new Vector3(midX, 0.04f, z + 0.02f), new Vector3(length, 0.08f, RowDepth - 0.1f), Mat(Palette.Hex("17383F")));
            Box(row, "Worktop", new Vector3(midX, WorktopHeight - 0.02f, z), new Vector3(length, 0.04f, RowDepth + 0.04f), Mat(Palette.Cream, Finish.Glossy));
            Box(row, "Worktop Edge", new Vector3(midX, WorktopHeight - 0.06f, z - RowDepth * 0.5f - 0.015f), new Vector3(length, 0.04f, 0.02f), Mat(Palette.Butter));

            var strip = Box(row, "Emergency Strip", new Vector3(midX, WorktopHeight - 0.1f, z - RowDepth * 0.5f - 0.012f), new Vector3(length, 0.03f, 0.02f), Mat(Palette.Teal, Finish.Glow, 1.6f));
            strip.SetActive(false);
            emergency.Add(strip);
        }

        private static KitchenStation BuildStation(Transform row, StationDefinition definition, Vector3 position, float width)
        {
            var root = Group("Station_" + definition.id, row, position);
            var station = root.gameObject.AddComponent<KitchenStation>();
            station.definition = definition;

            var collider = root.gameObject.AddComponent<BoxCollider>();
            collider.center = new Vector3(0f, 0.72f, 0f);
            collider.size = new Vector3(width - 0.03f, 1.44f, RowDepth + 0.04f);

            float front = -RowDepth * 0.5f;

            // Door panel in the station's colour so each bin has its own identity.
            Box(root, "Door", new Vector3(0f, 0.45f, front + 0.02f), new Vector3(width - 0.1f, 0.7f, 0.03f), Mat(Palette.Hex("338F92")));
            Box(root, "Colour Band", new Vector3(0f, 0.8f, front + 0.008f), new Vector3(width - 0.1f, 0.07f, 0.03f), Mat(definition.accent, Finish.Emissive, 0.25f));
            Box(root, "Handle", new Vector3(0f, 0.14f, front - 0.005f), new Vector3(width * 0.4f, 0.03f, 0.03f), Mat(Palette.Steel, Finish.Glossy));

            // Placemat under the prop.
            Box(root, "Mat", new Vector3(0f, WorktopHeight + 0.004f, 0f), new Vector3(width - 0.1f, 0.008f, RowDepth - 0.08f), Mat(definition.accent.Darker(0.1f).Lighter(0.45f)))
                .GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var propRoot = Group("Prop", root, new Vector3(0f, WorktopHeight + 0.008f, 0f));
            float propScale = definition.kind == StationKind.Cooker ? 1f : Mathf.Min(1f, (width - 0.12f) / 0.72f);
            propRoot.localScale = Vector3.one * propScale;
            PropFactory.BuildStationProp(definition.propKey, definition.accent, propRoot);
            station.propRoot = propRoot;

            float propHeight = PropHeight(definition.propKey) * propScale;
            station.workPoint = Group("Work Point", root, new Vector3(0f, WorktopHeight + propHeight + 0.02f, 0f));
            var perch = Group("Perch", root, new Vector3(0f, WorktopHeight + propHeight * 0.75f, 0.02f));
            perch.localEulerAngles = new Vector3(0f, 180f + Yaw, 0f);
            station.perch = perch;
            station.tagAnchor = Group("Tag Anchor", root, new Vector3(0f, 0.43f, front - 0.01f));

            // "Tap me next" frame around the worktop.
            var highlight = Group("Highlight", root, new Vector3(0f, WorktopHeight + 0.012f, 0f));
            var glow = Mat(Palette.Butter, Finish.Glow, 1.7f);
            float w = width - 0.06f;
            float d = RowDepth - 0.02f;
            const float bar = 0.045f;
            Box(highlight, "Front", new Vector3(0f, 0f, -d * 0.5f), new Vector3(w, 0.02f, bar), glow);
            Box(highlight, "Back", new Vector3(0f, 0f, d * 0.5f), new Vector3(w, 0.02f, bar), glow);
            Box(highlight, "Left", new Vector3(-w * 0.5f, 0f, 0f), new Vector3(bar, 0.02f, d), glow);
            Box(highlight, "Right", new Vector3(w * 0.5f, 0f, 0f), new Vector3(bar, 0.02f, d), glow);
            Box(highlight, "Wash", new Vector3(0f, 0.005f, 0f), new Vector3(w, 0.01f, d), Mat(Palette.Butter, Finish.GlowAdd, 0.22f));
            Box(highlight, "Front Face", new Vector3(0f, -0.47f, front - 0.012f), new Vector3(w, 0.86f, 0.01f), Mat(Palette.Butter, Finish.GlowAdd, 0.14f));
            highlight.gameObject.SetActive(false);
            station.highlight = highlight.gameObject;
            return station;
        }

        /// <summary>Rough height of each placeholder prop, used to place the work point and the raccoon's perch.</summary>
        private static float PropHeight(string key)
        {
            switch (key)
            {
                case PropFactory.Broth: return 0.34f;
                case PropFactory.Noodles: return 0.24f;
                case PropFactory.Potato: return 0.24f;
                case PropFactory.Bun: return 0.17f;
                case PropFactory.Patty: return 0.28f;
                case PropFactory.Cheese: return 0.18f;
                case PropFactory.Garnish: return 0.3f;
                case PropFactory.Stove: return 0.25f;
                case PropFactory.Fryer: return 0.3f;
                case PropFactory.Grill: return 0.16f;
                default: return 0.25f;
            }
        }

        private static PrepTray BuildPass(Transform row, Vector3 position)
        {
            var root = Group("Pass (Prep Tray)", row, position);
            var tray = root.gameObject.AddComponent<PrepTray>();

            Lathe(root, "Board", new Vector3(0f, 0.008f, 0f), "pass_board", MeshKit.Puck(0.4f, 0.035f), Mat(Palette.Wood), 28);
            Lathe(root, "Board Inlay", new Vector3(0f, 0.044f, 0f), "pass_inlay", MeshKit.Puck(0.33f, 0.008f), Mat(Palette.WoodDark), 28);
            tray.plateAnchor = Group("Plate Anchor", root, new Vector3(0f, 0.054f, 0f));

            var glow = Group("Ready Glow", root, new Vector3(0f, 0.05f, 0f));
            var ring = Lathe(glow, "Ring", Vector3.zero, "pass_ring", MeshKit.Ring(0.43f, 0.35f), Mat(Palette.Coral, Finish.Glow, 1.7f), 28);
            IdleMotion.Pulse(ring, 0.06f, 1.2f);
            Ball(glow, "Halo", new Vector3(0f, 0.05f, 0f), new Vector3(1.15f, 0.1f, 1.15f), Mat(Palette.Coral, Finish.GlowAdd, 0.3f));
            glow.gameObject.SetActive(false);
            tray.readyGlow = glow.gameObject;

            // Front plate so the pass reads as a place, not a station to tap.
            float front = -RowDepth * 0.5f;
            Box(root, "Pass Door", new Vector3(0f, 0.45f - WorktopHeight, front + 0.02f), new Vector3(CookerSpacing - 0.1f, 0.7f, 0.03f), Mat(Palette.Hex("236468")));
            Box(root, "Pass Plaque", new Vector3(0f, 0.47f - WorktopHeight, front - 0.002f), new Vector3(0.56f, 0.2f, 0.02f), Mat(Palette.Cream));
            var label = NeonText(root, "Pass Label", "PLATE", new Vector3(0f, 0.47f - WorktopHeight, front - 0.016f), 1.5f, Palette.Ink);
            label.rectTransform.sizeDelta = new Vector2(1f, 0.3f);
            return tray;
        }

        // ===================================================================== lighting

        private static DinerLighting BuildLighting(Transform root, List<GameObject> emergency, List<Light> accentLights)
        {
            var lighting = root.gameObject.AddComponent<DinerLighting>();

            var keyObject = new GameObject("Key Light");
            keyObject.transform.SetParent(root, false);
            keyObject.transform.rotation = Quaternion.Euler(52f, 32f, 0f);
            var key = keyObject.AddComponent<Light>();
            key.type = LightType.Directional;
            key.color = new Color(1f, 0.87f, 0.7f);
            key.intensity = 1.25f;
            key.shadows = LightShadows.Soft;
            key.shadowStrength = 0.55f;
            keyObject.AddComponent<UniversalAdditionalLightData>();

            var warm = new List<Light>();
            var glows = new List<GameObject>();
            float slotMid = CentreX(SlotZ);
            float[] lampX = { slotMid - SlotSpacing * 1.5f, slotMid - SlotSpacing * 0.5f, slotMid + SlotSpacing * 0.5f, slotMid + SlotSpacing * 1.5f };
            Color[] shade = { Palette.Teal, Palette.Coral, Palette.Teal, Palette.Coral };
            for (int i = 0; i < lampX.Length; i++)
            {
                var lamp = Group("Pendant Lamp " + (i + 1), root, new Vector3(lampX[i], 3.05f, 0.62f));
                Cyl(lamp, "Cord", new Vector3(0f, 2.3f, 0f), 0.025f, 4.2f, Mat(Palette.Ink)).GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var shadeObject = Lathe(lamp, "Shade", Vector3.zero, "lamp_shade", MeshKit.Shade(0.3f, 0.09f, 0.26f), Mat(shade[i], Finish.Glossy), 24);
                shadeObject.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;
                var bulb = Ball(lamp, "Bulb", new Vector3(0f, 0.02f, 0f), Vector3.one * 0.2f, Mat(Palette.Butter, Finish.Glow, 1.8f));
                var halo = Ball(lamp, "Halo", new Vector3(0f, -0.02f, 0f), Vector3.one * 1.05f, Mat(Palette.Amber, Finish.GlowAdd, 0.2f));
                glows.Add(bulb);
                glows.Add(halo);

                // Only the two central lamps cast real light: enough warmth, half the cost.
                if (i == 1 || i == 2)
                    warm.Add(PointLight(lamp, "Light", new Vector3(0f, -0.25f, 0f), new Color(1f, 0.74f, 0.42f), 5.5f, 6.5f));
            }

            // A soft warm fill over the ingredient row so the nearest stations glow.
            warm.Add(PointLight(root, "Kitchen Fill", new Vector3(CentreX(-2f), 2.6f, -2.2f), new Color(1f, 0.8f, 0.55f), 4f, 7f));

            lighting.keyLight = key;
            lighting.warmLights = warm.ToArray();
            lighting.poweredGlows = glows.ToArray();
            lighting.accentLights = accentLights.ToArray();
            lighting.emergencyGlows = emergency.ToArray();

            RenderSettings.ambientSkyColor = lighting.ambientSky;
            RenderSettings.ambientEquatorColor = lighting.ambientEquator;
            RenderSettings.ambientGroundColor = lighting.ambientGround;
            return lighting;
        }

        private static Light PointLight(Transform parent, string name, Vector3 localPosition, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPosition;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            go.AddComponent<UniversalAdditionalLightData>();
            return light;
        }

        // ======================================================================= camera

        private static Camera BuildCamera(out CameraRig rig)
        {
            var go = new GameObject("Main Camera") { tag = "MainCamera" };
            var camera = go.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Palette.Night;
            camera.nearClipPlane = 0.3f;
            camera.farClipPlane = 60f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            go.AddComponent<AudioListener>();

            var data = go.AddComponent<UniversalAdditionalCameraData>();
            data.renderPostProcessing = true; // the colour grade itself is created at run time by DinerGrade
            data.renderShadows = true;
            data.antialiasing = AntialiasingMode.None;

            var raycaster = go.AddComponent<PhysicsRaycaster>();
            raycaster.eventMask = ~0;

            rig = go.AddComponent<CameraRig>();
            rig.pitch = Pitch;
            rig.yaw = Yaw;
            rig.distance = 18f;
            // Front-centre of the ingredient row: the lowest thing on screen that must stay visible,
            // sitting on the screen's vertical axis so every row is centred.
            rig.anchorPoint = new Vector3(CentreX(IngredientRowZ), 0.05f, IngredientRowZ - RowDepth * 0.5f);
            rig.anchorViewportY = 0.21f;
            rig.visibleWidth = 5.2f;
            rig.minVisibleHeight = 10.4f;
            return camera;
        }

        // ================================================================= game systems

        private static GameManager BuildGameSystems(GameDatabase db, DinerLayout layout, CameraRig rig)
        {
            var go = new GameObject("Game");
            var manager = go.AddComponent<GameManager>();
            var orders = go.AddComponent<OrderManager>();
            var keeper = go.AddComponent<ScoreKeeper>();
            var kitchen = go.AddComponent<KitchenController>();
            var spawner = go.AddComponent<CustomerSpawner>();
            var director = go.AddComponent<EventDirector>();
            var audio = go.AddComponent<AudioManager>();

            keeper.Configure(db);
            audio.Configure(db);
            kitchen.Configure(layout, orders, keeper);
            spawner.Configure(layout, orders);
            director.Configure(db, layout, orders, kitchen, spawner, keeper, audio);
            manager.Configure(db, layout, orders, kitchen, spawner, director, keeper, audio, rig);
            return manager;
        }

        // ==================================================================== interface

        private static void BuildInterface(Camera camera, GameManager game)
        {
            var canvasObject = new GameObject("UI Canvas", typeof(RectTransform));
            canvasObject.layer = LayerMask.NameToLayer("UI");
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 10;
            canvas.additionalShaderChannels = AdditionalCanvasShaderChannels.TexCoord1 | AdditionalCanvasShaderChannels.Normal | AdditionalCanvasShaderChannels.Tangent;

            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080f, 1920f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            scaler.referencePixelsPerUnit = 100f;

            canvasObject.AddComponent<GraphicRaycaster>();
            var ui = canvasObject.AddComponent<UIRoot>();
            ui.Configure(camera);

            var eventSystemObject = new GameObject("EventSystem");
            eventSystemObject.AddComponent<EventSystem>();
            var module = eventSystemObject.AddComponent<InputSystemUIInputModule>();
            WireInputActions(module);

            var input = game.gameObject.AddComponent<GameInput>();
            input.Configure(ui, camera);
        }

        /// <summary>Points the UI input module at the project's input actions asset (mouse, touch, gamepad, keyboard).</summary>
        private static void WireInputActions(InputSystemUIInputModule module)
        {
            const string path = "Assets/Settings/InputSystem_Actions.inputactions";
            var asset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(path);
            if (asset == null) return; // GameInput assigns the built-in defaults at runtime instead.

            var references = AssetDatabase.LoadAllAssetsAtPath(path).OfType<InputActionReference>().ToList();
            InputActionReference Find(string action) =>
                references.FirstOrDefault(r => r != null && r.action != null && r.action.actionMap != null && r.action.actionMap.name == "UI" && r.action.name == action);

            module.actionsAsset = asset;
            module.point = Find("Point");
            module.leftClick = Find("Click");
            module.rightClick = Find("RightClick");
            module.middleClick = Find("MiddleClick");
            module.scrollWheel = Find("ScrollWheel");
            module.move = Find("Navigate");
            module.submit = Find("Submit");
            module.cancel = Find("Cancel");
            module.trackedDevicePosition = Find("TrackedDevicePosition");
            module.trackedDeviceOrientation = Find("TrackedDeviceOrientation");
        }
    }
}
