using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Interface Industrial Moderna 100% uGUI Canvas (1920×1080 responsivo — zero IMGUI cinza legado!):
    /// - Tela de Login LGPD + Seletor de Encontro (ENC 01–17) + Seletor de Perfil do Avatar
    /// - Barra Superior Glassmorphism com KPIs coloridos (OEE, Gargalo, WIP/LeadTime, EPI, 5S, Blocos)
    /// - Tracker Retrátil de Missão do Encontro Atual (checkmarks ao vivo)
    /// - Minimapa 2D ao vivo [M] + Exportador PNG (Planta 2D Limpa T01 e Diagrama Espaguete ENC 03/04)
    /// - Drawer Analytics 4.0 [O] (OEE D×P×Q + Gráfico Yamazumi Takt 22s + Pareto 80/20 + CSV)
    /// - Painel Docente Protegido por PIN [Ctrl+Shift+P] (Crise ENC 16, Normalizar, Rodada, Teleporte, Velocidade)
    /// - Ajuda [H], Modo Cinema e Banner Toast/Prompt [E] sem nenhuma sobreposição!
    /// </summary>
    public sealed class MvpIndustrialHud : MonoBehaviour
    {
        public static bool IsUiBlockingMovement { get; private set; }

        public SimulationRunner runner;
        public MvpPlayerController player;
        public PraxisMinimapAndExporter minimapExporter;

        private const string TeacherPinA = "SENAI2027";
        private const string TeacherPinB = "DOCENTE";

        private static readonly string[] MissionKeys =
        {
            "B2_CONF_OP", "B2_POKAYOKE", "B3_ERGO", "B4_KANBAN",
            "B4_MILKRUN_SMED", "B4_RESIDUOS", "B5_LOTO", "B5_SMART40"
        };

        private static readonly (string Label, Vector3 Pos)[] SectorTeleports =
        {
            ("0. Área Externa · Portaria",       new Vector3(-12.35f, 0.08f, -29.2f)),
            ("1. Centro de Treinamento SENAI", new Vector3( -4.8f, 0.08f,  -7.25f)),
            ("2. Recepção SST & Vestiário",    new Vector3(-15.4f, 0.08f, -10.5f)),
            ("3. Manutenção & LOTO (G1)",      new Vector3(-31.5f, 0.08f,  -9.5f)),
            ("4. Sala Qualidade B2 (G1)",      new Vector3(  7.7f, 0.08f,  -7.8f)),
            ("5. Fluxo PV-400 (Fases A→B→C)", new Vector3(  0.5f, 0.08f,   1.0f)),
            ("6. CCO 4.0 · IA (G1)",           new Vector3( 14.5f, 0.08f, -14.5f)),
            ("7. Escada → PCP & Adm 2º Andar", new Vector3(-30.0f, 0.08f,  -3.75f)),
            ("8. Galpão 2 · Picking/Kanban",   new Vector3( 50.5f, 0.08f,  -6.5f)),
            ("9. Galpão 2 · Docas/Empilh.",    new Vector3( 93.5f, 0.08f,   6.5f)),
            ("10. Mezanino Adm (Fin/RH/Mkt)",  new Vector3(-37.1f, 3.12f,   1.2f)),
            ("11. Subestação Externa (Fundos)",new Vector3(-22.5f, 0.10f,  26.5f))
        };

        private static readonly (string Slug, string Name, string RoleNote, Color Body, Color Helmet)[] AvatarPresets =
        {
            ("op_azul",       "Operador Azul SENAI",     "Uniforme Azul Royal · Capacete Amarelo NR-06",   new Color(0.18f, 0.44f, 0.86f), new Color(0.96f, 0.78f, 0.10f)),
            ("sst_verde",     "Técnica SST Verde",       "Uniforme Verde SST · Capacete Verde CIPA",       new Color(0.16f, 0.62f, 0.38f), new Color(0.18f, 0.82f, 0.38f)),
            ("qual_branco",   "Analista Qualidade",      "Jaleco Branco / Cinza · Capacete Branco",        new Color(0.88f, 0.91f, 0.95f), new Color(0.95f, 0.96f, 0.98f)),
            ("prod_laranja",  "Líder Produção Laranja",  "Uniforme Laranja Alta Vis. · Capacete Azul",     new Color(0.92f, 0.46f, 0.12f), new Color(0.14f, 0.42f, 0.88f)),
            ("manut_grafite", "Técnico Manutenção",      "Uniforme Grafite Técnico · Capacete Vermelho",   new Color(0.32f, 0.36f, 0.44f), new Color(0.88f, 0.18f, 0.16f))
        };

        // Paleta Glassmorphism Industrial SENAI
        private static readonly Color ColBgDark    = new Color(0.045f, 0.070f, 0.125f, 0.92f);
        private static readonly Color ColCard      = new Color(0.080f, 0.120f, 0.195f, 0.95f);
        private static readonly Color ColCardAlt   = new Color(0.115f, 0.165f, 0.255f, 0.96f);
        private static readonly Color ColCyan      = new Color(0.133f, 0.827f, 0.933f, 1.0f);
        private static readonly Color ColEmerald   = new Color(0.063f, 0.725f, 0.506f, 1.0f);
        private static readonly Color ColAmber     = new Color(0.961f, 0.620f, 0.043f, 1.0f);
        private static readonly Color ColRose      = new Color(0.957f, 0.247f, 0.369f, 1.0f);
        private static readonly Color ColSlateText = new Color(0.68f, 0.76f, 0.86f, 1.0f);

        private Font _font;
        private Canvas _canvas;

        // Raízes dos módulos uGUI
        private GameObject _topBarRoot;
        private GameObject _cinemaBarRoot;
        private GameObject _trackerRoot;
        private GameObject _trackerBody;
        private GameObject _minimapRoot;
        private GameObject _toastRoot;
        private GameObject _promptRoot;
        private GameObject _footerRoot;
        private GameObject _loginRoot;
        private GameObject _analyticsRoot;
        private GameObject _teacherRoot;
        private GameObject _teacherLockBox;
        private GameObject _teacherControlsBox;
        private GameObject _helpRoot;

        // Textos dinâmicos
        private Text _txtBrandSub;
        private Text _txtTurno;
        private Text _txtOee;
        private Text _txtGargalo;
        private Text _txtWipLead;
        private Text _txtEpi;
        private Text _txtProgress;
        private Text _txtShiftBtn;
        private Text _txtRoundBtn;
        private Image _imgRoundBtn;
        private Text _txtAudioBtn;
        private Text _txtCamBtn;
        private Text _txtTrailBtn;
        private Text _txtTrackerTitle;
        private Text _txtTrackerList;
        private Text _txtToast;
        private Text _txtPrompt;
        private Text _txtFooter;

        // Login widgets
        private InputField _inpSquad;
        private Text _txtLoginUc;
        private Text _txtLoginUcBadge;
        private Text _txtLoginScenario;
        private Text _txtLoginHint;
        private Text _txtLoginAvatar;
        private Text _txtLoginAvatarNote;
        private Text _txtEnterBtnLabel;
        private Image _imgAvatarBodySwatch;
        private Image _imgAvatarHelmetSwatch;
        private Image _btnStartSenaiBg;
        private Image _btnStartSstBg;
        private int _selectedUcIdx;
        private int _selectedScenarioIdx;
        private int _selectedAvatarIdx;
        private bool _startInSenaiRoom = true;

        // Personalização do Avatar (Gênero + Tom de Pele + Cor do Cabelo)
        private bool _selectedIsFemale;
        private int _selectedSkinIdx;
        private int _selectedHairIdx = 1;
        private Image _btnGenderMaleBg;
        private Image _btnGenderFemaleBg;
        private readonly Image[] _skinBorders = new Image[4];
        private readonly Image[] _hairBorders = new Image[5];

        private static readonly (string Name, Color Tint, Color Swatch)[] SkinTones =
        {
            ("Claro",   new Color(1.00f, 0.98f, 0.96f), new Color(0.95f, 0.80f, 0.70f)),
            ("Pardo",   new Color(0.86f, 0.74f, 0.64f), new Color(0.80f, 0.60f, 0.45f)),
            ("Moreno",  new Color(0.68f, 0.54f, 0.44f), new Color(0.58f, 0.40f, 0.28f)),
            ("Negro",   new Color(0.46f, 0.35f, 0.28f), new Color(0.35f, 0.23f, 0.16f))
        };

        private static readonly (string Name, Color Col)[] HairColors =
        {
            ("Preto",    new Color(0.08f, 0.08f, 0.09f)),
            ("Castanho", new Color(0.24f, 0.14f, 0.08f)),
            ("Loiro",    new Color(0.76f, 0.60f, 0.28f)),
            ("Ruivo",    new Color(0.58f, 0.22f, 0.10f)),
            ("Grisalho", new Color(0.64f, 0.66f, 0.70f))
        };

        // Analytics widgets
        private Text _txtAnOee, _txtAnDisp, _txtAnPerf, _txtAnQual, _txtAnInstr;
        private RectTransform[] _yamBars = new RectTransform[3];
        private Image[] _yamImgs = new Image[3];
        private Text[] _yamLabels = new Text[3];
        private RectTransform[] _parBars = new RectTransform[5];
        private Text[] _parLabels = new Text[5];

        // Teacher Panel widgets
        private InputField _inpTeacherPin;
        private Text _txtTeacherFeedback;
        private Text _txtTeacherSpeed;
        private bool _teacherUnlocked;

        // Estado visual
        private bool _cinemaMode;
        private bool _trackerCollapsed;
        private bool _showMinimap = true;
        private float _uiRefreshTimer;

        private void Awake()
        {
            _font = PraxisUiKit.FontRegular;
            EnsureEventSystem();
        }

        private void Start()
        {
            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            if (player == null) player = FindFirstObjectByType<MvpPlayerController>();
            if (NpcDialogOverlay.Instance == null && FindFirstObjectByType<NpcDialogOverlay>() == null)
                gameObject.AddComponent<NpcDialogOverlay>();
            if (EpiDispenserModal.Instance == null && FindFirstObjectByType<EpiDispenserModal>() == null)
                gameObject.AddComponent<EpiDispenserModal>();
            if (MaintenancePcmModal.Instance == null && FindFirstObjectByType<MaintenancePcmModal>() == null)
                gameObject.AddComponent<MaintenancePcmModal>();
            if (InstrumentationLabModal.Instance == null && FindFirstObjectByType<InstrumentationLabModal>() == null)
                gameObject.AddComponent<InstrumentationLabModal>();
            if (InjectionMachineModal.Instance == null && FindFirstObjectByType<InjectionMachineModal>() == null)
                gameObject.AddComponent<InjectionMachineModal>();
            if (ProductionStationsModal.Instance == null && FindFirstObjectByType<ProductionStationsModal>() == null)
                gameObject.AddComponent<ProductionStationsModal>();
            if (minimapExporter == null)
            {
                minimapExporter = FindFirstObjectByType<PraxisMinimapAndExporter>();
                if (minimapExporter == null)
                {
                    minimapExporter = gameObject.AddComponent<PraxisMinimapAndExporter>();
                    minimapExporter.runner = runner;
                    minimapExporter.player = player;
                }
            }

            ApplyInitialScenarioFromWebUrl();
            BuildCompleteUi();
            ShowLoginOverlay(true);
        }

        private void ApplyInitialScenarioFromWebUrl()
        {
            if (!PraxisWebBridge.IsWebGlRuntime) return;
            string cen = PraxisWebBridge.GetQueryParam("cenario");
            string enc = PraxisWebBridge.GetQueryParam("enc");
            if (!string.IsNullOrWhiteSpace(cen))
            {
                for (int i = 0; i < SimulationRunner.OfficialScenarios.Length; i++)
                {
                    if (string.Equals(SimulationRunner.OfficialScenarios[i].Key, cen.Trim(), StringComparison.OrdinalIgnoreCase))
                    {
                        _selectedScenarioIdx = i;
                        return;
                    }
                }
            }
            if (!string.IsNullOrWhiteSpace(enc) && int.TryParse(enc.Trim(), out int encNum))
            {
                if (encNum >= 1 && encNum <= SimulationRunner.OfficialScenarios.Length)
                    _selectedScenarioIdx = encNum - 1;
            }
        }

        private void OnDestroy()
        {
            IsUiBlockingMovement = false;
        }

        private void Update()
        {
            ReadHotkeys();

            bool anyOverlay = (_loginRoot != null && _loginRoot.activeSelf)
                           || (_analyticsRoot != null && _analyticsRoot.activeSelf)
                           || (_teacherRoot != null && _teacherRoot.activeSelf)
                           || (_helpRoot != null && _helpRoot.activeSelf)
                           || NpcDialogOverlay.IsOpen
                           || EpiDispenserModal.IsOpen
                           || TrainingBriefingModal.IsOpen;
            IsUiBlockingMovement = anyOverlay;

            UpdateToastAndPrompt();

            _uiRefreshTimer += Time.unscaledDeltaTime;
            if (_uiRefreshTimer >= 0.25f)
            {
                _uiRefreshTimer = 0f;
                RefreshTelemetryUi();
                if (_analyticsRoot != null && _analyticsRoot.activeSelf) RefreshAnalyticsCharts();
            }
        }

        private void ReadHotkeys()
        {
            bool ctrl = false, shift = false;
            bool pDown = false, oDown = false, mDown = false, hDown = false, tDown = false, escDown = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                ctrl = kb.leftCtrlKey.isPressed || kb.rightCtrlKey.isPressed;
                shift = kb.leftShiftKey.isPressed || kb.rightShiftKey.isPressed;
                pDown = kb.pKey.wasPressedThisFrame;
                oDown = kb.oKey.wasPressedThisFrame;
                mDown = kb.mKey.wasPressedThisFrame;
                hDown = kb.hKey.wasPressedThisFrame;
                tDown = kb.tKey.wasPressedThisFrame;
                escDown = kb.escapeKey.wasPressedThisFrame;
            }
#else
            ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
            shift = Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift);
            pDown = Input.GetKeyDown(KeyCode.P);
            oDown = Input.GetKeyDown(KeyCode.O);
            mDown = Input.GetKeyDown(KeyCode.M);
            hDown = Input.GetKeyDown(KeyCode.H);
            tDown = Input.GetKeyDown(KeyCode.T);
            escDown = Input.GetKeyDown(KeyCode.Escape);
