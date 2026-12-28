using System;
using System.Collections.Generic;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Card interativo da "Ronda de Paradas & Desperdícios" exclusivo do Encontro 03 (B1_ANTES):
    /// - Calibrado para Jovem Aprendiz (linguagem simples de chão de fábrica, sem jargão pesado!)
    /// - 4 Chamados reais espalhados entre Galpão 1 (Fases 1, 2 e 3) e Galpão 2 (Logística),
    ///   fazendo o aprendiz caminhar pela planta inteira para desenhar um Diagrama Espaguete real!
    /// - Registra cada chamado em Session.missoesBlocos["E03_Stop_*"] para auto-importação no PRAXIS ERP (T03).
    /// </summary>
    public sealed class DiagnosticStopModal : MonoBehaviour
    {
        public static DiagnosticStopModal Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._activeTarget != null;

        public static readonly string[] AllStopIds =
        {
            "E03_Stop_Fase1",
            "E03_Stop_Fase2",
            "E03_Stop_Fase3",
            "E03_Stop_Galpao2"
        };

        public static int CountCompleted(SimSessionState s)
        {
            if (s == null || s.missoesBlocos == null) return 0;
            int n = 0;
            for (int i = 0; i < AllStopIds.Length; i++)
            {
                if (s.missoesBlocos.TryGetValue(AllStopIds[i], out var v) && v is bool b && b) n++;
            }
            return n;
        }

        private sealed class StopSpec
        {
            public string ItemId;
            public string Badge;
            public string Title;
            public string PhaseLocation;
            public int DowntimeSec;
            public string SceneStory;
            public string Q1;
            public string[] Q1Opts;
            public int Q1Correct;
            public string Q1Hint;
            public string Q2;
            public string[] Q2Opts;
            public int Q2Correct;
            public string Q2Hint;
            public string ErpSummary;
        }

        private static readonly Dictionary<string, StopSpec> Specs = new Dictionary<string, StopSpec>(StringComparer.OrdinalIgnoreCase)
        {
            ["E03_Stop_Fase1"] = new StopSpec
            {
                ItemId = "E03_Stop_Fase1",
                Badge = "CHAMADO 1 DE 4 · PARADA 150 s",
                Title = "Troca de Molde Demorada na Fase 1 (Injetora PA66)",
                PhaseLocation = "Fase 1 · Injetora Termoplástica PA66 (Linha A)",
                DowntimeSec = 150,
                SceneStory = "O operador precisou parar a Injetora PA66 por 150 segundos (2 min e meio!) para trocar o molde da carcaça PV-400, porque só começou a procurar as ferramentas e o molde reserva DEPOIS que desligou a máquina.",
                Q1 = "1. Qual Desperdício Lean aparece mais forte quando a máquina fica parada esperando preparação?",
                Q1Opts = new[]
                {
                    "Espera (máquina parada aguardando troca e ferramentas)",
                    "Defeitos (peça saiu riscada na esteira)",
                    "Superprocessamento (fazer pintura extra)"
                },
                Q1Correct = 0,
                Q1Hint = "Dica: máquina desligada esperando ferramentas ou preparo é o clássico desperdício de ESPERA (tempo parado que não produz nenhuma peça!).",
                Q2 = "2. Nos 3 pilares do OEE, qual nota cai direto quando a máquina fica muito tempo PARADA?",
                Q2Opts = new[]
                {
                    "Qualidade (Q) — número de peças boas",
                    "Disponibilidade (D) — quanto % do turno a máquina ficou ligada trabalhando",
                    "Nenhuma, parar para procurar chave não muda o OEE"
                },
                Q2Correct = 1,
                Q2Hint = "Dica fácil: Disponibilidade (D) responde à pergunta 'A máquina ficou LIGADA ou PARADA?'. Mais paradas = Disponibilidade menor!",
                ErpSummary = "Anotado para o ERP (T03): Fase 1 (Injetora PA66) · 150 s parados · Motivo: Troca de molde lenta · Desperdício: Espera (impacta Disponibilidade D)."
            },
            ["E03_Stop_Fase2"] = new StopSpec
            {
                ItemId = "E03_Stop_Fase2",
                Badge = "CHAMADO 2 DE 4 · PARADA 45 s",
                Title = "Falta de Parafusos & Caminhada Longa na Fase 2 (Gargalo)",
                PhaseLocation = "Fase 2 · Submontagem (Linha B · Gargalo da Fábrica)",
                DowntimeSec = 45,
                SceneStory = "A Fase 2 (que já é a fase mais lenta — o Gargalo da fábrica!) parou 45 segundos porque faltaram parafusos M6 no Supermercado. O operador precisou sair da bancada e caminhar longe para buscar uma caixa nova.",
                Q1 = "1. Quando o OPERADOR sai andando longe pela fábrica atrás de parafusos, qual desperdício Lean é esse?",
                Q1Opts = new[]
                {
                    "Movimentação (pessoa andando à toa) + Espera (linha parada)",
                    "Apenas Superprodução",
                    "Talento não aproveitado"
                },
                Q1Correct = 0,
                Q1Hint = "Dica de ouro: PESSOA andando/procurando = MOVIMENTAÇÃO (aparece no Diagrama Espaguete!). Linha parada aguardando = ESPERA.",
                Q2 = "2. Como a Fase 2 é o GARGALO (funil) da fábrica, o que acontece se acelerarmos a Fase 1 antes dela?",
                Q2Opts = new[]
                {
                    "A fábrica entrega o dobro de atuadores PV-400 prontos",
                    "Apenas acumula uma montanha de carcaças paradas (Estoque/WIP) antes da Fase 2",
                    "Elimina automaticamente a falta de parafusos"
                },
                Q2Correct = 1,
                Q2Hint = "Pense num funil: jogar mais água em cima não faz sair mais rápido pela boca estreita — só enche o funil! Na fábrica, só cria pilha de estoque (WIP).",
                ErpSummary = "Anotado para o ERP (T03): Fase 2 (Submontagem · Gargalo) · 45 s parados · Motivo: Falta de material · Desperdício: Movimentação + Espera."
            },
            ["E03_Stop_Fase3"] = new StopSpec
            {
                ItemId = "E03_Stop_Fase3",
                Badge = "CHAMADO 3 DE 4 · PARADA 30 s",
                Title = "Microparada por Carcaça com Rebarba (NOK) na Fase 3",
                PhaseLocation = "Fase 3 · Célula Robótica & Teste Final (Linha C)",
                DowntimeSec = 30,
                SceneStory = "A Célula Robótica teve uma parada de 30 segundos porque chegaram 3 carcaças do PV-400 com rebarba fora do padrão (peças NOK), travando o encaixe e obrigando retrabalho manual.",
                Q1 = "1. Peças fora do padrão que travam a linha e precisam ser refeitas ou descartadas são qual desperdício Lean?",
                Q1Opts = new[]
                {
                    "Transporte (mover paletes)",
                    "Defeitos / Retrabalho (peças NOK)",
                    "Movimentação do operador"
                },
                Q1Correct = 1,
                Q1Hint = "Dica: tudo que sai fora do padrão exigindo refazer, consertar ou jogar fora entra no desperdício de DEFEITOS / RETRABALHO.",
                Q2 = "2. Qual dos 3 pilares do OEE cai diretamente quando a linha produz peças com defeito (NOK)?",
                Q2Opts = new[]
                {
                    "Qualidade (Q) — porcentagem de peças que saíram boas (OK)",
                    "Apenas a distância do Diagrama Espaguete",
                    "Nenhum pilar muda se retrabalhar depois"
                },
                Q2Correct = 0,
                Q2Hint = "Dica fácil: Qualidade (Q) mede quantas peças saíram BOAS de primeira! Peça NOK derruba a Qualidade e ainda rouba tempo da linha.",
                ErpSummary = "Anotado para o ERP (T03): Fase 3 (Célula Robótica) · 30 s parados · Motivo: Peça NOK c/ rebarba · Desperdício: Defeitos/Retrabalho (impacta Qualidade Q)."
            },
            ["E03_Stop_Galpao2"] = new StopSpec
            {
                ItemId = "E03_Stop_Galpao2",
                Badge = "CHAMADO 4 DE 4 · ESPERA 60 s",
                Title = "Acúmulo de Caixas Paradas & Viagens Extras no Galpão 2",
                PhaseLocation = "Galpão 2 · Corredor de Picking & Logística (Atravessando do G1 → G2!)",
                DowntimeSec = 60,
                SceneStory = "Você atravessou do Galpão 1 até o Galpão 2 (veja no Mapa [M] como seu rastro Espaguete aumentou!). Aqui há caixas paradas há 60 segundos acumulando estoque e viagens extras levando paletes meio vazios entre os galpões.",
                Q1 = "1. Pilhas de caixas paradas esperando + levar materiais de um galpão ao outro à toa são quais desperdícios?",
                Q1Opts = new[]
                {
                    "Estoque Excessivo (peças paradas / WIP) + Transporte (mover materiais demais)",
                    "Apenas Defeitos na pintura",
                    "Apenas falta de EPI NR-06"
                },
                Q1Correct = 0,
                Q1Hint = "Lembre a dupla: acumular caixas paradas = ESTOQUE EXCESSIVO; carregar peças/paletes de um lado ao outro à toa = TRANSPORTE!",
                Q2 = "2. Por que estamos fazendo este Diagnóstico Inicial (medindo tudo hoje) antes de mudar a fábrica?",
                Q2Opts = new[]
                {
                    "Apenas para preencher papel sem utilidade",
                    "Porque sem números reais de hoje (paradas, metros e OEE), não dá para priorizar nem provar o ganho no Encontro 04",
                    "Para descobrir quem culpar no turno"
                },
                Q2Correct = 1,
                Q2Hint = "Regra de ouro da indústria: 'quem não mede, não gerencia!' Os números de hoje são a fotografia base para provarmos a melhoria no Encontro 04.",
                ErpSummary = "Anotado para o ERP (T03): Galpão 2 (Logística) · 60 s espera/acúmulo · Desperdício: Estoque Excessivo + Transporte. Total das 4 ocorrências: 285 s!"
            }
        };

        private Canvas _canvas;
        private RectTransform _canvasRt;
        private GameObject _veilRoot;
        private GameObject _cardRoot;
        private RectTransform _cardRt;
        private DraggableUiPanel _dragger;

        private Text _txtBadge;
        private Text _txtCounter;
        private Text _txtTitle;
        private Text _txtSector;
        private Text _txtStory;
        private Text _txtQ1;
        private Text _txtQ2;
        private Text _txtFeedback;
        private Image _imgFeedbackBg;
        private GameObject _feedbackBox;
        private Text _txtConfirmBtn;
        private Text _txtExpandBtn;
        private ScrollRect _scrollRect;

        private readonly Button[] _q1Btns = new Button[3];
        private readonly Image[] _q1Imgs = new Image[3];
        private readonly Text[] _q1Txts = new Text[3];
        private readonly Button[] _q2Btns = new Button[3];
        private readonly Image[] _q2Imgs = new Image[3];
        private readonly Text[] _q2Txts = new Text[3];

        private MvpInteractable _activeTarget;
        private MvpPlayerController _player;
        private SimulationRunner _runner;
        private StopSpec _currentSpec;
        private int _sel1 = -1;
        private int _sel2 = -1;
        private bool _alreadyDone;
        private bool _isExpanded;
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

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_DiagnosticStopE03_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 79;
            _canvasRt = cGo.GetComponent<RectTransform>();

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            _veilRoot = new GameObject("DiagStop_Veil", typeof(RectTransform), typeof(Image));
            _veilRoot.transform.SetParent(cGo.transform, false);
            PraxisUiKit.StretchFull(_veilRoot);
            _veilRoot.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.44f);

            _cardRoot = PraxisUiKit.MakeRoundedPanel("DiagStop_Card", _veilRoot.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            _cardRt = _cardRoot.GetComponent<RectTransform>();
            PraxisUiKit.SetRect(_cardRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 720f));
            PraxisUiKit.AddBorderOutline(_cardRoot.transform, new Color(0.96f, 0.56f, 0.14f, 0.85f));

            var hdr = PraxisUiKit.MakeRoundedPanel("Header", _cardRoot.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-20, 74));
            _dragger = DraggableUiPanel.Attach(hdr, _cardRt);

            _txtBadge = PraxisUiKit.MakeText("Badge", hdr.transform, "CHAMADO 1 DE 4", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtBadge.gameObject, new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(0, 1), new Vector2(16, -8), new Vector2(0, 20));

            _txtCounter = PraxisUiKit.MakeText("Counter", hdr.transform, "RONDA E03: 0/4 CHAMADOS", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.UpperRight);
            PraxisUiKit.SetRect(_txtCounter.gameObject, new Vector2(0.5f, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-132, -8), new Vector2(0, 20));

            _txtTitle = PraxisUiKit.MakeText("Title", hdr.transform, "Ocorrência na Produção", 20, FontStyle.Bold, PraxisUiKit.ColTextMain, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtTitle.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 22), new Vector2(-148, 28));

            _txtSector = PraxisUiKit.MakeText("Sector", hdr.transform, "Fase | Arraste para mover", 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtSector.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 4), new Vector2(-148, 18));

            var bExpand = PraxisUiKit.MakeButton("BtnExpand", hdr.transform, "Ampliar", new Color(0.11f, 0.28f, 0.44f, 1f), Color.white, 13, ToggleExpand);
            PraxisUiKit.SetRect(bExpand, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(72, 34));
            _txtExpandBtn = bExpand.GetComponentInChildren<Text>();

            var bClose = PraxisUiKit.MakeButton("BtnClose", hdr.transform, "X", new Color(0.36f, 0.14f, 0.18f, 1f), Color.white, 15, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(34, 34));

            var bodyPanel = PraxisUiKit.MakeRoundedPanel("BodyPanel", _cardRoot.transform, new Color(0.06f, 0.095f, 0.16f, 0.85f), useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(bodyPanel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(-24, -172));

            var vp = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vp.transform.SetParent(bodyPanel.transform, false);
            PraxisUiKit.StretchFull(vp);

            var content = new GameObject("Content", typeof(RectTransform), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            content.transform.SetParent(vp.transform, false);
            var crt = content.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0, 500);

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(16, 16, 14, 16);
            vlg.spacing = 10f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            content.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect = bodyPanel.AddComponent<ScrollRect>();
            _scrollRect.viewport = vp.GetComponent<RectTransform>();
            _scrollRect.content = crt;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 26f;

            var storyBox = MakeContentCard(content.transform, "StoryBox", new Color(0.24f, 0.13f, 0.05f, 0.96f), 10);
            MakeLayoutLabel(storyBox.transform, "StoryLbl", "O QUE ACONTECEU AGORA NESTE POSTO:", 13, FontStyle.Bold, PraxisUiKit.ColAmber);
            _txtStory = MakeLayoutLabel(storyBox.transform, "StoryBody", "", 16, FontStyle.Normal, PraxisUiKit.ColTextMain);
            _txtStory.lineSpacing = 1.28f;

            var q1Box = MakeContentCard(content.transform, "Q1Box", PraxisUiKit.ColCard, 8);
            _txtQ1 = MakeLayoutLabel(q1Box.transform, "Q1Title", "1.", 16, FontStyle.Bold, PraxisUiKit.ColTextMain);
            _txtQ1.lineSpacing = 1.22f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                MakeOptionButton(q1Box.transform, $"Q1Opt_{i}", () => { if (!_alreadyDone) { _sel1 = idx; IndustrialAudioEngine.PlayUiClick(); RefreshColors(); } }, out _q1Btns[i], out _q1Imgs[i], out _q1Txts[i]);
            }

            var q2Box = MakeContentCard(content.transform, "Q2Box", PraxisUiKit.ColCard, 8);
            _txtQ2 = MakeLayoutLabel(q2Box.transform, "Q2Title", "2.", 16, FontStyle.Bold, PraxisUiKit.ColTextMain);
            _txtQ2.lineSpacing = 1.22f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                MakeOptionButton(q2Box.transform, $"Q2Opt_{i}", () => { if (!_alreadyDone) { _sel2 = idx; IndustrialAudioEngine.PlayUiClick(); RefreshColors(); } }, out _q2Btns[i], out _q2Imgs[i], out _q2Txts[i]);
            }

            _feedbackBox = MakeContentCard(content.transform, "FeedbackBox", new Color(0.06f, 0.25f, 0.18f, 0.96f), 10);
            _imgFeedbackBg = _feedbackBox.GetComponent<Image>();
            _txtFeedback = MakeLayoutLabel(_feedbackBox.transform, "FeedbackTxt", "", 15, FontStyle.Bold, Color.white);
            _txtFeedback.lineSpacing = 1.30f;
            _feedbackBox.SetActive(false);

            var btnCancel = PraxisUiKit.MakeButton("BtnCancel", _cardRoot.transform, "Fechar [ESC]", PraxisUiKit.ColCardAlt, PraxisUiKit.ColTextMain, 15, Close);
            PraxisUiKit.SetRect(btnCancel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(150, 46));

            var btnConfirmGo = PraxisUiKit.MakeButton("BtnConfirm", _cardRoot.transform, "Registrar Apontamento na Folha", PraxisUiKit.ColEmeraldDark, Color.white, 16, ConfirmStop);
            PraxisUiKit.SetRect(btnConfirmGo, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(360, 46));
            _txtConfirmBtn = btnConfirmGo.GetComponentInChildren<Text>();

            _veilRoot.SetActive(false);
        }

        private static GameObject MakeContentCard(Transform parent, string name, Color bg, int pad)
        {
            var box = PraxisUiKit.MakeRoundedPanel(name, parent, bg, useSmallRadius: true, raycast: false);
            var v = box.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(pad + 4, pad + 4, pad, pad);
            v.spacing = 6f;
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;
            return box;
        }

        private static Text MakeLayoutLabel(Transform parent, string name, string text, int size, FontStyle style, Color col)
        {
            var t = PraxisUiKit.MakeText(name, parent, text, size, style, col, TextAnchor.UpperLeft);
            t.verticalOverflow = VerticalWrapMode.Overflow;
            var le = t.gameObject.AddComponent<LayoutElement>();
            le.flexibleWidth = 1f;
            return t;
        }

        private static void MakeOptionButton(Transform parent, string name, Action onClick, out Button btn, out Image bgImg, out Text label)
        {
            var go = PraxisUiKit.MakeRoundedPanel(name, parent, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
            bgImg = go.GetComponent<Image>();
            btn = go.AddComponent<Button>();
            var cols = btn.colors;
            cols.normalColor = Color.white;
            cols.highlightedColor = new Color(1.10f, 1.14f, 1.20f, 1f);
            cols.pressedColor = new Color(0.88f, 0.90f, 0.94f, 1f);
            btn.colors = cols;
            btn.onClick.AddListener(() => onClick());

            var v = go.AddComponent<VerticalLayoutGroup>();
            v.padding = new RectOffset(14, 14, 10, 10);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            label = PraxisUiKit.MakeText("OptLbl", go.transform, "Opção", 15, FontStyle.Normal, PraxisUiKit.ColTextMain, TextAnchor.MiddleLeft);
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.20f;
            go.AddComponent<LayoutElement>().minHeight = 42f;
        }

        public void Open(MvpInteractable target, MvpPlayerController player, SimulationRunner runner)
        {
            if (target == null || runner == null || runner.Session == null) return;
            if (!Specs.TryGetValue(target.itemId ?? "", out _currentSpec)) return;

            _activeTarget = target;
            _player = player;
            _runner = runner;
            _openedFrame = Time.frameCount;

            var s = runner.Session;
            _alreadyDone = s.missoesBlocos != null && s.missoesBlocos.TryGetValue(_currentSpec.ItemId, out var v) && v is bool b && b;
            _sel1 = _alreadyDone ? _currentSpec.Q1Correct : -1;
            _sel2 = _alreadyDone ? _currentSpec.Q2Correct : -1;

            if (_dragger != null) _dragger.ResetDragFlag();
            RefreshContent();
            if (_veilRoot != null) _veilRoot.SetActive(true);
            ApplyResponsiveSize();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
            IndustrialAudioEngine.PlayUiClick();
        }

        public void Close()
        {
            _activeTarget = null;
            _currentSpec = null;
            if (_veilRoot != null) _veilRoot.SetActive(false);
        }

        private void Update()
        {
            if (_activeTarget == null) return;
            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Time.frameCount > _openedFrame)
                esc = Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            if (Time.frameCount > _openedFrame)
                esc = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (esc) Close();
        }

        private void ApplyResponsiveSize()
        {
            if (_cardRt == null || _canvasRt == null) return;
            float availW = Mathf.Max(360f, _canvasRt.rect.width - 36f);
            float availH = Mathf.Max(360f, _canvasRt.rect.height - 96f);
            bool narrow = _canvasRt.rect.width < 1100f;
            float targetW = narrow ? availW : (_isExpanded ? 1140f : 920f);
            float targetH = narrow ? availH : (_isExpanded ? 840f : 720f);
            _cardRt.sizeDelta = new Vector2(Mathf.Min(targetW, availW), Mathf.Min(targetH, availH));
            if (_dragger != null) _dragger.ClampToViewport();
        }

        private void ToggleExpand()
        {
            _isExpanded = !_isExpanded;
            IndustrialAudioEngine.PlayUiClick();
            ApplyResponsiveSize();
            if (_txtExpandBtn != null) _txtExpandBtn.text = _isExpanded ? "Normal" : "Ampliar";
        }

        private void RefreshContent()
        {
            if (_currentSpec == null || _runner == null || _runner.Session == null) return;
            int doneCount = CountCompleted(_runner.Session);

            if (_txtBadge != null)
            {
                _txtBadge.text = _alreadyDone ? $"[REGISTRADO] {_currentSpec.Badge}" : _currentSpec.Badge;
                _txtBadge.color = _alreadyDone ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
            }
            if (_txtCounter != null) _txtCounter.text = $"RONDA E03: {doneCount}/4 CHAMADOS";
            if (_txtTitle != null) _txtTitle.text = _currentSpec.Title;
            if (_txtSector != null) _txtSector.text = $"{_currentSpec.PhaseLocation}  |  Arraste para mover";
            if (_txtStory != null) _txtStory.text = _currentSpec.SceneStory;
            if (_txtQ1 != null) _txtQ1.text = _currentSpec.Q1;
            if (_txtQ2 != null) _txtQ2.text = _currentSpec.Q2;

            for (int i = 0; i < 3; i++)
            {
                if (_q1Txts[i] != null) _q1Txts[i].text = $"{(char)('A' + i)})  {_currentSpec.Q1Opts[i]}";
                if (_q2Txts[i] != null) _q2Txts[i].text = $"{(char)('A' + i)})  {_currentSpec.Q2Opts[i]}";
            }

            RefreshColors();

            if (_alreadyDone)
            {
                string nextMsg = doneCount >= 4
                    ? "RONDA 4/4 CONCLUÍDA! Agora abra o botão OEE [O] no topo, converse com o Supervisor Carlos [E] e exporte o arquivo .simlab v3 + Espaguete PNG (no Mapa [M]) para o PRAXIS ERP!"
                    : $"Chamado registrado ({doneCount}/4)! Continue andando até os próximos anéis laranjas no piso (faltam {4 - doneCount}).";
                ShowFeedback(true, $"APONTAMENTO SALVO NO .SIMLAB!\n{nextMsg}\n\n{_currentSpec.ErpSummary}");
                if (_txtConfirmBtn != null) _txtConfirmBtn.text = "Concluído — Continuar Ronda";
            }
            else
            {
                if (_feedbackBox != null) _feedbackBox.SetActive(false);
                if (_txtConfirmBtn != null) _txtConfirmBtn.text = "Registrar Apontamento na Folha";
            }
        }

        private void RefreshColors()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_q1Imgs[i] != null)
                {
                    if (_alreadyDone && _currentSpec != null && i == _currentSpec.Q1Correct)
                        _q1Imgs[i].color = PraxisUiKit.ColCardSel;
                    else if (_sel1 == i)
                        _q1Imgs[i].color = new Color(0.08f, 0.34f, 0.48f, 1f);
                    else
                        _q1Imgs[i].color = PraxisUiKit.ColCardAlt;
                }
                if (_q2Imgs[i] != null)
                {
                    if (_alreadyDone && _currentSpec != null && i == _currentSpec.Q2Correct)
                        _q2Imgs[i].color = PraxisUiKit.ColCardSel;
                    else if (_sel2 == i)
                        _q2Imgs[i].color = new Color(0.08f, 0.34f, 0.48f, 1f);
                    else
                        _q2Imgs[i].color = PraxisUiKit.ColCardAlt;
                }
            }
        }

        private void ConfirmStop()
        {
            if (_activeTarget == null || _currentSpec == null || _runner == null || _runner.Session == null) return;
            if (_alreadyDone) { Close(); return; }

            if (_sel1 < 0 || _sel2 < 0)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, "Escolha uma alternativa na Pergunta 1 e na Pergunta 2 antes de registrar o apontamento!");
                return;
            }
            if (_sel1 != _currentSpec.Q1Correct)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, $"Reavalie a Pergunta 1:\n{_currentSpec.Q1Hint}");
                return;
            }
            if (_sel2 != _currentSpec.Q2Correct)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, $"Reavalie a Pergunta 2:\n{_currentSpec.Q2Hint}");
                return;
            }

            var s = _runner.Session;
            s.missoesBlocos[_currentSpec.ItemId] = true;
            _activeTarget.MarkVisualFixed();
            CriteriaEvaluator.Evaluate(s);
            _runner.SyncSessionOee();
            _runner.RecordAuditEvent("E03_PARADA_APONTADA", $"{_currentSpec.ItemId} ({_currentSpec.DowntimeSec}s): {_currentSpec.Title}");

            _alreadyDone = true;
            IndustrialAudioEngine.PlayChime(true);
            RefreshContent();

            int doneCount = CountCompleted(s);
            if (_player != null)
            {
                if (doneCount >= 4)
                    _player.ShowToast("[RONDA E03 · 4/4 CONCLUÍDA!] Abra OEE [O], fale com Carlos [E] e exporte .simlab v3 + Espaguete PNG!", 9.0f);
                else
                    _player.ShowToast($"[PARADA REGISTRADA · {doneCount}/4] {_currentSpec.Title} (+{_currentSpec.DowntimeSec}s)!", 6.5f);
            }
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 0f;
        }

        private void ShowFeedback(bool ok, string msg)
        {
            if (_feedbackBox != null) _feedbackBox.SetActive(true);
            if (_imgFeedbackBg != null)
                _imgFeedbackBg.color = ok ? new Color(0.055f, 0.29f, 0.20f, 0.98f) : new Color(0.42f, 0.24f, 0.05f, 0.98f);
            if (_txtFeedback != null) _txtFeedback.text = msg;
        }
    }
}
