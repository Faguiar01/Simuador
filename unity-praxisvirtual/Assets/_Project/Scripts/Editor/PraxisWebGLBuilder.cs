using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Compilador automatizado WebGL (Unity 6.3 URP -> Vercel ../simulador-unity/):
    /// - Regenera a cena PraxisVirtual_MVP.unity atualizada (garantindo fontes WebGL e todos os ajustes QA/Etapa D!)
    /// - Aplica overrides de textura exclusivos da plataforma WebGL (512/256px + Crunch nos packs HDRP, 1024px nítido nas placas/uniformes)
    ///   sem alterar a qualidade do Editor Windows/Standalone!
    /// - Aplica otimizações oficiais de WebGL (Brotli + Decompression Fallback + OptimizeSize + Wasm2023 + Geometric Memory)
    /// - Gera o build compacto (< 50 MB por arquivo) pronto para GitHub + Vercel!
    /// Menu: PraxisVirtual -> 3. Compilar Build WebGL para Vercel
    /// CLI : -batchmode -nographics -quit -executeMethod PraxisVirtual.Editor.PraxisWebGLBuilder.BuildForVercelBatch
    /// </summary>
    public static class PraxisWebGLBuilder
    {
        private const string ScenePath = "Assets/_Project/Scenes/PraxisVirtual_MVP.unity";

        [MenuItem("PraxisVirtual/3. Compilar Build WebGL para Vercel")]
        public static void BuildForVercelMenu()
        {
            BuildInternal(regenerateScene: false);
        }

        public static void BuildForVercelBatch()
        {
            BuildInternal(regenerateScene: true);
        }

        /// <summary>
        /// Rebuild incremental WebGL (reaproveita a cena já atualizada + cache IL2CPP, aplicando otimização de texturas WebGL).
        /// </summary>
        public static void BuildForVercelFastBatch()
        {
            BuildInternal(regenerateScene: false);
        }

        private static void BuildInternal(bool regenerateScene)
        {
            Debug.Log("[PraxisWebGLBuilder] === INICIANDO PIPELINE WEBGL PRAXISVIRTUAL (UNITY 6.3 LTS) ===");

            if (regenerateScene)
            {
                Debug.Log("[PraxisWebGLBuilder] 1/5 Abrindo e regenerando cena PraxisVirtual_MVP.unity com todos os ajustes QA + Etapa D + Fontes WebGL...");
                if (File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ScenePath)))
                    UnityEditor.SceneManagement.EditorSceneManager.OpenScene(ScenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
                MvpFactorySceneGenerator.GenerateRealisticFactoryScene();
            }

            if (!File.Exists(Path.Combine(Directory.GetCurrentDirectory(), ScenePath)))
            {
                Debug.LogError($"[PraxisWebGLBuilder] Cena não encontrada: {ScenePath}");
                if (Application.isBatchMode) EditorApplication.Exit(2);
                return;
            }

            Debug.Log("[PraxisWebGLBuilder] 2/5 Aplicando PlayerSettings WebGL otimizados para Vercel + 30 alunos simultâneos...");
            ApplyOptimizedWebSettings();

            Debug.Log("[PraxisWebGLBuilder] 3/5 Aplicando overrides de textura exclusivos para WebGL (512/256px + Crunch nos packs 4K, 1024px nas placas/uniformes)...");
            OptimizeTexturesForWebGL();

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            string projectRoot = Directory.GetParent(Directory.GetCurrentDirectory()).FullName;
            string outDir = Path.Combine(projectRoot, "simulador-unity");
            string customIndexPath = Path.Combine(outDir, "index.html");
            string preservedCustomIndex = null;
            if (File.Exists(customIndexPath))
            {
                string existingHtml = File.ReadAllText(customIndexPath);
                if (existingHtml.Contains("PRAXISVIRTUAL 3D") && existingHtml.Contains("praxis-pass.js"))
                {
                    preservedCustomIndex = existingHtml;
                    Debug.Log("[PraxisWebGLBuilder] Preservando simulador-unity/index.html personalizado (PRAXIS + Passe da Aula + Mobile Touch).");
                }
            }
            if (Directory.Exists(outDir))
            {
                try { Directory.Delete(outDir, true); }
                catch (Exception ex) { Debug.LogWarning($"[PraxisWebGLBuilder] Aviso ao limpar pasta anterior: {ex.Message}"); }
            }
            Directory.CreateDirectory(outDir);

            Debug.Log($"[PraxisWebGLBuilder] 4/5 Compilando BuildPipeline.BuildPlayer(WebGL) -> {outDir}");
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;

            if (summary.result == BuildResult.Succeeded)
            {
                if (!string.IsNullOrEmpty(preservedCustomIndex))
                {
                    // Carimba nova versão atômica BUILD_VER para invalidar cache HTTP/IndexedDB e evitar mistura .data/.wasm!
                    string newVer = "3.1." + DateTime.UtcNow.ToString("yyyyMMddHHmm");
                    string stampedHtml = System.Text.RegularExpressions.Regex.Replace(
                        preservedCustomIndex,
                        "const BUILD_VER = \"[^\"]+\";",
                        $"const BUILD_VER = \"{newVer}\";");
                    File.WriteAllText(customIndexPath, stampedHtml);
                    Debug.Log($"[PraxisWebGLBuilder] simulador-unity/index.html restaurado com BUILD_VER={newVer}!");
                }
                Debug.Log($"[PraxisWebGLBuilder] 5/5 SUCESSO! Build WebGL concluído em {summary.totalTime.TotalSeconds:0.0}s | Tamanho total: {summary.totalSize / (1024.0 * 1024.0):0.00} MB -> {outDir}");
                LogOutputFileSizes(outDir);
            }
            else
            {
                Debug.LogError($"[PraxisWebGLBuilder] FALHA NO BUILD WEBGL: result={summary.result}, errors={summary.totalErrors}, warnings={summary.totalWarnings}");
                if (Application.isBatchMode) EditorApplication.Exit(1);
            }
        }

        private static void OptimizeTexturesForWebGL()
        {
            var candidates = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            // 1. Todas as dependências reais da cena MVP
            foreach (string dep in AssetDatabase.GetDependencies(ScenePath, true))
            {
                if (dep.StartsWith("Assets/", StringComparison.OrdinalIgnoreCase))
                    candidates.Add(dep);
            }

            // 2. Texturas em Resources (carregadas em runtime: uniformes SENAI/PRAXIS e ícones de EPI)
            string[] resGuids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/_Project/Resources" });
            foreach (string guid in resGuids)
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                if (!string.IsNullOrEmpty(p))
                    candidates.Add(p);
            }

            var toReimport = new List<string>();
            AssetDatabase.StartAssetEditing();
            try
            {
                foreach (string path in candidates)
                {
                    TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
                    if (importer == null) continue;

                    int targetMaxSize;
                    int targetQuality;
                    ClassifyWebGLTextureBudget(path, importer, out targetMaxSize, out targetQuality);

                    TextureImporterPlatformSettings ps = importer.GetPlatformTextureSettings("WebGL");
                    bool alreadyConfigured =
                        ps.overridden &&
                        ps.maxTextureSize == targetMaxSize &&
                        ps.textureCompression == TextureImporterCompression.Compressed &&
                        ps.crunchedCompression &&
                        ps.compressionQuality == targetQuality &&
                        ps.format == TextureImporterFormat.Automatic;

                    if (alreadyConfigured) continue;

                    ps.name = "WebGL";
                    ps.overridden = true;
                    ps.maxTextureSize = targetMaxSize;
                    ps.textureCompression = TextureImporterCompression.Compressed;
                    ps.crunchedCompression = true;
                    ps.compressionQuality = targetQuality;
                    ps.format = TextureImporterFormat.Automatic;
                    importer.SetPlatformTextureSettings(ps);
                    importer.SaveAndReimport();
                    toReimport.Add(path);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            if (toReimport.Count > 0)
                AssetDatabase.Refresh();

            Debug.Log($"[PraxisWebGLBuilder] Texturas otimizadas exclusivamente para plataforma WebGL: {toReimport.Count} reimportadas (total analisadas: {candidates.Count}).");
        }

        private static void ClassifyWebGLTextureBudget(string path, TextureImporter importer, out int maxSize, out int quality)
        {
            string norm = path.Replace('\\', '/');
            string fileNoExt = Path.GetFileNameWithoutExtension(norm).ToLowerInvariant();

            // Texturas próprias do projeto (placas didáticas, telas WMS/PCP, logo parede, uniformes SENAI/PRAXIS)
            if (norm.StartsWith("Assets/_Project/", StringComparison.OrdinalIgnoreCase))
            {
                if (norm.IndexOf("/Icons/", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    maxSize = 256;
                    quality = 65;
                    return;
                }
                maxSize = 1024;
                quality = 65;
                return;
            }

            // Packs HDRP (UnityFactorySceneHDRP / UnityWarehouseSceneHDRP — originalmente 4096x4096 BC7!)
            bool isSecondaryMap =
                importer.textureType == TextureImporterType.NormalMap ||
                fileNoExt.EndsWith("_n") ||
                fileNoExt.EndsWith("_normal") ||
                fileNoExt.EndsWith("_msao") ||
                fileNoExt.EndsWith("_ao") ||
                fileNoExt.EndsWith("_sao") ||
                fileNoExt.EndsWith("_shadow") ||
                fileNoExt.EndsWith("_mask") ||
                fileNoExt.EndsWith("_metallic") ||
                fileNoExt.EndsWith("_roughness") ||
                fileNoExt.EndsWith("_e");

            if (isSecondaryMap)
            {
                maxSize = 256;
                quality = 50;
            }
            else
            {
                maxSize = 512;
                quality = 55;
            }
        }

        private static void ApplyOptimizedWebSettings()
        {
            var target = NamedBuildTarget.WebGL;
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.WebGL, BuildTarget.WebGL);

            PlayerSettings.companyName = "SENAI SC - PRAXIS Industrial";
            PlayerSettings.productName = "PraxisVirtual 3D";
            PlayerSettings.runInBackground = true;
            PlayerSettings.SetIl2CppCodeGeneration(target, Il2CppCodeGeneration.OptimizeSize);
            // Mantém Low para preservar 100% dos DTOs JsonUtility (SimSessionState / JotaRadioClient / UcCurriculumModels)
            PlayerSettings.SetManagedStrippingLevel(target, ManagedStrippingLevel.Low);
            PlayerSettings.stripEngineCode = true;
            PlayerSettings.stripUnusedMeshComponents = true;

            // Brotli + Decompression Fallback (máxima compactação na Vercel HTTPS + fallback seguro em HTTP local)
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;
            PlayerSettings.WebGL.debugSymbolMode = WebGLDebugSymbolMode.Off;
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.wasm2023 = true;
            PlayerSettings.WebGL.initialMemorySize = 64;
            PlayerSettings.WebGL.memoryGrowthMode = WebGLMemoryGrowthMode.Geometric;
            PlayerSettings.WebGL.maximumMemorySize = 1024;
            PlayerSettings.WebGL.template = "APPLICATION:Default";

            // Usa DiskSize (rápido para compilar e compacto para navegador)
            UnityEditor.WebGL.UserBuildSettings.codeOptimization =
                UnityEditor.WebGL.WasmCodeOptimization.DiskSize;

            AssetDatabase.SaveAssets();
        }

        private static void LogOutputFileSizes(string outDir)
        {
            string buildDir = Path.Combine(outDir, "Build");
            if (!Directory.Exists(buildDir)) return;
            foreach (string f in Directory.GetFiles(buildDir))
            {
                var fi = new FileInfo(f);
                Debug.Log($"[PraxisWebGLBuilder]   Build/{fi.Name} -> {fi.Length / (1024.0 * 1024.0):0.00} MB");
            }
        }
    }
}
