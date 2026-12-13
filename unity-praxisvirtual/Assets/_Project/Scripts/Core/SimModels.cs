using System;
using System.Collections.Generic;

namespace PraxisVirtual.Core
{
    public enum MachineState
    {
        Running,
        Starved,
        Blocked,
        DownFail,
        Setup,
        LotoLocked
    }

    public enum AndonVisualStatus
    {
        Normal,
        Alerta,
        Parada
    }

    public enum CrisisFailureType
    {
        SensorLinhaB,
        MilkRunDelay,
        OvertempNr12,
        TotalCrisis
    }

    [Serializable]
    public sealed class LineSpec
    {
        public string Id;
        public string Label;
        public double IdealCycleSec;
        public double BaseMtbfSec;
        public double BaseMttrSec;
        public double BaseScrapRate;
        public int BufferCapacity;
    }

    [Serializable]
    public sealed class LineSnapshot
    {
        public string Id;
        public string Label;
        public MachineState State;
        public AndonVisualStatus VisualStatus;
        public int InputBuffer;
        public int OutputBuffer;
        public int BufferCapacity;
        public double EffectiveCycleSec;
        public int GoodCount;
        public int ScrapCount;
        public double OeePct;
    }

    [Serializable]
    public sealed class OeeMetrics
    {
        public double GlobalPct;
        public double DisponibilidadePct;
        public double PerformancePct;
        public double QualidadePct;
    }

    [Serializable]
    public sealed class LittleLawMetrics
    {
        public int Wip;
        public double LambdaPerMin;
        public double LeadTimeMin;
    }

    [Serializable]
    public sealed class InstrumentationMetrics
    {
        public double PressaoBar = 6.2;
        public double TemperaturaC = 44.0;
        public double NivelPct = 78.0;
    }

    [Serializable]
    public sealed class ParetoItem
    {
        public string Categoria;
        public int Segundos;
        public double Percentual;
        public double AcumuladoPct;
    }

    [Serializable]
    public sealed class DowntimeEventRecord
    {
        public int TsSimSeg;
        public string Linha;
        public string Categoria;
        public int TempoParadaSeg;
        public string Descricao;
    }

    [Serializable]
    public sealed class TelemetrySample
    {
        public int TSec;
        public double Oee;
        public double Disp;
        public double Perf;
        public double Qual;
        public int Wip;
        public double LeadTimeMin;
        public string Gargalo;
        public double TempC;
    }

    [Serializable]
    public sealed class SimSnapshot
    {
        public string Seed;
        public int SimTimeSec;
        public double TaktSec;
        public string Gargalo;
        public OeeMetrics Oee;
        public LittleLawMetrics Little;
        public InstrumentationMetrics Instrumentacao;
        public Dictionary<string, LineSnapshot> Lines;
        public List<ParetoItem> Pareto;
        public int TotalDowntimeSec;
        public List<string> ActiveFailures;
        public bool MilkRunPaused;
        public int SmedLinhaBSeg;
        public int DowntimeEventsCount;
    }

    [Serializable]
    public sealed class SimModifiers
    {
        public int Fixed5SCount;
        public bool B2ConfOk;
        public bool B2PokaYokeOk;
        public bool B3ErgoOk;
        public bool B4KanbanOk;
        public double B4SmedSeg = 150.0;
        public bool B5LotoLocked;
        public bool B5Smart40Ok;
    }

    [Serializable]
    public sealed class OeeSessionSnapshot
    {
        public double oee;
        public double disponibilidade;
        public double performance;
        public double qualidade;
        public int wipMedio;
        public double leadTimeMin;
        public string gargalo;
        public int smedLinhaBSeg;
    }

    [Serializable]
    public sealed class AuditLogEntry
    {
        public string ts;
        public string evento;
        public string detalhe;
    }

    [Serializable]
    public sealed class SimSessionState
    {
        public string versao = "4.0 MSEP (PraxisVirtual Pro Unity)";
        public string seed = "B1_SEED_2027";
        public string cenarioAtivo = "B1_DIAG";
        public string avatarPreset = "ana_fem";
        public OeeSessionSnapshot oeeSnapshot;
        public bool autenticado;
        public bool modoReposicao;
        public string equipe = "Aprendiz_01";
        public Dictionary<string, string> papeis = new Dictionary<string, string>
        {
            ["LT"] = "A1", ["RT"] = "A2", ["SST"] = "A3", ["F4"] = "A4", ["PV"] = "A5"
        };
        public List<int> blocosLiberados = new List<int> { 1 };
        public bool epiEquipado;
        public string epiJustificativa = "";
        public int violacoesEPI;
        public int tentativasChaveInvalidas;
        public bool adulterado;
        public string rodadaAtual = "Antes";
        public string rodadaStatus = "nao_iniciada";
        public double tempoDecorridoSeg;
        public Dictionary<string, bool> obstaculosInspecionados = new Dictionary<string, bool>();
        public Dictionary<string, bool> obstaculosCorrigidos = new Dictionary<string, bool>();
        public Dictionary<string, object> missoesBlocos = new Dictionary<string, object>();
        public Dictionary<string, int> tentativasMissoes = new Dictionary<string, int>();
        public double distanciaAntesM;
        public double distanciaDepoisM;
        public Dictionary<string, string> criterios = new Dictionary<string, string>
        {
            ["C1_SST_NR12"] = "PEND",
            ["C2_Qualidade"] = "PEND",
            ["C3_Fluxo"] = "PEND",
            ["C4_CONAMA"] = "PEND",
            ["C5_CausaRaiz"] = "PEND",
            ["C6_Etica"] = "OK"
        };
        public List<AuditLogEntry> historicoAuditoria = new List<AuditLogEntry>();
    }
}
