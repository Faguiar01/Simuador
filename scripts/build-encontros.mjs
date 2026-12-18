#!/usr/bin/env node
/**
 * Gerador das 20 páginas estáticas do aluno a partir da Fonte Única JSON.
 * Uso: node scripts/build-encontros.mjs
 */

import fs from "node:fs";
import path from "node:path";
import { fileURLToPath } from "node:url";

const __dirname = path.dirname(fileURLToPath(import.meta.url));
const ROOT = path.resolve(__dirname, "..");
const JSON_PATH = path.join(ROOT, "dados", "aprendizagem", "assistente-producao", "aprimoramento-profissional.json");

function escapeHtml(str) {
  return String(str ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function renderEncontroHTML(trilha, enc) {
  const encNum = String(enc.id).padStart(2, "0");
  const temp = trilha.temporadas.find((t) => t.id === enc.temporada);
  const blocoCurto = temp ? temp.nome.split("—")[0].trim() : `Bloco ${enc.temporada}`;
  const storageId = `aiap_aprim_enc${encNum}`;
  const isAudit = enc.simulador?.cenario === "B5_AUDIT";

  const simBanner = enc.simulador?.ativo && enc.simulador?.cenario
    ? `
    <section class="jota-banner" style="border-left: 4px solid ${isAudit ? "#f59e0b" : "#10b981"}; margin: 4px 0;">
      <div>
        <div class="badges">
          <span class="badge ${isAudit ? "amber" : "emerald"}">${isAudit ? "Prova Prática Individual • PraxisVirtual" : "Simulador 3D • PraxisVirtual"}</span>
          <span class="badge cyan">Cenário: ${escapeHtml(enc.simulador.cenario)}</span>
        </div>
        <h3>${escapeHtml(enc.simulador.ambiente)}</h3>
        <p>${escapeHtml(enc.simulador.chamadaBanner || "Abra o ambiente 3D em nova aba, entre com seu código individual LGPD e execute a missão prática deste encontro.")}</p>
      </div>
      <div style="display:flex;flex-wrap:wrap;gap:8px;">
        <a class="btn-jota" href="../../../erp.html?enc=${encNum}" target="_blank" rel="noopener noreferrer" style="background: #0ea5e9; color: #04101f;">
          Abrir PRAXIS ERP (OS + Biblioteca + PDF) &nearr;
        </a>
        <a class="btn-jota" href="../../../simulador-unity/?enc=${encNum}&cenario=${encodeURIComponent(enc.simulador.cenario)}" target="_blank" rel="noopener noreferrer" style="background: ${isAudit ? "#f59e0b; color: #1c1917;" : "#10b981; color: #052e16;"}">
          ${escapeHtml(enc.simulador.textoBotao || "Abrir Planta PraxisVirtual")} &nearr;
        </a>
      </div>
    </section>`
    : "";

  const templatesHtml = (enc.templatesAva && enc.templatesAva.length)
    ? `
    <section class="card ava-templates-card">
      <h3>Entregável Real &amp; Templates Prontos para o AVA</h3>
      <p style="font-size:0.88rem;color:var(--text-muted);margin-bottom:12px;">Use os modelos padronizados abaixo (preenchendo online para gerar PDF limpo ou baixando em Excel/Word) e protocole na tarefa deste encontro no AVA.</p>
      <div class="ava-tpl-list">
        ${enc.templatesAva.map((t) => `
          <div class="ava-tpl-row">
            <div>
              <span class="badge cyan">${escapeHtml(t.id)} • .${escapeHtml(t.tipo)}</span>
              <strong>${escapeHtml(t.titulo)}</strong>
            </div>
            <div class="ava-tpl-btns">
              <a class="btn-sim-action primary" href="../../../erp.html?enc=${encNum}&tab=form" target="_blank" rel="noopener noreferrer">Preencher no PRAXIS ERP (PDF) &nearr;</a>
              <a class="btn-sim-action" href="../../../templates-ava/arquivos/${encodeURIComponent(t.arquivo)}" download>Baixar .${escapeHtml(t.tipo)}</a>
            </div>
          </div>`).join("")}
      </div>
    </section>`
    : "";

  const etapasHtml = (enc.etapasTurno || []).map((st) => `
        <div class="step-item">
          <span class="step-time">${escapeHtml(st.tempo)}</span>
          <div><strong>${escapeHtml(st.titulo)}:</strong> ${escapeHtml(st.texto)}</div>
        </div>`).join("");

  let chkIdx = 0;
  const criticosHtml = (enc.criteriosCriticos || []).map((c) => {
    chkIdx += 1;
    return `
          <li class="crit-item crit-critical">
            <label>
              <input type="checkbox" data-item="${chkIdx}" />
              <span class="crit-text"><em class="crit-tag critical">CRÍTICO</em> ${escapeHtml(c)}</span>
            </label>
          </li>`;
  }).join("");

  const desejaveisHtml = (enc.criteriosDesejaveis || []).map((d) => {
    chkIdx += 1;
    return `
          <li class="crit-item crit-desirable">
            <label>
              <input type="checkbox" data-item="${chkIdx}" />
              <span class="crit-text"><em class="crit-tag desirable">DESEJÁVEL</em> ${escapeHtml(d)}</span>
            </label>
          </li>`;
  }).join("");

  const socioRegex = /(colaborativ|étic|etic|cnv|comunicaç|comunicac|autocontrole|escuta|postura|argumentativ|equipe|lideran|lgpd|sustentaç|apresenta|protagonis|criativ)/i;
  const capTecnicas = [];
  const capSocio = [];
  for (const c of (enc.capacidades || [])) {
    if (socioRegex.test(c)) capSocio.push(c);
    else capTecnicas.push(c);
  }
  if (!capSocio.length) {
    capSocio.push("Atuar com disciplina operacional, autogestão, postura ética, comunicação técnica clara e respeito à LGPD.");
  }

  const jotaCfg = {
    encCode: `ENC ${encNum}`,
    storageId,
    chefia: enc.jotaConfig?.chefia || "Mentor JOTA",
    persona: enc.jotaConfig?.persona || "Mentor Técnico Socrático — SENAI Joinville Norte",
    focoTecnico: enc.jotaConfig?.focoTecnico || "",
    perguntasGuia: enc.jotaConfig?.perguntasGuia || [],
    chips: enc.jotaConfig?.chips || []
  };

  return `<!DOCTYPE html>
<html lang="pt-BR">
<head>
  <meta charset="UTF-8" />
  <meta name="viewport" content="width=device-width, initial-scale=1.0" />
  <title>Encontro ${encNum} — ${escapeHtml(enc.titulo)} | SENAI</title>
  <link rel="stylesheet" href="../../../css/aluno.css" />
</head>
<body>

  <header class="topbar">
    <div class="topbar-inner">
      <div class="topbar-brand">
        <div class="enc-pill">ENC ${encNum}</div>
        <div class="topbar-title">
          <h1>${escapeHtml(trilha.ucNome)}</h1>
          <p>${escapeHtml(trilha.cursoNome)} • SENAI/SC Joinville Norte</p>
        </div>
      </div>
      <span class="tag-turno">${escapeHtml(enc.tagTurno || "Turno: 4h • Aula Prática")}</span>
    </div>
  </header>

  <main class="container">

    <section class="hero-card">
      <div class="badges">
        <span class="badge cyan">${escapeHtml(blocoCurto)}</span>
        <span class="badge amber">${escapeHtml(enc.nr)}</span>
        <span class="badge violet">${escapeHtml(enc.formato)}</span>
      </div>
      <h2>${escapeHtml(enc.titulo)}</h2>
      <div class="objetivo-box">
        <strong>Objetivo do Encontro</strong>
        ${escapeHtml(enc.objetivo)}
      </div>
    </section>

    <section class="grid-2">
      <article class="card cenario">
        <h3>Cenário da Aula (Briefing de Turno)</h3>
        <p>${escapeHtml(enc.cenario)}</p>
      </article>

      <article class="card desafio">
        <h3>Desafio / Missão de Hoje</h3>
        <p>${escapeHtml(enc.dinamica)}</p>
      </article>
    </section>
${simBanner}
    <section class="card">
      <h3>Roteiro do Turno (4h = 220 min líquidos + 20 min intervalo)</h3>
      <div class="steps-list">${etapasHtml}
      </div>
    </section>
${templatesHtml}
    <section class="grid-2">
      <article class="card resultado">
        <h3>Resultado Esperado (Protocolo no AVA)</h3>
        <p>${escapeHtml(enc.entrega)}</p>
      </article>

      <article class="card">
        <h3>Critérios de Avaliação MSEP (Conferência)</h3>
        <ul class="checklist" data-storage="${storageId}">${criticosHtml}${desejaveisHtml}
        </ul>
        <div class="msep-recovery-note" style="margin-top:12px;padding:10px 12px;border-radius:10px;background:rgba(245,158,11,0.08);border-left:3px solid #f59e0b;font-size:0.84rem;color:var(--text-muted);">
          <strong style="color:#fbbf24;">Recuperação Paralela (MSEP):</strong> caso algum <em>Critério Crítico</em> fique pendente nesta aula ou no diagnóstico <code>.simlab</code>, revise a evidência com o docente, refaça apenas a estação pendente no simulador e reenvie o entregável corrigido no AVA antes do fechamento do bloco.
        </div>
      </article>
    </section>

    <details class="msep-details">
      <summary>Capacidades Técnicas, Socioemocionais e Conhecimentos (MSEP)</summary>
      <div class="details-body grid-2">
        <div class="card">
          <h3>Capacidades Técnicas &amp; Integradoras</h3>
          <ul>
            ${capTecnicas.map((c) => `<li>${escapeHtml(c)}</li>`).join("\n            ")}
          </ul>
          <h3 style="margin-top:14px;">Capacidades Socioemocionais</h3>
          <ul>
            ${capSocio.map((c) => `<li>${escapeHtml(c)}</li>`).join("\n            ")}
          </ul>
        </div>
        <div class="card">
          <h3>Conhecimentos</h3>
          <ul>
            ${(enc.conhecimentos || []).map((k) => `<li>${escapeHtml(k)}</li>`).join("\n            ")}
          </ul>
        </div>
      </div>
    </details>

    <section class="jota-banner">
      <div>
        <div class="badges">
          <span class="badge emerald">Chefias no Chão de Fábrica &amp; Terminal IA (PraxisOS)</span>
          <span class="badge cyan">${escapeHtml(jotaCfg.chefia)}</span>
        </div>
        <h3>Apoio Socrático Integrado à Planta</h3>
        <p>${enc.simulador?.ativo
          ? "Dentro do simulador 3D (Unity 6 ou Web), aproxime-se das Chefias (Fernanda, Carlos, Helena ou Roberto) e pressione [E], ou consulte o Terminal Corporativo PraxisOS no Escritório CCO/PCP (2º andar). Se estiver fora do simulador, use o acesso rápido ao lado."
          : "Neste encontro presencial de sala/oficina, use o apoio socrático ao lado para testar hipóteses técnicas, revisar normas e validar a entrega do Squad sem respostas prontas."}</p>
      </div>
      <a class="btn-jota" id="btn-jota" href="#">
        ${enc.simulador?.ativo ? "Consulta Rápida (Web) — " : "Consultar "}${escapeHtml(jotaCfg.chefia.split("(")[0].trim())} &rarr;
      </a>
    </section>

    <p class="footer-note">SENAI/SC • Unidade Joinville Norte • Material exclusivo do Encontro ${encNum}</p>

  </main>

  <div class="toast" id="toast"></div>

  <!-- Configuração Socrática Exclusiva do Encontro ${encNum} (gerada via Fonte Única JSON) -->
  <script id="jota-config" type="application/json">
${JSON.stringify(jotaCfg, null, 2)}
  </script>

  <script>
    const list = document.querySelector(".checklist");
    if (list) {
      const key = "chk_" + list.dataset.storage;
      let saved = {};
      try { saved = JSON.parse(localStorage.getItem(key) || "{}"); } catch (_) {}
      list.querySelectorAll('input[type="checkbox"]').forEach((cb) => {
        const id = cb.dataset.item;
        if (saved[id]) cb.checked = true;
        cb.addEventListener("change", () => {
          saved[id] = cb.checked;
          localStorage.setItem(key, JSON.stringify(saved));
        });
      });
    }
  </script>
  <script src="../../../js/praxis-pass.js"></script>
  <script>
    if (window.PraxisPass) {
      window.PraxisPass.guardStudentPage(${enc.id}, ${JSON.stringify(enc.titulo)}, "../../../");
    }
  </script>
  <script src="../../../js/jota.js" defer></script>
</body>
</html>
`;
}

function main() {
  const trilha = JSON.parse(fs.readFileSync(JSON_PATH, "utf8"));
  const outDir = path.join(ROOT, ...trilha.pastaAluno.split("/"));
  fs.mkdirSync(outDir, { recursive: true });

  for (const enc of trilha.encontros) {
    const encNum = String(enc.id).padStart(2, "0");
    const targetPath = path.join(outDir, `encontro-${encNum}.html`);
    const html = renderEncontroHTML(trilha, enc);
    fs.writeFileSync(targetPath, html, "utf8");
  }
  console.log(`Geradas ${trilha.encontros.length} páginas do aluno em ${outDir}`);
}

main();
