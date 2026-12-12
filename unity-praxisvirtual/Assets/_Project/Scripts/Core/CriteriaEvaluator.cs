using System;
using System.Collections.Generic;
using System.Linq;

namespace PraxisVirtual.Core
{
    public sealed class DowntimeSummary
    {
        public int TotalAntes;
        public int TotalDepois;
        public int ReducaoSeg;
        public double ReducaoPct;
        public bool MetaAtingida;
        public int DepoisDesabastecimento;
        public int DepoisObstrucao5S;
        public int DepoisSetupLento;
        public int DepoisQualidade;
    }

    /// <summary>
    /// Avaliador MSEP (Critérios Críticos C1–C6) e resumo comparativo Antes × Depois.
    /// Portado 1:1 de simulador/js/dataEngine.js.
    /// </summary>
    public static class CriteriaEvaluator
    {
        private static readonly Dictionary<string, (string Cat, int ReducaoSeg)> ObstacleWeights =
            new Dictionary<string, (string, int)>
            {
                ["Obs_Hidrante_01"]          = ("Obstrucao_5S", 70),
                ["Obs_CaixaCorredor_01"]     = ("Desabastecimento", 90),
                ["Obs_OleoPiso_01"]          = ("Obstrucao_5S", 60),
                ["Obs_DescarteIrregular_01"] = ("Obstrucao_5S", 50),
                ["Obs_CarrinhoTravado_01"]   = ("Desabastecimento", 110),
                ["Obs_FerramentaSolta_01"]   = ("Desabastecimento", 80),
                ["Obs_FioExposto_01"]        = ("Obstrucao_5S", 50),
                ["Obs_QuadroGestao_01"]      = ("Desabastecimento", 70)
            };

        public static DowntimeSummary ComputeDowntimeSummary(SimSessionState session)
        {
            const int baseDesab = 480;
            const int baseObs = 330;
            const int baseSetup = 150;
            const int baseQual = 120;
            const int totalAntes = 1080;

            int redDesab = 0;
            int redObs = 0;
            if (session?.obstaculosCorrigidos != null)
            {
                foreach (var kv in session.obstaculosCorrigidos)
                {
                    if (!kv.Value || !ObstacleWeights.TryGetValue(kv.Key, out var info)) continue;
                    if (info.Cat == "Desabastecimento") redDesab += info.ReducaoSeg;
                    if (info.Cat == "Obstrucao_5S") redObs += info.ReducaoSeg;
                }
            }

            var mb = session?.missoesBlocos ?? new Dictionary<string, object>();
            int smedDepois = baseSetup;
            if (TryGetSmedSeconds(mb, out int parsed))
                smedDepois = Math.Max(0, Math.Min(baseSetup, parsed));
            else if (IsTrue(mb, "B4_MILKRUN_SMED"))
                smedDepois = 50;

            int depDesab = Math.Max(0, baseDesab - redDesab);
            int depObs = Math.Max(0, baseObs - redObs);
            int depQual = IsTrue(mb, "B2_POKAYOKE") ? 20 : baseQual;
            int totalDepois = depDesab + depObs + smedDepois + depQual;
            int redSeg = totalAntes - totalDepois;
            double redPct = (redSeg * 100.0) / totalAntes;

            return new DowntimeSummary
            {
                TotalAntes = totalAntes,
                TotalDepois = totalDepois,
                ReducaoSeg = redSeg,
                ReducaoPct = Math.Round(redPct, 1),
                MetaAtingida = redPct >= 30.0,
                DepoisDesabastecimento = depDesab,
                DepoisObstrucao5S = depObs,
                DepoisSetupLento = smedDepois,
                DepoisQualidade = depQual
            };
        }

        public static Dictionary<string, string> Evaluate(SimSessionState session)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            session.criterios ??= new Dictionary<string, string>();
            session.obstaculosInspecionados ??= new Dictionary<string, bool>();
            session.obstaculosCorrigidos ??= new Dictionary<string, bool>();
            var mb = session.missoesBlocos ?? new Dictionary<string, object>();

            int inspCount = session.obstaculosInspecionados.Values.Count(v => v);
            string cen = session.cenarioAtivo ?? "";
            bool isAudit = cen == "B5_AUDIT";

            // C1: SST / NR-06 / NR-12 / LOTO (rigoroso por cenário MSEP!)
            bool c1ObsOk = IsFixed(session, "Obs_Hidrante_01") &&
                           IsFixed(session, "Obs_OleoPiso_01") &&
                           IsFixed(session, "Obs_FioExposto_01");
            bool b3Ergo = IsTrue(mb, "B3_ERGO");
            bool b5Loto = IsTrue(mb, "B5_LOTO");
            if (session.violacoesEPI > 0)
            {
                session.criterios["C1_SST_NR12"] = $"ALERTA({session.violacoesEPI}_VIOL)";
            }
            else if (isAudit)
            {
                if (session.epiEquipado && c1ObsOk && b3Ergo && b5Loto)
                    session.criterios["C1_SST_NR12"] = "OK";
                else
                    session.criterios["C1_SST_NR12"] = (session.epiEquipado || c1ObsOk || b3Ergo || b5Loto) ? "PARCIAL" : "PEND";
            }
            else if (cen == "S5A_LOTO")
            {
                session.criterios["C1_SST_NR12"] = (session.epiEquipado && b5Loto) ? "OK" : (session.epiEquipado ? "PARCIAL" : "PEND");
            }
            else if (cen == "B3_ERGO")
            {
                session.criterios["C1_SST_NR12"] = (session.epiEquipado && b3Ergo) ? "OK" : (session.epiEquipado ? "PARCIAL" : "PEND");
            }
            else if (session.epiEquipado && (c1ObsOk || b3Ergo || b5Loto))
            {
                session.criterios["C1_SST_NR12"] = "OK";
            }
            else
            {
                session.criterios["C1_SST_NR12"] = session.epiEquipado ? "PARCIAL" : "PEND";
            }

