import { saveToLocalStorage } from './dataEngine.js';
import { createInteractPad } from './sceneBuilder.js';

const activeMissionPads = [];

function ensureMissionStore(session) {
  if (!session.missoesBlocos || typeof session.missoesBlocos !== 'object') {
    session.missoesBlocos = {};
  }
  return session.missoesBlocos;
}

function openB2ConfModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B2_CONF_OP;

  ihm.open('Sala B2 — Conferência Documental (OP x Etiqueta/Lote)', `
    <div class="info-pill-row">
      <span class="pill">OP-2026-408</span>
      <span class="pill">Item: CJ-410 · Rev. 03</span>
      <span class="pill">Lote: L-882 · 120 un</span>
    </div>
    <p style="margin-top:10px;">Confronte os 3 contêineres recebidos com a <b>Ordem de Produção</b> acima e marque <b>apenas os contêineres que devem ser BLOQUEADOS</b> antes de abastecer a Linha B:</p>
    <table class="ihm-table" style="margin-top:8px;">
      <thead><tr><th>Contêiner</th><th>Código</th><th>Revisão</th><th>Lote / Etiqueta</th><th>Qtd</th></tr></thead>
      <tbody>
        <tr><td><b>Contêiner A</b></td><td>CJ-410</td><td>Rev. 03</td><td>L-882 (Íntegra)</td><td>120 un</td></tr>
        <tr><td><b>Contêiner B</b></td><td>CJ-410</td><td>Rev. 02</td><td>L-882 (Divergente)</td><td>120 un</td></tr>
        <tr><td><b>Contêiner C</b></td><td>CJ-410</td><td>—</td><td>Sem etiqueta de lote</td><td>120 un</td></tr>
      </tbody>
    </table>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="b2-blk-a"> Bloquear Contêiner A</label>
      <label class="ihm-item"><input type="checkbox" id="b2-blk-b" ${done ? 'checked' : ''}> Bloquear Contêiner B (revisão divergente da OP)</label>
      <label class="ihm-item"><input type="checkbox" id="b2-blk-c" ${done ? 'checked' : ''}> Bloquear Contêiner C (sem rastreabilidade de lote)</label>
    </div>
    <label class="field-block" style="margin-top:10px;">Classificação logística do lote liberado (Contêiner A):
      <select id="b2-mat-class">
        <option value="">Selecione a classificação...</option>
        <option value="wip" ${done ? 'selected' : ''}>Componente / Material em Processo (WIP) para montagem</option>
        <option value="pa">Produto Acabado pronto para expedição</option>
        <option value="residuo">Resíduo Industrial Classe I (NR-25)</option>
      </select>
    </label>
    <div id="b2-conf-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b2-conf-ok">${done ? 'Conferência Validada ✓ (Revalidar)' : 'Validar Conferência e Bloquear Divergentes'}</button>
    </div>
  `, true);

  document.getElementById('btn-b2-conf-ok').onclick = () => {
    const a = document.getElementById('b2-blk-a').checked;
    const b = document.getElementById('b2-blk-b').checked;
    const c = document.getElementById('b2-blk-c').checked;
    const cls = document.getElementById('b2-mat-class').value;

    if (a || !b || !c) {
      document.getElementById('b2-conf-msg').innerHTML = `<div class="ihm-alert">Verifique a OP: o Contêiner A está 100% conforme (liberar), enquanto B (revisão errada) e C (sem etiqueta) devem ser bloqueados.</div>`;
      return;
    }
    if (cls !== 'wip') {
      document.getElementById('b2-conf-msg').innerHTML = `<div class="ihm-alert">Classificação incorreta: os subconjuntos CJ-410 ainda passarão pela Linha B (Material em Processo / Componente).</div>`;
      return;
    }

    const s = getSession();
    ensureMissionStore(s).B2_CONF_OP = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B2_CONF: Contêineres B e C bloqueados! Agora valide o protocolo na Baia de Quarentena.', 'ok');
    ihm.close();
  };
}

