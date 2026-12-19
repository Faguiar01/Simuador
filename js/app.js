/* Motor Compartilhado — Portal Docente SENAI & Visão do Aluno (5 Níveis) */

function escapeHtml(value) {
  return String(value ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function getParams() {
  return new URLSearchParams(window.location.search);
}

function getBasePath() {
  return window.location.pathname.includes("/aluno/") ? "../" : "";
}

function initThemeToggle() {
  const key = "senai_theme_mode";
  const saved = localStorage.getItem(key);
  if (saved === "light") document.body.classList.add("theme-light");

  const btn = document.getElementById("btn-theme-toggle");
  if (!btn) return;
  const syncLabel = () => {
    const isLight = document.body.classList.contains("theme-light");
    btn.textContent = isLight ? "🌙 Modo Escuro" : "☀️ Modo Projeção";
  };
  syncLabel();
  btn.addEventListener("click", () => {
    const isLight = document.body.classList.toggle("theme-light");
    localStorage.setItem(key, isLight ? "light" : "dark");
    syncLabel();
  });
}

document.addEventListener("DOMContentLoaded", initThemeToggle);

async function fetchJSON(path) {
  try {
    const res = await fetch(path);
    if (!res.ok) throw new Error(`HTTP ${res.status} ao carregar ${path}`);
    return await res.json();
  } catch (err) {
    const main = document.querySelector("main");
    if (main) {
      main.innerHTML = `
        <div class="alert-box">
          <strong>Erro ao carregar dados:</strong> Não foi possível ler <code>${escapeHtml(path)}</code>.<br>
          Se estiver testando localmente no VS Code, use o <strong>Live Server</strong> (abrir via <code>file://</code> bloqueia leitura de JSON). No GitHub Pages funciona direto.<br>
          <small style="opacity:0.8">Detalhe técnico: ${escapeHtml(err.message)}</small>
        </div>
      `;
    }
    throw err;
  }
}

function showToast(msg) {
  let toast = document.getElementById("toast");
  if (!toast) {
    toast = document.createElement("div");
    toast.id = "toast";
    toast.className = "toast";
    toast.setAttribute("role", "status");
    toast.setAttribute("aria-live", "polite");
    document.body.appendChild(toast);
  }
  toast.textContent = msg;
  toast.style.display = "block";
  clearTimeout(toast._tid);
  toast._tid = setTimeout(() => { toast.style.display = "none"; }, 2600);
}

function getStorageKey(etapa, curso, uc) {
  return `jota_done_${etapa}_${curso}_${uc}`;
}

function getDoneList(etapa, curso, uc) {
  try {
    const parsed = JSON.parse(localStorage.getItem(getStorageKey(etapa, curso, uc)) || "[]");
    return Array.isArray(parsed) ? parsed : [];
  } catch {
    return [];
  }
}

function toggleDoneId(etapa, curso, uc, id) {
  const key = getStorageKey(etapa, curso, uc);
  let list = getDoneList(etapa, curso, uc);
  if (list.includes(id)) {
    list = list.filter((item) => item !== id);
  } else {
    list.push(id);
  }
  localStorage.setItem(key, JSON.stringify(list));
  return list;
}

function renderCriteriaListHtml(enc) {
  if (enc.criteriosCriticos?.length || enc.criteriosDesejaveis?.length) {
    const cr = (enc.criteriosCriticos || []).map(
      (c) => `<li><span class="crit-tag critical">CRÍTICO</span>${escapeHtml(c)}</li>`
    );
    const ds = (enc.criteriosDesejaveis || []).map(
      (d) => `<li><span class="crit-tag desirable">DESEJÁVEL</span>${escapeHtml(d)}</li>`
    );
    return [...cr, ...ds].join("");
  }
  return (enc.criterios || []).map((i) => `<li>${escapeHtml(i)}</li>`).join("");
}

function buildTeacherErpUrl(encId, basePrefix = "", tab = "") {
  const num = String(encId || 1).padStart(2, "0");
  let url = `${basePrefix}erp.html?enc=${num}` + (tab ? `&tab=${encodeURIComponent(tab)}` : "");
  if (window.PraxisPass) {
    url = window.PraxisPass.appendPassToUrl(url, Number(encId || 1));
  }
  return url;
}

function renderTemplatesAvaHtml(enc, basePrefix = "") {
  const tpls = enc.templatesAva || [];
  if (!tpls.length) {
    return `<p style="color:var(--text-muted);font-size:0.86rem;">Sem template específico vinculado a este encontro.</p>`;
  }
  const erpFormUrl = buildTeacherErpUrl(enc.id, basePrefix, "form");
  return tpls.map((t) => `
    <div class="ava-tpl-row">
      <div>
        <span class="badge cyan">${escapeHtml(t.id)} • .${escapeHtml(t.tipo)}</span>
        <strong style="margin-left:6px;">${escapeHtml(t.titulo)}</strong>
      </div>
      <div class="btn-row">
        <a class="btn btn-emerald" style="padding:6px 12px;font-size:0.78rem;" href="${escapeHtml(erpFormUrl)}" target="_blank" rel="noopener noreferrer">📋 Abrir no PRAXIS ERP ↗</a>
        <a class="btn btn-ghost" style="padding:6px 12px;font-size:0.78rem;" href="${basePrefix}templates-ava/arquivos/${encodeURIComponent(t.arquivo)}" download>📄 Baixar .${escapeHtml(t.tipo)}</a>
      </div>
    </div>
  `).join("");
}

function buildJotaPromptText(curso, trilha, enc) {
  const chefia = enc.jotaConfig?.chefia ? `\nChefia/Personagem: ${enc.jotaConfig.chefia}` : "";
  return `Você é o JOTA, mentor industrial do SENAI Joinville (${curso.nome} - UC ${trilha.ucNome}).${chefia}
Encontro ${String(enc.id).padStart(2, "0")}: ${enc.titulo}
Taxonomia de Bloom: ${enc.bloom} | Normas: ${enc.nr}
Dinâmica: ${enc.desafio || enc.dinamica}
Papel do JOTA: ${enc.jota || "Atuar em modo socrático sem entregar respostas prontas."}
Regras: Nunca entregue a resposta pronta ao aluno. Use perguntas socráticas, dicas graduais e conduza o raciocínio técnico com tom profissional e acolhedor.`;
}

/* ================= NÍVEL 1: PORTAL (index.html) ================= */
async function initPortal() {
  const base = getBasePath();
  const data = await fetchJSON(`${base}dados/catalogo.json`);
  const container = document.getElementById("etapas-container");
  let activeFilter = "all";

  document.querySelectorAll(".filter-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      document.querySelectorAll(".filter-btn").forEach((b) => b.classList.remove("active"));
      btn.classList.add("active");
      activeFilter = btn.dataset.filter;
      render();
    });
  });

  function render() {
    container.innerHTML = "";
    const etapas = activeFilter === "all"
      ? data.etapas
      : data.etapas.filter((e) => e.id === activeFilter);

    etapas.forEach((etapa) => {
      const sec = document.createElement("section");
      sec.innerHTML = `
        <div class="section-header" style="border-left-color:${escapeHtml(etapa.cor)}">
          <div class="section-title">${escapeHtml(etapa.nome)}</div>
          <div class="section-meta">${etapa.cursos.length} curso(s) cadastrado(s)</div>
        </div>
        <p class="card-desc" style="margin-bottom:14px;">${escapeHtml(etapa.descricao)}</p>
      `;

      const grid = document.createElement("div");
      grid.className = "grid-3";

      if (!etapa.cursos.length) {
        grid.innerHTML = `<div class="panel"><p class="card-desc">Nenhum curso publicado nesta etapa ainda.</p></div>`;
      } else {
        etapa.cursos.forEach((curso) => {
          const isAtivo = String(curso.status || "").toLowerCase().includes("ativo");
          const a = document.createElement("a");
          a.className = `card-link ${isAtivo ? "featured" : ""}`;
          a.href = `curso.html?etapa=${encodeURIComponent(etapa.id)}&curso=${encodeURIComponent(curso.id)}`;
          a.innerHTML = `
            <div>
              <div class="badges">
                <span class="badge ${isAtivo ? "emerald" : "cyan"}">${escapeHtml(curso.status)}</span>
                <span class="badge amber">${escapeHtml(curso.ch)}</span>
              </div>
              <div class="card-title">${escapeHtml(curso.nome)}</div>
              <p class="card-desc" style="margin-top:8px;">${escapeHtml(curso.resumo)}</p>
            </div>
            <div class="card-footer">
              <span>CBO ${escapeHtml(curso.cbo)} • Ver UCs</span>
              <span>&rarr;</span>
            </div>
          `;
          grid.appendChild(a);
        });
      }

      sec.appendChild(grid);
      container.appendChild(sec);
    });
  }

  render();
}

