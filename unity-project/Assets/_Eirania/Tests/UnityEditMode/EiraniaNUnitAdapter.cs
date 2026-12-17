using System.IO;
using Eirania.Core;
using Eirania.Tests.EditMode;
using Eirania.UI;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace Eirania.Tests.UnityEditMode
{
    public sealed class EiraniaNUnitAdapter
    {
        [Test]
        public void M1_CoreDomainSuite_All22Pass()
        {
            int exit = EiraniaM1TestSuite.Main(new string[0]);
            Assert.AreEqual(0, exit, "One or more M1 core domain tests failed.");
        }

        [Test]
        public void M2_DomainLocalizationAndStorageSuite_Pass()
        {
            string locRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Localization"));
            string schemaPath = Path.Combine(Application.dataPath, "_Eirania", "Storage", "Schema", "001_initial_schema.sql");
            string tmpDir = Path.Combine(Path.GetTempPath(), "EiraniaUtfEditMode");
            Directory.CreateDirectory(tmpDir);

            EiraniaM2DomainTests.TestRunSummary summary = EiraniaM2DomainTests.RunAll(locRoot, schemaPath, tmpDir);
            Assert.AreEqual(0, summary.Failed, string.Join("\n", summary.Lines.ToArray()));
            Assert.GreaterOrEqual(summary.Passed, 7);
        }

        [Test]
        public void M2_AllSevenScenesExistAndRegisteredInBuildSettings()
        {
            EditorBuildSettingsScene[] scenes = EditorBuildSettings.scenes;
            Assert.AreEqual(EiraniaSceneNames.OrderedBuildScenes.Length, scenes.Length, "Expected 7 registered build scenes.");
            for (int i = 0; i < EiraniaSceneNames.OrderedBuildScenes.Length; i++)
            {
                string expectedPath = "Assets/_Eirania/Scenes/" + EiraniaSceneNames.OrderedBuildScenes[i] + ".unity";
                Assert.AreEqual(expectedPath, scenes[i].path, "Build scene order mismatch at index " + i);
                Assert.IsTrue(scenes[i].enabled, "Build scene disabled: " + expectedPath);
                Assert.IsTrue(File.Exists(Path.Combine(Application.dataPath, "..", expectedPath)), "Missing scene file: " + expectedPath);
            }
        }

        [Test]
        public void M2_SafeAreaFitter_HandlesAndroidAspectRatios()
        {
            GameObject go = new GameObject("SafeAreaTest");
            try
            {
                RectTransform rt = go.AddComponent<RectTransform>();
                SafeAreaFitter fitter = go.AddComponent<SafeAreaFitter>();

                // 20:9 phone with left notch (2400x1080)
                fitter.ApplySafeAreaRect(new Rect(120, 0, 2280, 1080), 2400, 1080);
                Assert.AreEqual(0.05f, rt.anchorMin.x, 0.001f);
                Assert.AreEqual(1.0f, rt.anchorMax.x, 0.001f);

                // 16:9 standard (1920x1080)
                fitter.ApplySafeAreaRect(new Rect(0, 0, 1920, 1080), 1920, 1080);
                Assert.AreEqual(Vector2.zero, rt.anchorMin);
                Assert.AreEqual(Vector2.one, rt.anchorMax);

                // 4:3 tablet (2048x1536) with bottom gesture bar
                fitter.ApplySafeAreaRect(new Rect(0, 48, 2048, 1488), 2048, 1536);
                Assert.AreEqual(48f / 1536f, rt.anchorMin.y, 0.001f);
                Assert.AreEqual(1.0f, rt.anchorMax.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void M2_ResourcesLocalizationSynced()
        {
            string[] locales = new string[] { "id-ID", "en-US" };
            string[] files = new string[] { "UI", "Instructions", "LearningContent", "Stories" };
            for (int i = 0; i < locales.Length; i++)
            {
                for (int f = 0; f < files.Length; f++)
                {
                    TextAsset asset = Resources.Load<TextAsset>("Localization/" + locales[i] + "/" + files[f]);
                    Assert.IsNotNull(asset, "Missing synced localization asset: " + locales[i] + "/" + files[f]);
                }
            }
        }
    }
}
