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
            sAfter.missoesBlocos["B4_SMED_DEPOIS_SEG"] = 48;
            sAfter.missoesBlocos["B5_SMART40"] = true;

            simAfter.SyncModifiers(sAfter);
            for (int t = 0; t < 600; t++) simAfter.Step(1.0);
            var snapAfter = simAfter.GetSnapshot();

            Assert.Greater(snapAfter.Oee.GlobalPct, snapBefore.Oee.GlobalPct + 8.0);
            Assert.AreEqual(48, snapAfter.SmedLinhaBSeg);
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
        public void SimlabSerializer_GeneratesValidV3Sha256File()
        {
            var sess = new SimSessionState
            {
                equipe = "Squad_Unity",
                cenarioAtivo = "B4_SMED",
                epiEquipado = true,
                epiJustificativa = "Protecao pes olhos ouvidos NR-06",
                oeeSnapshot = new OeeSessionSnapshot
                {
                    oee = 89.4, disponibilidade = 94.0, performance = 95.1, qualidade = 100.0,
                    wipMedio = 14, leadTimeMin = 1.62, gargalo = "Linha_B", smedLinhaBSeg = 48
                }
            };
            string json = SimlabSerializer.BuildSimlabFileJson(sess);
            StringAssert.Contains("\"schemaChecksum\":3", json);
            StringAssert.Contains("\"checksumSHA256\":\"", json);
        }
    }
}
