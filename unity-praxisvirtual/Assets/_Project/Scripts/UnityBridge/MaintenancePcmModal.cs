using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    public enum MaintenanceType
    {
        Preventiva,
        Preditiva,
        Corretiva
    }

    public sealed class MachineWorkOrder
    {
        public string OrderCode;
        public string LineId;
        public string MachineName;
        public MaintenanceType Type;
        public bool IsActive;
        public bool Step1LotoDone;
        public bool Step2AdjustDone;
        public bool Step3TestDone;
        public string Step2Description;
    }

    /// <summary>
    /// Sistema interativo PCM / CMMS de Manutenção Industrial & LOTO em campo (Unity 6 uGUI):
    /// - Modo 1 (Terminal PCM no Setor S5 Manutenção): aluno escolhe Preventiva/Preditiva/Corretiva e PARA uma máquina real (Linha A, B ou C), emitindo OS + Bloqueio LOTO.
    /// - Modo 2 (Na Máquina Parada no Chão de Fábrica [E]): aluno executa o checklist técnico de LOTO + ajuste específico + teste funcional e RELIGA a máquina!
    /// </summary>
    public sealed class MaintenancePcmModal : MonoBehaviour
    {
        public static MaintenancePcmModal Instance { get; private set; }
        public static bool IsAnyOpen => Instance != null && Instance._isOpen;
        public static bool HasLotoKit { get; private set; }
        public static int StateVersion { get; private set; }
        public static int CompletedCount => CompletedHistory.Count;
        public static string LastCompletedSummary => CompletedHistory.Count > 0 ? CompletedHistory[CompletedHistory.Count - 1] : "";

        private static readonly Dictionary<string, MachineWorkOrder> ActiveOrders = new Dictionary<string, MachineWorkOrder>(StringComparer.OrdinalIgnoreCase);
        private static readonly List<string> CompletedHistory = new List<string>();
        private static int _orderCounter = 401;

        public static bool IsLineStoppedForMaintenance(string lineId)
        {
            if (string.IsNullOrEmpty(lineId)) return false;
            return ActiveOrders.TryGetValue(lineId, out var wo) && wo != null && wo.IsActive;
        }

        public static bool HasActiveWorkOrder(string lineId) => IsLineStoppedForMaintenance(lineId);

        public static MachineWorkOrder GetActiveWorkOrder(string lineId)
        {
            if (string.IsNullOrEmpty(lineId)) return null;
            return ActiveOrders.TryGetValue(lineId, out var wo) && wo != null && wo.IsActive ? wo : null;
        }

        public static void ToggleLotoKit(MvpPlayerController player)
        {
            HasLotoKit = !HasLotoKit;
            StateVersion++;
            IndustrialAudioEngine.PlayChime(HasLotoKit);
            if (player != null)
            {
                string msg = HasLotoKit
                    ? "[KIT LOTO NR-10/12 EQUIPADO] Você retirou Cadeado Vermelho + Etiqueta de Bloqueio! Agora vá até a máquina parada com OS ativa e pressione [E]."
                    : "[KIT LOTO DEVOLVIDO] Cadeado e Etiqueta guardados na Estação LOTO do Setor S5 Manutenção.";
                player.ShowToast(msg, 7.0f);
            }
        }

        public static void ResetAllOrders()
        {
            ActiveOrders.Clear();
            CompletedHistory.Clear();
            HasLotoKit = false;
            _orderCounter = 401;
            StateVersion++;
        }

        private struct MachineSpec
        {
            public string LineId;
            public string Title;
            public string SectorHint;
            public string PreventiveTask;
            public string PredictiveTask;
            public string CorrectiveTask;
        }

        private static readonly MachineSpec[] Machines =
        {
            new MachineSpec
            {
                LineId = "Linha_A",
                Title = "Fase 1 · Injetora PA66 (Linha A · SMED)",
                SectorHint = "Miolo Central Oeste — Entrada da Linha A",
                PreventiveTask = "Trocar bico injetor, limpar funil de resina PA66 e calibrar zona térmica (265 °C).",
                PredictiveTask = "Medir vibração/temperatura da bomba hidráulica e inspecionar pressão (115 bar).",
                CorrectiveTask = "Corrigir travamento da placa móvel do molde PV-400 e substituir sensor de fechamento."
            },
            new MachineSpec
            {
                LineId = "Linha_B",
                Title = "Fase 2 · Portal Óptico & Esteira (Linha B)",
                SectorHint = "Miolo Central — Célula de Submontagem Poka-Yoke",
                PreventiveTask = "Limpar lentes do Portal Óptico Poka-Yoke, tensionar correia e lubrificar roletes.",
                PredictiveTask = "Analisar corrente do motorredutor e aquecimento dos rolamentos da esteira.",
                CorrectiveTask = "Realinhar sensor fotoelétrico M18 de rejeito NOK e substituir rolete travado."
            },
            new MachineSpec
            {
                LineId = "Linha_C",
                Title = "Fase 3 · Célula Robótica NR-12 (Linha C)",
                SectorHint = "Miolo Central Leste — Saída para Embalagem / G2",
                PreventiveTask = "Lubrificar redutor dos eixos 2/3, revisar garra pneumática e testar cortina NR-12.",
                PredictiveTask = "Monitorar torque dos servomotores 6-eixos e folga mecânica do punho robótico.",
                CorrectiveTask = "Substituir válvula solenoide da garra e rearmar relé de segurança da cortina NR-12."
            }
        };

        private Canvas _canvas;
        private GameObject _rootVeil;
        private GameObject _terminalPanel;
        private GameObject _fieldPanel;
        private Text _txtHeaderTitle;
        private Text _txtHeaderSub;
        private Text _txtLotoBadge;
        private Text _txtHistory;

        // Botões de tipo de manutenção (Terminal PCM)
        private readonly Image[] _typeBtnImgs = new Image[3];
        private readonly Text[] _typeBtnTxts = new Text[3];
        private MaintenanceType _selectedType = MaintenanceType.Preventiva;

        // Cards das 3 máquinas no Terminal PCM
        private readonly Text[] _cardStatusTxts = new Text[3];
        private readonly Text[] _cardDescTxts = new Text[3];
        private readonly Image[] _cardActionImgs = new Image[3];
        private readonly Text[] _cardActionTxts = new Text[3];

        // Elementos do Modo Intervenção em Campo (na Máquina Parada!)
        private Text _txtFieldOrderTitle;
        private Text _txtFieldOrderMeta;
        private Text _txtFieldLotoWarn;
        private readonly Text[] _fieldChkMarks = new Text[3];
        private readonly Image[] _fieldChkBgs = new Image[3];
        private readonly Text[] _fieldChkLabels = new Text[3];
        private Image _btnFinishFieldImg;
        private Text _btnFinishFieldTxt;

        private bool _isOpen;
        private bool _isFieldMode;
        private string _activeFieldLineId;
        private MvpPlayerController _activePlayer;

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

        private void Update()
        {
            if (_isOpen && Input.GetKeyDown(KeyCode.Escape))
            {
                Close();
            }
        }

        public void OpenPcmTerminal(MvpPlayerController player)
        {
            _activePlayer = player;
            _isFieldMode = false;
            _activeFieldLineId = null;
            _isOpen = true;
            if (_rootVeil != null) _rootVeil.SetActive(true);
            if (_terminalPanel != null) _terminalPanel.SetActive(true);
            if (_fieldPanel != null) _fieldPanel.SetActive(false);
            RefreshTerminalUi();
            IndustrialAudioEngine.PlayUiClick();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void OpenFieldRepair(string lineId, MvpPlayerController player)
        {
            var wo = GetActiveWorkOrder(lineId);
            if (wo == null) return;
            _activePlayer = player;
            _isFieldMode = true;
            _activeFieldLineId = lineId;
            _isOpen = true;
            if (_rootVeil != null) _rootVeil.SetActive(true);
            if (_terminalPanel != null) _terminalPanel.SetActive(false);
            if (_fieldPanel != null) _fieldPanel.SetActive(true);
            RefreshFieldUi();
            IndustrialAudioEngine.PlayUiClick();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            _isOpen = false;
            if (_rootVeil != null) _rootVeil.SetActive(false);
            IndustrialAudioEngine.PlayUiClick();
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_MaintenancePCM_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 79;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            _rootVeil = new GameObject("PcmVeil", typeof(RectTransform), typeof(Image));
            _rootVeil.transform.SetParent(cGo.transform, false);
            PraxisUiKit.StretchFull(_rootVeil);
            _rootVeil.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.72f);

            var modal = PraxisUiKit.MakeRoundedPanel("PcmModal", _rootVeil.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(modal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 780f));
            PraxisUiKit.AddBorderOutline(modal.transform, new Color(0.95f, 0.54f, 0.14f, 0.75f));

            // Cabeçalho
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", modal.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 70));

            _txtHeaderTitle = PraxisUiKit.MakeText("Title", hdr.transform, "SETOR S5 · TERMINAL PCM / CMMS DE MANUTENÇÃO & LOTO", 21, FontStyle.Bold, new Color(0.98f, 0.66f, 0.20f), TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtHeaderTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(-220, 30));

            _txtHeaderSub = PraxisUiKit.MakeText("Sub", hdr.transform, "Emita uma Ordem de Serviço (OS) para parar uma máquina na fábrica e depois vá até ela [E] para fazer o ajuste!", 14, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtHeaderSub.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(18, 10), new Vector2(-120, 22));

            _txtLotoBadge = PraxisUiKit.MakeText("LotoBadge", hdr.transform, "KIT LOTO: NÃO RETIRADO", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleRight);
            PraxisUiKit.SetRect(_txtLotoBadge.gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -12), new Vector2(240, 26));

            var bX = PraxisUiKit.MakeButton("BtnCloseX", hdr.transform, "X", new Color(0.36f, 0.14f, 0.18f, 1f), Color.white, 16, Close);
            PraxisUiKit.SetRect(bX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(38, 38));

            // =========================================================================
            // PAINEL 1: TERMINAL PCM (ESCOLHER TIPO + PARAR MÁQUINA / EMITIR OS)
            // =========================================================================
            _terminalPanel = new GameObject("TerminalPanel", typeof(RectTransform));
            _terminalPanel.transform.SetParent(modal.transform, false);
            PraxisUiKit.SetRect(_terminalPanel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(-36, -110));

            var lblType = PraxisUiKit.MakeText("LblType", _terminalPanel.transform, "1. SELECIONE O TIPO DE MANUTENÇÃO PARA A NOVA ORDEM DE SERVIÇO (OS):", 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lblType.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(4, -6), new Vector2(0, 26));

            string[] typeNames = { "PREVENTIVA (Programada)", "PREDITIVA (Monitoramento)", "CORRETIVA (Falha / Reparo)" };
            for (int t = 0; t < 3; t++)
            {
                int ti = t;
                var tb = PraxisUiKit.MakeButton($"BtnType_{t}", _terminalPanel.transform, typeNames[t], PraxisUiKit.ColCardAlt, Color.white, 14, () =>
                {
                    _selectedType = (MaintenanceType)ti;
                    IndustrialAudioEngine.PlayUiClick();
                    RefreshTerminalUi();
                });
                PraxisUiKit.SetRect(tb, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(t * 336f, -38f), new Vector2(322f, 40f));
                _typeBtnImgs[t] = tb.GetComponent<Image>();
                _typeBtnTxts[t] = tb.GetComponentInChildren<Text>();
            }

            var lblMach = PraxisUiKit.MakeText("LblMach", _terminalPanel.transform, "2. ESCOLHA A MÁQUINA NO CHÃO DE FÁBRICA PARA PARAR (LOTO) E INTERVIR:", 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lblMach.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(4, -92), new Vector2(0, 26));

            for (int i = 0; i < Machines.Length; i++)
            {
                int mi = i;
                var card = PraxisUiKit.MakeRoundedPanel($"MachCard_{i}", _terminalPanel.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(card, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -124f - i * 134f), new Vector2(0, 122f));
                PraxisUiKit.AddBorderOutline(card.transform, new Color(0.24f, 0.34f, 0.48f, 0.55f));

                var mt = PraxisUiKit.MakeText("Title", card.transform, Machines[i].Title, 17, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(mt.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -10), new Vector2(-280, 28));

                _cardStatusTxts[i] = PraxisUiKit.MakeText("Status", card.transform, "● OPERANDO NORMAL", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.UpperRight);
                PraxisUiKit.SetRect(_cardStatusTxts[i].gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -12), new Vector2(260, 24));

                _cardDescTxts[i] = PraxisUiKit.MakeText("Desc", card.transform, "", 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(_cardDescTxts[i].gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -42), new Vector2(-290, -52));

                var actBtn = PraxisUiKit.MakeButton($"BtnStop_{i}", card.transform, "PARAR MÁQUINA & EMITIR OS", new Color(0.76f, 0.22f, 0.14f), Color.white, 13, () => OnTerminalMachineAction(mi));
                PraxisUiKit.SetRect(actBtn, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 16), new Vector2(252, 46));
                _cardActionImgs[i] = actBtn.GetComponent<Image>();
                _cardActionTxts[i] = actBtn.GetComponentInChildren<Text>();
            }

            // Histórico resumido de OS na base do Terminal PCM
            var histBox = PraxisUiKit.MakeRoundedPanel("HistBox", _terminalPanel.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(histBox, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(0, 74));
            _txtHistory = PraxisUiKit.MakeText("HistTxt", histBox.transform, "Histórico PCM: Nenhuma OS concluída neste turno.", 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtHistory.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-28, -12));

            var bCloseTerm = PraxisUiKit.MakeButton("BtnCloseTerm", _terminalPanel.transform, "Fechar Terminal PCM [ESC]", PraxisUiKit.ColCardAlt, Color.white, 14, Close);
            PraxisUiKit.SetRect(bCloseTerm, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(230, 42));

            // =========================================================================
            // PAINEL 2: INTERVENÇÃO EM CAMPO NA MÁQUINA PARADA ([E] NA MÁQUINA!)
            // =========================================================================
            _fieldPanel = new GameObject("FieldPanel", typeof(RectTransform));
            _fieldPanel.transform.SetParent(modal.transform, false);
            PraxisUiKit.SetRect(_fieldPanel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(-36, -110));

            var fInfo = PraxisUiKit.MakeRoundedPanel("FieldInfo", _fieldPanel.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(fInfo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(0, 108));
            PraxisUiKit.AddBorderOutline(fInfo.transform, new Color(0.95f, 0.54f, 0.14f, 0.70f));

            _txtFieldOrderTitle = PraxisUiKit.MakeText("FTitle", fInfo.transform, "ORDEM DE SERVIÇO ATIVA", 19, FontStyle.Bold, new Color(0.98f, 0.72f, 0.24f), TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtFieldOrderTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -12), new Vector2(-36, 30));

            _txtFieldOrderMeta = PraxisUiKit.MakeText("FMeta", fInfo.transform, "", 14, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtFieldOrderMeta.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -46), new Vector2(-36, -54));

            _txtFieldLotoWarn = PraxisUiKit.MakeText("FLotoWarn", _fieldPanel.transform, "", 14, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtFieldLotoWarn.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(6, -130), new Vector2(-12, 34));

            for (int c = 0; c < 3; c++)
            {
                int ci = c;
                var row = PraxisUiKit.MakeRoundedPanel($"FieldStep_{c}", _fieldPanel.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
                PraxisUiKit.SetRect(row, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -176f - c * 112f), new Vector2(0, 98f));
                var rowBtn = row.AddComponent<Button>();
                rowBtn.transition = Selectable.Transition.None;
                rowBtn.onClick.AddListener(() => ToggleFieldStep(ci));

                var chkBox = PraxisUiKit.MakeRoundedPanel("ChkBox", row.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(chkBox, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(18, 0), new Vector2(42, 42));
                _fieldChkBgs[c] = chkBox.GetComponent<Image>();
                _fieldChkMarks[c] = PraxisUiKit.MakeText("Mark", chkBox.transform, "", 22, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
                PraxisUiKit.StretchFull(_fieldChkMarks[c].gameObject);

                _fieldChkLabels[c] = PraxisUiKit.MakeText("StepLbl", row.transform, "", 15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(_fieldChkLabels[c].gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(76, 0), new Vector2(-96, -12));
            }

            var bFinish = PraxisUiKit.MakeButton("BtnFinishField", _fieldPanel.transform, "CONCLUIR OS & RELIGAR MÁQUINA EM OPERAÇÃO", PraxisUiKit.ColEmerald, Color.white, 16, OnCompleteFieldOrder);
            PraxisUiKit.SetRect(bFinish, new Vector2(0, 0), new Vector2(0.70f, 0), new Vector2(0, 0), new Vector2(0, 8), new Vector2(-12, 52));
            _btnFinishFieldImg = bFinish.GetComponent<Image>();
            _btnFinishFieldTxt = bFinish.GetComponentInChildren<Text>();

            var bCloseField = PraxisUiKit.MakeButton("BtnCloseField", _fieldPanel.transform, "Sair sem Concluir [ESC]", PraxisUiKit.ColCardAlt, Color.white, 14, Close);
            PraxisUiKit.SetRect(bCloseField, new Vector2(0.70f, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(-12, 52));

            _fieldPanel.SetActive(false);
            _rootVeil.SetActive(false);
        }

        private void RefreshTerminalUi()
        {
            if (_txtHeaderTitle != null) _txtHeaderTitle.text = "SETOR S5 · TERMINAL PCM / CMMS DE MANUTENÇÃO & LOTO";
            if (_txtHeaderSub != null) _txtHeaderSub.text = "Escolha Preventiva, Preditiva ou Corretiva, pare a máquina desejada e vá até o chão de fábrica [E] executar o ajuste!";
            UpdateLotoBadge();

            for (int t = 0; t < 3; t++)
            {
                bool sel = (int)_selectedType == t;
                if (_typeBtnImgs[t] != null) _typeBtnImgs[t].color = sel ? new Color(0.08f, 0.48f, 0.72f) : PraxisUiKit.ColCardAlt;
                if (_typeBtnTxts[t] != null) _typeBtnTxts[t].color = sel ? Color.white : PraxisUiKit.ColTextMuted;
            }

            for (int i = 0; i < Machines.Length; i++)
            {
                var spec = Machines[i];
                var wo = GetActiveWorkOrder(spec.LineId);
                bool stopped = wo != null;
                string taskDesc = GetTaskText(spec, stopped ? wo.Type : _selectedType);

                if (_cardStatusTxts[i] != null)
                {
                    _cardStatusTxts[i].text = stopped ? $"■ PARADA · {wo.OrderCode} ({wo.Type.ToString().ToUpper()})" : "● OPERANDO NORMAL";
                    _cardStatusTxts[i].color = stopped ? new Color(0.98f, 0.36f, 0.32f) : PraxisUiKit.ColEmerald;
                }
                if (_cardDescTxts[i] != null)
                {
                    _cardDescTxts[i].text = stopped
                        ? $"Local: {spec.SectorHint}\nOS Ativa: {wo.Step2Description}\n→ Vá até a máquina parada na fábrica e pressione [E] para executar os ajustes!"
                        : $"Local: {spec.SectorHint}\nEscopo ({_selectedType}): {taskDesc}";
                }
                if (_cardActionImgs[i] != null)
                    _cardActionImgs[i].color = stopped ? new Color(0.26f, 0.34f, 0.44f) : new Color(0.78f, 0.22f, 0.14f);
                if (_cardActionTxts[i] != null)
                    _cardActionTxts[i].text = stopped ? "CANCELAR OS / RELIGAR" : "PARAR MÁQUINA & EMITIR OS";
            }

            if (_txtHistory != null)
            {
                if (CompletedHistory.Count == 0)
                    _txtHistory.text = "Histórico PCM do Turno: Nenhuma OS concluída ainda. Emita uma OS acima, retire o Kit LOTO na parede e vá até a máquina [E]!";
                else
                    _txtHistory.text = $"OS Concluídas ({CompletedHistory.Count}): " + string.Join("  |  ", CompletedHistory);
            }
        }

        private void OnTerminalMachineAction(int idx)
        {
            var spec = Machines[idx];
            var existing = GetActiveWorkOrder(spec.LineId);
            if (existing != null)
            {
                existing.IsActive = false;
                ActiveOrders.Remove(spec.LineId);
                StateVersion++;
                IndustrialAudioEngine.PlayChime(true);
                if (_activePlayer != null)
                    _activePlayer.ShowToast($"[{existing.OrderCode} CANCELADA] {spec.Title} religada remotamente pelo Terminal PCM.", 5.5f);
                RefreshTerminalUi();
                return;
            }

            string code = $"OS-{_orderCounter++}";
            var wo = new MachineWorkOrder
            {
                OrderCode = code,
                LineId = spec.LineId,
                MachineName = spec.Title,
                Type = _selectedType,
                IsActive = true,
                Step2Description = GetTaskText(spec, _selectedType)
            };
            ActiveOrders[spec.LineId] = wo;
            StateVersion++;
            IndustrialAudioEngine.PlayChime(false);
            if (_activePlayer != null)
            {
                string lotoHint = HasLotoKit ? "Você já está com o Kit LOTO!" : "Dica: passe na Estação LOTO vermelha [E] para pegar seu cadeado!";
                _activePlayer.ShowToast($"[{code} EMITIDA · {wo.Type.ToString().ToUpper()}] {spec.Title} PARADA! {lotoHint} Vá até a máquina e pressione [E].", 8.5f);
            }
            RefreshTerminalUi();
        }

        private void RefreshFieldUi()
        {
            var wo = GetActiveWorkOrder(_activeFieldLineId);
            if (wo == null) { Close(); return; }

            if (_txtHeaderTitle != null) _txtHeaderTitle.text = $"INTERVENÇÃO DE MANUTENÇÃO EM CAMPO · {wo.OrderCode}";
            if (_txtHeaderSub != null) _txtHeaderSub.text = "Execute os 3 passos técnicos de LOTO, ajuste e teste funcional para liberar a máquina em operação segura.";
            UpdateLotoBadge();

            if (_txtFieldOrderTitle != null) _txtFieldOrderTitle.text = $"{wo.OrderCode} · {wo.MachineName}  ({wo.Type.ToString().ToUpper()})";
            if (_txtFieldOrderMeta != null) _txtFieldOrderMeta.text = $"Status Atual: MÁQUINA PARADA (ANDON VERMELHO · MANUTENÇÃO EM ANDAMENTO)\nEscopo Técnico: {wo.Step2Description}";

            if (_txtFieldLotoWarn != null)
            {
                _txtFieldLotoWarn.text = HasLotoKit
                    ? "✔ KIT LOTO NR-10/12 CONFIRMADO: Cadeado individual e etiqueta prontos para bloqueio seguro!"
                    : "⚠ DICA DE SEGURANÇA NR-10/12: Você pode retirar o Kit LOTO na Estação LOTO vermelha do Setor S5 (bloqueio provisório permitido para treino).";
                _txtFieldLotoWarn.color = HasLotoKit ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
            }

            string[] stepTexts =
            {
                "PASSO 1 — BLOQUEIO LOTO & ENERGIA ZERO (NR-10 / NR-12)\nDesligar chave seccionadora, aplicar cadeado/etiqueta LOTO e confirmar energia zero antes de tocar no equipamento.",
                $"PASSO 2 — EXECUTAR AJUSTE TÉCNICO ({wo.Type.ToString().ToUpper()})\n{wo.Step2Description}",
                "PASSO 3 — LIMPEZA 5S, RETIRADA DO CADEADO LOTO & TESTE A VAZIO\nRecolher ferramentas, fechar proteções NR-12, remover cadeado LOTO e validar partida sem ruídos anormais."
            };
            bool[] states = { wo.Step1LotoDone, wo.Step2AdjustDone, wo.Step3TestDone };
            for (int c = 0; c < 3; c++)
            {
                if (_fieldChkLabels[c] != null) _fieldChkLabels[c].text = stepTexts[c];
                if (_fieldChkMarks[c] != null) _fieldChkMarks[c].text = states[c] ? "✓" : "";
                if (_fieldChkBgs[c] != null) _fieldChkBgs[c].color = states[c] ? PraxisUiKit.ColEmerald : PraxisUiKit.ColCard;
            }

            bool ready = wo.Step1LotoDone && wo.Step2AdjustDone && wo.Step3TestDone;
            if (_btnFinishFieldImg != null) _btnFinishFieldImg.color = ready ? PraxisUiKit.ColEmerald : new Color(0.24f, 0.30f, 0.38f);
            if (_btnFinishFieldTxt != null) _btnFinishFieldTxt.color = ready ? Color.white : PraxisUiKit.ColTextMuted;
        }

        private void ToggleFieldStep(int stepIdx)
        {
            var wo = GetActiveWorkOrder(_activeFieldLineId);
            if (wo == null) return;
            if (stepIdx == 0) wo.Step1LotoDone = !wo.Step1LotoDone;
            else if (stepIdx == 1) wo.Step2AdjustDone = !wo.Step2AdjustDone;
            else if (stepIdx == 2) wo.Step3TestDone = !wo.Step3TestDone;
            IndustrialAudioEngine.PlayUiClick();
            RefreshFieldUi();
        }

        private void OnCompleteFieldOrder()
        {
            var wo = GetActiveWorkOrder(_activeFieldLineId);
            if (wo == null) return;
            if (!wo.Step1LotoDone || !wo.Step2AdjustDone || !wo.Step3TestDone)
            {
                IndustrialAudioEngine.PlayChime(false);
                if (_activePlayer != null)
                    _activePlayer.ShowToast("Conclua os 3 passos técnicos (LOTO, Ajuste e Teste) antes de religar a máquina!", 4.5f);
                return;
            }

            wo.IsActive = false;
            ActiveOrders.Remove(wo.LineId);
            CompletedHistory.Add($"{wo.OrderCode} ({wo.LineId} · {wo.Type})");
            StateVersion++;
            IndustrialAudioEngine.PlayChime(true);
            if (_activePlayer != null)
                _activePlayer.ShowToast($"✔ [{wo.OrderCode} CONCLUÍDA!] {wo.MachineName} liberada e religada em operação (Andon VERDE)!", 7.5f);
            Close();
        }

        private void UpdateLotoBadge()
        {
            if (_txtLotoBadge == null) return;
            _txtLotoBadge.text = HasLotoKit ? "● KIT LOTO: EQUIPADO" : "○ KIT LOTO: NA ESTAÇÃO S5";
            _txtLotoBadge.color = HasLotoKit ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
        }

        private static string GetTaskText(MachineSpec spec, MaintenanceType t)
        {
            return t switch
            {
                MaintenanceType.Preventiva => spec.PreventiveTask,
                MaintenanceType.Preditiva => spec.PredictiveTask,
                _ => spec.CorrectiveTask
            };
        }
    }
}
