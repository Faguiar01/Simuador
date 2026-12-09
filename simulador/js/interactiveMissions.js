import {
  saveToLocalStorage,
  evaluateCriteria,
  exportFluxoSmedCSV,
  exportRncEspelhoCSV
} from './dataEngine.js';

function ensureMissionStore(session) {
  if (!session.missoesBlocos || typeof session.missoesBlocos !== 'object') {
    session.missoesBlocos = {};
  }
  if (!session.tentativasMissoes || typeof session.tentativasMissoes !== 'object') {
    session.tentativasMissoes = {};
  }
  return session.missoesBlocos;
}

function registerAttempt(session, missionKey) {
  ensureMissionStore(session);
  session.tentativasMissoes[missionKey] = (session.tentativasMissoes[missionKey] || 0) + 1;
  saveToLocalStorage(session);
}

// =========================================================================
// 1. BLOCO 2 (OP) — AUDITORIA INTERATIVA DOS 6 LOTES (OP-2026-408 × DESENHO)
// =========================================================================
const B2_LOTS_CATALOG = [
  {
    id: 'Lote 01 (L-882)',
    desc: 'Parafuso M6×20 · Aço Carbono · Rev. 03 · Etiqueta íntegra · 120 un',
    expMat: 'ferroso',
    expDec: 'liberar',
    expMot: 'ok'
  },
  {
    id: 'Lote 02 (L-882-B)',
    desc: 'Subconjunto CJ-410 · Aço · Rev. 02 (desatualizada) · Etiqueta íntegra',
    expMat: 'ferroso',
    expDec: 'bloquear',
    expMot: 'revisao'
  },
  {
    id: 'Lote 03 (S/ Etiqueta)',
    desc: 'Caixa com parafusos M6×20 · Aço · SEM etiqueta de lote / rastreabilidade',
    expMat: 'ferroso',
    expDec: 'bloquear',
    expMot: 'etiqueta'
  },
  {
    id: 'Lote 04 (L-884)',
    desc: 'Parafuso M8×20 (fora cota M6 ±0,2 mm) · Aço · Rev. 03 · Etiqueta OK',
    expMat: 'ferroso',
    expDec: 'bloquear',
    expMot: 'dimensao'
  },
  {
    id: 'Lote 05 (L-885)',
    desc: 'Suporte em ALUMÍNIO (OP exige Polímero PA66) · Rev. 03 · Etiqueta OK',
    expMat: 'nao_ferroso',
    expDec: 'bloquear',
    expMot: 'material'
  },
  {
    id: 'Lote 06 (L-883)',
    desc: 'Suporte em Polímero PA66 · Rev. 03 · Cota OK · Etiqueta íntegra · 120 un',
    expMat: 'polimero',
    expDec: 'liberar',
    expMot: 'ok'
  }
];

export function openB2SixLotAuditModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const saved = store.B2_CONF_DETALHE?.lotes || [];

  const cardsHtml = B2_LOTS_CATALOG.map((lot, i) => {
    const prev = saved[i] || {};
    return `
      <div class="lot-card" id="b2-card-${i}">
        <div class="lot-card-head">
          <strong>${lot.id}</strong>
          <span class="pill" id="b2-badge-${i}">Aguardando</span>
        </div>
        <div class="lot-meta">${lot.desc}</div>
        <div class="lot-controls">
          <select id="b2-mat-${i}" aria-label="Material ${lot.id}">
            <option value="">Material...</option>
            <option value="ferroso" ${prev.material === 'ferroso' ? 'selected' : ''}>Ferroso (Aço)</option>
            <option value="nao_ferroso" ${prev.material === 'nao_ferroso' ? 'selected' : ''}>Não-Ferroso (Alumínio)</option>
            <option value="polimero" ${prev.material === 'polimero' ? 'selected' : ''}>Polímero (PA66)</option>
          </select>
          <select id="b2-dec-${i}" aria-label="Decisão ${lot.id}">
            <option value="">Decisão...</option>
            <option value="liberar" ${prev.decisao === 'liberar' ? 'selected' : ''}>Liberar p/ Linha B</option>
            <option value="bloquear" ${prev.decisao === 'bloquear' ? 'selected' : ''}>Bloquear (Quarentena)</option>
          </select>
        </div>
        <select id="b2-mot-${i}" style="padding:5px 7px;font-size:11.5px;" aria-label="Motivo ${lot.id}">
          <option value="">Motivo / Diagnóstico RNC...</option>
          <option value="ok" ${prev.motivo === 'ok' ? 'selected' : ''}>100% Conforme OP e Desenho</option>
          <option value="revisao" ${prev.motivo === 'revisao' ? 'selected' : ''}>RNC: Revisão obsoleta (Rev. 02 ≠ Rev. 03)</option>
          <option value="etiqueta" ${prev.motivo === 'etiqueta' ? 'selected' : ''}>RNC: Sem etiqueta / perda de rastreabilidade</option>
          <option value="dimensao" ${prev.motivo === 'dimensao' ? 'selected' : ''}>RNC: Dimensão fora de tolerância (M8 ≠ M6±0,2)</option>
          <option value="material" ${prev.motivo === 'material' ? 'selected' : ''}>RNC: Material divergente (Alumínio ≠ PA66)</option>
        </select>
      </div>
    `;
  }).join('');

  ihm.open('Sala B2 — Conferência Real de 6 Lotes (OP-2026-408 × Desenho)', `
    <div class="info-pill-row">
      <span class="pill">OP-2026-408 · Item CJ-410</span>
      <span class="pill">Revisão Vigente: <b>Rev. 03</b></span>
      <span class="pill">Fixador: <b>M6×20 ±0,2mm (Aço)</b></span>
      <span class="pill">Suporte: <b>Polímero PA66</b></span>
    </div>

    <svg class="blueprint-svg" viewBox="0 0 760 110" role="img" aria-label="Desenho técnico simplificado OP-2026-408">
      <rect x="6" y="6" width="748" height="98" fill="#020617" stroke="#1e3a8a" stroke-width="1.5"/>
      <text x="20" y="25" fill="#38bdf8" font-size="12" font-weight="bold">DESENHO TÉCNICO CJ-410 · REV. 03 (TOLERÂNCIA GERAL ±0,2 mm)</text>
      <!-- Parafuso M6x20 -->
      <rect x="35" y="46" width="22" height="34" fill="#334155" stroke="#94a3b8" stroke-width="1.5"/>
      <rect x="57" y="54" width="110" height="18" fill="#475569" stroke="#cbd5e1" stroke-width="1.5"/>
      <line x1="57" y1="86" x2="167" y2="86" stroke="#facc15" stroke-width="1.2"/>
      <text x="112" y="99" fill="#facc15" font-size="11" text-anchor="middle">20,0 ±0,2 mm · M6 (AÇO FERROSO)</text>
      <!-- Suporte PA66 -->
      <path d="M290 42 L430 42 L430 58 L315 58 L315 84 L290 84 Z" fill="#1e293b" stroke="#4ade80" stroke-width="1.8"/>
      <circle cx="385" cy="50" r="4" fill="#020617" stroke="#4ade80" stroke-width="1.4"/>
      <text x="360" y="99" fill="#4ade80" font-size="11" text-anchor="middle">SUPORTE PA66 (POLÍMERO) · FURO Ø6,2</text>
      <!-- Carimbo -->
      <rect x="530" y="34" width="210" height="58" fill="#0f172a" stroke="#334155"/>
      <text x="542" y="52" fill="#e2e8f0" font-size="11" font-weight="bold">CARIMBO ENGENHARIA</text>
      <text x="542" y="68" fill="#94a3b8" font-size="10">OP: 2026-408 | Lote: L-882/883</text>
      <text x="542" y="84" fill="#f59e0b" font-size="10">Bloqueio obrigatório se divergir</text>
    </svg>

    <div class="sim-grid-2">${cardsHtml}</div>
    <div id="b2-conf-msg"></div>

    <div class="ihm-actions space-between">
      <button class="btn-secondary" id="btn-b2-rnc-csv" ${store.B2_CONF_OP ? '' : 'disabled'}>Exportar Espelho RNC (CSV p/ AVA T06)</button>
      <button class="btn-success" id="btn-b2-audit-go">Auditar 6 Lotes e Bloquear Divergentes</button>
    </div>
  `, true);

  document.getElementById('btn-b2-rnc-csv').onclick = () => {
    exportRncEspelhoCSV(getSession());
    showToast('Espelho RNC dos 6 lotes (CSV) baixado para anexar no Template T06 (AVA)!', 'ok');
  };

  document.getElementById('btn-b2-audit-go').onclick = () => {
    let acertos = 0;
    const lotesRes = [];

    B2_LOTS_CATALOG.forEach((lot, i) => {
      const material = document.getElementById(`b2-mat-${i}`).value;
      const decisao = document.getElementById(`b2-dec-${i}`).value;
      const motivo = document.getElementById(`b2-mot-${i}`).value;
      const ok = material === lot.expMat && decisao === lot.expDec && motivo === lot.expMot;
      if (ok) acertos++;
      lotesRes.push({ id: lot.id, material, decisao, motivo, ok });

      const card = document.getElementById(`b2-card-${i}`);
      const badge = document.getElementById(`b2-badge-${i}`);
      card.classList.toggle('ok', ok);
      card.classList.toggle('err', !ok);
      badge.textContent = ok ? 'Auditado ✓' : 'Revisar ✗';
      badge.style.color = ok ? '#4ade80' : '#fca5a5';
    });

    const sess = getSession();
    ensureMissionStore(sess).B2_CONF_DETALHE = { acertos, total: 6, lotes: lotesRes };

    if (acertos < 6) {
      registerAttempt(sess, 'B2_CONF_OP');
      document.getElementById('b2-conf-msg').innerHTML = `<div class="ihm-alert">Acurácia atual: <b>${acertos}/6 lotes</b>. Revise os cartões em vermelho comparando material, revisão (Rev. 03), cota M6±0,2 mm e etiqueta de rastreabilidade.</div>`;
      return;
    }

    ensureMissionStore(sess).B2_CONF_OP = true;
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    onMissionUpdated?.();

    document.getElementById('btn-b2-rnc-csv').disabled = false;
    document.getElementById('b2-conf-msg').innerHTML = `<div class="ava-card"><h4>Auditoria 6/6 Validada!</h4><p>4 lotes divergentes bloqueados (Lotes 02, 03, 04 e 05) e 2 lotes liberados (01 e 06). Agora baixe o <b>Espelho RNC CSV</b> ou siga para a <b>Baia de Quarentena</b> aplicar a Etiqueta Vermelha!</p></div>`;
    showToast('B2_CONF: 6/6 lotes auditados! Caixas divergentes enviadas à Quarentena.', 'ok');
  };
}

