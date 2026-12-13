using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace PraxisVirtual.Core
{
    /// <summary>
    /// Serializador .simlab v3 com assinatura SHA-256 BIT-A-BIT COMPATÍVEL com
    /// simulador/js/dataEngine.js e docente-auditoria.html!
    /// Sem dependências externas (JSON canônico com chaves ordenadas em Ordinal).
    /// </summary>
    public static class SimlabSerializer
    {
        public const string ChecksumSalt = "NM_SIMLAB_40_V26_INTEGRITY_2027";
        public const int SchemaVersion = 3;

        /// <summary>Remove caracteres inválidos para nome de arquivo Windows/Linux (previne path traversal).</summary>
        public static string SanitizeFilePart(string raw, string fallback = "Aprendiz_01")
        {
            if (string.IsNullOrWhiteSpace(raw)) return fallback;
            var sb = new StringBuilder(raw.Length);
            foreach (char c in raw.Trim())
            {
                if ((c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9') || c == '_' || c == '-')
                    sb.Append(c);
                else if (c == ' ')
                    sb.Append('_');
            }
            string clean = sb.ToString().Trim('_');
            if (clean.Length > 40) clean = clean.Substring(0, 40);
            return string.IsNullOrEmpty(clean) ? fallback : clean;
        }

        private static string FmtBr(double value, int decimals = 1)
        {
            string fmt = decimals <= 0 ? "0" : "0." + new string('0', decimals);
            return value.ToString(fmt, CultureInfo.InvariantCulture).Replace('.', ',');
        }

        private static string SanitizeCsvCell(string val)
        {
            return (val ?? string.Empty).Replace(";", ",").Replace("\r", " ").Replace("\n", " ").Trim();
        }

        public static string Sha256Hex(string input)
        {
            using var sha = SHA256.Create();
            byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(input ?? string.Empty));
            var sb = new StringBuilder(64);
            for (int i = 0; i < bytes.Length; i++) sb.Append(bytes[i].ToString("x2"));
            return sb.ToString();
        }

        public static string BuildCanonicalPayloadV3(SimSessionState s)
        {
            var dict = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["avatarPreset"] = string.IsNullOrEmpty(s.avatarPreset) ? "ana_fem" : s.avatarPreset,
                ["blocosLiberados"] = s.blocosLiberados ?? new List<int> { 1 },
                ["cenarioAtivo"] = string.IsNullOrEmpty(s.cenarioAtivo) ? null : s.cenarioAtivo,
                ["criterios"] = s.criterios ?? new Dictionary<string, string>(),
                ["distanciaAntesM"] = Math.Round(s.distanciaAntesM, 2),
                ["distanciaDepoisM"] = Math.Round(s.distanciaDepoisM, 2),
                ["epiEquipado"] = s.epiEquipado,
                ["epiJustificativa"] = s.epiJustificativa ?? "",
                ["equipe"] = s.equipe ?? "Aprendiz_01",
                ["missoesBlocos"] = s.missoesBlocos ?? new Dictionary<string, object>(),
                ["modoReposicao"] = s.modoReposicao,
                ["obstaculosCorrigidos"] = s.obstaculosCorrigidos ?? new Dictionary<string, bool>(),
                ["obstaculosInspecionados"] = s.obstaculosInspecionados ?? new Dictionary<string, bool>(),
                ["oeeSnapshot"] = s.oeeSnapshot == null ? null : new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["disponibilidade"] = s.oeeSnapshot.disponibilidade,
                    ["gargalo"] = s.oeeSnapshot.gargalo,
                    ["leadTimeMin"] = s.oeeSnapshot.leadTimeMin,
                    ["oee"] = s.oeeSnapshot.oee,
                    ["performance"] = s.oeeSnapshot.performance,
                    ["qualidade"] = s.oeeSnapshot.qualidade,
                    ["smedLinhaBSeg"] = s.oeeSnapshot.smedLinhaBSeg,
                    ["wipMedio"] = s.oeeSnapshot.wipMedio
                },
                ["papeis"] = s.papeis ?? new Dictionary<string, string>(),
                ["rodadaAtual"] = string.IsNullOrEmpty(s.rodadaAtual) ? "Antes" : s.rodadaAtual,
                ["rodadaStatus"] = string.IsNullOrEmpty(s.rodadaStatus) ? "nao_iniciada" : s.rodadaStatus,
                ["seed"] = s.seed ?? "B1_SEED_2027",
                ["tentativasChaveInvalidas"] = s.tentativasChaveInvalidas,
                ["tentativasMissoes"] = s.tentativasMissoes ?? new Dictionary<string, int>(),
                ["versao"] = s.versao ?? "4.0 MSEP (PraxisVirtual Pro Unity)",
                ["violacoesEPI"] = s.violacoesEPI
            };
            return ToCanonicalJson(dict);
        }

        public static string ComputeChecksumV3(SimSessionState session)
        {
            string payload = BuildCanonicalPayloadV3(session);
            return Sha256Hex(payload + "|" + ChecksumSalt);
        }

        /// <summary>
        /// Gera o texto JSON completo pronto para salvar como PraxisVirtual_{Equipe}_{Bloco}.simlab
        /// e ser importado diretamente no Consolidador Docente (docente-auditoria.html).
        /// </summary>
        public static string BuildSimlabFileJson(SimSessionState session, DateTime? timestamp = null)
        {
            CriteriaEvaluator.Evaluate(session);
            string checksum = ComputeChecksumV3(session);
            string ts = (timestamp ?? DateTime.Now).ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);

            var auditList = new List<object>();
            if (session.historicoAuditoria != null)
            {
                foreach (var entry in session.historicoAuditoria)
                {
                    if (entry == null) continue;
                    auditList.Add(new SortedDictionary<string, object>(StringComparer.Ordinal)
                    {
                        ["detalhe"] = entry.detalhe ?? "",
                        ["evento"] = entry.evento ?? "",
                        ["ts"] = entry.ts ?? ""
                    });
                }
            }

            var dados = new SortedDictionary<string, object>(StringComparer.Ordinal)
            {
                ["adulterado"] = session.adulterado,
                ["autenticado"] = session.autenticado,
                ["avatarPreset"] = string.IsNullOrEmpty(session.avatarPreset) ? "ana_fem" : session.avatarPreset,
                ["blocosLiberados"] = session.blocosLiberados ?? new List<int> { 1 },
                ["cenarioAtivo"] = session.cenarioAtivo,
                ["criterios"] = session.criterios,
                ["distanciaAntesM"] = Math.Round(session.distanciaAntesM, 2),
                ["distanciaDepoisM"] = Math.Round(session.distanciaDepoisM, 2),
                ["epiEquipado"] = session.epiEquipado,
                ["epiJustificativa"] = session.epiJustificativa ?? "",
                ["equipe"] = session.equipe ?? "Aprendiz_01",
                ["historicoAuditoria"] = auditList,
                ["missoesBlocos"] = session.missoesBlocos,
                ["modoReposicao"] = session.modoReposicao,
                ["obstaculosCorrigidos"] = session.obstaculosCorrigidos,
                ["obstaculosInspecionados"] = session.obstaculosInspecionados,
                ["oeeSnapshot"] = session.oeeSnapshot == null ? null : new SortedDictionary<string, object>(StringComparer.Ordinal)
                {
                    ["disponibilidade"] = session.oeeSnapshot.disponibilidade,
                    ["gargalo"] = session.oeeSnapshot.gargalo,
                    ["leadTimeMin"] = session.oeeSnapshot.leadTimeMin,
                    ["oee"] = session.oeeSnapshot.oee,
                    ["performance"] = session.oeeSnapshot.performance,
                    ["qualidade"] = session.oeeSnapshot.qualidade,
                    ["smedLinhaBSeg"] = session.oeeSnapshot.smedLinhaBSeg,
                    ["wipMedio"] = session.oeeSnapshot.wipMedio
                },
                ["papeis"] = session.papeis,
                ["rodadaAtual"] = session.rodadaAtual,
                ["rodadaStatus"] = session.rodadaStatus,
                ["seed"] = session.seed,
                ["tempoDecorridoSeg"] = Math.Round(session.tempoDecorridoSeg, 1),
                ["tentativasChaveInvalidas"] = session.tentativasChaveInvalidas,
                ["tentativasMissoes"] = session.tentativasMissoes,
                ["versao"] = session.versao,
                ["violacoesEPI"] = session.violacoesEPI
            };

            var root = new Dictionary<string, object>
            {
                ["formato"] = "PraxisVirtual_SimLab_State",
                ["schemaChecksum"] = SchemaVersion,
                ["geradoEm"] = ts,
                ["checksumSHA256"] = checksum,
                ["dados"] = dados
            };
            return ToCanonicalJson(root);
        }

        /// <summary>Exporta série temporal Telemetria_Turno.csv (padrão Excel Brasil: UTF-8 BOM + ';').</summary>
        public static string BuildTelemetryCsv(IReadOnlyList<TelemetrySample> history, string seed)
        {
            var sb = new StringBuilder("\uFEFF");
            sb.AppendLine("TempoSim_s;OEE_Pct;Disponibilidade_Pct;Performance_Pct;Qualidade_Pct;WIP_Pecas;LeadTime_Little_Min;Gargalo;Temperatura_C;Seed");
            foreach (var r in history)
            {
                sb.AppendLine(string.Join(";",
                    r.TSec,
                    FmtBr(r.Oee, 1),
                    FmtBr(r.Disp, 1),
                    FmtBr(r.Perf, 1),
                    FmtBr(r.Qual, 1),
                    r.Wip,
                    FmtBr(r.LeadTimeMin, 2),
                    SanitizeCsvCell(r.Gargalo),
                    FmtBr(r.TempC, 1),
                    SanitizeCsvCell(seed)));
            }
            return sb.ToString();
        }

        /// <summary>Exporta Paradas_Antes/Depois.csv (T03/T04 — Pareto 80/20 + Eventos de Parada).</summary>
        public static string BuildParadasCsv(SimSessionState session, FactorySimEngine engine, string rodada = null)
        {
            string rTag = string.IsNullOrEmpty(rodada) ? (session?.rodadaAtual ?? "Antes") : rodada;
            var snap = engine != null ? engine.GetSnapshot() : null;
            var events = engine != null ? engine.GetDowntimeEvents() : null;
            var sb = new StringBuilder("\uFEFF");
            sb.AppendLine("Equipe;Cenario;Rodada;TempoSim_s;Linha;Categoria_Pareto;TempoParada_s;OEE_Pct;Distancia_m;Descricao;Seed");
            string team = SanitizeCsvCell(session?.equipe ?? "Aprendiz_01");
            string cen = SanitizeCsvCell(session?.cenarioAtivo ?? "B1_ANTES");
            string seed = SanitizeCsvCell(session?.seed ?? "B1_SEED_2027");
            double oee = snap != null ? snap.Oee.GlobalPct : (session?.oeeSnapshot?.oee ?? 0.0);
            double dist = rTag == "Depois" ? (session?.distanciaDepoisM ?? 0.0) : (session?.distanciaAntesM ?? 0.0);

            if (events != null && events.Count > 0)
            {
                foreach (var ev in events)
                {
                    sb.AppendLine(string.Join(";",
                        team, cen, SanitizeCsvCell(rTag), ev.TsSimSeg,
                        SanitizeCsvCell(ev.Linha), SanitizeCsvCell(ev.Categoria),
                        ev.TempoParadaSeg, FmtBr(oee, 1), FmtBr(dist, 2),
                        SanitizeCsvCell(ev.Descricao), seed));
                }
            }
            else if (snap != null && snap.Pareto != null && snap.Pareto.Count > 0)
            {
                foreach (var p in snap.Pareto)
                {
                    sb.AppendLine(string.Join(";",
                        team, cen, SanitizeCsvCell(rTag), snap.SimTimeSec,
                        SanitizeCsvCell(snap.Gargalo), SanitizeCsvCell(p.Categoria),
                        p.Segundos, FmtBr(oee, 1), FmtBr(dist, 2),
                        $"Resumo Pareto ({FmtBr(p.Percentual, 1)}% | Acum {FmtBr(p.AcumuladoPct, 1)}%)", seed));
                }
            }
            else
            {
                sb.AppendLine(string.Join(";",
                    team, cen, SanitizeCsvCell(rTag), snap != null ? snap.SimTimeSec : 0,
                    snap != null ? SanitizeCsvCell(snap.Gargalo) : "Linha_B", "Sem_Parada_Registrada",
                    0, FmtBr(oee, 1), FmtBr(dist, 2),
                    "Nenhuma parada acumulada ate o momento da exportacao.", seed));
            }
            return sb.ToString();
        }

        /// <summary>Exporta Espelho_RNC_B2.csv (T06/T07 — Conferência Documental OP x Lote).</summary>
        public static string BuildEspelhoRncCsv(SimSessionState session, IReadOnlyList<(string Code, string Spec, string Measured, bool ShouldApprove, bool UserApproved)> rows)
        {
            var sb = new StringBuilder("\uFEFF");
            sb.AppendLine("Aprendiz;Seed;Lote_OP;Especificacao_Desenho;Medido_Inspecao;Decisao_Aprendiz;Decisao_Esperada;Status_Auditoria");
            string team = SanitizeCsvCell(session?.equipe ?? "Aprendiz_01");
            string seed = SanitizeCsvCell(session?.seed ?? "B2_SEED_2027");
            if (rows != null)
            {
                foreach (var r in rows)
                {
                    string userDec = r.UserApproved ? "APROVAR_LINHA" : "QUARENTENA_RNC";
                    string expDec = r.ShouldApprove ? "APROVAR_LINHA" : "QUARENTENA_RNC";
                    string ok = r.UserApproved == r.ShouldApprove ? "CONFORME" : "DESVIO";
                    sb.AppendLine(string.Join(";",
                        team, seed, SanitizeCsvCell(r.Code), SanitizeCsvCell(r.Spec),
                        SanitizeCsvCell(r.Measured), userDec, expDec, ok));
                }
            }
            return sb.ToString();
        }

        /// <summary>Exporta Kanban_FIFO_B4.csv (T12 — Fábrica Puxada, WIP e Lei de Little).</summary>
        public static string BuildKanbanFifoCsv(SimSessionState session, SimSnapshot snap, int cartoes, int wipLimite, int cicloMilkRunMin, bool fifoAtivo)
        {
            var sb = new StringBuilder("\uFEFF");
            sb.AppendLine("Equipe;Seed;Fluxo;FIFO_Ativo;Cartoes_Kanban;Limite_WIP_Pecas;Ciclo_MilkRun_Min;WIP_Real_Pecas;Vazao_Lambda_pc_min;LeadTime_Little_Min;OEE_Pct");
            sb.AppendLine(string.Join(";",
                SanitizeCsvCell(session?.equipe ?? "Aprendiz_01"),
                SanitizeCsvCell(session?.seed ?? "B4_SEED_2027"),
                "PUXADO",
                fifoAtivo ? "SIM" : "NAO",
                cartoes,
                wipLimite,
                cicloMilkRunMin,
                snap != null ? snap.Little.Wip : 0,
                FmtBr(snap != null ? snap.Little.LambdaPerMin : 0.0, 2),
                FmtBr(snap != null ? snap.Little.LeadTimeMin : 0.0, 2),
                FmtBr(snap != null ? snap.Oee.GlobalPct : 0.0, 1)));
            return sb.ToString();
        }

        /// <summary>Exporta SMED_Fluxo_B4.csv (T13 — Troca Rápida SMED Linha B).</summary>
        public static string BuildSmedFluxoCsv(SimSessionState session, int antesSeg, int depoisSeg, double reducaoPct, bool ext1, bool ext2, bool engate, bool batente, bool nr12Respeitada)
        {
            var sb = new StringBuilder("\uFEFF");
            sb.AppendLine("Equipe;Seed;Setup_Antes_s;Setup_Depois_s;Reducao_Pct;Externo_PreAquec_Molde;Externo_Kit_Ferramentas;Engate_Rapido_Hidraulico;Batentes_Padrao;NR12_Respeitada;Meta_55s_Atingida");
            sb.AppendLine(string.Join(";",
                SanitizeCsvCell(session?.equipe ?? "Aprendiz_01"),
                SanitizeCsvCell(session?.seed ?? "B4_SEED_2027"),
                antesSeg,
                depoisSeg,
                FmtBr(reducaoPct, 1),
                ext1 ? "EXTERNO" : "INTERNO",
                ext2 ? "EXTERNO" : "INTERNO",
                engate ? "ATIVO" : "NAO",
                batente ? "ATIVO" : "NAO",
                nr12Respeitada ? "CONFORME" : "VIOLACAO_NR12",
                (depoisSeg <= 55 && nr12Respeitada) ? "APROVADO" : "PENDENTE"));
            return sb.ToString();
        }

        public static string ToCanonicalJson(object value)
        {
            var sb = new StringBuilder();
            WriteJsonValue(sb, value);
            return sb.ToString();
        }

        private static void WriteJsonValue(StringBuilder sb, object val)
        {
            if (val == null) { sb.Append("null"); return; }
            if (val is bool b) { sb.Append(b ? "true" : "false"); return; }
            if (val is string str) { WriteJsonString(sb, str); return; }
            if (val is int i) { sb.Append(i.ToString(CultureInfo.InvariantCulture)); return; }
            if (val is long l) { sb.Append(l.ToString(CultureInfo.InvariantCulture)); return; }
            if (val is double d)
            {
                // Formato equivalente ao JS JSON.stringify (ex.: 12.0 -> "12", 12.5 -> "12.5")
                sb.Append(Math.Abs(d - Math.Truncate(d)) < 1e-9
                    ? ((long)Math.Truncate(d)).ToString(CultureInfo.InvariantCulture)
                    : d.ToString("G15", CultureInfo.InvariantCulture));
                return;
            }
            if (val is float f) { WriteJsonValue(sb, (double)f); return; }
            if (val is IDictionary dict)
            {
                sb.Append('{');
                var keys = new List<string>();
                foreach (var k in dict.Keys) keys.Add(k.ToString());
                keys.Sort(StringComparer.Ordinal);
                bool first = true;
                foreach (var k in keys)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteJsonString(sb, k);
                    sb.Append(':');
                    WriteJsonValue(sb, dict[k]);
                }
                sb.Append('}');
                return;
            }
            if (val is IEnumerable seq)
            {
                sb.Append('[');
                bool first = true;
                foreach (var item in seq)
                {
                    if (!first) sb.Append(',');
                    first = false;
                    WriteJsonValue(sb, item);
                }
                sb.Append(']');
                return;
            }
            WriteJsonString(sb, val.ToString());
        }

        private static void WriteJsonString(StringBuilder sb, string s)
        {
            sb.Append('"');
            foreach (char c in s)
            {
                switch (c)
                {
                    case '"': sb.Append("\\\""); break;
                    case '\\': sb.Append("\\\\"); break;
                    case '\b': sb.Append("\\b"); break;
                    case '\f': sb.Append("\\f"); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 0x20) sb.Append($"\\u{(int)c:x4}");
                        else sb.Append(c);
                        break;
                }
            }
            sb.Append('"');
        }
    }
}
