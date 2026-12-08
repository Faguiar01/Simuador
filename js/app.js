/* Motor Compartilhado — Portal Docente SENAI & Visão do Aluno (5 Níveis) */

function getParams() {
  return new URLSearchParams(window.location.search);
}

function getBasePath() {
  return window.location.pathname.includes("/aluno/") ? "../" : "";
}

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
          <strong>Erro ao carregar dados:</strong> Não foi possível ler <code>${path}</code>.<br>
          Se estiver testando localmente no VS Code, use o <strong>Live Server</strong> (abrir via <code>file://</code> bloqueia leitura de JSON). No GitHub Pages funciona direto.<br>
          <small style="opacity:0.8">Detalhe técnico: ${err.message}</small>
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
    document.body.appendChild(toast);
  }
  toast.textContent = msg;
  toast.style.display = "block";
  setTimeout(() => { toast.style.display = "none"; }, 2400);
}

function getStorageKey(etapa, curso, uc) {
  return `jota_done_${etapa}_${curso}_${uc}`;
}

function getDoneList(etapa, curso, uc) {
  return JSON.parse(localStorage.getItem(getStorageKey(etapa, curso, uc)) || "[]");
}

function toggleDoneId(etapa, curso, uc, id) {
  const key = getStorageKey(etapa, curso, uc);
  let list = getDoneList(etapa, curso, uc);
  if (list.includes(id)) {
    list = list.filter(item => item !== id);
  } else {
    list.push(id);
  }
  localStorage.setItem(key, JSON.stringify(list));
  return list;
}