// =========================================================================
// 1B. BLOCO 2 (QUARENTENA) — CONSOLE DE ETIQUETA VERMELHA & SEGREGAÇÃO RNC
// =========================================================================
export function openB2QuarantineProtocolModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const done = !!store.B2_CONF_QUAR;
  const savedJust = store.B2_QUAR_RNC || '';

  ihm.open('Sala B2 — Console de Quarentena & Etiqueta Vermelha (PNC)', `
    <p class="ihm-lead">Selecione exatamente os <b>4 lotes não conformes</b> da OP-2026-408 para isolar na Baia de Quarentena e emita a Etiqueta Vermelha (RNC):</p>
    <div class="sim-grid-2">
      ${B2_LOTS_CATALOG.map((lot, i) => `
        <label class="ihm-item" style="font-size:12.5px;">
          <input type="checkbox" id="q-lot-${i}" ${done && lot.expDec === 'bloquear' ? 'checked' : ''} />
          <span><b>${lot.id}</b> — ${lot.desc.split('·')[0]}</span>
        </label>
      `).join('')}
    </div>

    <div class="form-grid" style="margin-top:12px;">
      <label>Destino Físico Obrigatório (PNC)
        <select id="q-dest">
          <option value="">Selecione o destino...</option>
          <option value="quarentena" ${done ? 'selected' : ''}>Isolar fisicamente na Baia Vermelha de Quarentena até análise CQ</option>
          <option value="corredor">Deixar no corredor da Linha B para acelerar o abastecimento</option>
          <option value="lixo">Descartar imediatamente sem registrar RNC</option>
        </select>
      </label>
      <label>Registro RNC / Motivo da Etiqueta Vermelha (mín. 10 caracteres)
        <input type="text" id="q-rnc-txt" value="${savedJust.replace(/"/g, '&quot;')}" placeholder="Ex: RNC-408: Rev.02, sem etiqueta, M8 e Alumínio segregados" />
      </label>
    </div>

    <div id="b2-quar-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b2-quar-ok">${done ? 'Quarentena Validada ✓ (Reemitir)' : 'Emitir Etiqueta Vermelha e Isolar PNC'}</button>
    </div>
  `, true);

  document.getElementById('btn-b2-quar-ok').onclick = () => {
    const picked = B2_LOTS_CATALOG.map((lot, i) => ({
      checked: document.getElementById(`q-lot-${i}`).checked,
      shouldBlock: lot.expDec === 'bloquear'
    }));
    const lotsOk = picked.every((p) => p.checked === p.shouldBlock);
    const dest = document.getElementById('q-dest').value;
    const rncTxt = (document.getElementById('q-rnc-txt').value || '').trim();

    if (!lotsOk || dest !== 'quarentena' || rncTxt.length < 10) {
      registerAttempt(getSession(), 'B2_CONF_QUAR');
      document.getElementById('b2-quar-msg').innerHTML = `<div class="ihm-alert">Verifique o protocolo PNC: isole apenas os 4 lotes bloqueados (02, 03, 04 e 05), selecione a Baia de Quarentena e preencha o motivo da Etiqueta Vermelha (mín. 10 caracteres).</div>`;
      return;
    }

    const sess = getSession();
    ensureMissionStore(sess).B2_CONF_QUAR = true;
    ensureMissionStore(sess).B2_QUAR_RNC = rncTxt;
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    onMissionUpdated?.();
    showToast('Quarentena PNC validada! Caixas etiquetadas isoladas na Sala B2.', 'ok');
    ihm.close();
  };
}

// =========================================================================
// 2. BLOCO 2 (POKA-YOKE) — SIMULADOR DE LOTE-TESTE COM 10 PEÇAS AO VIVO
// =========================================================================
const POKA_TEST_BATCH = [
  { id: 'P01', defect: null },
  { id: 'P02', defect: 'invertida' },
  { id: 'P03', defect: null },
  { id: 'P04', defect: 'm8_cota' },
  { id: 'P05', defect: null },
  { id: 'P06', defect: null },
  { id: 'P07', defect: 'invertida' },
  { id: 'P08', defect: 'mistura_klt' },
  { id: 'P09', defect: null },
  { id: 'P10', defect: null }
];

