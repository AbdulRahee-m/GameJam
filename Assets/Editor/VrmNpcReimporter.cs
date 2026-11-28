using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ExamPanic.EditorTools
{
    /// <summary>
    /// Forces a clean reimport of the VRM NPC avatars in Assets/ImportedAssets/AnimeNPCs.
    ///
    /// Why this exists: when UniVRM is first installed (or Library/ is deleted and rebuilt), Unity
    /// can queue the .vrm files for import in the SAME asset-database pass that is still importing
    /// and compiling the MToon10 shaders. The VRM importer's MaterialFactory then asks for the
    /// MToon10 shader, gets null back, and every avatar fails with:
    ///
    ///     ArgumentNullException: Value cannot be null. Parameter name: Shader
    ///
    /// With no avatar prefabs in the project, SchoolGame.unity reports its 27 NPC instances as
    /// "Missing Prefab with guid ...". Reimporting once the shaders are registered fixes it, and
    /// because the .meta GUIDs are never touched, the scene's NPC instances rebind automatically.
    /// </summary>
    public static class VrmNpcReimporter
    {
        private const string AnimeRoot      = "Assets/ImportedAssets/AnimeNPCs";
        private const string UrpMToonShader = "VRM10/Universal Render Pipeline/MToon10";
        private const string BirpMToonShader = "VRM10/MToon10";

        [MenuItem("Exam Panic/Reimport VRM NPCs")]
        public static void ReimportVrmNpcs()
        {
            if (!AssetDatabase.IsValidFolder(AnimeRoot))
            {
                Debug.LogError($"[VrmNpcReimporter] Folder '{AnimeRoot}' does not exist.");
                return;
            }

            // Guard against the exact failure this tool exists to repair: if MToon10 is not in the
            // shader registry yet, reimporting now would fail the same way all over again.
            if (!ShadersReady(out string shaderReport))
            {
                EditorUtility.DisplayDialog(
                    "MToon10 Shaders Not Registered Yet",
                    "The VRM MToon10 shaders are not available yet, so reimporting now would fail " +
                    "with the same null-Shader error.\n\n" + shaderReport +
                    "\n\nWait for script compilation and shader import to finish (spinner in the " +
                    "bottom-right corner), then run this again. If it never clears, close Unity, " +
                    "delete the Library folder, and reopen the project.",
                    "OK"
                );
                Debug.LogError($"[VrmNpcReimporter] Aborted — MToon10 not found.\n{shaderReport}");
                return;
            }

            string[] files = Directory.GetFiles(AnimeRoot, "*.vrm", SearchOption.AllDirectories);
            System.Array.Sort(files);
            if (files.Length == 0)
            {
                Debug.LogWarning($"[VrmNpcReimporter] No .vrm files found under '{AnimeRoot}'.");
                return;
            }

            Debug.Log($"[VrmNpcReimporter] Reimporting {files.Length} .vrm avatars. {shaderReport}");

            try
            {
                for (int i = 0; i < files.Length; i++)
                {
                    string assetPath = files[i].Replace("\\", "/");
                    EditorUtility.DisplayProgressBar(
                        "Reimporting VRM NPCs",
                        $"{Path.GetFileName(assetPath)}  ({i + 1}/{files.Length})",
                        (float)i / files.Length
                    );

                    AssetDatabase.ImportAsset(
                        assetPath,
                        ImportAssetOptions.ForceUpdate | ImportAssetOptions.ForceSynchronousImport
                    );
                }
            }
            finally
            {
                EditorUtility.ClearProgressBar();
            }

            AssetDatabase.Refresh();
            ReportResults(files);
        }

        /// <summary>Verification-only pass — reports which avatars are importable without touching them.</summary>
        [MenuItem("Exam Panic/Check VRM NPC Import Status")]
        public static void CheckVrmNpcStatus()
        {
            if (!AssetDatabase.IsValidFolder(AnimeRoot))
            {
                Debug.LogError($"[VrmNpcReimporter] Folder '{AnimeRoot}' does not exist.");
                return;
            }

            ShadersReady(out string shaderReport);
            Debug.Log($"[VrmNpcReimporter] {shaderReport}");

            string[] files = Directory.GetFiles(AnimeRoot, "*.vrm", SearchOption.AllDirectories);
            System.Array.Sort(files);
            ReportResults(files);
        }

        private static bool ShadersReady(out string report)
        {
            bool urp  = Shader.Find(UrpMToonShader) != null;
            bool birp = Shader.Find(BirpMToonShader) != null;
            report = $"Shader registry: URP MToon10 = {(urp ? "FOUND" : "MISSING")}, " +
                     $"BiRP MToon10 = {(birp ? "FOUND" : "MISSING")}.";
            // The project renders through URP, so the URP variant is the one the importer needs.
            return urp;
        }

        private static void ReportResults(string[] files)
        {
            List<string> ok = new List<string>();
            List<string> bad = new List<string>();

            foreach (string f in files)
            {
                string assetPath = f.Replace("\\", "/");
                GameObject go = AssetDatabase.LoadAssetAtPath<GameObject>(assetPath);
                if (go != null) ok.Add(Path.GetFileName(assetPath));
                else bad.Add(Path.GetFileName(assetPath));
            }

            if (bad.Count == 0)
            {
                Debug.Log(
                    $"[VrmNpcReimporter] SUCCESS — all {ok.Count} VRM avatars imported as prefabs:\n  " +
                    string.Join("\n  ", ok) +
                    "\n\nReopen Assets/Scenes/SchoolGame.unity; the 27 NPC instances rebind by GUID automatically."
                );
            }
            else
            {
                Debug.LogError(
                    $"[VrmNpcReimporter] {bad.Count}/{files.Length} avatars still FAILED to import:\n  " +
                    string.Join("\n  ", bad) +
                    (ok.Count > 0 ? $"\n\nImported fine ({ok.Count}):\n  " + string.Join("\n  ", ok) : "") +
                    "\n\nCheck the Console for the underlying importer exception. If it is still " +
                    "'Value cannot be null. Parameter name: Shader', close Unity, delete the Library " +
                    "folder, and reopen so shaders are registered before any .vrm is touched."
                );
            }
        }
    }
}
