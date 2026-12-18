using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Painel Lateral Operacional Unificado (não bloqueia a visão 3D da fábrica!) para a Etapa B:
    /// 1) Phase2PokaYokeKanban: Portal Óptico Poka-Yoke (ATIVAR/DESATIVAR + Teste NOK ao vivo) e Supermercado Kanban (reposição Milk-Run dos 4 kits PV-400)
    /// 2) Phase3RoboticCell: Célula Robótica NR-12 + Teste Funcional 24V (Cortina de Luz Leste, Teste unitário 24V e Saída de Paletes p/ Empilhadeira)
    /// 3) ShiftCloseSummary: Encerramento de Turno NR-06 (Checklist Devolver EPIs -> Guardar Uniforme -> Registrar Saída + Exportar .simlab v3!)
    /// </summary>
    public sealed class ProductionStationsModal : MonoBehaviour
    {
        public enum PanelMode
        {
            Phase2PokaYokeKanban,
            Phase3RoboticCell,
            ShiftCloseSummary
        }

        public static ProductionStationsModal Instance { get; private set; }
        public static bool IsAnyOpen => Instance != null && Instance._isOpen;

        private static readonly string[] KanbanNames =
        {
            "LOTE-02 · Suporte Aço SAE 1020",
            "LOTE-03 · Parafusos M6×20",
            "LOTE-04 · Anéis Vedação NBR",
            "LOTE-05 · Conector Elétrico 24V"
        };
        private readonly int[] _kanbanQty = { 4, 5, 1, 4 };
        private const int KanbanMax = 6;

        private Canvas _canvas;
        private GameObject _rootPanel;
        private Text _txtHeaderTitle;
        private Text _txtStatusBanner;
        private Text _txtFeedback;

        // 3 Corpos dedicados
        private GameObject _bodyPhase2;
        private GameObject _bodyPhase3;
        private GameObject _bodyShift;

        // Fase 2 refs
        private Text _txtP2Telemetry;
        private Image _btnPokaImg;
        private Text _btnPokaTxt;
        private readonly Text[] _kanbanRowTxts = new Text[4];
        private readonly Image[] _kanbanBarImgs = new Image[4];

        // Fase 3 refs
        private Text _txtP3Telemetry;
        private Image _btnCurtainImg;
        private Text _btnCurtainTxt;

        // Encerramento de Turno refs
        private Text _txtShiftChecklist;
        private Text _txtShiftMetrics;
        private Image _btnConfirmShiftImg;
        private Text _btnConfirmShiftTxt;
        private bool _shiftConfirmed;

        private bool _isOpen;
        private PanelMode _mode;
        private MvpInteractable _sourceInteractable;
        private MvpPlayerController _player;
        private SimulationRunner _runner;
        private RoboticArmMotion _robotArm;
        private int _openedFrame;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            BuildUi();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Open(PanelMode mode, MvpInteractable src, MvpPlayerController player, SimulationRunner runner, RoboticArmMotion arm = null)
        {
            _mode = mode;
            _sourceInteractable = src;
            _player = player;
            _runner = runner;
            _robotArm = arm != null ? arm : (src != null ? src.roboticArm : FindFirstObjectByType<RoboticArmMotion>());
            _openedFrame = Time.frameCount;
            _isOpen = true;

            if (_rootPanel != null) _rootPanel.SetActive(true);
            if (_bodyPhase2 != null) _bodyPhase2.SetActive(mode == PanelMode.Phase2PokaYokeKanban);
            if (_bodyPhase3 != null) _bodyPhase3.SetActive(mode == PanelMode.Phase3RoboticCell);
            if (_bodyShift  != null) _bodyShift.SetActive(mode == PanelMode.ShiftCloseSummary);

            if (_txtHeaderTitle != null)
            {
                _txtHeaderTitle.text = mode switch
                {
                    PanelMode.Phase2PokaYokeKanban => "FASE 2 · POKA-YOKE & SUPERMERCADO KANBAN",
                    PanelMode.Phase3RoboticCell    => "FASE 3 · CÉLULA ROBÓTICA NR-12 & TESTE 24V",
                    _                              => "ENCERRAMENTO DE TURNO · NR-06 & DESEMPENHO"
                };
            }

            SetFeedback(mode switch
            {
                PanelMode.Phase2PokaYokeKanban => "Ative o Poka-Yoke óptico, teste rejeição NOK e solicite reposição Milk-Run dos kits PV-400.",
                PanelMode.Phase3RoboticCell    => "Monitore o Teste Funcional 24V, teste a Cortina de Luz NR-12 ou envie paletes à Baia da Empilhadeira.",
                _                              => "Siga a sequência NR-06: devolva os EPIs, guarde o uniforme no Vestiário e registre sua saída!"
            }, new Color(0.84f, 0.92f, 1f));

            RefreshUi();
            IndustrialAudioEngine.PlayUiClick();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            _isOpen = false;
            if (_rootPanel != null) _rootPanel.SetActive(false);
        }

        public void ResetState()
        {
            Close();
            _shiftConfirmed = false;
            _kanbanQty[0] = 4; _kanbanQty[1] = 5; _kanbanQty[2] = 1; _kanbanQty[3] = 4;
        }

        private void Update()
        {
            if (!_isOpen || Time.frameCount <= _openedFrame) return;
            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) esc = Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            esc = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (esc) { Close(); return; }
            RefreshUi();
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_ProductionStations_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 82;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Painel lateral direito (516 px) mantendo a vista 3D aberta ao lado!
            _rootPanel = PraxisUiKit.MakeRoundedPanel("IHM_Estacoes_Lateral", cGo.transform, new Color(0.05f, 0.09f, 0.15f, 0.94f), useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(_rootPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(516f, 890f));
            PraxisUiKit.AddBorderOutline(_rootPanel.transform, new Color(0.14f, 0.76f, 0.94f, 0.72f));

            // Header
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", _rootPanel.transform, new Color(0.08f, 0.24f, 0.44f, 1f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 56));
            _txtHeaderTitle = PraxisUiKit.MakeText("Title", hdr.transform, "ESTAÇÃO OPERACIONAL", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtHeaderTitle.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(-58, 0));
            var bX = PraxisUiKit.MakeButton("BtnCloseX", hdr.transform, "X", new Color(0.64f, 0.16f, 0.18f), Color.white, 16, Close);
            PraxisUiKit.SetRect(bX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(36, 36));

            _txtStatusBanner = PraxisUiKit.MakeText("StatusBanner", _rootPanel.transform, "● ONLINE", 14, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtStatusBanner.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -76), new Vector2(-36, 26));

            BuildPhase2Body();
            BuildPhase3Body();
            BuildShiftBody();

            // Rodapé Feedback + Fechar
            var fbBox = PraxisUiKit.MakeRoundedPanel("FeedbackBox", _rootPanel.transform, new Color(0.08f, 0.14f, 0.22f, 0.95f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(fbBox, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 62), new Vector2(-28, 66));
            _txtFeedback = PraxisUiKit.MakeText("TxtFb", fbBox.transform, "", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtFeedback.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-18, -8));

            var bClose = PraxisUiKit.MakeButton("BtnFechar", _rootPanel.transform, "Fechar Painel [ESC]", PraxisUiKit.ColCardAlt, Color.white, 14, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-28, 40));

            _rootPanel.SetActive(false);
        }

        private void BuildPhase2Body()
        {
            _bodyPhase2 = new GameObject("Body_Phase2", typeof(RectTransform));
            _bodyPhase2.transform.SetParent(_rootPanel.transform, false);
            PraxisUiKit.SetRect(_bodyPhase2, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(-32, -244));

            var metCard = PraxisUiKit.MakeRoundedPanel("P2_Met", _bodyPhase2.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(metCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 92));
            _txtP2Telemetry = PraxisUiKit.MakeText("TxtP2Met", metCard.transform, "", 14, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtP2Telemetry.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -10));

            var lPoka = PraxisUiKit.MakeText("LPoka", _bodyPhase2.transform, "PORTAL ÓPTICO POKA-YOKE (LINHA B)", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lPoka.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -104), new Vector2(0, 22));

            var bPoka = PraxisUiKit.MakeButton("BtnTogglePoka", _bodyPhase2.transform, "ATIVAR SENSOR POKA-YOKE", PraxisUiKit.ColEmerald, Color.white, 14, OnTogglePokaYoke);
            PraxisUiKit.SetRect(bPoka, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -130), new Vector2(0, 44));
            _btnPokaImg = bPoka.GetComponent<Image>();
            _btnPokaTxt = bPoka.GetComponentInChildren<Text>();

            var bNok = PraxisUiKit.MakeButton("BtnTestNok", _bodyPhase2.transform, "Simular Peça Defeituosa (Testar Rejeição NOK em 3D)", new Color(0.76f, 0.44f, 0.06f), Color.white, 13, OnSimulateNokTest);
            PraxisUiKit.SetRect(bNok, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -182), new Vector2(0, 40));

            var lKan = PraxisUiKit.MakeText("LKan", _bodyPhase2.transform, "SUPERMERCADO KANBAN · KITS BOM PV-400 (MILK-RUN)", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lKan.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -236), new Vector2(0, 22));

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                float y = -264f - i * 68f;
                var row = PraxisUiKit.MakeRoundedPanel($"KanRow_{i}", _bodyPhase2.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(row, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, y), new Vector2(0, 60));

                var txt = PraxisUiKit.MakeText($"KTxt_{i}", row.transform, KanbanNames[i], 13, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(txt.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(10, -6), new Vector2(-130, 24));
                _kanbanRowTxts[i] = txt;

                var barBg = PraxisUiKit.MakeRoundedPanel($"KBarBg_{i}", row.transform, new Color(0.12f, 0.16f, 0.22f), useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(barBg, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(10, 10), new Vector2(315, 16));
                var barFill = PraxisUiKit.MakeRoundedPanel($"KBarFill_{i}", barBg.transform, PraxisUiKit.ColEmerald, useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(barFill, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(200, 0));
                _kanbanBarImgs[i] = barFill.GetComponent<Image>();

                var bRep = PraxisUiKit.MakeButton($"BtnRep_{i}", row.transform, "Repor", new Color(0.10f, 0.48f, 0.78f), Color.white, 13, () => OnReplenishKanban(idx));
                PraxisUiKit.SetRect(bRep, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(96, 36));
            }

            var bAll = PraxisUiKit.MakeButton("BtnRepAll", _bodyPhase2.transform, "Acionar AGV Milk-Run · Repor Todas as Faixas (6/6)", new Color(0.08f, 0.52f, 0.34f), Color.white, 14, OnReplenishAllKanban);
            PraxisUiKit.SetRect(bAll, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -542), new Vector2(0, 42));

            var bMsep = PraxisUiKit.MakeButton("BtnOpenMsepP2", _bodyPhase2.transform, "Abrir Atividade Pedagógica MSEP da Estação →", new Color(0.16f, 0.28f, 0.46f), Color.white, 13, OnOpenPedagogicalStation);
            PraxisUiKit.SetRect(bMsep, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -594), new Vector2(0, 40));
        }

        private void BuildPhase3Body()
        {
            _bodyPhase3 = new GameObject("Body_Phase3", typeof(RectTransform));
            _bodyPhase3.transform.SetParent(_rootPanel.transform, false);
            PraxisUiKit.SetRect(_bodyPhase3, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(-32, -244));

            var metCard = PraxisUiKit.MakeRoundedPanel("P3_Met", _bodyPhase3.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(metCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 152));
            _txtP3Telemetry = PraxisUiKit.MakeText("TxtP3Met", metCard.transform, "", 14, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtP3Telemetry.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -12));

            var lNr = PraxisUiKit.MakeText("LNr12", _bodyPhase3.transform, "SEGURANÇA NR-12 · CORTINA DE LUZ LESTE", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lNr.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -168), new Vector2(0, 22));

            var bCurtain = PraxisUiKit.MakeButton("BtnCurtain", _bodyPhase3.transform, "ACIONAR PARADA NR-12 (CORTINA DE LUZ)", new Color(0.78f, 0.18f, 0.18f), Color.white, 14, OnToggleLightCurtain);
            PraxisUiKit.SetRect(bCurtain, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(0, 50));
            _btnCurtainImg = bCurtain.GetComponent<Image>();
            _btnCurtainTxt = bCurtain.GetComponentInChildren<Text>();

            var lTest = PraxisUiKit.MakeText("LTest24", _bodyPhase3.transform, "TESTE FUNCIONAL 24V & PALETIZAÇÃO AUTOMÁTICA", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lTest.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -264), new Vector2(0, 22));

            var bTest = PraxisUiKit.MakeButton("BtnRunTest24V", _bodyPhase3.transform, "Executar Teste 24V (Torque/IP65) → +1 Caixa no Palete", new Color(0.10f, 0.48f, 0.78f), Color.white, 14, OnRunFunctionalTest);
            PraxisUiKit.SetRect(bTest, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -292), new Vector2(0, 48));

            var bOut = PraxisUiKit.MakeButton("BtnIndexOut", _bodyPhase3.transform, "Avançar Palete p/ Baia da Empilhadeira (Saída Leste)", new Color(0.08f, 0.54f, 0.34f), Color.white, 14, OnForcePalletOut);
            PraxisUiKit.SetRect(bOut, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -350), new Vector2(0, 48));

            var tipCard = PraxisUiKit.MakeRoundedPanel("P3_Tip", _bodyPhase3.transform, new Color(0.08f, 0.15f, 0.24f, 0.92f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(tipCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -416), new Vector2(0, 132));
            var tTip = PraxisUiKit.MakeText("TxtTip", tipCard.transform,
                "FLUXO INTEGRADO COM O GALPÃO 2:\n" +
                "• Quando o palete atinge 6/6 caixas PV-400 (ou você aciona a saída acima), ele desliza pelos roletes através da Cortina de Luz Leste até a Baia Externa.\n" +
                "• Dirija a Empilhadeira NR-11 do Galpão 2 até a baia e aperte [G] para recolher e armazenar na Rua D ou Docas!",
                13, FontStyle.Normal, new Color(0.84f, 0.90f, 0.96f), TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(tTip.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -12));
        }

        private void BuildShiftBody()
        {
            _bodyShift = new GameObject("Body_Shift", typeof(RectTransform));
            _bodyShift.transform.SetParent(_rootPanel.transform, false);
            PraxisUiKit.SetRect(_bodyShift, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -108), new Vector2(-32, -244));

            var chkCard = PraxisUiKit.MakeRoundedPanel("Shift_Chk", _bodyShift.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(chkCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 180));
            _txtShiftChecklist = PraxisUiKit.MakeText("TxtShiftChk", chkCard.transform, "", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtShiftChecklist.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -12));

            var metCard = PraxisUiKit.MakeRoundedPanel("Shift_Met", _bodyShift.transform, new Color(0.08f, 0.14f, 0.22f, 0.96f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(metCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -196), new Vector2(0, 198));
            _txtShiftMetrics = PraxisUiKit.MakeText("TxtShiftMet", metCard.transform, "", 14, FontStyle.Normal, new Color(0.88f, 0.94f, 1f), TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtShiftMetrics.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -12));

            var bConf = PraxisUiKit.MakeButton("BtnConfirmShift", _bodyShift.transform, "CONFIRMAR ENCERRAMENTO DO TURNO (NR-06)", PraxisUiKit.ColEmerald, Color.white, 15, OnConfirmShiftClose);
            PraxisUiKit.SetRect(bConf, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -412), new Vector2(0, 54));
            _btnConfirmShiftImg = bConf.GetComponent<Image>();
            _btnConfirmShiftTxt = bConf.GetComponentInChildren<Text>();

            var bExp = PraxisUiKit.MakeButton("BtnExportSimlabShift", _bodyShift.transform, "Exportar Relatório Oficial .simlab v3 (Entrega Docente)", new Color(0.10f, 0.46f, 0.78f), Color.white, 14, OnExportSimlabFromShift);
            PraxisUiKit.SetRect(bExp, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -478), new Vector2(0, 48));
        }

        private void RefreshUi()
        {
            var spine = ProductionSpineFlowController.Instance;

            if (_mode == PanelMode.Phase2PokaYokeKanban)
            {
                bool pokaOk = _runner != null && _runner.Engine != null && _runner.Engine.Modifiers.B2PokaYokeOk;
                bool pcmStop = MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_B");

                if (_txtStatusBanner != null)
                {
                    _txtStatusBanner.text = pcmStop ? "● LINHA B BLOQUEADA (MANUTENÇÃO PCM)"
                        : (pokaOk ? "● FASE 2 ATIVA · POKA-YOKE ÓPTICO ARMADO" : "● FASE 2 ATIVA · POKA-YOKE DESLIGADO (RISCO NOK)");
                    _txtStatusBanner.color = pcmStop ? new Color(1f, 0.36f, 0.36f) : (pokaOk ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber);
                }
                if (_txtP2Telemetry != null)
                {
                    int f1 = spine != null ? spine.Fifo1Count : 0;
                    int lb = spine != null ? spine.LineBCount : 0;
                    int f2 = spine != null ? spine.Fifo2Count : 0;
                    _txtP2Telemetry.text =
                        $"BUFFER FIFO 1 (Entrada) : {f1}/6 carcaças PA66\n" +
                        $"EM SUBMONTAGEM (Linha B): {lb} atuadores PV-400\n" +
                        $"BUFFER FIFO 2 (Saída)   : {f2}/6 subconjuntos\n" +
                        $"POKA-YOKE ÓPTICO        : {(pokaOk ? "ATIVO (Zero Defeito)" : "DESLIGADO")}";
                }
                if (_btnPokaImg != null && _btnPokaTxt != null)
                {
                    _btnPokaImg.color = pokaOk ? new Color(0.68f, 0.24f, 0.16f) : PraxisUiKit.ColEmerald;
                    _btnPokaTxt.text  = pokaOk ? "DESATIVAR SENSOR POKA-YOKE (TESTE)" : "ATIVAR SENSOR POKA-YOKE ÓPTICO";
                }
                for (int i = 0; i < 4; i++)
                {
                    int q = _kanbanQty[i];
                    string st = q <= 1 ? "CRÍTICO · REPOR!" : (q <= 3 ? "PONTO PEDIDO" : "KANBAN OK");
                    if (_kanbanRowTxts[i] != null)
                        _kanbanRowTxts[i].text = $"{KanbanNames[i]}   [{q}/{KanbanMax} · {st}]";
                    if (_kanbanBarImgs[i] != null)
                    {
                        var rt = _kanbanBarImgs[i].rectTransform;
                        rt.sizeDelta = new Vector2(315f * (q / (float)KanbanMax), 0f);
                        _kanbanBarImgs[i].color = q <= 1 ? new Color(0.92f, 0.24f, 0.24f)
                            : (q <= 3 ? PraxisUiKit.ColAmber : PraxisUiKit.ColEmerald);
                    }
                }
            }
            else if (_mode == PanelMode.Phase3RoboticCell)
            {
                bool stopped = _robotArm != null && _robotArm.nr12SafetyStopped;
                bool pcmStop = MaintenancePcmModal.IsLineStoppedForMaintenance("Linha_C");
                if (_txtStatusBanner != null)
                {
                    _txtStatusBanner.text = pcmStop ? "● LINHA C PARADA (PCM/LOTO)"
                        : (stopped ? "● PARADA NR-12 ACIONADA · CORTINA INTERROMPIDA" : "● CÉLULA ROBÓTICA 6-EIXOS OPERANDO EM CICLO");
                    _txtStatusBanner.color = (pcmStop || stopped) ? new Color(1f, 0.36f, 0.36f) : PraxisUiKit.ColEmerald;
                }
                if (_txtP3Telemetry != null)
                {
                    int tested = spine != null ? spine.TestedActuatorsCount : 0;
                    int boxes  = spine != null ? spine.FormingBoxesCount : 0;
                    int pals   = spine != null ? spine.DispatchedPalletsCount : 0;
                    bool moving = spine != null && spine.IsIndexingPalletOut;
                    _txtP3Telemetry.text =
                        $"TESTE FUNCIONAL 24V (Torque/IP65) : {tested} aprovados (99,2% OK)\n" +
                        $"PALETE ATUAL NO ROBÔ              : {boxes} / 6 caixas PV-400\n" +
                        $"PALETES ENTREGUES NA BAIA (LESTE) : {pals} paletes prontos\n" +
                        $"ESTEIRA DE SAÍDA MOTORIZADA       : {(moving ? "EM TRÂNSITO PELA CORTINA..." : "AGUARDANDO LOTE 6/6")}\n" +
                        $"CORTINA DE LUZ NR-12 (LESTE)      : {(stopped ? "INTERROMPIDA (TRAVADA)" : "ARMADA · SEGURA")}";
                }
                if (_btnCurtainImg != null && _btnCurtainTxt != null)
                {
                    _btnCurtainImg.color = stopped ? PraxisUiKit.ColEmerald : new Color(0.78f, 0.18f, 0.18f);
                    _btnCurtainTxt.text  = stopped ? "REARMAR CORTINA NR-12 & RETOMAR ROBÔ" : "TESTAR CORTINA DE LUZ (PARADA NR-12)";
                }
            }
            else if (_mode == PanelMode.ShiftCloseSummary)
            {
                var s = _runner != null ? _runner.Session : null;
                bool hadEpi      = s != null && s.epiEquipado;
                bool epiReturned = s != null && SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                bool epiActive   = hadEpi && !epiReturned;
                bool uniformOn   = s != null && (SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido) || epiActive);

                bool step1Ok = hadEpi && epiReturned;
                bool step2Ok = step1Ok && !uniformOn;
                bool readyToConfirm = step1Ok && step2Ok;

                if (_txtStatusBanner != null)
                {
                    _txtStatusBanner.text = _shiftConfirmed ? "● TURNO ENCERRADO COM CONFORMIDADE NR-06!"
                        : (readyToConfirm ? "● PRONTO PARA REGISTRAR SAÍDA DO TURNO!" : "● CONCLUA OS PASSOS NR-06 ANTES DE SAIR");
                    _txtStatusBanner.color = (_shiftConfirmed || readyToConfirm) ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
                }
                if (_txtShiftChecklist != null)
                {
                    _txtShiftChecklist.text =
                        "CHECKLIST DE ENCERRAMENTO DE TURNO (NR-06):\n\n" +
                        $"{(step1Ok ? "[✔]" : "[  ]")} 1. Devolver EPIs no Dispenser Automático NR-06\n" +
                        $"{(step2Ok ? "[✔]" : "[  ]")} 2. Guardar uniforme nos Armários do Vestiário (roupa civil)\n" +
                        $"{(_shiftConfirmed ? "[✔]" : "[  ]")} 3. Confirmar saída do turno e exportar relatório .simlab v3";
                }
                if (_txtShiftMetrics != null)
                {
                    string aluno = s != null && !string.IsNullOrEmpty(s.equipe) ? s.equipe : "Aprendiz SENAI";
                    string cen   = s != null ? s.cenarioAtivo : "B1_DIAG";
                    double oee   = (_runner != null && _runner.LatestSnapshot != null) ? _runner.LatestSnapshot.Oee.GlobalPct : 85.3;
                    int injProd  = InjectionMoldingController.Instance != null ? InjectionMoldingController.Instance.producedCount : 0;
                    int pals     = spine != null ? spine.DispatchedPalletsCount : 1;
                    int evts     = s != null && s.historicoAuditoria != null ? s.historicoAuditoria.Count : 0;
                    _txtShiftMetrics.text =
                        $"RESUMO DO TURNO · ATUADOR PV-400\n" +
                        $"• Aprendiz / Encontro : {aluno}  ({cen})\n" +
                        $"• OEE da Planta       : {oee:0.0}%\n" +
                        $"• Injetora PA66 (F1)  : {injProd} peças no lote atual\n" +
                        $"• Paletes Expedidos   : {pals} paletes prontos (Fase 3)\n" +
                        $"• Evidências Auditadas: {evts} registros SHA-256";
                }
                if (_btnConfirmShiftImg != null && _btnConfirmShiftTxt != null)
                {
                    _btnConfirmShiftImg.color = _shiftConfirmed ? new Color(0.16f, 0.36f, 0.24f)
                        : (readyToConfirm ? PraxisUiKit.ColEmerald : new Color(0.42f, 0.32f, 0.12f));
                    _btnConfirmShiftTxt.text = _shiftConfirmed ? "✔ SAÍDA DO TURNO REGISTRADA!"
                        : (readyToConfirm ? "CONFIRMAR ENCERRAMENTO DO TURNO" : "PENDENTE: DEVOLVA EPI E TROQUE DE ROUPA");
                }
            }
        }

        // --- AÇÕES FASE 2 ---
        private void OnTogglePokaYoke()
        {
            if (_runner == null || _runner.Engine == null) return;
            bool next = !_runner.Engine.Modifiers.B2PokaYokeOk;
            _runner.Engine.Modifiers.B2PokaYokeOk = next;
            _runner.RecordAuditEvent(next ? "POKA_YOKE_ATIVADO" : "POKA_YOKE_DESATIVADO",
                next ? "Aprendiz ativou o Portal Óptico Poka-Yoke na Fase 2 (Linha B)." : "Aprendiz desativou temporariamente o Poka-Yoke para teste.");
            IndustrialAudioEngine.PlayChime(next);
            SetFeedback(next
                ? "✔ Portal Óptico Poka-Yoke ATIVADO! Peças fora de especificação serão desviadas na calha vermelha."
                : "Portal Óptico DESATIVADO. Teste uma peça NOK agora para ver o risco sem Poka-Yoke!", next ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber);
        }

        private void OnSimulateNokTest()
        {
            bool pokaOk = _runner != null && _runner.Engine != null && _runner.Engine.Modifiers.B2PokaYokeOk;
            var spine = ProductionSpineFlowController.Instance;
            if (spine != null) spine.SpawnSimulatedNokEjection(pokaOk);
            IndustrialAudioEngine.PlayChime(pokaOk);
            SetFeedback(pokaOk
                ? "✔ TESTE POKA-YOKE APROVADO! Peça NOK detectada e desviada para a calha vermelha de rejeito!"
                : "ALERTA: Sem Poka-Yoke ativo, a peça defeituosa avançou para a próxima etapa! Ative o sensor acima.",
                pokaOk ? PraxisUiKit.ColEmerald : new Color(1f, 0.44f, 0.44f));
        }

        private void OnReplenishKanban(int idx)
        {
            if (idx < 0 || idx >= _kanbanQty.Length) return;
            _kanbanQty[idx] = KanbanMax;
            if (_runner != null)
                _runner.RecordAuditEvent("KANBAN_REPOSICAO_MILKRUN", $"Solicitada reposição Milk-Run para {KanbanNames[idx]} (Supermercado Fase 2).");
            IndustrialAudioEngine.PlayChime(true);
            SetFeedback($"✔ Reposição Milk-Run confirmada: {KanbanNames[idx]} abastecido para {KanbanMax}/{KanbanMax} caixas KLT!", PraxisUiKit.ColEmerald);
        }

        private void OnReplenishAllKanban()
        {
            for (int i = 0; i < _kanbanQty.Length; i++) _kanbanQty[i] = KanbanMax;
            if (_runner != null)
                _runner.RecordAuditEvent("KANBAN_REPOSICAO_TOTAL", "Abastecimento completo do Supermercado Kanban (Linha B · PV-400) via Milk-Run.");
            IndustrialAudioEngine.PlayChime(true);
            SetFeedback("✔ AGV Milk-Run acionado! Todas as 4 faixas do Supermercado Kanban reabastecidas (6/6).", PraxisUiKit.ColEmerald);
        }

        private void OnOpenPedagogicalStation()
        {
            var src = _sourceInteractable;
            var pl = _player;
            var rn = _runner;
            Close();
            if (MissionStationModal.Instance != null && src != null)
                MissionStationModal.Instance.OpenStation(src, pl, rn);
        }

        // --- AÇÕES FASE 3 ---
        private void OnToggleLightCurtain()
        {
            if (_robotArm == null) _robotArm = FindFirstObjectByType<RoboticArmMotion>();
            if (_robotArm == null) return;
            _robotArm.nr12SafetyStopped = !_robotArm.nr12SafetyStopped;
            bool stopped = _robotArm.nr12SafetyStopped;
            if (_runner != null)
                _runner.RecordAuditEvent(stopped ? "NR12_CORTINA_PARADA" : "NR12_CORTINA_REARMADA",
                    stopped ? "Cortina de Luz NR-12 Leste acionada na Célula Robótica (Fase 3)." : "Célula Robótica 6-Eixos rearmada com segurança.");
            IndustrialAudioEngine.PlayChime(!stopped);
            SetFeedback(stopped
                ? "PARADA NR-12 ACIONADA! Robô 6-eixos e saída de paletes travados imediatamente."
                : "✔ Cortina de Luz NR-12 REARMADA! Robô 6-eixos e Teste 24V retomaram a operação.",
                stopped ? new Color(1f, 0.44f, 0.44f) : PraxisUiKit.ColEmerald);
        }

        private void OnRunFunctionalTest()
        {
            var spine = ProductionSpineFlowController.Instance;
            if (spine == null) return;
            bool ok = spine.TriggerSingleActuatorTestAndPalletize(out string msg);
            IndustrialAudioEngine.PlayChime(ok);
            SetFeedback(msg, ok ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber);
        }

        private void OnForcePalletOut()
        {
            var spine = ProductionSpineFlowController.Instance;
            if (spine == null) return;
            bool ok = spine.ForceIndexCurrentPalletOut(out string msg);
            IndustrialAudioEngine.PlayChime(ok);
            SetFeedback(msg, ok ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber);
        }

        // --- AÇÕES FIM DE TURNO ---
        private void OnConfirmShiftClose()
        {
            var s = _runner != null ? _runner.Session : null;
            if (s == null) return;
            bool hadEpi      = s.epiEquipado;
            bool epiReturned = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno);
            bool uniformOn   = SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido) || (hadEpi && !epiReturned);

            if (!hadEpi)
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                SetFeedback("Você ainda não iniciou o turno! Retire os EPIs NR-06 e realize as atividades antes de encerrar.", PraxisUiKit.ColAmber);
                return;
            }
            if (!epiReturned)
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                SetFeedback("PASSO 1 PENDENTE: Vá até a Máquina Dispenser NR-06 [E] e clique em 'DEVOLVER EPIs (FIM DE TURNO)'!", PraxisUiKit.ColAmber);
                return;
            }
            if (uniformOn)
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                SetFeedback("PASSO 2 PENDENTE: Vá aos Armários do Vestiário [E] para guardar o uniforme e vestir sua roupa civil!", PraxisUiKit.ColAmber);
                return;
            }

            _shiftConfirmed = true;
            _runner.RecordAuditEvent("TURNO_ENCERRADO_SAIDA", "Aprendiz concluiu rotina completa de encerramento de turno com conformidade NR-06.");
            IndustrialAudioEngine.PlayChime(true);
            SetFeedback("✔ TURNO ENCERRADO COM SUCESSO! Clique abaixo para exportar o arquivo .simlab v3 ao docente.", PraxisUiKit.ColEmerald);
        }

        private void OnExportSimlabFromShift()
        {
            if (_runner == null) return;
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string dir = Directory.Exists(desktop) ? desktop : Application.persistentDataPath;
            string tag = _runner.Session != null ? _runner.Session.cenarioAtivo : "TURNO";
            string path = _runner.ExportSimlabToFolder(tag, dir);
            IndustrialAudioEngine.PlayChime(true);
            SetFeedback($"✔ Relatório .simlab v3 salvo com assinatura SHA-256:\n{path}", PraxisUiKit.ColEmerald);
        }

        private void SetFeedback(string msg, Color col)
        {
            if (_txtFeedback != null)
            {
                _txtFeedback.text = msg;
                _txtFeedback.color = col;
            }
        }
    }
}
