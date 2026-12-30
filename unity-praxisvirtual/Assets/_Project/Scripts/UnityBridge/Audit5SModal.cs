using System;
using System.Collections.Generic;
using System.Linq;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Card interativo de Vistoria / Auditoria 5S (Encontro 02 · B1_5S — Fábrica Modelo 5S):
    /// - Abre ao pressionar [E] em qualquer um dos 8 pontos de auditoria no Galpão 1 e Galpão 2
    /// - Mostra o que está sendo vistoriado no ambiente 3D real à frente do avatar
    /// - Exige 2 decisões técnicas do aprendiz (Senso 5S predominante + Ação Prática de Auditor)
    /// - Dá feedback socrático imediato em caso de erro, registra evidência no .simlab v3 ao acertar
    ///   e conecta diretamente com o Relatório Fotográfico T02 no PRAXIS ERP!
    /// </summary>
    public sealed class Audit5SModal : MonoBehaviour
    {
        public static Audit5SModal Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._activeTarget != null;

        private sealed class AuditPointSpec
        {
            public string ItemId;
            public string CodeBadge;
            public string Title;
            public string SectorLocation;
            public string Observe3D;
            public string QuestionSenso;
            public string[] SensoOptions;
            public int CorrectSensoIdx;
            public string SensoHint;
            public string QuestionAction;
            public string[] ActionOptions;
            public int CorrectActionIdx;
            public string ActionHint;
            public string ErpT02Bridge;
        }

        private static readonly Dictionary<string, AuditPointSpec> Specs = new Dictionary<string, AuditPointSpec>(StringComparer.OrdinalIgnoreCase)
        {
            ["Obs_Hidrante_01"] = new AuditPointSpec
            {
                ItemId = "Obs_Hidrante_01",
                CodeBadge = "PONTO 01 · 5S + NR-23",
                Title = "Hidrante, Extintores & Rota de Fuga Desobstruídos",
                SectorLocation = "Corredor Norte · Rota de Segurança (Galpão 1)",
                Observe3D = "Observe à sua frente: 2 extintores com manômetro visível, caixa de hidrante com mangueira enrolada, quadros vermelhos no piso 100% livres, placas NR-23/NR-26 e corredor verde desobstruído até a Porta Corta-Fogo.",
                QuestionSenso = "1. Qual Senso do 5S garante que o hidrante e os extintores tenham lugar fixo, demarcado e livre para acesso imediato?",
                SensoOptions = new[]
                {
                    "Seiton (Organização — lugar definido e acesso imediato)",
                    "Seiso (Limpeza — apenas varrer o corredor)",
                    "Seiri (Utilização — descartar extintores reserva)"
                },
                CorrectSensoIdx = 0,
                SensoHint = "Dica: demarcação no piso (quadro vermelho NR-23), sinalização e acesso livre em segundos são marca registrada de Seiton (Organização).",
                QuestionAction = "2. Decisão de Auditor: um colega encosta um palete vazio a 30 cm do hidrante 'só por 5 minutos'. O que você exige?",
                ActionOptions = new[]
                {
                    "Liberar, desde que o palete esteja vazio e leve",
                    "Remover imediatamente — área vermelha NR-23 e rota de fuga nunca podem ser obstruídas",
                    "Deixar ali até o fim do turno e anotar no próximo DDS"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica NR-23: em princípio de incêndio, 10 segundos de bloqueio podem custar vidas. A área demarcada em vermelho deve ficar 100% livre em tempo integral.",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): na Oficina SENAI real, verifique se há caixas, carrinhos ou bancos invadindo a faixa vermelha de extintores ou a rota até a saída de emergência."
            },
            ["Obs_CaixaCorredor_01"] = new AuditPointSpec
            {
                ItemId = "Obs_CaixaCorredor_01",
                CodeBadge = "PONTO 02 · 5S + NR-11/NR-26",
                Title = "Faixa Exclusiva AGV & Corredor de Pedestres Limpo",
                SectorLocation = "Corredor Principal Norte (entre SENAI, Qualidade e Linhas)",
                Observe3D = "Observe no piso à sua frente: separação clara entre a Faixa Verde exclusiva de pedestres, a Pista Ciano dedicada ao AGV Milk-Run e o guarda-corpo amarelo protegendo o cruzamento.",
                QuestionSenso = "1. Separar fisicamente por cores e faixas o fluxo de pedestres do fluxo de AGVs/empilhadeiras aplica qual Senso principal?",
                SensoOptions = new[]
                {
                    "Seiso (Limpeza — lavar a tinta do piso)",
                    "Seiton (Organização — fluxos demarcados sem cruzamento perigoso)",
                    "Seiri (Utilização — reduzir o número de operadores)"
                },
                CorrectSensoIdx = 1,
                SensoHint = "Dica: ordenar fluxos físicos com endereçamento visual (verde = pedestre, ciano = AGV, amarelo = atenção) é Seiton combinado com Gestão Visual NR-26.",
                QuestionAction = "2. Decisão de Auditor: durante a entrega de material, caixas KLT são deixadas na faixa verde de pedestres. Qual o risco direto?",
                ActionOptions = new[]
                {
                    "Nenhum, basta o pedestre desviar entrando na pista do AGV",
                    "Obriga o pedestre a invadir a pista do AGV/empilhadeira, criando risco grave de atropelamento",
                    "Apenas estético, não afeta segurança nem logística"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica SST: corredor de pedestre obstruído empurra pessoas para a faixa de veículos industriais (NR-11). Sempre remova qualquer volume da passagem.",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): fotografe os corredores da Oficina SENAI — as faixas de circulação estão nítidas, contínuas e 100% livres de mochilas, cabos ou caixas?"
            },
            ["Obs_OleoPiso_01"] = new AuditPointSpec
            {
                ItemId = "Obs_OleoPiso_01",
                CodeBadge = "PONTO 03 · 5S SEISO",
                Title = "Estação de Limpeza 5S & Piso Sem Vazamentos",
                SectorLocation = "Corredor Norte · Lateral da Rota de Emergência (Galpão 1)",
                Observe3D = "Observe à sua frente: Estação de Limpeza 5S fixa na parede com vassoura, rodo industrial e balde cônico identificados, lixeiras seletivas ao lado e piso epóxi 100% seco, sem manchas de óleo.",
                QuestionSenso = "1. Manter o piso seco, inspecionar vazamentos na origem e disponibilizar a Estação de Limpeza no ponto de uso representa qual Senso?",
                SensoOptions = new[]
                {
                    "Seiso (Limpeza — limpar como forma de inspecionar e evitar vazamentos)",
                    "Seiton (Organização — apenas guardar o balde no almoxarifado)",
                    "Shitsuke (Disciplina — apenas cobrar advertência)"
                },
                CorrectSensoIdx = 0,
                SensoHint = "Dica 5S: no Seiso (Limpeza), 'limpar é inspecionar' — piso limpo revela imediatamente qualquer gota de óleo antes que cause queda ou quebra de máquina.",
                QuestionAction = "2. Decisão de Auditor: você identifica um pequeno vazamento de óleo hidráulico no piso próximo à manutenção. Qual a postura padrão 5S?",
                ActionOptions = new[]
                {
                    "Apenas passar um pano e seguir em frente sem avisar ninguém",
                    "Isolar/conter com kit de contenção, limpar o piso e abrir OS no PCM para eliminar a causa raiz do vazamento",
                    "Esperar a equipe da limpeza do turno da noite resolver"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica: só enxugar o óleo não resolve! No 5S industrial, além de conter o risco de escorregamento na hora, é obrigatório atacar a fonte do vazamento.",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): na Oficina SENAI, observe bancadas, máquinas e piso — há cavaco acumulado, óleo sem contenção ou utensílios de limpeza sem local fixo?"
            },
            ["Obs_DescarteIrregular_01"] = new AuditPointSpec
            {
                ItemId = "Obs_DescarteIrregular_01",
                CodeBadge = "PONTO 04 · 5S SEIRI + CONAMA 275",
                Title = "Central Ambiental de Coleta Seletiva (CONAMA 275 / NR-25)",
                SectorLocation = "Galpão 2 · Ecoponto Ambiental (Corredor Sul)",
                Observe3D = "Observe à sua frente: 5 coletores industriais padronizados pela Resolução CONAMA 275 (Azul Papel, Vermelho Plástico, Amarelo Metal, Verde Vidro e Laranja Perigosos/Contaminados) + Chuveiro/Lava-Olhos NR-26 ao lado.",
                QuestionSenso = "1. Separar o que é útil do que deve ser descartado corretamente, eliminando sucatas e acúmulos do chão de fábrica, começa por qual Senso?",
                SensoOptions = new[]
                {
                    "Seiri (Utilização / Senso de Descarte consciente)",
                    "Seiketsu (Padronização apenas de documentos)",
                    "Seiso (Limpeza apenas do piso)"
                },
                CorrectSensoIdx = 0,
                SensoHint = "Dica: Seiri (Utilização) separa o necessário do desnecessário — e na indústria moderna, o descarte exige destinação ambiental correta (CONAMA 275 / NR-25).",
                QuestionAction = "2. Decisão de Auditor: onde descartar uma estopa ou luva suja de óleo lubrificante ou solvente?",
                ActionOptions = new[]
                {
                    "No coletor Vermelho (Plástico) ou Azul (Papel)",
                    "No coletor Laranja (Resíduo Perigoso / Classe I contaminado) usando EPI adequado",
                    "Em qualquer coletor comum, pois a quantidade é pequena"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica CONAMA 275 / NBR 10004: qualquer material contaminado com óleo ou solvente vira resíduo perigoso Classe I (Laranja) e jamais pode contaminar recicláveis!",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): confira as lixeiras da Oficina SENAI — existem coletores identificados por cor CONAMA e os alunos estão descartando sem misturar resíduos?"
            },
            ["Obs_CarrinhoTravado_01"] = new AuditPointSpec
            {
                ItemId = "Obs_CarrinhoTravado_01",
                CodeBadge = "PONTO 05 · 5S SEITON + LEAN",
                Title = "Supermercado Kanban & Corredor de Abastecimento Milk-Run",
                SectorLocation = "Galpão 1 · Fase 2 (Linha B · Flow-Rack Kanban PV-400)",
                Observe3D = "Observe à sua frente: estante Flow-Rack inclinada com caixas KLT em fila FIFO, faixas visuais verde/amarela de ponto de pedido Kanban e pista limpa de abastecimento sem carrinhos bloqueando a passagem.",
                QuestionSenso = "1. Ter caixas KLT padronizadas no ponto de uso com endereço fixo (SAE 1020, M6×20, Anel NBR, Conector 24V) e limite visual de estoque fortalece qual Senso?",
                SensoOptions = new[]
                {
                    "Seiton (Organização orientada a fluxo — quem olha sabe o que falta em 3 segundos)",
                    "Seiso (Limpeza pesada com lavadora)",
                    "Apenas controle financeiro do escritório"
                },
                CorrectSensoIdx = 0,
                SensoHint = "Dica Lean + 5S: o Supermercado Kanban é a forma mais avançada de Seiton (Organização) + Gestão Visual: estoque máximo/mínimo visível sem precisar contar peça por peça.",
                QuestionAction = "2. Decisão de Auditor: uma caixa KLT vazia foi devolvida na pista errada e um carrinho ficou atravessado na pista Milk-Run. Qual o impacto?",
                ActionOptions = new[]
                {
                    "Nenhum, o operador busca no almoxarifado quando acabar",
                    "Quebra o FIFO, gera risco de erro de montagem (peça errada) e trava o abastecimento da Linha B",
                    "Aumenta a velocidade da linha porque sobra espaço"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica: no fluxo puxado, misturar endereços Kanban causa erro de qualidade e parada por falta de material. Cada pista tem item único e faixa livre para o Milk-Run.",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): na Oficina SENAI, observe onde ficam insumos, parafusos e peças de aula — há identificação visual de local e quantidade ou tudo fica misturado?"
            },
            ["Obs_FerramentaSolta_01"] = new AuditPointSpec
            {
                ItemId = "Obs_FerramentaSolta_01",
                CodeBadge = "PONTO 06 · 5S SEITON (FERRAMENTAS)",
                Title = "Quadro Sombra de Ferramentas & Bancada Mecânica",
                SectorLocation = "Manutenção Mecânica (Térreo Oeste sob o Mezanino)",
                Observe3D = "Observe na parede à frente da bancada pesada: o Quadro Sombra 5S com silhueta escura desenhada atrás de cada chave, alicate, martelo e chave de fenda — além de morsa, furadeira e prensa com área limpa.",
                QuestionSenso = "1. Para que serve o desenho da silhueta ('sombra') atrás de cada ferramenta pendurada no painel?",
                SensoOptions = new[]
                {
                    "Apenas para decorar a parede da oficina",
                    "Seiton + Gestão Visual: revelar instantaneamente qual ferramenta está faltando e o local exato de devolução",
                    "Seiri: impedir o técnico de retirar ferramentas durante o turno"
                },
                CorrectSensoIdx = 1,
                SensoHint = "Dica 5S: o Quadro Sombra (Shadow Board) elimina o tempo perdido procurando chaves e mostra em 1 segundo se alguma ferramenta ficou esquecida dentro de uma máquina!",
                QuestionAction = "2. Decisão de Auditor: ao encerrar a manutenção preventiva, uma silhueta vazia continua visível no Quadro Sombra. O que fazer antes de religar a máquina?",
                ActionOptions = new[]
                {
                    "Religar a máquina normalmente e procurar a chave amanhã",
                    "Rastrear e recuperar a ferramenta faltante imediatamente (risco de ficar dentro do equipamento e causar acidente/quebra)",
                    "Comprar uma chave nova sem investigar onde a outra ficou"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica Manutenção & Segurança: ferramenta esquecida em engrenagem ou prensa causa quebra catastrófica e projéteis. Conferir o Quadro Sombra faz parte do fechamento seguro!",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): fotografe os painéis ou gavetas de ferramentas da Oficina SENAI — existem silhuetas/berços de espuma ou ferramentas ficam soltas e misturadas?"
            },
            ["Obs_FioExposto_01"] = new AuditPointSpec
            {
                ItemId = "Obs_FioExposto_01",
                CodeBadge = "PONTO 07 · 5S SEIKETSU + NR-10",
                Title = "Eletrocalhas Aéreas & Cabos Protegidos (NR-10)",
                SectorLocation = "Manutenção Elétrica & Eletrônica (Térreo Oeste sob o Mezanino)",
                Observe3D = "Olhe acima do Painel CLP e ao longo da parede Oeste à sua frente: Eletrocalha aérea metálica galvanizada com cabos separados por cor (380V, neutro, terra e dados 24V), descida em eletroduto rígido e identificação NR-10.",
                QuestionSenso = "1. Padronizar rotas elevadas de cabos, cores técnicas (NR-10 / NBR 5410) e proteção mecânica para que o padrão seguro se mantenha sempre igual representa qual Senso?",
                SensoOptions = new[]
                {
                    "Seiketsu (Padronização & Saúde/Segurança — manter regras visuais e seguras permanentes)",
                    "Seiri (Descarte — cortar cabos extras sem esquema elétrico)",
                    "Seiso (Limpeza — apenas espanar o painel)"
                },
                CorrectSensoIdx = 0,
                SensoHint = "Dica 5S: Seiketsu (Padronização) transforma boas práticas de organização, limpeza e segurança (como eletrocalhas e códigos de cor NR-10) em padrão técnico replicável.",
                QuestionAction = "2. Decisão de Auditor: você vê uma extensão elétrica solta atravessando o piso úmido da oficina elétrica como 'quebra-galho'. Qual a conduta correta?",
                ActionOptions = new[]
                {
                    "Passar fita crepe por cima do fio e manter funcionando",
                    "Interditar a gambiarra, desenergizar com segurança e direcionar a alimentação por eletrocalha/eletroduto protegido conforme NR-10",
                    "Apenas avisar os colegas para pularem por cima do fio"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica NR-10: cabo solto no piso sofre esmagamento por carrinhos, gera risco de choque elétrico e tropeço. Toda instalação industrial precisa de proteção mecânica e padrão visual.",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): na Oficina SENAI, inspecione tomadas, extensões e cabeamento de bancadas — há fios expostos no chão ou tudo corre em canaletas/eletrocalhas?"
            },
            ["Obs_QuadroGestao_01"] = new AuditPointSpec
            {
                ItemId = "Obs_QuadroGestao_01",
                CodeBadge = "PONTO 08 · 5S SHITSUKE",
                Title = "Lounge DDS, Quadro Kaizen & Gestão à Vista Atualizada",
                SectorLocation = "Sala DDS & Kaizen (Faixa Sul do Galpão 1)",
                Observe3D = "Observe ao seu redor dentro da Sala DDS: Quadro Kaizen com cartões por status, Smart TV Gestão à Vista (OEE, Pareto e 142 dias sem acidentes), Quadro DDS, Caixa de Ideias e bancos organizados.",
                QuestionSenso = "1. Realizar o DDS todo início de turno, atualizar o Quadro Kaizen diariamente e cumprir os padrões sem depender de fiscalização caracteriza qual Senso?",
                SensoOptions = new[]
                {
                    "Seiri (Utilização — descartar post-its antigos)",
                    "Shitsuke (Autodisciplina — transformar o 5S e o Kaizen em hábito diário da equipe)",
                    "Seiso (Limpeza — limpar a tela da Smart TV)"
                },
                CorrectSensoIdx = 1,
                SensoHint = "Dica 5S: Shitsuke (Disciplina / Autodisciplina) é o 5º Senso — é o que impede os 4 primeiros sensos de voltarem à bagunça depois de uma semana!",
                QuestionAction = "2. Decisão de Auditor: o Quadro Gestão à Vista está bonito na parede, mas os dados de OEE e ações Kaizen estão parados há 15 dias sem atualização. O que isso indica?",
                ActionOptions = new[]
                {
                    "Que a fábrica não teve nenhum problema em 15 dias",
                    "Falha de Shitsuke (Disciplina): gestão visual desatualizada perde credibilidade e deixa de orientar o turno",
                    "Nada relevante, o importante é o quadro estar limpo"
                },
                CorrectActionIdx = 1,
                ActionHint = "Dica Gestão à Vista: quadro desatualizado vira 'papel de parede'! Shitsuke exige rotina viva de DDS, atualização diária e acompanhamento das ações Kaizen.",
                ErpT02Bridge = "Ponte PRAXIS ERP (T02): na Oficina SENAI, existe rotina de fechamento de turno (5 min finais para guardar ferramentas e limpar bancadas) ou depende de cobrança do docente?"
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
        private Text _txtObserve;
        private Text _txtQ1;
        private Text _txtQ2;
        private Text _txtFeedback;
        private Image _imgFeedbackBg;
        private GameObject _feedbackBox;
        private Text _txtConfirmBtn;
        private Button _btnConfirm;
        private Text _txtExpandBtn;
        private Image _imgSpeakBtn;
        private Text _txtSpeakBtn;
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
        private AuditPointSpec _currentSpec;
        private int _selSenso = -1;
        private int _selAction = -1;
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
            NpcVoiceSynthesizer.StopSpeaking();
            if (Instance == this) Instance = null;
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_Audit5S_Canvas");
            cGo.transform.SetParent(transform, false);
            _canvas = cGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.pixelPerfect = true;
            _canvas.sortingOrder = 78;
            _canvasRt = cGo.GetComponent<RectTransform>();

            var scaler = cGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            cGo.AddComponent<GraphicRaycaster>();

            // Véu leve translúcido (mantém a cena 3D visível atrás para o aluno conferir o ambiente!)
            _veilRoot = new GameObject("Audit5S_Veil", typeof(RectTransform), typeof(Image));
            _veilRoot.transform.SetParent(cGo.transform, false);
            PraxisUiKit.StretchFull(_veilRoot);
            _veilRoot.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.42f);

            // Card amplo, nítido, responsivo e arrastável
            _cardRoot = PraxisUiKit.MakeRoundedPanel("Audit5S_Card", _veilRoot.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            _cardRt = _cardRoot.GetComponent<RectTransform>();
            PraxisUiKit.SetRect(_cardRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 720f));
            PraxisUiKit.AddBorderOutline(_cardRoot.transform, new Color(0.145f, 0.835f, 0.945f, 0.78f));

            // Cabeçalho arrastável
            var hdr = PraxisUiKit.MakeRoundedPanel("Header", _cardRoot.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-20, 74));
            _dragger = DraggableUiPanel.Attach(hdr, _cardRt);

            _txtBadge = PraxisUiKit.MakeText("Badge", hdr.transform, "PONTO 01 · 5S + NR-23", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtBadge.gameObject, new Vector2(0, 1), new Vector2(0.6f, 1), new Vector2(0, 1), new Vector2(16, -8), new Vector2(0, 20));

            _txtCounter = PraxisUiKit.MakeText("Counter", hdr.transform, "AUDITORIA: 0/8 CONCLUÍDOS", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.UpperRight);
            PraxisUiKit.SetRect(_txtCounter.gameObject, new Vector2(0.42f, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-232, -8), new Vector2(0, 20));

            _txtTitle = PraxisUiKit.MakeText("Title", hdr.transform, "Título do Ponto 5S", 20, FontStyle.Bold, PraxisUiKit.ColTextMain, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtTitle.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 22), new Vector2(-244, 28));

            _txtSector = PraxisUiKit.MakeText("Sector", hdr.transform, "Setor da Fábrica | Arraste o cabeçalho para mover", 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtSector.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 4), new Vector2(-244, 18));

            var bSpeak = PraxisUiKit.MakeButton("BtnSpeak5S", hdr.transform, "Ouvir", new Color(0.08f, 0.44f, 0.76f, 1f), Color.white, 13, ToggleSpeakAudit);
            PraxisUiKit.SetRect(bSpeak, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-132, 0), new Vector2(88, 34));
            _imgSpeakBtn = bSpeak.GetComponent<Image>();
            _txtSpeakBtn = bSpeak.GetComponentInChildren<Text>();

            var bExpand = PraxisUiKit.MakeButton("BtnExpand", hdr.transform, "Ampliar", new Color(0.11f, 0.28f, 0.44f, 1f), Color.white, 13, ToggleExpand);
            PraxisUiKit.SetRect(bExpand, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(74, 34));
            _txtExpandBtn = bExpand.GetComponentInChildren<Text>();

            var bClose = PraxisUiKit.MakeButton("BtnClose", hdr.transform, "X", new Color(0.36f, 0.14f, 0.18f, 1f), Color.white, 15, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(34, 34));

            // Área com Scroll suave (garante leitura perfeita em qualquer resolução desktop/celular!)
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

            var csf = content.GetComponent<ContentSizeFitter>();
            csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            _scrollRect = bodyPanel.AddComponent<ScrollRect>();
            _scrollRect.viewport = vp.GetComponent<RectTransform>();
            _scrollRect.content = crt;
            _scrollRect.horizontal = false;
            _scrollRect.vertical = true;
            _scrollRect.movementType = ScrollRect.MovementType.Clamped;
            _scrollRect.scrollSensitivity = 26f;

            // Box 1: O que observar no 3D à sua frente
            var obsBox = MakeContentCard(content.transform, "ObsBox", new Color(0.07f, 0.17f, 0.27f, 0.96f), 10);
            MakeLayoutLabel(obsBox.transform, "ObsLbl", "O QUE OBSERVAR À SUA FRENTE NO AMBIENTE 3D:", 13, FontStyle.Bold, PraxisUiKit.ColCyan);
            _txtObserve = MakeLayoutLabel(obsBox.transform, "ObsBody", "", 16, FontStyle.Normal, PraxisUiKit.ColTextMain);
            _txtObserve.lineSpacing = 1.28f;

            // Box 2: Escolha 1 — Senso 5S predominante
            var q1Box = MakeContentCard(content.transform, "Q1Box", PraxisUiKit.ColCard, 8);
            _txtQ1 = MakeLayoutLabel(q1Box.transform, "Q1Title", "1. Qual Senso do 5S predomina aqui?", 16, FontStyle.Bold, PraxisUiKit.ColTextMain);
            _txtQ1.lineSpacing = 1.22f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                MakeOptionButton(q1Box.transform, $"Q1Opt_{i}", () => SelectSenso(idx), out _q1Btns[i], out _q1Imgs[i], out _q1Txts[i]);
            }

            // Box 3: Escolha 2 — Decisão Prática de Auditor
            var q2Box = MakeContentCard(content.transform, "Q2Box", PraxisUiKit.ColCard, 8);
            _txtQ2 = MakeLayoutLabel(q2Box.transform, "Q2Title", "2. Decisão de Auditor:", 16, FontStyle.Bold, PraxisUiKit.ColTextMain);
            _txtQ2.lineSpacing = 1.22f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                MakeOptionButton(q2Box.transform, $"Q2Opt_{i}", () => SelectAction(idx), out _q2Btns[i], out _q2Imgs[i], out _q2Txts[i]);
            }

            // Box 4: Feedback socrático / Sucesso + Ponte T02
            _feedbackBox = MakeContentCard(content.transform, "FeedbackBox", new Color(0.06f, 0.25f, 0.18f, 0.96f), 10);
            _imgFeedbackBg = _feedbackBox.GetComponent<Image>();
            _txtFeedback = MakeLayoutLabel(_feedbackBox.transform, "FeedbackTxt", "", 15, FontStyle.Bold, Color.white);
            _txtFeedback.lineSpacing = 1.30f;
            _feedbackBox.SetActive(false);

            // Rodapé com botões de ação
            var btnCancel = PraxisUiKit.MakeButton("BtnCancel", _cardRoot.transform, "Fechar [ESC]", PraxisUiKit.ColCardAlt, PraxisUiKit.ColTextMain, 15, Close);
            PraxisUiKit.SetRect(btnCancel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(150, 46));

            var btnConfirmGo = PraxisUiKit.MakeButton("BtnConfirm", _cardRoot.transform, "Validar Vistoria deste Ponto", PraxisUiKit.ColEmeraldDark, Color.white, 16, ConfirmAudit);
            PraxisUiKit.SetRect(btnConfirmGo, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(360, 46));
            _btnConfirm = btnConfirmGo.GetComponent<Button>();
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
            var le = go.AddComponent<LayoutElement>();
            le.minHeight = 42f;
        }

        public void Open(MvpInteractable target, MvpPlayerController player, SimulationRunner runner)
        {
            if (target == null || runner == null || runner.Session == null) return;
            _activeTarget = target;
            _player = player;
            _runner = runner;
            _openedFrame = Time.frameCount;

            if (!Specs.TryGetValue(target.itemId ?? "", out _currentSpec))
            {
                _currentSpec = new AuditPointSpec
                {
                    ItemId = target.itemId,
                    CodeBadge = "AUDITORIA 5S MODELO",
                    Title = target.displayLabel,
                    SectorLocation = "Planta PRAXIS Industrial",
                    Observe3D = "Observe os padrões visuais de 5S, segurança NR-23/NR-26 e organização do setor à sua frente.",
                    QuestionSenso = "1. Qual Senso do 5S está sendo evidenciado neste ponto?",
                    SensoOptions = new[] { "Seiton (Organização e Gestão Visual)", "Apenas produção rápida", "Improviso temporário" },
                    CorrectSensoIdx = 0,
                    SensoHint = "Dica: observe a padronização visual e o local definido de cada item.",
                    QuestionAction = "2. Decisão de Auditor: como registrar esta evidência no PRAXIS ERP (T02)?",
                    ActionOptions = new[] { "Ignorar por estar organizado", "Comparar este padrão modelo com a realidade da Oficina SENAI e propor melhoria", "Apenas copiar o texto" },
                    CorrectActionIdx = 1,
                    ActionHint = "Dica: o objetivo do Encontro 02 é usar a fábrica modelo como referência para auditar a Oficina SENAI real.",
                    ErpT02Bridge = "Ponte PRAXIS ERP (T02): registre suas fotos comparativas da Oficina SENAI no Relatório Fotográfico."
                };
            }

            var s = runner.Session;
            _alreadyDone = s.obstaculosInspecionados.TryGetValue(target.itemId, out bool done) && done;
            _selSenso = _alreadyDone ? _currentSpec.CorrectSensoIdx : -1;
            _selAction = _alreadyDone ? _currentSpec.CorrectActionIdx : -1;

            if (_dragger != null) _dragger.ResetDragFlag();
            RefreshUiContent();

            if (_veilRoot != null) _veilRoot.SetActive(true);
            ApplyResponsiveSize();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
            IndustrialAudioEngine.PlayUiClick();
            SpeakCurrentAudit();
        }

        public void Close()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            _activeTarget = null;
            _currentSpec = null;
            if (_veilRoot != null) _veilRoot.SetActive(false);
            RefreshSpeakVisual();
        }

        private void ToggleSpeakAudit()
        {
            IndustrialAudioEngine.PlayUiClick();
            if (NpcVoiceSynthesizer.IsSpeaking)
            {
                NpcVoiceSynthesizer.StopSpeaking();
                RefreshSpeakVisual();
                return;
            }
            SpeakCurrentAudit();
        }

        private void SpeakCurrentAudit()
        {
            if (_currentSpec == null) return;
            NpcVoiceSynthesizer.Speak($"{_currentSpec.Title}. {_currentSpec.Observe3D}", true);
            RefreshSpeakVisual();
        }

        private void RefreshSpeakVisual()
        {
            bool sp = NpcVoiceSynthesizer.IsSpeaking;
            if (_imgSpeakBtn != null) _imgSpeakBtn.color = sp ? new Color(0.74f, 0.18f, 0.18f, 1f) : new Color(0.08f, 0.44f, 0.76f, 1f);
            if (_txtSpeakBtn != null) _txtSpeakBtn.text = sp ? "Parar" : "Ouvir";
        }

        private void Update()
        {
            if (_activeTarget == null) return;
            RefreshSpeakVisual();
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

        private void SelectSenso(int idx)
        {
            if (_alreadyDone) return;
            _selSenso = idx;
            IndustrialAudioEngine.PlayUiClick();
            RefreshOptionColors();
        }

        private void SelectAction(int idx)
        {
            if (_alreadyDone) return;
            _selAction = idx;
            IndustrialAudioEngine.PlayUiClick();
            RefreshOptionColors();
        }

        private void RefreshUiContent()
        {
            if (_currentSpec == null || _runner == null || _runner.Session == null) return;
            int totalDone = _runner.Session.obstaculosInspecionados.Values.Count(v => v);

            if (_txtBadge != null)
            {
                _txtBadge.text = _alreadyDone ? $"[CONCLUÍDO] {_currentSpec.CodeBadge}" : _currentSpec.CodeBadge;
                _txtBadge.color = _alreadyDone ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
            }
            if (_txtCounter != null) _txtCounter.text = $"AUDITORIA 5S: {totalDone}/8 PONTOS";
            if (_txtTitle != null) _txtTitle.text = _currentSpec.Title;
            if (_txtSector != null) _txtSector.text = $"{_currentSpec.SectorLocation}  |  Arraste para mover";
            if (_txtObserve != null) _txtObserve.text = _currentSpec.Observe3D;
            if (_txtQ1 != null) _txtQ1.text = _currentSpec.QuestionSenso;
            if (_txtQ2 != null) _txtQ2.text = _currentSpec.QuestionAction;

            for (int i = 0; i < 3; i++)
            {
                if (_q1Txts[i] != null)
                {
                    bool has = i < _currentSpec.SensoOptions.Length;
                    _q1Btns[i].gameObject.SetActive(has);
                    if (has) _q1Txts[i].text = $"{(char)('A' + i)})  {_currentSpec.SensoOptions[i]}";
                }
                if (_q2Txts[i] != null)
                {
                    bool has = i < _currentSpec.ActionOptions.Length;
                    _q2Btns[i].gameObject.SetActive(has);
                    if (has) _q2Txts[i].text = $"{(char)('A' + i)})  {_currentSpec.ActionOptions[i]}";
                }
            }

            RefreshOptionColors();

            if (_alreadyDone)
            {
                string nextMsg = totalDone >= 8
                    ? "PARABÉNS! Você concluiu todos os 8/8 pontos da Fábrica Modelo 5S!\nVolte à Recepção SST e fale com a Eng. Fernanda [E] para validar os 5 Sensos no HUD e depois monte o Relatório Fotográfico no PRAXIS ERP (T02)."
                    : $"Vistoria registrada ({totalDone}/8)! Siga para os próximos anéis luminosos no piso (faltam {8 - totalDone}).";
                ShowFeedback(true, $"PONTO AUDITADO E SALVO NO .SIMLAB!\n{nextMsg}\n\n{_currentSpec.ErpT02Bridge}");
                if (_txtConfirmBtn != null) _txtConfirmBtn.text = "Concluído — Voltar à Fábrica";
            }
            else
            {
                if (_feedbackBox != null) _feedbackBox.SetActive(false);
                if (_txtConfirmBtn != null) _txtConfirmBtn.text = "Confirmar Vistoria deste Ponto";
            }
        }

        private void RefreshOptionColors()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_q1Imgs[i] != null)
                {
                    if (_alreadyDone && _currentSpec != null && i == _currentSpec.CorrectSensoIdx)
                        _q1Imgs[i].color = PraxisUiKit.ColCardSel;
                    else if (_selSenso == i)
                        _q1Imgs[i].color = new Color(0.08f, 0.34f, 0.48f, 1f);
                    else
                        _q1Imgs[i].color = PraxisUiKit.ColCardAlt;
                }
                if (_q2Imgs[i] != null)
                {
                    if (_alreadyDone && _currentSpec != null && i == _currentSpec.CorrectActionIdx)
                        _q2Imgs[i].color = PraxisUiKit.ColCardSel;
                    else if (_selAction == i)
                        _q2Imgs[i].color = new Color(0.08f, 0.34f, 0.48f, 1f);
                    else
                        _q2Imgs[i].color = PraxisUiKit.ColCardAlt;
                }
            }
        }

        private void ConfirmAudit()
        {
            if (_activeTarget == null || _currentSpec == null || _runner == null || _runner.Session == null) return;

            if (_alreadyDone)
            {
                Close();
                return;
            }

            if (_selSenso < 0 || _selAction < 0)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, "Selecione uma opção na Pergunta 1 (Senso 5S) e na Pergunta 2 (Decisão de Auditor) antes de confirmar!");
                return;
            }

            if (_selSenso != _currentSpec.CorrectSensoIdx)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, $"Reavalie a Pergunta 1 (Senso 5S):\n{_currentSpec.SensoHint}");
                return;
            }

            if (_selAction != _currentSpec.CorrectActionIdx)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, $"Reavalie a Pergunta 2 (Decisão de Auditor):\n{_currentSpec.ActionHint}");
                return;
            }

            // AMBAS CORRETAS! Registra oficialmente no SimSessionState + .simlab v3!
            var s = _runner.Session;
            string itemId = _activeTarget.itemId;
            bool firstInspect = !s.obstaculosInspecionados.TryGetValue(itemId, out bool prev) || !prev;
            s.obstaculosInspecionados[itemId] = true;
            s.obstaculosCorrigidos[itemId] = true;
            _activeTarget.MarkVisualFixed();

            _runner.Engine.SyncModifiers(s);
            CriteriaEvaluator.Evaluate(s);
            _runner.SyncSessionOee();
            _runner.SyncStateDirectlyToErp(FindFirstObjectByType<PraxisMinimapAndExporter>());
            if (firstInspect)
            {
                _runner.RecordAuditEvent("5S_AUDITORIA_APLICADA",
                    $"Vistoria 5S validada em {itemId} ({_currentSpec.Title}) — Senso + Decisão de Auditor corretos.");
            }

            _alreadyDone = true;
            IndustrialAudioEngine.PlayChime(true);
            RefreshUiContent();

            int totalDone = s.obstaculosInspecionados.Values.Count(v => v);
            if (_player != null)
            {
                if (totalDone >= 8)
                    _player.ShowToast("[5S MODELO · 8/8 CONCLUÍDO!] Volte à Recepção SST e fale com a Eng. Fernanda [E] para validar os 5 Sensos!", 9.0f);
                else
                    _player.ShowToast($"[5S AUDITADO · {totalDone}/8] {_currentSpec.Title} — Anel verde concluído!", 6.5f);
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