export function openB2PokaYokeSimulatorModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const done = !!store.B2_POKAYOKE;

  ihm.open('Sala B2 — Simulador Poka-Yoke & Lote-Teste de 10 Peças (Jidoka)', `
    <div class="info-pill-row">
      <span class="pill">Meta Jidoka: <b>0% de Escape (4/4 defeitos bloqueados na fonte)</b></span>
      <span class="pill">Lote-Teste: 6 OK + 4 Defeituosas</span>
    </div>

    <div class="sim-panel">
      <div class="form-grid" style="margin-bottom:0;">
        <label>Camada 1 · Dispositivo de Montagem
          <select id="pk-layer-1">
            <option value="cartaz">Apenas cartaz "Tenha mais atenção" (Administrativo)</option>
            <option value="alarme">Bip sonoro após a montagem pronta (Advertência)</option>
            <option value="controle" ${done ? 'selected' : ''}>Gabarito com pino-guia assimétrico + batente M6 (Poka-Yoke de Controle)</option>
          </select>
        </label>
        <label>Camada 2 · Padrão Visual de Inspeção
          <select id="pk-layer-2">
            <option value="memoria">Inspeção de memória pelo operador (sem padrão físico)</option>
            <option value="golden" ${done ? 'selected' : ''}>Amostra-Padrão (Golden Sample) lacrada + luz dedicada + desenho Rev.03</option>
          </select>
        </label>
      </div>
      <label class="field-block" style="margin-top:10px;">Camada 3 · Segregação Física na Bancada
        <select id="pk-layer-3">
          <option value="unica">Caixa única misturando conformes e suspeitas</option>
          <option value="klt_dual" ${done ? 'selected' : ''}>Caixas KLT Verde (OK) + KLT Vermelha com tampa basculante (NOK)</option>
        </select>
      </label>
    </div>

    <div class="sim-panel">
      <div style="display:flex;justify-content:space-between;align-items:center;">
        <strong style="font-size:12.5px;color:#38bdf8;">Esteira de Validação — Lote-Teste (10 peças)</strong>
        <span id="pk-live-kpi" class="pill">Pronto para testar</span>
      </div>
      <div class="test-strip" id="pk-test-strip">
        ${POKA_TEST_BATCH.map((p, i) => `<div class="test-part" id="pk-slot-${i}">${p.id}<br/><small>—</small></div>`).join('')}
      </div>
    </div>

    <div id="b2-pk-msg"></div>
    <div class="ihm-actions">
      <button class="btn-primary" id="btn-pk-run">▶ Rodar Lote-Teste (10 Peças)</button>
    </div>
  `, true);

  let running = false;
  document.getElementById('btn-pk-run').onclick = () => {
    if (running) return;
    running = true;
    const btn = document.getElementById('btn-pk-run');
    btn.disabled = true;

    const l1 = document.getElementById('pk-layer-1').value;
    const l2 = document.getElementById('pk-layer-2').value;
    const l3 = document.getElementById('pk-layer-3').value;

    POKA_TEST_BATCH.forEach((p, i) => {
      const el = document.getElementById(`pk-slot-${i}`);
      if (el) { el.className = 'test-part'; el.innerHTML = `${p.id}<br/><small>...</small>`; }
    });

    let escapes = 0;
    let blocked = 0;
    let idx = 0;

    const timer = setInterval(() => {
      const slot = document.getElementById(`pk-slot-${idx}`);
      if (!slot) { clearInterval(timer); return; }

      const part = POKA_TEST_BATCH[idx];
      if (!part.defect) {
        slot.className = 'test-part pass';
        slot.innerHTML = `${part.id}<br/><small>OK</small>`;
      } else {
        let caught = false;
        if (part.defect === 'invertida') caught = (l1 === 'controle');
        else if (part.defect === 'm8_cota') caught = (l1 === 'controle' && l2 === 'golden');
        else if (part.defect === 'mistura_klt') caught = (l3 === 'klt_dual' && l2 === 'golden');

        if (caught) {
          blocked++;
          slot.className = 'test-part blocked';
          slot.innerHTML = `${part.id}<br/><small>BLOQ</small>`;
        } else {
          escapes++;
          slot.className = 'test-part escape';
          slot.innerHTML = `${part.id}<br/><small>ESCAPE!</small>`;
        }
      }

      const kpi = document.getElementById('pk-live-kpi');
      if (kpi) kpi.textContent = `Bloqueados: ${blocked}/4 · Escapes: ${escapes}`;

      idx++;
      if (idx >= POKA_TEST_BATCH.length) {
        clearInterval(timer);
        running = false;
        const btnNow = document.getElementById('btn-pk-run');
        if (btnNow) btnNow.disabled = false;

        const msgEl = document.getElementById('b2-pk-msg');
        if (!msgEl) return;

        if (escapes > 0) {
          registerAttempt(getSession(), 'B2_POKAYOKE');
          msgEl.innerHTML = `<div class="ihm-alert"><b>FALHA NO LOTE-TESTE (${escapes} escape(s) para o cliente!):</b> Medidas puramente administrativas ou sem referência visual deixam defeitos passar. Combine <b>Poka-Yoke de Controle + Amostra-Padrão + Caixas KLT OK/NOK</b> e teste novamente.</div>`;
        } else {
          const sess = getSession();
          ensureMissionStore(sess).B2_POKAYOKE = true;
          ensureMissionStore(sess).B2_POKAYOKE_ESCAPE_PCT = 0;
          evaluateCriteria(sess, getCenario?.());
          saveToLocalStorage(sess);
          onMissionUpdated?.();
          msgEl.innerHTML = `<div class="ava-card"><h4>Lote-Teste Aprovado — 0% de Escape (4/4 Defeitos Bloqueados na Fonte)!</h4><p>Dispositivo Poka-Yoke de Controle homologado na Sala B2. Registre o projeto no Template T08/T09 do AVA.</p></div>`;
          showToast('B2_POKAYOKE validado com 0% de escape no lote-teste!', 'ok');
        }
      }
    }, 150);
  };
}

