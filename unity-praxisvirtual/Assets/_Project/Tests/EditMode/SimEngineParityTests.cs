using System.Collections.Generic;
using NUnit.Framework;
using PraxisVirtual.Core;

namespace PraxisVirtual.Tests
{
    public sealed class SimEngineParityTests
    {
        [Test]
        public void DeterministicRng_SameSeedProducesIdenticalSequence_DifferentSeedsDiffer()
        {
            var r1 = new DeterministicRng("B1_SEED_2027_Ind_A01_B5_AUDIT");
            var r2 = new DeterministicRng("B1_SEED_2027_Ind_A01_B5_AUDIT");
            var r3 = new DeterministicRng("B1_SEED_2027_Ind_A02_B5_AUDIT");

            bool anyDiff = false;
            for (int i = 0; i < 12; i++)
            {
                double a = r1.NextDouble();
                double b = r2.NextDouble();
                double c = r3.NextDouble();
                Assert.AreEqual(a, b, 1e-12);
                if (System.Math.Abs(a - c) > 1e-9) anyDiff = true;
            }
            Assert.IsTrue(anyDiff, "Seeds distintas (anti-cola) devem produzir sequências distintas.");
        }

        [Test]
        public void FactorySimEngine_PedagogicalUpgrades_IncreaseOeeAndReduceLeadTime()
        {
            var simBefore = new FactorySimEngine("TEST_SEED_2027");
            var sBefore = new SimSessionState();
            simBefore.SyncModifiers(sBefore);
            for (int t = 0; t < 600; t++) simBefore.Step(1.0);
            var snapBefore = simBefore.GetSnapshot();

            var simAfter = new FactorySimEngine("TEST_SEED_2027");
            var sAfter = new SimSessionState { epiEquipado = true };
            string[] obs = {
                "Obs_Hidrante_01", "Obs_CaixaCorredor_01", "Obs_OleoPiso_01", "Obs_DescarteIrregular_01",
                "Obs_CarrinhoTravado_01", "Obs_FerramentaSolta_01", "Obs_FioExposto_01", "Obs_QuadroGestao_01"
            };
            foreach (var id in obs) sAfter.obstaculosCorrigidos[id] = true;
            sAfter.missoesBlocos["B2_CONF_OP"] = true;
            sAfter.missoesBlocos["B2_POKAYOKE"] = true;
            sAfter.missoesBlocos["B3_ERGO"] = true;
            sAfter.missoesBlocos["B4_KANBAN"] = true;
            sAfter.missoesBlocos["B4_MILKRUN_SMED"] = true;
            sAfter.missoesBlocos["B4_SMED_DETALHE"] = new Dictionary<string, object> { ["depoisSeg"] = 47, ["reducaoPct"] = 68.7, ["milkRunModo"] = "Puxado" };
            sAfter.missoesBlocos["B5_SMART40"] = true;

            simAfter.SyncModifiers(sAfter);
            for (int t = 0; t < 600; t++) simAfter.Step(1.0);
            var snapAfter = simAfter.GetSnapshot();

            Assert.Greater(snapAfter.Oee.GlobalPct, snapBefore.Oee.GlobalPct + 8.0);
            Assert.AreEqual(47, snapAfter.SmedLinhaBSeg);
            Assert.GreaterOrEqual(simAfter.GetHistory().Count, 30);
        }

        [Test]
        public void FactorySimEngine_TotalCrisisInjection_ResolvesViaRealSectors()
        {
            var sim = new FactorySimEngine("CRISE_ENC16");
            sim.InjectFailure(CrisisFailureType.TotalCrisis);
            sim.Step(2.0);
            var snap = sim.GetSnapshot();

            Assert.AreEqual(3, snap.ActiveFailures.Count);
            Assert.Greater(snap.Instrumentacao.TemperaturaC, 85.0);
            Assert.AreEqual(MachineState.Starved, snap.Lines["Linha_A"].State);
            Assert.AreEqual(MachineState.DownFail, snap.Lines["Linha_B"].State);

            var sess = new SimSessionState();
            sess.missoesBlocos["B5_SMART40"] = true;
            sess.missoesBlocos["B4_KANBAN"] = true;
            sess.missoesBlocos["B5_LOTO"] = true;
            sim.SyncModifiers(sess);

            Assert.AreEqual(0, sim.GetSnapshot().ActiveFailures.Count);
        }

        [Test]
        public void SimlabSerializer_GeneratesValidV3Sha256File_WithAuditLogNotAffectingCanonicalPayload()
        {
            var sess = new SimSessionState
            {
                equipe = "Squad_Unity",
                cenarioAtivo = "B4_SMED",
                epiEquipado = true,
                epiJustificativa = "EPC na fonte e 3 EPIs com CA valido (NR-06)",
                oeeSnapshot = new OeeSessionSnapshot
                {
                    oee = 89.4, disponibilidade = 94.0, performance = 95.1, qualidade = 100.0,
                    wipMedio = 14, leadTimeMin = 1.62, gargalo = "Linha_B", smedLinhaBSeg = 47
                }
            };
            string hashBeforeLog = SimlabSerializer.ComputeChecksumV3(sess);
            sess.historicoAuditoria.Add(new AuditLogEntry { ts = "10:00:00", evento = "EPI_NR06_VALIDADO", detalhe = "3 EPIs ok" });
            string hashAfterLog = SimlabSerializer.ComputeChecksumV3(sess);

            Assert.AreEqual(hashBeforeLog, hashAfterLog, "historicoAuditoria não deve alterar o payload canônico de 22 chaves do v3.");
            string json = SimlabSerializer.BuildSimlabFileJson(sess);
            StringAssert.Contains("\"schemaChecksum\":3", json);
            StringAssert.Contains("\"checksumSHA256\":\"" + hashBeforeLog + "\"", json);
            StringAssert.Contains("\"historicoAuditoria\":[", json);
            StringAssert.Contains("EPI_NR06_VALIDADO", json);
        }

