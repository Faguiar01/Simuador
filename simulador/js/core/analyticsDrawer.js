import { triggerDownload } from '../dataEngine.js';

/**
 * Painel Analytics Industrial em Tempo Real (100% Canvas 2D puro — zero CDN)
 * Exibe OEE (D x P x Q), Gráfico Yamazumi (Takt x Cycle + Gargalo),
 * Pareto 80/20 de paradas reais do simEngine.js, Lei de Little (WIP / λ)
 * e exportação de Telemetria_Turno_*.csv para os Templates AVA (T03, T04, T12, T15).
 */
export function createAnalyticsDrawer({ getSimEngine, getSession, onOpenChange }) {
  const overlay = document.getElementById('analytics-overlay');
  const closeBtn = document.getElementById('analytics-close');
  const kpiWrap = document.getElementById('analytics-kpis');
  const subEl = document.getElementById('analytics-sub');
  const yamCanvas = document.getElementById('chart-yamazumi');
  const parCanvas = document.getElementById('chart-pareto');
  const instrWrap = document.getElementById('analytics-instr');
  const btnExportCsv = document.getElementById('btn-export-telemetry-csv');

  let openFlag = false;

  function drawYamazumi(snap) {
    if (!yamCanvas) return;
    const ctx = yamCanvas.getContext('2d');
    const w = yamCanvas.width;
    const h = yamCanvas.height;
    ctx.fillStyle = '#09111f';
    ctx.fillRect(0, 0, w, h);

    const lines = [snap.lines.Linha_A, snap.lines.Linha_B, snap.lines.Linha_C].filter(Boolean);
    const maxVal = Math.max(30, snap.taktSec * 1.25, ...lines.map((l) => l.effectiveCycleSec));
    const padL = 42, padR = 16, padT = 26, padB = 34;
    const chartW = w - padL - padR;
    const chartH = h - padT - padB;
    const yOf = (v) => padT + chartH - (v / maxVal) * chartH;

    // Grade horizontal
    ctx.strokeStyle = 'rgba(148,163,184,0.16)';
    ctx.lineWidth = 1;
    for (let v = 0; v <= maxVal; v += 10) {
      const y = yOf(v);
      ctx.beginPath(); ctx.moveTo(padL, y); ctx.lineTo(w - padR, y); ctx.stroke();
      ctx.fillStyle = '#94a3b8'; ctx.font = '11px Segoe UI'; ctx.textAlign = 'right';
      ctx.fillText(`${v}s`, padL - 6, y + 4);
    }

    // Barras Cycle Time
    const slotW = chartW / Math.max(1, lines.length);
    const barW = Math.min(68, slotW * 0.56);
    lines.forEach((ln, idx) => {
      const cx = padL + slotW * idx + slotW / 2;
      const yTop = yOf(ln.effectiveCycleSec);
      const isBottleneck = ln.id === snap.gargalo;
      ctx.fillStyle = ln.status === 'parada' ? '#ef4444' : (isBottleneck ? '#f59e0b' : '#38bdf8');
      ctx.fillRect(cx - barW / 2, yTop, barW, padT + chartH - yTop);

      ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 12px Segoe UI'; ctx.textAlign = 'center';
      ctx.fillText(`${ln.effectiveCycleSec.toFixed(1)}s`, cx, yTop - 6);
      ctx.fillStyle = isBottleneck ? '#facc15' : '#cbd5e1';
      ctx.font = 'bold 11px Segoe UI';
      ctx.fillText(ln.id.replace('_', ' '), cx, h - 18);
      ctx.fillStyle = '#94a3b8'; ctx.font = '10px Segoe UI';
      ctx.fillText(isBottleneck ? '★ GARGALO' : ln.state, cx, h - 5);
    });

    // Linha Takt-Time tracejada
    const yTakt = yOf(snap.taktSec);
    ctx.save();
    ctx.setLineDash([6, 4]);
    ctx.strokeStyle = '#ef4444';
    ctx.lineWidth = 2;
    ctx.beginPath(); ctx.moveTo(padL, yTakt); ctx.lineTo(w - padR, yTakt); ctx.stroke();
    ctx.restore();
    ctx.fillStyle = '#fca5a5'; ctx.font = 'bold 11px Segoe UI'; ctx.textAlign = 'right';
    ctx.fillText(`TAKT ${snap.taktSec}s`, w - padR - 4, yTakt - 5);
  }

  function drawPareto(snap) {
    if (!parCanvas) return;
    const ctx = parCanvas.getContext('2d');
    const w = parCanvas.width;
    const h = parCanvas.height;
    ctx.fillStyle = '#09111f';
    ctx.fillRect(0, 0, w, h);

    const items = snap.pareto || [];
    if (!items.length) {
      ctx.fillStyle = '#94a3b8';
      ctx.font = '13px Segoe UI';
      ctx.textAlign = 'center';
      ctx.fillText('Inicie o cronômetro do turno para registrar paradas reais (Pareto 80/20).', w / 2, h / 2);
      return;
    }

    const padL = 42, padR = 38, padT = 24, padB = 38;
    const chartW = w - padL - padR;
    const chartH = h - padT - padB;
    const maxSec = Math.max(20, items[0].seg * 1.15);
    const slotW = chartW / items.length;
    const barW = Math.min(54, slotW * 0.56);

    const pts = [];
    items.forEach((it, idx) => {
      const cx = padL + slotW * idx + slotW / 2;
      const bh = (it.seg / maxSec) * chartH;
      const yBar = padT + chartH - bh;
      ctx.fillStyle = it.acumPct <= 82 ? '#f59e0b' : '#38bdf8';
      ctx.fillRect(cx - barW / 2, yBar, barW, bh);

      ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 11px Segoe UI'; ctx.textAlign = 'center';
      ctx.fillText(`${it.seg}s`, cx, yBar - 5);

      const shortLbl = it.categoria.replace('Peca_Fora_Especificacao', 'Qualid.').replace('Desabastecimento', 'Desabast.').replace('Obstrucao_5S', '5S/Obst.').replace('Setup_Lento', 'Setup').replace('Falha_Crise_40', 'Crise 4.0');
      ctx.fillStyle = '#cbd5e1'; ctx.font = '10px Segoe UI';
      ctx.fillText(shortLbl, cx, h - 14);

      const yPct = padT + chartH - (it.acumPct / 100) * chartH;
      pts.push({ x: cx, y: yPct, pct: it.acumPct });
    });

    // Linha 80%
    const y80 = padT + chartH * 0.2;
    ctx.save();
    ctx.setLineDash([4, 4]);
    ctx.strokeStyle = 'rgba(34,197,94,0.55)';
    ctx.beginPath(); ctx.moveTo(padL, y80); ctx.lineTo(w - padR, y80); ctx.stroke();
    ctx.restore();
    ctx.fillStyle = '#4ade80'; ctx.font = '10px Segoe UI'; ctx.textAlign = 'left';
    ctx.fillText('80%', w - padR + 4, y80 + 3);

    // Curva acumulada
    ctx.strokeStyle = '#22d3ee';
    ctx.lineWidth = 2.2;
    ctx.beginPath();
    pts.forEach((p, idx) => {
      if (idx === 0) ctx.moveTo(p.x, p.y);
      else ctx.lineTo(p.x, p.y);
    });
    ctx.stroke();
    pts.forEach((p) => {
      ctx.fillStyle = '#22d3ee';
      ctx.beginPath(); ctx.arc(p.x, p.y, 3.5, 0, Math.PI * 2); ctx.fill();
    });
  }

  function render() {
    if (!openFlag) return;
    const engine = getSimEngine?.();
    if (!engine) return;
    const snap = engine.getSnapshot();
    const sess = getSession?.() || {};

    if (subEl) {
      subEl.textContent = `Seed: ${snap.seed} · Equipe: ${sess.equipe || 'Squad_01'} · Tempo simulado: ${snap.simTimeSec}s · Falhas ativas: ${snap.activeFailures.length}`;
    }

    if (kpiWrap) {
      const oeeCls = snap.oee.global >= 75 ? 'ok' : (snap.oee.global >= 55 ? 'warn' : 'bad');
      kpiWrap.innerHTML = `
        <div class="an-kpi ${oeeCls}"><small>OEE GLOBAL</small><strong>${snap.oee.global.toFixed(1)}%</strong><span>D:${snap.oee.disponibilidade.toFixed(0)}% · P:${snap.oee.performance.toFixed(0)}% · Q:${snap.oee.qualidade.toFixed(0)}%</span></div>
        <div class="an-kpi"><small>GARGALO ATIVO</small><strong>${snap.gargalo.replace('_', ' ')}</strong><span>Setup B: ${snap.smedLinhaBSeg}s</span></div>
        <div class="an-kpi"><small>LEI DE LITTLE (LEAD TIME)</small><strong>${snap.little.leadTimeMin.toFixed(2)} min</strong><span>WIP: ${snap.little.wip} pç · λ: ${snap.little.lambdaPerMin} pç/min</span></div>
        <div class="an-kpi"><small>PARADAS REAIS</small><strong>${snap.totalDowntimeSec} s</strong><span>${snap.downtimeEventsCount} eventos DES</span></div>
      `;
    }

    if (instrWrap) {
      const ins = snap.instrumentacao;
      const tempBad = ins.temperaturaC > 75;
      instrWrap.innerHTML = `
        <div class="an-chip"><span>Pressão Linha</span><b>${ins.pressaoBar.toFixed(2)} bar</b></div>
        <div class="an-chip ${tempBad ? 'danger' : ''}"><span>Temperatura Processo</span><b>${ins.temperaturaC.toFixed(1)} °C</b></div>
        <div class="an-chip"><span>Nível Buffers Entrada</span><b>${ins.nivelPct}%</b></div>
        <div class="an-chip"><span>Milk Run</span><b>${snap.milkRunPaused ? 'ATRASADO ⚠' : 'EM ROTA ✓'}</b></div>
      `;
    }

    drawYamazumi(snap);
    drawPareto(snap);
  }

  function exportTelemetryCsv() {
    const engine = getSimEngine?.();
    const sess = getSession?.() || {};
    if (!engine) return;
    const hist = engine.getHistory();
    const snap = engine.getSnapshot();
    const rows = hist.length
      ? hist
      : [{
          tSec: snap.simTimeSec,
          oee: snap.oee.global,
          disp: snap.oee.disponibilidade,
          perf: snap.oee.performance,
          qual: snap.oee.qualidade,
          wip: snap.little.wip,
          leadTimeMin: snap.little.leadTimeMin,
          gargalo: snap.gargalo,
          tempC: snap.instrumentacao.temperaturaC
        }];

    const header = 'TempoSim_s;OEE_Pct;Disponibilidade_Pct;Performance_Pct;Qualidade_Pct;WIP_Pecas;LeadTime_Little_Min;Gargalo;Temperatura_C;Seed';
    const body = rows.map((r) => [
      r.tSec, r.oee, r.disp, r.perf, r.qual, r.wip, r.leadTimeMin, r.gargalo, r.tempC, snap.seed
    ].join(';')).join('\n');
    const blob = new Blob(['\ufeff' + header + '\n' + body], { type: 'text/csv;charset=utf-8;' });
    triggerDownload(blob, `Telemetria_Turno_${sess.equipe || 'Squad'}_${sess.rodadaAtual || 'Turno'}.csv`);
  }

  function open() {
    if (!overlay) return;
    openFlag = true;
    overlay.classList.remove('hidden');
    onOpenChange?.(true);
    render();
  }

  function close() {
    if (!overlay) return;
    openFlag = false;
    overlay.classList.add('hidden');
    onOpenChange?.(false);
  }

  closeBtn?.addEventListener('click', close);
  btnExportCsv?.addEventListener('click', exportTelemetryCsv);

  return {
    open,
    close,
    isOpen: () => openFlag,
    refresh: render
  };
}
