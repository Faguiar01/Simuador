import { saveToLocalStorage, exportSimlabFile, computeDowntimeSummary } from './dataEngine.js';
import { createInteractPad } from './sceneBuilder.js';

const activeMissionPads = [];

function ensureMissionStore(session) {
  if (!session.missoesBlocos || typeof session.missoesBlocos !== 'object') {
    session.missoesBlocos = {};
  }
  return session.missoesBlocos;
}

// =========================================================================
// BLOCO 2 — CONFERÊNCIA OP x ETIQUETA, QUARENTENA E POKA-YOKE
// =========================================================================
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
    showToast('B2_CONF: Contêineres divergentes bloqueados e rastreabilidade validada!', 'ok');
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
    showToast('B2_CONF concluído! Retorne à Porta do Escritório no Vestiário para encerrar o turno.', 'ok');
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
    showToast('B2_POKAYOKE validado! Retorne à Porta do Escritório para encerrar o turno.', 'ok');
    ihm.close();
  };
}

// =========================================================================
// BLOCO 3 — ERGONOMIA NR-11 / NR-17
// =========================================================================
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
    showToast(`B3_ERGO validado (-${reducao}%)! Retorne à Porta do Escritório para encerrar o turno.`, 'ok');
    ihm.close();
  };
}

// =========================================================================
// BLOCO 4 — KANBAN / e-KANBAN QR CODE, MILK RUN, SMED E CONAMA 275 / NR-25
// =========================================================================
function openB4KanbanModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B4_KANBAN;

  ihm.open('Sala B4 — Quadro Kanban, e-Kanban QR Code & Supermercado FIFO', `
    <div class="info-pill-row">
      <span class="pill">Fluxo Puxado (JIT)</span>
      <span class="pill">e-Kanban QR Code</span>
      <span class="pill">FIFO (PEPS)</span>
    </div>
    <p style="margin-top:10px;">Configure corretamente a lógica do <b>Supermercado FIFO</b> e dos cartões <b>e-Kanban QR Code</b> para eliminar rupturas e superestoque nas Linhas A, B e C:</p>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="kb-1" ${done ? 'checked' : ''}> Abastecer as estantes Flow Rack por trás e retirar pela frente (garantindo FIFO/PEPS)</label>
      <label class="ihm-item"><input type="checkbox" id="kb-2" ${done ? 'checked' : ''}> Escanear o QR Code (e-Kanban) assim que a caixa entrar em consumo/esvaziar na linha</label>
      <label class="ihm-item"><input type="checkbox" id="kb-3" ${done ? 'checked' : ''}> Acionar reposição prioritária quando o cartão atingir a faixa Amarela/Vermelha</label>
      <label class="ihm-item"><input type="checkbox" id="kb-bad"> Empurrar o dobro de caixas para a Linha A mesmo sem sinalização Kanban</label>
    </div>
    <div id="b4-kb-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b4-kb-ok">${done ? 'Kanban Validado ✓' : 'Ativar Circuito Kanban / e-Kanban'}</button>
    </div>
  `, true);

  document.getElementById('btn-b4-kb-ok').onclick = () => {
    const ok = document.getElementById('kb-1').checked &&
               document.getElementById('kb-2').checked &&
               document.getElementById('kb-3').checked;
    const bad = document.getElementById('kb-bad').checked;
    if (!ok || bad) {
      document.getElementById('b4-kb-msg').innerHTML = `<div class="ihm-alert">Regra de Fluxo Puxado incorreta: marque os 3 princípios de FIFO/e-Kanban e descarte produção empurrada sem gatilho.</div>`;
      return;
    }
    const s = getSession();
    ensureMissionStore(s).B4_KANBAN = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B4_KANBAN: Supermercado FIFO e gatilhos e-Kanban QR Code validados!', 'ok');
    ihm.close();
  };
}

