using System.IO;
using UnityEditor;
using UnityEngine;

namespace Eirania.Editor
{
    /// <summary>
    /// Mirrors single-source-of-truth repo root Localization/{id-ID,en-US}/*.json
    /// into Assets/_Eirania/Resources/Localization/ for synchronous offline loading on Android & Editor.
    /// </summary>
    public static class EiraniaLocalizationSync
    {
        private static readonly string[] Locales = new string[] { "id-ID", "en-US" };
        private static readonly string[] Files = new string[] { "UI.json", "Instructions.json", "LearningContent.json", "Stories.json" };

        [MenuItem("EIRANIA/Sync Localization")]
        public static void SyncFromRepoRoot()
        {
            string srcRoot = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "..", "Localization"));
            string dstRoot = Path.Combine(Application.dataPath, "_Eirania", "Resources", "Localization");
            if (!Directory.Exists(srcRoot))
            {
                Debug.LogError("[EIRANIA-SYNC] Source Localization directory not found: " + srcRoot);
                return;
            }

            int copied = 0;
            for (int i = 0; i < Locales.Length; i++)
            {
                string locale = Locales[i];
                string srcDir = Path.Combine(srcRoot, locale);
                string dstDir = Path.Combine(dstRoot, locale);
                Directory.CreateDirectory(dstDir);
                for (int f = 0; f < Files.Length; f++)
                {
                    string srcFile = Path.Combine(srcDir, Files[f]);
                    if (!File.Exists(srcFile)) continue;
                    string dstFile = Path.Combine(dstDir, Files[f]);
                    File.Copy(srcFile, dstFile, true);
                    copied++;
                }
            }
            AssetDatabase.Refresh();
            Debug.Log("[EIRANIA-SYNC] Mirrored " + copied + " localization JSON files to Resources/Localization.");
        }
    }
}
