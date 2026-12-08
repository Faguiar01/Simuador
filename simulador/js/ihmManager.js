import {
  validateBlockKey, validateTeacherPassword, evaluateCriteria,
  computeDowntimeSummary, exportParadasCSV, exportSimlabFile,
  parseAndVerifySimlabFile, saveToLocalStorage, clearLocalStorage,
  createInitialSession, formatTimestamp
} from './dataEngine.js';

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

    open('Sessão Encontrada neste Computador — PraxisVirtual', `
      <div class="ihm-info">
        Foi detectado um progresso salvo automaticamente neste navegador:<br/>
        <b>Equipe:</b> ${s.equipe} &nbsp;|&nbsp; <b>Rodada:</b> Bloco 1 (${s.rodadaAtual}) &nbsp;|&nbsp; <b>EPIs NR-6:</b> ${s.epiEquipado ? 'Equipados' : 'Pendente'} &nbsp;|&nbsp; <b>5S:</b> ${insp}/8 insp., ${fix}/8 corr.
      </div>
      <p style="margin-top:12px;">Se você é de outro turno ou outra equipe usando este computador do laboratório, inicie um novo Squad ou carregue seu arquivo <code>.simlab</code>.</p>
      <div class="ihm-actions space-between" style="margin-top:18px;">
        <button class="btn-secondary" id="btn-new-squad">Iniciar Novo Squad / Trocar Turno</button>
        <button class="btn-success" id="btn-resume-saved">Continuar Sessão (${s.equipe})</button>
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
    open('Acesso à Planta Simulada — PraxisVirtual (LGPD)', `
      <p class="ihm-lead">Identifique sua equipe apenas pelo código do Squad (sem nomes pessoais).</p>

      <label class="field-block" style="margin-top:12px;">Código do Squad
        <input type="text" id="in-squad" value="${s.equipe}" placeholder="Ex: Squad_01" autocomplete="off" />
      </label>

      <details id="login-advanced" style="margin-top:14px; border:1px solid rgba(148,163,184,0.25); border-radius:8px; padding:10px 12px; background:rgba(15,23,42,0.45);">
        <summary style="cursor:pointer; font-size:0.85rem; color:#94a3b8; user-select:none;">
          Configurar equipe / Retomar .simlab
        </summary>
        <div style="margin-top:12px;">
          <p style="font-size:0.8rem; color:#94a3b8; margin-bottom:8px;">Papéis rotativos (pseudônimos padrão A1–A5):</p>
          <div class="roles-grid">
            <label>LT (Tempo)<input type="text" id="r-lt" value="${s.papeis.LT || 'A1'}" maxlength="6"/></label>
            <label>RT (Relator)<input type="text" id="r-rt" value="${s.papeis.RT || 'A2'}" maxlength="6"/></label>
            <label>SST/5S<input type="text" id="r-sst" value="${s.papeis.SST || 'A3'}" maxlength="6"/></label>
            <label>F4 (4.0)<input type="text" id="r-f4" value="${s.papeis.F4 || 'A4'}" maxlength="6"/></label>
            <label>PV (Porta-voz)<input type="text" id="r-pv" value="${s.papeis.PV || 'A5'}" maxlength="6"/></label>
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
        document.getElementById('login-msg').innerHTML = `<div class="ihm-alert">${err.message}</div>`;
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
      ctx.session.papeis = {
        LT: (document.getElementById('r-lt')?.value || '').trim() || 'A1',
        RT: (document.getElementById('r-rt')?.value || '').trim() || 'A2',
        SST: (document.getElementById('r-sst')?.value || '').trim() || 'A3',
        F4: (document.getElementById('r-f4')?.value || '').trim() || 'A4',
        PV: (document.getElementById('r-pv')?.value || '').trim() || 'A5'
      };
      ctx.session.autenticado = true;
      saveToLocalStorage(ctx.session);
      ctx.syncUI();
      openBriefingModal();
    };
  }

  function openBriefingModal() {
    open('BRIEFING DO SUPERVISOR DE TURNO — PLANTA PRAXISVIRTUAL (TURNO 1 → 2)', `
      <div class="briefing-box">
        <p>"Bem-vindos à <b>Planta Industrial PraxisVirtual</b>. Na última semana, nossas três linhas de montagem (<b>A, B e C</b>) sofreram quedas severas de produtividade na troca de turno.</p>
        <p style="margin-top:10px;">Antes de entrar no galpão, caminhem até o <b>círculo luminoso [E]</b> da <b>Central de EPIs (NR-6)</b> no Vestiário e equipem os EPIs obrigatórios. Em seguida, inspecionem corredores, hidrantes e linhas de produção, identifiquem obstruções e falhas de 5S e registrem os motivos de parada da planta.</p>
        <p style="margin-top:10px;color:#fbbf24;"><b>Meta da equipe:</b> reduzir o tempo total de paradas em pelo menos <b>30%</b>."</p>
      </div>
      <div class="ihm-actions">
        <button class="btn-success" id="btn-start-mission">Iniciar Missão no Vestiário</button>
      </div>
    `, true);
    document.getElementById('btn-start-mission').onclick = () => close();
  }

  function openVestiarioIHM() {
    const s = ctx.session;
    open('IHM Vestiário — Seleção de EPIs Obrigatórios (NR-6)', `
      <p>Selecione exatamente os <b>3 EPIs obrigatórios com CA válido</b> e descarte itens inadequados ou danificados para liberar o <b>Portao_Bloco1_EPI</b>:</p>
      <div class="ihm-checklist">
        <label class="ihm-item"><input type="checkbox" id="epi-calcado" ${s.epiEquipado ? 'checked' : ''}> Calçado de segurança com biqueira (CA válido)</label>
        <label class="ihm-item"><input type="checkbox" id="epi-oculos" ${s.epiEquipado ? 'checked' : ''}> Óculos de proteção incolor (CA válido)</label>
        <label class="ihm-item"><input type="checkbox" id="epi-auricular" ${s.epiEquipado ? 'checked' : ''}> Protetor auricular tipo plug/concha (CA válido)</label>
        <label class="ihm-item"><input type="checkbox" id="epi-bad1"> Óculos riscado sem CA (item danificado)</label>
        <label class="ihm-item"><input type="checkbox" id="epi-bad2"> Luva de malha rasgada (sem proteção)</label>
        <label class="ihm-item"><input type="checkbox" id="epi-bad3"> Boné de tecido comum (não é EPI)</label>
      </div>
      <label class="field-block">Justificativa técnica NR-6 (obrigatória):
        <input type="text" id="epi-just" value="${s.epiJustificativa || ''}" placeholder="Ex: Proteção contra impacto nos pés, projeção de partículas e ruído industrial" />
      </label>
      <div id="epi-msg"></div>
      <div class="ihm-actions">
        <button class="btn-success" id="btn-confirm-epi">Validar EPIs e Abrir Portão B1</button>
      </div>
    `);

    document.getElementById('btn-confirm-epi').onclick = () => {
      const ok = document.getElementById('epi-calcado').checked &&
                 document.getElementById('epi-oculos').checked &&
                 document.getElementById('epi-auricular').checked;
      const bad = document.getElementById('epi-bad1').checked ||
                  document.getElementById('epi-bad2').checked ||
                  document.getElementById('epi-bad3').checked;
      const just = document.getElementById('epi-just').value.trim();

      if (!ok || bad) {
        document.getElementById('epi-msg').innerHTML = `<div class="ihm-alert">NR-6 não atendida: marque apenas os 3 EPIs obrigatórios com CA válido e descarte itens danificados/inadequados.</div>`;
        return;
      }
      if (just.length < 10) {
        document.getElementById('epi-msg').innerHTML = `<div class="ihm-alert">Preencha uma justificativa técnica NR-6 antes de prosseguir.</div>`;
        return;
      }

      ctx.session.epiEquipado = true;
      ctx.session.epiJustificativa = just;
      evaluateCriteria(ctx.session, ctx.cenario);
      saveToLocalStorage(ctx.session);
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
        <button class="btn-secondary" id="btn-export-png">Salvar Espaguete (PNG)</button>
        <button class="btn-primary" id="btn-save-simlab">Salvar Estado (.simlab)</button>
      </div>

      ${resumo.metaAtingida ? `
        <div class="ava-card">
          <h4>Meta do Bloco 1 Atingida (Redução ≥ 30%) — Orientação de Entrega no AVA</h4>
          <p>Anexe na tarefa do Bloco 1 no AVA da turma: <b>1)</b> CSVs Paradas (Antes e Depois) para o Gráfico de Pareto; <b>2)</b> Imagem PNG do Diagrama Espaguete; <b>3)</b> Arquivo <b>PraxisVirtual_${s.equipe}_B1.simlab</b>; <b>4)</b> APR e Ficha Técnica SP1.</p>
        </div>` : ''}
    `);

    document.getElementById('btn-toggle-round').onclick = () => {
      ctx.session.rodadaAtual = ctx.session.rodadaAtual === 'Antes' ? 'Depois' : 'Antes';
      ctx.session.rodadaStatus = 'nao_iniciada';
      ctx.session.tempoDecorridoSeg = 0;
      saveToLocalStorage(ctx.session);
      ctx.syncUI();
      openTurnoPanel();
    };
    document.getElementById('btn-start-timer').onclick = () => {
      ctx.session.rodadaStatus = ctx.session.rodadaStatus === 'em_andamento' ? 'pausada' : 'em_andamento';
      ctx.syncUI();
      openTurnoPanel();
    };
    document.getElementById('btn-csv-antes').onclick = () => exportParadasCSV(ctx.session, ctx.cenario, 'Antes');
    document.getElementById('btn-csv-depois').onclick = () => exportParadasCSV(ctx.session, ctx.cenario, 'Depois');
    document.getElementById('btn-export-png').onclick = () => ctx.exportSpaghettiPNG();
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
    open('Painel Docente — Controle de Aula & Evidências C1–C6', `
      ${s.adulterado ? `<div class="ihm-alert"><b>AVISO DE INTEGRIDADE:</b> O arquivo .simlab carregado falhou na verificação SHA-256. Evidência <b>C6_Etica = ADULTERADO</b>.</div>` : `<div class="ihm-info">Integridade SHA-256 do estado: <b>VÁLIDA</b> | Equipe: <b>${s.equipe}</b></div>`}

      <div class="kpi-grid" style="margin-top:10px;">
        <div class="kpi-box"><small>C1 (SST/NR-12)</small><strong>${c.C1_SST_NR12}</strong></div>
        <div class="kpi-box"><small>C2 (QUALIDADE)</small><strong>${c.C2_Qualidade}</strong></div>
        <div class="kpi-box"><small>C3 (FLUXO)</small><strong>${c.C3_Fluxo}</strong></div>
        <div class="kpi-box"><small>C4 (CONAMA)</small><strong>${c.C4_CONAMA}</strong></div>
        <div class="kpi-box"><small>C5 (CAUSA RAIZ)</small><strong>${c.C5_CausaRaiz}</strong></div>
        <div class="kpi-box"><small>C6 (ÉTICA/HASH)</small><strong>${c.C6_Etica}</strong></div>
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
          <input type="text" id="doc-rep" placeholder="Ex: Squad02_A3_Rep" value="${s.modoReposicao ? s.equipe : ''}" />
        </label>
      </div>

      <div class="ihm-section-actions">
        <button class="btn-secondary" id="btn-doc-apply-rep">Ativar Reposição</button>
        <label class="btn-secondary file-btn">Carregar .simlab<input type="file" id="doc-load-simlab" accept=".simlab,.json" hidden/></label>
        <button class="btn-danger" id="btn-doc-reset">Resetar Sessão Local</button>
      </div>
    `);

    document.getElementById('doc-timescale').onchange = (e) => { ctx.state.timeScale = Number(e.target.value); };
    document.getElementById('btn-doc-apply-rep').onclick = () => {
      const pseudo = document.getElementById('doc-rep').value.trim();
      if (pseudo) {
        ctx.session.equipe = pseudo;
        ctx.session.modoReposicao = true;
        ctx.session.historicoAuditoria.push({ ts: formatTimestamp(), evento: 'MODO_REPOSICAO', detalhe: pseudo });
        saveToLocalStorage(ctx.session);
        ctx.syncUI();
        renderTeacherDashboard();
      }
    };
    document.getElementById('doc-load-simlab').onchange = async (e) => {
      const file = e.target.files[0];
      if (!file) return;
      const { session, integrityOk } = parseAndVerifySimlabFile(await file.text());
      ctx.applyLoadedSession(session, integrityOk);
      renderTeacherDashboard();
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