using System;
using System.Linq;
using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Monitor IHM / Painel SCADA & ERP 3D em Alta Definição (World-Space uGUI Canvas) 100% DINÂMICO:
    /// Atualiza em tempo real conforme qualquer mudança de produção, paradas PCM, Injetora PA66, EPIs e 5S!
    /// - Linhas ("Linha_A", "Linha_B", "Linha_C"): OP ativa, Status, OEE, Ciclo, Buffer KLT e OK/NOK
    /// - PCP 2º Andar ("SCADA_GLOBAL", "PCP_KANBAN"): Telemetria SCADA + Kanban + Injetora + PCM ao vivo
    /// - Ala Administrativa 2º Andar ("FINANCEIRO_ERP", "RH_COMPETENCIAS", "MARKETING_PV400"): KPIs dinâmicos do setor!
    /// </summary>
    public sealed class IndustrialIhmScreen3D : MonoBehaviour
    {
        public SimulationRunner runner;
        public string lineId = "Linha_A";
        public Text headerText;
        public Text bodyText;
        public Image headerBackground;

        private float _timer;

        private void Update()
        {
            _timer += Time.deltaTime;
            if (_timer < 0.45f) return;
            _timer = 0f;

            if (runner == null) runner = FindFirstObjectByType<SimulationRunner>();
            if (runner == null || runner.LatestSnapshot == null) return;
            var snap = runner.LatestSnapshot;
            var sess = runner.Session;

            int pcmStopped = CountPcmStoppedMachines(out string pcmStoppedList);
            var inj = InjectionMoldingController.Instance;
            bool injRunning = inj == null || inj.IsEffectivelyRunning;
            int injCount = inj != null ? inj.producedCount : 0;
            string injMold = inj != null ? InjectionMoldingController.ShortMoldCode(inj.installedMoldIndex) : "PA66-A";

            int totalGood = injCount;
            int totalScrap = 0;
            if (snap.Lines != null)
            {
                foreach (var kv in snap.Lines)
                {
                    totalGood += kv.Value.GoodCount;
                    totalScrap += kv.Value.ScrapCount;
                }
            }

            if (lineId == "FINANCEIRO_ERP")
            {
                bool alertStop = pcmStopped > 0 || !injRunning;
                double oee = snap.Oee.GlobalPct;
                double smedPen = Math.Max(0, snap.SmedLinhaBSeg - 45) * 0.14;
                double stopCostPerHr = pcmStopped * 820.0 + (!injRunning ? 640.0 : 0.0);
                double unitCost = 152.0 + Math.Max(0, 92.0 - oee) * 0.95 + smedPen * 0.35 + (alertStop ? 11.4 : 0.0);
                double marginEbitda = ClampD(11.5 + oee * 0.17 - (totalScrap * 0.25) - (alertStop ? 2.4 : 0.0), 4.0, 34.0);
                double scrapLoss = totalScrap * 46.50 + pcmStopped * 310.0;
                int corr5s = sess != null ? sess.obstaculosCorrigidos.Values.Count(v => v) : 0;
                double kaizenSave = 8400.0 + corr5s * 2150.0 + (snap.SmedLinhaBSeg < 90 ? 12800.0 : 0.0);

                if (headerBackground != null)
                    headerBackground.color = alertStop ? new Color(0.80f, 0.36f, 0.06f) : new Color(0.06f, 0.48f, 0.34f);
                if (headerText != null)
                    headerText.text = alertStop
                        ? "FINANCEIRO & CONTABILIDADE · ALERTA DE CUSTO DE PARADA!"
                        : "FINANCEIRO & CONTABILIDADE · ERP PRAXIS (TEMPO REAL)";

                if (bodyText != null)
                {
                    bodyText.text =
                        $"CUSTO UNIT. PV-400 : R$ {unitCost:0.00}   |   MARGEM EBITDA : {marginEbitda:0.0}%\n" +
                        $"PERDA REFUGO/TURNO : R$ {scrapLoss:0.00}  ({totalScrap} peças NOK)\n" +
                        $"PARADAS ATIVAS     : {(alertStop ? $"R$ {stopCostPerHr:0}/h ({pcmStopped} PCM{(injRunning ? "" : " + Injetora OFF")})" : "R$ 0/h · Planta operando normalmente")}\n" +
                        $"RETORNO KAIZEN/5S  : +R$ {kaizenSave:0}/mês  |  OEE Base: {oee:0.0}%";
                }
                return;
            }

            if (lineId == "RH_COMPETENCIAS")
            {
                bool epiOk = sess != null && sess.epiEquipado;
                int specEpis = sess != null ? SectorEpiCatalog.CountEquippedSpecific(sess) : 0;
                bool senaiOk = sess != null && SectorEpiCatalog.HasSpecificEpi(sess, TrainingBriefingModal.KeySenaiQuizPassed);
                int corr5s = sess != null ? sess.obstaculosCorrigidos.Values.Count(v => v) : 0;
                int viol = sess != null ? sess.violacoesEPI : 0;
                string cSummary = BuildCriteriaLine(sess);

                if (headerBackground != null)
                    headerBackground.color = (!epiOk || viol > 0) ? new Color(0.76f, 0.38f, 0.06f) : new Color(0.08f, 0.42f, 0.68f);
                if (headerText != null)
                    headerText.text = "RH & GESTÃO DE PESSOAS · COMPETÊNCIAS SENAI & SST (AO VIVO)";

                if (bodyText != null)
                {
                    bodyText.text =
                        $"INTEGRAÇÃO SENAI : {(senaiOk ? "APROVADO (Avaliação 5Q OK)" : "EM CURSO · Centro SENAI")}  |  OS Concluídas: {MaintenancePcmModal.CompletedCount}\n" +
                        $"SEGURANÇA NR-06  : {(epiOk ? $"KIT BÁSICO ATIVO (+{specEpis} EPIs Espec.)" : "PENDENTE NO VESTIÁRIO")}  |  Violações: {viol}\n" +
                        $"CULTURA 5S / NR  : {corr5s}/8 desvios sanados  |  Recorde: 412 dias sem acidentes\n" +
                        $"MATRIZ MSEP AIAP : {cSummary}";
                }
                return;
            }

            if (lineId == "MARKETING_PV400")
            {
                bool alertDelay = pcmStopped > 0 || !injRunning || snap.Little.LeadTimeMin > 6.5;
                double otif = ClampD(98.5 - (snap.Little.LeadTimeMin * 1.1) - (pcmStopped * 4.5) - (!injRunning ? 5.0 : 0.0), 72.0, 99.6);
                double nps = ClampD(68.0 + (snap.Oee.QualidadePct - 80.0) * 1.4 - (alertDelay ? 6.0 : 0.0), 45.0, 96.0);
                string statusCom = alertDelay ? "ALERTA DE ATRASO NA ENTREGA (VERIFICAR LINHA)" : "DISPONÍVEL P/ EXPEDIÇÃO · PRAZO GARANTIDO";

                if (headerBackground != null)
                    headerBackground.color = alertDelay ? new Color(0.80f, 0.38f, 0.06f) : new Color(0.74f, 0.40f, 0.05f);
                if (headerText != null)
                    headerText.text = "MARKETING & COMERCIAL · ATUADOR PV-400 (DEMANDA AO VIVO)";

                if (bodyText != null)
                {
                    bodyText.text =
                        $"OTIF (NO PRAZO)  : {otif:0.0}%   |   NPS CLIENTES B2B : {nps:0} pts\n" +
                        $"PRODUÇÃO PV-400  : {totalGood} un OK (Injetora: {injCount} · Molde {injMold})\n" +
                        $"LEAD TIME PEDIDO : {snap.Little.LeadTimeMin:0.00} min  |  WIP: {snap.Little.Wip} pçs  |  Qualidade: {snap.Oee.QualidadePct:0.0}%\n" +
                        $"STATUS COMERCIAL : {statusCom}";
                }
                return;
            }

            if (lineId == "LAB_SMART_PLC")
            {
                bool fault = pcmStopped > 0 || !injRunning || (snap.ActiveFailures != null && snap.ActiveFailures.Count > 0);
                if (headerBackground != null)
                    headerBackground.color = fault ? new Color(0.80f, 0.34f, 0.06f) : new Color(0.05f, 0.48f, 0.66f);
                if (headerText != null)
                    headerText.text = fault
                        ? "LAB. SMART 4.0 · CLP SIEMENS S7-1500 & IIoT (ALERTA ATIVO!)"
                        : "LAB. SMART 4.0 · DIGITAL TWIN · CLP S7-1500 & REDE IIoT";

                string injSt = injRunning ? $"CICLO OK ({injMold} · {injCount} pçs)" : $"PARADA ({injMold})";
                if (bodyText != null)
                {
                    bodyText.text =
                        $"REDE PROFINET / MQTT : ONLINE 12 ms  |  DIGITAL TWIN SINCRONIZADO\n" +
                        $"SENSORES 4–20 mA     : {snap.Instrumentacao.PressaoBar:0.0} bar | {snap.Instrumentacao.TemperaturaC:0.0} °C | Nível {snap.Instrumentacao.NivelPct:0}%\n" +
                        $"CLP FASE 1 (INJETORA): {injSt}  |  PCM: {(pcmStopped > 0 ? pcmStoppedList : "0 OS ativa")}\n" +
                        $"SEGURANÇA NR-12 / OEE: Cortina Óptica ARMADA  |  OEE Planta: {snap.Oee.GlobalPct:0.0}%";
                }
                return;
            }

            if (lineId == "PCP_KANBAN")
            {
                bool okFlow = snap.Little.Wip <= 12 && pcmStopped == 0 && injRunning;
                if (headerBackground != null)
                    headerBackground.color = okFlow ? new Color(0.08f, 0.42f, 0.68f) : new Color(0.82f, 0.42f, 0.06f);
                if (headerText != null)
                    headerText.text = "PCP DIGITAL  ·  QUADRO KANBAN & ORDENS DE PRODUÇÃO (AO VIVO)";

                string aSt = snap.Lines.TryGetValue("Linha_A", out var la) ? $"{la.GoodCount} OK | Buf {la.InputBuffer}/{la.BufferCapacity}" : "--";
                string bSt = snap.Lines.TryGetValue("Linha_B", out var lb) ? $"{lb.GoodCount} OK | Buf {lb.InputBuffer}/{lb.BufferCapacity}" : "--";
                string cSt = snap.Lines.TryGetValue("Linha_C", out var lc) ? $"{lc.GoodCount} OK | Buf {lc.InputBuffer}/{lc.BufferCapacity}" : "--";
                string injSt = injRunning ? $"ON ({injMold} · {injCount} pçs)" : $"PARADA ({injMold})";
                if (bodyText != null)
                {
                    bodyText.text =
                        $"INJETORA PA66    : {injSt}   |   PCM: {(pcmStopped > 0 ? $"PARADA ({pcmStoppedList})" : "TODAS LIBERADAS")}\n" +
                        $"OP-408 [FASE 1]  : {aSt}   |   OP-409 [FASE 2]: {bSt}\n" +
                        $"OP-410 [FASE 3]  : {cSt}   |   Setup SMED: {snap.SmedLinhaBSeg}s\n" +
                        $"FLUXO PUXADO     : WIP {snap.Little.Wip} pçs (Meta <=12)  |  Lead Time {snap.Little.LeadTimeMin:0.00} min  |  OEE {snap.Oee.GlobalPct:0.0}%";
                }
                return;
            }

            if (lineId == "SCADA_GLOBAL")
            {
                bool crisis = (snap.ActiveFailures != null && snap.ActiveFailures.Count > 0) || pcmStopped > 0 || !injRunning;
                if (headerBackground != null)
                    headerBackground.color = crisis ? new Color(0.84f, 0.14f, 0.16f) : new Color(0.08f, 0.64f, 0.36f);
                if (headerText != null)
                    headerText.text = crisis
                        ? "CCO / PCP PRAXIS 4.0  —  ALERTA OPERACIONAL / PARADA ATIVA!"
                        : "CCO / PCP PRAXIS 4.0  —  TELEMETRIA SCADA EM TEMPO REAL";

                string machStatus = pcmStopped > 0
                    ? $"MANUTENÇÃO PCM: {pcmStoppedList}"
                    : (!injRunning ? "INJETORA PA66 DESLIGADA / TROCA MOLDE" : $"OPERANDO NORMAL · Injetora {injMold} ({injCount} pçs)");

                if (bodyText != null)
                {
                    bodyText.text =
                        $"OEE GLOBAL : {snap.Oee.GlobalPct:0.0}%   (Disp: {snap.Oee.DisponibilidadePct:0}% | Perf: {snap.Oee.PerformancePct:0}% | Qual: {snap.Oee.QualidadePct:0}%)\n" +
                        $"STATUS     : {machStatus}\n" +
                        $"LEI LITTLE : WIP {snap.Little.Wip} pçs | Lead Time: {snap.Little.LeadTimeMin:0.00} min | Gargalo: {snap.Gargalo}\n" +
                        $"SENSORES   : {snap.Instrumentacao.PressaoBar:0.0} bar | {snap.Instrumentacao.TemperaturaC:0.0} °C | Nível {snap.Instrumentacao.NivelPct:0}% | SMED {snap.SmedLinhaBSeg}s";
                }
                return;
            }

            if (!snap.Lines.TryGetValue(lineId, out var line)) return;

            bool stoppedByPcm = MaintenancePcmModal.IsLineStoppedForMaintenance(lineId);
            Color barCol = stoppedByPcm
                ? new Color(0.85f, 0.15f, 0.15f)
                : (line.VisualStatus switch
                {
                    AndonVisualStatus.Normal => new Color(0.09f, 0.66f, 0.36f),
                    AndonVisualStatus.Alerta => new Color(0.90f, 0.58f, 0.06f),
                    _ => new Color(0.85f, 0.15f, 0.15f)
                });
            if (headerBackground != null) headerBackground.color = barCol;

            string opCode = lineId == "Linha_A" ? "OP-2027-408" : (lineId == "Linha_B" ? "OP-2027-409" : "OP-2027-410");
            string stLabel = stoppedByPcm ? "PARADA PCM (LOTO)" : line.State.ToString().ToUpper();
            if (headerText != null)
                headerText.text = $"{lineId.ToUpper()}  ·  {opCode}  ·  {stLabel}";

            if (bodyText != null)
            {
                bodyText.text =
                    $"OEE LINHA : {line.OeePct:0.0}%\n" +
                    $"CICLO     : {line.EffectiveCycleSec:0.0} s  (Takt 22,0 s)\n" +
                    $"BUFFER    : {line.InputBuffer} / {line.BufferCapacity} caixas KLT\n" +
                    $"PRODUCAO  : OK {line.GoodCount}   |   NOK {line.ScrapCount}";
            }
        }

        private static double ClampD(double val, double min, double max) => val < min ? min : (val > max ? max : val);

        private static int CountPcmStoppedMachines(out string summary)
        {
            string[] lines = { "Linha_A", "Linha_B", "Linha_C" };
            int count = 0;
            string s = "";
            for (int i = 0; i < lines.Length; i++)
            {
                if (MaintenancePcmModal.IsLineStoppedForMaintenance(lines[i]))
                {
                    count++;
                    s += (s.Length > 0 ? ", " : "") + lines[i].Replace("_", " ");
                }
            }
            summary = s;
            return count;
        }

        private static string BuildCriteriaLine(SimSessionState sess)
        {
            if (sess == null || sess.criterios == null) return "C1:PEND · C2:PEND · C3:PEND · C4:PEND · C5:PEND · C6:PEND";
            string[] keys = { "C1", "C2", "C3", "C4", "C5", "C6" };
            string res = "";
            for (int i = 0; i < keys.Length; i++)
            {
                string st = sess.criterios.TryGetValue(keys[i], out var v) && !string.IsNullOrEmpty(v) ? v : "PEND";
                res += (i > 0 ? " · " : "") + $"{keys[i]}:{st}";
            }
            return res;
        }
    }
}