            // C2: Qualidade
            if (IsTrue(mb, "B2_CONF_OP") && IsTrue(mb, "B2_POKAYOKE"))
                session.criterios["C2_Qualidade"] = "OK";
            else if (IsTrue(mb, "B2_CONF_OP") || IsTrue(mb, "B2_CONF_QUAR") || IsTrue(mb, "B2_POKAYOKE"))
                session.criterios["C2_Qualidade"] = "PARCIAL";
            else
                session.criterios["C2_Qualidade"] = "PEND";

            // C3: Fluxo & SMED (meta crítica SMED <= 55 s no ENC 12 e prova integrada B5_AUDIT!)
            var resumo = ComputeDowntimeSummary(session);
            bool b4Kanban = IsTrue(mb, "B4_KANBAN");
            bool b4SmedOk = IsTrue(mb, "B4_MILKRUN_SMED") && resumo.DepoisSetupLento <= 55;
            if (isAudit)
            {
                if (resumo.ReducaoPct >= 30.0 && b4Kanban && b4SmedOk)
                    session.criterios["C3_Fluxo"] = "OK";
                else if (b4Kanban || b4SmedOk || resumo.ReducaoPct > 0)
                    session.criterios["C3_Fluxo"] = "PARCIAL";
                else
                    session.criterios["C3_Fluxo"] = "PEND";
            }
            else if (cen == "B4_SMED")
            {
                session.criterios["C3_Fluxo"] = b4SmedOk ? "OK" : (IsTrue(mb, "B4_MILKRUN_SMED") ? "PARCIAL" : "PEND");
            }
            else if (cen == "B4_KANBAN")
            {
                session.criterios["C3_Fluxo"] = b4Kanban ? "OK" : "PEND";
            }
            else if (resumo.ReducaoPct >= 30.0 || (b4Kanban && b4SmedOk))
                session.criterios["C3_Fluxo"] = "OK";
            else if (b4Kanban || IsTrue(mb, "B4_MILKRUN_SMED") || resumo.ReducaoPct > 0)
                session.criterios["C3_Fluxo"] = "PARCIAL";
            else
                session.criterios["C3_Fluxo"] = "PEND";

            // C4: CONAMA 275 / NR-25
            session.criterios["C4_CONAMA"] = isAudit
                ? ((IsFixed(session, "Obs_DescarteIrregular_01") && IsTrue(mb, "B4_RESIDUOS")) ? "OK"
                    : ((IsFixed(session, "Obs_DescarteIrregular_01") || IsTrue(mb, "B4_RESIDUOS")) ? "PARCIAL" : "PEND"))
                : ((IsFixed(session, "Obs_DescarteIrregular_01") || IsTrue(mb, "B4_RESIDUOS")) ? "OK" : "PEND");

            // C5: Causa Raiz & Smart 4.0 (na prova final B5_AUDIT exige 8/8 inspeções E Smart 4.0!)
            bool b5Smart = IsTrue(mb, "B5_SMART40");
            if (isAudit)
            {
                if (inspCount >= 8 && b5Smart)
                    session.criterios["C5_CausaRaiz"] = "OK";
                else if (inspCount > 0 || b5Smart)
                    session.criterios["C5_CausaRaiz"] = "PARCIAL";
                else
                    session.criterios["C5_CausaRaiz"] = "PEND";
            }
            else if (cen == "B5_SMART40" || cen == "B5_CRISE")
            {
                session.criterios["C5_CausaRaiz"] = b5Smart ? "OK" : (inspCount > 0 ? "PARCIAL" : "PEND");
            }
            else if (inspCount >= 8 || b5Smart)
                session.criterios["C5_CausaRaiz"] = "OK";
            else if (inspCount > 0)
                session.criterios["C5_CausaRaiz"] = "PARCIAL";
            else
                session.criterios["C5_CausaRaiz"] = "PEND";

            // C6: Ética e Integridade
            if (session.adulterado)
                session.criterios["C6_Etica"] = "ADULTERADO";
            else if (session.tentativasChaveInvalidas >= 3)
                session.criterios["C6_Etica"] = $"ALERTA({session.tentativasChaveInvalidas}_CHAVES)";
            else
                session.criterios["C6_Etica"] = "OK";

            return session.criterios;
        }

        private static bool IsFixed(SimSessionState s, string id) =>
            s.obstaculosCorrigidos.TryGetValue(id, out bool ok) && ok;

        private static bool IsTrue(Dictionary<string, object> mb, string key) =>
            mb.TryGetValue(key, out object v) && v is bool b && b;

        public static bool TryGetSmedSeconds(Dictionary<string, object> mb, out int sec)
        {
            sec = 150;
            if (mb == null) return false;
            if (mb.TryGetValue("B4_SMED_DETALHE", out var detObj) && detObj is System.Collections.IDictionary det && det.Contains("depoisSeg"))
            {
                if (int.TryParse(det["depoisSeg"]?.ToString(), out int dSec))
                {
                    sec = dSec;
                    return true;
                }
            }
            if (mb.TryGetValue("B4_SMED_DEPOIS_SEG", out var smedVal) && int.TryParse(smedVal?.ToString(), out int pSec))
            {
                sec = pSec;
                return true;
            }
            return false;
        }
    }
}
