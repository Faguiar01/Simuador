import {
  saveToLocalStorage,
  exportSimlabFile,
  exportFluxoSmedCSV,
  computeDowntimeSummary,
  evaluateCriteria
} from './dataEngine.js';
import { createInteractPad } from './sceneBuilder.js';
import {
  openB2SixLotAuditModal,
  openB2QuarantineProtocolModal,
  openB2PokaYokeSimulatorModal,
  openB3ErgoBiomechanicalModal,
  openB4KanbanShiftSimModal,
  openB4SmedOptimizerModal,
  openB4ConamaTriageModal,
  openB5Smart40ClpModal,
  openB5LotoMaintenanceModal
} from './interactiveMissions.js';

const activeMissionPads = [];

function ensureMissionStore(session) {
  if (!session.missoesBlocos || typeof session.missoesBlocos !== 'object') {
    session.missoesBlocos = {};
  }
  if (!session.tentativasMissoes || typeof session.tentativasMissoes !== 'object') {
    session.tentativasMissoes = {};
  }
  return session.missoesBlocos;
}

export function getAuditProgress(session) {
  const st = ensureMissionStore(session);
  const items = [
    { label: 'Bloco 1 · EPIs Obrigatórios (NR-6 · Vestiário)', ok: !!session.epiEquipado },
    { label: 'Bloco 2 · Auditoria 6 Lotes OP × Desenho (Sala B2)', ok: !!st.B2_CONF_OP },
    { label: 'Bloco 2 · Simulador Poka-Yoke 0% Escape (Sala B2)', ok: !!st.B2_POKAYOKE },
    { label: 'Bloco 3 · Biomecânica NR-11/NR-17 ≥ 30% (Célula Sul S4B)', ok: !!st.B3_ERGO },
    { label: 'Bloco 4 · Simulador Kanban/FIFO 8h sem Ruptura (Sala B4)', ok: !!st.B4_KANBAN },
    { label: 'Bloco 4 · Otimizador SMED ≤ 55s & Milk Run (Sala B4)', ok: !!st.B4_MILKRUN_SMED },
    { label: 'Bloco 4 · Central CONAMA 275 & Log. Reversa (Ala Leste S6B)', ok: !!st.B4_RESIDUOS },
    { label: 'Bloco 5 · Bloqueio LOTO NR-10/NR-12 (Ala Oeste S5A)', ok: !!st.B5_LOTO },
    { label: 'Bloco 5 · Sensores, CLP & Andon 4.0 (Lab Sul S5C)', ok: !!st.B5_SMART40 }
  ];
  const doneCount = items.filter((i) => i.ok).length;
  return { items, doneCount, total: items.length, allOk: doneCount === items.length };
}

function openB5AuditModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const prog = getAuditProgress(s);

  const rowsHtml = prog.items.map((it) => `
    <tr>
      <td>${it.label}</td>
      <td style="text-align:center; font-weight:700; color:${it.ok ? '#22c55e' : '#f59e0b'};">${it.ok ? 'CONFORME ✓' : 'PENDENTE'}</td>
    </tr>
  `).join('');

  ihm.open(`Auditoria Individual Final (B5_AUDIT) — ${s.equipe}`, `
    <div class="kpi-grid">
      <div class="kpi-box"><small>CÓDIGO INDIVIDUAL (LGPD)</small><strong>${s.equipe}</strong></div>
      <div class="kpi-box"><small>ESTAÇÕES CONCLUÍDAS</small><strong class="${prog.allOk ? 'status-ok' : 'status-warn'}">${prog.doneCount} / ${prog.total}</strong></div>
    </div>
    <table class="ihm-table" style="margin-top:10px;">
      <thead><tr><th>Critério de Auditoria na Planta (6 Setores)</th><th>Status</th></tr></thead>
      <tbody>${rowsHtml}</tbody>
    </table>
    <div class="ihm-info" style="margin-top:10px;">
      ${prog.allOk
        ? '<b>Auditoria 9/9 100% concluída!</b> Exporte o arquivo <code>.simlab</code> individual ou retorne à <b>Porta do Escritório</b> para encerrar o turno.'
        : 'Percorra as 6 alas no Minimapa e conclua todas as estações <code>[E]</code> pendentes (incluindo LOTO na Ala Oeste e Smart 4.0 na Ala Sul).'}
    </div>
    <div class="ihm-actions space-between" style="margin-top:14px;">
      <button class="btn-secondary" id="btn-b5-close">Voltar à Planta</button>
      <button class="btn-success" id="btn-b5-export">Exportar Prova Individual (.simlab)</button>
    </div>
  `, true);

  document.getElementById('btn-b5-close').onclick = () => ihm.close();
  document.getElementById('btn-b5-export').onclick = () => {
    const sess = getSession();
    ensureMissionStore(sess).B5_AUDIT_SCORE = `${prog.doneCount}/${prog.total}`;
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    onMissionUpdated?.();
    exportSimlabFile(sess, 'B5');
    showToast(`Arquivo .simlab da Auditoria Individual (${prog.doneCount}/${prog.total}) exportado com SHA-256!`, 'ok');
  };
}

