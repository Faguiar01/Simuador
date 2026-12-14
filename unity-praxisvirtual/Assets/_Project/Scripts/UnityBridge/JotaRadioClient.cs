using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Cliente HTTP assíncrono oficial para o proxy Gemini 2.5 Flash (https://portal-ensino.vercel.app/api/jota):
    /// - Envia o contrato EXATO de api/jota.js ({ contexto, historico }) e lê { ok, modelo, resposta }
    /// - Mantém memória multi-turno por NPC (até 8 trocas) e injeta telemetria LGPD + plano de aula do encontro ativo
    /// - Fallback inteligente por assunto caso o PC de laboratório esteja sem internet!
    /// </summary>
    public sealed class JotaRadioClient : MonoBehaviour
    {
        public const string DefaultProxyUrl = "https://portal-ensino.vercel.app/api/jota";
        public string proxyUrl = DefaultProxyUrl;
        public SimulationRunner runner;

        [Serializable]
        private sealed class ContextDto
        {
            public string persona;
            public string chefia;
            public string encCode;
            public string titulo;
            public string temporada;
            public string nrs;
            public string objetivo;
            public string focoTecnico;
            public string telemetriaResumo;
        }

        [Serializable]
        private sealed class HistoryEntryDto
        {
            public string role;
            public string text;
        }

        [Serializable]
        private sealed class JotaPayloadDto
        {
            public ContextDto contexto;
            public List<HistoryEntryDto> historico;
        }

        [Serializable]
        private sealed class JotaApiResponseDto
        {
            public bool ok;
            public string modelo;
            public string resposta;
            public string reply;
            public string error;
        }

        private readonly Dictionary<string, List<HistoryEntryDto>> _histories =
            new Dictionary<string, List<HistoryEntryDto>>();

        public void ClearHistory(string npcId)
        {
            if (!string.IsNullOrEmpty(npcId) && _histories.ContainsKey(npcId))
                _histories[npcId].Clear();
        }

        public void AskManager(string npcId, string npcPersona, string userMessage, Action<string> onReply)
        {
            StartCoroutine(SendCoroutine(npcId, npcPersona, userMessage, onReply));
        }

        private ContextDto BuildRichContext(string npcId, string persona)
        {
            var s = runner != null ? runner.Session : null;
            var snap = runner != null ? runner.LatestSnapshot : null;
            var meta = s != null ? SimulationRunner.GetScenarioMeta(s.cenarioAtivo) : SimulationRunner.OfficialScenarios[0];

            string tel = (s != null && snap != null)
                ? $"Aprendiz={s.equipe} | Encontro={meta.EncCode} ({s.cenarioAtivo}) | Rodada={s.rodadaAtual} | " +
                  $"EPIs={(s.epiEquipado ? "OK" : "PENDENTE")} | OEE={snap.Oee.GlobalPct:0.0}% (D:{snap.Oee.DisponibilidadePct:0}% P:{snap.Oee.PerformancePct:0}% Q:{snap.Oee.QualidadePct:0}%) | " +
                  $"Gargalo={snap.Gargalo} | WIP={snap.Little.Wip} pç | LeadTime={snap.Little.LeadTimeMin:0.0}m | SetupLinhaB={snap.SmedLinhaBSeg}s"
                : "Aprendiz=Aprendiz_01 | Modo=Unity6";

            return new ContextDto
            {
                persona = !string.IsNullOrWhiteSpace(persona) ? persona : "Supervisor Industrial SENAI",
                chefia = persona,
                encCode = meta != null ? meta.EncCode : "ENC 01",
                titulo = meta != null ? meta.Title : "Operação Industrial",
                temporada = "AIAP 2027 · UC Aprimoramento Profissional (2 Galpões: Produção + Logística)",
                nrs = "NR-01, NR-06, NR-10, NR-11, NR-12, NR-17, NR-23, NR-25, NR-26, CONAMA 275",
                objetivo = meta != null ? meta.ShortHint : "",
                focoTecnico = GetRoleFocus(npcId),
                telemetriaResumo = tel
            };
        }

        private static string GetRoleFocus(string npcId)
        {
            if (npcId == "NPC_ProfFabio")  return "Docente SENAI do Centro de Treinamento (Sala 4.0): explica o objetivo da UC Aprimoramento Profissional (80h, 20 encontros, AIAP CBO 7842-05), Capacidades Técnicas, Capacidades Socioemocionais (MSEP/BNCC), Conhecimentos dos 5 Blocos (NRs, 5S, OEE, Pareto, Ishikawa, Poka-Yoke, Ergonomia NR-17, LOTO 380V, Kanban/FIFO, SMED, CONAMA 275 e Smart 4.0) e como conduzir a jornada na fábrica.";
            if (npcId == "NPC_Fernanda")   return "SST, NR-06 (Dispenser EPIs com CA), EPC antes de EPI, LOTO 380V NR-10/12, NR-23 e CONAMA 275.";
            if (npcId == "NPC_Carlos")     return "Produção nas Linhas A/B/C, 5S, OEE, gargalos, SMED <= 55 s (Lab. Plásticos) e produtividade segura.";
            if (npcId == "NPC_Helena")     return "Escritório PCP (2º andar), programação de OPs, Kanban puxado, Supermercado FIFO, Lei de Little e qualidade/quarentena.";
            if (npcId == "NPC_Manutencao") return "Departamento de Manutenção sob o mezanino, bloqueio LOTO 380V (4 passos), manutenção preventiva, MTBF/MTTR e sensores Smart 4.0.";
            if (npcId == "NPC_Logistica")  return "Centro Logístico (Galpão 2), recebimento e conferência NF/OP, porta-paletes, picking, empilhadeira NR-11, AGV Milk Run e expedição.";
            if (npcId == "NPC_Conferente") return "Docas 01-02 de Recebimento (Galpão 2), conferência física de cargas x Nota Fiscal x Ordem de Produção, quarentena de lotes não conformes e endereçamento na RUA A.";
            return "Passagem de turno em CNV, Área DDS/Kaizen, ergonomia NR-17 na Linha B, cultura de segurança e trabalho em equipe.";
        }

        private IEnumerator SendCoroutine(string npcId, string persona, string userMsg, Action<string> onReply)
        {
            string key = string.IsNullOrEmpty(npcId) ? "NPC_Geral" : npcId;
            if (!_histories.TryGetValue(key, out var hist))
            {
                hist = new List<HistoryEntryDto>();
                _histories[key] = hist;
            }
            hist.Add(new HistoryEntryDto { role = "user", text = userMsg });
            if (hist.Count > 10) hist.RemoveRange(0, hist.Count - 10);

            // Perguntas diretas sobre identidade/cargo do NPC: responde SEMPRE em 1ª pessoa como a chefia real (nunca Mentor JOTA!)
            if (IsIdentityQuestion(userMsg))
            {
                string idReply = BuildNpcIdentityReply(key);
                hist.Add(new HistoryEntryDto { role = "model", text = idReply });
                onReply?.Invoke(idReply);
                yield break;
            }

            var payload = new JotaPayloadDto
            {
                contexto = BuildRichContext(key, persona),
                historico = hist
            };
            string json = JsonUtility.ToJson(payload);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using var req = new UnityWebRequest(proxyUrl, "POST");
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 14;

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var res = JsonUtility.FromJson<JotaApiResponseDto>(req.downloadHandler.text);
                    string ans = !string.IsNullOrWhiteSpace(res?.resposta) ? res.resposta : res?.reply;
                    if (!string.IsNullOrWhiteSpace(ans))
                    {
                        // Garante que nenhum NPC da planta se apresente como "Mentor JOTA" (mesmo se o proxy antigo responder assim!)
                        string lowAns = ans.ToLowerInvariant();
                        if (lowAns.Contains("mentor jota") || lowAns.Contains("sou o jota") || lowAns.Contains("sou jota") || lowAns.Contains("jornada de aprendizagem"))
                        {
                            ans = BuildSmartOfflineFallback(key, userMsg);
                        }
                        hist.Add(new HistoryEntryDto { role = "model", text = ans });
                        onReply?.Invoke(ans);
                        yield break;
                    }
                }
                catch (Exception ex)
                {
                    Debug.LogWarning($"[PraxisVirtual] Parse JSON JOTA falhou: {ex.Message}");
                }
            }
            else
            {
                Debug.LogWarning($"[PraxisVirtual] Proxy JOTA indisponível ({req.responseCode}: {req.error}), usando resposta contextual offline.");
            }

            string offline = BuildSmartOfflineFallback(key, userMsg);
            hist.Add(new HistoryEntryDto { role = "model", text = offline });
            onReply?.Invoke(offline);
        }

        private static bool IsIdentityQuestion(string msg)
        {
            string low = (msg ?? "").ToLowerInvariant();
            return low.Contains("quem e voce") || low.Contains("quem é você") || low.Contains("quem e vc") || low.Contains("quem é vc")
                || low.Contains("seu nome") || low.Contains("teu nome") || low.Contains("qual seu cargo")
                || low.Contains("qual seu objetivo") || low.Contains("o que voce faz") || low.Contains("o que você faz")
                || low.Contains("quem fala") || low.Contains("quem esta falando") || low.Contains("quem está falando");
        }

        private static string BuildNpcIdentityReply(string npcId)
        {
            if (npcId == "NPC_ProfFabio")
                return "Olá! Eu sou o Professor Fabio, docente do SENAI Joinville Norte I aqui no nosso Centro de Treinamento. Conduzo você na Unidade Curricular Aprimoramento Profissional (80h · 20 encontros), apresentando objetivos, capacidades técnicas e socioemocionais e todos os conhecimentos que vamos praticar nos 2 galpões da planta!";
            if (npcId == "NPC_Fernanda")
                return "Olá! Eu sou a Eng. Fernanda, Engenheira de Segurança do Trabalho (SST) e Meio Ambiente aqui da fábrica. Minha função é fazer sua integração NR-06 na recepção, validar o uso correto de EPCs e EPIs e garantir operação segura com zero acidentes. Você chegou com o uniforme de estudante do SENAI — entre no Vestiário ao lado para vestir o uniforme operacional da empresa e retirar seu Kit Básico no Dispenser!";
            if (npcId == "NPC_Carlos")
                return "Olá! Sou o Carlos, Supervisor de Produção das Linhas A, B e C. Acompanho o OEE, gargalos, 5S e o Setup Rápido SMED do turno. Qual linha você está analisando agora?";
            if (npcId == "NPC_Helena")
                return "Olá! Sou a Helena, Supervisora de PCP e Qualidade aqui no 2º andar. Cuido da programação das OPs 408–410, Kanban puxado, estoque FIFO e liberação de lotes.";
            if (npcId == "NPC_Manutencao")
                return "Olá! Sou o Marcos, Líder de Manutenção Industrial. Cuido da Subestação 380V (bloqueio LOTO NR-10), confiabilidade das máquinas e diagnóstico de sensores Smart 4.0.";
            if (npcId == "NPC_Logistica")
                return "Olá! Sou a Juliana, Supervisora de Logística do Galpão 2. Coordeno recebimento, porta-paletes, picking, expedição, empilhadeiras NR-11 e o AGV Milk Run.";
            if (npcId == "NPC_Conferente")
                return "Olá! Sou o Paulo, Conferente de Recebimento das Docas 01 e 02. Faço a conferência física de carga contra NF/OP e separo lotes não conformes na Quarentena.";
            return "Olá! Sou o Roberto, Líder do 2º Turno. Conduzo a passagem de turno (CNV), DDS, 5S e ergonomia NR-17 na planta.";
        }

        private string BuildSmartOfflineFallback(string npcId, string userMsg)
        {
            if (IsIdentityQuestion(userMsg)) return BuildNpcIdentityReply(npcId);
            string low = (userMsg ?? "").ToLowerInvariant();
            var s = runner != null ? runner.Session : null;
            var snap = runner != null ? runner.LatestSnapshot : null;
            string oee = snap != null ? $"{snap.Oee.GlobalPct:0.0}%" : "--";
            string garg = snap != null ? snap.Gargalo : "Linha_B";

            // Respostas curriculares ricas para o Prof. Fabio (Centro de Treinamento SENAI — Multi-UC!)
            if (npcId == "NPC_ProfFabio")
            {
                var uc = UcCurriculumCatalog.GetActive();
                if (low.Contains("objetivo") || low.Contains("para que") || low.Contains("serve") || low.Contains("uc"))
                    return $"O objetivo da UC {uc.UcName} ({uc.Workload}) é {uc.Objective} Aqui no simulador você une teoria na sala SENAI com prática real nos 2 galpões!";
                if (low.Contains("capacidad") || low.Contains("aprender") || low.Contains("compet") || low.Contains("socio"))
                    return "Vamos desenvolver 5 grandes capacidades técnicas (SST/NRs, 5S/OEE/Pareto, Qualidade/Ishikawa/Poka-Yoke, Ergonomia/LOTO e Kanban/SMED/CONAMA/4.0) e capacidades socioemocionais: postura crítica investigativa, autogestão, disciplina segura, comunicação assertiva (CNV) e ética profissional!";
                if (low.Contains("conheciment") || low.Contains("assunto") || low.Contains("conteudo") || low.Contains("conteúdo") || low.Contains("bloco") || low.Contains("encontro"))
                    return "A trilha tem 20 encontros em 5 Blocos: Bloco 1 (NR-06, Mapa de Riscos, 5S, Espaguete, OEE, Pareto, APR), Bloco 2 (OP/RNC, Quarentena, Ishikawa, Poka-Yoke), Bloco 3 (Ergonomia NR-17, CNV, LOTO 380V), Bloco 4 (Kanban/FIFO, SMED Lab. Plásticos, CONAMA 275, 5W2H) e Bloco 5 (Sensores/CLP/SCADA, Crise e Auditoria .simlab v3)!";
                if (low.Contains("nota") || low.Contains("criterio") || low.Contains("critério") || low.Contains("avaliac") || low.Contains("avaliaç") || low.Contains("simlab"))
                    return "Na MSEP avaliamos 6 Critérios Críticos (C1 SST/EPI, C2 Qualidade/Poka-Yoke, C3 Fluxo/Kanban/SMED, C4 Ergonomia/LOTO, C5 Dados/OEE/Pareto e C6 Smart 4.0). Tudo gera seu selo auditável .simlab v3 com SHA-256!";
                if (low.Contains("fazer") || low.Contains("comec") || low.Contains("começ") || low.Contains("proximo") || low.Contains("próximo"))
                    return "Primeiro acompanhe os 5 slides no Telão 4K ou no Tablet da carteira. Depois saia pela porta automática de vidro, siga a faixa verde de visitantes até a Recepção SST (Eng. Fernanda), vista o uniforme no Vestiário e retire seu Kit Básico NR-06 na estação de saída!";
                return $"Aqui no Centro de Treinamento SENAI estamos trabalhando a UC {uc.UcName} ({uc.Workload}). Pode me perguntar sobre o objetivo da UC, capacidades técnicas e socioemocionais, os 5 blocos de conhecimentos, critérios MSEP ou como iniciar sua prática na fábrica!";
            }

            // Perguntas práticas sobre o fluxo inicial (O que fazer / Onde ir / Como abrir o portão / EPIs específicos)
            if (low.Contains("especific") || low.Contains("específic") || low.Contains("luva") || low.Contains("colete") || low.Contains("respirador") || low.Contains("mascara") || low.Contains("máscara") || low.Contains("aba 2"))
                return "Na Aba 2 do Dispenser NR-06 (Vestiário), você pode retirar sob demanda os 4 EPIs específicos exigidos por cada setor: Capacete+Colete NR-11 (CA 31469 p/ Empilhadeiras e Docas), Luvas Isolantes Classe 0 NR-10 (CA 28910 p/ LOTO 380V), Luvas Anticorte Nível 5 NR-12 (CA 35412 p/ SMED/Poka-Yoke/Robô) e Respirador PFF2 + Luva Química (CA 38944 p/ CONAMA/Óleo)!";
            if (low.Contains("fazer") || low.Contains("comec") || low.Contains("começ") || low.Contains("onde") || low.Contains("vestiario") || low.Contains("vestiário") || low.Contains("portao") || low.Contains("portão") || low.Contains("dispenser"))
            {
                if (s != null && !s.epiEquipado)
                    return "Você está com a camiseta de estudante do SENAI (sem uniforme operacional e sem EPIs da fábrica). Para liberar o Portão do Bloco 1: entre pela porta automática ao lado no Vestiário fechado, vista o uniforme operacional nos Armários [E], depois siga ao Dispenser Automático NR-06 [E] para validar os 3 EPIs com CA vigente (Botina, Óculos e Protetor Auricular)!";
                return $"Com o Kit Básico já vestido e OEE em {oee}, passe pelo Portão B1 para inspecionar a fábrica. Sempre que um setor exigir um EPI específico (NR-10, NR-11, NR-12 ou CONAMA), volte ao Dispenser NR-06 na Aba 2 para incluí-lo no seu avatar!";
            }
            if (low.Contains("epc") || low.Contains("hierarquia") || low.Contains("justificativa"))
                return "Na hierarquia de controle de riscos (NR-01/NR-06), o EPC (Equipamento de Proteção Coletiva — como enclausuramento, cortina de luz ou guarda-corpo) vem SEMPRE antes do EPI, porque elimina ou reduz o risco na fonte para todos. O EPI entra como barreira individual complementar!";
            if (low.Contains("bone") || low.Contains("boné") || low.Contains("tenis") || low.Contains("tênis") || low.Contains("vencido") || low.Contains("riscado") || low.Contains("distrator"))
                return "Pela NR-06, nenhum item sem CA (como boné de algodão ou tênis esportivo sem biqueira) nem EPI danificado/com CA vencido (como óculos riscado de 2023) protege o trabalhador. Selecione apenas Botina CA 42108, Óculos CA 11268 e Protetor Auricular CA 14235!";
            if (low.Contains("ca ") || low.EndsWith(" ca") || low.Contains("certificado") || low.Contains("validade"))
                return "CA significa Certificado de Aprovação, emitido pelo Ministério do Trabalho para atestar que o EPI passou em ensaios de segurança. Antes de usar qualquer EPI na fábrica, confira sempre o número do CA e se a validade está vigente!";
            if (low.Contains("epi") || low.Contains("capacete") || low.Contains("bot") || low.Contains("oculos") || low.Contains("óculos") || low.Contains("protetor") || low.Contains("nr-06") || low.Contains("nr06"))
                return "No Dispenser Automático do Vestiário (NR-06), retire os 3 itens com CA válido: Botina com Biqueira Composite (CA 42108), Óculos Policarbonato Antirrisco (CA 11268) e Protetor Auricular 19 dB (CA 14235). Não esqueça de marcar o checklist de segurança!";
            if (low.Contains("loto") || low.Contains("eletric") || low.Contains("380") || low.Contains("nr-10"))
                return "No bloqueio LOTO (NR-10/NR-12) da Manutenção sob o mezanino, siga a ordem rigorosa: 1) Seccionar disjuntor 380V, 2) Cadeado pessoal, 3) Etiqueta Tagout e 4) Testar energia zero (0 V) antes de intervir!";
            if (low.Contains("empilhadeira") || low.Contains("nr-11") || low.Contains("palete") || low.Contains("doca"))
                return "Para operar a Empilhadeira NR-11 no Galpão 2 (Logística), você precisa estar com os EPIs NR-06 equipados, trafegar até 5 km/h, buzinar nos cruzamentos [B] e engatar os paletes com [G] elevando pouco os garfos [R/F].";
            if (low.Contains("smed") || low.Contains("setup") || low.Contains("molde") || low.Contains("troca"))
                return $"Na Linha B (setup atual {snap?.SmedLinhaBSeg ?? 150} s), separe o que é Interno (máquina parada NR-12) do que pode ir para Externo (ferramentas, pré-aquecimento e etiquetas) e aplique engate rápido + batente fixo para bater <= 55 s!";
            if (low.Contains("kanban") || low.Contains("fifo") || low.Contains("estoque") || low.Contains("wip") || low.Contains("pcp"))
                return $"No fluxo puxado (WIP atual: {snap?.Little.Wip ?? 16} pçs), ative FIFO (primeiro que entra, primeiro que sai), ajuste o ponto de pedido em 2–3 caixas e limite o WIP entre 6–12 peças para derrubar o Lead Time pela Lei de Little!";
            if (low.Contains("oee") || low.Contains("gargalo") || low.Contains("parada") || low.Contains("5s"))
                return $"Nosso OEE está em {oee} com gargalo na {garg}. Corrija os 8 desvios 5S na Rodada 'Depois' (botão no topo), implante Poka-Yoke na Qualidade e reduza o setup SMED na Linha B — observe o impacto direto no painel Analytics [O]!";
            if (low.Contains("ergo") || low.Contains("nr-17") || low.Contains("fadiga") || low.Contains("cnv"))
                return "Na Linha B (NR-17), eleve a bancada para 90–102 cm, limite carga <= 20 kg, combine Mesa Pantográfica + Paleteira + Micropausas dentro do teto de R$ 3.500. Na passagem de turno, use CNV: fato, impacto, necessidade e pedido claro!";
            if (low.Contains("residuo") || low.Contains("resíduo") || low.Contains("lixo") || low.Contains("conama") || low.Contains("meio ambiente"))
                return "Na Central Ambiental CONAMA 275 do Galpão 2: Azul=Papel, Vermelho=Plástico limpo, Amarelo=Metal, Verde=Vidro e Laranja=Resíduos Perigosos (atenção: embalagem plástica suja com óleo vai no Laranja NR-25, nunca no reciclável!).";

            if (npcId == "NPC_Helena")
                return $"Aqui no PCP (2º andar), estamos acompanhando OEE em {oee} e gargalo na {garg}. Qual indicador do Painel Kanban 4K ou qual OP (408/409/410) você quer analisar agora?";
            if (npcId == "NPC_Manutencao")
                return "Aqui na Manutenção Industrial cuidamos do bloqueio LOTO 380V, preventiva e confiabilidade (MTBF/MTTR). Em qual equipamento ou etapa do LOTO você precisa de orientação técnica?";
            if (npcId == "NPC_Logistica")
                return "Bem-vindo ao Galpão 2 (Centro Logístico)! Aqui controlamos Recebimento, Porta-Paletes, Picking Kanban, Expedição e Empilhadeiras NR-11. O que você deseja verificar na operação logística?";
            if (npcId == "NPC_Conferente")
                return "Aqui nas Docas 01–02 (Recebimento) conferimos cada caminhão contra Nota Fiscal, OP e certificado de lote. Divergência de quantidade, validade ou código vai direto para Quarentena (etiqueta vermelha)!";
            if (npcId == "NPC_Carlos")
                return $"No chão de produção estamos com OEE em {oee} e gargalo na {garg}. Qual problema de linha, 5S ou setup SMED você está investigando agora?";
            return $"Aqui na Engenharia de SST (OEE {oee}), meu foco é garantir 0 acidentes. Pode perguntar sobre EPIs NR-06, validade do CA, EPC, Dispenser do Vestiário, LOTO ou Mapa de Riscos!";
        }
    }
}