// =========================================================================
// 3. BLOCO 3 (ERGONOMIA) — SIMULADOR BIOMECÂNICO NR-11/NR-17 + REAÇÃO 3D
// =========================================================================
export function openB3ErgoBiomechanicalModal({ ihm, state, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const cfg = store.B3_ERGO_CONFIG || { alturaCm: 28, pesoKg: 22, transporte: 'manual', distM: 16 };

  ihm.open('Célula Sul (S4B) — Simulador Biomecânico NR-11 / NR-17 (Orçamento R$ 3.500)', `
    <div class="info-pill-row">
      <span class="pill">Meta Esforço/Distância: <b>Redução &ge; 30%</b></span>
      <span class="pill">Sobrecarga Lombar: <b>&le; 45%</b></span>
      <span class="pill">Teto Orçamentário: <b>R$ 3.500</b></span>
    </div>

    <div class="kpi-grid" style="margin-top:10px;">
      <div class="kpi-box"><small>SOBRECARGA LOMBAR</small><strong id="ergo-kpi-lumbar">--</strong></div>
      <div class="kpi-box"><small>REDUÇÃO COMBINADA</small><strong id="ergo-kpi-red">--</strong></div>
      <div class="kpi-box"><small>INVESTIMENTO TOTAL</small><strong id="ergo-kpi-cost">--</strong></div>
      <div class="kpi-box"><small>ZONA POSTURAL (NR-17)</small><strong id="ergo-kpi-zone">--</strong></div>
    </div>

    <div class="sim-panel">
      <label class="field-block">Altura da Bancada / Plano de Trabalho: <b id="lbl-alt">${cfg.alturaCm} cm</b> (Zona Neutra: 80–95 cm · Mesa elevatória: R$ 950)
        <input type="range" id="sl-alt" min="20" max="110" step="5" value="${cfg.alturaCm}" />
      </label>
      <label class="field-block" style="margin-top:10px;">Peso por Caixa KLT (NR-11): <b id="lbl-peso">${cfg.pesoKg} kg</b> (Fracionar &le; 12 kg: R$ 350 em caixas menores)
        <input type="range" id="sl-peso" min="6" max="24" step="2" value="${cfg.pesoKg}" />
      </label>
      <div class="form-grid" style="margin-top:10px;margin-bottom:0;">
        <label>Meio de Transporte de Cargas (NR-11)
          <select id="sel-transp">
            <option value="manual" ${cfg.transporte === 'manual' ? 'selected' : ''}>Carregamento Manual (R$ 0)</option>
            <option value="carrinho" ${cfg.transporte === 'carrinho' ? 'selected' : ''}>Carrinho Auxiliar com Rodízios (R$ 1.250)</option>
            <option value="paleteira" ${cfg.transporte === 'paleteira' ? 'selected' : ''}>Paleteira Elétrica Pesada (R$ 4.800)</option>
          </select>
        </label>
        <label>Distância do Suprimento até a Linha: <b id="lbl-dist">${cfg.distM} m</b> (Aproximar &le; 8 m: R$ 450)
          <input type="range" id="sl-dist" min="3" max="18" step="1" value="${cfg.distM}" />
        </label>
      </div>
    </div>

    <div id="b3-ergo-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b3-ergo-ok">Homologar Readequação NR-11 / NR-17 na Planta 3D</button>
    </div>
  `, true);

  function computeErgo() {
    const alturaCm = Number(document.getElementById('sl-alt').value);
    const pesoKg = Number(document.getElementById('sl-peso').value);
    const transporte = document.getElementById('sel-transp').value;
    const distM = Number(document.getElementById('sl-dist').value);

    const zonaNeutra = alturaCm >= 75 && alturaCm <= 100;
    const altCusto = alturaCm > 40 ? 950 : 0;
    const pesoCusto = pesoKg <= 14 ? 350 : 0;
    const transpCusto = transporte === 'carrinho' ? 1250 : (transporte === 'paleteira' ? 4800 : 0);
    const distCusto = distM <= 10 ? 450 : 0;
    const custoTotal = altCusto + pesoCusto + transpCusto + distCusto;

    // Sobrecarga lombar base ~92% cai com altura neutra, peso menor e carrinho
    const distFromNeutral = Math.abs(alturaCm - 88);
    let lumbar = 30 + distFromNeutral * 0.65 + (pesoKg - 6) * 1.45;
    if (transporte === 'carrinho') lumbar -= 22;
    if (transporte === 'paleteira') lumbar -= 28;
    lumbar = Math.round(Math.max(12, Math.min(98, lumbar)));

    // Redução combinada esforço + deslocamento (baseline: alt 28, peso 22, manual, 16m)
    let reducao = 0;
    if (zonaNeutra) reducao += 18;
    else if (alturaCm >= 60) reducao += 8;
    if (pesoKg <= 12) reducao += 14;
    else if (pesoKg <= 16) reducao += 7;
    if (transporte === 'carrinho' || transporte === 'paleteira') reducao += 20;
    reducao += Math.max(0, Math.round(((16 - distM) / 13) * 15));
    reducao = Math.min(68, reducao);

    document.getElementById('lbl-alt').textContent = `${alturaCm} cm`;
    document.getElementById('lbl-peso').textContent = `${pesoKg} kg`;
    document.getElementById('lbl-dist').textContent = `${distM} m`;

    const elLum = document.getElementById('ergo-kpi-lumbar');
    elLum.textContent = `${lumbar}%`;
    elLum.className = lumbar <= 45 ? 'status-ok' : 'status-danger';

    const elRed = document.getElementById('ergo-kpi-red');
    elRed.textContent = `-${reducao}%`;
    elRed.className = reducao >= 30 ? 'status-ok' : 'status-warn';

    const elCost = document.getElementById('ergo-kpi-cost');
    elCost.textContent = `R$ ${custoTotal.toLocaleString('pt-BR')}`;
    elCost.className = custoTotal <= 3500 ? 'status-ok' : 'status-danger';

    const elZone = document.getElementById('ergo-kpi-zone');
    elZone.textContent = zonaNeutra ? 'NEUTRA ✓' : (alturaCm < 75 ? 'FLEXÃO BAIXA' : 'ACIMA OMBRO');
    elZone.className = zonaNeutra ? 'status-ok' : 'status-warn';

    // Reação 3D AO VIVO na bancada elevatória e carrinho da Ala Sul!
    state.animRegistry?.ergoCell?.applyConfig({
      alturaCm,
      temCarrinho: transporte !== 'manual'
    });

    return { alturaCm, pesoKg, transporte, distM, zonaNeutra, lumbar, reducao, custoTotal };
  }

  ['sl-alt', 'sl-peso', 'sel-transp', 'sl-dist'].forEach((id) => {
    document.getElementById(id).oninput = computeErgo;
    document.getElementById(id).onchange = computeErgo;
  });
  computeErgo();

  document.getElementById('btn-b3-ergo-ok').onclick = () => {
    const r = computeErgo();
    if (r.custoTotal > 3500) {
      registerAttempt(getSession(), 'B3_ERGO');
      document.getElementById('b3-ergo-msg').innerHTML = `<div class="ihm-alert">Orçamento estourado (R$ ${r.custoTotal.toLocaleString('pt-BR')} &gt; R$ 3.500)! Escolha soluções enxutas (ex.: Carrinho com Rodízios em vez de Paleteira Elétrica).</div>`;
      return;
    }
    if (!r.zonaNeutra || r.lumbar > 45 || r.reducao < 30) {
      registerAttempt(getSession(), 'B3_ERGO');
      document.getElementById('b3-ergo-msg').innerHTML = `<div class="ihm-alert">Ajuste os parâmetros: atinja <b>Zona Neutra (75–100 cm)</b>, <b>Sobrecarga Lombar &le; 45%</b> e <b>Redução &ge; 30%</b> dentro do teto de R$ 3.500.</div>`;
      return;
    }

    const sess = getSession();
    ensureMissionStore(sess).B3_ERGO = true;
    ensureMissionStore(sess).B3_ERGO_REDUCAO_PCT = r.reducao;
    ensureMissionStore(sess).B3_ERGO_CONFIG = r;
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    onMissionUpdated?.();
    showToast(`Célula Ergonômica NR-11/17 homologada (-${r.reducao}% esforço, R$ ${r.custoTotal})!`, 'ok');
    ihm.close();
  };
}

// =========================================================================
// 4. BLOCO 4 (KANBAN / FIFO) — SIMULADOR DE TURNO DE 8H COM RUPTURA & WIP
// =========================================================================
export function openB4KanbanShiftSimModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const prev = store.B4_KANBAN_SIM || {
    fluxo: 'lifo', gatilho: 'manual', cartoes: 2, pontoPedido: 1, cicloMilkRunMin: 35
  };

  ihm.open('Sala B4 — Simulador de Fluxo Puxado (FIFO, e-Kanban QR & Milk Run 8h)', `
    <div class="info-pill-row">
      <span class="pill">Meta: <b>0 Rupturas em 8h</b></span>
      <span class="pill">WIP Equilibrado: <b>&le; 15 caixas</b></span>
      <span class="pill">Giro FIFO (PEPS) 100%</span>
    </div>

    <div class="sim-panel">
      <div class="form-grid" style="margin-bottom:8px;">
        <label>Fluxo do Supermercado Flow Rack
          <select id="kb-fluxo">
            <option value="lifo" ${prev.fluxo === 'lifo' ? 'selected' : ''}>Entrada e Retirada pela Frente (LIFO / UEPS)</option>
            <option value="fifo" ${prev.fluxo === 'fifo' ? 'selected' : ''}>Entrada por Trás → Retirada pela Frente (FIFO / PEPS)</option>
          </select>
        </label>
        <label>Gatilho de Reposição e-Kanban
          <select id="kb-gatilho">
            <option value="manual" ${prev.gatilho === 'manual' ? 'selected' : ''}>Contagem visual no fim do turno (Manual)</option>
            <option value="qr" ${prev.gatilho === 'qr' ? 'selected' : ''}>Escanear QR Code (e-Kanban) ao iniciar/esvaziar caixa</option>
          </select>
        </label>
      </div>
      <div class="form-grid" style="margin-bottom:0;">
        <label>Cartões Kanban por Linha: <b id="lbl-kb-cards">${prev.cartoes}</b> (3 linhas = <span id="lbl-kb-wip">${prev.cartoes * 3}</span> caixas WIP)
          <input type="range" id="sl-kb-cards" min="1" max="8" step="1" value="${prev.cartoes}" />
        </label>
        <label>Ponto de Pedido (Faixa Amarela): <b id="lbl-kb-pp">${prev.pontoPedido}</b> cartões
          <input type="range" id="sl-kb-pp" min="1" max="5" step="1" value="${prev.pontoPedido}" />
        </label>
      </div>
      <label class="field-block" style="margin-top:8px;">Janela do Circuito Milk Run (A → B → C): <b id="lbl-kb-mr">${prev.cicloMilkRunMin} min</b>
        <input type="range" id="sl-kb-mr" min="10" max="40" step="5" value="${prev.cicloMilkRunMin}" />
      </label>
    </div>

    <div class="sim-panel">
      <div style="display:flex;justify-content:space-between;align-items:center;margin-bottom:6px;">
        <strong style="font-size:12.5px;color:#38bdf8;">Monitor do Turno Simulado (<span id="kb-hour">0h / 8h</span>)</strong>
        <span id="kb-status-pill" class="pill">Configure os parâmetros e simule</span>
      </div>
      ${['Linha A', 'Linha B (Pico)', 'Linha C'].map((nm, i) => `
        <div style="margin-top:6px;">
          <div style="display:flex;justify-content:space-between;font-size:11.5px;">
            <span>${nm}</span><span id="kb-ln-txt-${i}">Aguardando...</span>
          </div>
          <div class="meter-bar-bg"><div class="meter-bar-fill" id="kb-ln-bar-${i}" style="width:0%;background:#38bdf8;"></div></div>
        </div>
      `).join('')}
    </div>

    <div id="b4-kb-msg"></div>
    <div class="ihm-actions space-between">
      <button class="btn-secondary" id="btn-kb-csv" ${store.B4_KANBAN ? '' : 'disabled'}>Exportar CSV Fluxo & SMED (B4)</button>
      <button class="btn-primary" id="btn-kb-sim">▶ Simular Turno Acelerado (8h)</button>
    </div>
  `, true);

  const syncSliders = () => {
    const cards = Number(document.getElementById('sl-kb-cards').value);
    const pp = Number(document.getElementById('sl-kb-pp').value);
    const mr = Number(document.getElementById('sl-kb-mr').value);
    document.getElementById('lbl-kb-cards').textContent = String(cards);
    document.getElementById('lbl-kb-wip').textContent = String(cards * 3);
    document.getElementById('lbl-kb-pp').textContent = String(pp);
    document.getElementById('lbl-kb-mr').textContent = `${mr} min`;
  };
  ['sl-kb-cards', 'sl-kb-pp', 'sl-kb-mr'].forEach((id) => {
    document.getElementById(id).oninput = syncSliders;
  });

  document.getElementById('btn-kb-csv').onclick = () => {
    exportFluxoSmedCSV(getSession());
    showToast('CSV Estatístico Fluxo & SMED (B4) baixado!', 'ok');
  };

  let running = false;
  document.getElementById('btn-kb-sim').onclick = () => {
    if (running) return;
    running = true;
    const btn = document.getElementById('btn-kb-sim');
    btn.disabled = true;

    const fluxo = document.getElementById('kb-fluxo').value;
    const gatilho = document.getElementById('kb-gatilho').value;
    const cartoes = Number(document.getElementById('sl-kb-cards').value);
    const pontoPedido = Number(document.getElementById('sl-kb-pp').value);
    const cicloMilkRunMin = Number(document.getElementById('sl-kb-mr').value);
    const wipTotal = cartoes * 3;

    // Modelo dinâmico: cada linha consome conforme demanda e ciclo do Milk Run
    const consumosHora = [1.8, 2.3, 1.9];
    const stocks = [cartoes, cartoes, cartoes];
    let rupturas = 0;
    let hora = 0;

    const timer = setInterval(() => {
      hora++;
      const hrEl = document.getElementById('kb-hour');
      if (!hrEl) { clearInterval(timer); return; }
      hrEl.textContent = `${hora}h / 8h`;

      for (let i = 0; i < 3; i++) {
        const demandTick = consumosHora[i] * (cicloMilkRunMin / 20);
        stocks[i] = Math.max(0, stocks[i] - demandTick);

        // Reposição do Milk Run depende de gatilho QR + ponto de pedido + ciclo rápido
        let reposto = 0;
        if (gatilho === 'qr' && stocks[i] <= pontoPedido) {
          reposto = cicloMilkRunMin <= 20 ? Math.min(cartoes - stocks[i], 2.6) : Math.min(cartoes - stocks[i], 1.1);
        } else if (gatilho === 'manual' && hora % 4 === 0) {
          reposto = 1.0;
        }
        stocks[i] = Math.min(cartoes, stocks[i] + reposto);

        const isRuptura = stocks[i] < 0.35;
        if (isRuptura) rupturas++;

        const pct = Math.min(100, Math.round((stocks[i] / Math.max(1, cartoes)) * 100));
        const bar = document.getElementById(`kb-ln-bar-${i}`);
        const txt = document.getElementById(`kb-ln-txt-${i}`);
        if (bar) {
          bar.style.width = `${Math.max(6, pct)}%`;
          bar.style.background = isRuptura ? '#ef4444' : (stocks[i] <= pontoPedido ? '#f59e0b' : '#22c55e');
        }
        if (txt) {
          txt.textContent = isRuptura
            ? 'ANDON VERMELHO — RUPTURA!'
            : `${stocks[i].toFixed(1).replace('.', ',')} cx (${stocks[i] <= pontoPedido ? 'Faixa Amarela · Pedir' : 'Verde · OK'})`;
        }
      }

      const stPill = document.getElementById('kb-status-pill');
      if (stPill) stPill.textContent = `Rupturas: ${rupturas} · WIP: ${wipTotal} cx`;

      if (hora >= 8) {
        clearInterval(timer);
        running = false;
        const b = document.getElementById('btn-kb-sim');
        if (b) b.disabled = false;

        const sess = getSession();
        ensureMissionStore(sess).B4_KANBAN_SIM = {
          fluxo, gatilho, cartoes, pontoPedido, cicloMilkRunMin, rupturas, wipTotal
        };

        const issues = [];
        if (fluxo !== 'fifo') issues.push('Flow Rack em LIFO retém lotes antigos no fundo (configure FIFO: trás → frente).');
        if (gatilho !== 'qr') issues.push('Sem e-Kanban QR Code o sinal de reposição chega tarde demais.');
        if (rupturas > 0) issues.push(`Ocorreram ${rupturas} ruptura(s) (Andon Vermelho)! Ajuste cartões (3–5), ponto de pedido (>= 2) e ciclo Milk Run (<= 20 min).`);
        if (pontoPedido >= cartoes) issues.push('O Ponto de Pedido precisa ser menor que o total de cartões Kanban.');
        if (wipTotal > 15) issues.push(`Superestoque (WIP = ${wipTotal} caixas > 15)! Reduza cartões para no máximo 5 por linha.`);

        const msgEl = document.getElementById('b4-kb-msg');
        if (!msgEl) return;

        if (issues.length > 0) {
          registerAttempt(sess, 'B4_KANBAN');
          msgEl.innerHTML = `<div class="ihm-alert">${issues.join('<br/>')}</div>`;
        } else {
          ensureMissionStore(sess).B4_KANBAN = true;
          evaluateCriteria(sess, getCenario?.());
          saveToLocalStorage(sess);
          onMissionUpdated?.();
          document.getElementById('btn-kb-csv').disabled = false;
          msgEl.innerHTML = `<div class="ava-card"><h4>Circuito Puxado 8h Aprovado (0 Rupturas · WIP ${wipTotal} cx · FIFO 100%)!</h4><p>Agora siga para o <b>Carrinho Milk Run & SMED</b> para otimizar o setup de 150 s da Linha B e exportar o CSV B4.</p></div>`;
          showToast('B4_KANBAN: Simulação 8h validada sem rupturas nem superestoque!', 'ok');
        }
      }
    }, 170);
  };
}

