using System;
using System.Collections.Generic;

namespace PraxisVirtual.Core
{
    /// <summary>
    /// Catálogo central Multi-UC do Centro de Treinamento SENAI (100% pure C# em PraxisVirtual.Core).
    /// Começa com a UC completa "Aprimoramento Profissional (AIAP · 80h · 20 Encontros)" fiel ao PPC 2024
    /// e permite registrar/carregar dinamicamente futuras UCs via JSON sem alterar scripts 3D!
    /// </summary>
    public static class UcCurriculumCatalog
    {
        public const string DefaultUcId = "aprimoramento-profissional";

        private static readonly List<UcCurriculumDefinition> _registry = new List<UcCurriculumDefinition>();
        private static bool _initialized;

        public static string ActiveUcId { get; private set; } = DefaultUcId;

        public static IReadOnlyList<UcCurriculumDefinition> GetAll()
        {
            EnsureInitialized();
            return _registry;
        }

        public static UcCurriculumDefinition GetActive()
        {
            EnsureInitialized();
            for (int i = 0; i < _registry.Count; i++)
            {
                if (_registry[i].UcId == ActiveUcId) return _registry[i];
            }
            return _registry[0];
        }

        public static UcCurriculumDefinition SelectUc(string ucId)
        {
            EnsureInitialized();
            if (!string.IsNullOrEmpty(ucId))
            {
                for (int i = 0; i < _registry.Count; i++)
                {
                    if (string.Equals(_registry[i].UcId, ucId, StringComparison.OrdinalIgnoreCase))
                    {
                        ActiveUcId = _registry[i].UcId;
                        return _registry[i];
                    }
                }
            }
            return GetActive();
        }

        public static void RegisterOrReplace(UcCurriculumDefinition def)
        {
            EnsureInitialized();
            if (def == null || string.IsNullOrWhiteSpace(def.UcId)) return;
            for (int i = 0; i < _registry.Count; i++)
            {
                if (string.Equals(_registry[i].UcId, def.UcId, StringComparison.OrdinalIgnoreCase))
                {
                    _registry[i] = def;
                    return;
                }
            }
            _registry.Add(def);
        }

