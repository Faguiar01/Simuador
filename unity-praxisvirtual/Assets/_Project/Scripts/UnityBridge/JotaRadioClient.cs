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
                ? $"Squad={s.equipe} | Encontro={meta.EncCode} ({s.cenarioAtivo}) | Rodada={s.rodadaAtual} | " +
                  $"EPIs={(s.epiEquipado ? "OK" : "PENDENTE")} | OEE={snap.Oee.GlobalPct:0.0}% (D:{snap.Oee.DisponibilidadePct:0}% P:{snap.Oee.PerformancePct:0}% Q:{snap.Oee.QualidadePct:0}%) | " +
                  $"Gargalo={snap.Gargalo} | WIP={snap.Little.Wip} pç | LeadTime={snap.Little.LeadTimeMin:0.0}m | SetupLinhaB={snap.SmedLinhaBSeg}s"
                : "Squad=Squad_01 | Modo=Unity6";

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

        private string BuildSmartOfflineFallback(string npcId, string userMsg)
        {
            string low = (userMsg ?? "").ToLowerInvariant();
            var snap = runner != null ? runner.LatestSnapshot : null;
            string oee = snap != null ? $"{snap.Oee.GlobalPct:0.0}%" : "--";
            string garg = snap != null ? snap.Gargalo : "Linha_B";

            if (low.Contains("epi") || low.Contains("capacete") || low.Contains("bot") || low.Contains("nr-06") || low.Contains("nr06"))
                return "Pela NR-06, retire no Dispenser do Vestiário os 3 itens com CA válido (calçado com biqueira, óculos antirrisco e protetor auricular). Lembre-se: antes do EPI, sempre avaliamos medidas coletivas (EPC) na fonte do risco!";
            if (low.Contains("loto") || low.Contains("eletric") || low.Contains("380") || low.Contains("nr-10"))
                return "No bloqueio LOTO (NR-10/NR-12) da Manutenção sob o mezanino, siga a ordem rigorosa: 1) Seccionar disjuntor 380V, 2) Cadeado pessoal, 3) Etiqueta Tagout e 4) Testar energia zero (0 V) antes de intervir!";
            if (low.Contains("empilhadeira") || low.Contains("nr-11") || low.Contains("palete") || low.Contains("doca"))
                return "Para operar a Empilhadeira NR-11 no Galpão 2 (Logística), você precisa estar com os EPIs NR-06 equipados, trafegar até 5 km/h, buzinar nos cruzamentos [B] e engatar os paletes com [G] elevando pouco os garfos [R/F].";
            if (low.Contains("smed") || low.Contains("setup") || low.Contains("molde") || low.Contains("troca"))
                return $"Na Linha B (setup atual {snap?.SmedLinhaBSeg ?? 150} s), separe o que é Interno (máquina parada NR-12) do que pode ir para Externo (ferramentas, pré-aquecimento e etiquetas) e aplique engate rápido + batente fixo para bater ≤ 55 s!";
            if (low.Contains("kanban") || low.Contains("fifo") || low.Contains("estoque") || low.Contains("wip") || low.Contains("pcp"))
                return $"No fluxo puxado (WIP atual: {snap?.Little.Wip ?? 16} pçs), ative FIFO (primeiro que entra, primeiro que sai), ajuste o ponto de pedido em 2–3 caixas e limite o WIP entre 6–12 peças para derrubar o Lead Time pela Lei de Little!";
            if (low.Contains("oee") || low.Contains("gargalo") || low.Contains("parada") || low.Contains("5s"))
                return $"Nosso OEE está em {oee} com gargalo na {garg}. Corrija os 8 desvios 5S na Rodada 'Depois', implante Poka-Yoke na Qualidade e reduza o setup SMED na Linha B — observe o impacto direto no painel Analytics [O]!";
            if (low.Contains("ergo") || low.Contains("nr-17") || low.Contains("fadiga") || low.Contains("cnv"))
                return "Na Linha B (NR-17), eleve a bancada para a altura da cintura (90–102 cm), forneça paleteira hidráulica e adote rodízio/micropausas. Na passagem de turno, use CNV: fato observado, impacto, necessidade e pedido claro!";
            if (low.Contains("residuo") || low.Contains("lixo") || low.Contains("conama") || low.Contains("meio ambiente"))
                return "Na Central Ambiental CONAMA 275 do Galpão 2: Azul=Papel, Vermelho=Plástico, Amarelo=Metal, Verde=Vidro e Laranja=Resíduos Perigosos (como estopas com óleo lubrificante — nunca misture no reciclável!).";

            if (npcId == "NPC_Helena")
                return $"Aqui no PCP (2º andar), estamos acompanhando OEE em {oee} e gargalo na {garg}. Qual indicador do nosso Painel Kanban 4K ou qual OP (408/409/410) você quer analisar agora?";
            if (npcId == "NPC_Manutencao")
                return "Aqui na Manutenção Industrial cuidamos do bloqueio LOTO 380V, preventiva e confiabilidade (MTBF/MTTR). Em qual equipamento ou etapa do LOTO você precisa de orientação técnica?";
            if (npcId == "NPC_Logistica")
                return "Bem-vindo ao Galpão 2 (Centro Logístico)! Aqui controlamos Recebimento, Porta-Paletes, Picking Kanban, Expedição e Empilhadeiras NR-11. O que você deseja verificar na operação logística?";
            if (npcId == "NPC_Conferente")
                return "Aqui nas Docas 01–02 (Recebimento) conferimos cada caminhão contra Nota Fiscal, OP e certificado de lote. Divergência de quantidade, validade ou código vai direto para Quarentena (etiqueta vermelha)!";
            if (npcId == "NPC_Carlos")
                return $"No chão de produção estamos com OEE em {oee} e gargalo na {garg}. Qual problema de linha, 5S ou setup SMED sua equipe está investigando agora?";
            return $"Aqui na Engenharia de SST (OEE {oee}), meu foco é manter 0 acidentes. Qual dúvida de NR-06, NR-11, NR-12, LOTO ou Mapa de Riscos você quer tirar?";
        }
    }
}
