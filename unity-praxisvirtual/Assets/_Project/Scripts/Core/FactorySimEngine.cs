using System;
using System.Collections.Generic;
using System.Linq;

namespace PraxisVirtual.Core
{
    /// <summary>
    /// Motor de Simulação Industrial a Eventos Discretos (DES) em C# Puro (sem dependência de UnityEngine).
    /// Portado 1:1 de simulador/js/core/simEngine.js preservando todas as regras pedagógicas AIAP 2027.
    /// </summary>
    public sealed class FactorySimEngine
    {
        public const double TaktTimeSec = 22.0;

        private sealed class LineRuntime
        {
            public LineSpec Spec;
            public MachineState State;
            public AndonVisualStatus VisualStatus;
            public int InputBuffer;
            public int OutputBuffer;
            public double ProgressSec;
            public double EffectiveCycleSec;
            public double StateTimerSec;
            public double NextFailInSec;
            public double NextSetupInSec;
            public int GoodCount;
            public int ScrapCount;
            public double RunSec;
            public double DownSec;
            public double SetupSec;
            public double StarvedSec;
            public double BlockedSec;
        }

        private static readonly LineSpec[] DefaultSpecs =
        {
            new LineSpec { Id = "Linha_A", Label = "Linha A (Montagem)",        IdealCycleSec = 16.5, BaseMtbfSec = 95,  BaseMttrSec = 18, BaseScrapRate = 0.085, BufferCapacity = 6 },
            new LineSpec { Id = "Linha_B", Label = "Linha B (Acabamento/SMED)", IdealCycleSec = 20.0, BaseMtbfSec = 88,  BaseMttrSec = 20, BaseScrapRate = 0.075, BufferCapacity = 6 },
            new LineSpec { Id = "Linha_C", Label = "Linha C (Expedição)",       IdealCycleSec = 17.5, BaseMtbfSec = 102, BaseMttrSec = 16, BaseScrapRate = 0.055, BufferCapacity = 6 }
        };

        private DeterministicRng _rng;
        private double _simTimeSec;
        private double _milkRunTimerSec;
        private double _historyTimerSec;
        private SimSnapshot _cachedSnapshot;

        private readonly Dictionary<string, LineRuntime> _lines = new Dictionary<string, LineRuntime>();
        private readonly List<DowntimeEventRecord> _downtimeEvents = new List<DowntimeEventRecord>();
        private readonly List<TelemetrySample> _history = new List<TelemetrySample>();
        private readonly Dictionary<string, double> _downtimeByCat = new Dictionary<string, double>();
        private readonly Dictionary<string, bool> _activeFailures = new Dictionary<string, bool>
        {
            ["sensor_linha_b"] = false,
            ["milkrun_delay"] = false,
            ["overtemp_nr12"] = false
        };
        private readonly InstrumentationMetrics _instr = new InstrumentationMetrics();
        public SimModifiers Modifiers { get; } = new SimModifiers();

        public event Action<DowntimeEventRecord> OnDowntimeEvent;
        public event Action<string, bool> OnPartCompleted; // (lineId, isGood)
        public event Action<string, MachineState> OnLineStateChanged;

        public FactorySimEngine(string seed = "B1_SEED_2027")
        {
            Reset(seed);
        }

        public void Reset(string newSeed = null)
        {
            string s = string.IsNullOrEmpty(newSeed) ? (_rng?.Seed ?? "B1_SEED_2027") : newSeed;
            _rng = new DeterministicRng(s);
            _simTimeSec = 0.0;
            _milkRunTimerSec = 0.0;
            _historyTimerSec = 0.0;
            _downtimeEvents.Clear();
            _history.Clear();

            _downtimeByCat["Desabastecimento"] = 0;
            _downtimeByCat["Obstrucao_5S"] = 0;
            _downtimeByCat["Setup_Lento"] = 0;
            _downtimeByCat["Peca_Fora_Especificacao"] = 0;
            _downtimeByCat["Falha_Crise_40"] = 0;

            _activeFailures["sensor_linha_b"] = false;
            _activeFailures["milkrun_delay"] = false;
            _activeFailures["overtemp_nr12"] = false;

            _instr.PressaoBar = 6.2;
            _instr.TemperaturaC = 44.0;
            _instr.NivelPct = 78.0;

            _lines.Clear();
            foreach (var sp in DefaultSpecs)
            {
                _lines[sp.Id] = new LineRuntime
                {
                    Spec = sp,
                    State = MachineState.Running,
                    VisualStatus = AndonVisualStatus.Normal,
                    InputBuffer = 4,
                    OutputBuffer = 1,
                    EffectiveCycleSec = sp.IdealCycleSec,
                    NextFailInSec = Math.Max(24.0, _rng.Exponential(sp.BaseMtbfSec)),
                    NextSetupInSec = sp.Id == "Linha_B" ? 140.0 : double.PositiveInfinity
                };
            }
            _cachedSnapshot = null;
        }