// =========================================================================
// 5. BLOCO 4 (SMED + MILK RUN) — OTIMIZADOR DAS 6 ETAPAS (150s -> <= 55s)
// =========================================================================
const SMED_STAGES = [
  { id: 'st1', nome: '1. Buscar gabarito e chaves no almoxarifado', antesSeg: 35, canExternal: true, fastSeg: 20 },
  { id: 'st2', nome: '2. Conferir OP-2026-408 e separar fixadores do lote', antesSeg: 25, canExternal: true, fastSeg: 15 },
  { id: 'st3', nome: '3. Soltar 8 parafusos longos do gabarito na Linha B', antesSeg: 30, canExternal: false, fastSeg: 10 },
  { id: 'st4', nome: '4. Posicionar e travar novo gabarito na esteira', antesSeg: 25, canExternal: false, fastSeg: 12 },
  { id: 'st5', nome: '5. Pré-ajustar calibrador e Golden Sample ao lado da linha', antesSeg: 20, canExternal: true, fastSeg: 12 },
  { id: 'st6', nome: '6. Teste da 1ª peça e liberação de qualidade', antesSeg: 15, canExternal: false, fastSeg: 10 }
];

export function openB4SmedOptimizerModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const prevMap = {};
  (store.B4_SMED_DETALHE?.etapas || []).forEach((e) => { prevMap[e.id] = e.modo; });
  const prevMilk = store.B4_SMED_DETALHE?.milkRunModo || 'avulso';

  ihm.open('Sala B4 — Otimizador SMED (Linha B: 150 s → ≤ 55 s) & Milk Run', `
    <div class="info-pill-row">
      <span class="pill">Setup Atual Linha B: <b>150 s</b></span>
      <span class="pill">Meta SMED: <b>&le; 55 s (-63%+)</b></span>
      <span class="pill">Respeitar NR-12 (Etapas físicas não viram Externo!)</span>
    </div>

    <div class="sim-panel">
      <div style="display:flex;justify-content:space-between;align-items:center;">
        <strong style="font-size:13px;">Tempo de Máquina Parada (Setup Interno): <span id="smed-total-txt" class="status-warn">150 s</span></strong>
        <span id="smed-red-pill" class="pill">Redução: 0%</span>
      </div>
      <div class="meter-bar-bg"><div class="meter-bar-fill" id="smed-bar" style="width:100%;background:#ef4444;"></div></div>

      <div style="margin-top:12px;">
        ${SMED_STAGES.map((et) => {
          const sel = prevMap[et.id] || 'interno_atual';
          return `
            <div class="smed-row">
              <div><strong style="font-size:12px;">${et.nome}</strong></div>
              <div style="text-align:center;"><span class="pill" id="smed-t-${et.id}">${et.antesSeg} s</span></div>
              <select id="smed-sel-${et.id}" style="padding:5px 7px;font-size:11.5px;">
                <option value="interno_atual" ${sel === 'interno_atual' ? 'selected' : ''}>Manter Interno Atual (${et.antesSeg} s)</option>
                <option value="externo" ${sel === 'externo' ? 'selected' : ''}>Converter p/ Externo — Máquina Rodando (0 s)</option>
                <option value="engate_rapido" ${sel === 'engate_rapido' ? 'selected' : ''}>Otimizar Interno / Engate Rápido (${et.fastSeg} s)</option>
              </select>
            </div>
          `;
        }).join('')}
      </div>

      <label class="field-block" style="margin-top:12px;">Padrão da Rota Milk Run (Abastecimento Linhas A → B → C)
        <select id="smed-milkrun">
          <option value="avulso" ${prevMilk === 'avulso' ? 'selected' : ''}>Viagens avulsas sob grito do operador</option>
          <option value="ciclico" ${prevMilk === 'ciclico' ? 'selected' : ''}>Rota cíclica fixa: entrega caixas cheias e recolhe KLT vazias na mesma viagem</option>
        </select>
      </label>
    </div>

    <div id="b4-ms-msg"></div>
    <div class="ihm-actions space-between">
      <button class="btn-secondary" id="btn-smed-csv" ${store.B4_MILKRUN_SMED ? '' : 'disabled'}>Exportar CSV Fluxo & SMED (B4)</button>
      <button class="btn-success" id="btn-b4-ms-ok">Homologar Setup SMED e Rota Milk Run</button>
    </div>
  `, true);

  function evaluateSmed() {
    let totalDepois = 0;
    let nr12Violation = null;
    const etapas = [];

    SMED_STAGES.forEach((et) => {
      const modo = document.getElementById(`smed-sel-${et.id}`).value;
      let seg = et.antesSeg;
      if (modo === 'externo') {
        if (!et.canExternal) {
          nr12Violation = `VIOLAÇÃO NR-12 na etapa "${et.nome}": impossível executar com a esteira em movimento! Use Engate Rápido / Otimização Interna.`;
          seg = et.antesSeg;
        } else {
          seg = 0;
        }
      } else if (modo === 'engate_rapido') {
        seg = et.fastSeg;
      }
      totalDepois += seg;
      const badge = document.getElementById(`smed-t-${et.id}`);
      if (badge) {
        badge.textContent = `${seg} s`;
        badge.style.color = seg === 0 ? '#4ade80' : (seg < et.antesSeg ? '#38bdf8' : '#cbd5e1');
      }
      etapas.push({ id: et.id, nome: et.nome, antesSeg: et.antesSeg, depoisSeg: seg, modo });
    });

    const reducaoPct = ((150 - totalDepois) / 150) * 100;
    const totEl = document.getElementById('smed-total-txt');
    totEl.textContent = `${totalDepois} s`;
    totEl.className = totalDepois <= 55 && !nr12Violation ? 'status-ok' : 'status-warn';
    document.getElementById('smed-red-pill').textContent = `Redução: -${reducaoPct.toFixed(0)}%`;

    const bar = document.getElementById('smed-bar');
    bar.style.width = `${Math.max(8, Math.round((totalDepois / 150) * 100))}%`;
    bar.style.background = nr12Violation ? '#ef4444' : (totalDepois <= 55 ? '#22c55e' : '#f59e0b');

    if (nr12Violation) {
      document.getElementById('b4-ms-msg').innerHTML = `<div class="ihm-alert">${nr12Violation}</div>`;
    } else {
      document.getElementById('b4-ms-msg').innerHTML = '';
    }

    return { antesSeg: 150, depoisSeg: totalDepois, reducaoPct, nr12Violation, etapas };
  }

  SMED_STAGES.forEach((et) => {
    document.getElementById(`smed-sel-${et.id}`).onchange = evaluateSmed;
  });
  evaluateSmed();

  document.getElementById('btn-smed-csv').onclick = () => {
    exportFluxoSmedCSV(getSession());
    showToast('CSV Estatístico Fluxo & SMED (B4) baixado!', 'ok');
  };

  document.getElementById('btn-b4-ms-ok').onclick = () => {
    const res = evaluateSmed();
    const milkRunModo = document.getElementById('smed-milkrun').value;

    if (res.nr12Violation) {
      registerAttempt(getSession(), 'B4_MILKRUN_SMED');
      return;
    }
    if (res.depoisSeg > 55) {
      registerAttempt(getSession(), 'B4_MILKRUN_SMED');
      document.getElementById('b4-ms-msg').innerHTML = `<div class="ihm-alert">Setup ainda em <b>${res.depoisSeg} s</b> (meta &le; 55 s). Converta preparações fora da máquina para <b>Externo (0 s)</b> e aplique <b>Engate Rápido</b> no aperto do gabarito.</div>`;
      return;
    }
    if (milkRunModo !== 'ciclico') {
      registerAttempt(getSession(), 'B4_MILKRUN_SMED');
      document.getElementById('b4-ms-msg').innerHTML = `<div class="ihm-alert">Configure o Milk Run como rota cíclica fixa (entrega cheios + coleta vazios).</div>`;
      return;
    }

    const sess = getSession();
    ensureMissionStore(sess).B4_MILKRUN_SMED = true;
    ensureMissionStore(sess).B4_SMED_DETALHE = { ...res, milkRunModo };
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    onMissionUpdated?.();

    document.getElementById('btn-smed-csv').disabled = false;
    document.getElementById('b4-ms-msg').innerHTML = `<div class="ava-card"><h4>SMED Homologado (150 s → ${res.depoisSeg} s · -${res.reducaoPct.toFixed(0)}%)!</h4><p>Baixe agora o <b>CSV Fluxo & SMED (B4)</b> para anexar nos Templates T12/T13 do AVA.</p></div>`;
    showToast(`SMED Linha B reduzido de 150s para ${res.depoisSeg}s (-${res.reducaoPct.toFixed(0)}%)!`, 'ok');
  };
}

