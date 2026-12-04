using System.IO;
using UnityEditor;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// Asset paths used by the generators, the five base materials, and the hooks that turn
    /// procedurally created materials/meshes into saved assets while a scene is being baked.
    /// </summary>
    public static class ArtAssets
    {
        public const string Root = "Assets/OddOrder";
        public const string DataFolder = Root + "/Data";
        public const string SceneFolder = Root + "/Scenes";
        public const string ScenePath = SceneFolder + "/MidnightDiner.unity";
        public const string GeneratedFolder = Root + "/Generated";
        public const string MaterialFolder = GeneratedFolder + "/Materials";
        public const string MeshFolder = GeneratedFolder + "/Meshes";
        public const string IconFolder = GeneratedFolder + "/Icons";
        public const string BaseMaterialFolder = Root + "/Materials";
        public const string DatabasePath = DataFolder + "/GameDatabase.asset";

        public static GameDatabase ReloadDatabase(GameDatabase fallback)
        {
            var loaded = AssetDatabase.LoadAssetAtPath<GameDatabase>(DatabasePath);
            return loaded != null ? loaded : fallback;
        }

        public static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        /// <summary>Creates (or refreshes) the five base materials every tinted material is copied from.</summary>
        public static ArtLibrary BuildBaseMaterials()
        {
            EnsureFolder(BaseMaterialFolder);
            var toon = Shader.Find("OddOrder/Toon");
            var glow = Shader.Find("OddOrder/Glow");
            if (toon == null || glow == null)
                throw new System.InvalidOperationException("OddOrder shaders were not found. Check Assets/OddOrder/Shaders for import errors.");

            return new ArtLibrary
            {
                toonBase = BaseMaterial("OddOrder_Toon", toon, Finish.Matte),
                toonTransparent = BaseMaterial("OddOrder_ToonTransparent", toon, Finish.Ghost),
                glow = BaseMaterial("OddOrder_Glow", glow, Finish.Glow),
                glowBlend = BaseMaterial("OddOrder_GlowSoft", glow, Finish.GlowSoft),
                glowAdditive = BaseMaterial("OddOrder_GlowAdditive", glow, Finish.GlowAdd)
            };
        }

        private static Material BaseMaterial(string name, Shader shader, Finish finish)
        {
            string path = $"{BaseMaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(shader) { name = name };
                AssetDatabase.CreateAsset(material, path);
            }
            material.shader = shader;
            material.enableInstancing = false;
            ArtKit.ConfigureBlend(material, finish);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>
        /// While active, every material and lathe mesh the art toolbox creates is written to
        /// Assets/OddOrder/Generated so the baked scene references real assets.
        /// </summary>
        public static void BeginPersisting(ArtLibrary library)
        {
            EnsureFolder(MaterialFolder);
            EnsureFolder(MeshFolder);
            ArtKit.Library = library;
            ArtKit.ClearCache();
            MeshKit.ClearCache();
            ArtKit.PersistMaterial = PersistMaterial;
            MeshKit.PersistMesh = PersistMesh;
        }

        public static void EndPersisting()
        {
            ArtKit.PersistMaterial = null;
            MeshKit.PersistMesh = null;
            ArtKit.ClearCache();
            MeshKit.ClearCache();
        }

        private static Material PersistMaterial(Material material)
        {
            string path = $"{MaterialFolder}/{material.name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null)
            {
                string keepName = existing.name;
                EditorUtility.CopySerialized(material, existing);
                existing.name = keepName;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(material);
                return existing;
            }
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        public static Mesh PersistMesh(Mesh mesh)
        {
            string path = $"{MeshFolder}/{mesh.name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                string keepName = existing.name;
                EditorUtility.CopySerialized(mesh, existing);
                existing.name = keepName;
                EditorUtility.SetDirty(existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>Loads or creates a ScriptableObject asset so re-running a generator keeps GUIDs (and scene references) stable.</summary>
        public static T LoadOrCreate<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            EnsureFolder(Path.GetDirectoryName(path).Replace('\\', '/'));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }
    }
}