        public void SyncModifiers(SimSessionState session)
        {
            if (session == null) return;
            Modifiers.Fixed5SCount = session.obstaculosCorrigidos?.Values.Count(v => v) ?? 0;
            var mb = session.missoesBlocos ?? new Dictionary<string, object>();
            Modifiers.B2ConfOk = IsMissionTrue(mb, "B2_CONF_OP");
            Modifiers.B2PokaYokeOk = IsMissionTrue(mb, "B2_POKAYOKE");
            Modifiers.B3ErgoOk = IsMissionTrue(mb, "B3_ERGO");
            Modifiers.B4KanbanOk = IsMissionTrue(mb, "B4_KANBAN");
            Modifiers.B5LotoLocked = IsMissionTrue(mb, "B5_LOTO");
            Modifiers.B5Smart40Ok = IsMissionTrue(mb, "B5_SMART40");

            if (mb.TryGetValue("B4_SMED_DEPOIS_SEG", out var smedVal) && double.TryParse(smedVal?.ToString(), out double parsedSmed))
                Modifiers.B4SmedSeg = Math.Max(20.0, parsedSmed);
            else
                Modifiers.B4SmedSeg = IsMissionTrue(mb, "B4_MILKRUN_SMED") ? 50.0 : 150.0;

            if (_activeFailures["sensor_linha_b"] && Modifiers.B5Smart40Ok)
                ResolveFailure("sensor_linha_b", "Sensores e CLP restabelecidos no Lab. Smart 4.0.");
            if (_activeFailures["milkrun_delay"] && Modifiers.B4KanbanOk)
                ResolveFailure("milkrun_delay", "Fluxo puxado Kanban/Milk Run restabelecido na Sala B4.");
            if (_activeFailures["overtemp_nr12"] && Modifiers.B5LotoLocked)
                ResolveFailure("overtemp_nr12", "Bloqueio seguro LOTO NR-10/NR-12 aplicado; sobretemperatura contida.");

            _cachedSnapshot = null;
        }

        private static bool IsMissionTrue(Dictionary<string, object> mb, string key)
        {
            return mb.TryGetValue(key, out var val) && val is bool b && b;
        }

        public void InjectFailure(CrisisFailureType type)
        {
            if (type == CrisisFailureType.TotalCrisis)
            {
                InjectFailure(CrisisFailureType.SensorLinhaB);
                InjectFailure(CrisisFailureType.MilkRunDelay);
                InjectFailure(CrisisFailureType.OvertempNr12);
                return;
            }

            if (type == CrisisFailureType.SensorLinhaB)
            {
                _activeFailures["sensor_linha_b"] = true;
                var lb = _lines["Linha_B"];
                SetLineState(lb, MachineState.DownFail, AndonVisualStatus.Parada);
                lb.StateTimerSec = 9999;
                RecordEvent("Linha_B", "Falha_Crise_40", 45, "CRISE: Falha crítica no Sensor Óptico da Linha B (requer Lab. Smart 4.0).");
            }
            else if (type == CrisisFailureType.MilkRunDelay)
            {
                _activeFailures["milkrun_delay"] = true;
                var la = _lines["Linha_A"];
                la.InputBuffer = 0;
                SetLineState(la, MachineState.Starved, AndonVisualStatus.Parada);
                RecordEvent("Linha_A", "Desabastecimento", 40, "CRISE: Atraso crítico no Milk Run — Linha A sem abastecimento (requer Sala B4).");
            }
            else if (type == CrisisFailureType.OvertempNr12)
            {
                _activeFailures["overtemp_nr12"] = true;
                _instr.TemperaturaC = 91.5;
                var lc = _lines["Linha_C"];
                SetLineState(lc, MachineState.DownFail, AndonVisualStatus.Parada);
                lc.StateTimerSec = 9999;
                RecordEvent("Linha_C", "Falha_Crise_40", 50, "CRISE NR-12: Sobretemperatura (91,5 °C) — acione LOTO na Ala Oeste S5A!");
            }
            _cachedSnapshot = null;
        }

