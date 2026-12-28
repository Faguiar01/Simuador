using System;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Diálogo compacto flutuante em uGUI posicionado AO LADO do NPC 3D real:
    /// - Mantém a fábrica e o NPC 3D 100% visíveis (sem véu escuro, sem boneco 2D e sem botões de sugestão!)
    /// - Apenas voz natural (mini equalizador discreto de 6 barras) + mensagem objetiva + campo livre com Enter/Enviar!
    /// </summary>
    public sealed class NpcDialogOverlay : MonoBehaviour
    {
        public static NpcDialogOverlay Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._activeNpc != null;

        public JotaRadioClient jotaClient;

        private Canvas _canvas;
        private RectTransform _canvasRt;
        private GameObject _cardRoot;
        private RectTransform _cardRt;
        private Text _txtName;
        private Text _txtRole;
        private Text _txtReply;
        private Text _txtVoiceBtn;
        private Text _txtSendBtn;
        private Button _btnSend;
        private InputField _inpQuestion;
        private ScrollRect _scrollRect;
        private GameObject _eqBox;
        private readonly RectTransform[] _eqBars = new RectTransform[6];
        private readonly Image[] _eqImgs = new Image[6];
        private DraggableUiPanel _dragger;
        private Text _txtExpandBtn;
        private bool _isExpanded;

        private MvpInteractable _activeNpc;
        private SimulationRunner _runner;
        private bool _isLoading;
        private bool _isFemaleVoice;
        private string _currentReply = "";
        private int _openedFrame;
        private Vector2 _currentCardPos;
        private bool _hasCardPos;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (jotaClient == null) jotaClient = FindFirstObjectByType<JotaRadioClient>();
            BuildUi();
        }

        private void OnDestroy()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            if (Instance == this) Instance = null;
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_NpcDialog_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 75;
            _canvasRt = cGo.GetComponent<RectTransform>();

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Card amplo flutuante responsivo (desktop + celular) e ARRASTÁVEL pelo cabeçalho — SEM véu escuro!
            _cardRoot = PraxisUiKit.MakeRoundedPanel("NpcDialog_Card", cGo.transform, PraxisUiKit.ColBgFloat, useSmallRadius: false, raycast: true);
            _cardRt = _cardRoot.GetComponent<RectTransform>();
            PraxisUiKit.SetRect(_cardRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(260f, 45f), new Vector2(700f, 500f));
            PraxisUiKit.AddBorderOutline(_cardRoot.transform, new Color(0.14f, 0.78f, 0.90f, 0.72f));

            // Barra superior ARRASTÁVEL (mouse ou toque)
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", _cardRoot.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -8), new Vector2(-16, 60));
            _dragger = DraggableUiPanel.Attach(hdr, _cardRt);

            _txtName = PraxisUiKit.MakeText("NpcName", hdr.transform, "Eng. Fernanda", 18, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtName.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(14, -6), new Vector2(-288, 25));

            _txtRole = PraxisUiKit.MakeText("NpcRole", hdr.transform, "SST & Meio Ambiente | Arraste para mover", 12, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtRole.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(14, 7), new Vector2(-288, 19));

            // Mini equalizador de voz discreto (exibido apenas enquanto fala!)
            _eqBox = new GameObject("MiniEqualizer", typeof(RectTransform));
            _eqBox.transform.SetParent(hdr.transform, false);
            PraxisUiKit.SetRect(_eqBox, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-234, 0), new Vector2(42, 26));
            for (int i = 0; i < 6; i++)
            {
                var barGo = new GameObject($"Bar_{i}", typeof(RectTransform), typeof(Image));
                barGo.transform.SetParent(_eqBox.transform, false);
                var img = barGo.GetComponent<Image>();
                img.color = PraxisUiKit.ColEmerald;
                img.raycastTarget = false;
                var brt = barGo.GetComponent<RectTransform>();
                brt.anchorMin = new Vector2(0, 0.5f);
                brt.anchorMax = new Vector2(0, 0.5f);
                brt.pivot = new Vector2(0, 0.5f);
                brt.anchoredPosition = new Vector2(i * 7f, 0f);
                brt.sizeDelta = new Vector2(4f, 6f);
                _eqBars[i] = brt;
                _eqImgs[i] = img;
            }
            _eqBox.SetActive(false);

            var bExpand = PraxisUiKit.MakeButton("BtnExpand", hdr.transform, "Ampliar", new Color(0.11f, 0.28f, 0.44f, 1f), Color.white, 12, ToggleExpandDialog);
            PraxisUiKit.SetRect(bExpand, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-162, 0), new Vector2(64, 30));
            _txtExpandBtn = bExpand.GetComponentInChildren<Text>();

            var bVoice = PraxisUiKit.MakeButton("BtnVoice", hdr.transform, "Voz", PraxisUiKit.ColCard, PraxisUiKit.ColTextMain, 13, () =>
            {
                NpcVoiceSynthesizer.ToggleVoice();
                UpdateVoiceButtonLabel();
            });
            PraxisUiKit.SetRect(bVoice, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-102, 0), new Vector2(54, 30));
            _txtVoiceBtn = bVoice.GetComponentInChildren<Text>();

            var bReplay = PraxisUiKit.MakeButton("BtnReplay", hdr.transform, "Ouvir", PraxisUiKit.ColCard, PraxisUiKit.ColCyan, 13, () =>
            {
                if (!string.IsNullOrEmpty(_currentReply))
                    NpcVoiceSynthesizer.Speak(_currentReply, _isFemaleVoice);
            });
            PraxisUiKit.SetRect(bReplay, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-42, 0), new Vector2(54, 30));

            var bClose = PraxisUiKit.MakeButton("BtnClose", hdr.transform, "X", new Color(0.32f, 0.14f, 0.18f, 1f), Color.white, 14, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-8, 0), new Vector2(30, 30));

            // Área da mensagem (limpa, com scroll suave só se necessário)
            var msgBox = PraxisUiKit.MakeRoundedPanel("MsgBox", _cardRoot.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(msgBox, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -4), new Vector2(-24, -148));

            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vpGo.transform.SetParent(msgBox.transform, false);
            PraxisUiKit.StretchFull(vpGo);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter));
            contentGo.transform.SetParent(vpGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1);
            crt.anchorMax = new Vector2(1, 1);
            crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero;
            crt.sizeDelta = new Vector2(0, 140);
            var csf = contentGo.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var padLayout = contentGo.AddComponent<VerticalLayoutGroup>();
            padLayout.padding = new RectOffset(14, 14, 12, 12);
            padLayout.childControlWidth = true;
            padLayout.childControlHeight = true;
            padLayout.childForceExpandWidth = true;
            padLayout.childForceExpandHeight = false;

            _txtReply = PraxisUiKit.MakeText("ReplyText", contentGo.transform, "", 18, FontStyle.Normal, PraxisUiKit.ColTextMain, TextAnchor.UpperLeft);
            _txtReply.lineSpacing = 1.32f;
            _txtReply.verticalOverflow = VerticalWrapMode.Overflow;

            _scrollRect = msgBox.AddComponent<ScrollRect>();
            _scrollRect.viewport = vpGo.GetComponent<RectTransform>();
            _scrollRect.content = crt;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 22f;

            // Rodapé: Campo de pergunta livre + Botão Enviar (suporta Enter!)
            _inpQuestion = PraxisUiKit.MakeInputField("InpNpcQuestion", _cardRoot.transform, "", "Pergunte algo para tirar sua dúvida...", 15);
            PraxisUiKit.SetRect(_inpQuestion.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(12, 12), new Vector2(-118, 42));
            _inpQuestion.onEndEdit.AddListener(HandleInputSubmit);

            var sendGo = PraxisUiKit.MakeButton("BtnSend", _cardRoot.transform, "Enviar", PraxisUiKit.ColEmeraldDark, Color.white, 15, SendCurrentQuestion);
            PraxisUiKit.SetRect(sendGo, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-12, 12), new Vector2(92, 42));
            _btnSend = sendGo.GetComponent<Button>();
            _txtSendBtn = sendGo.GetComponentInChildren<Text>();

            _cardRoot.SetActive(false);
        }

        public void OpenNpc(MvpInteractable npc, SimulationRunner runner)
        {
            if (npc == null || runner == null) return;
            _activeNpc = npc;
            _runner = runner;
            _isLoading = false;
            _openedFrame = Time.frameCount;
            _hasCardPos = false;

            var info = GetNpcMeta(npc.itemId);
            _isFemaleVoice = info.IsFemale;
            if (_dragger != null) _dragger.ResetDragFlag();
            if (_txtName != null) _txtName.text = info.Name;
            if (_txtRole != null) _txtRole.text = info.Role + "  |  Arraste para mover";
            if (_inpQuestion != null)
            {
                _inpQuestion.text = "";
                var ph = _inpQuestion.placeholder as Text;
                if (ph != null) ph.text = $"Pergunte para {info.FirstName}...";
            }

            // Ao parar e ouvir/ler as orientações da Eng. Fernanda (SST):
            // 1) Libera a porta automática da Recepção para o Vestiário (ENC 01)
            // 2) Se os 8/8 pontos da Fábrica Modelo 5S já foram auditados, valida oficialmente os 5 Sensos no HUD e no .simlab (ENC 02)!
            if (npc.itemId == "NPC_Fernanda" && runner.Session != null)
            {
                var s = runner.Session;
                if (!SectorEpiCatalog.HasSpecificEpi(s, SectorEpiCatalog.KeySstBriefingDone))
                {
                    SectorEpiCatalog.SetSpecificEpi(s, SectorEpiCatalog.KeySstBriefingDone, true);
                    runner.RecordAuditEvent("SST_BRIEFING_CONCLUIDO", "Aprendiz ouviu/leu as orientações iniciais de SST com a Eng. Fernanda na Recepção (acesso ao Vestiário liberado).");
                }

                int audited5S = CountAudited5S(s);
                bool alreadyValidated = s.missoesBlocos != null
                    && s.missoesBlocos.TryGetValue("B1_5S_FERNANDA_OK", out var valObj)
                    && valObj is bool bVal && bVal;
                if (audited5S >= 8 && !alreadyValidated)
                {
                    s.missoesBlocos["B1_5S_FERNANDA_OK"] = true;
                    CriteriaEvaluator.Evaluate(s);
                    runner.RecordAuditEvent("5S_VALIDADO_FERNANDA", "Eng. Fernanda validou a auditoria positiva 8/8 da Fábrica Modelo 5S (Seiri, Seiton, Seiso, Seiketsu e Shitsuke) e liberou a montagem do Relatório Fotográfico T02 no PRAXIS ERP.");
                    runner.SyncStateDirectlyToErp(FindFirstObjectByType<PraxisMinimapAndExporter>());
                    IndustrialAudioEngine.PlayChime(true);
                }
            }

            _currentReply = BuildObjectiveBriefing(npc.itemId, runner);
            SetReplyText(_currentReply);
            UpdateVoiceButtonLabel();

            if (_cardRoot != null) _cardRoot.SetActive(true);
            ApplyResponsiveDialogSize();
            PositionCardBesideNpc(immediate: true);
            NpcVoiceSynthesizer.Speak(_currentReply, _isFemaleVoice);
        }

        public void Close()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            _activeNpc = null;
            _isLoading = false;
            if (_cardRoot != null) _cardRoot.SetActive(false);
        }

        private void Update()
        {
            if (_activeNpc == null) return;

            bool esc = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null && Time.frameCount > _openedFrame)
                esc = Keyboard.current.escapeKey.wasPressedThisFrame;