        private static void EnsureInitialized()
        {
            if (_initialized) return;
            _initialized = true;
            _registry.Clear();

            // 1. UC ATIVA PRINCIPAL — Aprimoramento Profissional (AIAP · CONAP 409 · CBO 7842-05 · PPC 2024)
            _registry.Add(BuildAprimoramentoProfissional());

            // 2. UCs futuras da escola já catalogadas na arquitetura Multi-UC (extensíveis por JSON!)
            _registry.Add(new UcCurriculumDefinition
            {
                UcId = "qualidade-produtividade",
                UcName = "Introdução à Qualidade e Produtividade",
                CourseName = "Aprendizagem Industrial — AIAP",
                Workload = "28h (7 encontros)",
                CboCode = "CBO 7842-05",
                UnitName = "SENAI/SC · Joinville Norte I",
                TeacherName = "Prof. Fabio",
                TeacherRole = "Docente SENAI · Gestão & Produção Industrial",
                IsActiveInSimulator = false,
                StatusBadge = "EM BREVE · PRONTA P/ EXPANSÃO JSON",
                Objective = "Desenvolver capacidades básicas e socioemocionais relativas à qualidade nas diferentes situações industriais, identificando ferramentas da qualidade e Lean para melhorias e solução de problemas.",
                TechnicalCapabilities = new[]
                {
                    "Reconhecer os fundamentos da qualidade nos processos industriais.",
                    "Identificar ferramentas da qualidade aplicadas (PDCA, Pareto, Ishikawa, 5W2H).",
                    "Reconhecer etapas da filosofia Lean para redução de desperdícios e custos."
                },
                SocioemotionalCapabilities = new[]
                {
                    "Cooperação, escuta ativa, percepção de hierarquias e análise crítica de problemas."
                },
                KnowledgeAreas = new[]
                {
                    "Visão sistêmica, Filosofia Lean (Espaguete, Cronoanálise, Takt-Time, VSM) e 7 Ferramentas da Qualidade."
                },
                Blocks = new UcBlockSummary[0],
                Slides = BuildPlaceholderSlides("Introdução à Qualidade e Produtividade", "28h", "PDCA, Pareto, Ishikawa, CEP, 5W2H e Filosofia Lean.")
            });

            _registry.Add(new UcCurriculumDefinition
            {
                UcId = "sst-industrial",
                UcName = "Saúde e Segurança no Trabalho (SST)",
                CourseName = "Módulo Básico Transversal SENAI",
                Workload = "12h (3 encontros)",
                CboCode = "Multicursos",
                UnitName = "SENAI/SC · Joinville Norte I",
                TeacherName = "Prof. Fabio",
                TeacherRole = "Docente SENAI · SST & Processos Industriais",
                IsActiveInSimulator = false,
                StatusBadge = "EM BREVE · PRONTA P/ EXPANSÃO JSON",
                Objective = "Compreender os fundamentos de saúde e segurança do trabalho, prevenção de acidentes, riscos ocupacionais, hierarquia EPC/EPI e Normas Regulamentadoras.",
                TechnicalCapabilities = new[]
                {
                    "Classificar riscos ocupacionais (5 grupos) e diferenciar Perigo de Risco.",
                    "Identificar medidas de proteção coletiva (EPC) e individual (EPI — NR-06).",
                    "Reconhecer o papel do trabalhador, CIPA e SESMT na prevenção de acidentes."
                },
                SocioemotionalCapabilities = new[]
                {
                    "Comprometimento ético, disciplina preventiva e responsabilidade coletiva."
                },
                KnowledgeAreas = new[]
                {
                    "NR-01, NR-06, NR-10, NR-12, NR-17, NR-23, NR-26, Mapa de Riscos, CAT, CIPA e SESMT."
                },
                Blocks = new UcBlockSummary[0],
                Slides = BuildPlaceholderSlides("Saúde e Segurança no Trabalho", "12h", "Perigo x Risco, Mapa de Riscos, EPC/EPI (NR-06), NRs, CIPA e SESMT.")
            });

            _registry.Add(new UcCurriculumDefinition
            {
                UcId = "abastecimento-linha",
                UcName = "Abastecimento e Organização da Linha",
                CourseName = "Aprendizagem Industrial — AIAP",
                Workload = "80h (20 encontros)",
                CboCode = "CBO 7842-05",
                UnitName = "SENAI/SC · Joinville Norte I",
                TeacherName = "Prof. Fabio",
                TeacherRole = "Docente SENAI · Logística & Produção",
                IsActiveInSimulator = false,
                StatusBadge = "EM BREVE · PRONTA P/ EXPANSÃO JSON",
                Objective = "Desenvolver capacidades técnicas para abastecimento puxado (Kanban/JIT), organização 5S, controle de fluxo e movimentação segura (NR-11/NR-17) nas linhas de produção.",
                TechnicalCapabilities = new[]
                {
                    "Aplicar técnicas de abastecimento (Kanban, FIFO, Milk Run) conforme POP.",
                    "Aplicar normas técnicas de segurança (APR, NR-11, NR-17) e descarte ambiental."
                },
                SocioemotionalCapabilities = new[]
                {
                    "Liderança colaborativa, iniciativa, organização e comprometimento ético."
                },
                KnowledgeAreas = new[]
                {
                    "Setup, 5S, APR, NR-11, Ergonomia NR-17, Kanban, rotas de abastecimento e logística interna."
                },
                Blocks = new UcBlockSummary[0],
                Slides = BuildPlaceholderSlides("Abastecimento e Organização da Linha", "80h", "Kanban/JIT, Milk Run, 5S, APR, NR-11, Ergonomia NR-17 e descarte ambiental.")
            });
        }