// =========================================================================
// 6. BLOCO 4 (CONAMA 275 / NR-25) — TRIAGEM DE 6 RESÍDUOS COM ARMADILHAS
// =========================================================================
const WASTE_ITEMS = [
  { id: 'w1', nome: 'Caixas de papelão seco (recebimento)', exp: 'azul', dica: 'Papelão limpo e seco → Azul (Papel).' },
  { id: 'w2', nome: 'Aparas limpas de suporte polímero PA66', exp: 'vermelho', dica: 'Plástico limpo sem óleo → Vermelho (Plástico).' },
  { id: 'w3', nome: 'Parafusos M8 refugados (sucata aço)', exp: 'amarelo', dica: 'Sucata metálica limpa → Amarelo (Metal).' },
  { id: 'w4', nome: 'Frasco de vidro de amostra quebrado', exp: 'verde', dica: 'Vidro → Verde (com proteção corte).' },
  { id: 'w5', nome: 'Embalagem plástica SUJA de óleo + estopa solvente', exp: 'laranja', dica: 'ARMADILHA CONTAMINAÇÃO: plástico com óleo vira Classe I (NR-25) → Laranja!' },
  { id: 'w6', nome: 'Caixas KLT azuis e paletes PBR retornáveis', exp: 'reversa', dica: 'Não é descarte! → Logística Reversa (higienização e retorno ao ciclo).' }
];