function openB4MilkRunSmedModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B4_MILKRUN_SMED;

  ihm.open('Sala B4 — Rota Milk Run & Troca Rápida SMED (Linha B)', `
    <div class="info-pill-row">
      <span class="pill">Milk Run (Janela Fixa)</span>
      <span class="pill">SMED · Setup Interno x Externo</span>
    </div>
    <p style="margin-top:10px;">Otimize o abastecimento cíclico (Milk Run) e reduza a parada de <b>150 s de Setup Lento</b> na Linha B aplicando SMED:</p>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="ms-1" ${done ? 'checked' : ''}> <b>Milk Run:</b> Entregar caixas cheias e recolher contentores vazios na mesma viagem em rota fixa (Linhas A → B → C)</label>
      <label class="ihm-item"><input type="checkbox" id="ms-2" ${done ? 'checked' : ''}> <b>SMED (Externo):</b> Separar gabarito, ferramentas e OP ao lado da Linha B <em>antes</em> de parar a máquina</label>
      <label class="ihm-item"><input type="checkbox" id="ms-3" ${done ? 'checked' : ''}> <b>SMED (Interno):</b> Substituir parafusos longos por engate rápido para reduzir o tempo com máquina parada</label>
      <label class="ihm-item"><input type="checkbox" id="ms-bad"> Parar a Linha B primeiro para só depois ir procurar as ferramentas no almoxarifado</label>
    </div>
    <div id="b4-ms-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b4-ms-ok">${done ? 'Milk Run & SMED Validados ✓' : 'Validar Rota Milk Run e SMED'}</button>
    </div>
  `, true);

  document.getElementById('btn-b4-ms-ok').onclick = () => {
    const ok = document.getElementById('ms-1').checked &&
               document.getElementById('ms-2').checked &&
               document.getElementById('ms-3').checked;
    const bad = document.getElementById('ms-bad').checked;
    if (!ok || bad) {
      document.getElementById('b4-ms-msg').innerHTML = `<div class="ihm-alert">Revise os conceitos: no SMED, toda preparação possível ocorre com a máquina operando (Setup Externo) e o Milk Run une entrega e coleta de vazios.</div>`;
      return;
    }
    const s = getSession();
    ensureMissionStore(s).B4_MILKRUN_SMED = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B4_KANBAN: Milk Run e SMED validados! Retorne à Porta do Escritório para encerrar o turno.', 'ok');
    ihm.close();
  };
}

function openB4ResiduosModal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B4_RESIDUOS;

  ihm.open('Parede Leste — Ecoponto CONAMA 275, NR-25 e Logística Reversa', `
    <div class="info-pill-row">
      <span class="pill">Resolução CONAMA 275</span>
      <span class="pill">NR-25 (Resíduos Industriais)</span>
      <span class="pill">Logística Reversa</span>
    </div>
    <p style="margin-top:10px;">Associe cada resíduo encontrado na planta ao coletor/destino correto para zerar contaminação cruzada:</p>
    <div class="form-grid" style="margin-top:10px;">
      <label>Caixas de papelão limpo
        <select id="res-papel">
          <option value="">Selecione a cor...</option>
          <option value="azul" ${done ? 'selected' : ''}>Azul (Papel / Papelão)</option>
          <option value="vermelho">Vermelho (Plástico)</option>
          <option value="laranja">Laranja (Perigoso)</option>
        </select>
      </label>
      <label>Aparas plásticas de componentes
        <select id="res-plastico">
          <option value="">Selecione a cor...</option>
          <option value="azul">Azul (Papel)</option>
          <option value="vermelho" ${done ? 'selected' : ''}>Vermelho (Plástico)</option>
          <option value="verde">Verde (Vidro)</option>
        </select>
      </label>
      <label>Sucata metálica / parafusos refugados
        <select id="res-metal">
          <option value="">Selecione a cor...</option>
          <option value="amarelo" ${done ? 'selected' : ''}>Amarelo (Metal)</option>
          <option value="verde">Verde (Vidro)</option>
          <option value="azul">Azul (Papel)</option>
        </select>
      </label>
      <label>Estopa contaminada com óleo (NR-25)
        <select id="res-perigoso">
          <option value="">Selecione a cor...</option>
          <option value="vermelho">Vermelho (Plástico)</option>
          <option value="amarelo">Amarelo (Metal)</option>
          <option value="laranja" ${done ? 'selected' : ''}>Laranja (Resíduo Perigoso / Classe I)</option>
        </select>
      </label>
    </div>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="res-rev" ${done ? 'checked' : ''}> <b>Logística Reversa:</b> Encaminhar caixas KLT e paletes retornáveis para higienização e retorno ao ciclo (não descartar)</label>
    </div>
    <div id="b4-res-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b4-res-ok">${done ? 'Ecoponto Validado ✓' : 'Validar Segregação CONAMA 275 / NR-25'}</button>
    </div>
  `, true);

  document.getElementById('btn-b4-res-ok').onclick = () => {
    const ok = document.getElementById('res-papel').value === 'azul' &&
               document.getElementById('res-plastico').value === 'vermelho' &&
               document.getElementById('res-metal').value === 'amarelo' &&
               document.getElementById('res-perigoso').value === 'laranja' &&
               document.getElementById('res-rev').checked;
    if (!ok) {
      document.getElementById('b4-res-msg').innerHTML = `<div class="ihm-alert">Revise o padrão CONAMA 275 (Azul=Papel, Vermelho=Plástico, Amarelo=Metal, Laranja=Perigoso NR-25) e confirme a Logística Reversa.</div>`;
      return;
    }
    const s = getSession();
    ensureMissionStore(s).B4_RESIDUOS = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B4_RESIDUOS validado! Retorne à Porta do Escritório para encerrar o turno.', 'ok');
    ihm.close();
  };
}

