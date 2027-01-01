using System;

namespace PraxisVirtual.Core
{
    public sealed class EncounterQuizQuestion
    {
        public string Question;
        public string[] Options;
        public int CorrectIndex;
    }

    public sealed class EncounterLessonPlan
    {
        public int EncNumber;
        public string ScenarioKey;
        public string BlockLabel;
        public string LessonTitle;
        public UcSlideData[] Slides;
        public EncounterQuizQuestion[] Questions;
    }

    /// <summary>
    /// Catálogo completo de Aulas da Sala SENAI (Telão 4K + Voz do Prof. Fabio + Avaliação de 5 Questões)
    /// para TODOS os 20 Encontros (E01–E20) da UC Aprimoramento Profissional (Jovem Aprendiz · Atuador PV-400).
    /// Cada acerto na Avaliação vale 1 ponto (total 5/25 pontos do encontro sincronizados no PRAXIS ERP).
    /// </summary>
    public static class EncounterBriefingCatalog
    {
        private static readonly EncounterLessonPlan[] Plans = BuildAll20Plans();

        public static EncounterLessonPlan GetForEncounter(int encNumber)
        {
            int idx = encNumber - 1;
            if (idx < 0 || idx >= Plans.Length) idx = 0;
            return Plans[idx];
        }

        public static EncounterLessonPlan GetForScenarioKey(string scenarioKey)
        {
            if (!string.IsNullOrEmpty(scenarioKey))
            {
                for (int i = 0; i < Plans.Length; i++)
                    if (string.Equals(Plans[i].ScenarioKey, scenarioKey, StringComparison.OrdinalIgnoreCase))
                        return Plans[i];
            }
            return Plans[0];
        }

        private static UcSlideData Sl(string tag, string title, string subtitle, string speech, string footer, params string[] bullets)
        {
            return new UcSlideData
            {
                Tag = tag,
                Title = title,
                Subtitle = subtitle,
                TeacherSpeech = speech,
                HighlightFooter = footer,
                Bullets = bullets
            };
        }

        private static EncounterQuizQuestion Q(string q, int correct, string a, string b, string c, string d)
        {
            return new EncounterQuizQuestion
            {
                Question = q,
                Options = new[] { a, b, c, d },
                CorrectIndex = correct
            };
        }

