using System;
using System.Collections.Generic;
using System.IO;
using Eirania.App;
using Eirania.Core;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Eirania.Editor
{
    /// <summary>
    /// Deterministically builds all 7 canonical M2 Playable Greybox scenes under Assets/_Eirania/Scenes/
    /// and registers them in EditorBuildSettings (Bootstrap at index 0).
    /// Callable interactively via menu or headlessly via -executeMethod.
    /// </summary>
    public static class EiraniaM2SceneBuilder
    {
        private const string ScenesFolder = "Assets/_Eirania/Scenes";

        [MenuItem("EIRANIA/Build All M2 Scenes & Setup")]
        public static void BuildAllAndConfigure()
        {
            EiraniaLocalizationSync.SyncFromRepoRoot();
            EiraniaProjectConfigurator.ConfigureProject();
            BuildAllScenes();
            Debug.Log("[EIRANIA-M2] BuildAllAndConfigure completed cleanly.");
        }

        public static void BuildAllScenes()
        {
            string fullDir = Path.Combine(Application.dataPath, "_Eirania", "Scenes");
            Directory.CreateDirectory(fullDir);

            List<EditorBuildSettingsScene> buildScenes = new List<EditorBuildSettingsScene>();

            buildScenes.Add(CreateScene(EiraniaSceneNames.Bootstrap, typeof(BootstrapLoader), false));
            buildScenes.Add(CreateScene(EiraniaSceneNames.MainMenu, typeof(MainMenuController), true));
            buildScenes.Add(CreateScene(EiraniaSceneNames.CharacterSelection, typeof(CharacterSelectionController), true));
            buildScenes.Add(CreateScene(EiraniaSceneNames.ParentGate, typeof(ParentGateController), false));
            buildScenes.Add(CreateScene(EiraniaSceneNames.WorldMap, typeof(WorldMapController), false));
            buildScenes.Add(CreateScene(EiraniaSceneNames.W01LetterForest, typeof(LetterForestSceneController), true));
            buildScenes.Add(CreateScene(EiraniaSceneNames.Settings, typeof(SettingsController), false));

            EditorBuildSettings.scenes = buildScenes.ToArray();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[EIRANIA-M2] Built and registered " + buildScenes.Count + " scenes in EditorBuildSettings.");
        }

        private static EditorBuildSettingsScene CreateScene(string sceneName, Type controllerType, bool includeDirectionalLight)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(1f, 0.976f, 0.937f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.transform.position = new Vector3(0f, 1.5f, -5f);

            if (includeDirectionalLight)
            {
                GameObject lightGo = new GameObject("Directional Light");
                Light light = lightGo.AddComponent<Light>();
                light.type = LightType.Directional;
                light.intensity = 1.15f;
                light.color = new Color(1f, 0.96f, 0.88f, 1f);
                lightGo.transform.rotation = Quaternion.Euler(45f, -30f, 0f);
            }

            GameObject ctrlGo = new GameObject(controllerType.Name);
            ctrlGo.AddComponent(controllerType);

            string assetPath = ScenesFolder + "/" + sceneName + ".unity";
            bool saved = EditorSceneManager.SaveScene(scene, assetPath);
            if (!saved)
            {
                throw new InvalidOperationException("Failed to save scene: " + assetPath);
            }
            return new EditorBuildSettingsScene(assetPath, true);
        }
    }
}