// =========================================================================
// BLOCO 5 — SMART 4.0 (SENSORES, CLP, ANDON) E AUDITORIA INDIVIDUAL FINAL
// =========================================================================
function openB5Smart40Modal({ ihm, getSession, showToast }) {
  const store = ensureMissionStore(getSession());
  const done = !!store.B5_SMART40;

  ihm.open('Corredor Central — Sensores, CLP e Painel Andon 4.0', `
    <div class="info-pill-row">
      <span class="pill">Indústria 4.0</span>
      <span class="pill">Sensores · CLP · Andon</span>
    </div>
    <p style="margin-top:10px;">Configure a lógica de automação e telemetria das Linhas A, B e C conectadas ao Painel Andon 4.0:</p>
    <div class="form-grid" style="margin-top:10px;">
      <label>Detectar passagem de peça metálica na esteira
        <select id="s4-ind">
          <option value="">Selecione o sensor...</option>
          <option value="indutivo" ${done ? 'selected' : ''}>Sensor Indutivo (detecta metais sem contato)</option>
          <option value="termico">Termômetro ambiente</option>
        </select>
      </label>
      <label>Detectar presença de caixa plástica KLT no Flow Rack
        <select id="s4-opt">
          <option value="">Selecione o sensor...</option>
          <option value="optico" ${done ? 'selected' : ''}>Sensor Óptico / Capacitivo</option>
          <option value="indutivo">Sensor Indutivo</option>
        </select>
      </label>
    </div>
    <div class="ihm-checklist" style="margin-top:10px;">
      <label class="ihm-item"><input type="checkbox" id="s4-clp" ${done ? 'checked' : ''}> <b>CLP:</b> Processa os sinais de entrada dos sensores e aciona automaticamente a torre e o painel Andon</label>
      <label class="ihm-item"><input type="checkbox" id="s4-andon" ${done ? 'checked' : ''}> <b>Andon:</b> Verde (Operando) · Amarelo (Alerta/Atenção sem parar) · Vermelho (Parada imediata / Acionar suporte)</label>
      <label class="ihm-item"><input type="checkbox" id="s4-bad"> Ignorar o Andon Vermelho e continuar apontando paradas apenas no final do mês</label>
    </div>
    <div id="b5-s4-msg"></div>
    <div class="ihm-actions">
      <button class="btn-success" id="btn-b5-s4-ok">${done ? 'Smart 4.0 Validado ✓' : 'Ativar Telemetria e Andon 4.0'}</button>
    </div>
  `, true);

  document.getElementById('btn-b5-s4-ok').onclick = () => {
    const ok = document.getElementById('s4-ind').value === 'indutivo' &&
               document.getElementById('s4-opt').value === 'optico' &&
               document.getElementById('s4-clp').checked &&
               document.getElementById('s4-andon').checked &&
               !document.getElementById('s4-bad').checked;
    if (!ok) {
      document.getElementById('b5-s4-msg').innerHTML = `<div class="ihm-alert">Verifique a arquitetura 4.0: Indutivo detecta metal, Óptico/Capacitivo detecta caixa plástica, o CLP processa a lógica e o Andon exige resposta imediata.</div>`;
      return;
    }
    const s = getSession();
    ensureMissionStore(s).B5_SMART40 = true;
    saveToLocalStorage(s);
    syncScenarioMissionPads(s);
    showToast('B5_SMART40 validado! Retorne à Porta do Escritório para encerrar o turno.', 'ok');
    ihm.close();
  };
}