        public bool ResolveFailure(string key, string msg = "")
        {
            if (!_activeFailures.TryGetValue(key, out bool active) || !active) return false;
            _activeFailures[key] = false;
            if (key == "sensor_linha_b") SetLineState(_lines["Linha_B"], MachineState.Running, AndonVisualStatus.Normal);
            if (key == "milkrun_delay")
            {
                _lines["Linha_A"].InputBuffer = 4;
                SetLineState(_lines["Linha_A"], MachineState.Running, AndonVisualStatus.Normal);
            }
            if (key == "overtemp_nr12")
            {
                _instr.TemperaturaC = 46.0;
                SetLineState(_lines["Linha_C"], MachineState.Running, AndonVisualStatus.Normal);
            }
            if (!string.IsNullOrEmpty(msg))
                OnDowntimeEvent?.Invoke(new DowntimeEventRecord { TsSimSeg = (int)Math.Round(_simTimeSec), Linha = "CCO", Categoria = "Resolvido", TempoParadaSeg = 0, Descricao = msg });
            _cachedSnapshot = null;
            return true;
        }

        public void NormalizeAll()
        {
            ResolveFailure("sensor_linha_b");
            ResolveFailure("milkrun_delay");
            ResolveFailure("overtemp_nr12");
            foreach (var ln in _lines.Values)
            {
                ln.InputBuffer = Math.Max(ln.InputBuffer, 4);
                ln.OutputBuffer = Math.Min(ln.OutputBuffer, 1);
                ln.StateTimerSec = 0;
                SetLineState(ln, MachineState.Running, AndonVisualStatus.Normal);
            }
            _cachedSnapshot = null;
        }

