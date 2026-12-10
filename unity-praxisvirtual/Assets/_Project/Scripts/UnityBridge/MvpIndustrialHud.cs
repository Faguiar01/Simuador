using System;
using System.IO;
using System.Linq;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// HUD Industrial responsivo para o Unity 6 (sem cortes de texto em telas menores):
    /// - Telemetria ao vivo: OEE (D/P/Q), Gargalo, WIP/LeadTime, EPIs, 5S e Progresso Blocos 2–5
    /// - Ações rápidas: Turno DES, Rodada Antes/Depois, Crise ENC 16, Normalizar, Áudio 3D, Modo Cinema
    /// - Atalho de Mapa de Setores (para aula/demonstração rápida) e exportação .simlab v3 SHA-256 + CSV.
    /// </summary>
    public sealed class MvpIndustrialHud : MonoBehaviour
    {
        public SimulationRunner runner;
        public MvpPlayerController player;

        private GUIStyle _headerTitleStyle;
        private GUIStyle _headerLineStyle;
        private GUIStyle _promptStyle;
        private GUIStyle _toastStyle;
        private GUIStyle _footerStyle;
        private bool _compactMode;
        private bool _showTeleportMenu;

        private static readonly string[] MissionKeys =
        {
            "B2_CONF_OP", "B2_POKAYOKE", "B3_ERGO", "B4_KANBAN",
            "B4_MILKRUN_SMED", "B4_RESIDUOS", "B5_LOTO", "B5_SMART40", "B5_AUDIT"
        };

        private static readonly (string Label, Vector3 Pos)[] SectorTeleports =
        {
            ("1. Vestiário NR-06",       new Vector3(-15.5f, 0.08f, -10.0f)),
            ("2. Sala Qualidade (B2)",   new Vector3( -1.0f, 0.08f,  -8.0f)),
            ("3. Linha B · Ergo & SMED", new Vector3(  2.5f, 0.08f,   3.5f)),
            ("4. Almoxarifado Kanban",   new Vector3( 12.0f, 0.08f,  -7.5f)),
            ("5. Oficina LOTO 380V",     new Vector3(-28.5f, 0.08f,   3.0f)),
            ("6. Docas & CONAMA",        new Vector3( 22.5f, 0.08f,   8.0f)),
            ("7. Escritório CCO · IA",   new Vector3(-12.3f, 0.08f, -16.2f)),
            ("8. Escada → PCP (2º Andar)", new Vector3(-30.0f, 0.08f, -3.75f))
        };

        private void EnsureStyles()
        {
            if (_headerTitleStyle != null) return;
            _headerTitleStyle = new GUIStyle(GUI.skin.label) { fontSize = 13, fontStyle = FontStyle.Bold, wordWrap = false };
            _headerTitleStyle.normal.textColor = new Color(0.28f, 0.80f, 1.0f);

            _headerLineStyle = new GUIStyle(GUI.skin.label) { fontSize = 12, wordWrap = true };
            _headerLineStyle.normal.textColor = new Color(0.94f, 0.96f, 0.98f);

            _promptStyle = new GUIStyle(GUI.skin.box) { fontSize = 15, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = true };
            _promptStyle.normal.textColor = new Color(0.98f, 0.82f, 0.14f);

            _toastStyle = new GUIStyle(GUI.skin.box) { fontSize = 13, wordWrap = true, alignment = TextAnchor.MiddleCenter };
            _toastStyle.normal.textColor = new Color(0.86f, 0.98f, 0.90f);

            _footerStyle = new GUIStyle(GUI.skin.box) { fontSize = 12, alignment = TextAnchor.MiddleCenter };
            _footerStyle.normal.textColor = new Color(0.90f, 0.93f, 0.96f);
        }

        private void OnGUI()
        {
            if (runner == null || runner.Session == null || runner.LatestSnapshot == null) return;
            EnsureStyles();

            // Botões discretos no canto superior direito (sempre visíveis)
            float topBtnW = 124f;
            if (GUI.Button(new Rect(Screen.width - topBtnW - 10, 10, topBtnW, 25), _compactMode ? "📊 Mostrar HUD" : "🎬 Modo Cinema"))
            {
                _compactMode = !_compactMode;
            }
            if (GUI.Button(new Rect(Screen.width - topBtnW - 10, 38, topBtnW, 25), IndustrialAudioEngine.IsMuted ? "🔇 Som: OFF" : "🔊 Som: ON"))
            {
                IndustrialAudioEngine.ToggleMute();
            }
            if (player != null && GUI.Button(new Rect(Screen.width - topBtnW - 10, 66, topBtnW, 25), player.firstPersonMode ? "👁 3ª Pessoa [V]" : "👁 1ª Pessoa [V]"))
            {
                player.ToggleFirstPerson();
            }

            if (_compactMode)
            {
                DrawToastBanner(14f);
                DrawInteractPrompt();
                return;
            }

            var s = runner.Session;
            var snap = runner.LatestSnapshot;
            int insp = s.obstaculosInspecionados.Values.Count(v => v);
            int corr = s.obstaculosCorrigidos.Values.Count(v => v);
            int mDone = MissionKeys.Count(k => s.missoesBlocos.TryGetValue(k, out var v) && v is bool b && b);

            // Barra Superior Responsiva (nunca corta texto, mesmo em janelas pequenas!)
            float barW = Mathf.Max(420f, Screen.width - topBtnW - 28f);
            float barH = barW < 820f ? 84f : 68f;
            GUI.Box(new Rect(10, 10, barW, barH), "");
            GUI.Label(new Rect(20, 14, barW - 20, 20),
                $"SENAI / MSEP · PraxisVirtual Pro (Unity 6)  |  {s.equipe}  |  Rodada: {s.rodadaAtual.ToUpper()} ({s.rodadaStatus})",
                _headerTitleStyle);
            GUI.Label(new Rect(20, 34, barW - 20, barH - 36),
                $"OEE: {snap.Oee.GlobalPct:0.0}% (D:{snap.Oee.DisponibilidadePct:0}% P:{snap.Oee.PerformancePct:0}% Q:{snap.Oee.QualidadePct:0}%)  |  " +
                $"Gargalo: {snap.Gargalo}  |  WIP: {snap.Little.Wip} pç · LeadTime: {snap.Little.LeadTimeMin:0.00}m  |  " +
                $"EPI: {(s.epiEquipado ? "OK" : "PEND")}  |  5S: {corr}/8 ({insp} insp)  |  Blocos 2–5: {mDone}/9",
                _headerLineStyle);

            // Painel Lateral Esquerdo (esconde automaticamente quando modal está aberto para não poluir)
            if (!MissionStationModal.IsAnyOpen)
            {
                float panelY = 18f + barH;
                GUILayout.BeginArea(new Rect(10, panelY, 215, Mathf.Min(360f, Screen.height - panelY - 50f)));
                if (GUILayout.Button(s.rodadaStatus == "em_andamento" ? "⏸ Pausar Turno" : "▶ Iniciar Turno (DES)", GUILayout.Height(28)))
                {
                    s.rodadaStatus = s.rodadaStatus == "em_andamento" ? "pausada" : "em_andamento";
                }
                if (GUILayout.Button($"🔄 Rodada: {s.rodadaAtual}", GUILayout.Height(28)))
                {
                    s.rodadaAtual = s.rodadaAtual == "Antes" ? "Depois" : "Antes";
                    player?.ShowToast($"Rodada alterada para '{s.rodadaAtual}'. Agora você pode corrigir os 8 desvios 5S!");
                }
                if (GUILayout.Button("🚨 Crise Total (ENC 16)", GUILayout.Height(28)))
                {
                    runner.InjectTeacherFailure(CrisisFailureType.TotalCrisis);
                    IndustrialAudioEngine.PlayChime(false);
                    player?.ShowToast("CRISE TOTAL ATIVA! Resolva Sensor B (CCO 4.0), Milk Run (Kanban) e Temp > 90°C (LOTO)!");
                }
                if (GUILayout.Button("✅ Normalizar Planta", GUILayout.Height(26)))
                {
                    runner.NormalizeFactory();
                    IndustrialAudioEngine.PlayChime(true);
                    player?.ShowToast("Planta normalizada com sucesso.");
                }
                if (GUILayout.Button(_showTeleportMenu ? "🧭 Fechar Mapa Setores" : "🧭 Ir para Setor (B1–B5)", GUILayout.Height(26)))
                {
                    _showTeleportMenu = !_showTeleportMenu;
                }
                if (GUILayout.Button("💾 Exportar .simlab v3", GUILayout.Height(30)))
                {
                    string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                    string targetDir = Directory.Exists(desktop) ? desktop : Application.persistentDataPath;
                    string path = runner.ExportSimlabToFolder("UNITY", targetDir);
                    IndustrialAudioEngine.PlayChime(true);
                    player?.ShowToast($"Exportado! Arraste no docente-auditoria.html:\n{path}", 9.0f);
                }
                GUILayout.EndArea();

                // Menu rápido de navegação entre setores (útil para aulas e testes dos 20 encontros)
                if (_showTeleportMenu && player != null)
                {
                    GUILayout.BeginArea(new Rect(232, panelY, 225, 265), "Ir ao Setor", GUI.skin.window);
                    foreach (var sec in SectorTeleports)
                    {
                        if (GUILayout.Button(sec.Label, GUILayout.Height(25)))
                        {
                            var cc = player.GetComponent<CharacterController>();
                            if (cc != null) cc.enabled = false;
                            player.transform.position = sec.Pos;
                            if (cc != null) cc.enabled = true;
                            _showTeleportMenu = false;
                            player.ShowToast($"Deslocado para: {sec.Label}. Pressione [E] perto da estação.");
                        }
                    }
                    GUILayout.EndArea();
                }

                DrawInteractPrompt();

                // Toast de eventos / Rádio
                DrawToastBanner(panelY);

                // Rodapé de controles responsivo (muda automaticamente ao dirigir a Empilhadeira!)
                float fw = Mathf.Min(780f, Screen.width - 20f);
                string footerMsg = ForkliftDrivable.ActiveDriver != null
                    ? "🚜 EMPILHADEIRA NR-11  |  W/S: Andar/Ré  |  A/D: Virar  |  R/F: Garfos  |  B: Buzina  |  E / ESC: Descer"
                    : "WASD: Mover  |  Arrastar Mouse (Esq/Dir) ou Q/R: Girar Câmera  |  V: 1ª/3ª Pessoa  |  C: Mouse Livre  |  E: Interagir";
                GUI.Box(new Rect(10, Screen.height - 34, fw, 26), footerMsg, _footerStyle);
            }
        }

        private void DrawToastBanner(float topY)
        {
            if (MissionStationModal.IsAnyOpen) return;
            if (player != null && player.ToastTimer > 0f && !string.IsNullOrEmpty(player.LastToastMessage))
            {
                float tw = Mathf.Min(640f, Screen.width - 160f);
                GUI.Box(new Rect((Screen.width - tw) * 0.5f, topY, tw, 58f), player.LastToastMessage, _toastStyle);
            }
        }

        private void DrawInteractPrompt()
        {
            if (MissionStationModal.IsAnyOpen) return;
            if (player != null && player.NearestInteractable != null)
            {
                float pw = Mathf.Min(460f, Screen.width - 40f);
                GUI.Box(
                    new Rect((Screen.width - pw) * 0.5f, Screen.height - 86, pw, 42),
                    $"[ E ]  {player.NearestInteractable.displayLabel}",
                    _promptStyle
                );
            }
        }
    }
}
