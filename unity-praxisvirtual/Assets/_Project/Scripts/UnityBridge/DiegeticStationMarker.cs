using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Marcador espacial diegético 3D no piso (inspirado em Factory I/O e Visual Components):
    /// - Exibe o anel luminoso APENAS nos encontros em que esta estação/ponto faz parte da aula ativa!
    ///   (Mantém o chão de fábrica limpo, sem poluição visual de encontros futuros ou passados.)
    /// - Alterna automaticamente para verde esmeralda quando a estação é concluída!
    /// </summary>
    public sealed class DiegeticStationMarker : MonoBehaviour
    {
        public Color activeColor = new Color(0.13f, 0.83f, 0.93f, 0.85f);
        public Color doneColor = new Color(0.06f, 0.72f, 0.50f, 0.75f);
        public float ringRadius = 1.05f;
        public Vector3 localOffset = Vector3.zero;
        public bool isCompleted;

        private LineRenderer _lr;
        private Transform _playerTf;
        private SimulationRunner _runner;
        private MvpInteractable _interactable;
        private Material _mat;

        private void Awake()
        {
            var ringGo = new GameObject("Anel_Diegetico_3D");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(localOffset.x, Mathf.Max(0.025f, localOffset.y), localOffset.z);

            _lr = ringGo.AddComponent<LineRenderer>();
            _lr.useWorldSpace = false;
            _lr.loop = true;
            _lr.positionCount = 32;
            _lr.startWidth = 0.06f;
            _lr.endWidth = 0.06f;
            _lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _lr.receiveShadows = false;

            Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (sh == null) sh = Shader.Find("Sprites/Default");
            _mat = new Material(sh);
            _mat.color = activeColor;
            _lr.sharedMaterial = _mat;

            for (int i = 0; i < 32; i++)
            {
                float a = (i / 32f) * Mathf.PI * 2f;
                _lr.SetPosition(i, new Vector3(Mathf.Cos(a) * ringRadius, 0f, Mathf.Sin(a) * ringRadius));
            }
        }

        private void Start()
        {
            var p = FindFirstObjectByType<MvpPlayerController>();
            if (p != null) _playerTf = p.transform;
            _runner = FindFirstObjectByType<SimulationRunner>();
            _interactable = GetComponent<MvpInteractable>();
        }

        private void Update()
        {
            if (_lr == null || _mat == null) return;

            if (!IsRelevantForCurrentEncounter())
            {
                _lr.enabled = false;
                return;
            }

            float dist = _playerTf != null ? Vector3.Distance(_playerTf.position, transform.position) : 8f;
            bool visible = dist <= 18f;
            _lr.enabled = visible;
            if (!visible) return;

            float pulse = 0.88f + Mathf.Sin(Time.time * 3.2f) * 0.12f;
            Color c = isCompleted ? doneColor : activeColor;
            _mat.color = new Color(c.r * pulse, c.g * pulse, c.b * pulse, c.a);
        }

        private bool IsRelevantForCurrentEncounter()
        {
            if (_runner == null) _runner = FindFirstObjectByType<SimulationRunner>();
            if (_interactable == null) _interactable = GetComponent<MvpInteractable>();
            if (_runner == null || _runner.Session == null || _interactable == null) return true;

            var s = _runner.Session;
            string cen = string.IsNullOrEmpty(s.cenarioAtivo) ? "B1_DIAG" : s.cenarioAtivo;
            string id = _interactable.itemId ?? "";
            var kind = _interactable.kind;

            // Na Grande Final / Banca (Modo Cinema), oculta todos os anéis para apresentação limpa!
            if (cen == "B5_BANCA") return false;

            // Pontos de Onboarding / Vestiário / EPI NR-06: aparecem quando ainda faltam ou no ENC 01!
            if (kind == InteractableKind.LockerUniformChange)
                return !s.epiEquipado || cen == "B1_DIAG";

            if (kind == InteractableKind.VestiarioNr06)
            {
                if (!s.epiEquipado) return true;
                if (cen == "B1_DIAG" || cen == "B1_DEPOIS" || cen == "B2_CONF" || cen == "B2_POKAYOKE" ||
                    cen == "S5A_LOTO" || cen == "B4_KANBAN" || cen == "B4_SMED" || cen == "B4_RESIDUOS" ||
                    cen == "B5_CRISE" || cen == "B5_AUDIT")
                    return true;
                return false;
            }

            // Centro de Treinamento SENAI: apenas ENC 01 (Integração)
            if (kind == InteractableKind.TrainingProfessor || kind == InteractableKind.TrainingScreen || kind == InteractableKind.TrainingDeskTablet)
                return cen == "B1_DIAG";

            // 8 Pontos de Auditoria Modelo 5S: apenas ENC 02 (B1_5S), ENC 04 (B1_DEPOIS) e ENC 17 (Prova Prática)
            if (kind == InteractableKind.Obstacle5S)
                return cen == "B1_5S" || cen == "B1_DEPOIS" || cen == "B5_AUDIT";

            // 4 Chamados de Ronda de Paradas & Desperdícios: EXCLUSIVO ENC 03 (B1_ANTES)
            if (kind == InteractableKind.DiagnosticStopE03)
                return cen == "B1_ANTES";

            // Chefias (NPCs): destaca apenas os mentores ligados à aula do dia
            if (kind == InteractableKind.ChefiaNpc)
            {
                if (id == "NPC_Fernanda")
                {
                    if (!s.epiEquipado) return true;
                    return cen == "B1_DIAG" || cen == "B1_5S" || cen == "B1_DEPOIS" || cen == "S5A_LOTO" ||
                           cen == "B4_RESIDUOS" || cen == "B5_HACKATHON" || cen == "B5_SABATINA";
                }
                if (id == "NPC_Carlos")
                    return cen == "B1_ANTES" || cen == "B1_DEPOIS" || cen == "B2_CSI" || cen == "B5_HACKATHON" || cen == "B5_SABATINA";
                if (id == "NPC_Helena")
                    return cen == "B2_CONF" || cen == "B2_INSP" || cen == "B2_CSI" || cen == "B4_FECHAMENTO";
                if (id == "NPC_Roberto")
                    return cen == "B2_CSI" || cen == "B3_ERGO";
                if (id == "NPC_Manutencao")
                    return cen == "S5A_LOTO" || cen == "B5_CRISE";
                if (id == "NPC_Logistica" || id == "NPC_Conferente")
                    return cen == "B2_CONF" || cen == "B4_KANBAN" || cen == "B4_RESIDUOS" || cen == "B4_FECHAMENTO";
                return cen == "B4_FECHAMENTO" || cen == "B5_HACKATHON" || cen == "B5_SABATINA";
            }

            // Blocos 2, 3, 4 e 5: cada estação mostra seu anel apenas no(s) encontro(s) em que é utilizada!
            switch (kind)
            {
                case InteractableKind.B2Conferencia:
                    if (id.StartsWith("Supermercado_Kanban"))
                        return cen == "B4_KANBAN" || cen == "B4_FECHAMENTO" || cen == "B5_AUDIT";
                    return cen == "B2_CONF" || cen == "B2_INSP" || cen == "B2_CSI" || cen == "B5_AUDIT";

                case InteractableKind.B2PokaYoke:
                    return cen == "B2_POKAYOKE" || cen == "B5_AUDIT";

                case InteractableKind.B3Ergonomia:
                    return cen == "B3_ERGO" || cen == "B5_AUDIT";

                case InteractableKind.MaintenancePcmTerminal:
                case InteractableKind.MaintenanceLotoBoard:
                case InteractableKind.B5Loto:
                    return cen == "S5A_LOTO" || cen == "B5_CRISE" || cen == "B5_AUDIT";

                case InteractableKind.B4Kanban:
                case InteractableKind.ForkliftDrive:
                case InteractableKind.ReachliftChecklist:
                    return cen == "B4_KANBAN" || cen == "B4_FECHAMENTO" || cen == "B5_CRISE" || cen == "B5_AUDIT";

                case InteractableKind.B4Smed:
                case InteractableKind.InjectionMachineControl:
                case InteractableKind.InjectionHoistControl:
                    return cen == "B4_SMED" || cen == "B4_FECHAMENTO" || cen == "B5_AUDIT";

                case InteractableKind.B4Conama:
                    return cen == "B4_RESIDUOS" || cen == "B4_FECHAMENTO" || cen == "B5_AUDIT";

                case InteractableKind.InstrumentationCalibrate:
                case InteractableKind.InstrumentationProcessPid:
                case InteractableKind.B5Smart40Terminal:
                case InteractableKind.B5Auditoria:
                    return cen == "B5_SMART40" || cen == "B5_CRISE" || cen == "B5_AUDIT";

                case InteractableKind.MachineInspectRobot:
                case InteractableKind.MachineInspectCompressor:
                    return cen == "B5_SMART40" || cen == "B5_AUDIT" || cen == "B5_HACKATHON";

                default:
                    return cen == "B5_AUDIT" || cen == "B5_HACKATHON";
            }
        }

        public void SetCompleted(bool done)
        {
            isCompleted = done;
        }

        private void OnDestroy()
        {
            if (_mat != null) Destroy(_mat);
        }
    }
}
