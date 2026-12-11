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

        public sealed class ScenarioMeta
        {
            public string EncCode;
            public string Key;
            public string Title;
            public string ShortHint;
            public string DefaultRound;
            public string[] Objectives;
        }

        public static readonly ScenarioMeta[] OfficialScenarios =
        {
            new ScenarioMeta { EncCode = "ENC 01", Key = "B1_DIAG", Title = "Integração, EPIs (NR-06) e Planta 2D", ShortHint = "Retire os 3 EPIs com CA na bancada do Vestiário, percorra a fábrica e exporte a Planta 2D Limpa (T01).", DefaultRound = "Antes", Objectives = new[] { "Equipar os 3 EPIs com CA válido no Vestiário NR-06", "Conversar com Fernanda (SST) sobre EPC antes de EPI", "Exportar Planta 2D Limpa no Minimapa [M] para o Mapa de Riscos (T01)" } },
            new ScenarioMeta { EncCode = "ENC 02", Key = "B1_5S", Title = "Auditoria 5S, NR-23 e NR-26 (Diagnóstico)", ShortHint = "Inspecione todos os 8 desvios 5S/NR-23 no chão de fábrica mantendo Rodada 'Antes'.", DefaultRound = "Antes", Objectives = new[] { "Equipar EPIs NR-06 e cruzar Portão B1", "Inspecionar os 8 pontos 5S/NR-23 no galpão (Rodada Antes)", "Validar sensos 5S com Fernanda e montar Relatório T02" } },
            new ScenarioMeta { EncCode = "ENC 03", Key = "B1_ANTES", Title = "Mapeamento de Paradas, Espaguete & OEE (Antes)", ShortHint = "Inicie o turno DES, registre paradas e exporte CSV + Espaguete (Antes).", DefaultRound = "Antes", Objectives = new[] { "Iniciar Turno DES e acompanhar OEE/Gargalo [O]", "Inspecionar os 8 desvios e medir distância percorrida", "Exportar Espaguete PNG (Antes) + Telemetria CSV (T03)" } },
            new ScenarioMeta { EncCode = "ENC 04", Key = "B1_DEPOIS", Title = "Pareto 80/20, APR e Rodada Depois (≥ 30%)", ShortHint = "Na Rodada 'Depois', corrija os 8 desvios 5S para reduzir paradas ≥ 30% e gerar .simlab B1.", DefaultRound = "Depois", Objectives = new[] { "Corrigir os 8 desvios 5S na Rodada Depois", "Comprovar redução ≥ 30% no Pareto [O] e ganho de OEE", "Exportar Espaguete (Depois) + .simlab v3 B1 (T04/T05)" } },
            new ScenarioMeta { EncCode = "ENC 05", Key = "B2_CONF", Title = "Conferência Documental OP × Lote & Quarentena", ShortHint = "Vá à Sala de Qualidade (S2), valide os 6 lotes contra a OP e segregue os não conformes.", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs e acessar Sala de Qualidade (S2)", "Classificar 6/6 lotes (Aprovar × Quarentena) na Bancada B2", "Conferir queda do refugo no OEE e preencher T06/T07" } },
            new ScenarioMeta { EncCode = "ENC 08", Key = "B2_POKAYOKE", Title = "Dispositivos Poka-Yoke nas Esteiras", ShortHint = "Implantar pino-guia + sensor + desviador automático NOK na Sala B2.", DefaultRound = "Depois", Objectives = new[] { "Acessar estação Poka-Yoke na Sala de Qualidade (S2)", "Instalar dispositivo à prova de erros (0% escape)", "Observar o desviador físico rejeitando peças NOK nas esteiras" } },
            new ScenarioMeta { EncCode = "ENC 09", Key = "B3_ERGO", Title = "Ergonomia NR-11/NR-17 (Linha B) & CNV", ShortHint = "Ajuste a bancada ergonômica na Linha B e converse com Roberto (2º Turno).", DefaultRound = "Depois", Objectives = new[] { "Ajustar altura (90–102 cm), paleteira e micropausas na Linha B", "Validar queda de fadiga / ganho de Performance no OEE [O]", "Treinar passagem de turno em CNV com Roberto [E] (T10)" } },
            new ScenarioMeta { EncCode = "ENC 10", Key = "S5A_LOTO", Title = "Bloqueio LOTO 380V (NR-10/NR-12) & Júri Ético", ShortHint = "Execute na ordem exata os 4 passos de Energia Zero no Painel 380V (Oficina Oeste S5).", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs e ir à Oficina Elétrica Oeste (Setor 5)", "Executar os 4 passos LOTO sem erro de sequência (Energia Zero)", "Consultar Fernanda (Perita NR-12) para fundamentar a Ata T11" } },
            new ScenarioMeta { EncCode = "ENC 11", Key = "B4_KANBAN", Title = "Fábrica Puxada — Kanban, FIFO & Lei de Little", ShortHint = "Configure Flow-Rack FIFO, Ponto de Pedido e Limite de WIP no Almoxarifado S3 ou Escritório PCP 2º andar.", DefaultRound = "Depois", Objectives = new[] { "Ativar FIFO e calibrar Ponto de Pedido (2–3 cx) + WIP (6–12 pç)", "Conferir Lead Time (Lei de Little) no Painel Digital PCP / Analytics [O]", "Acompanhar abastecimento do AGV Milk Run e consolidar T12" } },
            new ScenarioMeta { EncCode = "ENC 12", Key = "B4_SMED", Title = "Lab. Plásticos — Troca Rápida SMED (≤ 55 s)", ShortHint = "Reduza o setup da Linha B de 150 s para ≤ 55 s separando Interno×Externo + engate rápido sem violar NR-12.", DefaultRound = "Depois", Objectives = new[] { "Acessar Estação SMED na Linha B", "Converter etapas externas + ativar engate rápido/batente (≤ 55 s)", "Confirmar respeito à NR-12 e ganho de Disponibilidade no OEE (T13)" } },
            new ScenarioMeta { EncCode = "ENC 13", Key = "B4_RESIDUOS", Title = "Resíduos CONAMA 275 / NR-25 (Ecoponto Docas)", ShortHint = "Classifique corretamente os 5 resíduos industriais no Ecoponto das Docas (S6).", DefaultRound = "Depois", Objectives = new[] { "Ir ao Ecoponto CONAMA 275 nas Docas (S6)", "Validar 5/5 coletores (Azul/Verm/Amar/Verde/Laranja Perigoso)", "Revisar roteiro da Rádio da Fábrica com Fernanda (T14)" } },
            new ScenarioMeta { EncCode = "ENC 15", Key = "B5_SMART40", Title = "Lab. Smart 4.0 — CLP, Sensores & Copiloto IA", ShortHint = "Configure limites seguros no CLP Smart 4.0 e consulte o Terminal IA PraxisOS no CCO/PCP.", DefaultRound = "Depois", Objectives = new[] { "Acessar Escritório CCO 4.0 ou PCP 2º Andar", "Calibrar Temp (65–80 °C), Pressão (6.5–7.8 bar) e Sensor Óptico", "Consultar diagnóstico de OEE no Terminal IA PraxisOS (T16)" } },
            new ScenarioMeta { EncCode = "ENC 16", Key = "B5_CRISE", Title = "Simulado de Crise Total (CCO)", ShortHint = "Aguarde a injeção docente (Ctrl+Shift+P) e resolva Sensor B + Milk Run + Sobretemperatura LOTO.", DefaultRound = "Depois", Objectives = new[] { "Identificar as 3 falhas simultâneas no SCADA 4K / Andon", "Restabelecer CLP Smart 4.0, Kanban Milk Run e Bloqueio LOTO", "Registrar tempos de resposta e montar POP NBR 9050 (T17)" } },
            new ScenarioMeta { EncCode = "ENC 17", Key = "B5_AUDIT", Title = "Prova Prática Individual (Auditoria C1–C6)", ShortHint = "Sessão individual anti-cola com seed exclusiva. Complete todas as estações C1–C6 e exporte .simlab v3.", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs + corrigir 8/8 desvios 5S + LOTO + Ergonomia (C1/C5)", "Concluir Conferência + Poka-Yoke (C2) e Kanban + SMED ≤ 55s (C3)", "Validar CONAMA (C4), Smart 4.0 (C5) e exportar .simlab v3 SHA-256 (C6)" } }
        };

        public FactorySimEngine Engine { get; private set; }
        public SimSessionState Session { get; private set; }
        public SimSnapshot LatestSnapshot { get; private set; }
        public bool SessionConfiguredByUser { get; private set; }

        public event Action<SimSnapshot> OnTelemetryTick;
        public event Action<DowntimeEventRecord> OnFactoryEvent;

        private float _uiTickAccum;

        private void Awake()
        {
            BuildNewSession(squadCode, scenarioKey, $"{baseSeed}_{squadCode}_{scenarioKey}", "Antes");
        }

        public void ConfigureSessionFromLogin(string newSquad, string newScenarioKey, string customSeed = null)
        {
            squadCode = string.IsNullOrWhiteSpace(newSquad) ? "Squad_01" : newSquad.Trim();
            scenarioKey = string.IsNullOrWhiteSpace(newScenarioKey) ? "B1_DIAG" : newScenarioKey.Trim();
            ScenarioMeta meta = GetScenarioMeta(scenarioKey);
            string round = meta != null ? meta.DefaultRound : "Antes";
            string finalSeed = string.IsNullOrWhiteSpace(customSeed)
                ? $"{baseSeed}_{squadCode}_{scenarioKey}"
                : customSeed.Trim();
            BuildNewSession(squadCode, scenarioKey, finalSeed, round);
            SessionConfiguredByUser = true;
            Session.rodadaStatus = "em_andamento";
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        private void BuildNewSession(string team, string cen, string seedVal, string defaultRound)
        {
            Session = new SimSessionState
            {
                equipe = team,
                cenarioAtivo = cen,
                rodadaAtual = defaultRound,
                seed = seedVal,
                autenticado = true
            };

            if (Engine != null) Engine.OnDowntimeEvent -= HandleEngineEvent;
            Engine = new FactorySimEngine(Session.seed);
            Engine.OnDowntimeEvent += HandleEngineEvent;
            Engine.SyncModifiers(Session);
            CriteriaEvaluator.Evaluate(Session);
            LatestSnapshot = Engine.GetSnapshot();
            SyncSessionOee();
        }

        public static ScenarioMeta GetScenarioMeta(string key)
        {
            for (int i = 0; i < OfficialScenarios.Length; i++)
                if (OfficialScenarios[i].Key == key) return OfficialScenarios[i];
            return OfficialScenarios[0];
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
