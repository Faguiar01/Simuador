import { createSeededRNG } from './prng.js';

/**
 * Motor de Simulação Industrial a Eventos Discretos (DES) — PraxisVirtual Pro (Fase 2)
 * Controla de forma acoplada e determinística (por seed) as Linhas A, B e C:
 * - Estados finitos: RUNNING, STARVED, BLOCKED, DOWN_FAIL, SETUP, LOTO_LOCKED
 * - MTBF/MTTR estocástico, curva de fadiga ergonômica, taxa de refugo Bernoulli
 * - Buffers finitos de entrada/saída, Milk Run e Lei de Little (W = WIP / λ)
 * - OEE (Disponibilidade x Performance x Qualidade), Yamazumi Takt x Cycle e Gargalo Dinâmico
 * - Variáveis de instrumentação (Pressão, Temperatura, Nível) e Failure Injection Docente.
 */

const LINE_SPECS = [
  { id: 'Linha_A', label: 'Linha A (Montagem)', idealCycleSec: 16.5, baseMtbfSec: 95, baseMttrSec: 18, baseScrap: 0.085, bufferCap: 6 },
  { id: 'Linha_B', label: 'Linha B (Acabamento/SMED)', idealCycleSec: 20.0, baseMtbfSec: 88, baseMttrSec: 20, baseScrap: 0.075, bufferCap: 6 },
  { id: 'Linha_C', label: 'Linha C (Expedição)', idealCycleSec: 17.5, baseMtbfSec: 102, baseMttrSec: 16, baseScrap: 0.055, bufferCap: 6 }
];

const TAKT_TIME_SEC = 22.0;

function makeInitialLine(spec, rng) {
  return {
    ...spec,
    state: 'RUNNING', // RUNNING | STARVED | BLOCKED | DOWN_FAIL | SETUP | LOTO_LOCKED
    statusVisual: 'normal', // normal | alerta | parada
    inputBuffer: 4,
    outputBuffer: 1,
    progressSec: 0,
    effectiveCycleSec: spec.idealCycleSec,
    stateTimerSec: 0,
    nextFailInSec: Math.max(24, rng.exponential(spec.baseMtbfSec)),
    nextSetupInSec: spec.id === 'Linha_B' ? 140 : Infinity,
    goodCount: 0,
    scrapCount: 0,
    runSec: 0,
    downSec: 0,
    setupSec: 0,
    starvedSec: 0,
    blockedSec: 0,
    lotoSec: 0,
    lastEventDesc: ''
  };
}