export function openB4ConamaTriageModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const done = !!store.B4_RESIDUOS;

  ihm.open('Ala Leste (S6B) — Central CONAMA 275, NR-25 & Logística Reversa', `
    <div class="info-pill-row">
      <span class="pill">CONAMA 275</span>
      <span class="pill">NR-25 (Classe I Perigosos)</span>
      <span class="pill">Atenção a contaminação cruzada!</span>
    </div>

    <div class="sim-grid-2">
      ${WASTE_ITEMS.map((w, i) => `
        <div class="lot-card" id="w-card-${i}">
          <strong style="font-size:12.5px;">${w.nome}</strong>
          <select id="w-sel-${i}">
            <option value="">Selecione o contentor / destino...</option>
            <option value="azul" ${done && w.exp === 'azul' ? 'selected' : ''}>Azul — Papel / Papelão limpo</option>
            <option value="vermelho" ${done && w.exp === 'vermelho' ? 'selected' : ''}>Vermelho — Plástico limpo reciclável</option>
            <option value="amarelo" ${done && w.exp === 'amarelo' ? 'selected' : ''}>Amarelo — Metal / Sucata</option>
            <option value="verde" ${done && w.exp === 'verde' ? 'selected' : ''}>Verde — Vidro</option>
            <option value="laranja" ${done && w.exp === 'laranja' ? 'selected' : ''}>Laranja — Resíduo Perigoso Classe I (NR-25)</option>
            <option value="reversa" ${done && w.exp === 'reversa' ? 'selected' : ''}>Baia Logística Reversa (Retornável KLT/Palete)</option>
          </select>
        </div>
      `).join('')}
    </div>

    <div id="b4-res-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b4-res-ok">Validar Triagem (6/6 sem Contaminação Cruzada)</button>
    </div>
  `, true);

  document.getElementById('btn-b4-res-ok').onclick = () => {
    let acertos = 0;
    const erros = [];
    WASTE_ITEMS.forEach((w, i) => {
      const val = document.getElementById(`w-sel-${i}`).value;
      const ok = val === w.exp;
      if (ok) acertos++;
      else erros.push(w.dica);
      const card = document.getElementById(`w-card-${i}`);
      card.classList.toggle('ok', ok);
      card.classList.toggle('err', !ok);
    });

    if (acertos < WASTE_ITEMS.length) {
      registerAttempt(getSession(), 'B4_RESIDUOS');
      document.getElementById('b4-res-msg').innerHTML = `<div class="ihm-alert"><b>Triagem ${acertos}/6:</b> Atenção à contaminação cruzada!<br/>${erros.slice(0, 2).join('<br/>')}</div>`;
      return;
    }

    const sess = getSession();
    ensureMissionStore(sess).B4_RESIDUOS = true;
    evaluateCriteria(sess, getCenario?.());
    saveToLocalStorage(sess);
    onMissionUpdated?.();
    showToast('Central CONAMA 275 / NR-25 e Logística Reversa validadas (6/6)!', 'ok');
    ihm.close();
  };
}

// =========================================================================
// 7. BLOCO 5 (SMART 4.0) — SENSORES, REGRAS CLP (SE/ENTÃO) & 3 CICLOS PDCA
// =========================================================================
export function openB5Smart40ClpModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const done = !!store.B5_SMART40;

  ihm.open('Ala Sul (S5C) — Lab Smart 4.0: Sensores, Lógica CLP & Andon 4.0', `
    <div class="info-pill-row">
      <span class="pill">Indústria 4.0 · IoT</span>
      <span class="pill">3 Sensores + 3 Regras CLP</span>
      <span class="pill">Atualiza Painel Andon 4.0 3D</span>
    </div>

    <div class="sim-panel">
      <strong style="font-size:12.5px;color:#38bdf8;">Etapa 1 · Alocar Sensores nos 3 Pontos da Planta</strong>
      <div class="form-grid" style="margin-top:8px;margin-bottom:0;">
        <label>P1 · Contar peças metálicas (Aço) na Linha A
          <select id="s4-p1">
            <option value="">Selecione...</option>
            <option value="indutivo" ${done ? 'selected' : ''}>Sensor Indutivo (campo eletromagnético p/ metais)</option>
            <option value="termico">Termômetro de bulbo</option>
            <option value="optico">Sensor Óptico comum (desvia com pó metálico)</option>
          </select>
        </label>
        <label>P2 · Detectar caixa plástica KLT no Flow Rack B4
          <select id="s4-p2">
            <option value="">Selecione...</option>
            <option value="optico" ${done ? 'selected' : ''}>Sensor Óptico / Fotoelétrico (detecta caixa plástica)</option>
            <option value="indutivo">Sensor Indutivo (só detecta metal!)</option>
          </select>
        </label>
      </div>
      <label class="field-block" style="margin-top:8px;">P3 · Monitorar nível de polímero granulado no reservatório
        <select id="s4-p3">
          <option value="">Selecione...</option>
          <option value="capacitivo" ${done ? 'selected' : ''}>Sensor Capacitivo (detecta sólidos/líquidos não metálicos)</option>
          <option value="indutivo">Sensor Indutivo</option>
        </select>
      </label>
    </div>

    <div class="sim-panel">
      <strong style="font-size:12.5px;color:#38bdf8;">Etapa 2 · Programar Regras CLP (SE Entrada → ENTÃO Saída Andon)</strong>
      <label class="field-block" style="margin-top:8px;">Regra 1 · SE Sensor Indutivo P1 contar 0 peças por 45 s:
        <select id="s4-r1">
          <option value="">Selecione ação do CLP...</option>
          <option value="andon_amarelo" ${done ? 'selected' : ''}>ENTÃO acionar Andon Amarelo (Alerta) e registrar microparada no Painel 4.0</option>
          <option value="ignorar">ENTÃO ignorar e anotar no papel no final do mês</option>
        </select>
      </label>
      <label class="field-block" style="margin-top:8px;">Regra 2 · SE Sensor Óptico P2 detectar ausência de caixa KLT no Flow Rack:
        <select id="s4-r2">
          <option value="">Selecione ação do CLP...</option>
          <option value="ekanban" ${done ? 'selected' : ''}>ENTÃO disparar gatilho e-Kanban para a próxima janela do Milk Run</option>
          <option value="dobrar">ENTÃO empurrar o dobro de caixas sem limite de WIP</option>
        </select>
      </label>
      <label class="field-block" style="margin-top:8px;">Regra 3 · SE Botão de Emergência NR-12 ou Andon Vermelho for acionado:
        <select id="s4-r3">
          <option value="">Selecione ação do CLP...</option>
          <option value="parar_seguro" ${done ? 'selected' : ''}>ENTÃO interromper motorização da esteira imediatamente e acionar suporte</option>
          <option value="continuar">ENTÃO manter a esteira girando para não perder meta</option>
        </select>
      </label>
    </div>

    <div class="kpi-grid" style="margin-top:10px;">
      <div class="kpi-box"><small>CICLO PDCA 1</small><strong id="pdca-1">${done ? 'PLAN/DO ✓' : 'PENDENTE'}</strong></div>
      <div class="kpi-box"><small>CICLO PDCA 2</small><strong id="pdca-2">${done ? 'CHECK ✓' : 'PENDENTE'}</strong></div>
      <div class="kpi-box"><small>CICLO PDCA 3</small><strong id="pdca-3">${done ? 'ACT · ESTÁVEL ✓' : 'PENDENTE'}</strong></div>
    </div>

    <div id="b5-s4-msg"></div>
    <div class="ihm-actions">
      <button class="btn-primary" id="btn-b5-s4-ok">▶ Executar 3 Ciclos PDCA & Conectar CLP ao Andon 4.0</button>
    </div>
  `, true);

  document.getElementById('btn-b5-s4-ok').onclick = () => {
    const ok = document.getElementById('s4-p1').value === 'indutivo' &&
               document.getElementById('s4-p2').value === 'optico' &&
               document.getElementById('s4-p3').value === 'capacitivo' &&
               document.getElementById('s4-r1').value === 'andon_amarelo' &&
               document.getElementById('s4-r2').value === 'ekanban' &&
               document.getElementById('s4-r3').value === 'parar_seguro';
    if (!ok) {
      registerAttempt(getSession(), 'B5_SMART40');
      document.getElementById('b5-s4-msg').innerHTML = `<div class="ihm-alert">Erro de lógica CLP/Sensores: lembre-se que Indutivo detecta metal, Óptico detecta caixas plásticas KLT, Capacitivo detecta polímero granulado e o Andon Vermelho exige parada segura NR-12.</div>`;
      return;
    }

    const btn = document.getElementById('btn-b5-s4-ok');
    btn.disabled = true;
    const labels = ['PLAN/DO ✓', 'CHECK ✓', 'ACT · ESTÁVEL ✓'];
    let step = 0;
    const t = setInterval(() => {
      const box = document.getElementById(`pdca-${step + 1}`);
      if (!box) { clearInterval(t); return; }
      box.textContent = labels[step];
      box.className = 'status-ok';
      step++;
      if (step >= 3) {
        clearInterval(t);
        const sess = getSession();
        ensureMissionStore(sess).B5_SMART40 = true;
        ensureMissionStore(sess).B5_SMART40_REGRAS = { p1: 'indutivo', p2: 'optico', p3: 'capacitivo', pdcaCiclos: 3 };
        evaluateCriteria(sess, getCenario?.());
        saveToLocalStorage(sess);
        onMissionUpdated?.();
        showToast('Smart 4.0 ativo! Sensores verdes na bancada e Painel Andon 4.0 3D conectado!', 'ok');
        ihm.close();
      }
    }, 320);
  };
}

