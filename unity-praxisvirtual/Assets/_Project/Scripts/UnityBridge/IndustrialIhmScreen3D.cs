using PraxisVirtual.Core;
using UnityEngine;
using UnityEngine.UI;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Monitor IHM / Painel SCADA 3D em Alta Definição (World-Space uGUI Canvas):
    /// - Leitura nítida de perto e de longe (zero texto borrado!)
    /// - Nas linhas (Linha_A, Linha_B, Linha_C): OP ativa, Status, OEE, Ciclo, Buffer KLT e OK/NOK
    /// - No Escritório CCO (lineId = "SCADA_GLOBAL"): OEE Global, Gargalo, SMED, Lei de Little e Sensores!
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

            if (runner == null || runner.LatestSnapshot == null) return;
            var snap = runner.LatestSnapshot;

            if (lineId == "PCP_KANBAN")
            {
                bool okWip = snap.Little.Wip <= 12;
                if (headerBackground != null)
                    headerBackground.color = okWip ? new Color(0.08f, 0.42f, 0.68f) : new Color(0.82f, 0.48f, 0.06f);
                if (headerText != null)
                    headerText.text = "PCP DIGITAL  ·  QUADRO KANBAN & ORDENS DE PRODUÇÃO (SEMANA)";

                string aSt = snap.Lines.TryGetValue("Linha_A", out var la) ? $"{la.GoodCount} OK | Buf {la.InputBuffer}/{la.BufferCapacity}" : "--";
                string bSt = snap.Lines.TryGetValue("Linha_B", out var lb) ? $"{lb.GoodCount} OK | Buf {lb.InputBuffer}/{lb.BufferCapacity}" : "--";
                string cSt = snap.Lines.TryGetValue("Linha_C", out var lc) ? $"{lc.GoodCount} OK | Buf {lc.InputBuffer}/{lc.BufferCapacity}" : "--";
                if (bodyText != null)
                {
                    bodyText.text =
                        $"OP-2027-408 [LINHA A · CORTE]    : {aSt}\n" +
                        $"OP-2027-409 [LINHA B · MONTAGEM] : {bSt}  (Setup SMED: {snap.SmedLinhaBSeg}s)\n" +
                        $"OP-2027-410 [LINHA C · EMBALAG.] : {cSt}\n" +
                        $"FLUXO PUXADO : WIP {snap.Little.Wip} pçs (Meta ≤12)  |  Lead Time {snap.Little.LeadTimeMin:0.00} min  |  OEE {snap.Oee.GlobalPct:0.0}%";
                }
                return;
            }

            if (lineId == "SCADA_GLOBAL")
            {
                bool crisis = snap.ActiveFailures != null && snap.ActiveFailures.Count > 0;
                if (headerBackground != null)
                    headerBackground.color = crisis ? new Color(0.84f, 0.14f, 0.16f) : new Color(0.08f, 0.64f, 0.36f);
                if (headerText != null)
                    headerText.text = crisis
                        ? "CCO PRAXISVIRTUAL 4.0  —  ALERTA DE CRISE ATIVO!"
                        : "CCO PRAXISVIRTUAL 4.0  —  TELEMETRIA SCADA EM TEMPO REAL";

                if (bodyText != null)
                {
                    bodyText.text =
                        $"OEE GLOBAL : {snap.Oee.GlobalPct:0.0}%    (Disp: {snap.Oee.DisponibilidadePct:0}%  |  Perf: {snap.Oee.PerformancePct:0}%  |  Qual: {snap.Oee.QualidadePct:0}%)\n" +
                        $"GARGALO    : {snap.Gargalo}     |     SETUP SMED LINHA B : {snap.SmedLinhaBSeg} s\n" +
                        $"LEI LITTLE : WIP {snap.Little.Wip} peças     |     LEAD TIME : {snap.Little.LeadTimeMin:0.00} min\n" +
                        $"SENSORES   : {snap.Instrumentacao.PressaoBar:0.0} bar   |   {snap.Instrumentacao.TemperaturaC:0.0} °C   |   Nível {snap.Instrumentacao.NivelPct:0}%";
                }
                return;
            }

            if (!snap.Lines.TryGetValue(lineId, out var line)) return;

            Color barCol = line.VisualStatus switch
            {
                AndonVisualStatus.Normal => new Color(0.09f, 0.66f, 0.36f),
                AndonVisualStatus.Alerta => new Color(0.90f, 0.58f, 0.06f),
                _ => new Color(0.85f, 0.15f, 0.15f)
            };
            if (headerBackground != null) headerBackground.color = barCol;

            string opCode = lineId == "Linha_A" ? "OP-2027-408" : (lineId == "Linha_B" ? "OP-2027-409" : "OP-2027-410");
            if (headerText != null)
                headerText.text = $"{lineId.ToUpper()}  ·  {opCode}  ·  {line.State.ToString().ToUpper()}";

            if (bodyText != null)
            {
                bodyText.text =
                    $"OEE LINHA : {line.OeePct:0.0}%\n" +
                    $"CICLO     : {line.EffectiveCycleSec:0.0} s  (Takt 22,0 s)\n" +
                    $"BUFFER    : {line.InputBuffer} / {line.BufferCapacity} caixas KLT\n" +
                    $"PRODUCAO  : OK {line.GoodCount}   |   NOK {line.ScrapCount}";
            }
        }
    }
}