function openB2QuarantineModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B2_CONF_QUAR;

  ihm.open('Sala B2 — Baia de Quarentena (Produto Não Conforme)', `
    <p>Selecione as <b>2 ações obrigatórias</b> para isolar os contêineres bloqueados na área de Quarentena e impedir retorno acidental à linha:</p>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="q-tag" ${done ? 'checked' : ''}> Aplicar Etiqueta Vermelha com motivo do bloqueio, data e lote</label>
      <label class="ihm-item"><input type="checkbox" id="q-seg" ${done ? 'checked' : ''}> Segregar fisicamente na Baia de Quarentena até análise da Qualidade</label>
      <label class="ihm-item"><input type="checkbox" id="q-bad"> Misturar no corredor da Linha B para economizar espaço</label>
    </div>
    <div id="b2-quar-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b2-quar-ok">${done ? 'Quarentena Validada ✓' : 'Confirmar Segregação em Quarentena'}</button>
    </div>
  `, true);

  document.getElementById('btn-b2-quar-ok').onclick = () => {
    const ok = document.getElementById('q-tag').checked && document.getElementById('q-seg').checked;
    const bad = document.getElementById('q-bad').checked;
    if (!ok || bad) {
      document.getElementById('b2-quar-msg').innerHTML = `<div class="ihm-alert">Protocolo PNC incompleto: identifique com Etiqueta Vermelha e mantenha fisicamente segregado na Quarentena.</div>`;
      return;
    }
    const s = getSession();
    ensureMissionStore(s).B2_CONF_QUAR = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B2_CONF concluído: Rastreabilidade OP e Quarentena validadas com sucesso!', 'ok');
    ihm.close();
  };
}

function openB2PokaYokeModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B2_POKAYOKE;

  ihm.open('Sala B2 — Bancada de Inspeção Visual & Poka-Yoke', `
    <div class="info-pill-row">
      <span class="pill">Causa Raiz CSI (ENC 07)</span>
      <span class="pill">Jidoka · Zero Defeito</span>
    </div>
    <p style="margin-top:10px;">Para eliminar definitivamente a montagem invertida e a mistura de peças na Linha B, selecione a combinação de <b>Poka-Yoke de Controle</b> e <b>Gestão Visual</b> na bancada:</p>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="pk-pin" ${done ? 'checked' : ''}> Gabarito com pino-guia assimétrico (Poka-Yoke de Controle que impede encaixe invertido)</label>
      <label class="ihm-item"><input type="checkbox" id="pk-vis" ${done ? 'checked' : ''}> Amostra-Padrão (Golden Sample) + caixas KLT Verde (OK) e Vermelha (NOK)</label>
      <label class="ihm-item"><input type="checkbox" id="pk-bad1"> Apenas fixar cartaz "Tenha mais atenção" sem alterar o dispositivo</label>
      <label class="ihm-item"><input type="checkbox" id="pk-bad2"> Desligar a iluminação da bancada de inspeção para economizar energia</label>
    </div>
    <div id="b2-pk-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b2-pk-ok">${done ? 'Poka-Yoke Validado ✓' : 'Ativar Poka-Yoke e Gestão Visual'}</button>
    </div>
  `, true);

  document.getElementById('btn-b2-pk-ok').onclick = () => {
    const ok = document.getElementById('pk-pin').checked && document.getElementById('pk-vis').checked;
    const bad = document.getElementById('pk-bad1').checked || document.getElementById('pk-bad2').checked;
    if (!ok || bad) {
      document.getElementById('b2-pk-msg').innerHTML = `<div class="ihm-alert">Escolha o bloqueio físico (Poka-Yoke de Controle) aliado à Gestão Visual (Amostra-Padrão + KLT OK/NOK) e descarte ações ineficazes.</div>`;
      return;
    }
    const s = getSession();
    ensureMissionStore(s).B2_POKAYOKE = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B2_POKAYOKE validado: Dispositivo à prova de erros e Gestão Visual ativos!', 'ok');
    ihm.close();
  };
}