function openB5CrisisCcoModal({ ihm, getSession, getCenario, getSimEngine, audioEngine, showToast, onMissionUpdated }) {
  const s = getSession();
  const engine = getSimEngine?.();
  const af = engine?.getActiveFailures?.() || {};
  const st = ensureMissionStore(s);
  const started = !!st.B5_CRISE_INICIADA || Object.values(af).some(Boolean);
  const anyActive = Object.values(af).some(Boolean);
  const solvedAll = started && !anyActive;

  ihm.open('Central de Controle Operacional (CCO) — Simulado de Crise Total (ENC 16)', `
    <p class="ihm-lead">No <b>Simulado de Crise Total</b>, 3 falhas simultâneas atingem a planta (ou podem ser injetadas ao vivo pelo docente em <code>Ctrl+Shift+P</code>). Atue nos setores reais da planta para restabelecer o fluxo com segurança NR-12!</p>

    <div class="crisis-grid">
      <div class="crisis-card ${af.sensor_linha_b ? 'active-fail' : 'ok-fail'}">
        <strong style="font-size:12.5px;">1. Sensor Óptico Linha B</strong>
        <p style="font-size:11px;color:#cbd5e1;margin-top:4px;">Status: <b>${af.sensor_linha_b ? '🔴 FALHA ATIVA — Ir ao Lab. Smart 4.0 (S5C)' : '🟢 NORMALIZADO'}</b></p>
      </div>
      <div class="crisis-card ${af.milkrun_delay ? 'active-fail' : 'ok-fail'}">
        <strong style="font-size:12.5px;">2. Atraso Crítico Milk Run</strong>
        <p style="font-size:11px;color:#cbd5e1;margin-top:4px;">Status: <b>${af.milkrun_delay ? '🔴 LINHA A SEM MATERIAL — Ir à Sala B4 (S3)' : '🟢 EM ROTA FIFO'}</b></p>
      </div>
      <div class="crisis-card ${af.overtemp_nr12 ? 'active-fail' : 'ok-fail'}">
        <strong style="font-size:12.5px;">3. Sobretemperatura / NR-12</strong>
        <p style="font-size:11px;color:#cbd5e1;margin-top:4px;">Status: <b>${af.overtemp_nr12 ? '🔴 TEMP > 90°C — Aplicar LOTO na Ala Oeste (S5A)' : '🟢 ENERGIA ZERO / SEGURA'}</b></p>
      </div>
      <div class="crisis-card ${st.B5_CRISE ? 'ok-fail' : ''}">
        <strong style="font-size:12.5px;">4. Homologação CCO (ENC 16)</strong>
        <p style="font-size:11px;color:#cbd5e1;margin-top:4px;">Status: <b>${st.B5_CRISE ? '✓ CRISE CONTROLADA (T17)' : (solvedAll ? 'Pronto para homologar!' : 'Aguardando contenção das 3 falhas')}</b></p>
      </div>
    </div>

    <div class="ihm-actions space-between" style="margin-top:14px;">
      ${!started ? `<button class="btn-danger" id="btn-cco-start">🚨 Iniciar Simulado de Crise (3 Falhas)</button>` : `<button class="btn-secondary" id="btn-cco-close">Ir aos Setores da Planta</button>`}
      <button class="btn-success" id="btn-cco-homolog" ${solvedAll ? '' : 'disabled'}>✓ Homologar Controle da Crise (C1/C5/C6)</button>
    </div>
  `, true);

  const btnStart = document.getElementById('btn-cco-start');
  if (btnStart) {
    btnStart.onclick = () => {
      // Limpa flags temporárias das 3 estações para forçar ação real na planta durante a crise!
      st.B5_CRISE_INICIADA = true;
      st.B5_SMART40 = false;
      st.B4_KANBAN = false;
      st.B5_LOTO = false;
      engine?.injectFailure('total_crisis');
      audioEngine?.playAndonAlarm('danger');
      saveToLocalStorage(s);
      onMissionUpdated?.();
      showToast('CRISE TOTAL DISPARADA! Atue em Smart 4.0 (S5C), Sala B4 (S3) e Painel LOTO (S5A)!', 'danger');
      ihm.close();
    };
  }
  const btnClose = document.getElementById('btn-cco-close');
  if (btnClose) btnClose.onclick = () => ihm.close();

  const btnHom = document.getElementById('btn-cco-homolog');
  if (btnHom) {
    btnHom.onclick = () => {
      st.B5_CRISE = true;
      evaluateCriteria(s, getCenario?.());
      saveToLocalStorage(s);
      audioEngine?.playSuccessChime();
      onMissionUpdated?.();
      showToast('Crise Total controlada com sucesso! Agora consolide o Diário de Crise e POP NBR 9050 (T17).', 'ok');
      ihm.close();
    };
  }
}

