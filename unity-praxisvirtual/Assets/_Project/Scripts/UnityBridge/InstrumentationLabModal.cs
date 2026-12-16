using System;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Modal uGUI moderno do Setor de INSTRUMENTAÇÃO INDUSTRIAL & CONTROLE DE PROCESSOS:
    /// - Modo 1 ([E] Bancadas de Calibração): Calibrador de Malha 4–20 mA (Transmissor de Pressão 0–10 bar / PT-100 0–300 °C)
    ///   com ajuste de Trim ZERO e Trim SPAN nos pontos 0%, 50% e 100% e emissão de Certificado de Calibração!
    /// - Modo 2 ([E] Planta Didática de Processos): Controle ao vivo da Malha PID (Nível %, Pressão bar, Abertura da Válvula MV %)
    ///   sincronizado em tempo real com o nível visual da coluna de água 3D do tanque transparente!
    /// </summary>
    public sealed class InstrumentationLabModal : MonoBehaviour
    {
        public static InstrumentationLabModal Instance { get; private set; }
        public static bool IsAnyOpen => Instance != null && Instance._isOpen;
        public static float LiveTankLevelPct { get; private set; } = 62f;
        public static float LivePressureBar { get; private set; } = 6.4f;
        public static bool IsPressureCalibrated { get; private set; }
        public static bool IsPt100Calibrated { get; private set; }

        // Referência opcional para a coluna de água 3D do tanque transparente da Planta Didática
        public Transform tankWaterColumn;
        public float tankWaterMaxHeight = 1.15f;

        private Canvas _canvas;
        private GameObject _rootVeil;
        private GameObject _calPanel;
        private GameObject _pidPanel;
        private Text _txtHeaderTitle;
        private Text _txtHeaderSub;
        private Text _txtCertBadge;

        // Estado Calibração 4–20 mA / PT-100
        private int _calInstrumentIdx; // 0 = Pressão 4-20 mA, 1 = PT-100
        private int _calTestPointIdx;  // 0 = 0%, 1 = 50%, 2 = 100%
        private float _pressZeroTrim = 0.36f;   // Descalibrado inicialmente em +0.36 mA!
        private float _pressSpanTrim = -0.28f;  // Descalibrado inicialmente em -0.28 mA!
        private float _ptZeroTrim = -2.4f;      // Descalibrado em -2.4 °C!
        private float _ptSpanTrim = 1.9f;       // Descalibrado em +1.9 °C!

        private readonly Image[] _instBtnImgs = new Image[2];
        private readonly Image[] _ptBtnImgs = new Image[3];
        private Text _txtCalRef;
        private Text _txtCalRead;
        private Text _txtCalError;
        private Text _txtCalTrimStatus;
        private Image _btnCertImg;
        private Text _btnCertTxt;

        // Estado Malha PID da Planta Didática
        private bool _pidAuto = true;
        private float _pidSetpointPct = 65f;
        private float _pidValveMvPct = 52f;
        private Text _txtPidPv;
        private Text _txtPidSp;
        private Text _txtPidMv;
        private Text _txtPidAlarm;
        private Image _pidModeAutoImg;
        private Image _pidModeManImg;
        private RectTransform _pidBarFill;

        private bool _isOpen;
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

        public static void ResetLabState()
        {
            LiveTankLevelPct = 62f;
            LivePressureBar = 6.4f;
            IsPressureCalibrated = false;
            IsPt100Calibrated = false;
            if (Instance != null)
            {
                Instance._pressZeroTrim = 0.36f;
                Instance._pressSpanTrim = -0.28f;
                Instance._ptZeroTrim = -2.4f;
                Instance._ptSpanTrim = 1.9f;
                Instance._pidAuto = true;
                Instance._pidSetpointPct = 65f;
                Instance._pidValveMvPct = 52f;
            }
        }

        private void Update()
        {
            // Simulação contínua suave da malha PID da Planta Didática (mesmo com modal fechado, mantendo o tanque 3D vivo!)
            float dt = Time.deltaTime;
            if (dt > 0f && dt < 0.2f)
            {
                float drainRate = 5.5f; // consumo constante da planta
                if (_pidAuto)
                {
                    float err = _pidSetpointPct - LiveTankLevelPct;
                    _pidValveMvPct = Mathf.Clamp(45f + err * 2.2f, 5f, 100f);
                }
                float inflow = (_pidValveMvPct / 100f) * 12.2f;
                LiveTankLevelPct = Mathf.Clamp(LiveTankLevelPct + (inflow - drainRate) * dt * 0.9f, 5f, 98f);
                LivePressureBar = Mathf.Lerp(LivePressureBar, 2.2f + (LiveTankLevelPct / 100f) * 6.8f, dt * 1.8f);

                if (tankWaterColumn != null)
                {
                    float h = Mathf.Max(0.06f, (LiveTankLevelPct / 100f) * tankWaterMaxHeight);
                    var s = tankWaterColumn.localScale;
                    tankWaterColumn.localScale = new Vector3(s.x, h * 0.5f, s.z);
                    var p = tankWaterColumn.localPosition;
                    tankWaterColumn.localPosition = new Vector3(p.x, 0.72f + h * 0.5f, p.z);
                }
            }

            if (_isOpen)
            {
                if (Input.GetKeyDown(KeyCode.Escape))
                {
                    Close();
                    return;
                }
                if (_pidPanel != null && _pidPanel.activeSelf)
                {
                    RefreshPidUi();
                }
            }
        }

        public void OpenCalibrationBench(MvpPlayerController player)
        {
            _activePlayer = player;
            _isOpen = true;
            if (_rootVeil != null) _rootVeil.SetActive(true);
            if (_calPanel != null) _calPanel.SetActive(true);
            if (_pidPanel != null) _pidPanel.SetActive(false);
            RefreshCalibrationUi();
            IndustrialAudioEngine.PlayUiClick();
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        public void OpenProcessPlantPid(MvpPlayerController player)
        {
            _activePlayer = player;
            _isOpen = true;
            if (_rootVeil != null) _rootVeil.SetActive(true);
            if (_calPanel != null) _calPanel.SetActive(false);
            if (_pidPanel != null) _pidPanel.SetActive(true);
            RefreshPidUi();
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
            var cGo = new GameObject("PraxisVirtual_InstrumentationLab_Canvas");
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

            _rootVeil = new GameObject("InstVeil", typeof(RectTransform), typeof(Image));
            _rootVeil.transform.SetParent(cGo.transform, false);
            PraxisUiKit.StretchFull(_rootVeil);
            _rootVeil.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.72f);

            var modal = PraxisUiKit.MakeRoundedPanel("InstModal", _rootVeil.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(modal, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1020f, 740f));
            PraxisUiKit.AddBorderOutline(modal.transform, new Color(0.14f, 0.76f, 0.94f, 0.78f));

            // Cabeçalho
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", modal.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -14), new Vector2(-28, 70));

            _txtHeaderTitle = PraxisUiKit.MakeText("Title", hdr.transform, "INSTRUMENTAÇÃO INDUSTRIAL · CALIBRAÇÃO 4–20 mA", 21, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtHeaderTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(18, -10), new Vector2(-240, 30));

            _txtHeaderSub = PraxisUiKit.MakeText("Sub", hdr.transform, "Ajuste Zero e Span do transmissor até zerar o desvio nos pontos de teste (0%, 50% e 100%).", 14, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtHeaderSub.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(18, 10), new Vector2(-120, 22));

            _txtCertBadge = PraxisUiKit.MakeText("CertBadge", hdr.transform, "CALIBRADOS: 0/2", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleRight);
            PraxisUiKit.SetRect(_txtCertBadge.gameObject, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-64, -12), new Vector2(210, 26));

            var bX = PraxisUiKit.MakeButton("BtnCloseX", hdr.transform, "X", new Color(0.36f, 0.14f, 0.18f, 1f), Color.white, 16, Close);
            PraxisUiKit.SetRect(bX, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-14, 0), new Vector2(38, 38));

            // =========================================================================
            // PAINEL 1: CALIBRAÇÃO DE TRANSMISSOR (4–20 mA / PT-100)
            // =========================================================================
            _calPanel = new GameObject("CalPanel", typeof(RectTransform));
            _calPanel.transform.SetParent(modal.transform, false);
            PraxisUiKit.SetRect(_calPanel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(-36, -110));

            string[] instNames = { "TRANSMISSOR DE PRESSÃO (0–10 bar · 4–20 mA)", "SENSOR TEMPERATURA PT-100 (0–300 °C · 4–20 mA)" };
            for (int i = 0; i < 2; i++)
            {
                int ii = i;
                var bi = PraxisUiKit.MakeButton($"BtnInst_{i}", _calPanel.transform, instNames[i], PraxisUiKit.ColCardAlt, Color.white, 14, () =>
                {
                    _calInstrumentIdx = ii;
                    IndustrialAudioEngine.PlayUiClick();
                    RefreshCalibrationUi();
                });
                PraxisUiKit.SetRect(bi, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(i * 498f, -10f), new Vector2(486f, 42f));
                _instBtnImgs[i] = bi.GetComponent<Image>();
            }

            // Seleção do ponto de teste (0% / 50% / 100%)
            var lblPt = PraxisUiKit.MakeText("LblPt", _calPanel.transform, "1. PONTO DE REFERÊNCIA NA BOMBA / FORNO PADRÃO:", 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lblPt.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(4, -64), new Vector2(0, 26));

            string[] ptLabels = { "0% (ZERO · 4,00 mA)", "50% (MEIO · 12,00 mA)", "100% (SPAN · 20,00 mA)" };
            for (int p = 0; p < 3; p++)
            {
                int pi = p;
                var bp = PraxisUiKit.MakeButton($"BtnPt_{p}", _calPanel.transform, ptLabels[p], PraxisUiKit.ColCardAlt, Color.white, 14, () =>
                {
                    _calTestPointIdx = pi;
                    IndustrialAudioEngine.PlayUiClick();
                    RefreshCalibrationUi();
                });
                PraxisUiKit.SetRect(bp, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(p * 332f, -94f), new Vector2(318f, 40f));
                _ptBtnImgs[p] = bp.GetComponent<Image>();
            }

            // Display Digital do Calibrador de Malha
            var disp = PraxisUiKit.MakeRoundedPanel("DisplayCal", _calPanel.transform, new Color(0.03f, 0.08f, 0.14f, 1f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(disp, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -150f), new Vector2(0, 178f));
            PraxisUiKit.AddBorderOutline(disp.transform, new Color(0.14f, 0.76f, 0.94f, 0.55f));

            _txtCalRef = PraxisUiKit.MakeText("CalRef", disp.transform, "", 20, FontStyle.Bold, new Color(0.76f, 0.92f, 1f), TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtCalRef.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(22, -16), new Vector2(-44, 34));

            _txtCalRead = PraxisUiKit.MakeText("CalRead", disp.transform, "", 32, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtCalRead.gameObject, new Vector2(0, 0.5f), new Vector2(1, 0.5f), new Vector2(0, 0.5f), new Vector2(22, 4), new Vector2(-44, 48));

            _txtCalError = PraxisUiKit.MakeText("CalErr", disp.transform, "", 17, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtCalError.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(22, 18), new Vector2(-44, 36));

            // Controles de Trim ZERO e Trim SPAN
            var lblTrim = PraxisUiKit.MakeText("LblTrim", _calPanel.transform, "2. AJUSTE FINO DO TRANSMISSOR (TRIM ZERO & TRIM SPAN):", 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(lblTrim.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(4, -344), new Vector2(0, 26));

            AddTrimButton(_calPanel.transform, "ZERO --",  0,   -376, () => AdjustTrim(isZero: true,  delta: -0.06f));
            AddTrimButton(_calPanel.transform, "ZERO -",   120, -376, () => AdjustTrim(isZero: true,  delta: -0.02f));
            AddTrimButton(_calPanel.transform, "ZERO +",   240, -376, () => AdjustTrim(isZero: true,  delta:  0.02f));
            AddTrimButton(_calPanel.transform, "ZERO ++",  360, -376, () => AdjustTrim(isZero: true,  delta:  0.06f));

            AddTrimButton(_calPanel.transform, "SPAN --",  516, -376, () => AdjustTrim(isZero: false, delta: -0.06f));
            AddTrimButton(_calPanel.transform, "SPAN -",   636, -376, () => AdjustTrim(isZero: false, delta: -0.02f));
            AddTrimButton(_calPanel.transform, "SPAN +",   756, -376, () => AdjustTrim(isZero: false, delta:  0.02f));
            AddTrimButton(_calPanel.transform, "SPAN ++",  876, -376, () => AdjustTrim(isZero: false, delta:  0.06f));

            _txtCalTrimStatus = PraxisUiKit.MakeText("TrimStatus", _calPanel.transform, "", 15, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtCalTrimStatus.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(8, -434), new Vector2(-16, 48));

            var bCert = PraxisUiKit.MakeButton("BtnCert", _calPanel.transform, "VALIDAR & EMITIR CERTIFICADO DE CALIBRAÇÃO", PraxisUiKit.ColEmerald, Color.white, 16, OnEmitCalibrationCert);
            PraxisUiKit.SetRect(bCert, new Vector2(0, 0), new Vector2(0.72f, 0), new Vector2(0, 0), new Vector2(0, 8), new Vector2(-12, 52));
            _btnCertImg = bCert.GetComponent<Image>();
            _btnCertTxt = bCert.GetComponentInChildren<Text>();

            var bCloseCal = PraxisUiKit.MakeButton("BtnCloseCal", _calPanel.transform, "Fechar [ESC]", PraxisUiKit.ColCardAlt, Color.white, 14, Close);
            PraxisUiKit.SetRect(bCloseCal, new Vector2(0.72f, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 8), new Vector2(-12, 52));

            // =========================================================================
            // PAINEL 2: MALHA PID — PLANTA DIDÁTICA DE PROCESSOS (AO VIVO NO TANQUE 3D!)
            // =========================================================================
            _pidPanel = new GameObject("PidPanel", typeof(RectTransform));
            _pidPanel.transform.SetParent(modal.transform, false);
            PraxisUiKit.SetRect(_pidPanel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -40), new Vector2(-36, -110));

            var bAuto = PraxisUiKit.MakeButton("BtnPidAuto", _pidPanel.transform, "MODO AUTOMÁTICO (CONTROLADOR PID)", new Color(0.08f, 0.50f, 0.72f), Color.white, 15, () =>
            {
                _pidAuto = true;
                IndustrialAudioEngine.PlayUiClick();
                RefreshPidUi();
            });
            PraxisUiKit.SetRect(bAuto, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -10), new Vector2(486, 44));
            _pidModeAutoImg = bAuto.GetComponent<Image>();

            var bMan = PraxisUiKit.MakeButton("BtnPidMan", _pidPanel.transform, "MODO MANUAL (ABERTURA DIRETA DA VÁLVULA)", PraxisUiKit.ColCardAlt, Color.white, 15, () =>
            {
                _pidAuto = false;
                IndustrialAudioEngine.PlayUiClick();
                RefreshPidUi();
            });
            PraxisUiKit.SetRect(bMan, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(498, -10), new Vector2(486, 44));
            _pidModeManImg = bMan.GetComponent<Image>();

            var pidCard = PraxisUiKit.MakeRoundedPanel("PidCard", _pidPanel.transform, new Color(0.03f, 0.08f, 0.14f, 1f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(pidCard, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(0, 260));
            PraxisUiKit.AddBorderOutline(pidCard.transform, new Color(0.14f, 0.76f, 0.94f, 0.55f));

            _txtPidPv = PraxisUiKit.MakeText("PidPv", pidCard.transform, "", 28, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtPidPv.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -18), new Vector2(-48, 42));

            _txtPidSp = PraxisUiKit.MakeText("PidSp", pidCard.transform, "", 20, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtPidSp.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -68), new Vector2(-48, 32));

            _txtPidMv = PraxisUiKit.MakeText("PidMv", pidCard.transform, "", 20, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtPidMv.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -106), new Vector2(-48, 32));

            _txtPidAlarm = PraxisUiKit.MakeText("PidAlarm", pidCard.transform, "", 16, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtPidAlarm.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(24, -148), new Vector2(-48, 30));

            // Barra gráfica ao vivo do nível do tanque
            var barBg = PraxisUiKit.MakeRoundedPanel("BarBg", pidCard.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(barBg, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 22), new Vector2(-48, 36));
            var barFillGo = PraxisUiKit.MakeRoundedPanel("BarFill", barBg.transform, new Color(0.10f, 0.62f, 0.92f, 1f), useSmallRadius: true, raycast: false);
            _pidBarFill = barFillGo.GetComponent<RectTransform>();
            _pidBarFill.anchorMin = new Vector2(0, 0);
            _pidBarFill.anchorMax = new Vector2(0.6f, 1);
            _pidBarFill.offsetMin = Vector2.zero;
            _pidBarFill.offsetMax = Vector2.zero;

            // Botões de ajuste Setpoint (SP) e Válvula Manual (MV)
            AddTrimButton(_pidPanel.transform, "SP -10%",   0,   -354, () => { _pidSetpointPct = Mathf.Clamp(_pidSetpointPct - 10f, 15f, 90f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });
            AddTrimButton(_pidPanel.transform, "SP -5%",    120, -354, () => { _pidSetpointPct = Mathf.Clamp(_pidSetpointPct - 5f,  15f, 90f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });
            AddTrimButton(_pidPanel.transform, "SP +5%",    240, -354, () => { _pidSetpointPct = Mathf.Clamp(_pidSetpointPct + 5f,  15f, 90f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });
            AddTrimButton(_pidPanel.transform, "SP +10%",   360, -354, () => { _pidSetpointPct = Mathf.Clamp(_pidSetpointPct + 10f, 15f, 90f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });

            AddTrimButton(_pidPanel.transform, "VÁLV -15%", 516, -354, () => { _pidAuto = false; _pidValveMvPct = Mathf.Clamp(_pidValveMvPct - 15f, 0f, 100f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });
            AddTrimButton(_pidPanel.transform, "VÁLV -5%",  636, -354, () => { _pidAuto = false; _pidValveMvPct = Mathf.Clamp(_pidValveMvPct - 5f,  0f, 100f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });
            AddTrimButton(_pidPanel.transform, "VÁLV +5%",  756, -354, () => { _pidAuto = false; _pidValveMvPct = Mathf.Clamp(_pidValveMvPct + 5f,  0f, 100f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });
            AddTrimButton(_pidPanel.transform, "VÁLV +15%", 876, -354, () => { _pidAuto = false; _pidValveMvPct = Mathf.Clamp(_pidValveMvPct + 15f, 0f, 100f); IndustrialAudioEngine.PlayUiClick(); RefreshPidUi(); });

            var bClosePid = PraxisUiKit.MakeButton("BtnClosePid", _pidPanel.transform, "Fechar Controlador PID [ESC] (O Tanque 3D continua operando ao vivo!)", new Color(0.08f, 0.48f, 0.72f), Color.white, 15, Close);
            PraxisUiKit.SetRect(bClosePid, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 8), new Vector2(0, 50));

            _pidPanel.SetActive(false);
            _rootVeil.SetActive(false);
        }

        private void AddTrimButton(Transform parent, string label, float x, float y, Action onClick)
        {
            var b = PraxisUiKit.MakeButton($"Btn_{label}", parent, label, PraxisUiKit.ColCardAlt, Color.white, 14, onClick);
            PraxisUiKit.SetRect(b, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, y), new Vector2(110, 44));
        }

        private void AdjustTrim(bool isZero, float delta)
        {
            if (_calInstrumentIdx == 0)
            {
                if (isZero) _pressZeroTrim = Mathf.Clamp(_pressZeroTrim + delta, -1.5f, 1.5f);
                else _pressSpanTrim = Mathf.Clamp(_pressSpanTrim + delta, -1.5f, 1.5f);
            }
            else
            {
                float dTemp = delta * 15f;
                if (isZero) _ptZeroTrim = Mathf.Clamp(_ptZeroTrim + dTemp, -10f, 10f);
                else _ptSpanTrim = Mathf.Clamp(_ptSpanTrim + dTemp, -10f, 10f);
            }
            IndustrialAudioEngine.PlayUiClick();
            RefreshCalibrationUi();
        }

        private void RefreshCalibrationUi()
        {
            if (_txtHeaderTitle != null) _txtHeaderTitle.text = "INSTRUMENTAÇÃO INDUSTRIAL · BANCADA DE CALIBRAÇÃO 4–20 mA";
            if (_txtHeaderSub != null) _txtHeaderSub.text = "Zere o desvio de ZERO (0%) e SPAN (100%) dentro da tolerância ISO para emitir o Certificado de Calibração.";
            int certCount = (IsPressureCalibrated ? 1 : 0) + (IsPt100Calibrated ? 1 : 0);
            if (_txtCertBadge != null)
            {
                _txtCertBadge.text = $"CERTIFICADOS RBC: {certCount}/2";
                _txtCertBadge.color = certCount == 2 ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
            }

            for (int i = 0; i < 2; i++)
                if (_instBtnImgs[i] != null) _instBtnImgs[i].color = (_calInstrumentIdx == i) ? new Color(0.08f, 0.48f, 0.72f) : PraxisUiKit.ColCardAlt;
            for (int p = 0; p < 3; p++)
                if (_ptBtnImgs[p] != null) _ptBtnImgs[p].color = (_calTestPointIdx == p) ? new Color(0.08f, 0.48f, 0.72f) : PraxisUiKit.ColCardAlt;

            float frac = _calTestPointIdx * 0.5f; // 0.0, 0.5, 1.0
            float idealMa = 4f + 16f * frac;

            bool withinSpec;
            if (_calInstrumentIdx == 0)
            {
                float refBar = 10f * frac;
                float errMa = _pressZeroTrim + _pressSpanTrim * frac;
                float readMa = idealMa + errMa;
                withinSpec = Mathf.Abs(_pressZeroTrim) <= 0.05f && Mathf.Abs(_pressSpanTrim) <= 0.05f;

                if (_txtCalRef != null) _txtCalRef.text = $"ENTRADA PADRÃO: {refBar:0.0} bar   |   SAÍDA IDEAL: {idealMa:0.00} mA";
                if (_txtCalRead != null) _txtCalRead.text = $"LEITURA TRANSMISSOR:  {readMa:0.00} mA";
                if (_txtCalError != null)
                {
                    bool ptOk = Mathf.Abs(errMa) <= 0.05f;
                    _txtCalError.text = $"DESVIO NO PONTO ({frac * 100f:0}%): {errMa:+0.00;-0.00;0.00} mA   —   " + (ptOk ? "DENTRO DA TOLERÂNCIA (±0,05 mA) ✔" : "FORA DA TOLERÂNCIA (±0,05 mA) ✖");
                    _txtCalError.color = ptOk ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
                }
                if (_txtCalTrimStatus != null)
                    _txtCalTrimStatus.text = $"Desvio Residual ZERO: {_pressZeroTrim:+0.00;-0.00;0.00} mA   |   Desvio Residual SPAN: {_pressSpanTrim:+0.00;-0.00;0.00} mA   (Ajuste ZERO no ponto 0% e SPAN no ponto 100%)";
            }
            else
            {
                float refC = 300f * frac;
                float errC = _ptZeroTrim + _ptSpanTrim * frac;
                float readC = refC + errC;
                float readMa = 4f + 16f * (readC / 300f);
                withinSpec = Mathf.Abs(_ptZeroTrim) <= 0.6f && Mathf.Abs(_ptSpanTrim) <= 0.6f;

                if (_txtCalRef != null) _txtCalRef.text = $"FORNO SECO PADRÃO: {refC:0.0} °C   |   SAÍDA IDEAL: {idealMa:0.00} mA";
                if (_txtCalRead != null) _txtCalRead.text = $"LEITURA PT-100:  {readC:0.1} °C  ({readMa:0.00} mA)";
                if (_txtCalError != null)
                {
                    bool ptOk = Mathf.Abs(errC) <= 0.6f;
                    _txtCalError.text = $"DESVIO NO PONTO ({frac * 100f:0}%): {errC:+0.1;-0.1;0.0} °C   —   " + (ptOk ? "DENTRO DA TOLERÂNCIA (±0,6 °C) ✔" : "FORA DA TOLERÂNCIA (±0,6 °C) ✖");
                    _txtCalError.color = ptOk ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
                }
                if (_txtCalTrimStatus != null)
                    _txtCalTrimStatus.text = $"Desvio Residual ZERO: {_ptZeroTrim:+0.1;-0.1;0.0} °C   |   Desvio Residual SPAN: {_ptSpanTrim:+0.1;-0.1;0.0} °C   (Ajuste ZERO em 0% e SPAN em 100%)";
            }

            if (_btnCertImg != null) _btnCertImg.color = withinSpec ? PraxisUiKit.ColEmerald : new Color(0.24f, 0.30f, 0.38f);
            if (_btnCertTxt != null) _btnCertTxt.color = withinSpec ? Color.white : PraxisUiKit.ColTextMuted;
        }

        private void OnEmitCalibrationCert()
        {
            bool ok = _calInstrumentIdx == 0
                ? (Mathf.Abs(_pressZeroTrim) <= 0.05f && Mathf.Abs(_pressSpanTrim) <= 0.05f)
                : (Mathf.Abs(_ptZeroTrim) <= 0.6f && Mathf.Abs(_ptSpanTrim) <= 0.6f);

            if (!ok)
            {
                IndustrialAudioEngine.PlayChime(false);
                if (_activePlayer != null)
                    _activePlayer.ShowToast("Ajuste o Trim ZERO (ponto 0%) e Trim SPAN (ponto 100%) até entrar na tolerância antes de emitir o certificado!", 5.0f);
                return;
            }

            if (_calInstrumentIdx == 0) IsPressureCalibrated = true;
            else IsPt100Calibrated = true;

            IndustrialAudioEngine.PlayChime(true);
            string instName = _calInstrumentIdx == 0 ? "Transmissor de Pressão 4–20 mA" : "Sensor PT-100";
            if (_activePlayer != null)
                _activePlayer.ShowToast($"✔ [CERTIFICADO RBC EMITIDO] {instName} calibrado com precisão ISO nos pontos 0%, 50% e 100%!", 7.0f);
            RefreshCalibrationUi();
        }

        private void RefreshPidUi()
        {
            if (_txtHeaderTitle != null) _txtHeaderTitle.text = "PLANTA DIDÁTICA DE PROCESSOS · CONTROLADOR DE MALHA PID";
            if (_txtHeaderSub != null) _txtHeaderSub.text = "Ajuste o Setpoint (SP) ou opere a válvula em Manual — observe o nível real da água subir/descer no tanque 3D!";
            if (_pidModeAutoImg != null) _pidModeAutoImg.color = _pidAuto ? new Color(0.08f, 0.50f, 0.72f) : PraxisUiKit.ColCardAlt;
            if (_pidModeManImg != null) _pidModeManImg.color = !_pidAuto ? new Color(0.82f, 0.44f, 0.08f) : PraxisUiKit.ColCardAlt;

            float maLevel = 4f + 16f * (LiveTankLevelPct / 100f);
            if (_txtPidPv != null) _txtPidPv.text = $"NÍVEL (PV): {LiveTankLevelPct:0.1}%  ({maLevel:0.00} mA)   |   PRESSÃO: {LivePressureBar:0.1} bar";
            if (_txtPidSp != null) _txtPidSp.text = $"SETPOINT (SP): {_pidSetpointPct:0.0}%   |   MODO: {(_pidAuto ? "AUTOMÁTICO (PID ATIVO)" : "MANUAL (MALHA ABERTA)")}";
            if (_txtPidMv != null) _txtPidMv.text = $"ABERTURA DA VÁLVULA PROPORCIONAL (MV): {_pidValveMvPct:0.1}%   |   BOMBA CENTRÍFUGA: LIGADA";
            if (_txtPidAlarm != null)
            {
                if (LiveTankLevelPct >= 88f) { _txtPidAlarm.text = "⚠ ALARME HH — NÍVEL MUITO ALTO! REDUZA SP OU FECHE A VÁLVULA!"; _txtPidAlarm.color = new Color(0.98f, 0.34f, 0.30f); }
                else if (LiveTankLevelPct <= 18f) { _txtPidAlarm.text = "⚠ ALARME LL — NÍVEL MUITO BAIXO! RISCO DE CAVITAÇÃO NA BOMBA!"; _txtPidAlarm.color = PraxisUiKit.ColAmber; }
                else { _txtPidAlarm.text = "● MALHA ESTÁVEL — OPERAÇÃO NORMAL SEM ALARMES (P&ID OK)"; _txtPidAlarm.color = PraxisUiKit.ColEmerald; }
            }
            if (_pidBarFill != null) _pidBarFill.anchorMax = new Vector2(Mathf.Clamp01(LiveTankLevelPct / 100f), 1f);
        }
    }
}
