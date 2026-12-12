using System;
using System.Collections.Generic;
using System.Globalization;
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
            new ScenarioMeta { EncCode = "ENC 01", Key = "B1_DIAG", Title = "Integração, EPIs (NR-06) e Planta 2D", ShortHint = "Retire os 3 EPIs com CA no Dispenser Automático do Vestiário (G1), percorra os 2 galpões e exporte a Planta 2D Limpa (T01).", DefaultRound = "Antes", Objectives = new[] { "Equipar os 3 EPIs com CA válido no Dispenser NR-06 + justificativa", "Conversar com Fernanda (SST) sobre EPC antes de EPI", "Exportar Planta 2D Limpa no Minimapa [M] para o Mapa de Riscos (T01)" } },
            new ScenarioMeta { EncCode = "ENC 02", Key = "B1_5S", Title = "Auditoria 5S, NR-23 e NR-26 (Diagnóstico)", ShortHint = "Inspecione todos os 8 desvios 5S/NR-23 no Galpão 1 e Galpão 2 mantendo Rodada 'Antes'.", DefaultRound = "Antes", Objectives = new[] { "Equipar EPIs NR-06 e cruzar Portão B1", "Inspecionar os 8 pontos 5S/NR-23 no complexo (Rodada Antes)", "Validar sensos 5S com Fernanda e montar Relatório T02" } },
            new ScenarioMeta { EncCode = "ENC 03", Key = "B1_ANTES", Title = "Mapeamento de Paradas, Espaguete & OEE (Antes)", ShortHint = "Inicie o turno DES, registre paradas, exporte Paradas CSV + Espaguete PNG (Antes) — T03.", DefaultRound = "Antes", Objectives = new[] { "Acompanhar Turno DES, OEE e Gargalo no Analytics [O]", "Inspecionar os 8 desvios e medir distância (Rodada Antes)", "Exportar Espaguete PNG + Paradas CSV (Antes) (T03)" } },
            new ScenarioMeta { EncCode = "ENC 04", Key = "B1_DEPOIS", Title = "Pareto 80/20, APR e Rodada Depois (>= 30%)", ShortHint = "Use 'Ir p/ Depois' na barra superior, corrija os 8 desvios 5S para reduzir paradas >= 30% e exporte .simlab v3.", DefaultRound = "Depois", Objectives = new[] { "Corrigir os 8 desvios 5S na Rodada Depois (sem perder Antes)", "Comprovar redução >= 30% no Pareto [O] e ganho de OEE", "Exportar Espaguete (Depois) + Paradas CSV + .simlab v3 (T04/T05)" } },
            new ScenarioMeta { EncCode = "ENC 05", Key = "B2_CONF", Title = "Conferência Documental OP x Lote & Quarentena", ShortHint = "Vá à Sala de Qualidade (G1), valide os 6 lotes contra Desenho Téc. Rev. 03 e exporte Espelho RNC (T06/T07).", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs e acessar Sala de Qualidade (Galpão 1)", "Classificar 6/6 lotes (Aprovar x Quarentena) na Bancada B2", "Exportar Espelho_RNC_B2.csv e conferir queda do refugo no OEE" } },
            new ScenarioMeta { EncCode = "ENC 06", Key = "B2_RNC_MET", Title = "Metrologia, Amostragem & Abertura de RNC (T06)", ShortHint = "Consulta em planta: visite a Bancada de Metrologia (G1) e Sala de Qualidade para revisar tolerâncias +-0,2 mm e RNC.", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs e inspecionar Bancada de Metrologia/Qualidade (G1)", "Validar 6/6 lotes no Espelho B2 e exportar Espelho_RNC_B2.csv", "Consultar Carlos (Supervisor) para consolidar RNC (T06)" } },
            new ScenarioMeta { EncCode = "ENC 07", Key = "B2_5PORQUES", Title = "Ishikawa 6M & 5 Porquês da Causa Raiz (T07)", ShortHint = "Analise o Pareto [O] e o Refugo da Linha B com Carlos/Fernanda para montar o diagrama Ishikawa + 5 Porquês.", DefaultRound = "Depois", Objectives = new[] { "Consultar Pareto 80/20 e Refugo por linha no Analytics [O]", "Conferir desvios na Sala de Qualidade e Manutenção (térreo Mez.)", "Exportar Telemetria CSV e evidências para entrega T07" } },
            new ScenarioMeta { EncCode = "ENC 08", Key = "B2_POKAYOKE", Title = "Dispositivos Poka-Yoke nas Esteiras (T08)", ShortHint = "Implante pino-guia + sensor + desviador automático NOK na Sala de Qualidade (Galpão 1).", DefaultRound = "Depois", Objectives = new[] { "Acessar estação Poka-Yoke na Sala de Qualidade (G1)", "Instalar dispositivo à prova de erros (0% escape)", "Observar o desviador físico rejeitando peças NOK nas esteiras" } },
            new ScenarioMeta { EncCode = "ENC 09", Key = "B3_ERGO", Title = "Ergonomia NR-11/NR-17 (Linha B) & CNV (T09/T10)", ShortHint = "Ajuste a bancada ergonômica na Linha B dentro do teto R$ 3.500 e pratique CNV com Roberto (2º Turno).", DefaultRound = "Depois", Objectives = new[] { "Ajustar altura (90-102 cm), carga <= 20 kg e teto R$ 3.500 na Linha B", "Validar queda de fadiga / ganho de Performance no OEE [O]", "Treinar passagem de turno em CNV com Roberto [E] (T10)" } },
            new ScenarioMeta { EncCode = "ENC 10", Key = "S5A_LOTO", Title = "Bloqueio LOTO 380V (NR-10/NR-12) & Júri Ético (T11)", ShortHint = "Execute na ordem exata os 4 passos de Energia Zero no Painel 380V (Manutenção / Subestação Oeste G1).", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs e ir à Subestação / Manutenção sob Mezanino (G1)", "Executar os 4 passos LOTO sem erro de sequência (Energia Zero)", "Consultar Fernanda (Perita NR-12) para fundamentar a Ata T11" } },
            new ScenarioMeta { EncCode = "ENC 11", Key = "B4_KANBAN", Title = "Fábrica Puxada — Kanban, FIFO & Lei de Little (T12)", ShortHint = "Atravesse para o Galpão 2 (Picking/Kanban) ou suba ao PCP 2º andar, configure Flow-Rack FIFO e exporte Kanban_FIFO_B4.csv.", DefaultRound = "Depois", Objectives = new[] { "Ativar FIFO e calibrar Cartões (2-3) + WIP (6-12) no Galpão 2", "Exportar Kanban_FIFO_B4.csv e checar Lei de Little no Analytics [O]", "Acompanhar abastecimento do AGV Milk Run e consolidar T12" } },
            new ScenarioMeta { EncCode = "ENC 12", Key = "B4_SMED", Title = "Lab. Plásticos — Troca Rápida SMED (<= 55 s) (T13)", ShortHint = "Reduza o setup da Linha B (G1) de 150 s para <= 55 s separando Interno x Externo sem violar NR-12 e exporte SMED_Fluxo_B4.csv.", DefaultRound = "Depois", Objectives = new[] { "Acessar Estação SMED na Linha B (Galpão 1)", "Converter etapas externas + engate rápido/batente (<= 55 s) com NR-12", "Exportar SMED_Fluxo_B4.csv e confirmar ganho de Disponibilidade (T13)" } },
            new ScenarioMeta { EncCode = "ENC 13", Key = "B4_RESIDUOS", Title = "Resíduos CONAMA 275 / NR-25 (Ecoponto Galpão 2) (T14)", ShortHint = "Vá à Central Ambiental CONAMA 275 no Galpão 2, segregue os 6 resíduos (incluindo armadilha contaminada) + Dique + Log. Reversa.", DefaultRound = "Depois", Objectives = new[] { "Ir à Central Ambiental CONAMA 275 no Galpão 2", "Validar 6/6 coletores + Dique Classe I + Logística Reversa KLT", "Revisar roteiro da Rádio da Fábrica com Fernanda (T14)" } },
            new ScenarioMeta { EncCode = "ENC 14", Key = "B4_FECHAMENTO", Title = "Consolidação Bloco 4 & Inventário Logístico (T15)", ShortHint = "Percorra as 4 Ruas de Porta-Paletes do Galpão 2, converse com Paulo (Conferente) e consolide .simlab v3 B4.", DefaultRound = "Depois", Objectives = new[] { "Conversar com Paulo (Conferente G2) e Juliana (PCP 2º Andar)", "Conferir Kanban, SMED <= 55 s e CONAMA 275 (C3 e C4 OK)", "Exportar .simlab v3 e CSVs consolidados do Bloco 4 (T15)" } },
            new ScenarioMeta { EncCode = "ENC 15", Key = "B5_SMART40", Title = "Lab. Smart 4.0 — CLP, Sensores & Copiloto IA (T16)", ShortHint = "Acesse o CCO 4.0 (G1) ou PCP 2º Andar, configure os 3 sensores CLP + limites seguros + 3 ciclos PDCA e consulte a IA PraxisOS.", DefaultRound = "Depois", Objectives = new[] { "Acessar Escritório CCO 4.0 (G1) ou PCP 2º Andar", "Calibrar Temp/Pressão + 3 Sensores (Indutivo/Óptico/Capacitivo) + PDCA", "Consultar diagnóstico de OEE no Terminal IA PraxisOS (T16)" } },
            new ScenarioMeta { EncCode = "ENC 16", Key = "B5_CRISE", Title = "Simulado de Crise Total (CCO) (T17)", ShortHint = "Aguarde a injeção docente (Ctrl+Shift+P) e resolva Sensor B (Smart 4.0) + Milk Run (Galpão 2) + Sobretemp. LOTO (G1).", DefaultRound = "Depois", Objectives = new[] { "Identificar as 3 falhas simultâneas no SCADA 4K / Andon", "Restabelecer CLP Smart 4.0, Kanban Galpão 2 e Bloqueio LOTO", "Confirmar registro B5_CRISE no .simlab v3 e montar POP NBR 9050 (T17)" } },
            new ScenarioMeta { EncCode = "ENC 17", Key = "B5_AUDIT", Title = "Prova Prática Individual (Auditoria C1-C6) (T18)", ShortHint = "Sessão individual anti-cola com seed exclusiva. Complete todas as estações C1-C6, valide B5_AUDIT e exporte .simlab v3.", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs + corrigir 8/8 desvios 5S + LOTO + Ergonomia (C1/C5)", "Concluir Conferência + Poka-Yoke (C2) e Kanban + SMED <= 55 s (C3)", "Validar CONAMA (C4), Smart 4.0 (C5), B5_AUDIT e exportar .simlab v3 (C6)" } },
            new ScenarioMeta { EncCode = "ENC 18", Key = "B5_RECUP", Title = "Recuperação Paralela Orientada & Revisão Dossiê", ShortHint = "Modo recuperação MSEP: revise critérios pendentes (C1-C6) apontados pelo docente e reexporte evidências.", DefaultRound = "Depois", Objectives = new[] { "Verificar critérios C1-C6 no painel Auditoria Final (CCO)", "Refazer apenas as estações pendentes com justificativa técnica", "Exportar .simlab v3 revisado para reauditoria docente" } },
            new ScenarioMeta { EncCode = "ENC 19", Key = "B5_PREPARO", Title = "Ensaio da Banca Técnica & Portfólio AIAP (T19)", ShortHint = "Navegue livremente pelos 2 galpões para capturar evidências e ensaiar a defesa técnica da melhoria OEE.", DefaultRound = "Depois", Objectives = new[] { "Revisar OEE, Yamazumi e Pareto 80/20 no Analytics [O]", "Exportar Espaguete PNG e Telemetria CSV finais para slides", "Alinhar argumentos técnicos com Carlos, Fernanda e Juliana" } },
            new ScenarioMeta { EncCode = "ENC 20", Key = "B5_BANCA", Title = "Banca Final Integradora AIAP 2027 (T20)", ShortHint = "Apresentação executiva final: demonstre a planta 3D em Modo Cinema e comprove os ganhos no .simlab v3.", DefaultRound = "Depois", Objectives = new[] { "Apresentar tour guiado pelos Galpões 1 e 2 (Modo Cinema)", "Comprovar C1-C6 OK e assinatura SHA-256 íntegra no .simlab v3", "Entregar Dossiê Técnico Final AIAP 2027 no AVA (T20)" } }
        };

        public FactorySimEngine Engine { get; private set; }
        public SimSessionState Session { get; private set; }
        public SimSnapshot LatestSnapshot { get; private set; }
        public bool SessionConfiguredByUser { get; private set; }

        public event Action<SimSnapshot> OnTelemetryTick;
        public event Action<DowntimeEventRecord> OnFactoryEvent;

        private float _uiTickAccum;
        private bool _hadActiveCrisis;
        private double _crisisInjectedSimSec;

        private void Awake()
        {
            BuildNewSession(squadCode, scenarioKey, $"{baseSeed}_{squadCode}_{scenarioKey}", "Antes");
        }

        public void ConfigureSessionFromLogin(string newSquad, string newScenarioKey, string customSeed = null)
        {
            squadCode = SimlabSerializer.SanitizeFilePart(newSquad, "Squad_01");
            scenarioKey = string.IsNullOrWhiteSpace(newScenarioKey) ? "B1_DIAG" : newScenarioKey.Trim();
            ScenarioMeta meta = GetScenarioMeta(scenarioKey);
            string round = meta != null ? meta.DefaultRound : "Antes";
            string finalSeed = string.IsNullOrWhiteSpace(customSeed)
                ? $"{baseSeed}_{squadCode}_{scenarioKey}"
                : customSeed.Trim();
            BuildNewSession(squadCode, scenarioKey, finalSeed, round);
            SessionConfiguredByUser = true;
            Session.rodadaStatus = "em_andamento";
            RecordAuditEvent("SESSAO_INICIADA", $"Equipe {squadCode} iniciou {scenarioKey} (Rodada {round} · Seed {finalSeed}).");
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void SetAvatarAndRoles(string presetKey, Dictionary<string, string> papeis)
        {
            if (Session == null) return;
            if (!string.IsNullOrWhiteSpace(presetKey))
                Session.avatarPreset = presetKey.Trim();
            if (papeis != null && papeis.Count > 0)
            {
                Session.papeis = new Dictionary<string, string>();
                foreach (var kv in papeis)
                    Session.papeis[kv.Key] = string.IsNullOrWhiteSpace(kv.Value) ? "A1" : kv.Value.Trim();
            }
            RecordAuditEvent("PERFIL_SQUAD", $"Avatar={Session.avatarPreset} | Papéis={Session.papeis.Count}.");
        }

        public void SwitchRound(string newRound)
        {
            if (Session == null) return;
            string target = (newRound == "Depois") ? "Depois" : "Antes";
            if (Session.rodadaAtual == target) return;
            Session.rodadaAtual = target;
            CriteriaEvaluator.Evaluate(Session);
            SyncSessionOee();
            RecordAuditEvent("TROCA_RODADA", $"Rodada alterada para {target} (Dist Antes: {Session.distanciaAntesM:0.0} m | Insp: {CountTrue(Session.obstaculosInspecionados)}/8).");
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void RecordAuditEvent(string evento, string detalhe)
        {
            if (Session == null) return;
            if (Session.historicoAuditoria == null)
                Session.historicoAuditoria = new List<AuditLogEntry>();
            Session.historicoAuditoria.Add(new AuditLogEntry
            {
                ts = DateTime.Now.ToString("HH:mm:ss", CultureInfo.InvariantCulture),
                evento = evento ?? "EVENTO",
                detalhe = detalhe ?? ""
            });
            if (Session.historicoAuditoria.Count > 120)
                Session.historicoAuditoria.RemoveAt(0);
        }

        public void RecordMissionError(string missionKey, string detalhe)
        {
            if (Session == null || string.IsNullOrWhiteSpace(missionKey)) return;
            if (Session.tentativasMissoes == null)
                Session.tentativasMissoes = new Dictionary<string, int>();
            Session.tentativasMissoes.TryGetValue(missionKey, out int cur);
            Session.tentativasMissoes[missionKey] = cur + 1;
            RecordAuditEvent("ERRO_MISSAO", $"{missionKey} (tentativa #{cur + 1}): {detalhe}");
        }

        public void RecordEpiViolation(string context)
        {
            if (Session == null) return;
            Session.violacoesEPI++;
            CriteriaEvaluator.Evaluate(Session);
            RecordAuditEvent("VIOLACAO_EPI", $"#{Session.violacoesEPI} — {context}");
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        private static int CountTrue(Dictionary<string, bool> map)
        {
            if (map == null) return 0;
            int n = 0;
            foreach (var v in map.Values) if (v) n++;
            return n;
        }

        private void BuildNewSession(string team, string cen, string seedVal, string defaultRound)
        {
            _hadActiveCrisis = false;
            _crisisInjectedSimSec = 0.0;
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
            if (Engine == null || Session == null) return;
            if (!SessionConfiguredByUser || Session.rodadaStatus != "em_andamento") return;

            double dt = Time.fixedDeltaTime * timeScale;
            Engine.Step(dt);

            Session.tempoDecorridoSeg += dt;
            if (Session.tempoDecorridoSeg >= shiftDurationSec)
            {
                Session.rodadaStatus = "concluida";
                SyncSessionOee();
                RecordAuditEvent("TURNO_CONCLUIDO", $"Turno encerrado em {shiftDurationSec:0}s | OEE final: {LatestSnapshot.Oee.GlobalPct:0.0}%.");
                OnTelemetryTick?.Invoke(LatestSnapshot);
                return;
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
            SyncSessionOee();

            if (_hadActiveCrisis && (LatestSnapshot.ActiveFailures == null || LatestSnapshot.ActiveFailures.Count == 0))
            {
                _hadActiveCrisis = false;
                double responseSec = Math.Max(1.0, Session.tempoDecorridoSeg - _crisisInjectedSimSec);
                Session.missoesBlocos["B5_CRISE"] = true;
                RecordAuditEvent("CRISE_CONTIDA", $"Todas as falhas da crise contidas em {responseSec:0}s simulados!");
            }

            if (!missionKey.EndsWith("_DETALHE") && !missionKey.EndsWith("_CONFIG") && !missionKey.EndsWith("_SIM") && !missionKey.EndsWith("_REGRAS") && !missionKey.EndsWith("_SEG"))
                RecordAuditEvent("MISSAO_VALIDADA", $"{missionKey} concluída (OEE: {LatestSnapshot.Oee.GlobalPct:0.0}%).");

            CriteriaEvaluator.Evaluate(Session);
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void InjectTeacherFailure(CrisisFailureType failureType)
        {
            _hadActiveCrisis = true;
            _crisisInjectedSimSec = Session != null ? Session.tempoDecorridoSeg : 0.0;
            Engine.InjectFailure(failureType);
            SyncSessionOee();
            RecordAuditEvent("CRISE_INJETADA", $"Docente injetou falha: {failureType}.");
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void NormalizeFactory()
        {
            _hadActiveCrisis = false;
            Engine.NormalizeAll();
            SyncSessionOee();
            RecordAuditEvent("PLANTA_NORMALIZADA", "Docente normalizou todas as linhas.");
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        /// <summary>Exporta .simlab v3 SHA-256 pronto para importar no docente-auditoria.html.</summary>
        public string ExportSimlabToFolder(string blocoTag = "B1", string folderPath = null)
        {
            SyncSessionOee();
            string dir = ResolveExportFolder(folderPath);
            string safeTeam = SimlabSerializer.SanitizeFilePart(Session.equipe);
            string safeTag = SimlabSerializer.SanitizeFilePart(blocoTag, "UNITY");
            string filePath = Path.Combine(dir, $"PraxisVirtual_{safeTeam}_{safeTag}.simlab");
            RecordAuditEvent("EXPORT_SIMLAB", $"Exportado {Path.GetFileName(filePath)} (OEE {LatestSnapshot.Oee.GlobalPct:0.0}%).");
            File.WriteAllText(filePath, SimlabSerializer.BuildSimlabFileJson(Session));
            Debug.Log($"[PraxisVirtual] Arquivo .simlab v3 exportado em: {filePath}");
            return filePath;
        }

        /// <summary>Exporta qualquer planilha CSV padrão Excel-BR (UTF-8 BOM + ';') com nome sanitizado.</summary>
        public string ExportCsvToFolder(string baseFileName, string csvContent, string folderPath = null)
        {
            string dir = ResolveExportFolder(folderPath);
            string safeName = SimlabSerializer.SanitizeFilePart(baseFileName, "Export");
            string filePath = Path.Combine(dir, $"{safeName}.csv");
            File.WriteAllText(filePath, csvContent ?? "");
            RecordAuditEvent("EXPORT_CSV", $"Planilha {Path.GetFileName(filePath)} exportada.");
            Debug.Log($"[PraxisVirtual] CSV exportado em: {filePath}");
            return filePath;
        }

        public static string ResolveExportFolder(string folderPath = null)
        {
            if (!string.IsNullOrEmpty(folderPath))
            {
                Directory.CreateDirectory(folderPath);
                return folderPath;
            }
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            string dir = Directory.Exists(desktop) ? desktop : Application.persistentDataPath;
            Directory.CreateDirectory(dir);
            return dir;
        }
    }
}