function openB3ErgoModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B3_ERGO;

  ihm.open('Linha B — Readequação Ergonômica (NR-11 / NR-17)', `
    <div class="info-pill-row">
      <span class="pill">Meta: Redução &ge; 30% Esforço/Distância</span>
      <span class="pill">NR-11 · NR-17</span>
    </div>
    <p style="margin-top:10px;">O abastecedor realiza flexões de tronco constantes para pegar caixas no piso e percorre longas distâncias carregando peso manual. Selecione as medidas técnicas corretas:</p>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="er-1" ${done ? 'checked' : ''}> Elevar caixas para a zona neutra (entre quadril e ombros — NR-17) <b>[-18%]</b></label>
      <label class="ihm-item"><input type="checkbox" id="er-2" ${done ? 'checked' : ''}> Implantar carrinho auxiliar com rodízios para transporte de cargas (NR-11) <b>[-20%]</b></label>
      <label class="ihm-item"><input type="checkbox" id="er-3" ${done ? 'checked' : ''}> Aproximar o ponto de suprimento da cabeceira da Linha B <b>[-12%]</b></label>
      <label class="ihm-item"><input type="checkbox" id="er-bad"> Dobrar o peso de cada caixa para fazer menos viagens manuais</label>
    </div>
    <div id="b3-ergo-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b3-ergo-ok">${done ? 'Ergonomia Validada ✓' : 'Aplicar Melhorias NR-11 / NR-17'}</button>
    </div>
  `, true);

  document.getElementById('btn-b3-ergo-ok').onclick = () => {
    if (document.getElementById('er-bad').checked) {
      document.getElementById('b3-ergo-msg').innerHTML = `<div class="ihm-alert">Violação NR-11/NR-17: aumentar o peso manual eleva drasticamente o risco de lesão lombar.</div>`;
      return;
    }
    let reducao = 0;
    if (document.getElementById('er-1').checked) reducao += 18;
    if (document.getElementById('er-2').checked) reducao += 20;
    if (document.getElementById('er-3').checked) reducao += 12;

    if (reducao < 30) {
      document.getElementById('b3-ergo-msg').innerHTML = `<div class="ihm-alert">Redução atual de ${reducao}%. Combine ao menos 2 melhorias técnicas para atingir a meta &ge; 30%.</div>`;
      return;
    }

    const s = getSession();
    ensureMissionStore(s).B3_ERGO = true;
    ensureMissionStore(s).B3_ERGO_REDUCAO_PCT = reducao;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast(`B3_ERGO validado: Redução de ${reducao}% em esforço/distância (Meta >= 30% atingida)!`, 'ok');
    ihm.close();
  };
}

export function initScenarioMissions({ scene, state, launchContext, ihm, getSession, showToast }) {
  activeMissionPads.length = 0;
  const cen = launchContext.cenario || 'B1_DIAG';

  const catalog = [
    {
      id: 'Mission_B2_OP',
      storeKey: 'B2_CONF_OP',
      cenarios: ['B2_CONF', 'B5_AUDIT'],
      label: 'Conferência Documental OP x Etiqueta (B2)',
      x: -5.6, z: -9.0,
      openFn: () => openB2ConfModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B2_Quarentena',
      storeKey: 'B2_CONF_QUAR',
      cenarios: ['B2_CONF', 'B5_AUDIT'],
      label: 'Baia de Quarentena — Etiqueta Vermelha (B2)',
      x: 3.8, z: -8.6,
      openFn: () => openB2QuarantineModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B2_PokaYoke',
      storeKey: 'B2_POKAYOKE',
      cenarios: ['B2_POKAYOKE', 'B5_AUDIT'],
      label: 'Bancada Inspeção Visual & Poka-Yoke (B2)',
      x: -1.0, z: -9.3,
      openFn: () => openB2PokaYokeModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B3_Ergo',
      storeKey: 'B3_ERGO',
      cenarios: ['B3_ERGO', 'B5_AUDIT'],
      label: 'Posto de Abastecimento — Ergonomia NR-11/17 (B3)',
      x: -2.6, z: 3.5,
      openFn: () => openB3ErgoModal({ ihm, getSession, showToast })
    }
  ];

  const store = ensureMissionStore(getSession());

  catalog.forEach((m) => {
    if (!m.cenarios.includes(cen)) return;
    const pad = createInteractPad(scene, m.x, m.z, store[m.storeKey] ? 'green' : 'cyan');
    state.floorPads.push(pad);
    activeMissionPads.push({ storeKey: m.storeKey, pad });

    state.interactables.push({
      id: m.id,
      label: m.label,
      x: m.x,
      z: m.z,
      raio: 1.75,
      pad,
      onInteract: m.openFn
    });
  });
}

export function syncScenarioMissionPads(session) {
  const store = ensureMissionStore(session);
  activeMissionPads.forEach(({ storeKey, pad }) => {
    pad.setState(store[storeKey] ? 'green' : 'cyan');
  });
}