        public void Step(double dtSec)
        {
            double dt = Math.Max(0.0, Math.Min(dtSec, 2.0));
            if (dt <= 0.0) return;
            _simTimeSec += dt;

            // 1. Reposição Milk Run cíclica
            double milkInterval = Modifiers.B4KanbanOk ? 18.0 : Math.Max(24.0, 42.0 - Modifiers.Fixed5SCount * 1.8);
            _milkRunTimerSec += dt;
            if (!_activeFailures["milkrun_delay"] && _milkRunTimerSec >= milkInterval)
            {
                _milkRunTimerSec = 0.0;
                foreach (var ln in _lines.Values)
                {
                    int target = Modifiers.B4KanbanOk ? 4 : 6;
                    int add = Modifiers.B4KanbanOk ? Math.Max(0, target - ln.InputBuffer) : (ln.InputBuffer <= 1 ? 4 : 2);
                    ln.InputBuffer = Math.Min(ln.Spec.BufferCapacity, ln.InputBuffer + add);
                    ln.OutputBuffer = Math.Max(0, ln.OutputBuffer - 3);
                }
            }

            // 2. Curva de fadiga ergonômica (B3_ERGO) e multiplicadores reais
            double shiftFrac = Math.Min(1.0, _simTimeSec / 600.0);
            double fatigueFactor = Modifiers.B3ErgoOk ? (1.0 + 0.04 * shiftFrac) : (1.0 + 0.22 * shiftFrac);
            double mtbfMult = 1.0 + Modifiers.Fixed5SCount * 0.22 + (Modifiers.B4KanbanOk ? 0.35 : 0.0);
            double mttrMult = (Modifiers.B5Smart40Ok ? 0.65 : 1.0) * (1.0 - Modifiers.Fixed5SCount * 0.03);
            double scrapMult = (Modifiers.B2ConfOk ? 0.45 : 1.0) * (Modifiers.B2PokaYokeOk ? 0.25 : 1.0);

            foreach (var ln in _lines.Values)
            {
                ln.EffectiveCycleSec = ln.Spec.IdealCycleSec * fatigueFactor;

                if ((ln.Spec.Id == "Linha_B" && _activeFailures["sensor_linha_b"]) ||
                    (ln.Spec.Id == "Linha_C" && _activeFailures["overtemp_nr12"]))
                {
                    SetLineState(ln, MachineState.DownFail, AndonVisualStatus.Parada);
                    ln.DownSec += dt;
                    _downtimeByCat["Falha_Crise_40"] += dt;
                    continue;
                }

                if (ln.State == MachineState.DownFail)
                {
                    ln.DownSec += dt;
                    ln.StateTimerSec -= dt;
                    if (ln.StateTimerSec <= 0)
                    {
                        SetLineState(ln, MachineState.Running, AndonVisualStatus.Normal);
                        ln.NextFailInSec = Math.Max(28.0, _rng.Exponential(ln.Spec.BaseMtbfSec * mtbfMult));
                    }
                    continue;
                }

                if (ln.State == MachineState.Setup)
                {
                    ln.SetupSec += dt;
                    _downtimeByCat["Setup_Lento"] += dt;
                    ln.StateTimerSec -= dt;
                    if (ln.StateTimerSec <= 0)
                    {
                        SetLineState(ln, MachineState.Running, AndonVisualStatus.Normal);
                        ln.NextSetupInSec = 175.0 + _rng.Range(10.0, 45.0);
                    }
                    continue;
                }

                if (ln.InputBuffer <= 0)
                {
                    SetLineState(ln, MachineState.Starved, AndonVisualStatus.Parada);
                    ln.StarvedSec += dt;
                    _downtimeByCat["Desabastecimento"] += dt;
                    continue;
                }

                if (ln.OutputBuffer >= ln.Spec.BufferCapacity)
                {
                    SetLineState(ln, MachineState.Blocked, AndonVisualStatus.Alerta);
                    ln.BlockedSec += dt;
                    _downtimeByCat["Obstrucao_5S"] += dt;
                    continue;
                }

                SetLineState(ln, MachineState.Running, AndonVisualStatus.Normal);
                ln.RunSec += dt;
                ln.ProgressSec += dt;

                if (ln.ProgressSec >= ln.EffectiveCycleSec)
                {
                    ln.ProgressSec -= ln.EffectiveCycleSec;
                    ln.InputBuffer = Math.Max(0, ln.InputBuffer - 1);
                    bool isScrap = _rng.Bernoulli(ln.Spec.BaseScrapRate * scrapMult);
                    if (isScrap)
                    {
                        ln.ScrapCount++;
                        _downtimeByCat["Peca_Fora_Especificacao"] += 4.0;
                        OnPartCompleted?.Invoke(ln.Spec.Id, false);
                    }
                    else
                    {
                        ln.GoodCount++;
                        ln.OutputBuffer = Math.Min(ln.Spec.BufferCapacity, ln.OutputBuffer + 1);
                        OnPartCompleted?.Invoke(ln.Spec.Id, true);
                    }
                }

                if (ln.Spec.Id == "Linha_B")
                {
                    ln.NextSetupInSec -= dt;
                    if (ln.NextSetupInSec <= 0)
                    {
                        double dur = Math.Max(8.0, (Modifiers.B4SmedSeg / 150.0) * 32.0);
                        SetLineState(ln, MachineState.Setup, AndonVisualStatus.Alerta);
                        ln.StateTimerSec = dur;
                        RecordEvent("Linha_B", "Setup_Lento", dur, $"Troca de lote/gabarito na Linha B (Setup {Math.Round(Modifiers.B4SmedSeg)} s).");
                        continue;
                    }
                }

                ln.NextFailInSec -= dt;
                if (ln.NextFailInSec <= 0)
                {
                    double dur = Math.Max(6.0, _rng.Normal(ln.Spec.BaseMttrSec * mttrMult, 3.5));
                    string cat = Modifiers.Fixed5SCount < 4 && _rng.Bernoulli(0.55) ? "Obstrucao_5S" : "Desabastecimento";
                    SetLineState(ln, MachineState.DownFail, AndonVisualStatus.Parada);
                    ln.StateTimerSec = dur;
                    RecordEvent(ln.Spec.Id, cat, dur, cat == "Obstrucao_5S"
                        ? $"Desvio 5S / obstrução de corredor parando {ln.Spec.Label}."
                        : $"Atraso de suprimento detectado em {ln.Spec.Label}.");
                }
            }

            // 3. Variáveis de Instrumentação (ENC 15)
            int runningCount = _lines.Values.Count(l => l.State == MachineState.Running);
            double targetPress = runningCount > 0 ? (6.0 + runningCount * 0.22 + (_rng.NextDouble() - 0.5) * 0.12) : 5.4;
            double targetTemp = _activeFailures["overtemp_nr12"]
                ? 92.0
                : (42.0 + runningCount * 3.8 + (Modifiers.B5Smart40Ok ? -2.0 : 4.0) + (_rng.NextDouble() - 0.5) * 0.6);
            double avgBufRatio = _lines.Values.Average(l => (double)l.InputBuffer / l.Spec.BufferCapacity);
            double targetNivel = Math.Max(12.0, Math.Min(98.0, avgBufRatio * 100.0));

            _instr.PressaoBar += (targetPress - _instr.PressaoBar) * Math.Min(1.0, dt * 0.8);
            _instr.TemperaturaC += (targetTemp - _instr.TemperaturaC) * Math.Min(1.0, dt * 0.6);
            _instr.NivelPct += (targetNivel - _instr.NivelPct) * Math.Min(1.0, dt * 0.5);

            // 4. Série temporal a cada 15s simulados
            _historyTimerSec += dt;
            if (_historyTimerSec >= 15.0)
            {
                _historyTimerSec = 0.0;
                var snap = ComputeSnapshot();
                _history.Add(new TelemetrySample
                {
                    TSec = (int)Math.Round(_simTimeSec),
                    Oee = Math.Round(snap.Oee.GlobalPct, 1),
                    Disp = Math.Round(snap.Oee.DisponibilidadePct, 1),
                    Perf = Math.Round(snap.Oee.PerformancePct, 1),
                    Qual = Math.Round(snap.Oee.QualidadePct, 1),
                    Wip = snap.Little.Wip,
                    LeadTimeMin = Math.Round(snap.Little.LeadTimeMin, 2),
                    Gargalo = snap.Gargalo,
                    TempC = Math.Round(_instr.TemperaturaC, 1)
                });
            }
            _cachedSnapshot = null;
        }

