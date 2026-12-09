using System;
using System.IO;
using PraxisVirtual.Core;
using UnityEngine;

namespace PraxisVirtual.Unity
{
    /// <summary>
    /// Ponte principal MonoBehaviour conectando o núcleo C# puro (FactorySimEngine)
    /// à cena 3D do Unity 6 (esteiras PhysX, Milk Run NavMesh, Andon/SCADA 3D e UI Toolkit).
    /// </summary>
    public sealed class SimulationRunner : MonoBehaviour
    {
        [Header("Configuração da Sessão (LGPD)")]
        public string squadCode = "Squad_01";
        public string scenarioKey = "B1_DIAG";
        public string baseSeed = "B1_SEED_2027";
        [Range(1f, 15f)] public float timeScale = 1f;
        public float shiftDurationSec = 600f;

        [Header("Estado em Tempo Real (Leitura)")]
        [SerializeField] private float liveOeePct;
        [SerializeField] private float liveLeadTimeMin;
        [SerializeField] private int liveWip;
        [SerializeField] private string liveBottleneck;

        public FactorySimEngine Engine { get; private set; }
        public SimSessionState Session { get; private set; }
        public SimSnapshot LatestSnapshot { get; private set; }

        public event Action<SimSnapshot> OnTelemetryTick;
        public event Action<DowntimeEventRecord> OnFactoryEvent;

        private float _uiTickAccum;

        private void Awake()
        {
            Session = new SimSessionState
            {
                equipe = squadCode,
                cenarioAtivo = scenarioKey,
                seed = $"{baseSeed}_{squadCode}_{scenarioKey}",
                autenticado = true
            };

            Engine = new FactorySimEngine(Session.seed);
            Engine.OnDowntimeEvent += HandleEngineEvent;
            Engine.SyncModifiers(Session);
            LatestSnapshot = Engine.GetSnapshot();
        }

        private void FixedUpdate()
        {
            if (Engine == null) return;
            bool activeShift = Session.rodadaStatus == "em_andamento";
            double dt = Time.fixedDeltaTime * (activeShift ? timeScale : 0.35);
            Engine.Step(dt);

            if (activeShift)
            {
                Session.tempoDecorridoSeg += Time.fixedDeltaTime * timeScale;
                if (Session.tempoDecorridoSeg >= shiftDurationSec)
                {
                    Session.rodadaStatus = "concluida";
                    SyncSessionOee();
                }
            }

            _uiTickAccum += Time.fixedDeltaTime;
            if (_uiTickAccum >= 1.0f)
            {
                _uiTickAccum = 0f;
                LatestSnapshot = Engine.GetSnapshot();
                SyncSessionOee();
                OnTelemetryTick?.Invoke(LatestSnapshot);
            }
        }

        private void HandleEngineEvent(DowntimeEventRecord ev)
        {
            OnFactoryEvent?.Invoke(ev);
        }

        public void SyncSessionOee()
        {
            LatestSnapshot = Engine.GetSnapshot();
            liveOeePct = (float)LatestSnapshot.Oee.GlobalPct;
            liveLeadTimeMin = (float)LatestSnapshot.Little.LeadTimeMin;
            liveWip = LatestSnapshot.Little.Wip;
            liveBottleneck = LatestSnapshot.Gargalo;

            Session.oeeSnapshot = new OeeSessionSnapshot
            {
                oee = LatestSnapshot.Oee.GlobalPct,
                disponibilidade = LatestSnapshot.Oee.DisponibilidadePct,
                performance = LatestSnapshot.Oee.PerformancePct,
                qualidade = LatestSnapshot.Oee.QualidadePct,
                wipMedio = LatestSnapshot.Little.Wip,
                leadTimeMin = LatestSnapshot.Little.LeadTimeMin,
                gargalo = LatestSnapshot.Gargalo,
                smedLinhaBSeg = LatestSnapshot.SmedLinhaBSeg
            };
        }

        public void MarkMissionCompleted(string missionKey, object value = null)
        {
            Session.missoesBlocos[missionKey] = value ?? true;
            Engine.SyncModifiers(Session);
            CriteriaEvaluator.Evaluate(Session);
            SyncSessionOee();
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void InjectTeacherFailure(CrisisFailureType failureType)
        {
            Engine.InjectFailure(failureType);
            SyncSessionOee();
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void NormalizeFactory()
        {
            Engine.NormalizeAll();
            SyncSessionOee();
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        /// <summary>Exporta .simlab v3 SHA-256 pronto para importar no docente-auditoria.html.</summary>
        public string ExportSimlabToFolder(string blocoTag = "B1", string folderPath = null)
        {
            SyncSessionOee();
            string dir = string.IsNullOrEmpty(folderPath) ? Application.persistentDataPath : folderPath;
            Directory.CreateDirectory(dir);
            string safeTeam = Session.equipe.Replace(" ", "_");
            string filePath = Path.Combine(dir, $"PraxisVirtual_{safeTeam}_{blocoTag}.simlab");
            File.WriteAllText(filePath, SimlabSerializer.BuildSimlabFileJson(Session));
            Debug.Log($"[PraxisVirtual] Arquivo .simlab v3 exportado em: {filePath}");
            return filePath;
        }
    }
}
