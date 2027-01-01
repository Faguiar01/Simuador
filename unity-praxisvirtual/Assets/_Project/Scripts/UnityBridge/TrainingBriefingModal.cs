using System.Text;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Interface da Aula SENAI (Prof. Fabio / Telão 4K / Tablet da Carteira) para TODOS os 20 Encontros:
    /// - Mantém o Telão 4K e o Prof. Fabio visíveis na frente da sala enquanto o aluno assiste sentado!
    /// - Aba 1 (AULA): Slides específicos do Encontro atual (E01–E20) sincronizados ao vivo no Telão 4K + voz pt-BR do Prof. Fabio
    /// - Aba 2 (ATIVIDADE — 5 QUESTÕES): 5 perguntas de múltipla escolha do encontro do dia (vale 5/25 pts no ERP!).
    ///   Aprovação (>= 4/5) destrava automaticamente a porta do Túnel Coberto para acessar o Vestiário e a Fábrica!
    /// - Modo Docente (?role=prof ou PIN): exibe botão discreto 'Pular (Docente)' para testes rápidos.
    /// - Aba 3 (PERGUNTAR): Tira-dúvidas aberto com o Prof. Fabio
    /// </summary>
    public sealed class TrainingBriefingModal : MonoBehaviour
    {
        public const string KeyBriefingSenaiDone = "AULA_INAUGURAL_SENAI_OK";
        public const string KeySenaiQuizPassed   = "AVALIACAO_SENAI_APROVADA";
        public const string KeySenaiQuizScore    = "AVALIACAO_SENAI_NOTA";

        public static TrainingBriefingModal Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._root != null && Instance._root.activeSelf;

        public JotaRadioClient jotaClient;

        private EncounterLessonPlan _activePlan;
        private int _activeEncNum = 1;
        private GameObject _btnTeacherSkipGo;

        private Canvas _canvas;
        private GameObject _root;
        private RectTransform _rootRt;
        private Text _txtHeaderTitle;
        private Text _txtHeaderSub;
        private Text _txtVoiceBtn;

        private Image _tabLessonBg;
        private Image _tabQuizBg;
        private Image _tabAskBg;
        private Text  _txtTabQuiz;

        private GameObject _panelLesson;
        private GameObject _panelQuiz;
        private GameObject _panelAsk;

        // Aula guiada (sincronizada com Telão 4K)
        private Text _txtSlideTag;
        private Text _txtSlideTitle;
        private Text _txtSlideBullets;
        private Text _txtSpeechQuote;
        private Text _txtSlideCounter;
        private Text _txtNextBtn;

        // Avaliação 5 Questões no Tablet
        private Text _txtQuizStatus;
        private Text _txtQuizQuestion;
        private readonly Button[] _quizOptBtns = new Button[4];
        private readonly Image[]  _quizOptImgs = new Image[4];
        private readonly Text[]   _quizOptTxts = new Text[4];
        private Text _txtQuizFeedback;
        private Text _txtQuizNextBtn;
        private int _quizIndex;
        private readonly int[] _quizAnswers = { -1, -1, -1, -1, -1 };

        // Perguntas livres ao Prof. Fabio
        private Text _txtAskReply;
        private InputField _inpQuestion;
        private Text _txtSendBtn;
        private Button _btnSend;

        // Equalizador discreto de voz (6 barras — exibido apenas quando a voz estiver falando)
        private GameObject _eqBox;
        private readonly RectTransform[] _eqBars = new RectTransform[6];
        private readonly Image[] _eqImgs = new Image[6];
        private DraggableUiPanel _dragger;
        private ScrollRect _lessonScroll;
        private ScrollRect _askScroll;
        private Text _txtExpandBtn;
        private bool _isExpanded;
        private int _activeTabIdx;

        private SimulationRunner _runner;
        private MvpPlayerController _player;
        private int _slideIndex;
        private int _visitedSlidesMask;
        private bool _isLoadingAsk;
        private int _openedFrame;

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            if (jotaClient == null) jotaClient = FindFirstObjectByType<JotaRadioClient>();
            BuildUi();
            if (_root != null) _root.SetActive(false);
        }

        private void OnDestroy()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            if (Instance == this) Instance = null;
        }

        private EncounterLessonPlan EnsureActivePlan()
        {
            int enc = _runner != null ? _runner.GetCurrentEncounterNumber() : 1;
            if (_activePlan == null || _activeEncNum != enc)
            {
                _activeEncNum = enc;
                _activePlan = EncounterBriefingCatalog.GetForEncounter(enc);
                _visitedSlidesMask = 0;
                _slideIndex = 0;
                _quizIndex = 0;
                for (int i = 0; i < _quizAnswers.Length; i++) _quizAnswers[i] = -1;
            }
            return _activePlan;
        }

        public void ResetProgress()
        {
            _activePlan = null;
            _visitedSlidesMask = 0;
            _slideIndex = 0;
            _quizIndex = 0;
            for (int i = 0; i < _quizAnswers.Length; i++) _quizAnswers[i] = -1;
            if (_txtQuizFeedback != null) _txtQuizFeedback.text = "";
            Close();
        }

        private bool AllSlidesViewed()
        {
            var plan = EnsureActivePlan();
            int count = (plan != null && plan.Slides != null && plan.Slides.Length > 0) ? plan.Slides.Length : 3;
            int neededMask = (1 << count) - 1;
            return (_visitedSlidesMask & neededMask) == neededMask;
        }

        public void Open(SimulationRunner runner, MvpPlayerController player, bool openedFromTablet, bool autoSpeak = true)
        {
            _runner = runner;
            _player = player;
            _openedFrame = Time.frameCount;

            if (_root == null) BuildUi();
            var plan = EnsureActivePlan();
            _root.SetActive(true);

            if (_btnTeacherSkipGo != null)
                _btnTeacherSkipGo.SetActive(MvpIndustrialHud.IsTeacherSessionActive);

            if (_txtHeaderTitle != null)
                _txtHeaderTitle.text = $"Prof. Fabio · {plan.BlockLabel} (Telão 4K + Atividade 5Q)";
            if (_txtHeaderSub != null)
                _txtHeaderSub.text = $"{plan.LessonTitle}  |  Vale 5/25 pts no ERP  |  Arraste p/ mover";

            int startSlide = 0;
            if (TrainingScreenController.Instance != null && TrainingScreenController.Instance.CurrentEncounterNumber == _activeEncNum)
                startSlide = TrainingScreenController.Instance.CurrentSlideIndex;
            ShowSlide(startSlide, autoSpeak);

            // Se abriu pelo Tablet e já viu todos os slides, abre direto na Atividade (5 Questões)!
            // Se falou com o Prof. Fabio em pé, abre na aba Perguntar (enquanto sentar na carteira abre direto a Aula no Telão!)
            if (openedFromTablet && AllSlidesViewed())
                SwitchTab(1);
            else if (!openedFromTablet && SittableSeat.ActiveSeat == null)
                SwitchTab(2);
            else
                SwitchTab(0);

            UpdateVoiceBtn();
            IndustrialAudioEngine.PlayUiClick();
        }

        private void OnTeacherSkipLesson()
        {
            if (_runner == null || _runner.Session == null) return;
            SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeyBriefingSenaiDone, true);
            SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeySenaiQuizPassed, true);
            _runner.Session.missoesBlocos[KeySenaiQuizScore] = 5;
            _runner.RecordAuditEvent("DOCENTE_PULOU_AULA_SENAI", $"Modo Docente liberou acesso imediato do Encontro {_activeEncNum:00} (5/5 pts).");
            _runner.SyncStateDirectlyToErp(FindFirstObjectByType<PraxisMinimapAndExporter>());
            IndustrialAudioEngine.PlayChime(true);
            Close();
            if (SittableSeat.ActiveSeat != null) SittableSeat.ActiveSeat.StandUp();
            if (_player != null)
                _player.ShowToast($"[MODO DOCENTE] Aula SENAI ENC {_activeEncNum:00} liberada! Siga a seta verde para o Vestiário/Fábrica.", 5.5f);
        }

        public void Close()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            if (_root != null) _root.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen) return;

            bool speaking = NpcVoiceSynthesizer.IsSpeaking;
            if (_eqBox != null && _eqBox.activeSelf != speaking)
                _eqBox.SetActive(speaking);
            if (speaking)
            {
                for (int i = 0; i < _eqBars.Length; i++)
                {
                    if (_eqBars[i] == null) continue;
                    float lvl = NpcVoiceSynthesizer.GetFrequencyBarLevel(i, _eqBars.Length, Time.unscaledTime);
                    _eqBars[i].sizeDelta = new Vector2(4f, Mathf.Lerp(4f, 20f, lvl));
                    if (_eqImgs[i] != null)
                        _eqImgs[i].color = PraxisUiKit.ColEmerald;
                }
            }

            if (Time.frameCount - _openedFrame <= 2) return;

            bool esc = false;
            bool enter = false;