        private void SetLineState(LineRuntime ln, MachineState newState, AndonVisualStatus visual)
        {
            bool changed = ln.State != newState;
            ln.State = newState;
            ln.VisualStatus = visual;
            if (changed) OnLineStateChanged?.Invoke(ln.Spec.Id, newState);
        }

        private void RecordEvent(string lineId, string category, double durSec, string desc)
        {
            var rec = new DowntimeEventRecord
            {
                TsSimSeg = (int)Math.Round(_simTimeSec),
                Linha = lineId,
                Categoria = category,
                TempoParadaSeg = (int)Math.Round(durSec),
                Descricao = desc
            };
            _downtimeEvents.Add(rec);
            _downtimeByCat[category] = (_downtimeByCat.TryGetValue(category, out double cur) ? cur : 0.0) + durSec;
            OnDowntimeEvent?.Invoke(rec);
        }

        private SimSnapshot ComputeSnapshot()
        {
            double totRun = 0.0;
            double totPlanned = Math.Max(1.0, _simTimeSec * _lines.Count);
            double totIdealWork = 0.0;
            int totGood = 0;
            int totProduced = 0;
            int totalWip = 0;

            string bottleneck = "Linha_B";
            double maxLoad = -1.0;
            var lineSnaps = new Dictionary<string, LineSnapshot>();

            foreach (var ln in _lines.Values)
            {
                int produced = ln.GoodCount + ln.ScrapCount;
                totRun += ln.RunSec;
                totIdealWork += produced * ln.Spec.IdealCycleSec;
                totGood += ln.GoodCount;
                totProduced += produced;
                int wipLine = ln.InputBuffer + ln.OutputBuffer + (ln.State == MachineState.Running ? 1 : 0);
                totalWip += wipLine;

                double dispL = Math.Min(1.0, ln.RunSec / Math.Max(1.0, _simTimeSec));
                double perfL = ln.RunSec > 1.0 ? Math.Min(1.0, (produced * ln.Spec.IdealCycleSec) / ln.RunSec) : (Modifiers.B3ErgoOk ? 0.94 : 0.84);
                double qualL = produced > 0 ? ((double)ln.GoodCount / produced) : (1.0 - ln.Spec.BaseScrapRate * (Modifiers.B2PokaYokeOk ? 0.15 : 1.0));
                double oeeL = dispL * perfL * qualL * 100.0;

                double effLoad = ln.EffectiveCycleSec / Math.Max(0.25, dispL);
                if (effLoad > maxLoad)
                {
                    maxLoad = effLoad;
                    bottleneck = ln.Spec.Id;
                }

                lineSnaps[ln.Spec.Id] = new LineSnapshot
                {
                    Id = ln.Spec.Id,
                    Label = ln.Spec.Label,
                    State = ln.State,
                    VisualStatus = ln.VisualStatus,
                    InputBuffer = ln.InputBuffer,
                    OutputBuffer = ln.OutputBuffer,
                    BufferCapacity = ln.Spec.BufferCapacity,
                    EffectiveCycleSec = Math.Round(ln.EffectiveCycleSec, 1),
                    GoodCount = ln.GoodCount,
                    ScrapCount = ln.ScrapCount,
                    OeePct = Math.Round(oeeL, 1)
                };
            }

            double warmDisp = _simTimeSec < 5.0
                ? Math.Min(0.96, 0.64 + Modifiers.Fixed5SCount * 0.028 + (Modifiers.B4SmedSeg <= 55.0 ? 0.08 : 0.0))
                : Math.Min(1.0, totRun / totPlanned);
            double warmPerf = (_simTimeSec < 5.0 || totProduced == 0 || totRun < 15.0)
                ? (Modifiers.B3ErgoOk ? 0.94 : 0.82)
                : Math.Min(1.0, totIdealWork / Math.Max(1.0, totRun));
            double warmQual = totProduced == 0
                ? Math.Min(0.995, 0.91 + (Modifiers.B2ConfOk ? 0.04 : 0.0) + (Modifiers.B2PokaYokeOk ? 0.04 : 0.0))
                : Math.Min(1.0, (double)totGood / totProduced);

            double oeeGlobal = warmDisp * warmPerf * warmQual * 100.0;
            double elapsedMin = Math.Max(0.25, _simTimeSec / 60.0);
            double lambdaPerMin = totProduced > 0
                ? (totGood / elapsedMin)
                : (_lines.Values.Sum(l => 60.0 / l.EffectiveCycleSec) * warmDisp);
            double leadTimeMin = lambdaPerMin > 0.01 ? (totalWip / lambdaPerMin) : 0.0;

            var paretoRaw = _downtimeByCat
                .Select(kv => new { Cat = kv.Key, Seg = (int)Math.Round(kv.Value) })
                .Where(x => x.Seg > 0)
                .OrderByDescending(x => x.Seg)
                .ToList();
            int sumPar = Math.Max(1, paretoRaw.Sum(x => x.Seg));
            double runningAcum = 0.0;
            var pareto = new List<ParetoItem>();
            foreach (var p in paretoRaw)
            {
                double pct = (p.Seg * 100.0) / sumPar;
                runningAcum += pct;
                pareto.Add(new ParetoItem
                {
                    Categoria = p.Cat,
                    Segundos = p.Seg,
                    Percentual = Math.Round(pct, 1),
                    AcumuladoPct = Math.Round(Math.Min(100.0, runningAcum), 1)
                });
            }

            return new SimSnapshot
            {
                Seed = _rng.Seed,
                SimTimeSec = (int)Math.Round(_simTimeSec),
                TaktSec = TaktTimeSec,
                Gargalo = bottleneck,
                Oee = new OeeMetrics
                {
                    GlobalPct = Math.Round(oeeGlobal, 1),
                    DisponibilidadePct = Math.Round(warmDisp * 100.0, 1),
                    PerformancePct = Math.Round(warmPerf * 100.0, 1),
                    QualidadePct = Math.Round(warmQual * 100.0, 1)
                },
                Little = new LittleLawMetrics
                {
                    Wip = totalWip,
                    LambdaPerMin = Math.Round(lambdaPerMin, 2),
                    LeadTimeMin = Math.Round(leadTimeMin, 2)
                },
                Instrumentacao = new InstrumentationMetrics
                {
                    PressaoBar = Math.Round(_instr.PressaoBar, 2),
                    TemperaturaC = Math.Round(_instr.TemperaturaC, 1),
                    NivelPct = Math.Round(_instr.NivelPct, 0)
                },
                Lines = lineSnaps,
                Pareto = pareto,
                TotalDowntimeSec = paretoRaw.Count == 0 ? 0 : sumPar,
                ActiveFailures = _activeFailures.Where(kv => kv.Value).Select(kv => kv.Key).ToList(),
                MilkRunPaused = _activeFailures["milkrun_delay"],
                SmedLinhaBSeg = (int)Math.Round(Modifiers.B4SmedSeg),
                DowntimeEventsCount = _downtimeEvents.Count
            };
        }

        public SimSnapshot GetSnapshot() => _cachedSnapshot ?? (_cachedSnapshot = ComputeSnapshot());
        public IReadOnlyList<TelemetrySample> GetHistory() => _history;
        public IReadOnlyList<DowntimeEventRecord> GetDowntimeEvents() => _downtimeEvents;
    }
}
