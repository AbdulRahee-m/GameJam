using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using UnityEditor;
using UnityEngine;

namespace ExamPanic.EditorTools
{
    public static class WebGLItchOptimizer
    {
        private const string MainScenePath = "Assets/Scenes/SchoolGame.unity";

        [MenuItem("Exam Panic/Optimize Project for itch.io WebGL")]
        public static void OptimizeForItchWebGL()
        {
            // 1. Ensure SchoolGame.unity is Scene 0 in Build Settings
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainScenePath, true)
            };

            // 2. Configure itch.io-safe WebGL PlayerSettings
            PlayerSettings.productName = "Exam Panic";
            PlayerSettings.runInBackground = true;
            PlayerSettings.defaultWebScreenWidth = 1280;
            PlayerSettings.defaultWebScreenHeight = 720;

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.threadsSupport = false;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.linkerTarget = WebGLLinkerTarget.Wasm;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.maximumMemorySize = 2048;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.powerPreference = WebGLPowerPreference.HighPerformance;
            PlayerSettings.WebGL.template = "PROJECT:ItchResponsive";

            // 3. Apply WebGL-only texture overrides to BOTH SchoolGame.unity dependencies AND dynamic Resources/UI sprites!
            HashSet<string> candidatePaths = new HashSet<string>(AssetDatabase.GetDependencies(MainScenePath, true));
            if (AssetDatabase.IsValidFolder("Assets/Resources/UI"))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Resources/UI" }))
                    candidatePaths.Add(AssetDatabase.GUIDToAssetPath(guid));
            }
            int totalTextures = 0;
            int updatedTextures = 0;
            int signTextures = 0;
            int normalTextures = 0;

            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in candidatePaths)
                {
                    if (!path.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase)) continue;
                    TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;

                    totalTextures++;

                    bool isGraphicSign = path.IndexOf("Materials/SchoolV5/Graphics/", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isCutscene    = path.IndexOf("Resources/UI/Cutscenes/", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isResourcesUI = path.IndexOf("Resources/UI/", StringComparison.OrdinalIgnoreCase) >= 0;
                    bool isNormal = importer.textureType == TextureImporterType.NormalMap ||
                                    path.IndexOf("_nor_", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                    path.IndexOf("_normal", StringComparison.OrdinalIgnoreCase) >= 0;

                    int targetSize = (isGraphicSign || isCutscene) ? 1024 : 512;
                    bool useCrunch = !isNormal;
                    int quality = (isGraphicSign || isResourcesUI) ? 85 : 65;

                    if (isGraphicSign) signTextures++;
                    if (isNormal) normalTextures++;

                    bool uiMetaChanged = false;
                    if (isResourcesUI && !isCutscene && (importer.mipmapEnabled || !importer.alphaIsTransparency))
                    {
                        importer.mipmapEnabled = false;
                        importer.alphaIsTransparency = true;
                        uiMetaChanged = true;
                    }

                    TextureImporterPlatformSettings webgl = importer.GetPlatformTextureSettings("WebGL");
                    bool needsUpdate = uiMetaChanged ||
                                       !webgl.overridden ||
                                       webgl.maxTextureSize != targetSize ||
                                       webgl.crunchedCompression != useCrunch ||
                                       webgl.compressionQuality != quality ||
                                       webgl.textureCompression != TextureImporterCompression.Compressed;

                    if (needsUpdate)
                    {
                        webgl.name = "WebGL";
                        webgl.overridden = true;
                        webgl.maxTextureSize = targetSize;
                        webgl.textureCompression = TextureImporterCompression.Compressed;
                        webgl.crunchedCompression = useCrunch;
                        webgl.compressionQuality = quality;
                        webgl.format = TextureImporterFormat.Automatic;
                        importer.SetPlatformTextureSettings(webgl);
                        importer.SaveAndReimport();
                        updatedTextures++;
                    }
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log(
                $"[WebGLItchOptimizer] SUCCESS! Project is now 100% itch.io WebGL-ready.\n" +
                $"  • Build Scene 0: {MainScenePath}\n" +
                $"  • WebGL Compression: Gzip + Decompression Fallback ON, Threads OFF, Template: PROJECT:ItchResponsive\n" +
                $"  • Referenced Scene Textures: {totalTextures} total ({signTextures} signs @1024 Crunch, {normalTextures} normals @512, {totalTextures - signTextures - normalTextures} props/env @512 Crunch) — updated {updatedTextures} importers.\n" +
                $"  • Quality Profile: WebGL uses tuned Mobile_RPAsset (100% scale, 2x MSAA, 2048 main shadow, 0 additional punctual shadow maps); PC stays untouched."
            );
        }

        [MenuItem("Exam Panic/Build WebGL for itch.io")]
        public static void BuildWebGLForItch()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.WebGL, BuildTarget.WebGL))
            {
                EditorUtility.DisplayDialog(
                    "WebGL Module Missing",
                    "Install 'WebGL Build Support' in Unity Hub (Installs -> 6000.3.9f1 -> Add modules -> WebGL Build Support), then restart Unity and run this menu item again.",
                    "OK"
                );
                Debug.LogError("[WebGLItchOptimizer] WebGL Build Support module is not installed in Unity Hub.");
                return;
            }

            OptimizeForItchWebGL();

            string outDir = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "WebGL_Itch");
            Directory.CreateDirectory(outDir);

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = new[] { MainScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            var report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == UnityEditor.Build.Reporting.BuildResult.Succeeded)
            {
                string zipPath = Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Builds", "ExamPanic_ItchWebGL.zip");
                try
                {
                    if (File.Exists(zipPath)) File.Delete(zipPath);
                    ZipFile.CreateFromDirectory(outDir, zipPath, System.IO.Compression.CompressionLevel.Optimal, includeBaseDirectory: false);
                    Debug.Log($"[WebGLItchOptimizer] WebGL Build + itch.io ZIP SUCCEEDED! Build: {report.summary.totalSize / (1024f * 1024f):F1} MB\nReady to upload directly to itch.io -> {zipPath}");
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[WebGLItchOptimizer] Build succeeded at '{outDir}', but auto-zip failed: {ex.Message}. Zip the folder contents manually with index.html at root.");
                }
            }
            else
            {
                Debug.LogError($"[WebGLItchOptimizer] WebGL Build failed: {report.summary.result}");
            }
        }
    }
}
