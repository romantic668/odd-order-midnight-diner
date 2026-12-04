using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OddOrder.EditorTools
{
    /// <summary>
    /// The "Odd Order" menu. "Build Everything" is the only step needed after opening the
    /// project for the first time: it imports the TextMeshPro resources, writes the content
    /// assets, bakes the icons and generates the playable diner scene.
    /// </summary>
    public static class OddOrderBuilder
    {
        private const string Menu = "Odd Order/";

        [MenuItem(Menu + "Build Everything (content + scene)", priority = 0)]
        public static void BuildEverythingMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorUtility.DisplayDialog("Odd Order", "Stop Play Mode before generating the scene.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

            WhenTextMeshProReady(() =>
            {
                BuildEverything();
                EditorUtility.DisplayDialog("Odd Order", "The diner is ready.\n\nThe scene Assets/OddOrder/Scenes/MidnightDiner.unity is open. Set the Game view to a portrait size (for example 1080 x 1920) and press Play.", "OK");
            });
        }

        [MenuItem(Menu + "Rebuild Diner Scene Only", priority = 1)]
        public static void RebuildSceneMenu()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ArtAssets.DatabasePath);
            if (db == null)
            {
                EditorUtility.DisplayDialog("Odd Order", "No content yet. Run 'Build Everything' first.", "OK");
                return;
            }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            WhenTextMeshProReady(() => BuildScene(db));
        }

        [MenuItem(Menu + "Open Diner Scene", priority = 20)]
        public static void OpenSceneMenu()
        {
            if (!File.Exists(ArtAssets.ScenePath))
            {
                EditorUtility.DisplayDialog("Odd Order", "The scene has not been generated yet. Run 'Build Everything' first.", "OK");
                return;
            }
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(ArtAssets.ScenePath);
        }

        [MenuItem(Menu + "Delete Local Save Data", priority = 40)]
        public static void DeleteSaveMenu()
        {
            string path = SaveSystem.FilePath;
            if (File.Exists(path)) File.Delete(path);
            SaveSystem.Unload();
            Debug.Log("[OddOrder] Save data deleted: " + path);
        }

        [MenuItem(Menu + "Show Save File Location", priority = 41)]
        public static void RevealSaveMenu() => EditorUtility.RevealInFinder(Path.GetDirectoryName(SaveSystem.FilePath));

        /// <summary>Runs the action now, or after importing the TextMeshPro essentials if they are missing.</summary>
        private static void WhenTextMeshProReady(Action action)
        {
            if (ProjectConfigurator.TextMeshProReady)
            {
                action();
                return;
            }

            Debug.Log("[OddOrder] Importing TextMeshPro Essential Resources first...");
            if (!ProjectConfigurator.ImportTextMeshProEssentials()) return;

            double deadline = EditorApplication.timeSinceStartup + 180.0;
            void Wait()
            {
                if (ProjectConfigurator.TextMeshProReady && !EditorApplication.isCompiling && !EditorApplication.isUpdating)
                {
                    EditorApplication.update -= Wait;
                    action();
                }
                else if (EditorApplication.timeSinceStartup > deadline)
                {
                    EditorApplication.update -= Wait;
                    Debug.LogError("[OddOrder] TextMeshPro resources did not finish importing. Use Window > TextMeshPro > Import TMP Essential Resources, then run Build Everything again.");
                }
            }
            EditorApplication.update += Wait;
        }

        /// <summary>Content assets, icons, scene and project settings, in dependency order.</summary>
        public static void BuildEverything()
        {
            ProjectConfigurator.ApplyPlayerSettings();
            var art = ArtAssets.BuildBaseMaterials();
            AssetDatabase.SaveAssets();

            ArtAssets.BeginPersisting(art);
            try
            {
                var db = ContentGenerator.Generate(art);

                // Icons are rendered in a throw-away empty scene so nothing else is in shot.
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                IconBaker.BakeAll(db);

                SceneGenerator.Generate(db);
            }
            finally
            {
                ArtAssets.EndPersisting();
            }

            ProjectConfigurator.AddSceneToBuild(ArtAssets.ScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[OddOrder] Build Everything finished: " + ArtAssets.ScenePath);
        }

        /// <summary>Batch helper: re-bakes only the icons (Unity.exe -executeMethod OddOrder.EditorTools.OddOrderBuilder.BakeIconsBatch).</summary>
        public static void BakeIconsBatch()
        {
            try
            {
                var db = AssetDatabase.LoadAssetAtPath<GameDatabase>(ArtAssets.DatabasePath);
                ArtAssets.BeginPersisting(db.art);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                IconBaker.BakeAll(db);
                ArtAssets.EndPersisting();
                AssetDatabase.SaveAssets();
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorApplication.Exit(1);
            }
        }

        public static void BuildScene(GameDatabase db)
        {
            ArtAssets.BeginPersisting(db.art);
            try
            {
                SceneGenerator.Generate(db);
            }
            finally
            {
                ArtAssets.EndPersisting();
            }
            ProjectConfigurator.AddSceneToBuild(ArtAssets.ScenePath);
            AssetDatabase.SaveAssets();
        }

        // ------------------------------------------------------------ command line

        /// <summary>
        /// Command-line entry point (do not pass -quit; this exits by itself):
        /// Unity.exe -batchmode -projectPath . -executeMethod OddOrder.EditorTools.OddOrderBuilder.BuildEverythingBatch
        /// </summary>
        public static void BuildEverythingBatch()
        {
            double deadline = EditorApplication.timeSinceStartup + 300.0;
            bool importing = false;

            void Step()
            {
                try
                {
                    if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;

                    if (!ProjectConfigurator.TextMeshProReady)
                    {
                        if (!importing)
                        {
                            importing = true;
                            if (!ProjectConfigurator.ImportTextMeshProEssentials()) { Finish(2); return; }
                        }
                        if (EditorApplication.timeSinceStartup > deadline)
                        {
                            Debug.LogError("[OddOrder] Timed out waiting for TextMeshPro resources.");
                            Finish(3);
                        }
                        return;
                    }

                    EditorApplication.update -= Step;
                    BuildEverything();
                    Finish(0);
                }
                catch (Exception e)
                {
                    Debug.LogException(e);
                    Finish(1);
                }
            }

            void Finish(int code)
            {
                EditorApplication.update -= Step;
                EditorApplication.Exit(code);
            }

            EditorApplication.update += Step;
        }
    }
}