function getAuditProgress(session) {
  const st = ensureMissionStore(session);
  const items = [
    { label: 'Bloco 1 · EPIs Obrigatórios (NR-6)', ok: !!session.epiEquipado },
    { label: 'Bloco 2 · Conferência OP x Etiqueta (Sala B2)', ok: !!st.B2_CONF_OP },
    { label: 'Bloco 2 · Bancada Inspeção Visual & Poka-Yoke (Sala B2)', ok: !!st.B2_POKAYOKE },
    { label: 'Bloco 3 · Ergonomia NR-11/NR-17 ≥ 30% (Linha B)', ok: !!st.B3_ERGO },
    { label: 'Bloco 4 · Quadro Kanban / e-Kanban FIFO (Sala B4)', ok: !!st.B4_KANBAN },
    { label: 'Bloco 4 · Rota Milk Run & SMED (Sala B4)', ok: !!st.B4_MILKRUN_SMED },
    { label: 'Bloco 4 · Ecoponto CONAMA 275 & NR-25 (Parede Leste)', ok: !!st.B4_RESIDUOS },
    { label: 'Bloco 5 · Sensores, CLP e Andon 4.0 (Corredor Central)', ok: !!st.B5_SMART40 }
  ];
  const doneCount = items.filter((i) => i.ok).length;
  return { items, doneCount, total: items.length, allOk: doneCount === items.length };
}