/* ================= NÍVEL 2: CURSO (curso.html) ================= */
async function initCurso() {
  const p = getParams();
  const etapa = p.get("etapa") || "aprendizagem";
  const cursoId = p.get("curso") || "assistente-producao";
  const base = getBasePath();

  const curso = await fetchJSON(`${base}dados/${etapa}/${cursoId}/curso.json`);
  document.title = `${curso.nome} — Portal SENAI`;

  document.getElementById("breadcrumb").innerHTML = `
    <a href="portal-docente.html">Portal Docente</a> &rsaquo;
    <span>${escapeHtml(curso.nome)}</span>
  `;

  document.getElementById("curso-nome").textContent = curso.nome;
  document.getElementById("curso-comp").textContent = curso.competenciaGeral;
  document.getElementById("curso-kpis").innerHTML = `
    <div class="kpi"><span>Ocupação</span><strong>${escapeHtml(curso.ocupacao)}</strong></div>
    <div class="kpi"><span>CBO</span><strong>${escapeHtml(curso.cbo)}</strong></div>
    <div class="kpi"><span>Carga Horária</span><strong>${escapeHtml(curso.cargaHoraria)}</strong></div>
    <div class="kpi"><span>Unidades Curriculares</span><strong>${curso.ucs.length} UCs</strong></div>
  `;

  const filtersEl = document.getElementById("mod-filters");
  filtersEl.innerHTML = `<button class="filter-btn active" data-mod="all">Todos os Módulos (${curso.ucs.length})</button>`;
  curso.modulos.forEach((m) => {
    filtersEl.innerHTML += `<button class="filter-btn" data-mod="${escapeHtml(m.id)}">${escapeHtml(m.nome)} (${escapeHtml(m.ch)})</button>`;
  });

  let activeMod = "all";
  filtersEl.querySelectorAll(".filter-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      filtersEl.querySelectorAll(".filter-btn").forEach((b) => b.classList.remove("active"));
      btn.classList.add("active");
      activeMod = btn.dataset.mod;
      renderUCs();
    });
  });

  function renderUCs() {
    const container = document.getElementById("ucs-container");
    container.innerHTML = "";
    const mods = activeMod === "all" ? curso.modulos : curso.modulos.filter((m) => m.id === activeMod);

    mods.forEach((mod) => {
      const sec = document.createElement("section");
      sec.innerHTML = `
        <div class="section-header">
          <div class="section-title">${escapeHtml(mod.nome)}</div>
          <div class="section-meta">${escapeHtml(mod.ch)}</div>
        </div>
      `;

      const grid = document.createElement("div");
      grid.className = "grid-3";

      curso.ucs.filter((u) => u.modulo === mod.id).forEach((uc) => {
        const hasTrilha = Boolean(uc.trilhaArquivo);
        const a = document.createElement("a");
        a.className = `card-link ${hasTrilha ? "featured" : ""}`;
        a.href = `uc.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(uc.id)}`;
        a.innerHTML = `
          <div>
            <div class="badges">
              <span class="badge ${hasTrilha ? "emerald" : "cyan"}">${escapeHtml(uc.ch)}</span>
              ${hasTrilha ? '<span class="badge emerald">Trilha JOTA Ativa</span>' : ""}
            </div>
            <div class="card-title">${escapeHtml(uc.nome)}</div>
            <p class="card-desc" style="margin-top:8px;">${escapeHtml(uc.objetivo)}</p>
          </div>
          <div class="card-footer">
            <span>Apresentação da UC</span>
            <span>&rarr;</span>
          </div>
        `;
        grid.appendChild(a);
      });

      sec.appendChild(grid);
      container.appendChild(sec);
    });
  }

  renderUCs();
}

