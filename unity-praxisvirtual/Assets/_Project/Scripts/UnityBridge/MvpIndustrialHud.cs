using System;
using System.IO;
using System.Linq;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// HUD Industrial instantâneo (IMGUI) para o MVP Unity 6:
    /// Exibe OEE, Gargalo, WIP/Lei de Little, EPIs, 5S, controle de turno, Failure Injection
    /// e exportação direta de .simlab v3 SHA-256 para testar no docente-auditoria.html!
    /// </summary>
    public sealed class MvpIndustrialHud : MonoBehaviour
    {
        public SimulationRunner runner;
        public MvpPlayerController player;

        private GUIStyle _boxStyle;
        private GUIStyle _titleStyle;
        private GUIStyle _promptStyle;
        private GUIStyle _toastStyle;
        private bool _compactMode;

        private void EnsureStyles()
        {
            if (_boxStyle != null) return;
            _boxStyle = new GUIStyle(GUI.skin.box) { fontSize = 13, alignment = TextAnchor.MiddleLeft };
            _boxStyle.normal.textColor = Color.white;

            _titleStyle = new GUIStyle(GUI.skin.label) { fontSize = 14, fontStyle = FontStyle.Bold };
            _titleStyle.normal.textColor = new Color(0.22f, 0.74f, 0.97f);

            _promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 16, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            _promptStyle.normal.textColor = new Color(0.98f, 0.80f, 0.08f);

            _toastStyle = new GUIStyle(GUI.skin.box) { fontSize = 14, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            _toastStyle.normal.textColor = new Color(0.86f, 0.98f, 0.90f);
        }

        private void OnGUI()
        {
            if (runner == null || runner.Session == null || runner.LatestSnapshot == null) return;
            EnsureStyles();

            var s = runner.Session;
            var snap = runner.LatestSnapshot;
            int insp = s.obstaculosInspecionados.Values.Count(v => v);
            int corr = s.obstaculosCorrigidos.Values.Count(v => v);

            // Botão discreto para alternar modo cinema (tela limpa)
            if (GUI.Button(new Rect(Screen.width - 134, 14, 120, 26), _compactMode ? "📊 Mostrar HUD" : "🎬 Modo Cinema"))
            {
                _compactMode = !_compactMode;
            }

            if (_compactMode)
            {
                if (player != null && player.NearestInteractable != null)
                {
                    GUI.Box(
                        new Rect(Screen.width * 0.5f - 220, Screen.height - 76, 440, 42),
                        $"[ E ]  {player.NearestInteractable.displayLabel}",
                        _promptStyle
                    );
                }
                return;
            }

            // Barra Superior Industrial
            GUI.Box(new Rect(10, 10, Screen.width - 154, 68), "");
            GUI.Label(new Rect(22, 16, 360, 24), $"SENAI / MSEP · PraxisVirtual Pro (Unity 6)  |  {s.equipe}", _titleStyle);
            GUI.Label(
                new Rect(22, 42, Screen.width - 44, 24),
                $"Rodada: {s.rodadaAtual.ToUpper()} ({s.rodadaStatus})   |   OEE: {snap.Oee.GlobalPct:0.0}% (D:{snap.Oee.DisponibilidadePct:0}% P:{snap.Oee.PerformancePct:0}% Q:{snap.Oee.QualidadePct:0}%)   |   " +
                $"Gargalo: {snap.Gargalo}   |   WIP: {snap.Little.Wip} pç · LeadTime: {snap.Little.LeadTimeMin:0.00} min   |   EPIs: {(s.epiEquipado ? "OK" : "PEND")}   |   5S: {insp}/8 insp, {corr}/8 corr"
            );

            // Barra de Ações Rápidas (Esquerda)
            GUILayout.BeginArea(new Rect(10, 88, 230, 260));
            if (GUILayout.Button(s.rodadaStatus == "em_andamento" ? "⏸ Pausar Cronômetro" : "▶ Iniciar Turno (DES)", GUILayout.Height(30)))
            {
                s.rodadaStatus = s.rodadaStatus == "em_andamento" ? "pausada" : "em_andamento";
            }
            if (GUILayout.Button($"🔄 Alternar Rodada ({s.rodadaAtual})", GUILayout.Height(30)))
            {
                s.rodadaAtual = s.rodadaAtual == "Antes" ? "Depois" : "Antes";
                player?.ShowToast($"Rodada alterada para '{s.rodadaAtual}'. Agora você pode corrigir os 8 desvios 5S!");
            }
            if (GUILayout.Button("🚨 Injetar Crise Total (ENC 16)", GUILayout.Height(30)))
            {
                runner.InjectTeacherFailure(CrisisFailureType.TotalCrisis);
                player?.ShowToast("CRISE TOTAL ATIVA! 3 falhas injetadas (Sensor B, Milk Run e Temp > 90°C)!");
            }
            if (GUILayout.Button("✅ Normalizar Planta", GUILayout.Height(28)))
            {
                runner.NormalizeFactory();
                player?.ShowToast("Planta normalizada com sucesso.");
            }
            if (GUILayout.Button("💾 Exportar .simlab v3 (SHA-256)", GUILayout.Height(34)))
            {
                string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                string targetDir = Directory.Exists(desktop) ? desktop : Application.persistentDataPath;
                string path = runner.ExportSimlabToFolder("UNITY", targetDir);
                player?.ShowToast($"Exportado com sucesso! Arraste este arquivo no docente-auditoria.html:\n{path}", 9.0f);
            }
            GUILayout.EndArea();

            // Controles fixos no rodapé
            GUI.Box(new Rect(10, Screen.height - 38, 620, 28), "WASD/Setas: Mover  |  Botão Direito Mouse: Girar Câmera  |  Scroll: Zoom  |  E: Interagir");

            // Prompt [E]
            if (player != null && player.NearestInteractable != null)
            {
                GUI.Box(
                    new Rect(Screen.width * 0.5f - 220, Screen.height - 96, 440, 42),
                    $"[ E ]  {player.NearestInteractable.displayLabel}",
                    _promptStyle
                );
            }

            // Toast de eventos / Rádio JOTA
            if (player != null && player.ToastTimer > 0f && !string.IsNullOrEmpty(player.LastToastMessage))
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 320, 88, 640, 56), player.LastToastMessage, _toastStyle);
            }
        }
    }
}