        [Test]
        public void CriteriaEvaluator_FlagsEpiViolationAndInvalidKeys_AndReadsSmedDetail()
        {
            var sess = new SimSessionState
            {
                epiEquipado = true,
                violacoesEPI = 1,
                tentativasChaveInvalidas = 3
            };
            sess.missoesBlocos["B4_KANBAN"] = true;
            sess.missoesBlocos["B4_MILKRUN_SMED"] = true;
            sess.missoesBlocos["B4_SMED_DETALHE"] = new Dictionary<string, object> { ["depoisSeg"] = 47, ["reducaoPct"] = 68.7, ["milkRunModo"] = "Puxado" };

            CriteriaEvaluator.Evaluate(sess);
            Assert.AreEqual("ALERTA_EPI", sess.criterios["C1_SST_NR12"]);
            Assert.AreEqual("ALERTA_CHAVE", sess.criterios["C6_Etica"]);
            Assert.IsTrue(CriteriaEvaluator.TryGetSmedSeconds(sess.missoesBlocos, out int smed));
            Assert.AreEqual(47, smed);
        }

        [Test]
        public void CriteriaEvaluator_RequiresAllB1ToB5MissionsForFullC1ToC6Ok()
        {
            var sess = new SimSessionState
            {
                epiEquipado = true,
                epiJustificativa = "EPC coletivo + 3 EPIs validos NR-06"
            };
            string[] obs = {
                "Obs_Hidrante_01", "Obs_CaixaCorredor_01", "Obs_OleoPiso_01", "Obs_DescarteIrregular_01",
                "Obs_CarrinhoTravado_01", "Obs_FerramentaSolta_01", "Obs_FioExposto_01", "Obs_QuadroGestao_01"
            };
            foreach (var id in obs)
            {
                sess.obstaculosInspecionados[id] = true;
                sess.obstaculosCorrigidos[id] = true;
            }
            sess.missoesBlocos["B2_CONF_OP"] = true;
            sess.missoesBlocos["B2_POKAYOKE"] = true;
            sess.missoesBlocos["B3_ERGO"] = true;
            sess.missoesBlocos["B4_KANBAN"] = true;
            sess.missoesBlocos["B4_MILKRUN_SMED"] = true;
            sess.missoesBlocos["B4_SMED_DETALHE"] = new Dictionary<string, object> { ["depoisSeg"] = 47 };
            sess.missoesBlocos["B4_RESIDUOS"] = true;
            sess.missoesBlocos["B5_LOTO"] = true;
            sess.missoesBlocos["B5_SMART40"] = true;

            CriteriaEvaluator.Evaluate(sess);
            Assert.AreEqual("OK", sess.criterios["C1_SST_NR12"]);
            Assert.AreEqual("OK", sess.criterios["C2_Qualidade"]);
            Assert.AreEqual("OK", sess.criterios["C3_Fluxo"]);
            Assert.AreEqual("OK", sess.criterios["C4_CONAMA"]);
            Assert.AreEqual("OK", sess.criterios["C5_CausaRaiz"]);
            Assert.AreEqual("OK", sess.criterios["C6_Etica"]);
        }

        [Test]
        public void SimlabSerializer_SanitizeFilePart_StripsPathTraversalCharacters()
        {
            Assert.AreEqual("Aprendiz_01", SimlabSerializer.SanitizeFilePart("   "));
            Assert.AreEqual("Aprendiz_01A", SimlabSerializer.SanitizeFilePart("../Aprendiz 01/A:*?"));
            Assert.AreEqual("Ind-A07", SimlabSerializer.SanitizeFilePart("Ind-A07"));
        }

        [Test]
        public void SimlabSerializer_ExcelBrCsvBuilders_IncludeUtf8BomAndSemicolonColumns()
        {
            var sim = new FactorySimEngine("CSV_TEST_2027");
            sim.InjectFailure(CrisisFailureType.SensorLinhaB);
            sim.Step(5.0);
            var sess = new SimSessionState { equipe = "Squad_02", rodadaAtual = "Antes", seed = "CSV_TEST_2027" };

            string paradas = SimlabSerializer.BuildParadasCsv(sess, sim, "Antes");
            string kanban  = SimlabSerializer.BuildKanbanFifoCsv(sess, sim.GetSnapshot(), 3, 10, 18, true);
            string smed    = SimlabSerializer.BuildSmedFluxoCsv(sess, 150, 47, 68.7, true, true, true, true, true);
            string rnc     = SimlabSerializer.BuildEspelhoRncCsv(sess, new[] { ("LOTE-01", "M6x20", "OK", true, true) });

            Assert.IsTrue(paradas.StartsWith("\uFEFF"));
            StringAssert.Contains("Categoria_Pareto;TempoParada_s", paradas);
            Assert.IsTrue(kanban.StartsWith("\uFEFF"));
            StringAssert.Contains(";PUXADO;SIM;3;10;18;", kanban);
            Assert.IsTrue(smed.StartsWith("\uFEFF"));
            StringAssert.Contains(";150;47;68,7;", smed);
            Assert.IsTrue(rnc.StartsWith("\uFEFF"));
            StringAssert.Contains("LOTE-01;M6x20;OK;APROVAR_LINHA;APROVAR_LINHA;CONFORME", rnc);
        }
    }
}