/* ================= NÍVEL 3: APRESENTAÇÃO DA UC (uc.html) ================= */
async function initUC() {
  const p = getParams();
  const etapa = p.get("etapa") || "aprendizagem";
  const cursoId = p.get("curso") || "assistente-producao";
  const ucId = p.get("uc") || "aprimoramento-profissional";
  const base = getBasePath();

  const curso = await fetchJSON(`${base}dados/${etapa}/${cursoId}/curso.json`);
  const uc = curso.ucs.find((u) => u.id === ucId) || curso.ucs[0];
  const mod = curso.modulos.find((m) => m.id === uc.modulo);

  document.title = `${uc.nome} — ${curso.nome}`;

  document.getElementById("breadcrumb").innerHTML = `
    <a href="portal-docente.html">Portal Docente</a> &rsaquo;
    <a href="curso.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}">${escapeHtml(curso.nome)}</a> &rsaquo;
    <span>${escapeHtml(uc.nome)}</span>
  `;

  document.getElementById("uc-mod").textContent = mod ? mod.nome : "";
  document.getElementById("uc-ch").textContent = `Carga Horária: ${uc.ch}`;
  document.getElementById("uc-nome").textContent = uc.nome;
  document.getElementById("uc-objetivo").textContent = uc.objetivo;
  document.getElementById("uc-ambientes").textContent = uc.ambientes;

  const fill = (id, arr) => {
    document.getElementById(id).innerHTML = (arr || []).map((i) => `<li>${escapeHtml(i)}</li>`).join("");
  };
  fill("uc-capacidades", uc.capacidades);
  fill("uc-conhecimentos", uc.conhecimentos);
  fill("uc-bncc", uc.bncc);
  fill("uc-socio", uc.socioemocionais);

  const ctaBox = document.getElementById("trilha-cta");
  if (uc.trilhaArquivo) {
    ctaBox.className = "cta-box";
    ctaBox.innerHTML = `
      <span class="badge emerald" style="align-self:flex-start;">Mentor JOTA • Ativo</span>
      <p style="font-size:0.88rem;">Acesse a trilha interativa completa desta UC com todos os encontros, templates AVA e páginas individuais.</p>
      <a class="btn btn-emerald" href="trilha.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(uc.id)}">
        Acessar Trilha dos Encontros &rarr;
      </a>
    `;
  } else {
    ctaBox.className = "cta-box muted";
    ctaBox.innerHTML = `
      <span class="badge cyan" style="align-self:flex-start;">Trilha em Construção</span>
      <p style="font-size:0.85rem;color:var(--text-muted);">Esta UC ainda não possui o JSON de encontros vinculado.</p>
      <a class="btn btn-ghost" href="curso.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}">&larr; Voltar às UCs</a>
    `;
  }
}

