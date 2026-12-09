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
                ["equipe"] = s.equipe ?? "Squad_01",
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
                ["equipe"] = session.equipe ?? "Squad_01",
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
                    r.Oee.ToString("0.0", CultureInfo.InvariantCulture),
                    r.Disp.ToString("0.0", CultureInfo.InvariantCulture),
                    r.Perf.ToString("0.0", CultureInfo.InvariantCulture),
                    r.Qual.ToString("0.0", CultureInfo.InvariantCulture),
                    r.Wip,
                    r.LeadTimeMin.ToString("0.00", CultureInfo.InvariantCulture),
                    r.Gargalo,
                    r.TempC.ToString("0.0", CultureInfo.InvariantCulture),
                    seed));
            }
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