        private static UcCurriculumDefinition BuildAprimoramentoProfissional()
        {
            return new UcCurriculumDefinition
            {
                UcId = DefaultUcId,
                UcName = "Aprimoramento Profissional",
                CourseName = "Aprendizagem Industrial — Assistente de Produção (AIAP · CONAP 409)",
                Workload = "80h · 20 Encontros de 4h",
                CboCode = "CBO 7842-05 (Alimentador de Linha de Produção)",
                UnitName = "SENAI/SC · Unidade Joinville Norte I · Oferta 2027/01",
                TeacherName = "Prof. Fabio",
                TeacherRole = "Docente SENAI · UC Aprimoramento Profissional",
                IsActiveInSimulator = true,
                StatusBadge = "UC ATIVA · TRILHA COMPLETA (20 ENCONTROS)",
                Objective = "Complementar a formação profissional, propiciando ao aprendiz atuar na identificação e resolução de problemas reais da indústria local e ampliar competências de gestão e inovação para responder a situações novas e imprevistas de forma integrada.",
                TechnicalCapabilities = new[]
                {
                    "Aprimorar o conjunto das capacidades técnicas da ocupação Alimentador de Linha de Produção (CBO 7842-05).",
                    "Identificar e resolver problemas reais do chão de fábrica integrando SST (NRs), 5S, Qualidade, Manutenção e Logística.",
                    "Coletar e analisar indicadores reais (OEE, Gargalo, Pareto 80/20, Espaguete, Lei de Little) para propor melhorias sustentáveis.",
                    "Aplicar ferramentas práticas de controle: Mapa de Riscos, RNC/Quarentena, Ishikawa/5 Porquês, Poka-Yoke, Ergonomia NR-17, LOTO 380V, Kanban/FIFO, Setup Rápido SMED e CONAMA 275.",
                    "Responder a situações novas e imprevistas (crises de turno e Indústria 4.0) mobilizando sensores, CLP e SCADA."
                },
                SocioemotionalCapabilities = new[]
                {
                    "Postura crítica, investigativa e argumentativa na resolução de problemas complexos.",
                    "Autogestão, disciplina operacional, gestão do tempo e foco em resultados seguros.",
                    "Comunicação assertiva e empática (CNV) na passagem de turno e apresentações técnicas.",
                    "Comprometimento ético, responsabilidade socioambiental e abertura à inovação."
                },
                KnowledgeAreas = new[]
                {
                    "Segurança e Saúde no Trabalho: Perigo × Risco, Mapa de Riscos, EPC/EPI (NR-06), LOTO (NR-10), Empilhadeira (NR-11), Proteção de Máquinas (NR-12), Ergonomia (NR-17), Incêndio (NR-23) e Sinalização (NR-26).",
                    "Qualidade, Lean e Produtividade: Programa 5S, 7+1 Desperdícios, Cronoanálise, Diagrama Espaguete, OEE (D×P×Q), Pareto 80/20, Ishikawa, 5 Porquês, Rastreabilidade OP/RNC e Poka-Yoke.",
                    "Logística, Setup e Sustentabilidade: Fábrica Puxada (Kanban, FIFO, Milk Run, Lei de Little), Setup Rápido SMED (Lab. Plásticos), 5W2H/SIPOC e Gestão de Resíduos CONAMA 275.",
                    "Indústria 4.0 e Gestão Integrada: Sensores industriais, Instrumentação (pressão/temp/nível), CLP, SCADA, Gestão de Crise/POP, Auditoria MSEP e Hackathon Inova+."
                },
                Blocks = new[]
                {
                    new UcBlockSummary { Code = "BLOCO 1", Title = "Segurança, 5S & Diagnóstico", EncRange = "Enc. 01 a 04 (16h)", Topics = "NR-06, Mapa de Riscos, Auditoria 5S/NR-23/26, Rodada Antes/Depois, Espaguete, OEE, Pareto 80/20 e APR." },
                    new UcBlockSummary { Code = "BLOCO 2", Title = "Qualidade, Causa Raiz & Poka-Yoke", EncRange = "Enc. 05 a 08 (16h)", Topics = "Conferência de 6 lotes contra OP, Desenho Técnico, Quarentena/RNC, CSI (Ishikawa + 5 Porquês) e Poka-Yoke." },
                    new UcBlockSummary { Code = "BLOCO 3", Title = "Ergonomia, CNV & LOTO 380V", EncRange = "Enc. 09 a 10 (8h)", Topics = "Adequação Ergonômica NR-17, Passagem de Turno (CNV), Ética no Júri Simulado e Bloqueio Elétrico LOTO NR-10." },
                    new UcBlockSummary { Code = "BLOCO 4", Title = "Fluxo Puxado, SMED & Meio Ambiente", EncRange = "Enc. 11 a 14 (16h)", Topics = "Kanban/FIFO/Milk Run, Setup Rápido SMED (Lab. Plásticos ≤ 55s), Ecoponto CONAMA 275, SIPOC e 5W2H." },
                    new UcBlockSummary { Code = "BLOCO 5", Title = "Indústria 4.0, Crise & Auditoria Final", EncRange = "Enc. 15 a 20 (24h)", Topics = "Sensores/CLP/SCADA (Robô 6-eixos), Gestão de Crise no CCO, Auditoria Individual MSEP (.simlab v3) e Shark Tank." }
                },
                Slides = new[]
                {
                    new UcSlideData
                    {
                        Tag = "SLIDE 1 DE 5  ·  BOAS-VINDAS & OBJETIVO DA UC",
                        Title = "UC: APRIMORAMENTO PROFISSIONAL (80h · 20 ENCONTROS)",
                        Subtitle = "Curso AIAP · Assistente de Produção (CBO 7842-05)  ·  SENAI/SC Joinville Norte I",
                        Bullets = new[]
                        {
                            "OBJETIVO DA UC: Complementar sua formação atuando na identificação e resolução de problemas reais da indústria, respondendo a situações novas e imprevistas de forma integrada.",
                            "FÁBRICA-ESCOLA PRAXISVIRTUAL: Aqui fora, atrás deste vidro, você tem 2 galpões reais (Produção + Logística) operando com OEE, paradas, falhas e decisões técnicas em tempo real.",
                            "AVALIAÇÃO MSEP (6 CRITÉRIOS CRÍTICOS C1–C6): SST/EPIs, Qualidade/Rastreabilidade, Fluxo/Logística, Ergonomia/LOTO, Dados/Diagnóstico e Indústria 4.0."
                        },
                        TeacherSpeech = "Olá! Seja muito bem-vindo ao Centro de Treinamento SENAI aqui dentro da planta PraxisVirtual! Eu sou o Professor Fabio e vou conduzir você na Unidade Curricular de Aprimoramento Profissional, com 80 horas divididas em 20 encontros. Nosso objetivo é complementar sua formação de Assistente de Produção para que você identifique e resolva problemas reais de chão de fábrica com segurança, dados e visão integrada.",
                        HighlightFooter = "Dica: Sente-se em qualquer carteira [E], consulte o Tablet da mesa ou avance os slides com o Prof. Fabio!"
                    },
                    new UcSlideData
                    {
                        Tag = "SLIDE 2 DE 5  ·  CAPACIDADES TÉCNICAS (PPC 2024)",
                        Title = "O QUE VOCÊ VAI DOMINAR NESTA UNIDADE CURRICULAR",
                        Subtitle = "Capacidades Técnicas Integradoras da Ocupação Alimentador de Linha (CBO 7842-05)",
                        Bullets = new[]
                        {
                            "1. SEGURANÇA & CONFORMIDADE: Reconhecer riscos (Perigo × Risco), priorizar EPC antes de EPI (NR-06), auditar 5S/NR-23/26 e executar bloqueio elétrico LOTO 380V (NR-10).",
                            "2. DADOS & PRODUTIVIDADE: Medir paradas, traçar Diagrama Espaguete, calcular OEE (Disponibilidade × Performance × Qualidade) e priorizar causas com Pareto 80/20.",
                            "3. QUALIDADE & CONFIABILIDADE: Conferir lotes contra OP e desenho técnico, segregar Quarentena/RNC, investigar causa raiz (Ishikawa + 5 Porquês) e implantar Poka-Yoke.",
                            "4. LOGÍSTICA, SETUP & 4.0: Operar fluxo puxado Kanban/FIFO/Milk Run, reduzir setup SMED (≤ 55s), segregar resíduos CONAMA 275 e integrar sensores/CLP/SCADA."
                        },
                        TeacherSpeech = "Durante os nossos 20 encontros, vamos desenvolver capacidades técnicas essenciais: proteger vidas com EPC, EPI NR-06 e bloqueio LOTO; analisar dados reais de OEE, Diagrama Espaguete e Pareto; garantir qualidade com rastreabilidade, Ishikawa e Poka-Yoke; otimizar fluxo com Kanban, SMED e gestão ambiental CONAMA; e dominar sensores e SCADA da Indústria 4.0.",
                        HighlightFooter = "Cada capacidade técnica será praticada e comprovada nas estações reais dos Galpões 1 e 2!"
                    },
                    new UcSlideData
                    {
                        Tag = "SLIDE 3 DE 5  ·  CAPACIDADES SOCIOEMOCIONAIS (MSEP / BNCC)",
                        Title = "POSTURA PROFISSIONAL QUE A INDÚSTRIA EXIGE",
                        Subtitle = "Competências comportamentais avaliadas em toda a jornada prática",
                        Bullets = new[]
                        {
                            "POSTURA INVESTIGATIVA & CRÍTICA: Nunca 'chutar' soluções — coletar evidências no chão de fábrica, ouvir os supervisores e justificar cada decisão com base técnica.",
                            "AUTOGESTÃO, DISCIPLINA & SEGURANÇA: Cumprir rigorosamente o protocolo de entrada (uniforme no vestiário + EPIs com CA válido + devolução ao fim do turno).",
                            "COMUNICAÇÃO ASSERTIVA (CNV): Dialogar com clareza e respeito com SST (Fernanda), Produção (Carlos), PCP (Helena), Manutenção (Marcos), Logística (Juliana) e 2º Turno (Roberto).",
                            "ÉTICA & RESPONSABILIDADE SOCIOAMBIENTAL: Agir com integridade nas auditorias (LGPD) e cuidar do descarte correto de resíduos industriais."
                        },
                        TeacherSpeech = "Além da técnica, a metodologia SENAI valoriza suas capacidades socioemocionais: postura investigativa baseada em evidências, disciplina absoluta com normas de segurança, comunicação clara e respeitosa com todas as áreas da fábrica e comprometimento ético e socioambiental.",
                        HighlightFooter = "Você pode praticar sua argumentação conversando diretamente com cada chefia pelos setores!"
                    },
                    new UcSlideData
                    {
                        Tag = "SLIDE 4 DE 5  ·  CONHECIMENTOS ABORDADOS (5 BLOCOS · 20 ENCONTROS)",
                        Title = "TRILHA COMPLETA DE CONHECIMENTOS NA PLANTA",
                        Subtitle = "Como a teoria de sala de aula conecta diretamente com os setores da fábrica",
                        Bullets = new[]
                        {
                            "BLOCO 1 (Enc. 01–04): NR-01/06/23/26, Mapa de Riscos, 5S, 7+1 Desperdícios, Cronoanálise, Espaguete, OEE, Pareto 80/20 e APR.",
                            "BLOCO 2 (Enc. 05–08): Rastreabilidade, OP/RNC, Desenho Técnico, Quarentena, CSI (Ishikawa + 5 Porquês) e Poka-Yoke.",
                            "BLOCO 3 (Enc. 09–10): Ergonomia NR-17, Passagem de Turno (CNV), Ética Profissional e Bloqueio LOTO 380V (NR-10).",
                            "BLOCO 4 (Enc. 11–14): Fábrica Puxada (Kanban, FIFO, Milk Run, Lei de Little), Setup Rápido SMED (Lab. Plásticos), CONAMA 275 e 5W2H.",
                            "BLOCO 5 (Enc. 15–20): Indústria 4.0 (Sensores/CLP/SCADA), Gestão de Crise, Auditoria Individual MSEP (.simlab v3) e Hackathon."
                        },
                        TeacherSpeech = "Nossos conhecimentos estão organizados em 5 grandes blocos progressivos: começamos com Segurança, 5S, OEE e Pareto; avançamos para Qualidade, Ishikawa e Poka-Yoke; trabalhamos Ergonomia e bloqueio LOTO 380 volts; otimizamos Kanban, setup rápido SMED e gestão ambiental CONAMA; e fechamos com Indústria 4.0, gestão de crise e auditoria final.",
                        HighlightFooter = "Arquitetura Multi-UC SENAI: esta mesma sala receberá novas Unidades Curriculares da escola!"
                    },
                    new UcSlideData
                    {
                        Tag = "SLIDE 5 DE 5  ·  SUA MISSÃO PRÁTICA AGORA",
                        Title = "PROTOCOLO DE ENTRADA NO CHÃO DE FÁBRICA",
                        Subtitle = "Siga a sequência segura de operação industrial antes de acessar as máquinas",
                        Bullets = new[]
                        {
                            "PASSO 1 — RECEPÇÃO SST (ENG. FERNANDA): Saia pela porta automática de vidro e siga pela faixa verde de visitantes até a Recepção SST para receber o alinhamento NR-06.",
                            "PASSO 2 — VESTIÁRIO INDUSTRIAL FECHADO: Entre pela porta com sensor, abra os armários [E] para guardar sua roupa civil e vestir o uniforme PRAXIS · SENAI.",
                            "PASSO 3 — ESTAÇÃO MODERNA DE EPIs NR-06: No Dispenser da saída, valide os 3 EPIs com CA válido (Botina, Óculos e Protetor Auricular) para liberar o Portão B1.",
                            "PASSO 4 — EPIs ESPECÍFICOS POR SETOR: Sempre que uma máquina exigir proteção extra (NR-10, NR-11, NR-12 ou CONAMA), volte à aba 'EPIs por Setor' no Dispenser!"
                        },
                        TeacherSpeech = "Excelente! Agora é hora de colocar a mão na massa com segurança. Saia pela porta de vidro e siga pela faixa verde até a Recepção de SST para falar com a Engenheira Fernanda. Depois troque de roupa no vestiário, retire seus EPIs NR-06 na estação de saída e boa aula prática! Se tiver qualquer dúvida sobre a UC, pode me perguntar aqui mesmo.",
                        HighlightFooter = "Briefing concluído! Clique em 'Concluir Aula & Ir à Prática' ou faça perguntas ao Prof. Fabio."
                    }
                }
            };
        }

        private static UcSlideData[] BuildPlaceholderSlides(string ucName, string ch, string topics)
        {
            return new[]
            {
                new UcSlideData
                {
                    Tag = "CATÁLOGO MULTI-UC SENAI",
                    Title = $"UC: {ucName.ToUpperInvariant()} ({ch})",
                    Subtitle = "Estrutura modular preparada para expansão da escola",
                    Bullets = new[]
                    {
                        $"Conhecimentos previstos: {topics}",
                        "Para ativar a trilha completa desta UC, basta adicionar o arquivo JSON correspondente em Resources/Curriculum/.",
                        "Atualmente a trilha interativa completa 3D está ativa na UC Aprimoramento Profissional (AIAP · 80h)."
                    },
                    TeacherSpeech = $"Esta é a prévia curricular da Unidade Curricular {ucName}. A sala de treinamento SENAI já está preparada para receber esta UC assim que cadastrarmos os encontros dela!",
                    HighlightFooter = "Selecione 'Aprimoramento Profissional' para executar a jornada completa de 20 encontros."
                }
            };
        }
    }
}