function openB5AuditModal({ ihm, getSession, showToast }) {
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
      <thead><tr><th>Critério de Auditoria na Planta</th><th>Status</th></tr></thead>
      <tbody>${rowsHtml}</tbody>
    </table>
    <div class="ihm-info" style="margin-top:10px;">
      ${prog.allOk
        ? '<b>Auditoria 100% concluída!</b> Exporte o arquivo <code>.simlab</code> ou retorne à <b>Porta do Escritório</b> para encerrar o turno.'
        : 'Conclua todas as estações sinalizadas em azul/ciano <code>[E]</code> na planta antes de exportar sua entrega final.'}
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
    saveToLocalStorage(sess);
    syncScenarioMissionPads(sess);
    exportSimlabFile(sess, 'B5');
    showToast(`Arquivo .simlab da Auditoria Individual (${prog.doneCount}/${prog.total}) exportado com SHA-256!`, 'ok');
  };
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
    case 'B4_KANBAN': return !!st.B4_KANBAN && !!st.B4_MILKRUN_SMED;
    case 'B4_RESIDUOS': return !!st.B4_RESIDUOS;
    case 'B5_SMART40': return !!st.B5_SMART40;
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

    <p style="margin-top:10px;">Antes de bater o ponto de saída e retornar ao Portal do Aluno, você pode baixar os arquivos de evidência da sua sessão:</p>

    <div class="ihm-section-actions" style="margin-top:10px;">
      <button class="btn-primary" id="btn-off-simlab">Salvar Estado (.simlab SHA-256)</button>
      <button class="btn-secondary" id="btn-off-png">Salvar Espaguete (PNG)</button>
    </div>

    <div class="ihm-actions space-between" style="margin-top:16px;">
      <button class="btn-secondary" id="btn-off-stay">Voltar para a Planta</button>
      <button class="btn-success" id="btn-off-exit">Encerrar Turno e Voltar ao Portal</button>
    </div>
  `, true);

  document.getElementById('btn-off-simlab').onclick = () => {
    exportSimlabFile(getSession(), blockCode);
    showToast(`Backup .simlab (${blockCode}) exportado com integridade SHA-256!`, 'ok');
  };

  document.getElementById('btn-off-png').onclick = () => {
    if (typeof exportSpaghettiPNG === 'function') exportSpaghettiPNG();
  };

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
// REGISTRO DE CÍRCULOS INTERATIVOS [E] CONFORME CENÁRIO DA URL
// =========================================================================
export function initScenarioMissions({
  scene, state, launchContext, ihm, getSession, getCenario, exportSpaghettiPNG, showToast
}) {
  activeMissionPads.length = 0;
  const cen = launchContext.cenario || 'B1_DIAG';

  const catalog = [
    {
      id: 'Mission_Escritorio_Ponto',
      checkFn: (s) => isCurrentScenarioReady(s, cen),
      cenarios: ['ALL'],
      label: 'Escritório da Fábrica — Encerrar Turno / Voltar ao Portal',
      x: -12.0, z: -11.15,
      raio: 1.55,
      openFn: () => openOfficeExitModal({ ihm, getSession, getCenario, launchContext, exportSpaghettiPNG, showToast })
    },
    {
      id: 'Mission_B2_OP',
      checkFn: (s) => !!ensureMissionStore(s).B2_CONF_OP,
      cenarios: ['B2_CONF', 'B5_AUDIT'],
      label: 'Conferência Documental OP x Etiqueta (B2)',
      x: -5.6, z: -9.0,
      openFn: () => openB2ConfModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B2_Quarentena',
      checkFn: (s) => !!ensureMissionStore(s).B2_CONF_QUAR,
      cenarios: ['B2_CONF'],
      label: 'Baia de Quarentena — Etiqueta Vermelha (B2)',
      x: 3.8, z: -8.6,
      openFn: () => openB2QuarantineModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B2_PokaYoke',
      checkFn: (s) => !!ensureMissionStore(s).B2_POKAYOKE,
      cenarios: ['B2_POKAYOKE', 'B5_AUDIT'],
      label: 'Bancada Inspeção Visual & Poka-Yoke (B2)',
      x: -1.0, z: -9.3,
      openFn: () => openB2PokaYokeModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B3_Ergo',
      checkFn: (s) => !!ensureMissionStore(s).B3_ERGO,
      cenarios: ['B3_ERGO', 'B5_AUDIT'],
      label: 'Posto de Abastecimento — Ergonomia NR-11/17 (B3)',
      x: -2.6, z: 3.5,
      openFn: () => openB3ErgoModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B4_Kanban',
      checkFn: (s) => !!ensureMissionStore(s).B4_KANBAN,
      cenarios: ['B4_KANBAN', 'B5_AUDIT'],
      label: 'Quadro Kanban / e-Kanban QR Code & FIFO (B4)',
      x: 7.9, z: -8.8,
      openFn: () => openB4KanbanModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B4_MilkRun_SMED',
      checkFn: (s) => !!ensureMissionStore(s).B4_MILKRUN_SMED,
      cenarios: ['B4_KANBAN', 'B5_AUDIT'],
      label: 'Carrinho Milk Run & SMED Linha B (B4)',
      x: 15.4, z: -7.6,
      openFn: () => openB4MilkRunSmedModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B4_Residuos',
      checkFn: (s) => !!ensureMissionStore(s).B4_RESIDUOS,
      cenarios: ['B4_RESIDUOS', 'B5_AUDIT'],
      label: 'Ecoponto CONAMA 275, NR-25 & Logística Reversa (B4)',
      x: 17.6, z: 3.5,
      openFn: () => openB4ResiduosModal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B5_Smart40',
      checkFn: (s) => !!ensureMissionStore(s).B5_SMART40,
      cenarios: ['B5_SMART40', 'B5_AUDIT'],
      label: 'Painel Andon 4.0, Sensores & CLP (B5)',
      x: 2.4, z: -3.2,
      openFn: () => openB5Smart40Modal({ ihm, getSession, showToast })
    },
    {
      id: 'Mission_B5_AuditCheck',
      checkFn: (s) => getAuditProgress(s).allOk,
      cenarios: ['B5_AUDIT'],
      label: 'Terminal de Fechamento — Auditoria Individual (B5)',
      x: 5.8, z: -3.2,
      openFn: () => openB5AuditModal({ ihm, getSession, showToast })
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