/* ================= NÍVEL 4: TRILHA DO PROFESSOR (trilha.html) ================= */
async function initTrilha() {
  const p = getParams();
  const etapa = p.get("etapa") || "aprendizagem";
  const cursoId = p.get("curso") || "assistente-producao";
  const ucId = p.get("uc") || "aprimoramento-profissional";
  const base = getBasePath();

  const curso = await fetchJSON(`${base}dados/${etapa}/${cursoId}/curso.json`);
  const uc = curso.ucs.find((u) => u.id === ucId);
  const trilha = await fetchJSON(`${base}dados/${etapa}/${cursoId}/${uc.trilhaArquivo}`);
  const pastaAluno = trilha.pastaAluno || "aluno/aiap/aprimoramento";

  document.title = `Trilha JOTA — ${trilha.ucNome}`;
  document.getElementById("breadcrumb").innerHTML = `
    <a href="portal-docente.html">Portal Docente</a> &rsaquo;
    <a href="curso.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}">${escapeHtml(curso.nome)}</a> &rsaquo;
    <a href="uc.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(ucId)}">${escapeHtml(trilha.ucNome)}</a> &rsaquo;
    <span>Trilha de Encontros</span>
  `;

  document.getElementById("trilha-titulo").textContent = `Trilha Interativa — ${trilha.ucNome} (Mentor ${trilha.mentor})`;
  document.getElementById("trilha-sub").textContent = `${trilha.cursoNome} • ${trilha.cargaHoraria} • Clique em qualquer encontro para abrir o box de planejamento.`;

  const modalBackdrop = document.getElementById("modal-backdrop");
  let activeTemp = "all";
  let activeId = null;

  const filtersEl = document.getElementById("season-filters");
  filtersEl.innerHTML = `<button class="filter-btn active" data-t="all">Todos (${trilha.encontros.length})</button>`;
  trilha.temporadas.forEach((t) => {
    filtersEl.innerHTML += `<button class="filter-btn" data-t="${escapeHtml(t.id)}">Bloco ${escapeHtml(t.id)}</button>`;
  });

  filtersEl.querySelectorAll(".filter-btn").forEach((btn) => {
    btn.addEventListener("click", () => {
      filtersEl.querySelectorAll(".filter-btn").forEach((b) => b.classList.remove("active"));
      btn.classList.add("active");
      activeTemp = btn.dataset.t;
      renderBoard();
    });
  });

  function updateProgress() {
    const doneIds = getDoneList(etapa, cursoId, ucId);
    const pct = Math.round((doneIds.length / trilha.encontros.length) * 100);
    document.getElementById("progress-text").textContent = `${doneIds.length}/${trilha.encontros.length} concluídos (${pct}%)`;
    document.getElementById("progress-fill").style.width = `${pct}%`;
  }

  function renderBoard() {
    const doneIds = getDoneList(etapa, cursoId, ucId);
    const container = document.getElementById("board-container");
    container.innerHTML = "";
    const temps = activeTemp === "all"
      ? trilha.temporadas
      : trilha.temporadas.filter((t) => String(t.id) === String(activeTemp));

    temps.forEach((temp) => {
      const sec = document.createElement("section");
      sec.innerHTML = `
        <div class="section-header" style="border-left-color:${escapeHtml(temp.cor)}">
          <div class="section-title">${escapeHtml(temp.nome)}</div>
          <div class="section-meta">${escapeHtml(temp.meta)}</div>
        </div>
      `;

      const grid = document.createElement("div");
      grid.className = "grid-5";

      trilha.encontros.filter((e) => e.temporada === temp.id).forEach((enc) => {
        const isDone = doneIds.includes(enc.id);
        const card = document.createElement("article");
        card.className = `card-link ${isDone ? "done" : ""}`;
        card.style.cursor = "pointer";
        card.tabIndex = 0;
        card.setAttribute("role", "button");
        card.innerHTML = `
          <div>
            <div class="badges" style="justify-content:space-between;">
              <span class="badge cyan">ENC ${String(enc.id).padStart(2, "0")}</span>
              <span class="badge ${isDone ? "emerald" : "amber"}">${isDone ? "✓ Feito" : escapeHtml(enc.duracao)}</span>
            </div>
            <div class="card-title" style="font-size:0.93rem;">${escapeHtml(enc.titulo)}</div>
            <p class="card-desc" style="font-size:0.78rem;margin-top:6px;">${escapeHtml(enc.formato)}</p>
          </div>
          <div class="card-footer" style="font-size:0.74rem;">
            <span>${escapeHtml(enc.nr)}</span>
            <span>Ver box &rarr;</span>
          </div>
        `;
        card.addEventListener("click", () => openModal(enc.id));
        card.addEventListener("keydown", (e) => {
          if (e.key === "Enter" || e.key === " ") { e.preventDefault(); openModal(enc.id); }
        });
        grid.appendChild(card);
      });

      sec.appendChild(grid);
      container.appendChild(sec);
    });

    updateProgress();
  }

  function openModal(id) {
    const enc = trilha.encontros.find((e) => e.id === id);
    if (!enc) return;
    activeId = id;

    document.getElementById("m-season").textContent = `Bloco ${enc.temporada}`;
    document.getElementById("m-bloom").textContent = `Bloom: ${enc.bloom}`;
    document.getElementById("m-nr").textContent = enc.nr;
    document.getElementById("m-title").textContent = `Encontro ${String(enc.id).padStart(2, "0")} — ${enc.titulo}`;
    document.getElementById("m-dinamica").textContent = enc.desafio || enc.dinamica || "";
    const chefiaLabel = enc.jotaConfig?.chefia ? `[${enc.jotaConfig.chefia}] ` : "";
    document.getElementById("m-jota").textContent = chefiaLabel + (enc.jota || "Mentor JOTA atua em modo socrático neste encontro.");
    document.getElementById("m-entrega").textContent = enc.resultado || enc.entrega || "";

    const fill = (elId, arr) => {
      document.getElementById(elId).innerHTML = (arr || []).map((i) => `<li>${escapeHtml(i)}</li>`).join("");
    };
    fill("m-capacidades", enc.capacidades);
    fill("m-conhecimentos", enc.conhecimentos);
    document.getElementById("m-criterios").innerHTML = renderCriteriaListHtml(enc);

    const mTemplates = document.getElementById("m-templates");
    if (mTemplates) mTemplates.innerHTML = renderTemplatesAvaHtml(enc, base);

    const encNum = String(enc.id).padStart(2, "0");
    const openErpModal = document.getElementById("btn-open-erp-modal");
    if (openErpModal) openErpModal.href = buildTeacherErpUrl(enc.id, base);

    const passModalBtn = document.getElementById("btn-modal-pass");
    if (passModalBtn) passModalBtn.href = `docente-passes.html?enc=${encNum}`;

    const openDocenteBtn = document.getElementById("btn-open-docente");
    if (openDocenteBtn) {
      openDocenteBtn.href = `encontro.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(ucId)}&e=${enc.id}`;
    }

    const doneBtn = document.getElementById("btn-toggle-done");
    const isDone = getDoneList(etapa, cursoId, ucId).includes(id);
    doneBtn.textContent = isDone ? "✓ Encontro Concluído" : "Marcar como Concluído";
    doneBtn.classList.toggle("is-done", isDone);

    document.getElementById("btn-prev").disabled = id === 1;
    document.getElementById("btn-next").disabled = id === trilha.encontros.length;

    modalBackdrop.classList.add("open");
  }

  function closeModal() { modalBackdrop.classList.remove("open"); }

  document.getElementById("close-modal").addEventListener("click", closeModal);
  modalBackdrop.addEventListener("click", (e) => { if (e.target === modalBackdrop) closeModal(); });
  document.addEventListener("keydown", (e) => { if (e.key === "Escape") closeModal(); });
  document.getElementById("btn-prev").addEventListener("click", () => { if (activeId > 1) openModal(activeId - 1); });
  document.getElementById("btn-next").addEventListener("click", () => { if (activeId < trilha.encontros.length) openModal(activeId + 1); });

  document.getElementById("btn-toggle-done").addEventListener("click", () => {
    if (!activeId) return;
    toggleDoneId(etapa, cursoId, ucId, activeId);
    openModal(activeId);
    renderBoard();
  });

  document.getElementById("btn-copy-prompt").addEventListener("click", () => {
    const enc = trilha.encontros.find((e) => e.id === activeId);
    if (!enc) return;
    navigator.clipboard.writeText(buildJotaPromptText(curso, trilha, enc)).then(() => showToast("Prompt do JOTA copiado!"));
  });

  // Exportar / Importar progresso docente (portabilidade entre salas/computadores)
  const btnExportProg = document.getElementById("btn-export-progress");
  if (btnExportProg) {
    btnExportProg.addEventListener("click", () => {
      const payload = {
        formato: "SENAI_Portal_Progresso_UC",
        exportadoEm: new Date().toISOString(),
        etapa,
        curso: cursoId,
        uc: ucId,
        concluidos: getDoneList(etapa, cursoId, ucId)
      };
      const blob = new Blob([JSON.stringify(payload, null, 2)], { type: "application/json;charset=utf-8" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      a.href = url;
      a.download = `Progresso_${ucId}.json`;
      document.body.appendChild(a);
      a.click();
      setTimeout(() => { document.body.removeChild(a); URL.revokeObjectURL(url); }, 150);
      showToast("Progresso da turma exportado!");
    });
  }

  const inImportProg = document.getElementById("in-import-progress");
  if (inImportProg) {
    inImportProg.addEventListener("change", async (e) => {
      const f = e.target.files[0];
      if (!f) return;
      try {
        const parsed = JSON.parse(await f.text());
        if (!Array.isArray(parsed.concluidos)) throw new Error("Arquivo sem lista 'concluidos'.");
        localStorage.setItem(getStorageKey(etapa, cursoId, ucId), JSON.stringify(parsed.concluidos));
        renderBoard();
        showToast(`Progresso importado (${parsed.concluidos.length} encontros concluídos).`);
      } catch (err) {
        showToast(`Falha ao importar progresso: ${err.message}`);
      }
      inImportProg.value = "";
    });
  }

  renderBoard();
}

/* ================= NÍVEL 5: PÁGINA DO ENCONTRO DOCENTE (encontro.html) ================= */
async function initEncontro() {
  const p = getParams();
  const etapa = p.get("etapa") || "aprendizagem";
  const cursoId = p.get("curso") || "assistente-producao";
  const ucId = p.get("uc") || "aprimoramento-profissional";
  const encId = Number(p.get("e") || 1);
  const base = getBasePath();

  const curso = await fetchJSON(`${base}dados/${etapa}/${cursoId}/curso.json`);
  const uc = curso.ucs.find((u) => u.id === ucId);
  const trilha = await fetchJSON(`${base}dados/${etapa}/${cursoId}/${uc.trilhaArquivo}`);
  const enc = trilha.encontros.find((e) => e.id === encId) || trilha.encontros[0];
  const temp = trilha.temporadas.find((t) => t.id === enc.temporada);
  const pastaAluno = trilha.pastaAluno || "aluno/aiap/aprimoramento";
  const encNum = String(enc.id).padStart(2, "0");

  document.title = `Encontro ${encNum} — ${enc.titulo} | SENAI`;

  const setText = (id, val) => {
    const el = document.getElementById(id);
    if (el && val !== undefined) el.textContent = val;
  };

  const bc = document.getElementById("breadcrumb");
  if (bc) {
    bc.innerHTML = `
      <a href="${base}portal-docente.html">Portal Docente</a> &rsaquo;
      <a href="${base}curso.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}">${escapeHtml(curso.nome)}</a> &rsaquo;
      <a href="${base}trilha.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(ucId)}">Trilha da UC</a> &rsaquo;
      <span>Encontro ${encNum}</span>
    `;
  }

  setText("enc-temp", temp ? `Bloco ${temp.id}` : "");
  setText("enc-bloom", `Bloom: ${enc.bloom || ""}`);
  setText("enc-nr", enc.nr);
  setText("enc-formato", enc.formato);
  setText("enc-titulo", `Encontro ${encNum} — ${enc.titulo}`);
  setText("enc-dinamica", enc.dinamica || enc.desafio || "");
  const chefiaPrefix = enc.jotaConfig?.chefia ? `[${enc.jotaConfig.chefia}] ` : "";
  setText("enc-jota", chefiaPrefix + (enc.jota || "Mentor JOTA atua em modo socrático neste encontro."));
  setText("enc-entrega", enc.entrega || enc.resultado || "");

  const fill = (id, arr) => {
    const el = document.getElementById(id);
    if (el) el.innerHTML = (arr || []).map((i) => `<li>${escapeHtml(i)}</li>`).join("");
  };
  fill("enc-capacidades", enc.capacidades);
  fill("enc-conhecimentos", enc.conhecimentos);

  const critEl = document.getElementById("enc-criterios");
  if (critEl) critEl.innerHTML = renderCriteriaListHtml(enc);

  const tplEl = document.getElementById("enc-templates");
  if (tplEl) tplEl.innerHTML = renderTemplatesAvaHtml(enc, base);

  const openErpBtn = document.getElementById("btn-open-erp");
  if (openErpBtn) {
    openErpBtn.href = buildTeacherErpUrl(enc.id, base);
  }
  const passBtn = document.getElementById("btn-enc-pass");
  if (passBtn) {
    passBtn.href = `${base}docente-passes.html?enc=${encNum}`;
  }

  const copyPromptBtn = document.getElementById("btn-copy-prompt");
  if (copyPromptBtn) {
    copyPromptBtn.addEventListener("click", () => {
      navigator.clipboard.writeText(buildJotaPromptText(curso, trilha, enc)).then(() => showToast("Prompt do JOTA copiado!"));
    });
  }

  const doneBtn = document.getElementById("btn-done");
  if (doneBtn) {
    function syncDoneBtn() {
      const isDone = getDoneList(etapa, cursoId, ucId).includes(enc.id);
      doneBtn.textContent = isDone ? "✓ Concluído" : "Marcar como Concluído";
      doneBtn.classList.toggle("is-done", isDone);
    }
    syncDoneBtn();

    doneBtn.addEventListener("click", () => {
      toggleDoneId(etapa, cursoId, ucId, enc.id);
      syncDoneBtn();
      showToast("Status do encontro atualizado!");
    });
  }

  const copyLinkBtn = document.getElementById("btn-copy-link");
  if (copyLinkBtn) {
    copyLinkBtn.addEventListener("click", () => {
      navigator.clipboard.writeText(window.location.href).then(() => showToast("Link direto deste encontro copiado!"));
    });
  }

  const prevBtn = document.getElementById("btn-prev");
  const nextBtn = document.getElementById("btn-next");
  if (prevBtn) {
    if (enc.id > 1) {
      prevBtn.href = `encontro.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(ucId)}&e=${enc.id - 1}`;
    } else {
      prevBtn.style.opacity = "0.4";
      prevBtn.style.pointerEvents = "none";
    }
  }

  if (nextBtn) {
    if (enc.id < trilha.encontros.length) {
      nextBtn.href = `encontro.html?etapa=${encodeURIComponent(etapa)}&curso=${encodeURIComponent(cursoId)}&uc=${encodeURIComponent(ucId)}&e=${enc.id + 1}`;
    } else {
      nextBtn.style.opacity = "0.4";
      nextBtn.style.pointerEvents = "none";
    }
  }
}