// =========================================================================
// PORTA DO ESCRITÓRIO DA FÁBRICA — PONTO DE ENCERRAMENTO DE TURNO
// =========================================================================
function isCurrentScenarioReady(session, cen) {
  const st = ensureMissionStore(session);
  const insp = Object.values(session.obstaculosInspecionados || {}).filter(Boolean).length;
  const fix = Object.values(session.obstaculosCorrigidos || {}).filter(Boolean).length;

  switch (cen) {
    case 'B1_DIAG': return !!session.epiEquipado;
    case 'B1_5S':
    case 'B1_ANTES': return !!session.epiEquipado && insp >= 8;
    case 'B1_DEPOIS': return !!session.epiEquipado && fix >= 4;
    case 'B2_CONF': return !!st.B2_CONF_OP && !!st.B2_CONF_QUAR;
    case 'B2_POKAYOKE': return !!st.B2_POKAYOKE;
    case 'B3_ERGO': return !!st.B3_ERGO;
    case 'S5A_LOTO': return !!st.B5_LOTO;
    case 'B4_KANBAN': return !!st.B4_KANBAN;
    case 'B4_SMED': return !!st.B4_MILKRUN_SMED;
    case 'B4_RESIDUOS': return !!st.B4_RESIDUOS;
    case 'B5_SMART40': return !!st.B5_SMART40;
    case 'B5_CRISE': return !!st.B5_CRISE;
    case 'B5_AUDIT': return getAuditProgress(session).allOk;
    default: return !!session.epiEquipado;
  }
}

function openOfficeExitModal({ ihm, getSession, getCenario, launchContext, exportSpaghettiPNG, showToast }) {
  const s = getSession();
  const cen = launchContext.cenario || 'B1_DIAG';
  const blockCode = cen.split('_')[0] || 'B1';
  const ready = isCurrentScenarioReady(s, cen);
  const insp = Object.values(s.obstaculosInspecionados || {}).filter(Boolean).length;
  const fix = Object.values(s.obstaculosCorrigidos || {}).filter(Boolean).length;
  const resumo = getCenario() ? computeDowntimeSummary(s, getCenario()) : null;
  const dist = s.rodadaAtual === 'Antes' ? (s.distanciaAntesM || 0) : (s.distanciaDepoisM || 0);
  const hasB4 = !!(s.missoesBlocos?.B4_KANBAN_SIM || s.missoesBlocos?.B4_SMED_DETALHE);

  ihm.open(`Escritório da Fábrica — Encerramento de Turno (${cen})`, `
    <div class="kpi-grid">
      <div class="kpi-box"><small>EQUIPE (LGPD)</small><strong>${s.equipe}</strong></div>
      <div class="kpi-box"><small>EPIs NR-6</small><strong class="${s.epiEquipado ? 'status-ok' : 'status-warn'}">${s.epiEquipado ? 'CONFORME' : 'PENDENTE'}</strong></div>
      <div class="kpi-box"><small>5S / DISTÂNCIA</small><strong>${s.rodadaAtual === 'Antes' ? `${insp}/8` : `${fix}/8`} · ${dist.toFixed(1).replace('.', ',')} m</strong></div>
      <div class="kpi-box"><small>STATUS DO ENCONTRO</small><strong class="${ready ? 'status-ok' : 'status-warn'}">${ready ? 'CONCLUÍDO ✓' : 'EM ANDAMENTO'}</strong></div>
    </div>

    ${resumo ? `
      <div class="ihm-info" style="margin-top:10px;">
        <b>Indicador de Paradas (Bloco 1):</b> Antes ${resumo.totalAntes} s &rarr; Projeção/Depois <b>${resumo.totalDepois} s (-${resumo.reducaoPct.toFixed(1).replace('.', ',')}%)</b>.
      </div>` : ''}

    <p style="margin-top:10px;">Antes de bater o ponto de saída e retornar ao Portal do Aluno, baixe os arquivos de evidência da sua sessão:</p>

    <div class="ihm-section-actions" style="margin-top:10px;">
      <button class="btn-primary" id="btn-off-simlab">Salvar Estado (.simlab SHA-256)</button>
      <button class="btn-secondary" id="btn-off-png">Salvar Espaguete (PNG)</button>
      ${hasB4 || blockCode === 'B4' ? '<button class="btn-secondary" id="btn-off-b4csv">Exportar CSV Fluxo & SMED (B4)</button>' : ''}
    </div>

    <div class="ihm-actions space-between" style="margin-top:16px;">
      <button class="btn-secondary" id="btn-off-stay">Voltar para a Planta</button>
      <button class="btn-success" id="btn-off-exit">Encerrar Turno e Voltar ao Portal</button>
    </div>
  `, true);

  document.getElementById('btn-off-simlab').onclick = () => {
    const sess = getSession();
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    exportSimlabFile(sess, blockCode);
    showToast(`Backup .simlab (${blockCode}) exportado com integridade SHA-256!`, 'ok');
  };

  document.getElementById('btn-off-png').onclick = () => {
    if (typeof exportSpaghettiPNG === 'function') exportSpaghettiPNG();
  };

  const b4Btn = document.getElementById('btn-off-b4csv');
  if (b4Btn) {
    b4Btn.onclick = () => {
      exportFluxoSmedCSV(getSession());
      showToast('CSV Estatístico Fluxo & SMED (B4) exportado!', 'ok');
    };
  }

  document.getElementById('btn-off-stay').onclick = () => ihm.close();

  document.getElementById('btn-off-exit').onclick = () => {
    const sess = getSession();
    sess.rodadaStatus = 'concluida';
    saveToLocalStorage(sess);
    ihm.close();

    const portalUrl = launchContext.enc
      ? `../aluno/aiap/aprimoramento/encontro-${launchContext.enc}.html`
      : '../index.html';

    if (window.opener && !window.opener.closed) {
      try { window.opener.focus(); } catch (_) {}
      window.close();
    }
    setTimeout(() => {
      window.location.href = portalUrl;
    }, 180);
  };
}