#else
            if (Time.frameCount > _openedFrame)
                esc = Input.GetKeyDown(KeyCode.Escape);
#endif
            if (esc)
            {
                Close();
                return;
            }

            // Anima mini equalizador de voz (apenas enquanto estiver falando!)
            bool speaking = NpcVoiceSynthesizer.IsSpeaking;
            if (_eqBox != null && _eqBox.activeSelf != speaking) _eqBox.SetActive(speaking);
            if (speaking)
            {
                float now = Time.realtimeSinceStartup;
                for (int i = 0; i < _eqBars.Length; i++)
                {
                    if (_eqBars[i] == null) continue;
                    float lvl = NpcVoiceSynthesizer.GetFrequencyBarLevel(i, _eqBars.Length, now);
                    _eqBars[i].sizeDelta = new Vector2(4f, Mathf.Lerp(4f, 22f, lvl));
                    if (_eqImgs[i] != null) _eqImgs[i].color = PraxisUiKit.ColEmerald;
                }
            }
        }

        private void ApplyResponsiveDialogSize()
        {
            if (_cardRt == null || _canvasRt == null) return;
            float availW = Mathf.Max(360f, _canvasRt.rect.width - 40f);
            float availH = Mathf.Max(320f, _canvasRt.rect.height - 110f);
            bool narrow = _canvasRt.rect.width < 1100f;
            float targetW = narrow ? availW : (_isExpanded ? 920f : 700f);
            float targetH = narrow ? Mathf.Min(availH, 600f) : (_isExpanded ? 650f : 500f);
            _cardRt.sizeDelta = new Vector2(Mathf.Min(targetW, availW), Mathf.Min(targetH, availH));
            if (_dragger != null) _dragger.ClampToViewport();
        }

        private void ToggleExpandDialog()
        {
            _isExpanded = !_isExpanded;
            IndustrialAudioEngine.PlayUiClick();
            ApplyResponsiveDialogSize();
            if (_txtExpandBtn != null) _txtExpandBtn.text = _isExpanded ? "Normal" : "Ampliar";
        }

        private void LateUpdate()
        {
            if (_activeNpc != null && (_dragger == null || !_dragger.HasBeenDraggedByUser))
                PositionCardBesideNpc(immediate: false);
        }

        private void PositionCardBesideNpc(bool immediate)
        {
            if (_activeNpc == null || _cardRt == null || _canvasRt == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            Vector3 worldAnchor = _activeNpc.transform.position + Vector3.up * 1.48f;
            Vector3 sp = cam.WorldToScreenPoint(worldAnchor);

            Vector2 target;
            float halfW = _canvasRt.rect.width * 0.5f;
            float halfH = _canvasRt.rect.height * 0.5f;
            float cardW = _cardRt.sizeDelta.x;
            float cardH = _cardRt.sizeDelta.y;

            if (sp.z > 0.1f && RectTransformUtility.ScreenPointToLocalPointInRectangle(_canvasRt, sp, null, out Vector2 localPt))
            {
                // Posiciona ao lado direito do NPC se ele estiver à esquerda, ou à esquerda se estiver à direita (nunca tampa o rosto!)
                float sideOffset = localPt.x <= 40f ? (cardW * 0.5f + 110f) : -(cardW * 0.5f + 110f);
                target = new Vector2(localPt.x + sideOffset, localPt.y - 10f);
            }
            else
            {
                target = new Vector2(halfW - cardW * 0.5f - 36f, 0f);
            }

            // Garante que o card nunca saia da tela nem encavale na barra superior ou rodapé
            float minX = -halfW + cardW * 0.5f + 24f;
            float maxX =  halfW - cardW * 0.5f - 24f;
            float minY = -halfH + cardH * 0.5f + 64f;
            float maxY =  halfH - cardH * 0.5f - 96f;
            target.x = Mathf.Clamp(target.x, minX, maxX);
            target.y = Mathf.Clamp(target.y, minY, maxY);

            if (immediate || !_hasCardPos)
            {
                _currentCardPos = target;
                _hasCardPos = true;
            }
            else
            {
                _currentCardPos = Vector2.Lerp(_currentCardPos, target, Mathf.Clamp01(Time.unscaledDeltaTime * 9f));
            }
            _cardRt.anchoredPosition = _currentCardPos;
        }

        private void HandleInputSubmit(string _)
        {
            bool enterPressed = false;
#if ENABLE_INPUT_SYSTEM
            if (Keyboard.current != null)
                enterPressed = Keyboard.current.enterKey.wasPressedThisFrame || Keyboard.current.numpadEnterKey.wasPressedThisFrame;
#else
            enterPressed = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            if (enterPressed) SendCurrentQuestion();
        }

        private void SendCurrentQuestion()
        {
            if (_isLoading || _activeNpc == null || _inpQuestion == null) return;
            string q = _inpQuestion.text != null ? _inpQuestion.text.Trim() : "";
            if (string.IsNullOrEmpty(q)) return;

            _inpQuestion.text = "";
            JotaRadioClient client = _activeNpc.jotaClient != null ? _activeNpc.jotaClient : jotaClient;
            if (client == null)
            {
                _currentReply = BuildObjectiveBriefing(_activeNpc.itemId, _runner);
                SetReplyText(_currentReply);
                NpcVoiceSynthesizer.Speak(_currentReply, _isFemaleVoice);
                return;
            }

            _isLoading = true;
            if (_btnSend != null) _btnSend.interactable = false;
            if (_txtSendBtn != null) _txtSendBtn.text = "...";
            SetReplyText("Pensando na resposta com os dados atuais da fábrica...");

            string persona = !string.IsNullOrEmpty(_activeNpc.npcPersona) ? _activeNpc.npcPersona : _activeNpc.displayLabel;
            client.AskManager(_activeNpc.itemId, persona, q, reply =>
            {
                _isLoading = false;
                if (_btnSend != null) _btnSend.interactable = true;
                if (_txtSendBtn != null) _txtSendBtn.text = "Enviar";
                if (_activeNpc == null) return; // diálogo já foi fechado
                _currentReply = reply;
                SetReplyText(reply);
                IndustrialAudioEngine.PlayUiClick();
                NpcVoiceSynthesizer.Speak(reply, _isFemaleVoice);
            });
        }

        private void SetReplyText(string msg)
        {
            if (_txtReply != null) _txtReply.text = msg ?? "";
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
        }

        private void UpdateVoiceButtonLabel()
        {
            if (_txtVoiceBtn != null)
                _txtVoiceBtn.text = NpcVoiceSynthesizer.VoiceEnabled ? "Voz ON" : "Mudo";
        }

        private static (string Name, string FirstName, string Role, bool IsFemale) GetNpcMeta(string npcId)
        {
            if (npcId == "NPC_Fernanda")   return ("Eng. Fernanda", "Fernanda", "SST & Meio Ambiente", true);
            if (npcId == "NPC_Carlos")     return ("Sup. Carlos",   "Carlos",   "Produção · Linhas A/B/C", false);
            if (npcId == "NPC_Helena")     return ("Sup. Helena",   "Helena",   "PCP & Qualidade · 2º Andar", true);
            if (npcId == "NPC_Manutencao") return ("Líder Marcos",  "Marcos",   "Manutenção & LOTO 380V", false);
            if (npcId == "NPC_Logistica")  return ("Sup. Juliana",  "Juliana",  "Logística · Galpão 2", true);
            if (npcId == "NPC_Conferente") return ("Conf. Paulo",   "Paulo",    "Recebimento · Docas 01–02", false);
            return ("Líder Roberto", "Roberto", "2º Turno · DDS & NR-17", false);
        }

        private static int CountAudited5S(SimSessionState s)
        {
            if (s == null || s.obstaculosInspecionados == null) return 0;
            int n = 0;
            foreach (var kv in s.obstaculosInspecionados) if (kv.Value) n++;
            return n;
        }

        private static string BuildObjectiveBriefing(string npcId, SimulationRunner runner)
        {
            var s = runner != null ? runner.Session : null;
            var snap = runner != null ? runner.LatestSnapshot : null;
            string oee = snap != null ? $"{snap.Oee.GlobalPct:0.0}%" : "--";
            string garg = snap != null ? snap.Gargalo : "Linha_B";

            if (npcId == "NPC_Fernanda")
            {
                if (s != null && !s.epiEquipado)
                    return "Olá! Bem-vindo à Recepção de SST.\n\nVocê chegou com roupa civil (sem EPI). Siga pelo portal ao lado para o Vestiário fechado, guarde suas roupas nos armários [E] para vestir o uniforme da empresa e depois vá até a Estação Moderna de EPIs logo na saída [E] retirar seu Kit Básico NR-06!\n\nSempre que um setor exigir um EPI específico (NR-10/11/12/CONAMA), basta voltar à máquina na Aba 2!";

                int audited5S = CountAudited5S(s);
                if (audited5S >= 8)
                    return $"Excelente trabalho, aprendiz! Validei sua auditoria dos 8/8 pontos da Fábrica Modelo 5S (Seiri, Seiton, Seiso, Seiketsu e Shitsuke) no seu registro .simlab e concluí o checklist deste encontro!\n\nPróximo passo no PRAXIS ERP (T02): clique em 'Exportar .simlab v3' no canto direito, compare os 8 padrões modelo que você auditou aqui com as fotos reais da Oficina SENAI e gere seu PDF oficial para o AVA.\n\nQuer tirar alguma dúvida sobre os 5 Sensos, NR-23 ou NR-26?";

                return $"Perfeito, seus EPIs NR-06 já estão validados e o acesso à fábrica está aberto! Com o OEE atual em {oee}, percorra os Galpões 1 e 2 para auditar os 8 pontos modelo de 5S / NR-23 / NR-26 (você já concluiu {audited5S}/8 — aproxime-se dos anéis dourados no piso e pressione [E] para responder cada vistoria).\n\nQuando completar 8/8, volte aqui comigo para validar os 5 Sensos! Qual dúvida você quer tirar agora?";
            }
            if (npcId == "NPC_Carlos")
            {
                if (s != null && s.cenarioAtivo == "B1_ANTES")
                {
                    int stopsDone = DiagnosticStopModal.CountCompleted(s);
                    string distStr = $"{s.distanciaAntesM:0.0} m";
                    if (stopsDone >= 8)
                        return $"Excelente jornada, aprendiz! Você cumpriu todas as 8/8 etapas do Lote OP-408 e caminhou {distStr} no Diagrama Espaguete (OEE atual: {oee} | Gargalo: {garg}).\n\nSeus dados e a foto do Espaguete já foram sincronizados AUTOMATICAMENTE no seu PRAXIS ERP (zero arquivo para subir!). Confira o botão OEE [O] e clique em 'Abrir PRAXIS ERP' para concluir a análise da Oficina SENAI!";
                    int curStep = DiagnosticStopModal.GetCurrentStepNumber(s);
                    return $"Olá, aprendiz! Hoje você vai vivenciar na pele a jornada completa de 1 lote do PV-400 (OP-408) do começo ao fim!\n\n1o Aperte a tecla [T] para ligar sua Trilha Espaguete no piso.\n2o Acompanhe o Card Guia no canto esquerdo e siga os anéis numerados 1 a 8 (você está na Etapa {curStep}/8 — lembre-se da aprovação obrigatória na Baia de Controle WMS antes de sair com material do Galpão 2!).\n\nSeu Tablet de Pulso mantém suas mãos livres para carregar as caixas!";
                }
                return $"Olá! Aqui nas Fases 1, 2 e 3 do PV-400 estamos com OEE em {oee} e gargalo na {garg}.\n\nQual fase, parada ou indicador você gostaria de analisar comigo agora?";
            }
            if (npcId == "NPC_Helena")
                return $"Bem-vindo ao Escritório do PCP (2º Andar)! OEE atual: {oee}.\n\nAqui gerenciamos as OPs 408–410, o Kanban puxado e a Lei de Little. Confira o painel 4K ao meu lado ou pergunte abaixo sobre programação, WIP ou Qualidade.";
            if (npcId == "NPC_Manutencao")
                return "Bem-vindo à Manutenção Industrial! Aqui executamos o bloqueio LOTO 380V em 4 passos na ordem exata (Seccionar -> Cadeado -> Etiqueta -> Testar Energia Zero). Qual etapa ou equipamento você quer esclarecer?";
            if (npcId == "NPC_Logistica")
                return "Bem-vindo ao Galpão 2 (Centro Logístico)! Aqui operamos Recebimento, Porta-Paletes (Ruas A–D), Picking Kanban/FIFO, Central CONAMA 275 e Empilhadeiras NR-11 (tecla [G] engata paletes). Como posso te ajudar?";
            if (npcId == "NPC_Conferente")
                return "Olá! Nas Docas 01–02 conferimos cada carga recebida contra a Nota Fiscal e a Ordem de Produção. Divergência de quantidade, validade ou código vai para Quarentena. Alguma dúvida sobre recebimento?";
            return $"Olá! Estamos com OEE em {oee}. Na Linha B precisamos adequar a ergonomia NR-17 (teto R$ 3.500) e praticar a passagem de turno com CNV. O que você gostaria de revisar?";
        }
    }
}