/* ================= NÍVEL 1: PORTAL (index.html) ================= */
async function initPortal() {
  const base = getBasePath();
  const data = await fetchJSON(`${base}dados/catalogo.json`);
  const container = document.getElementById("etapas-container");
  let activeFilter = "all";

  document.querySelectorAll(".filter-btn").forEach(btn => {
    btn.addEventListener("click", () => {
      document.querySelectorAll(".filter-btn").forEach(b => b.classList.remove("active"));
      btn.classList.add("active");
      activeFilter = btn.dataset.filter;
      render();
    });
  });

  function render() {
    container.innerHTML = "";
    const etapas = activeFilter === "all"
      ? data.etapas
      : data.etapas.filter(e => e.id === activeFilter);

    etapas.forEach(etapa => {
      const sec = document.createElement("section");
      sec.innerHTML = `
        <div class="section-header" style="border-left-color:${etapa.cor}">
          <div class="section-title">${etapa.nome}</div>
          <div class="section-meta">${etapa.cursos.length} curso(s) cadastrado(s)</div>
        </div>
        <p class="card-desc" style="margin-bottom:14px;">${etapa.descricao}</p>
      `;

      const grid = document.createElement("div");
      grid.className = "grid-3";

      etapa.cursos.forEach(curso => {
        const isAtivo = curso.status.toLowerCase().includes("ativo");
        const a = document.createElement("a");
        a.className = `card-link ${isAtivo ? "featured" : ""}`;
        a.href = `curso.html?etapa=${etapa.id}&curso=${curso.id}`;
        a.innerHTML = `
          <div>
            <div class="badges">
              <span class="badge ${isAtivo ? "emerald" : "cyan"}">${curso.status}</span>
              <span class="badge amber">${curso.ch}</span>
            </div>
            <div class="card-title">${curso.nome}</div>
            <p class="card-desc" style="margin-top:8px;">${curso.resumo}</p>
          </div>
          <div class="card-footer">
            <span>CBO ${curso.cbo} • Ver UCs</span>
            <span>&rarr;</span>
          </div>
        `;
        grid.appendChild(a);
      });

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
    <a href="index.html">Portal</a> &rsaquo;
    <span>${curso.nome}</span>
  `;

  document.getElementById("curso-nome").textContent = curso.nome;
  document.getElementById("curso-comp").textContent = curso.competenciaGeral;
  document.getElementById("curso-kpis").innerHTML = `
    <div class="kpi"><span>Ocupação</span><strong>${curso.ocupacao}</strong></div>
    <div class="kpi"><span>CBO</span><strong>${curso.cbo}</strong></div>
    <div class="kpi"><span>Carga Horária</span><strong>${curso.cargaHoraria}</strong></div>
    <div class="kpi"><span>Unidades Curriculares</span><strong>${curso.ucs.length} UCs</strong></div>
  `;

  const filtersEl = document.getElementById("mod-filters");
  filtersEl.innerHTML = `<button class="filter-btn active" data-mod="all">Todos os Módulos (${curso.ucs.length})</button>`;
  curso.modulos.forEach(m => {
    filtersEl.innerHTML += `<button class="filter-btn" data-mod="${m.id}">${m.nome} (${m.ch})</button>`;
  });

  let activeMod = "all";
  filtersEl.querySelectorAll(".filter-btn").forEach(btn => {
    btn.addEventListener("click", () => {
      filtersEl.querySelectorAll(".filter-btn").forEach(b => b.classList.remove("active"));
      btn.classList.add("active");
      activeMod = btn.dataset.mod;
      renderUCs();
    });
  });

  function renderUCs() {
    const container = document.getElementById("ucs-container");
    container.innerHTML = "";
    const mods = activeMod === "all" ? curso.modulos : curso.modulos.filter(m => m.id === activeMod);

    mods.forEach(mod => {
      const sec = document.createElement("section");
      sec.innerHTML = `
        <div class="section-header">
          <div class="section-title">${mod.nome}</div>
          <div class="section-meta">${mod.ch}</div>
        </div>
      `;

      const grid = document.createElement("div");
      grid.className = "grid-3";

      curso.ucs.filter(u => u.modulo === mod.id).forEach(uc => {
        const hasTrilha = Boolean(uc.trilhaArquivo);
        const a = document.createElement("a");
        a.className = `card-link ${hasTrilha ? "featured" : ""}`;
        a.href = `uc.html?etapa=${etapa}&curso=${cursoId}&uc=${uc.id}`;
        a.innerHTML = `
          <div>
            <div class="badges">
              <span class="badge ${hasTrilha ? "emerald" : "cyan"}">${uc.ch}</span>
              ${hasTrilha ? '<span class="badge emerald">Trilha JOTA Ativa</span>' : ''}
            </div>
            <div class="card-title">${uc.nome}</div>
            <p class="card-desc" style="margin-top:8px;">${uc.objetivo}</p>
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
  const uc = curso.ucs.find(u => u.id === ucId) || curso.ucs[0];
  const mod = curso.modulos.find(m => m.id === uc.modulo);

  document.title = `${uc.nome} — ${curso.nome}`;

  document.getElementById("breadcrumb").innerHTML = `
    <a href="index.html">Portal</a> &rsaquo;
    <a href="curso.html?etapa=${etapa}&curso=${cursoId}">${curso.nome}</a> &rsaquo;
    <span>${uc.nome}</span>
  `;

  document.getElementById("uc-mod").textContent = mod ? mod.nome : "";
  document.getElementById("uc-ch").textContent = `Carga Horária: ${uc.ch}`;
  document.getElementById("uc-nome").textContent = uc.nome;
  document.getElementById("uc-objetivo").textContent = uc.objetivo;
  document.getElementById("uc-ambientes").textContent = uc.ambientes;

  const fill = (id, arr) => {
    document.getElementById(id).innerHTML = (arr || []).map(i => `<li>${i}</li>`).join("");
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
      <p style="font-size:0.88rem;">Acesse a trilha interativa completa desta UC com todos os encontros, dinâmicas e páginas individuais.</p>
      <a class="btn btn-emerald" href="trilha.html?etapa=${etapa}&curso=${cursoId}&uc=${uc.id}">
        Acessar Trilha dos Encontros &rarr;
      </a>
    `;
  } else {
    ctaBox.className = "cta-box muted";
    ctaBox.innerHTML = `
      <span class="badge cyan" style="align-self:flex-start;">Trilha em Construção</span>
      <p style="font-size:0.85rem;color:var(--text-muted);">Esta UC ainda não possui o JSON de encontros vinculado.</p>
      <a class="btn btn-ghost" href="curso.html?etapa=${etapa}&curso=${cursoId}">&larr; Voltar às UCs</a>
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
  const uc = curso.ucs.find(u => u.id === ucId);
  const trilha = await fetchJSON(`${base}dados/${etapa}/${cursoId}/${uc.trilhaArquivo}`);

  document.title = `Trilha JOTA — ${trilha.ucNome}`;
  document.getElementById("breadcrumb").innerHTML = `
    <a href="index.html">Portal</a> &rsaquo;
    <a href="curso.html?etapa=${etapa}&curso=${cursoId}">${curso.nome}</a> &rsaquo;
    <a href="uc.html?etapa=${etapa}&curso=${cursoId}&uc=${ucId}">${trilha.ucNome}</a> &rsaquo;
    <span>Trilha de Encontros</span>
  `;

  document.getElementById("trilha-titulo").textContent = `Trilha Interativa — ${trilha.ucNome} (Mentor ${trilha.mentor})`;
  document.getElementById("trilha-sub").textContent = `${trilha.cursoNome} • ${trilha.cargaHoraria} • Clique em qualquer encontro para abrir o box de planejamento.`;

  const modalBackdrop = document.getElementById("modal-backdrop");
  let activeTemp = "all";
  let activeId = null;

  const filtersEl = document.getElementById("season-filters");
  filtersEl.innerHTML = `<button class="filter-btn active" data-t="all">Todas (${trilha.encontros.length})</button>`;
  trilha.temporadas.forEach(t => {
    filtersEl.innerHTML += `<button class="filter-btn" data-t="${t.id}">Temporada ${t.id}</button>`;
  });

  filtersEl.querySelectorAll(".filter-btn").forEach(btn => {
    btn.addEventListener("click", () => {
      filtersEl.querySelectorAll(".filter-btn").forEach(b => b.classList.remove("active"));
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
      : trilha.temporadas.filter(t => String(t.id) === String(activeTemp));

    temps.forEach(temp => {
      const sec = document.createElement("section");
      sec.innerHTML = `
        <div class="section-header" style="border-left-color:${temp.cor}">
          <div class="section-title">${temp.nome}</div>
          <div class="section-meta">${temp.meta}</div>
        </div>
      `;

      const grid = document.createElement("div");
      grid.className = "grid-5";

      trilha.encontros.filter(e => e.temporada === temp.id).forEach(enc => {
        const isDone = doneIds.includes(enc.id);
        const card = document.createElement("article");
        card.className = `card-link ${isDone ? "done" : ""}`;
        card.style.cursor = "pointer";
        card.innerHTML = `
          <div>
            <div class="badges" style="justify-content:space-between;">
              <span class="badge cyan">ENC ${String(enc.id).padStart(2, "0")}</span>
              <span class="badge ${isDone ? "emerald" : "amber"}">${isDone ? "✓ Feito" : enc.duracao}</span>
            </div>
            <div class="card-title" style="font-size:0.93rem;">${enc.titulo}</div>
            <p class="card-desc" style="font-size:0.78rem;margin-top:6px;">${enc.formato}</p>
          </div>
          <div class="card-footer" style="font-size:0.74rem;">
            <span>${enc.nr}</span>
            <span>Ver box &rarr;</span>
          </div>
        `;
        card.addEventListener("click", () => openModal(enc.id));
        grid.appendChild(card);
      });

      sec.appendChild(grid);
      container.appendChild(sec);
    });

    updateProgress();
  }

  function openModal(id) {
    const enc = trilha.encontros.find(e => e.id === id);
    if (!enc) return;
    activeId = id;

    document.getElementById("m-season").textContent = `Temporada ${enc.temporada}`;
    document.getElementById("m-bloom").textContent = `Bloom: ${enc.bloom}`;
    document.getElementById("m-nr").textContent = enc.nr;
    document.getElementById("m-title").textContent = `Encontro ${String(enc.id).padStart(2, "0")} — ${enc.titulo}`;
    document.getElementById("m-dinamica").textContent = enc.desafio || enc.dinamica || "";
    document.getElementById("m-jota").textContent = enc.jota || "Mentor JOTA atua em modo socrático neste encontro.";
    document.getElementById("m-entrega").textContent = enc.resultado || enc.entrega || "";

    const fill = (elId, arr) => {
      document.getElementById(elId).innerHTML = (arr || []).map(i => `<li>${i}</li>`).join("");
    };
    fill("m-capacidades", enc.capacidades);
    fill("m-conhecimentos", enc.conhecimentos);
    fill("m-criterios", enc.criterios);

    const encNum = String(enc.id).padStart(2, "0");
const alunoRelPath = `aluno/aiap/aprimoramento/encontro-${encNum}.html`;
document.getElementById("btn-open-aluno").href = alunoRelPath;

const copyAlunoBtn = document.getElementById("btn-copy-aluno-link");
if (copyAlunoBtn) {
  copyAlunoBtn.onclick = () => {
    const fullUrl = new URL(alunoRelPath, window.location.href).href;
    navigator.clipboard.writeText(fullUrl).then(() => showToast(`Link do Encontro ${encNum} copiado!`));
  };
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
    const enc = trilha.encontros.find(e => e.id === activeId);
    if (!enc) return;
    const promptText = `Você é o JOTA, mentor industrial do SENAI Joinville (${curso.nome} - UC ${trilha.ucNome}).
Encontro ${String(enc.id).padStart(2, "0")}: ${enc.titulo}
Taxonomia de Bloom: ${enc.bloom} | Normas: ${enc.nr}
Dinâmica: ${enc.desafio || enc.dinamica}
Papel do JOTA: ${enc.jota || "Atuar em modo socrático sem entregar respostas prontas."}
Regras: Nunca entregue a resposta pronta ao aluno. Use perguntas socráticas, dicas graduais e conduza o raciocínio técnico com tom profissional e acolhedor.`;
    navigator.clipboard.writeText(promptText).then(() => showToast("Prompt do JOTA copiado!"));
  });

  renderBoard();
}

/* ================= NÍVEL 5: PÁGINA DO ENCONTRO (aluno/encontro.html) ================= */
async function initEncontro() {
  const p = getParams();
  const etapa = p.get("etapa") || "aprendizagem";
  const cursoId = p.get("curso") || "assistente-producao";
  const ucId = p.get("uc") || "aprimoramento-profissional";
  const encId = Number(p.get("e") || 1);
  const base = getBasePath();

  const curso = await fetchJSON(`${base}dados/${etapa}/${cursoId}/curso.json`);
  const uc = curso.ucs.find(u => u.id === ucId);
  const trilha = await fetchJSON(`${base}dados/${etapa}/${cursoId}/${uc.trilhaArquivo}`);
  const enc = trilha.encontros.find(e => e.id === encId) || trilha.encontros[0];
  const temp = trilha.temporadas.find(t => t.id === enc.temporada);

  document.title = `Encontro ${String(enc.id).padStart(2, "0")} — ${enc.titulo} | SENAI`;

  const setText = (id, val) => {
    const el = document.getElementById(id);
    if (el && val !== undefined) el.textContent = val;
  };

  setText("enc-badge-num", String(enc.id).padStart(2, "0"));
  setText("header-uc-nome", `${trilha.ucNome} • Encontro ${String(enc.id).padStart(2, "0")}`);
  setText("header-curso-nome", `${curso.nome} (${curso.unidade})`);
  setText("enc-duracao-tag", `${enc.duracao} • ${enc.formato}`);

  const bc = document.getElementById("breadcrumb");
  if (bc) {
    bc.innerHTML = `
      <a href="${base}trilha.html?etapa=${etapa}&curso=${cursoId}&uc=${ucId}">Trilha da UC</a> &rsaquo;
      <span>${temp ? temp.nome.split("—")[0].trim() : "Temporada"}</span> &rsaquo;
      <span>Encontro ${String(enc.id).padStart(2, "0")}</span>
    `;
  }

  setText("enc-temp", temp ? `Temporada ${temp.id}` : "");
  setText("enc-nr", enc.nr);
  setText("enc-formato", enc.formato);
  setText("enc-titulo", `Encontro ${String(enc.id).padStart(2, "0")} — ${enc.titulo}`);
  setText("enc-objetivo", enc.objetivo || enc.titulo);
  setText("enc-cenario", enc.cenario || `Contexto prático da ${curso.nome} na unidade ${curso.unidade}.`);
  setText("enc-desafio", enc.desafio || enc.dinamica || "");
  setText("enc-resultado", enc.resultado || enc.entrega || "");

  const fill = (id, arr) => {
    const el = document.getElementById(id);
    if (el) el.innerHTML = (arr || []).map(i => `<li>${i}</li>`).join("");
  };
  fill("enc-capacidades", enc.capacidades);
  fill("enc-conhecimentos", enc.conhecimentos);
  fill("enc-criterios", enc.criterios);

  const btnJota = document.getElementById("btn-portal-jota");
  if (btnJota) {
    const jotaUrl = trilha.portalJotaUrl
      ? `${trilha.portalJotaUrl}?etapa=${etapa}&curso=${cursoId}&uc=${ucId}&e=${enc.id}`
      : null;

    if (jotaUrl) {
      btnJota.href = jotaUrl;
    } else {
      btnJota.addEventListener("click", (e) => {
        e.preventDefault();
        showToast("Portal do Mentor JOTA será conectado aqui em breve!");
      });
    }
  }

  const switcher = document.getElementById("enc-switcher");
  if (switcher) {
    trilha.encontros.forEach(item => {
      const opt = document.createElement("option");
      opt.value = item.id;
      opt.textContent = `Encontro ${String(item.id).padStart(2, "0")} — ${item.titulo}`;
      if (item.id === enc.id) opt.selected = true;
      switcher.appendChild(opt);
    });
    switcher.addEventListener("change", (e) => {
      window.location.href = `encontro.html?etapa=${etapa}&curso=${cursoId}&uc=${ucId}&e=${e.target.value}`;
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
      prevBtn.href = `encontro.html?etapa=${etapa}&curso=${cursoId}&uc=${ucId}&e=${enc.id - 1}`;
    } else {
      prevBtn.style.opacity = "0.4";
      prevBtn.style.pointerEvents = "none";
    }
  }

  if (nextBtn) {
    if (enc.id < trilha.encontros.length) {
      nextBtn.href = `encontro.html?etapa=${etapa}&curso=${cursoId}&uc=${ucId}&e=${enc.id + 1}`;
    } else {
      nextBtn.style.opacity = "0.4";
      nextBtn.style.pointerEvents = "none";
    }
  }
}