// =========================================================================
// REGISTRO DE CÍRCULOS INTERATIVOS [E] NOS 6 SETORES DA PLANTA 68m × 44m
// =========================================================================
export function initScenarioMissions({
  scene, state, launchContext, ihm, audioEngine, getSimEngine, getSession, getCenario, exportSpaghettiPNG, showToast, onMissionUpdated
}) {
  activeMissionPads.length = 0;
  const cen = launchContext.cenario || 'B1_DIAG';

  const sharedCtx = { ihm, state, audioEngine, getSimEngine, getSession, getCenario, showToast, onMissionUpdated };

  const catalog = [
    {
      id: 'Mission_Escritorio_Ponto',
      checkFn: (s) => isCurrentScenarioReady(s, cen),
      cenarios: ['ALL'],
      label: 'Escritório da Fábrica — Encerrar Turno / Voltar ao Portal',
      x: -10.2, z: -14.2,
      raio: 1.55,
      openFn: () => openOfficeExitModal({ ihm, getSession, getCenario, launchContext, exportSpaghettiPNG, showToast })
    },
    {
      id: 'Mission_B2_OP',
      checkFn: (s) => !!ensureMissionStore(s).B2_CONF_OP,
      cenarios: ['B2_CONF', 'B5_AUDIT'],
      label: 'Sala B2 — Auditoria 6 Lotes (OP-2026-408 × Desenho)',
      x: -5.6, z: -9.0,
      openFn: () => openB2SixLotAuditModal(sharedCtx)
    },
    {
      id: 'Mission_B2_Quarentena',
      checkFn: (s) => !!ensureMissionStore(s).B2_CONF_QUAR,
      cenarios: ['B2_CONF'],
      label: 'Sala B2 — Baia de Quarentena & Etiqueta Vermelha (RNC)',
      x: 3.8, z: -8.6,
      openFn: () => openB2QuarantineProtocolModal(sharedCtx)
    },
    {
      id: 'Mission_B2_PokaYoke',
      checkFn: (s) => !!ensureMissionStore(s).B2_POKAYOKE,
      cenarios: ['B2_POKAYOKE', 'B5_AUDIT'],
      label: 'Sala B2 — Simulador Poka-Yoke (Lote-Teste 10 peças)',
      x: -1.0, z: -9.3,
      openFn: () => openB2PokaYokeSimulatorModal(sharedCtx)
    },
    {
      id: 'Mission_B3_Ergo',
      checkFn: (s) => !!ensureMissionStore(s).B3_ERGO,
      cenarios: ['B3_ERGO', 'B5_AUDIT'],
      label: 'Ala Sul (S4B) — Célula Ergonômica Ajustável NR-11/NR-17',
      x: -10.5, z: 16.4,
      openFn: () => openB3ErgoBiomechanicalModal(sharedCtx)
    },
    {
      id: 'Mission_B4_Kanban',
      checkFn: (s) => !!ensureMissionStore(s).B4_KANBAN,
      cenarios: ['B4_KANBAN', 'B5_CRISE', 'B5_AUDIT'],
      label: 'Sala B4 — Fábrica Puxada: Kanban/FIFO 8h & Milk Run',
      x: 7.9, z: -8.8,
      openFn: () => { audioEngine?.playScanBeep(); openB4KanbanShiftSimModal(sharedCtx); }
    },
    {
      id: 'Mission_B4_MilkRun_SMED',
      checkFn: (s) => !!ensureMissionStore(s).B4_MILKRUN_SMED,
      cenarios: ['B4_KANBAN', 'B4_SMED', 'B5_AUDIT'],
      label: 'Sala B4 — Otimizador SMED Linha B (150s → ≤55s · NR-12)',
      x: 15.4, z: -7.6,
      openFn: () => { audioEngine?.playPneumaticHiss(); openB4SmedOptimizerModal(sharedCtx); }
    },
    {
      id: 'Mission_B4_Residuos',
      checkFn: (s) => !!ensureMissionStore(s).B4_RESIDUOS,
      cenarios: ['B4_RESIDUOS', 'B5_AUDIT'],
      label: 'Ala Leste (S6B) — Central CONAMA 275, NR-25 & Reversa',
      x: 28.8, z: 14.5,
      openFn: () => openB4ConamaTriageModal(sharedCtx)
    },
    {
      id: 'Mission_B5_LOTO',
      checkFn: (s) => !!ensureMissionStore(s).B5_LOTO,
      cenarios: ['B1_5S', 'B1_DEPOIS', 'B3_ERGO', 'S5A_LOTO', 'B5_SMART40', 'B5_CRISE', 'B5_AUDIT'],
      label: 'Ala Oeste (S5A) — Painel Elétrico LOTO (NR-10/NR-12)',
      x: -29.8, z: -6.5,
      openFn: () => { audioEngine?.playLotoBreaker(true); openB5LotoMaintenanceModal(sharedCtx); }
    },
    {
      id: 'Mission_B5_Smart40',
      checkFn: (s) => !!ensureMissionStore(s).B5_SMART40,
      cenarios: ['B5_SMART40', 'B5_CRISE', 'B5_AUDIT'],
      label: 'Ala Sul (S5C) — Lab Smart 4.0 (Sensores, CLP & PDCA)',
      x: 9.5, z: 16.4,
      openFn: () => { audioEngine?.playPneumaticHiss(); openB5Smart40ClpModal(sharedCtx); }
    },
    {
      id: 'Mission_B5_Crise_CCO',
      checkFn: (s) => !!ensureMissionStore(s).B5_CRISE,
      cenarios: ['B5_CRISE'],
      label: 'Corredor Principal — Terminal CCO (Simulado de Crise Total)',
      x: 0.0, z: -3.2,
      openFn: () => openB5CrisisCcoModal(sharedCtx)
    },
    {
      id: 'Mission_B5_AuditCheck',
      checkFn: (s) => getAuditProgress(s).allOk,
      cenarios: ['B5_AUDIT'],
      label: 'Terminal de Fechamento — Auditoria Individual 9/9 (B5)',
      x: 5.8, z: -3.2,
      openFn: () => openB5AuditModal(sharedCtx)
    }
  ];

  const currentSession = getSession();

  catalog.forEach((m) => {
    if (!m.cenarios.includes('ALL') && !m.cenarios.includes(cen)) return;
    const isDone = m.checkFn(currentSession);
    const pad = createInteractPad(scene, m.x, m.z, isDone ? 'green' : 'cyan');
    state.floorPads.push(pad);
    activeMissionPads.push({ checkFn: m.checkFn, pad });

    state.interactables.push({
      id: m.id,
      label: m.label,
      x: m.x,
      z: m.z,
      raio: m.raio || 1.75,
      pad,
      onInteract: m.openFn
    });
  });
}

export function syncScenarioMissionPads(session) {
  activeMissionPads.forEach(({ checkFn, pad }) => {
    pad.setState(checkFn(session) ? 'green' : 'cyan');
  });
}
