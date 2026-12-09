using System;
using System.Collections;
using System.Text;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Cliente HTTP assíncrono do Mentor JOTA para Unity 6.
    /// Reaproveita exatamente o proxy seguro já em produção (https://portal-ensino.vercel.app/api/jota)
    /// enviando telemetria LGPD ao vivo do FactorySimEngine, com fallback socrático offline garantido!
    /// </summary>
    public sealed class JotaRadioClient : MonoBehaviour
    {
        public const string DefaultProxyUrl = "https://portal-ensino.vercel.app/api/jota";
        public string proxyUrl = DefaultProxyUrl;
        public SimulationRunner runner;

        [Serializable]
        private sealed class JotaRequestDto
        {
            public string persona;
            public string telemetry;
            public string message;
        }

        [Serializable]
        private sealed class JotaResponseDto
        {
            public string reply;
        }

        public void AskManager(string npcId, string npcPersona, string userMessage, Action<string> onReply)
        {
            StartCoroutine(SendCoroutine(npcId, npcPersona, userMessage, onReply));
        }

        private string BuildLgpdTelemetry()
        {
            if (runner == null || runner.Session == null || runner.LatestSnapshot == null)
                return "Squad=Squad_01 | Modo=Unity6";
            var s = runner.Session;
            var snap = runner.LatestSnapshot;
            return $"Squad={s.equipe} | Cenário={s.cenarioAtivo} | EPIs={(s.epiEquipado ? "OK" : "PEND")} | OEE={snap.Oee.GlobalPct:0.0}% (Garg={snap.Gargalo}, WIP={snap.Little.Wip}, SetupB={snap.SmedLinhaBSeg}s)";
        }

        private IEnumerator SendCoroutine(string npcId, string persona, string userMsg, Action<string> onReply)
        {
            var payload = new JotaRequestDto
            {
                persona = persona,
                telemetry = BuildLgpdTelemetry(),
                message = userMsg
            };
            string json = JsonUtility.ToJson(payload);
            byte[] bodyRaw = Encoding.UTF8.GetBytes(json);

            using var req = new UnityWebRequest(proxyUrl, "POST");
            req.uploadHandler = new UploadHandlerRaw(bodyRaw);
            req.downloadHandler = new DownloadHandlerBuffer();
            req.SetRequestHeader("Content-Type", "application/json");
            req.timeout = 8;

            yield return req.SendWebRequest();

            if (req.result == UnityWebRequest.Result.Success)
            {
                try
                {
                    var res = JsonUtility.FromJson<JotaResponseDto>(req.downloadHandler.text);
                    if (!string.IsNullOrWhiteSpace(res?.reply))
                    {
                        onReply?.Invoke(res.reply);
                        yield break;
                    }
                }
                catch { /* cai no fallback socrático */ }
            }

            onReply?.Invoke(BuildOfflineFallback(npcId, userMsg));
        }

        private string BuildOfflineFallback(string npcId, string userMsg)
        {
            string low = (userMsg ?? "").ToLowerInvariant();
            if (npcId == "NPC_Fernanda")
                return low.Contains("loto")
                    ? "Fernanda (SST): Na NR-10/NR-12, qual passo vem antes de trancar a seccionadora e qual confirma energia zero?"
                    : "Fernanda (SST): Antes de indicar um EPI, qual barreira coletiva (EPC) elimina o risco na fonte?";
            if (npcId == "NPC_Carlos")
                return low.Contains("smed")
                    ? "Carlos (Produção): No setup de 150 s da Linha B, quais etapas já podem ser preparadas fora da máquina sem burlar a NR-12?"
                    : "Carlos (Produção): Olhando o OEE e os buffers das Linhas A/B/C, qual gargalo mais limita nosso Takt-Time?";
            if (npcId == "NPC_Helena")
                return "Helena (Qualidade/PCP): Qual evidência numérica — lote OP-2026-408, Pareto 80/20 ou teste Poka-Yoke — sustenta a decisão do Squad?";
            return "Roberto (2º Turno): Como deixar ergonomia NR-17 e passagem de turno em CNV claras para a próxima equipe?";
        }
    }
}