        private static EncounterLessonPlan[] BuildAll20Plans()
        {
            return new[]
            {
                // ======================== BLOCO 1 (E01–E04) ========================
                new EncounterLessonPlan
                {
                    EncNumber = 1, ScenarioKey = "B1_DIAG", BlockLabel = "BLOCO 1 · ENCONTRO 01",
                    LessonTitle = "Integração SENAI, EPIs (NR-06) e Mapa de Riscos",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 01 · BOAS-VINDAS À PRAXIS", "A UC Aprimoramento Profissional (80h · 20 Encontros)",
                            "Você agora é Aprendiz Assistente de Produção da Fábrica PRAXIS (Atuador PV-400)!",
                            "Bem-vindo à Fábrica PRAXIS! Nesta Unidade Curricular de 80 horas vamos viver a rotina real de uma indústria que fabrica o Atuador Eletromecânico PV-400, unindo segurança, qualidade, produção, logística e Indústria 4.0.",
                            "Avaliação desta aula vale 5 pts (de 25 pts do Encontro 01)",
                            "5 Blocos integrados (100 pontos por Bloco = 25 pontos por encontro)",
                            "Produto fabricado: Atuador Eletromecânico 24V PV-400 (Galpões 1 e 2)",
                            "Regra de ouro: NINGUÉM entra no chão de fábrica sem aula + EPIs NR-06!"),
                        Sl("SEGURANÇA 1º · NR-01 & NR-06", "Hierarquia de Controles e Certificado de Aprovação (CA)",
                            "Por que EPC vem ANTES do EPI e como conferir um EPI válido",
                            "Antes de qualquer produção vem a sua integridade física. Pela NR-01, sempre priorizamos controles coletivos como proteções e enclausuramento antes do EPI. E pela NR-06, todo EPI obrigatório precisa ter Certificado de Aprovação válido e bom estado físico.",
                            "Boné comum, tênis casual ou óculos vencido NÃO são EPIs!",
                            "1º Eliminar/Substituir risco -> 2º EPC (coletivo) -> 3º EPI (individual)",
                            "Kit Básico PRAXIS: Botina Composite, Óculos Policarbonato e Protetor Auricular",
                            "Conferir sempre: número do CA válido e integridade física"),
                        Sl("MAPA DE RISCOS · 5 CORES", "Os 5 Grupos de Riscos Ocupacionais (NR-01 / NR-05)",
                            "Aprenda a enxergar perigos invisíveis antes que virem acidentes",
                            "Na planta industrial usamos cinco cores padronizadas para mapear os riscos: Verde para físico como ruído e calor; Vermelho para químico; Marrom para biológico; Amarelo para ergonômico; e Azul para risco de acidentes como máquinas e empilhadeiras.",
                            "Círculo Pequeno, Médio ou Grande indica a intensidade do risco!",
                            "VERDE: Físico (ruído, calor) | VERMELHO: Químico (poeira, solvente)",
                            "MARROM: Biológico (fungos, bactérias) | AMARELO: Ergonômico (postura, peso)",
                            "AZUL: Acidentes (choque, máquinas, empilhadeiras, quedas)"),
                        Sl("MISSÃO DE HOJE NA FÁBRICA 3D", "Seu Roteiro Guiado pela Seta Verde (NR-06 Completo)",
                            "A seta verde na sua frente vai te guiar em cada etapa!",
                            "Assim que concluir as 5 perguntas aqui no tablet, siga a seta verde: converse com a Engenheira Fernanda na Recepção, troque de roupa no Vestiário, retire os 3 EPIs com CA válido no Dispenser, percorra os dois galpões observando os riscos e ao final devolva os EPIs, troque de roupa e clique em Salvar e Sair.",
                            "Tudo que você fizer sincroniza automático no PRAXIS ERP!",
                            "1. Responder 5 questões aqui -> destrava túnel para Recepção SST",
                            "2. Falar com Eng. Fernanda -> vestir uniforme -> retirar Kit Básico NR-06",
                            "3. Explorar Galpão 1 e 2 -> ao sair, devolver EPI, roupa civil e Salvar e Sair")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é o objetivo principal da UC Aprimoramento Profissional (80h)?", 1,
                            "A) Apenas assistir palestras teóricas sem contato com a fábrica",
                            "B) Integrar SST, Qualidade, Produção, Logística e Indústria 4.0 resolvendo problemas reais",
                            "C) Substituir todas as oficinas práticas do SENAI",
                            "D) Apenas digitar planilhas sem analisar riscos"),
                        Q("2/5 · Na hierarquia de controles da NR-01, o que tem prioridade ANTES do EPI?", 2,
                            "A) Trabalhar mais rápido para terminar logo",
                            "B) Usar boné e tênis confortável",
                            "C) Eliminar o risco e aplicar medidas coletivas (EPC), como proteções e guard-rails",
                            "D) Ignorar o risco se a tarefa durar menos de 2 minutos"),
                        Q("3/5 · O que garante oficialmente que um EPI (NR-06) é aprovado para uso na indústria?", 0,
                            "A) Ter número de CA (Certificado de Aprovação) válido e estar íntegro",
                            "B) Ser da mesma cor do uniforme da empresa",
                            "C) Ter sido comprado em loja esportiva",
                            "D) Estar riscado mas ainda servir no rosto"),
                        Q("4/5 · No Mapa de Riscos, qual cor representa Riscos de ACIDENTES (máquinas, choque, empilhadeira)?", 3,
                            "A) Verde", "B) Vermelho", "C) Marrom", "D) Azul"),
                        Q("5/5 · Qual é o ritual obrigatório ao encerrar o expediente na fábrica PRAXIS?", 1,
                            "A) Sair correndo pela porta de emergência usando capacete e óculos",
                            "B) Devolver os EPIs no Dispenser, trocar para roupa civil nos armários e clicar em Salvar e Sair",
                            "C) Deixar o uniforme no chão da linha de produção",
                            "D) Pular o vestiário para economizar tempo")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 2, ScenarioKey = "B1_5S", BlockLabel = "BLOCO 1 · ENCONTRO 02",
                    LessonTitle = "Auditoria Fábrica Modelo 5S, NR-23 e NR-26",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 02 · FÁBRICA MODELO 5S", "Por que Organização é Segurança e Produtividade?",
                            "Fábrica bagunçada gera atraso, retrabalho e acidentes graves!",
                            "Bem-vindo ao Encontro 2! Hoje vamos aprender na prática os 5 Sensos japoneses, junto com a NR-23 de combate a incêndio e a NR-26 de sinalização por cores. A fábrica PRAXIS serve como modelo para você auditar e depois comparar com a oficina real do SENAI.",
                            "Foco de hoje: 5S + NR-23 (Incêndio) + NR-26 (Cores)",
                            "1S Seiri (Utilização) · 2S Seiton (Organização) · 3S Seiso (Limpeza)",
                            "4S Seiketsu (Padronização) · 5S Shitsuke (Disciplina)",
                            "Objetivo: enxergar o padrão ideal e propor melhorias na oficina real!"),
                        Sl("NR-23 & NR-26 · SINALIZAÇÃO QUE SALVA", "Hidrantes, Extintores, Saídas e Cores Padronizadas",
                            "Cada cor no piso e nas tubulações comunica uma regra vital",
                            "Pela NR-23, extintores, hidrantes e rotas de fuga nunca podem estar obstruídos por paletes ou carrinhos. Já pela NR-26, vermelho indica combate a incêndio, amarelo alerta atenção e corredores de carga, e verde demarca faixas seguras de pedestres.",
                            "Hidrante bloqueado ou faixa apagada é Não Conformidade grave!",
                            "VERMELHO: Extintores, hidrantes e emergência (NR-23)",
                            "VERDE: Corredor seguro de pedestres e primeiros socorros",
                            "AMARELO: Atenção, desníveis, guarda-corpos e área de empilhadeiras"),
                        Sl("MISSÃO DE HOJE NA FÁBRICA 3D", "Auditar os 8 Pontos da Fábrica Modelo 5S + Validar com Fernanda",
                            "Siga a seta verde ponto por ponto nos Galpões 1 e 2!",
                            "Depois de responder às 5 perguntas aqui, vista o uniforme e os EPIs no Vestiário. A seta verde vai te guiar pelos 8 pontos de auditoria 5S nos Galpões 1 e 2. Em cada ponto, observe a boa prática e responda à pergunta rápida. Ao final, devolva os EPIs, troque de roupa e clique em Salvar e Sair!",
                            "8/8 pontos auditados sincronizam direto no seu PRAXIS ERP (T02)!",
                            "1. Quiz 5Q aqui -> Vestiário -> Kit Básico NR-06 obrigatório",
                            "2. Seguir a seta verde nos 8 pontos de vistoria 5S / NR-23 / NR-26",
                            "3. Validar com Fernanda -> Devolver EPIs -> Roupa civil -> Salvar e Sair")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual senso do 5S significa 'separar o útil do inútil e descartar excessos'?", 0,
                            "A) 1S — Seiri (Utilização)", "B) 2S — Seiton (Organização)",
                            "C) 3S — Seiso (Limpeza)", "D) 5S — Shitsuke (Disciplina)"),
                        Q("2/5 · Ter um 'Quadro de Sombras' indicando o lugar exato de cada ferramenta é exemplo de:", 1,
                            "A) Desperdício de tempo", "B) 2S — Seiton (Organização · um lugar para cada coisa)",
                            "C) NR-10 elétrica", "D) Superprodução"),
                        Q("3/5 · Pela NR-23 (Proteção contra Incêndios), como deve ficar o espaço à frente de extintores e hidrantes?", 2,
                            "A) Pode guardar 2 caixas pequenas temporariamente",
                            "B) Pode estacionar carrinho se o freio estiver solto",
                            "C) 100% livre, desobstruído e com demarcação vermelha no piso",
                            "D) Fechado com cadeado para ninguém mexer"),
                        Q("4/5 · Na NR-26 (Sinalização de Segurança), a cor VERDE no piso industrial indica principalmente:", 0,
                            "A) Passagem segura de pedestres, segurança e primeiros socorros",
                            "B) Alta tensão 380V",
                            "C) Resíduo químico perigoso",
                            "D) Área exclusiva de caminhões"),
                        Q("5/5 · Qual senso garante que a equipe mantenha o 5S todos os dias por hábito, mesmo sem fiscalização?", 3,
                            "A) 1S — Utilização", "B) 2S — Organização",
                            "C) 3S — Limpeza", "D) 5S — Shitsuke (Disciplina)")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 3, ScenarioKey = "B1_ANTES", BlockLabel = "BLOCO 1 · ENCONTRO 03",
                    LessonTitle = "Diagnóstico Inicial: Espaguete, Paradas e OEE",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 03 · MEDIR ANTES DE MELHORAR", "Por que fazemos Diagnóstico Inicial na Indústria?",
                            "Quem não mede o tempo parado e o trajeto não sabe onde atacar!",
                            "Hoje entramos no coração da produção! Antes de sair mudando a fábrica no achismo, todo bom Assistente de Produção mede a realidade. Vamos acompanhar um lote inteiro do Atuador PV-400, do recebimento até a expedição, registrando cada metro andado e cada parada.",
                            "Sem dados reais não existe melhoria comprovada!",
                            "Diagrama Espaguete: desenha todas as idas e vindas no chão de fábrica",
                            "Os 7 Desperdícios Lean: Espera, Transporte, Movimentação, Estoque, Defeitos...",
                            "Meta de hoje: diagnosticar as 4 paradas (285 s) e o OEE inicial!"),
                        Sl("ENTENDENDO O OEE SEM COMPLICAÇÃO", "As 3 Perguntas Simples do OEE (D × P × Q)",
                            "Disponibilidade, Performance e Qualidade explicados no dia a dia",
                            "O indicador OEE mede a saúde da fábrica com apenas três perguntas simples: Disponibilidade pergunta se a máquina ficou ligada ou parada; Performance pergunta se rodou na velocidade normal ou lenta; e Qualidade pergunta quantas peças saíram boas de primeira.",
                            "Gargalo = Fase 2 (etapa mais lenta que dita o ritmo da fábrica!)",
                            "Disponibilidade (D): A máquina ficou LIGADA ou PARADA esperando?",
                            "Performance (P): Rodou na VELOCIDADE normal ou travou?",
                            "Qualidade (Q): Quantas peças saíram BOAS (OK) de primeira?"),
                        Sl("JORNADA OP-408 NA FÁBRICA 3D (8 ETAPAS)", "Use o Tablet de Pulso, a Trilha [T] e a Seta Verde!",
                            "Você vai carregar materiais de verdade com aprovação na Baia WMS!",
                            "Após o quiz, vista o uniforme e os EPIs, ligue a Trilha Espaguete na tecla T e siga a seta verde pelas 8 etapas numeradas da Ordem de Produção 408: Docas, Baia WMS, Almoxarifado, PCP no segundo andar, Fase 1, Manutenção, Qualidade e Expedição. Ao terminar, devolva os EPIs, troque de roupa e salve para o ERP!",
                            "As 8 etapas e seu Espaguete sincronizam direto no PRAXIS ERP (T03)!",
                            "1. Ligar Trilha [T] -> retirar matéria-prima nas Docas (Galpão 2)",
                            "2. Passar na Baia WMS -> Almoxarifado -> PCP -> Fase 1 (150 s parado!)",
                            "3. Manutenção (45 s) -> Qualidade (30 s) -> Expedição (60 s) -> Fim de turno!")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Para que serve o Diagrama Espaguete numa fábrica ou oficina?", 1,
                            "A) Para calcular o salário da equipe",
                            "B) Para visualizar idas e vindas excessivas e reduzir desperdícios de movimentação e transporte",
                            "C) Para escolher a cor do uniforme",
                            "D) Para substituir o uso de EPIs"),
                        Q("2/5 · Qual é a diferença entre TRANSPORTE e MOVIMENTAÇÃO no Lean?", 0,
                            "A) Transporte é mover PEÇAS/materiais demais; Movimentação é a PESSOA andando/buscando demais",
                            "B) Os dois significam exatamente a mesma coisa",
                            "C) Transporte só existe em rodovias fora da fábrica",
                            "D) Movimentação é o giro da máquina injetora"),
                        Q("3/5 · Quando uma Injetora fica 150 segundos DESLIGADA esperando molde, qual pilar do OEE cai direto?", 0,
                            "A) Disponibilidade (D)", "B) Qualidade (Q)",
                            "C) Apenas o estoque", "D) Nenhum pilar muda"),
                        Q("4/5 · Se a Fase 2 é o GARGALO (etapa mais lenta), o que acontece se acelerarmos muito a Fase 1 antes dela?", 2,
                            "A) A fábrica dobra a entrega de produtos prontos na hora",
                            "B) O gargalo desaparece sozinho",
                            "C) Só acumula montanha de peças paradas (Estoque/WIP) antes da Fase 2",
                            "D) Diminui o consumo de energia"),
                        Q("5/5 · Antes de sair do Galpão 2 carregando matéria-prima para o Galpão 1, qual etapa logística é obrigatória?", 1,
                            "A) Sair correndo sem registrar nada",
                            "B) Passar na Baia de Controle WMS e bipar a saída no Tablet de Pulso",
                            "C) Deixar a caixa na calçada externa",
                            "D) Desligar a iluminação do galpão")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 4, ScenarioKey = "B1_DEPOIS", BlockLabel = "BLOCO 1 · ENCONTRO 04",
                    LessonTitle = "Pareto 80/20, APR e Troca de Molde Melhorada",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 04 · ATACAR O QUE MAIS DÓI (80/20)", "O Princípio de Pareto na Prática Industrial",
                            "Por que 20% das causas costumam gerar 80% do tempo parado!",
                            "Chegamos ao fechamento do Bloco 1! No Encontro 3 medimos 285 segundos de paradas em quatro locais. Pelo Princípio de Pareto 80/20, não atacamos pelo mais fácil e sim pelo que mais derruba a produção: só a Troca de Molde na Fase 1, com 150 segundos, já representa mais da metade de todo o prejuízo!",
                            "Meta oficial do Bloco 1: reduzir paradas em >= 30% (vamos bater -70%!)",
                            "1º Fase 1 · Troca de Molde: 150 s (52,6% das paradas!)",
                            "2º Expedição G2 · WIP: 60 s (acumulado: 73,7% com apenas 2 causas!)",
                            "3º Manutenção: 45 s | 4º Qualidade: 30 s  ->  Total Antes: 285 s"),
                        Sl("SEGURANÇA ANTES DA AÇÃO · APR", "Análise Preliminar de Risco (APR) na Troca de Molde",
                            "Nenhuma melhoria vale um acidente — preencher APR antes de agir!",
                            "Antes de colocar a mão na Injetora do simulador ou na troca de molde real lá na oficina do SENAI, fazemos a Análise Preliminar de Risco, a APR. Identificamos perigos como esmagamento, superfície quente e corte, travamos as proteções NR-12 e vestimos os EPIs adequados.",
                            "Nunca pule a APR nem burle proteções porque 'é rapidinho'!",
                            "Perigos na troca de molde: queda do molde, prensamento, calor e corte",
                            "Controles obrigatórios: trava NR-12 (EPC) + talha + Luva Anticorte",
                            "Na oficina real do SENAI: vamos cronometrar Troca de Molde Antes x Depois!"),
                        Sl("4 MELHORIAS NO 3D (285 s -> 85 s)", "Siga a Seta Verde na Ordem Exata do Pareto (1 -> 4)!",
                            "Veja o OEE subir ao vivo enquanto você reduz 70% das paradas!",
                            "Assim que acertar as 5 questões, vista o uniforme e os EPIs no Vestiário. A seta verde vai te guiar pelas 4 melhorias na ordem do Pareto: primeiro Fase 1 Injetora, depois Expedição no Galpão 2, depois Manutenção e por fim Qualidade. Ao concluir, devolva os EPIs, troque de roupa e clique em Salvar e Sair!",
                            "Seu Gráfico Pareto Antes x Depois aparece pronto no PRAXIS ERP!",
                            "Melhoria 1 (Fase 1 · Injetora): 150 s -> 45 s (kit pré-preparado + NR-12)",
                            "Melhoria 2 (Expedição G2): 60 s -> 15 s | Melhoria 3 (Manut.): 45 s -> 15 s",
                            "Melhoria 4 (Qualidade): 30 s -> 10 s  |  Total: 285 s -> 85 s (-70,2%!)")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · O que ensina o Princípio de Pareto (regra 80/20) na resolução de problemas?", 1,
                            "A) Devemos começar sempre pelo problema menor porque dá menos trabalho",
                            "B) Poucas causas vitais concentram a maior parte das perdas e devem ser atacadas primeiro",
                            "C) Todas as paradas têm exatamente o mesmo peso",
                            "D) Basta trabalhar 20% do turno"),
                        Q("2/5 · Das 4 paradas medidas (150s, 60s, 45s e 30s = 285s), qual deve ser atacada PRIMEIRO pelo Pareto?", 0,
                            "A) Troca de molde na Fase 1 (150 s — 52,6% do total sozinha!)",
                            "B) Rebarba na Qualidade (30 s)",
                            "C) Falta de chave na Manutenção (45 s)",
                            "D) Qualquer uma em ordem aleatória"),
                        Q("3/5 · Quando a APR (Análise Preliminar de Risco) deve ser preenchida numa troca de molde?", 2,
                            "A) Só depois que a troca terminar",
                            "B) Apenas se acontecer um acidente",
                            "C) ANTES de iniciar a atividade, mapeando perigos, EPCs e EPIs obrigatórios",
                            "D) Não precisa se a troca durar menos de 5 minutos"),
                        Q("4/5 · Reduzindo o tempo parado de 285 s para 85 s, qual foi a melhoria alcançada?", 0,
                            "A) Queda de 200 s (-70,2%), superando com folga a meta de >= 30%",
                            "B) Queda de apenas 10%, abaixo da meta",
                            "C) O tempo parado aumentou",
                            "D) Nenhuma diferença no OEE"),
                        Q("5/5 · Na Troca de Molde real na oficina/injetora do SENAI, qual prática ajuda a reduzir tempo COM segurança?", 3,
                            "A) Desligar a trava de segurança NR-12 para ir mais rápido",
                            "B) Procurar ferramentas só depois de parar a máquina",
                            "C) Carregar o molde pesado sem proteção nem auxílio mecânico",
                            "D) Preparar kit de ferramentas e molde antes da parada, com APR e EPIs em dia")
                    }
                },

                // ======================== BLOCO 2 (E05–E08) ========================
                new EncounterLessonPlan
                {
                    EncNumber = 5, ScenarioKey = "B2_CONF", BlockLabel = "BLOCO 2 · ENCONTRO 05",
                    LessonTitle = "Conferência Documental OP × Lote PV-400 & RNC",
                    Slides = new[]
                    {
                        Sl("BLOCO 2 · ENCONTRO 05", "Peça Errada, Conjunto Perdido — Rastreabilidade",
                            "Um único lote errado na entrada pode contaminar um turno inteiro!",
                            "Iniciamos o Bloco 2 com foco total em Qualidade! Hoje você vai atuar na conferência de entrada da Fábrica PRAXIS: conferir se o código da peça, a quantidade e o lote físico batem exatamente com a Ordem de Produção do Atuador PV-400.",
                            "Rastreabilidade evita recall e garante qualidade ao cliente!",
                            "Conferir sempre: Código do Item, Lote/Validade, Quantidade e Integridade",
                            "Se houver divergência: segregar na Quarentena e abrir RNC!",
                            "EPI adicional hoje: Capacete + Colete Refletivo NR-11 (recebimento/cargas)"),
                        Sl("COMO ABRIR UMA RNC CLARA", "Registro de Não Conformidade (RNC) sem Culpar Pessoas",
                            "Descreva fatos objetivos: o que era esperado × o que chegou",
                            "Quando encontramos material divergente, nunca escondemos nem jogamos na linha. Segregamos o lote na Área de Quarentena com etiqueta vermelha e abrimos uma RNC descrevendo o fato objetivo, a quantidade afetada e a contenção imediata.",
                            "Fato objetivo -> Contenção na Quarentena -> Tratativa da causa!",
                            "Nunca misturar lote suspeito com lote aprovado",
                            "RNC registra: Lote, Divergência encontrada, Ação imediata de contenção",
                            "Visite o Lab. de Materiais (PA66/Metais) e a Sala de Qualidade!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Auditar os 6 Lotes PV-400 na Sala de Qualidade",
                            "Siga a seta verde até a Bancada de Conferência!",
                            "Após responder às 5 questões, vista seus EPIs NR-06 e NR-11 no Vestiário e siga a seta verde até a Sala de Qualidade. Classifique corretamente os 6 lotes entre Aprovar e Quarentena, depois devolva os EPIs, troque de roupa e clique em Salvar e Sair!",
                            "Resultado dos 6 lotes sincroniza automático no PRAXIS ERP (T06)!",
                            "1. Quiz 5Q -> Vestiário (Kit Básico + NR-11) -> Sala de Qualidade",
                            "2. Conferir 6/6 lotes OP × Físico (Aprovar × Quarentena)",
                            "3. Devolver EPIs -> Roupa civil -> Salvar e Sair -> redigir 2 RNCs no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual o objetivo principal da conferência documental OP × Lote físico na entrada?", 0,
                            "A) Garantir que peça, código, lote e quantidade estejam corretos antes de entrar na linha",
                            "B) Apenas carimbar papel sem olhar a caixa",
                            "C) Atrasar a entrega da transportadora",
                            "D) Substituir o teste elétrico final"),
                        Q("2/5 · Ao encontrar um lote com código errado ou embalagem danificada, qual ação é correta?", 1,
                            "A) Enviar direto para a linha e avisar depois",
                            "B) Segregar na Quarentena com identificação e abrir uma RNC",
                            "C) Misturar com as peças boas para disfarçar",
                            "D) Descartar no lixo comum"),
                        Q("3/5 · O que significa a sigla RNC na Gestão da Qualidade?", 2,
                            "A) Relatório de Nível de Combustível", "B) Rota de Navegação Central",
                            "C) Registro de Não Conformidade", "D) Regra de Normas Civis"),
                        Q("4/5 · Qual EPI específico (NR-11) reforça a segurança em áreas de recebimento e movimentação de cargas?", 0,
                            "A) Capacete de segurança + Colete refletivo", "B) Apenas luva de látex fina",
                            "C) Boné de tecido", "D) Nenhum EPI extra"),
                        Q("5/5 · Por que a rastreabilidade por número de lote é vital para o Atuador PV-400?", 3,
                            "A) Apenas por estética na etiqueta",
                            "B) Para dificultar o trabalho do almoxarifado",
                            "C) Não tem utilidade após a embalagem",
                            "D) Permite localizar rapidamente todas as peças afetadas caso surja um defeito")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 6, ScenarioKey = "B2_INSP", BlockLabel = "BLOCO 2 · ENCONTRO 06",
                    LessonTitle = "Inspeção Visual por Atributos, Amostra-Padrão & Quarentena",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 06 · INSPEÇÃO POR ATRIBUTOS", "Aprovado (OK) × Reprovado (NOK) sem Achismo",
                            "Critério objetivo protege o cliente e evita brigas no turno!",
                            "Hoje vamos dominar a Inspeção Visual por Atributos! Inspecionar por atributos significa classificar rapidamente cada peça como conforme ou não conforme usando critérios claros e visuais, sem depender da opinião pessoal de cada operador.",
                            "Sem Amostra-Padrão, um turno aprova o que o outro reprova!",
                            "Atributos comuns no PV-400: rebarba na carcaça, trinca, pino torto, gravação ilegível",
                            "Amostra-Padrão (Peça-Limite): referência física do máximo aceitável",
                            "Iluminação correta e bancada limpa são essenciais na inspeção!"),
                        Sl("QUARENTENA × RETRABALHO × REFUGO", "O Destino Correto de Cada Peça Não Conforme",
                            "Nunca deixe peça NOK sem etiqueta perto da linha de montagem!",
                            "Quando uma peça é reprovada na inspeção, ela segue para a Área de Quarentena identificada. Lá a Qualidade decide se a peça pode ser retrabalhada com segurança para recuperar o padrão, ou se deve ser descartada como refugo controlado.",
                            "Retrabalho custa tempo, energia e derruba a Qualidade (Q) do OEE!",
                            "Quarentena: isolamento temporário até decisão técnica",
                            "Retrabalho: correção padronizada + nova inspeção obrigatória",
                            "Refugo: descarte segregado quando não há recuperação segura"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Visitar Qualidade, Quarentena e Retrabalho + Falar com Helena",
                            "Siga a seta verde na Sala de Qualidade e Área de Retrabalho!",
                            "Após concluir as 5 perguntas aqui, vista o uniforme e os EPIs, siga a seta verde até a Sala de Qualidade, confira a Quarentena, converse com a Analista Helena sobre critérios objetivos de Amostra-Padrão e visite a Área de Retrabalho. Ao final, devolva os EPIs, troque de roupa e salve para o ERP!",
                            "Depois faremos triagem prática de peças na Oficina SENAI (T07)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Sala de Qualidade (Helena) -> Quarentena -> Área de Retrabalho",
                            "3. Fim de turno NR-06 -> Salvar e Sair -> Relatório T07 no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · O que é Inspeção por Atributos na linha de produção?", 0,
                            "A) Classificar peças em Conforme (OK) ou Não Conforme (NOK) com base em critérios claros",
                            "B) Adivinhar se o cliente vai gostar da peça",
                            "C) Apenas pesar o caminhão na balança",
                            "D) Trocar o molde da injetora"),
                        Q("2/5 · Para que serve uma Amostra-Padrão (Peça-Limite) na bancada de inspeção?", 1,
                            "A) Para enfeitar a mesa do supervisor",
                            "B) Para padronizar o julgamento visual entre todos os operadores e turnos",
                            "C) Para substituir o treinamento de segurança",
                            "D) Para aumentar o número de peças refugadas"),
                        Q("3/5 · Onde deve ficar uma peça reprovada (NOK) logo após ser detectada na bancada?", 2,
                            "A) No bolso do operador", "B) Misturada na caixa de peças boas",
                            "C) Na caixa vermelha / Área de Quarentena devidamente identificada", "D) No corredor de pedestres"),
                        Q("4/5 · Após uma peça passar por RETRABALHO, o que precisa acontecer antes de liberar ao cliente?", 0,
                            "A) Passar por nova inspeção completa confirmando que atende ao padrão",
                            "B) Ir direto ao caminhão sem conferir",
                            "C) Ser pintada de outra cor",
                            "D) Nada, retrabalho nunca falha"),
                        Q("5/5 · Qual impacto o aumento de peças NOK (refugo/retrabalho) causa no OEE?", 3,
                            "A) Aumenta a Qualidade (Q)", "B) Melhora a lucratividade",
                            "C) Não muda nada", "D) Derruba o pilar Qualidade (Q) e gera desperdício de Defeitos")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 7, ScenarioKey = "B2_CSI", BlockLabel = "BLOCO 2 · ENCONTRO 07",
                    LessonTitle = "CSI Chão de Fábrica — Ishikawa 6M & 5 Porquês",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 07 · CSI CHÃO DE FÁBRICA", "Investigar a Causa Raiz em vez de Apagar Incêndio",
                            "Se você só troca a peça quebrada sem achar a causa, o defeito volta!",
                            "Bem-vindo ao CSI Chão de Fábrica! Quando um defeito se repete na linha do PV-400, não adianta só retrabalhar a peça. Precisamos investigar como detetives industriais usando duas ferramentas famosas: o Diagrama de Ishikawa 6M e os 5 Porquês.",
                            "Atacar sintoma remedia hoje; atacar causa raiz resolve para sempre!",
                            "Ishikawa (Espinha de Peixe): organiza causas suspeitas nos 6M",
                            "5 Porquês: aprofunda a causa mais provável até chegar à raiz real",
                            "Dados + entrevistas no chão de fábrica = investigação sem achismo!"),
                        Sl("OS 6M DO DIAGRAMA DE ISHIKAWA", "Mão de Obra · Máquina · Método · Material · Medição · Meio Ambiente",
                            "Um mapa completo para não esquecer nenhuma pista!",
                            "Os 6M ajudam a equipe a enxergar tudo: Método olha o procedimento; Máquina olha desgaste e ajuste; Material olha a matéria-prima; Mão de Obra olha treinamento; Medição olha calibração dos instrumentos; e Meio Ambiente olha calor, poeira e iluminação.",
                            "Combine 6M + 5 Porquês para montar seu Dossiê CSI no ERP!",
                            "Método (POP) · Máquina (ajuste/manutenção) · Material (resina PA66)",
                            "Mão de Obra (treinamento) · Medição (calibrado?) · Meio Ambiente (poeira/luz)",
                            "Sempre validar as hipóteses ouvindo quem opera o processo!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Coletar Pistas com Roberto, Helena e Carlos + Analytics [O]",
                            "Entreviste as chefias guiado pela seta verde!",
                            "Depois das 5 perguntas, equipe os EPIs no Vestiário, abra o Analytics na tecla O para checar os refugos e siga a seta verde entrevistando Roberto no DDS, Helena na Qualidade e Carlos na Produção para montar o Dossiê CSI no ERP. Ao sair, devolva os EPIs, troque de roupa e salve!",
                            "Com as pistas do 3D você preenche Ishikawa 6M + 5 Porquês no T08!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Conferir refugos [O] -> entrevistar Roberto, Helena e Carlos",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> Dossiê CSI no ERP (T08)")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é o objetivo do Diagrama de Ishikawa (Espinha de Peixe / 6M)?", 1,
                            "A) Calcular o peso dos paletes no Galpão 2",
                            "B) Organizar de forma estruturada as possíveis causas de um problema nos 6M",
                            "C) Substituir o uso de óculos de proteção",
                            "D) Cronometrar o horário de almoço"),
                        Q("2/5 · Quais são os 6M tradicionais do Diagrama de Ishikawa?", 0,
                            "A) Método, Máquina, Material, Mão de Obra, Medição e Meio Ambiente",
                            "B) Música, Moda, Mapa, Mesa, Moto e Muro",
                            "C) Molde, Motor, Minuto, Metro, Multa e Meta",
                            "D) Apenas Máquina e Mão de Obra"),
                        Q("3/5 · Para que serve a técnica dos '5 Porquês' após levantar suspeitas no Ishikawa?", 2,
                            "A) Para fazer cinco perguntas aleatórias ao cliente",
                            "B) Para descobrir quem demitir",
                            "C) Para aprofundar uma causa até chegar na causa raiz real do problema",
                            "D) Para aumentar o número de reuniões"),
                        Q("4/5 · Um paquímetro descalibrado gerando leitura falsa de peça entra em qual 'M' do Ishikawa?", 3,
                            "A) Meio Ambiente", "B) Material", "C) Método", "D) Medição"),
                        Q("5/5 · Por que ouvir operadores e líderes no chão de fábrica (Gemba) é vital no CSI industrial?", 0,
                            "A) Porque quem opera o posto diariamente vê sintomas reais que não aparecem no escritório",
                            "B) Porque não existe nenhum dado no sistema",
                            "C) Apenas para perder tempo",
                            "D) Para evitar usar o Diagrama de Ishikawa")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 8, ScenarioKey = "B2_POKAYOKE", BlockLabel = "BLOCO 2 · ENCONTRO 08",
                    LessonTitle = "Dispositivos Poka-Yoke & Gestão Visual",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 08 · POKA-YOKE (À PROVA DE ERROS)", "Prevenir o Erro Antes que Ele Vire Defeito!",
                            "Todo ser humano erra — bons processos impedem que o erro passe!",
                            "Fechando o Bloco 2, hoje vamos aprender Poka-Yoke, uma expressão japonesa que significa dispositivo à prova de erros! Um bom Poka-Yoke torna impossível montar uma peça invertida, ou detecta o erro imediatamente e trava a passagem antes que chegue ao cliente.",
                            "Exemplo do dia a dia: conector USB-C ou tomada de 3 pinos!",
                            "Poka-Yoke de Prevenção: bloqueia fisicamente a montagem errada (gabarito/pino)",
                            "Poka-Yoke de Detecção: sensor óptico identifica peça NOK e desvia na calha",
                            "Meta de hoje na Fase 2 / Qualidade: 0% de escape de peças defeituosas!"),
                        Sl("SEGURANÇA NR-12 + 3 CAMADAS POKA-YOKE", "Luvas Anticorte NR-12 e Proteção de Máquinas",
                            "Testar sensores e gabaritos exige proteção para as mãos!",
                            "Ao calibrar gabaritos mecânicos, sensores ópticos e o desviador automático da Fase 2, além do Kit Básico vamos retirar as Luvas Anticorte NR-12 no Dispenser de EPIs. Lembre: Poka-Yoke e Gestão Visual trabalham juntos para deixar o certo fácil e o errado impossível.",
                            "Gestão Visual: cores, gabaritos e alertas que qualquer pessoa entende em 3s!",
                            "EPI adicional obrigatório hoje: Luvas Anticorte Kevlar (NR-12 · CA 35412)",
                            "3 Camadas na Bancada Poka-Yoke: Gabarito + Sensor Óptico + Travamento",
                            "Na oficina/sala SENAI: vocês criarão um protótipo físico de Poka-Yoke!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Validar Poka-Yoke (0% Escape) + Testar Desviador NOK",
                            "Siga a seta verde até a Bancada Poka-Yoke!",
                            "Conclua as 5 perguntas aqui no tablet, retire o Kit Básico e as Luvas NR-12 no Vestiário, siga a seta verde até a Bancada Poka-Yoke na Sala de Qualidade para alcançar 0% de escape e observe o desviador na Fase 2. Ao finalizar, devolva os EPIs, troque de roupa e salve para o ERP!",
                            "Fechamento do Bloco 2: complete 100 pontos no PRAXIS ERP (T09)!",
                            "1. Quiz 5Q -> Vestiário (Kit Básico + Luvas NR-12)",
                            "2. Validar Bancada Poka-Yoke (0% escape) + testar desviador Fase 2",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> Fechamento Bloco 2 no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · O que significa o termo japonês Poka-Yoke na indústria?", 0,
                            "A) Dispositivo ou método à prova de erros humanos",
                            "B) Empilhadeira elétrica de corredor estreito",
                            "C) Planilha de custos financeiros",
                            "D) Uniforme antichama"),
                        Q("2/5 · Um gabarito com pino-guia que impede encaixar a tampa do PV-400 ao contrário é um Poka-Yoke de:", 1,
                            "A) Retrabalho tardio", "B) Prevenção (impede que o erro aconteça)",
                            "C) Estoque excessivo", "D) Transporte externo"),
                        Q("3/5 · O sensor óptico da Fase 2 que detecta rebarba e joga a peça na calha vermelha atua por:", 2,
                            "A) Achismo visual", "B) Superprodução",
                            "C) Detecção e segregação automática antes de avançar", "D) Parada manual no fim do mês"),
                        Q("4/5 · Qual EPI específico é recomendado ao manusear gabaritos metálicos e peças com rebarba (NR-12)?", 0,
                            "A) Luvas Anticorte Kevlar (CA válido)", "B) Respirador químico",
                            "C) Luva de lã doméstica", "D) Nenhum EPI nas mãos"),
                        Q("5/5 · Por que a Gestão Visual complementa o Poka-Yoke no chão de fábrica?", 3,
                            "A) Porque deixa a fábrica colorida sem função",
                            "B) Porque substitui todas as máquinas",
                            "C) Só serve para visitantes",
                            "D) Permite identificar em segundos se a condição está normal (verde) ou anormal (vermelha)")
                    }
                },

                // ======================== BLOCO 3 (E09–E10) ========================
                new EncounterLessonPlan
                {
                    EncNumber = 9, ScenarioKey = "B3_ERGO", BlockLabel = "BLOCO 3 · ENCONTRO 09",
                    LessonTitle = "Ergonomia NR-11/NR-17 & Passagem de Turno CNV",
                    Slides = new[]
                    {
                        Sl("BLOCO 3 · ENCONTRO 09", "O Abastecedor Está no Limite — Ergonomia NR-17",
                            "Adaptar o trabalho ao ser humano, nunca forçar o corpo ao limite!",
                            "Começamos o Bloco 3 olhando para quem faz a fábrica acontecer: as pessoas! Pela NR-17 de Ergonomia e NR-11 de movimentação de cargas, precisamos ajustar a altura da bancada, eliminar torções de coluna, limitar peso manual e usar carrinhos ergonômicos.",
                            "Ergonomia reduz fadiga, evita afastamentos e eleva a Performance (P)!",
                            "Altura ideal de bancada em pé: 90 a 102 cm (cotovelos confortáveis)",
                            "Peso manual seguro por caixa: <= 20 kg + uso de carrinho empurrável",
                            "Orçamento do projeto ergonômico hoje na Fase 2: teto de R$ 3.500!"),
                        Sl("COMUNICAÇÃO NÃO VIOLENTA (CNV)", "Passagem de Turno Clara, Respeitosa e Sem Ruídos",
                            "4 passos da CNV: Observação · Sentimento · Necessidade · Pedido",
                            "Na troca de turno, acusar colegas gera conflito e esconde problemas. Com a Comunicação Não Violenta, relatamos fatos observados sem julgamento, explicamos o impacto na segurança ou no ritmo e fazemos um pedido claro e combinável com a equipe.",
                            "Respeito na passagem de turno protege o time e evita retrabalho!",
                            "1. Observação (fato sem acusação) -> 2. Sentimento / Impacto",
                            "3. Necessidade (segurança/fluxo) -> 4. Pedido claro e objetivo",
                            "Converse com o Líder Roberto na Sala DDS/Kaizen para praticar CNV!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Adequar Estação NR-17 na Fase 2 + Carrinho + DDS com Roberto",
                            "Siga a seta verde até a Estação Ergonômica da Fase 2!",
                            "Responda às 5 questões aqui, vista o uniforme e os EPIs no Vestiário, ajuste a estação NR-17 na Fase 2 respeitando o teto de 3.500 reais, experimente empurrar um carrinho ergonômico e passe na Sala DDS para alinhar a passagem de turno com Roberto. Ao sair, devolva os EPIs, troque de roupa e salve!",
                            "Adequação NR-17 sincroniza automático no PRAXIS ERP (T10)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Estação NR-17 Fase 2 (90-102 cm, <= 20 kg, <= R$ 3.500) + Carrinho [E]",
                            "3. Sala DDS (Roberto · CNV) -> Encerrar turno NR-06 -> Salvar e Sair")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é o princípio central da NR-17 (Ergonomia)?", 0,
                            "A) Adaptar as condições de trabalho às características psicofisiológicas dos trabalhadores",
                            "B) Obrigar o trabalhador a se adaptar a bancadas muito baixas",
                            "C) Aumentar o peso carregado manualmente",
                            "D) Eliminar todas as pausas do turno"),
                        Q("2/5 · Para trabalho leve de montagem em pé (Fase 2), qual faixa de altura de bancada é mais ergonômica?", 1,
                            "A) 45 a 55 cm (abaixo do joelho)", "B) 90 a 102 cm (próxima à altura dos cotovelos)",
                            "C) 160 cm (acima dos ombros)", "D) Direto no chão"),
                        Q("3/5 · Ao transportar caixas repetitivas entre setores, qual medida atende melhor à NR-11 e NR-17?", 2,
                            "A) Carregar 40 kg de uma vez correndo",
                            "B) Girar o tronco bruscamente com a coluna curvada",
                            "C) Manter carga <= 20 kg e usar carrinhos/transpaleteiras ergonômicas",
                            "D) Arremessar as caixas para o colega"),
                        Q("4/5 · Quais são os 4 passos da Comunicação Não Violenta (CNV) na passagem de turno?", 0,
                            "A) Observação, Sentimento, Necessidade e Pedido claro",
                            "B) Acusação, Grito, Ameaça e Punição",
                            "C) Silêncio, Fuga, Ironia e Reclamação",
                            "D) Apenas escrever um bilhete sem assinar"),
                        Q("5/5 · Por que investir em ergonomia também melhora os resultados produtivos da fábrica?", 3,
                            "A) Não traz nenhum ganho para a produção",
                            "B) Só serve para passar em visita externa",
                            "C) Faz a linha parar mais vezes",
                            "D) Reduz fadiga, erros e afastamentos, mantendo ritmo estável e mais qualidade")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 10, ScenarioKey = "S5A_LOTO", BlockLabel = "BLOCO 3 · ENCONTRO 10",
                    LessonTitle = "Bloqueio LOTO 380V (NR-10) & Júri Ético Industrial",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 10 · LOTO 380V (NR-10)", "Bloqueio e Etiquetagem Salvam Vidas na Manutenção!",
                            "Energia zero verificada antes de qualquer intervenção elétrica!",
                            "Hoje tratamos de um dos procedimentos mais críticos de toda a indústria: LOTO — Lockout e Tagout, ou Bloqueio e Etiquetagem conforme a NR-10! Nunca se intervém em painel 380 Volts ou máquina energizada confiando apenas em 'desligar o botão'.",
                            "Um cadeado individual + etiqueta nominal + teste de energia zero!",
                            "Passo 1: Desligar chave geral/disjuntor | Passo 2: Trancar com cadeado LOTO",
                            "Passo 3: Fixar etiqueta com nome/horário | Passo 4: Testar Energia Zero!",
                            "EPI adicional obrigatório hoje: Luvas Isolantes NR-10 (CA 28910)!"),
                        Sl("ÉTICA, COMPLIANCE E RECUSA SEGURA", "Quando a Pressão por Meta Enfrenta a Segurança (Júri Ético)",
                            "Direito de recusa (NR-01): ninguém deve agir sob risco grave iminente!",
                            "Na segunda parte da aula faremos um Júri Ético Industrial: o que fazer quando alguém pressiona para religar uma máquina sem LOTO ou sem EPI para 'bater a meta'? A resposta ética e legal da NR-01 é firme: segurança e integridade não são negociáveis.",
                            "Na Subestação Externa 380V (fundos): acesse pela Porta de Serviço Oeste!",
                            "Somente quem colocou o próprio cadeado LOTO pode retirá-lo",
                            "Direito de recusa protege o aprendiz diante de risco grave e iminente",
                            "Converse com a Eng. Fernanda para embasar a Ata do Júri Ético!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Luvas NR-10 -> PCM -> Porta Oeste -> LOTO na Subestação 380V",
                            "A seta verde te guia até a Subestação Externa nos fundos!",
                            "Após acertar as 5 questões, vista uniforme, Kit Básico e Luvas Isolantes NR-10 no Dispenser, confira o PCM na Manutenção, saia pela Porta de Serviço Oeste até a Subestação Externa 380 Volts e conclua os 4 passos LOTO. Depois retorne, devolva os EPIs, troque de roupa e salve para o ERP!",
                            "Os 4 passos LOTO sincronizam direto no PRAXIS ERP (T11)!",
                            "1. Quiz 5Q -> Vestiário (Kit Básico + Luvas Isolantes NR-10)",
                            "2. Manutenção (PCM) -> Porta Oeste -> Subestação 380V (4 passos LOTO)",
                            "3. Consultar Eng. Fernanda -> Devolver EPIs -> Roupa civil -> Salvar e Sair")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · O que significa o procedimento LOTO (Lockout / Tagout) na indústria?", 0,
                            "A) Bloqueio físico com cadeado e etiquetagem da fonte de energia antes da manutenção",
                            "B) Sorteio de metas de produção",
                            "C) Etiqueta de preço na expedição",
                            "D) Apenas avisar de boca para ninguém ligar o botão"),
                        Q("2/5 · Qual é a sequência segura dos 4 passos essenciais do LOTO em um painel 380V?", 1,
                            "A) Abrir o painel ligado -> mexer rápido -> colocar cadeado depois",
                            "B) Desligar fonte -> travar com cadeado -> etiquetar -> testar Energia Zero",
                            "C) Colocar etiqueta -> desligar só a luz -> testar com a mão",
                            "D) Pedir para um colega vigiar o botão"),
                        Q("3/5 · Quem tem autorização para retirar o cadeado LOTO de um disjuntor?", 2,
                            "A) Qualquer pessoa que precise ligar a máquina rápido",
                            "B) O motorista da empilhadeira",
                            "C) Exclusivamente o profissional que instalou aquele cadeado (após liberar a área)",
                            "D) Ninguém, o cadeado fica lá para sempre"),
                        Q("4/5 · Qual EPI específico (NR-10) é obrigatório em atividades na Subestação 380V?", 0,
                            "A) Luvas Isolantes de Borracha (NR-10 · CA válido)",
                            "B) Luva de algodão simples",
                            "C) Apenas protetor solar",
                            "D) Boné promocional"),
                        Q("5/5 · Diante de pressão para burlar LOTO sob risco grave e iminente, o que garante a NR-01?", 3,
                            "A) Obrigação de obedecer sem questionar",
                            "B) Trabalhar correndo para acabar logo",
                            "C) Desligar as câmeras do setor",
                            "D) O Direito de Recusa: interromper a tarefa e comunicar imediatamente a liderança/SST")
                    }
                },

                // ======================== BLOCO 4 (E11–E14) ========================
                new EncounterLessonPlan
                {
                    EncNumber = 11, ScenarioKey = "B4_KANBAN", BlockLabel = "BLOCO 4 · ENCONTRO 11",
                    LessonTitle = "Fábrica Puxada — Kanban, FIFO, Milk Run & NR-11",
                    Slides = new[]
                    {
                        Sl("BLOCO 4 · ENCONTRO 11", "Estoque no Escuro — Produção Empurrada × Puxada",
                            "Produzir só o que o cliente puxa reduz estoque e acelera entregas!",
                            "Bem-vindo ao Bloco 4! Na produção empurrada, a fábrica faz pilhas gigantes de peças sem saber se a próxima etapa precisa. Já na produção puxada, usamos Kanban, FIFO e Milk Run para abastecer na hora certa, na quantidade exata, sem ruptura nem excesso!",
                            "Lei de Little: menos WIP (peças paradas) = menor Lead Time de entrega!",
                            "KANBAN: cartão/sinal visual que autoriza produzir ou repor só o consumido",
                            "FIFO (PEPS): Primeiro que Entra é o Primeiro que Sai (evita material velho)",
                            "MILK RUN: rota programada (AGV/carrinho) abastecendo os supermercados"),
                        Sl("LOGÍSTICA SEGURA NO GALPÃO 2 (NR-11)", "Empilhadeira, AGV e Capacete + Colete Refletivo",
                            "No Centro Logístico, visibilidade e distância segura salvam vidas!",
                            "Hoje vamos atravessar para o Galpão 2 de Logística Integrada. Para entrar em área de porta-paletes e empilhadeiras, retire Capacete e Colete Refletivo NR-11 no Dispenser! Calibre o painel Kanban/FIFO e observe no OEE o impacto da redução de estoque intermediário.",
                            "Zero rupturas + estoque controlado = fluxo contínuo puxado!",
                            "EPI adicional obrigatório: Capacete + Colete Refletivo NR-11",
                            "Respeitar sempre faixas verdes de pedestres e área de empilhadeiras",
                            "Calibrar o Supermercado Kanban/FIFO no Galpão 2 (0 rupturas!)"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Calibrar Kanban/FIFO no Galpão 2 + Conferir Lei de Little [O]",
                            "Siga a seta verde atravessando para o Galpão 2!",
                            "Conclua as 5 questões aqui, vista uniforme, Kit Básico e NR-11 no Vestiário, siga a seta verde até a estação Kanban/FIFO no Galpão 2 para zerar rupturas, confira o ganho de Lead Time no Analytics O e encerre o turno devolvendo EPIs, trocando de roupa e salvando para o ERP!",
                            "Calibração Kanban sincroniza automático no PRAXIS ERP (T12)!",
                            "1. Quiz 5Q -> Vestiário (Kit Básico + Capacete/Colete NR-11)",
                            "2. Galpão 2 -> Estação Kanban/FIFO/Milk Run (0 rupturas)",
                            "3. Ver Lei de Little [O] -> Devolver EPIs -> Roupa civil -> Salvar e Sair")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é a função principal de um cartão ou sinal KANBAN no chão de fábrica?", 0,
                            "A) Autorizar a reposição ou produção somente do que foi realmente consumido (fluxo puxado)",
                            "B) Encher o galpão com o máximo de peças possível",
                            "C) Substituir o código de barras do cliente",
                            "D) Controlar o ponto eletrônico"),
                        Q("2/5 · O que significa a regra logística FIFO (ou PEPS)?", 1,
                            "A) Último a entrar sai primeiro",
                            "B) Primeiro que Entra é o Primeiro que Sai, evitando envelhecimento e vencimento de lotes",
                            "C) Guardar peças sem etiqueta",
                            "D) Deixar caixas no corredor"),
                        Q("3/5 · O que é uma rota MILK RUN no abastecimento interno de linhas?", 2,
                            "A) Entregar apenas leite no refeitório",
                            "B) Cada operador abandonar sua máquina para buscar 1 parafuso",
                            "C) Rota periódica padronizada (carrinho/AGV) recolhendo vazios e repondo vários postos de uma vez",
                            "D) Acelerar a empilhadeira sem buzinar"),
                        Q("4/5 · Pela Lei de Little (Lead Time = WIP ÷ Taxa de Saída), reduzir excesso de WIP faz o Lead Time:", 0,
                            "A) Diminuir — o pedido atravessa a fábrica mais rápido!",
                            "B) Aumentar muito", "C) Ficar igual sempre", "D) Sumir da contabilidade"),
                        Q("5/5 · Qual EPI NR-11 aumenta a visibilidade e proteção no Galpão 2 com empilhadeiras?", 3,
                            "A) Apenas luva química", "B) Somente protetor auricular",
                            "C) Nenhum além do uniforme", "D) Capacete de segurança + Colete refletivo")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 12, ScenarioKey = "B4_SMED", BlockLabel = "BLOCO 4 · ENCONTRO 12",
                    LessonTitle = "Troca Rápida de Ferramentas (SMED <= 55 s) & PA66",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 12 · TROCA RÁPIDA (SMED)", "O Segredo do Pit-Stop da Fórmula 1 na Indústria!",
                            "Separar o que dá para fazer com a máquina RODANDO vs. PARADA!",
                            "Você já viu um pit-stop da Fórmula 1 trocar quatro pneus em menos de 3 segundos? Na indústria essa técnica se chama SMED — Troca Rápida de Ferramentas! O segredo é separar o Setup Externo, feito com a máquina ainda produzindo, do Setup Interno, feito com a máquina parada.",
                            "Meta de hoje na Injetora PA66: derrubar setup de 150 s para <= 55 s!",
                            "Setup INTERNO: só pode ser feito com a máquina PARADA (trocar o molde)",
                            "Setup EXTERNO: preparar ferramentas, carrinho e molde ANTES de parar!",
                            "Engates rápidos + padronização cortam o tempo parado pela metade!"),
                        Sl("SEGURANÇA NR-12 NA INJETORA & FERRAMENTARIA", "Velocidade Nunca Pode Comprometer a Segurança!",
                            "Luvas Anticorte NR-12 + Talha + Trava de Porta Intertravada!",
                            "Na troca rápida da Injetora de Polímeros PA66, lembre sempre da regra de ouro: agilidade vem de organização e preparo prévio, jamais de burlar travas NR-12! Retire as Luvas Anticorte NR-12 no Dispenser e visite a Ferramentaria e a Central de Polímeros.",
                            "Menos tempo de setup = lotes menores, menos estoque e OEE mais alto!",
                            "EPI adicional obrigatório: Luvas Anticorte NR-12 (CA 35412)",
                            "Usar talha para içar o molde e nunca improvisar alavancas",
                            "Conferir temperatura e secagem da resina PA66 antes de injetar"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Aplicar SMED (<= 55 s) na Fase 1 + Visitar Ferramentaria",
                            "Siga a seta verde até a Injetora PA66 / Estação SMED!",
                            "Após as 5 questões aqui no tablet, vista uniforme, Kit Básico e Luvas NR-12, siga a seta verde até a Estação SMED / Injetora PA66 para reduzir a troca para até 55 segundos com segurança NR-12, passe na Ferramentaria e ao encerrar devolva os EPIs, troque de roupa e salve para o ERP!",
                            "Seu novo tempo SMED sincroniza direto no PRAXIS ERP (T13)!",
                            "1. Quiz 5Q -> Vestiário (Kit Básico + Luvas Anticorte NR-12)",
                            "2. Estação SMED / Injetora PA66 (150 s -> <= 55 s com NR-12)",
                            "3. Ferramentaria / Polímeros -> Fim de turno NR-06 -> Salvar e Sair")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é a diferença principal entre Setup INTERNO e Setup EXTERNO no método SMED?", 0,
                            "A) Interno exige a máquina PARADA; Externo pode ser preparado com a máquina ainda RODANDO",
                            "B) Interno acontece dentro do Galpão 1 e Externo no estacionamento",
                            "C) Setup Externo significa terceirizar a manutenção",
                            "D) Não há diferença entre os dois"),
                        Q("2/5 · Buscar chaves, pré-aquecer o molde e posicionar o carrinho ANTES de desligar a injetora é:", 1,
                            "A) Desperdício de espera", "B) Converter tarefas para Setup Externo (ganho direto de tempo!)",
                            "C) Violação da NR-12", "D) Retrabalho de qualidade"),
                        Q("3/5 · O que acontece com a fábrica quando o tempo de setup cai de 150 s para <= 55 s?", 2,
                            "A) A máquina produz menos peças por dia",
                            "B) O estoque parado aumenta",
                            "C) Sobe a Disponibilidade (D) do OEE e permite atender lotes menores com agilidade",
                            "D) Aumenta o risco de defeito"),
                        Q("4/5 · Qual prática é PROIBIDA durante uma troca rápida de molde na Injetora PA66?", 3,
                            "A) Usar engates rápidos padronizados",
                            "B) Deixar o kit de ferramentas organizado num carrinho perto da máquina",
                            "C) Utilizar Luvas Anticorte NR-12 e talha",
                            "D) Desativar ou burlar a trava de segurança NR-12 para ganhar segundos"),
                        Q("5/5 · Por que a Central de Polímeros precisa controlar a secagem/umidade da resina PA66?", 0,
                            "A) Porque umidade excessiva na PA66 causa bolhas, manchas e peças frágeis (NOK)",
                            "B) Apenas para deixar o grão mais pesado",
                            "C) Para mudar a cor da máquina",
                            "D) Não interfere em nada na injeção")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 13, ScenarioKey = "B4_RESIDUOS", BlockLabel = "BLOCO 4 · ENCONTRO 13",
                    LessonTitle = "Resíduos CONAMA 275 / NR-25 & Rádio da Fábrica",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 13 · MEIO AMBIENTE INDUSTRIAL", "Resolução CONAMA 275, NR-25 e Logística Reversa",
                            "Sustentabilidade e descarte correto protegem a comunidade e a empresa!",
                            "Hoje nossa missão é ambiental! Pela Resolução CONAMA 275 e pela NR-25 de resíduos industriais, cada tipo de resíduo tem sua cor de coletor obrigatória. E atenção especial aos resíduos perigosos Classe I, como estopas com óleo e solventes, que exigem dique de contenção!",
                            "Misturar óleo ou solvente no lixo comum é crime ambiental!",
                            "AZUL: Papel | VERMELHO: Plástico | VERDE: Vidro | AMARELO: Metal",
                            "LARANJA: Perigoso (Classe I — óleo, solvente, bateria -> Dique!)",
                            "Logística Reversa: caixas KLT retornáveis eliminam papelão descartável!"),
                        Sl("SEGURANÇA QUÍMICA + RÁDIO DA FÁBRICA", "Respirador PFF2 + Luva Química (CA 38944) e Conscientização",
                            "Manusear resíduos perigosos exige proteção respiratória e química!",
                            "Para atuar na Central de Resíduos no Galpão 2, retire no Dispenser o Respirador PFF2 e a Luva Química! E depois no ERP, sua equipe vai criar um roteiro criativo para a Rádio da Fábrica conscientizando todos os turnos sobre coleta seletiva e NR-25.",
                            "Comunicação criativa engaja toda a fábrica na coleta seletiva!",
                            "EPI adicional obrigatório hoje: Respirador PFF2 + Luva Química (CA 38944)",
                            "Conferir Dique de Contenção contra vazamento de óleos/químicos",
                            "6/6 coletores CONAMA validados + Logística Reversa KLT!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Validar Central Ambiental CONAMA 275 no Galpão 2",
                            "Siga a seta verde até a Central de Resíduos no Galpão 2!",
                            "Responda às 5 perguntas aqui, retire Kit Básico mais Respirador PFF2 e Luva Química no Vestiário, siga a seta verde até a Central Ambiental no Galpão 2 para validar os 6 coletores, o dique Classe I e a logística reversa KLT. Ao terminar, devolva os EPIs, troque de roupa e salve!",
                            "Auditoria CONAMA sincroniza automático no PRAXIS ERP (T14)!",
                            "1. Quiz 5Q -> Vestiário (Kit Básico + PFF2 + Luva Química)",
                            "2. Central Ambiental (Galpão 2) -> validar 6/6 coletores + Dique + KLT",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> Roteiro da Rádio no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Na Resolução CONAMA 275, qual cor de coletor identifica Resíduos PERIGOSOS (Classe I, como estopa com óleo)?", 2,
                            "A) Azul", "B) Verde", "C) Laranja", "D) Marrom"),
                        Q("2/5 · Qual a correspondência CORRETA da coleta seletiva CONAMA 275?", 0,
                            "A) Azul = Papel · Vermelho = Plástico · Amarelo = Metal · Verde = Vidro",
                            "B) Azul = Metal · Vermelho = Vidro · Amarelo = Papel",
                            "C) Verde = Resíduo químico · Laranja = Papel limpo",
                            "D) Todas as cores servem para qualquer lixo"),
                        Q("3/5 · Para que serve o Dique de Contenção sob tambores de óleo e solvente (NR-25)?", 1,
                            "A) Apenas para elevar a altura do tambor",
                            "B) Para reter eventuais vazamentos impedindo contaminação do piso, solo e rede pluvial",
                            "C) Para misturar óleo com água da chuva",
                            "D) Para armazenar peças prontas"),
                        Q("4/5 · Como a Logística Reversa de caixas KLT plásticas retornáveis ajuda a sustentabilidade?", 0,
                            "A) Elimina o descarte diário de centenas de caixas de papelão reutilizando a embalagem",
                            "B) Aumenta o volume de lixo industrial",
                            "C) Obriga jogar fora a caixa após cada uso",
                            "D) Não traz nenhum benefício ambiental"),
                        Q("5/5 · Qual EPI específico é obrigatório ao manusear resíduos químicos/óleos na Central Ambiental?", 3,
                            "A) Apenas boné", "B) Luva de tecido comum",
                            "C) Somente colete refletivo", "D) Respirador PFF2 + Luva Química impermeável (CA válido)")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 14, ScenarioKey = "B4_FECHAMENTO", BlockLabel = "BLOCO 4 · ENCONTRO 14",
                    LessonTitle = "Mezanino Adm (PCP/Fin/Mkt), SIPOC, Orçamento & 5W2H",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 14 · VISÃO SISTÊMICA DA EMPRESA", "Do Chão de Fábrica ao Mezanino Administrativo!",
                            "Produção, PCP, Financeiro e Marketing trabalham conectados!",
                            "Para fechar o Bloco 4, hoje você vai subir a escada do Mezanino no 2º andar! Vamos entender como o chão de fábrica se conecta ao PCP que planeja as ordens, ao Financeiro que aprova o orçamento de melhorias e ao Marketing que garante o prazo ao cliente final do PV-400.",
                            "Uma melhoria só sai do papel quando é segura, viável e tem plano 5W2H!",
                            "PCP (Helena): transforma pedidos em Ordens de Produção e monitora OEE",
                            "Financeiro (Patrícia): avalia retorno (Payback) dentro do teto de R$ 5.000",
                            "Marketing (Lucas): mede satisfação e prazo de entrega do Atuador PV-400"),
                        Sl("SIPOC + PLANO DE AÇÃO 5W2H", "Mapear o Processo Inteiro e Tirar a Ideia do Papel",
                            "Quem faz o quê, até quando, onde, por quê e quanto custa!",
                            "Usaremos duas ferramentas de ouro da gestão: o SIPOC, que mapeia Fornecedores, Entradas, Processo, Saídas e Clientes em uma visão única; e o 5W2H, que garante que cada ação tenha responsável, prazo e orçamento definido, respeitando o teto de 5.000 reais.",
                            "Sem dono e sem prazo, um plano de melhoria vira só desejo!",
                            "SIPOC: Supplier · Input · Process · Output · Customer",
                            "5W2H: O quê · Por quê · Onde · Quando · Quem · Como · Quanto custa",
                            "Priorizar investimentos dentro do orçamento de R$ 5.000 (Fechamento B4)!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Subir ao Mezanino 2º Andar e Alinhar com Helena, Patrícia e Lucas",
                            "Siga a seta verde subindo a escada do Mezanino!",
                            "Após responder às 5 questões, vista uniforme e Kit Básico no Vestiário, suba ao Mezanino seguindo a seta verde e converse com Helena no PCP, Patrícia no Financeiro e Lucas no Marketing. Depois desça, devolva os EPIs, troque de roupa e salve para montar seu SIPOC e 5W2H no ERP!",
                            "Fechamento do Bloco 4: complete 100 pontos no PRAXIS ERP (T15)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Subir ao Mezanino -> consultar Helena (PCP), Patrícia (Fin.) e Lucas (Mkt)",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> SIPOC + 5W2H no ERP (T15)")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · O que representa a sigla SIPOC na gestão de processos?", 0,
                            "A) Fornecedores, Entradas, Processo, Saídas e Clientes (visão ponta a ponta)",
                            "B) Apenas uma marca de empilhadeira",
                            "C) Um tipo de luva isolante",
                            "D) Uma fórmula de velocidade do motor"),
                        Q("2/5 · No Plano de Ação 5W2H, o 'How Much' (Quanto custa) serve para:", 1,
                            "A) Decorar o nome da empresa",
                            "B) Garantir viabilidade financeira e respeitar o orçamento aprovado (ex.: R$ 5.000)",
                            "C) Substituir o responsável pela tarefa",
                            "D) Dispensar o prazo de entrega"),
                        Q("3/5 · Por que PCP, Financeiro e Marketing precisam estar alinhados com a Produção?", 2,
                            "A) Não precisam, cada setor trabalha isolado",
                            "B) Apenas para organizar festas de fim de ano",
                            "C) Porque atrasos, paradas e custos na linha afetam caixa, prazos e satisfação do cliente",
                            "D) Só para assinar listas de presença"),
                        Q("4/5 · O que torna uma ação de 5W2H realmente executável na prática?", 0,
                            "A) Ter responsável definido (Quem), prazo claro (Quando), método (Como) e custo (Quanto)",
                            "B) Escrever apenas 'melhorar a fábrica em breve'",
                            "C) Deixar sem responsável para toda a equipe tentar lembrar",
                            "D) Ignorar o custo das peças"),
                        Q("5/5 · No Mezanino da Fábrica PRAXIS, qual setor analisa o retorno financeiro (Payback) de uma melhoria?", 3,
                            "A) Portaria externa", "B) Vestiário", "C) Central de Resíduos", "D) Financeiro / Contabilidade (Patrícia)")
                    }
                },

                // ======================== BLOCO 5 (E15–E20) ========================
                new EncounterLessonPlan
                {
                    EncNumber = 15, ScenarioKey = "B5_SMART40", BlockLabel = "BLOCO 5 · ENCONTRO 15",
                    LessonTitle = "Lab. Smart 4.0 — Sensores, CLP, PDCA & LGPD",
                    Slides = new[]
                    {
                        Sl("BLOCO 5 · ENCONTRO 15", "Fábrica 4.0 — Sensores, CLP e Telemetria ao Vivo",
                            "Como sensores transformam o chão de fábrica em dados em tempo real!",
                            "Bem-vindo ao Bloco 5 — Indústria 4.0! Hoje você vai explorar a Sala de Instrumentação e o Lab. Smart 4.0 para entender como sensores indutivos, ópticos e capacitivos enviam sinais ao CLP e aos painéis SCADA em tempo real.",
                            "Sem calibração correta, um sensor mente e para a fábrica inteira!",
                            "Sensor Indutivo: detecta metais | Óptico: detecta presença/luz | Capacitivo: líquidos/plásticos",
                            "CLP (Controlador Lógico Programável): o 'cérebro' que comanda atuadores e esteiras",
                            "PDCA (Plan-Do-Check-Act): girar melhorias contínuas com base em dados reais!"),
                        Sl("ÉTICA DIGITAL & LGPD NA INDÚSTRIA 4.0", "Dados de Máquinas são Públicos na Planta; Dados Pessoais são Protegidos!",
                            "Usar códigos de equipe (Aprendiz_01) protege a privacidade!",
                            "Na Indústria 4.0 coletamos milhares de dados por minuto. Pela LGPD — Lei Geral de Proteção de Dados — devemos registrar telemetria de máquinas e processos, jamais expor CPF, telefone ou dados pessoais sensíveis de trabalhadores em telas públicas ou relatórios abertos.",
                            "Código LGPD (ex.: Aprendiz_01) = privacidade + rastreabilidade ética!",
                            "LGPD protege dados pessoais identificáveis de alunos e funcionários",
                            "Painéis SCADA mostram OEE, temperatura e pressão — nunca dados íntimos",
                            "No Lab. Smart 4.0 você calibra sensores + 3 ciclos PDCA!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Instrumentação (4-20 mA) + Calibrar CLP & PDCA no Lab. Smart 4.0",
                            "Siga a seta verde até a Sala de Instrumentação e o Lab. Smart 4.0!",
                            "Responda às 5 questões aqui no tablet, vista uniforme e EPIs no Vestiário, visite a Sala de Instrumentação e depois siga a seta verde até o Lab. Smart 4.0 ou CCO para calibrar os sensores, o CLP e concluir os ciclos PDCA. Ao sair, devolva os EPIs, troque de roupa e salve!",
                            "Calibração Smart 4.0 sincroniza direto no PRAXIS ERP (T16)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Visitar Instrumentação -> Calibrar Sensores/CLP + 3 ciclos PDCA no Smart 4.0",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> Análise LGPD no ERP (T16)")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual tipo de sensor industrial é ideal para detectar peças METÁLICAS sem contato físico?", 0,
                            "A) Sensor Indutivo", "B) Termômetro de mercúrio",
                            "C) Balança mecânica", "D) Bússola manual"),
                        Q("2/5 · Qual é o papel do CLP (Controlador Lógico Programável) na linha do PV-400?", 1,
                            "A) Apenas iluminar o estacionamento",
                            "B) Ler sinais dos sensores e comandar automaticamente máquinas, válvulas e esteiras",
                            "C) Substituir o uso de botina de segurança",
                            "D) Emitir notas fiscais externas"),
                        Q("3/5 · Quais são as 4 etapas do ciclo de melhoria contínua PDCA?", 2,
                            "A) Parar, Dormir, Correr, Avisar",
                            "B) Pesquisar, Descartar, Comprar, Arquivar",
                            "C) Planejar (Plan), Executar (Do), Checar (Check) e Agir/Padronizar (Act)",
                            "D) Puxar, Desviar, Cortar, Acelerar"),
                        Q("4/5 · O que exige a LGPD (Lei Geral de Proteção de Dados) em painéis e relatórios da fábrica?", 0,
                            "A) Proteger dados pessoais dos trabalhadores, usando códigos/anonimização em relatórios",
                            "B) Publicar CPF e endereço de todos os operadores no telão",
                            "C) Proibir o registro de OEE das máquinas",
                            "D) Apagar os gráficos de produção"),
                        Q("5/5 · Por que a calibração periódica de sensores (temperatura, pressão, óptico) é essencial?", 3,
                            "A) Apenas para gastar horas da manutenção",
                            "B) Não faz diferença na qualidade",
                            "C) Para aumentar a quantidade de refugos",
                            "D) Para garantir medições confiáveis, evitando paradas falsas ou aprovação de peças NOK")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 16, ScenarioKey = "B5_CRISE", BlockLabel = "BLOCO 5 · ENCONTRO 16",
                    LessonTitle = "Simulado de Crise Total (CCO) & POP Acessível NBR 9050",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 16 · SIMULADO DE CRISE TOTAL", "Calma, Priorização e EPI Correto sob Pressão!",
                            "Três alertas simultâneos no SCADA — quem age sem método erra!",
                            "Atenção, equipe! Hoje teremos o Simulado de Crise Total no Centro de Controle Operacional! Três falhas críticas podem disparar juntas: energia na Subestação 380V, sensor no Lab. Smart 4.0 e ruptura no Kanban do Galpão 2. Mesmo na emergência, a regra é clara: calma, EPI certo e procedimento!",
                            "Na crise, correr sem EPI transforma uma falha técnica em acidente grave!",
                            "1º Identificar os alertas no SCADA 4K / Torres Andon no CCO",
                            "2º Trocar para o EPI certo de cada setor (NR-10 na Subestação, NR-11 no G2)",
                            "3º Restabelecer as 3 linhas e registrar o Diário da Crise!"),
                        Sl("POP VISUAL ACESSÍVEL (NBR 9050)", "Instrução de Trabalho Clara para Todas as Pessoas!",
                            "Ícones, contraste alto e passos curtos incluem toda a equipe!",
                            "Além de conter a crise, no ERP vamos transformar o aprendizado em um Procedimento Operacional Padrão Acessível seguindo princípios da NBR 9050: linguagem simples, alto contraste visual, pictogramas intuitivos e passos diretos para que qualquer colaborador — inclusive pessoas com deficiência — compreenda em segundos.",
                            "Inclusão e clareza tornam a fábrica mais segura para todo mundo!",
                            "NBR 9050: acessibilidade física, visual e comunicacional no trabalho",
                            "POP acessível usa: passos numerados curtos + ícones + cores de alerta",
                            "Registre a ordem de atuação no Diário da Crise no PRAXIS ERP (T17)!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Conter a Crise no CCO, Subestação 380V, Smart 4.0 e Galpão 2",
                            "Siga a seta verde restabelecendo as estações afetadas!",
                            "Conclua as 5 perguntas aqui, equipe seus EPIs no Vestiário e siga a seta verde até o CCO 4.0 para diagnosticar a crise e restabelecer Subestação 380V, Lab. Smart 4.0 e Kanban no Galpão 2. Ao normalizar a planta, devolva os EPIs, troque de roupa e clique em Salvar e Sair!",
                            "Resolução da crise sincroniza automático no PRAXIS ERP (T17)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06 (+ NR-10 / NR-11 conforme setor)",
                            "2. CCO 4.0 -> resolver Subestação 380V + Smart 4.0 + Kanban G2",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> POP Acessível NBR 9050 no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Durante uma crise com múltiplas máquinas paradas, qual deve ser a PRIMEIRA postura do aprendiz?", 1,
                            "A) Correr sem EPI para tentar religar qualquer chave",
                            "B) Manter a calma, verificar os alertas no SCADA/Andon e escolher o EPI certo para cada risco",
                            "C) Desligar todas as luzes do galpão",
                            "D) Abandonar o posto sem avisar"),
                        Q("2/5 · Ao atuar na falha elétrica da Subestação 380V durante a crise, o que continua 100% obrigatório?", 0,
                            "A) Luvas Isolantes NR-10 e procedimento LOTO completo",
                            "B) Pular o LOTO por ser emergência",
                            "C) Usar apenas óculos comum sem CA",
                            "D) Religar sem checar energia zero"),
                        Q("3/5 · O que estabelece a norma brasileira ABNT NBR 9050 no ambiente de trabalho?", 2,
                            "A) Velocidade máxima de injetoras", "B) Preço da resina plástica",
                            "C) Critérios de acessibilidade física e comunicacional para inclusão de todas as pessoas",
                            "D) Formato de notas fiscais"),
                        Q("4/5 · O que caracteriza um bom POP (Procedimento Operacional Padrão) Visual Acessível?", 0,
                            "A) Passos curtos numerados, linguagem direta, ícones claros e alto contraste",
                            "B) Texto de 15 páginas em letra minúscula sem imagens",
                            "C) Termos em inglês sem tradução",
                            "D) Ficar trancado na gaveta longe da máquina"),
                        Q("5/5 · Por que registrar o 'Diário da Crise' após normalizar a fábrica é importante?", 3,
                            "A) Apenas para preencher papel",
                            "B) Para esquecer o que aconteceu",
                            "C) Para proibir o uso de sensores",
                            "D) Para documentar tempos, lições aprendidas e evitar que a falha volte a ocorrer")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 17, ScenarioKey = "B5_AUDIT", BlockLabel = "BLOCO 5 · ENCONTRO 17",
                    LessonTitle = "Prova Prática Individual — Auditoria C1–C6",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 17 · PROVA PRÁTICA C1–C6", "Hora de Demonstrar Tudo o que Você Aprendeu!",
                            "Sessão individual com código único — cada competência vale no Boletim!",
                            "Chegou o grande desafio prático individual! Hoje você vai percorrer a Fábrica PRAXIS provando seu domínio nos 6 critérios da UC: Segurança e 5S, Qualidade e Poka-Yoke, Fluxo Kanban e SMED, Meio Ambiente CONAMA, Indústria 4.0 e Encerramento completo de turno.",
                            "Seu Boletim C1–C6 entra automaticamente no PRAXIS ERP (T18)!",
                            "C1: EPIs + 5S + Ergonomia + LOTO | C2: Conferência OP + Poka-Yoke",
                            "C3: Kanban/FIFO + SMED | C4: Resíduos CONAMA 275 / NR-25",
                            "C5: Lab. Smart 4.0 (Sensores/CLP) | C6: Auditoria Final + Ciclo NR-06!"),
                        Sl("ESTRATÉGIA DE PROVA SEM ERROS", "Organize sua Rota, Troque o EPI Certo e Feche o Turno!",
                            "A seta verde aponta sempre para a próxima competência pendente!",
                            "Dica do Prof. Fabio para gabaritar a prova prática: use a seta verde como sua bússola! Lembre de passar no Dispenser para trocar o EPI específico antes de entrar em setores de NR-10, NR-11, NR-12 ou CONAMA, e ao terminar todas as estações devolva os EPIs, troque de roupa e clique em Salvar e Sair.",
                            "Zero violações de EPI + C1 a C6 completos = nota máxima na prática!",
                            "Conferir sempre no topo o status dos critérios e EPIs ativos",
                            "Sem pressa: leia cada estação com atenção antes de confirmar",
                            "Ao concluir C1–C6, feche o turno completo para sincronizar o Boletim!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Completar Auditoria C1–C6 Individual com Conformidade NR-06",
                            "Boa prova! A seta verde te guia em cada estação pendente!",
                            "Responda às 5 perguntas de aquecimento agora para liberar o portão, vista o uniforme e os EPIs e execute sua Auditoria Prática C1 a C6 com calma e excelência. Confio no seu preparo — boa prova!",
                            "Boletim C1–C6 validado com SHA-256 direto no PRAXIS ERP (T18)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Seguir a seta verde cumprindo os critérios C1 a C6 na fábrica",
                            "3. Devolver EPIs -> Roupa civil -> Salvar e Sair -> Boletim T18 no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Na Prova Prática C1–C6, o que o critério C1 avalia prioritariamente?", 0,
                            "A) Conformidade de Segurança (EPIs NR-06, 5S, Ergonomia NR-17 e Bloqueio LOTO)",
                            "B) Apenas vendas externas",
                            "C) Cor do carro no estacionamento",
                            "D) Velocidade de digitação"),
                        Q("2/5 · Quais duas entregas comprovam o domínio de Qualidade no critério C2?", 1,
                            "A) Coleta seletiva e balança rodoviária",
                            "B) Conferência documental OP × Lote PV-400 e validação do Poka-Yoke (0% escape)",
                            "C) Apenas limpeza do piso",
                            "D) Troca de roupa no vestiário"),
                        Q("3/5 · O critério C3 (Produção e Logística Enxuta) combina quais duas práticas?", 2,
                            "A) Mapa de Riscos e LOTO", "B) Rádio da Fábrica e LGPD",
                            "C) Calibração Kanban/FIFO (Galpão 2) e Troca Rápida SMED (<= 55 s)",
                            "D) Apenas entrevista com o Marketing"),
                        Q("4/5 · Antes de atuar na Central de Resíduos (C4) ou na Subestação 380V (C1), o aprendiz deve:", 0,
                            "A) Retirar no Dispenser o EPI específico correspondente (PFF2/Química ou Luva NR-10)",
                            "B) Entrar sem nenhum EPI para economizar tempo",
                            "C) Pedir para outro aluno fazer",
                            "D) Ignorar os avisos de segurança"),
                        Q("5/5 · O que conclui oficialmente a prova prática com 100% de conformidade NR-06?", 3,
                            "A) Fechar a janela do navegador no meio da fábrica",
                            "B) Deixar o avatar dentro da máquina",
                            "C) Sair usando luva isolante e capacete",
                            "D) Devolver EPIs no Dispenser, vestir roupa civil no armário e clicar em Salvar e Sair")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 18, ScenarioKey = "B5_HACKATHON", BlockLabel = "BLOCO 5 · ENCONTRO 18",
                    LessonTitle = "Hackathon Inova+ — Sprints, Protótipo & Viabilidade",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 18 · HACKATHON INOVA+ PRAXIS", "Transformar uma Dor Real da Fábrica em Solução Inovadora!",
                            "Inovar na indústria é resolver um problema real com viabilidade!",
                            "Chegamos ao Hackathon Inova+! Sua equipe vai escolher uma dor real que vivenciou na Fábrica PRAXIS — como setup lento, ergonomia, desperdício de trajeto ou falhas de qualidade — e criar um protótipo simples, seguro e financeiramente viável para apresentar à Diretoria.",
                            "Boa inovação resolve uma dor real, respeita NRs e cabe no orçamento!",
                            "Sprint 1: Definir a dor com dados reais (OEE, Espaguete, Pareto)",
                            "Sprint 2: Validar viabilidade técnica (Carlos), SST (Fernanda) e custo (Patrícia)",
                            "Sprint 3: Montar o Canvas Hackathon + protótipo físico/digital no ERP (T19)!"),
                        Sl("OS 3 FILTROS DA DIRETORIA", "Desejável (Resolve a Dor?) · Viável (Cabe no Caixa?) · Seguro (Atende NRs?)",
                            "Toda ideia precisa passar pelos 3 filtros antes de ir à Banca!",
                            "Antes de construir seu protótipo, passe sua ideia pelos três filtros da Diretoria: ela realmente ataca uma dor medida com números? Respeita todas as Normas Regulamentadoras de segurança? E o custo se paga rapidamente com a economia gerada?",
                            "Payback simples = Custo da Melhoria ÷ Economia Mensal!",
                            "Filtro Técnico: funciona no ritmo do PV-400 sem travar o gargalo?",
                            "Filtro Segurança: respeita NR-06, NR-10, NR-11, NR-12 e NR-17?",
                            "Filtro Financeiro: quanto custa e em quantos meses se paga (Payback)?"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Coletar Evidências da Dor + Validar com Carlos, Fernanda e Patrícia",
                            "Use o 3D para provar sua proposta com números e fotos!",
                            "Após responder às 5 questões, vista uniforme e EPIs, visite o setor da dor escolhida pela sua equipe no 3D, converse com as lideranças no chão de fábrica e no Mezanino para validar custos e segurança, e ao finalizar devolva os EPIs, troque de roupa e salve para preencher o Canvas T19 no ERP!",
                            "Anexe fotos do protótipo da equipe direto no PRAXIS ERP (T19)!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Coletar dados/prints da dor na fábrica + validar com Carlos, Fernanda e Patrícia",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> Canvas Hackathon (T19)")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é o ponto de partida correto para criar uma solução no Hackathon Inova+?", 0,
                            "A) Partir de uma dor real da fábrica comprovada com dados (paradas, OEE, riscos ou refugos)",
                            "B) Inventar um aparelho caro sem saber qual problema existe",
                            "C) Copiar algo que não tem relação com o PV-400",
                            "D) Ignorar os operadores da linha"),
                        Q("2/5 · Quais são os 3 filtros essenciais para aprovar uma ideia inovadora na indústria?", 1,
                            "A) Cor bonita, nome em inglês e custo alto",
                            "B) Resolve a dor técnica, respeita normas de segurança (NRs) e é financeiramente viável",
                            "C) Apenas ser rápida de desenhar",
                            "D) Não precisar de manutenção"),
                        Q("3/5 · O que mede o indicador financeiro 'Payback' de uma melhoria industrial?", 2,
                            "A) A cor do uniforme da equipe", "B) O número de slides do vídeo",
                            "C) Em quanto tempo o dinheiro economizado paga o investimento feito na melhoria",
                            "D) O peso da caixa de papelão"),
                        Q("4/5 · Por que prototipar rápido (maquete, papelão, 3D ou simulação) ajuda no Hackathon?", 0,
                            "A) Permite testar, corrigir falhas e demonstrar a ideia gastando pouco antes de implantar",
                            "B) Serve só para atrasar a apresentação",
                            "C) Dispensa validar com a segurança (SST)",
                            "D) Substitui a análise de custos"),
                        Q("5/5 · Qual setor do Mezanino ajuda a validar o impacto no caixa e o Payback do seu projeto?", 3,
                            "A) Vestiário", "B) Portaria", "C) Estacionamento", "D) Financeiro (Patrícia)")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 19, ScenarioKey = "B5_SABATINA", BlockLabel = "BLOCO 5 · ENCONTRO 19",
                    LessonTitle = "Protótipo Final, Vídeo Pitch (2–3 min) & Sabatina",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 19 · PITCH & SABATINA", "Como Defender sua Ideia em 3 Minutos com Clareza!",
                            "Estrutura vencedora: Dor -> Solução -> Segurança -> Ganho em R$!",
                            "Estamos na penúltima aula! Hoje vocês finalizam o protótipo, roteirizam o Vídeo Pitch de 2 a 3 minutos e treinam a Sabatina — o momento em que a Diretoria faz perguntas difíceis sobre custo, segurança, manutenção e prazo para testar a firmeza do projeto.",
                            "Quem treina objeções antes, brilha com tranquilidade na Banca Final!",
                            "0:00–0:40 -> A Dor (com dados reais da PRAXIS: OEE / Pareto / Risco)",
                            "0:40–1:45 -> A Solução + Demonstração do Protótipo",
                            "1:45–2:45 -> Segurança (NRs) + Economia / Payback + Chamada Final!"),
                        Sl("BLINDANDO OBJEÇÕES NA SABATINA", "Prepare Respostas Curtas, Verdadeiras e Baseadas em Fatos!",
                            "Se não souber um detalhe, diga com ética como vai validar!",
                            "Na Sabatina, a Diretoria sempre pergunta: 'E se a energia cair?', 'Isso atende à NR-12?', 'Quanto custa manter por mês?' e 'Os operadores vão aceitar?'. Responder com calma, postura profissional e números reais demonstra maturidade de jovem aprendiz pronto para o mercado!",
                            "Use cenas do Simulador 3D + Analytics [O] para ilustrar o Vídeo Pitch!",
                            "Postura: falar olhando para a banca, voz firme, sem ler tudo no papel",
                            "Divisão de falas: TODOS os integrantes participam com segurança",
                            "Preencha o Roteiro do Pitch + Objeções Blindadas no template T19B!"),
                        Sl("MISSÃO DE HOJE NO SIMULADOR 3D", "Capturar Cenas para o Pitch + Sabatina com a Diretoria no Mezanino",
                            "Siga a seta verde até o Mezanino / CCO para a Sabatina!",
                            "Após responder às 5 questões, vista uniforme e EPIs, capture cenas limpas e gráficos do Analytics O para o seu Vídeo Pitch e passe pela Sabatina com a Diretoria no Mezanino. Ao terminar, devolva os EPIs, troque de roupa e salve para concluir o roteiro T19B no ERP!",
                            "Template exclusivo T19B pronto no PRAXIS ERP para Vídeo + Sabatina!",
                            "1. Quiz 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Capturar cenas 3D / OEE [O] + fazer Sabatina com Patrícia, Lucas, Carlos e Fernanda",
                            "3. Encerrar turno NR-06 -> Salvar e Sair -> Roteiro T19B no ERP")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é a duração e o objetivo ideal de um Vídeo Pitch executivo na indústria?", 0,
                            "A) 2 a 3 minutos objetivos mostrando dor com dados, solução, segurança e retorno",
                            "B) 45 minutos lendo todo o manual da fábrica",
                            "C) 10 segundos sem explicar o problema",
                            "D) Falar apenas sobre curiosidades fora da fábrica"),
                        Q("2/5 · Qual sequência torna um Pitch muito mais convincente para a Diretoria?", 1,
                            "A) Começar pelo agradecimento e pular o problema",
                            "B) Dor comprovada -> Solução/Protótipo -> Segurança (NRs) -> Ganho/Payback",
                            "C) Falar apenas do preço sem explicar o benefício",
                            "D) Ler uma tabela gigante sem explicar"),
                        Q("3/5 · O que é a etapa de 'Sabatina' no Encontro 19?", 2,
                            "A) Uma prova de corrida no estacionamento",
                            "B) A limpeza das mesas do refeitório",
                            "C) Treino de perguntas difíceis e objeções técnicas/financeiras para blindar o projeto",
                            "D) A compra de novos uniformes"),
                        Q("4/5 · Se a banca fizer uma pergunta sobre um detalhe técnico que a equipe ainda não mediu, qual postura é mais ética?", 0,
                            "A) Admitir com transparência e explicar o método exato para testar e validar aquele ponto",
                            "B) Inventar um número falso na hora",
                            "C) Ficar irritado e discutir com o avaliador",
                            "D) Mudar de assunto imediatamente"),
                        Q("5/5 · Por que incluir gráficos reais do simulador (Pareto / OEE) no Pitch fortalece o projeto?", 3,
                            "A) Só para ocupar tempo de tela",
                            "B) Porque dispensa falar de segurança",
                            "C) Não faz diferença",
                            "D) Comprova com evidências objetivas que a proposta gera resultado real")
                    }
                },
                new EncounterLessonPlan
                {
                    EncNumber = 20, ScenarioKey = "B5_BANCA", BlockLabel = "BLOCO 5 · ENCONTRO 20",
                    LessonTitle = "Grande Final — Banca Shark Tank, Dossiê & Portfólio",
                    Slides = new[]
                    {
                        Sl("ENCONTRO 20 · A GRANDE FINAL!", "Banca Shark Tank PRAXIS & Formatura da UC (80h)!",
                            "Você percorreu 20 encontros integrando toda a indústria moderna!",
                            "Parabéns por chegar ao Encontro 20! Hoje é dia de brilhar na Banca Final apresentando seu projeto à Diretoria, demonstrar a Fábrica PRAXIS em Modo Cinema e consolidar o seu Portfólio Profissional e Currículo com tudo o que você construiu nesta jornada de 80 horas!",
                            "Cada experiência vivida aqui vira argumento real em entrevistas de emprego!",
                            "Banca Final: apresentação segura do Pitch + demonstração da planta 3D",
                            "Dossiê Consolidado: comprovação dos 5 Blocos (0–100 pts cada) no ERP",
                            "Portfólio & Currículo: transforme SST, 5S, Lean, OEE e 4.0 em diferencial!"),
                        Sl("DO SENAI PARA O MERCADO DE TRABALHO", "Competências Técnicas + Socioemocionais (MSEP)",
                            "Empresas contratam técnica, mas promovem postura, ética e atitude!",
                            "Ao longo dos 5 Blocos você não aprendeu apenas siglas como NR-06, 5S, OEE, Pareto, Poka-Yoke, LOTO, Kanban, SMED e Indústria 4.0. Você desenvolveu postura investigativa, trabalho em equipe, comunicação respeitosa e responsabilidade com a vida e o meio ambiente.",
                            "Orgulhe-se da sua evolução — você está pronto para fazer a diferença!",
                            "Destaque no currículo projetos práticos com resultados medidos",
                            "Leve para a empresa: Segurança em 1º lugar + melhoria contínua todo dia",
                            "Autoavaliação sincera: celebre avanços e trace seus próximos passos!"),
                        Sl("MISSÃO FINAL NO SIMULADOR 3D", "Tour Executivo (Modo Cinema) + Encerramento Oficial do Turno",
                            "Faça seu último tour completo pelos Galpões 1 e 2 e feche com chave de ouro!",
                            "Responda às 5 perguntas finais aqui no tablet, vista seu uniforme e EPIs pela última vez nesta jornada, apresente o tour executivo pelos dois galpões, e encerre com excelência devolvendo os EPIs, vestindo sua roupa civil e clicando em Salvar e Sair para gerar o Dossiê Final no ERP!",
                            "Sucesso na Banca Final e na sua carreira industrial! — Prof. Fabio",
                            "1. Quiz Final 5Q -> Vestiário -> Kit Básico NR-06",
                            "2. Tour Executivo (Modo Cinema) apresentando a planta PV-400 à Banca",
                            "3. Encerramento NR-06 -> Salvar e Sair -> Dossiê & Portfólio Final (T20)")
                    },
                    Questions = new[]
                    {
                        Q("1/5 · Qual é o maior diferencial de apresentar um Portfólio com resultados medidos numa entrevista de emprego?", 0,
                            "A) Comprova na prática suas entregas com dados reais (segurança, OEE, melhorias e projetos)",
                            "B) Apenas aumenta o número de páginas do currículo",
                            "C) Dispensa conversar com o recrutador",
                            "D) Serve apenas para cargos administrativos"),
                        Q("2/5 · Durante a Banca Final, como uma equipe de alta performance deve se comportar?", 1,
                            "A) Apenas uma pessoa fala enquanto os outros olham o celular",
                            "B) Todos participam com clareza, respeitam o tempo, ouvem feedbacks e respondem com postura profissional",
                            "C) Interromper os colegas no meio da fala",
                            "D) Ler slides inteiros de costas para a banca"),
                        Q("3/5 · Ao longo dos 5 Blocos da UC (80h), qual valor permaneceu inegociável em TODAS as áreas?", 2,
                            "A) Produzir a qualquer custo", "B) Acumular o máximo de estoque",
                            "C) Segurança do trabalho, ética, qualidade e sustentabilidade em primeiro lugar",
                            "D) Trabalhar isolado sem comunicação"),
                        Q("4/5 · Qual ferramenta aprendida na UC ajuda a priorizar os poucos problemas que geram a maior perda?", 0,
                            "A) Princípio de Pareto (80/20)", "B) Descarte sem separação",
                            "C) Produção empurrada", "D) Retrabalho contínuo"),
                        Q("5/5 · Qual é o papel da Autoavaliação Final no Dossiê do Aprendiz (T20)?", 3,
                            "A) Apenas preencher uma linha obrigatória",
                            "B) Comparar notas com colegas",
                            "C) Esquecer o que foi aprendido",
                            "D) Reconhecer a própria evolução técnica/socioemocional e planejar metas futuras de carreira")
                    }
                }
            };
        }
    }
}