#endif
            // Ctrl + Shift + P abre Painel Docente protegido por PIN!
            if (ctrl && shift && pDown)
            {
                ToggleTeacherPanel();
                return;
            }

            // Não dispara atalhos de letra enquanto digita em campos de texto ou modal aberto
            if (MissionStationModal.IsAnyOpen || NpcDialogOverlay.IsOpen || EpiDispenserModal.IsOpen || TrainingBriefingModal.IsOpen || MaintenancePcmModal.IsAnyOpen || InstrumentationLabModal.IsAnyOpen || InjectionMachineModal.IsAnyOpen || ProductionStationsModal.IsAnyOpen || (_loginRoot != null && _loginRoot.activeSelf)) return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null
                && EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null)
                return;

            if (escDown)
            {
                if (_analyticsRoot != null && _analyticsRoot.activeSelf) _analyticsRoot.SetActive(false);
                else if (_teacherRoot != null && _teacherRoot.activeSelf) _teacherRoot.SetActive(false);
                else if (_helpRoot != null && _helpRoot.activeSelf) _helpRoot.SetActive(false);
                return;
            }

            if (oDown) ToggleAnalytics();
            if (mDown) ToggleMinimap();
            if (hDown) ToggleHelp();
            if (tDown && player != null)
            {
                bool on = player.ToggleSpaghettiTrail();
                if (_txtTrailBtn != null) _txtTrailBtn.text = on ? "Trilha: ON [T]" : "Trilha: OFF [T]";
            }
        }

        // =====================================================================
        // CONSTRUÇÃO COMPLETA DO CANVAS uGUI MODERNO (1920×1080 RESPONSIVO)
        // =====================================================================

        private static void EnsureEventSystem()
        {
            if (FindFirstObjectByType<EventSystem>() != null) return;
            var esGo = new GameObject("PraxisVirtual_EventSystem");
            esGo.AddComponent<EventSystem>();
#if ENABLE_INPUT_SYSTEM
            esGo.AddComponent<InputSystemUIInputModule>();
#else
            esGo.AddComponent<StandaloneInputModule>();
#endif
        }

        private void BuildCompleteUi()
        {
            var cGo = new GameObject("PraxisVirtual_Modern_uGUI_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 50;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            BuildTopBar(cGo.transform);
            BuildCinemaRestoreBar(cGo.transform);
            BuildMissionTracker(cGo.transform);
            BuildMinimapPanel(cGo.transform);
            BuildToastAndPromptAndFooter(cGo.transform);
            BuildAnalyticsDrawer(cGo.transform);
            BuildTeacherPanel(cGo.transform);
            BuildHelpOverlay(cGo.transform);
            BuildLoginOverlay(cGo.transform);
        }

        private void BuildTopBar(Transform root)
        {
            _topBarRoot = MakePanel("TopBar_HUD", root, ColBgDark);
            var rt = _topBarRoot.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0f, 1f);
            rt.anchorMax = new Vector2(1f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(0f, 68f);
            rt.anchoredPosition = Vector2.zero;

            // Linha ciano de destaque inferior
            var accent = MakePanel("AccentLine", _topBarRoot.transform, new Color(0.13f, 0.83f, 0.93f, 0.55f));
            var art = accent.GetComponent<RectTransform>();
            art.anchorMin = new Vector2(0f, 0f); art.anchorMax = new Vector2(1f, 0f);
            art.pivot = new Vector2(0.5f, 0f); art.sizeDelta = new Vector2(0f, 2f);

            // Marca SENAI/MSEP à esquerda
            var pill = PraxisUiKit.MakeRoundedPanel("Pill_SENAI", _topBarRoot.transform, new Color(0.06f, 0.52f, 0.36f, 1f), useSmallRadius: true, raycast: false);
            SetRect(pill, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(16, 0), new Vector2(138, 38));
            MakeText("Txt", pill.transform, "SENAI · MSEP", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);

            var brandSub = MakeText("BrandSub", _topBarRoot.transform, "Aprendiz_01 · ENC 01 · ANTES", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRect(brandSub.gameObject, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(164, 0), new Vector2(280, 44));
            _txtBrandSub = brandSub;

            // 6 KPI Cards limpos no centro (espaçados com nitidez para 1920x1080!)
            float kx = 454f;
            _txtTurno    = BuildKpiChip(_topBarRoot.transform, "TURNO",      "00:00",      kx,  86f, Color.white); kx +=  94f;
            _txtOee      = BuildKpiChip(_topBarRoot.transform, "OEE",        "74,6%",      kx,  98f, ColEmerald);  kx += 106f;
            _txtGargalo  = BuildKpiChip(_topBarRoot.transform, "GARGALO",    "Linha_B",    kx, 112f, ColAmber);    kx += 120f;
            _txtWipLead  = BuildKpiChip(_topBarRoot.transform, "WIP · LEAD", "14 pç·2,0m", kx, 134f, ColCyan);     kx += 142f;
            _txtEpi      = BuildKpiChip(_topBarRoot.transform, "EPI NR-06",  "SEM EPI",    kx, 126f, ColRose);     kx += 134f;
            _txtProgress = BuildKpiChip(_topBarRoot.transform, "5S · B1-B5", "0/8 · 0/9",  kx, 108f, Color.white);

            // Botões de ação à direita (incluindo controle oficial do aprendiz 'Ir p/ Depois' e botão 'Toque' p/ Celular/Tablet!)
            float rx = -12f;
            MakeActionBtn(_topBarRoot.transform, "[H]",      new Color(0.18f, 0.25f, 0.36f, 1f), rx,  42f, ToggleHelp); rx -= 48f;
            MakeActionBtn(_topBarRoot.transform, "Toque",    new Color(0.14f, 0.36f, 0.50f, 1f), rx,  66f, () =>
            {
                bool on = MobileTouchControlsHud.ToggleControls();
                if (player != null)
                    player.ShowToast(on ? "Controles de Toque (Celular/Tablet) ATIVADOS!" : "Controles de Toque ocultados.", 3.0f);
            }); rx -= 72f;
            MakeActionBtn(_topBarRoot.transform, "Cinema",   new Color(0.18f, 0.25f, 0.36f, 1f), rx,  70f, () => SetCinemaMode(true)); rx -= 76f;
            _txtCamBtn   = MakeActionBtn(_topBarRoot.transform, "1ª [V]",  new Color(0.18f, 0.25f, 0.36f, 1f), rx,  70f, () => { if (player != null) player.ToggleFirstPerson(); }); rx -= 76f;
            _txtAudioBtn = MakeActionBtn(_topBarRoot.transform, "Som: ON", new Color(0.18f, 0.25f, 0.36f, 1f), rx,  82f, () => IndustrialAudioEngine.ToggleMute()); rx -= 88f;
            MakeActionBtn(_topBarRoot.transform, "Mapa [M]", new Color(0.09f, 0.34f, 0.56f, 1f), rx,  88f, ToggleMinimap); rx -= 94f;
            MakeActionBtn(_topBarRoot.transform, "OEE [O]",  new Color(0.08f, 0.44f, 0.62f, 1f), rx,  80f, ToggleAnalytics); rx -= 86f;
            _txtShiftBtn = MakeActionBtn(_topBarRoot.transform, "Pausar",  new Color(0.07f, 0.54f, 0.38f, 1f), rx,  72f, ToggleShiftRun); rx -= 78f;
            var roundBtnGo = MakeButton("Btn_SwitchRound", _topBarRoot.transform, "Ir p/ Depois", new Color(0.72f, 0.44f, 0.05f, 1f), Color.white, 13, ToggleRoundStudent);
            SetRect(roundBtnGo, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(rx, 0), new Vector2(124f, 38f));
            _txtRoundBtn = roundBtnGo.GetComponentInChildren<Text>();
            _imgRoundBtn = roundBtnGo.GetComponent<Image>();
        }

        private Text BuildKpiChip(Transform parent, string label, string initVal, float x, float width, Color valCol)
        {
            var box = MakePanel($"KPI_{label}", parent, ColCard);
            SetRect(box, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(x, 0), new Vector2(width, 48));
            var lbl = MakeText("Lbl", box.transform, label, 11, FontStyle.Bold, ColSlateText, TextAnchor.UpperCenter);
            SetRect(lbl.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(0, 16));
            var val = MakeText("Val", box.transform, initVal, 16, FontStyle.Bold, valCol, TextAnchor.LowerCenter);
            SetRect(val.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 5), new Vector2(0, 24));
            return val;
        }

        private Text MakeActionBtn(Transform parent, string label, Color bg, float rightX, float width, Action onClick)
        {
            var btnGo = MakeButton($"Btn_{label}", parent, label, bg, Color.white, 14, onClick);
            SetRect(btnGo, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(rightX, 0), new Vector2(width, 38));
            return btnGo.GetComponentInChildren<Text>();
        }

        private void BuildCinemaRestoreBar(Transform root)
        {
            _cinemaBarRoot = MakePanel("Cinema_Restore", root, new Color(0f, 0f, 0f, 0f));
            SetRect(_cinemaBarRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-14, -14), new Vector2(260, 42));
            var b1 = MakeButton("Btn_ShowHud", _cinemaBarRoot.transform, "Mostrar HUD", ColCardAlt, ColCyan, 14, () => SetCinemaMode(false));
            SetRect(b1, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0), new Vector2(132, 36));
            var b2 = MakeButton("Btn_Sound", _cinemaBarRoot.transform, "Som", ColCard, Color.white, 14, () => IndustrialAudioEngine.ToggleMute());
            SetRect(b2, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-140, 0), new Vector2(80, 36));
            _cinemaBarRoot.SetActive(false);
        }

        private void BuildMissionTracker(Transform root)
        {
            _trackerRoot = MakePanel("MissionTracker", root, ColBgDark);
            SetRect(_trackerRoot, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-16, -78), new Vector2(360, 296));

            var hdr = MakePanel("Header", _trackerRoot.transform, ColCardAlt);
            SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 38));
            DraggableUiPanel.Attach(hdr, _trackerRoot.GetComponent<RectTransform>());
            _txtTrackerTitle = MakeText("Title", hdr.transform, "MISSÃO DO ENCONTRO (Arraste)", 13, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(_txtTrackerTitle.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(12, 0), new Vector2(-50, 0));

            var btnCol = MakeButton("Toggle", hdr.transform, "—", ColCard, Color.white, 14, () =>
            {
                _trackerCollapsed = !_trackerCollapsed;
                if (_trackerBody != null) _trackerBody.SetActive(!_trackerCollapsed);
                _trackerRoot.GetComponent<RectTransform>().sizeDelta = new Vector2(360, _trackerCollapsed ? 38 : 296);
            });
            SetRect(btnCol, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(28, 26));

            _trackerBody = MakePanel("Body", _trackerRoot.transform, new Color(0, 0, 0, 0));
            SetRect(_trackerBody, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -19), new Vector2(0, -38));

            _txtTrackerList = MakeText("List", _trackerBody.transform, "", 13, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _txtTrackerList.lineSpacing = 1.22f;
            SetRect(_txtTrackerList.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(-24, -92));

            var bErp = MakeButton("Btn_OpenPraxisErp", _trackerBody.transform, "Abrir PRAXIS ERP (Biblioteca & PDF AVA) ↗", new Color(0.06f, 0.44f, 0.74f, 1f), Color.white, 12, OpenPraxisErpForCurrentEncounter);
            SetRect(bErp, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(-20, 32));

            var bSim = MakeButton("Btn_ExportSimlab", _trackerBody.transform, "Exportar .simlab v3", new Color(0.06f, 0.52f, 0.36f, 1f), Color.white, 13, ExportSimlabQuick);
            SetRect(bSim, new Vector2(0, 0), new Vector2(0.54f, 0), new Vector2(0, 0), new Vector2(10, 10), new Vector2(-14, 32));

            var bLogin = MakeButton("Btn_ChangeEnc", _trackerBody.transform, "Trocar Encontro", ColCardAlt, ColCyan, 13, () => ShowLoginOverlay(true));
            SetRect(bLogin, new Vector2(0.54f, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-10, 10), new Vector2(-14, 32));
        }

        private void OpenPraxisErpForCurrentEncounter()
        {
            int encNum = 1;
            if (runner != null && runner.Session != null)
            {
                for (int i = 0; i < SimulationRunner.OfficialScenarios.Length; i++)
                {
                    if (SimulationRunner.OfficialScenarios[i].Key == runner.Session.cenarioAtivo)
                    {
                        encNum = i + 1;
                        break;
                    }
                }
            }
            string baseOrigin = "https://simuador.vercel.app";
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                if (!string.IsNullOrEmpty(Application.absoluteURL))
                {
                    var uri = new Uri(Application.absoluteURL);
                    baseOrigin = $"{uri.Scheme}://{uri.Authority}";
                }
            }
            catch { }
