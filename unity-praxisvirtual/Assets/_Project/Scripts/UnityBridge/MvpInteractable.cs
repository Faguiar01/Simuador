using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    public enum InteractableKind
    {
        VestiarioNr06,
        Obstacle5S,
        ChefiaNpc,
        B2Conferencia,
        B2PokaYoke,
        B3Ergonomia,
        B4Kanban,
        B4Smed,
        B4Conama,
        B5Loto,
        B5Smart40Terminal,
        B5Auditoria,
        ForkliftDrive,
        ReachliftChecklist,
        MachineInspectRobot,
        MachineInspectCompressor,
        MezzanineDoor
    }

    /// <summary>
    /// Ponto interativo [E] da planta Unity 6 cobrindo Blocos 1–5, Empilhadeira dirigível (NR-11)
    /// e inspeção/acionamento direto nas máquinas industriais!
    /// </summary>
    public sealed class MvpInteractable : MonoBehaviour
    {
        public static readonly List<MvpInteractable> All = new List<MvpInteractable>();

        public InteractableKind kind;
        public string itemId;
        public string displayLabel = "Interagir";
        public float interactRadius = 2.8f;

        [Header("Referências Opcionais")]
        public GameObject gateToUnlock;
        public GameObject problemVisual;
        public GameObject fixedVisual;
        public JotaRadioClient jotaClient;
        public string npcPersona;
        public ForkliftDrivable forklift;
        public RoboticArmMotion roboticArm;
        public MezzanineDoorOpener mezzanineDoor;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void MarkVisualFixed()
        {
            if (problemVisual != null) problemVisual.SetActive(false);
            if (fixedVisual != null) fixedVisual.SetActive(true);
            var marker = GetComponent<DiegeticStationMarker>();
            if (marker != null) marker.SetCompleted(true);
        }

        /// <summary>Restaura o estado visual inicial da estação/obstáculo ao trocar de Encontro ou iniciar nova sessão.</summary>
        public void ResetVisualState()
        {
            if (gateToUnlock != null) gateToUnlock.SetActive(true);
            if (problemVisual != null) problemVisual.SetActive(true);
            if (fixedVisual != null) fixedVisual.SetActive(false);
            var marker = GetComponent<DiegeticStationMarker>();
            if (marker != null) marker.SetCompleted(false);
        }

        public void TriggerInteract(MvpPlayerController player, SimulationRunner runner)
        {
            if (runner == null || runner.Session == null) return;
            var s = runner.Session;

            if (kind == InteractableKind.VestiarioNr06)
            {
                var vestModal = MissionStationModal.Instance;
                if (vestModal != null)
                {
                    IndustrialAudioEngine.PlayChime(true);
                    vestModal.OpenStation(this, player, runner);
                    return;
                }
                s.epiEquipado = true;
                s.epiJustificativa = "Calçado biqueira, óculos antirrisco e protetor auricular com CA válido (NR-06).";
                CriteriaEvaluator.Evaluate(s);
                player.ApplyEpiVisual(true);
                if (gateToUnlock != null) gateToUnlock.SetActive(false);
                IndustrialAudioEngine.PlayChime(true);
                player.ShowToast("EPIs NR-06 validados e equipados! Portão B1 e Empilhadeira NR-11 liberados!");
                return;
            }

            if (kind == InteractableKind.Obstacle5S)
            {
                bool firstInspect = !s.obstaculosInspecionados.TryGetValue(itemId, out bool prevI) || !prevI;
                s.obstaculosInspecionados[itemId] = true;
                if (s.rodadaAtual == "Depois")
                {
                    bool firstFix = !s.obstaculosCorrigidos.TryGetValue(itemId, out bool prevF) || !prevF;
                    s.obstaculosCorrigidos[itemId] = true;
                    MarkVisualFixed();
                    runner.Engine.SyncModifiers(s);
                    CriteriaEvaluator.Evaluate(s);
                    runner.SyncSessionOee();
                    if (firstFix) runner.RecordAuditEvent("5S_CORRIGIDO", $"{itemId} ({displayLabel}) corrigido na Rodada Depois.");
                    IndustrialAudioEngine.PlayChime(true);
                    player.ShowToast($"[5S CORRIGIDO] {displayLabel} — OEE atualizado: {runner.LatestSnapshot.Oee.GlobalPct:0.0}%!");
                }
                else
                {
                    CriteriaEvaluator.Evaluate(s);
                    if (firstInspect) runner.RecordAuditEvent("5S_INSPECIONADO", $"{itemId} ({displayLabel}) registrado na Rodada Antes.");
                    IndustrialAudioEngine.PlayChime(false);
                    player.ShowToast($"[DIAGNÓSTICO ANTES] {displayLabel} registrado! Clique em 'Ir p/ Depois' na barra superior após concluir os 8 pontos.");
                }
                return;
            }

            if (kind == InteractableKind.ChefiaNpc)
            {
                var npcModal = MissionStationModal.Instance;
                if (npcModal != null)
                {
                    IndustrialAudioEngine.PlayChime(true);
                    npcModal.OpenStation(this, player, runner);
                    return;
                }
                player.ShowToast($"Conectando com {displayLabel}...");
                if (jotaClient != null)
                {
                    jotaClient.AskManager(itemId, npcPersona, "Qual a prioridade técnica do nosso Squad agora?", reply =>
                    {
                        IndustrialAudioEngine.PlayChime(true);
                        player.ShowToast($"{displayLabel}: {reply}", 9.0f);
                    });
                }
                return;
            }

            if (kind == InteractableKind.ForkliftDrive)
            {
                var fl = forklift != null ? forklift : GetComponent<ForkliftDrivable>();
                if (fl != null) fl.EnterForklift(player, runner);
                return;
            }

            if (kind == InteractableKind.ReachliftChecklist)
            {
                var rl = forklift != null ? forklift : GetComponent<ForkliftDrivable>();
                if (rl != null)
                {
                    rl.EnterForklift(player, runner);
                    return;
                }
                if (!s.epiEquipado)
                {
                    runner.RecordEpiViolation("Tentativa de acionar Empilhadeira Retrátil NR-11 sem EPI NR-06");
                    IndustrialAudioEngine.PlayChime(false);
                    player.ShowToast("BLOQUEADO NR-06 / NR-11: Equipe os 3 EPIs no Dispenser do Vestiário antes de operar a Retrátil!", 6.5f);
                    return;
                }
                IndustrialAudioEngine.PlayChime(true);
                player.ShowToast("[CHECKLIST NR-11 · EMPILHADEIRA RETRÁTIL] Buzina: OK | Giroflex: OK | Freio: OK | Garfos sem trincas: OK | Bateria: 88%.", 7.5f);
                return;
            }

            if (kind == InteractableKind.MachineInspectRobot)
            {
                var arm = roboticArm != null ? roboticArm : GetComponent<RoboticArmMotion>();
                if (arm != null)
                {
                    arm.nr12SafetyStopped = !arm.nr12SafetyStopped;
                    IndustrialAudioEngine.PlayChime(!arm.nr12SafetyStopped);
                    string st = arm.nr12SafetyStopped
                        ? "PARADA DE SEGURANÇA NR-12 ACIONADA! Cortina de luz travou o braço robótico 6-eixos."
                        : "Célula Robótica 6-eixos REARMADA! Operando em sincronia com a Linha C.";
                    player.ShowToast(st, 6.0f);
                }
                return;
            }

            if (kind == InteractableKind.MachineInspectCompressor)
            {
                var inst = runner.LatestSnapshot.Instrumentacao;
                IndustrialAudioEngine.PlayChime(true);
                player.ShowToast($"[COMPRESSOR & RESERVATÓRIO NR-13] Pressão Linha: {inst.PressaoBar:0.0} bar | Temp: {inst.TemperaturaC:0.0} °C | Nível Óleo/Ar: {inst.NivelPct:0}% (Normal).", 7.0f);
                return;
            }

            if (kind == InteractableKind.MezzanineDoor)
            {
                var door = mezzanineDoor != null ? mezzanineDoor : GetComponent<MezzanineDoorOpener>();
                if (door != null) door.ToggleDoor(player);
                return;
            }

            // Blocos 2, 3, 4 e 5: abre o painel técnico interativo dedicado!
            var modal = MissionStationModal.Instance;
            if (modal != null)
            {
                modal.OpenStation(this, player, runner);
            }
        }
    }
}
