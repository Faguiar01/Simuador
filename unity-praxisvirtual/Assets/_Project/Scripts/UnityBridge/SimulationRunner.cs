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
        public string squadCode = "Aprendiz_01";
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
            new ScenarioMeta { EncCode = "ENC 01", Key = "B1_DIAG", Title = "Integração SENAI, EPIs (NR-06) e Mapa de Riscos (T01)", ShortHint = "Faça o onboarding no Centro SENAI (Prof. Fabio + 5 questões), vista uniforme/Kit Básico NR-06, percorra os 2 galpões e exporte a Planta 2D para o PRAXIS ERP (T01).", DefaultRound = "Antes", Objectives = new[] { "Concluir slides + avaliação 5Q no Centro SENAI (Prof. Fabio)", "Trocar para Uniforme PRAXIS + retirar Kit Básico NR-06 (CA válido)", "Exportar Planta 2D Limpa [M] e preencher Mapa de Riscos no PRAXIS ERP (T01)" } },
            new ScenarioMeta { EncCode = "ENC 02", Key = "B1_5S", Title = "Auditoria Fábrica Modelo 5S, NR-23 e NR-26 (T02)", ShortHint = "Com Kit Básico NR-06, audite os 8 pontos da Fábrica Modelo 5S (G1/G2) e contraste no PRAXIS ERP com as fotos da Oficina SENAI (T02).", DefaultRound = "Antes", Objectives = new[] { "Equipar Kit Básico NR-06 e percorrer Galpão 1 e Galpão 2", "Auditar os 8 pontos exemplares de 5S / NR-23 / NR-26 (Rodada Antes)", "Validar sensos 5S com Fernanda e montar Relatório Fotográfico no ERP (T02)" } },
            new ScenarioMeta { EncCode = "ENC 03", Key = "B1_ANTES", Title = "Jornada do Lote PV-400 — Espaguete, Paradas & OEE (T03)", ShortHint = "Vista o EPI, ative a Trilha Espaguete [T] e cumpra as 8 etapas numeradas (Docas G2 -> Baia WMS -> Almoxarifado -> PCP 2o Andar -> Fases 1-3 -> Manutencao -> Qualidade -> Expedicao). Ao finalizar, tudo sincroniza direto no PRAXIS ERP!", DefaultRound = "Antes", Objectives = new[] { "Equipar EPI NR-06 e ligar a Trilha Espaguete [T] no piso", "Concluir a Jornada do Lote PV-400 (Etapas 1 a 8 em sequencia)", "Conferir Painel OEE [O] e salvar direto para o PRAXIS ERP (T03)" } },
            new ScenarioMeta { EncCode = "ENC 04", Key = "B1_DEPOIS", Title = "Pareto 80/20, APR e Rodada Depois (>= 30%) (T04/T05)", ShortHint = "Use 'Ir p/ Depois', retire EPIs específicos (NR-10/CONAMA), conclua 8 melhorias (>= 30% no Pareto) e importe CSV + .simlab v3 no PRAXIS ERP (T04/T05).", DefaultRound = "Depois", Objectives = new[] { "Retirar EPIs específicos (NR-10/CONAMA) e concluir 8 melhorias na Rodada Depois", "Comprovar redução >= 30% no Pareto [O] e ganho de OEE", "Exportar CSV Depois + .simlab v3 para o PRAXIS ERP (T04/T05)" } },
            new ScenarioMeta { EncCode = "ENC 05", Key = "B2_CONF", Title = "Conferência Documental OP x Lote PV-400 & RNC (T06)", ShortHint = "Retire NR-11, visite o Lab. de Materiais (PA66/Metais), audite os 6 lotes PV-400 na Qualidade e exporte Espelho_RNC_B2.csv para o PRAXIS ERP (T06).", DefaultRound = "Depois", Objectives = new[] { "Retirar Capacete+Colete NR-11 e visitar Lab. de Materiais (PA66/Aço/Alum.)", "Classificar 6/6 lotes PV-400 (Aprovar x Quarentena) na Sala de Qualidade", "Exportar Espelho_RNC_B2.csv e redigir RNC no PRAXIS ERP (T06)" } },
            new ScenarioMeta { EncCode = "ENC 06", Key = "B2_INSP", Title = "Inspeção Visual por Atributos, Amostra-Padrão & Quarentena (T07)", ShortHint = "Visite Qualidade, Bancada de Metrologia, Quarentena e Área de Retrabalho PV-400; valide critérios objetivos com Helena e lance no PRAXIS ERP (T07).", DefaultRound = "Depois", Objectives = new[] { "Inspecionar Sala de Qualidade, Quarentena e Área de Retrabalho PV-400", "Validar critérios visuais objetivos (Amostra-Padrão OK x NOK) com Helena", "Preencher Folha de Inspeção e Etiqueta Vermelha no PRAXIS ERP (T07)" } },
            new ScenarioMeta { EncCode = "ENC 07", Key = "B2_CSI", Title = "CSI Chão de Fábrica — Ishikawa 6M & 5 Porquês (T08)", ShortHint = "Investigue os refugos da Fase 2 no Analytics [O] e entreviste Roberto (DDS), Helena (Qualidade) e Carlos (Produção) para o Dossiê CSI no PRAXIS ERP (T08).", DefaultRound = "Depois", Objectives = new[] { "Consultar Pareto de refugo no Analytics [O] e visitar Fase 2 (Kanban)", "Entrevistar Roberto (DDS), Helena (Qualidade) e Carlos (Produção) em 3D", "Estruturar Ishikawa 6M e 5 Porquês no PRAXIS ERP (T08)" } },
            new ScenarioMeta { EncCode = "ENC 08", Key = "B2_POKAYOKE", Title = "Dispositivos Poka-Yoke & Gestão Visual (T09)", ShortHint = "Retire Luvas Anticorte NR-12, configure as 3 camadas na Bancada Poka-Yoke (0% escape), veja o desviador 3D e documente no PRAXIS ERP (T09).", DefaultRound = "Depois", Objectives = new[] { "Retirar Luvas Anticorte NR-12 (CA 35412) no Dispenser", "Validar 3 camadas Poka-Yoke (0% escape em 10 peças) na Sala de Qualidade", "Observar desviador NOK nas esteiras e anexar foto do protótipo no ERP (T09)" } },
            new ScenarioMeta { EncCode = "ENC 09", Key = "B3_ERGO", Title = "Ergonomia NR-11/NR-17 (Fase 2) & Passagem de Turno CNV (T10)", ShortHint = "Adeque a estação NR-17 na Fase 2 (<= R$ 3.500), teste carrinhos [E], sente na Sala DDS/Kaizen para CNV com Roberto e gere o PDF no PRAXIS ERP (T10).", DefaultRound = "Depois", Objectives = new[] { "Ajustar altura (90-102 cm), carga <= 20 kg e teto R$ 3.500 na Fase 2", "Testar carrinho empurrável [E] e checar ganho de Performance no OEE [O]", "Praticar CNV com Roberto na Sala DDS (e RH 2º Andar) -> PRAXIS ERP (T10)" } },
            new ScenarioMeta { EncCode = "ENC 10", Key = "S5A_LOTO", Title = "Bloqueio LOTO 380V (Subestação Externa) & Júri Ético (T11)", ShortHint = "Retire Luvas Isolantes NR-10, passe no PCM (Manutenção), saia pela Porta Oeste até a Subestação Externa 380V, faça os 4 passos LOTO e consulte Fernanda (T11).", DefaultRound = "Depois", Objectives = new[] { "Retirar Luvas Isolantes NR-10 (CA 28910) e abrir parada no Terminal PCM", "Sair pela Porta de Serviço Oeste até Subestação 380V e executar 4 passos LOTO", "Consultar Perita Fernanda e lavrar Ata do Júri no PRAXIS ERP (T11)" } },
            new ScenarioMeta { EncCode = "ENC 11", Key = "B4_KANBAN", Title = "Fábrica Puxada — Kanban, FIFO, Milk Run & NR-11 (T12)", ShortHint = "Retire NR-11, atravesse ao Galpão 2 Logística, calibre Kanban/FIFO (0 rupturas), opere a Empilhadeira NR-11 e exporte Kanban_FIFO_B4.csv p/ o ERP (T12).", DefaultRound = "Depois", Objectives = new[] { "Retirar Capacete+Colete NR-11 e calibrar Kanban/FIFO/Milk Run no Galpão 2", "Exportar Kanban_FIFO_B4.csv e checar Lei de Little no Analytics [O]", "Operar Empilhadeira NR-11 / acompanhar AGV e lançar no PRAXIS ERP (T12)" } },
            new ScenarioMeta { EncCode = "ENC 12", Key = "B4_SMED", Title = "Lab. Plásticos — Injetora PA66 & Troca Rápida SMED (<= 55 s) (T13)", ShortHint = "Retire Luva NR-12, visite Ferramentaria/Polímeros, opere a Injetora PA66 + Talha SMED 3D (moldes PV-400), reduza setup <= 55 s e exporte CSV p/ ERP (T13).", DefaultRound = "Depois", Objectives = new[] { "Retirar Luvas Anticorte NR-12 e visitar Ferramentaria + Central PA66", "Operar Injetora PA66 + Talha SMED 3D e reduzir setup 150s -> <= 55s (NR-12)", "Exportar SMED_Fluxo_B4.csv e preencher cronoanálise no PRAXIS ERP (T13)" } },
            new ScenarioMeta { EncCode = "ENC 13", Key = "B4_RESIDUOS", Title = "Resíduos CONAMA 275 / NR-25 & Rádio da Fábrica (T14)", ShortHint = "Retire Respirador PFF2 + Luva Química, vá à Central Ambiental no Galpão 2, valide 6/6 coletores + Dique Classe I + Log. Reversa KLT e escreva no ERP (T14).", DefaultRound = "Depois", Objectives = new[] { "Retirar Respirador PFF2 + Luva Química (CA 38944) no Dispenser", "Validar 6/6 coletores + Dique Classe I + Logística Reversa KLT no Galpão 2", "Revisar roteiro da Rádio da Fábrica com Fernanda no PRAXIS ERP (T14)" } },
            new ScenarioMeta { EncCode = "ENC 14", Key = "B4_FECHAMENTO", Title = "Mezanino Adm (PCP/Fin/Mkt), SIPOC, Orçamento & 5W2H (T15)", ShortHint = "Suba ao Mezanino 2º Andar: alinhe SIPOC/OEE com Juliana (PCP), teto R$ 5.000 com Patrícia (Financeiro) e cliente PV-400 com Lucas (Marketing) -> ERP (T15).", DefaultRound = "Depois", Objectives = new[] { "Consultar Juliana (PCP), Patrícia (Financeiro) e Lucas (Marketing) no 2º Andar", "Exportar Telemetria CSV e .simlab v3 consolidado do Bloco 4", "Preencher SIPOC, Priorizador R$ 5.000 e 5W2H no PRAXIS ERP (T15)" } },
            new ScenarioMeta { EncCode = "ENC 15", Key = "B5_SMART40", Title = "Lab. Smart 4.0 — Instrumentação, Sensores, CLP & LGPD (T16)", ShortHint = "Visite Sala de Instrumentação (4-20 mA) e Manut. Robótica, calibre 3 sensores + CLP + 3 ciclos PDCA no CCO/Lab Smart 4.0 e documente no PRAXIS ERP (T16).", DefaultRound = "Depois", Objectives = new[] { "Visitar Sala de Instrumentação (4-20 mA) e Manutenção Robótica", "Calibrar Temp/Pressão + 3 Sensores + 3 ciclos PDCA no CCO / Lab Smart 4.0", "Consultar Copiloto IA PraxisOS e registrar análise LGPD no PRAXIS ERP (T16)" } },
            new ScenarioMeta { EncCode = "ENC 16", Key = "B5_CRISE", Title = "Simulado de Crise Total (CCO) & POP Acessível NBR 9050 (T17)", ShortHint = "Acione Crise no CCO (ou aguarde Ctrl+Shift+P), resolva LOTO Subestação 380V + Lab Smart 4.0 + Kanban G2 com EPIs corretos e monte POP no PRAXIS ERP (T17).", DefaultRound = "Depois", Objectives = new[] { "Identificar as 3 falhas simultâneas no SCADA 4K / Torres Andon", "Restabelecer Subestação 380V (NR-10), Smart 4.0 e Kanban G2 (NR-11)", "Consolidar Diário da Crise + POP Visual NBR 9050 no PRAXIS ERP (T17)" } },
            new ScenarioMeta { EncCode = "ENC 17", Key = "B5_AUDIT", Title = "Prova Prática Individual (Auditoria C1-C6) & Rec. Paralela (T18)", ShortHint = "Sessão individual anti-cola (seed exclusiva). Conclua C1-C6 com EPIs por setor, devolva EPI no fim do turno, exporte .simlab v3 SHA-256 e importe no ERP (T18).", DefaultRound = "Depois", Objectives = new[] { "Equipar EPIs por setor + 8/8 5S + Ergonomia NR-17 + LOTO Subestação (C1)", "Concluir Conferência PV-400 + Poka-Yoke (C2) e Kanban G2 + SMED <= 55 s (C3)", "Validar CONAMA (C4), Smart 4.0 (C5), B5_AUDIT + Devolução EPI -> ERP (T18)" } },
            new ScenarioMeta { EncCode = "ENC 18", Key = "B5_HACKATHON", Title = "Hackathon Inova+ — Sprints, Protótipo & Viabilidade (T19)", ShortHint = "Navegue livremente pela planta capturando evidências da dor escolhida, valide payback/NRs no Mezanino e monte Canvas + fotos no PRAXIS ERP (T19).", DefaultRound = "Depois", Objectives = new[] { "Coletar evidências 3D e indicadores da dor escolhida na planta PV-400", "Validar payback (Patrícia Fin.), NRs (Fernanda) e viabilidade (Carlos)", "Preencher Canvas Hackathon Inova+ e anexar fotos no PRAXIS ERP (T19)" } },
            new ScenarioMeta { EncCode = "ENC 19", Key = "B5_SABATINA", Title = "Protótipo Final, Mídia Pitch (2-3 min) & Sabatina Tubarões (T19)", ShortHint = "Capture cenas 3D e gráficos [O] para o vídeo Pitch (2-3 min), realize a Sabatina com a Diretoria no Mezanino e finalize o roteiro no PRAXIS ERP (T19).", DefaultRound = "Depois", Objectives = new[] { "Capturar cenas 3D / Analytics [O] para o vídeo demonstrativo (2-3 min)", "Responder objeções na Sabatina (Patrícia, Lucas, Carlos e Fernanda)", "Registrar roteiro e respostas blindadas no PRAXIS ERP (T19 Final)" } },
            new ScenarioMeta { EncCode = "ENC 20", Key = "B5_BANCA", Title = "Grande Final — Banca Shark Tank, Dossiê & Portfólio (T20)", ShortHint = "Apresente a planta 3D PV-400 em Modo Cinema, comprove ganhos no .simlab v3 SHA-256 e emita seu Dossiê Consolidado + Portfólio em PDF no PRAXIS ERP (T20).", DefaultRound = "Depois", Objectives = new[] { "Apresentar tour executivo pelos Galpões 1 e 2 (Modo Cinema)", "Comprovar C1-C6 OK e assinatura SHA-256 íntegra no .simlab v3", "Emitir Dossiê Consolidado + Autoavaliação CS1-CS8 + Portfólio no ERP (T20)" } }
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
            squadCode = SimlabSerializer.SanitizeFilePart(newSquad, "Aprendiz_01");
            scenarioKey = string.IsNullOrWhiteSpace(newScenarioKey) ? "B1_DIAG" : newScenarioKey.Trim();
            ScenarioMeta meta = GetScenarioMeta(scenarioKey);
            string round = meta != null ? meta.DefaultRound : "Antes";
            string finalSeed = string.IsNullOrWhiteSpace(customSeed)
                ? $"{baseSeed}_{squadCode}_{scenarioKey}"
                : customSeed.Trim();
            BuildNewSession(squadCode, scenarioKey, finalSeed, round);
            SessionConfiguredByUser = true;
            Session.rodadaStatus = "em_andamento";
            RecordAuditEvent("SESSAO_INICIADA", $"Aprendiz {squadCode} iniciou {scenarioKey} (Rodada {round} · Seed {finalSeed}).");
            OnTelemetryTick?.Invoke(LatestSnapshot);
        }

        public void SetAvatarAndRoles(string presetKey, Dictionary<string, string> papeis = null)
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
            RecordAuditEvent("PERFIL_APRENDIZ", $"Avatar={Session.avatarPreset}.");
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

        public int GetCurrentEncounterNumber()
        {
            if (Session == null) return 1;
            for (int i = 0; i < OfficialScenarios.Length; i++)
                if (OfficialScenarios[i].Key == Session.cenarioAtivo) return i + 1;
            return 1;
        }

        /// <summary>
        /// Envia automaticamente a sessão (.simlab v3 SHA-256) e o Espaguete PNG para o localStorage
        /// compartilhado com o PRAXIS ERP do aluno — zero upload manual de arquivo!
        /// </summary>
        public void SyncStateDirectlyToErp(PraxisMinimapAndExporter minimap = null)
        {
            if (Session == null) return;
            SyncSessionOee();
            int encNum = GetCurrentEncounterNumber();
            string json = SimlabSerializer.BuildSimlabFileJson(Session);
            byte[] spBytes = minimap != null ? minimap.CaptureSpaghettiPngBytes() : null;
            PraxisWebBridge.SaveSimSyncToErp(encNum, json, spBytes);
        }

        /// <summary>Exporta .simlab v3 SHA-256 pronto para importar no PRAXIS ERP e no docente-auditoria.html.</summary>
        public string ExportSimlabToFolder(string blocoTag = "B1", string folderPath = null)
        {
            SyncSessionOee();
            string safeTeam = SimlabSerializer.SanitizeFilePart(Session.equipe);
            string safeTag = SimlabSerializer.SanitizeFilePart(blocoTag, "UNITY");
            string fileName = $"PraxisVirtual_{safeTeam}_{safeTag}.simlab";
            RecordAuditEvent("EXPORT_SIMLAB", $"Exportado {fileName} (OEE {LatestSnapshot.Oee.GlobalPct:0.0}%).");
            string json = SimlabSerializer.BuildSimlabFileJson(Session);
#if UNITY_WEBGL && !UNITY_EDITOR
            PraxisWebBridge.DownloadTextFile(fileName, json, "application/json;charset=utf-8");
            Debug.Log($"[PraxisVirtual] Download WebGL iniciado: {fileName}");
            return $"Downloads/{fileName}";
#else
            string dir = ResolveExportFolder(folderPath);
            string filePath = Path.Combine(dir, fileName);
            File.WriteAllText(filePath, json);
            Debug.Log($"[PraxisVirtual] Arquivo .simlab v3 exportado em: {filePath}");
            return filePath;
#endif
        }

        /// <summary>Exporta qualquer planilha CSV padrão Excel-BR (UTF-8 BOM + ';') com nome sanitizado.</summary>
        public string ExportCsvToFolder(string baseFileName, string csvContent, string folderPath = null)
        {
            string safeName = SimlabSerializer.SanitizeFilePart(baseFileName, "Export");
            string fileName = $"{safeName}.csv";
            RecordAuditEvent("EXPORT_CSV", $"Planilha {fileName} exportada.");
#if UNITY_WEBGL && !UNITY_EDITOR
            PraxisWebBridge.DownloadTextFile(fileName, csvContent ?? "", "text/csv;charset=utf-8");
            Debug.Log($"[PraxisVirtual] Download WebGL CSV iniciado: {fileName}");
            return $"Downloads/{fileName}";
#else
            string dir = ResolveExportFolder(folderPath);
            string filePath = Path.Combine(dir, fileName);
            File.WriteAllText(filePath, csvContent ?? "");
            Debug.Log($"[PraxisVirtual] CSV exportado em: {filePath}");
            return filePath;
#endif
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
