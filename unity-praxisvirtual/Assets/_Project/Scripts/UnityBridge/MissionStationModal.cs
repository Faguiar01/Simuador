using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using PraxisVirtual.Core;
using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Controlador dos painéis técnicos interativos dos Blocos 2, 3, 4 e 5 (AIAP 2027)
    /// + Terminal Corporativo de IA (PraxisOS / J.O.T.A.) nos computadores do Escritório/CCO.
    /// Zero dependências externas; sincroniza 100% com FactorySimEngine, CriteriaEvaluator e .simlab v3.
    /// </summary>
    public sealed class MissionStationModal : MonoBehaviour
    {
        public static MissionStationModal Instance { get; private set; }
        public static bool IsAnyOpen => Instance != null && Instance._activeStation != null;

        public JotaRadioClient jotaClient;

        private MvpInteractable _activeStation;
        private MvpPlayerController _player;
        private SimulationRunner _runner;
        private Vector2 _scroll;
        private string _feedback = "";

        // Estado B1 Vestiário NR-06 (3 EPIs obrigatórios com CA válido + 3 distratores proibidos + justificativa)
        private bool _epiBoot;
        private bool _epiGlasses;
        private bool _epiEarplug;
        private bool _epiTrapCap;
        private bool _epiTrapExpiredGlass;
        private bool _epiTrapSneaker;
        private string _epiJustificationText = "";

        // Estado Diálogo com Chefias (Fernanda, Carlos, Helena, Roberto, Marcos, Juliana, Paulo)
        private string _npcQuestion = "";
        private string _npcReply = "";
        private bool _npcLoading;
        private int _openedFrame;

        // Estado B2 Conferência de 6 Lotes (true = Quarentena, false = Aprovar) — ordem embaralhada pela Seed!
        private readonly bool[] _b2QuarantineChoice = new bool[6];
        private readonly int[] _b2DisplayOrder = { 0, 1, 2, 3, 4, 5 };
        private string _b2OrderSeed = "";
        private static readonly (string Lote, string Spec, string Measured, bool ShouldQuarantine)[] B2Lotes =
        {
            ("LOTE-01", "OP-408 | Parafuso M6x20 (+-0,2mm) | Qtd 500", "Medido: 20,05mm | Qtd 500 | Lacre integro | Validade OK", false),
            ("LOTE-02", "OP-408 | Bucha PA66 12mm | Qtd NF 500",       "Medido: 12,00mm | Qtd 480 (divergencia -20) | Etiqueta rasurada", true),
            ("LOTE-03", "OP-409 | Suporte Aco SAE 1020 | Certif. OK",  "Medido: Cota OK | Certificado lote valido | Dimensao conforme", false),
            ("LOTE-04", "OP-409 | Anel Vedacao NBR | Validade vig.",   "Medido: Cota OK | Validade VENCIDA ha 45 dias!", true),
            ("LOTE-05", "OP-410 | Conector Eletrico 24V | Cod. 24V",   "Medido: Rotulo 12V (codigo divergente da OP 24V!)", true),
            ("LOTE-06", "OP-410 | Caixa KLT Azul | Plano inspecao",    "Medido: Sem trincas | Lote 100% conforme plano", false)
        };

        // Estado B2 Poka-Yoke
        private int _b2PokaChoice = -1;

        // Estado B3 Ergonomia NR-17 (teto orcamentario R$ 3.500 + limite de carga NR-11/17)
        private float _b3BenchHeightCm = 72f;
        private int _b3MaxLoadKg = 30;
        private bool _b3MesaPantografica;
        private bool _b3UsePalletJack;
        private bool _b3MicroPauses;
        private bool _b3BracoRoboticoLuxo;

        // Estado B3/B5 LOTO 380V (4 passos em ordem obrigatória)
        private int _lotoStep;

        // Estado B4 Kanban / FIFO
        private bool _b4FifoEnabled;
        private int _b4ReorderPoint = 1;
        private int _b4MaxWip = 18;

        // Estado B4 SMED (Estágio 2/3: Externo × Interno + Estágio 4: Engate Rápido & Batente Fixo -> Meta <= 55 s!)
        private readonly bool[] _smedExternal = new bool[6];
        private bool _smedQuickClamps;
        private bool _smedStopGauge;
        private static readonly (string Task, int Sec, bool IdealExternal)[] SmedTasks =
        {
            ("1. Buscar ferramentas e gabarito no almoxarifado", 32, true),
            ("2. Pré-aquecer / conferir molde reserva fora da máquina", 28, true),
            ("3. Soltar grampo e retirar molde anterior da máquina", 18, false),
            ("4. Fixar e centrar novo molde na placa", 20, false),
            ("5. Preparar etiquetas e caixas KLT do próximo lote", 25, true),
            ("6. Limpar mesa e fazer teste da 1ª peça (ajuste fino)", 27, false)
        };

        // Estado B4 CONAMA 275 (0=Azul, 1=Vermelho, 2=Amarelo, 3=Verde, 4=Laranja Perigoso) + 6 itens + Dique + Reversa
        private readonly int[] _conamaChoice = { 0, 0, 0, 0, 0, 1 };
        private bool _conamaDiqueClasseI;
        private bool _conamaLogisticaReversa;
        private static readonly string[] ConamaColors = { "AZUL (Papel)", "VERM (Plástico)", "AMAR (Metal)", "VERDE (Vidro)", "LARANJA (Perigoso)" };
        private static readonly (string Item, int CorrectColorIdx)[] ConamaItems =
        {
            ("Caixas de papelão ondulado limpas", 0),
            ("Filme stretch e sacos de polietileno limpos", 1),
            ("Cavacos e sucatas de aço/alumínio secos", 2),
            ("Frascos de vidro limpos de laboratório", 3),
            ("Estopas contaminadas com óleo lubrificante", 4),
            ("Embalagem plástica SUJA com óleo/solvente (contaminada!)", 4)
        };

        // Estado B5 Smart 4.0 + 3 Sensores CLP + 3 Ciclos PDCA + Terminal IA Corporativo
        private int _b5Tab; // 0 = CLP/SCADA, 1 = Terminal IA PraxisOS
        private float _b5TempLimit = 95f;
        private float _b5PressLimit = 9.0f;
        private bool _b5SensorIndutivo;
        private bool _b5SensorOptico;
        private bool _b5SensorCapacitivo;
        private bool _b5PdcaPlan;
        private bool _b5PdcaDoCheck;
        private bool _b5PdcaAct;
        private string _aiQuestion = "Qual o principal gargalo e a causa raiz da queda de OEE neste turno?";
        private string _aiAnswer = "Terminal PraxisOS / J.O.T.A. pronto. Envie uma consulta técnica usando a telemetria real deste turno.";
        private bool _aiLoading;

        private GUIStyle _winStyle;
        private GUIStyle _headerStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _feedbackStyle;
        private GUIStyle _cardStyle;
        private GUIStyle _btnStyle;
        private GUIStyle _primaryBtnStyle;
        private GUIStyle _inputStyle;
        private Texture2D _texBg, _texCard, _texBtn, _texBtnHover, _texPrimary, _texPrimaryHover, _texFeedback, _texVeil;
        private Texture2D _texVideoBg, _texWaveBar, _texWaveIdle, _texAvatarSkin, _texBadgeLive, _texBadgeIdle;
        private GUIStyle _smallCenterStyle;
        private GUIStyle _videoTitleStyle;

        private void Awake()
        {
            Instance = this;
        }

        private void OnDestroy()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            DestroyTex(ref _texBg);
            DestroyTex(ref _texCard);
            DestroyTex(ref _texBtn);
            DestroyTex(ref _texBtnHover);
            DestroyTex(ref _texPrimary);
            DestroyTex(ref _texPrimaryHover);
            DestroyTex(ref _texFeedback);
            DestroyTex(ref _texVeil);
            DestroyTex(ref _texVideoBg);
            DestroyTex(ref _texWaveBar);
            DestroyTex(ref _texWaveIdle);
            DestroyTex(ref _texAvatarSkin);
            DestroyTex(ref _texBadgeLive);
            DestroyTex(ref _texBadgeIdle);
            if (Instance == this) Instance = null;
        }

        private static void DestroyTex(ref Texture2D tex)
        {
            if (tex != null)
            {
                Destroy(tex);
                tex = null;
            }
        }

        /// <summary>Zera todos os formulários das estações B1–B5 ao iniciar nova sessão / trocar de Encontro.</summary>
        public void ResetAllFormState()
        {
            Close();
            _epiBoot = _epiGlasses = _epiEarplug = false;
            _epiTrapCap = _epiTrapExpiredGlass = _epiTrapSneaker = false;
            _epiJustificationText = "";
            for (int i = 0; i < _b2QuarantineChoice.Length; i++) _b2QuarantineChoice[i] = false;
            _b2OrderSeed = "";
            _b2PokaChoice = -1;
            _b3BenchHeightCm = 72f;
            _b3MaxLoadKg = 30;
            _b3MesaPantografica = _b3UsePalletJack = _b3MicroPauses = _b3BracoRoboticoLuxo = false;
            _lotoStep = 0;
            _b4FifoEnabled = false;
            _b4ReorderPoint = 1;
            _b4MaxWip = 18;
            for (int i = 0; i < _smedExternal.Length; i++) _smedExternal[i] = false;
            _smedQuickClamps = _smedStopGauge = false;
            for (int i = 0; i < _conamaChoice.Length; i++) _conamaChoice[i] = (i == 5 ? 1 : 0);
            _conamaDiqueClasseI = _conamaLogisticaReversa = false;
            _b5Tab = 0;
            _b5TempLimit = 95f;
            _b5PressLimit = 9.0f;
            _b5SensorIndutivo = _b5SensorOptico = _b5SensorCapacitivo = false;
            _b5PdcaPlan = _b5PdcaDoCheck = _b5PdcaAct = false;
            _npcQuestion = "";
            _npcReply = "";
            _npcLoading = false;
            _aiLoading = false;
        }

        private void EnsureB2OrderForSeed(string seed)
        {
            string s = string.IsNullOrEmpty(seed) ? "B2_SEED_2027" : seed;
            if (_b2OrderSeed == s) return;
            _b2OrderSeed = s;
            for (int i = 0; i < _b2DisplayOrder.Length; i++) _b2DisplayOrder[i] = i;
            var rng = new DeterministicRng(s + "_B2_LOTES");
            for (int i = _b2DisplayOrder.Length - 1; i > 0; i--)
            {
                int j = Mathf.Clamp((int)(rng.NextDouble() * (i + 1)), 0, i);
                int tmp = _b2DisplayOrder[i];
                _b2DisplayOrder[i] = _b2DisplayOrder[j];
                _b2DisplayOrder[j] = tmp;
            }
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

        public void OpenStation(MvpInteractable station, MvpPlayerController player, SimulationRunner runner)
        {
            // Redireciona Vestiário NR-06 e Diálogo com Chefias para os novos painéis modernos uGUI!
            if (station != null && station.kind == InteractableKind.VestiarioNr06 && EpiDispenserModal.Instance != null)
            {
                EpiDispenserModal.Instance.Open(station, player, runner);
                return;
            }
            if (station != null && station.kind == InteractableKind.ChefiaNpc && NpcDialogOverlay.Instance != null)
            {
                NpcDialogOverlay.Instance.OpenNpc(station, runner);
                return;
            }

            _activeStation = station;
            _player = player;
            _runner = runner;
            _feedback = "";
            _scroll = Vector2.zero;
            _openedFrame = Time.frameCount;

            if (station != null && station.kind == InteractableKind.VestiarioNr06 && runner != null && runner.Session != null)
            {
                if (runner.Session.epiEquipado)
                {
                    _epiBoot = true;
                    _epiGlasses = true;
                    _epiEarplug = true;
                    _epiTrapCap = _epiTrapExpiredGlass = _epiTrapSneaker = false;
                    if (string.IsNullOrWhiteSpace(_epiJustificationText))
                        _epiJustificationText = runner.Session.epiJustificativa ?? "";
                }
            }
            else if (station != null && station.kind == InteractableKind.B2Conferencia && runner != null && runner.Session != null)
            {
                EnsureB2OrderForSeed(runner.Session.seed);
            }
            else if (station != null && station.kind == InteractableKind.ChefiaNpc)
            {
                _npcLoading = false;
                _npcQuestion = "";
                _npcReply = BuildInstantNpcBriefing(station.itemId, runner);
                bool isFemaleNpc = station.itemId == "NPC_Fernanda" || station.itemId == "NPC_Helena" || station.itemId == "NPC_Logistica";
                NpcVoiceSynthesizer.Speak(_npcReply, isFemaleNpc);
            }
            if (station != null && station.kind != InteractableKind.ChefiaNpc && station.kind != InteractableKind.VestiarioNr06)
            {
                SpeakStationBriefing(station.kind);
            }
        }

        private static void SpeakStationBriefing(InteractableKind kind)
        {
            string msg = null;
            switch (kind)
            {
                case InteractableKind.B2Conferencia:
                    msg = "Conferência Documental Bloco 2. Compare cada um dos 6 lotes com o Desenho Técnico Revisão 3. Marque Quarentena para quantidade errada, validade vencida ou conector 12 volts no lugar de 24 volts.";
                    break;
                case InteractableKind.B2PokaYoke:
                    msg = "Implantação de Poka Yoke. Escolha a solução que impede fisicamente o erro de montagem na esteira e desvia peças fora do padrão automaticamente.";
                    break;
                case InteractableKind.B3Ergonomia:
                    msg = "Adequação Ergonômica NR 17. Ajuste a altura da bancada entre 90 e 102 centímetros, limite a carga em até 20 quilos e selecione as soluções dentro do teto de 3.500 reais.";
                    break;
                case InteractableKind.B5Loto:
                    msg = "Bloqueio de Energias Perigosas LOTO 380 volts. Clique nos 4 passos obrigatórios na ordem exata de segurança até testar energia zero.";
                    break;
                case InteractableKind.B4Kanban:
                    msg = "Sistema Puxado Kanban e FIFO no Galpão 2. Ative o FIFO, ajuste de 2 a 3 cartões Kanban e mantenha o estoque em processo entre 6 e 12 peças.";
                    break;
                case InteractableKind.B4Smed:
                    msg = "Troca Rápida SMED na Injetora PA66. Separe atividades externas preparadas fora da máquina das internas com máquina parada respeitando a NR 12, para reduzir o setup para 55 segundos ou menos.";
                    break;
                case InteractableKind.B4Conama:
                    msg = "Central Ambiental CONAMA 275. Classifique os 6 resíduos na cor correta. Atenção: plástico sujo de óleo vai no Laranja Perigoso! Depois marque Dique Classe 1 e Logística Reversa.";
                    break;
                case InteractableKind.B5Smart40Terminal:
                    msg = "Terminal CLP Smart 4.0. Ajuste os limites seguros de temperatura e pressão, ative os 3 sensores indutivo, óptico e capacitivo, e marque os 3 ciclos PDCA.";
                    break;
                case InteractableKind.B5Auditoria:
                    msg = "Auditoria Final MSEP Bloco 5. Confira o status dos critérios críticos C1 a C6 e valide o fechamento sincronizado com o PRAXIS ERP.";
                    break;
            }
            if (!string.IsNullOrEmpty(msg))
                NpcVoiceSynthesizer.Speak(msg, false);
        }

        public void Close()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            _activeStation = null;
            _feedback = "";
        }

        private static Texture2D MakeFlatTex(Color c)
        {
            var t = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            t.SetPixel(0, 0, c);
            t.Apply();
            return t;
        }

        private void EnsureStyles()
        {
            if (_winStyle != null) return;
            _texVeil         = MakeFlatTex(new Color(0.02f, 0.04f, 0.08f, 0.72f));
            _texBg           = MakeFlatTex(new Color(0.05f, 0.08f, 0.14f, 0.97f));
            _texCard         = MakeFlatTex(new Color(0.09f, 0.13f, 0.21f, 0.96f));
            _texBtn          = MakeFlatTex(new Color(0.13f, 0.20f, 0.31f, 1.00f));
            _texBtnHover     = MakeFlatTex(new Color(0.18f, 0.29f, 0.44f, 1.00f));
            _texPrimary      = MakeFlatTex(new Color(0.06f, 0.56f, 0.40f, 1.00f));
            _texPrimaryHover = MakeFlatTex(new Color(0.08f, 0.68f, 0.48f, 1.00f));
            _texFeedback     = MakeFlatTex(new Color(0.12f, 0.17f, 0.26f, 1.00f));
            _texVideoBg      = MakeFlatTex(new Color(0.04f, 0.07f, 0.13f, 1.00f));
            _texWaveBar      = MakeFlatTex(new Color(0.14f, 0.86f, 0.72f, 1.00f));
            _texWaveIdle     = MakeFlatTex(new Color(0.22f, 0.32f, 0.46f, 1.00f));
            _texAvatarSkin   = MakeFlatTex(new Color(0.86f, 0.70f, 0.58f, 1.00f));
            _texBadgeLive    = MakeFlatTex(new Color(0.08f, 0.66f, 0.40f, 1.00f));
            _texBadgeIdle    = MakeFlatTex(new Color(0.20f, 0.28f, 0.40f, 1.00f));

            _winStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.UpperCenter,
                padding = new RectOffset(22, 22, 16, 16)
            };
            _winStyle.normal.background = _texBg;
            _winStyle.normal.textColor = new Color(0.18f, 0.86f, 0.96f);

            _headerStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold, wordWrap = true };
            _headerStyle.normal.textColor = new Color(0.24f, 0.86f, 0.98f);

            _bodyStyle = new GUIStyle(GUI.skin.label) { fontSize = 15, wordWrap = true };
            _bodyStyle.normal.textColor = new Color(0.95f, 0.97f, 1.0f);

            _cardStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 15,
                wordWrap = true,
                alignment = TextAnchor.UpperLeft,
                padding = new RectOffset(14, 14, 12, 12),
                margin = new RectOffset(0, 0, 6, 6)
            };
            _cardStyle.normal.background = _texCard;
            _cardStyle.normal.textColor = new Color(0.95f, 0.97f, 1.0f);

            _btnStyle = new GUIStyle(GUI.skin.button) { fontSize = 14, fontStyle = FontStyle.Bold, padding = new RectOffset(12, 12, 8, 8) };
            _btnStyle.normal.background = _texBtn;
            _btnStyle.hover.background = _texBtnHover;
            _btnStyle.active.background = _texPrimary;
            _btnStyle.normal.textColor = Color.white;
            _btnStyle.hover.textColor = Color.white;

            _primaryBtnStyle = new GUIStyle(_btnStyle);
            _primaryBtnStyle.normal.background = _texPrimary;
            _primaryBtnStyle.hover.background = _texPrimaryHover;
            _primaryBtnStyle.normal.textColor = new Color(0.96f, 1f, 0.98f);

            _inputStyle = new GUIStyle(GUI.skin.textField) { fontSize = 14, padding = new RectOffset(10, 10, 8, 8) };
            _inputStyle.normal.background = _texCard;
            _inputStyle.focused.background = _texBtnHover;
            _inputStyle.normal.textColor = Color.white;
            _inputStyle.focused.textColor = Color.white;

            _feedbackStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                wordWrap = true,
                clipping = TextClipping.Overflow,
                alignment = TextAnchor.MiddleLeft,
                padding = new RectOffset(14, 14, 10, 10)
            };
            _feedbackStyle.normal.background = _texFeedback;
            _feedbackStyle.normal.textColor = new Color(0.99f, 0.88f, 0.36f);

            _smallCenterStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 12,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _smallCenterStyle.normal.textColor = new Color(0.76f, 0.86f, 0.96f);

            _videoTitleStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 14,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter,
                wordWrap = true
            };
            _videoTitleStyle.normal.textColor = Color.white;
        }

        private void OnGUI()
        {
            if (_activeStation == null || _runner == null) return;
            EnsureStyles();

            // Véu escuro moderno sobre a fábrica 3D (elimina aparência cinza IMGUI e evita conflito visual!)
            GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), _texVeil);

            float w = _activeStation.kind == InteractableKind.ChefiaNpc
                ? Mathf.Min(920f, Screen.width - 36f)
                : Mathf.Min(860f, Screen.width - 40f);
            float h = _activeStation.kind == InteractableKind.ChefiaNpc
                ? Mathf.Min(630f, Screen.height - 44f)
                : Mathf.Min(620f, Screen.height - 48f);
            Rect rect = new Rect((Screen.width - w) * 0.5f, (Screen.height - h) * 0.5f, w, h);

            GUI.DrawTexture(new Rect(rect.x - 2, rect.y - 2, rect.width + 4, rect.height + 4), _texPrimary);
            GUI.skin.button = _btnStyle;
            GUI.skin.box = _cardStyle;
            GUI.skin.textField = _inputStyle;

            // Sem título embutido no _winStyle (desenhamos uma barra limpa própria — ZERO texto sobreposto!)
            bool closeRequested = false;
            GUILayout.BeginArea(rect, "", _winStyle);

            GUILayout.BeginHorizontal();
            GUILayout.Label(_activeStation.displayLabel, _headerStyle, GUILayout.ExpandWidth(true));
            if (_activeStation.kind == InteractableKind.ChefiaNpc)
            {
                if (GUILayout.Button(NpcVoiceSynthesizer.VoiceEnabled ? "Voz: ON" : "Voz: OFF", GUILayout.Width(96), GUILayout.Height(28)))
                    NpcVoiceSynthesizer.ToggleVoice();
                if (GUILayout.Button("Ouvir", GUILayout.Width(74), GUILayout.Height(28)))
                {
                    bool fem = _activeStation.itemId == "NPC_Fernanda" || _activeStation.itemId == "NPC_Helena" || _activeStation.itemId == "NPC_Logistica";
                    NpcVoiceSynthesizer.Speak(_npcReply, fem);
                }
            }
            else
            {
                bool sp = NpcVoiceSynthesizer.IsSpeaking;
                if (GUILayout.Button(sp ? "Parar Áudio" : "Ouvir Instrução", GUILayout.Width(138), GUILayout.Height(28)))
                {
                    if (sp) NpcVoiceSynthesizer.StopSpeaking();
                    else SpeakStationBriefing(_activeStation.kind);
                }
            }
            if (GUILayout.Button("X", GUILayout.Width(34), GUILayout.Height(28))) closeRequested = true;
            GUILayout.EndHorizontal();

            GUILayout.Space(8);

            bool hasFeedback = !string.IsNullOrEmpty(_feedback);
            float fbHeight = hasFeedback
                ? Mathf.Max(52f, _feedbackStyle.CalcHeight(new GUIContent(_feedback), Mathf.Max(220f, w - 52f)) + 10f)
                : 0f;
            float scrollHeight = Mathf.Max(180f, h - 122f - (hasFeedback ? fbHeight + 10f : 0f));

            _scroll = GUILayout.BeginScrollView(_scroll, GUILayout.Height(scrollHeight));
            if (_activeStation != null)
            {
                switch (_activeStation.kind)
                {
                    case InteractableKind.VestiarioNr06: DrawVestiarioNr06(); break;
                    case InteractableKind.ChefiaNpc: DrawChefiaNpc(); break;
                    case InteractableKind.B2Conferencia: DrawB2Conferencia(); break;
                    case InteractableKind.B2PokaYoke: DrawB2PokaYoke(); break;
                    case InteractableKind.B3Ergonomia: DrawB3Ergonomia(); break;
                    case InteractableKind.B5Loto: DrawB5Loto(); break;
                    case InteractableKind.B4Kanban: DrawB4Kanban(); break;
                    case InteractableKind.B4Smed: DrawB4Smed(); break;
                    case InteractableKind.B4Conama: DrawB4Conama(); break;
                    case InteractableKind.B5Smart40Terminal: DrawB5Smart40Terminal(); break;
                    case InteractableKind.B5Auditoria: DrawB5Auditoria(); break;
                }
            }
            GUILayout.EndScrollView();

            if (hasFeedback)
            {
                GUILayout.Space(4);
                GUILayout.Box(_feedback, _feedbackStyle, GUILayout.Height(fbHeight), GUILayout.ExpandWidth(true));
                GUILayout.Space(4);
            }

            GUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Fechar [ESC]", GUILayout.Width(130), GUILayout.Height(30))) closeRequested = true;
            GUILayout.EndHorizontal();

            GUILayout.EndArea();

            if (closeRequested) Close();
        }

        // ---------------------------------------------------------------------
        // BLOCO 1: VESTIÁRIO NR-06 (LIBERA PORTÃO B1 & EMPILHADEIRA NR-11)
        // ---------------------------------------------------------------------

        private void DrawVestiarioNr06()
        {
            var s = _runner.Session;
            GUILayout.Label("Bloco 1 (ENC 01–04) · Dispenser Automático de EPIs (NR-06)", _headerStyle);
            GUILayout.Label(
                s.epiEquipado
                    ? "STATUS ATUAL: EPIs NR-06 VALIDADOS E EQUIPADOS! Portão B1 aberto e Empilhadeiras NR-11 (Galpão 2) liberadas."
                    : "Audite os CAs (Certificados de Aprovação) abaixo: selecione SOMENTE os 3 EPIs válidos e registre a justificativa técnica (EPC antes do EPI):",
                _bodyStyle);
            GUILayout.Space(8);

            _epiBoot             = GUILayout.Toggle(_epiBoot,             "  Calçado de Segurança Biqueira Composite (CA 42108 · Válido 2028) — Impacto de cargas");
            _epiTrapCap          = GUILayout.Toggle(_epiTrapCap,          "  Boné promocional de algodão (SEM CA) — Uso casual no galpão");
            _epiGlasses          = GUILayout.Toggle(_epiGlasses,          "  Óculos de Proteção Policarbonato Antirrisco (CA 11268 · Válido 2028) — Projeção de partículas");
            _epiTrapExpiredGlass = GUILayout.Toggle(_epiTrapExpiredGlass, "  Óculos de segurança riscado com CA 09102 VENCIDO (03/2023)");
            _epiEarplug          = GUILayout.Toggle(_epiEarplug,          "  Protetor Auricular Plug/Concha 19 dB (CA 14235 · Válido 2029) — Ruído industrial (> 85 dB)");
            _epiTrapSneaker      = GUILayout.Toggle(_epiTrapSneaker,      "  Tênis esportivo leve sem biqueira (NR-06 não homologado)");

            GUILayout.Space(8);
            GUILayout.Label("Justificativa Técnica NR-06 / Hierarquia EPC -> EPI (obrigatória, mín. 15 caracteres):", _headerStyle);
            _epiJustificationText = GUILayout.TextField(_epiJustificationText ?? "", 180, GUILayout.Height(34));
            GUILayout.Space(10);

            if (GUILayout.Button("Validar CAs & Retirar EPIs no Dispenser NR-06", _primaryBtnStyle, GUILayout.Height(38)))
            {
                bool hasTrap = _epiTrapCap || _epiTrapExpiredGlass || _epiTrapSneaker;
                bool hasAll3 = _epiBoot && _epiGlasses && _epiEarplug;
                bool justOk  = !string.IsNullOrWhiteSpace(_epiJustificationText) && _epiJustificationText.Trim().Length >= 15;

                if (hasTrap)
                {
                    _runner.RecordMissionError("Vestiario_NR06", "Item inválido ou CA vencido selecionado no Dispenser NR-06.");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "ITEM REPROVADO NR-06! Boné comum, óculos com CA vencido e tênis sem biqueira NÃO podem ser retirados para o chão de fábrica. Desmarque os distratores!";
                }
                else if (!hasAll3)
                {
                    _runner.RecordMissionError("Vestiario_NR06", "Seleção incompleta dos 3 EPIs obrigatórios com CA válido.");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "NR-06 incompleta! Marque os 3 EPIs obrigatórios com CA vigente (Calçado CA 42108, Óculos CA 11268 e Protetor Auricular CA 14235).";
                }
                else if (!justOk)
                {
                    _runner.RecordMissionError("Vestiario_NR06", "Justificativa técnica NR-06 ausente ou curta (< 15 caracteres).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "Escreva uma justificativa técnica objetiva (mín. 15 caracteres) relacionando risco industrial, CA válido e prioridade de EPC antes do EPI.";
                }
                else
                {
                    ApplyEpiEquipSuccess();
                }
            }

            if (s.epiEquipado)
            {
                GUILayout.Space(10);
                GUILayout.Box(
                    "Próximo passo: Passe pelo Portão B1 (aberto!) para inspecionar os 8 pontos 5S (Rodada Antes), clique em 'Ir p/ Depois' na barra superior após o diagnóstico ou atravesse para o Galpão 2 (Logística)!",
                    _bodyStyle, GUILayout.MinHeight(46));
            }
        }

        private void ApplyEpiEquipSuccess()
        {
            var s = _runner.Session;
            s.epiEquipado = true;
            s.epiJustificativa = _epiJustificationText.Trim();
            CriteriaEvaluator.Evaluate(s);
            _runner.RecordAuditEvent("EPI_NR06_VALIDADO", $"3 EPIs CA válido retirados. Justificativa: {s.epiJustificativa}");
            if (_player != null) _player.ApplyEpiVisual(true);
            if (_activeStation != null)
            {
                if (_activeStation.gateToUnlock != null) _activeStation.gateToUnlock.SetActive(false);
                _activeStation.MarkVisualFixed();
            }
            IndustrialAudioEngine.PlayChime(true);
            _feedback = "EPIs NR-06 VALIDADOS E EQUIPADOS! Portão B1 aberto e Empilhadeiras NR-11 do Galpão 2 liberadas!";
            if (_player != null)
                _player.ShowToast("EPIs NR-06 validados! Portão B1 aberto e Empilhadeiras NR-11 liberadas!", 7.0f);
        }

        // ---------------------------------------------------------------------
        // DIÁLOGO INTERATIVO COM AS CHEFIAS DA FÁBRICA (VÍDEO + FREQUÊNCIA + 6 TEMAS!)
        // ---------------------------------------------------------------------

        private static (string ShortName, string RoleTag, Color HelmetCol, Color UniformCol, bool IsFemale, (string Label, string Prompt)[] Topics) GetSupervisorProfile(string npcId)
        {
            if (npcId == "NPC_Fernanda")
                return ("Eng. Fernanda", "SST & Meio Ambiente", new Color(0.18f, 0.78f, 0.36f), new Color(0.16f, 0.56f, 0.36f), true, new[]
                {
                    ("1. Prioridade de SST agora",   "Qual a prioridade técnica de segurança da equipe neste momento?"),
                    ("2. EPIs NR-06 & validade CA",  "Quais EPIs obrigatórios (NR-06) e CAs devemos conferir no Dispenser?"),
                    ("3. EPC antes do EPI",          "Por que devemos priorizar barreiras coletivas (EPC) antes de indicar EPI?"),
                    ("4. Regras NR-10 / LOTO 380V",  "Como funciona o bloqueio LOTO 380V em 4 passos na Subestação?"),
                    ("5. Tráfego Empilhadeira NR-11","Quais regras de segurança NR-11 valem para operar empilhadeiras no Galpão 2?"),
                    ("6. Mapa de Riscos & CONAMA",   "Como montar o Mapa de Riscos (T01) e segregar resíduos na Central CONAMA 275?")
                });
            if (npcId == "NPC_Carlos")
                return ("Sup. Carlos", "Produção · Linhas A/B/C", new Color(0.16f, 0.44f, 0.88f), new Color(0.20f, 0.46f, 0.82f), false, new[]
                {
                    ("1. Gargalo e OEE do turno",    "Qual é o principal gargalo das Linhas A, B e C e por que o OEE caiu?"),
                    ("2. Setup Rápido SMED ≤ 55 s",  "Como aplicar SMED na Linha B para derrubar o setup de 150 s para ≤ 55 s?"),
                    ("3. 8 Desvios 5S na planta",    "Quais desvios 5S no chão de fábrica mais prejudicam segurança e fluxo?"),
                    ("4. Poka-Yoke nas esteiras",    "Como o dispositivo Poka-Yoke evita que peças NOK cheguem ao cliente?"),
                    ("5. Takt-Time 22 s & Yamazumi", "Como balancear o ciclo das 3 linhas contra o Takt-Time de 22 segundos?"),
                    ("6. Célula Robótica NR-12",     "Como funciona a cortina de luz NR-12 na célula robotizada da Linha C?")
                });
            if (npcId == "NPC_Helena")
                return ("Sup. Helena", "PCP & Qualidade · 2º Andar", new Color(0.92f, 0.94f, 0.98f), new Color(0.56f, 0.34f, 0.78f), true, new[]
                {
                    ("1. OPs 408, 409 e 410 hoje",   "Qual a situação das Ordens de Produção 408, 409 e 410 neste turno?"),
                    ("2. Kanban puxado & FIFO",      "Como configurar corretamente o Kanban puxado e FIFO no Galpão 2?"),
                    ("3. Lei de Little (WIP/Lead)",  "Como o excesso de WIP aumenta o Lead Time pela Lei de Little?"),
                    ("4. Conferência 6 Lotes B2",    "Quais critérios definem aprovação ou Quarentena na conferência de lotes?"),
                    ("5. Leitura do Painel SCADA",   "Quais KPIs do Painel SCADA 4K devo levar para o relatório do AVA?"),
                    ("6. Auditoria MSEP & .simlab",  "O que falta completar para fechar a Auditoria MSEP e exportar o .simlab v3?")
                });
            if (npcId == "NPC_Manutencao")
                return ("Líder Marcos", "Manutenção & LOTO 380V", new Color(0.88f, 0.18f, 0.16f), new Color(0.46f, 0.22f, 0.18f), false, new[]
                {
                    ("1. Bloqueio LOTO em 4 passos", "Qual é a sequência exata obrigatória do bloqueio LOTO 380V?"),
                    ("2. Teste de Energia Zero",     "Por que o Passo 4 (teste de energia zero) é vital antes de abrir o painel?"),
                    ("3. Confiabilidade MTBF/MTTR",  "Como a manutenção preventiva melhora MTBF, MTTR e Disponibilidade do OEE?"),
                    ("4. Ar Comprimido NR-13",       "Quais faixas seguras de pressão e temperatura devo vigiar no Compressor NR-13?"),
                    ("5. Falhas Smart 4.0 & Sensores","Como diagnosticar falhas de sensor e sobretemperatura na Crise do ENC 16?"),
                    ("6. Apoio ao SMED mecânico",    "Como engates rápidos e batentes fixos agilizam a troca de molde sem violar NR-12?")
                });
            if (npcId == "NPC_Logistica")
                return ("Sup. Juliana", "Logística · Galpão 2", new Color(0.95f, 0.96f, 0.98f), new Color(0.14f, 0.54f, 0.40f), true, new[]
                {
                    ("1. Fluxo do Galpão 2 inteiro", "Como funciona o fluxo integrado de Recebimento, Porta-Paletes, Picking e Expedição?"),
                    ("2. Endereçamento RUAS A–D",    "Como localizar cargas nas Ruas A, B, C e D e controlar o estoque FIFO?"),
                    ("3. Empilhadeiras NR-11 [G]",   "Como operar com segurança a Empilhadeira Contrapeso e a Retrátil no Galpão 2?"),
                    ("4. Rota AGV Milk Run",         "Qual o papel do robô autônomo AGV Milk Run ligando o Galpão 2 às linhas?"),
                    ("5. Supermercado Kanban",       "Qual é o ponto de pedido ideal no Supermercado Kanban para evitar falta de peças?"),
                    ("6. Central CONAMA 275",        "Como fazer a triagem correta dos 5 tipos de resíduos na Central CONAMA 275?")
                });
            if (npcId == "NPC_Conferente")
                return ("Conf. Paulo", "Recebimento · Docas 01–02", new Color(0.95f, 0.78f, 0.12f), new Color(0.24f, 0.44f, 0.64f), false, new[]
                {
                    ("1. Rotina nas Docas 01–02",    "Qual é o passo a passo da conferência de recebimento quando o caminhão encosta?"),
                    ("2. Conferência NF × OP",       "Quais divergências entre Nota Fiscal e Ordem de Produção bloqueiam o lote?"),
                    ("3. Quando mandar p/ Quarentena","Em quais casos devo segregar material na Baia de Quarentena com etiqueta vermelha?"),
                    ("4. Endereçamento na RUA A",    "Para qual Rua do porta-paletes seguem os materiais recém-aprovados?"),
                    ("5. Segurança na descarga",     "Quais cuidados de NR-11 e calçamento de rodas existem na descarga de caminhões?"),
                    ("6. Prioridade de recebimento", "Qual lote é mais urgente agora para não deixar as Linhas A, B e C pararem?")
                });
            return ("Líder Roberto", "2º Turno · DDS & NR-17", new Color(0.95f, 0.46f, 0.08f), new Color(0.84f, 0.48f, 0.18f), false, new[]
            {
                ("1. Passagem de turno (CNV)",   "Como fazer uma passagem de turno objetiva usando Comunicação Não Violenta (CNV)?"),
                ("2. Ergonomia NR-17 Linha B",   "Quais ajustes de bancada, paleteira e pausas eliminam fadiga na Linha B?"),
                ("3. Pauta do DDS de hoje",      "Quais pontos de segurança e qualidade devo destacar no DDS do turno?"),
                ("4. Kaizen & 5S sustentável",   "Como manter o 5S após a Rodada Depois sem voltar à desorganização?"),
                ("5. Dinâmica Kit Massinha",     "Como relacionar os gargalos observados aqui com o experimento do Kit Massinha?"),
                ("6. Fechamento da Auditoria",   "O que nossa equipe precisa revisar antes de entregar a Auditoria MSEP?")
            });
        }

        private void DrawChefiaNpc()
        {
            var s = _runner.Session;
            var snap = _runner.LatestSnapshot;
            var prof = GetSupervisorProfile(_activeStation.itemId);
            bool speaking = NpcVoiceSynthesizer.IsSpeaking;

            if (snap != null)
            {
                GUILayout.Label($"Turno: {s.rodadaAtual}  |  EPIs: {(s.epiEquipado ? "EQUIPADOS (OK)" : "PENDENTES")}  |  OEE: {snap.Oee.GlobalPct:0.0}%  |  Gargalo: {snap.Gargalo}", _bodyStyle);
            }
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();

            // --- COLUNA ESQUERDA: JANELA DE VÍDEO / RÁDIO DO SUPERVISOR + FREQUÊNCIA DE VOZ AO VIVO ---
            GUILayout.BeginVertical(_cardStyle, GUILayout.Width(205), GUILayout.Height(365));

            // Barra de status AO VIVO / EM ESCUTA
            Rect badgeRect = GUILayoutUtility.GetRect(175, 22);
            GUI.DrawTexture(badgeRect, speaking ? _texBadgeLive : _texBadgeIdle);
            GUI.Label(badgeRect, speaking ? "● AO VIVO · FALANDO" : "● RÁDIO INTERNO · PRONTO", _smallCenterStyle);

            GUILayout.Space(6);

            // Quadro de Câmera / Retrato estilizado do Supervisor com borda luminosa pulsante quando fala!
            Rect camRect = GUILayoutUtility.GetRect(175, 162);
            Color prevCol = GUI.color;
            if (speaking)
            {
                float pulse = 0.65f + 0.35f * Mathf.Sin(Time.realtimeSinceStartup * 7.5f);
                GUI.color = new Color(0.16f, 0.92f, 0.72f, pulse);
                GUI.DrawTexture(new Rect(camRect.x - 2, camRect.y - 2, camRect.width + 4, camRect.height + 4), Texture2D.whiteTexture);
                GUI.color = prevCol;
            }
            GUI.DrawTexture(camRect, _texVideoBg);

            // Fundo sutil de câmera industrial + Silhueta estilizada do Supervisor (Capacete + Rosto + Ombros/Uniforme)
            float cx = camRect.x + camRect.width * 0.5f;
            float cy = camRect.y + camRect.height * 0.5f;
            float bobY = speaking ? Mathf.Sin(Time.realtimeSinceStartup * 8.0f) * 2.5f : 0f;

            // Tronco / Uniforme colorido do setor
            GUI.color = prof.UniformCol;
            GUI.DrawTexture(new Rect(cx - 48f, cy + 20f + bobY * 0.5f, 96f, 60f), Texture2D.whiteTexture);
            // Faixa refletiva sutil de segurança no uniforme
            GUI.color = new Color(0.95f, 0.92f, 0.32f, 0.85f);
            GUI.DrawTexture(new Rect(cx - 44f, cy + 46f + bobY * 0.5f, 88f, 6f), Texture2D.whiteTexture);
            // Pescoço e cabeça
            GUI.color = new Color(0.86f, 0.70f, 0.58f, 1f);
            GUI.DrawTexture(new Rect(cx - 10f, cy + 8f + bobY, 20f, 16f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 23f, cy - 30f + bobY, 46f, 44f), Texture2D.whiteTexture);
            // Olhos e boca animada quando falando!
            GUI.color = new Color(0.12f, 0.14f, 0.18f, 1f);
            GUI.DrawTexture(new Rect(cx - 12f, cy - 13f + bobY, 6f, 5f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx + 6f,  cy - 13f + bobY, 6f, 5f), Texture2D.whiteTexture);
            float mouthH = speaking ? (4f + 7f * NpcVoiceSynthesizer.GetFrequencyBarLevel(7, 14, Time.realtimeSinceStartup)) : 3f;
            GUI.DrawTexture(new Rect(cx - 8f, cy + 2f - mouthH * 0.3f + bobY, 16f, mouthH), Texture2D.whiteTexture);
            // Capacete NR-06 na cor oficial da chefia
            GUI.color = prof.HelmetCol;
            GUI.DrawTexture(new Rect(cx - 27f, cy - 48f + bobY, 54f, 22f), Texture2D.whiteTexture);
            GUI.DrawTexture(new Rect(cx - 33f, cy - 29f + bobY, 66f, 6f), Texture2D.whiteTexture);
            GUI.color = prevCol;

            GUILayout.Space(6);
            GUILayout.Label(prof.ShortName, _videoTitleStyle);
            GUILayout.Label(prof.RoleTag, _smallCenterStyle);

            GUILayout.Space(8);
            GUILayout.Label(speaking ? "Frequência de Voz (Ativa)" : "Frequência de Voz (Standby)", _smallCenterStyle);

            // Medidor de Frequência Vocal Animado (14 barras em tempo real!)
            Rect waveRect = GUILayoutUtility.GetRect(175, 58);
            GUI.DrawTexture(waveRect, _texVideoBg);
            const int barCount = 14;
            float padX = 8f;
            float gap = 3f;
            float barW = (waveRect.width - padX * 2f - gap * (barCount - 1)) / barCount;
            float maxBarH = waveRect.height - 12f;
            float now = Time.realtimeSinceStartup;
            for (int b = 0; b < barCount; b++)
            {
                float lvl = NpcVoiceSynthesizer.GetFrequencyBarLevel(b, barCount, now);
                float bh = Mathf.Max(4f, maxBarH * lvl);
                float bx = waveRect.x + padX + b * (barW + gap);
                float by = waveRect.y + (waveRect.height - bh) * 0.5f;
                GUI.DrawTexture(new Rect(bx, by, barW, bh), speaking ? _texWaveBar : _texWaveIdle);
            }

            GUILayout.EndVertical();

            GUILayout.Space(10);

            // --- COLUNA DIREITA: FALA + 6 TEMAS DIRECIONADOS + PERGUNTA LIVRE ---
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));

            // Fala única limpa e autoajustável (NUNCA corta texto!)
            GUILayout.BeginVertical(_cardStyle, GUILayout.MinHeight(112));
            GUILayout.Label(_npcReply, _bodyStyle);
            GUILayout.EndVertical();

            GUILayout.Space(8);
            GUILayout.Label("Escolha um tema para conversar com a chefia:", _headerStyle);

            var topics = prof.Topics;
            for (int row = 0; row < topics.Length; row += 2)
            {
                GUILayout.BeginHorizontal();
                if (GUILayout.Button(topics[row].Label, GUILayout.Height(34)))
                    AskActiveNpc(topics[row].Prompt);
                if (row + 1 < topics.Length)
                {
                    if (GUILayout.Button(topics[row + 1].Label, GUILayout.Height(34)))
                        AskActiveNpc(topics[row + 1].Prompt);
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.Label("Ou faça uma pergunta livre:", _bodyStyle);
            GUILayout.BeginHorizontal();
            _npcQuestion = GUILayout.TextField(_npcQuestion, GUILayout.Height(34), GUILayout.ExpandWidth(true));
            GUI.enabled = !_npcLoading && !string.IsNullOrWhiteSpace(_npcQuestion);
            if (GUILayout.Button(_npcLoading ? "..." : "Enviar", _primaryBtnStyle, GUILayout.Width(104), GUILayout.Height(34)))
            {
                AskActiveNpc(_npcQuestion);
            }
            GUI.enabled = true;
            GUILayout.EndHorizontal();

            GUILayout.EndVertical();
            GUILayout.EndHorizontal();
        }

        private void AskActiveNpc(string question)
        {
            if (string.IsNullOrWhiteSpace(question)) return;
            _npcQuestion = "";
            bool isFemaleNpc = _activeStation.itemId == "NPC_Fernanda" || _activeStation.itemId == "NPC_Helena" || _activeStation.itemId == "NPC_Logistica";
            JotaRadioClient client = _activeStation.jotaClient != null ? _activeStation.jotaClient : jotaClient;
            if (client != null)
            {
                _npcLoading = true;
                _npcReply = "Analisando os indicadores do turno...";
                string persona = !string.IsNullOrEmpty(_activeStation.npcPersona) ? _activeStation.npcPersona : _activeStation.displayLabel;
                client.AskManager(_activeStation.itemId, persona, question, reply =>
                {
                    _npcLoading = false;
                    _npcReply = reply;
                    IndustrialAudioEngine.PlayChime(true);
                    NpcVoiceSynthesizer.Speak(reply, isFemaleNpc);
                });
            }
            else
            {
                _npcReply = BuildInstantNpcBriefing(_activeStation.itemId, _runner);
                IndustrialAudioEngine.PlayChime(true);
                NpcVoiceSynthesizer.Speak(_npcReply, isFemaleNpc);
            }
        }

        private static string BuildInstantNpcBriefing(string npcId, SimulationRunner runner)
        {
            var s = runner != null ? runner.Session : null;
            var snap = runner != null ? runner.LatestSnapshot : null;
            string oee = snap != null ? $"{snap.Oee.GlobalPct:0.0}%" : "--";
            string garg = snap != null ? snap.Gargalo : "Linha_B";

            if (npcId == "NPC_Fernanda")
            {
                return (s != null && !s.epiEquipado)
                    ? "Fernanda (Eng. SST): Bem-vindo ao turno! Antes de cruzar o portão ou ir ao Galpão 2 de Logística, retire seus 3 EPIs com CA válido direto na Máquina Dispenser NR-06 aqui no Vestiário [E]. Depois, confira o Departamento de Manutenção (LOTO 380V) sob o mezanino!"
                    : $"Fernanda (Eng. SST): Ótimo, seus EPIs NR-06 estão ativos! Com OEE em {oee}, priorize o bloqueio LOTO 380V na Manutenção sob o mezanino, a cortina de luz NR-12 na Linha C e a Central CONAMA 275 no Galpão 2 (Logística).";
            }
            if (npcId == "NPC_Carlos")
            {
                return $"Carlos (Supervisor de Produção): Olha o painel SCADA — estamos com OEE em {oee} e gargalo na {garg}! Faça o diagnóstico 5S nas linhas, aplique SMED na Linha B para derrubar o setup de 150 s para ≤ 55 s e verifique o abastecimento vindo do Galpão 2!";
            }
            if (npcId == "NPC_Helena")
            {
                return $"Helena (Supervisora PCP · 2º Andar): Bem-vindo ao Escritório do PCP! Aqui planejamos as Ordens de Produção (OP-408, 409 e 410), o Kanban puxado e a Lei de Little. Confira o Painel Kanban Digital 4K ao meu lado (OEE atual: {oee}), consulte nossos analistas e valide o estoque FIFO lá no Galpão 2 (Logística)!";
            }
            if (npcId == "NPC_Manutencao")
            {
                return $"Marcos (Líder de Manutenção · NR-10/12): Bem-vindo ao Departamento de Manutenção sob o mezanino! Aqui executamos o bloqueio LOTO 380V em 4 passos (Energia Zero) antes de qualquer intervenção elétrica ou mecânica, além de cuidar da confiabilidade (MTBF/MTTR) das Linhas A, B e C.";
            }
            if (npcId == "NPC_Logistica")
            {
                return $"Juliana (Supervisora de Logística · Galpão 2): Bem-vindo ao Centro Logístico! Aqui controlamos as Docas de Recebimento (Entrada), Conferência NF×OP, Porta-Paletes verticais, Picking Kanban/FIFO, Central CONAMA 275 e Docas de Expedição com caminhões e Empilhadeiras NR-11 (Contrapeso e Retrátil — tecla [G] engata paletes)!";
            }
            if (npcId == "NPC_Conferente")
            {
                return $"Paulo (Conferente de Recebimento · Docas 01–02): Olá! Aqui conferimos cada caminhão que chega contra a Nota Fiscal e a Ordem de Produção (OP). Se houver divergência de quantidade, validade ou código, segregamos o lote imediatamente para Quarentena antes de endereçar na RUA A!";
            }
            return $"Roberto (Líder do 2º Turno): O pessoal do turno anterior reclamou de fadiga na Linha B. Ajuste a bancada pantográfica NR-17, participe do DDS aqui no painel de Gestão à Vista, valide o terminal CLP Smart 4.0 no CCO e feche a Auditoria MSEP com entrega do .simlab v3! (OEE atual: {oee})";
        }

        // ---------------------------------------------------------------------
        // BLOCO 2: CONFERÊNCIA DE 6 LOTES & POKA-YOKE
        // ---------------------------------------------------------------------

        private void DrawB2Conferencia()
        {
            EnsureB2OrderForSeed(_runner.Session != null ? _runner.Session.seed : "B2_SEED_2027");
            GUILayout.Label("Bloco 2 (ENC 05–06) · Inspeção Documental OP x Lote & Desenho Técnico", _headerStyle);
            GUILayout.Box(
                "DESENHO TÉC. REV. 03 (OP-408/409/410): Parafuso M6x20 (+-0,2 mm) · Bucha PA66 12 mm (Qtd exata NF) · Aço SAE 1020 · Anel NBR (validade vigente) · Conector 24V (não aceitar 12V!).",
                _bodyStyle);
            GUILayout.Label("Segregue para QUARENTENA os lotes não conformes (ordem embaralhada pela sua Seed individual):", _bodyStyle);
            GUILayout.Space(4);

            for (int pos = 0; pos < _b2DisplayOrder.Length; pos++)
            {
                int i = _b2DisplayOrder[pos];
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"<b>{B2Lotes[i].Lote}</b> — {B2Lotes[i].Spec}\n<i>{B2Lotes[i].Measured}</i>", _bodyStyle, GUILayout.ExpandWidth(true));
                _b2QuarantineChoice[i] = GUILayout.Toggle(_b2QuarantineChoice[i], _b2QuarantineChoice[i] ? "QUARENTENA" : "Aprovar", "Button", GUILayout.Width(115), GUILayout.Height(34));
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Validar Conferência dos 6 Lotes", _primaryBtnStyle, GUILayout.Height(36)))
            {
                int hits = 0;
                for (int i = 0; i < B2Lotes.Length; i++)
                    if (_b2QuarantineChoice[i] == B2Lotes[i].ShouldQuarantine) hits++;

                if (hits == B2Lotes.Length)
                {
                    var detalhe = new Dictionary<string, object>
                    {
                        ["acertos"] = hits,
                        ["total"] = B2Lotes.Length
                    };
                    _runner.MarkMissionCompleted("B2_CONF_DETALHE", detalhe);
                    _runner.MarkMissionCompleted("B2_CONF_OP", true);
                    _runner.MarkMissionCompleted("B2_CONF_QUAR", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = "PERFEITO! 6/6 lotes classificados corretamente contra o Desenho Téc. Rev. 03! Resultado SINCRONIZADO AUTOMATICAMENTE no PRAXIS ERP (T06)!";
                    NpcVoiceSynthesizer.Speak("Perfeito! Todos os 6 lotes foram classificados corretamente e sincronizados automaticamente no PRAXIS ERP!", false);
                    if (_player != null) _player.ShowToast("Bloco 2: Conferência 6/6 concluída e sincronizada no PRAXIS ERP!");
                }
                else
                {
                    _runner.RecordMissionError("B2_CONF_OP", $"{hits}/6 acertos na conferência OP x Lote.");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = $"Atenção: {hits}/6 acertos. Conferir divergência de quantidade NF, validade vencida e tensão 12V vs 24V no Desenho Téc. Rev. 03.";
                }
            }
            if (GUILayout.Button("Baixar CSV (opcional)", GUILayout.Width(195), GUILayout.Height(36)))
            {
                var rows = new List<(string Code, string Spec, string Measured, bool ShouldApprove, bool UserApproved)>();
                for (int pos = 0; pos < _b2DisplayOrder.Length; pos++)
                {
                    int i = _b2DisplayOrder[pos];
                    rows.Add((B2Lotes[i].Lote, B2Lotes[i].Spec, B2Lotes[i].Measured, !B2Lotes[i].ShouldQuarantine, !_b2QuarantineChoice[i]));
                }
                string safeTeam = SimlabSerializer.SanitizeFilePart(_runner.Session.equipe);
                string path = _runner.ExportCsvToFolder($"Espelho_RNC_B2_{safeTeam}", SimlabSerializer.BuildEspelhoRncCsv(_runner.Session, rows));
                IndustrialAudioEngine.PlayChime(true);
                _feedback = $"Cópia CSV baixada ({Path.GetFileName(path)}). Seus dados já estão sincronizados automaticamente no PRAXIS ERP!";
            }
            GUILayout.EndHorizontal();
        }

        private void DrawB2PokaYoke()
        {
            GUILayout.Label("Bloco 2 (ENC 07–08) · Implantação de Dispositivo Poka-Yoke", _headerStyle);
            GUILayout.Label("Peças montadas invertidas estão escapando na Linha A/B. Escolha a solução Poka-Yoke definitiva:", _bodyStyle);
            GUILayout.Space(8);

            string[] opts =
            {
                "A) Colocar apenas um cartaz pedindo mais atenção aos operadores.",
                "B) Instalar pino-guia assimétrico + sensor óptico + desviador automático de rejeito NOK na esteira.",
                "C) Aumentar a velocidade da esteira para compensar as peças perdidas."
            };
            for (int i = 0; i < opts.Length; i++)
            {
                if (GUILayout.Toggle(_b2PokaChoice == i, opts[i], "Button", GUILayout.Height(38)))
                    _b2PokaChoice = i;
            }

            GUILayout.Space(8);
            if (GUILayout.Button("Instalar Solução nas Linhas", _primaryBtnStyle, GUILayout.Height(34)))
            {
                if (_b2PokaChoice == 1)
                {
                    _runner.MarkMissionCompleted("B2_POKAYOKE", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = "POKA-YOKE ATIVO! Desviador físico instalado nas esteiras (peças NOK agora são segregadas automaticamente) e Qualidade próxima de 99%!";
                    if (_player != null) _player.ShowToast("Poka-Yoke instalado! Observe as esteiras desviando peças NOK automaticamente.");
                }
                else
                {
                    _runner.RecordMissionError("B2_POKAYOKE", $"Alternativa incorreta selecionada (índice {_b2PokaChoice}).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "Essa ação não impede fisicamente o erro humano. Poka-Yoke verdadeiro torna a montagem incorreta impossível ou detectada na hora!";
                }
            }
        }

        // ---------------------------------------------------------------------
        // BLOCO 3: ERGONOMIA NR-17 (TETO R$ 3.500) & PAINEL LOTO 380V (NR-10/NR-12)
        // ---------------------------------------------------------------------

        private void DrawB3Ergonomia()
        {
            GUILayout.Label("Bloco 3 (ENC 09–10) · Adequação Ergonômica NR-17 (Linha B · Teto R$ 3.500)", _headerStyle);
            GUILayout.Label("Elimine a sobrecarga lombar na Linha B respeitando NR-11/NR-17 e o orçamento máximo de R$ 3.500:", _bodyStyle);
            GUILayout.Space(6);

            GUILayout.Label($"1. Altura da bancada de trabalho: {_b3BenchHeightCm:0} cm  (faixa NR-17 recomendada: 90 a 102 cm)", _bodyStyle);
            _b3BenchHeightCm = GUILayout.HorizontalSlider(_b3BenchHeightCm, 65f, 115f);
            GUILayout.Space(6);

            GUILayout.BeginHorizontal();
            GUILayout.Label("2. Limite de peso por levantamento manual (NR-11/17):", _bodyStyle, GUILayout.Width(355));
            if (GUILayout.Toggle(_b3MaxLoadKg == 15, "15 kg", "Button", GUILayout.Width(80))) _b3MaxLoadKg = 15;
            if (GUILayout.Toggle(_b3MaxLoadKg == 20, "20 kg", "Button", GUILayout.Width(80))) _b3MaxLoadKg = 20;
            if (GUILayout.Toggle(_b3MaxLoadKg == 30, "30 kg", "Button", GUILayout.Width(80))) _b3MaxLoadKg = 30;
            GUILayout.EndHorizontal();
            GUILayout.Space(6);

            GUILayout.Label("3. Recursos Ergonômicos (Teto Orçamentário do Setor: R$ 3.500):", _headerStyle);
            _b3MesaPantografica  = GUILayout.Toggle(_b3MesaPantografica,  "  Mesa Pantográfica Regulável (R$ 1.800) — Eleva carga à altura da cintura");
            _b3UsePalletJack     = GUILayout.Toggle(_b3UsePalletJack,     "  Paleteira Hidráulica NR-11 (R$ 1.100) — Elimina transporte manual de paletes");
            _b3MicroPauses       = GUILayout.Toggle(_b3MicroPauses,       "  Rodízio de tarefas e micropausas (R$ 0) — Recuperação muscular NR-17");
            _b3BracoRoboticoLuxo = GUILayout.Toggle(_b3BracoRoboticoLuxo, "  Braço Robótico Colaborativo Importado (R$ 4.800) — Excede o orçamento!");

            int custoTotal = (_b3MesaPantografica ? 1800 : 0) + (_b3UsePalletJack ? 1100 : 0) + (_b3BracoRoboticoLuxo ? 4800 : 0);
            int reducaoFadiga = (_b3BenchHeightCm >= 90f && _b3BenchHeightCm <= 102f ? 26 : 0)
                              + (_b3MaxLoadKg <= 20 ? 12 : 0)
                              + (_b3MesaPantografica ? 14 : 0)
                              + (_b3UsePalletJack ? 10 : 0)
                              + (_b3MicroPauses ? 8 : 0);
            GUILayout.Space(6);
            GUILayout.Label($"Orçamento utilizado: <b>R$ {custoTotal} / R$ 3.500</b>  |  Redução estimada de sobrecarga lombar: <b>-{reducaoFadiga}%</b>", _headerStyle);
            GUILayout.Space(8);

            if (GUILayout.Button("Aplicar Melhoria Ergonômica NR-17", _primaryBtnStyle, GUILayout.Height(36)))
            {
                bool heightOk = _b3BenchHeightCm >= 90f && _b3BenchHeightCm <= 102f;
                bool loadOk   = _b3MaxLoadKg <= 20;
                bool budgetOk = custoTotal <= 3500;
                bool kitOk    = _b3MesaPantografica && _b3UsePalletJack && _b3MicroPauses;

                if (!budgetOk)
                {
                    _runner.RecordMissionError("B3_ERGO", $"Orçamento excedido (R$ {custoTotal} > R$ 3.500).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = $"ORÇAMENTO ESTOURADO (R$ {custoTotal} > R$ 3.500)! Remova o Braço Robótico de luxo e combine soluções de alto custo-benefício (Mesa + Paleteira + Micropausas = R$ 2.900).";
                }
                else if (heightOk && loadOk && kitOk)
                {
                    var cfg = new Dictionary<string, object>
                    {
                        ["alturaCm"] = Mathf.RoundToInt(_b3BenchHeightCm),
                        ["pesoKg"] = _b3MaxLoadKg,
                        ["transporte"] = "Mesa Pantografica + Paleteira NR-11",
                        ["reducao"] = reducaoFadiga,
                        ["custoTotal"] = custoTotal
                    };
                    _runner.MarkMissionCompleted("B3_ERGO_CONFIG", cfg);
                    _runner.MarkMissionCompleted("B3_ERGO", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = $"NR-17 APROVADA (R$ {custoTotal} <= R$ 3.500 | -{reducaoFadiga}% fadiga)! Mesa pantográfica, paleteira e micropausas ativos na Linha B!";
                    if (_player != null) _player.ShowToast("Ergonomia NR-17 aplicada na Linha B dentro do orçamento! Performance sustentada.");
                }
                else
                {
                    _runner.RecordMissionError("B3_ERGO", $"Parâmetros fora da NR-17 (alt={_b3BenchHeightCm:0}cm, carga={_b3MaxLoadKg}kg).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "Ajuste incompleto: deixe a bancada entre 90–102 cm, limite de carga <= 20 kg e ative Mesa Pantográfica + Paleteira + Micropausas.";
                }
            }
        }

        private void DrawB5Loto()
        {
            GUILayout.Label("Bloco 3/5 (ENC 10 & 16) · Bloqueio de Energias Perigosas LOTO (NR-10 / NR-12)", _headerStyle);
            GUILayout.Label("Execute os 4 passos obrigatórios de LOTO no Painel 380V NA ORDEM EXATA de segurança:", _bodyStyle);
            GUILayout.Space(8);

            string[] steps =
            {
                "1. Desligar e seccionar o disjuntor geral 380V",
                "2. Aplicar cadeado de bloqueio individual na alavanca",
                "3. Fixar etiqueta de identificação (Tagout com nome/setor)",
                "4. Testar energia zero (acionar botoeira e medir tensão = 0V)"
            };

            GUILayout.Label($"Progresso LOTO: {_lotoStep}/4 passos validados", _headerStyle);
            for (int i = 0; i < steps.Length; i++)
            {
                bool done = i < _lotoStep;
                string prefix = done ? "[CONCLUÍDO] " : "";
                GUI.enabled = !done;
                if (GUILayout.Button(prefix + steps[i], GUILayout.Height(34)))
                {
                    if (i == _lotoStep)
                    {
                        _lotoStep++;
                        IndustrialAudioEngine.PlayChime(true);
                        if (_lotoStep == 4)
                        {
                            _runner.MarkMissionCompleted("B5_LOTO", true);
                            _activeStation.MarkVisualFixed();
                            _feedback = "LOTO 100% VALIDADO! Painel 380V em Estado de Energia Zero — risco elétrico e sobretemperatura NR-12 controlados!";
                            if (_player != null) _player.ShowToast("LOTO 4/4 concluído com segurança! Critério C1 SST atualizado.");
                        }
                        else
                        {
                            _feedback = $"Passo {_lotoStep} validado! Avance para o próximo passo seguro.";
                        }
                    }
                    else
                    {
                        _runner.RecordMissionError("B5_LOTO", $"Sequência LOTO fora de ordem (clicou passo {i + 1}, esperado {_lotoStep + 1}).");
                        IndustrialAudioEngine.PlayChime(false);
                        _lotoStep = 0;
                        _feedback = "ERRO DE SEGURANÇA NR-10/NR-12! Sequência fora de ordem — reinicie o procedimento LOTO desde o Passo 1!";
                    }
                }
                GUI.enabled = true;
            }
        }

        // ---------------------------------------------------------------------
        // BLOCO 4: KANBAN/FIFO, SETUP SMED (LAB. PLÁSTICOS) & CONAMA 275
        // ---------------------------------------------------------------------

        private void DrawB4Kanban()
        {
            GUILayout.Label("Bloco 4 (ENC 11) · Sistema Puxado Kanban, FIFO e Lei de Little (Galpão 2)", _headerStyle);
            GUILayout.Label("Configure o abastecimento puxado do Supermercado Kanban para eliminar rupturas e excesso de estoque (WIP):", _bodyStyle);
            GUILayout.Space(8);

            _b4FifoEnabled = GUILayout.Toggle(_b4FifoEnabled, " Ativar Flow-Rack FIFO (PEPS: Primeiro que Entra, Primeiro que Sai)");
            GUILayout.Space(6);
            GUILayout.Label($"Ponto de Pedido / Cartões Kanban (caixas no buffer): {_b4ReorderPoint} cartões  (ideal: 2 ou 3)", _bodyStyle);
            _b4ReorderPoint = Mathf.RoundToInt(GUILayout.HorizontalSlider(_b4ReorderPoint, 0, 6));
            GUILayout.Space(6);
            GUILayout.Label($"Limite Máximo de WIP na Planta: {_b4MaxWip} peças  (meta enxuta: 6 a 12 peças)", _bodyStyle);
            _b4MaxWip = Mathf.RoundToInt(GUILayout.HorizontalSlider(_b4MaxWip, 4, 24));
            GUILayout.Space(10);

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Implantar Kanban & Acionar Milk Run", _primaryBtnStyle, GUILayout.Height(36)))
            {
                if (_b4FifoEnabled && _b4ReorderPoint >= 2 && _b4ReorderPoint <= 3 && _b4MaxWip >= 6 && _b4MaxWip <= 12)
                {
                    var kbSim = new Dictionary<string, object>
                    {
                        ["fluxo"] = "puxado",
                        ["cartoes"] = _b4ReorderPoint,
                        ["cicloMilkRunMin"] = 18,
                        ["rupturas"] = 0,
                        ["wipTotal"] = _b4MaxWip
                    };
                    _runner.MarkMissionCompleted("B4_KANBAN_SIM", kbSim);
                    _runner.MarkMissionCompleted("B4_KANBAN", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = "FLUXO PUXADO KANBAN ATIVO! Lead Time reduzido pela Lei de Little e resultado SINCRONIZADO AUTOMATICAMENTE no PRAXIS ERP (T12)!";
                    NpcVoiceSynthesizer.Speak("Fluxo puxado Kanban ativo! Dados sincronizados automaticamente no PRAXIS ERP!", false);
                    if (_player != null) _player.ShowToast("Kanban/FIFO implantado e sincronizado no PRAXIS ERP!");
                }
                else
                {
                    _runner.RecordMissionError("B4_KANBAN", $"Parâmetros Kanban incorretos (FIFO={_b4FifoEnabled}, cartões={_b4ReorderPoint}, WIP={_b4MaxWip}).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "Revise os parâmetros: ative FIFO, defina Cartões/Ponto de Pedido em 2–3 e limite o WIP entre 6–12 peças.";
                }
            }
            if (GUILayout.Button("Baixar CSV (opcional)", GUILayout.Width(195), GUILayout.Height(36)))
            {
                string safeTeam = SimlabSerializer.SanitizeFilePart(_runner.Session.equipe);
                string path = _runner.ExportCsvToFolder(
                    $"Kanban_FIFO_B4_{safeTeam}",
                    SimlabSerializer.BuildKanbanFifoCsv(_runner.Session, _runner.LatestSnapshot, _b4ReorderPoint, _b4MaxWip, 18, _b4FifoEnabled));
                IndustrialAudioEngine.PlayChime(true);
                _feedback = $"Cópia CSV baixada ({Path.GetFileName(path)}). Seus dados já estão sincronizados automaticamente no PRAXIS ERP!";
            }
            GUILayout.EndHorizontal();
        }

        private void DrawB4Smed()
        {
            GUILayout.Label("Bloco 4 (ENC 12 · Lab. Plásticos) · Troca Rápida de Ferramenta (SMED · Meta <= 55 s)", _headerStyle);
            GUILayout.Label("1) Classifique cada atividade em INTERNA (máquina parada NR-12) ou EXTERNA (preparada fora). 2) Aplique agilização mecânica (Estágio 4 SMED) para atingir <= 55 s:", _bodyStyle);
            GUILayout.Space(6);

            int internalSec = 0;
            for (int i = 0; i < SmedTasks.Length; i++)
            {
                if (!_smedExternal[i]) internalSec += SmedTasks[i].Sec;
                GUILayout.BeginHorizontal("box");
                GUILayout.Label($"{SmedTasks[i].Task} ({SmedTasks[i].Sec}s)", _bodyStyle, GUILayout.ExpandWidth(true));
                _smedExternal[i] = GUILayout.Toggle(_smedExternal[i], _smedExternal[i] ? "EXTERNA (Fora)" : "INTERNA (Parada)", "Button", GUILayout.Width(145), GUILayout.Height(26));
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            GUILayout.Label("Estágio 4 SMED — Agilizar Setup Interno sem violar NR-12:", _headerStyle);
            _smedQuickClamps = GUILayout.Toggle(_smedQuickClamps, " Instalar grampos de engate rápido 1/4 de volta no molde (-10 s no aperto interno)");
            _smedStopGauge   = GUILayout.Toggle(_smedStopGauge,   " Implantar batente mecânico de centragem fixa / preset (-8 s no ajuste fino da 1ª peça)");
            int finalInternalSec = Mathf.Max(20, internalSec - (_smedQuickClamps ? 10 : 0) - (_smedStopGauge ? 8 : 0));
            double reducaoPct = Math.Round((150.0 - finalInternalSec) * 100.0 / 150.0, 1);

            GUILayout.Space(4);
            GUILayout.Label($"Tempo de Máquina Parada Calculado: <b>{finalInternalSec} s</b>  (Antes: 150 s | Redução: -{reducaoPct:0.0}% | Meta ENC 12: <= 55 s)", _headerStyle);
            GUILayout.Space(6);

            bool validLogic = true;
            for (int i = 0; i < SmedTasks.Length; i++)
                if (!SmedTasks[i].IdealExternal && _smedExternal[i]) validLogic = false;

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Validar Plano SMED na Linha B (<= 55 s)", _primaryBtnStyle, GUILayout.Height(36)))
            {
                if (!validLogic)
                {
                    _runner.RecordMissionError("B4_MILKRUN_SMED", "Tentativa de executar tarefa interna de molde com máquina ligada (violação NR-12).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "VIOLAÇÃO NR-12! Soltar/fixar o molde na placa e testar a 1ª peça exigem máquina parada e travada (atividades INTERNAS).";
                }
                else if (finalInternalSec <= 55)
                {
                    var smedDet = new Dictionary<string, object>
                    {
                        ["depoisSeg"] = finalInternalSec,
                        ["reducaoPct"] = reducaoPct,
                        ["milkRunModo"] = "Puxado"
                    };
                    _runner.MarkMissionCompleted("B4_SMED_DETALHE", smedDet);
                    _runner.MarkMissionCompleted("B4_SMED_DEPOIS_SEG", finalInternalSec);
                    _runner.MarkMissionCompleted("B4_MILKRUN_SMED", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = $"SMED APROVADO! Setup reduzido de 150 s para {finalInternalSec} s (-{reducaoPct:0.0}%) com NR-12 — SINCRONIZADO AUTOMATICAMENTE no PRAXIS ERP (T13)!";
                    NpcVoiceSynthesizer.Speak($"SMED aprovado! Setup reduzido para {finalInternalSec} segundos respeitando a NR 12 e sincronizado no PRAXIS ERP!", false);
                    if (_player != null) _player.ShowToast($"Setup SMED reduzido para {finalInternalSec} s e sincronizado no PRAXIS ERP!");
                }
                else
                {
                    _runner.RecordMissionError("B4_MILKRUN_SMED", $"Tempo SMED acima da meta ({finalInternalSec} s > 55 s).");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = $"Setup ainda acima da meta ({finalInternalSec} s > 55 s). Converta preparação/etiquetas para EXTERNA e ative engate rápido + batente fixo!";
                }
            }
            if (GUILayout.Button("Baixar CSV (opcional)", GUILayout.Width(195), GUILayout.Height(36)))
            {
                string safeTeam = SimlabSerializer.SanitizeFilePart(_runner.Session.equipe);
                string path = _runner.ExportCsvToFolder(
                    $"SMED_Fluxo_B4_{safeTeam}",
                    SimlabSerializer.BuildSmedFluxoCsv(_runner.Session, 150, finalInternalSec, reducaoPct,
                        _smedExternal[1], _smedExternal[0], _smedQuickClamps, _smedStopGauge, validLogic));
                IndustrialAudioEngine.PlayChime(true);
                _feedback = $"Cópia CSV baixada ({Path.GetFileName(path)}). Seus dados já estão sincronizados automaticamente no PRAXIS ERP!";
            }
            GUILayout.EndHorizontal();
        }

        private void DrawB4Conama()
        {
            GUILayout.Label("Bloco 4 (ENC 13–14) · Triagem de Resíduos CONAMA 275 / NR-25 (Galpão 2)", _headerStyle);
            GUILayout.Label("Classifique os 6 resíduos (atenção à contaminação cruzada!) e valide Dique de Contenção + Logística Reversa:", _bodyStyle);
            GUILayout.Space(6);

            for (int i = 0; i < ConamaItems.Length; i++)
            {
                GUILayout.BeginHorizontal("box");
                GUILayout.Label(ConamaItems[i].Item, _bodyStyle, GUILayout.Width(350));
                if (GUILayout.Button(ConamaColors[_conamaChoice[i]], GUILayout.Height(28)))
                {
                    _conamaChoice[i] = (_conamaChoice[i] + 1) % ConamaColors.Length;
                }
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(6);
            _conamaDiqueClasseI    = GUILayout.Toggle(_conamaDiqueClasseI,    "  Garantir Dique de Contenção Classe I sob tambores/resíduos perigosos com óleo (NR-25)");
            _conamaLogisticaReversa = GUILayout.Toggle(_conamaLogisticaReversa, "  Ativar Logística Reversa de Caixas KLT retornáveis com fornecedor (PNRS)");
            GUILayout.Space(8);

            if (GUILayout.Button("Validar Segregação Ambiental CONAMA 275", _primaryBtnStyle, GUILayout.Height(36)))
            {
                int hits = 0;
                for (int i = 0; i < ConamaItems.Length; i++)
                    if (_conamaChoice[i] == ConamaItems[i].CorrectColorIdx) hits++;

                if (hits == ConamaItems.Length && _conamaDiqueClasseI && _conamaLogisticaReversa)
                {
                    _runner.MarkMissionCompleted("B4_RESIDUOS", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = "ECOPONTO CONAMA 100% CONFORME (6/6 + Dique Classe I + Logística Reversa)! Critério C4_CONAMA validado!";
                    if (_player != null) _player.ShowToast("Triagem CONAMA 275 validada (6/6)! Ecoponto regularizado.");
                }
                else if (hits < ConamaItems.Length)
                {
                    _runner.RecordMissionError("B4_RESIDUOS", $"Classificação CONAMA com {hits}/6 acertos.");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = $"Atenção: {hits}/6 acertos. Embalagem plástica SUJA com óleo/solvente vai no LARANJA (Perigoso NR-25), nunca no reciclável limpo!";
                }
                else
                {
                    _runner.RecordMissionError("B4_RESIDUOS", "Faltou ativar Dique de Contenção Classe I e/ou Logística Reversa KLT.");
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "Segregação 6/6 correta, mas marque também o Dique de Contenção Classe I (NR-25) e a Logística Reversa de Caixas KLT (PNRS)!";
                }
            }
        }

        // ---------------------------------------------------------------------
        // BLOCO 5: TERMINAL CLP SMART 4.0 + COPILOTO CORPORATIVO DE IA (CCO)
        // ---------------------------------------------------------------------

        private void DrawB5Smart40Terminal()
        {
            GUILayout.BeginHorizontal();
            if (GUILayout.Toggle(_b5Tab == 0, "[CLP] Sensores & PDCA Smart 4.0 (ENC 15–16)", "Button", GUILayout.Height(32))) _b5Tab = 0;
            if (GUILayout.Toggle(_b5Tab == 1, "[IA] Terminal Corporativo PraxisOS / J.O.T.A.", "Button", GUILayout.Height(32))) _b5Tab = 1;
            GUILayout.EndHorizontal();
            GUILayout.Space(8);

            var snap = _runner.LatestSnapshot;
            if (_b5Tab == 0)
            {
                GUILayout.Label($"Leitura SCADA -> Pressão: {snap.Instrumentacao.PressaoBar:0.0} bar | Temp: {snap.Instrumentacao.TemperaturaC:0.0} °C | Nível: {snap.Instrumentacao.NivelPct:0}%", _headerStyle);
                GUILayout.Space(4);
                GUILayout.Label($"Corte Automático de Temperatura (NR-12): {_b5TempLimit:0} °C  (seguro: 65 a 80 °C)", _bodyStyle);
                _b5TempLimit = GUILayout.HorizontalSlider(_b5TempLimit, 50f, 105f);
                GUILayout.Space(4);
                GUILayout.Label($"Alarme de Sobrepressão Pneumática: {_b5PressLimit:0.0} bar  (seguro: 6.5 a 7.8 bar)", _bodyStyle);
                _b5PressLimit = GUILayout.HorizontalSlider(_b5PressLimit, 5.0f, 10.0f);

                GUILayout.Space(6);
                GUILayout.Label("Regras dos 3 Sensores no CLP (Ativar Malha Completa):", _headerStyle);
                _b5SensorIndutivo   = GUILayout.Toggle(_b5SensorIndutivo,   "  P1 · Sensor Indutivo — Detectar suporte metálico SAE 1020 na Linha A");
                _b5SensorOptico     = GUILayout.Toggle(_b5SensorOptico,     "  P2 · Sensor Óptico — Recalibrar leitura Poka-Yoke / falha da Linha B");
                _b5SensorCapacitivo = GUILayout.Toggle(_b5SensorCapacitivo, "  P3 · Sensor Capacitivo — Monitorar nível de polímero/reservatório");

                GUILayout.Space(6);
                GUILayout.Label("3 Ciclos PDCA da Melhoria 4.0:", _headerStyle);
                _b5PdcaPlan    = GUILayout.Toggle(_b5PdcaPlan,    "  Ciclo 1 (PLAN) — Definir limites seguros de temperatura e pressão no CLP");
                _b5PdcaDoCheck = GUILayout.Toggle(_b5PdcaDoCheck, "  Ciclo 2 (DO/CHECK) — Verificar restabelecimento do OEE e Andon no SCADA");
                _b5PdcaAct     = GUILayout.Toggle(_b5PdcaAct,     "  Ciclo 3 (ACT) — Padronizar alerta preditivo e registro no POP da planta");
                GUILayout.Space(8);

                if (GUILayout.Button("Gravar Parâmetros & 3 Ciclos PDCA no CLP Smart 4.0", _primaryBtnStyle, GUILayout.Height(36)))
                {
                    bool limitsOk  = _b5TempLimit >= 65f && _b5TempLimit <= 80f && _b5PressLimit >= 6.5f && _b5PressLimit <= 7.8f;
                    bool sensorsOk = _b5SensorIndutivo && _b5SensorOptico && _b5SensorCapacitivo;
                    bool pdcaOk    = _b5PdcaPlan && _b5PdcaDoCheck && _b5PdcaAct;
                    if (limitsOk && sensorsOk && pdcaOk)
                    {
                        var regras = new Dictionary<string, object>
                        {
                            ["p1"] = "Indutivo",
                            ["p2"] = "Optico",
                            ["p3"] = "Capacitivo",
                            ["pdcaCiclos"] = 3
                        };
                        _runner.MarkMissionCompleted("B5_SMART40_REGRAS", regras);
                        _runner.MarkMissionCompleted("B5_SMART40", true);
                        _activeStation.MarkVisualFixed();
                        IndustrialAudioEngine.PlayChime(true);
                        _feedback = "CLP SMART 4.0 CALIBRADO! Sensores Indutivo/Óptico/Capacitivo + 3 ciclos PDCA gravados e Sensor Óptico da Linha B restabelecido!";
                        if (_player != null) _player.ShowToast("Smart 4.0 & CLP configurados! Sensor da Linha B normalizado.");
                    }
                    else
                    {
                        _runner.RecordMissionError("B5_SMART40", $"Configuração CLP incompleta (limites={limitsOk}, sensores={sensorsOk}, pdca={pdcaOk}).");
                        IndustrialAudioEngine.PlayChime(false);
                        _feedback = "Ajuste incompleto: Temp 65–80 °C, Pressão 6.5–7.8 bar, ative os 3 sensores (Indutivo, Óptico e Capacitivo) e conclua os 3 ciclos PDCA!";
                    }
                }
            }
            else
            {
                GUILayout.Label("Terminal PraxisOS / J.O.T.A. — Copiloto Industrial com Telemetria Real do Turno", _headerStyle);
                GUILayout.Label($"Contexto injetado automaticamente -> OEE: {snap.Oee.GlobalPct:0.0}% | Gargalo: {snap.Gargalo} | WIP: {snap.Little.Wip} | LeadTime: {snap.Little.LeadTimeMin:0.00} min | Temp: {snap.Instrumentacao.TemperaturaC:0.0}°C", _bodyStyle);
                GUILayout.Space(6);
                _aiQuestion = GUILayout.TextField(_aiQuestion, GUILayout.Height(30));
                GUILayout.Space(6);

                GUI.enabled = !_aiLoading;
                if (GUILayout.Button(_aiLoading ? "Consultando Copiloto Industrial..." : "Enviar Consulta ao Terminal IA", _primaryBtnStyle, GUILayout.Height(32)))
                {
                    if (jotaClient != null)
                    {
                        _aiLoading = true;
                        _aiAnswer = "Processando telemetria do turno no servidor PraxisOS...";
                        jotaClient.AskManager("CCO_PraxisOS", "Copiloto Industrial MES/SCADA (PraxisOS)", _aiQuestion, reply =>
                        {
                            _aiLoading = false;
                            _aiAnswer = reply;
                            IndustrialAudioEngine.PlayChime(true);
                        });
                    }
                    else
                    {
                        _aiAnswer = $"[Modo Offline] Gargalo atual: {snap.Gargalo} (OEE {snap.Oee.GlobalPct:0.0}%). Verifique paradas de setup/5S e mantenha WIP enxuto pela Lei de Little.";
                    }
                }
                GUI.enabled = true;
                GUILayout.Space(8);
                GUILayout.Box(_aiAnswer, _bodyStyle, GUILayout.MinHeight(110));
            }
        }

        // ---------------------------------------------------------------------
        // BLOCO 5: AUDITORIA FINAL C1–C6 (ENC 17) & EXPORTAÇÃO AVA / DOCENTE
        // ---------------------------------------------------------------------

        private void DrawB5Auditoria()
        {
            var s = _runner.Session;
            CriteriaEvaluator.Evaluate(s);
            var resumo = CriteriaEvaluator.ComputeDowntimeSummary(s);
            var snap = _runner.LatestSnapshot;

            GUILayout.Label("Bloco 5 (ENC 17–20) · Auditoria Integrada MSEP (C1–C6) & Entrega Docente", _headerStyle);
            GUILayout.Label($"OEE Global: {snap.Oee.GlobalPct:0.0}%  |  Redução de Paradas: {resumo.ReducaoPct:0.0}% ({resumo.TotalAntes}s -> {resumo.TotalDepois}s)  |  Meta >=30%: {(resumo.MetaAtingida ? "ATINGIDA" : "PENDENTE")}", _bodyStyle);
            GUILayout.Space(6);

            string[] requiredCriteria = { "C1_SST_NR12", "C2_Qualidade", "C3_Fluxo", "C4_CONAMA", "C5_CausaRaiz", "C6_Etica" };
            var pendingList = new List<string>();
            foreach (var key in requiredCriteria)
            {
                string val = s.criterios.TryGetValue(key, out string cv) ? cv : "PEND";
                if (val != "OK") pendingList.Add($"{key}={val}");
                GUILayout.BeginHorizontal("box");
                GUILayout.Label(key, _bodyStyle, GUILayout.Width(200));
                GUILayout.Label($"<b>{val}</b>", _headerStyle);
                GUILayout.EndHorizontal();
            }

            GUILayout.Space(8);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Concluir Auditoria (B5_AUDIT)", _primaryBtnStyle, GUILayout.Height(36)))
            {
                if (pendingList.Count == 0)
                {
                    _runner.MarkMissionCompleted("B5_AUDIT", true);
                    _activeStation.MarkVisualFixed();
                    IndustrialAudioEngine.PlayChime(true);
                    _feedback = "AUDITORIA MSEP 6/6 APROVADA! Todos os critérios C1–C6 estão OK. Agora exporte o .simlab v3 (SHA-256) e os CSVs para o docente!";
                    if (_player != null) _player.ShowToast("Auditoria Final C1–C6 aprovada! Exporte seu .simlab v3.");
                }
                else
                {
                    _runner.RecordMissionError("B5_AUDIT", "Tentativa de concluir auditoria com critérios pendentes: " + string.Join(", ", pendingList));
                    IndustrialAudioEngine.PlayChime(false);
                    _feedback = "AUDITORIA BLOQUEADA! Regularize os critérios pendentes antes de fechar B5_AUDIT: " + string.Join(" | ", pendingList);
                }
            }
            if (GUILayout.Button("Exportar .simlab v3 + CSV", GUILayout.Height(36)))
            {
                string dir = SimulationRunner.ResolveExportFolder();
                string simPath = _runner.ExportSimlabToFolder("FINAL", dir);
                string safeTeam = SimlabSerializer.SanitizeFilePart(s.equipe);
                string csvPath = _runner.ExportCsvToFolder($"Telemetria_{safeTeam}_FINAL", SimlabSerializer.BuildTelemetryCsv(_runner.Engine.GetHistory(), s.seed), dir);
                IndustrialAudioEngine.PlayChime(true);
                _feedback = $"Arquivos salvos na Área de Trabalho!\n1) {Path.GetFileName(simPath)} (arraste no docente-auditoria.html)\n2) {Path.GetFileName(csvPath)}";
            }
            GUILayout.EndHorizontal();
        }
    }
}
