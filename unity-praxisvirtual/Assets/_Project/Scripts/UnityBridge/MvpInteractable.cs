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
        MezzanineDoor,
        SitSeat,
        LockerUniformChange,
        FactoryExitDoor,
        TrainingProfessor,
        TrainingScreen,
        TrainingDeskTablet,
        RestroomStall,
        MaintenancePcmTerminal,
        MaintenanceLotoBoard,
        EmergencyExitDoor,
        InstrumentationCalibrate,
        InstrumentationProcessPid,
        InjectionMachineControl,
        InjectionHoistControl,
        GolfCartDrive,
        PushCart,
        DiagnosticStopE03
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
        public GolfCartDrivable golfCart;
        public PushCartInteractable pushCart;
        public RoboticArmMotion roboticArm;
        public MezzanineDoorOpener mezzanineDoor;
        public SittableSeat sittableSeat;
        public RestroomStallController restroomStall;

        private void OnEnable() => All.Add(this);
        private void OnDisable() => All.Remove(this);

        public void MarkVisualFixed()
        {
            if (problemVisual != null) problemVisual.SetActive(false);
            if (fixedVisual != null) fixedVisual.SetActive(true);
            var marker = GetComponent<DiegeticStationMarker>();
            if (marker != null) marker.SetCompleted(true);
        }

        /// <summary>
        /// Restaura o estado visual inicial da estação/obstáculo ao trocar de Encontro ou iniciar nova sessão.
        /// Nos Encontros 01–04 (Bloco 1: B1_MAPA / B1_ANTES / B1_DEPOIS), os 8 desvios 5S ficam ativos p/ análise e correção.
        /// A partir do Encontro 05 (Blocos 2, 3, 4 e 5), os desvios 5S já iniciam corrigidos e organizados (fábrica limpa!).
        /// </summary>
        public void ResetVisualState(string scenarioId = null)
        {
            if (gateToUnlock != null)
            {
                var sensorDoor = gateToUnlock.GetComponent<SensorSlidingDoor>();
                if (sensorDoor != null) sensorDoor.ForceCloseAndRefresh();
                else gateToUnlock.SetActive(true);
            }
            // Fábrica Modelo 5S: em TODOS os encontros, o chão de fábrica permanece limpo e organizado;
            // os 8 pontos 5S funcionam como Pontos de Auditoria Positiva (evidências de aplicação dos 5 Sensos)!
            bool isModel5S = kind == InteractableKind.Obstacle5S;
            if (problemVisual != null) problemVisual.SetActive(!isModel5S);
            if (fixedVisual != null) fixedVisual.SetActive(isModel5S);
            var marker = GetComponent<DiegeticStationMarker>();
            if (marker != null) marker.SetCompleted(false);
            var disp = GetComponent<EpiDispenser3DController>();
            if (disp != null) disp.ResetDispenser();
        }

        public void TriggerInteract(MvpPlayerController player, SimulationRunner runner)
        {
            // Carrinho Elétrico Externo não exige EPI fabril (circula apenas no campus externo!)
            if (kind == InteractableKind.GolfCartDrive)
            {
                var cart = golfCart != null ? golfCart : GetComponent<GolfCartDrivable>();
                if (cart != null) cart.EnterCart(player);
                return;
            }

            if (runner == null || runner.Session == null) return;
            var s = runner.Session;

            if (kind == InteractableKind.VestiarioNr06)
            {
                var dispModal = EpiDispenserModal.Instance;
                if (dispModal != null)
                {
                    dispModal.Open(this, player, runner);
                    return;
                }
                var vestModal = MissionStationModal.Instance;
                if (vestModal != null)
                {
                    IndustrialAudioEngine.PlayRfidBeep();
                    vestModal.OpenStation(this, player, runner);
                    return;
                }
                s.epiEquipado = true;
                s.epiJustificativa = "Calçado biqueira, óculos antirrisco e protetor auricular com CA válido (NR-06).";
                CriteriaEvaluator.Evaluate(s);
                player.ApplyEpiVisual(true);
                if (gateToUnlock != null && gateToUnlock.GetComponent<SensorSlidingDoor>() == null) gateToUnlock.SetActive(false);
                IndustrialAudioEngine.PlayDispenserVend(true);
                player.ShowToast("EPIs NR-06 validados e equipados! Portão B1 e Empilhadeira NR-11 liberados!");
                return;
            }

            // Verificação progressiva de EPIs NR-06 (Kit Básico + EPI Específico do setor/máquina!)
            if (!SectorEpiCatalog.CheckAccess(s, kind, itemId, displayLabel, out string blockMsg, out var missingSpec))
            {
                if (missingSpec != null)
                {
                    EpiDispenserModal.LastRecommendedSpecificKey = missingSpec.Key;
                    runner.RecordAuditEvent("ORIENTACAO_EPI_SETOR", $"Estação '{displayLabel}' orientou retirar {missingSpec.Title} ({missingSpec.CaLine}).");
                }
                else
                {
                    runner.RecordEpiViolation($"Tentativa de interagir com '{displayLabel}' sem Kit Básico NR-06");
                }
                IndustrialAudioEngine.PlayDispenserVend(false);
                player.ShowToast(blockMsg, 8.5f);
                return;
            }

            if (kind == InteractableKind.DiagnosticStopE03)
            {
                var diagModal = DiagnosticStopModal.Instance;
                if (diagModal != null)
                {
                    diagModal.Open(this, player, runner);
                    return;
                }
                return;
            }

            if (kind == InteractableKind.Obstacle5S)
            {
                var auditModal = Audit5SModal.Instance;
                if (auditModal != null)
                {
                    auditModal.Open(this, player, runner);
                    return;
                }
                // Fallback seguro caso a cena ainda não tenha Audit5SModal instanciado
                bool firstInspect = !s.obstaculosInspecionados.TryGetValue(itemId, out bool prevI) || !prevI;
                s.obstaculosInspecionados[itemId] = true;
                s.obstaculosCorrigidos[itemId] = true;
                MarkVisualFixed();
                runner.Engine.SyncModifiers(s);
                CriteriaEvaluator.Evaluate(s);
                runner.SyncSessionOee();
                if (firstInspect) runner.RecordAuditEvent("5S_AUDITORIA_APLICADA", $"Evidência positiva 5S registrada em {itemId}: {displayLabel}.");
                IndustrialAudioEngine.PlayChime(true);
                int totalAudit = 0;
                foreach (var kv in s.obstaculosInspecionados) if (kv.Value) totalAudit++;
                player.ShowToast($"[5S MODELO AUDITADO · {totalAudit}/8] {displayLabel} — Evidência registrada no relatório .simlab!", 7.0f);
                return;
            }

            if (kind == InteractableKind.TrainingProfessor || kind == InteractableKind.TrainingScreen || kind == InteractableKind.TrainingDeskTablet)
            {
                if (kind == InteractableKind.TrainingDeskTablet && SittableSeat.ActiveSeat == null)
                {
                    IndustrialAudioEngine.PlayUiClick();
                    if (player != null)
                        player.ShowToast("Sente-se na carteira [E] para usar o Tablet da mesa e acompanhar os slides no Telão 4K!", 5.5f);
                    return;
                }
                var briefing = TrainingBriefingModal.Instance;
                if (briefing != null)
                {
                    briefing.Open(runner, player, openedFromTablet: kind == InteractableKind.TrainingDeskTablet, autoSpeak: kind == InteractableKind.TrainingProfessor);
                    return;
                }
                if (TrainingScreenController.Instance != null)
                {
                    TrainingScreenController.Instance.NextSlide();
                    IndustrialAudioEngine.PlayUiClick();
                }
                return;
            }

            if (kind == InteractableKind.ChefiaNpc)
            {
                var dlg = NpcDialogOverlay.Instance;
                if (dlg != null)
                {
                    IndustrialAudioEngine.PlayUiClick();
                    dlg.OpenNpc(this, runner);
                    return;
                }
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
                    jotaClient.AskManager(itemId, npcPersona, "Qual a minha prioridade técnica agora?", reply =>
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

            if (kind == InteractableKind.MaintenancePcmTerminal)
            {
                var pcm = MaintenancePcmModal.Instance;
                if (pcm != null) pcm.OpenPcmTerminal(player);
                return;
            }

            if (kind == InteractableKind.MaintenanceLotoBoard)
            {
                MaintenancePcmModal.ToggleLotoKit(player);
                return;
            }

            if (kind == InteractableKind.EmergencyExitDoor)
            {
                var emergOpener = mezzanineDoor != null ? mezzanineDoor : GetComponent<MezzanineDoorOpener>();
                if (emergOpener != null)
                {
                    emergOpener.ToggleDoor(player);
                    if (runner != null)
                        runner.RecordAuditEvent(emergOpener.IsOpen ? "SAIDA_EMERGENCIA_NR23_ABERTA" : "SAIDA_EMERGENCIA_NR23_FECHADA",
                            emergOpener.IsOpen ? "Aprendiz acionou a barra antipânico da Porta Corta-Fogo NR-23 (acesso ao Ponto de Encontro externo)." : "Porta Corta-Fogo NR-23 fechada após verificação.");
                }
                else
                {
                    IndustrialAudioEngine.PlayChime(true);
                    if (player != null)
                        player.ShowToast("[SAÍDA DE EMERGÊNCIA NR-23] Porta Corta-Fogo com barra antipânico operacional!", 6.0f);
                }
                return;
            }

            if (kind == InteractableKind.InstrumentationCalibrate)
            {
                var instLab = InstrumentationLabModal.Instance;
                if (instLab != null) instLab.OpenCalibrationBench(player);
                return;
            }

            if (kind == InteractableKind.InstrumentationProcessPid)
            {
                var instLab = InstrumentationLabModal.Instance;
                if (instLab != null) instLab.OpenProcessPlantPid(player);
                return;
            }

            // Se a máquina tiver uma OS de Manutenção ativa emitida pelo Setor S5 (PCM/CMMS),
            // pressionar [E] na máquina abre diretamente o Checklist Técnico de Intervenção em Campo & LOTO!
            string maintLineId = null;
            if (itemId == "Maquina_Injetora_SMED") maintLineId = "Linha_A";
            else if (itemId == "Maquina_Portal_PokaYoke") maintLineId = "Linha_B";
            else if (itemId == "Maquina_Robo_NR12") maintLineId = "Linha_C";
            if (!string.IsNullOrEmpty(maintLineId) && MaintenancePcmModal.HasActiveWorkOrder(maintLineId))
            {
                var pcmField = MaintenancePcmModal.Instance;
                if (pcmField != null)
                {
                    pcmField.OpenFieldRepair(maintLineId, player);
                    return;
                }
            }

            if (kind == InteractableKind.InjectionMachineControl || kind == InteractableKind.InjectionHoistControl)
            {
                var injModal = InjectionMachineModal.Instance;
                if (injModal != null)
                {
                    injModal.Open(this, player, runner, startOnHoistTab: kind == InteractableKind.InjectionHoistControl);
                    return;
                }
            }

            if (kind == InteractableKind.B2PokaYoke || itemId == "Supermercado_Kanban_LinhaB" || itemId == "Supermercado_Kanban_LinhaC")
            {
                var stModal = ProductionStationsModal.Instance;
                if (stModal != null)
                {
                    stModal.Open(ProductionStationsModal.PanelMode.Phase2PokaYokeKanban, this, player, runner);
                    return;
                }
            }

            if (kind == InteractableKind.MachineInspectRobot)
            {
                var arm = roboticArm != null ? roboticArm : GetComponent<RoboticArmMotion>();
                var stModal = ProductionStationsModal.Instance;
                if (stModal != null)
                {
                    stModal.Open(ProductionStationsModal.PanelMode.Phase3RoboticCell, this, player, runner, arm);
                    return;
                }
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

            if (kind == InteractableKind.GolfCartDrive)
            {
                var cart = golfCart != null ? golfCart : GetComponent<GolfCartDrivable>();
                if (cart != null) cart.EnterCart(player);
                return;
            }

            if (kind == InteractableKind.PushCart)
            {
                var pc = pushCart != null ? pushCart : GetComponent<PushCartInteractable>();
                if (pc != null) pc.ToggleGrab(player);
                return;
            }

            if (kind == InteractableKind.MezzanineDoor)
            {
                var door = mezzanineDoor != null ? mezzanineDoor : GetComponent<MezzanineDoorOpener>();
                if (door != null) door.ToggleDoor(player);
                return;
            }

            if (kind == InteractableKind.SitSeat)
            {
                var seat = sittableSeat != null ? sittableSeat : GetComponent<SittableSeat>();
                if (seat != null) seat.SitDown(player);
                return;
            }

            if (kind == InteractableKind.RestroomStall)
            {
                var stall = restroomStall != null ? restroomStall : GetComponent<RestroomStallController>();
                if (stall != null) stall.TriggerStall(player, this);
                return;
            }

            if (kind == InteractableKind.LockerUniformChange)
            {
                bool epiReturned = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                bool epiActive   = s.epiEquipado && !epiReturned;
                bool uniformOn   = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido) || epiActive;

                if (epiActive)
                {
                    IndustrialAudioEngine.PlayUiClick();
                    if (player != null)
                        player.ShowToast("Você ainda está usando EPIs! Para encerrar o turno e vestir roupa civil, devolva primeiro seus EPIs na Máquina Dispenser NR-06 [E]!", 7.0f);
                    return;
                }

                if (!uniformOn)
                {
                    // Início do turno: guarda camiseta SENAI e veste o uniforme operacional da fábrica!
                    SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido, true);
                    runner.RecordAuditEvent("UNIFORME_VESTIDO", "Aprendiz guardou a camiseta SENAI no armário e vestiu o uniforme operacional da empresa (PRAXIS · SENAI).");
                    if (player != null) player.SyncEpiVisualsFromSession();
                    IndustrialAudioEngine.PlayChime(true);
                    if (player != null)
                        player.ShowToast("Uniforme operacional PRAXIS · SENAI vestido no Vestiário! Agora siga pela porta automática até a Estação de EPIs (1C) e retire seu Kit Básico [E]!", 8.0f);
                }
                else if (epiReturned)
                {
                    // Fim do turno (EPIs já devolvidos): guarda uniforme e volta à camiseta SENAI para sair da fábrica!
                    SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido, false);
                    runner.RecordAuditEvent("FIM_TURNO_ROUPA_CIVIL", "Aprendiz guardou o uniforme operacional no armário e vestiu sua camiseta SENAI para saída do turno.");
                    runner.SyncStateDirectlyToErp(FindFirstObjectByType<PraxisMinimapAndExporter>());
                    if (player != null) player.SyncEpiVisualsFromSession();
                    IndustrialAudioEngine.PlayChime(true);
                    if (player != null)
                        player.ShowToast("Uniforme guardado e roupa civil vestida! Siga a SETA VERDE até a Saída da Fábrica ou clique em 'Salvar e Sair' na barra abaixo!", 8.5f);
                }
                else
                {
                    IndustrialAudioEngine.PlayUiClick();
                    if (player != null)
                        player.ShowToast("Uniforme já vestido! Siga até a Máquina Dispenser NR-06 [E] na saída para retirar seus EPIs (Botina, Óculos e Protetor Auricular).", 6.5f);
                }
                return;
            }

            if (kind == InteractableKind.FactoryExitDoor)
            {
                var stModal = ProductionStationsModal.Instance;
                if (stModal != null)
                {
                    stModal.Open(ProductionStationsModal.PanelMode.ShiftCloseSummary, this, player, runner);
                    return;
                }
                bool epiReturned = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                bool epiActive   = s.epiEquipado && !epiReturned;
                bool uniformOn   = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido) || epiActive;

                if (epiActive)
                {
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    if (player != null)
                        player.ShowToast("FIM DE TURNO (PASSO 1/2): Antes de sair da fábrica, passe na Máquina Dispenser NR-06 [E] e clique em 'DEVOLVER EPIs (FIM DE TURNO)'!", 8.0f);
                    return;
                }
                if (uniformOn)
                {
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    if (player != null)
                        player.ShowToast("FIM DE TURNO (PASSO 2/2): EPIs já devolvidos! Agora passe nos Armários do Vestiário [E] para guardar o uniforme e vestir sua roupa civil!", 8.0f);
                    return;
                }
                if (!s.epiEquipado)
                {
                    IndustrialAudioEngine.PlayUiClick();
                    if (player != null)
                        player.ShowToast("Você acabou de chegar! Fale com a Eng. Fernanda [E], entre no Vestiário pela porta automática para vestir o uniforme e retire seus EPIs NR-06!", 7.5f);
                    return;
                }

                runner.RecordAuditEvent("TURNO_ENCERRADO_SAIDA", "Aprendiz concluiu rotina completa de saída: EPIs devolvidos, uniforme guardado no armário e saída registrada.");
                IndustrialAudioEngine.PlayChime(true);
                if (player != null)
                    player.ShowToast("SAÍDA DO TURNO REGISTRADA COM CONFORMIDADE NR-06! EPIs devolvidos e uniforme guardado. (A área externa será conectada na próxima etapa — exporte seu .simlab v3 no painel!)", 9.5f);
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
