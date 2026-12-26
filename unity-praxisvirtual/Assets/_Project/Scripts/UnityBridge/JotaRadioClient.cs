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
        public const string DefaultProxyUrl = "https://simuador.vercel.app/api/jota";
        public string proxyUrl = DefaultProxyUrl;
        public SimulationRunner runner;

        private void Awake()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            try
            {
                if (!string.IsNullOrEmpty(Application.absoluteURL))
                {
                    var uri = new Uri(Application.absoluteURL);
                    proxyUrl = $"{uri.Scheme}://{uri.Authority}/api/jota";
                }
            }
            catch { }
#endif
        }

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
                ? $"Perfil=Aprendiz (trate sempre como 'aprendiz', ex.: 'Fala, aprendiz!', nunca chame de 'Fabio') | Encontro={meta.EncCode} ({s.cenarioAtivo}) | Rodada={s.rodadaAtual} | " +
                  $"EPIs={(s.epiEquipado ? "OK" : "PENDENTE")} | OEE={snap.Oee.GlobalPct:0.0}% (D:{snap.Oee.DisponibilidadePct:0}% P:{snap.Oee.PerformancePct:0}% Q:{snap.Oee.QualidadePct:0}%) | " +
                  $"Gargalo={snap.Gargalo} | WIP={snap.Little.Wip} pç | LeadTime={snap.Little.LeadTimeMin:0.0}m | SetupLinhaB={snap.SmedLinhaBSeg}s"
                : "Perfil=Aprendiz (trate sempre como 'aprendiz') | Modo=Unity6";

            return new ContextDto
            {
                persona = !string.IsNullOrWhiteSpace(persona) ? persona : "Supervisor Industrial PRAXIS",
                chefia = persona,
                encCode = meta != null ? meta.EncCode : "ENC 01",
                titulo = meta != null ? meta.Title : "Operação Industrial PV-400",
                temporada = "AIAP 2027 · UC Aprimoramento Profissional · Planta PRAXIS Industrial (Produto: Atuador Eletromecânico 24V PV-400 — 2 Galpões + Mezanino Adm + Subestação Externa)",
                nrs = "NR-01, NR-06, NR-10, NR-11, NR-12, NR-13, NR-17, NR-23, NR-25, NR-26, CONAMA 275, ABNT NBR 9050",
                objetivo = meta != null ? meta.ShortHint : "",
                focoTecnico = GetRoleFocus(npcId),
                telemetriaResumo = tel
            };
        }

        private static string GetRoleFocus(string npcId)
        {
            if (npcId == "NPC_ProfFabio")  return "Docente SENAI do Centro de Treinamento: explica objetivo da UC Aprimoramento Profissional (80h, 20 encontros, AIAP CBO 7842-05), Capacidades Técnicas/Socioemocionais, os 5 Blocos práticos na Planta PRAXIS (PV-400) e o uso integrado do PRAXIS ERP para gerar os PDFs do AVA.";
            if (npcId == "NPC_Fernanda")   return "Eng. SST & Meio Ambiente: NR-06 (Kit Básico + EPIs específicos por setor no Dispenser), EPC antes de EPI, Mapa de Riscos, LOTO 380V (Subestação Externa), NR-23, CONAMA 275 e perícia imparcial do Júri NR-12.";
            if (npcId == "NPC_Carlos")     return "Supervisor de Produção das 3 Fases do Atuador PV-400 (Fase 1 Injetora PA66 + Talha SMED, Fase 2 Submontagem NR-17, Fase 3 Célula Robótica NR-12), 5S, OEE, gargalos e Setup SMED <= 55 s.";
            if (npcId == "NPC_Helena")     return "Supervisora de Qualidade & PCP: conferência documental OP x 6 Lotes do PV-400 (Aço SAE 1020, Alumínio, PA66), Quarentena, Amostra-Padrão, Ishikawa/5 Porquês (CSI), Poka-Yoke e Kanban/FIFO.";
            if (npcId == "NPC_Manutencao") return "Super Manutenção Industrial (Elétrica/Eletrônica, Mecânica, Robótica + PCM sob o mezanino) e Subestação Externa 380V LOTO & Compressores NR-13 nos fundos Sul.";
            if (npcId == "NPC_Logistica")  return "Centro Logístico (Galpão 2): 4 Ruas Porta-Paletes, Picking/Kitting, Kanban/FIFO, Empilhadeiras NR-11, AGV Milk Run na faixa exclusiva e expedição.";
            if (npcId == "NPC_Conferente") return "Docas de Recebimento (Galpão 2): conferência física de resina PA66 e kits PV-400 contra NF/OP e bloqueio de lotes divergentes na Quarentena.";
            if (npcId == "NPC_Financeiro") return "Gerente Financeiro & Contabilidade (2º Andar Mezanino): custos industriais do PV-400, margem EBITDA, teto orçamentário de R$ 5.000 (ENC 14) e payback/viabilidade do Hackathon Inova+ (ENC 18-19).";
            if (npcId == "NPC_RH")         return "Coordenadora de RH & Gestão de Pessoas (2º Andar Mezanino): capacitação SENAI, integração de novatos, clima organizacional, CNV, NR-01 e código de ética profissional.";
            if (npcId == "NPC_Marketing")  return "Gerente de Marketing & Comercial (2º Andar Mezanino): posicionamento do Atuador PV-400, atendimento ao cliente (Customer do SIPOC), OTIF, NPS e argumentação executiva na Sabatina/Banca.";
            return "Líder do 2º Turno (Sala DDS/Kaizen): passagem de turno em CNV, ergonomia NR-17 na Fase 2, testemunha CSI (gabarito simétrico / iluminação), POP Visual Acessível NBR 9050 e gestão à vista.";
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
                        // Garante que nenhum NPC da planta se apresente como "Mentor JOTA" nem chame o aprendiz de "Fabio"!
                        string lowAns = ans.ToLowerInvariant();
                        if (lowAns.Contains("mentor jota") || lowAns.Contains("sou o jota") || lowAns.Contains("sou jota") || lowAns.Contains("jornada de aprendizagem"))
                        {
                            ans = BuildSmartOfflineFallback(key, userMsg);
                        }
                        if (key != "NPC_ProfFabio")
                        {
                            ans = System.Text.RegularExpressions.Regex.Replace(
                                ans,
                                @"\bF[aá]bio\b",
                                "aprendiz",
                                System.Text.RegularExpressions.RegexOptions.IgnoreCase);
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
                return "Olá! Eu sou o Professor Fabio, docente do SENAI Joinville Norte I aqui no nosso Centro de Treinamento. Conduzo você na UC Aprimoramento Profissional (80h · 20 encontros), unindo a prática nos 2 galpões da PRAXIS (fabricação do Atuador PV-400) com os registros e PDFs oficiais no PRAXIS ERP!";
            if (npcId == "NPC_Fernanda")
                return "Olá! Eu sou a Eng. Fernanda, Engenheira de Segurança do Trabalho (SST) e Meio Ambiente da PRAXIS. Faço sua integração NR-06 na recepção, valido EPCs e EPIs (Kit Básico + específicos por setor) e atuo na prevenção de acidentes. Entre no Vestiário ao lado para vestir o uniforme PRAXIS e retirar seu Kit Básico no Dispenser!";
            if (npcId == "NPC_Carlos")
                return "Olá! Sou o Carlos, Supervisor de Produção das 3 Fases do Atuador PV-400 (Fase 1 Injetora PA66 + SMED, Fase 2 Submontagem NR-17 e Fase 3 Célula Robótica NR-12). Acompanho OEE, gargalos e setup rápido. Qual fase você está analisando?";
            if (npcId == "NPC_Helena")
                return "Olá! Sou a Helena, Analista de PCP e Qualidade da PRAXIS. Cuido da programação das OPs do PV-400, conferência de materiais (PA66/Aço SAE 1020), Quarentena, Poka-Yoke, Kanban e Lei de Little!";
            if (npcId == "NPC_Manutencao")
                return "Olá! Sou o Marcos, Líder de Manutenção Industrial (Elétrica, Mecânica e Robótica sob o mezanino). Cuido do Terminal PCM e do bloqueio LOTO 380V lá fora na Subestação Externa (fundos Sul, acesso pela Porta de Serviço Oeste)!";
            if (npcId == "NPC_Logistica")
                return "Olá! Sou a Juliana, Supervisora de Logística do Galpão 2 e PCP. Coordeno as 4 ruas de porta-paletes, picking/kitting, empilhadeiras NR-11, AGV Milk Run e expedição do PV-400.";
            if (npcId == "NPC_Conferente")
                return "Olá! Sou o Paulo, Conferente de Recebimento nas Docas do Galpão 2. Confiro entregas de resina PA66 e fixadores contra NF/OP e bloqueio qualquer divergência na Quarentena.";
            if (npcId == "NPC_Financeiro")
                return "Olá! Sou a Patrícia, Gerente Financeiro e Contabilidade aqui no 2º andar. Acompanho os custos do PV-400, aprovo investimentos dentro do teto de R$ 5.000 (ENC 14) e avalio o retorno (payback) dos projetos do Hackathon Inova+!";
            if (npcId == "NPC_RH")
                return "Olá! Sou a Camila, Coordenadora de RH e Gestão de Pessoas aqui no 2º andar. Cuido da matriz de competências SENAI, integração de novatos, clima organizacional, CNV e código de ética da PRAXIS!";
            if (npcId == "NPC_Marketing")
                return "Olá! Sou o Lucas, Gerente de Marketing e Comercial aqui no 2º andar. Acompanho o posicionamento do Atuador PV-400, a satisfação dos clientes (NPS/OTIF — letra C do SIPOC) e participo da Sabatina e Banca Final!";
            return "Olá! Sou o Roberto, Líder do 2º Turno aqui na Sala DDS/Kaizen. Conduzo a passagem de turno (CNV), ergonomia NR-17 na Fase 2, relatos do caso CSI e validação do POP Visual Acessível (NBR 9050).";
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
            if (low.Contains("loto") || low.Contains("eletric") || low.Contains("380") || low.Contains("nr-10") || low.Contains("subestac"))
                return "No bloqueio LOTO (NR-10/NR-12): primeiro retire Luvas Isolantes Classe 0 (CA 28910) no Dispenser, saia pela Porta de Serviço Oeste até a Subestação Externa 380V (fundos Sul) e siga os 4 passos: 1) Desligar carga, 2) Seccionar disjuntor 380V, 3) Cadeado + Etiqueta pessoal e 4) Testar Energia Zero (0 V)!";
            if (low.Contains("empilhadeira") || low.Contains("nr-11") || low.Contains("palete") || low.Contains("doca"))
                return "Para operar a Empilhadeira NR-11 no Galpão 2 (Logística), retire Capacete + Colete NR-11 (CA 31469) no Dispenser, trafegue com cautela, buzine nos cruzamentos [B] e engate os paletes com [G] regulando a altura dos garfos com [R/F].";
            if (low.Contains("smed") || low.Contains("setup") || low.Contains("molde") || low.Contains("troca") || low.Contains("injetora"))
                return $"Na Fase 1 · Injetora PA66 (setup atual {snap?.SmedLinhaBSeg ?? 150} s), visite a Ferramentaria (pré-aquecimento 80 °C) e separe o que é Interno (máquina parada com Porta NR-12 aberta e Talha SMED) do que vai para Externo, aplicando engate rápido para bater <= 55 s!";
            if (low.Contains("csi") || low.Contains("ishikawa") || low.Contains("porque") || low.Contains("porquê") || low.Contains("invertid"))
                return "Pista CSI (ENC 07): na Fase 2 (Submontagem do PV-400), o gabarito antigo era simétrico (permitia encaixe invertido), caixas de M6 e M8 tinham mesma cor sem gestão visual e houve pressa na troca de turno. Jamais pare os 5 Porquês em 'culpa do operador' — ataque a causa raiz sistêmica com Poka-Yoke!";
            if (low.Contains("orcamento") || low.Contains("orçamento") || low.Contains("5000") || low.Contains("5.000") || low.Contains("payback") || low.Contains("sipoc") || low.Contains("5w2h"))
                return "No Encontro 14 (e no Hackathon Inova+), o teto orçamentário aprovado pela Diretoria é R$ 5.000,00. Priorize ações de Alto Impacto e Baixo Esforço (5S/NR-26, Poka-Yoke, Ergonomia) na Matriz Impacto × Esforço do PRAXIS ERP e comprove o retorno operacional no 5W2H!";
            if (low.Contains("erp") || low.Contains("pdf") || low.Contains("ava") || low.Contains("relatorio") || low.Contains("relatório"))
                return "Use o botão 'Abrir PRAXIS ERP' aqui no HUD para consultar a Biblioteca Técnica PRAXIS, importar seu .simlab/CSV, preencher os dados coletados na fábrica/oficina e gerar o PDF oficial pronto para subir no AVA!";
            if (low.Contains("kanban") || low.Contains("fifo") || low.Contains("estoque") || low.Contains("wip") || low.Contains("pcp"))
                return $"No fluxo puxado do PV-400 (WIP atual: {snap?.Little.Wip ?? 16} pçs), ative FIFO (abastece por trás dos roletes, consome pela frente), ajuste 2–3 cartões Kanban e limite o WIP entre 6–12 peças para derrubar o Lead Time pela Lei de Little!";
            if (low.Contains("oee") || low.Contains("gargalo") || low.Contains("parada") || low.Contains("5s"))
                return $"Nosso OEE está em {oee} com gargalo na {garg}. Audite os 8 pontos 5S, implante Poka-Yoke na Qualidade e reduza o setup SMED na Injetora PA66 — acompanhe o ganho real no Analytics [O] e exporte o CSV para o PRAXIS ERP!";
            if (low.Contains("ergo") || low.Contains("nr-17") || low.Contains("fadiga") || low.Contains("cnv"))
                return "Na Fase 2 (NR-17), eleve a bancada para 90–102 cm, limite carga <= 20 kg e combine Mesa Pantográfica + Paleteira dentro do teto de R$ 3.500. Na passagem de turno, use CNV: Observação sem julgamento, Sentimento, Necessidade e Pedido claro!";
            if (low.Contains("residuo") || low.Contains("resíduo") || low.Contains("lixo") || low.Contains("conama") || low.Contains("meio ambiente"))
                return "Na Central Ambiental CONAMA 275 do Galpão 2 (exige Respirador PFF2 + Luva Química CA 38944): Azul=Papel, Vermelho=Plástico limpo, Amarelo=Metal, Verde=Vidro e Laranja=Perigosos NR-25 (atenção: plástico/estopa com óleo vai no Laranja Classe I, nunca no reciclável!).";

            if (npcId == "NPC_Financeiro")
                return $"Aqui no Financeiro (2º Andar), acompanhamos custos do PV-400 e o teto de R$ 5.000 para melhorias (OEE atual {oee}). Qual orçamento, payback ou plano 5W2H você quer validar?";
            if (npcId == "NPC_RH")
                return "Aqui no RH (2º Andar) apoiamos treinamento SENAI, integração de novatos, comunicação CNV na troca de turno e postura ética (NR-01). Como posso ajudar na sua análise?";
            if (npcId == "NPC_Marketing")
                return $"Aqui no Marketing & Comercial (2º Andar), cuidamos dos clientes do Atuador PV-400 (OTIF e NPS — letra C do SIPOC). Com OEE em {oee}, qual impacto no cliente ou argumento para a Banca Final você quer testar?";
            if (npcId == "NPC_Helena")
                return $"Aqui na Qualidade & PCP, acompanhamos OEE em {oee} e gargalo na {garg}. Qual lote da OP do PV-400, pista do CSI ou indicador Kanban você quer analisar?";
            if (npcId == "NPC_Manutencao")
                return "Aqui na Super Manutenção (Elétrica, Mecânica e Robótica) cuidamos do PCM e do acesso à Subestação Externa 380V (LOTO) pela Porta de Serviço Oeste. Qual equipamento ou passo LOTO quer revisar?";
            if (npcId == "NPC_Logistica")
                return "Bem-vindo ao Galpão 2 (Centro Logístico)! Aqui controlamos 4 Ruas Porta-Paletes, Picking Kanban, Expedição, Empilhadeiras NR-11 e AGV Milk Run. O que deseja verificar?";
            if (npcId == "NPC_Conferente")
                return "Aqui nas Docas do Galpão 2 conferimos entregas de PA66 e componentes do PV-400 contra NF e OP. Divergência de revisão, etiqueta ou material vai direto para Quarentena!";
            if (npcId == "NPC_Carlos")
                return $"No chão de produção do PV-400 estamos com OEE em {oee} e gargalo na {garg}. Qual fase (Injetora PA66, Submontagem NR-17 ou Robô NR-12) você está investigando?";
            if (npcId == "NPC_Roberto")
                return "Aqui na Sala DDS/Kaizen fechamos a passagem de turno (CNV), ergonomia NR-17, pistas do CSI da Fase 2 e validação do POP Visual Acessível (NBR 9050). Como posso te ajudar?";
            return $"Aqui na Engenharia de SST (OEE {oee}), meu foco é garantir 0 acidentes. Pode perguntar sobre EPIs NR-06, validade do CA, EPC, Dispenser, LOTO na Subestação 380V ou Mapa de Riscos!";
        }
    }
}