#endif
            string url = $"{baseOrigin}/erp.html?enc={encNum:00}";
            PraxisWebBridge.OpenUrl(url);
            IndustrialAudioEngine.PlayUiClick();
            if (player != null)
                player.ShowToast($"Abrindo PRAXIS ERP — Encontro {encNum:00} no navegador!", 4.5f);
        }

        private void BuildMinimapPanel(Transform root)
        {
            _minimapRoot = MakePanel("Minimap_2D_Box", root, ColBgDark);
            SetRect(_minimapRoot, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-16, 46), new Vector2(360, 232));

            var hdr = MakePanel("Head", _minimapRoot.transform, ColCardAlt);
            SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 30));
            var ht = MakeText("HT", hdr.transform, "COMPLEXO 2 GALPÕES · 146×44 m  [M]", 13, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(ht.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(10, 0), new Vector2(-20, 0));

            var rawGo = new GameObject("MapImage");
            rawGo.transform.SetParent(_minimapRoot.transform, false);
            var raw = rawGo.AddComponent<RawImage>();
            if (minimapExporter != null) raw.texture = minimapExporter.LiveTexture;
            SetRect(rawGo, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -36), new Vector2(342, 126));

            var leg = MakeText("Legend", _minimapRoot.transform, "Verde: Você · Ciano: Missão · Roxo: Chefia · Amarelo: Veículos", 11, FontStyle.Normal, ColSlateText, TextAnchor.MiddleCenter);
            SetRect(leg.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 38), new Vector2(-10, 20));

            var bPl = MakeButton("Btn_Planta2D", _minimapRoot.transform, "Planta 2D", ColCardAlt, Color.white, 11, () =>
            {
                if (minimapExporter == null) return;
                string f = minimapExporter.ExportCleanFloorPlanPng();
                IndustrialAudioEngine.PlayChime(true);
                if (player != null) player.ShowToast($"Planta 2D Limpa salva para Mapa de Riscos (T01):\n{f}", 7f);
            });
            SetRect(bPl, new Vector2(0, 0), new Vector2(0.33f, 0), new Vector2(0, 0), new Vector2(8, 6), new Vector2(-10, 28));

            var bTr = MakeButton("Btn_ToggleTrilha", _minimapRoot.transform, "Trilha: OFF [T]", new Color(0.18f, 0.25f, 0.36f, 1f), ColCyan, 11, () =>
            {
                if (player == null) return;
                bool on = player.ToggleSpaghettiTrail();
                if (_txtTrailBtn != null) _txtTrailBtn.text = on ? "Trilha: ON [T]" : "Trilha: OFF [T]";
            });
            SetRect(bTr, new Vector2(0.33f, 0), new Vector2(0.67f, 0), new Vector2(0.5f, 0), new Vector2(0, 6), new Vector2(-8, 28));
            _txtTrailBtn = bTr.GetComponentInChildren<Text>();

            var bSp = MakeButton("Btn_Espaguete", _minimapRoot.transform, "Espaguete PNG", new Color(0.08f, 0.44f, 0.62f, 1f), Color.white, 11, () =>
            {
                if (minimapExporter == null) return;
                string f = minimapExporter.ExportSpaghettiPng();
                IndustrialAudioEngine.PlayChime(true);
                if (player != null) player.ShowToast($"Diagrama Espaguete PNG exportado:\n{f}", 7f);
            });
            SetRect(bSp, new Vector2(0.67f, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-8, 6), new Vector2(-10, 28));
        }

        private void BuildToastAndPromptAndFooter(Transform root)
        {
            // Toast dedicado logo abaixo da Topbar — NUNCA encavala com texto de KPI nem menu!
            _toastRoot = MakePanel("Toast_Banner", root, new Color(0.05f, 0.14f, 0.22f, 0.95f));
            SetRect(_toastRoot, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-140, -76), new Vector2(760, 62));
            var tAcc = MakePanel("ToastAccent", _toastRoot.transform, ColEmerald);
            SetRect(tAcc, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, 0.5f), Vector2.zero, new Vector2(5, 0));
            _txtToast = MakeText("TxtToast", _toastRoot.transform, "", 16, FontStyle.Bold, new Color(0.90f, 0.98f, 0.95f), TextAnchor.MiddleCenter);
            SetRect(_txtToast.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(6, 0), new Vector2(-24, -8));
            _toastRoot.SetActive(false);

            // Prompt [E] limpo na base central
            _promptRoot = MakePanel("Prompt_Interact", root, new Color(0.05f, 0.08f, 0.14f, 0.94f));
            SetRect(_promptRoot, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 48), new Vector2(560, 48));
            var keyCap = MakePanel("KeyE", _promptRoot.transform, ColAmber);
            SetRect(keyCap, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(34, 34));
            MakeText("E", keyCap.transform, "E", 18, FontStyle.Bold, new Color(0.08f, 0.06f, 0.02f), TextAnchor.MiddleCenter);
            _txtPrompt = MakeText("TxtPrompt", _promptRoot.transform, "Interagir", 17, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRect(_txtPrompt.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(26, 0), new Vector2(-64, 0));
            _promptRoot.SetActive(false);

            // Rodapé fino de atalhos
            _footerRoot = MakePanel("Footer_Controls", root, new Color(0.04f, 0.06f, 0.11f, 0.88f));
            SetRect(_footerRoot, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(0, 32));
            _txtFooter = MakeText("TxtFooter", _footerRoot.transform,
                "WASD: Mover  ·  Arrastar Mouse (Esq/Dir) ou Q/R: Câmera  ·  E: Interagir  ·  V: 1ª/3ª Pessoa  ·  C: Mouse Livre  ·  O: Analytics OEE  ·  M: Mapa 2D  ·  H: Ajuda  ·  Ctrl+Shift+P: Docente",
                13, FontStyle.Normal, ColSlateText, TextAnchor.MiddleCenter);
        }

        private void BuildLoginOverlay(Transform root)
        {
            // Véu translúcido leve (0.58) deixando ver a Recepção SST 3D e o Avatar mudando ao vivo atrás do card!
            _loginRoot = MakePanel("Login_LGPD_Overlay", root, new Color(0.02f, 0.04f, 0.08f, 0.58f));
            StretchFull(_loginRoot);

            var card = PraxisUiKit.MakeRoundedPanel("Login_Card", _loginRoot.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(820, 796));
            PraxisUiKit.AddBorderOutline(card.transform, new Color(0.14f, 0.78f, 0.90f, 0.65f));

            var badgePill = PraxisUiKit.MakeRoundedPanel("BadgePill", card.transform, new Color(0.06f, 0.32f, 0.24f, 0.92f), useSmallRadius: true, raycast: false);
            SetRect(badgePill, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(490, 26));
            MakeText("Badge", badgePill.transform, "SENAI / SC JOINVILLE NORTE · PLATAFORMA MULTI-UC · MSEP & LGPD", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleCenter);

            var title = MakeText("Title", card.transform, "PraxisVirtual Pro — Fábrica-Escola & Centro SENAI", 25, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRect(title.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -48), new Vector2(-48, 34));

            // 1. Código LGPD do Aprendiz + Seletor Modular de Unidade Curricular (UC)
            var lSq = MakeText("LblSq", card.transform, "1. Código LGPD do Aprendiz:", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(lSq.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -90), new Vector2(240, 20));
            _inpSquad = MakeInputField("Inp_Aprendiz", card.transform, "Aprendiz_01", new Vector2(-240, -114), new Vector2(260, 42));

            var lUc = MakeText("LblUc", card.transform, "Unidade Curricular (Multi-UC SENAI):", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(lUc.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(316, -90), new Vector2(-356, 20));

            var ucBox = PraxisUiKit.MakeRoundedPanel("UcBox", card.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            SetRect(ucBox, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -114), new Vector2(464, 42));
            PraxisUiKit.AddBorderOutline(ucBox.transform, PraxisUiKit.ColBorder);
            var bUcP = MakeButton("PrevUc", ucBox.transform, "◀", ColCardAlt, ColCyan, 16, () => CycleUc(-1));
            SetRect(bUcP, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(6, 0), new Vector2(34, 30));
            var bUcN = MakeButton("NextUc", ucBox.transform, "▶", ColCardAlt, ColCyan, 16, () => CycleUc(1));
            SetRect(bUcN, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(34, 30));
            _txtLoginUc = MakeText("UcTitle", ucBox.transform, "", 13, FontStyle.Bold, Color.white, TextAnchor.UpperCenter);
            SetRect(_txtLoginUc.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -3), new Vector2(-88, 20));
            _txtLoginUcBadge = MakeText("UcBadge", ucBox.transform, "", 11, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.LowerCenter);
            SetRect(_txtLoginUcBadge.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 3), new Vector2(-88, 16));

            // 2. Seletor de Encontro / Cenário (ENC 01..20)
            var lSc = MakeText("LblSc", card.transform, "2. Encontro / Atividade da Aula (ENC 01 a ENC 20):", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(lSc.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -168), new Vector2(-80, 20));

            var scBox = PraxisUiKit.MakeRoundedPanel("ScenarioBox", card.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            SetRect(scBox, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -194), new Vector2(740, 88));
            PraxisUiKit.AddBorderOutline(scBox.transform, PraxisUiKit.ColBorder);

            var btnPrev = MakeButton("PrevSc", scBox.transform, "◀", ColCardAlt, ColCyan, 20, () => CycleScenario(-1));
            SetRect(btnPrev, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(44, 62));
            var btnNext = MakeButton("NextSc", scBox.transform, "▶", ColCardAlt, ColCyan, 20, () => CycleScenario(1));
            SetRect(btnNext, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(44, 62));

            _txtLoginScenario = MakeText("ScTitle", scBox.transform, "", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRect(_txtLoginScenario.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(-126, 26));
            _txtLoginHint = MakeText("ScHint", scBox.transform, "", 13, FontStyle.Normal, ColSlateText, TextAnchor.UpperCenter);
            SetRect(_txtLoginHint.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -14), new Vector2(-126, -38));

            // 3. Personalização do Avatar (Gênero + Tom de Pele + Cor do Cabelo ao vivo!)
            var lPers = MakeText("LblPers", card.transform, "3. Personalização do Avatar (Gênero, Tom de Pele e Cabelo):", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(lPers.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -294), new Vector2(-80, 20));

            var persBox = PraxisUiKit.MakeRoundedPanel("PersonalizeBox", card.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            SetRect(persBox, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -320), new Vector2(740, 130));
            PraxisUiKit.AddBorderOutline(persBox.transform, PraxisUiKit.ColBorder);

            // Linha A: Gênero (Masculino | Feminino)
            var lblGen = MakeText("LblGen", persBox.transform, "Gênero:", 14, FontStyle.Bold, ColSlateText, TextAnchor.MiddleLeft);
            SetRect(lblGen.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -12), new Vector2(88, 32));

            var bMale = MakeButton("Btn_Male", persBox.transform, "Masculino", ColCyan, Color.white, 15, () => SelectGender(false));
            SetRect(bMale, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(114, -12), new Vector2(150, 32));
            _btnGenderMaleBg = bMale.GetComponent<Image>();

            var bFem = MakeButton("Btn_Female", persBox.transform, "Feminino", ColCardAlt, Color.white, 15, () => SelectGender(true));
            SetRect(bFem, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(276, -12), new Vector2(150, 32));
            _btnGenderFemaleBg = bFem.GetComponent<Image>();

            // Linha B: Tom de Pele (4 swatches clicáveis)
            var lblSkin = MakeText("LblSkin", persBox.transform, "Pele:", 14, FontStyle.Bold, ColSlateText, TextAnchor.MiddleLeft);
            SetRect(lblSkin.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -52), new Vector2(88, 30));
            for (int si = 0; si < SkinTones.Length; si++)
            {
                int idx = si;
                var sw = PraxisUiKit.MakeRoundedPanel($"Skin_{si}", persBox.transform, SkinTones[si].Swatch, useSmallRadius: true, raycast: true);
                SetRect(sw, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(114 + si * 116, -52), new Vector2(106, 28));
                _skinBorders[si] = PraxisUiKit.AddBorderOutline(sw.transform, PraxisUiKit.ColBorder);
                sw.AddComponent<Button>().onClick.AddListener(() => SelectSkinTone(idx));
                var st = MakeText("Txt", sw.transform, SkinTones[si].Name, 13, FontStyle.Bold, si >= 2 ? Color.white : new Color(0.10f, 0.08f, 0.06f), TextAnchor.MiddleCenter);
                StretchFull(st.gameObject);
            }

            // Linha C: Cor do Cabelo (5 swatches clicáveis)
            var lblHair = MakeText("LblHair", persBox.transform, "Cabelo:", 14, FontStyle.Bold, ColSlateText, TextAnchor.MiddleLeft);
            SetRect(lblHair.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -90), new Vector2(88, 30));
            for (int hi = 0; hi < HairColors.Length; hi++)
            {
                int idx = hi;
                var sw = PraxisUiKit.MakeRoundedPanel($"Hair_{hi}", persBox.transform, HairColors[hi].Col, useSmallRadius: true, raycast: true);
                SetRect(sw, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(114 + hi * 112, -90), new Vector2(102, 28));
                _hairBorders[hi] = PraxisUiKit.AddBorderOutline(sw.transform, PraxisUiKit.ColBorder);
                sw.AddComponent<Button>().onClick.AddListener(() => SelectHairColor(idx));
                var ht = MakeText("Txt", sw.transform, HairColors[hi].Name, 13, FontStyle.Bold, (hi == 2 || hi == 4) ? new Color(0.08f, 0.08f, 0.10f) : Color.white, TextAnchor.MiddleCenter);
                StretchFull(ht.gameObject);
            }

            // 4. Seletor de Uniforme da Empresa (vestido ao se trocar no Vestiário!)
            var lAv = MakeText("LblAv", card.transform, "4. Uniforme da Empresa (vestido ao trocar de roupa no Vestiário):", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(lAv.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -462), new Vector2(-80, 20));

            var avBox = PraxisUiKit.MakeRoundedPanel("AvatarBox", card.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            SetRect(avBox, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -488), new Vector2(740, 62));
            PraxisUiKit.AddBorderOutline(avBox.transform, PraxisUiKit.ColBorder);

            var bAvP = MakeButton("PrevAv", avBox.transform, "◀", ColCardAlt, Color.white, 18, () => CycleAvatar(-1));
            SetRect(bAvP, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(12, 0), new Vector2(44, 42));
            var bAvN = MakeButton("NextAv", avBox.transform, "▶", ColCardAlt, Color.white, 18, () => CycleAvatar(1));
            SetRect(bAvN, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(44, 42));

            var helmSw = PraxisUiKit.MakeRoundedPanel("AvatarHelmSwatch", avBox.transform, AvatarPresets[0].Helmet, useSmallRadius: true, raycast: false);
            SetRect(helmSw, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(74, 13), new Vector2(36, 13));
            _imgAvatarHelmetSwatch = helmSw.GetComponent<Image>();

            var bodySw = PraxisUiKit.MakeRoundedPanel("AvatarBodySwatch", avBox.transform, AvatarPresets[0].Body, useSmallRadius: true, raycast: false);
            SetRect(bodySw, new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(0, 0.5f), new Vector2(74, -9), new Vector2(36, 24));
            _imgAvatarBodySwatch = bodySw.GetComponent<Image>();

            _txtLoginAvatar = MakeText("AvName", avBox.transform, AvatarPresets[0].Name, 15, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRect(_txtLoginAvatar.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(32, -6), new Vector2(-180, 22));
            _txtLoginAvatarNote = MakeText("AvNote", avBox.transform, AvatarPresets[0].RoleNote, 12, FontStyle.Normal, ColSlateText, TextAnchor.MiddleLeft);
            SetRect(_txtLoginAvatarNote.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(32, 6), new Vector2(-180, 20));

            // 5. Ponto de Partida: Centro de Treinamento SENAI (Aula Prof. Fabio) ou Recepção SST
            var lStart = MakeText("LblStart", card.transform, "5. Ponto de Partida na Fábrica-Escola:", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(lStart.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -562), new Vector2(-80, 20));

            var bStartSenai = MakeButton("Btn_StartSenai", card.transform, "Centro de Treinamento SENAI (Aula Prof. Fabio)", new Color(0.08f, 0.44f, 0.64f, 1f), Color.white, 14, () => SelectStartPoint(true));
            SetRect(bStartSenai, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(40, -588), new Vector2(362, 42));
            _btnStartSenaiBg = bStartSenai.GetComponent<Image>();

            var bStartSst = MakeButton("Btn_StartSst", card.transform, "Recepção SST & Vestiário (Ir direto à prática)", ColCardAlt, Color.white, 14, () => SelectStartPoint(false));
            SetRect(bStartSst, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-40, -588), new Vector2(362, 42));
            _btnStartSstBg = bStartSst.GetComponent<Image>();

            // Botão Principal ENTRAR
            var btnStart = MakeButton("Btn_EnterFactory", card.transform, "ENTRAR NO CENTRO DE TREINAMENTO SENAI  ▶", ColEmerald, new Color(0.02f, 0.14f, 0.08f), 17, ConfirmLoginAndEnter);
            SetRect(btnStart, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 24), new Vector2(520, 52));
            _txtEnterBtnLabel = btnStart.GetComponentInChildren<Text>();

            CycleUc(0);
            CycleScenario(0);
            CycleAvatar(0);
            SelectStartPoint(true);
            RefreshAppearanceButtons();
        }

        private void BuildAnalyticsDrawer(Transform root)
        {
            _analyticsRoot = MakePanel("Analytics_Drawer_Backdrop", root, new Color(0.02f, 0.04f, 0.08f, 0.78f));
            StretchFull(_analyticsRoot);

            var card = MakePanel("Analytics_Card", _analyticsRoot.transform, ColBgDark);
            SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(980, 660));

            var hdr = MakePanel("Hdr", card.transform, ColCardAlt);
            SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 50));
            var ht = MakeText("HT", hdr.transform, "ANALYTICS INDUSTRIAL 4.0  ·  OEE, YAMAZUMI (TAKT 22s) & PARETO 80/20", 17, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(ht.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(18, 0), new Vector2(-140, 0));
            var btnX = MakeButton("Close", hdr.transform, "Fechar [ESC]", ColCard, Color.white, 14, () => _analyticsRoot.SetActive(false));
            SetRect(btnX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(118, 34));

            // 4 KPI Cards Grandes
            _txtAnOee  = BuildBigAnCard(card.transform, "OEE GLOBAL",      -70f, -350f, ColEmerald);
            _txtAnDisp = BuildBigAnCard(card.transform, "DISPONIBILIDADE", -70f, -116f, ColCyan);
            _txtAnPerf = BuildBigAnCard(card.transform, "PERFORMANCE",     -70f,  116f, ColAmber);
            _txtAnQual = BuildBigAnCard(card.transform, "QUALIDADE",       -70f,  350f, Color.white);

            // Faixa de Instrumentação & Lei de Little
            var strip = MakePanel("InstrStrip", card.transform, ColCard);
            SetRect(strip, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -158), new Vector2(936, 40));
            _txtAnInstr = MakeText("TxtInstr", strip.transform, "", 14, FontStyle.Bold, new Color(0.84f, 0.94f, 1f), TextAnchor.MiddleCenter);

            // Esquerda: Yamazumi Takt 22s × Cycle Time
            var yamCard = MakePanel("Yamazumi_Card", card.transform, ColCard);
            SetRect(yamCard, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, -214), new Vector2(455, 366));
            var yHdr = MakeText("YTitle", yamCard.transform, "YAMAZUMI — CICLO DAS LINHAS vs TAKT (22,0 s)", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(yHdr.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(-24, 24));

            // Linha vermelha de Takt-Time (22 s em escala de 30 s -> 73%)
            var taktLine = MakePanel("TaktLine", yamCard.transform, ColRose);
            SetRect(taktLine, new Vector2(0, 0), new Vector2(0, 1), new Vector2(0.5f, 0.5f), new Vector2(22 + 390 * (22f / 30f), -10), new Vector2(3, -84));
            var taktLbl = MakeText("TaktLbl", yamCard.transform, "Takt 22s", 11, FontStyle.Bold, ColRose, TextAnchor.MiddleCenter);
            SetRect(taktLbl.gameObject, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0.5f, 1), new Vector2(22 + 390 * (22f / 30f), -42), new Vector2(68, 18));

            string[] lineNames = { "Linha A (Montagem)", "Linha B (Acabamento/SMED)", "Linha C (Expedição)" };
            for (int i = 0; i < 3; i++)
            {
                float yOff = -88f - i * 86f;
                var lbl = MakeText($"YL_{i}", yamCard.transform, lineNames[i], 14, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
                SetRect(lbl.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, yOff), new Vector2(-44, 22));
                _yamLabels[i] = lbl;

                var track = MakePanel($"YT_{i}", yamCard.transform, new Color(0.05f, 0.08f, 0.14f, 1f));
                SetRect(track, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(22, yOff - 28f), new Vector2(390, 32));
                var fill = MakePanel($"YF_{i}", track.transform, ColEmerald);
                var frt = fill.GetComponent<RectTransform>();
                frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(0, 1); frt.pivot = new Vector2(0, 0.5f);
                frt.anchoredPosition = Vector2.zero; frt.sizeDelta = new Vector2(180, 0);
                _yamBars[i] = frt;
                _yamImgs[i] = fill.GetComponent<Image>();
            }

            // Direita: Pareto 80/20 de Paradas Reais
            var parCard = MakePanel("Pareto_Card", card.transform, ColCard);
            SetRect(parCard, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-22, -214), new Vector2(455, 366));
            var pHdr = MakeText("PTitle", parCard.transform, "PARETO 80/20 — PARADAS ACUMULADAS (MOTOR DES)", 14, FontStyle.Bold, ColAmber, TextAnchor.MiddleLeft);
            SetRect(pHdr.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(-24, 24));

            for (int i = 0; i < 5; i++)
            {
                float yOff = -58f - i * 58f;
                var lbl = MakeText($"PL_{i}", parCard.transform, "-", 13, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
                SetRect(lbl.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, yOff), new Vector2(-36, 20));
                _parLabels[i] = lbl;

                var track = MakePanel($"PT_{i}", parCard.transform, new Color(0.05f, 0.08f, 0.14f, 1f));
                SetRect(track, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(18, yOff - 24f), new Vector2(416, 20));
                var fill = MakePanel($"PF_{i}", track.transform, i == 0 ? ColRose : (i == 1 ? ColAmber : ColCyan));
                var frt = fill.GetComponent<RectTransform>();
                frt.anchorMin = new Vector2(0, 0); frt.anchorMax = new Vector2(0, 1); frt.pivot = new Vector2(0, 0.5f);
                frt.anchoredPosition = Vector2.zero; frt.sizeDelta = new Vector2(4, 0);
                _parBars[i] = frt;
            }

            // Rodapé do Analytics: Exportar Telemetria CSV + Paradas CSV (T03/T04)
            var bCsv = MakeButton("Btn_ExportCsv", card.transform, "Exportar Telemetria_Turno.csv", ColEmerald, new Color(0.02f, 0.14f, 0.08f), 15, ExportTelemetryCsvQuick);
            SetRect(bCsv, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-228, 20), new Vector2(436, 42));

            var bPar = MakeButton("Btn_ExportParadasCsv", card.transform, "Exportar Paradas CSV (T03/T04)", new Color(0.10f, 0.44f, 0.66f, 1f), Color.white, 15, ExportParadasCsvQuick);
            SetRect(bPar, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(228, 20), new Vector2(436, 42));

            _analyticsRoot.SetActive(false);
        }

        private Text BuildBigAnCard(Transform parent, string title, float topY, float centerX, Color valCol)
        {
            var box = MakePanel($"An_{title}", parent, ColCard);
            SetRect(box, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(centerX, topY), new Vector2(218, 76));
            var t1 = MakeText("T", box.transform, title, 12, FontStyle.Bold, ColSlateText, TextAnchor.UpperCenter);
            SetRect(t1.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(0, 18));
            var v = MakeText("V", box.transform, "--%", 28, FontStyle.Bold, valCol, TextAnchor.LowerCenter);
            SetRect(v.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 10), new Vector2(0, 38));
            return v;
        }

        private void BuildTeacherPanel(Transform root)
        {
            _teacherRoot = MakePanel("Teacher_Panel_Backdrop", root, new Color(0.02f, 0.04f, 0.08f, 0.82f));
            StretchFull(_teacherRoot);

            var card = MakePanel("Teacher_Card", _teacherRoot.transform, ColBgDark);
            SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(760, 580));

            var hdr = MakePanel("Hdr", card.transform, new Color(0.45f, 0.12f, 0.18f, 1f));
            SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(0, 48));
            var ht = MakeText("HT", hdr.transform, "PAINEL DOCENTE PROTEGIDO  (Ctrl + Shift + P)  ·  GOVERNANÇA MSEP", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            SetRect(ht.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(16, 0), new Vector2(-130, 0));
            var btnX = MakeButton("CloseT", hdr.transform, "Fechar [ESC]", ColCard, Color.white, 14, () => _teacherRoot.SetActive(false));
            SetRect(btnX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(114, 32));

            // Tela de PIN
            _teacherLockBox = MakePanel("LockBox", card.transform, new Color(0, 0, 0, 0));
            SetRect(_teacherLockBox, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(-40, -60));
            var lt = MakeText("LT", _teacherLockBox.transform, "Digite a senha docente para liberar Injeção de Crise (ENC 16), Teleporte e Rodada:\n(Padrão: SENAI2027)", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleCenter);
            SetRect(lt.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(-40, 64));
            _inpTeacherPin = MakeInputField("Inp_Pin", _teacherLockBox.transform, "", new Vector2(0, -200), new Vector2(360, 44));
            _inpTeacherPin.contentType = InputField.ContentType.Password;
            var btnUnl = MakeButton("Btn_Unlock", _teacherLockBox.transform, "DESBLOQUEAR PAINEL DOCENTE", ColEmerald, new Color(0.02f, 0.14f, 0.08f), 16, TryUnlockTeacher);
            SetRect(btnUnl, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -264), new Vector2(360, 46));
            _txtTeacherFeedback = MakeText("TF", _teacherLockBox.transform, "", 14, FontStyle.Bold, ColAmber, TextAnchor.MiddleCenter);
            SetRect(_txtTeacherFeedback.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -326), new Vector2(-40, 32));

            // Controles Docentes desbloqueados
            _teacherControlsBox = MakePanel("ControlsBox", card.transform, new Color(0, 0, 0, 0));
            SetRect(_teacherControlsBox, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -24), new Vector2(-36, -64));

            var s1 = MakeText("S1", _teacherControlsBox.transform, "INJEÇÃO DE FALHAS & CONTROLE DA PLANTA (ENC 16):", 14, FontStyle.Bold, ColRose, TextAnchor.MiddleLeft);
            SetRect(s1.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(8, -10), new Vector2(-16, 22));

            PlaceGridBtn(_teacherControlsBox.transform, "Crise Total (3 Falhas)",     new Color(0.74f, 0.14f, 0.22f, 1f), 0, -40, 224, () => { if (runner != null) runner.InjectTeacherFailure(CrisisFailureType.TotalCrisis); IndustrialAudioEngine.PlayChime(false); if (player != null) player.ShowToast("CRISE TOTAL INJETADA PELO DOCENTE!"); });
            PlaceGridBtn(_teacherControlsBox.transform, "Falha Sensor Linha B",       new Color(0.58f, 0.24f, 0.12f, 1f), 1, -40, 224, () => { if (runner != null) runner.InjectTeacherFailure(CrisisFailureType.SensorLinhaB); IndustrialAudioEngine.PlayChime(false); });
            PlaceGridBtn(_teacherControlsBox.transform, "Atraso AGV Milk Run",        new Color(0.58f, 0.34f, 0.08f, 1f), 2, -40, 224, () => { if (runner != null) runner.InjectTeacherFailure(CrisisFailureType.MilkRunDelay); IndustrialAudioEngine.PlayChime(false); });

            PlaceGridBtn(_teacherControlsBox.transform, "Sobretemperatura NR-12",     new Color(0.58f, 0.16f, 0.26f, 1f), 0, -86, 224, () => { if (runner != null) runner.InjectTeacherFailure(CrisisFailureType.OvertempNr12); IndustrialAudioEngine.PlayChime(false); });
            PlaceGridBtn(_teacherControlsBox.transform, "Normalizar Planta (OK)",     new Color(0.06f, 0.52f, 0.36f, 1f), 1, -86, 224, () => { if (runner != null) runner.NormalizeFactory(); IndustrialAudioEngine.PlayChime(true); if (player != null) player.ShowToast("Planta normalizada pelo docente."); });
            PlaceGridBtn(_teacherControlsBox.transform, "Alternar Rodada Antes/Dep.", new Color(0.10f, 0.38f, 0.62f, 1f), 2, -86, 224, () =>
            {
                if (runner == null || runner.Session == null) return;
                string next = runner.Session.rodadaAtual == "Antes" ? "Depois" : "Antes";
                runner.SwitchRound(next);
                if (player != null) player.ShowToast($"Docente alterou Rodada para: {runner.Session.rodadaAtual}!");
            });

            var bSpd = MakeButton("Btn_Speed", _teacherControlsBox.transform, "Velocidade DES: 1x (Clique para 4x / 10x)", ColCardAlt, ColCyan, 14, () =>
            {
                if (runner == null) return;
                runner.timeScale = runner.timeScale < 3f ? 4f : (runner.timeScale < 8f ? 10f : 1f);
                if (_txtTeacherSpeed != null) _txtTeacherSpeed.text = $"Velocidade DES: {runner.timeScale:0}x (Clique para alternar)";
            });
            SetRect(bSpd, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -138), new Vector2(-16, 36));
            _txtTeacherSpeed = bSpd.GetComponentInChildren<Text>();

            var s2 = MakeText("S2", _teacherControlsBox.transform, "TELEPORTE RÁPIDO DOCENTE PARA DEMONSTRAÇÃO EM AULA (9 SETORES):", 14, FontStyle.Bold, ColCyan, TextAnchor.MiddleLeft);
            SetRect(s2.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(8, -190), new Vector2(-16, 22));

            for (int i = 0; i < SectorTeleports.Length; i++)
            {
                var sec = SectorTeleports[i];
                int col = i % 2;
                int row = i / 2;
                var tb = MakeButton($"TP_{i}", _teacherControlsBox.transform, sec.Label, ColCard, Color.white, 13, () =>
                {
                    if (player != null)
                    {
                        var cc = player.GetComponent<CharacterController>();
                        if (cc != null) cc.enabled = false;
                        player.transform.position = sec.Pos;
                        if (cc != null) cc.enabled = true;
                        player.ShowToast($"Teleporte Docente: {sec.Label}.");
                    }
                    _teacherRoot.SetActive(false);
                });
                SetRect(tb, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8 + col * 356, -216 - row * 40), new Vector2(342, 34));
            }

            _teacherControlsBox.SetActive(false);
            _teacherRoot.SetActive(false);
        }

        private void PlaceGridBtn(Transform parent, string label, Color bg, int col, float y, float w, Action onClick)
        {
            var b = MakeButton($"GB_{label}", parent, label, bg, Color.white, 13, onClick);
            SetRect(b, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(8 + col * (w + 12), y), new Vector2(w, 38));
        }

        private void BuildHelpOverlay(Transform root)
        {
            _helpRoot = MakePanel("Help_Overlay", root, new Color(0.02f, 0.04f, 0.08f, 0.80f));
            StretchFull(_helpRoot);
            var card = MakePanel("HelpCard", _helpRoot.transform, ColBgDark);
            SetRect(card, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680, 430));
            var ht = MakeText("HT", card.transform, "GUIA RÁPIDO DE CONTROLES — PRAXISVIRTUAL PRO (UNITY 6)", 18, FontStyle.Bold, ColCyan, TextAnchor.MiddleCenter);
            SetRect(ht.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -18), new Vector2(-30, 30));

            var body = MakeText("Body", card.transform,
                "• W / A / S / D ou Setas — Caminhar pelo galpão e subir a escada do 2º andar (PCP)\n" +
                "• Arrastar Mouse (botão esquerdo ou direito) ou Q / R — Girar câmera 360°\n" +
                "• Scroll do Mouse — Aproximar / afastar câmera\n" +
                "• V — Alternar entre 1ª Pessoa (olhos do aprendiz) e 3ª Pessoa Orbital\n" +
                "• C — Ativar/Desativar Mouse Livre 360° (aperte C ou ESC para soltar cursor)\n" +
                "• E — Interagir com Bancada EPI NR-06, Chefias, Estações B2–B5, Porta PCP e Empilhadeira\n" +
                "• Empilhadeira NR-11 (após EPIs): W/S Andar · A/D Virar · R/F Garfos · G Engatar Palete · B Buzina · E Descer\n" +
                "• O — Abrir Analytics 4.0 (OEE, Yamazumi Takt 22s, Pareto 80/20 e CSV)\n" +
                "• M — Mostrar/Ocultar Minimapa 2D (exportar Planta 2D Limpa e Espaguete PNG)\n" +
                "• Ctrl + Shift + P — Painel Docente Protegido (Crise ENC 16, Rodada e Teleporte)",
                15, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            body.lineSpacing = 1.35f;
            SetRect(body.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -6), new Vector2(-48, -110));

            var btn = MakeButton("CloseH", card.transform, "Entendi [ESC / H]", ColEmerald, new Color(0.02f, 0.14f, 0.08f), 15, () => _helpRoot.SetActive(false));
            SetRect(btn, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 18), new Vector2(210, 40));
            _helpRoot.SetActive(false);
        }

        // =====================================================================
        // ATUALIZAÇÃO EM TEMPO REAL & AÇÕES
        // =====================================================================

        private void RefreshTelemetryUi()
        {
            if (runner == null || runner.Session == null || runner.LatestSnapshot == null) return;
            var s = runner.Session;
            var snap = runner.LatestSnapshot;
            var meta = SimulationRunner.GetScenarioMeta(s.cenarioAtivo);

            int insp = s.obstaculosInspecionados.Values.Count(v => v);
            int corr = s.obstaculosCorrigidos.Values.Count(v => v);
            int mDone = MissionKeys.Count(k => s.missoesBlocos.TryGetValue(k, out var v) && v is bool b && b) + (s.epiEquipado ? 1 : 0);

            if (_txtBrandSub != null)
                _txtBrandSub.text = $"{s.equipe} · {(meta != null ? meta.EncCode : "ENC")} · {s.rodadaAtual.ToUpper()}";

            TimeSpan ts = TimeSpan.FromSeconds(Math.Max(0, s.tempoDecorridoSeg));
            if (_txtTurno != null) _txtTurno.text = $"{ts.Minutes:00}:{ts.Seconds:00}";

            if (_txtOee != null)
            {
                _txtOee.text = $"{snap.Oee.GlobalPct:0.0}%";
                _txtOee.color = snap.Oee.GlobalPct >= 80.0 ? ColEmerald : (snap.Oee.GlobalPct >= 65.0 ? ColAmber : ColRose);
            }
            if (_txtGargalo != null) _txtGargalo.text = snap.Gargalo;
            if (_txtWipLead != null) _txtWipLead.text = $"{snap.Little.Wip} pç · {snap.Little.LeadTimeMin:0.0}m";
            if (_txtEpi != null)
            {
                _txtEpi.text = SectorEpiCatalog.BuildEquippedSummary(s);
                int specCount = SectorEpiCatalog.CountEquippedSpecific(s);
                _txtEpi.color = !s.epiEquipado ? ColRose : (specCount > 0 ? ColCyan : ColEmerald);
            }
            if (_txtProgress != null) _txtProgress.text = $"{corr}/8 · {mDone}/9";
            if (_txtShiftBtn != null) _txtShiftBtn.text = s.rodadaStatus == "em_andamento" ? "Pausar" : "Iniciar";
            if (_txtRoundBtn != null)
            {
                bool isDepois = s.rodadaAtual == "Depois";
                _txtRoundBtn.text = isDepois ? "Rodada: Depois" : "Ir p/ Depois";
                if (_imgRoundBtn != null)
                    _imgRoundBtn.color = isDepois ? new Color(0.06f, 0.52f, 0.36f, 1f) : new Color(0.74f, 0.44f, 0.05f, 1f);
            }
            if (_txtAudioBtn != null) _txtAudioBtn.text = IndustrialAudioEngine.IsMuted ? "Som: OFF" : "Som: ON";
            if (_txtCamBtn != null && player != null) _txtCamBtn.text = player.firstPersonMode ? "3ª [V]" : "1ª [V]";

            // Atualiza Mission Tracker com checkmarks reais do encontro!
            if (_txtTrackerTitle != null && meta != null)
                _txtTrackerTitle.text = $"{meta.EncCode} · {meta.Key}";
            if (_txtTrackerList != null && meta != null)
            {
                string lines = "";
                for (int i = 0; i < meta.Objectives.Length; i++)
                {
                    bool ok = IsObjectiveDone(s, meta.Key, i, insp, corr);
                    lines += (ok ? "[OK] " : "[  ] ") + meta.Objectives[i] + "\n\n";
                }
                _txtTrackerList.text = lines.TrimEnd();
            }

            if (_txtFooter != null)
            {
                _txtFooter.text = ForkliftDrivable.ActiveDriver != null
                    ? "EMPILHADEIRA NR-11  ·  W/S: Andar/Ré  ·  A/D: Virar  ·  R/F: Garfos  ·  G: Engatar/Soltar Palete  ·  B: Buzina  ·  E / ESC: Descer"
                    : (GolfCartDrivable.ActiveDriver != null
                        ? "CARRINHO ELÉTRICO PRAXIS  ·  W/S: Acelerar/Ré  ·  A/D: Direção  ·  V: Câmera 1ª/3ª  ·  L: Faróis  ·  B: Buzina  ·  E / ESC: Descer"
                        : (PushCartInteractable.ActiveCart != null
                            ? $"EMPURRANDO {PushCartInteractable.ActiveCart.cartLabel.ToUpperInvariant()}  ·  WASD: Mover  ·  E / ESC: Soltar Carrinho"
                            : (SittableSeat.ActiveSeat != null
                                ? "SENTADO  ·  Arraste o Mouse ou Q/R: Girar Câmera  ·  WASD / E / ESC: Levantar"
                                : "WASD: Mover  ·  Mouse ou Q/R: Câmera  ·  E: Interagir / Carrinhos  ·  V: 1ª/3ª Pessoa  ·  T: Trilha Espaguete  ·  M: Mapa 2D  ·  O: OEE  ·  H: Ajuda")));
            }
        }

        private static bool IsObjectiveDone(SimSessionState s, string cen, int idx, int insp, int corr)
        {
            var mb = s.missoesBlocos;
            bool Has(string k) => mb.TryGetValue(k, out var v) && v is bool b && b;
            if (idx == 0 && (cen.StartsWith("B1_") || cen == "B2_CONF" || cen == "B2_RNC_MET" || cen == "S5A_LOTO")) return s.epiEquipado;
            if ((cen == "B1_5S" || cen == "B1_ANTES") && idx == 1) return insp >= 8;
            if (cen == "B1_DEPOIS" && idx == 0) return corr >= 8;
            if ((cen == "B2_CONF" || cen == "B2_RNC_MET") && idx == 1) return Has("B2_CONF_OP");
            if (cen == "B2_POKAYOKE" && idx == 1) return Has("B2_POKAYOKE");
            if (cen == "B3_ERGO" && idx == 0) return Has("B3_ERGO");
            if (cen == "S5A_LOTO" && idx == 1) return Has("B5_LOTO");
            if (cen == "B4_KANBAN" && idx == 0) return Has("B4_KANBAN");
            if (cen == "B4_SMED" && idx == 1) return Has("B4_MILKRUN_SMED");
            if (cen == "B4_RESIDUOS" && idx == 1) return Has("B4_RESIDUOS");
            if (cen == "B4_FECHAMENTO" && idx == 1) return Has("B4_KANBAN") && Has("B4_MILKRUN_SMED") && Has("B4_RESIDUOS");
            if (cen == "B5_SMART40" && idx == 1) return Has("B5_SMART40");
            if (cen == "B5_CRISE" && idx == 2) return Has("B5_CRISE");
            if ((cen == "B5_AUDIT" || cen == "B5_RECUP" || cen == "B5_BANCA") && idx == 0) return s.epiEquipado && corr >= 8 && Has("B5_LOTO") && Has("B3_ERGO");
            if ((cen == "B5_AUDIT" || cen == "B5_RECUP" || cen == "B5_BANCA") && idx == 1) return Has("B2_CONF_OP") && Has("B2_POKAYOKE") && Has("B4_KANBAN") && Has("B4_MILKRUN_SMED");
            if ((cen == "B5_AUDIT" || cen == "B5_RECUP" || cen == "B5_BANCA") && idx == 2) return Has("B4_RESIDUOS") && Has("B5_SMART40") && Has("B5_AUDIT");
            return false;
        }

        private void RefreshAnalyticsCharts()
        {
            if (runner == null || runner.LatestSnapshot == null) return;
            var snap = runner.LatestSnapshot;

            _txtAnOee.text  = $"{snap.Oee.GlobalPct:0.0}%";
            _txtAnOee.color = snap.Oee.GlobalPct >= 80.0 ? ColEmerald : (snap.Oee.GlobalPct >= 65.0 ? ColAmber : ColRose);
            _txtAnDisp.text = $"{snap.Oee.DisponibilidadePct:0.0}%";
            _txtAnPerf.text = $"{snap.Oee.PerformancePct:0.0}%";
            _txtAnQual.text = $"{snap.Oee.QualidadePct:0.0}%";
            _txtAnInstr.text =
                $"Pressão: {snap.Instrumentacao.PressaoBar:0.0} bar   |   Temp: {snap.Instrumentacao.TemperaturaC:0.0} °C   |   Nível: {snap.Instrumentacao.NivelPct:0}%   |   Setup Linha B: {snap.SmedLinhaBSeg} s   |   WIP: {snap.Little.Wip} pç   |   Lead Time: {snap.Little.LeadTimeMin:0.00} min";

            string[] ids = { "Linha_A", "Linha_B", "Linha_C" };
            for (int i = 0; i < 3; i++)
            {
                if (!snap.Lines.TryGetValue(ids[i], out var ln)) continue;
                float frac = Mathf.Clamp01((float)(ln.EffectiveCycleSec / 30.0));
                _yamBars[i].sizeDelta = new Vector2(Mathf.Max(14f, 390f * frac), 0f);
                bool overTakt = ln.EffectiveCycleSec > FactorySimEngine.TaktTimeSec;
                _yamImgs[i].color = ln.State == MachineState.DownFail ? ColRose : (overTakt ? ColAmber : ColEmerald);
                _yamLabels[i].text = $"{ln.Label}  —  Ciclo {ln.EffectiveCycleSec:0.0}s | OEE {ln.OeePct:0}% | {ln.State}";
            }

            var pareto = snap.Pareto;
            int pCount = pareto != null ? pareto.Count : 0;
            int maxSec = pCount > 0 ? Mathf.Max(1, pareto[0].Segundos) : 1;
            for (int i = 0; i < 5; i++)
            {
                if (i < pCount)
                {
                    var p = pareto[i];
                    _parLabels[i].text = $"{p.Categoria} — {p.Segundos} s ({p.Percentual:0.0}% | Acum: {p.AcumuladoPct:0.0}%)";
                    _parBars[i].sizeDelta = new Vector2(Mathf.Max(6f, 416f * (p.Segundos / (float)maxSec)), 0f);
                }
                else
                {
                    _parLabels[i].text = "-";
                    _parBars[i].sizeDelta = new Vector2(4f, 0f);
                }
            }
        }

        private void UpdateToastAndPrompt()
        {
            bool modalOpen = MissionStationModal.IsAnyOpen || NpcDialogOverlay.IsOpen || EpiDispenserModal.IsOpen || TrainingBriefingModal.IsOpen || MaintenancePcmModal.IsAnyOpen || InstrumentationLabModal.IsAnyOpen || InjectionMachineModal.IsAnyOpen || ProductionStationsModal.IsAnyOpen || IsUiBlockingMovement;

            bool showToast = !modalOpen && player != null && player.ToastTimer > 0f && !string.IsNullOrEmpty(player.LastToastMessage);
            if (_toastRoot != null)
            {
                _toastRoot.SetActive(showToast);
                if (showToast && _txtToast != null) _txtToast.text = player.LastToastMessage;
            }

            bool showPrompt = !modalOpen && ForkliftDrivable.ActiveDriver == null && GolfCartDrivable.ActiveDriver == null && SittableSeat.ActiveSeat == null && player != null && player.NearestInteractable != null;
            if (_promptRoot != null)
            {
                _promptRoot.SetActive(showPrompt);
                if (showPrompt && _txtPrompt != null)
                {
                    var ni = player.NearestInteractable;
                    string label = ni.displayLabel;
                    string mLine = ni.itemId == "Maquina_Injetora_SMED" ? "Linha_A"
                                 : ni.itemId == "Maquina_Portal_PokaYoke" ? "Linha_B"
                                 : ni.itemId == "Maquina_Robo_NR12" ? "Linha_C" : null;
                    var activeWo = MaintenancePcmModal.GetActiveWorkOrder(mLine);
                    if (activeWo != null)
                        label = $"EXECUTAR {activeWo.OrderCode} ({activeWo.Type.ToString().ToUpper()}) · Fazer Ajustes & Religar Máquina";
                    if (runner != null && runner.Session != null)
                    {
                        var req = SectorEpiCatalog.GetRequiredSpecificEpi(ni.kind, ni.itemId, runner.Session.rodadaAtual);
                        if (req != null && !SectorEpiCatalog.HasSpecificEpi(runner.Session, req.Key))
                            label += $"   |   REQUER: {req.ShortName} ({req.CaLine})";
                    }
                    _txtPrompt.text = label;
                }
            }
        }

        private void ShowLoginOverlay(bool show)
        {
            if (_loginRoot != null) _loginRoot.SetActive(show);
            // Oculta TopBar, Tracker, Minimapa e Rodapé enquanto o Login está aberto (tela limpa, sem poluição!)
            bool showHud = !show && !_cinemaMode;
            if (_topBarRoot != null) _topBarRoot.SetActive(showHud);
            if (_trackerRoot != null) _trackerRoot.SetActive(showHud);
            if (_minimapRoot != null) _minimapRoot.SetActive(showHud && _showMinimap);
            if (_footerRoot != null) _footerRoot.SetActive(showHud);
            if (_cinemaBarRoot != null) _cinemaBarRoot.SetActive(!show && _cinemaMode);
        }

        private void CycleUc(int delta)
        {
            var all = UcCurriculumCatalog.GetAll();
            if (all == null || all.Count == 0) return;
            _selectedUcIdx = (_selectedUcIdx + delta + all.Count) % all.Count;
            var uc = all[_selectedUcIdx];
            UcCurriculumCatalog.SelectUc(uc.UcId);
            if (_txtLoginUc != null) _txtLoginUc.text = $"{uc.UcName} ({uc.Workload})";
            if (_txtLoginUcBadge != null)
            {
                _txtLoginUcBadge.text = uc.StatusBadge;
                _txtLoginUcBadge.color = uc.IsActiveInSimulator ? PraxisUiKit.ColEmerald : ColAmber;
            }
            if (TrainingScreenController.Instance != null) TrainingScreenController.Instance.ShowSlide(0);
        }

        private void SelectStartPoint(bool senaiRoom)
        {
            _startInSenaiRoom = senaiRoom;
            if (_btnStartSenaiBg != null) _btnStartSenaiBg.color = senaiRoom ? new Color(0.08f, 0.44f, 0.64f, 1f) : ColCardAlt;
            if (_btnStartSstBg != null)   _btnStartSstBg.color   = !senaiRoom ? new Color(0.08f, 0.44f, 0.64f, 1f) : ColCardAlt;
            if (_txtEnterBtnLabel != null)
                _txtEnterBtnLabel.text = senaiRoom ? "ENTRAR NO CENTRO DE TREINAMENTO SENAI  ▶" : "ENTRAR NA RECEPÇÃO SST  ▶";
        }

        private void CycleScenario(int delta)
        {
            int n = SimulationRunner.OfficialScenarios.Length;
            _selectedScenarioIdx = (_selectedScenarioIdx + delta + n) % n;
            var meta = SimulationRunner.OfficialScenarios[_selectedScenarioIdx];
            if (_txtLoginScenario != null) _txtLoginScenario.text = $"{meta.EncCode}  ·  {meta.Title}  [{meta.Key}]";
            if (_txtLoginHint != null) _txtLoginHint.text = meta.ShortHint;
        }

        private void CycleAvatar(int delta)
        {
            int n = AvatarPresets.Length;
            _selectedAvatarIdx = (_selectedAvatarIdx + delta + n) % n;
            var preset = AvatarPresets[_selectedAvatarIdx];
            if (_txtLoginAvatar != null) _txtLoginAvatar.text = preset.Name;
            if (_txtLoginAvatarNote != null) _txtLoginAvatarNote.text = preset.RoleNote;
            if (_imgAvatarBodySwatch != null) _imgAvatarBodySwatch.color = preset.Body;
            if (_imgAvatarHelmetSwatch != null) _imgAvatarHelmetSwatch.color = preset.Helmet;
            if (player != null) player.ApplyAvatarTintPreset(preset.Body, preset.Helmet);
        }

        private void SelectGender(bool isFemale)
        {
            _selectedIsFemale = isFemale;
            IndustrialAudioEngine.PlayUiClick();
            RefreshAppearanceButtons();
        }

        private void SelectSkinTone(int idx)
        {
            _selectedSkinIdx = Mathf.Clamp(idx, 0, SkinTones.Length - 1);
            IndustrialAudioEngine.PlayUiClick();
            RefreshAppearanceButtons();
        }

        private void SelectHairColor(int idx)
        {
            _selectedHairIdx = Mathf.Clamp(idx, 0, HairColors.Length - 1);
            IndustrialAudioEngine.PlayUiClick();
            RefreshAppearanceButtons();
        }

        private void RefreshAppearanceButtons()
        {
            if (_btnGenderMaleBg != null) _btnGenderMaleBg.color = !_selectedIsFemale ? new Color(0.08f, 0.44f, 0.64f, 1f) : ColCardAlt;
            if (_btnGenderFemaleBg != null) _btnGenderFemaleBg.color = _selectedIsFemale ? new Color(0.08f, 0.44f, 0.64f, 1f) : ColCardAlt;
            for (int i = 0; i < _skinBorders.Length; i++)
                if (_skinBorders[i] != null) _skinBorders[i].color = i == _selectedSkinIdx ? ColEmerald : PraxisUiKit.ColBorder;
            for (int i = 0; i < _hairBorders.Length; i++)
                if (_hairBorders[i] != null) _hairBorders[i].color = i == _selectedHairIdx ? ColCyan : PraxisUiKit.ColBorder;
            if (player != null)
                player.ApplyAvatarAppearance(_selectedIsFemale, SkinTones[_selectedSkinIdx].Tint, HairColors[_selectedHairIdx].Name);
        }

        private void ConfirmLoginAndEnter()
        {
            var meta = SimulationRunner.OfficialScenarios[_selectedScenarioIdx];
            string learnerCode = _inpSquad != null && !string.IsNullOrWhiteSpace(_inpSquad.text) ? _inpSquad.text : "Aprendiz_01";
            var preset = AvatarPresets[_selectedAvatarIdx];

            // 1. Se estava dirigindo veículo ou empurrando carrinho, libera antes de resetar sessão!
            if (ForkliftDrivable.ActiveDriver != null) ForkliftDrivable.ActiveDriver.ExitForklift();
            if (GolfCartDrivable.ActiveDriver != null) GolfCartDrivable.ActiveDriver.ExitCart();
            if (PushCartInteractable.ActiveCart != null) PushCartInteractable.ActiveCart.ReleaseCart();

            // 2. Restaura estado visual 3D do mundo (portão B1, Dispenser EPI, 8 pontos 5S conforme o Encontro escolhido, marcadores e formulários)
            for (int i = 0; i < MvpInteractable.All.Count; i++)
                if (MvpInteractable.All[i] != null) MvpInteractable.All[i].ResetVisualState(meta.Key);
            if (MissionStationModal.Instance != null) MissionStationModal.Instance.ResetAllFormState();
            if (NpcDialogOverlay.Instance != null) NpcDialogOverlay.Instance.Close();
            if (TrainingBriefingModal.Instance != null) TrainingBriefingModal.Instance.ResetProgress();
            if (EpiDispenserModal.Instance != null) EpiDispenserModal.Instance.ResetState();
            if (MaintenancePcmModal.Instance != null) MaintenancePcmModal.Instance.Close();
            MaintenancePcmModal.ResetAllOrders();
            if (InstrumentationLabModal.Instance != null) InstrumentationLabModal.Instance.Close();
            InstrumentationLabModal.ResetLabState();
            if (InjectionMachineModal.Instance != null) InjectionMachineModal.Instance.Close();
            if (ProductionStationsModal.Instance != null) ProductionStationsModal.Instance.ResetState();
            if (TrainingScreenController.Instance != null) TrainingScreenController.Instance.ShowSlide(0);

            // 3. Configura nova sessão individual + Avatar (papeis internos padrão preservam compatibilidade .simlab v3!)
            if (runner != null)
            {
                runner.ConfigureSessionFromLogin(learnerCode, meta.Key, "");
                runner.SetAvatarAndRoles(preset.Slug, null);
            }

            if (player != null)
            {
                // Todos os encontros iniciam na Área Externa (Praça de Entrada PRAXIS / SENAI) olhando para a Marquise Principal!
                player.ResetToLockerRoomSpawn();
                player.ApplyAvatarAppearance(_selectedIsFemale, SkinTones[_selectedSkinIdx].Tint, HairColors[_selectedHairIdx].Name);
                player.ApplyAvatarTintPreset(preset.Body, preset.Helmet);
                bool isEnc1 = string.IsNullOrEmpty(meta.Key) || meta.Key == "B1_DIAG";
                if (isEnc1)
                {
                    var uc = UcCurriculumCatalog.GetActive();
                    player.ShowToast($"Bem-vindo à PRAXIS INDUSTRIAL · SENAI ({uc.UcName})! Entre pela porta principal à frente e siga à esquerda para o Centro SENAI (a porta da SST abre após a avaliação no tablet)!", 10.0f);
                }
                else
                {
                    player.ShowToast($"{meta.EncCode} iniciado! Entre pela recepção à frente — a partir do Encontro 2 todas as portas já estão liberadas para acesso direto!", 9.0f);
                }
            }
            if (minimapExporter != null) minimapExporter.ResetSpaghetti();
            IndustrialAudioEngine.PlayChime(true);
            ShowLoginOverlay(false);
        }

        private void ToggleRoundStudent()
        {
            if (runner == null || runner.Session == null) return;
            string cur = runner.Session.rodadaAtual;
            string next = cur == "Antes" ? "Depois" : "Antes";
            runner.SwitchRound(next);
            IndustrialAudioEngine.PlayChime(true);
            if (player != null)
            {
                int insp = runner.Session.obstaculosInspecionados.Values.Count(v => v);
                if (next == "Depois")
                    player.ShowToast($"RODADA DEPOIS ATIVA! Seus dados de 'Antes' ({insp}/8 insp. | {runner.Session.distanciaAntesM:0.0} m) foram preservados. Corrija os 8 desvios 5S!", 7.5f);
                else
                    player.ShowToast("Retornou para RODADA ANTES (modo diagnóstico sem aplicar correções 5S).", 5.0f);
            }
        }

        private void ToggleShiftRun()
        {
            if (runner == null || runner.Session == null) return;
            runner.Session.rodadaStatus = runner.Session.rodadaStatus == "em_andamento" ? "pausada" : "em_andamento";
        }

        private void ToggleAnalytics()
        {
            if (_analyticsRoot == null) return;
            bool next = !_analyticsRoot.activeSelf;
            _analyticsRoot.SetActive(next);
            if (next)
            {
                if (_teacherRoot != null) _teacherRoot.SetActive(false);
                if (_helpRoot != null) _helpRoot.SetActive(false);
                RefreshAnalyticsCharts();
            }
        }

        private void ToggleMinimap()
        {
            _showMinimap = !_showMinimap;
            if (_minimapRoot != null && !_cinemaMode) _minimapRoot.SetActive(_showMinimap);
        }

        private void ToggleHelp()
        {
            if (_helpRoot == null) return;
            bool next = !_helpRoot.activeSelf;
            _helpRoot.SetActive(next);
            if (next)
            {
                if (_analyticsRoot != null) _analyticsRoot.SetActive(false);
                if (_teacherRoot != null) _teacherRoot.SetActive(false);
            }
        }

        private void ToggleTeacherPanel()
        {
            if (_teacherRoot == null) return;
            bool next = !_teacherRoot.activeSelf;
            _teacherRoot.SetActive(next);
            if (next)
            {
                if (_analyticsRoot != null) _analyticsRoot.SetActive(false);
                if (_helpRoot != null) _helpRoot.SetActive(false);
                if (_teacherLockBox != null) _teacherLockBox.SetActive(!_teacherUnlocked);
                if (_teacherControlsBox != null) _teacherControlsBox.SetActive(_teacherUnlocked);
            }
        }

        private void TryUnlockTeacher()
        {
            string val = _inpTeacherPin != null ? _inpTeacherPin.text.Trim().ToUpperInvariant() : "";
            if (val == TeacherPinA || val == TeacherPinB)
            {
                _teacherUnlocked = true;
                if (_teacherLockBox != null) _teacherLockBox.SetActive(false);
                if (_teacherControlsBox != null) _teacherControlsBox.SetActive(true);
                IndustrialAudioEngine.PlayChime(true);
            }
            else
            {
                if (runner != null && runner.Session != null)
                {
                    runner.Session.tentativasChaveInvalidas++;
                    CriteriaEvaluator.Evaluate(runner.Session);
                    runner.RecordAuditEvent("PIN_DOCENTE_INVALIDO", $"Tentativa inválida #{runner.Session.tentativasChaveInvalidas} no Painel Docente.");
                }
                IndustrialAudioEngine.PlayChime(false);
                if (_txtTeacherFeedback != null) _txtTeacherFeedback.text = "Senha incorreta! Use a credencial docente oficial (SENAI2027).";
            }
        }

        private void SetCinemaMode(bool cinema)
        {
            _cinemaMode = cinema;
            if (_topBarRoot != null) _topBarRoot.SetActive(!cinema);
            if (_trackerRoot != null) _trackerRoot.SetActive(!cinema);
            if (_minimapRoot != null) _minimapRoot.SetActive(!cinema && _showMinimap);
            if (_footerRoot != null) _footerRoot.SetActive(!cinema);
            if (_cinemaBarRoot != null) _cinemaBarRoot.SetActive(cinema);
        }

        private void ExportSimlabQuick()
        {
            if (runner == null) return;
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string dir = Directory.Exists(desktop) ? desktop : Application.persistentDataPath;
            string tag = runner.Session != null ? runner.Session.cenarioAtivo : "UNITY";
            string path = runner.ExportSimlabToFolder(tag, dir);
            IndustrialAudioEngine.PlayChime(true);
            if (player != null) player.ShowToast($"Arquivo .simlab v3 SHA-256 salvo! Arraste no docente-auditoria.html:\n{path}", 8.5f);
        }

        private void ExportTelemetryCsvQuick()
        {
            if (runner == null || runner.Session == null) return;
            string safeTeam = SimlabSerializer.SanitizeFilePart(runner.Session.equipe);
            string safeCen = SimlabSerializer.SanitizeFilePart(runner.Session.cenarioAtivo, "TURNO");
            string csvPath = runner.ExportCsvToFolder(
                $"Telemetria_{safeTeam}_{safeCen}",
                SimlabSerializer.BuildTelemetryCsv(runner.Engine.GetHistory(), runner.Session.seed));
            IndustrialAudioEngine.PlayChime(true);
            if (player != null) player.ShowToast($"Telemetria CSV exportada:\n{csvPath}", 7.5f);
        }

        private void ExportParadasCsvQuick()
        {
            if (runner == null || runner.Session == null) return;
            string safeTeam = SimlabSerializer.SanitizeFilePart(runner.Session.equipe);
            string safeRound = SimlabSerializer.SanitizeFilePart(runner.Session.rodadaAtual, "Antes");
            string csvPath = runner.ExportCsvToFolder(
                $"Paradas_{safeRound}_{safeTeam}",
                SimlabSerializer.BuildParadasCsv(runner.Session, runner.Engine, runner.Session.rodadaAtual));
            IndustrialAudioEngine.PlayChime(true);
            if (player != null) player.ShowToast($"Planilha Paradas ({runner.Session.rodadaAtual}) CSV exportada (T03/T04):\n{csvPath}", 7.5f);
        }

        // =====================================================================
        // HELPERS uGUI (ZERO DEPENDÊNCIAS EXTERNAS, LAYOUT LIMPO)
        // =====================================================================

        private GameObject MakePanel(string name, Transform parent, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.GetComponent<Image>().color = col;
            return go;
        }

        private Text MakeText(string name, Transform parent, string text, int size, FontStyle style, Color col, TextAnchor align)
        {
            return PraxisUiKit.MakeText(name, parent, text, size, style, col, align);
        }

        private GameObject MakeButton(string name, Transform parent, string label, Color bg, Color txtCol, int fontSize, Action onClick)
        {
            return PraxisUiKit.MakeButton(name, parent, label, bg, txtCol, fontSize, onClick);
        }

        private InputField MakeInputField(string name, Transform parent, string initialText, Vector2 anchoredPos, Vector2 size)
        {
            var inp = PraxisUiKit.MakeInputField(name, parent, initialText, "Digite aqui...", 16);
            SetRect(inp.gameObject, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), anchoredPos, size);
            return inp;
        }

        private static void StretchFull(GameObject go)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(GameObject go, Vector2 aMin, Vector2 aMax, Vector2 pivot, Vector2 pos, Vector2 size)
        {
            var rt = go.GetComponent<RectTransform>();
            rt.anchorMin = aMin;
            rt.anchorMax = aMax;
            rt.pivot = pivot;
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
