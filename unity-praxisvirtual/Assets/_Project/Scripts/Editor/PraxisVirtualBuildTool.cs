using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace PraxisVirtual.Editor
{
    /// <summary>
    /// Ferramenta 1-Clique para empacotar o PraxisVirtual Pro (Unity 6) como executável portátil Windows 64-bit (.exe),
    /// pronto para distribuição sem instalador nos laboratórios do SENAI/SC Joinville Norte!
    /// </summary>
    public static class PraxisVirtualBuildTool
    {
        private const string ScenePath = "Assets/_Project/Scenes/PraxisVirtual_MVP.unity";

        [MenuItem("PraxisVirtual/3. Gerar Executável Portátil Windows (.exe Lab. SENAI)")]
        public static void BuildPortableWindowsExe()
        {
            if (!File.Exists(ScenePath))
            {
                EditorUtility.DisplayDialog(
                    "Cena não encontrada",
                    "Gere primeiro a cena clicando em 'PraxisVirtual → 2. Gerar Galpão Realista 68x44m (1 Clique)' e salve (Ctrl+S).",
                    "OK");
                return;
            }

            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            PlayerSettings.companyName = "SENAI SC Joinville Norte";
            PlayerSettings.productName = "PraxisVirtual Pro AIAP 2027";
            PlayerSettings.bundleVersion = "3.0.0";

            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "PraxisVirtual_SENAI_Win64"));
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "PraxisVirtualPro.exe");

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            Debug.Log($"[PraxisVirtual] Iniciando build portátil Windows 64-bit em: {exePath}");
            BuildReport report = BuildPipeline.BuildPlayer(opts);
            if (report.summary.result == BuildResult.Succeeded)
            {
                EditorUtility.DisplayDialog(
                    "Executável Portátil Gerado!",
                    $"Build concluído com sucesso ({report.summary.totalSize / (1024f * 1024f):0.0} MB)!\n\nPasta pronta para copiar nos PCs do laboratório:\n{buildDir}",
                    "Abrir Pasta");
                EditorUtility.RevealInFinder(exePath);
            }
            else
            {
                EditorUtility.DisplayDialog("Falha no Build", $"Resultado: {report.summary.result}. Verifique o Console do Unity.", "OK");
            }
        }
    }
}