#if ENABLE_INPUT_SYSTEM
            var kb = Keyboard.current;
            if (kb != null)
            {
                esc = kb.escapeKey.wasPressedThisFrame;
                enter = kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame;
            }
#else
            esc = Input.GetKeyDown(KeyCode.Escape);
            enter = Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter);
#endif
            if (esc)
            {
                Close();
                return;
            }
            if (enter && _panelAsk != null && _panelAsk.activeSelf && _inpQuestion != null && !string.IsNullOrWhiteSpace(_inpQuestion.text))
            {
                SendQuestionToProfFabio();
            }
        }

        private void ShowSlide(int idx, bool speak)
        {
            var plan = EnsureActivePlan();
            if (plan == null || plan.Slides == null || plan.Slides.Length == 0) return;

            int count = plan.Slides.Length;
            _slideIndex = Mathf.Clamp(idx, 0, count - 1);
            _visitedSlidesMask |= (1 << _slideIndex);
            var slide = plan.Slides[_slideIndex];

            // Sincroniza o Telão 4K real na parede da Sala SENAI com o slide EXATO do Encontro atual!
            if (TrainingScreenController.Instance != null)
                TrainingScreenController.Instance.ShowEncounterSlide(_activeEncNum, _slideIndex);

            if (_txtSlideTag != null) _txtSlideTag.text = slide.Tag;
            if (_txtSlideTitle != null) _txtSlideTitle.text = slide.Title;
            if (_txtSlideCounter != null) _txtSlideCounter.text = $"Slide {_slideIndex + 1}/{count}";
            if (_txtNextBtn != null)
                _txtNextBtn.text = _slideIndex < count - 1 ? "Próximo Slide >" : (AllSlidesViewed() ? "Atividade (5 Questões) >" : "Ver Slides Pendentes");

            if (_txtSlideBullets != null)
            {
                var sb = new StringBuilder();
                if (slide.Bullets != null)
                {
                    for (int i = 0; i < slide.Bullets.Length; i++)
                    {
                        if (i > 0) sb.Append("\n");
                        sb.Append("- ").Append(slide.Bullets[i]);
                    }
                }
                _txtSlideBullets.text = sb.ToString();
            }

            if (_txtSpeechQuote != null)
                _txtSpeechQuote.text = $"\"{slide.TeacherSpeech}\"";
            if (_lessonScroll != null)
                _lessonScroll.verticalNormalizedPosition = 1f;

            if (speak && !string.IsNullOrWhiteSpace(slide.TeacherSpeech))
                NpcVoiceSynthesizer.Speak(slide.TeacherSpeech, preferFemale: false);

            if (AllSlidesViewed())
            {
                if (_runner != null && _runner.Session != null)
                    SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeyBriefingSenaiDone, true);
            }
            RefreshQuizTabLabel();
        }

        private void RefreshQuizTabLabel()
        {
            if (_txtTabQuiz == null) return;
            bool passed = _runner != null && _runner.Session != null && SectorEpiCatalog.HasSpecificEpi(_runner.Session, KeySenaiQuizPassed);
            if (passed)
                _txtTabQuiz.text = "2. ATIVIDADE [APROVADO]";
            else if (AllSlidesViewed())
                _txtTabQuiz.text = "2. ATIVIDADE (5 Q · 5 PTS)";
            else
                _txtTabQuiz.text = "2. ATIVIDADE (VER SLIDES)";
        }

        private void OnNextOrFinishClicked()
        {
            var plan = EnsureActivePlan();
            int count = (plan != null && plan.Slides != null) ? plan.Slides.Length : 1;
            if (_slideIndex < count - 1)
            {
                IndustrialAudioEngine.PlayUiClick();
                ShowSlide(_slideIndex + 1, true);
            }
            else if (AllSlidesViewed())
            {
                IndustrialAudioEngine.PlayChime(true);
                SwitchTab(1);
            }
            else
            {
                for (int i = 0; i < count; i++)
                {
                    if ((_visitedSlidesMask & (1 << i)) == 0)
                    {
                        ShowSlide(i, true);
                        return;
                    }
                }
            }
        }

        private void SwitchTab(int tabIdx)
        {
            if (tabIdx == 1 && !AllSlidesViewed())
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                if (_player != null)
                    _player.ShowToast("ATIVIDADE BLOQUEADA: Assista a todos os slides do Prof. Fabio no Telão 4K primeiro para liberar as 5 questões!", 5.5f);
                tabIdx = 0;
            }

            _activeTabIdx = tabIdx;
            if (_panelLesson != null) _panelLesson.SetActive(tabIdx == 0);
            if (_panelQuiz   != null) _panelQuiz.SetActive(tabIdx == 1);
            if (_panelAsk    != null) _panelAsk.SetActive(tabIdx == 2);

            ApplyPanelLayout(keepUserPosition: _dragger != null && _dragger.HasBeenDraggedByUser);

            Color activeCol = new Color(0.08f, 0.44f, 0.64f, 1f);
            if (_tabLessonBg != null) _tabLessonBg.color = tabIdx == 0 ? activeCol : PraxisUiKit.ColCardAlt;
            if (_tabQuizBg   != null) _tabQuizBg.color   = tabIdx == 1 ? activeCol : (AllSlidesViewed() ? new Color(0.08f, 0.36f, 0.28f, 1f) : new Color(0.20f, 0.22f, 0.28f, 0.85f));
            if (_tabAskBg    != null) _tabAskBg.color    = tabIdx == 2 ? activeCol : PraxisUiKit.ColCardAlt;

            if (tabIdx == 1)
            {
                NpcVoiceSynthesizer.StopSpeaking();
                RenderQuizQuestion();
            }
            else if (tabIdx == 2 && _txtAskReply != null && string.IsNullOrEmpty(_txtAskReply.text))
            {
                var plan = EnsureActivePlan();
                _txtAskReply.text = $"Olá! Sou o Prof. Fabio. Pode me perguntar qualquer dúvida sobre o {plan.BlockLabel} ({plan.LessonTitle}), sobre o que fazer hoje na fábrica 3D ou sobre a atividade de 5 questões!";
            }
        }

        private void RenderQuizQuestion()
        {
            var plan = EnsureActivePlan();
            var questions = plan.Questions;
            _quizIndex = Mathf.Clamp(_quizIndex, 0, questions.Length - 1);
            var q = questions[_quizIndex];
            int answered = 0;
            for (int i = 0; i < _quizAnswers.Length && i < questions.Length; i++) if (_quizAnswers[i] >= 0) answered++;

            if (_txtQuizStatus != null)
                _txtQuizStatus.text = $"ATIVIDADE {plan.BlockLabel} · QUESTÃO {_quizIndex + 1} DE {questions.Length}  ({answered}/{questions.Length} respondidas · mínimo 4 acertos · 1 pt/acerto)";
            if (_txtQuizQuestion != null)
                _txtQuizQuestion.text = q.Question;

            int picked = _quizAnswers[_quizIndex];
            for (int i = 0; i < 4; i++)
            {
                if (_quizOptTxts[i] != null) _quizOptTxts[i].text = q.Options[i];
                if (_quizOptImgs[i] != null)
                {
                    _quizOptImgs[i].color = picked == i
                        ? new Color(0.08f, 0.48f, 0.70f, 1f)
                        : PraxisUiKit.ColCard;
                }
            }

            if (_txtQuizNextBtn != null)
                _txtQuizNextBtn.text = _quizIndex < questions.Length - 1 ? "Próxima >" : "CORRIGIR & LIBERAR FÁBRICA [OK]";
        }

        private void SelectQuizOption(int optIdx)
        {
            _quizAnswers[_quizIndex] = optIdx;
            IndustrialAudioEngine.PlayUiClick();
            if (_txtQuizFeedback != null) _txtQuizFeedback.text = "";
            RenderQuizQuestion();
        }

        private void OnQuizNextOrSubmit()
        {
            var plan = EnsureActivePlan();
            var questions = plan.Questions;
            if (_quizIndex < questions.Length - 1)
            {
                _quizIndex++;
                IndustrialAudioEngine.PlayUiClick();
                RenderQuizQuestion();
                return;
            }

            for (int i = 0; i < questions.Length; i++)
            {
                if (_quizAnswers[i] < 0)
                {
                    _quizIndex = i;
                    RenderQuizQuestion();
                    if (_txtQuizFeedback != null)
                    {
                        _txtQuizFeedback.color = PraxisUiKit.ColAmber;
                        _txtQuizFeedback.text = $"Responda a Questão {i + 1} antes de finalizar a atividade!";
                    }
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    return;
                }
            }

            int score = 0;
            var wrongNums = new StringBuilder();
            for (int i = 0; i < questions.Length; i++)
            {
                if (_quizAnswers[i] == questions[i].CorrectIndex) score++;
                else
                {
                    if (wrongNums.Length > 0) wrongNums.Append(", ");
                    wrongNums.Append($"Q{i + 1}");
                }
            }

            if (_runner != null && _runner.Session != null)
            {
                _runner.Session.missoesBlocos[KeySenaiQuizScore] = score;
            }

            if (score >= 4)
            {
                if (_runner != null && _runner.Session != null)
                {
                    SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeyBriefingSenaiDone, true);
                    SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeySenaiQuizPassed, true);
                    _runner.Session.missoesBlocos[KeySenaiQuizScore] = score;
                    _runner.RecordAuditEvent("AVALIACAO_SENAI_APROVADA",
                        $"Aprendiz aprovado na Atividade {plan.BlockLabel} no Tablet SENAI ({score}/5 pts). Acesso à fábrica liberado!");
                    _runner.SyncStateDirectlyToErp(FindFirstObjectByType<PraxisMinimapAndExporter>());
                }
                RefreshQuizTabLabel();
                IndustrialAudioEngine.PlayChime(true);
                if (_txtQuizFeedback != null)
                {
                    _txtQuizFeedback.color = PraxisUiKit.ColEmerald;
                    _txtQuizFeedback.text = $"APROVADO ({score}/5 pts sincronizados no ERP)! Porta para o Vestiário/Fábrica DESTRAVADA! Levante [ESC] e siga a SETA VERDE!";
                }
                if (_player != null)
                    _player.ShowToast($"ATIVIDADE SENAI APROVADA ({score}/5 pts)! Levante da carteira e siga a SETA VERDE até o Vestiário para vestir seus EPIs!", 9.0f);
                NpcVoiceSynthesizer.Speak($"Excelente! Você acertou {score} de 5 questões e garantiu {score} pontos no PRAXIS ERP. A porta para o Vestiário já está liberada — levante da carteira e siga a seta verde!", false);
            }
            else
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                if (_txtQuizFeedback != null)
                {
                    _txtQuizFeedback.color = PraxisUiKit.ColRose;
                    _txtQuizFeedback.text = $"Pontuação: {score}/5 (mínimo 4/5 para liberar a fábrica). Revise os slides no Telão 4K e corrija: {wrongNums}.";
                }
            }
        }

        private void SendQuestionToProfFabio()
        {
            if (_isLoadingAsk || _inpQuestion == null) return;
            string q = _inpQuestion.text.Trim();
            if (string.IsNullOrEmpty(q)) return;

            _inpQuestion.text = "";
            _isLoadingAsk = true;
            if (_btnSend != null) _btnSend.interactable = false;
            if (_txtSendBtn != null) _txtSendBtn.text = "...";
            if (_txtAskReply != null) _txtAskReply.text = "Prof. Fabio está respondendo...";

            var uc = UcCurriculumCatalog.GetActive();
            string persona = $"{uc.TeacherName} ({uc.TeacherRole} · {uc.UcName})";

            if (jotaClient != null)
            {
                jotaClient.AskManager("NPC_ProfFabio", persona, q, reply =>
                {
                    _isLoadingAsk = false;
                    if (_btnSend != null) _btnSend.interactable = true;
                    if (_txtSendBtn != null) _txtSendBtn.text = "Enviar";
                    if (_txtAskReply != null) _txtAskReply.text = reply;
                    NpcVoiceSynthesizer.Speak(reply, preferFemale: false);
                });
            }
            else
            {
                _isLoadingAsk = false;
                if (_btnSend != null) _btnSend.interactable = true;
                if (_txtSendBtn != null) _txtSendBtn.text = "Enviar";
                string fallback = $"Na UC {uc.UcName}, trabalhamos 5 blocos práticos. Passe pelos 5 slides no Telão 4K, conclua a avaliação no Tablet e siga pelo túnel para a Recepção SST!";
                if (_txtAskReply != null) _txtAskReply.text = fallback;
                NpcVoiceSynthesizer.Speak(fallback, preferFemale: false);
            }
        }

        private void UpdateVoiceBtn()
        {
            if (_txtVoiceBtn != null)
                _txtVoiceBtn.text = NpcVoiceSynthesizer.VoiceEnabled ? "Voz ON" : "Voz OFF";
        }

        private void ApplyPanelLayout(bool keepUserPosition)
        {
            if (_rootRt == null) return;
            Vector2 prevPos = _rootRt.anchoredPosition;
            RectTransform canvasRt = _canvas != null ? _canvas.GetComponent<RectTransform>() : null;
            float availW = canvasRt != null && canvasRt.rect.width > 100f ? (canvasRt.rect.width - 36f) : 1860f;
            float availH = canvasRt != null && canvasRt.rect.height > 100f ? (canvasRt.rect.height - 96f) : 980f;
            bool compactMobile = canvasRt != null && canvasRt.rect.width < 1180f;

            float desiredW = compactMobile ? availW : (_isExpanded ? 1160f : 720f);
            float desiredH = compactMobile
                ? Mathf.Min(availH, _activeTabIdx == 0 ? 740f : 820f)
                : (_activeTabIdx == 0 ? (_isExpanded ? 780f : 560f) : (_isExpanded ? 840f : 740f));

            float w = Mathf.Min(desiredW, availW);
            float h = Mathf.Min(desiredH, availH);

            if (!keepUserPosition)
            {
                if (compactMobile || _isExpanded)
                {
                    _rootRt.anchorMin = new Vector2(0.5f, 0.5f);
                    _rootRt.anchorMax = new Vector2(0.5f, 0.5f);
                    _rootRt.pivot     = new Vector2(0.5f, 0.5f);
                    _rootRt.anchoredPosition = new Vector2(0f, -6f);
                }
                else
                {
                    // Ancora à direita/inferior no desktop para manter o TELÃO 4K e o PROF. FABIO 100% visíveis ao fundo!
                    _rootRt.anchorMin = new Vector2(1f, 0.5f);
                    _rootRt.anchorMax = new Vector2(1f, 0.5f);
                    _rootRt.pivot     = new Vector2(1f, 0.5f);
                    _rootRt.anchoredPosition = new Vector2(-24f, -34f);
                }
            }
            else
            {
                _rootRt.anchoredPosition = prevPos;
            }
            _rootRt.sizeDelta = new Vector2(w, h);
            if (_dragger != null) _dragger.ClampToViewport();
            if (_txtExpandBtn != null) _txtExpandBtn.text = _isExpanded ? "Normal" : "Ampliar";
        }

        private void ToggleExpandSize()
        {
            _isExpanded = !_isExpanded;
            IndustrialAudioEngine.PlayUiClick();
            ApplyPanelLayout(keepUserPosition: _dragger != null && _dragger.HasBeenDraggedByUser);
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_SenaiTraining_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 78;

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Painel amplo, legível, redimensionável (Ampliar/Normal) e ARRASTÁVEL pelo cabeçalho (mouse ou toque!)
            _root = PraxisUiKit.MakeRoundedPanel("SenaiTraining_Card", cGo.transform, PraxisUiKit.ColBgFloat, useSmallRadius: false, raycast: true);
            _rootRt = _root.GetComponent<RectTransform>();
            PraxisUiKit.SetRect(_root, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(140f, 34f), new Vector2(840f, 590f));
            PraxisUiKit.AddBorderOutline(_root.transform, new Color(0.14f, 0.78f, 0.90f, 0.78f));

            // Cabeçalho ARRASTÁVEL (clique/toque e arraste para reposicionar livremente!)
            var hdr = PraxisUiKit.MakeRoundedPanel("Hdr", _root.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-20, 68));
            _dragger = DraggableUiPanel.Attach(hdr, _rootRt);

            _txtHeaderTitle = PraxisUiKit.MakeText("Title", hdr.transform, "Prof. Fabio · Centro de Treinamento SENAI", 17, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtHeaderTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(14, -8), new Vector2(-392, 26));

            _txtHeaderSub = PraxisUiKit.MakeText("Sub", hdr.transform, "UC Aprimoramento Profissional · 80h  |  Arraste aqui para mover", 12, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtHeaderSub.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(14, 8), new Vector2(-392, 20));

            // Equalizador 6 barras (visível apenas enquanto a voz está falando!)
            _eqBox = new GameObject("Eq", typeof(RectTransform));
            _eqBox.transform.SetParent(hdr.transform, false);
            PraxisUiKit.SetRect(_eqBox, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-224, 0), new Vector2(42, 24));
            for (int i = 0; i < 6; i++)
            {
                var bg = new GameObject($"B{i}", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(_eqBox.transform, false);
                var img = bg.GetComponent<Image>();
                img.color = PraxisUiKit.ColEmerald;
                img.raycastTarget = false;
                var rt = bg.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(i * 7f, 0f);
                rt.sizeDelta = new Vector2(4f, 6f);
                _eqBars[i] = rt;
                _eqImgs[i] = img;
            }
            _eqBox.SetActive(false);

            var bSkip = PraxisUiKit.MakeButton("BtnTeacherSkip", hdr.transform, "Pular (Docente)", new Color(0.68f, 0.42f, 0.06f, 1f), Color.white, 11, OnTeacherSkipLesson);
            PraxisUiKit.SetRect(bSkip, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-276, 0), new Vector2(110, 30));
            _btnTeacherSkipGo = bSkip;
            _btnTeacherSkipGo.SetActive(MvpIndustrialHud.IsTeacherSessionActive);

            var bExpand = PraxisUiKit.MakeButton("BtnExpand", hdr.transform, "Ampliar", new Color(0.11f, 0.28f, 0.44f, 1f), Color.white, 12, ToggleExpandSize);
            PraxisUiKit.SetRect(bExpand, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-132, 0), new Vector2(74, 32));
            _txtExpandBtn = bExpand.GetComponentInChildren<Text>();

            var bVoice = PraxisUiKit.MakeButton("BtnVoice", hdr.transform, "Voz ON", PraxisUiKit.ColCard, Color.white, 12, () =>
            {
                NpcVoiceSynthesizer.ToggleVoice();
                UpdateVoiceBtn();
            });
            PraxisUiKit.SetRect(bVoice, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-54, 0), new Vector2(72, 32));
            _txtVoiceBtn = bVoice.GetComponentInChildren<Text>();

            var bClose = PraxisUiKit.MakeButton("BtnClose", hdr.transform, "X", new Color(0.55f, 0.14f, 0.20f, 1f), Color.white, 14, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(36, 32));

            // 3 Abas proporcionais com HorizontalLayoutGroup (ZERO sobreposição em qualquer largura!)
            var tabBar = new GameObject("TabBar", typeof(RectTransform), typeof(HorizontalLayoutGroup));
            tabBar.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(tabBar, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -86), new Vector2(-24, 38));
            var hlg = tabBar.GetComponent<HorizontalLayoutGroup>();
            hlg.spacing = 8f;
            hlg.childControlWidth = true;
            hlg.childControlHeight = true;
            hlg.childForceExpandWidth = true;
            hlg.childForceExpandHeight = true;

            var bTabL = PraxisUiKit.MakeButton("TabLesson", tabBar.transform, "1. AULA (TELÃO 4K)", new Color(0.08f, 0.44f, 0.64f, 1f), Color.white, 13, () => SwitchTab(0));
            _tabLessonBg = bTabL.GetComponent<Image>();

            var bTabQ = PraxisUiKit.MakeButton("TabQuiz", tabBar.transform, "2. AVALIAÇÃO (TRAVADA)", new Color(0.20f, 0.22f, 0.28f, 0.85f), Color.white, 13, () => SwitchTab(1));
            _tabQuizBg = bTabQ.GetComponent<Image>();
            _txtTabQuiz = bTabQ.GetComponentInChildren<Text>();

            var bTabA = PraxisUiKit.MakeButton("TabAsk", tabBar.transform, "3. PERGUNTAR", PraxisUiKit.ColCardAlt, Color.white, 13, () => SwitchTab(2));
            _tabAskBg = bTabA.GetComponent<Image>();

            // === PAINEL 1: AULA NO TABLET + TELÃO 4K (COM SCROLL SUAVE — ZERO TEXTO CORTADO!) ===
            _panelLesson = new GameObject("PanelLesson", typeof(RectTransform));
            _panelLesson.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(_panelLesson, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -64), new Vector2(-24, -142));

            _txtSlideTag = PraxisUiKit.MakeText("SlideTag", _panelLesson.transform, "", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtSlideTag.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(0, 20));

            _txtSlideTitle = PraxisUiKit.MakeText("SlideTitle", _panelLesson.transform, "", 17, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtSlideTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(0, 26));

            var speechBox = PraxisUiKit.MakeRoundedPanel("SpeechBox", _panelLesson.transform, new Color(0.06f, 0.16f, 0.26f, 0.96f), useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(speechBox, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 2), new Vector2(0, -112));
            PraxisUiKit.AddBorderOutline(speechBox.transform, new Color(0.14f, 0.78f, 0.90f, 0.45f));

            var vpGo = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            vpGo.transform.SetParent(speechBox.transform, false);
            PraxisUiKit.StretchFull(vpGo);

            var contentGo = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter), typeof(VerticalLayoutGroup));
            contentGo.transform.SetParent(vpGo.transform, false);
            var crt = contentGo.GetComponent<RectTransform>();
            crt.anchorMin = new Vector2(0, 1); crt.anchorMax = new Vector2(1, 1); crt.pivot = new Vector2(0.5f, 1);
            crt.anchoredPosition = Vector2.zero; crt.sizeDelta = new Vector2(0, 200);
            contentGo.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var vlg = contentGo.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(14, 14, 10, 12);
            vlg.spacing = 8f;
            vlg.childControlWidth = true;
            vlg.childControlHeight = true;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            var spLbl = PraxisUiKit.MakeText("SpLbl", contentGo.transform, "PROF. FABIO (ACOMPANHE NO TELÃO 4K):", 14, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            spLbl.verticalOverflow = VerticalWrapMode.Overflow;

            _txtSpeechQuote = PraxisUiKit.MakeText("SpTxt", contentGo.transform, "", 18, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _txtSpeechQuote.lineSpacing = 1.28f;
            _txtSpeechQuote.verticalOverflow = VerticalWrapMode.Overflow;

            var bLbl = PraxisUiKit.MakeText("BulLbl", contentGo.transform, "PONTOS-CHAVE DO SLIDE:", 14, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.UpperLeft);
            bLbl.verticalOverflow = VerticalWrapMode.Overflow;

            _txtSlideBullets = PraxisUiKit.MakeText("BulTxt", contentGo.transform, "", 16, FontStyle.Normal, new Color(0.88f, 0.95f, 1.0f, 1f), TextAnchor.UpperLeft);
            _txtSlideBullets.lineSpacing = 1.26f;
            _txtSlideBullets.verticalOverflow = VerticalWrapMode.Overflow;

            _lessonScroll = speechBox.AddComponent<ScrollRect>();
            _lessonScroll.viewport = vpGo.GetComponent<RectTransform>();
            _lessonScroll.content = crt;
            _lessonScroll.horizontal = false;
            _lessonScroll.vertical = true;
            _lessonScroll.movementType = ScrollRect.MovementType.Clamped;
            _lessonScroll.scrollSensitivity = 24f;

            var bPrev = PraxisUiKit.MakeButton("BtnPrev", _panelLesson.transform, "< Anterior", PraxisUiKit.ColCardAlt, Color.white, 14, () =>
            {
                IndustrialAudioEngine.PlayUiClick();
                ShowSlide(_slideIndex - 1, true);
            });
            PraxisUiKit.SetRect(bPrev, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 4), new Vector2(132, 44));

            var bReplay = PraxisUiKit.MakeButton("BtnReplay", _panelLesson.transform, "Ouvir", new Color(0.12f, 0.36f, 0.54f, 1f), Color.white, 14, () =>
            {
                var plan = EnsureActivePlan();
                if (plan != null && plan.Slides != null && _slideIndex < plan.Slides.Length)
                    NpcVoiceSynthesizer.Speak(plan.Slides[_slideIndex].TeacherSpeech, preferFemale: false);
            });
            PraxisUiKit.SetRect(bReplay, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(140, 4), new Vector2(88, 44));

            _txtSlideCounter = PraxisUiKit.MakeText("Counter", _panelLesson.transform, "Slide 1/5", 14, FontStyle.Bold, PraxisUiKit.ColTextMuted, TextAnchor.MiddleCenter);
            PraxisUiKit.SetRect(_txtSlideCounter.gameObject, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(14, 14), new Vector2(120, 26));

            var bNext = PraxisUiKit.MakeButton("BtnNext", _panelLesson.transform, "Próximo Slide >", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 14, OnNextOrFinishClicked);
            PraxisUiKit.SetRect(bNext, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(226, 44));
            _txtNextBtn = bNext.GetComponentInChildren<Text>();

            // === PAINEL 2: AVALIAÇÃO MÚLTIPLA ESCOLHA (5 QUESTÕES NO TABLET) ===
            _panelQuiz = new GameObject("PanelQuiz", typeof(RectTransform));
            _panelQuiz.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(_panelQuiz, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -64), new Vector2(-24, -142));

            _txtQuizStatus = PraxisUiKit.MakeText("QuizStatus", _panelQuiz.transform, "", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtQuizStatus.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(0, 22));

            var qBox = PraxisUiKit.MakeRoundedPanel("QBox", _panelQuiz.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(qBox, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(0, 78));
            _txtQuizQuestion = PraxisUiKit.MakeText("QText", qBox.transform, "", 16, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtQuizQuestion.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -12));

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var opt = PraxisUiKit.MakeRoundedPanel($"Opt_{i}", _panelQuiz.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: true);
                PraxisUiKit.SetRect(opt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -116 - i * 80), new Vector2(0, 72));
                PraxisUiKit.AddBorderOutline(opt.transform, PraxisUiKit.ColBorder);
                var btn = opt.AddComponent<Button>();
                btn.onClick.AddListener(() => SelectQuizOption(idx));
                var txt = PraxisUiKit.MakeText("Txt", opt.transform, "", 15, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(txt.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -10));
                _quizOptBtns[i] = btn;
                _quizOptImgs[i] = opt.GetComponent<Image>();
                _quizOptTxts[i] = txt;
            }

            _txtQuizFeedback = PraxisUiKit.MakeText("QuizFeedback", _panelQuiz.transform, "", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtQuizFeedback.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(0, 54));

            var bQPrev = PraxisUiKit.MakeButton("BtnQPrev", _panelQuiz.transform, "< Questão Ant.", PraxisUiKit.ColCardAlt, Color.white, 14, () =>
            {
                if (_quizIndex > 0) { _quizIndex--; IndustrialAudioEngine.PlayUiClick(); RenderQuizQuestion(); }
            });
            PraxisUiKit.SetRect(bQPrev, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 4), new Vector2(174, 44));

            var bQNext = PraxisUiKit.MakeButton("BtnQNext", _panelQuiz.transform, "Próxima >", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 14, OnQuizNextOrSubmit);
            PraxisUiKit.SetRect(bQNext, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(236, 44));
            _txtQuizNextBtn = bQNext.GetComponentInChildren<Text>();

            _panelQuiz.SetActive(false);

            // === PAINEL 3: PERGUNTAR AO PROF. FABIO (COM SCROLL SUAVE) ===
            _panelAsk = new GameObject("PanelAsk", typeof(RectTransform));
            _panelAsk.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(_panelAsk, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -64), new Vector2(-24, -142));

            var askInfo = PraxisUiKit.MakeText("AskInfo", _panelAsk.transform,
                "Tire dúvidas sobre a UC Aprimoramento Profissional, capacidades, conhecimentos, NRs ou encontros:",
                13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(askInfo.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(0, 38));

            var replyBox = PraxisUiKit.MakeRoundedPanel("ReplyBox", _panelAsk.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(replyBox, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(0, -112));
            PraxisUiKit.AddBorderOutline(replyBox.transform, PraxisUiKit.ColBorder);

            var askVp = new GameObject("Viewport", typeof(RectTransform), typeof(RectMask2D));
            askVp.transform.SetParent(replyBox.transform, false);
            PraxisUiKit.StretchFull(askVp);
            var askCont = new GameObject("Content", typeof(RectTransform), typeof(ContentSizeFitter), typeof(VerticalLayoutGroup));
            askCont.transform.SetParent(askVp.transform, false);
            var acrt = askCont.GetComponent<RectTransform>();
            acrt.anchorMin = new Vector2(0, 1); acrt.anchorMax = new Vector2(1, 1); acrt.pivot = new Vector2(0.5f, 1);
            acrt.anchoredPosition = Vector2.zero; acrt.sizeDelta = new Vector2(0, 200);
            askCont.GetComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var avlg = askCont.GetComponent<VerticalLayoutGroup>();
            avlg.padding = new RectOffset(14, 14, 12, 12);
            avlg.childControlWidth = true; avlg.childControlHeight = true;
            avlg.childForceExpandWidth = true; avlg.childForceExpandHeight = false;

            _txtAskReply = PraxisUiKit.MakeText("AskReply", askCont.transform, "", 16, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            _txtAskReply.lineSpacing = 1.24f;
            _txtAskReply.verticalOverflow = VerticalWrapMode.Overflow;

            _askScroll = replyBox.AddComponent<ScrollRect>();
            _askScroll.viewport = askVp.GetComponent<RectTransform>();
            _askScroll.content = acrt;
            _askScroll.horizontal = false;
            _askScroll.vertical = true;
            _askScroll.movementType = ScrollRect.MovementType.Clamped;
            _askScroll.scrollSensitivity = 24f;

            _inpQuestion = PraxisUiKit.MakeInputField("InpProfFabio", _panelAsk.transform, "Digite sua pergunta ao Prof. Fabio e aperte Enter...", "", 15);
            PraxisUiKit.SetRect(_inpQuestion.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 4), new Vector2(-118, 44));

            var bSendGo = PraxisUiKit.MakeButton("BtnSendProf", _panelAsk.transform, "Enviar", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 14, SendQuestionToProfFabio);
            PraxisUiKit.SetRect(bSendGo, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(108, 44));
            _btnSend = bSendGo.GetComponent<Button>();
            _txtSendBtn = bSendGo.GetComponentInChildren<Text>();

            _panelAsk.SetActive(false);
        }
    }
}
