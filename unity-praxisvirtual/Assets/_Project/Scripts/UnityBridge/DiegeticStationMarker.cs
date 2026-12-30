using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Marcador espacial diegético 3D no piso:
    /// - Exibe o anel luminoso APENAS nos encontros em que esta estação/ponto faz parte da aula ativa!
    /// - Na Jornada Guiada do Encontro 03 (B1_ANTES), acende APENAS o anel da etapa atual em sequência
    ///   e exibe o número grande (1..8) flutuando acima do anel para orientação imediata!
    /// </summary>
    public sealed class DiegeticStationMarker : MonoBehaviour
    {
        public Color activeColor = new Color(0.13f, 0.83f, 0.93f, 0.85f);
        public Color doneColor = new Color(0.06f, 0.72f, 0.50f, 0.75f);
        public float ringRadius = 1.05f;
        public Vector3 localOffset = Vector3.zero;
        public bool isCompleted;

        [Header("Sequência Numerada Opcional (ex.: Etapas 1..8 do E03)")]
        public int sequenceNumber;
        public string sequenceShortTag;

        private LineRenderer _lr;
        private Transform _playerTf;
        private SimulationRunner _runner;
        private MvpInteractable _interactable;
        private Material _mat;
        private GameObject _badgeGo;
        private Image _badgeBg;

        private void Awake()
        {
            var ringGo = new GameObject("Anel_Diegetico_3D");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(localOffset.x, Mathf.Max(0.025f, localOffset.y), localOffset.z);

            _lr = ringGo.AddComponent<LineRenderer>();
            _lr.useWorldSpace = false;
            _lr.loop = true;
            _lr.positionCount = 32;
            _lr.startWidth = 0.065f;
            _lr.endWidth = 0.065f;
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
            if (sequenceNumber > 0) BuildSequenceNumberBadge();
        }

        private Text _badgeNumTxt;
        private Text _badgeSubTxt;
        private string _lastBadgeMode;

        private void BuildSequenceNumberBadge()
        {
            _badgeGo = new GameObject($"Badge_Seq_{sequenceNumber}");
            _badgeGo.transform.SetParent(transform, false);
            _badgeGo.transform.localPosition = new Vector3(localOffset.x, 1.85f, localOffset.z);

            var canvas = _badgeGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = _badgeGo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(260f, 114f);
            rt.localScale = Vector3.one * 0.0052f;

            var bgGo = new GameObject("Bg", typeof(RectTransform), typeof(Image));
            bgGo.transform.SetParent(_badgeGo.transform, false);
            PraxisUiKit.StretchFull(bgGo);
            _badgeBg = bgGo.GetComponent<Image>();
            _badgeBg.sprite = PraxisUiKit.CardSprite;
            _badgeBg.type = Image.Type.Sliced;
            _badgeBg.color = new Color(0.96f, 0.44f, 0.08f, 0.94f);
            _badgeBg.raycastTarget = false;

            _badgeNumTxt = PraxisUiKit.MakeText("Num", bgGo.transform, $"ETAPA {sequenceNumber}", 40, FontStyle.Bold, Color.white, TextAnchor.UpperCenter);
            PraxisUiKit.SetRect(_badgeNumTxt.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(-12, 52));

            string sub = string.IsNullOrEmpty(sequenceShortTag) ? "PRESSIONE [E]" : sequenceShortTag;
            _badgeSubTxt = PraxisUiKit.MakeText("Sub", bgGo.transform, sub, 21, FontStyle.Bold, new Color(1f, 0.95f, 0.80f), TextAnchor.LowerCenter);
            PraxisUiKit.SetRect(_badgeSubTxt.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(-12, 36));
        }

        private void Update()
        {
            if (_lr == null || _mat == null) return;

            if (!IsRelevantForCurrentEncounter())
            {
                _lr.enabled = false;
                if (_badgeGo != null && _badgeGo.activeSelf) _badgeGo.SetActive(false);
                return;
            }

            float maxVisDist = sequenceNumber > 0 ? 75f : 18f;
            float dist = _playerTf != null ? Vector3.Distance(_playerTf.position, transform.position) : 8f;
            bool visible = dist <= maxVisDist;
            _lr.enabled = visible;

            if (_badgeGo != null)
            {
                bool showBadge = visible && !isCompleted;
                if (_badgeGo.activeSelf != showBadge) _badgeGo.SetActive(showBadge);
                if (showBadge)
                {
                    float bob = Mathf.Sin(Time.time * 3.0f) * 0.09f;
                    _badgeGo.transform.localPosition = new Vector3(localOffset.x, 1.88f + bob, localOffset.z);
                    Camera cam = Camera.main;
                    if (cam != null)
                    {
                        Vector3 lookDir = _badgeGo.transform.position - cam.transform.position;
                        lookDir.y = 0f;
                        if (lookDir.sqrMagnitude > 0.001f)
                            _badgeGo.transform.rotation = Quaternion.LookRotation(lookDir);
                    }
                }
            }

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

            // Pontos de Onboarding / Vestiário / EPI NR-06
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

            // Centro de Treinamento SENAI: apenas ENC 01
            if (kind == InteractableKind.TrainingProfessor || kind == InteractableKind.TrainingScreen || kind == InteractableKind.TrainingDeskTablet)
                return cen == "B1_DIAG";

            // 8 Pontos de Auditoria Modelo 5S: apenas ENC 02 (B1_5S) e ENC 17 (B5_AUDIT) — ENC 04 agora tem sua própria Missão Pareto (4 melhorias)!
            if (kind == InteractableKind.Obstacle5S)
                return cen == "B1_5S" || cen == "B5_AUDIT";

            // Jornada Guiada de 8 Etapas (ENC 03 · B1_ANTES) OU 4 Melhorias Pareto 80/20 (ENC 04 · B1_DEPOIS):
            // Acende APENAS o anel da etapa/melhoria atual em sequência (1 por vez!) assim que o aprendiz equipa o EPI!
            if (kind == InteractableKind.DiagnosticStopE03)
            {
                if (!s.epiEquipado) return false;
                if (cen == "B1_ANTES")
                {
                    if (_lastBadgeMode != "E03")
                    {
                        _lastBadgeMode = "E03";
                        if (_badgeBg != null) _badgeBg.color = new Color(0.96f, 0.44f, 0.08f, 0.94f);
                        if (_badgeNumTxt != null) _badgeNumTxt.text = $"ETAPA {sequenceNumber}";
                        if (_badgeSubTxt != null) _badgeSubTxt.text = string.IsNullOrEmpty(sequenceShortTag) ? "PRESSIONE [E]" : sequenceShortTag;
                        activeColor = new Color(0.98f, 0.45f, 0.09f, 0.96f);
                    }
                    int currentStepIdx = DiagnosticStopModal.GetCurrentStepNumber(s); // 1..8
                    return sequenceNumber == currentStepIdx;
                }
                if (cen == "B1_DEPOIS")
                {
                    int e04Seq = DiagnosticStopModal.GetE04StepNumberForItemId(id);
                    if (e04Seq <= 0) return false;
                    if (_lastBadgeMode != "E04")
                    {
                        _lastBadgeMode = "E04";
                        if (_badgeBg != null) _badgeBg.color = new Color(0.05f, 0.62f, 0.42f, 0.95f);
                        if (_badgeNumTxt != null) _badgeNumTxt.text = $"MELHORIA {e04Seq}";
                        if (_badgeSubTxt != null) _badgeSubTxt.text = DiagnosticStopModal.GetE04ShortBadgeTag(e04Seq);
                        activeColor = new Color(0.08f, 0.84f, 0.56f, 0.96f);
                    }
                    int curE04 = DiagnosticStopModal.GetCurrentE04StepNumber(s); // 1..4
                    return e04Seq == curE04;
                }
                return false;
            }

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