export function createSimEngine({ seed = 'B1_SEED_2027', onEvent = null } = {}) {
  let rng = createSeededRNG(seed);
  let simTimeSec = 0;
  let milkRunTimerSec = 0;
  let historyTimerSec = 0;
  let lastSnapshotCache = null;

  const modifiers = {
    fixed5SCount: 0,       // 0..8 desvios corrigidos no B1
    b2ConfOk: false,       // 6 lotes OP auditados
    b2PokaYokeOk: false,   // Poka-Yoke 0% escape
    b3ErgoOk: false,       // Ergonomia NR-11/17 >= 30%
    b4KanbanOk: false,     // Supermercado FIFO + Kanban calibrado
    b4SmedSeg: 150,        // Tempo real de setup da Linha B (150s -> <=55s)
    b5LotoLocked: false,   // Bloqueio LOTO S5A ativo
    b5Smart40Ok: false     // Sensores + CLP + PDCA ativos
  };

  // Falhas injetadas pelo docente (Ctrl+Shift+P) ou cenário B5_CRISE
  const activeFailures = {
    sensor_linha_b: false,
    milkrun_delay: false,
    overtemp_nr12: false
  };

  const lines = {};
  const downtimeEvents = [];
  const history = [];
  const downtimeByCategory = {
    Desabastecimento: 0,
    Obstrucao_5S: 0,
    Setup_Lento: 0,
    Peca_Fora_Especificacao: 0,
    Falha_Crise_40: 0
  };

  const instrumentacao = {
    pressaoBar: 6.2,
    temperaturaC: 44.0,
    nivelPct: 78.0
  };

  function reset(newSeed = seed) {
    seed = String(newSeed || 'B1_SEED_2027');
    rng = createSeededRNG(seed);
    simTimeSec = 0;
    milkRunTimerSec = 0;
    historyTimerSec = 0;
    downtimeEvents.length = 0;
    history.length = 0;
    Object.keys(downtimeByCategory).forEach((k) => { downtimeByCategory[k] = 0; });
    Object.keys(activeFailures).forEach((k) => { activeFailures[k] = false; });
    instrumentacao.pressaoBar = 6.2;
    instrumentacao.temperaturaC = 44.0;
    instrumentacao.nivelPct = 78.0;
    LINE_SPECS.forEach((sp) => { lines[sp.id] = makeInitialLine(sp, rng); });
    lastSnapshotCache = null;
  }

  reset(seed);

  function syncModifiers(session) {
    if (!session) return;
    const corr = session.obstaculosCorrigidos || {};
    const mb = session.missoesBlocos || {};
    modifiers.fixed5SCount = Object.values(corr).filter(Boolean).length;
    modifiers.b2ConfOk = !!mb.B2_CONF_OP;
    modifiers.b2PokaYokeOk = !!mb.B2_POKAYOKE;
    modifiers.b3ErgoOk = !!mb.B3_ERGO;
    modifiers.b4KanbanOk = !!mb.B4_KANBAN;
    modifiers.b4SmedSeg = mb.B4_SMED_DETALHE?.depoisSeg
      ? Math.max(20, Number(mb.B4_SMED_DETALHE.depoisSeg))
      : (mb.B4_MILKRUN_SMED ? 50 : 150);
    modifiers.b5LotoLocked = !!mb.B5_LOTO;
    modifiers.b5Smart40Ok = !!mb.B5_SMART40;

    // Se havia falha ativa e o aluno executou a estação corretiva, resolve automaticamente!
    if (activeFailures.sensor_linha_b && modifiers.b5Smart40Ok) {
      resolveFailure('sensor_linha_b', 'Sensores e CLP reestabelecidos no Lab. Smart 4.0.');
    }
    if (activeFailures.milkrun_delay && modifiers.b4KanbanOk) {
      resolveFailure('milkrun_delay', 'Fluxo puxado Kanban/Milk Run restabelecido na Sala B4.');
    }
    if (activeFailures.overtemp_nr12 && modifiers.b5LotoLocked) {
      resolveFailure('overtemp_nr12', 'Bloqueio seguro LOTO NR-10/NR-12 aplicado; sobretemperatura contida.');
    }
  }

  function recordEvent(linhaId, categoria, duracaoSeg, descricao) {
    const ev = {
      tsSimSeg: Math.round(simTimeSec),
      linha: linhaId,
      categoria,
      tempoParadaSeg: Math.round(duracaoSeg),
      descricao
    };
    downtimeEvents.push(ev);
    downtimeByCategory[categoria] = (downtimeByCategory[categoria] || 0) + duracaoSeg;
    if (typeof onEvent === 'function') onEvent(ev);
  }

  function injectFailure(type) {
    if (type === 'total_crisis') {
      injectFailure('sensor_linha_b');
      injectFailure('milkrun_delay');
      injectFailure('overtemp_nr12');
      return;
    }
    if (!(type in activeFailures)) return;
    activeFailures[type] = true;

    if (type === 'sensor_linha_b') {
      const lb = lines.Linha_B;
      lb.state = 'DOWN_FAIL';
      lb.statusVisual = 'parada';
      lb.stateTimerSec = 9999;
      lb.lastEventDesc = 'CRISE: Falha crítica no Sensor Óptico da Linha B (requer Lab. Smart 4.0).';
      recordEvent('Linha_B', 'Falha_Crise_40', 45, lb.lastEventDesc);
    } else if (type === 'milkrun_delay') {
      const la = lines.Linha_A;
      la.inputBuffer = 0;
      la.state = 'STARVED';
      la.statusVisual = 'parada';
      la.lastEventDesc = 'CRISE: Atraso crítico no Milk Run — Linha A sem abastecimento (requer Sala B4).';
      recordEvent('Linha_A', 'Desabastecimento', 40, la.lastEventDesc);
    } else if (type === 'overtemp_nr12') {
      instrumentacao.temperaturaC = 91.5;
      const lc = lines.Linha_C;
      lc.state = 'DOWN_FAIL';
      lc.statusVisual = 'parada';
      lc.stateTimerSec = 9999;
      lc.lastEventDesc = 'CRISE NR-12: Sobretemperatura (91,5 °C) — acione LOTO na Ala Oeste S5A!';
      recordEvent('Linha_C', 'Falha_Crise_40', 50, lc.lastEventDesc);
    }
    lastSnapshotCache = null;
  }

  function resolveFailure(type, msg = '') {
    if (!(type in activeFailures) || !activeFailures[type]) return false;
    activeFailures[type] = false;
    if (type === 'sensor_linha_b') {
      lines.Linha_B.state = 'RUNNING';
      lines.Linha_B.statusVisual = 'normal';
      lines.Linha_B.stateTimerSec = 0;
    }
    if (type === 'milkrun_delay') {
      lines.Linha_A.inputBuffer = 4;
      lines.Linha_A.state = 'RUNNING';
      lines.Linha_A.statusVisual = 'normal';
    }
    if (type === 'overtemp_nr12') {
      instrumentacao.temperaturaC = 46.0;
      lines.Linha_C.state = 'RUNNING';
      lines.Linha_C.statusVisual = 'normal';
      lines.Linha_C.stateTimerSec = 0;
    }
    if (msg && typeof onEvent === 'function') {
      onEvent({ tsSimSeg: Math.round(simTimeSec), linha: 'CCO', categoria: 'Resolvido', tempoParadaSeg: 0, descricao: msg });
    }
    lastSnapshotCache = null;
    return true;
  }

  function normalizeAll() {
    resolveFailure('sensor_linha_b');
    resolveFailure('milkrun_delay');
    resolveFailure('overtemp_nr12');
    Object.values(lines).forEach((ln) => {
      ln.inputBuffer = Math.max(ln.inputBuffer, 4);
      ln.outputBuffer = Math.min(ln.outputBuffer, 1);
      ln.state = 'RUNNING';
      ln.statusVisual = 'normal';
      ln.stateTimerSec = 0;
    });
    lastSnapshotCache = null;
  }

  function step(dtSec) {
    const dt = Math.max(0, Math.min(dtSec, 2.0));
    if (dt <= 0) return;
    simTimeSec += dt;

    // 1. Reposição Milk Run periódica (mais rápida e confiável com 5S e Kanban configurados!)
    const milkInterval = modifiers.b4KanbanOk ? 18 : Math.max(24, 42 - modifiers.fixed5SCount * 1.8);
    milkRunTimerSec += dt;
    if (!activeFailures.milkrun_delay && milkRunTimerSec >= milkInterval) {
      milkRunTimerSec = 0;
      Object.values(lines).forEach((ln) => {
        const target = modifiers.b4KanbanOk ? 4 : 6;
        const add = modifiers.b4KanbanOk ? Math.max(0, target - ln.inputBuffer) : (ln.inputBuffer <= 1 ? 4 : 2);
        ln.inputBuffer = Math.min(ln.bufferCap, ln.inputBuffer + add);
        // Expedição retira caixas prontas do outputBuffer
        ln.outputBuffer = Math.max(0, ln.outputBuffer - 3);
      });
    }

    // 2. Curva de fadiga ergonômica (B3_ERGO achata o cansaço ao longo dos 600s de turno)
    const shiftFrac = Math.min(1, simTimeSec / 600);
    const fatigueFactor = modifiers.b3ErgoOk ? (1 + 0.04 * shiftFrac) : (1 + 0.22 * shiftFrac);

    // 3. Fatores de melhoria reais
    const mtbfMult = 1 + modifiers.fixed5SCount * 0.22 + (modifiers.b4KanbanOk ? 0.35 : 0);
    const mttrMult = (modifiers.b5Smart40Ok ? 0.65 : 1.0) * (1 - modifiers.fixed5SCount * 0.03);
    const scrapMult = (modifiers.b2ConfOk ? 0.45 : 1.0) * (modifiers.b2PokaYokeOk ? 0.25 : 1.0);

    Object.values(lines).forEach((ln) => {
      ln.effectiveCycleSec = ln.idealCycleSec * fatigueFactor;

      // Falhas forçadas de crise continuam travando a linha alvo até resolução
      if ((ln.id === 'Linha_B' && activeFailures.sensor_linha_b) || (ln.id === 'Linha_C' && activeFailures.overtemp_nr12)) {
        ln.state = 'DOWN_FAIL';
        ln.statusVisual = 'parada';
        ln.downSec += dt;
        downtimeByCategory.Falha_Crise_40 += dt;
        return;
      }

      if (ln.state === 'DOWN_FAIL') {
        ln.downSec += dt;
        ln.stateTimerSec -= dt;
        if (ln.stateTimerSec <= 0) {
          ln.state = 'RUNNING';
          ln.statusVisual = 'normal';
          ln.nextFailInSec = Math.max(28, rng.exponential(ln.baseMtbfSec * mtbfMult));
        }
        return;
      }

      if (ln.state === 'SETUP') {
        ln.setupSec += dt;
        downtimeByCategory.Setup_Lento += dt;
        ln.stateTimerSec -= dt;
        if (ln.stateTimerSec <= 0) {
          ln.state = 'RUNNING';
          ln.statusVisual = 'normal';
          ln.nextSetupInSec = 175 + rng.range(10, 45);
        }
        return;
      }

      // Checa starvation (sem material no buffer de entrada) ou blocking (saída cheia)
      if (ln.inputBuffer <= 0) {
        ln.state = 'STARVED';
        ln.statusVisual = 'parada';
        ln.starvedSec += dt;
        downtimeByCategory.Desabastecimento += dt;
        return;
      }
      if (ln.outputBuffer >= ln.bufferCap) {
        ln.state = 'BLOCKED';
        ln.statusVisual = 'alerta';
        ln.blockedSec += dt;
        downtimeByCategory.Obstrucao_5S += dt;
        return;
      }

      // Operação normal (RUNNING)
      ln.state = 'RUNNING';
      ln.statusVisual = 'normal';
      ln.runSec += dt;
      ln.progressSec += dt;

      if (ln.progressSec >= ln.effectiveCycleSec) {
        ln.progressSec -= ln.effectiveCycleSec;
        ln.inputBuffer = Math.max(0, ln.inputBuffer - 1);
        const isScrap = rng.bernoulli(ln.baseScrap * scrapMult);
        if (isScrap) {
          ln.scrapCount++;
          downtimeByCategory.Peca_Fora_Especificacao += 4;
        } else {
          ln.goodCount++;
          ln.outputBuffer = Math.min(ln.bufferCap, ln.outputBuffer + 1);
        }
      }

      // Disparo de Setup na Linha B (150s escalado no turno antes do SMED -> proporcional após SMED!)
      if (ln.id === 'Linha_B') {
        ln.nextSetupInSec -= dt;
        if (ln.nextSetupInSec <= 0) {
          // Escala realista para caber nos 600s de turno mantendo proporção exata do SMED (150s -> <=55s)
          const dur = Math.max(8, (modifiers.b4SmedSeg / 150) * 32);
          ln.state = 'SETUP';
          ln.statusVisual = 'alerta';
          ln.stateTimerSec = dur;
          ln.lastEventDesc = `Troca de lote/gabarito na Linha B (Setup padrão ${Math.round(modifiers.b4SmedSeg)} s).`;
          recordEvent('Linha_B', 'Setup_Lento', dur, ln.lastEventDesc);
          return;
        }
      }

      // Disparo estocástico de falha (MTBF / MTTR)
      ln.nextFailInSec -= dt;
      if (ln.nextFailInSec <= 0) {
        const dur = Math.max(6, rng.normal(ln.baseMttrSec * mttrMult, 3.5));
        const cat = modifiers.fixed5SCount < 4 && rng.bernoulli(0.55) ? 'Obstrucao_5S' : 'Desabastecimento';
        ln.state = 'DOWN_FAIL';
        ln.statusVisual = 'parada';
        ln.stateTimerSec = dur;
        ln.lastEventDesc = cat === 'Obstrucao_5S'
          ? `Desvio 5S / obstrução de corredor parando ${ln.label}.`
          : `Atraso de suprimento detectado em ${ln.label}.`;
        recordEvent(ln.id, cat, dur, ln.lastEventDesc);
      }
    });

    // 4. Dinâmica das variáveis de instrumentação (ENC 15 — pressão, temperatura e nível)
    const runningLines = Object.values(lines).filter((l) => l.state === 'RUNNING').length;
    const targetPress = runningLines > 0 ? (6.0 + runningLines * 0.22 + (rng.next() - 0.5) * 0.12) : 5.4;
    const targetTemp = activeFailures.overtemp_nr12
      ? 92.0
      : (42.0 + runningLines * 3.8 + (modifiers.b5Smart40Ok ? -2.0 : 4.0) + (rng.next() - 0.5) * 0.6);
    const avgBufRatio = Object.values(lines).reduce((acc, l) => acc + l.inputBuffer / l.bufferCap, 0) / 3;
    const targetNivel = Math.max(12, Math.min(98, avgBufRatio * 100));

    instrumentacao.pressaoBar += (targetPress - instrumentacao.pressaoBar) * Math.min(1, dt * 0.8);
    instrumentacao.temperaturaC += (targetTemp - instrumentacao.temperaturaC) * Math.min(1, dt * 0.6);
    instrumentacao.nivelPct += (targetNivel - instrumentacao.nivelPct) * Math.min(1, dt * 0.5);

    // 5. Registro de série histórica a cada 15s simulados para exportação Telemetria_Turno.csv
    historyTimerSec += dt;
    if (historyTimerSec >= 15) {
      historyTimerSec = 0;
      const snap = computeSnapshot();
      history.push({
        tSec: Math.round(simTimeSec),
        oee: Number(snap.oee.global.toFixed(1)),
        disp: Number(snap.oee.disponibilidade.toFixed(1)),
        perf: Number(snap.oee.performance.toFixed(1)),
        qual: Number(snap.oee.qualidade.toFixed(1)),
        wip: snap.little.wip,
        leadTimeMin: Number(snap.little.leadTimeMin.toFixed(2)),
        gargalo: snap.gargalo,
        tempC: Number(instrumentacao.temperaturaC.toFixed(1))
      });
    }
    lastSnapshotCache = null;
  }

  function computeSnapshot() {
    const arr = Object.values(lines);
    let totRun = 0;
    let totPlanned = Math.max(1, simTimeSec * arr.length);
    let totIdealWork = 0;
    let totGood = 0;
    let totProduced = 0;
    let totalWip = 0;

    let bottleneckId = 'Linha_B';
    let maxCycleOrLoad = -1;

    const lineSummaries = {};
    arr.forEach((ln) => {
      const produced = ln.goodCount + ln.scrapCount;
      totRun += ln.runSec;
      totIdealWork += produced * ln.idealCycleSec;
      totGood += ln.goodCount;
      totProduced += produced;
      const wipLine = ln.inputBuffer + ln.outputBuffer + (ln.state === 'RUNNING' ? 1 : 0);
      totalWip += wipLine;

      const plannedL = Math.max(1, simTimeSec);
      const dispL = Math.min(1, ln.runSec / plannedL);
      const perfL = ln.runSec > 1 ? Math.min(1, (produced * ln.idealCycleSec) / ln.runSec) : (modifiers.b3ErgoOk ? 0.94 : 0.84);
      const qualL = produced > 0 ? (ln.goodCount / produced) : (1 - ln.baseScrap * (modifiers.b2PokaYokeOk ? 0.15 : 1));
      const oeeL = dispL * perfL * qualL * 100;

      // Gargalo dinâmico: maior ciclo efetivo penalizado por paradas/setup
      const effectiveLoad = ln.effectiveCycleSec / Math.max(0.25, dispL);
      if (effectiveLoad > maxCycleOrLoad) {
        maxCycleOrLoad = effectiveLoad;
        bottleneckId = ln.id;
      }

      lineSummaries[ln.id] = {
        id: ln.id,
        label: ln.label,
        state: ln.state,
        status: ln.statusVisual,
        inputBuffer: ln.inputBuffer,
        outputBuffer: ln.outputBuffer,
        bufferCap: ln.bufferCap,
        effectiveCycleSec: Number(ln.effectiveCycleSec.toFixed(1)),
        goodCount: ln.goodCount,
        scrapCount: ln.scrapCount,
        oee: Number(oeeL.toFixed(1))
      };
    });

    // Quando o turno ainda está em t=0 (antes de dar Play), mostra projeção coerente com o estado atual da planta
    const warmDisp = simTimeSec < 5
      ? Math.min(0.96, 0.64 + modifiers.fixed5SCount * 0.028 + (modifiers.b4SmedSeg <= 55 ? 0.08 : 0))
      : Math.min(1, totRun / totPlanned);
    const warmPerf = (simTimeSec < 5 || totRun < 15)
      ? (modifiers.b3ErgoOk ? 0.94 : 0.82)
      : Math.min(1, totIdealWork / Math.max(1, totRun));
    const warmQual = totProduced === 0
      ? Math.min(0.995, 0.91 + (modifiers.b2ConfOk ? 0.04 : 0) + (modifiers.b2PokaYokeOk ? 0.04 : 0))
      : Math.min(1, totGood / totProduced);

    const oeeGlobal = warmDisp * warmPerf * warmQual * 100;

    // Lei de Little: W = WIP / lambda (em minutos)
    const elapsedMin = Math.max(0.25, simTimeSec / 60);
    const lambdaPerMin = totProduced > 0
      ? (totGood / elapsedMin)
      : (arr.reduce((s, l) => s + (60 / l.effectiveCycleSec), 0) * warmDisp);
    const leadTimeMin = lambdaPerMin > 0.01 ? (totalWip / lambdaPerMin) : 0;

    // Pareto 80/20 ordenado das paradas reais acumuladas
    const paretoRaw = Object.entries(downtimeByCategory)
      .map(([categoria, seg]) => ({ categoria, seg: Math.round(seg) }))
      .filter((p) => p.seg > 0)
      .sort((a, b) => b.seg - a.seg);
    const sumPar = paretoRaw.reduce((s, p) => s + p.seg, 0) || 1;
    let runningAcum = 0;
    const pareto = paretoRaw.map((p) => {
      const pct = (p.seg / sumPar) * 100;
      runningAcum += pct;
      return { ...p, pct: Number(pct.toFixed(1)), acumPct: Number(Math.min(100, runningAcum).toFixed(1)) };
    });

    return {
      seed,
      simTimeSec: Math.round(simTimeSec),
      taktSec: TAKT_TIME_SEC,
      gargalo: bottleneckId,
      oee: {
        global: Number(oeeGlobal.toFixed(1)),
        disponibilidade: Number((warmDisp * 100).toFixed(1)),
        performance: Number((warmPerf * 100).toFixed(1)),
        qualidade: Number((warmQual * 100).toFixed(1))
      },
      little: {
        wip: totalWip,
        lambdaPerMin: Number(lambdaPerMin.toFixed(2)),
        leadTimeMin: Number(leadTimeMin.toFixed(2))
      },
      instrumentacao: {
        pressaoBar: Number(instrumentacao.pressaoBar.toFixed(2)),
        temperaturaC: Number(instrumentacao.temperaturaC.toFixed(1)),
        nivelPct: Number(instrumentacao.nivelPct.toFixed(0))
      },
      lines: lineSummaries,
      pareto,
      totalDowntimeSec: Math.round(sumPar === 1 && !paretoRaw.length ? 0 : sumPar),
      activeFailures: Object.entries(activeFailures).filter(([, v]) => v).map(([k]) => k),
      milkRunPaused: activeFailures.milkrun_delay,
      smedLinhaBSeg: Math.round(modifiers.b4SmedSeg),
      downtimeEventsCount: downtimeEvents.length
    };
  }

  function getSnapshot() {
    if (!lastSnapshotCache) lastSnapshotCache = computeSnapshot();
    return lastSnapshotCache;
  }

  return {
    reset,
    syncModifiers,
    step,
    injectFailure,
    resolveFailure,
    normalizeAll,
    getSnapshot,
    getHistory: () => [...history],
    getDowntimeEvents: () => [...downtimeEvents],
    getActiveFailures: () => ({ ...activeFailures })
  };
}
