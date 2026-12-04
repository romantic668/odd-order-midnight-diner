using System.IO;
using UnityEditor;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// PLACEHOLDER ICONS. Renders each procedural 3D item / dish / character to a small PNG
    /// so the interface always matches the 3D art. Replace the PNGs in Generated/Icons (or
    /// assign other sprites on the definitions) when final icons exist.
    /// </summary>
    public static class IconBaker
    {
        private const int Size = 256;
        private const int IconLayer = 31;
        private static readonly Vector3 Stage = new Vector3(0f, -500f, 0f);

        /// <summary>Bakes icons for every station, dish and customer in the database and assigns them.</summary>
        public static void BakeAll(GameDatabase db)
        {
            ArtAssets.EnsureFolder(ArtAssets.IconFolder);
            // Switching scenes unloads unreferenced ScriptableObjects; always work on freshly loaded ones.
            db = ArtAssets.ReloadDatabase(db);

            var rig = new GameObject("Icon Rig");
            rig.transform.position = Stage;

            var cameraObject = new GameObject("Icon Camera");
            cameraObject.transform.SetParent(rig.transform, false);
            var camera = cameraObject.AddComponent<Camera>();
            camera.orthographic = true;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.cullingMask = 1 << IconLayer;
            camera.nearClipPlane = 0.1f;
            camera.farClipPlane = 30f;
            camera.allowHDR = false;
            camera.allowMSAA = true;
            camera.enabled = false;

            var lightObject = new GameObject("Icon Light");
            lightObject.transform.SetParent(rig.transform, false);
            lightObject.transform.rotation = Quaternion.Euler(48f, -28f, 0f);
            var light = lightObject.AddComponent<Light>();
            light.type = LightType.Directional;
            light.color = new Color(1f, 0.96f, 0.9f);
            light.intensity = 1.25f;
            light.shadows = LightShadows.None;
            light.cullingMask = 1 << IconLayer;

            var ambientMode = RenderSettings.ambientMode;
            var sky = RenderSettings.ambientSkyColor;
            var equator = RenderSettings.ambientEquatorColor;
            var ground = RenderSettings.ambientGroundColor;
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.62f, 0.6f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.52f, 0.48f, 0.5f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.32f, 0.34f);

            var texture = new RenderTexture(Size, Size, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            try
            {
                foreach (var station in db.stations)
                {
                    if (station == null)
                    {
                        Debug.LogWarning("[OddOrder] A station reference in the database is missing.");
                        continue;
                    }
                    var subject = new GameObject("Subject").transform;
                    subject.SetParent(rig.transform, false);
                    if (station.kind == StationKind.Cooker) PropFactory.BuildStationProp(station.propKey, station.accent, subject);
                    else PropFactory.BuildItem(station.propKey, subject);
                    station.icon = Bake(camera, texture, subject, "Station_" + station.id, 34f, 28f, 1.12f);
                    EditorUtility.SetDirty(station);
                    Object.DestroyImmediate(subject.gameObject);
                }

                foreach (var dish in db.dishes)
                {
                    if (dish == null) continue;
                    var subject = new GameObject("Subject").transform;
                    subject.SetParent(rig.transform, false);
                    PropFactory.BuildDish(dish.propKey, subject);
                    dish.icon = Bake(camera, texture, subject, "Dish_" + dish.id, 36f, 24f, 1.1f);
                    EditorUtility.SetDirty(dish);
                    Object.DestroyImmediate(subject.gameObject);
                }

                foreach (var customer in db.customers)
                {
                    if (customer == null) continue;
                    var subject = new GameObject("Subject").transform;
                    subject.SetParent(rig.transform, false);
                    subject.localEulerAngles = new Vector3(0f, 180f, 0f); // models face +Z; turn them to the camera
                    CustomerModelFactory.Build(customer, subject);
                    customer.portrait = Bake(camera, texture, subject, "Portrait_" + customer.id, 8f, -18f, 1.06f);
                    EditorUtility.SetDirty(customer);
                    Object.DestroyImmediate(subject.gameObject);
                }
            }
            finally
            {
                RenderTexture.active = null;
                camera.targetTexture = null;
                texture.Release();
                Object.DestroyImmediate(texture);
                Object.DestroyImmediate(rig);
                RenderSettings.ambientMode = ambientMode;
                RenderSettings.ambientSkyColor = sky;
                RenderSettings.ambientEquatorColor = equator;
                RenderSettings.ambientGroundColor = ground;
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"[OddOrder] Icons baked ({db.stations.Length} stations, {db.dishes.Length} dishes, {db.customers.Length} customers) into {ArtAssets.IconFolder}");
        }

        private static Sprite Bake(Camera camera, RenderTexture texture, Transform subject, string name, float pitch, float yaw, float padding)
        {
            Debug.Log($"[OddOrder] Baking icon {name}: {subject.GetComponentsInChildren<Renderer>(true).Length} renderers, cwd {System.IO.Directory.GetCurrentDirectory()}");
            // Animated bits (steam, pulses) and soft halos would only smear a tiny icon.
            foreach (var steam in subject.GetComponentsInChildren<SteamPuff>(true)) Object.DestroyImmediate(steam.gameObject);
            foreach (var renderer in subject.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;
                var material = renderer.sharedMaterial;
                if (material != null && material.renderQueue >= (int)UnityEngine.Rendering.RenderQueue.Transparent && material.shader.name.Contains("Glow"))
                    Object.DestroyImmediate(renderer.gameObject);
            }
            foreach (var t in subject.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = IconLayer;

            var renderers = subject.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0)
            {
                Debug.LogWarning($"[OddOrder] Icon '{name}' has nothing to render.");
                return null;
            }
            Bounds bounds = renderers[0].bounds;
            foreach (var r in renderers) bounds.Encapsulate(r.bounds);

            // The game camera looks towards +Z, so props and (turned) characters present their front to -Z.
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            camera.transform.SetPositionAndRotation(bounds.center - rotation * Vector3.forward * 10f, rotation);

            // Fit the bounds' corners into the square frame.
            float extent = 0.01f;
            Vector3 right = rotation * Vector3.right;
            Vector3 up = rotation * Vector3.up;
            for (int i = 0; i < 8; i++)
            {
                Vector3 corner = bounds.center + Vector3.Scale(bounds.extents, new Vector3((i & 1) == 0 ? -1f : 1f, (i & 2) == 0 ? -1f : 1f, (i & 4) == 0 ? -1f : 1f));
                Vector3 offset = corner - bounds.center;
                extent = Mathf.Max(extent, Mathf.Abs(Vector3.Dot(offset, right)), Mathf.Abs(Vector3.Dot(offset, up)));
            }
            camera.orthographicSize = extent * padding;
            camera.aspect = 1f;
            camera.targetTexture = texture;

            // Render on black and on white; the difference gives a clean alpha whatever the shaders write.
            Color[] onBlack = Capture(camera, texture, Color.black);
            Color[] onWhite = Capture(camera, texture, Color.white);
            var pixels = new Color[onBlack.Length];
            for (int i = 0; i < pixels.Length; i++)
            {
                Color b = onBlack[i];
                Color w = onWhite[i];
                float alpha = 1f - Mathf.Clamp01(Mathf.Max(w.r - b.r, Mathf.Max(w.g - b.g, w.b - b.b)));
                if (alpha < 0.004f) { pixels[i] = new Color(0f, 0f, 0f, 0f); continue; }
                pixels[i] = new Color(Mathf.Clamp01(b.r / alpha), Mathf.Clamp01(b.g / alpha), Mathf.Clamp01(b.b / alpha), alpha);
            }

            var image = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            image.SetPixels(pixels);
            image.Apply();
            string path = $"{ArtAssets.IconFolder}/{name}.png";
            File.WriteAllBytes(path, image.EncodeToPNG());
            Object.DestroyImmediate(image);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.maxTextureSize = 256;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.filterMode = FilterMode.Bilinear;
            importer.sRGBTexture = true;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color[] Capture(Camera camera, RenderTexture texture, Color background)
        {
            camera.backgroundColor = background;
            camera.Render();
            var previous = RenderTexture.active;
            RenderTexture.active = texture;
            var read = new Texture2D(Size, Size, TextureFormat.RGBA32, false, false);
            read.ReadPixels(new Rect(0, 0, Size, Size), 0, 0);
            read.Apply();
            RenderTexture.active = previous;
            Color[] pixels = read.GetPixels();
            Object.DestroyImmediate(read);
            return pixels;
        }
    }
}
