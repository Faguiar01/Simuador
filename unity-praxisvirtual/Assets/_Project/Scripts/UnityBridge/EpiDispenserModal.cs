using System;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Vitrine Visual Moderna em uGUI com 2 Abas para o Dispenser Automático de EPIs (NR-06):
    /// - Aba 1 (Kit Básico de Circulação): Grid 3x2 com ícones HD (3 válidos + 3 distratores),
    ///   Checklist de Verificação de Segurança (3 itens) e Justificativa Técnica — veste o uniforme + botina + óculos + abafador 3D e abre o Portão B1!
    /// - Aba 2 (EPIs Específicos por Setor): Grid 2x2 com 4 EPIs especializados (NR-11 Capacete+Colete,
    ///   NR-10 Luva Isolante 1000V, NR-12 Luva Anticorte Kevlar, CONAMA Respirador PFF2 + Luva Química) retirados sob demanda e vestidos em 3D no avatar!
    /// </summary>
    public sealed class EpiDispenserModal : MonoBehaviour
    {
        public static EpiDispenserModal Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._activeStation != null;
        public static string LastRecommendedSpecificKey { get; set; }

        private sealed class EpiCatalogItem
        {
            public string IconResource;
            public string Title;
            public string CaLine;
            public string Desc;
            public bool IsValidEpi;
        }

        private static readonly EpiCatalogItem[] Catalog =
        {
            new EpiCatalogItem { IconResource = "UI/Icons/epi_botina_ca42108",   Title = "Botina Biqueira Composite", CaLine = "CA 42108 · Val. 12/2028", Desc = "Proteção contra impacto e cargas", IsValidEpi = true },
            new EpiCatalogItem { IconResource = "UI/Icons/epi_bone_sem_ca",      Title = "Boné Promocional Algodão",  CaLine = "Sem CA registrado",       Desc = "Acessório têxtil de uso casual",   IsValidEpi = false },
            new EpiCatalogItem { IconResource = "UI/Icons/epi_oculos_ca11268",   Title = "Óculos Policarbonato",      CaLine = "CA 11268 · Val. 09/2028", Desc = "Antirrisco · contra partículas",   IsValidEpi = true },
            new EpiCatalogItem { IconResource = "UI/Icons/epi_oculos_vencido",   Title = "Óculos Lente Riscada",      CaLine = "CA 09102 · Val. 03/2023", Desc = "Armação usada · lente opaca",      IsValidEpi = false },
            new EpiCatalogItem { IconResource = "UI/Icons/epi_protetor_ca14235", Title = "Protetor Auricular 19 dB",  CaLine = "CA 14235 · Val. 06/2029", Desc = "Atenuação de ruído (> 85 dB)",     IsValidEpi = true },
            new EpiCatalogItem { IconResource = "UI/Icons/epi_tenis_comum",      Title = "Tênis Esportivo Casual",    CaLine = "Sem CA / Sem biqueira",   Desc = "Calçado leve de malha flexível",   IsValidEpi = false }
        };

        private static readonly string[] SafetyChecks =
        {
            "Conferi o número e a validade vigente do CA (Certificado de Aprovação) nos itens escolhidos",
            "Verifiquei a integridade física (sem trincas, lentes riscadas ou ausência de biqueira)",
            "Confirmo ciência da hierarquia NR-01/NR-06: medidas coletivas (EPC) têm prioridade sobre o EPI"
        };

        private Canvas _canvas;
        private GameObject _rootVeil;
        private Text _txtHeaderSub;

        // Navegação por 2 Abas
        private int _activeTab; // 0 = Kit Básico, 1 = EPIs Específicos por Setor
        private GameObject _tabBasicRoot;
        private GameObject _tabSpecificRoot;
        private Image _tabBasicBtnBg;
        private Image _tabSpecBtnBg;
        private Text _tabBasicBtnTxt;
        private Text _tabSpecBtnTxt;

        // Aba 1: Kit Básico
        private readonly bool[] _selected = new bool[6];
        private readonly bool[] _checked = new bool[3];
        private readonly Image[] _cardBgs = new Image[6];
        private readonly Image[] _cardBorders = new Image[6];
        private readonly Text[] _cardBadges = new Text[6];
        private readonly Image[] _chkBoxes = new Image[3];
        private readonly Text[] _chkMarks = new Text[3];
        private InputField _inpJustificativa;
        private Text _txtPrimaryBtn;
        private GameObject _btnReturnShiftGo;
        private Text _txtReturnShiftBtn;

        // Aba 2: EPIs Específicos por Setor (4 cards 2x2)
        private readonly Image[] _specCardBgs = new Image[4];
        private readonly Image[] _specCardBorders = new Image[4];
        private readonly Image[] _specActionBgs = new Image[4];
        private readonly Text[] _specActionTxts = new Text[4];
        private readonly Text[] _specStatusTxts = new Text[4];
        private Text _txtSpecIntro;

        // Feedback Banner compartilhado no rodapé
        private GameObject _feedbackBox;
        private Image _feedbackBg;
        private Text _txtFeedback;

        private MvpInteractable _activeStation;
        private MvpPlayerController _player;
        private SimulationRunner _runner;
        private EpiDispenser3DController _dispenser3D;
        private int _openedFrame;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            BuildUi();
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_activeStation == null || Time.frameCount <= _openedFrame) return;
            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null) esc = Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            esc = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (esc) Close();
        }

        public void Open(MvpInteractable station, MvpPlayerController player, SimulationRunner runner)
        {
            if (station == null || runner == null || runner.Session == null) return;
            _activeStation = station;
            _player = player;
            _runner = runner;
            _dispenser3D = station.GetComponent<EpiDispenser3DController>();
            _openedFrame = Time.frameCount;

            if (runner.Session.epiEquipado)
            {
                bool epiReturned = SectorEpiCatalog.HasSpecificEpi(runner.Session, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                for (int i = 0; i < Catalog.Length; i++) _selected[i] = Catalog[i].IsValidEpi;
                for (int i = 0; i < _checked.Length; i++) _checked[i] = true;
                if (_inpJustificativa != null && string.IsNullOrWhiteSpace(_inpJustificativa.text))
                    _inpJustificativa.text = runner.Session.epiJustificativa ?? "";

                if (epiReturned)
                {
                    _activeTab = 0;
                    SetFeedback("EPIs devolvidos p/ fim de turno! Vá aos Armários do Vestiário [E] trocar de roupa — ou clique abaixo se quiser re-equipar e voltar à fábrica.", isSuccess: true);
                }
                else
                {
                    // Se já possui o Kit Básico ativo, abre diretamente na Aba 2 (EPIs Específicos por Setor)!
                    _activeTab = 1;
                    if (!string.IsNullOrEmpty(LastRecommendedSpecificKey))
                    {
                        var rec = SectorEpiCatalog.FindByKey(LastRecommendedSpecificKey);
                        SetFeedback(rec != null
                            ? $"SETOR SOLICITOU: {rec.Title} ({rec.CaLine}). Clique em 'RETIRAR E VESTIR' abaixo para equipar no seu avatar!"
                            : "Kit Básico ativo! Retire abaixo os EPIs específicos ou clique em 'DEVOLVER EPIs' ao encerrar o turno.", isSuccess: true);
                    }
                    else
                    {
                        SetFeedback("Kit Básico NR-06 ativo! Retire EPIs específicos abaixo ou clique em 'DEVOLVER EPIs (FIM DE TURNO)' ao encerrar.", isSuccess: true);
                    }
                }
            }
            else
            {
                _activeTab = 0;
                SetFeedback("Você está com roupa civil (sem EPI). Selecione SOMENTE os 3 EPIs com CA vigente, conclua o checklist e troque-se!", isSuccess: true);
            }

            RefreshAllVisuals();
            if (_rootVeil != null) _rootVeil.SetActive(true);
            if (_dispenser3D != null) _dispenser3D.TriggerRfidScanPulse();
            IndustrialAudioEngine.PlayRfidBeep();
        }

        public void Close()
        {
            _activeStation = null;
            if (_rootVeil != null) _rootVeil.SetActive(false);
        }

        public void ResetState()
        {
            Close();
            LastRecommendedSpecificKey = null;
            _activeTab = 0;
            for (int i = 0; i < _selected.Length; i++) _selected[i] = false;
            for (int i = 0; i < _checked.Length; i++) _checked[i] = false;
            if (_inpJustificativa != null) _inpJustificativa.text = "";
            SetFeedback("", isSuccess: true);
            RefreshAllVisuals();
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_EpiDispenser_Canvas");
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

            _rootVeil = new GameObject("DispenserVeil", typeof(RectTransform), typeof(Image));
            _rootVeil.transform.SetParent(cGo.transform, false);
            PraxisUiKit.StretchFull(_rootVeil);
            _rootVeil.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.68f);

            var modal = PraxisUiKit.MakeRoundedPanel("DispenserModal", _rootVeil.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(modal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1090f, 880f));
            PraxisUiKit.AddBorderOutline(modal.transform, new Color(0.14f, 0.78f, 0.90f, 0.65f));

            // Cabeçalho
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", modal.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 66));

            var title = PraxisUiKit.MakeText("Title", hdr.transform, "VESTIÁRIO & DISPENSER AUTOMÁTICO DE EPIs · NR-06", 21, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(title.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -8), new Vector2(-100, 30));

            _txtHeaderSub = PraxisUiKit.MakeText("Sub", hdr.transform, "Troque sua roupa civil pelo Kit Básico (Aba 1) e retire EPIs Específicos sob demanda conforme o setor (Aba 2).", 14, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtHeaderSub.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(18, 8), new Vector2(-100, 22));

            var bX = PraxisUiKit.MakeButton("BtnCloseX", hdr.transform, "X", new Color(0.36f, 0.14f, 0.18f, 1f), Color.white, 16, Close);
            PraxisUiKit.SetRect(bX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(38, 38));

            // Barra de Abas (Aba 1: Kit Básico | Aba 2: EPIs Específicos por Setor)
            var tab1Go = PraxisUiKit.MakeButton("Tab_Basic", modal.transform, "1. KIT BÁSICO DE CIRCULAÇÃO (VESTIÁRIO · NR-06)", PraxisUiKit.ColCyan, Color.white, 15, () => SwitchTab(0));
            PraxisUiKit.SetRect(tab1Go, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-262, -90), new Vector2(512, 42));
            _tabBasicBtnBg = tab1Go.GetComponent<Image>();
            _tabBasicBtnTxt = tab1Go.GetComponentInChildren<Text>();

            var tab2Go = PraxisUiKit.MakeButton("Tab_Specific", modal.transform, "2. EPIs ESPECÍFICOS POR SETOR (NR-10 / 11 / 12 / CONAMA)", PraxisUiKit.ColCardAlt, PraxisUiKit.ColTextMuted, 15, () => SwitchTab(1));
            PraxisUiKit.SetRect(tab2Go, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(262, -90), new Vector2(512, 42));
            _tabSpecBtnBg = tab2Go.GetComponent<Image>();
            _tabSpecBtnTxt = tab2Go.GetComponentInChildren<Text>();

            // =========================================================================
            // ABA 1: KIT BÁSICO DE CIRCULAÇÃO (3x2 Cards + Checklist + Justificativa)
            // =========================================================================
            _tabBasicRoot = new GameObject("TabBasicRoot", typeof(RectTransform));
            _tabBasicRoot.transform.SetParent(modal.transform, false);
            PraxisUiKit.SetRect(_tabBasicRoot, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(0, -250));

            float cardW = 336f;
            float cardH = 178f;
            float gapX = 16f;
            float gapY = 12f;
            float startX = -cardW - gapX;
            float startY = -6f;

            for (int i = 0; i < Catalog.Length; i++)
            {
                int col = i % 3;
                int row = i / 3;
                int capturedIdx = i;
                var item = Catalog[i];

                var cardGo = PraxisUiKit.MakeRoundedPanel($"EpiCard_{i}", _tabBasicRoot.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: true);
                PraxisUiKit.SetRect(cardGo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2(startX + col * (cardW + gapX), startY - row * (cardH + gapY)), new Vector2(cardW, cardH));

                var borderImg = PraxisUiKit.AddBorderOutline(cardGo.transform, PraxisUiKit.ColBorder);
                cardGo.AddComponent<Button>().onClick.AddListener(() => ToggleItem(capturedIdx));

                _cardBgs[i] = cardGo.GetComponent<Image>();
                _cardBorders[i] = borderImg;

                var iconFrame = PraxisUiKit.MakeRoundedPanel("IconFrame", cardGo.transform, new Color(0.085f, 0.133f, 0.208f, 1f), useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(iconFrame, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(122, 122));

                var rawGo = new GameObject("IconTex", typeof(RectTransform), typeof(RawImage));
                rawGo.transform.SetParent(iconFrame.transform, false);
                PraxisUiKit.SetRect(rawGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-8, -8));
                var rawImg = rawGo.GetComponent<RawImage>();
                rawImg.raycastTarget = false;
                Texture2D loaded = Resources.Load<Texture2D>(item.IconResource);
                if (loaded != null) rawImg.texture = loaded;

                var tTitle = PraxisUiKit.MakeText("Name", cardGo.transform, item.Title, 16, FontStyle.Bold, PraxisUiKit.ColTextMain, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(tTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(146, -14), new Vector2(-158, 42));

                var tCa = PraxisUiKit.MakeText("CA", cardGo.transform, item.CaLine, 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(tCa.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(146, -60), new Vector2(-158, 22));

                var tDesc = PraxisUiKit.MakeText("Desc", cardGo.transform, item.Desc, 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(tDesc.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(146, -88), new Vector2(-158, 44));

                var badge = PraxisUiKit.MakeText("Badge", cardGo.transform, "CLIQUE PARA SELECIONAR", 12, FontStyle.Bold, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
                PraxisUiKit.SetRect(badge.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(146, 12), new Vector2(-158, 22));
                _cardBadges[i] = badge;
            }

            // Checklist NR-06
            var chkCard = PraxisUiKit.MakeRoundedPanel("SafetyChecklistCard", _tabBasicRoot.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(chkCard, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -384), new Vector2(1040, 128));
            PraxisUiKit.AddBorderOutline(chkCard.transform, new Color(0.96f, 0.64f, 0.08f, 0.45f));

            var chkTitle = PraxisUiKit.MakeText("ChkHdr", chkCard.transform, "CHECKLIST DE VERIFICAÇÃO DE SEGURANÇA (OBRIGATÓRIO ANTES DE LIBERAR A MÁQUINA):", 14, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(chkTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(16, -6), new Vector2(-32, 24));

            for (int c = 0; c < SafetyChecks.Length; c++)
            {
                int idx = c;
                var rowGo = new GameObject($"CheckRow_{c}", typeof(RectTransform), typeof(Image));
                rowGo.transform.SetParent(chkCard.transform, false);
                rowGo.GetComponent<Image>().color = new Color(0, 0, 0, 0.001f);
                PraxisUiKit.SetRect(rowGo, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -34 - c * 29), new Vector2(-24, 27));
                rowGo.AddComponent<Button>().onClick.AddListener(() => ToggleSafetyCheck(idx));

                var boxGo = PraxisUiKit.MakeRoundedPanel("Box", rowGo.transform, PraxisUiKit.ColInput, useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(boxGo, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(4, 0), new Vector2(22, 22));
                PraxisUiKit.AddBorderOutline(boxGo.transform, PraxisUiKit.ColBorder);
                _chkBoxes[c] = boxGo.GetComponent<Image>();
                _chkMarks[c] = PraxisUiKit.MakeText("Mark", boxGo.transform, "", 13, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

                var lbl = PraxisUiKit.MakeText("Lbl", rowGo.transform, SafetyChecks[c], 14, FontStyle.Normal, PraxisUiKit.ColTextMain, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(lbl.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(36, 0), new Vector2(-40, 0));
            }

            // Justificativa Técnica
            var lblJust = PraxisUiKit.MakeText("LblJust", _tabBasicRoot.transform, "Justificativa Técnica NR-06 / Hierarquia EPC -> EPI (obrigatória, mín. 15 caracteres):", 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lblJust.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -522), new Vector2(1040, 24));

            _inpJustificativa = PraxisUiKit.MakeInputField("InpJustificativa", _tabBasicRoot.transform, "", "Ex.: Priorizamos EPC na fonte; os 3 EPIs com CA válido protegem contra impacto, partículas e ruído > 85 dB.", 15);
            PraxisUiKit.SetRect(_inpJustificativa.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -550), new Vector2(1040, 42));

            // =========================================================================
            // ABA 2: EPIs ESPECÍFICOS POR SETOR / MÁQUINA (2x2 Cards HD)
            // =========================================================================
            _tabSpecificRoot = new GameObject("TabSpecificRoot", typeof(RectTransform));
            _tabSpecificRoot.transform.SetParent(modal.transform, false);
            PraxisUiKit.SetRect(_tabSpecificRoot, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(0, -250));

            _txtSpecIntro = PraxisUiKit.MakeText("SpecIntro", _tabSpecificRoot.transform,
                "Conclua primeiro o Kit Básico (Aba 1) para circular. Ao acessar áreas de risco específico, volte aqui e retire o EPI correspondente — ele aparece imediatamente vestido no seu avatar 3D!",
                14, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtSpecIntro.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(1040, 40));

            float sCardW = 510f;
            float sCardH = 252f;
            float sGapX = 20f;
            float sGapY = 18f;

            for (int i = 0; i < SectorEpiCatalog.SpecificItems.Length; i++)
            {
                int col = i % 2;
                int row = i / 2;
                int capturedIdx = i;
                var spec = SectorEpiCatalog.SpecificItems[i];

                var cardGo = PraxisUiKit.MakeRoundedPanel($"SpecCard_{i}", _tabSpecificRoot.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: true);
                PraxisUiKit.SetRect(cardGo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1),
                    new Vector2((col == 0 ? -1 : 1) * (sCardW * 0.5f + sGapX * 0.5f), -54f - row * (sCardH + sGapY)), new Vector2(sCardW, sCardH));

                _specCardBgs[i] = cardGo.GetComponent<Image>();
                _specCardBorders[i] = PraxisUiKit.AddBorderOutline(cardGo.transform, PraxisUiKit.ColBorder);

                // Ícone HD 156x156 à esquerda
                var iconFrame = PraxisUiKit.MakeRoundedPanel("SpecIconFrame", cardGo.transform, new Color(0.085f, 0.133f, 0.208f, 1f), useSmallRadius: true, raycast: false);
                PraxisUiKit.SetRect(iconFrame, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 12), new Vector2(156, 156));

                var rawGo = new GameObject("SpecIconTex", typeof(RectTransform), typeof(RawImage));
                rawGo.transform.SetParent(iconFrame.transform, false);
                PraxisUiKit.SetRect(rawGo, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-10, -10));
                var rawImg = rawGo.GetComponent<RawImage>();
                rawImg.raycastTarget = false;
                Texture2D loaded = Resources.Load<Texture2D>(spec.IconResource);
                if (loaded != null) rawImg.texture = loaded;

                // Dados técnicos à direita
                var tNorm = PraxisUiKit.MakeText("Norm", cardGo.transform, spec.NormTag, 12, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(tNorm.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(186, -16), new Vector2(-200, 20));

                var tTitle = PraxisUiKit.MakeText("Title", cardGo.transform, spec.Title, 17, FontStyle.Bold, PraxisUiKit.ColTextMain, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(tTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(186, -40), new Vector2(-200, 44));

                var tCa = PraxisUiKit.MakeText("CA", cardGo.transform, spec.CaLine, 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(tCa.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(186, -88), new Vector2(-200, 22));

                var tRisk = PraxisUiKit.MakeText("Risk", cardGo.transform, spec.RiskAndSectors, 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.UpperLeft);
                PraxisUiKit.SetRect(tRisk.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(186, -116), new Vector2(-200, 56));

                var tStatus = PraxisUiKit.MakeText("Status", cardGo.transform, "DISPONÍVEL NA GAVETA", 12, FontStyle.Bold, PraxisUiKit.ColTextMuted, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(tStatus.gameObject, new Vector2(0, 0), new Vector2(0.45f, 0), new Vector2(0, 0), new Vector2(18, 16), new Vector2(0, 32));
                _specStatusTxts[i] = tStatus;

                var btnEquip = PraxisUiKit.MakeButton($"BtnEquipSpec_{i}", cardGo.transform, "RETIRAR E VESTIR", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 14, () => ToggleSpecificEpi(capturedIdx));
                PraxisUiKit.SetRect(btnEquip, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 14), new Vector2(226, 38));
                _specActionBgs[i] = btnEquip.GetComponent<Image>();
                _specActionTxts[i] = btnEquip.GetComponentInChildren<Text>();
            }
            _tabSpecificRoot.SetActive(false);

            // =========================================================================
            // FEEDBACK BANNER + RODAPÉ DE AÇÕES (COMPARTILHADO)
            // =========================================================================
            _feedbackBox = PraxisUiKit.MakeRoundedPanel("FeedbackBox", modal.transform, new Color(0.28f, 0.12f, 0.14f, 0.96f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(_feedbackBox, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 74), new Vector2(1040, 48));
            _feedbackBg = _feedbackBox.GetComponent<Image>();
            _txtFeedback = PraxisUiKit.MakeText("TxtFeedback", _feedbackBox.transform, "", 14, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            PraxisUiKit.SetRect(_txtFeedback.gameObject, Vector2.zero, Vector2.one, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -6));
            _feedbackBox.SetActive(false);

            var bConfirm = PraxisUiKit.MakeButton("BtnLiberar", modal.transform, "TROCAR UNIFORME & RETIRAR KIT BÁSICO NR-06", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 16, OnPrimaryButtonClicked);
            PraxisUiKit.SetRect(bConfirm, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-190, 16), new Vector2(410, 46));
            _txtPrimaryBtn = bConfirm.GetComponentInChildren<Text>();

            _btnReturnShiftGo = PraxisUiKit.MakeButton("BtnDevolverTurno", modal.transform, "DEVOLVER EPIs (FIM DE TURNO)", PraxisUiKit.ColAmber, new Color(0.14f, 0.08f, 0.02f), 14, OnReturnAllEpisEndOfShift);
            PraxisUiKit.SetRect(_btnReturnShiftGo, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(158, 16), new Vector2(262, 46));
            _txtReturnShiftBtn = _btnReturnShiftGo.GetComponentInChildren<Text>();
            _btnReturnShiftGo.SetActive(false);

            var bClose = PraxisUiKit.MakeButton("BtnFechar", modal.transform, "Fechar [ESC]", PraxisUiKit.ColCardAlt, PraxisUiKit.ColTextMain, 15, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(382, 16), new Vector2(160, 46));

            _rootVeil.SetActive(false);
        }

        private void SwitchTab(int tabIdx)
        {
            _activeTab = tabIdx;
            IndustrialAudioEngine.PlayUiClick();
            RefreshAllVisuals();
        }

        private void OnPrimaryButtonClicked()
        {
            if (_activeTab == 0)
            {
                ValidateAndVendBasic();
            }
            else
            {
                Close();
            }
        }

        private void ToggleItem(int idx)
        {
            if (idx < 0 || idx >= _selected.Length) return;
            _selected[idx] = !_selected[idx];
            IndustrialAudioEngine.PlayUiClick();
            RefreshAllVisuals();
        }

        private void ToggleSafetyCheck(int idx)
        {
            if (idx < 0 || idx >= _checked.Length) return;
            _checked[idx] = !_checked[idx];
            IndustrialAudioEngine.PlayUiClick();
            RefreshAllVisuals();
        }

        private void ToggleSpecificEpi(int idx)
        {
            if (_runner == null || _runner.Session == null) return;
            if (idx < 0 || idx >= SectorEpiCatalog.SpecificItems.Length) return;

            var s = _runner.Session;
            if (!s.epiEquipado)
            {
                Reject("PRIMEIRO CONCLUA O KIT BÁSICO (ABA 1)! Você precisa vestir o uniforme e os 3 EPIs básicos de circulação antes de retirar EPIs específicos.", "Tentativa de retirar EPI específico antes do Kit Básico");
                _activeTab = 0;
                RefreshAllVisuals();
                return;
            }

            var spec = SectorEpiCatalog.SpecificItems[idx];
            bool currentlyEquipped = SectorEpiCatalog.HasSpecificEpi(s, spec.Key);
            bool nextState = !currentlyEquipped;

            SectorEpiCatalog.SetSpecificEpi(s, spec.Key, nextState);
            if (nextState && LastRecommendedSpecificKey == spec.Key) LastRecommendedSpecificKey = null;

            _runner.RecordAuditEvent(nextState ? "EPI_ESPECIFICO_RETIRADO" : "EPI_ESPECIFICO_DEVOLVIDO",
                $"{spec.Title} ({spec.CaLine}) {(nextState ? "vestido no avatar" : "devolvido ao Dispenser")}.");

            if (_player != null) _player.SyncEpiVisualsFromSession();
            if (_dispenser3D != null && nextState) _dispenser3D.TriggerApproved();
            IndustrialAudioEngine.PlayDispenserVend(true);

            SetFeedback(nextState
                ? $"EQUIPADO NO AVATAR 3D! {spec.Title} ({spec.CaLine}) liberado — setor desbloqueado!"
                : $"{spec.ShortName} devolvido à gaveta do Dispenser NR-06.", isSuccess: true);

            if (_player != null && nextState)
                _player.ShowToast($"EPI Específico vestido: {spec.Title} ({spec.CaLine})!", 5.5f);

            RefreshAllVisuals();
        }

        private void RefreshAllVisuals()
        {
            bool isBasicTab = _activeTab == 0;
            if (_tabBasicRoot != null) _tabBasicRoot.SetActive(isBasicTab);
            if (_tabSpecificRoot != null) _tabSpecificRoot.SetActive(!isBasicTab);

            if (_tabBasicBtnBg != null) _tabBasicBtnBg.color = isBasicTab ? new Color(0.08f, 0.44f, 0.64f, 1f) : PraxisUiKit.ColCardAlt;
            if (_tabBasicBtnTxt != null) _tabBasicBtnTxt.color = isBasicTab ? Color.white : PraxisUiKit.ColTextMuted;
            if (_tabSpecBtnBg != null) _tabSpecBtnBg.color = !isBasicTab ? new Color(0.08f, 0.44f, 0.64f, 1f) : PraxisUiKit.ColCardAlt;
            if (_tabSpecBtnTxt != null) _tabSpecBtnTxt.color = !isBasicTab ? Color.white : PraxisUiKit.ColTextMuted;

            // Aba 1: Kit Básico
            for (int i = 0; i < Catalog.Length; i++)
            {
                bool sel = _selected[i];
                if (_cardBgs[i] != null) _cardBgs[i].color = sel ? PraxisUiKit.ColCardSel : PraxisUiKit.ColCard;
                if (_cardBorders[i] != null) _cardBorders[i].color = sel ? PraxisUiKit.ColEmerald : PraxisUiKit.ColBorder;
                if (_cardBadges[i] != null)
                {
                    _cardBadges[i].text = sel ? "SELECIONADO NA VITRINE" : "CLIQUE PARA SELECIONAR";
                    _cardBadges[i].color = sel ? PraxisUiKit.ColEmerald : PraxisUiKit.ColTextMuted;
                }
            }
            for (int c = 0; c < _checked.Length; c++)
            {
                bool ok = _checked[c];
                if (_chkBoxes[c] != null) _chkBoxes[c].color = ok ? PraxisUiKit.ColEmeraldDark : PraxisUiKit.ColInput;
                if (_chkMarks[c] != null) _chkMarks[c].text = ok ? "OK" : "";
            }

            // Aba 2: EPIs Específicos
            bool basicDone = _runner != null && _runner.Session != null && _runner.Session.epiEquipado;
            if (_txtSpecIntro != null)
            {
                _txtSpecIntro.text = basicDone
                    ? "Kit Básico de Circulação ATIVO! Retire abaixo os EPIs específicos exigidos por cada setor/máquina — seu avatar veste cada item em 3D na hora!"
                    : "ATENÇÃO: Conclua primeiro o Kit Básico de Circulação na Aba 1 antes de retirar EPIs específicos de setor!";
                _txtSpecIntro.color = basicDone ? PraxisUiKit.ColTextMuted : PraxisUiKit.ColAmber;
            }

            for (int i = 0; i < SectorEpiCatalog.SpecificItems.Length; i++)
            {
                var spec = SectorEpiCatalog.SpecificItems[i];
                bool equipped = basicDone && SectorEpiCatalog.HasSpecificEpi(_runner.Session, spec.Key);
                bool recommended = !equipped && LastRecommendedSpecificKey == spec.Key;

                if (_specCardBgs[i] != null)
                    _specCardBgs[i].color = equipped ? PraxisUiKit.ColCardSel : (recommended ? new Color(0.24f, 0.19f, 0.08f, 0.96f) : PraxisUiKit.ColCard);
                if (_specCardBorders[i] != null)
                    _specCardBorders[i].color = equipped ? PraxisUiKit.ColEmerald : (recommended ? PraxisUiKit.ColAmber : PraxisUiKit.ColBorder);
                if (_specStatusTxts[i] != null)
                {
                    _specStatusTxts[i].text = equipped ? "VESTIDO NO AVATAR 3D" : (recommended ? "SOLICITADO PELO SETOR!" : "DISPONÍVEL NA GAVETA");
                    _specStatusTxts[i].color = equipped ? PraxisUiKit.ColEmerald : (recommended ? PraxisUiKit.ColAmber : PraxisUiKit.ColTextMuted);
                }
                if (_specActionBgs[i] != null)
                {
                    _specActionBgs[i].color = !basicDone
                        ? new Color(0.20f, 0.24f, 0.30f, 1f)
                        : (equipped ? new Color(0.18f, 0.30f, 0.42f, 1f) : (recommended ? PraxisUiKit.ColAmber : PraxisUiKit.ColEmerald));
                }
                if (_specActionTxts[i] != null)
                {
                    _specActionTxts[i].text = !basicDone ? "REQUER KIT BÁSICO" : (equipped ? "EQUIPADO (DEVOLVER)" : "RETIRAR E VESTIR");
                    _specActionTxts[i].color = !basicDone ? PraxisUiKit.ColTextMuted : (equipped ? Color.white : new Color(0.03f, 0.12f, 0.07f));
                }
            }

            if (_txtPrimaryBtn != null)
            {
                bool epiReturned = _runner != null && _runner.Session != null && SectorEpiCatalog.HasSpecificEpi(_runner.Session, SectorEpiCatalog.KeyEpiDevolvidoTurno);
                if (isBasicTab)
                {
                    _txtPrimaryBtn.text = !basicDone
                        ? "RETIRAR KIT BÁSICO NR-06"
                        : (epiReturned ? "RE-EQUIPAR KIT BÁSICO NR-06" : "KIT BÁSICO ATIVO (IR P/ ABA 2)");
                }
                else
                {
                    _txtPrimaryBtn.text = "CONCLUIR & VOLTAR À FÁBRICA";
                }
                if (_btnReturnShiftGo != null)
                {
                    _btnReturnShiftGo.SetActive(basicDone && !epiReturned);
                }
            }
        }

        private void OnReturnAllEpisEndOfShift()
        {
            if (_runner == null || _runner.Session == null) return;
            var s = _runner.Session;
            // Mantém s.epiEquipado = true (preserva nota C1 no .simlab v3!), marca devolução de fim de turno e recolhe todos os EPIs específicos!
            SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno, true);
            for (int i = 0; i < SectorEpiCatalog.SpecificItems.Length; i++)
                SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.SpecificItems[i].Key, false);
            SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido, true);

            _runner.RecordAuditEvent("FIM_TURNO_EPI_DEVOLVIDO", "Aprendiz devolveu todos os EPIs na Máquina Dispenser NR-06 ao encerrar o turno.");
            if (_player != null) _player.SyncEpiVisualsFromSession();
            if (_dispenser3D != null) _dispenser3D.TriggerRfidScanPulse();
            IndustrialAudioEngine.PlayDispenserVend(true);

            SetFeedback("EPIs DEVOLVIDOS NO DISPENSER! Agora passe nos Armários do Vestiário [E] para guardar o uniforme e vestir sua roupa civil!", isSuccess: true);
            if (_player != null)
                _player.ShowToast("EPIs devolvidos com sucesso! Volte ao Vestiário [E] nos armários para trocar o uniforme pela roupa civil e sair da fábrica!", 8.5f);
            RefreshAllVisuals();
        }

        private void ValidateAndVendBasic()
        {
            if (_runner == null || _runner.Session == null) return;

            bool anyTrap = false;
            string trapNames = "";
            int validCount = 0;
            for (int i = 0; i < Catalog.Length; i++)
            {
                if (!_selected[i]) continue;
                if (Catalog[i].IsValidEpi) validCount++;
                else
                {
                    anyTrap = true;
                    trapNames += (trapNames.Length > 0 ? ", " : "") + Catalog[i].Title;
                }
            }

            int checkCount = 0;
            for (int c = 0; c < _checked.Length; c++) if (_checked[c]) checkCount++;

            string just = _inpJustificativa != null && _inpJustificativa.text != null ? _inpJustificativa.text.Trim() : "";

            if (anyTrap)
            {
                Reject($"ITEM REPROVADO NR-06 ({trapNames})! Desmarque itens sem CA ou com CA vencido (ex.: Óculos Lente Riscada CA 09102 venceu em 03/2023)!", $"Item inválido/CA vencido selecionado: {trapNames}");
                return;
            }
            if (validCount < 3)
            {
                Reject($"SELEÇÃO INCOMPLETA ({validCount}/3)! Selecione os 3 EPIs com CA vigente: Botina CA 42108, Óculos CA 11268 e Protetor Auricular CA 14235.", $"Seleção incompleta ({validCount}/3 EPIs)");
                return;
            }
            if (checkCount < 3)
            {
                Reject($"CHECKLIST INCOMPLETO ({checkCount}/3)! Marque os 3 itens de verificação de segurança antes de liberar a gaveta.", $"Checklist de segurança incompleto ({checkCount}/3)");
                return;
            }
            if (just.Length < 15)
            {
                Reject("JUSTIFICATIVA MUITO CURTA! Escreva ao menos 15 caracteres relacionando EPC antes do EPI e proteção aos riscos da fábrica.", "Justificativa NR-06 curta (< 15 chars)");
                return;
            }

            // APROVADO! Troca roupa civil -> Uniforme + Botina Composite + Óculos 3D + Protetor Auricular 3D e abre Portão B1!
            var s = _runner.Session;
            s.epiEquipado = true;
            s.epiJustificativa = just;
            SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeyUniformeVestido, true);
            SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeyEpiDevolvidoTurno, false);
            PraxisVirtual.Core.CriteriaEvaluator.Evaluate(s);
            _runner.RecordAuditEvent("EPI_NR06_VALIDADO", $"Kit Básico NR-06 (Botina CA 42108, Óculos CA 11268, Protetor CA 14235) vestido no avatar + checklist 3/3. Justificativa: {just}");

            if (_player != null) _player.ApplyEpiVisual(true);
            if (_activeStation != null)
            {
                if (_activeStation.gateToUnlock != null)
                {
                    var sensorDoor = _activeStation.gateToUnlock.GetComponent<SensorSlidingDoor>();
                    if (sensorDoor == null) _activeStation.gateToUnlock.SetActive(false);
                }
                _activeStation.MarkVisualFixed();
            }
            if (_dispenser3D != null) _dispenser3D.TriggerApproved();
            IndustrialAudioEngine.PlayDispenserVend(true);

            SetFeedback("UNIFORME E KIT BÁSICO VESTIDOS! Portão B1 aberto! Volte na Aba 2 sempre que um setor/máquina exigir EPI específico (NR-10/11/12/CONAMA).", isSuccess: true);
            RefreshAllVisuals();
            if (_player != null)
                _player.ShowToast("Uniforme + Kit Básico NR-06 vestidos no avatar! Portão B1 aberto — volte ao Dispenser quando um setor exigir EPI específico!", 8.0f);
        }

        private void Reject(string uiMessage, string auditDetail)
        {
            if (_runner != null) _runner.RecordMissionError("Vestiario_NR06", auditDetail);
            if (_dispenser3D != null) _dispenser3D.TriggerRejected();
            IndustrialAudioEngine.PlayDispenserVend(false);
            SetFeedback(uiMessage, isSuccess: false);
        }

        private void SetFeedback(string msg, bool isSuccess)
        {
            if (_feedbackBox == null || _txtFeedback == null) return;
            bool show = !string.IsNullOrEmpty(msg);
            _feedbackBox.SetActive(show);
            if (!show) return;
            _txtFeedback.text = msg;
            if (_feedbackBg != null)
                _feedbackBg.color = isSuccess ? new Color(0.06f, 0.36f, 0.24f, 0.96f) : new Color(0.56f, 0.12f, 0.16f, 0.98f);
        }
    }
}
