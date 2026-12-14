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
    /// Interface compacta da Aula SENAI (Prof. Fabio / Telão 4K / Tablet da Carteira):
    /// - Mantém o Telão 4K e o Prof. Fabio 100% visíveis ao fundo (card à direita, SEM véu escuro!)
    /// - Aba 1 (AULA): 5 slides sincronizados ao vivo com o Telão 4K + voz humana masculina do Prof. Fabio
    /// - Aba 2 (AVALIAÇÃO — 5 QUESTÕES): Liberada SOMENTE após o aluno visualizar todos os 5 slides no Telão!
    ///   Aprovação (>= 4/5) destrava automaticamente a porta do Túnel Coberto para acessar a Recepção SST!
    /// - Aba 3 (PERGUNTAR): Tira-dúvidas aberto com o Prof. Fabio (IA + base curricular completa da UC)
    /// </summary>
    public sealed class TrainingBriefingModal : MonoBehaviour
    {
        public const string KeyBriefingSenaiDone = "AULA_INAUGURAL_SENAI_OK";
        public const string KeySenaiQuizPassed   = "AVALIACAO_SENAI_APROVADA";

        public static TrainingBriefingModal Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._root != null && Instance._root.activeSelf;

        public JotaRadioClient jotaClient;

        private sealed class QuizItem
        {
            public string Question;
            public string[] Options;
            public int CorrectIndex;
        }

        private static readonly QuizItem[] UcQuizQuestions =
        {
            new QuizItem
            {
                Question = "1/5 · Qual é o objetivo principal da UC Aprimoramento Profissional (AIAP 80h)?",
                Options = new[]
                {
                    "A) Apenas memorizar nomes de ferramentas sem aplicar na prática",
                    "B) Identificar e resolver problemas reais da indústria de forma integrada e segura",
                    "C) Substituir todas as normas de segurança por decisões individuais",
                    "D) Operar máquinas sem acompanhar indicadores de produção"
                },
                CorrectIndex = 1
            },
            new QuizItem
            {
                Question = "2/5 · Na hierarquia de controle de riscos (NR-01/NR-06), o que deve ser priorizado ANTES do EPI?",
                Options = new[]
                {
                    "A) Equipamento de Proteção Coletiva (EPC), reduzindo o risco na fonte para todos",
                    "B) Uso de boné comum e tênis esportivo pessoal",
                    "C) Aumentar a velocidade das esteiras produtivas",
                    "D) Dispensar o Certificado de Aprovação (CA) dos equipamentos"
                },
                CorrectIndex = 0
            },
            new QuizItem
            {
                Question = "3/5 · Quais ferramentas compõem o diagnóstico de dados do Bloco 1 (Encontros 01 a 04)?",
                Options = new[]
                {
                    "A) Apenas conversas informais sem registro de paradas",
                    "B) Mapa de Riscos, 5S, Diagrama Espaguete, OEE (D×P×Q), Pareto 80/20 e APR",
                    "C) Somente pintura de paredes sem medir tempo de parada",
                    "D) Exclusivamente programação de robô 6-eixos sem segurança"
                },
                CorrectIndex = 1
            },
            new QuizItem
            {
                Question = "4/5 · Qual procedimento e norma garantem Energia Zero (0 V) na Subestação 380V (Bloco 3)?",
                Options = new[]
                {
                    "A) Conama 275 — coleta seletiva de papelão",
                    "B) Setup Rápido SMED com a máquina ligada",
                    "C) Bloqueio e Etiquetagem LOTO (NR-10) com cadeado pessoal e teste de ausência de tensão",
                    "D) Diagrama Espaguete no corredor logístico"
                },
                CorrectIndex = 2
            },
            new QuizItem
            {
                Question = "5/5 · Após concluir a aula no Centro SENAI, qual sequência segura você deve cumprir antes de operar a fábrica?",
                Options = new[]
                {
                    "A) Entrar direto nas linhas sem EPI e sem falar com a Segurança",
                    "B) Atravessar o túnel até a Recepção SST (Eng. Fernanda) → Vestir uniforme no Vestiário → Retirar EPIs NR-06",
                    "C) Ir direto dirigir a empilhadeira NR-11 de roupa civil",
                    "D) Pular o vestiário e desativar os sensores de segurança"
                },
                CorrectIndex = 1
            }
        };

        private Canvas _canvas;
        private GameObject _root;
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

        // Equalizador discreto de voz (6 barras)
        private readonly RectTransform[] _eqBars = new RectTransform[6];
        private readonly Image[] _eqImgs = new Image[6];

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

        public void ResetProgress()
        {
            _visitedSlidesMask = 0;
            _slideIndex = 0;
            _quizIndex = 0;
            for (int i = 0; i < _quizAnswers.Length; i++) _quizAnswers[i] = -1;
            Close();
        }

        private bool AllSlidesViewed()
        {
            var uc = UcCurriculumCatalog.GetActive();
            int count = (uc != null && uc.Slides != null && uc.Slides.Length > 0) ? uc.Slides.Length : 5;
            int neededMask = (1 << count) - 1;
            return (_visitedSlidesMask & neededMask) == neededMask;
        }

        public void Open(SimulationRunner runner, MvpPlayerController player, bool openedFromTablet, bool autoSpeak = true)
        {
            _runner = runner;
            _player = player;
            _openedFrame = Time.frameCount;

            if (_root == null) BuildUi();
            _root.SetActive(true);

            var uc = UcCurriculumCatalog.GetActive();
            if (_txtHeaderTitle != null)
                _txtHeaderTitle.text = openedFromTablet ? $"Tablet do Aprendiz  ·  {uc.UcName}" : $"{uc.TeacherName}  ·  Centro de Treinamento SENAI";
            if (_txtHeaderSub != null)
                _txtHeaderSub.text = $"{uc.CourseName}  ·  {uc.Workload}";

            int startSlide = TrainingScreenController.Instance != null ? TrainingScreenController.Instance.CurrentSlideIndex : 0;
            ShowSlide(startSlide, autoSpeak && !openedFromTablet);

            // Se abriu pelo Tablet e já viu todos os 5 slides, abre direto na Avaliação!
            if (openedFromTablet && AllSlidesViewed())
                SwitchTab(1);
            else
                SwitchTab(0);

            UpdateVoiceBtn();
            IndustrialAudioEngine.PlayUiClick();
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
            for (int i = 0; i < _eqBars.Length; i++)
            {
                if (_eqBars[i] == null) continue;
                float lvl = speaking ? NpcVoiceSynthesizer.GetFrequencyBarLevel(i, _eqBars.Length, Time.unscaledTime) : 0.14f;
                _eqBars[i].sizeDelta = new Vector2(4f, Mathf.Lerp(4f, 20f, lvl));
                if (_eqImgs[i] != null)
                    _eqImgs[i].color = speaking ? PraxisUiKit.ColEmerald : PraxisUiKit.ColTextMuted;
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
            var uc = UcCurriculumCatalog.GetActive();
            if (uc == null || uc.Slides == null || uc.Slides.Length == 0) return;

            int count = uc.Slides.Length;
            _slideIndex = Mathf.Clamp(idx, 0, count - 1);
            _visitedSlidesMask |= (1 << _slideIndex);
            var slide = uc.Slides[_slideIndex];

            // Sincroniza o Telão 4K real na parede da Sala SENAI!
            if (TrainingScreenController.Instance != null)
                TrainingScreenController.Instance.ShowSlide(_slideIndex);

            if (_txtSlideTag != null) _txtSlideTag.text = slide.Tag;
            if (_txtSlideTitle != null) _txtSlideTitle.text = slide.Title;
            if (_txtSlideCounter != null) _txtSlideCounter.text = $"Slide {_slideIndex + 1}/{count}";
            if (_txtNextBtn != null)
                _txtNextBtn.text = _slideIndex < count - 1 ? "Próximo Slide ▶" : (AllSlidesViewed() ? "Fazer Avaliação (5 Q) ▶" : "Ver Slides Pendentes");

            if (_txtSlideBullets != null)
            {
                var sb = new StringBuilder();
                if (slide.Bullets != null)
                {
                    for (int i = 0; i < slide.Bullets.Length; i++)
                    {
                        if (i > 0) sb.Append("\n\n");
                        sb.Append("• ").Append(slide.Bullets[i]);
                    }
                }
                _txtSlideBullets.text = sb.ToString();
            }

            if (_txtSpeechQuote != null)
                _txtSpeechQuote.text = $"\"{slide.TeacherSpeech}\"";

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
                _txtTabQuiz.text = "AVALIAÇÃO ✔ (APROVADO)";
            else if (AllSlidesViewed())
                _txtTabQuiz.text = "AVALIAÇÃO (5 QUESTÕES)";
            else
                _txtTabQuiz.text = "AVALIAÇÃO [BLOQUEADA]";
        }

        private void OnNextOrFinishClicked()
        {
            var uc = UcCurriculumCatalog.GetActive();
            int count = (uc != null && uc.Slides != null) ? uc.Slides.Length : 1;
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
                // Volta para o primeiro slide ainda não visto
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
            // Aba 1 (Avaliação) só libera após visualizar TODOS os 5 slides no Telão 4K!
            if (tabIdx == 1 && !AllSlidesViewed())
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                if (_player != null)
                    _player.ShowToast("AVALIAÇÃO BLOQUEADA: Passe por todos os 5 slides no Telão 4K primeiro para liberar a avaliação no Tablet!", 5.5f);
                tabIdx = 0;
            }

            if (_panelLesson != null) _panelLesson.SetActive(tabIdx == 0);
            if (_panelQuiz   != null) _panelQuiz.SetActive(tabIdx == 1);
            if (_panelAsk    != null) _panelAsk.SetActive(tabIdx == 2);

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
                var uc = UcCurriculumCatalog.GetActive();
                _txtAskReply.text = $"Olá! Sou o {uc.TeacherName}. Pode me perguntar qualquer coisa sobre o objetivo da UC {uc.UcName}, as capacidades técnicas e socioemocionais, os 5 blocos de conhecimentos ou a avaliação no tablet!";
            }
        }

        private void RenderQuizQuestion()
        {
            _quizIndex = Mathf.Clamp(_quizIndex, 0, UcQuizQuestions.Length - 1);
            var q = UcQuizQuestions[_quizIndex];
            int answered = 0;
            for (int i = 0; i < _quizAnswers.Length; i++) if (_quizAnswers[i] >= 0) answered++;

            if (_txtQuizStatus != null)
                _txtQuizStatus.text = $"AVALIAÇÃO NO TABLET · QUESTÃO {_quizIndex + 1} DE {UcQuizQuestions.Length}  ({answered}/{UcQuizQuestions.Length} respondidas · mínimo 4 acertos)";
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
                _txtQuizNextBtn.text = _quizIndex < UcQuizQuestions.Length - 1 ? "Próxima ▶" : "CORRIGIR AVALIAÇÃO ✔";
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
            if (_quizIndex < UcQuizQuestions.Length - 1)
            {
                _quizIndex++;
                IndustrialAudioEngine.PlayUiClick();
                RenderQuizQuestion();
                return;
            }

            // Verifica se respondeu todas
            for (int i = 0; i < UcQuizQuestions.Length; i++)
            {
                if (_quizAnswers[i] < 0)
                {
                    _quizIndex = i;
                    RenderQuizQuestion();
                    if (_txtQuizFeedback != null)
                    {
                        _txtQuizFeedback.color = PraxisUiKit.ColAmber;
                        _txtQuizFeedback.text = $"Responda a Questão {i + 1} antes de finalizar a avaliação!";
                    }
                    IndustrialAudioEngine.PlayDispenserVend(false);
                    return;
                }
            }

            int score = 0;
            var wrongNums = new StringBuilder();
            for (int i = 0; i < UcQuizQuestions.Length; i++)
            {
                if (_quizAnswers[i] == UcQuizQuestions[i].CorrectIndex) score++;
                else
                {
                    if (wrongNums.Length > 0) wrongNums.Append(", ");
                    wrongNums.Append($"Q{i + 1}");
                }
            }

            if (score >= 4)
            {
                if (_runner != null && _runner.Session != null)
                {
                    SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeyBriefingSenaiDone, true);
                    SectorEpiCatalog.SetSpecificEpi(_runner.Session, KeySenaiQuizPassed, true);
                    _runner.RecordAuditEvent("AVALIACAO_SENAI_APROVADA",
                        $"Aprendiz aprovado na Avaliação da UC no Tablet SENAI ({score}/5 acertos). Acesso liberado ao Túnel da Recepção SST.");
                }
                RefreshQuizTabLabel();
                IndustrialAudioEngine.PlayChime(true);
                if (_txtQuizFeedback != null)
                {
                    _txtQuizFeedback.color = PraxisUiKit.ColEmerald;
                    _txtQuizFeedback.text = $"APROVADO ({score}/5)! Porta automática do Túnel Coberto para a Recepção SST DESTRAVADA! Pode fechar e seguir para a Eng. Fernanda.";
                }
                if (_player != null)
                    _player.ShowToast($"AVALIAÇÃO SENAI APROVADA ({score}/5)! O Túnel Coberto à esquerda foi LIBERADO — siga para a Recepção SST (Eng. Fernanda)!", 9.0f);
                NpcVoiceSynthesizer.Speak($"Parabéns! Você acertou {score} de 5 questões na avaliação da UC. A porta do túnel para a Recepção de Segurança já está liberada!", false);
            }
            else
            {
                IndustrialAudioEngine.PlayDispenserVend(false);
                if (_txtQuizFeedback != null)
                {
                    _txtQuizFeedback.color = PraxisUiKit.ColRose;
                    _txtQuizFeedback.text = $"Pontuação: {score}/5 (mínimo 4/5). Revise os slides no Telão 4K e corrija: {wrongNums}.";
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

            // Painel ancorado à direita (600×700) deixando o Telão 4K e o Prof. Fabio 100% visíveis à esquerda!
            _root = PraxisUiKit.MakeRoundedPanel("SenaiTraining_Card", cGo.transform, PraxisUiKit.ColBgFloat, useSmallRadius: false, raycast: true);
            PraxisUiKit.SetRect(_root, new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-28f, 0f), new Vector2(600f, 700f));
            PraxisUiKit.AddBorderOutline(_root.transform, new Color(0.14f, 0.78f, 0.90f, 0.75f));

            // Cabeçalho
            var hdr = PraxisUiKit.MakeRoundedPanel("Hdr", _root.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-20, 62));

            _txtHeaderTitle = PraxisUiKit.MakeText("Title", hdr.transform, "Prof. Fabio · Centro de Treinamento SENAI", 17, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtHeaderTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, 1), new Vector2(14, -8), new Vector2(-220, 24));

            _txtHeaderSub = PraxisUiKit.MakeText("Sub", hdr.transform, "UC Aprimoramento Profissional · 80h", 12, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtHeaderSub.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(14, 8), new Vector2(-220, 18));

            // Equalizador 6 barras
            var eqBox = new GameObject("Eq", typeof(RectTransform));
            eqBox.transform.SetParent(hdr.transform, false);
            PraxisUiKit.SetRect(eqBox, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-172, 0), new Vector2(42, 24));
            for (int i = 0; i < 6; i++)
            {
                var bg = new GameObject($"B{i}", typeof(RectTransform), typeof(Image));
                bg.transform.SetParent(eqBox.transform, false);
                var img = bg.GetComponent<Image>();
                img.color = PraxisUiKit.ColTextMuted;
                img.raycastTarget = false;
                var rt = bg.GetComponent<RectTransform>();
                rt.anchorMin = new Vector2(0, 0.5f); rt.anchorMax = new Vector2(0, 0.5f); rt.pivot = new Vector2(0, 0.5f);
                rt.anchoredPosition = new Vector2(i * 7f, 0f);
                rt.sizeDelta = new Vector2(4f, 6f);
                _eqBars[i] = rt;
                _eqImgs[i] = img;
            }

            var bVoice = PraxisUiKit.MakeButton("BtnVoice", hdr.transform, "Voz ON", PraxisUiKit.ColCard, Color.white, 12, () =>
            {
                NpcVoiceSynthesizer.ToggleVoice();
                UpdateVoiceBtn();
            });
            PraxisUiKit.SetRect(bVoice, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-56, 0), new Vector2(68, 30));
            _txtVoiceBtn = bVoice.GetComponentInChildren<Text>();

            var bClose = PraxisUiKit.MakeButton("BtnClose", hdr.transform, "X", new Color(0.55f, 0.14f, 0.20f, 1f), Color.white, 14, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-12, 0), new Vector2(34, 30));

            // 3 Abas: AULA (TELÃO 4K) | AVALIAÇÃO (5 QUESTÕES) | PERGUNTAR
            var bTabL = PraxisUiKit.MakeButton("TabLesson", _root.transform, "1. AULA (TELÃO 4K)", new Color(0.08f, 0.44f, 0.64f, 1f), Color.white, 12, () => SwitchTab(0));
            PraxisUiKit.SetRect(bTabL, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(12, -82), new Vector2(180, 34));
            _tabLessonBg = bTabL.GetComponent<Image>();

            var bTabQ = PraxisUiKit.MakeButton("TabQuiz", _root.transform, "AVALIAÇÃO [BLOQUEADA]", new Color(0.20f, 0.22f, 0.28f, 0.85f), Color.white, 12, () => SwitchTab(1));
            PraxisUiKit.SetRect(bTabQ, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -82), new Vector2(204, 34));
            _tabQuizBg = bTabQ.GetComponent<Image>();
            _txtTabQuiz = bTabQ.GetComponentInChildren<Text>();

            var bTabA = PraxisUiKit.MakeButton("TabAsk", _root.transform, "3. PERGUNTAR", PraxisUiKit.ColCardAlt, Color.white, 12, () => SwitchTab(2));
            PraxisUiKit.SetRect(bTabA, new Vector2(1, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-12, -82), new Vector2(180, 34));
            _tabAskBg = bTabA.GetComponent<Image>();

            // === PAINEL 1: AULA GUIADA ===
            _panelLesson = new GameObject("PanelLesson", typeof(RectTransform));
            _panelLesson.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(_panelLesson, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(-24, -132));

            _txtSlideTag = PraxisUiKit.MakeText("SlideTag", _panelLesson.transform, "", 12, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtSlideTag.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(0, 20));

            _txtSlideTitle = PraxisUiKit.MakeText("SlideTitle", _panelLesson.transform, "", 18, FontStyle.Bold, Color.white, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtSlideTitle.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(0, 44));

            var bodyBox = PraxisUiKit.MakeRoundedPanel("BulletsBox", _panelLesson.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(bodyBox, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -72), new Vector2(0, 300));
            PraxisUiKit.AddBorderOutline(bodyBox.transform, PraxisUiKit.ColBorder);
            _txtSlideBullets = PraxisUiKit.MakeText("Bullets", bodyBox.transform, "", 13, FontStyle.Normal, PraxisUiKit.ColTextMain, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtSlideBullets.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-22, -18));

            var speechBox = PraxisUiKit.MakeRoundedPanel("SpeechBox", _panelLesson.transform, new Color(0.06f, 0.16f, 0.26f, 0.96f), useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(speechBox, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 58), new Vector2(0, 122));
            PraxisUiKit.AddBorderOutline(speechBox.transform, new Color(0.14f, 0.78f, 0.90f, 0.45f));
            var spLbl = PraxisUiKit.MakeText("SpLbl", speechBox.transform, "FALA DO PROF. FABIO:", 11, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(spLbl.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -6), new Vector2(-20, 16));
            _txtSpeechQuote = PraxisUiKit.MakeText("SpTxt", speechBox.transform, "", 13, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtSpeechQuote.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(-20, -24));

            var bPrev = PraxisUiKit.MakeButton("BtnPrev", _panelLesson.transform, "◀ Anterior", PraxisUiKit.ColCardAlt, Color.white, 14, () =>
            {
                IndustrialAudioEngine.PlayUiClick();
                ShowSlide(_slideIndex - 1, true);
            });
            PraxisUiKit.SetRect(bPrev, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 4), new Vector2(124, 42));

            var bReplay = PraxisUiKit.MakeButton("BtnReplay", _panelLesson.transform, "Ouvir", new Color(0.12f, 0.36f, 0.54f, 1f), Color.white, 14, () =>
            {
                var uc = UcCurriculumCatalog.GetActive();
                if (uc != null && uc.Slides != null && _slideIndex < uc.Slides.Length)
                    NpcVoiceSynthesizer.Speak(uc.Slides[_slideIndex].TeacherSpeech, preferFemale: false);
            });
            PraxisUiKit.SetRect(bReplay, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(132, 4), new Vector2(78, 42));

            _txtSlideCounter = PraxisUiKit.MakeText("Counter", _panelLesson.transform, "Slide 1/5", 13, FontStyle.Bold, PraxisUiKit.ColTextMuted, TextAnchor.MiddleCenter);
            PraxisUiKit.SetRect(_txtSlideCounter.gameObject, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(10, 12), new Vector2(110, 26));

            var bNext = PraxisUiKit.MakeButton("BtnNext", _panelLesson.transform, "Próximo Slide ▶", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 13, OnNextOrFinishClicked);
            PraxisUiKit.SetRect(bNext, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(204, 42));
            _txtNextBtn = bNext.GetComponentInChildren<Text>();

            // === PAINEL 2: AVALIAÇÃO MÚLTIPLA ESCOLHA (5 QUESTÕES NO TABLET) ===
            _panelQuiz = new GameObject("PanelQuiz", typeof(RectTransform));
            _panelQuiz.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(_panelQuiz, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(-24, -132));

            _txtQuizStatus = PraxisUiKit.MakeText("QuizStatus", _panelQuiz.transform, "", 12, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtQuizStatus.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -2), new Vector2(0, 22));

            var qBox = PraxisUiKit.MakeRoundedPanel("QBox", _panelQuiz.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(qBox, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -28), new Vector2(0, 74));
            _txtQuizQuestion = PraxisUiKit.MakeText("QText", qBox.transform, "", 15, FontStyle.Bold, Color.white, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtQuizQuestion.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -12));

            for (int i = 0; i < 4; i++)
            {
                int idx = i;
                var opt = PraxisUiKit.MakeRoundedPanel($"Opt_{i}", _panelQuiz.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: true);
                PraxisUiKit.SetRect(opt, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -112 - i * 76), new Vector2(0, 68));
                PraxisUiKit.AddBorderOutline(opt.transform, PraxisUiKit.ColBorder);
                var btn = opt.AddComponent<Button>();
                btn.onClick.AddListener(() => SelectQuizOption(idx));
                var txt = PraxisUiKit.MakeText("Txt", opt.transform, "", 14, FontStyle.Normal, Color.white, TextAnchor.MiddleLeft);
                PraxisUiKit.SetRect(txt.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -10));
                _quizOptBtns[i] = btn;
                _quizOptImgs[i] = opt.GetComponent<Image>();
                _quizOptTxts[i] = txt;
            }

            _txtQuizFeedback = PraxisUiKit.MakeText("QuizFeedback", _panelQuiz.transform, "", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtQuizFeedback.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0.5f, 0), new Vector2(0, 56), new Vector2(0, 52));

            var bQPrev = PraxisUiKit.MakeButton("BtnQPrev", _panelQuiz.transform, "◀ Questão Ant.", PraxisUiKit.ColCardAlt, Color.white, 14, () =>
            {
                if (_quizIndex > 0) { _quizIndex--; IndustrialAudioEngine.PlayUiClick(); RenderQuizQuestion(); }
            });
            PraxisUiKit.SetRect(bQPrev, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 4), new Vector2(165, 42));

            var bQNext = PraxisUiKit.MakeButton("BtnQNext", _panelQuiz.transform, "Próxima ▶", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 14, OnQuizNextOrSubmit);
            PraxisUiKit.SetRect(bQNext, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(224, 42));
            _txtQuizNextBtn = bQNext.GetComponentInChildren<Text>();

            _panelQuiz.SetActive(false);

            // === PAINEL 3: PERGUNTAR AO PROF. FABIO ===
            _panelAsk = new GameObject("PanelAsk", typeof(RectTransform));
            _panelAsk.transform.SetParent(_root.transform, false);
            PraxisUiKit.SetRect(_panelAsk, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -60), new Vector2(-24, -132));

            var askInfo = PraxisUiKit.MakeText("AskInfo", _panelAsk.transform,
                "Tire dúvidas sobre a UC Aprimoramento Profissional, capacidades, conhecimentos, NRs ou encontros:",
                13, FontStyle.Bold, PraxisUiKit.ColCyan, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(askInfo.gameObject, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -4), new Vector2(0, 38));

            var replyBox = PraxisUiKit.MakeRoundedPanel("ReplyBox", _panelAsk.transform, PraxisUiKit.ColCard, useSmallRadius: true, raycast: false);
            PraxisUiKit.SetRect(replyBox, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, 8), new Vector2(0, -108));
            PraxisUiKit.AddBorderOutline(replyBox.transform, PraxisUiKit.ColBorder);
            _txtAskReply = PraxisUiKit.MakeText("AskReply", replyBox.transform, "", 15, FontStyle.Normal, Color.white, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtAskReply.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(-24, -22));

            _inpQuestion = PraxisUiKit.MakeInputField("InpProfFabio", _panelAsk.transform, "Digite sua pergunta ao Prof. Fabio e aperte Enter...", "", 14);
            PraxisUiKit.SetRect(_inpQuestion.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 4), new Vector2(-112, 42));

            var bSendGo = PraxisUiKit.MakeButton("BtnSendProf", _panelAsk.transform, "Enviar", PraxisUiKit.ColEmerald, new Color(0.02f, 0.14f, 0.08f), 14, SendQuestionToProfFabio);
            PraxisUiKit.SetRect(bSendGo, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(0, 4), new Vector2(102, 42));
            _btnSend = bSendGo.GetComponent<Button>();
            _txtSendBtn = bSendGo.GetComponentInChildren<Text>();

            _panelAsk.SetActive(false);
        }
    }
}