// =========================================================================
// 8. SETOR 5A (ALA OESTE) — BLOQUEIO & ETIQUETAGEM LOTO (NR-10 / NR-12)
// =========================================================================
const LOTO_ACTIONS = [
  { order: 2, id: 'loto-sec', titulo: 'Abrir Chave Seccionadora Geral', sub: 'Cortar alimentação principal no quadro elétrico' },
  { order: 4, id: 'loto-test', titulo: 'Testar Ausência de Tensão (Energia Zero)', sub: 'Confirmar com instrumento + tentativa segura de partida' },
  { order: 1, id: 'loto-load', titulo: 'Desligar Carga na IHM / Botão Parada', sub: 'Parar motores das linhas antes de abrir seccionadora' },
  { order: 3, id: 'loto-lock', titulo: 'Aplicar Cadeado Individual + Etiqueta LOTO', sub: 'Travar seccionadora aberta com identificação do responsável' }
];

export function openB5LotoMaintenanceModal({ ihm, getSession, getCenario, showToast, onMissionUpdated }) {
  const s = getSession();
  const store = ensureMissionStore(s);
  const alreadyLocked = !!store.B5_LOTO;

  ihm.open('Ala Oeste (S5A) — Painel Elétrico: Procedimento LOTO (NR-10 / NR-12)', `
    <div class="info-pill-row">
      <span class="pill">NR-10 · NR-12</span>
      <span class="pill">Lockout / Tagout</span>
      <span class="pill">Clique nos 4 comandos na ORDEM SEGURA (1 → 4)</span>
    </div>

    <div class="kpi-grid" style="margin-top:10px;">
      <div class="kpi-box"><small>PROGRESSO LOTO</small><strong id="loto-prog" class="${alreadyLocked ? 'status-ok' : 'status-warn'}">${alreadyLocked ? '4 / 4 — ENERGIA ZERO ✓' : '0 / 4 — ENERGIZADO'}</strong></div>
      <div class="kpi-box"><small>CADEADO 3D NO PAINEL</small><strong id="loto-3d" class="${alreadyLocked ? 'status-ok' : 'status-danger'}">${alreadyLocked ? 'TRAVADO ✓' : 'ABERTO (PERIGO)'}</strong></div>
    </div>

    <div class="loto-step-grid">
      ${LOTO_ACTIONS.map((a) => `
        <button type="button" class="loto-step-btn ${alreadyLocked ? 'done' : ''}" id="${a.id}" data-order="${a.order}">
          <strong>${a.titulo}</strong>
          <small style="color:#94a3b8;font-weight:500;margin-top:3px;">${a.sub}</small>
        </button>
      `).join('')}
    </div>

    <div id="loto-msg"></div>
    <div class="ihm-actions">
      <button class="btn-secondary" id="btn-loto-reset">Reiniciar Sequência</button>
      <button class="btn-primary" id="btn-loto-close">Voltar à Planta</button>
    </div>
  `, true);

  let nextExpected = alreadyLocked ? 5 : 1;

  function resetSequence() {
    nextExpected = 1;
    LOTO_ACTIONS.forEach((a) => {
      const b = document.getElementById(a.id);
      if (b) b.className = 'loto-step-btn';
    });
    document.getElementById('loto-prog').textContent = '0 / 4 — ENERGIZADO';
    document.getElementById('loto-prog').className = 'status-warn';
    document.getElementById('loto-msg').innerHTML = '';
  }

  LOTO_ACTIONS.forEach((a) => {
    const btn = document.getElementById(a.id);
    if (!btn) return;
    btn.onclick = () => {
      if (nextExpected > 4) return;
      if (a.order === nextExpected) {
        btn.className = 'loto-step-btn done';
        nextExpected++;
        const doneN = nextExpected - 1;
        const progEl = document.getElementById('loto-prog');
        if (doneN < 4) {
          progEl.textContent = `${doneN} / 4 — EM BLOQUEIO`;
          document.getElementById('loto-msg').innerHTML = `<div class="ihm-info">Etapa ${doneN}/4 executada corretamente! Prossiga para o passo ${doneN + 1}.</div>`;
        } else {
          progEl.textContent = '4 / 4 — ENERGIA ZERO ✓';
          progEl.className = 'status-ok';
          const s3d = document.getElementById('loto-3d');
          s3d.textContent = 'TRAVADO ✓';
          s3d.className = 'status-ok';

          const sess = getSession();
          ensureMissionStore(sess).B5_LOTO = true;
          evaluateCriteria(sess, getCenario?.());
          saveToLocalStorage(sess);
          onMissionUpdated?.();
          document.getElementById('loto-msg').innerHTML = `<div class="ava-card"><h4>Bloqueio LOTO Concluído (Energia Zero Verificada)!</h4><p>Cadeado amarelo e sinalização verde aplicados no Painel Elétrico 3D da Ala Oeste.</p></div>`;
          showToast('LOTO NR-10/NR-12 validado! Painel bloqueado em Energia Zero.', 'ok');
        }
      } else {
        btn.className = 'loto-step-btn wrong';
        registerAttempt(getSession(), 'B5_LOTO');
        document.getElementById('loto-msg').innerHTML = `<div class="ihm-alert"><b>SEQUÊNCIA INSEGURA (NR-10/NR-12)!</b> Ordem obrigatória: 1º Desligar carga → 2º Abrir seccionadora → 3º Aplicar Cadeado + Etiqueta → 4º Testar ausência de tensão.</div>`;
        setTimeout(() => btn.classList.remove('wrong'), 700);
      }
    };
  });

  document.getElementById('btn-loto-reset').onclick = resetSequence;
  document.getElementById('btn-loto-close').onclick = () => ihm.close();
}
