import {
  parseAndVerifySimlabFile,
  evaluateCriteria,
  computeDowntimeSummary,
  formatPapeisCSV,
  triggerDownload
} from "../simulador/js/dataEngine.js";

const dropzone = document.getElementById("dropzone");
const fileInput = document.getElementById("file-input");
const kpiStrip = document.getElementById("kpi-strip");
const tbody = document.getElementById("audit-tbody");
const btnExportCsv = document.getElementById("btn-export-csv");
const btnClearAll = document.getElementById("btn-clear-all");
const detailBackdrop = document.getElementById("detail-backdrop");
const detailTitle = document.getElementById("detail-title");
const detailBody = document.getElementById("detail-body");

let cenarioData = null;
let records = [];
let activeFilter = "all";

function escapeHtml(value) {
  return String(value ?? "")
    .replace(/&/g, "&amp;")
    .replace(/</g, "&lt;")
    .replace(/>/g, "&gt;")
    .replace(/"/g, "&quot;")
    .replace(/'/g, "&#39;");
}

function sanitizeCsv(value) {
  return String(value ?? "").replace(/[;\r\n]+/g, " ").trim();
}

async function loadCenario() {
  try {
    const res = await fetch("simulador/cenario.json");
    if (res.ok) cenarioData = await res.json();
  } catch (err) {
    console.warn("Não foi possível carregar simulador/cenario.json:", err);
  }
}

function countB2B5Missions(session) {
  const mb = session.missoesBlocos || {};
  const keys = ["B2_CONF_OP", "B2_POKAYOKE", "B3_ERGO", "B4_KANBAN", "B4_MILKRUN_SMED", "B4_RESIDUOS", "B5_LOTO", "B5_SMART40"];
  const done = keys.filter((k) => Boolean(mb[k])).length + (session.epiEquipado ? 1 : 0);
  return { done, total: 9 };
}

function formatMissionValue(key, val) {
  if (key === "VESTIARIO_UNIFORME_VESTIDO") return val ? "Uniforme PRAXIS vestido no Vestiário ✓" : "Roupa civil";
  if (key === "FIM_TURNO_EPI_DEVOLVIDO") return val ? "EPIs devolvidos no encerramento do turno (NR-06) ✓" : "Turno ativo";
  if (key === "EPI_SPEC_NR11_CAPACETE_COLETE") return val ? "Capacete + Colete NR-11 (CA 31469) ✓" : "Não equipado";
  if (key === "EPI_SPEC_NR10_LUVA_ISOLANTE") return val ? "Luvas Isolantes Classe 0 NR-10 (CA 28910) ✓" : "Não equipada";
  if (key === "EPI_SPEC_NR12_LUVA_ANTICORTE") return val ? "Luvas Anticorte Nível 5 NR-12 (CA 35412) ✓" : "Não equipada";
  if (key === "EPI_SPEC_CONAMA_RESPIRADOR") return val ? "Respirador PFF2 + Luva Química (CA 38944) ✓" : "Não equipado";
  if (key === "SENAI_QUIZ_APROVADO") return val ? "Avaliação 5 Questões Centro SENAI aprovada ✓" : "Pendente";
  if (val && typeof val === "object") {
    if (key === "B2_CONF_DETALHE") return `${val.acertos ?? 0}/${val.total ?? 6} lotes PV-400 corretos`;
    if (key === "B3_ERGO_CONFIG") return `Altura ${val.alturaCm}cm · ${val.pesoKg}kg · ${val.transporte} · -${val.reducao}% · R$ ${val.custoTotal}`;
    if (key === "B4_KANBAN_SIM") return `${val.fluxo?.toUpperCase()} · ${val.cartoes} cartões · MilkRun ${val.cicloMilkRunMin}min · Rupturas: ${val.rupturas} · WIP: ${val.wipTotal}`;
    if (key === "B4_SMED_DETALHE") return `150s → ${val.depoisSeg}s (-${Number(val.reducaoPct || 0).toFixed(0)}%) · Injetora PA66 / MilkRun: ${val.milkRunModo}`;
    if (key === "B5_SMART40_REGRAS") return `Sensores: ${val.p1}/${val.p2}/${val.p3} · ${val.pdcaCiclos} ciclos PDCA`;
    return JSON.stringify(val);
  }
  return String(val);
}

function needsParallelRecovery(rec) {
  if (!rec.integrityOk || rec.session.adulterado) return true;
  const c = rec.criterios;
  const hasAlert = Object.values(c).some((v) => String(v).startsWith("ALERTA") || v === "ADULTERADO");
  if (hasAlert) return true;
  // Se for auditoria B5, exige todos C1–C6 OK; se for B1, exige C1, C3, C5, C6 OK
  const cen = rec.session.cenarioAtivo || "";
  if (cen === "B5_AUDIT") {
    return ["C1_SST_NR12", "C2_Qualidade", "C3_Fluxo", "C4_CONAMA", "C5_CausaRaiz", "C6_Etica"].some((k) => c[k] !== "OK");
  }
  return c.C1_SST_NR12 !== "OK" || c.C6_Etica !== "OK";
}

function badgeForStatus(val) {
  const s = String(val || "PEND");
  if (s === "OK") return `<span class="st-pill st-ok">OK</span>`;
  if (s === "PARCIAL") return `<span class="st-pill st-parcial">PARCIAL</span>`;
  if (s === "PEND") return `<span class="st-pill st-pend">PEND</span>`;
  return `<span class="st-pill st-danger">${escapeHtml(s)}</span>`;
}

async function processFiles(fileList) {
  const arr = Array.from(fileList || []);
  for (const file of arr) {
    try {
      const text = await file.text();
      const { session, integrityOk, schemaVersion, geradoEm } = parseAndVerifySimlabFile(text);
      const criterios = evaluateCriteria(session, cenarioData);
      const resumo = computeDowntimeSummary(session, cenarioData);
      const insp = Object.values(session.obstaculosInspecionados || {}).filter(Boolean).length;
      const corr = Object.values(session.obstaculosCorrigidos || {}).filter(Boolean).length;
      const b25 = countB2B5Missions(session);
      const rec = {
        id: `${file.name}_${Date.now()}_${Math.random().toString(16).slice(2, 6)}`,
        filename: file.name,
        session,
        integrityOk,
        schemaVersion,
        geradoEm,
        criterios: { ...criterios },
        resumo,
        insp,
        corr,
        b25
      };
      rec.recParalela = needsParallelRecovery(rec);
      records.push(rec);
    } catch (err) {
      records.push({
        id: `err_${Date.now()}_${Math.random().toString(16).slice(2, 6)}`,
        filename: file.name,
        parseError: err.message,
        integrityOk: false,
        recParalela: true,
        session: { equipe: file.name, cenarioAtivo: "INVÁLIDO", rodadaAtual: "-", epiEquipado: false, violacoesEPI: 0, adulterado: true },
        criterios: { C1_SST_NR12: "ERRO", C2_Qualidade: "ERRO", C3_Fluxo: "ERRO", C4_CONAMA: "ERRO", C5_CausaRaiz: "ERRO", C6_Etica: "ADULTERADO" },
        resumo: { reducaoPct: 0, totalAntes: 1080, totalDepois: 1080 },
        insp: 0,
        corr: 0,
        b25: { done: 0, total: 8 }
      });
    }
  }
  render();
}

function renderKPIs() {
  const total = records.length;
  const validos = records.filter((r) => r.integrityOk).length;
  const adulterados = total - validos;
  const recPar = records.filter((r) => r.recParalela).length;
  const avgRed = total
    ? records.reduce((acc, r) => acc + (r.resumo?.reducaoPct || 0), 0) / total
    : 0;

  kpiStrip.innerHTML = `
    <div class="kpi-card-doc"><span>Arquivos Auditados</span><strong>${total}</strong></div>
    <div class="kpi-card-doc ok"><span>Integridade SHA-256 OK</span><strong>${validos}</strong></div>
    <div class="kpi-card-doc ${adulterados > 0 ? "danger" : "ok"}"><span>Adulterados / Inválidos</span><strong>${adulterados}</strong></div>
    <div class="kpi-card-doc ${recPar > 0 ? "warn" : "ok"}"><span>Recuperação Paralela</span><strong>${recPar}</strong></div>
    <div class="kpi-card-doc"><span>Média Redução B1</span><strong>${avgRed.toFixed(1).replace(".", ",")}%</strong></div>
  `;
}

function render() {
  renderKPIs();
  btnExportCsv.disabled = records.length === 0;
  btnClearAll.disabled = records.length === 0;

  const filtered = records.filter((r) => {
    if (activeFilter === "ok") return r.integrityOk && !r.recParalela;
    if (activeFilter === "rec") return r.recParalela;
    if (activeFilter === "alert") return !r.integrityOk || Object.values(r.criterios).some((v) => String(v).startsWith("ALERTA") || v === "ADULTERADO");
    return true;
  });

  if (!filtered.length) {
    tbody.innerHTML = `<tr><td colspan="16" style="text-align:center;padding:26px;color:var(--text-muted);">Nenhum registro encontrado para este filtro.</td></tr>`;
    return;
  }

  tbody.innerHTML = filtered.map((r) => {
    const s = r.session;
    const c = r.criterios;
    const oeeVal = s.oeeSnapshot?.oee != null ? `${Number(s.oeeSnapshot.oee).toFixed(1).replace(".", ",")}%` : "—";
    const epiLabel = s.epiEquipado
      ? (s.violacoesEPI > 0 ? `<span class="st-pill st-danger">OK (${s.violacoesEPI} viol.)</span>` : `<span class="st-pill st-ok">CONFORME</span>`)
      : `<span class="st-pill st-parcial">PENDENTE</span>`;

    return `
      <tr class="${!r.integrityOk ? "row-tampered" : ""}">
        <td><strong>${escapeHtml(s.equipe)}</strong><br><small style="color:var(--text-muted);">${escapeHtml(r.filename)}</small></td>
        <td>${escapeHtml(s.cenarioAtivo || "B1")} · ${escapeHtml(s.rodadaAtual || "-")}</td>
        <td>${r.integrityOk ? `<span class="st-pill st-ok">VÁLIDO v${r.schemaVersion || 1}</span>` : `<span class="st-pill st-danger">ADULTERADO</span>`}</td>
        <td>${epiLabel}</td>
        <td>${r.insp}/8 insp.<br><small>${r.corr}/8 corr.</small></td>
        <td><strong>-${(r.resumo?.reducaoPct || 0).toFixed(1).replace(".", ",")}%</strong></td>
        <td><strong>${oeeVal}</strong></td>
        <td><strong>${r.b25.done}/${r.b25.total}</strong></td>
        <td>${badgeForStatus(c.C1_SST_NR12)}</td>
        <td>${badgeForStatus(c.C2_Qualidade)}</td>
        <td>${badgeForStatus(c.C3_Fluxo)}</td>
        <td>${badgeForStatus(c.C4_CONAMA)}</td>
        <td>${badgeForStatus(c.C5_CausaRaiz)}</td>
        <td>${badgeForStatus(c.C6_Etica)}</td>
        <td>${r.recParalela ? `<span class="st-pill st-danger">Rec. Paralela</span>` : `<span class="st-pill st-ok">Aprovado</span>`}</td>
        <td><button class="btn btn-ghost" style="padding:5px 10px;font-size:0.74rem;" data-detail-id="${escapeHtml(r.id)}">Detalhes</button></td>
      </tr>
    `;
  }).join("");

  tbody.querySelectorAll("[data-detail-id]").forEach((btn) => {
    btn.addEventListener("click", () => openDetails(btn.dataset.detailId));
  });
}

function openDetails(id) {
  const r = records.find((x) => x.id === id);
  if (!r) return;
  const s = r.session;
  detailTitle.textContent = `Auditoria Individual — ${s.equipe} (${r.filename})`;

  if (r.parseError) {
    detailBody.innerHTML = `<div class="alert-box">Erro ao interpretar arquivo: ${escapeHtml(r.parseError)}</div>`;
    detailBackdrop.classList.add("open");
    return;
  }

  const missoes = s.missoesBlocos || {};
  const tentativas = s.tentativasMissoes || {};
  const missaoRows = Object.keys(missoes).length
    ? Object.entries(missoes).map(([k, v]) => `<li><code>${escapeHtml(k)}</code>: <strong>${escapeHtml(formatMissionValue(k, v))}</strong> ${tentativas[k] ? `(erros antes de validar: ${tentativas[k]})` : ""}</li>`).join("")
    : `<li style="color:var(--text-muted);">Nenhuma estação B2–B5 registrada nesta sessão.</li>`;

  const logs = (s.historicoAuditoria || []).length
    ? s.historicoAuditoria.map((h) => `<li><code>${escapeHtml(h.ts)}</code> — <b>${escapeHtml(h.evento)}</b>: ${escapeHtml(h.detalhe)}</li>`).join("")
    : `<li style="color:var(--text-muted);">Sem eventos críticos no log de auditoria.</li>`;

  detailBody.innerHTML = `
    <div style="display:grid;gap:14px;">
      <div class="panel">
        <h3>Resumo &amp; Integridade</h3>
        <p><b>Aprendiz (LGPD):</b> ${escapeHtml(s.equipe)} | <b>Avatar:</b> ${escapeHtml(s.avatarPreset || "Padrão")} | <b>Seed:</b> <code>${escapeHtml(s.seed || "N/I")}</code></p>
        <p><b>Gerado em:</b> ${escapeHtml(r.geradoEm || "N/I")} | <b>Schema SHA-256:</b> v${r.schemaVersion || 1} — ${r.integrityOk ? "<b>VÁLIDO ✓</b>" : "<b style='color:#fb7185;'>ADULTERADO ⚠</b>"}</p>
        ${s.oeeSnapshot ? `<p><b>Telemetria DES (v3):</b> OEE <b>${Number(s.oeeSnapshot.oee || 0).toFixed(1)}%</b> (D:${Number(s.oeeSnapshot.disponibilidade || 0).toFixed(0)}% · P:${Number(s.oeeSnapshot.performance || 0).toFixed(0)}% · Q:${Number(s.oeeSnapshot.qualidade || 0).toFixed(0)}%) | WIP: ${s.oeeSnapshot.wipMedio ?? "-"} | Lead Time: ${s.oeeSnapshot.leadTimeMin ?? "-"} min | Gargalo: ${escapeHtml(s.oeeSnapshot.gargalo || "-")}</p>` : ""}
        <p><b>Distância Espaguete:</b> Antes ${Number(s.distanciaAntesM || 0).toFixed(1).replace(".", ",")} m | Depois ${Number(s.distanciaDepoisM || 0).toFixed(1).replace(".", ",")} m</p>
        <p><b>Justificativa NR-6:</b> ${escapeHtml(s.epiJustificativa || "(não preenchida)")}</p>
      </div>
      <div class="panel">
        <h3>Missões dos Blocos 2 a 5 &amp; Tentativas</h3>
        <ul>${missaoRows}</ul>
      </div>
      <div class="panel">
        <h3>Histórico de Auditoria</h3>
        <ul>${logs}</ul>
      </div>
    </div>
  `;
  detailBackdrop.classList.add("open");
}

function exportConsolidatedCSV() {
  if (!records.length) return;
  const header = [
    "Arquivo", "Aprendiz_LGPD", "Seed_AntiCola", "Funcao_Turno", "Cenario", "Rodada", "Integridade_SHA256",
    "EPIs_NR6", "Violacoes_EPI", "Pontos_5S_Insp", "Pontos_5S_Corr", "Reducao_Paradas_Pct",
    "OEE_Global_Pct", "Estacoes_B2_B5", "SMED_Depois_Seg", "B2_Lotes_OK", "LOTO_NR10_12", "Crise_CCO",
    "C1_SST_NR12", "C2_Qualidade", "C3_Fluxo", "C4_CONAMA", "C5_CausaRaiz", "C6_Etica",
    "Recomendacao_MSEP", "Justificativa_NR6"
  ].join(";");

  const rows = [header];
  for (const r of records) {
    const s = r.session;
    const c = r.criterios;
    const mb = s.missoesBlocos || {};
    rows.push([
      sanitizeCsv(r.filename),
      sanitizeCsv(s.equipe),
      sanitizeCsv(s.seed || ""),
      sanitizeCsv(formatPapeisCSV(s.papeis || {})),
      sanitizeCsv(s.cenarioAtivo || "B1"),
      sanitizeCsv(s.rodadaAtual || "-"),
      r.integrityOk ? "VALIDO" : "ADULTERADO",
      s.epiEquipado ? "CONFORME" : "PENDENTE",
      String(s.violacoesEPI || 0),
      `${r.insp}/8`,
      `${r.corr}/8`,
      (r.resumo?.reducaoPct || 0).toFixed(1).replace(".", ","),
      s.oeeSnapshot?.oee != null ? Number(s.oeeSnapshot.oee).toFixed(1).replace(".", ",") : "-",
      `${r.b25.done}/${r.b25.total}`,
      mb.B4_SMED_DETALHE?.depoisSeg != null ? String(mb.B4_SMED_DETALHE.depoisSeg) : "-",
      mb.B2_CONF_DETALHE?.acertos != null ? `${mb.B2_CONF_DETALHE.acertos}/${mb.B2_CONF_DETALHE.total || 6}` : "-",
      mb.B5_LOTO ? "OK" : "PEND",
      mb.B5_CRISE ? "OK" : "-",
      sanitizeCsv(c.C1_SST_NR12),
      sanitizeCsv(c.C2_Qualidade),
      sanitizeCsv(c.C3_Fluxo),
      sanitizeCsv(c.C4_CONAMA),
      sanitizeCsv(c.C5_CausaRaiz),
      sanitizeCsv(c.C6_Etica),
      r.recParalela ? "RECUPERACAO_PARALELA" : "CONFORME",
      sanitizeCsv(s.epiJustificativa || "")
    ].join(";"));
  }

  const blob = new Blob(["\uFEFF" + rows.join("\r\n")], { type: "text/csv;charset=utf-8;" });
  const dateTag = new Date().toISOString().slice(0, 10);
  triggerDownload(blob, `SENAI_Consolidado_Turma_PraxisVirtual_${dateTag}.csv`);
}

// Eventos
fileInput.addEventListener("change", (e) => {
  processFiles(e.target.files);
  fileInput.value = "";
});

dropzone.addEventListener("dragover", (e) => {
  e.preventDefault();
  dropzone.classList.add("dragover");
});
dropzone.addEventListener("dragleave", () => dropzone.classList.remove("dragover"));
dropzone.addEventListener("drop", (e) => {
  e.preventDefault();
  dropzone.classList.remove("dragover");
  processFiles(e.dataTransfer.files);
});
dropzone.addEventListener("keydown", (e) => {
  if (e.key === "Enter" || e.key === " ") {
    e.preventDefault();
    fileInput.click();
  }
});

document.querySelectorAll("#audit-filters .filter-btn").forEach((btn) => {
  btn.addEventListener("click", () => {
    document.querySelectorAll("#audit-filters .filter-btn").forEach((b) => b.classList.remove("active"));
    btn.classList.add("active");
    activeFilter = btn.dataset.f;
    render();
  });
});

btnExportCsv.addEventListener("click", exportConsolidatedCSV);
btnClearAll.addEventListener("click", () => {
  records = [];
  render();
});

document.getElementById("detail-close").addEventListener("click", () => detailBackdrop.classList.remove("open"));
detailBackdrop.addEventListener("click", (e) => { if (e.target === detailBackdrop) detailBackdrop.classList.remove("open"); });
document.addEventListener("keydown", (e) => { if (e.key === "Escape") detailBackdrop.classList.remove("open"); });

loadCenario().then(render);
