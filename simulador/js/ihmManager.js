import {
  validateBlockKey, validateTeacherPassword, evaluateCriteria,
  computeDowntimeSummary, exportParadasCSV, exportFluxoSmedCSV, exportSimlabFile,
  parseAndVerifySimlabFile, saveToLocalStorage, clearLocalStorage,
  createInitialSession, formatTimestamp
} from './dataEngine.js';
import { AVATAR_PRESETS } from './core/avatarFactory.js';

function escapeHtml(value) {
  return String(value ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

export function createIHMManager(ctx) {
  const overlay = document.getElementById('ihm-overlay');
  const titleEl = document.getElementById('ihm-title');
  const bodyEl = document.getElementById('ihm-body');
  const closeBtn = document.getElementById('ihm-close');
  const promptEl = document.getElementById('interact-prompt');

  let allowClose = true;

  function open(title, html, canClose = true) {
    allowClose = canClose;
    ctx.state.uiOpen = true;
    ctx.clearKeys?.();
    titleEl.textContent = title;
    bodyEl.innerHTML = html;
    closeBtn.style.display = canClose ? 'inline-flex' : 'none';
    overlay.classList.remove('hidden');
    promptEl.classList.add('hidden');
  }

  function close() {
    if (!allowClose) return;
    ctx.state.uiOpen = false;
    overlay.classList.add('hidden');
  }

  closeBtn.addEventListener('click', close);

  function openResumeChoiceModal() {
    const s = ctx.session;
    const insp = Object.values(s.obstaculosInspecionados || {}).filter(Boolean).length;
    const fix = Object.values(s.obstaculosCorrigidos || {}).filter(Boolean).length;

    const safeEq = escapeHtml(s.equipe);
    open('Sessão Encontrada neste Computador — PraxisVirtual', `
      <div class="ihm-info">
        Foi detectado um progresso salvo automaticamente neste navegador:<br/>
        <b>Equipe:</b> ${safeEq} &nbsp;|&nbsp; <b>Rodada:</b> Bloco 1 (${escapeHtml(s.rodadaAtual)}) &nbsp;|&nbsp; <b>EPIs NR-6:</b> ${s.epiEquipado ? 'Equipados' : 'Pendente'} &nbsp;|&nbsp; <b>5S:</b> ${insp}/8 insp., ${fix}/8 corr.
      </div>
      <p style="margin-top:12px;">Se você é de outro turno ou outra equipe usando este computador do laboratório, inicie um novo Squad ou carregue seu arquivo <code>.simlab</code>.</p>
      <div class="ihm-actions space-between" style="margin-top:18px;">
        <button class="btn-secondary" id="btn-new-squad">Iniciar Novo Squad / Trocar Turno</button>
        <button class="btn-success" id="btn-resume-saved">Continuar Sessão (${safeEq})</button>
      </div>
    `, false);

    document.getElementById('btn-resume-saved').onclick = () => { allowClose = true; close(); };
    document.getElementById('btn-new-squad').onclick = () => {
      clearLocalStorage();
      ctx.resetSessionInMemory(createInitialSession());
      openLoginModal();
    };
  }

  function openLoginModal() {
    const s = ctx.session;
    let selectedAvatar = s.avatarPreset || 'ana_fem';
    open('Acesso à Planta Simulada — PraxisVirtual Pro (LGPD)', `
      <p class="ihm-lead">Identifique sua equipe apenas pelo código do Squad (sem nomes pessoais) e escolha seu avatar:</p>

      <label class="field-block" style="margin-top:10px;">Código do Squad
        <input type="text" id="in-squad" value="${escapeHtml(s.equipe)}" placeholder="Ex: Squad_01" autocomplete="off" />
      </label>

      <div style="margin-top:12px;">
        <span style="font-size:0.82rem;color:#cbd5e1;font-weight:600;display:block;">Escolha seu Avatar Operacional (6 perfis):</span>
        <div class="avatar-picker-grid" id="avatar-picker">
          ${AVATAR_PRESETS.map((av) => `
            <button type="button" class="avatar-opt ${av.id === selectedAvatar ? 'selected' : ''}" data-avatar="${av.id}">
              <span class="av-ico">${av.badge}</span>
              <strong>${escapeHtml(av.nome)}</strong>
              <small>${escapeHtml(av.rotulo)}</small>
            </button>
          `).join('')}
        </div>
      </div>

      <details id="login-advanced" style="margin-top:14px; border:1px solid rgba(148,163,184,0.25); border-radius:8px; padding:10px 12px; background:rgba(15,23,42,0.45);">
        <summary style="cursor:pointer; font-size:0.85rem; color:#94a3b8; user-select:none;">
          Configurar equipe / Retomar .simlab
        </summary>
        <div style="margin-top:12px;">
          <p style="font-size:0.8rem; color:#94a3b8; margin-bottom:8px;">Papéis rotativos (pseudônimos padrão A1–A5):</p>
          <div class="roles-grid">
            <label>LT (Tempo)<input type="text" id="r-lt" value="${escapeHtml(s.papeis?.LT || 'A1')}" maxlength="6"/></label>
            <label>RT (Relator)<input type="text" id="r-rt" value="${escapeHtml(s.papeis?.RT || 'A2')}" maxlength="6"/></label>
            <label>SST/5S<input type="text" id="r-sst" value="${escapeHtml(s.papeis?.SST || 'A3')}" maxlength="6"/></label>
            <label>F4 (4.0)<input type="text" id="r-f4" value="${escapeHtml(s.papeis?.F4 || 'A4')}" maxlength="6"/></label>
            <label>PV (Porta-voz)<input type="text" id="r-pv" value="${escapeHtml(s.papeis?.PV || 'A5')}" maxlength="6"/></label>
          </div>

          <div class="form-grid" style="margin-top:10px; align-items:end;">
            <label>Chave do Bloco (opcional)
              <input type="text" id="in-key" placeholder="Se solicitada pelo docente" autocomplete="off" />
            </label>
            <label class="btn-secondary file-btn" style="text-align:center; justify-content:center;">
              Carregar .simlab
              <input type="file" id="in-simlab-login" accept=".simlab,.json" hidden />
            </label>
          </div>
        </div>
      </details>

      <div id="login-msg" style="margin-top:10px;"></div>

      <div class="ihm-actions" style="margin-top:18px; justify-content:flex-end;">
        <button class="btn-success" id="btn-login-go" style="width:100%; justify-content:center; padding:12px 18px; font-size:1rem;">
          Entrar na Planta Simulada
        </button>
      </div>
    `, false);

    document.querySelectorAll('#avatar-picker .avatar-opt').forEach((btn) => {
      btn.onclick = () => {
        selectedAvatar = btn.dataset.avatar;
        document.querySelectorAll('#avatar-picker .avatar-opt').forEach((b) => b.classList.toggle('selected', b === btn));
        ctx.applyAvatarPreset?.(selectedAvatar);
      };
    });

    document.getElementById('in-simlab-login').onchange = async (e) => {
      const file = e.target.files[0];
      if (!file) return;
      try {
        const text = await file.text();
        const { session, integrityOk } = parseAndVerifySimlabFile(text);
        ctx.applyLoadedSession(session, integrityOk);
        allowClose = true;
        close();
      } catch (err) {
        document.getElementById('login-msg').innerHTML = `<div class="ihm-alert">${escapeHtml(err.message)}</div>`;
      }
    };

    document.getElementById('btn-login-go').onclick = () => {
      const squad = (document.getElementById('in-squad').value || '').trim().replace(/[^a-zA-Z0-9_-]/g, '');
      const key = (document.getElementById('in-key')?.value || '').trim();

      if (!squad) {
        document.getElementById('login-msg').innerHTML = `<div class="ihm-alert">Informe o código do Squad (ex.: Squad_01).</div>`;
        return;
      }

      if (key && !validateBlockKey(key, 'B1')) {
        ctx.session.tentativasChaveInvalidas++;
        evaluateCriteria(ctx.session, ctx.cenario);
        saveToLocalStorage(ctx.session);
        document.getElementById('login-msg').innerHTML = `<div class="ihm-alert">Código-chave inválido. Tentativa registrada em evidência C6.</div>`;
        return;
      }

      ctx.session.equipe = squad;
      ctx.session.avatarPreset = selectedAvatar;
      ctx.applyAvatarPreset?.(selectedAvatar);
      ctx.session.papeis = {
        LT: (document.getElementById('r-lt')?.value || '').trim() || 'A1',
        RT: (document.getElementById('r-rt')?.value || '').trim() || 'A2',
        SST: (document.getElementById('r-sst')?.value || '').trim() || 'A3',
        F4: (document.getElementById('r-f4')?.value || '').trim() || 'A4',
        PV: (document.getElementById('r-pv')?.value || '').trim() || 'A5'
      };
      ctx.session.autenticado = true;
      ctx.resetFiredEvents?.();
      saveToLocalStorage(ctx.session);
      ctx.syncWorldFromSession();
      ctx.audioEngine?.unlock();
      ctx.audioEngine?.playSuccessChime();
      openBriefingModal();
    };
  }

  function openBriefingModal() {
    open('BRIEFING DE TURNO — PLANTA PRAXISVIRTUAL PRO (6 SETORES · 68m × 44m)', `
      <div class="briefing-box">
        <p>"Bem-vindos ao <b>Campus Fabril PraxisVirtual</b> (6 setores integrados: Escritório/Vestiário, Recebimento/Qualidade B2, Almoxarifado Kanban B4, Linhas A/B/C + Célula Ergonômica/SMED, Manutenção LOTO & Oficina Poka-Yoke, Docas Logísticas & Central CONAMA 275).</p>
        <p style="margin-top:10px;">Antes de entrar no galpão, caminhem até o <b>círculo luminoso [E]</b> da <b>Central de EPIs (NR-6)</b> no Vestiário. Usem o <b>Minimapa 2D</b> (canto inferior direito) para localizar suas missões e acionem as chefias (<b>Fernanda, Carlos, Helena e Roberto</b>) pessoalmente na planta ou pelo botão <b>📻 Chefias (JOTA)</b>."</p>
      </div>
      <div class="ihm-actions">
        <button class="btn-success" id="btn-start-mission">Iniciar Missão no Vestiário</button>
      </div>
    `, true);
    document.getElementById('btn-start-mission').onclick = () => close();
  }

  function openVestiarioIHM() {
    const s = ctx.session;
    const epiItems = [
      { id: 'calcado', icon: '🥾', nome: 'Calçado de Segurança (Biqueira)', ca: 'CA 41.280 · Válido 2028', cond: 'Solado antiderrapante e biqueira íntegros.', expect: 'equip', slot: 'Pés' },
      { id: 'oculos', icon: '🥽', nome: 'Óculos Incolor Antirrisco', ca: 'CA 35.112 · Válido 2027', cond: 'Lente limpa, haste firme e proteção lateral.', expect: 'equip', slot: 'Olhos' },
      { id: 'auricular', icon: '🎧', nome: 'Protetor Auricular Concha 21 dB', ca: 'CA 19.445 · Válido 2028', cond: 'Espumas e arco sem fissuras.', expect: 'equip', slot: 'Ouvidos' },
      { id: 'bad_oculos', icon: '🕶️', nome: 'Óculos Escuro Trincado', ca: 'CA 11.004 · VENCIDO (2023)', cond: 'Lente riscada/trincada com CA expirado.', expect: 'reject', slot: null },
      { id: 'bad_luva', icon: '🧤', nome: 'Luva de Malha Rasgada', ca: 'CA 14.090 · AVARIADA', cond: 'Costura aberta no polegar (risco de enrosco).', expect: 'reject', slot: null },
      { id: 'bad_bone', icon: '🧢', nome: 'Boné de Tecido Comum', ca: 'SEM NÚMERO DE CA', cond: 'Acessório de uniforme — não protege contra impacto.', expect: 'reject', slot: null }
    ];

    const decisions = {};
    epiItems.forEach((it) => {
      decisions[it.id] = s.epiEquipado ? it.expect : '';
    });

    open('Bancada Vestiário — Inspeção de CA e Equipagem NR-06', `
      <p class="ihm-lead">Inspecione o <b>Certificado de Aprovação (CA)</b>, a validade e a integridade física de cada item da bancada. Escolha <b>Equipar</b> apenas nos 3 EPIs conformes e <b>Reprovar</b> nos itens vencidos/avariados:</p>

      <div class="kpi-grid" style="margin-top:8px;">
        <div class="kpi-box"><small>PROTEÇÃO PÉS</small><strong id="slot-calcado" class="status-warn">PENDENTE</strong></div>
        <div class="kpi-box"><small>PROTEÇÃO OLHOS</small><strong id="slot-oculos" class="status-warn">PENDENTE</strong></div>
        <div class="kpi-box"><small>PROTEÇÃO OUVIDOS</small><strong id="slot-auricular" class="status-warn">PENDENTE</strong></div>
        <div class="kpi-box"><small>ITENS INSPECIONADOS</small><strong id="slot-count">0 / 6</strong></div>
      </div>

      <div class="epi-bench-grid">
        ${epiItems.map((it) => `
          <div class="epi-card" id="epi-card-${it.id}">
            <div class="epi-card-top">
              <span class="epi-icon">${it.icon}</span>
              <div>
                <strong style="font-size:12px;display:block;line-height:1.2;">${it.nome}</strong>
                <span class="epi-ca-tag">${it.ca}</span>
              </div>
            </div>
            <div class="epi-cond">${it.cond}</div>
            <div class="epi-btn-row">
              <button type="button" class="btn-secondary" id="btn-eq-${it.id}">✓ Equipar</button>
              <button type="button" class="btn-secondary" id="btn-rj-${it.id}">✕ Reprovar</button>
            </div>
          </div>
        `).join('')}
      </div>

      <label class="field-block" style="margin-top:12px;">Justificativa técnica NR-06 (por que esses EPIs são obrigatórios no galpão?):
        <input type="text" id="epi-just" value="${escapeHtml(s.epiJustificativa || '')}" placeholder="Ex: Proteção contra impacto nos pés, projeção de partículas e ruído industrial" />
      </label>
      <div id="epi-msg"></div>
      <div class="ihm-actions">
        <button class="btn-success" id="btn-confirm-epi">Homologar Inspeção NR-06 e Abrir Portão B1</button>
      </div>
    `);

    function syncBenchUI() {
      let decided = 0;
      epiItems.forEach((it) => {
        const d = decisions[it.id];
        if (d) decided++;
        const card = document.getElementById(`epi-card-${it.id}`);
        const bEq = document.getElementById(`btn-eq-${it.id}`);
        const bRj = document.getElementById(`btn-rj-${it.id}`);
        card.className = `epi-card${d === 'equip' ? ' equip' : (d === 'reject' ? ' reject' : '')}`;
        bEq.className = `btn-secondary${d === 'equip' ? ' picked-ok' : ''}`;
        bRj.className = `btn-secondary${d === 'reject' ? ' picked-rej' : ''}`;
      });
      ['calcado', 'oculos', 'auricular'].forEach((id) => {
        const el = document.getElementById(`slot-${id}`);
        const ok = decisions[id] === 'equip';
        el.textContent = ok ? 'EQUIPADO ✓' : 'PENDENTE';
        el.className = ok ? 'status-ok' : 'status-warn';
      });
      document.getElementById('slot-count').textContent = `${decided} / 6`;
    }

    epiItems.forEach((it) => {
      document.getElementById(`btn-eq-${it.id}`).onclick = () => {
        decisions[it.id] = 'equip';
        syncBenchUI();
      };
      document.getElementById(`btn-rj-${it.id}`).onclick = () => {
        decisions[it.id] = 'reject';
        syncBenchUI();
      };
    });
    syncBenchUI();

    document.getElementById('btn-confirm-epi').onclick = () => {
      let errors = 0;
      epiItems.forEach((it) => {
        const wrong = decisions[it.id] !== it.expect;
        if (wrong) {
          errors++;
          document.getElementById(`epi-card-${it.id}`).classList.add('err');
        }
      });
      const just = document.getElementById('epi-just').value.trim();

      if (errors > 0) {
        document.getElementById('epi-msg').innerHTML = `<div class="ihm-alert">Inspeção NR-06 reprovada (${errors} item(ns) em vermelho): equipe apenas os 3 EPIs com CA válido e íntegros, e reprove os itens vencidos, rasgados ou sem CA.</div>`;
        return;
      }
      if (just.length < 10) {
        document.getElementById('epi-msg').innerHTML = `<div class="ihm-alert">Preencha uma justificativa técnica NR-06 (mín. 10 caracteres) antes de liberar o portão.</div>`;
        return;
      }

      ctx.session.epiEquipado = true;
      ctx.session.epiJustificativa = just;
      evaluateCriteria(ctx.session, ctx.cenario);
      saveToLocalStorage(ctx.session);
      ctx.audioEngine?.playEpiClick();
      ctx.syncWorldFromSession();
      close();
    };
  }

  function openObstacleIHM(obsObj) {
    const cfg = obsObj.cfg;
    const s = ctx.session;
    const isInspected = !!s.obstaculosInspecionados[cfg.id];
    const isFixed = !!s.obstaculosCorrigidos[cfg.id];
    const canFix = s.rodadaAtual === 'Depois';

    open(`Inspeção 5S / NR-23 — ${cfg.id}`, `
      <div class="info-pill-row">
        <span class="pill">Norma: ${cfg.norma}</span>
        <span class="pill">Categoria: ${cfg.categoria}</span>
        <span class="pill">Impacto: -${cfg.reducaoSeg} s</span>
      </div>
      <p style="margin-top:10px;"><b>Situação Encontrada:</b> ${cfg.situacao}</p>
      <p style="margin-top:8px;color:#93c5fd;"><b>Ação Corretiva Prevista:</b> ${cfg.acaoCorretiva}</p>
      ${!canFix ? `<div class="ihm-info">Você está na <b>Rodada "Antes" (Diagnóstico)</b>. Registre este ponto na Folha de Verificação; as correções físicas são aplicadas na <b>Rodada "Depois"</b> (Encontro 4).</div>` : ''}
      <div class="ihm-actions">
        <button class="btn-secondary" id="btn-inspect-obs" ${isInspected ? 'disabled' : ''}>
          ${isInspected ? 'Registrado no Diagnóstico ✓' : 'Registrar na Folha de Verificação'}
        </button>
        ${canFix ? `
          <button class="btn-success" id="btn-fix-obs" ${isFixed ? 'disabled' : ''}>
            ${isFixed ? 'Ação Corretiva Aplicada ✓' : 'Aplicar Correção 5S / NR-23'}
          </button>` : ''}
      </div>
    `);

    const btnInsp = document.getElementById('btn-inspect-obs');
    if (btnInsp && !isInspected) {
      btnInsp.onclick = () => {
        ctx.session.obstaculosInspecionados[cfg.id] = true;
        evaluateCriteria(ctx.session, ctx.cenario);
        saveToLocalStorage(ctx.session);
        ctx.syncWorldFromSession();
        openObstacleIHM(obsObj);
      };
    }

    const btnFix = document.getElementById('btn-fix-obs');
    if (btnFix && !isFixed) {
      btnFix.onclick = () => {
        ctx.session.obstaculosInspecionados[cfg.id] = true;
        ctx.session.obstaculosCorrigidos[cfg.id] = true;
        evaluateCriteria(ctx.session, ctx.cenario);
        saveToLocalStorage(ctx.session);
        ctx.syncWorldFromSession();
        close();
      };
    }
  }

  function openTurnoPanel() {
    const s = ctx.session;
    const resumo = computeDowntimeSummary(s, ctx.cenario);
    const inspCount = Object.values(s.obstaculosInspecionados).filter(Boolean).length;
    const fixCount = Object.values(s.obstaculosCorrigidos).filter(Boolean).length;

    open(`Painel de Turno — Bloco 1 (${s.equipe} | Rodada: ${s.rodadaAtual})`, `
      <div class="kpi-grid">
        <div class="kpi-box"><small>PONTOS INSPECIONADOS</small><strong>${inspCount} / 8</strong></div>
        <div class="kpi-box"><small>AÇÕES 5S APLICADAS</small><strong>${fixCount} / 8</strong></div>
        <div class="kpi-box"><small>PARADAS (ANTES)</small><strong>${resumo.totalAntes} s</strong></div>
        <div class="kpi-box"><small>PROJEÇÃO / DEPOIS</small><strong class="${resumo.metaAtingida ? 'status-ok' : 'status-warn'}">${resumo.totalDepois} s (-${resumo.reducaoPct.toFixed(1).replace('.', ',')}%)</strong></div>
      </div>

      <table class="ihm-table">
        <thead><tr><th>Categoria no CSV</th><th>Antes (s)</th><th>Depois (s)</th><th>Status B1</th></tr></thead>
        <tbody>
          <tr><td>Desabastecimento</td><td>${resumo.base.Desabastecimento}</td><td>${resumo.depois.Desabastecimento}</td><td>Corrigível B1</td></tr>
          <tr><td>Obstrucao_5S</td><td>${resumo.base.Obstrucao_5S}</td><td>${resumo.depois.Obstrucao_5S}</td><td>Corrigível B1</td></tr>
          <tr><td>Setup_Lento (Linha B)</td><td>${resumo.base.Setup_Lento}</td><td>${resumo.depois.Setup_Lento}</td><td>Observado (B2/B4)</td></tr>
          <tr><td>Peca_Fora_Especificacao</td><td>${resumo.base.Peca_Fora_Especificacao}</td><td>${resumo.depois.Peca_Fora_Especificacao}</td><td>Observado (B2)</td></tr>
        </tbody>
      </table>

      <div class="ihm-section-actions">
        <button class="btn-primary" id="btn-toggle-round">
          ${s.rodadaAtual === 'Antes' ? 'Avançar para Rodada "Depois" (Aplicar 5S)' : 'Voltar para Rodada "Antes" (Diagnóstico)'}
        </button>
        <button class="btn-secondary" id="btn-start-timer">
          ${s.rodadaStatus === 'em_andamento' ? 'Pausar Cronômetro do Turno' : 'Iniciar Cronômetro (10 min)'}
        </button>
      </div>

      <div class="ihm-section-actions">
        <button class="btn-success" id="btn-csv-antes">Exportar CSV (Antes)</button>
        <button class="btn-success" id="btn-csv-depois">Exportar CSV (Depois)</button>
        <button class="btn-secondary" id="btn-csv-b4">Exportar CSV Fluxo & SMED (B4)</button>
        <button class="btn-secondary" id="btn-export-png">Salvar Espaguete (PNG)</button>
        <button class="btn-secondary" id="btn-export-floorplan">Planta 2D Limpa (Mapa de Riscos)</button>
        <button class="btn-primary" id="btn-save-simlab">Salvar Estado (.simlab)</button>
      </div>

      ${resumo.metaAtingida ? `
        <div class="ava-card">
          <h4>Meta do Bloco 1 Atingida (Redução ≥ 30%) — Orientação de Entrega no AVA</h4>
          <p>Anexe na tarefa do Bloco 1 no AVA da turma: <b>1)</b> CSVs Paradas (Antes e Depois) para o Gráfico de Pareto; <b>2)</b> Imagem PNG do Diagrama Espaguete; <b>3)</b> Arquivo <b>PraxisVirtual_${escapeHtml(s.equipe)}_B1.simlab</b>; <b>4)</b> APR e Ficha Técnica SP1.</p>
        </div>` : ''}
    `);

    document.getElementById('btn-toggle-round').onclick = () => {
      ctx.session.rodadaAtual = ctx.session.rodadaAtual === 'Antes' ? 'Depois' : 'Antes';
      ctx.session.rodadaStatus = 'nao_iniciada';
      ctx.session.tempoDecorridoSeg = 0;
      ctx.resetFiredEvents?.();
      saveToLocalStorage(ctx.session);
      ctx.syncWorldFromSession();
      openTurnoPanel();
    };
    document.getElementById('btn-start-timer').onclick = () => {
      ctx.session.rodadaStatus = ctx.session.rodadaStatus === 'em_andamento' ? 'pausada' : 'em_andamento';
      saveToLocalStorage(ctx.session);
      ctx.syncUI();
      openTurnoPanel();
    };
    document.getElementById('btn-csv-antes').onclick = () => exportParadasCSV(ctx.session, ctx.cenario, 'Antes');
    document.getElementById('btn-csv-depois').onclick = () => exportParadasCSV(ctx.session, ctx.cenario, 'Depois');
    document.getElementById('btn-csv-b4').onclick = () => exportFluxoSmedCSV(ctx.session);
    document.getElementById('btn-export-png').onclick = () => ctx.exportSpaghettiPNG();
    document.getElementById('btn-export-floorplan').onclick = () => ctx.exportCleanFloorplanPNG?.();
    document.getElementById('btn-save-simlab').onclick = () => exportSimlabFile(ctx.session, 'B1');
  }

  function openTeacherPanel() {
    open('Painel Docente — Autenticação (Ctrl+Shift+P)', `
      <p>Informe a senha docente para acessar evidências C1–C6, integridade de checksum, velocidade de teste e modo reposição:</p>
      <label class="field-block" style="margin-top:10px;">Senha Docente
        <input type="password" id="doc-pwd" placeholder="Senha do docente" />
      </label>
      <div id="doc-msg"></div>
      <div class="ihm-actions">
        <button class="btn-primary" id="btn-doc-auth">Autenticar</button>
      </div>
    `);

    document.getElementById('btn-doc-auth').onclick = () => {
      if (!validateTeacherPassword(document.getElementById('doc-pwd').value)) {
        document.getElementById('doc-msg').innerHTML = `<div class="ihm-alert">Senha incorreta.</div>`;
        return;
      }
      renderTeacherDashboard();
    };
  }

  function renderTeacherDashboard() {
    const s = ctx.session;
    const c = evaluateCriteria(s, ctx.cenario);
    const snap = ctx.simEngine?.getSnapshot?.() || null;
    const af = ctx.simEngine?.getActiveFailures?.() || {};
    open('Painel Docente — Controle de Aula, Failure Injection & Evidências C1–C6', `
      ${s.adulterado ? `<div class="ihm-alert"><b>AVISO DE INTEGRIDADE:</b> O arquivo .simlab carregado falhou na verificação SHA-256. Evidência <b>C6_Etica = ADULTERADO</b>.</div>` : `<div class="ihm-info">Integridade SHA-256: <b>VÁLIDA</b> | Equipe: <b>${escapeHtml(s.equipe)}</b> | Seed: <code>${escapeHtml(s.seed || 'N/A')}</code> | OEE: <b>${snap ? snap.oee.global.toFixed(1) + '%' : '--'}</b></div>`}

      <div class="kpi-grid" style="margin-top:10px;">
        <div class="kpi-box"><small>C1 (SST/NR-12)</small><strong>${escapeHtml(c.C1_SST_NR12)}</strong></div>
        <div class="kpi-box"><small>C2 (QUALIDADE)</small><strong>${escapeHtml(c.C2_Qualidade)}</strong></div>
        <div class="kpi-box"><small>C3 (FLUXO)</small><strong>${escapeHtml(c.C3_Fluxo)}</strong></div>
        <div class="kpi-box"><small>C4 (CONAMA)</small><strong>${escapeHtml(c.C4_CONAMA)}</strong></div>
        <div class="kpi-box"><small>C5 (CAUSA RAIZ)</small><strong>${escapeHtml(c.C5_CausaRaiz)}</strong></div>
        <div class="kpi-box"><small>C6 (ÉTICA/HASH)</small><strong>${escapeHtml(c.C6_Etica)}</strong></div>
      </div>

      <div style="margin-top:14px;border:1px solid rgba(239,68,68,0.45);border-radius:9px;padding:10px 12px;background:rgba(127,29,29,0.16);">
        <strong style="font-size:12.5px;color:#fca5a5;">🚨 Failure Injection ao Vivo (Crise Total CCO — ENC 16)</strong>
        <p style="font-size:11.5px;color:#cbd5e1;margin-top:3px;">Injete falhas em tempo real para testar a resposta coordenada do Squad na planta 3D:</p>
        <div class="ihm-section-actions" style="margin-top:8px;">
          <button type="button" class="btn-secondary" id="btn-inj-sensor">${af.sensor_linha_b ? '🔴 Sensor B ATIVO' : '⚡ Falha Sensor Linha B'}</button>
          <button type="button" class="btn-secondary" id="btn-inj-milkrun">${af.milkrun_delay ? '🔴 Milk Run PARADO' : '🚚 Atraso Milk Run'}</button>
          <button type="button" class="btn-secondary" id="btn-inj-temp">${af.overtemp_nr12 ? '🔴 Temp > 90°C ATIVO' : '🔥 Sobretemp. NR-12'}</button>
          <button type="button" class="btn-danger" id="btn-inj-total">🚨 Crise Total (3 falhas)</button>
          <button type="button" class="btn-success" id="btn-inj-norm">✅ Normalizar Planta</button>
        </div>
      </div>

      <div class="ihm-section-actions" style="margin-top:14px;">
        <label class="field-block" style="flex:1;">Velocidade do Relógio (Teste em Lab)
          <select id="doc-timescale">
            <option value="1" ${ctx.state.timeScale === 1 ? 'selected' : ''}>1x (Tempo Real — 10 min)</option>
            <option value="5" ${ctx.state.timeScale === 5 ? 'selected' : ''}>5x (Acelerado — 2 min)</option>
            <option value="15" ${ctx.state.timeScale === 15 ? 'selected' : ''}>15x (Demonstração Rápida — 40 s)</option>
          </select>
        </label>
        <label class="field-block" style="flex:1;">Modo Reposição (Pseudônimo)
          <input type="text" id="doc-rep" placeholder="Ex: Squad02_A3_Rep" value="${s.modoReposicao ? escapeHtml(s.equipe) : ''}" />
        </label>
      </div>

      <div id="doc-load-msg"></div>

      <div class="ihm-section-actions">
        <button class="btn-secondary" id="btn-doc-apply-rep">Ativar Reposição</button>
        <label class="btn-secondary file-btn">Carregar .simlab<input type="file" id="doc-load-simlab" accept=".simlab,.json" hidden/></label>
        <button class="btn-danger" id="btn-doc-reset">Resetar Sessão Local</button>
      </div>
    `);

    const wireInj = (id, fn) => {
      const el = document.getElementById(id);
      if (el) el.onclick = () => { fn(); ctx.syncWorldFromSession(); renderTeacherDashboard(); };
    };
    wireInj('btn-inj-sensor', () => ctx.simEngine?.injectFailure('sensor_linha_b'));
    wireInj('btn-inj-milkrun', () => ctx.simEngine?.injectFailure('milkrun_delay'));
    wireInj('btn-inj-temp', () => ctx.simEngine?.injectFailure('overtemp_nr12'));
    wireInj('btn-inj-total', () => ctx.simEngine?.injectFailure('total_crisis'));
    wireInj('btn-inj-norm', () => ctx.simEngine?.normalizeAll());

    document.getElementById('doc-timescale').onchange = (e) => { ctx.state.timeScale = Number(e.target.value); };
    document.getElementById('btn-doc-apply-rep').onclick = () => {
      const pseudo = document.getElementById('doc-rep').value.trim().replace(/[^a-zA-Z0-9_-]/g, '');
      if (pseudo) {
        ctx.session.equipe = pseudo;
        ctx.session.modoReposicao = true;
        ctx.session.historicoAuditoria = ctx.session.historicoAuditoria || [];
        ctx.session.historicoAuditoria.push({ ts: formatTimestamp(), evento: 'MODO_REPOSICAO', detalhe: pseudo });
        saveToLocalStorage(ctx.session);
        ctx.syncUI();
        renderTeacherDashboard();
      }
    };
    document.getElementById('doc-load-simlab').onchange = async (e) => {
      const file = e.target.files[0];
      if (!file) return;
      try {
        const { session, integrityOk } = parseAndVerifySimlabFile(await file.text());
        ctx.applyLoadedSession(session, integrityOk);
        renderTeacherDashboard();
      } catch (err) {
        const msgBox = document.getElementById('doc-load-msg');
        if (msgBox) msgBox.innerHTML = `<div class="ihm-alert">Erro ao carregar arquivo .simlab: ${escapeHtml(err.message)}</div>`;
      }
    };
    document.getElementById('btn-doc-reset').onclick = () => {
      clearLocalStorage();
      location.reload();
    };
  }

  return {
    open, close, openResumeChoiceModal, openLoginModal,
    openBriefingModal, openVestiarioIHM, openObstacleIHM, openTurnoPanel, openTeacherPanel
  };
}