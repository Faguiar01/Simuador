using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Painel IHM Lateral (não bloqueia a visão 3D da máquina!) da Fase 1 · Injetora PA66 & Talha de Moldes SMED:
    /// - Aba 1 (OPERAÇÃO & PRODUÇÃO): Ligar/Desligar (NR-12), Abrir/Fechar Porta Amarela, Programar Molde/Lote/Ciclo e abrir Otimizador SMED!
    /// - Aba 2 (TALHA SMED): Controle manual em tempo real (▲ Subir / ▼ Descer / ⬆ Injetora / ⬇ Mesa SMED / ◄ ► / Engatar-Soltar)
    ///   e Troca Automática Assistida de Moldes PV-400 A, B ou C com visualização 3D ao vivo!
    /// </summary>
    public sealed class InjectionMachineModal : MonoBehaviour
    {
        public static InjectionMachineModal Instance { get; private set; }
        public static bool IsAnyOpen => Instance != null && Instance._isOpen;

        private Canvas _canvas;
        private GameObject _rootPanel;
        private GameObject _tabProd;
        private GameObject _tabHoist;
        private Image _tabProdBtnImg;
        private Image _tabHoistBtnImg;

        private Text _txtStatusBanner;
        private Text _txtLiveMetrics;
        private Image _btnPowerImg;
        private Text _btnPowerTxt;
        private Image _btnDoorImg;
        private Text _btnDoorTxt;
        private Image _btnHoistDoorImg;
        private Text _btnHoistDoorTxt;
        private readonly Image[] _moldBtnImgs = new Image[3];
        private readonly Image[] _batchBtnImgs = new Image[3];
        private readonly Image[] _cycleBtnImgs = new Image[3];
        private Text _txtHoistState;
        private Text _txtFeedback;

        private bool _isOpen;
        private MvpPlayerController _activePlayer;
        private SimulationRunner _activeRunner;
        private MvpInteractable _sourceInteractable;

        // Botões contínuos (segurar para mover a talha!)
        private float _holdDx, _holdDz, _holdDy;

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

        public void Open(MvpInteractable src, MvpPlayerController player, SimulationRunner runner, bool startOnHoistTab = false)
        {
            _sourceInteractable = src;
            _activePlayer = player;
            _activeRunner = runner;
            _isOpen = true;
            _holdDx = _holdDz = _holdDy = 0f;
            if (_rootPanel != null) _rootPanel.SetActive(true);
            SwitchTab(startOnHoistTab);
            RefreshUi();
            IndustrialAudioEngine.PlayUiClick();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void Close()
        {
            _isOpen = false;
            _holdDx = _holdDz = _holdDy = 0f;
            if (_rootPanel != null) _rootPanel.SetActive(false);
        }

        private void Update()
        {
            if (!_isOpen) return;
            bool escPressed = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null) escPressed = kb.escapeKey.wasPressedThisFrame;
#else
            escPressed = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (escPressed)
            {
                Close();
                return;
            }

            var ctrl = InjectionMoldingController.Instance;
            if (ctrl != null)
            {
                float dt = Time.deltaTime;
                if (Mathf.Abs(_holdDx) > 0.01f || Mathf.Abs(_holdDz) > 0.01f)
                {
                    if (!ctrl.ManualMoveTrolley(_holdDx * 1.65f * dt, _holdDz * 1.65f * dt, out string fb) && !string.IsNullOrEmpty(fb))
                        SetFeedback(fb);
                }
                if (Mathf.Abs(_holdDy) > 0.01f)
                {
                    if (!ctrl.ManualMoveHook(_holdDy * 1.25f * dt, out string fb) && !string.IsNullOrEmpty(fb))
                        SetFeedback(fb);
                }
            }
            RefreshUi();
        }

        private void SwitchTab(bool hoistTab)
        {
            if (_tabProd != null) _tabProd.SetActive(!hoistTab);
            if (_tabHoist != null) _tabHoist.SetActive(hoistTab);
            if (_tabProdBtnImg != null) _tabProdBtnImg.color = !hoistTab ? new Color(0.10f, 0.44f, 0.76f) : PraxisUiKit.ColCardAlt;
            if (_tabHoistBtnImg != null) _tabHoistBtnImg.color = hoistTab ? new Color(0.84f, 0.52f, 0.06f) : PraxisUiKit.ColCardAlt;
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_InjectionMachine_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 80;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Painel lateral direito (510 px) deixando ~72% da tela 3D LIVRE para assistir a porta, talha e moldes ao vivo!
            _rootPanel = PraxisUiKit.MakeRoundedPanel("IHM_Injetora_Lateral", cGo.transform, new Color(0.05f, 0.09f, 0.15f, 0.94f), useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(_rootPanel, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(510f, 890f));
            PraxisUiKit.AddBorderOutline(_rootPanel.transform, new Color(0.14f, 0.76f, 0.94f, 0.72f));

            // Cabeçalho
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", _rootPanel.transform, new Color(0.08f, 0.24f, 0.44f, 1f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 56));
            var hTxt = PraxisUiKit.MakeText("Title", hdr.transform, "IHM · INJETORA PA66 & TALHA SMED", 18, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(hTxt.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(14, 0), new Vector2(-58, 0));
            var bX = PraxisUiKit.MakeButton("BtnCloseX", hdr.transform, "X", new Color(0.64f, 0.16f, 0.18f), Color.white, 16, Close);
            PraxisUiKit.SetRect(bX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(36, 36));

            // Status Banner ao vivo
            _txtStatusBanner = PraxisUiKit.MakeText("StatusBanner", _rootPanel.transform, "● STATUS", 14, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtStatusBanner.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -76), new Vector2(-36, 26));

            // Seletor de Abas
            var bProd = PraxisUiKit.MakeButton("TabProd", _rootPanel.transform, "Operação & Produção", new Color(0.10f, 0.44f, 0.76f), Color.white, 14, () => SwitchTab(false));
            PraxisUiKit.SetRect(bProd, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -108), new Vector2(234, 40));
            _tabProdBtnImg = bProd.GetComponent<Image>();

            var bHoist = PraxisUiKit.MakeButton("TabHoist", _rootPanel.transform, "Talha de Moldes SMED", PraxisUiKit.ColCardAlt, Color.white, 14, () => SwitchTab(true));
            PraxisUiKit.SetRect(bHoist, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -108), new Vector2(234, 40));
            _tabHoistBtnImg = bHoist.GetComponent<Image>();

            // ==================== ABA 1: OPERAÇÃO & PRODUÇÃO ====================
            _tabProd = new GameObject("Tab_Producao", typeof(RectTransform));
            _tabProd.transform.SetParent(_rootPanel.transform, false);
            PraxisUiKit.SetRect(_tabProd, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(-32, -252));

            // Telemetria ao vivo
            var metCard = PraxisUiKit.MakeRoundedPanel("Metrics", _tabProd.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(metCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 96));
            _txtLiveMetrics = PraxisUiKit.MakeText("LiveMetrics", metCard.transform, "Carregando...", 14, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            _txtLiveMetrics.lineSpacing = 1.3f;
            PraxisUiKit.SetRect(_txtLiveMetrics.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -12));

            // Botões Principais: LIGAR/DESLIGAR + ABRIR/FECHAR PORTA NR-12
            var btnPower = PraxisUiKit.MakeButton("BtnPower", _tabProd.transform, "LIGAR / DESLIGAR", PraxisUiKit.ColEmerald, Color.white, 14, OnTogglePower);
            PraxisUiKit.SetRect(btnPower, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -108), new Vector2(234, 52));
            _btnPowerImg = btnPower.GetComponent<Image>();
            _btnPowerTxt = btnPower.GetComponentInChildren<Text>();

            var btnDoor = PraxisUiKit.MakeButton("BtnDoor", _tabProd.transform, "ABRIR / FECHAR PORTA NR-12", new Color(0.84f, 0.56f, 0.08f), Color.white, 12, OnToggleDoor);
            PraxisUiKit.SetRect(btnDoor, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, -108), new Vector2(234, 52));
            _btnDoorImg = btnDoor.GetComponent<Image>();
            _btnDoorTxt = btnDoor.GetComponentInChildren<Text>();

            // Programação de Produto/Molde
            var lMold = PraxisUiKit.MakeText("LblMold", _tabProd.transform, "1. PRODUTO / MOLDE PROGRAMADO:", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lMold.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, -174), new Vector2(0, 24));
            string[] mLabels = { "PV-400 A · Carcaça 24V (Azul/Grafite)", "PV-400 B · Bucha PA66 12mm (Creme)", "PV-400 C · Tampa Estanque IP65 (Verde)" };
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                var mb = PraxisUiKit.MakeButton($"BtnMold_{i}", _tabProd.transform, mLabels[i], PraxisUiKit.ColCardAlt, Color.white, 14, () =>
                {
                    var c = InjectionMoldingController.Instance;
                    if (c != null)
                    {
                        c.SetProductionProgram(idx, c.batchTarget, c.cycleTimeSec, c.barrelTempC);
                        SetFeedback(c.installedMoldIndex == idx
                            ? $"Programa ajustado para {mLabels[idx]} (molde compatível instalado!)."
                            : $"Programa ajustado para {mLabels[idx]}. Abra a aba 'Talha SMED' para trocar o molde físico!");
                    }
                });
                PraxisUiKit.SetRect(mb, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -202 - i * 44), new Vector2(0, 38));
                _moldBtnImgs[i] = mb.GetComponent<Image>();
            }

            // Meta do Lote
            var lBatch = PraxisUiKit.MakeText("LblBatch", _tabProd.transform, "2. META DO LOTE DE PRODUÇÃO:", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lBatch.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, -342), new Vector2(0, 24));
            int[] batches = { 10, 20, 50 };
            for (int i = 0; i < batches.Length; i++)
            {
                int qty = batches[i];
                var bb = PraxisUiKit.MakeButton($"BtnBatch_{i}", _tabProd.transform, $"{qty} peças", PraxisUiKit.ColCardAlt, Color.white, 14, () =>
                {
                    var c = InjectionMoldingController.Instance;
                    if (c != null) c.SetProductionProgram(c.programmedMoldIndex, qty, c.cycleTimeSec, c.barrelTempC);
                    SetFeedback($"Meta do lote programada para {qty} unidades.");
                });
                PraxisUiKit.SetRect(bb, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 162f, -370), new Vector2(152, 40));
                _batchBtnImgs[i] = bb.GetComponent<Image>();
            }

            // Ritmo do Ciclo
            var lCyc = PraxisUiKit.MakeText("LblCyc", _tabProd.transform, "3. RITMO DO CICLO DE INJEÇÃO:", 13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lCyc.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, -424), new Vector2(0, 24));
            (string lbl, float sec)[] cycs = { ("Rápido 3,5s", 3.5f), ("Padrão 5,0s", 5.0f), ("Precisão 8,0s", 8.0f) };
            for (int i = 0; i < cycs.Length; i++)
            {
                float sec = cycs[i].sec;
                string lbl = cycs[i].lbl;
                var cb = PraxisUiKit.MakeButton($"BtnCyc_{i}", _tabProd.transform, lbl, PraxisUiKit.ColCardAlt, Color.white, 13, () =>
                {
                    var c = InjectionMoldingController.Instance;
                    if (c != null) c.SetProductionProgram(c.programmedMoldIndex, c.batchTarget, sec, c.barrelTempC);
                    SetFeedback($"Tempo de ciclo ajustado para {lbl}.");
                });
                PraxisUiKit.SetRect(cb, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 162f, -452), new Vector2(152, 40));
                _cycleBtnImgs[i] = cb.GetComponent<Image>();
            }

            // Atalho Otimizador SMED (Encontro 12)
            var btnSmedLesson = PraxisUiKit.MakeButton("BtnSmed", _tabProd.transform, "Abrir Otimizador SMED (Atividade Enc. 12)", new Color(0.18f, 0.32f, 0.52f), Color.white, 14, () =>
            {
                Close();
                if (MissionStationModal.Instance != null && _sourceInteractable != null)
                {
                    var orig = _sourceInteractable.kind;
                    _sourceInteractable.kind = InteractableKind.B4Smed;
                    MissionStationModal.Instance.OpenStation(_sourceInteractable, _activePlayer, _activeRunner);
                    _sourceInteractable.kind = orig;
                }
            });
            PraxisUiKit.SetRect(btnSmedLesson, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -514), new Vector2(0, 44));

            // ==================== ABA 2: TALHA DE MOLDES SMED ====================
            _tabHoist = new GameObject("Tab_Talha", typeof(RectTransform));
            _tabHoist.transform.SetParent(_rootPanel.transform, false);
            PraxisUiKit.SetRect(_tabHoist, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(-32, -252));

            var hInfo = PraxisUiKit.MakeRoundedPanel("HoistState", _tabHoist.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hInfo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, 0), new Vector2(0, 66));
            _txtHoistState = PraxisUiKit.MakeText("HoistTxt", hInfo.transform, "Talha pronta.", 13, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
            _txtHoistState.lineSpacing = 1.25f;
            PraxisUiKit.SetRect(_txtHoistState.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-20, -8));

            // Botão direto na aba Talha para Abrir / Fechar a Porta NR-12 sem precisar trocar de aba!
            var btnHoistDoor = PraxisUiKit.MakeButton("BtnHoistDoor", _tabHoist.transform, "ABRIR / FECHAR PORTA NR-12", new Color(0.84f, 0.56f, 0.08f), Color.white, 13, OnToggleDoor);
            PraxisUiKit.SetRect(btnHoistDoor, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(0, 38));
            _btnHoistDoorImg = btnHoistDoor.GetComponent<Image>();
            _btnHoistDoorTxt = btnHoistDoor.GetComponentInChildren<Text>();

            var lMan = PraxisUiKit.MakeText("LblMan", _tabHoist.transform, "CONTROLE MANUAL DA TALHA (CLIQUE OU SEGURE EM 3D):", 12, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lMan.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, -116), new Vector2(0, 22));

            CreateHoldButton(_tabHoist.transform, "BtnUp",   "▲ SUBIR GANCHO",     new Color(0.14f, 0.42f, 0.68f), new Vector2(0, -142),   new Vector2(234, 42), 0f,  0f,  1f);
            CreateHoldButton(_tabHoist.transform, "BtnDn",   "▼ DESCER GANCHO",    new Color(0.14f, 0.42f, 0.68f), new Vector2(244, -142), new Vector2(234, 42), 0f,  0f, -1f);
            CreateHoldButton(_tabHoist.transform, "BtnInj",  "⬆ IR P/ INJETORA",   new Color(0.24f, 0.34f, 0.48f), new Vector2(0, -190),   new Vector2(234, 42), 0f, -1f,  0f);
            CreateHoldButton(_tabHoist.transform, "BtnMesa", "⬇ IR P/ MESA SMED",  new Color(0.24f, 0.34f, 0.48f), new Vector2(244, -190), new Vector2(234, 42), 0f,  1f,  0f);
            CreateHoldButton(_tabHoist.transform, "BtnLeft", "◄ ESQUERDA (SLOT)",  new Color(0.24f, 0.34f, 0.48f), new Vector2(0, -238),   new Vector2(234, 40), -1f, 0f,  0f);
            CreateHoldButton(_tabHoist.transform, "BtnRight","► DIREITA (SLOT)",   new Color(0.24f, 0.34f, 0.48f), new Vector2(244, -238), new Vector2(234, 40),  1f, 0f,  0f);

            var btnLatch = PraxisUiKit.MakeButton("BtnLatch", _tabHoist.transform, "ENGATAR / SOLTAR MOLDE NO GANCHO", new Color(0.84f, 0.50f, 0.06f), Color.white, 13, () =>
            {
                var c = InjectionMoldingController.Instance;
                if (c != null) SetFeedback(c.ToggleLatchMoldManual());
            });
            PraxisUiKit.SetRect(btnLatch, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -286), new Vector2(0, 44));

            // Troca Automática Assistida SMED
            var lAuto = PraxisUiKit.MakeText("LblAuto", _tabHoist.transform, "TROCA RÁPIDA AUTOMÁTICA (ASSISTA A TALHA EM 3D):", 12, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lAuto.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(2, -342), new Vector2(0, 22));
            for (int i = 0; i < 3; i++)
            {
                int target = i;
                var ab = PraxisUiKit.MakeButton($"BtnAuto_{i}", _tabHoist.transform, $"Trocar p/ {InjectionMoldingController.MoldNames[i]}", new Color(0.10f, 0.48f, 0.34f), Color.white, 13, () =>
                {
                    var c = InjectionMoldingController.Instance;
                    if (c != null)
                    {
                        c.StartAutoMoldSwap(target, out string msg);
                        SetFeedback(msg);
                    }
                });
                PraxisUiKit.SetRect(ab, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -370 - i * 44), new Vector2(0, 38));
            }

            // Rodapé de Feedback
            var fbPanel = PraxisUiKit.MakeRoundedPanel("Feedback", _rootPanel.transform, new Color(0.08f, 0.14f, 0.22f, 1f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(fbPanel, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 14), new Vector2(-32, 76));
            _txtFeedback = PraxisUiKit.MakeText("FbTxt", fbPanel.transform, "Dica: Desligue a Injetora, abra a porta amarela NR-12 e controle a Talha vendo tudo ao vivo em 3D!", 13, FontStyle.Normal, new Color(0.88f, 0.95f, 1f), TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtFeedback.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-22, -10));

            _rootPanel.SetActive(false);
        }

        private sealed class HoistHoldHandler : MonoBehaviour, IPointerDownHandler, IPointerUpHandler, IPointerExitHandler
        {
            public System.Action onPress;
            public System.Action onRelease;
            public void OnPointerDown(PointerEventData eventData) { onPress?.Invoke(); }
            public void OnPointerUp(PointerEventData eventData) { onRelease?.Invoke(); }
            public void OnPointerExit(PointerEventData eventData) { onRelease?.Invoke(); }
        }

        private void CreateHoldButton(Transform parent, string name, string label, Color bg, Vector2 pos, Vector2 size, float dx, float dz, float dy)
        {
            var btnGo = PraxisUiKit.MakeButton(name, parent, label, bg, Color.white, 13, null);
            PraxisUiKit.SetRect(btnGo, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), pos, size);
            var h = btnGo.AddComponent<HoistHoldHandler>();
            h.onPress = () =>
            {
                _holdDx = dx;
                _holdDz = dz;
                _holdDy = dy;
                // Pulso imediato ao clicar (funciona tanto clicando passo a passo quanto segurando!)
                var c = InjectionMoldingController.Instance;
                if (c != null)
                {
                    string fb = null;
                    bool moved = false;
                    if (Mathf.Abs(dx) > 0.01f || Mathf.Abs(dz) > 0.01f)
                        moved = c.ManualMoveTrolley(dx * 0.24f, dz * 0.24f, out fb);
                    if (Mathf.Abs(dy) > 0.01f)
                        moved = c.ManualMoveHook(dy * 0.20f, out fb) || moved;
                    if (!string.IsNullOrEmpty(fb)) SetFeedback(fb);
                    else if (moved) SetFeedback(c.statusMessage);
                    IndustrialAudioEngine.PlayUiClick();
                }
            };
            h.onRelease = () =>
            {
                if (Mathf.Abs(dx) > 0.01f) _holdDx = 0f;
                if (Mathf.Abs(dz) > 0.01f) _holdDz = 0f;
                if (Mathf.Abs(dy) > 0.01f) _holdDy = 0f;
            };
        }

        private void OnTogglePower()
        {
            var c = InjectionMoldingController.Instance;
            if (c == null) return;
            c.TrySetRunning(!c.isRunning, out string msg);
            SetFeedback(msg);
        }

        private void OnToggleDoor()
        {
            var c = InjectionMoldingController.Instance;
            if (c == null) return;
            c.TrySetDoorOpen(!c.isDoorOpen, out string msg);
            SetFeedback(msg);
        }

        private void SetFeedback(string msg)
        {
            if (_txtFeedback != null) _txtFeedback.text = msg;
        }

        private void RefreshUi()
        {
            var c = InjectionMoldingController.Instance;
            if (c == null) return;

            bool run = c.IsEffectivelyRunning;
            if (_txtStatusBanner != null)
            {
                _txtStatusBanner.text = (run ? "● " : "■ ") + c.statusMessage;
                _txtStatusBanner.color = run ? PraxisUiKit.ColEmerald : (c.isDoorOpen ? PraxisUiKit.ColAmber : new Color(0.95f, 0.45f, 0.40f));
            }
            if (_txtLiveMetrics != null)
            {
                int collected = c.collectorNpc != null ? c.collectorNpc.totalCollectedToBuffer : 0;
                _txtLiveMetrics.text =
                    $"Molde Instalado : {InjectionMoldingController.ShortMoldCode(c.installedMoldIndex)}\n" +
                    $"Lote Produzido  : {c.producedCount} / {c.batchTarget} un  |  No Buffer 1: {collected} un\n" +
                    $"Temperatura     : {c.barrelTempC} °C  |  Ciclo: {c.cycleTimeSec:0.0} s";
            }
            if (_btnPowerImg != null) _btnPowerImg.color = c.isRunning ? new Color(0.76f, 0.18f, 0.18f) : PraxisUiKit.ColEmerald;
            if (_btnPowerTxt != null) _btnPowerTxt.text = c.isRunning ? "■ DESLIGAR MÁQUINA" : "▶ LIGAR MÁQUINA";

            Color doorCol = c.isDoorOpen ? new Color(0.14f, 0.50f, 0.36f) : new Color(0.84f, 0.56f, 0.08f);
            string doorLbl = c.isDoorOpen ? "ABRIR / FECHAR PORTA NR-12 (ABERTA)" : "ABRIR / FECHAR PORTA NR-12 (FECHADA)";
            if (_btnDoorImg != null) _btnDoorImg.color = doorCol;
            if (_btnDoorTxt != null) _btnDoorTxt.text = doorLbl;
            if (_btnHoistDoorImg != null) _btnHoistDoorImg.color = doorCol;
            if (_btnHoistDoorTxt != null) _btnHoistDoorTxt.text = doorLbl;

            for (int i = 0; i < 3; i++)
                if (_moldBtnImgs[i] != null)
                    _moldBtnImgs[i].color = (c.programmedMoldIndex == i) ? new Color(0.12f, 0.48f, 0.78f) : PraxisUiKit.ColCardAlt;

            int[] batches = { 10, 20, 50 };
            for (int i = 0; i < 3; i++)
                if (_batchBtnImgs[i] != null)
                    _batchBtnImgs[i].color = (c.batchTarget == batches[i]) ? new Color(0.12f, 0.48f, 0.78f) : PraxisUiKit.ColCardAlt;

            float[] cycs = { 3.5f, 5.0f, 8.0f };
            for (int i = 0; i < 3; i++)
                if (_cycleBtnImgs[i] != null)
                    _cycleBtnImgs[i].color = Mathf.Abs(c.cycleTimeSec - cycs[i]) < 0.3f ? new Color(0.12f, 0.48f, 0.78f) : PraxisUiKit.ColCardAlt;

            if (_txtHoistState != null)
            {
                string carry = c.carriedMoldIndex >= 0 ? InjectionMoldingController.ShortMoldCode(c.carriedMoldIndex) : "Gancho Livre";
                string door = c.isDoorOpen ? "ABERTA ✔" : "FECHADA";
                Vector3 tp = c.CurrentTrolleyLocalPos;
                string zone = tp.z < 0.75f ? "Sobre Injetora" : (tp.z > 1.65f ? "Sobre Mesa SMED" : "No Trilho");
                _txtHoistState.text = $"Porta NR-12: {door}  |  Máquina: {(c.isRunning ? "LIGADA" : "DESLIGADA ✔")}\n" +
                                      $"Talha: {carry} ({zone} · Y={c.CurrentHookLocalY:0.0}m)  |  Molde: {InjectionMoldingController.ShortMoldCode(c.installedMoldIndex)}";
            }
        }
    }
}
