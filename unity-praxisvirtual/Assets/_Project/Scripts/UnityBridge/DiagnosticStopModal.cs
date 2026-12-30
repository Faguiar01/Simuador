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
    /// Jornada Guiada Completa de 1 Lote PV-400 (OP-408) — EXCLUSIVO Encontro 03 (B1_ANTES):
    /// - 8 Etapas sequenciais (1 anel numerado acende por vez no piso!) atravessando toda a planta:
    ///   1) Docas Recebimento (G2) -> 2) Baia de Controle WMS (aprovação saída G2!) -> 3) Almoxarifado MRO (G1)
    ///   -> 4) PCP 2o Andar (OP-408) -> 5) Fase 1 Injetora (Parada 150s) -> 6) Desvio Manutenção (Parada 45s)
    ///   -> 7) Desvio Sala Qualidade (NOK 30s) -> 8) Expedição Final (G2 · Pilha 60s)
    /// - Exibe Card Guia Fixo compacto no canto esquerdo explicando o que o avatar está fazendo,
    ///   por que isso importa, o que está carregando nas mãos e a distância ao próximo ponto!
    /// - Sincroniza AUTOMATICAMENTE os dados + Espaguete PNG direto no PRAXIS ERP do aluno ao concluir!
    /// </summary>
    public sealed class DiagnosticStopModal : MonoBehaviour
    {
        public static DiagnosticStopModal Instance { get; private set; }
        public static bool IsOpen => Instance != null && Instance._activeTarget != null;

        public static readonly string[] AllStepIds =
        {
            "E03_Step_1_DocasG2",
            "E03_Step_2_BaiaWMS",
            "E03_Step_3_AlmoxMRO",
            "E03_Step_4_PCP2Andar",
            "E03_Step_5_Fase1Inj",
            "E03_Step_6_Manutencao",
            "E03_Step_7_Qualidade",
            "E03_Step_8_ExpedicaoG2"
        };

        // MISSÃO EXCLUSIVA ENCONTRO 04 (B1_DEPOIS): 4 Melhorias priorizadas pelo Pareto 80/20 (285 s -> 85 s, -70,2%!)
        // Reaproveita exatamente os 4 pontos físicos onde ocorreram as paradas do Encontro 03!
        public static readonly string[] E04SceneItemIds =
        {
            "E03_Step_5_Fase1Inj",     // Melhoria 1 (Maior causa do Pareto: 150 s -> 45 s)
            "E03_Step_8_ExpedicaoG2",  // Melhoria 2 (2ª causa do Pareto:     60 s -> 15 s)
            "E03_Step_6_Manutencao",   // Melhoria 3 (3ª causa do Pareto:     45 s -> 15 s)
            "E03_Step_7_Qualidade"     // Melhoria 4 (4ª causa do Pareto:     30 s -> 10 s)
        };

        public static readonly string[] E04MissionKeys =
        {
            "E04_Imp_1_Fase1",
            "E04_Imp_2_Expedicao",
            "E04_Imp_3_Manutencao",
            "E04_Imp_4_Qualidade"
        };

        public static int GetE04StepNumberForItemId(string sceneItemId)
        {
            for (int i = 0; i < E04SceneItemIds.Length; i++)
                if (E04SceneItemIds[i] == sceneItemId) return i + 1;
            return 0;
        }

        public static string GetE04ShortBadgeTag(int stepNum)
        {
            switch (stepNum)
            {
                case 1: return "FASE 1 · 150->45s";
                case 2: return "EXPED · 60->15s";
                case 3: return "MANUT · 45->15s";
                case 4: return "QUALID · 30->10s";
                default: return "MELHORIA [E]";
            }
        }

        public static int CountE04Completed(SimSessionState s)
        {
            if (s == null || s.missoesBlocos == null) return 0;
            int n = 0;
            for (int i = 0; i < E04MissionKeys.Length; i++)
                if (s.missoesBlocos.TryGetValue(E04MissionKeys[i], out var v) && v is bool b && b) n++;
            return n;
        }

        public static int GetCurrentE04StepNumber(SimSessionState s)
        {
            if (s == null || s.missoesBlocos == null) return 1;
            for (int i = 0; i < E04MissionKeys.Length; i++)
            {
                bool done = s.missoesBlocos.TryGetValue(E04MissionKeys[i], out var v) && v is bool b && b;
                if (!done) return i + 1;
            }
            return 5;
        }

        public static int CountCompleted(SimSessionState s)
        {
            if (s == null || s.missoesBlocos == null) return 0;
            int n = 0;
            for (int i = 0; i < AllStepIds.Length; i++)
            {
                if (s.missoesBlocos.TryGetValue(AllStepIds[i], out var v) && v is bool b && b) n++;
            }
            return n;
        }

        /// <summary>Retorna o número da etapa atual (1..8), ou 9 se todas as 8 já foram concluídas.</summary>
        public static int GetCurrentStepNumber(SimSessionState s)
        {
            if (s == null || s.missoesBlocos == null) return 1;
            for (int i = 0; i < AllStepIds.Length; i++)
            {
                bool done = s.missoesBlocos.TryGetValue(AllStepIds[i], out var v) && v is bool b && b;
                if (!done) return i + 1;
            }
            return 9;
        }

        private sealed class StepSpec
        {
            public int StepNum;
            public string ItemId;
            public string ShortTitle;
            public string SectorLocation;
            public int DowntimeSec;
            public string GuideDoingNow;
            public string GuideImportance;
            public string GuideNextDest;
            public string CardStory;
            public string Question;
            public string[] Options;
            public int CorrectIdx;
            public string WrongHint;
            public CarryItemKind CarryAfterConfirm;
            public bool TriggerWristBeep;
        }

        private static readonly StepSpec[] Steps =
        {
            new StepSpec
            {
                StepNum = 1,
                ItemId = "E03_Step_1_DocasG2",
                ShortTitle = "Retirar Matéria-Prima (Docas G2)",
                SectorLocation = "Galpão 2 · Área de Recebimento (Docas 01-02)",
                DowntimeSec = 0,
                GuideDoingNow = "Ir às Docas de Recebimento no Galpão 2 retirar a caixa de Matéria-Prima (PA66 + Kits).",
                GuideImportance = "Toda produção começa no recebimento. Note no Espaguete a distância até a produção!",
                GuideNextDest = "Ponto [1] · Docas Recebimento (Galpão 2)",
                CardStory = "Você chegou às Docas de Recebimento no Galpão 2! A caixa azul de Matéria-Prima (Resina PA66 + Kits do Atuador PV-400) está pronta para ser levada ao Galpão 1.\n\nREGRA OBRIGATÓRIA DE LOGÍSTICA: nenhum material pode sair do Galpão 2 sem passar antes pela Baia de Controle WMS para aprovação no seu Tablet de Pulso!",
                Question = "Antes de atravessar levando a caixa de Matéria-Prima do Galpão 2 para o Galpão 1, qual passo é obrigatório?",
                Options = new[]
                {
                    "Sair correndo direto para a Fase 1 sem avisar o estoque",
                    "Passar na Baia de Controle WMS (Etapa 2) e bipar a saída no Tablet de Pulso para liberação",
                    "Deixar a caixa no meio do corredor do Galpão 2"
                },
                CorrectIdx = 1,
                WrongHint = "Lembre a regra de rastreabilidade do Galpão 2: toda saída de material precisa ser aprovada na Baia de Controle WMS!",
                CarryAfterConfirm = CarryItemKind.RawMaterialPA66,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 2,
                ItemId = "E03_Step_2_BaiaWMS",
                ShortTitle = "Aprovar Saída na Baia de Controle WMS",
                SectorLocation = "Galpão 2 · Posto de Controle WMS (Saída para o Galpão 1)",
                DowntimeSec = 0,
                GuideDoingNow = "Carregando Caixa Azul (MP) nas mãos -> aprovar saída na Baia de Controle WMS.",
                GuideImportance = "A Baia WMS garante estoque confiável. Seu Tablet de Pulso deixa as mãos livres p/ carregar!",
                GuideNextDest = "Ponto [2] · Baia de Controle WMS (Galpão 2)",
                CardStory = "BIP! Você aproximou o seu Tablet/Scanner de Pulso no Posto de Controle WMS! A Baia conferiu a nota e APROVOU a saída da Matéria-Prima do Galpão 2.\n\nAgora você precisa atravessar o Galpão 1 inteiro carregando a caixa até o Almoxarifado MRO (no fundo Sudoeste).",
                Question = "Carregar matéria-prima por longas distâncias entre galpões é exemplo de qual Desperdício Lean?",
                Options = new[]
                {
                    "Transporte (mover materiais/peças por longas distâncias)",
                    "Defeitos (peça riscada)",
                    "Superprocessamento"
                },
                CorrectIdx = 0,
                WrongHint = "Dica fácil: mover MATERIAIS/CAIXAS de um lugar a outro = TRANSPORTE!",
                CarryAfterConfirm = CarryItemKind.RawMaterialPA66,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 3,
                ItemId = "E03_Step_3_AlmoxMRO",
                ShortTitle = "Entregar MP no Almoxarifado MRO",
                SectorLocation = "Galpão 1 (Sudoeste) · Balcão do Almoxarifado MRO",
                DowntimeSec = 0,
                GuideDoingNow = "Levando Caixa Azul (MP) até o Balcão do Almoxarifado MRO (Galpão 1 Sudoeste).",
                GuideImportance = "Vivencie na prática o tempo e os passos de cruzar toda a fábrica levando material.",
                GuideNextDest = "Ponto [3] · Almoxarifado MRO (Galpão 1 Oeste)",
                CardStory = "Você entregou a caixa de Matéria-Prima no Balcão do Almoxarifado MRO! Porém, o almoxarife avisa: 'Ainda não posso liberar o kit para a Fase 1 porque a Ordem de Produção (OP-408) precisa ser programada lá em cima no PCP (2º Andar)!'",
                Question = "Precisar largar tudo e subir a escada só para buscar uma liberação de papel gera quais desperdícios?",
                Options = new[]
                {
                    "Movimentação (pessoa andando longe) + Espera (lote parado aguardando papel)",
                    "Apenas Defeitos na peça",
                    "Nenhum desperdício, andar bastante sempre ajuda"
                },
                CorrectIdx = 0,
                WrongHint = "PESSOA andando/subindo escada à toa = MOVIMENTAÇÃO; material parado esperando papel = ESPERA!",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 4,
                ItemId = "E03_Step_4_PCP2Andar",
                ShortTitle = "Programar OP-408 no PCP (2º Andar)",
                SectorLocation = "2º Andar Mezanino · Escritório PCP (Sup. Helena)",
                DowntimeSec = 0,
                GuideDoingNow = "Subir a escada (perto da Manutenção) até o PCP no 2º Andar para programar a OP-408.",
                GuideImportance = "Observe no Espaguete como idas e vindas verticais consomem tempo que não agrega valor!",
                GuideNextDest = "Ponto [4] · Escritório PCP (2º Andar · suba a escada!)",
                CardStory = "Você subiu até o Escritório do PCP no 2º Andar! A Supervisora Helena programou a OP-408 (Atuador PV-400) e enviou a liberação direto para o seu Tablet de Pulso!\n\nAgora desça a escada, retire o Kit Liberado OP-408 (caixa âmbar) e leve até a Fase 1 (Injetora PA66)!",
                Question = "Se o sistema fosse integrado (sem precisar subir escada atrás de papel), qual desperdício sumiria?",
                Options = new[]
                {
                    "Superprocessamento (burocracia extra) e Movimentação desnecessária",
                    "Apenas troca de molde",
                    "Apenas estoque na doca"
                },
                CorrectIdx = 0,
                WrongHint = "Etapas burocráticas extras = SUPERPROCESSAMENTO; caminhar até o 2º andar = MOVIMENTAÇÃO!",
                CarryAfterConfirm = CarryItemKind.ReleasedKitOp408,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 5,
                ItemId = "E03_Step_5_Fase1Inj",
                ShortTitle = "Fase 1 Injetora — Parada de 150 s",
                SectorLocation = "Galpão 1 · Fase 1 (Injetora Termoplástica PA66 · Linha A)",
                DowntimeSec = 150,
                GuideDoingNow = "Levando Kit OP-408 (Caixa Âmbar) nas mãos até a Fase 1 · Injetora PA66.",
                GuideImportance = "Na Fase 1 você vai vivenciar a maior parada do turno: 150 s de troca de molde lenta!",
                GuideNextDest = "Ponto [5] · Fase 1 Injetora PA66 (Linha A)",
                CardStory = "Você entregou o Kit OP-408 na Fase 1, mas a Injetora PA66 está PARADA há 150 segundos! O operador só foi procurar ferramentas e o molde reserva DEPOIS de desligar a máquina.\n\nAlém disso, o Supervisor Carlos avisa pelo seu Tablet de Pulso: a Fase 2 (Gargalo) acabou de parar 45 s por falta de chave — vá até a Manutenção (Ponto 6) buscar a liberação!",
                Question = "Quando a Injetora fica 150 s PARADA esperando troca de molde, qual pilar do OEE cai direto?",
                Options = new[]
                {
                    "Disponibilidade (D) — menos tempo produzindo (Desperdício de Espera)",
                    "Qualidade (Q) — peças com defeito",
                    "Nenhum pilar do OEE muda"
                },
                CorrectIdx = 0,
                WrongHint = "Lembre a pergunta simples: 'A máquina ficou LIGADA ou PARADA?' -> isso é DISPONIBILIDADE (D)!",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 6,
                ItemId = "E03_Step_6_Manutencao",
                ShortTitle = "Desvio na Manutenção (Gargalo · 45 s)",
                SectorLocation = "Galpão 1 (Oeste) · Oficina de Manutenção Industrial",
                DowntimeSec = 45,
                GuideDoingNow = "A Fase 2 (Gargalo) parou 45 s! Desvie até a Oficina de Manutenção buscar a ferramenta/liberação.",
                GuideImportance = "Cada segundo perdido no Gargalo (Fase 2) atrasa a entrega de TODA a fábrica!",
                GuideNextDest = "Ponto [6] · Oficina de Manutenção (Térreo Oeste)",
                CardStory = "Você desviou até a Manutenção e conseguiu a ferramenta/ajuste para destravar a Fase 2 (45 s perdidos no Gargalo!).\n\nLogo em seguida, o alerta toca no seu Tablet de Pulso: na saída da Fase 3 (Robô) saíram 3 carcaças com rebarba (30 s de parada)! Pegue a Caixa Vermelha NOK e leve até a Sala de Qualidade (Ponto 7)!",
                Question = "Como a Fase 2 é o GARGALO da fábrica, adianta acelerar a Fase 1 antes dela?",
                Options = new[]
                {
                    "Sim, dobra a entrega final de atuadores prontos",
                    "Não! Só acumula montanha de peças paradas (Estoque/WIP) antes da Fase 2",
                    "Sim, porque elimina a falta de ferramenta"
                },
                CorrectIdx = 1,
                WrongHint = "Pense num funil: acelerar antes da boca estreita (Gargalo) não aumenta a saída, só enche de peças paradas!",
                CarryAfterConfirm = CarryItemKind.NokSamples,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 7,
                ItemId = "E03_Step_7_Qualidade",
                ShortTitle = "Inspeção NOK na Sala de Qualidade (30 s)",
                SectorLocation = "Galpão 1 (Norte) · Sala de Qualidade & Metrologia",
                DowntimeSec = 30,
                GuideDoingNow = "Carregando Caixa Vermelha (3 peças NOK c/ rebarba) até a Sala de Qualidade.",
                GuideImportance = "Defeitos obrigam retrabalho, desvios no trajeto e derrubam a Qualidade (Q) do OEE!",
                GuideNextDest = "Ponto [7] · Sala de Qualidade (Faixa Norte do G1)",
                CardStory = "Você entregou as 3 carcaças com rebarba na Sala de Qualidade (30 s de parada por Defeitos/Retrabalho) e recebeu a liberação do restante do lote PV-400 OK!\n\nPegue agora a Caixa Verde (Lote Final PV-400 OK) nas mãos e leve até a Expedição Final no Galpão 2 (Ponto 8)!",
                Question = "Peças fora do padrão (rebarba/NOK) que precisam ser segregadas ou refeitas derrubam qual pilar do OEE?",
                Options = new[]
                {
                    "Qualidade (Q) — porcentagem de peças boas de primeira (Desperdício de Defeitos)",
                    "Apenas o ritmo da empilhadeira",
                    "Não afeta o OEE"
                },
                CorrectIdx = 0,
                WrongHint = "Peça com defeito/retrabalho ataca diretamente a QUALIDADE (Q) do OEE!",
                CarryAfterConfirm = CarryItemKind.FinishedLotPv400,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 8,
                ItemId = "E03_Step_8_ExpedicaoG2",
                ShortTitle = "Entrega na Expedição Final (Galpão 2 · 60 s)",
                SectorLocation = "Galpão 2 · Docas de Expedição Final (Saída do Produto)",
                DowntimeSec = 60,
                GuideDoingNow = "Levando Caixa Verde (Lote Final PV-400 OK) até as Docas de Expedição no Galpão 2!",
                GuideImportance = "Última etapa da jornada! Ao concluir, seu Espaguete e OEE vão direto para o PRAXIS ERP!",
                GuideNextDest = "Ponto [8] · Docas de Expedição (Galpão 2 Sul-Leste)",
                CardStory = "PARABÉNS! Você atravessou toda a planta e entregou o Lote Final PV-400 na Expedição do Galpão 2! Aqui você ainda notou caixas paradas há 60 segundos esperando carregamento (Estoque Excessivo / WIP).\n\nVocê vivenciou de ponta a ponta o fluxo real — e desenhou um Diagrama Espaguete completo!",
                Question = "Qual o principal objetivo de medir toda essa jornada hoje (Diagnóstico Inicial) antes do Encontro 04?",
                Options = new[]
                {
                    "Provar com números reais (metros, paradas e OEE) onde a fábrica perde tempo para priorizar melhorias",
                    "Apenas decorar nomes de máquinas",
                    "Descobrir quem punir na fábrica"
                },
                CorrectIdx = 0,
                WrongHint = "Na indústria, primeiro medimos a situação real com dados (Espaguete + Paradas + OEE) para atacar os maiores desperdícios!",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            }
        };

        // 4 MELHORIAS SEQUENCIAIS DO PARETO 80/20 (EXCLUSIVO ENCONTRO 04 · B1_DEPOIS): 285 s -> 85 s (-70,2%!)
        private static readonly StepSpec[] E04Steps =
        {
            new StepSpec
            {
                StepNum = 1,
                ItemId = "E04_Imp_1_Fase1",
                ShortTitle = "Melhoria 1/4 · Fase 1 Injetora (150 s -> 45 s)",
                SectorLocation = "Galpão 1 · Fase 1 Injetora PA66 (Prioridade #1 do Pareto: 52,6% das perdas!)",
                DowntimeSec = 45,
                GuideDoingNow = "Atacar a MAIOR causa do Pareto 80/20: Troca de Molde na Fase 1 (150 s -> 45 s)!",
                GuideImportance = "Só esta 1 melhoria já corta 105 s (36,8% das paradas totais) — batendo a meta de 30%!",
                GuideNextDest = "Melhoria [1] · Fase 1 Injetora PA66 (Galpão 1)",
                CardStory = "Pelo Gráfico de Pareto (80/20) do Encontro 03, a Fase 1 (Injetora PA66) foi disparada a MAIOR causa de parada: 150 segundos (mais da metade de toda a perda!).\n\nAPR DE SEGURANÇA (NR-12): antes de mexer no molde, trave a porta de proteção NR-12, use Luvas Anticorte e pré-posicione o molde reserva na Talha SMED com a máquina ainda rodando o lote anterior!",
                Question = "Qual ação aplica o Princípio de Pareto + APR segura para derrubar a troca de molde de 150 s para 45 s?",
                Options = new[]
                {
                    "Preparar molde e chaves ANTES de parar a máquina (com trava NR-12 e Luva Anticorte no momento da troca)",
                    "Desligar o sensor da porta NR-12 para trocar o molde com a máquina ligada",
                    "Ignorar a Fase 1 e focar só nos 30 s da Qualidade"
                },
                CorrectIdx = 0,
                WrongHint = "Lembre da APR: jamais burlar a trava NR-12! Prepare tudo fora antes da parada e troque o molde com segurança.",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 2,
                ItemId = "E04_Imp_2_Expedicao",
                ShortTitle = "Melhoria 2/4 · Expedição & Baia WMS (60 s -> 15 s)",
                SectorLocation = "Galpão 2 · Docas de Expedição Final (2ª Causa do Pareto: 21,1% das perdas!)",
                DowntimeSec = 15,
                GuideDoingNow = "Atacar a 2ª maior causa do Pareto: Pilha/WIP na Expedição do Galpão 2 (60 s -> 15 s)!",
                GuideImportance = "Somando Melhorias 1 + 2, você já elimina 150 s (-52,6% das paradas totais)!",
                GuideNextDest = "Melhoria [2] · Docas de Expedição (Galpão 2)",
                CardStory = "Você chegou à Expedição do Galpão 2 (2ª maior causa no Pareto: 60 s perdidos com pilha de caixas paradas).\n\nAPR DE SEGURANÇA (NR-11): em área de empilhadeiras e paleteiras, respeite a faixa verde de pedestre, use Capacete + Colete Refletivo e sincronize a liberação no Tablet de Pulso com a Baia WMS para o lote sair sem formar fila!",
                Question = "Como reduzir os 60 s de espera na Expedição mantendo 100% de segurança NR-11?",
                Options = new[]
                {
                    "Empilhar caixas no meio da faixa de empilhadeira para ganhar espaço",
                    "Usar o Tablet de Pulso integrado à Baia WMS para liberar a rota antes do lote chegar e respeitar faixas NR-11",
                    "Correr atrás da empilhadeira carregando caixas à mão"
                },
                CorrectIdx = 1,
                WrongHint = "Fluxo puxado + Tablet WMS elimina a fila de caixas respeitando 100% as faixas de segurança NR-11!",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 3,
                ItemId = "E04_Imp_3_Manutencao",
                ShortTitle = "Melhoria 3/4 · Manutenção & Gargalo (45 s -> 15 s)",
                SectorLocation = "Galpão 1 (Oeste) · Oficina de Manutenção (3ª Causa do Pareto: 15,8%!)",
                DowntimeSec = 15,
                GuideDoingNow = "Atacar a 3ª causa do Pareto: desvio na Manutenção que travou o Gargalo Fase 2 (45 s -> 15 s)!",
                GuideImportance = "Proteger o Gargalo (Fase 2) aumenta a produção de toda a fábrica!",
                GuideNextDest = "Melhoria [3] · Oficina de Manutenção (Térreo Oeste)",
                CardStory = "Na Jornada do Encontro 03, a Fase 2 (Gargalo) parou 45 segundos esperando ferramenta e liberação na Manutenção!\n\nAPR DE SEGURANÇA (NR-10): antes de ajustar qualquer painel ou chave, verifique cabos protegidos na eletrocalha aérea e instale um Quadro Sombra com o kit de chaves fixo perto da Fase 2!",
                Question = "Qual melhoria evita que o operador abandone o Gargalo (Fase 2) para cruzar a fábrica atrás de ferramentas?",
                Options = new[]
                {
                    "Deixar o kit básico de chaves identificado em Quadro Sombra (5S) no posto e check preventivo antes do turno",
                    "Deixar fios soltos no chão para ligar ferramentas improvisadas",
                    "Mandar o operador correr mais rápido até a Manutenção"
                },
                CorrectIdx = 0,
                WrongHint = "Quadro Sombra perto do posto (5S Seiton) + preventivo antes do turno elimina a caminhada e mantém NR-10 segura!",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            },
            new StepSpec
            {
                StepNum = 4,
                ItemId = "E04_Imp_4_Qualidade",
                ShortTitle = "Melhoria 4/4 · Sala de Qualidade (30 s -> 10 s)",
                SectorLocation = "Galpão 1 (Norte) · Sala de Qualidade (4ª Causa do Pareto: 10,5%!)",
                DowntimeSec = 10,
                GuideDoingNow = "Concluir a 4ª melhoria do Pareto na Sala de Qualidade (30 s -> 10 s) e fechar o Bloco 1!",
                GuideImportance = "Total de paradas cai de 285 s -> 85 s (-70,2%) e sincroniza direto no Gráfico Pareto do ERP!",
                GuideNextDest = "Melhoria [4] · Sala de Qualidade (Faixa Norte G1)",
                CardStory = "Última melhoria do Bloco 1! Na Sala de Qualidade, as 3 carcaças com rebarba causavam 30 s de parada e desvios.\n\nCom a conferência visual rápida logo na saída da Injetora (usando luvas de proteção ao inspecionar rebarbas), o problema é barrado na origem — derrubando as paradas totais da fábrica de 285 s para apenas 85 s (-70,2% de redução!)",
                Question = "Ao comprovar queda de 285 s para 85 s (-70,2%), o que você provou no Fechamento do Bloco 1 (SP1)?",
                Options = new[]
                {
                    "Que priorizar pelo Pareto (80/20) + aplicar APR antes de agir superou a meta de >= 30% com segurança!",
                    "Que não precisa mais fazer APR nos próximos encontros",
                    "Que a fábrica não precisa medir OEE"
                },
                CorrectIdx = 0,
                WrongHint = "Priorização pelo Pareto 80/20 + APR preventiva = melhoria comprovada (-70,2%) sem acidentes!",
                CarryAfterConfirm = CarryItemKind.None,
                TriggerWristBeep = true
            }
        };

        private Canvas _canvas;
        private RectTransform _canvasRt;

        // Card Guia Fixo na tela (durante o Encontro 03)
        private GameObject _guideRoot;
        private RectTransform _guideRt;
        private Text _txtGuideHeader;
        private Text _txtGuideCarry;
        private Text _txtGuideDoing;
        private Text _txtGuideNext;
        private Image _imgGuideSpeak;
        private Text _txtGuideSpeak;

        // Modal da Etapa ao apertar [E]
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
        private Text _txtFeedback;
        private Image _imgFeedbackBg;
        private GameObject _feedbackBox;
        private Text _txtConfirmBtn;
        private Text _txtExpandBtn;
        private Image _imgModalSpeak;
        private Text _txtModalSpeak;
        private GameObject _btnOpenErpGo;
        private ScrollRect _scrollRect;

        private readonly Button[] _optBtns = new Button[3];
        private readonly Image[] _optImgs = new Image[3];
        private readonly Text[] _optTxts = new Text[3];

        private MvpInteractable _activeTarget;
        private MvpPlayerController _player;
        private SimulationRunner _runner;
        private StepSpec _currentSpec;
        private bool _isE04Mode;
        private int _sel = -1;
        private bool _alreadyDone;
        private bool _isExpanded;
        private int _openedFrame;
        private float _guideTick;
        private readonly Dictionary<int, Transform> _stepTransforms = new Dictionary<int, Transform>();
        private readonly Dictionary<int, Transform> _e04StepTransforms = new Dictionary<int, Transform>();

        private void Awake()
        {
            Instance = this;
        }

        private void Start()
        {
            _runner = FindFirstObjectByType<SimulationRunner>();
            _player = FindFirstObjectByType<MvpPlayerController>();
            BuildUi();
        }

        private void OnDestroy()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            if (Instance == this) Instance = null;
        }

        private void BuildUi()
        {
            var cGo = new GameObject("PraxisVirtual_JourneyE03_Canvas");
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

            BuildLiveJourneyGuideHud(cGo.transform);
            BuildStepModal(cGo.transform);
        }

        private void BuildLiveJourneyGuideHud(Transform root)
        {
            // Card Guia auto-ajustável no canto superior esquerdo (abaixo da TopBar — NUNCA corta texto!)
            _guideRoot = PraxisUiKit.MakeRoundedPanel("JourneyE03_GuideCard", root, new Color(0.045f, 0.080f, 0.145f, 0.93f), useSmallRadius: false, raycast: false);
            _guideRt = _guideRoot.GetComponent<RectTransform>();
            PraxisUiKit.SetRect(_guideRoot, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(16, -78), new Vector2(510, 224));
            PraxisUiKit.AddBorderOutline(_guideRoot.transform, new Color(0.98f, 0.54f, 0.14f, 0.85f));

            var gVlg = _guideRoot.AddComponent<VerticalLayoutGroup>();
            gVlg.padding = new RectOffset(12, 12, 10, 12);
            gVlg.spacing = 8f;
            gVlg.childControlWidth = true;
            gVlg.childControlHeight = true;
            gVlg.childForceExpandWidth = true;
            gVlg.childForceExpandHeight = false;
            var gFitter = _guideRoot.AddComponent<ContentSizeFitter>();
            gFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            // Linha de cabeçalho + Botão de Áudio [Ouvir / Parar]
            var hdr = PraxisUiKit.MakeRoundedPanel("GHdr", _guideRoot.transform, new Color(0.14f, 0.22f, 0.34f, 0.96f), useSmallRadius: true, raycast: false);
            var hdrLe = hdr.AddComponent<LayoutElement>();
            hdrLe.minHeight = 36f;
            hdrLe.preferredHeight = 36f;

            _txtGuideHeader = PraxisUiKit.MakeText("GTitle", hdr.transform, "JORNADA OP-408  ·  ETAPA 1 DE 8", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.MiddleLeft);
            PraxisUiKit.SetRect(_txtGuideHeader.gameObject, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0, 0.5f), new Vector2(10, 0), new Vector2(-104, 0));

            var bSpeak = PraxisUiKit.MakeButton("BtnGuideSpeak", hdr.transform, "Ouvir", new Color(0.08f, 0.44f, 0.76f, 1f), Color.white, 13, ToggleSpeakGuide);
            PraxisUiKit.SetRect(bSpeak, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-6, 0), new Vector2(82, 26));
            _imgGuideSpeak = bSpeak.GetComponent<Image>();
            _txtGuideSpeak = bSpeak.GetComponentInChildren<Text>();

            _txtGuideCarry = MakeLayoutLabel(_guideRoot.transform, "GCarry", "[PULSO] Mãos livres (Tablet de Pulso ativo)", 13, FontStyle.Bold, PraxisUiKit.ColCyan);
            _txtGuideCarry.lineSpacing = 1.15f;

            _txtGuideDoing = MakeLayoutLabel(_guideRoot.transform, "GDoing", "", 14, FontStyle.Normal, PraxisUiKit.ColTextMain);
            _txtGuideDoing.lineSpacing = 1.24f;

            var nextBox = MakeContentCard(_guideRoot.transform, "GNextBox", new Color(0.06f, 0.26f, 0.20f, 0.94f), 8);
            _txtGuideNext = MakeLayoutLabel(nextBox.transform, "GNext", ">> Vá para: Ponto [1]", 14, FontStyle.Bold, new Color(0.78f, 0.99f, 0.88f));
            _txtGuideNext.lineSpacing = 1.18f;

            _guideRoot.SetActive(false);
        }

        private void BuildStepModal(Transform root)
        {
            _veilRoot = new GameObject("DiagStop_Veil", typeof(RectTransform), typeof(Image));
            _veilRoot.transform.SetParent(root, false);
            PraxisUiKit.StretchFull(_veilRoot);
            _veilRoot.GetComponent<Image>().color = new Color(0.02f, 0.04f, 0.08f, 0.44f);

            _cardRoot = PraxisUiKit.MakeRoundedPanel("DiagStop_Card", _veilRoot.transform, PraxisUiKit.ColBgDark, useSmallRadius: false, raycast: true);
            _cardRt = _cardRoot.GetComponent<RectTransform>();
            PraxisUiKit.SetRect(_cardRoot, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(920f, 620f));
            PraxisUiKit.AddBorderOutline(_cardRoot.transform, new Color(0.96f, 0.56f, 0.14f, 0.85f));

            var hdr = PraxisUiKit.MakeRoundedPanel("Header", _cardRoot.transform, PraxisUiKit.ColCardAlt, useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(hdr, new Vector2(0, 1), new Vector2(1, 1), new Vector2(0.5f, 1), new Vector2(0, -10), new Vector2(-20, 78));
            _dragger = DraggableUiPanel.Attach(hdr, _cardRt);

            _txtBadge = PraxisUiKit.MakeText("Badge", hdr.transform, "ETAPA 1 DE 8", 13, FontStyle.Bold, PraxisUiKit.ColAmber, TextAnchor.UpperLeft);
            PraxisUiKit.SetRect(_txtBadge.gameObject, new Vector2(0, 1), new Vector2(0.52f, 1), new Vector2(0, 1), new Vector2(16, -8), new Vector2(0, 20));

            _txtCounter = PraxisUiKit.MakeText("Counter", hdr.transform, "JORNADA OP-408: 0/8", 13, FontStyle.Bold, PraxisUiKit.ColEmerald, TextAnchor.UpperRight);
            PraxisUiKit.SetRect(_txtCounter.gameObject, new Vector2(0.42f, 1), new Vector2(1, 1), new Vector2(1, 1), new Vector2(-236, -8), new Vector2(0, 20));

            _txtTitle = PraxisUiKit.MakeText("Title", hdr.transform, "Etapa da Jornada", 21, FontStyle.Bold, PraxisUiKit.ColTextMain, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtTitle.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 24), new Vector2(-248, 30));

            _txtSector = PraxisUiKit.MakeText("Sector", hdr.transform, "Setor | Arraste para mover", 13, FontStyle.Normal, PraxisUiKit.ColTextMuted, TextAnchor.LowerLeft);
            PraxisUiKit.SetRect(_txtSector.gameObject, new Vector2(0, 0), new Vector2(1, 0), new Vector2(0, 0), new Vector2(16, 5), new Vector2(-248, 18));

            var bModalSpeak = PraxisUiKit.MakeButton("BtnModalSpeak", hdr.transform, "Ouvir", new Color(0.08f, 0.44f, 0.76f, 1f), Color.white, 13, ToggleSpeakModal);
            PraxisUiKit.SetRect(bModalSpeak, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-132, 0), new Vector2(90, 34));
            _imgModalSpeak = bModalSpeak.GetComponent<Image>();
            _txtModalSpeak = bModalSpeak.GetComponentInChildren<Text>();

            var bExpand = PraxisUiKit.MakeButton("BtnExpand", hdr.transform, "Ampliar", new Color(0.11f, 0.28f, 0.44f, 1f), Color.white, 13, ToggleExpand);
            PraxisUiKit.SetRect(bExpand, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-50, 0), new Vector2(74, 34));
            _txtExpandBtn = bExpand.GetComponentInChildren<Text>();

            var bClose = PraxisUiKit.MakeButton("BtnClose", hdr.transform, "X", new Color(0.36f, 0.14f, 0.18f, 1f), Color.white, 15, Close);
            PraxisUiKit.SetRect(bClose, new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-10, 0), new Vector2(34, 34));

            var bodyPanel = PraxisUiKit.MakeRoundedPanel("BodyPanel", _cardRoot.transform, new Color(0.06f, 0.095f, 0.16f, 0.85f), useSmallRadius: true, raycast: true);
            PraxisUiKit.SetRect(bodyPanel, new Vector2(0, 0), new Vector2(1, 1), new Vector2(0.5f, 0.5f), new Vector2(0, -12), new Vector2(-24, -176));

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
            crt.sizeDelta = new Vector2(0, 460);

            var vlg = content.GetComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(18, 18, 16, 18);
            vlg.spacing = 12f;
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

            var storyBox = MakeContentCard(content.transform, "StoryBox", new Color(0.24f, 0.13f, 0.05f, 0.96f), 14);
            MakeLayoutLabel(storyBox.transform, "StoryLbl", "O QUE ESTÁ ACONTECENDO NESTA ETAPA:", 13, FontStyle.Bold, PraxisUiKit.ColAmber);
            _txtStory = MakeLayoutLabel(storyBox.transform, "StoryBody", "", 16, FontStyle.Normal, PraxisUiKit.ColTextMain);
            _txtStory.lineSpacing = 1.32f;

            var qBox = MakeContentCard(content.transform, "QBox", PraxisUiKit.ColCard, 12);
            _txtQ1 = MakeLayoutLabel(qBox.transform, "QTitle", "Pergunta:", 17, FontStyle.Bold, PraxisUiKit.ColTextMain);
            _txtQ1.lineSpacing = 1.25f;
            for (int i = 0; i < 3; i++)
            {
                int idx = i;
                MakeOptionButton(qBox.transform, $"Opt_{i}", () => { if (!_alreadyDone) { _sel = idx; IndustrialAudioEngine.PlayUiClick(); RefreshColors(); } }, out _optBtns[i], out _optImgs[i], out _optTxts[i]);
            }

            _feedbackBox = MakeContentCard(content.transform, "FeedbackBox", new Color(0.06f, 0.25f, 0.18f, 0.96f), 14);
            _imgFeedbackBg = _feedbackBox.GetComponent<Image>();
            _txtFeedback = MakeLayoutLabel(_feedbackBox.transform, "FeedbackTxt", "", 15, FontStyle.Bold, Color.white);
            _txtFeedback.lineSpacing = 1.32f;
            _feedbackBox.SetActive(false);

            var btnCancel = PraxisUiKit.MakeButton("BtnCancel", _cardRoot.transform, "Fechar [ESC]", PraxisUiKit.ColCardAlt, PraxisUiKit.ColTextMain, 15, Close);
            PraxisUiKit.SetRect(btnCancel, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(14, 14), new Vector2(145, 46));

            _btnOpenErpGo = PraxisUiKit.MakeButton("BtnOpenErpDone", _cardRoot.transform, "Abrir Meu Relatório no PRAXIS ERP ->", new Color(0.06f, 0.44f, 0.76f, 1f), Color.white, 15, OpenErpFromModal);
            PraxisUiKit.SetRect(_btnOpenErpGo, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(-20, 14), new Vector2(325, 46));
            _btnOpenErpGo.SetActive(false);

            var btnConfirmGo = PraxisUiKit.MakeButton("BtnConfirm", _cardRoot.transform, "Confirmar Etapa & Avançar", PraxisUiKit.ColEmeraldDark, Color.white, 16, ConfirmStep);
            PraxisUiKit.SetRect(btnConfirmGo, new Vector2(1, 0), new Vector2(1, 0), new Vector2(1, 0), new Vector2(-14, 14), new Vector2(290, 46));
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
            t.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1f;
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
            v.padding = new RectOffset(16, 16, 12, 12);
            v.childControlWidth = true;
            v.childControlHeight = true;
            v.childForceExpandWidth = true;
            v.childForceExpandHeight = false;

            label = PraxisUiKit.MakeText("OptLbl", go.transform, "Opção", 15, FontStyle.Normal, PraxisUiKit.ColTextMain, TextAnchor.MiddleLeft);
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.lineSpacing = 1.24f;
            go.AddComponent<LayoutElement>().minHeight = 48f;
        }

        public void Open(MvpInteractable target, MvpPlayerController player, SimulationRunner runner)
        {
            if (target == null || runner == null || runner.Session == null) return;
            string cen = runner.Session.cenarioAtivo ?? "";
            bool isE04 = cen == "B1_DEPOIS";
            StepSpec found = null;
            if (isE04)
            {
                int e04Num = GetE04StepNumberForItemId(target.itemId);
                if (e04Num <= 0 || e04Num > E04Steps.Length) return;
                found = E04Steps[e04Num - 1];
                int activeE04 = GetCurrentE04StepNumber(runner.Session);
                if (found.StepNum > activeE04)
                {
                    IndustrialAudioEngine.PlayChime(false);
                    if (player != null)
                        player.ShowToast($"Siga a ordem do Pareto (80/20)! Vá primeiro à Melhoria [{activeE04}]: {E04Steps[activeE04 - 1].ShortTitle}.", 5.5f);
                    return;
                }
            }
            else
            {
                for (int i = 0; i < Steps.Length; i++)
                    if (Steps[i].ItemId == target.itemId) { found = Steps[i]; break; }
                if (found == null) return;

                int activeStep = GetCurrentStepNumber(runner.Session);
                if (found.StepNum > activeStep)
                {
                    IndustrialAudioEngine.PlayChime(false);
                    if (player != null)
                        player.ShowToast($"Siga a sequência! Vá primeiro ao Ponto [{activeStep}]: {Steps[activeStep - 1].ShortTitle}.", 5.5f);
                    return;
                }
            }

            _isE04Mode = isE04;
            _activeTarget = target;
            _player = player;
            _runner = runner;
            _currentSpec = found;
            _openedFrame = Time.frameCount;

            var s = runner.Session;
            _alreadyDone = s.missoesBlocos != null && s.missoesBlocos.TryGetValue(_currentSpec.ItemId, out var v) && v is bool b && b;
            _sel = _alreadyDone ? _currentSpec.CorrectIdx : -1;

            if (_dragger != null) _dragger.ResetDragFlag();
            RefreshContent();
            if (_veilRoot != null) _veilRoot.SetActive(true);
            ApplyResponsiveSize();
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 1f;
            IndustrialAudioEngine.PlayUiClick();
            SpeakCurrentModal();
        }

        public void Close()
        {
            NpcVoiceSynthesizer.StopSpeaking();
            _activeTarget = null;
            _currentSpec = null;
            if (_veilRoot != null) _veilRoot.SetActive(false);
            RefreshSpeakButtonsVisual();
        }

        private void ToggleSpeakGuide()
        {
            IndustrialAudioEngine.PlayUiClick();
            if (NpcVoiceSynthesizer.IsSpeaking)
            {
                NpcVoiceSynthesizer.StopSpeaking();
                RefreshSpeakButtonsVisual();
                return;
            }
            if (_runner == null || _runner.Session == null) return;
            var s = _runner.Session;
            bool isE04 = s.cenarioAtivo == "B1_DEPOIS";
            if (!s.epiEquipado)
            {
                string prep = isE04
                    ? "Encontro 04: Pareto 80 20 e APR. Antes de aplicar as 4 melhorias, equipe seus EPIs de segurança no Vestiário!"
                    : "Jornada do Lote OP 408. Antes de entrar na fábrica, passe pela Recepção de Segurança, troque a roupa no vestiário e equipe seu Kit Básico de EPI. Depois aperte T para ligar a trilha espaguete.";
                NpcVoiceSynthesizer.Speak(prep, false);
                RefreshSpeakButtonsVisual();
                return;
            }
            if (isE04)
            {
                int e04Num = GetCurrentE04StepNumber(s);
                if (e04Num > E04Steps.Length)
                {
                    NpcVoiceSynthesizer.Speak("Parabéns! Todas as 4 melhorias do Pareto foram aplicadas, reduzindo as paradas de 285 para 85 segundos, uma queda de 70 por cento! Tudo já foi sincronizado no PRAXIS ERP.", false);
                    RefreshSpeakButtonsVisual();
                    return;
                }
                var st4 = E04Steps[e04Num - 1];
                NpcVoiceSynthesizer.Speak($"Melhoria {e04Num} de 4. {st4.GuideDoingNow} Importância: {st4.GuideImportance} Vá para: {st4.GuideNextDest}.", false);
                RefreshSpeakButtonsVisual();
                return;
            }
            int stepNum = GetCurrentStepNumber(s);
            if (stepNum > Steps.Length)
            {
                NpcVoiceSynthesizer.Speak("Parabéns! Você concluiu todas as 8 etapas da Jornada do Lote OP 408! Seus dados e o Espaguete já foram enviados automaticamente para o PRAXIS ERP.", false);
                RefreshSpeakButtonsVisual();
                return;
            }
            var st = Steps[stepNum - 1];
            NpcVoiceSynthesizer.Speak($"Etapa {stepNum} de 8. {st.GuideDoingNow} Importância: {st.GuideImportance} Vá para: {st.GuideNextDest}.", false);
            RefreshSpeakButtonsVisual();
        }

        private void ToggleSpeakModal()
        {
            IndustrialAudioEngine.PlayUiClick();
            if (NpcVoiceSynthesizer.IsSpeaking)
            {
                NpcVoiceSynthesizer.StopSpeaking();
                RefreshSpeakButtonsVisual();
                return;
            }
            SpeakCurrentModal();
        }

        private void SpeakCurrentModal()
        {
            if (_currentSpec == null) return;
            int total = _isE04Mode ? E04Steps.Length : Steps.Length;
            string kindLbl = _isE04Mode ? "Melhoria" : "Etapa";
            string speech = $"{kindLbl} {_currentSpec.StepNum} de {total}: {_currentSpec.ShortTitle}. {_currentSpec.CardStory} Pergunta: {_currentSpec.Question}";
            NpcVoiceSynthesizer.Speak(speech, false);
            RefreshSpeakButtonsVisual();
        }

        private void RefreshSpeakButtonsVisual()
        {
            bool speaking = NpcVoiceSynthesizer.IsSpeaking;
            Color col = speaking ? new Color(0.74f, 0.18f, 0.18f, 1f) : new Color(0.08f, 0.44f, 0.76f, 1f);
            string lbl = speaking ? "Parar" : "Ouvir";
            if (_imgGuideSpeak != null) _imgGuideSpeak.color = col;
            if (_txtGuideSpeak != null) _txtGuideSpeak.text = lbl;
            if (_imgModalSpeak != null) _imgModalSpeak.color = col;
            if (_txtModalSpeak != null) _txtModalSpeak.text = lbl;
        }

        public void ResetJourneyCarry()
        {
            Close();
            if (PlayerCarryAndWristTablet.Instance != null)
                PlayerCarryAndWristTablet.Instance.SetCarryItem(CarryItemKind.None);
        }

        private void Update()
        {
            if (_activeTarget != null)
            {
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

            _guideTick += Time.unscaledDeltaTime;
            if (_guideTick >= 0.30f)
            {
                _guideTick = 0f;
                RefreshLiveGuideHud();
                RefreshSpeakButtonsVisual();
            }
        }

        private void RefreshLiveGuideHud()
        {
            if (_guideRoot == null) return;
            if (_runner == null) _runner = FindFirstObjectByType<SimulationRunner>();
            if (_player == null) _player = FindFirstObjectByType<MvpPlayerController>();

            string cen = (_runner != null && _runner.Session != null) ? (_runner.Session.cenarioAtivo ?? "") : "";
            bool isE03 = cen == "B1_ANTES";
            bool isE04 = cen == "B1_DEPOIS";
            bool show = (isE03 || isE04)
                        && !MvpIndustrialHud.IsUiBlockingMovement
                        && !IsOpen;
            if (_guideRoot.activeSelf != show) _guideRoot.SetActive(show);
            if (!show) return;

            // Garante largura confortável sem estourar telas estreitas (celular/tablet)
            if (_guideRt != null && _canvasRt != null)
            {
                float maxW = Mathf.Max(320f, _canvasRt.rect.width - 36f);
                float targetW = Mathf.Min(510f, maxW);
                if (Mathf.Abs(_guideRt.sizeDelta.x - targetW) > 2f)
                    _guideRt.sizeDelta = new Vector2(targetW, _guideRt.sizeDelta.y);
            }

            var s = _runner.Session;
            if (!s.epiEquipado)
            {
                _txtGuideHeader.text = isE04 ? "PARETO 80/20 & APR  ·  SEGURANÇA 1o" : "JORNADA OP-408  ·  PREPARAÇÃO";
                _txtGuideCarry.text = isE04
                    ? "[APR] Passo inicial: Equipar EPIs NR-06/NR-11/NR-12 no Vestiário"
                    : "[PULSO] Passo inicial: Trocar roupa e equipar Kit Básico NR-06";
                _txtGuideDoing.text = isE04
                    ? "Pela APR, nenhuma melhoria começa sem EPIs! Passe no Vestiário/Dispenser e depois siga os 4 anéis verdes numerados na ordem do Pareto 80/20!"
                    : "Antes de entrar no chão de fábrica, passe pela Recepção SST e equipe seu Kit Básico no Dispenser NR-06. Depois aperte [T] para ligar o rastro Espaguete!";
                _txtGuideNext.text = ">> Próximo: Vestiário & Dispenser de EPIs NR-06";
                return;
            }

            if (isE04)
            {
                int e04Step = GetCurrentE04StepNumber(s);
                int done4 = CountE04Completed(s);
                int curParada = CalcE04RemainingDowntimeSec(s);
                double redPct = Math.Round((285.0 - curParada) * 100.0 / 285.0, 1);
                if (e04Step > E04Steps.Length)
                {
                    _txtGuideHeader.text = "PARETO CONCLUÍDO (4/4)  ·  META >= 30% BATIDA!";
                    _txtGuideCarry.text = $"[OK] Paradas: 285 s -> {curParada} s (-{redPct:0.0}%) | Sincronizado no ERP!";
                    _txtGuideDoing.text = "Todas as 4 melhorias priorizadas pelo Pareto 80/20 foram aplicadas com segurança (APR)! Seu Gráfico Pareto Antes x Depois já está pronto no PRAXIS ERP!";
                    _txtGuideNext.text = ">> Confira OEE [O] e clique em 'Abrir PRAXIS ERP' (canto direito)!";
                    return;
                }
                var st4 = E04Steps[e04Step - 1];
                string dist4 = "";
                Transform tf4 = FindE04StepTransform(e04Step);
                if (tf4 != null && _player != null) dist4 = $"  ({Vector3.Distance(_player.transform.position, tf4.position):0} m)";
                _txtGuideHeader.text = $"PARETO 80/20  ·  MELHORIA {e04Step} DE 4  (Paradas: {curParada}s)";
                _txtGuideCarry.text = $"[META >= 30%] Redução atual: -{redPct:0.0}% ({done4}/4 melhorias)";
                _txtGuideDoing.text = $"{st4.GuideDoingNow}\nImportância: {st4.GuideImportance}";
                _txtGuideNext.text = $">> Vá para: {st4.GuideNextDest}{dist4}";
                return;
            }

            int stepNum = GetCurrentStepNumber(s);
            string carryText = PlayerCarryAndWristTablet.Instance != null
                ? PlayerCarryAndWristTablet.Instance.CurrentCarryLabel
                : "Mãos livres (Tablet de Pulso ativo)";
            string trailFlag = (_player != null && _player.showSpaghettiTrail) ? "Trilha [T]: ON" : "Ligue Trilha [T]!";

            if (stepNum > Steps.Length)
            {
                _txtGuideHeader.text = "JORNADA CONCLUÍDA (8/8)  ·  SINCRONIZADO!";
                _txtGuideCarry.text = $"[OK] Espaguete: {s.distanciaAntesM:0.0} m  |  Enviado ao PRAXIS ERP!";
                _txtGuideDoing.text = "Você completou toda a jornada do Lote OP-408 (Docas -> Baia WMS -> Almoxarifado -> PCP -> Fases 1-3 -> Manutenção -> Qualidade -> Expedição)!";
                _txtGuideNext.text = ">> Confira OEE [O] e clique em 'Abrir PRAXIS ERP' (canto direito)!";
                return;
            }

            var st = Steps[stepNum - 1];
            string distSuffix = "";
            Transform targetTf = FindStepTransform(stepNum, st.ItemId);
            if (targetTf != null && _player != null)
            {
                float d = Vector3.Distance(_player.transform.position, targetTf.position);
                distSuffix = $"  ({d:0} m)";
            }

            _txtGuideHeader.text = $"JORNADA OP-408  ·  ETAPA {stepNum} DE 8  ({trailFlag})";
            _txtGuideCarry.text = $"[PULSO] {carryText}";
            _txtGuideDoing.text = $"{st.GuideDoingNow}\nImportância: {st.GuideImportance}";
            _txtGuideNext.text = $">> Vá para: {st.GuideNextDest}{distSuffix}";
        }

        private Transform FindE04StepTransform(int e04StepNum)
        {
            if (e04StepNum < 1 || e04StepNum > E04SceneItemIds.Length) return null;
            if (_e04StepTransforms.TryGetValue(e04StepNum, out var cached) && cached != null) return cached;
            string sid = E04SceneItemIds[e04StepNum - 1];
            for (int i = 0; i < MvpInteractable.All.Count; i++)
            {
                var it = MvpInteractable.All[i];
                if (it != null && it.itemId == sid)
                {
                    _e04StepTransforms[e04StepNum] = it.transform;
                    return it.transform;
                }
            }
            return null;
        }

        public static int CalcE04RemainingDowntimeSec(SimSessionState s)
        {
            if (s == null || s.missoesBlocos == null) return 285;
            bool Has(string k) => s.missoesBlocos.TryGetValue(k, out var v) && v is bool b && b;
            int f1 = Has("E04_Imp_1_Fase1") ? 45 : 150;
            int g2 = Has("E04_Imp_2_Expedicao") ? 15 : 60;
            int mn = Has("E04_Imp_3_Manutencao") ? 15 : 45;
            int ql = Has("E04_Imp_4_Qualidade") ? 10 : 30;
            return f1 + g2 + mn + ql;
        }

        private Transform FindStepTransform(int stepNum, string itemId)
        {
            if (_stepTransforms.TryGetValue(stepNum, out var cached) && cached != null) return cached;
            for (int i = 0; i < MvpInteractable.All.Count; i++)
            {
                var it = MvpInteractable.All[i];
                if (it != null && it.itemId == itemId)
                {
                    _stepTransforms[stepNum] = it.transform;
                    return it.transform;
                }
            }
            return null;
        }

        private void ApplyResponsiveSize()
        {
            if (_cardRt == null || _canvasRt == null) return;
            float availW = Mathf.Max(360f, _canvasRt.rect.width - 36f);
            float availH = Mathf.Max(360f, _canvasRt.rect.height - 96f);
            bool narrow = _canvasRt.rect.width < 1100f;
            float targetW = narrow ? availW : (_isExpanded ? 1120f : 920f);
            float targetH = narrow ? availH : (_isExpanded ? 780f : 620f);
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
            int totalSteps = _isE04Mode ? E04Steps.Length : Steps.Length;
            int doneCount = _isE04Mode ? CountE04Completed(_runner.Session) : CountCompleted(_runner.Session);

            if (_txtBadge != null)
            {
                if (_isE04Mode)
                {
                    _txtBadge.text = _alreadyDone
                        ? $"[APLICADA] MELHORIA {_currentSpec.StepNum} DE 4 · PARETO 80/20"
                        : $"MELHORIA {_currentSpec.StepNum} DE 4 · PARETO 80/20 + APR";
                    _txtBadge.color = PraxisUiKit.ColEmerald;
                }
                else
                {
                    string extra = _currentSpec.DowntimeSec > 0 ? $" · PARADA {_currentSpec.DowntimeSec} s" : "";
                    _txtBadge.text = _alreadyDone ? $"[CONCLUÍDA] ETAPA {_currentSpec.StepNum} DE 8{extra}" : $"ETAPA {_currentSpec.StepNum} DE 8{extra}";
                    _txtBadge.color = _alreadyDone ? PraxisUiKit.ColEmerald : PraxisUiKit.ColAmber;
                }
            }
            if (_txtCounter != null) _txtCounter.text = _isE04Mode ? $"PARETO E04: {doneCount}/4" : $"JORNADA OP-408: {doneCount}/8";
            if (_txtTitle != null) _txtTitle.text = _currentSpec.ShortTitle;
            if (_txtSector != null) _txtSector.text = $"{_currentSpec.SectorLocation}  |  Arraste para mover";
            if (_txtStory != null) _txtStory.text = _currentSpec.CardStory;
            if (_txtQ1 != null) _txtQ1.text = _currentSpec.Question;

            for (int i = 0; i < 3; i++)
                if (_optTxts[i] != null) _optTxts[i].text = $"{(char)('A' + i)})  {_currentSpec.Options[i]}";

            RefreshColors();

            if (_alreadyDone)
            {
                bool allDone = doneCount >= totalSteps;
                string msg;
                if (_isE04Mode)
                {
                    int rem = CalcE04RemainingDowntimeSec(_runner.Session);
                    double red = Math.Round((285.0 - rem) * 100.0 / 285.0, 1);
                    msg = allDone
                        ? $"PARETO 4/4 CONCLUÍDO! PARADAS: 285 s -> {rem} s (-{red:0.0}% · META >= 30% BATIDA!)\nO Gráfico de Pareto Antes x Depois e o OEE já foram SINCRONIZADOS AUTOMATICAMENTE no seu PRAXIS ERP (zero upload de CSV!). Clique abaixo para abrir o ERP e concluir a APR + Ficha SP1!"
                        : $"MELHORIA {_currentSpec.StepNum}/4 APLICADA! Paradas agora em {rem} s (-{red:0.0}%).\nSiga para a Melhoria [{_currentSpec.StepNum + 1}]: {E04Steps[_currentSpec.StepNum].ShortTitle}!";
                }
                else
                {
                    msg = allDone
                        ? $"JORNADA COMPLETA (8/8) · DISTÂNCIA: {_runner.Session.distanciaAntesM:0.0} m!\nSeus dados, OEE e a imagem do Espaguete já foram SINCRONIZADOS AUTOMATICAMENTE no seu PRAXIS ERP (zero upload de arquivo!). Clique abaixo para abrir o ERP e fazer a análise da Oficina SENAI!"
                        : $"ETAPA {_currentSpec.StepNum}/8 CONCLUÍDA!\nSiga agora para o Ponto [{_currentSpec.StepNum + 1}]: {Steps[_currentSpec.StepNum].ShortTitle} (o anel numerado já acendeu no piso!).";
                }
                ShowFeedback(true, msg);
                if (_txtConfirmBtn != null) _txtConfirmBtn.text = allDone ? "Concluir & Fechar" : (_isE04Mode ? $"Ir p/ Melhoria {_currentSpec.StepNum + 1} ->" : $"Ir para Etapa {_currentSpec.StepNum + 1} ->");
                if (_btnOpenErpGo != null) _btnOpenErpGo.SetActive(allDone);
            }
            else
            {
                if (_feedbackBox != null) _feedbackBox.SetActive(false);
                if (_btnOpenErpGo != null) _btnOpenErpGo.SetActive(false);
                if (_txtConfirmBtn != null) _txtConfirmBtn.text = _isE04Mode ? "Aplicar Melhoria & Avançar" : "Confirmar Etapa & Avançar";
            }
        }

        private void RefreshColors()
        {
            for (int i = 0; i < 3; i++)
            {
                if (_optImgs[i] == null) continue;
                if (_alreadyDone && _currentSpec != null && i == _currentSpec.CorrectIdx)
                    _optImgs[i].color = PraxisUiKit.ColCardSel;
                else if (_sel == i)
                    _optImgs[i].color = new Color(0.08f, 0.34f, 0.48f, 1f);
                else
                    _optImgs[i].color = PraxisUiKit.ColCardAlt;
            }
        }

        private void ConfirmStep()
        {
            if (_activeTarget == null || _currentSpec == null || _runner == null || _runner.Session == null) return;
            if (_alreadyDone) { Close(); return; }

            if (_sel < 0)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, "Selecione uma alternativa antes de confirmar esta etapa!");
                return;
            }
            if (_sel != _currentSpec.CorrectIdx)
            {
                IndustrialAudioEngine.PlayChime(false);
                ShowFeedback(false, $"Quase lá! {_currentSpec.WrongHint}");
                return;
            }

            var s = _runner.Session;
            s.missoesBlocos[_currentSpec.ItemId] = true;
            _activeTarget.MarkVisualFixed();

            if (PlayerCarryAndWristTablet.Instance != null)
            {
                PlayerCarryAndWristTablet.Instance.SetCarryItem(_currentSpec.CarryAfterConfirm);
                if (_currentSpec.TriggerWristBeep) PlayerCarryAndWristTablet.Instance.TriggerWristScanBeep();
            }

            var minimap = FindFirstObjectByType<PraxisMinimapAndExporter>();
            if (_isE04Mode)
            {
                // Cada melhoria do E04 corrige 2 obstáculos no motor de simulação para elevar o OEE ao vivo!
                int done4 = CountE04Completed(s);
                int remSec = CalcE04RemainingDowntimeSec(s);
                s.missoesBlocos["E04_PARETO_DEPOIS_SEG"] = remSec;
                string[] obsKeys = { "Obs_Corredor_01", "Obs_Hidrante_01", "Obs_Oleo_01", "Obs_Lixo_01", "Obs_Palete_01", "Obs_Carrinho_01", "Obs_Cabos_01", "Obs_QuadroGestao_01" };
                for (int k = 0; k < Mathf.Min(done4 * 2, obsKeys.Length); k++)
                {
                    s.obstaculosInspecionados[obsKeys[k]] = true;
                    s.obstaculosCorrigidos[obsKeys[k]] = true;
                }
                _runner.Engine.SyncModifiers(s);
                CriteriaEvaluator.Evaluate(s);
                _runner.SyncSessionOee();
                _runner.RecordAuditEvent("E04_MELHORIA_PARETO", $"Melhoria {_currentSpec.StepNum}/4 ({_currentSpec.ShortTitle}) aplicada — paradas agora em {remSec} s.");
                if (done4 >= 4) s.missoesBlocos["B1_E04_EXPORT_OK"] = true;
                _runner.SyncStateDirectlyToErp(minimap);

                _alreadyDone = true;
                IndustrialAudioEngine.PlayChime(true);
                RefreshContent();

                if (done4 >= 4)
                {
                    NpcVoiceSynthesizer.Speak("Parabéns! Todas as 4 melhorias do Pareto foram aplicadas, reduzindo as paradas de 285 para 85 segundos! Seu gráfico Pareto já foi sincronizado automaticamente no PRAXIS ERP!", false);
                    if (_player != null) _player.ShowToast("[PARETO E04 · 4/4 OK!] Paradas 285s -> 85s (-70,2%) sincronizadas no PRAXIS ERP!", 9.0f);
                }
                else
                {
                    var nxt4 = E04Steps[_currentSpec.StepNum];
                    NpcVoiceSynthesizer.Speak($"Melhoria {_currentSpec.StepNum} aplicada! Paradas reduzidas para {remSec} segundos. Siga agora para a melhoria {_currentSpec.StepNum + 1}: {nxt4.ShortTitle}.", false);
                    if (_player != null) _player.ShowToast($"[MELHORIA {_currentSpec.StepNum}/4 OK!] Próxima: Melhoria [{_currentSpec.StepNum + 1}] — {nxt4.ShortTitle}!", 7.0f);
                }
                RefreshSpeakButtonsVisual();
                if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 0f;
                return;
            }

            CriteriaEvaluator.Evaluate(s);
            _runner.SyncSessionOee();
            _runner.RecordAuditEvent("E03_ETAPA_JORNADA", $"Etapa {_currentSpec.StepNum}/8 ({_currentSpec.ShortTitle} · parada {_currentSpec.DowntimeSec}s) concluída.");

            int doneCount = CountCompleted(s);
            if (doneCount >= 8)
                s.missoesBlocos["B1_E03_EXPORT_OK"] = true;
            _runner.SyncStateDirectlyToErp(minimap);

            _alreadyDone = true;
            IndustrialAudioEngine.PlayChime(true);
            RefreshContent();

            if (doneCount >= 8)
            {
                NpcVoiceSynthesizer.Speak("Parabéns! Jornada de 8 etapas concluída! Seus dados, o OEE e o diagrama espaguete já foram sincronizados automaticamente no PRAXIS ERP!", false);
            }
            else
            {
                var nxt = Steps[_currentSpec.StepNum];
                NpcVoiceSynthesizer.Speak($"Etapa {_currentSpec.StepNum} concluída! Siga agora para o ponto {_currentSpec.StepNum + 1}: {nxt.ShortTitle}.", false);
            }
            RefreshSpeakButtonsVisual();

            if (_player != null)
            {
                if (doneCount >= 8)
                    _player.ShowToast("[JORNADA OP-408 · 8/8 CONCLUÍDA!] Relatório + Espaguete enviados AUTOMATICAMENTE para o PRAXIS ERP!", 9.0f);
                else
                    _player.ShowToast($"[ETAPA {_currentSpec.StepNum}/8 OK!] Próximo destino: Ponto [{_currentSpec.StepNum + 1}] — {Steps[_currentSpec.StepNum].ShortTitle}!", 7.0f);
            }
            if (_scrollRect != null) _scrollRect.verticalNormalizedPosition = 0f;
        }

        private void OpenErpFromModal()
        {
            if (_runner != null)
            {
                var minimap = FindFirstObjectByType<PraxisMinimapAndExporter>();
                _runner.SyncStateDirectlyToErp(minimap);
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
            string encCode = _isE04Mode ? "04" : "03";
            PraxisWebBridge.OpenUrl($"{baseOrigin}/erp.html?enc={encCode}&tab=form");
            Close();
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
