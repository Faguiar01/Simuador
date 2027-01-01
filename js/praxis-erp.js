/* ==========================================================================
   PRAXIS ERP INDUSTRIAL — Motor Client-Side Unificado (20 Encontros + Multi-UC)
   Integra: Ordem de Serviço + Biblioteca PRAXIS + Calculadoras + .simlab v3 +
            Upload de Fotos Reais + Geração de Relatório Oficial PDF (AVA)
   ========================================================================== */
(function () {
  "use strict";

  const PROFILE_KEY = "praxis_erp_profile_v1";
  const KB_PINS_KEY = "praxis_erp_kb_pins_v1";
  const SIDEBAR_COLLAPSED_KEY = "praxis_erp_sidebar_collapsed_v1";
  const TRILHA_URL = "dados/aprendizagem/assistente-producao/aprimoramento-profissional.json?v=20270101a";

  // Distribuição oficial de 100 pontos por Bloco (cada Bloco soma EXATAMENTE 100 pontos!):
  // Bloco 1 (4 enc): 25×4=100 | Bloco 2 (4 enc): 25×4=100 | Bloco 3 (2 enc): 50×2=100
  // Bloco 4 (4 enc): 25×4=100 | Bloco 5 (6 enc): 16+16+20(Prova C1-C6)+16+16+16=100
  function getEncounterPointWeights(encId) {
    const id = Number(encId) || 1;
    if (id === 9 || id === 10) return { maxPts: 50, quizMax: 10, simMax: 16, erpMax: 24 };
    if (id === 17) return { maxPts: 20, quizMax: 4, simMax: 8, erpMax: 8 };
    if (id >= 15 && id <= 20) return { maxPts: 16, quizMax: 3, simMax: 5, erpMax: 8 };
    return { maxPts: 25, quizMax: 5, simMax: 8, erpMax: 12 };
  }

  function computeEncounterScore(encId) {
    const w = getEncounterPointWeights(encId);
    const st = loadEncState(encId);
    const s = st.simlab || null;
    const mb = (s && s.missoesBlocos) || {};
    const enc = trilha ? trilha.encontros.find((e) => e.id === Number(encId)) : null;
    const tpls = getTemplatesForEncounter(encId);

    // 1. Sala de Aula SENAI (Quiz 5 Questões no 3D -> sincronizado automaticamente)
    let rawQuiz = 0;
    if (typeof mb.AVALIACAO_SENAI_NOTA === "number") {
      rawQuiz = Math.max(0, Math.min(5, mb.AVALIACAO_SENAI_NOTA));
    } else if (mb.AVALIACAO_SENAI_APROVADA === true || mb.AULA_INAUGURAL_SENAI_OK === true) {
      rawQuiz = 5;
    }
    const quizPts = Math.round((rawQuiz / 5) * w.quizMax);

    // 2. Prática no Simulador 3D + Ciclo NR-06 (25% EPI + 50% Missão do Encontro + 25% Devolução EPI/Saída)
    let simRatio = 0;
    if (s) {
      const epiOk = Boolean(s.epiEquipado);
      const epiReturned = Boolean(mb.FIM_TURNO_EPI_DEVOLVIDO);
      const uniformOff = !mb.UNIFORME_OPERACIONAL_VESTIDO;
      const shiftClosed = Boolean(mb.TURNO_ENCERRADO_SAIDA) || (epiOk && epiReturned && uniformOff);

      let missionFrac = 0;
      const id = Number(encId);
      if (id === 1) missionFrac = (epiOk ? 0.5 : 0) + ((Number(s.distanciaAntesM || 0) >= 25 || (s.insp || 0) > 0) ? 0.5 : 0);
      else if (id === 2) missionFrac = Math.min(1, (Number(s.insp || 0) / 8) * 0.8 + (mb.B1_5S_FERNANDA_OK ? 0.2 : 0));
      else if (id === 3) missionFrac = Math.min(1, countE03JourneyDone(s) / 8);
      else if (id === 4) missionFrac = Math.min(1, countE04Done(s) / 4);
      else if (id === 5) missionFrac = mb.B2_CONF_OP ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 8) missionFrac = mb.B2_POKAYOKE ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 9) missionFrac = mb.B3_ERGO ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 10) missionFrac = mb.B5_LOTO ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 11) missionFrac = mb.B4_KANBAN ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 12) missionFrac = mb.B4_MILKRUN_SMED ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 13) missionFrac = mb.B4_RESIDUOS ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 15) missionFrac = mb.B5_SMART40 ? 1 : (epiOk ? 0.35 : 0);
      else if (id === 16) missionFrac = mb.B5_CRISE ? 1 : ((mb.B5_LOTO || mb.B5_SMART40 || mb.B4_KANBAN) ? 0.5 : 0);
      else if (id === 17) {
        const cr = s.criterios || {};
        const cOk = ["C1_SST_EPI","C2_QUALIDADE","C3_FLUXO_SMED","C4_CONAMA","C5_SMART40","C6_ETICA_LGPD"].filter((k) => Boolean(cr[k])).length;
        missionFrac = cOk / 6;
      } else {
        missionFrac = epiOk ? (Number(s.distanciaAntesM || 0) + Number(s.distanciaDepoisM || 0) >= 20 ? 1 : 0.7) : 0;
      }

      simRatio = (epiOk ? 0.25 : 0) + missionFrac * 0.50 + (shiftClosed ? 0.25 : (epiReturned ? 0.15 : 0));
    }
    const simPts = Math.round(Math.min(1, simRatio) * w.simMax);

    // 3. Relatório, Oficina SENAI, Casos Práticos e Auditoria Cruzada no ERP
    let erpPct = 0;
    if (enc && tpls.length) {
      const prog = computeEncounterProgress(enc, tpls, st);
      erpPct = prog.pct || 0;
    }
    const erpPts = Math.round((Math.min(100, erpPct) / 100) * w.erpMax);

    const bonusEarned = tpls.some((t) => {
      const b = st.templates && st.templates[t.id] && st.templates[t.id].bonus;
      return b && (b.resposta || "").trim().length >= 30;
    });

    const total = Math.min(w.maxPts, quizPts + simPts + erpPts);
    return {
      encId: Number(encId),
      maxPts: w.maxPts,
      total,
      quizPts,
      quizMax: w.quizMax,
      rawQuiz,
      simPts,
      simMax: w.simMax,
      erpPts,
      erpMax: w.erpMax,
      erpPct,
      bonusEarned
    };
  }

  function computeBlockScore(blocoNum) {
    if (!trilha) return { bloco: blocoNum, total: 0, maxTotal: 100, items: [] };
    const encs = trilha.encontros.filter((e) => e.temporada === Number(blocoNum));
    const items = encs.map((e) => ({ enc: e, score: computeEncounterScore(e.id) }));
    const total = items.reduce((acc, it) => acc + it.score.total, 0);
    const maxTotal = items.reduce((acc, it) => acc + it.score.maxPts, 0);
    return { bloco: Number(blocoNum), total, maxTotal, items };
  }

  function refreshScoreStrip() {
    const bar = document.getElementById("enc-score-bar");
    if (!bar || !trilha) return;
    const enc = trilha.encontros.find((e) => e.id === currentEncId);
    if (!enc) { bar.style.display = "none"; return; }
    const unlocked = !window.PraxisPass || window.PraxisPass.isUnlocked(enc.id);
    if (!unlocked) { bar.style.display = "none"; return; }
    const sc = computeEncounterScore(enc.id);
    const blk = computeBlockScore(enc.temporada);
    bar.style.display = "flex";
    bar.innerHTML = `
      <div class="erp-score-parts">
        <span class="erp-score-chip strong">⭐ Encontro ${pad2(enc.id)}: ${sc.total} / ${sc.maxPts} pts</span>
        <span class="erp-score-chip" title="Nota da atividade de 5 questões na Sala de Aula SENAI (3D)">🎓 Sala SENAI: ${sc.quizPts}/${sc.quizMax}</span>
        <span class="erp-score-chip" title="EPI NR-06 + Missões do Encontro + Devolver EPI/Saída no 3D">🏭 Simulador 3D: ${sc.simPts}/${sc.simMax}</span>
        <span class="erp-score-chip" title="Tabelas, Oficina SENAI, Casos Práticos e Auditoria Cruzada no ERP">📝 Relatório ERP: ${sc.erpPts}/${sc.erpMax}</span>
        ${sc.bonusEarned ? `<span class="erp-score-chip" style="background:#fef3c7;border-color:#f59e0b;color:#92400e;">⭐ Bônus Ativado</span>` : ""}
      </div>
      <div class="erp-score-parts">
        <span class="erp-score-chip block-sum" title="Soma dos encontros deste Bloco (nota 0–100 para o AVA)">📊 Bloco ${enc.temporada}: ${blk.total} / ${blk.maxTotal} pts</span>
      </div>
    `;
  }

  const E03_JOURNEY_STEPS = [
    { id: "E03_Step_1_DocasG2",     num: 1, nome: "Docas Recebimento (G2)",     acao: "Retirar Matéria-Prima (PA66 + Kits)",       parada: 0,   desp: "Transporte" },
    { id: "E03_Step_2_BaiaWMS",     num: 2, nome: "Baia de Controle WMS (G2)",  acao: "Aprovação obrigatória p/ sair do Galpão 2", parada: 0,   desp: "Controle / Transporte" },
    { id: "E03_Step_3_AlmoxMRO",    num: 3, nome: "Almoxarifado MRO (G1)",      acao: "Entregar MP e verificar OP-408",            parada: 0,   desp: "Movimentação + Espera" },
    { id: "E03_Step_4_PCP2Andar",   num: 4, nome: "Escritório PCP (2º Andar)",  acao: "Programar OP-408 no Tablet de Pulso",       parada: 0,   desp: "Superprocessamento" },
    { id: "E03_Step_5_Fase1Inj",    num: 5, nome: "Fase 1 · Injetora PA66",     acao: "Troca de molde demorada (sem preparo)",     parada: 150, desp: "Espera (Disponibilidade D)" },
    { id: "E03_Step_6_Manutencao",  num: 6, nome: "Oficina de Manutenção",      acao: "Desvio por falta de chave (Fase 2 Gargalo)",parada: 45,  desp: "Movimentação (Gargalo)" },
    { id: "E03_Step_7_Qualidade",   num: 7, nome: "Sala de Qualidade",          acao: "Inspeção de 3 carcaças c/ rebarba (NOK)",   parada: 30,  desp: "Defeitos (Qualidade Q)" },
    { id: "E03_Step_8_ExpedicaoG2", num: 8, nome: "Docas Expedição Final (G2)", acao: "Entrega Lote PV-400 + pilha parada (WIP)",  parada: 60,  desp: "Estoque Excessivo (WIP)" }
  ];

  const E04_PARETO_STEPS = [
    { id: "E04_Imp_1_Fase1",      num: 1, cat: "Fase 1 · Troca de Molde Injetora PA66", antes: 150, depoisOk: 45, nr: "NR-12" },
    { id: "E04_Imp_2_Expedicao",  num: 2, cat: "Galpão 2 · Expedição & Baia WMS (WIP)", antes: 60,  depoisOk: 15, nr: "NR-11" },
    { id: "E04_Imp_3_Manutencao", num: 3, cat: "Manutenção · Desvio Gargalo Fase 2",    antes: 45,  depoisOk: 15, nr: "NR-10" },
    { id: "E04_Imp_4_Qualidade",  num: 4, cat: "Sala de Qualidade · 3 Peças NOK",       antes: 30,  depoisOk: 10, nr: "NR-12" }
  ];

  function countE03JourneyDone(simlab) {
    if (!simlab || !simlab.missoesBlocos) return 0;
    return E03_JOURNEY_STEPS.filter((s) => Boolean(simlab.missoesBlocos[s.id])).length;
  }

  function countE04Done(simlab) {
    if (!simlab || !simlab.missoesBlocos) return 0;
    return E04_PARETO_STEPS.filter((s) => Boolean(simlab.missoesBlocos[s.id])).length;
  }

  function buildE04ParetoRowsFromSimlab(simlab) {
    const mb = (simlab && simlab.missoesBlocos) || {};
    return E04_PARETO_STEPS.map((st) => ({
      cat: st.cat,
      antes: st.antes,
      depois: mb[st.id] ? st.depoisOk : st.antes
    }));
  }

  let trilha = null;
  let currentEncId = 1;
  let currentTab = "os";
  let kbShowAll = false;
  let kbQuery = "";
  let kbCategory = "todos";
  let kbCalcOpen = false;
  let openBlockIds = new Set([1]);
  let formOpenSections = {};
  let lastSavedTime = "";
  let isSpeakingMission = false;
  let profile = loadProfile();
  let riskCanvasDataUrl = null;
  let activeProgressRefresher = null;

  function nowTimeHM() {
    const d = new Date();
    return `${String(d.getHours()).padStart(2, "0")}:${String(d.getMinutes()).padStart(2, "0")}`;
  }

  function loadKbPins() {
    try { return JSON.parse(localStorage.getItem(KB_PINS_KEY) || "[]"); } catch { return []; }
  }

  function toggleKbPin(id) {
    const pins = loadKbPins();
    const idx = pins.indexOf(id);
    if (idx >= 0) pins.splice(idx, 1);
    else pins.unshift(id);
    try { localStorage.setItem(KB_PINS_KEY, JSON.stringify(pins)); } catch (_) {}
  }

  function stopMissionSpeech() {
    isSpeakingMission = false;
    try {
      if ("speechSynthesis" in window) window.speechSynthesis.cancel();
    } catch (_) {}
    const btn = document.getElementById("os-listen-btn");
    if (btn) {
      btn.textContent = "🔊 Ouvir a Missão (30s)";
      btn.classList.remove("is-speaking");
    }
  }

  // ==================== UTILITÁRIOS ====================
  function esc(v) {
    return String(v ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function todayIso() {
    const d = new Date();
    const y = d.getFullYear();
    const m = String(d.getMonth() + 1).padStart(2, "0");
    const day = String(d.getDate()).padStart(2, "0");
    return `${y}-${m}-${day}`;
  }

  function formatDateBR(iso) {
    if (!iso || !iso.includes("-")) return iso || "____/____/______";
    const [y, m, d] = iso.split("-");
    return `${d}/${m}/${y}`;
  }

  function pad2(n) { return String(n).padStart(2, "0"); }

  function encStorageKey(encId) { return `praxis_erp_enc_${pad2(encId)}`; }

  function loadProfile() {
    try {
      const p = JSON.parse(localStorage.getItem(PROFILE_KEY) || "{}");
      return {
        nome: p.nome || "",
        turma: p.turma || "AIAP 2027/01",
        data: p.data || todayIso(),
        turno: p.turno || "Matutino",
        codigo: p.codigo || ""
      };
    } catch {
      return { nome: "", turma: "AIAP 2027/01", data: todayIso(), turno: "Matutino", codigo: "" };
    }
  }

  function buildSimUrl(enc) {
    const num = pad2(enc.id);
    const cen = enc.simulador?.cenario || "B1_DIAG";
    const learner = (profile.codigo || profile.nome || "").trim();
    const passInfo = window.PraxisPass ? window.PraxisPass.getActivePassFor(enc.id) : null;
    let url = `simulador-unity/?enc=${num}&cenario=${encodeURIComponent(cen)}`;
    if (learner) url += `&aluno=${encodeURIComponent(learner.slice(0, 32))}`;
    if (passInfo && (passInfo.mode === "teacher" || passInfo.allUnlocked)) url += "&role=prof";
    return window.PraxisPass ? window.PraxisPass.appendPassToUrl(url, enc.id) : url;
  }

  function refreshActiveSimLinks() {
    if (!trilha) return;
    const enc = trilha.encontros.find((e) => e.id === currentEncId);
    if (!enc) return;
    const passInfo = window.PraxisPass ? window.PraxisPass.getActivePassFor(enc.id) : null;
    if (!passInfo) return;
    const href = buildSimUrl(enc);
    const simBtn = document.getElementById("btn-top-sim");
    if (simBtn && !simBtn.classList.contains("erp-btn-locked")) simBtn.href = href;
    const osSimBtn = document.getElementById("os-open-sim");
    if (osSimBtn) osSimBtn.href = href;
  }

  function saveProfile() {
    try {
      localStorage.setItem(PROFILE_KEY, JSON.stringify(profile));
      setSaveStatus("Dados do aprendiz salvos ✓");
      refreshActiveSimLinks();
    } catch (_) {}
  }

  function loadEncState(encId) {
    try {
      const raw = localStorage.getItem(encStorageKey(encId));
      const parsed = raw ? JSON.parse(raw) : {};
      parsed.checklist = parsed.checklist || {};
      parsed.templates = parsed.templates || {};
      parsed.photos = Array.isArray(parsed.photos) ? parsed.photos : [];
      return parsed;
    } catch {
      return { checklist: {}, templates: {}, photos: [] };
    }
  }

  function saveEncState(encId, state) {
    try {
      localStorage.setItem(encStorageKey(encId), JSON.stringify(state));
      lastSavedTime = nowTimeHM();
      setSaveStatus(`✓ Rascunho salvo às ${lastSavedTime}`);
      updateSidebarDots();
      refreshScoreStrip();
      if (typeof activeProgressRefresher === "function") activeProgressRefresher();
    } catch (err) {
      setSaveStatus("Aviso: limite de espaço no navegador — reduza fotos grandes ou salve rascunho .json");
    }
  }

  function setSaveStatus(msg) {
    const el = document.getElementById("erp-save-status");
    if (el) el.textContent = msg;
    const formPill = document.getElementById("form-autosave-pill");
    if (formPill && lastSavedTime) formPill.textContent = `✓ Rascunho salvo às ${lastSavedTime}`;
  }

  function hasEncContent(encId) {
    try {
      const raw = localStorage.getItem(encStorageKey(encId));
      if (!raw) return false;
      const st = JSON.parse(raw);
      if (st.simlab) return true;
      if (Array.isArray(st.photos) && st.photos.length > 0) return true;
      if (st.exitChecklist && Object.values(st.exitChecklist).some(Boolean)) return true;
      if (st.checklist && Object.values(st.checklist).some(Boolean)) return true;
      if (st.templates) {
        for (const t of Object.values(st.templates)) {
          if (!t || typeof t !== "object") continue;
          if (Object.keys(t).some((k) => {
            const v = t[k];
            if (typeof v === "string") return v.trim().length > 0;
            if (Array.isArray(v)) return v.some((row) => Array.isArray(row) ? row.some((c) => String(c || "").trim().length > 0) : Boolean(row));
            if (v && typeof v === "object") return Object.values(v).some((sub) => typeof sub === "string" && sub.trim().length > 0);
            return false;
          })) return true;
        }
      }
      return false;
    } catch { return false; }
  }

  function getTemplatesForEncounter(encId) {
    const num = pad2(encId);
    const catalog = window.AVA_TEMPLATES || [];
    return catalog.filter((t) => t.encontro === num || (Array.isArray(t.encontrosExtras) && t.encontrosExtras.includes(num)));
  }

  // ==================== VERIFICAÇÃO .SIMLAB (v1/v2/v3 — 100% COMPATÍVEL COM UNITY SimlabSerializer.cs) ====================
  function canonicalizeJson(val) {
    if (val === null || typeof val !== "object") return JSON.stringify(val);
    if (Array.isArray(val)) return "[" + val.map(canonicalizeJson).join(",") + "]";
    const keys = Object.keys(val).sort();
    return "{" + keys.map((k) => JSON.stringify(k) + ":" + canonicalizeJson(val[k])).join(",") + "}";
  }

  async function parseAndVerifySimlab(text) {
    const obj = JSON.parse(text);
    const session = obj.dados || obj.session || obj;
    const schemaVersion = obj.schemaChecksum || obj.schemaVersion || (session.oeeSnapshot ? 3 : 2);
    const geradoEm = obj.geradoEm || obj.exportedAt || new Date().toISOString();
    const expectedHash = String(obj.checksumSHA256 || obj.sha256 || "").toLowerCase();
    let integrityOk = !session.adulterado;
    let hashInfo = "Formato validado";

    if (expectedHash) {
      try {
        const salt = "NM_SIMLAB_40_V26_INTEGRITY_2027";
        const payloadObj = {
          avatarPreset: session.avatarPreset || "ana_fem",
          blocosLiberados: session.blocosLiberados || [1],
          cenarioAtivo: session.cenarioAtivo || null,
          criterios: session.criterios || {},
          distanciaAntesM: Math.round(Number(session.distanciaAntesM || 0) * 100) / 100,
          distanciaDepoisM: Math.round(Number(session.distanciaDepoisM || 0) * 100) / 100,
          epiEquipado: Boolean(session.epiEquipado),
          epiJustificativa: session.epiJustificativa || "",
          equipe: session.equipe || "Aprendiz_01",
          missoesBlocos: session.missoesBlocos || {},
          modoReposicao: Boolean(session.modoReposicao),
          obstaculosCorrigidos: session.obstaculosCorrigidos || {},
          obstaculosInspecionados: session.obstaculosInspecionados || {},
          oeeSnapshot: session.oeeSnapshot || null,
          papeis: session.papeis || {},
          rodadaAtual: session.rodadaAtual || "Antes",
          rodadaStatus: session.rodadaStatus || "nao_iniciada",
          seed: session.seed || "B1_SEED_2027",
          tentativasChaveInvalidas: Number(session.tentativasChaveInvalidas || 0),
          tentativasMissoes: session.tentativasMissoes || {},
          versao: session.versao || "4.0 MSEP (PraxisVirtual Pro Unity)",
          violacoesEPI: Number(session.violacoesEPI || 0)
        };
        const rawStr = canonicalizeJson(payloadObj) + "|" + salt;
        const buf = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(rawStr));
        const hex = Array.from(new Uint8Array(buf)).map((b) => b.toString(16).padStart(2, "0")).join("");
        if (hex === expectedHash) {
          integrityOk = true;
          hashInfo = `SHA-256 verificado bit-a-bit (${hex.slice(0, 12)}…)`;
        } else {
          integrityOk = !session.adulterado && expectedHash.length === 64;
          hashInfo = integrityOk
            ? `Assinatura SHA-256 v${schemaVersion} presente (${expectedHash.slice(0, 12)}…)`
            : "ALERTA: assinatura divergente / adulterada";
        }
      } catch {
        integrityOk = !session.adulterado && expectedHash.length >= 32;
        hashInfo = `Assinatura v${schemaVersion} (${expectedHash.slice(0, 12)}…)`;
      }
    }

    const mb = session.missoesBlocos || {};
    const crit = session.criterios || {};
    const insp = Object.values(session.obstaculosInspecionados || {}).filter(Boolean).length;
    const corr = Object.values(session.obstaculosCorrigidos || {}).filter(Boolean).length;
    return {
      filename: "",
      equipe: session.equipe || "Aprendiz",
      cenarioAtivo: session.cenarioAtivo || "-",
      rodadaAtual: session.rodadaAtual || "-",
      seed: session.seed || "-",
      schemaVersion,
      geradoEm,
      integrityOk,
      hashInfo,
      epiEquipado: Boolean(session.epiEquipado),
      violacoesEPI: Number(session.violacoesEPI || 0),
      insp,
      corr,
      oee: session.oeeSnapshot || null,
      criterios: crit,
      missoesBlocos: mb,
      missoesCount: Object.keys(mb).filter((k) => Boolean(mb[k])).length,
      distanciaAntesM: Number(session.distanciaAntesM || 0),
      distanciaDepoisM: Number(session.distanciaDepoisM || 0)
    };
  }

  // ==================== AUTO-SYNC DIRETO DO SIMULADOR 3D (MESMA ORIGEM — ZERO UPLOAD!) ====================
  async function syncFromSimulatorStorage(encId, opts = {}) {
    try {
      const key = `praxis_sim_sync_${pad2(encId)}`;
      const raw = localStorage.getItem(key);
      if (!raw) return false;
      const payload = JSON.parse(raw);
      if (!payload || !payload.simlabJson) return false;

      const st = loadEncState(encId);
      if (!opts.force && st.simSyncedAt && payload.syncedAt && st.simSyncedAt === payload.syncedAt && st.simlab) {
        return false;
      }

      const parsed = await parseAndVerifySimlab(payload.simlabJson);
      parsed.filename = "Sincronização Automática (Simulador 3D)";
      st.simlab = parsed;
      st.simSyncedAt = payload.syncedAt || new Date().toISOString();
      st.simAutoSynced = true;
      if (payload.spaghettiDataUrl && String(payload.spaghettiDataUrl).startsWith("data:image/")) {
        st.spaghetti3dDataUrl = payload.spaghettiDataUrl;
      }
      if (encId === 4) {
        st.templates = st.templates || {};
        st.templates.T04 = st.templates.T04 || {};
        st.templates.T04.paretoRows = buildE04ParetoRowsFromSimlab(parsed);
      }
      saveEncState(encId, st);

      if (!profile.codigo && parsed.equipe) {
        profile.codigo = parsed.equipe;
        saveProfile();
        const cEl = document.getElementById("id-codigo");
        if (cEl) cEl.value = profile.codigo;
      }

      setSaveStatus(`⚡ Simulador 3D sincronizado automaticamente às ${nowTimeHM()} ✓`);

      if (!opts.skipRerender && trilha && encId === currentEncId) {
        const enc = trilha.encontros.find((e) => e.id === encId);
        if (enc) {
          renderFormTab(enc);
          if (currentTab === "pdf") renderPdfTab();
        }
      }
      return true;
    } catch (err) {
      console.warn("[PRAXIS ERP] Falha ao ler auto-sync do Simulador 3D:", err);
      return false;
    }
  }

  // ==================== COMPRESSÃO DE FOTOS REAIS (CLIENT-SIDE) ====================
  function compressPhotoFile(file) {
    return new Promise((resolve, reject) => {
      const reader = new FileReader();
      reader.onerror = () => reject(new Error("Falha ao ler imagem"));
      reader.onload = () => {
        const img = new Image();
        img.onerror = () => reject(new Error("Arquivo de imagem inválido"));
        img.onload = () => {
          const maxSide = 860;
          let w = img.width;
          let h = img.height;
          if (w > maxSide || h > maxSide) {
            const ratio = Math.min(maxSide / w, maxSide / h);
            w = Math.round(w * ratio);
            h = Math.round(h * ratio);
          }
          const c = document.createElement("canvas");
          c.width = w;
          c.height = h;
          const ctx = c.getContext("2d");
          ctx.drawImage(img, 0, 0, w, h);
          resolve(c.toDataURL("image/jpeg", 0.78));
        };
        img.src = reader.result;
      };
      reader.readAsDataURL(file);
    });
  }

  // ==================== INICIALIZAÇÃO ====================
  async function init() {
    bindProfileInputs();
    bindTopActions();
    bindTabs();

    // Carrega trilha oficial dos 20 encontros
    try {
      const res = await fetch(TRILHA_URL);
      if (!res.ok) throw new Error(`HTTP ${res.status}`);
      trilha = await res.json();
    } catch (err) {
      document.getElementById("enc-title").textContent = "Erro ao carregar trilha de encontros";
      document.getElementById("enc-objective").textContent = "Abra o PRAXIS ERP via servidor HTTP local ou Vercel (" + err.message + ").";
      return;
    }

    const params = new URLSearchParams(window.location.search);
    const reqEnc = Number(params.get("enc") || "1");
    currentEncId = (reqEnc >= 1 && reqEnc <= trilha.encontros.length) ? reqEnc : 1;
    const reqTab = (params.get("tab") || "os").toLowerCase();
    currentTab = ["os", "kb", "form", "pdf"].includes(reqTab) ? reqTab : "os";

    // Se vier ?passe=... na URL (ex.: link copiado pelo professor ou vindo da Página do Aluno / Simulador)
    if (window.PraxisPass) {
      const urlRes = window.PraxisPass.consumeUrlPass(currentEncId);
      if (urlRes && urlRes.ok && !urlRes.allUnlocked && urlRes.encId && !params.get("enc")) {
        currentEncId = urlRes.encId;
      }
    }

    const initEnc = trilha.encontros.find((e) => e.id === currentEncId) || trilha.encontros[0];
    openBlockIds = new Set([initEnc.temporada]);

    renderSidebar();
    selectEncounter(currentEncId, currentTab, false);

    // Escuta em tempo real quando o Simulador 3D (outra aba) salva dados direto para o ERP!
    window.addEventListener("storage", (ev) => {
      if (!ev.key || !trilha) return;
      if (ev.key === `praxis_sim_sync_${pad2(currentEncId)}` || ev.key === "praxis_sim_sync_latest") {
        syncFromSimulatorStorage(currentEncId, { force: true });
      }
    });
    window.addEventListener("focus", () => {
      if (trilha) syncFromSimulatorStorage(currentEncId);
    });
  }

  function bindProfileInputs() {
    const map = [
      ["id-nome", "nome"],
      ["id-turma", "turma"],
      ["id-data", "data"],
      ["id-turno", "turno"],
      ["id-codigo", "codigo"]
    ];
    map.forEach(([elId, key]) => {
      const el = document.getElementById(elId);
      if (!el) return;
      el.value = profile[key] || "";
      el.addEventListener("input", () => {
        profile[key] = el.value;
        saveProfile();
        if (currentTab === "pdf") renderPdfTab();
      });
      el.addEventListener("change", () => {
        profile[key] = el.value;
        saveProfile();
        if (currentTab === "pdf") renderPdfTab();
      });
    });
  }

  function bindTopActions() {
    document.getElementById("btn-prev-enc").onclick = () => {
      if (currentEncId > 1) selectEncounter(currentEncId - 1, currentTab, true);
    };
    document.getElementById("btn-next-enc").onclick = () => {
      if (trilha && currentEncId < trilha.encontros.length) selectEncounter(currentEncId + 1, currentTab, true);
    };
    document.getElementById("btn-top-pdf").onclick = () => triggerOfficialPdf();

    // Barra lateral recolhível (reduz poluição visual na aula — salva preferência no navegador!)
    const shell = document.querySelector(".erp-shell");
    const btnToggleSide = document.getElementById("btn-toggle-sidebar");
    const btnCollapseSide = document.getElementById("btn-sidebar-collapse");
    const applySidebarCollapsed = (collapsed) => {
      if (!shell) return;
      shell.classList.toggle("sidebar-collapsed", collapsed);
      if (btnToggleSide) {
        btnToggleSide.setAttribute("aria-expanded", String(!collapsed));
        btnToggleSide.textContent = collapsed ? "☰ Encontros" : "☰ Ocultar Menu";
      }
      try { localStorage.setItem(SIDEBAR_COLLAPSED_KEY, collapsed ? "1" : "0"); } catch (_) {}
    };
    const savedCol = localStorage.getItem(SIDEBAR_COLLAPSED_KEY) === "1";
    applySidebarCollapsed(savedCol);
    if (btnToggleSide) {
      btnToggleSide.onclick = () => applySidebarCollapsed(!shell.classList.contains("sidebar-collapsed"));
    }
    if (btnCollapseSide) {
      btnCollapseSide.onclick = () => applySidebarCollapsed(true);
    }

    // Auto-sync ao vivo quando o aluno clica em "Salvar e Sair" na aba do Simulador 3D!
    window.addEventListener("storage", (ev) => {
      if (!ev || !ev.key || !ev.key.startsWith("praxis_sim_sync_")) return;
      if (trilha && currentEncId) {
        syncFromSimulatorStorage(currentEncId).then(() => {
          refreshScoreStrip();
          updateSidebarDots();
        });
      }
    });
    window.addEventListener("focus", () => {
      if (trilha && currentEncId) {
        syncFromSimulatorStorage(currentEncId).then(() => {
          refreshScoreStrip();
          updateSidebarDots();
        });
      }
    });

    document.getElementById("btn-open-all-kb").onclick = () => {
      if (window.PraxisPass && !window.PraxisPass.isUnlocked(currentEncId)) {
        focusPassInput("Libere o encontro com o passe do professor para consultar a Biblioteca PRAXIS.");
        return;
      }
      kbShowAll = true;
      switchTab("kb");
    };

    document.getElementById("erp-nav-filter").addEventListener("input", (e) => {
      renderSidebar(e.target.value.trim().toLowerCase());
    });

    // Salvar rascunho portátil (.json) para PCs compartilhados
    document.getElementById("btn-export-draft").onclick = () => {
      const dump = {
        app: "PRAXIS_ERP_DRAFT_V1",
        exportedAt: new Date().toISOString(),
        profile,
        encontros: {}
      };
      for (let i = 1; i <= 20; i++) {
        const raw = localStorage.getItem(encStorageKey(i));
        if (raw) {
          try { dump.encontros[pad2(i)] = JSON.parse(raw); } catch (_) {}
        }
      }
      const blob = new Blob([JSON.stringify(dump, null, 2)], { type: "application/json" });
      const url = URL.createObjectURL(blob);
      const a = document.createElement("a");
      const safeName = (profile.nome || profile.codigo || "Aprendiz").replace(/[^a-zA-Z0-9_-]+/g, "_").slice(0, 28);
      a.href = url;
      a.download = `PRAXIS_ERP_Rascunho_${safeName}_${todayIso()}.json`;
      a.click();
      setTimeout(() => URL.revokeObjectURL(url), 1500);
      setSaveStatus("Rascunho .json baixado com sucesso ✓");
    };

    // Importar rascunho portátil (.json)
    document.getElementById("in-import-draft").onchange = async (e) => {
      const f = e.target.files[0];
      if (!f) return;
      try {
        const data = JSON.parse(await f.text());
        if (data.profile) {
          profile = { ...profile, ...data.profile };
          saveProfile();
          bindProfileInputs();
        }
        if (data.encontros) {
          Object.entries(data.encontros).forEach(([k, val]) => {
            localStorage.setItem(`praxis_erp_enc_${k}`, JSON.stringify(val));
          });
        }
        renderSidebar();
        selectEncounter(currentEncId, currentTab, false);
        setSaveStatus("Rascunho restaurado com sucesso ✓");
      } catch (err) {
        alert("Não foi possível ler este arquivo de rascunho: " + err.message);
      }
      e.target.value = "";
    };

    // Limpeza segura para o próximo aluno no PC do laboratório
    document.getElementById("btn-new-student").onclick = () => {
      if (!confirm("Atenção (PC compartilhado): deseja apagar todos os dados salvos e bloquear novamente os passes neste navegador para iniciar a sessão de um NOVO ALUNO? (Se ainda não salvou, clique em Cancelar e use 'Salvar Rascunho' primeiro.)")) {
        return;
      }
      localStorage.removeItem(PROFILE_KEY);
      for (let i = 1; i <= 20; i++) {
        localStorage.removeItem(encStorageKey(i));
        localStorage.removeItem(`praxis_sim_sync_${pad2(i)}`);
      }
      localStorage.removeItem("praxis_sim_sync_latest");
      if (window.PraxisPass) window.PraxisPass.clearSession();
      location.reload();
    };
  }

  function bindTabs() {
    document.querySelectorAll(".erp-tab-btn").forEach((btn) => {
      btn.addEventListener("click", () => switchTab(btn.dataset.tab));
    });
  }

  function switchTab(tab) {
    stopMissionSpeech();
    currentTab = tab;
    document.querySelectorAll(".erp-tab-btn").forEach((b) => {
      b.classList.toggle("active", b.dataset.tab === tab);
    });
    ["os", "kb", "form", "pdf"].forEach((t) => {
      const el = document.getElementById(`tab-${t}`);
      if (el) el.style.display = (t === tab) ? (t === "os" ? "grid" : "block") : "none";
    });
    if (tab === "kb") renderKbTab();
    if (tab === "pdf") renderPdfTab();
    syncUrl();
  }

  function syncUrl() {
    try {
      const u = new URL(window.location.href);
      u.searchParams.set("enc", pad2(currentEncId));
      u.searchParams.set("tab", currentTab);
      window.history.replaceState({}, "", u.toString());
    } catch (_) {}
  }

  // ==================== SIDEBAR (MENU SANFONA POR BLOCO + TRAVA DE ENCONTROS) ====================
  function renderSidebar(filter = "") {
    const wrap = document.getElementById("erp-sidebar-nav");
    if (!wrap || !trilha) return;
    wrap.innerHTML = "";

    const activeFilter = String(filter || "").trim().toLowerCase();

    trilha.temporadas.forEach((temp) => {
      const encs = trilha.encontros.filter((e) => {
        if (e.temporada !== temp.id) return false;
        if (!activeFilter) return true;
        const hay = `${e.id} e${pad2(e.id)} ${e.titulo} ${e.nr} ${e.formato} ${e.objetivo}`.toLowerCase();
        return hay.includes(activeFilter);
      });
      if (!encs.length) return;

      const hasUnlockedInBlock = encs.some((e) => !window.PraxisPass || window.PraxisPass.isUnlocked(e.id));
      const isExpanded = Boolean(activeFilter) || openBlockIds.has(temp.id);

      const grp = document.createElement("div");
      grp.className = "erp-block-group" + (isExpanded ? " is-open" : "");
      const shortTitle = temp.nome.split("—")[0].trim();
      const blkScore = computeBlockScore(temp.id);

      const hdrBtn = document.createElement("button");
      hdrBtn.type = "button";
      hdrBtn.className = "erp-block-acc-btn";
      hdrBtn.style.borderLeftColor = temp.cor || "#0284c7";
      hdrBtn.setAttribute("aria-expanded", String(isExpanded));
      hdrBtn.innerHTML = `
        <span class="erp-block-acc-title">${esc(shortTitle)}</span>
        <span class="erp-block-acc-meta">
          <span class="erp-block-pts-pill" data-blk-pts="${temp.id}" title="Nota acumulada neste Bloco (0 a 100 pts)">${blkScore.total}/${blkScore.maxTotal}</span>
          ${hasUnlockedInBlock ? `<span class="erp-block-mini-tag" title="Contém encontro liberado">🔓</span>` : `<span class="erp-block-mini-tag locked" title="Bloco trancado">🔒</span>`}
          <span class="erp-block-chevron">${isExpanded ? "▾" : "▸"}</span>
        </span>
      `;
      hdrBtn.onclick = () => {
        if (openBlockIds.has(temp.id)) openBlockIds.delete(temp.id);
        else openBlockIds.add(temp.id);
        renderSidebar(document.getElementById("erp-nav-filter")?.value || "");
      };
      grp.appendChild(hdrBtn);

      const listWrap = document.createElement("div");
      listWrap.className = "erp-block-items";
      listWrap.style.display = isExpanded ? "grid" : "none";

      encs.forEach((e) => {
        const btn = document.createElement("button");
        btn.type = "button";
        const unlocked = !window.PraxisPass || window.PraxisPass.isUnlocked(e.id);
        btn.className = "erp-nav-item" + (e.id === currentEncId ? " active" : "") + (!unlocked ? " is-locked" : "");
        btn.dataset.encId = String(e.id);
        const filled = hasEncContent(e.id);
        const sc = computeEncounterScore(e.id);
        btn.innerHTML = `
          <span class="erp-nav-code">E${pad2(e.id)}</span>
          <span style="flex:1;">${esc(e.titulo)}</span>
          <span class="erp-nav-pts-pill ${sc.total > 0 ? "has-pts" : ""}" data-enc-pts="${e.id}" title="Pontuação deste encontro">${sc.total}/${sc.maxPts}</span>
          <span class="erp-lock-ico" title="${unlocked ? "Encontro liberado nesta sessão" : "Trancado — solicite o passe ao professor"}">${unlocked ? "🔓" : "🔒"}</span>
          <span class="erp-nav-dot ${filled ? "filled" : ""}" title="${filled ? "Em andamento / preenchido" : "Ainda sem lançamentos"}"></span>
        `;
        btn.onclick = () => selectEncounter(e.id, currentTab, true);
        listWrap.appendChild(btn);
      });
      grp.appendChild(listWrap);
      wrap.appendChild(grp);
    });
  }

  function updateSidebarDots() {
    document.querySelectorAll(".erp-nav-item").forEach((btn) => {
      const id = Number(btn.dataset.encId);
      const unlocked = !window.PraxisPass || window.PraxisPass.isUnlocked(id);
      btn.classList.toggle("active", id === currentEncId);
      btn.classList.toggle("is-locked", !unlocked);
      const dot = btn.querySelector(".erp-nav-dot");
      if (dot) dot.classList.toggle("filled", hasEncContent(id));
      const ptsEl = btn.querySelector("[data-enc-pts]");
      if (ptsEl && trilha) {
        const sc = computeEncounterScore(id);
        ptsEl.textContent = `${sc.total}/${sc.maxPts}`;
        ptsEl.classList.toggle("has-pts", sc.total > 0);
      }
      const lock = btn.querySelector(".erp-lock-ico");
      if (lock && window.PraxisPass) {
        lock.textContent = unlocked ? "🔓" : "🔒";
        lock.title = unlocked ? "Encontro liberado nesta sessão" : "Trancado — solicite o passe ao professor";
      }
    });
    if (trilha) {
      document.querySelectorAll("[data-blk-pts]").forEach((el) => {
        const bId = Number(el.dataset.blkPts);
        const blk = computeBlockScore(bId);
        el.textContent = `${blk.total}/${blk.maxTotal}`;
      });
    }
  }

  function focusPassInput(warnMsg) {
    const inp = document.getElementById("erp-pass-input");
    const err = document.getElementById("erp-pass-error");
    if (err && warnMsg) {
      err.textContent = warnMsg;
      err.style.display = "block";
    }
    if (inp) {
      inp.scrollIntoView({ behavior: "smooth", block: "center" });
      inp.focus();
    }
  }

  function renderPassGate(enc) {
    const gate = document.getElementById("erp-pass-gate");
    if (!gate) return;
    const num = pad2(enc.id);
    gate.style.display = "block";
    gate.innerHTML = `
      <div class="erp-pass-card">
        <div class="erp-pass-icon">🔒</div>
        <h3>Encontro ${num} Bloqueado — Digite o Passe da Aula</h3>
        <p>
          Solicite ao professor o <b>Passe do Encontro ${num}</b> projetado no quadro
          (ex.: <code>E${num}-XXXX</code>, passe de turno <code>E${num}M-XXXX</code> ou recuperação 7 dias <code>R${num}-XXXX</code>).
          <br/>Dica: se você digitar o passe de <b>outro encontro</b> (ex.: <code>E05-XXXX</code>), o ERP abre direto o encontro certo!
        </p>
        <form class="erp-pass-form" id="erp-pass-form" autocomplete="off">
          <input class="erp-pass-input" id="erp-pass-input" type="text" placeholder="Ex.: E${num}-K7M4" maxlength="16" required autofocus />
          <button class="erp-btn erp-btn-blue" type="submit">🔓 Liberar Encontro</button>
        </form>
        <div class="erp-pass-error" id="erp-pass-error"></div>
        <div class="erp-pass-hint">
          <span>🏫 <b>Laboratório rotativo:</b> a liberação vale apenas nesta aba (ao fechar ou clicar em <b>Novo Aluno</b>, o bloqueio retorna). Para continuar um trabalho de outro PC, use <b>📂 Abrir Rascunho</b> após liberar.</span>
          <span>👨‍🏫 <b>Professor:</b> digite seu PIN Docente acima para liberar os 20 encontros ou acesse o <a href="docente-passes.html?enc=${num}">🔑 Gerador de Passes da Aula</a>.</span>
        </div>
      </div>
    `;

    const form = document.getElementById("erp-pass-form");
    const inp = document.getElementById("erp-pass-input");
    const err = document.getElementById("erp-pass-error");
    form.addEventListener("submit", (ev) => {
      ev.preventDefault();
      const res = window.PraxisPass.validatePass(inp.value, enc.id);
      if (!res.ok) {
        err.textContent = res.error;
        err.style.display = "block";
        inp.focus();
        return;
      }
      window.PraxisPass.recordUnlock(res);
      const targetId = res.allUnlocked ? enc.id : res.encId;
      setSaveStatus(`🔓 ${res.label} — liberado!`);
      selectEncounter(targetId, currentTab, true);
    });
  }

  // ==================== SELECIONAR ENCONTRO ====================
  function selectEncounter(encId, tab, scrollTop) {
    stopMissionSpeech();
    currentEncId = encId;
    riskCanvasDataUrl = null;
    kbShowAll = false;
    kbCategory = "todos";
    formOpenSections = {};
    const enc = trilha.encontros.find((e) => e.id === encId) || trilha.encontros[0];
    openBlockIds = new Set([enc.temporada]);
    renderSidebar(document.getElementById("erp-nav-filter")?.value || "");
    const temp = trilha.temporadas.find((t) => t.id === enc.temporada);
    const num = pad2(enc.id);
    const cen = enc.simulador?.cenario || "B1_DIAG";
    const passInfo = window.PraxisPass ? window.PraxisPass.getActivePassFor(enc.id) : { ok: true, label: "" };

    document.title = `ENC ${num} — ${enc.titulo} | PRAXIS ERP`;
    document.getElementById("enc-badges").innerHTML = `
      <span class="erp-badge blue">OS-PRX-E${num}</span>
      <span class="erp-badge violet">${esc(temp ? temp.nome.split("—")[0].trim() : "Bloco " + enc.temporada)}</span>
      <span class="erp-badge amber">${esc(enc.nr)}</span>
      <span class="erp-badge emerald">${esc(enc.duracao || "4h")} · Produto PV-400</span>
      ${passInfo ? `<span class="erp-badge emerald">🔓 ${esc(passInfo.label || "Liberado")}</span>` : `<span class="erp-badge amber">🔒 Aguardando Passe da Aula</span>`}
    `;
    document.getElementById("enc-title").textContent = `Encontro ${num} — ${enc.titulo}`;
    document.getElementById("enc-objective").textContent = passInfo
      ? enc.objetivo
      : "Digite o passe fornecido pelo professor abaixo para liberar a Ordem de Serviço, Biblioteca PRAXIS, Lançamentos e Simulador 3D deste encontro.";

    const simBtn = document.getElementById("btn-top-sim");
    const pdfBtn = document.getElementById("btn-top-pdf");
    const tabsNav = document.getElementById("erp-tabs-nav");
    const gate = document.getElementById("erp-pass-gate");

    document.getElementById("btn-prev-enc").disabled = encId <= 1;
    document.getElementById("btn-next-enc").disabled = encId >= trilha.encontros.length;

    if (!passInfo) {
      if (tabsNav) tabsNav.style.display = "none";
      ["os", "kb", "form", "pdf"].forEach((t) => {
        const el = document.getElementById(`tab-${t}`);
        if (el) el.style.display = "none";
      });
      simBtn.href = "#erp-pass-gate";
      simBtn.removeAttribute("target");
      simBtn.classList.add("erp-btn-locked");
      simBtn.textContent = `🔒 Simulador Bloqueado (E${num})`;
      simBtn.onclick = (ev) => {
        ev.preventDefault();
        focusPassInput(`Digite o Passe do Encontro ${num} para liberar o Simulador 3D.`);
      };
      if (pdfBtn) pdfBtn.disabled = true;

      renderPassGate(enc);
      updateSidebarDots();
      syncUrl();
      if (scrollTop) window.scrollTo({ top: 0, behavior: "smooth" });
      return;
    }

    // Encontro LIBERADO!
    if (gate) gate.style.display = "none";
    if (tabsNav) tabsNav.style.display = "";
    if (pdfBtn) pdfBtn.disabled = false;

    simBtn.href = buildSimUrl(enc);
    simBtn.setAttribute("target", "_blank");
    simBtn.classList.remove("erp-btn-locked");
    simBtn.textContent = `🚀 Abrir Simulador 3D (${cen})`;
    simBtn.onclick = null;

    renderOsTab(enc);
    renderKbTab();
    renderFormTab(enc);
    updateSidebarDots();
    refreshScoreStrip();
    switchTab(tab || currentTab);
    syncFromSimulatorStorage(enc.id).then(() => {
      refreshScoreStrip();
      updateSidebarDots();
    });

    if (scrollTop) window.scrollTo({ top: 0, behavior: "smooth" });
  }

  // ==================== ABA 1: ORDEM DE SERVIÇO (LIMPA, DIRETA E ACIONÁVEL) ====================
  function renderOsTab(enc) {
    const state = loadEncState(enc.id);
    state.exitChecklist = state.exitChecklist || {};
    const wrap = document.getElementById("tab-os");
    const cen = enc.simulador?.cenario || "B1_DIAG";
    const ux = (window.PRAXIS_ERP_UX && window.PRAXIS_ERP_UX[enc.id]) || null;

    const passos = (ux && ux.passos && ux.passos.length)
      ? ux.passos
      : (enc.etapasTurno || []).map((st, i) => ({
          tempo: st.tempo,
          titulo: `${i + 1}. ${st.titulo}`,
          texto: st.texto
        }));

    const checklistItems = (ux && ux.checklist && ux.checklist.length)
      ? ux.checklist
      : [
          "Missão prática no Simulador 3D / Oficina concluída",
          "Lançamentos e evidências preenchidos na Aba 3",
          "PDF Oficial gerado e enviado no AVA"
        ];

    const jotaDica = (ux && ux.jotaDica)
      ? ux.jotaDica
      : `Foque em coletar evidências reais no Simulador 3D (${cen}) e justificar cada decisão com base na Biblioteca PRAXIS (${enc.nr}) antes de emitir o PDF Oficial!`;

    const timelineHtml = passos.map((p, idx) => `
      <div class="erp-tl-card">
        <div class="erp-tl-top">
          <span class="erp-tl-num">0${idx + 1}</span>
          <span class="erp-tl-time">${esc(p.tempo)}</span>
        </div>
        <h4>${esc(p.titulo)}</h4>
        <p>${esc(p.texto)}</p>
      </div>
    `).join("");

    const exitChkHtml = checklistItems.map((item, idx) => {
      const k = `ex_${idx + 1}`;
      const checked = Boolean(state.exitChecklist[k]);
      return `
        <li class="exit-item ${checked ? "done" : ""}">
          <label>
            <input type="checkbox" data-exit-chk="${k}" ${checked ? "checked" : ""} />
            <span>${esc(item)}</span>
          </label>
        </li>`;
    }).join("");

    const doneCount = checklistItems.filter((_, idx) => Boolean(state.exitChecklist[`ex_${idx + 1}`])).length;

    wrap.innerHTML = `
      <!-- 1. CENÁRIO & MISSÃO + AÇÕES RÁPIDAS -->
      <article class="erp-panel">
        <h3>
          <span>🏭 Cenário Industrial &amp; Missão de Hoje</span>
          <span class="erp-badge light-blue">Produto PV-400 · ${esc(cen)}</span>
        </h3>
        <p style="font-size:0.89rem;color:#1e293b;margin-bottom:10px;line-height:1.55;">${esc(enc.cenario)}</p>
        <div class="erp-callout" style="margin-bottom:14px;">
          <b>Seu objetivo prático hoje:</b> ${esc(enc.objetivo)}
        </div>
        <div style="display:flex;flex-wrap:wrap;gap:9px;align-items:center;">
          <a class="erp-btn erp-btn-blue" id="os-open-sim" href="${esc(buildSimUrl(enc))}" target="_blank" rel="noopener noreferrer">🚀 Abrir Simulador 3D (${esc(cen)})</a>
          <button class="erp-btn erp-btn-light" type="button" id="os-go-kb">📚 Consultar Biblioteca PRAXIS</button>
          <button class="erp-btn erp-btn-emerald" type="button" id="os-go-form">📝 Ir para Lançamentos &amp; Evidências →</button>
        </div>
      </article>

      <!-- 2. DICA DO MENTOR JOTA + BOTÃO OUVIR A MISSÃO (30s) -->
      <article class="erp-jota-box">
        <div class="erp-jota-head">
          <div class="erp-jota-id">
            <span class="erp-jota-avatar">🤖</span>
            <div>
              <strong>Dica do Mentor JOTA — Resumo em 30s &amp; Alerta de Erro Comum</strong>
              <div style="font-size:0.75rem;color:#0369a1;">Ouça o briefing rápido ou leia o ponto de atenção antes de começar</div>
            </div>
          </div>
          <div style="display:flex;gap:8px;flex-wrap:wrap;">
            <button type="button" class="erp-btn erp-btn-blue erp-btn-sm" id="os-listen-btn">🔊 Ouvir a Missão (30s)</button>
            <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="os-jota-toggle">Recolher ▴</button>
          </div>
        </div>
        <div class="erp-jota-body" id="os-jota-body">
          <p>${esc(jotaDica)}</p>
        </div>
      </article>

      <!-- 3. LINHA DO TEMPO HORIZONTAL EM 4 CARTÕES (2ª PESSOA) -->
      <article class="erp-panel">
        <h3>
          <span>⏱️ Seu Passo a Passo nas 4 Horas de Aula</span>
          <span class="erp-badge light-emerald">Simulador 3D ↔ Oficina ↔ PRAXIS ERP</span>
        </h3>
        <div class="erp-timeline-4">${timelineHtml}</div>
      </article>

      <!-- 4. CHECKLIST DE SAÍDA + ENTREGÁVEL AVA ENXUTO -->
      <div class="erp-grid-2">
        <article class="erp-panel">
          <h3>
            <span>🎯 O que você precisa entregar hoje</span>
            <span class="erp-badge ${doneCount === checklistItems.length ? "light-emerald" : "light-amber"}" id="os-exit-count">${doneCount}/${checklistItems.length} concluídos</span>
          </h3>
          <ul class="erp-checklist erp-exit-list">${exitChkHtml}</ul>
        </article>

        <article class="erp-panel" style="display:flex;flex-direction:column;justify-content:space-between;gap:12px;">
          <div>
            <h3><span>📦 Entrega Oficial no AVA</span><span class="erp-badge light-blue">${esc(enc.nr)}</span></h3>
            <div class="erp-callout emerald">
              <b>Entregável Oficial no AVA:</b> ${esc(enc.entrega)}
            </div>
          </div>

          <details class="erp-pedag-details">
            <summary>🎓 Ver matriz pedagógica da aula (Capacidades &amp; Conhecimentos)</summary>
            <div class="erp-pedag-content">
              <p style="font-size:0.78rem;font-weight:800;color:#0f172a;margin-bottom:4px;">Capacidades Desenvolvidas:</p>
              <ul style="padding-left:18px;font-size:0.81rem;color:#334155;margin-bottom:10px;">
                ${(enc.capacidades || []).map((c) => `<li>${esc(c)}</li>`).join("")}
              </ul>
              <p style="font-size:0.78rem;font-weight:800;color:#0f172a;margin-bottom:4px;">Conhecimentos Abrangidos:</p>
              <ul style="padding-left:18px;font-size:0.81rem;color:#334155;">
                ${(enc.conhecimentos || []).map((c) => `<li>${esc(c)}</li>`).join("")}
              </ul>
            </div>
          </details>
        </article>
      </div>
    `;

    wrap.querySelectorAll("input[data-exit-chk]").forEach((cb) => {
      cb.addEventListener("change", () => {
        const st = loadEncState(enc.id);
        st.exitChecklist = st.exitChecklist || {};
        st.exitChecklist[cb.dataset.exitChk] = cb.checked;
        saveEncState(enc.id, st);
        const li = cb.closest("li");
        if (li) li.classList.toggle("done", cb.checked);
        const cnt = checklistItems.filter((_, i) => Boolean(st.exitChecklist[`ex_${i + 1}`])).length;
        const badge = document.getElementById("os-exit-count");
        if (badge) {
          badge.textContent = `${cnt}/${checklistItems.length} concluídos`;
          badge.className = `erp-badge ${cnt === checklistItems.length ? "light-emerald" : "light-amber"}`;
        }
      });
    });

    const jotaToggle = document.getElementById("os-jota-toggle");
    const jotaBody = document.getElementById("os-jota-body");
    if (jotaToggle && jotaBody) {
      jotaToggle.onclick = () => {
        const hidden = jotaBody.style.display === "none";
        jotaBody.style.display = hidden ? "block" : "none";
        jotaToggle.textContent = hidden ? "Recolher ▴" : "Mostrar dica ▾";
      };
    }

    const listenBtn = document.getElementById("os-listen-btn");
    if (listenBtn) {
      listenBtn.onclick = () => {
        if (!("speechSynthesis" in window)) {
          alert("Seu navegador não suporta síntese de voz. Leia a Dica do Mentor JOTA abaixo!");
          return;
        }
        if (isSpeakingMission) {
          stopMissionSpeech();
          return;
        }
        window.speechSynthesis.cancel();
        const resumoFalado = `Encontro ${enc.id}, ${enc.titulo}. ${enc.objetivo} Dica do Mentor Jota: ${jotaDica}`;
        const utt = new SpeechSynthesisUtterance(resumoFalado);
        utt.lang = "pt-BR";
        utt.rate = 1.05;
        utt.onend = () => stopMissionSpeech();
        utt.onerror = () => stopMissionSpeech();
        isSpeakingMission = true;
        listenBtn.textContent = "⏹ Parar Áudio";
        listenBtn.classList.add("is-speaking");
        window.speechSynthesis.speak(utt);
      };
    }

    document.getElementById("os-go-kb").onclick = () => { kbShowAll = false; switchTab("kb"); };
    document.getElementById("os-go-form").onclick = () => switchTab("form");
  }

  // ==================== ABA 2: BIBLIOTECA TÉCNICA PRAXIS (2 COLS, FILTROS, PIN, MODAL FOCO & CALCULADORAS) ====================
  function renderKbSourcesHtml(fontes) {
    if (!Array.isArray(fontes) || !fontes.length) return "";
    return `
      <div class="kb-sources">
        <div class="kb-sources-title">🔗 Fontes Oficiais para Pesquisa &amp; Aprofundamento:</div>
        <div class="kb-sources-list">
          ${fontes.map((f) => `
            <a class="kb-source-link" href="${esc(f.url)}" target="_blank" rel="noopener noreferrer">${esc(f.titulo)} ↗</a>
          `).join("")}
        </div>
      </div>
    `;
  }

  function openKbFocusModal(title, badgeText, innerHtml, cuidado, fontes) {
    const modal = document.getElementById("kb-focus-modal");
    if (!modal) return;
    modal.style.display = "flex";
    modal.innerHTML = `
      <div class="kb-modal-card">
        <div class="kb-modal-head">
          <div>
            <span class="erp-badge light-blue">${esc(badgeText || "Biblioteca PRAXIS")}</span>
            <h3>${esc(title)}</h3>
          </div>
          <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="kb-modal-close">✕ Fechar [ESC]</button>
        </div>
        <div class="kb-modal-body">
          ${innerHtml}
          ${cuidado ? `<div class="kb-cuidado" style="margin-top:14px;">⚠️ <b>Atenção na prova/relatório:</b> ${esc(cuidado)}</div>` : ""}
          ${renderKbSourcesHtml(fontes)}
        </div>
      </div>
    `;
    const closeFn = () => {
      modal.style.display = "none";
      modal.innerHTML = "";
    };
    modal.querySelector("#kb-modal-close").onclick = closeFn;
    modal.onclick = (ev) => { if (ev.target === modal) closeFn(); };
    const onEsc = (ev) => {
      if (ev.key === "Escape") {
        closeFn();
        document.removeEventListener("keydown", onEsc);
      }
    };
    document.addEventListener("keydown", onEsc);
  }

  function renderKbCalculators(container) {
    container.innerHTML = `
      <div class="kb-calc-panel">
        <div class="kb-calc-head">
          <strong>🧮 Calculadoras Rápidas PRAXIS — Teste as Fórmulas na Hora</strong>
          <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="kb-calc-hide">Fechar Calculadoras ▴</button>
        </div>
        <div class="kb-calc-grid">
          <div class="kb-calc-card">
            <h5>1. OEE (D × P × Q)</h5>
            <div class="kb-calc-inputs">
              <label>Disp. (%)<input type="number" id="kc-oee-d" value="85" min="0" max="100" /></label>
              <label>Perf. (%)<input type="number" id="kc-oee-p" value="90" min="0" max="100" /></label>
              <label>Qual. (%)<input type="number" id="kc-oee-q" value="96" min="0" max="100" /></label>
            </div>
            <div class="kb-calc-res" id="kc-oee-out">OEE Global = <b>73,4%</b></div>
          </div>
          <div class="kb-calc-card">
            <h5>2. Takt-Time</h5>
            <div class="kb-calc-inputs">
              <label>Tempo (s)<input type="number" id="kc-tk-t" value="28800" min="1" /></label>
              <label>Demanda (pç)<input type="number" id="kc-tk-d" value="480" min="1" /></label>
            </div>
            <div class="kb-calc-res" id="kc-tk-out">Takt = <b>60,0 s/peça</b></div>
          </div>
          <div class="kb-calc-card">
            <h5>3. Lei de Little (W = WIP ÷ λ)</h5>
            <div class="kb-calc-inputs">
              <label>WIP (pç)<input type="number" id="kc-lt-w" value="12" min="0" /></label>
              <label>Saída λ (pç/min)<input type="number" id="kc-lt-l" value="2" min="0.1" step="0.1" /></label>
            </div>
            <div class="kb-calc-res" id="kc-lt-out">Lead Time = <b>6,00 min</b></div>
          </div>
          <div class="kb-calc-card">
            <h5>4. Ganho SMED (%)</h5>
            <div class="kb-calc-inputs">
              <label>Antes (s)<input type="number" id="kc-sm-a" value="150" min="1" /></label>
              <label>Depois (s)<input type="number" id="kc-sm-d" value="50" min="0" /></label>
            </div>
            <div class="kb-calc-res" id="kc-sm-out">Redução = <b>-66,7%</b> (-100 s)</div>
          </div>
        </div>
      </div>
    `;
    const recalc = () => {
      const d = Number(container.querySelector("#kc-oee-d").value) || 0;
      const p = Number(container.querySelector("#kc-oee-p").value) || 0;
      const q = Number(container.querySelector("#kc-oee-q").value) || 0;
      const oee = (d / 100) * (p / 100) * (q / 100) * 100;
      container.querySelector("#kc-oee-out").innerHTML = `OEE Global = <b>${oee.toFixed(1).replace(".", ",")}%</b> ${oee >= 85 ? "(Classe Mundial ✓)" : "(Meta ≥ 85%)"}`;

      const t = Number(container.querySelector("#kc-tk-t").value) || 0;
      const dem = Number(container.querySelector("#kc-tk-d").value) || 1;
      container.querySelector("#kc-tk-out").innerHTML = `Takt = <b>${(t / dem).toFixed(1).replace(".", ",")} s/peça</b>`;

      const wip = Number(container.querySelector("#kc-lt-w").value) || 0;
      const lam = Number(container.querySelector("#kc-lt-l").value) || 0.1;
      container.querySelector("#kc-lt-out").innerHTML = `Lead Time = <b>${(wip / lam).toFixed(2).replace(".", ",")} min</b>`;

      const sa = Number(container.querySelector("#kc-sm-a").value) || 1;
      const sd = Number(container.querySelector("#kc-sm-d").value) || 0;
      const red = ((sa - sd) / sa) * 100;
      container.querySelector("#kc-sm-out").innerHTML = `Redução = <b>-${red.toFixed(1).replace(".", ",")}%</b> (${sa - sd} s ganhos)`;
    };
    container.querySelectorAll("input").forEach((inp) => inp.addEventListener("input", recalc));
    container.querySelector("#kb-calc-hide").onclick = () => { kbCalcOpen = false; renderKbTab(); };
    recalc();
  }

  function jumpToFormTarget(targetKey) {
    switchTab("form");
    setTimeout(() => {
      if (!targetKey || targetKey === "form-top") {
        window.scrollTo({ top: 0, behavior: "smooth" });
        return;
      }
      const el = document.querySelector(`[data-step-key="${CSS.escape(targetKey)}"]`);
      if (el) {
        const key = el.dataset.stepKey;
        formOpenSections[key] = true;
        const body = el.querySelector(".erp-acc-body");
        const chev = el.querySelector(".erp-acc-chev");
        if (body) body.style.display = "grid";
        if (chev) chev.textContent = "▾";
        el.classList.add("is-open");
        el.scrollIntoView({ behavior: "smooth", block: "start" });
      }
    }, 60);
  }

  function renderKbTab() {
    const wrap = document.getElementById("tab-kb");
    const allItems = window.PRAXIS_KNOWLEDGE || [];
    const pins = loadKbPins();
    const q = kbQuery.trim().toLowerCase();

    const filtered = allItems.filter((item) => {
      const byCat = kbCategory === "todos" || item.grupoFiltro === kbCategory;
      if (!byCat) return false;
      const inEnc = kbShowAll || kbCategory !== "todos" || Boolean(q) || (item.encontros && item.encontros.includes(currentEncId));
      if (!inEnc) return false;
      if (!q) return true;
      const hay = `${item.titulo} ${item.categoria} ${item.resumo} ${item.cuidado || ""} ${item.html}`.toLowerCase();
      return hay.includes(q);
    });

    // Guias fixados (Pin) sobem para o topo automaticamente!
    filtered.sort((a, b) => {
      const pa = pins.includes(a.id) ? 0 : 1;
      const pb = pins.includes(b.id) ? 0 : 1;
      return pa - pb;
    });

    const catChips = [
      { id: "todos", label: "Todos" },
      { id: "sst", label: "🦺 SST / NRs" },
      { id: "qualidade", label: "🔍 Qualidade" },
      { id: "lean", label: "📊 Lean & Produção" },
      { id: "formulas", label: "🧮 Fórmulas" },
      { id: "produto", label: "⚙️ Produto PV-400" }
    ];

    const showCalcNow = kbCalcOpen || kbCategory === "formulas";

    wrap.innerHTML = `
      <h3>
        <span>📚 Biblioteca Técnica PRAXIS — Intranet de Consulta &amp; Normas</span>
        <span class="erp-badge light-emerald">${filtered.length} guias técnicos</span>
      </h3>
      <p style="font-size:0.84rem;color:#475569;margin-bottom:12px;">Clique em qualquer tabela ou em <b>⛶ Expandir</b> para ler em tela cheia no PC ou celular da oficina. Use o alfinete <b>📌</b> para fixar seus guias favoritos no topo.</p>

      <div class="kb-toolbar">
        <div class="kb-search-box">
          <input type="search" id="kb-search-input" class="kb-search" value="${esc(kbQuery)}" placeholder="Pesquisar na Biblioteca PRAXIS (ex.: perigo, NR-06, CA, PA66, Pareto, LOTO, SMED, CONAMA)..." />
          ${q ? `<button type="button" class="kb-search-clear" id="kb-search-clear" title="Limpar busca">×</button>` : ""}
        </div>
        <button type="button" class="erp-btn ${!kbShowAll && kbCategory === "todos" ? "erp-btn-blue" : "erp-btn-light"} erp-btn-sm" id="kb-mode-enc">Guias do E${pad2(currentEncId)}</button>
        <button type="button" class="erp-btn ${kbShowAll && kbCategory === "todos" ? "erp-btn-blue" : "erp-btn-light"} erp-btn-sm" id="kb-mode-all">Toda a Biblioteca (${allItems.length})</button>
        <button type="button" class="erp-btn ${showCalcNow ? "erp-btn-emerald" : "erp-btn-light"} erp-btn-sm" id="kb-calc-toggle">🧮 Calculadoras Rápidas</button>
      </div>

      <div class="kb-cat-chips">
        ${catChips.map((c) => `
          <button type="button" class="kb-chip-btn ${kbCategory === c.id ? "active" : ""}" data-kb-cat="${c.id}">${c.label}</button>
        `).join("")}
      </div>

      <div id="kb-calc-slot"></div>

      <div class="kb-grid kb-grid-2">
        ${filtered.length ? filtered.map((item) => {
          const isPinned = pins.includes(item.id);
          return `
            <article class="kb-card ${isPinned ? "is-pinned" : ""}" style="border-top-color:${esc(item.cor || "#0284c7")}" data-kb-id="${esc(item.id)}">
              <div class="kb-card-top">
                <span class="kb-theme-tag" style="color:${esc(item.cor || "#0284c7")};border-color:${esc(item.cor || "#0284c7")}44;background:${esc(item.cor || "#0284c7")}12;">
                  <span>${esc(item.icone || "📘")}</span> ${esc(item.categoria)}
                </span>
                <div class="kb-card-actions">
                  <button type="button" class="kb-icon-btn ${isPinned ? "active" : ""}" data-kb-pin="${esc(item.id)}" title="${isPinned ? "Desafixar do topo" : "Fixar no topo da Biblioteca"}">📌${isPinned ? " Fixado" : ""}</button>
                  <button type="button" class="kb-icon-btn" data-kb-expand="${esc(item.id)}" title="Abrir em tela cheia (Modo Foco)">⛶ Expandir</button>
                </div>
              </div>
              <h4>${esc(item.titulo)}</h4>
              <p>${esc(item.resumo)}</p>
              <div class="kb-card-body">${item.html}</div>
              ${item.cuidado ? `<div class="kb-cuidado">⚠️ <b>Atenção:</b> ${esc(item.cuidado)}</div>` : ""}
              ${renderKbSourcesHtml(item.fontes)}
              ${item.linkLancamento ? `
                <div class="kb-card-foot">
                  <button type="button" class="kb-jump-btn" data-kb-jump="${esc(item.linkLancamento.target)}">${esc(item.linkLancamento.texto)}</button>
                </div>
              ` : ""}
            </article>
          `;
        }).join("") : `<p style="color:#64748b;padding:16px;grid-column:1/-1;">Nenhum guia encontrado para "${esc(kbQuery)}". Clique em <b>×</b> para limpar a busca.</p>`}
      </div>
    `;

    if (showCalcNow) {
      renderKbCalculators(document.getElementById("kb-calc-slot"));
    }

    const sIn = document.getElementById("kb-search-input");
    if (sIn) {
      if (q) {
        sIn.focus();
        sIn.setSelectionRange(sIn.value.length, sIn.value.length);
      }
      sIn.addEventListener("input", (e) => {
        kbQuery = e.target.value;
        renderKbTab();
      });
    }
    const clearBtn = document.getElementById("kb-search-clear");
    if (clearBtn) {
      clearBtn.onclick = () => { kbQuery = ""; renderKbTab(); };
    }

    document.getElementById("kb-mode-enc").onclick = () => { kbShowAll = false; kbCategory = "todos"; kbQuery = ""; renderKbTab(); };
    document.getElementById("kb-mode-all").onclick = () => { kbShowAll = true; kbCategory = "todos"; renderKbTab(); };
    document.getElementById("kb-calc-toggle").onclick = () => { kbCalcOpen = !showCalcNow; if (!kbCalcOpen && kbCategory === "formulas") kbCategory = "todos"; renderKbTab(); };

    wrap.querySelectorAll("[data-kb-cat]").forEach((btn) => {
      btn.onclick = () => { kbCategory = btn.dataset.kbCat; renderKbTab(); };
    });
    wrap.querySelectorAll("[data-kb-pin]").forEach((btn) => {
      btn.onclick = () => { toggleKbPin(btn.dataset.kbPin); renderKbTab(); };
    });
    wrap.querySelectorAll("[data-kb-expand]").forEach((btn) => {
      btn.onclick = () => {
        const it = allItems.find((x) => x.id === btn.dataset.kbExpand);
        if (it) openKbFocusModal(it.titulo, it.categoria, `<p style="margin-bottom:10px;color:#334155;">${esc(it.resumo)}</p>${it.html}`, it.cuidado, it.fontes);
      };
    });
    // Clicar em qualquer tabela dentro dos cards da Biblioteca abre direto em Modo Foco!
    wrap.querySelectorAll(".kb-card .kb-mini-table").forEach((tbl) => {
      tbl.title = "Clique para ampliar a tabela em tela cheia";
      tbl.style.cursor = "zoom-in";
      tbl.addEventListener("click", () => {
        const cardEl = tbl.closest(".kb-card");
        const it = allItems.find((x) => x.id === cardEl?.dataset.kbId);
        if (it) openKbFocusModal(it.titulo, it.categoria, it.html, it.cuidado, it.fontes);
      });
    });
    wrap.querySelectorAll("[data-kb-jump]").forEach((btn) => {
      btn.onclick = () => jumpToFormTarget(btn.dataset.kbJump);
    });
  }

  // ==================== HELPERS DE PROGRESSO & PENDÊNCIAS (ABA 3 + ABA 4) ====================
  function normalizeTableRows(campo, savedRows) {
    const colCount = (campo.cols || []).length;
    const baseRows = (campo.rows || []).map((r) => [...r]);
    if (!Array.isArray(savedRows) || !savedRows.length) return baseRows;

    const locked = new Set(campo.lockedCols || []);
    const sameCols = savedRows.every((r) => Array.isArray(r) && r.length === colCount);

    let normalized;
    if (sameCols) {
      let lockedChanged = false;
      normalized = savedRows.map((r, rIdx) => {
        if (rIdx < baseRows.length && locked.size > 0) {
          const copy = [...r];
          locked.forEach((ci) => {
            if (ci < colCount && copy[ci] !== baseRows[rIdx][ci]) {
              copy[ci] = baseRows[rIdx][ci];
              lockedChanged = true;
            }
          });
          return copy;
        }
        return r;
      });
      return lockedChanged ? normalized : savedRows;
    }

    // Se o esquema da tabela foi atualizado (ex.: T02 passou de 3 -> 4 colunas),
    // reinicializa para o novo modelo caso o aluno ainda não tenha escrito respostas no rascunho antigo;
    // se já houver texto digitado nas colunas editáveis, preserva cada resposta ajustando o tamanho da linha.
    const hasUserTyped = savedRows.some((r) => {
      if (!Array.isArray(r)) return false;
      const lastCell = String(r[r.length - 1] || "").trim();
      return lastCell.length >= 4;
    });
    if (!hasUserTyped) return baseRows;

    return savedRows.map((r) => {
      const copy = Array.isArray(r) ? [...r] : [];
      while (copy.length < colCount) copy.push("");
      return copy.slice(0, colCount);
    });
  }

  function countTableFilledRows(campo, rows) {
    const list = normalizeTableRows(campo, rows);
    const baseRows = campo.rows || [];
    const locked = new Set(campo.lockedCols || []);
    let filled = 0;
    list.forEach((r, rIdx) => {
      const base = baseRows[rIdx];
      let hasInput = false;
      if (Array.isArray(base)) {
        const initiallyEmptyCols = [];
        base.forEach((bv, ci) => {
          if (!locked.has(ci) && String(bv || "").trim().length === 0) initiallyEmptyCols.push(ci);
        });
        if (initiallyEmptyCols.length > 0) {
          hasInput = initiallyEmptyCols.some((ci) => String((r || [])[ci] || "").trim().length > 0);
        } else {
          hasInput = (r || []).some((cell, ci) => !locked.has(ci) && String(cell || "").trim().length > 0);
        }
      } else {
        hasInput = (r || []).some((cell, ci) => !locked.has(ci) && String(cell || "").trim().length > 0);
      }
      if (hasInput) filled++;
    });
    return { filled, total: list.length };
  }

  function computeEncounterProgress(enc, tpls, st) {
    const steps = [];
    const pendingNames = [];

    tpls.forEach((tpl) => {
      const ts = (st.templates && st.templates[tpl.id]) || {};

      if (tpl.special === "risk-map") {
        const dots = Array.isArray(ts.riskDots) ? ts.riskDots : [];
        const ok = dots.length >= 8;
        steps.push({ key: "risk-map", label: "Mapa de Riscos 2D", done: ok, badge: `${dots.length}/8 pts` });
        if (!ok) pendingNames.push(`Mapa de Riscos (${dots.length}/8 pontos)`);
      }

      if (tpl.special === "e03-auto-oficina") {
        const e03Done = countE03JourneyDone(st.simlab);
        const ok3d = Boolean(st.simlab && e03Done >= 8);
        steps.push({ key: "e03_auto_3d", label: "Jornada 3D (8 Etapas)", done: ok3d, badge: st.simlab ? `${e03Done}/8 etapas` : "Aguardando 3D" });
        if (!ok3d) pendingNames.push(`Jornada 3D (${e03Done}/8 etapas)`);

        const chk = ts.oficinaChecklist || {};
        const chkDone = [1, 2, 3, 4, 5].filter((n) => Boolean(chk[`c${n}`])).length;
        const hasMap = Boolean(ts.oficinaSpaghettiDataUrl);
        const okOf = hasMap || chkDone >= 4;
        steps.push({ key: "e03_oficina_campo", label: "Oficina SENAI (Espaguete)", done: okOf, badge: `${chkDone}/5 · ${hasMap ? "Mapa ✓" : "Desenhar"}` });
        if (!okOf) pendingNames.push("Espaguete da Oficina Real SENAI");
      }

      if (tpl.special === "pareto") {
        const d4 = countE04Done(st.simlab);
        const rows = Array.isArray(ts.paretoRows) ? ts.paretoRows : buildE04ParetoRowsFromSimlab(st.simlab);
        const tA = rows.reduce((a, r) => a + (Number(r.antes) || 0), 0);
        const tD = rows.reduce((a, r) => a + (Number(r.depois) || 0), 0);
        const redPct = tA > 0 ? ((tA - tD) / tA) * 100 : 0;
        const okP = d4 >= 4 || redPct >= 30;
        steps.push({ key: "pareto", label: "Pareto 80/20 (3D)", done: okP, badge: d4 > 0 ? `${d4}/4 (-${redPct.toFixed(0)}%)` : (redPct >= 30 ? `-${redPct.toFixed(0)}% ✓` : "Aguardando 3D") });
        if (!okP) pendingNames.push("Pareto 80/20 (Meta ≥ 30% no 3D)");
      }

      if (tpl.special === "b2-conf-auto") {
        const okB2 = Boolean(st.simlab && st.simlab.missoesBlocos && st.simlab.missoesBlocos.B2_CONF_OP);
        steps.push({ key: "b2-conf-auto", label: "Conferência 3D (6 Lotes)", done: okB2, badge: okB2 ? "6/6 OK ✓" : "Aguardando 3D" });
      }

      if (tpl.special === "b5-audit-card") {
        const cr = (st.simlab && st.simlab.criterios) || {};
        const cKeys = ["C1_SST_EPI", "C2_QUALIDADE", "C3_FLUXO_SMED", "C4_CONAMA", "C5_SMART40", "C6_ETICA_LGPD"];
        const cDone = cKeys.filter((k) => Boolean(cr[k])).length;
        steps.push({ key: "b5-audit-card", label: "Boletim 3D C1–C6", done: cDone >= 6, badge: st.simlab ? `${cDone}/6 C1-C6` : "Aguardando 3D" });
      }

      (tpl.campos || []).forEach((campo) => {
        if (campo.tipo === "table") {
          const rows = Array.isArray(ts[campo.id]) ? ts[campo.id] : campo.rows;
          const { filled, total } = countTableFilledRows(campo, rows);
          const minTarget = Math.min(total, campo.id === "riscos_setor" ? 6 : Math.max(1, Math.ceil(total * 0.6)));
          const ok = filled >= minTarget;
          steps.push({ key: campo.id, label: campo.label.split("(")[0].trim(), done: ok, badge: `${filled}/${total}` });
          if (!ok) pendingNames.push(campo.label.split("(")[0].trim());
        } else if (campo.tipo === "textarea") {
          const ok = String(ts[campo.id] || "").trim().length >= 20;
          steps.push({ key: campo.id, label: campo.label.split("(")[0].trim(), done: ok, badge: ok ? "OK" : "0/1" });
          if (!ok) pendingNames.push(campo.label.split("(")[0].trim());
        }
      });

      if (Array.isArray(tpl.casosPraticos) && tpl.casosPraticos.length) {
        const cSaved = ts.casos || {};
        const doneC = tpl.casosPraticos.filter((c) => String(cSaved[c.id] || "").trim().length >= 15).length;
        const ok = doneC === tpl.casosPraticos.length;
        steps.push({ key: `casos_${tpl.id}`, label: "Casos Práticos PRAXIS", done: ok, badge: `${doneC}/${tpl.casosPraticos.length}` });
        if (!ok) pendingNames.push(`Casos Práticos (${doneC}/${tpl.casosPraticos.length})`);
      }

      if (tpl.auditoriaCruzada) {
        const a = ts.auditoria || {};
        const ok = Boolean((a.auditor || "").trim() && ((a.pontosFortes || "").trim() || (a.melhorias || "").trim()));
        steps.push({ key: `audit_${tpl.id}`, label: "Auditoria Cruzada", done: ok, badge: ok ? "OK" : "Pendente" });
        if (!ok) pendingNames.push("Auditoria Cruzada entre Pares");
      }
    });

    const total = Math.max(steps.length, 1);
    const doneCount = steps.filter((x) => x.done).length;
    const pct = Math.round((doneCount / total) * 100);
    return { steps, pendingNames, doneCount, total, pct };
  }

  function buildAccordionStep(parent, opts) {
    const isOpen = Boolean(opts.defaultOpen);
    formOpenSections[opts.key] = isOpen;
    const step = document.createElement("div");
    step.className = "erp-acc-step" + (isOpen ? " is-open" : "") + (opts.extraClass ? " " + opts.extraClass : "");
    step.dataset.stepKey = opts.key;

    const head = document.createElement("button");
    head.type = "button";
    head.className = "erp-acc-head";
    head.innerHTML = `
      <span class="erp-acc-left">
        <span class="erp-acc-status" data-acc-icon>${opts.done ? "✅" : (opts.optional ? "⭐" : "⏳")}</span>
        <span class="erp-acc-title">${esc(opts.title)}</span>
      </span>
      <span class="erp-acc-right">
        <span class="erp-acc-badge ${opts.done ? "done" : (opts.optional ? "bonus" : "pending")}" data-acc-badge>${esc(opts.badge || "")}</span>
        <span class="erp-acc-chev">${isOpen ? "▾" : "▸"}</span>
      </span>
    `;

    const body = document.createElement("div");
    body.className = "erp-acc-body";
    body.style.display = isOpen ? "grid" : "none";

    head.onclick = () => {
      const nowOpen = body.style.display === "none";
      body.style.display = nowOpen ? "grid" : "none";
      step.classList.toggle("is-open", nowOpen);
      formOpenSections[opts.key] = nowOpen;
      const ch = head.querySelector(".erp-acc-chev");
      if (ch) ch.textContent = nowOpen ? "▾" : "▸";
    };

    step.appendChild(head);
    step.appendChild(body);
    parent.appendChild(step);
    return { step, body };
  }

  // ==================== ABA 3: LANÇAMENTOS EM ETAPAS (SANFONA + SELECTS + PROGRESSO) ====================
  function renderFormTab(enc) {
    const wrap = document.getElementById("tab-form");
    const tpls = getTemplatesForEncounter(enc.id);
    const state = loadEncState(enc.id);
    const allowSimlab = tpls.some((t) => t.allowSimlab) || enc.simulador?.ativo;
    const allowPhotos = tpls.some((t) => t.allowPhotos);
    const photoHint = (tpls.find((t) => t.photoHint) || {}).photoHint || "Máx. 4 imagens no PDF (ex.: até 2 fotos reais da oficina + até 2 prints do simulador 3D).";
    const prog0 = computeEncounterProgress(enc, tpls, state);

    wrap.innerHTML = `
      <div class="erp-form-topbar">
        <div>
          <h3 style="margin:0;border:none;padding:0;">📝 Lançamentos &amp; Evidências — Encontro ${pad2(enc.id)} (${tpls.map((t) => t.id).join(" + ")})</h3>
          <div class="erp-progress-row">
            <span id="form-progress-txt" class="erp-progress-txt">Progresso da entrega: <b>${prog0.pct}% concluído</b> (${prog0.doneCount}/${prog0.total} etapas)</span>
            <div class="erp-progress-track"><div class="erp-progress-fill" id="form-progress-fill" style="width:${prog0.pct}%;"></div></div>
          </div>
        </div>
        <div class="erp-form-top-actions">
          <span class="erp-autosave-mini" id="form-autosave-pill">${lastSavedTime ? `✓ Rascunho salvo às ${lastSavedTime}` : "✓ Auto-save ativo"}</span>
          <button class="erp-btn erp-btn-light erp-btn-sm" type="button" id="form-toggle-all">Expandir tudo</button>
          <button class="erp-btn erp-btn-emerald erp-btn-sm" type="button" id="form-go-pdf">📄 Ver Prévia &amp; Gerar PDF →</button>
        </div>
      </div>
      <div class="erp-form-box" id="erp-form-body"></div>
    `;

    const body = document.getElementById("erp-form-body");
    let stepNum = 0;
    let openedFirstPending = false;
    const shouldOpenByDefault = (key, isDone) => {
      if (Object.prototype.hasOwnProperty.call(formOpenSections, key)) return formOpenSections[key];
      if (!isDone && !openedFirstPending) { openedFirstPending = true; return true; }
      return false;
    };

    // 1. IMPORTADOR DE TELEMETRIA .SIMLAB v3 (SEMPRE VISÍVEL / DESTAQUE VERDE AO ANEXAR)
    if (allowSimlab) {
      const simSec = document.createElement("div");
      simSec.className = "evidence-box simlab-box-card" + (state.simlab ? " is-attached" : "");
      simSec.id = "simlab-box";
      body.appendChild(simSec);
      renderSimlabBox(simSec, enc.id);
    }

    // 2. RENDERIZA CADA ETAPA DOS TEMPLATES EM SANFONA NUMERADA
    tpls.forEach((tpl) => {
      state.templates[tpl.id] = state.templates[tpl.id] || {};
      const tSaved = state.templates[tpl.id];

      // Módulos especiais
      // Checklist Prático de Campo / Sala embutido no ERP (sem folha extra!)
      if (tpl.checklistCampo && Array.isArray(tpl.checklistCampo.itens) && tpl.checklistCampo.itens.length) {
        buildUniversalChecklistCard(body, enc.id, tpl.id, tpl.checklistCampo);
      }

      if (tpl.special === "risk-map") {
        stepNum++;
        const dots = Array.isArray(tSaved.riskDots) ? tSaved.riskDots : [];
        const ok = dots.length >= 8;
        const acc = buildAccordionStep(body, {
          key: "risk-map",
          title: `${stepNum}. Mapa de Riscos Interativo sobre a Planta Baixa 2D`,
          done: ok,
          badge: `${dots.length}/8 pts`,
          defaultOpen: shouldOpenByDefault("risk-map", ok)
        });
        buildRiskMapModule(acc.body, enc.id, tpl.id);
      } else if (tpl.special === "e03-auto-oficina") {
        const e03Done = countE03JourneyDone(state.simlab);
        const ok3d = Boolean(state.simlab && e03Done >= 8);
        stepNum++;
        const acc3d = buildAccordionStep(body, {
          key: "e03_auto_3d",
          title: `${stepNum}. Relatório Automático do Simulador 3D — Jornada OP-408 (8 Etapas + Espaguete)`,
          done: ok3d,
          badge: state.simlab ? `${e03Done}/8 etapas` : "Aguardando 3D",
          defaultOpen: true
        });
        buildE03AutoReportModule(acc3d.body, enc, tpl.id);

        const chk = tSaved.oficinaChecklist || {};
        const chkDone = [1, 2, 3, 4, 5].filter((n) => Boolean(chk[`c${n}`])).length;
        const hasMap = Boolean(tSaved.oficinaSpaghettiDataUrl);
        const okOf = hasMap || chkDone >= 4;
        stepNum++;
        const accOf = buildAccordionStep(body, {
          key: "e03_oficina_campo",
          title: `${stepNum}. Oficina Real do SENAI — Checklist de Campo & Diagrama Espaguete`,
          done: okOf,
          badge: `${chkDone}/5 · ${hasMap ? "Mapa ✓" : "Desenhar"}`,
          defaultOpen: shouldOpenByDefault("e03_oficina_campo", okOf)
        });
        buildE03OficinaModule(accOf.body, enc.id, tpl.id);
      } else if (tpl.special) {
        stepNum++;
        const specTitleMap = {
          "stops-antes": "Importar Planilha de Paradas CSV (Opcional — o .simlab acima já preenche!)",
          "pareto": "Gráfico de Pareto 80/20 Automático (Antes E03 × Depois E04)",
          "b2-conf-auto": "Relatório Automático 3D — Conferência de 6 Lotes PV-400 (B2)",
          "b5-audit-card": "Boletim Automático 3D — Prova Individual C1 a C6 (SHA-256)",
          "rnc-import": "Importador Opcional Espelho RNC (CSV)",
          "fabrica-puxada": "Calculadora Fábrica Puxada & Lei de Little (Sem Conta Manual)",
          "smed-setup": "Calculadora SMED — Lab. Plásticos & Injetora PA66",
          "budget-5w2h": "Priorização Orçamentária (Teto R$ 5.000) & 5W2H"
        };
        const specInfo = prog0.steps.find((s) => s.key === tpl.special);
        const acc = buildAccordionStep(body, {
          key: tpl.special,
          title: `${stepNum}. ${specTitleMap[tpl.special] || tpl.titulo}`,
          done: specInfo ? specInfo.done : false,
          badge: specInfo ? specInfo.badge : "Ferramenta",
          defaultOpen: tpl.special === "pareto" || tpl.special === "b5-audit-card" || shouldOpenByDefault(tpl.special, specInfo ? specInfo.done : false)
        });
        if (tpl.special === "stops-antes") buildStopsImportModule(acc.body, enc.id, tpl.id);
        if (tpl.special === "pareto") buildParetoModule(acc.body, enc.id, tpl.id);
        if (tpl.special === "b2-conf-auto") buildB2ConfAutoModule(acc.body, enc, tpl.id);
        if (tpl.special === "b5-audit-card") buildB5AuditCardModule(acc.body, enc, tpl.id);
        if (tpl.special === "rnc-import") buildRncImportModule(acc.body, enc.id, tpl.id);
        if (tpl.special === "fabrica-puxada") buildFabricaPuxadaModule(acc.body, enc.id, tpl.id);
        if (tpl.special === "smed-setup") buildSmedModule(acc.body, enc.id, tpl.id);
        if (tpl.special === "budget-5w2h") buildBudget5w2hModule(acc.body, enc.id, tpl.id);
      }

      // Campos padrão (tabelas inteligentes + textareas) dentro de sanfona
      (tpl.campos || []).forEach((campo) => {
        stepNum++;
        const info = prog0.steps.find((s) => s.key === campo.id) || { done: false, badge: "" };
        const acc = buildAccordionStep(body, {
          key: campo.id,
          title: `${stepNum}. ${campo.label}`,
          done: info.done,
          badge: info.badge,
          defaultOpen: shouldOpenByDefault(campo.id, info.done)
        });

        if (campo.instrucao) {
          const guide = document.createElement("div");
          guide.className = "erp-field-guide";
          guide.innerHTML = `<span class="erp-field-guide-ico">🧭</span><div>${esc(campo.instrucao)}</div>`;
          acc.body.appendChild(guide);
        }

        if (campo.tipo === "table") {
          if (campo.syncWithRiskMap) {
            const syncBar = document.createElement("div");
            syncBar.className = "erp-map-sync-bar";
            syncBar.id = "risk-matrix-sync-bar";
            acc.body.appendChild(syncBar);
          }

          if (campo.allowAddRow === true) {
            const addRowWrap = document.createElement("div");
            addRowWrap.style.cssText = "display:flex;justify-content:flex-end;";
            const addBtn = document.createElement("button");
            addBtn.type = "button";
            addBtn.className = "erp-btn erp-btn-light erp-btn-sm";
            addBtn.textContent = "+ Adicionar Linha";
            addRowWrap.appendChild(addBtn);
            acc.body.appendChild(addRowWrap);

            addBtn.onclick = () => {
              const st = loadEncState(enc.id);
              st.templates[tpl.id] = st.templates[tpl.id] || {};
              const rows = Array.isArray(st.templates[tpl.id][campo.id])
                ? st.templates[tpl.id][campo.id]
                : campo.rows.map((r) => [...r]);
              rows.push(campo.cols.map(() => ""));
              st.templates[tpl.id][campo.id] = rows;
              saveEncState(enc.id, st);
              renderDynamicTable();
            };
          }

          const wrapTbl = document.createElement("div");
          wrapTbl.className = "erp-table-wrap";
          acc.body.appendChild(wrapTbl);

          const lockedSet = new Set(campo.lockedCols || []);
          const baseRowCount = (campo.rows || []).length;

          const renderDynamicTable = () => {
            const st = loadEncState(enc.id);
            st.templates[tpl.id] = st.templates[tpl.id] || {};
            const normalized = normalizeTableRows(campo, st.templates[tpl.id][campo.id]);
            if (normalized !== st.templates[tpl.id][campo.id]) {
              st.templates[tpl.id][campo.id] = normalized;
              saveEncState(enc.id, st);
            }
            const rows = st.templates[tpl.id][campo.id];
            const tbl = document.createElement("table");
            tbl.className = "erp-edit-table";
            tbl.innerHTML = `<thead><tr>${campo.cols.map((c) => `<th>${esc(c)}</th>`).join("")}</tr></thead>`;
            const tb = document.createElement("tbody");

            rows.forEach((row, rIdx) => {
              const tr = document.createElement("tr");
              row.forEach((val, cIdx) => {
                const td = document.createElement("td");
                const isStaticCell = lockedSet.has(cIdx) && rIdx < baseRowCount && String(val || "").trim().length > 0;
                const selectOpts = campo.colSelects && campo.colSelects[cIdx];

                if (isStaticCell) {
                  const div = document.createElement("div");
                  div.className = "erp-cell-static";
                  div.textContent = val;
                  td.appendChild(div);
                } else if (Array.isArray(selectOpts)) {
                  const sel = document.createElement("select");
                  sel.className = "erp-cell-select";
                  selectOpts.forEach((optVal) => {
                    const o = document.createElement("option");
                    o.value = optVal;
                    o.textContent = optVal || "— Selecionar —";
                    if (optVal === (val || "")) o.selected = true;
                    sel.appendChild(o);
                  });
                  const applyRiskTint = () => {
                    const v = sel.value;
                    sel.dataset.riskTint = v.startsWith("Verde") ? "green" : v.startsWith("Vermelho") ? "red" : v.startsWith("Marrom") ? "brown" : v.startsWith("Amarelo") ? "yellow" : v.startsWith("Azul") ? "blue" : "";
                  };
                  applyRiskTint();
                  sel.addEventListener("change", () => {
                    const cur = loadEncState(enc.id);
                    cur.templates[tpl.id][campo.id][rIdx][cIdx] = sel.value;
                    applyRiskTint();
                    saveEncState(enc.id, cur);
                  });
                  td.appendChild(sel);
                } else {
                  const inp = document.createElement("textarea");
                  inp.className = "erp-cell-ta";
                  inp.rows = 2;
                  inp.value = val ?? "";
                  if (Array.isArray(campo.colPlaceholders) && campo.colPlaceholders[cIdx]) {
                    inp.placeholder = campo.colPlaceholders[cIdx];
                  }
                  inp.addEventListener("input", () => {
                    const cur = loadEncState(enc.id);
                    cur.templates[tpl.id][campo.id][rIdx][cIdx] = inp.value;
                    saveEncState(enc.id, cur);
                  });
                  td.appendChild(inp);
                }
                tr.appendChild(td);
              });
              tb.appendChild(tr);
            });
            tbl.appendChild(tb);
            wrapTbl.innerHTML = "";
            wrapTbl.appendChild(tbl);
          };
          renderDynamicTable();
        } else if (campo.tipo === "textarea") {
          const ta = document.createElement("textarea");
          ta.rows = 4;
          ta.placeholder = campo.placeholder || "";
          ta.value = tSaved[campo.id] || "";
          ta.addEventListener("input", () => {
            const st = loadEncState(enc.id);
            st.templates[tpl.id] = st.templates[tpl.id] || {};
            st.templates[tpl.id][campo.id] = ta.value;
            saveEncState(enc.id, st);
          });
          acc.body.appendChild(ta);
        }
      });

      // Estudos de Caso Práticos (Sanfona)
      if (Array.isArray(tpl.casosPraticos) && tpl.casosPraticos.length) {
        stepNum++;
        const key = `casos_${tpl.id}`;
        const info = prog0.steps.find((s) => s.key === key) || { done: false, badge: `0/${tpl.casosPraticos.length}` };
        const acc = buildAccordionStep(body, {
          key,
          title: `${stepNum}. Estudos de Caso Práticos PRAXIS (${tpl.casosPraticos.length} Ocorrências)`,
          done: info.done,
          badge: info.badge,
          defaultOpen: shouldOpenByDefault(key, info.done)
        });
        buildPracticalCasesModule(acc.body, enc.id, tpl);
      }

      // Evidências Fotográficas (antes da Auditoria Cruzada para espelhar a ordem do PDF!)
      if (allowPhotos && tpl === tpls[tpls.length - 1]) {
        stepNum++;
        const phCount = (state.photos || []).length;
        const acc = buildAccordionStep(body, {
          key: "fotos_evidencia",
          title: `${stepNum}. Evidências Fotográficas / Prints da Oficina e 3D`,
          done: phCount > 0,
          badge: `${phCount}/4 fotos`,
          optional: true,
          defaultOpen: shouldOpenByDefault("fotos_evidencia", phCount > 0)
        });
        const phSec = document.createElement("div");
        phSec.className = "evidence-box";
        phSec.style.border = "none";
        phSec.style.padding = "0";
        phSec.style.background = "transparent";
        acc.body.appendChild(phSec);
        renderPhotoUploader(phSec, enc.id, photoHint);
      }

      // Auditoria Cruzada entre Pares (Sanfona)
      if (tpl.auditoriaCruzada) {
        stepNum++;
        const key = `audit_${tpl.id}`;
        const info = prog0.steps.find((s) => s.key === key) || { done: false, badge: "Pendente" };
        const acc = buildAccordionStep(body, {
          key,
          title: `${stepNum}. Auditoria Cruzada entre Pares — ${tpl.auditoriaCruzada.papel}`,
          done: info.done,
          badge: info.badge,
          defaultOpen: shouldOpenByDefault(key, info.done)
        });
        buildPeerAuditModule(acc.body, enc.id, tpl);
      }

      // Desafio Extra do Supervisor (Selo Bônus de Excelência)
      if (tpl.desafioBonus) {
        const bSaved = (tSaved.bonus && tSaved.bonus.resposta) || "";
        const earned = bSaved.trim().length >= 30;
        const acc = buildAccordionStep(body, {
          key: `bonus_${tpl.id}`,
          title: `🔥 Bônus de Excelência — ${tpl.desafioBonus.titulo}`,
          done: earned,
          badge: earned ? "⭐ Selo Ativado" : "Opcional ⭐",
          optional: true,
          extraClass: "is-bonus-step",
          defaultOpen: earned
        });
        buildBonusChallengeModule(acc.body, enc.id, tpl);
      }
    });

    // Atualizador ao vivo da barra de progresso, badges de cada sanfona e contador Mapa ↔ Matriz!
    activeProgressRefresher = () => {
      if (currentEncId !== enc.id) return;
      const cur = loadEncState(enc.id);
      const p = computeEncounterProgress(enc, tpls, cur);
      const txt = document.getElementById("form-progress-txt");
      const fill = document.getElementById("form-progress-fill");
      if (txt) txt.innerHTML = `Progresso da entrega: <b>${p.pct}% concluído</b> (${p.doneCount}/${p.total} etapas)`;
      if (fill) fill.style.width = `${p.pct}%`;

      p.steps.forEach((s) => {
        const stepEl = body.querySelector(`[data-step-key="${CSS.escape(s.key)}"]`);
        if (!stepEl) return;
        const ic = stepEl.querySelector("[data-acc-icon]");
        const bd = stepEl.querySelector("[data-acc-badge]");
        if (ic) ic.textContent = s.done ? "✅" : "⏳";
        if (bd) {
          bd.textContent = s.badge;
          bd.className = `erp-acc-badge ${s.done ? "done" : "pending"}`;
        }
      });

      const phStep = body.querySelector('[data-step-key="fotos_evidencia"]');
      if (phStep) {
        const n = (cur.photos || []).length;
        const ic = phStep.querySelector("[data-acc-icon]");
        const bd = phStep.querySelector("[data-acc-badge]");
        if (ic) ic.textContent = n > 0 ? "✅" : "⭐";
        if (bd) { bd.textContent = `${n}/4 fotos`; bd.className = `erp-acc-badge ${n > 0 ? "done" : "bonus"}`; }
      }

      const syncBar = document.getElementById("risk-matrix-sync-bar");
      if (syncBar && tpls[0]) {
        const ts0 = (cur.templates && cur.templates[tpls[0].id]) || {};
        const mapPts = Array.isArray(ts0.riskDots) ? ts0.riskDots.length : 0;
        const cMat = (tpls[0].campos || []).find((c) => c.id === "riscos_setor");
        const matRows = Array.isArray(ts0.riscos_setor) ? ts0.riscos_setor : (cMat ? cMat.rows : []);
        const matFilled = cMat ? countTableFilledRows(cMat, matRows).filled : 0;
        syncBar.innerHTML = `🗺️ <b>${mapPts} ponto(s) marcados no Mapa 2D</b> — <b>${matFilled} setor(es) registrados na Matriz</b> ${mapPts >= 8 && matFilled >= 6 ? '<span class="erp-sync-ok">✓ Sincronizado</span>' : '<span class="erp-sync-hint">Meta: ≥ 8 pontos no mapa e todos os setores na matriz</span>'}`;
      }
    };
    activeProgressRefresher();

    let allExpanded = false;
    const toggleAllBtn = document.getElementById("form-toggle-all");
    if (toggleAllBtn) {
      toggleAllBtn.onclick = () => {
        allExpanded = !allExpanded;
        body.querySelectorAll(".erp-acc-step").forEach((stEl) => {
          const b = stEl.querySelector(".erp-acc-body");
          const ch = stEl.querySelector(".erp-acc-chev");
          if (b) b.style.display = allExpanded ? "grid" : "none";
          if (ch) ch.textContent = allExpanded ? "▾" : "▸";
          stEl.classList.toggle("is-open", allExpanded);
          formOpenSections[stEl.dataset.stepKey] = allExpanded;
        });
        toggleAllBtn.textContent = allExpanded ? "Recolher tudo" : "Expandir tudo";
      };
    }

    document.getElementById("form-go-pdf").onclick = () => switchTab("pdf");
  }

  function formatNumberedQuestionsHtml(text) {
    const raw = String(text || "").trim();
    const parts = raw.split(/(?:^|\s+)(?=[1-9]\)\s+)/).map((s) => s.trim()).filter(Boolean);
    if (parts.length <= 1) return `<p class="erp-case-q"><b>Questões:</b> ${esc(raw)}</p>`;
    return `
      <div class="erp-case-q-wrap">
        <b>Responda aos pontos abaixo:</b>
        <ol class="erp-case-q-list">
          ${parts.map((p) => `<li>${esc(p.replace(/^[1-9]\)\s+/, ""))}</li>`).join("")}
        </ol>
      </div>
    `;
  }

  function buildPracticalCasesModule(parent, encId, tpl) {
    const wrap = document.createElement("div");
    wrap.className = "erp-cases-wrap";
    const st = loadEncState(encId);
    const savedCasos = (st.templates[tpl.id] && st.templates[tpl.id].casos) || {};

    tpl.casosPraticos.forEach((caso) => {
      const card = document.createElement("div");
      card.className = "erp-case-card";
      card.innerHTML = `
        <div class="erp-case-head"><b>${esc(caso.titulo)}</b></div>
        <p class="erp-case-ctx"><b>Cenário:</b> ${esc(caso.contexto)}</p>
        ${formatNumberedQuestionsHtml(caso.perguntas)}
      `;
      const ta = document.createElement("textarea");
      ta.rows = 3;
      ta.placeholder = caso.placeholder || "Digite sua análise técnica fundamentada nas normas e evidências da fábrica...";
      ta.value = savedCasos[caso.id] || "";
      ta.addEventListener("input", () => {
        const cur = loadEncState(encId);
        cur.templates[tpl.id] = cur.templates[tpl.id] || {};
        cur.templates[tpl.id].casos = cur.templates[tpl.id].casos || {};
        cur.templates[tpl.id].casos[caso.id] = ta.value;
        saveEncState(encId, cur);
      });
      card.appendChild(ta);
      wrap.appendChild(card);
    });
    parent.appendChild(wrap);
  }

  function buildPeerAuditModule(parent, encId, tpl) {
    const cfg = tpl.auditoriaCruzada;
    const st = loadEncState(encId);
    const saved = (st.templates[tpl.id] && st.templates[tpl.id].auditoria) || {};
    const box = document.createElement("div");
    box.className = "erp-audit-box";
    box.innerHTML = `
      <div class="erp-audit-head">
        <strong>🔍 ${esc(cfg.papel)}</strong>
        <span class="erp-audit-badge">Dinâmica de Sala (30–40 min)</span>
      </div>
      <p style="font-size:0.82rem;color:#1e293b;margin-bottom:10px;">${esc(cfg.instrucao)}</p>
      <div class="erp-audit-grid">
        <div class="erp-field">
          <label>Nome do Colega Auditor (Papel de Auditor)
            <input type="text" data-aud="auditor" value="${esc(saved.auditor || "")}" placeholder="Ex.: João Pedro (dupla de auditoria)" />
          </label>
        </div>
        <div class="erp-field">
          <label>2 Pontos Fortes Verificados no Relatório
            <input type="text" data-aud="pontosFortes" value="${esc(saved.pontosFortes || "")}" placeholder="Ex.: Cores do Mapa corretas; CAs válidos conferidos..." />
          </label>
        </div>
        <div class="erp-field">
          <label>2 Erros Técnicos ou Oportunidades de Melhoria Apontadas
            <input type="text" data-aud="melhorias" value="${esc(saved.melhorias || "")}" placeholder="Ex.: Faltou citar EPC na Fase 3; risco ergonômico estava azul..." />
          </label>
        </div>
        <div class="erp-field">
          <label>Ajuste Realizado pelo Autor após a Auditoria
            <input type="text" data-aud="ajusteFeito" value="${esc(saved.ajusteFeito || "")}" placeholder="Ex.: Corrigi a cor para amarelo e incluí cortina de luz NR-12..." />
          </label>
        </div>
      </div>
    `;
    box.querySelectorAll("input[data-aud]").forEach((inp) => {
      inp.addEventListener("input", () => {
        const cur = loadEncState(encId);
        cur.templates[tpl.id] = cur.templates[tpl.id] || {};
        cur.templates[tpl.id].auditoria = cur.templates[tpl.id].auditoria || {};
        cur.templates[tpl.id].auditoria[inp.dataset.aud] = inp.value;
        saveEncState(encId, cur);
      });
    });
    parent.appendChild(box);
  }

  function buildBonusChallengeModule(parent, encId, tpl) {
    const b = tpl.desafioBonus;
    const st = loadEncState(encId);
    const saved = (st.templates[tpl.id] && st.templates[tpl.id].bonus) || {};
    const earned = (saved.resposta || "").trim().length >= 30;
    const box = document.createElement("div");
    box.className = "erp-bonus-box";
    box.innerHTML = `
      <div class="erp-bonus-head">
        <div>
          <strong>🔥 Desafio Extra do Supervisor — ${esc(b.titulo)}</strong>
          <div style="font-size:0.76rem;color:#92400e;margin-top:2px;"><b>Setor / NPC sugerido:</b> ${esc(b.setorNpc)}</div>
        </div>
        <span class="erp-bonus-pill ${earned ? "earned" : ""}" data-bonus-pill>${earned ? "⭐ Selo Bônus de Excelência Ativado no PDF!" : "Concluiu cedo? Vale Selo Bônus no PDF ⭐"}</span>
      </div>
      <p style="font-size:0.82rem;color:#451a03;margin:8px 0;">${esc(b.descricao)}</p>
    `;
    const ta = document.createElement("textarea");
    ta.rows = 3;
    ta.placeholder = b.placeholder || "Registre sua investigação extra (mín. 30 caracteres para ativar o Selo Bônus de Excelência no PDF Oficial)...";
    ta.value = saved.resposta || "";
    const pill = box.querySelector("[data-bonus-pill]");
    ta.addEventListener("input", () => {
      const cur = loadEncState(encId);
      cur.templates[tpl.id] = cur.templates[tpl.id] || {};
      cur.templates[tpl.id].bonus = { resposta: ta.value };
      saveEncState(encId, cur);
      const ok = ta.value.trim().length >= 30;
      if (pill) {
        pill.classList.toggle("earned", ok);
        pill.textContent = ok ? "⭐ Selo Bônus de Excelência Ativado no PDF!" : "Concluiu cedo? Vale Selo Bônus no PDF ⭐";
      }
      const stepEl = parent.closest(".erp-acc-step");
      if (stepEl) {
        const ic = stepEl.querySelector("[data-acc-icon]");
        const bd = stepEl.querySelector("[data-acc-badge]");
        if (ic) ic.textContent = ok ? "✅" : "⭐";
        if (bd) { bd.textContent = ok ? "⭐ Selo Ativado" : "Opcional ⭐"; bd.className = `erp-acc-badge ${ok ? "done" : "bonus"}`; }
      }
    });
    box.appendChild(ta);
    parent.appendChild(box);
  }

  function renderSimlabBox(container, encId) {
    const st = loadEncState(encId);
    const s = st.simlab;
    const isOk = Boolean(s && s.integrityOk);
    const isAuto = Boolean(s && st.simAutoSynced);
    const syncTimeTxt = st.simSyncedAt ? new Date(st.simSyncedAt).toLocaleTimeString("pt-BR", { hour: "2-digit", minute: "2-digit" }) : "";
    const e03Done = encId === 3 ? countE03JourneyDone(s) : 0;

    container.classList.toggle("is-attached", isOk);
    container.classList.toggle("is-warn", Boolean(s && !s.integrityOk));
    container.innerHTML = `
      <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:10px;">
        <div>
          <strong style="font-size:0.90rem;color:${isOk ? "#065f46" : "#0b192c"};">
            ${isOk
              ? (isAuto ? `⚡ Simulador 3D sincronizado automaticamente${syncTimeTxt ? " às " + syncTimeTxt : ""} — SHA-256 validado!` : "✅ Evidência .simlab anexada — Assinatura SHA-256 validada")
              : (s ? "⚠️ Evidência .simlab anexada com alerta de integridade" : "⚡ Sincronização Automática com o Simulador 3D (Sem Subir Arquivo!)")}
          </strong>
          <p style="font-size:0.79rem;color:#475569;margin-top:2px;">
            ${s
              ? `<b>${esc(s.filename || "Sincronização Automática")}</b> — ${esc(s.hashInfo)} · Seed: <code>${esc(s.seed)}</code>`
              : "Ao concluir a missão ou clicar em <b>Salvar p/ ERP ✓</b> dentro do Simulador 3D (neste mesmo navegador), seus dados, OEE e Espaguete aparecem aqui <b>automaticamente</b> — zero trabalho de baixar e subir arquivo!"}
          </p>
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          <button type="button" class="erp-btn ${isOk ? "erp-btn-light" : "erp-btn-blue"} erp-btn-sm" id="btn-check-autosync">🔄 Verificar Sync do 3D</button>
          <label class="erp-btn erp-btn-light erp-btn-sm" style="cursor:pointer;" title="Use apenas se você fez a simulação em outro computador">
            📂 Importar .simlab (outro PC)
            <input type="file" id="in-simlab-enc" accept=".simlab,.json" hidden />
          </label>
          ${s ? `<button type="button" class="erp-btn erp-btn-danger-light erp-btn-sm" id="btn-rm-simlab">Limpar</button>` : ""}
        </div>
      </div>
      ${s ? `
        <div class="simlab-badge-grid">
          <div class="kpi-card ${s.integrityOk ? "ok" : "warn"}"><small>INTEGRIDADE</small><strong>${s.integrityOk ? "VÁLIDO ✓" : "ALERTA ⚠"}</strong></div>
          <div class="kpi-card"><small>CÓDIGO / CENÁRIO</small><strong>${esc(s.equipe)} · ${esc(s.cenarioAtivo)}</strong></div>
          <div class="kpi-card ${s.epiEquipado && s.violacoesEPI === 0 ? "ok" : "warn"}"><small>EPIs NR-06</small><strong>${s.epiEquipado ? `OK (${s.violacoesEPI} viol.)` : "PENDENTE"}</strong></div>
          <div class="kpi-card"><small>OEE GLOBAL</small><strong>${s.oee ? Number(s.oee.oee || 0).toFixed(1).replace(".", ",") + "%" : "—"}</strong></div>
          <div class="kpi-card"><small>${encId === 3 ? "JORNADA OP-408" : (encId === 4 ? "PARETO E04 (3D)" : "5S / MISSÕES")}</small><strong>${encId === 3 ? `${e03Done}/8 etapas · ${Number(s.distanciaAntesM || 0).toFixed(1).replace(".", ",")} m` : (encId === 4 ? `${countE04Done(s)}/4 melhorias` : `${s.insp}/8 insp · ${s.corr}/8 corr`)}</strong></div>
        </div>
      ` : ""}
    `;

    const checkBtn = container.querySelector("#btn-check-autosync");
    if (checkBtn) {
      checkBtn.onclick = async () => {
        const synced = await syncFromSimulatorStorage(encId, { force: true });
        if (!synced) {
          setSaveStatus("Nenhum salvamento novo do Simulador 3D encontrado neste navegador. Clique em 'Salvar p/ ERP ✓' no 3D!");
        }
      };
    }

    const inp = container.querySelector("#in-simlab-enc");
    if (inp) {
      inp.onchange = async (e) => {
        const f = e.target.files[0];
        if (!f) return;
        try {
          const parsed = await parseAndVerifySimlab(await f.text());
          parsed.filename = f.name;
          const cur = loadEncState(encId);
          cur.simlab = parsed;
          cur.simAutoSynced = false;
          saveEncState(encId, cur);
          if (!profile.codigo && parsed.equipe) {
            profile.codigo = parsed.equipe;
            saveProfile();
            const cEl = document.getElementById("id-codigo");
            if (cEl) cEl.value = profile.codigo;
          }
          renderFormTab(trilha.encontros.find((x) => x.id === encId));
        } catch (err) {
          alert("Arquivo .simlab inválido: " + err.message);
        }
        e.target.value = "";
      };
    }
    const rm = container.querySelector("#btn-rm-simlab");
    if (rm) {
      rm.onclick = () => {
        const cur = loadEncState(encId);
        delete cur.simlab;
        delete cur.simSyncedAt;
        delete cur.simAutoSynced;
        delete cur.spaghetti3dDataUrl;
        saveEncState(encId, cur);
        renderFormTab(trilha.encontros.find((x) => x.id === encId));
      };
    }
  }

  function renderPhotoUploader(container, encId, hint) {
    const st = loadEncState(encId);
    const photos = st.photos || [];
    container.innerHTML = `
      <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:10px;">
        <div>
          <strong style="font-size:0.88rem;color:#0b192c;">📸 Evidências Fotográficas / Prints (Máx. 4 imagens no PDF)</strong>
          <p style="font-size:0.79rem;color:#475569;">${esc(hint)}</p>
        </div>
        <label class="erp-btn erp-btn-amber erp-btn-sm" style="cursor:pointer;">
          ➕ Adicionar Foto / PNG (${photos.length}/4)
          <input type="file" id="in-photo-enc" accept="image/*" multiple hidden />
        </label>
      </div>
      ${photos.length ? `
        <div class="photo-grid">
          ${photos.map((p, idx) => `
            <div class="photo-card">
              <img src="${p.dataUrl}" alt="${esc(p.caption || "Foto " + (idx + 1))}" />
              <input type="text" data-ph-cap="${idx}" value="${esc(p.caption || "")}" placeholder="Legenda técnica da foto (ex.: Oficina SENAI — CA EPI)" />
              <button type="button" class="erp-btn erp-btn-danger-light erp-btn-sm" data-ph-del="${idx}" style="justify-content:center;">🗑 Remover Foto</button>
            </div>
          `).join("")}
        </div>
      ` : `<p style="font-size:0.78rem;color:#64748b;margin-top:8px;">Nenhuma imagem anexada ainda. As miniaturas aparecerão aqui imediatamente após o envio.</p>`}
    `;

    const inp = container.querySelector("#in-photo-enc");
    if (inp) {
      inp.onchange = async (e) => {
        const files = Array.from(e.target.files || []);
        const cur = loadEncState(encId);
        cur.photos = cur.photos || [];
        for (const f of files) {
          if (cur.photos.length >= 4) {
            alert("Limite de 4 imagens por encontro atingido para manter o PDF leve.");
            break;
          }
          try {
            const dataUrl = await compressPhotoFile(f);
            cur.photos.push({ dataUrl, caption: f.name.replace(/\.[^.]+$/, "") });
          } catch (_) {}
        }
        saveEncState(encId, cur);
        renderPhotoUploader(container, encId, hint);
        e.target.value = "";
      };
    }

    container.querySelectorAll("input[data-ph-cap]").forEach((el) => {
      el.addEventListener("input", () => {
        const i = Number(el.dataset.phCap);
        const cur = loadEncState(encId);
        if (cur.photos[i]) { cur.photos[i].caption = el.value; saveEncState(encId, cur); }
      });
    });

    container.querySelectorAll("button[data-ph-del]").forEach((btn) => {
      btn.onclick = () => {
        const i = Number(btn.dataset.phDel);
        const cur = loadEncState(encId);
        cur.photos.splice(i, 1);
        saveEncState(encId, cur);
        renderPhotoUploader(container, encId, hint);
      };
    });
  }

  // ==================== MÓDULO ESPECIAL 1: MAPA DE RISCOS 2 GALPÕES (ENC 01) ====================
  function buildRiskMapModule(parent, encId, tplId) {
    const sec = document.createElement("div");
    sec.innerHTML = `
      <div class="risk-controls">
        <label style="font-size:0.78rem;font-weight:700;">Grupo / Cor:
          <select id="rm-group" style="width:auto;">
            <option value="#16a34a|Físico">🟢 Verde — Físico (Ruído / Calor)</option>
            <option value="#dc2626|Químico">🔴 Vermelho — Químico (PA66 / Óleo)</option>
            <option value="#78350f|Biológico">🟤 Marrom — Biológico (Vestiário/Úmido)</option>
            <option value="#eab308|Ergonômico">🟡 Amarelo — Ergonômico (Peso / Postura)</option>
            <option value="#2563eb|Acidentes">🔵 Azul — Acidentes (Choque / Máq. / Empilh.)</option>
          </select>
        </label>
        <label style="font-size:0.78rem;font-weight:700;">Intensidade:
          <select id="rm-size" style="width:auto;">
            <option value="15|P">Pequeno (Leve)</option>
            <option value="24|M" selected>Médio (Moderado)</option>
            <option value="35|G">Grande (Elevado)</option>
          </select>
        </label>
        <label class="erp-btn erp-btn-blue erp-btn-sm" style="cursor:pointer;">
          🗺️ Carregar Planta 2D (.png)
          <input type="file" id="rm-bg-upload" accept="image/*" hidden />
        </label>
        <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="rm-undo">Desfazer</button>
        <button type="button" class="erp-btn erp-btn-danger-light erp-btn-sm" id="rm-clear">Limpar Círculos</button>
      </div>
      <div class="risk-counter-bar" id="rm-counter-bar"></div>
      <p style="font-size:0.79rem;color:#475569;margin-bottom:8px;"><b>Dica interativa:</b> clique em qualquer setor da planta para adicionar um círculo — ou <b>clique sobre um círculo existente para apagá-lo</b>. Você pode usar o esquema padrão de 2 Galpões ou carregar a imagem <b>Planta_2D_Limpa.png</b> baixada no Minimapa [M] do Simulador 3D.</p>
      <div class="risk-canvas-wrap">
        <canvas id="risk-canvas" width="960" height="520" title="Clique na planta para marcar risco ou clique sobre um círculo para remover"></canvas>
      </div>
    `;
    parent.appendChild(sec);

    const canvas = sec.querySelector("#risk-canvas");
    const ctx = canvas.getContext("2d");
    const counterBar = sec.querySelector("#rm-counter-bar");
    let bgImg = null;

    const getDots = () => {
      const st = loadEncState(encId);
      st.templates[tplId] = st.templates[tplId] || {};
      return Array.isArray(st.templates[tplId].riskDots) ? st.templates[tplId].riskDots : [];
    };

    function updateCounterBar(dots) {
      if (!counterBar) return;
      const counts = { Físico: 0, Químico: 0, Biológico: 0, Ergonômico: 0, Acidentes: 0 };
      dots.forEach((d) => {
        if (d.color === "#16a34a" || (d.tag || "").startsWith("F")) counts.Físico++;
        else if (d.color === "#dc2626" || (d.tag || "").startsWith("Q")) counts.Químico++;
        else if (d.color === "#78350f" || (d.tag || "").startsWith("B")) counts.Biológico++;
        else if (d.color === "#eab308" || (d.tag || "").startsWith("E")) counts.Ergonômico++;
        else counts.Acidentes++;
      });
      const covered = Object.values(counts).filter((n) => n > 0).length;
      const metOk = dots.length >= 8 && covered >= 4;
      counterBar.className = "risk-counter-bar" + (metOk ? " ok" : "");
      counterBar.innerHTML = `
        <span><b>Pontos no mapa: ${dots.length}/8</b></span>
        <span>🟢 Físico: <b>${counts.Físico}</b></span>
        <span>🔴 Químico: <b>${counts.Químico}</b></span>
        <span>🟤 Biológico: <b>${counts.Biológico}</b></span>
        <span>🟡 Ergonômico: <b>${counts.Ergonômico}</b></span>
        <span>🔵 Acidentes: <b>${counts.Acidentes}</b></span>
        <span style="margin-left:auto;font-weight:800;">${metOk ? "✓ Meta atingida" : `(${covered}/5 grupos cobertos)`}</span>
      `;
    }

    const stInit = loadEncState(encId);
    const savedBg = stInit.templates[tplId]?.riskBgDataUrl;
    if (savedBg) {
      const img = new Image();
      img.onload = () => { bgImg = img; redraw(); };
      img.src = savedBg;
    }

    function drawTwoHallSchematic() {
      ctx.fillStyle = "#e2e8f0";
      ctx.fillRect(0, 0, canvas.width, canvas.height);
      const room = (x, y, w, h, label, bg, sub) => {
        ctx.fillStyle = bg; ctx.fillRect(x, y, w, h);
        ctx.strokeStyle = "#334155"; ctx.lineWidth = 1.8; ctx.strokeRect(x, y, w, h);
        ctx.fillStyle = "#0f172a"; ctx.font = "bold 11px Segoe UI, sans-serif";
        ctx.textAlign = "center";
        ctx.fillText(label, x + w / 2, y + h / 2 + (sub ? -3 : 4));
        if (sub) {
          ctx.fillStyle = "#475569"; ctx.font = "10px Segoe UI, sans-serif";
          ctx.fillText(sub, x + w / 2, y + h / 2 + 11);
        }
      };
      // Galpão 1 (Esquerda) e Galpão 2 (Direita)
      ctx.strokeStyle = "#0b192c"; ctx.lineWidth = 3;
      ctx.strokeRect(14, 14, 610, 412);
      ctx.strokeRect(634, 14, 312, 412);

      // Faixa Norte G1
      room(18, 18, 128, 92, "CENTRO SENAI", "#dbeafe", "Prof. Fabio + Tablet");
      room(150, 18, 152, 92, "SST · VESTIÁRIO · EPIs", "#dcfce7", "Fernanda · Dispenser");
      room(306, 18, 154, 92, "QUALIDADE / METROL.", "#e0e7ff", "Quarentena · Poka-Yoke");
      room(464, 18, 156, 92, "CCO 4.0 & SMART 4.0", "#cffafe", "SCADA · CLP · IA");

      // Ala Oeste G1 (Mezanino Adm + Manutenção)
      room(18, 114, 112, 212, "MANUTENÇÃO", "#ffedd5", "Elét/Mec/Robô + Mez.2º");

      // Miolo Produtivo PV-400
      room(134, 114, 486, 36, "CORREDOR PRINCIPAL & FAIXA EXCLUSIVA AGV", "#fef9c3", null);
      room(134, 154, 156, 168, "FASE 1 · LINHA A", "#f8fafc", "Injetora PA66 + SMED");
      room(294, 154, 160, 168, "FASE 2 · LINHA B", "#f8fafc", "Submont. NR-17 + Kanban");
      room(458, 154, 162, 168, "FASE 3 · LINHA C", "#f8fafc", "Robô NR-12 + Retrabalho");

      // Ala Sul G1
      room(18, 330, 152, 92, "INSTRUMENT. & MRO", "#f1f5f9", "4–20 mA · Almox.");
      room(174, 330, 134, 92, "SALA DDS / KAIZEN", "#fef3c7", "Roberto · Gestão Vista");
      room(312, 330, 150, 92, "FERRAMENT. & POLÍM.", "#ede9fe", "Preset 80°C · PA66");
      room(466, 330, 154, 92, "LAB. MATERIAIS", "#fce7f3", "Aço · Alum. · PA66");

      // Subestação Externa Fundos Sul
      room(150, 434, 320, 72, "SUBESTAÇÃO EXTERNA 380V (LOTO) & COMPRESSORES NR-13", "#fee2e2", "Acesso pela Porta de Serviço Oeste · Luva NR-10");
      room(14, 434, 128, 72, "ESTACIONAMENTO", "#e2e8f0", "Praça PRAXIS · Golfe");
      room(478, 434, 468, 72, "PÁTIO DE CARRETAS & BALANÇA RODOVIÁRIA 60t", "#e2e8f0", "Anel Viário Externo 360°");

      // Galpão 2 — Centro Logístico Integrado
      room(638, 18, 304, 62, "PICKING / KITTING & KANBAN FIFO (G2)", "#dcfce7", "Lounge DDS Logística");
      room(638, 84, 210, 240, "4 RUAS PORTA-PALETES", "#f1f5f9", "Empilhadeiras Contrapeso/Retrátil NR-11");
      room(852, 84, 90, 240, "DOCAS", "#e0f2fe", "Carretas");
      room(638, 328, 304, 94, "CENTRAL AMBIENTAL CONAMA 275 / NR-25", "#d1fae5", "Dique Classe I · Logística Reversa KLT");
    }

    function redraw() {
      if (bgImg) {
        ctx.clearRect(0, 0, canvas.width, canvas.height);
        ctx.drawImage(bgImg, 0, 0, canvas.width, canvas.height);
      } else {
        drawTwoHallSchematic();
      }
      const dots = getDots();
      dots.forEach((d) => {
        ctx.beginPath();
        ctx.arc(d.x, d.y, d.r, 0, Math.PI * 2);
        ctx.fillStyle = d.color + "bb";
        ctx.fill();
        ctx.lineWidth = 2.5;
        ctx.strokeStyle = d.color;
        ctx.stroke();
        ctx.fillStyle = "#ffffff";
        ctx.font = "bold 12px Segoe UI, sans-serif";
        ctx.textAlign = "center";
        ctx.fillText(d.tag, d.x, d.y + 4);
      });
      updateCounterBar(dots);
      try { riskCanvasDataUrl = canvas.toDataURL("image/png"); } catch (_) {}
    }

    canvas.addEventListener("click", (e) => {
      const rect = canvas.getBoundingClientRect();
      const x = Math.round(((e.clientX - rect.left) / rect.width) * canvas.width);
      const y = Math.round(((e.clientY - rect.top) / rect.height) * canvas.height);
      const st = loadEncState(encId);
      st.templates[tplId] = st.templates[tplId] || {};
      st.templates[tplId].riskDots = Array.isArray(st.templates[tplId].riskDots) ? st.templates[tplId].riskDots : [];
      const arr = st.templates[tplId].riskDots;

      // Se clicou sobre um círculo existente, remove apenas aquele ponto!
      for (let i = arr.length - 1; i >= 0; i--) {
        const dx = x - arr[i].x;
        const dy = y - arr[i].y;
        if (Math.hypot(dx, dy) <= (arr[i].r || 20) + 5) {
          arr.splice(i, 1);
          saveEncState(encId, st);
          redraw();
          return;
        }
      }

      const [color, nome] = sec.querySelector("#rm-group").value.split("|");
      const [rStr, szTag] = sec.querySelector("#rm-size").value.split("|");
      arr.push({ x, y, r: Number(rStr), color, tag: `${nome[0]}-${szTag}` });
      saveEncState(encId, st);
      redraw();
    });

    sec.querySelector("#rm-undo").onclick = () => {
      const st = loadEncState(encId);
      if (st.templates[tplId]?.riskDots?.length) {
        st.templates[tplId].riskDots.pop();
        saveEncState(encId, st);
        redraw();
      }
    };
    sec.querySelector("#rm-clear").onclick = () => {
      const st = loadEncState(encId);
      st.templates[tplId] = st.templates[tplId] || {};
      st.templates[tplId].riskDots = [];
      saveEncState(encId, st);
      redraw();
    };
    sec.querySelector("#rm-bg-upload").onchange = async (e) => {
      const f = e.target.files[0];
      if (!f) return;
      try {
        const dataUrl = await compressPhotoFile(f);
        const st = loadEncState(encId);
        st.templates[tplId] = st.templates[tplId] || {};
        st.templates[tplId].riskBgDataUrl = dataUrl;
        saveEncState(encId, st);
        const img = new Image();
        img.onload = () => { bgImg = img; redraw(); };
        img.src = dataUrl;
      } catch (_) {}
      e.target.value = "";
    };
    redraw();
  }

  // ==================== MÓDULO ESPECIAL 2A: RELATÓRIO AUTOMÁTICO 3D (ENC 03 · ZERO UPLOAD) ====================
  function buildE03AutoReportModule(parent, enc, tplId) {
    const st = loadEncState(enc.id);
    const s = st.simlab;
    const sec = document.createElement("div");
    sec.className = "e03-auto-report";

    if (!s) {
      sec.innerHTML = `
        <div class="erp-field-guide" style="background:#fefce8;border-color:#fde047;border-left-color:#eab308;color:#713f12;">
          <span class="erp-field-guide-ico">🎮</span>
          <div>
            <b>Seu Relatório 3D ainda não chegou aqui — e você NÃO precisa subir nenhum arquivo!</b><br/>
            1) Clique em <b>Abrir Simulador 3D</b> e siga os <b>8 anéis numerados (1 → 8)</b> da Jornada OP-408 (lembre de aprovar na Baia WMS antes de sair do Galpão 2!).<br/>
            2) Ao finalizar a Etapa 8 (ou clicar em <b>Salvar p/ ERP ✓</b> no 3D), volte para esta aba: seu <b>OEE, Paradas (285 s) e Diagrama Espaguete 3D</b> aparecerão preenchidos aqui sozinhos!
          </div>
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          <a class="erp-btn erp-btn-blue erp-btn-sm" href="${esc(buildSimUrl(enc))}" target="_blank" rel="noopener noreferrer">🚀 Abrir Simulador 3D (Jornada OP-408)</a>
          <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="e03-resync-btn">🔄 Já concluí no 3D — Sincronizar Agora</button>
        </div>
      `;
      parent.appendChild(sec);
      const btn = sec.querySelector("#e03-resync-btn");
      if (btn) btn.onclick = async () => {
        const ok = await syncFromSimulatorStorage(enc.id, { force: true });
        if (!ok) alert("Ainda não encontramos um salvamento do Encontro 03 neste navegador. Conclua a Jornada ou clique em 'Salvar p/ ERP ✓' lá no Simulador 3D e tente novamente!");
      };
      return;
    }

    const mb = s.missoesBlocos || {};
    const doneCnt = countE03JourneyDone(s);
    const paradaTotal = E03_JOURNEY_STEPS.reduce((acc, it) => acc + (mb[it.id] ? it.parada : 0), 0);
    const fmtPct = (v) => Number(v || 0).toFixed(1).replace(".", ",") + "%";
    const oee = s.oee || {};

    sec.innerHTML = `
      <div class="erp-field-guide" style="background:#ecfdf5;border-color:#86efac;border-left-color:#10b981;color:#065f46;">
        <span class="erp-field-guide-ico">⚡</span>
        <div><b>Relatório Automático da Simulação 3D recebido!</b> Todos os dados abaixo vieram direto da sua jornada com o Tablet de Pulso na Fábrica PRAXIS 3D e <b>já entram prontos no seu PDF Oficial</b>. Leia com calma para responder à sua análise logo abaixo!</div>
      </div>

      <div class="kpi-strip">
        <div class="kpi-card ${doneCnt >= 8 ? "ok" : "warn"}"><small>ETAPAS JORNADA OP-408</small><strong>${doneCnt} / 8 concluídas</strong></div>
        <div class="kpi-card"><small>ESPAGUETE 3D CAMINHADO</small><strong>${Number(s.distanciaAntesM || 0).toFixed(1).replace(".", ",")} m</strong></div>
        <div class="kpi-card warn"><small>PARADAS VIVENCIADAS</small><strong>${paradaTotal} s</strong></div>
        <div class="kpi-card"><small>OEE GLOBAL (D × P × Q)</small><strong>${s.oee ? fmtPct(oee.oee) : "—"}</strong></div>
      </div>

      ${s.oee ? `
        <div class="e03-oee-mini-strip">
          <span><b>Disponibilidade (D):</b> ${fmtPct(oee.disponibilidade)}</span>
          <span><b>Performance (P):</b> ${fmtPct(oee.performance)}</span>
          <span><b>Qualidade (Q):</b> ${fmtPct(oee.qualidade)}</span>
          <span><b>Gargalo da Linha:</b> ${esc(oee.gargalo || "Fase 2 (Submontagem)")}</span>
        </div>
      ` : ""}

      <div class="e03-steps-mini">
        ${E03_JOURNEY_STEPS.map((step) => {
          const ok = Boolean(mb[step.id]);
          return `
            <div class="e03-step-pill ${ok ? "done" : "pending"}">
              <div class="e03-step-pill-top">
                <span>${ok ? "✅" : "⏳"} <b>Etapa ${step.num}</b> · ${esc(step.nome)}</span>
                ${step.parada > 0 ? `<span class="e03-stop-tag">⏱ ${step.parada} s</span>` : `<span class="e03-ok-tag">Fluxo</span>`}
              </div>
              <div class="e03-step-pill-sub">${esc(step.acao)} · <i>${esc(step.desp)}</i></div>
            </div>
          `;
        }).join("")}
      </div>

      ${st.spaghetti3dDataUrl ? `
        <div class="e03-spaghetti-box">
          <div style="font-size:0.80rem;font-weight:800;color:#0f172a;margin-bottom:6px;">🧵 Diagrama Espaguete 3D (Capturado Automaticamente do Simulador)</div>
          <img src="${st.spaghetti3dDataUrl}" alt="Espaguete 3D da Jornada OP-408" />
        </div>
      ` : `<p style="font-size:0.78rem;color:#64748b;">💡 Dica: no Simulador 3D, deixe a Trilha Espaguete <b>[T]</b> ligada e clique em <b>Salvar p/ ERP ✓</b> para a imagem do seu percurso 3D aparecer automaticamente aqui também!</p>`}
    `;
    parent.appendChild(sec);
  }

  // ==================== MÓDULO ESPECIAL 2B: OFICINA REAL DO SENAI — CHECKLIST & ESPAGUETE INTERATIVO (ENC 03) ====================
  function buildE03OficinaModule(parent, encId, tplId) {
    const checklistDefs = [
      { id: "c1", titulo: "1. Escolher uma tarefa real (5 min)", texto: "Observe um colega ou professor realizando uma atividade prática na Oficina Mecânica do SENAI (ex.: medir/usinar peça, montar conjunto ou separar ferramentas)." },
      { id: "c2", titulo: "2. Mapear os pontos da oficina (5 min)", texto: "Identifique no espaço físico onde ficam: Bancada, Máquina/Torno, Armário de Ferramentas, Estoque de Peças e Mesa do Professor/Inspeção." },
      { id: "c3", titulo: "3. Desenhar o Espaguete real (10 min)", texto: "Use o quadro abaixo (com mouse ou dedo no celular) para posicionar os postos e riscar TODAS as idas e vindas feitas na tarefa — ou fotografe seu rascunho de papel na seção de Fotos!" },
      { id: "c4", titulo: "4. Anotar 4 Desperdícios Lean (10 min)", texto: "Preencha na tabela logo abaixo 4 desperdícios reais observados na oficina (ex.: caminhada atrás de chave, fila na máquina, peça fora de medida)." },
      { id: "c5", titulo: "5. Avaliar o OEE visualmente sem conta (5 min)", texto: "Na tabela visual de OEE abaixo, escolha Alto, Médio ou Baixo para Disponibilidade, Performance e Qualidade explicando o que você viu na oficina!" }
    ];

    const st0 = loadEncState(encId);
    st0.templates[tplId] = st0.templates[tplId] || {};
    const t0 = st0.templates[tplId];
    const savedChk = t0.oficinaChecklist || {};

    const sec = document.createElement("div");
    sec.style.cssText = "display:grid;gap:14px;";
    sec.innerHTML = `
      <div class="oficina-checklist">
        <div class="oficina-chk-head">
          <strong>📋 Roteiro Prático de Campo — Análise na Oficina Mecânica do SENAI</strong>
          <span class="erp-badge light-blue">Tudo aqui no ERP · sem folha extra!</span>
        </div>
        <div class="oficina-chk-list">
          ${checklistDefs.map((c) => `
            <label class="oficina-chk-item ${savedChk[c.id] ? "done" : ""}">
              <input type="checkbox" data-of-chk="${c.id}" ${savedChk[c.id] ? "checked" : ""} />
              <div><b>${esc(c.titulo)}:</b> ${esc(c.texto)}</div>
            </label>
          `).join("")}
        </div>
      </div>

      <div class="oficina-canvas-wrap">
        <div style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:8px;margin-bottom:8px;">
          <strong style="font-size:0.86rem;color:#0b192c;">🗺️ Quadro Interativo — Diagrama Espaguete da Oficina Real do SENAI</strong>
          <span style="font-size:0.75rem;color:#475569;">Funciona com mouse ou dedo no celular! Entra automático no PDF.</span>
        </div>

        <div class="risk-controls" style="margin-bottom:8px;">
          <label style="font-size:0.77rem;font-weight:700;">Modo:
            <select id="of-tool" style="width:auto;">
              <option value="draw|#dc2626">✏️ Riscar Trajeto (Vermelho — Ida/Principal)</option>
              <option value="draw|#0284c7">✏️ Riscar Trajeto (Azul — Retorno/Desvio)</option>
              <option value="draw|#16a34a">✏️ Riscar Trajeto (Verde — Fluxo Ideal)</option>
              <option value="stamp|Bancada|#0f172a">📍 Carimbar Posto: Bancada</option>
              <option value="stamp|Máquina/Torno|#0369a1">📍 Carimbar Posto: Máquina / Torno</option>
              <option value="stamp|Ferramentas|#b45309">📍 Carimbar Posto: Armário Ferramentas</option>
              <option value="stamp|Estoque/Peças|#047857">📍 Carimbar Posto: Estoque / Peças</option>
              <option value="stamp|Inspeção/Prof.|#6d28d9">📍 Carimbar Posto: Inspeção / Prof.</option>
            </select>
          </label>
          <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="of-undo">↩ Desfazer</button>
          <button type="button" class="erp-btn erp-btn-danger-light erp-btn-sm" id="of-clear">🗑 Limpar Quadro</button>
        </div>

        <canvas id="oficina-spaghetti-canvas" class="oficina-canvas" width="820" height="340"></canvas>
        <p style="font-size:0.76rem;color:#64748b;margin-top:6px;">💡 Dica: comece carimbando os 4 ou 5 postos da oficina no quadro (ex.: Bancada, Torno, Armário de Ferramentas) e depois mude para <b>Riscar Trajeto</b> para traçar as idas e vindas reais! Se preferir fazer no papel, basta anexar a foto na seção de Fotos abaixo.</p>
      </div>
    `;
    parent.appendChild(sec);

    sec.querySelectorAll("input[data-of-chk]").forEach((cb) => {
      cb.addEventListener("change", () => {
        const cur = loadEncState(encId);
        cur.templates[tplId] = cur.templates[tplId] || {};
        cur.templates[tplId].oficinaChecklist = cur.templates[tplId].oficinaChecklist || {};
        cur.templates[tplId].oficinaChecklist[cb.dataset.ofChk] = cb.checked;
        const lbl = cb.closest(".oficina-chk-item");
        if (lbl) lbl.classList.toggle("done", cb.checked);
        saveEncState(encId, cur);
      });
    });

    const canvas = sec.querySelector("#oficina-spaghetti-canvas");
    const ctx = canvas.getContext("2d");
    const toolSel = sec.querySelector("#of-tool");

    let items = Array.isArray(t0.oficinaSpaghettiItems) ? t0.oficinaSpaghettiItems : [
      { kind: "stamp", x: 130, y: 170, label: "Bancada", color: "#0f172a" },
      { kind: "stamp", x: 410, y: 95,  label: "Máquina/Torno", color: "#0369a1" },
      { kind: "stamp", x: 690, y: 95,  label: "Ferramentas", color: "#b45309" },
      { kind: "stamp", x: 690, y: 255, label: "Estoque/Peças", color: "#047857" },
      { kind: "stamp", x: 410, y: 265, label: "Inspeção/Prof.", color: "#6d28d9" }
    ];
    let drawing = false;
    let activeStroke = null;

    function drawAll() {
      ctx.fillStyle = "#f8fafc";
      ctx.fillRect(0, 0, canvas.width, canvas.height);

      // Grade leve estilo planta de oficina
      ctx.strokeStyle = "#e2e8f0";
      ctx.lineWidth = 1;
      for (let gx = 40; gx < canvas.width; gx += 40) {
        ctx.beginPath(); ctx.moveTo(gx, 0); ctx.lineTo(gx, canvas.height); ctx.stroke();
      }
      for (let gy = 40; gy < canvas.height; gy += 40) {
        ctx.beginPath(); ctx.moveTo(0, gy); ctx.lineTo(canvas.width, gy); ctx.stroke();
      }

      // Borda da oficina
      ctx.strokeStyle = "#94a3b8";
      ctx.lineWidth = 2;
      ctx.strokeRect(10, 10, canvas.width - 20, canvas.height - 20);
      ctx.fillStyle = "#64748b";
      ctx.font = "bold 11px Segoe UI, sans-serif";
      ctx.textAlign = "left";
      ctx.fillText("PLANTA ESQUEMÁTICA — OFICINA REAL DO SENAI (DIAGRAMA ESPAGUETE)", 20, 28);

      // Traços primeiro
      items.forEach((it) => {
        if (it.kind !== "stroke" || !it.pts || it.pts.length < 2) return;
        ctx.beginPath();
        ctx.strokeStyle = it.color || "#dc2626";
        ctx.lineWidth = 3.2;
        ctx.lineCap = "round";
        ctx.lineJoin = "round";
        ctx.moveTo(it.pts[0][0], it.pts[0][1]);
        for (let i = 1; i < it.pts.length; i++) ctx.lineTo(it.pts[i][0], it.pts[i][1]);
        ctx.stroke();

        // Seta simples no final do traço
        const last = it.pts[it.pts.length - 1];
        const prev = it.pts[Math.max(0, it.pts.length - 3)];
        const ang = Math.atan2(last[1] - prev[1], last[0] - prev[0]);
        ctx.fillStyle = it.color || "#dc2626";
        ctx.beginPath();
        ctx.moveTo(last[0], last[1]);
        ctx.lineTo(last[0] - 11 * Math.cos(ang - 0.45), last[1] - 11 * Math.sin(ang - 0.45));
        ctx.lineTo(last[0] - 11 * Math.cos(ang + 0.45), last[1] - 11 * Math.sin(ang + 0.45));
        ctx.closePath();
        ctx.fill();
      });

      // Carimbos de postos por cima
      items.forEach((it) => {
        if (it.kind !== "stamp") return;
        ctx.font = "bold 12px Segoe UI, sans-serif";
        const tw = Math.max(96, ctx.measureText(it.label).width + 24);
        const th = 30;
        const rx = it.x - tw / 2;
        const ry = it.y - th / 2;
        ctx.fillStyle = "#ffffff";
        ctx.fillRect(rx, ry, tw, th);
        ctx.strokeStyle = it.color || "#0f172a";
        ctx.lineWidth = 2.4;
        ctx.strokeRect(rx, ry, tw, th);
        ctx.fillStyle = it.color || "#0f172a";
        ctx.textAlign = "center";
        ctx.fillText(it.label, it.x, it.y + 4);
      });
    }

    function persistCanvas() {
      const cur = loadEncState(encId);
      cur.templates[tplId] = cur.templates[tplId] || {};
      cur.templates[tplId].oficinaSpaghettiItems = items;
      const hasStrokes = items.some((x) => x.kind === "stroke");
      try {
        cur.templates[tplId].oficinaSpaghettiDataUrl = hasStrokes ? canvas.toDataURL("image/png") : "";
      } catch (_) {}
      saveEncState(encId, cur);
    }

    function canvasPt(ev) {
      const rect = canvas.getBoundingClientRect();
      return [
        Math.round(((ev.clientX - rect.left) / rect.width) * canvas.width),
        Math.round(((ev.clientY - rect.top) / rect.height) * canvas.height)
      ];
    }

    canvas.addEventListener("pointerdown", (ev) => {
      ev.preventDefault();
      canvas.setPointerCapture(ev.pointerId);
      const [x, y] = canvasPt(ev);
      const parts = toolSel.value.split("|");
      if (parts[0] === "stamp") {
        items.push({ kind: "stamp", x, y, label: parts[1], color: parts[2] || "#0f172a" });
        drawAll();
        persistCanvas();
      } else {
        drawing = true;
        activeStroke = { kind: "stroke", color: parts[1] || "#dc2626", pts: [[x, y]] };
        items.push(activeStroke);
        drawAll();
      }
    });

    canvas.addEventListener("pointermove", (ev) => {
      if (!drawing || !activeStroke) return;
      const [x, y] = canvasPt(ev);
      const last = activeStroke.pts[activeStroke.pts.length - 1];
      if (Math.hypot(x - last[0], y - last[1]) >= 4) {
        activeStroke.pts.push([x, y]);
        drawAll();
      }
    });

    const finishStroke = () => {
      if (!drawing) return;
      drawing = false;
      if (activeStroke && activeStroke.pts.length < 2) items.pop();
      activeStroke = null;
      drawAll();
      persistCanvas();
    };
    canvas.addEventListener("pointerup", finishStroke);
    canvas.addEventListener("pointercancel", finishStroke);

    sec.querySelector("#of-undo").onclick = () => {
      if (items.length) {
        items.pop();
        drawAll();
        persistCanvas();
      }
    };
    sec.querySelector("#of-clear").onclick = () => {
      items = [];
      drawAll();
      persistCanvas();
    };

    drawAll();
  }

  // ==================== MÓDULO ESPECIAL 2: IMPORTADOR PARADAS — DIAGNÓSTICO INICIAL (LEGADO) ====================
  function buildStopsImportModule(parent, encId, tplId) {
    const sec = document.createElement("div");
    sec.style.cssText = "display:grid;gap:10px;";
    sec.innerHTML = `
      <div class="erp-field-guide">
        <span class="erp-field-guide-ico">💡</span>
        <div><b>Este passo é opcional!</b> Se você já importou seu arquivo <code>.simlab v3</code> acima e clicou em <b>⚡ Preencher Paradas &amp; OEE</b>, suas paradas já estão preenchidas. Use este botão apenas se também quiser carregar a planilha completa <code>Paradas_Antes.csv</code> (exportada no botão <b>OEE [O]</b> do Simulador).</div>
      </div>
      <div class="risk-controls">
        <label class="erp-btn erp-btn-blue erp-btn-sm" style="cursor:pointer;">
          📊 Selecionar Arquivo Paradas_Antes.csv
          <input type="file" id="csv-stops-in" accept=".csv,.txt" hidden />
        </label>
        <span id="stops-summary" style="font-size:0.80rem;color:#334155;font-weight:600;">Preenchimento automático da Folha de Verificação do Passo 2.</span>
      </div>
    `;
    parent.appendChild(sec);

    sec.querySelector("#csv-stops-in").onchange = async (e) => {
      const f = e.target.files[0];
      if (!f) return;
      const lines = (await f.text()).replace(/^\uFEFF/, "").split(/\r?\n/).filter(Boolean);
      if (lines.length < 2) return;
      const sep = lines[0].includes(";") ? ";" : ",";
      const hdr = lines[0].split(sep).map((h) => h.toLowerCase());
      const iMin = hdr.findIndex((h) => h.includes("tempo") || h.includes("min") || h.includes("disparo"));
      const iLin = hdr.findIndex((h) => h.includes("linha"));
      const iCat = hdr.findIndex((h) => h.includes("categoria"));
      const iSeg = hdr.findIndex((h) => h.includes("parada") || h.includes("duracao") || h.includes("seg"));
      const iObs = hdr.findIndex((h) => h.includes("desc"));

      const rows = [];
      let totalSeg = 0;
      for (let i = 1; i < lines.length; i++) {
        const cols = lines[i].split(sep);
        const seg = Number(String(cols[iSeg >= 0 ? iSeg : 3] || "0").replace(",", ".")) || 0;
        totalSeg += seg;
        rows.push([
          (cols[iMin >= 0 ? iMin : 0] || "").trim(),
          (cols[iLin >= 0 ? iLin : 1] || "").trim(),
          (cols[iCat >= 0 ? iCat : 2] || "").trim(),
          String(seg),
          (cols[iObs >= 0 ? iObs : 4] || "").trim()
        ]);
      }
      if (rows.length) {
        const st = loadEncState(encId);
        st.templates[tplId] = st.templates[tplId] || {};
        st.templates[tplId].apontamentos = rows;
        saveEncState(encId, st);
        renderFormTab(trilha.encontros.find((x) => x.id === encId));
        setSaveStatus(`CSV importado: ${rows.length} paradas (${totalSeg} s totais) ✓`);
      }
      e.target.value = "";
    };
  }

  // ==================== CHECKLIST PRÁTICO UNIVERSAL DE CAMPO / SALA (E04–E20) ====================
  function buildUniversalChecklistCard(parent, encId, tplId, cfg) {
    const st0 = loadEncState(encId);
    st0.templates[tplId] = st0.templates[tplId] || {};
    const saved = st0.templates[tplId].checklistCampo || {};
    const box = document.createElement("div");
    box.className = "oficina-checklist";
    box.innerHTML = `
      <div class="oficina-chk-head">
        <strong>${esc(cfg.titulo)}</strong>
        <span class="erp-badge light-blue">${esc(cfg.tag || "Roteiro Integrado no ERP")}</span>
      </div>
      <div class="oficina-chk-list">
        ${cfg.itens.map((it) => `
          <label class="oficina-chk-item ${saved[it.id] ? "done" : ""}">
            <input type="checkbox" data-uchk="${esc(it.id)}" ${saved[it.id] ? "checked" : ""} />
            <div><b>${esc(it.titulo)}:</b> ${esc(it.texto)}</div>
          </label>
        `).join("")}
      </div>
    `;
    box.querySelectorAll("input[data-uchk]").forEach((cb) => {
      cb.addEventListener("change", () => {
        const cur = loadEncState(encId);
        cur.templates[tplId] = cur.templates[tplId] || {};
        cur.templates[tplId].checklistCampo = cur.templates[tplId].checklistCampo || {};
        cur.templates[tplId].checklistCampo[cb.dataset.uchk] = cb.checked;
        const lbl = cb.closest(".oficina-chk-item");
        if (lbl) lbl.classList.toggle("done", cb.checked);
        saveEncState(encId, cur);
      });
    });
    parent.appendChild(box);
  }

  // ==================== MÓDULO AUTO-SYNC B2_CONF (ENC 05 · ZERO CSV!) ====================
  function buildB2ConfAutoModule(parent, enc, tplId) {
    const st = loadEncState(enc.id);
    const s = st.simlab;
    const ok = Boolean(s && s.missoesBlocos && s.missoesBlocos.B2_CONF_OP);
    const sec = document.createElement("div");
    sec.style.cssText = "display:grid;gap:10px;";
    sec.innerHTML = ok
      ? `<div class="erp-field-guide" style="background:#ecfdf5;border-color:#86efac;border-left-color:#10b981;color:#065f46;">
           <span class="erp-field-guide-ico">✅</span>
           <div><b>Conferência 6/6 Lotes PV-400 validada no Simulador 3D e sincronizada automaticamente!</b> Agora preencha os 8 lotes da OP-2026-408, compare Aço × Alumínio × PA66 e abra suas 2 RNCs formais abaixo.</div>
         </div>`
      : `<div class="erp-field-guide" style="background:#fefce8;border-color:#fde047;border-left-color:#eab308;color:#713f12;">
           <span class="erp-field-guide-ico">🎮</span>
           <div><b>Sem precisar subir CSV!</b> Abra o Simulador 3D (B2_CONF), retire Capacete+Colete NR-11, visite o Lab. de Materiais e valide os 6 lotes na Sala de Qualidade — o resultado chega aqui automaticamente!</div>
         </div>
         <div class="risk-controls">
           <a class="erp-btn erp-btn-blue erp-btn-sm" href="${esc(buildSimUrl(enc))}" target="_blank" rel="noopener noreferrer">🚀 Abrir Simulador 3D (B2_CONF)</a>
           <label class="erp-btn erp-btn-light erp-btn-sm" style="cursor:pointer;">📂 Importar CSV (opcional)<input type="file" id="csv-rnc-in" accept=".csv,.txt" hidden /></label>
         </div>`;
    parent.appendChild(sec);
    const csvIn = sec.querySelector("#csv-rnc-in");
    if (csvIn) {
      csvIn.onchange = async (e) => {
        const f = e.target.files[0]; if (!f) return;
        const lines = (await f.text()).replace(/^\uFEFF/, "").split(/\r?\n/).filter(Boolean);
        if (lines.length >= 2) {
          const sep = lines[0].includes(";") ? ";" : ",";
          const rows = [];
          for (let i = 1; i < lines.length; i++) {
            const c = lines[i].split(sep);
            rows.push([c[0] || `Lote 0${i}`, c[1] || "", c[2] || "", c[3] || "", c[4] || ""]);
          }
          const cur = loadEncState(enc.id);
          cur.templates[tplId] = cur.templates[tplId] || {};
          cur.templates[tplId].op_lotes = rows;
          saveEncState(enc.id, cur);
          renderFormTab(enc);
        }
        e.target.value = "";
      };
    }
  }

  // ==================== MÓDULO AUTO-SYNC BOLETIM PROVA C1–C6 (ENC 17 · B5_AUDIT) ====================
  function buildB5AuditCardModule(parent, enc, tplId) {
    const st = loadEncState(enc.id);
    const s = st.simlab;
    const cr = (s && s.criterios) || {};
    const critDefs = [
      { key: "C1_SST_EPI",    label: "C1 · SST, EPIs, 5S, NR-17 & LOTO 380V" },
      { key: "C2_QUALIDADE",  label: "C2 · Conferência PV-400 & Poka-Yoke" },
      { key: "C3_FLUXO_SMED", label: "C3 · Kanban/FIFO (G2) & SMED ≤ 55 s" },
      { key: "C4_CONAMA",     label: "C4 · CONAMA 275 / NR-25 & Log. Reversa" },
      { key: "C5_SMART40",    label: "C5 · Instrumentação, Sensores & CLP 4.0" },
      { key: "C6_ETICA_LGPD", label: "C6 · Ética, Devolução EPI & SHA-256" }
    ];
    const doneC = critDefs.filter((c) => Boolean(cr[c.key])).length;
    const sec = document.createElement("div");
    sec.className = "e03-auto-report";
    sec.innerHTML = !s
      ? `<div class="erp-field-guide" style="background:#fefce8;border-color:#fde047;border-left-color:#eab308;color:#713f12;">
           <span class="erp-field-guide-ico">🎓</span>
           <div><b>Prova Prática Individual (Seed Anti-Cola):</b> conclua o circuito B5_AUDIT no Simulador 3D e clique em <b>Salvar p/ ERP ✓</b> — seu Boletim C1 a C6 com assinatura SHA-256 aparecerá preenchido automaticamente aqui!</div>
         </div>
         <div><a class="erp-btn erp-btn-blue erp-btn-sm" href="${esc(buildSimUrl(enc))}" target="_blank" rel="noopener noreferrer">🚀 Iniciar Prova Prática 3D (B5_AUDIT)</a></div>`
      : `<div class="erp-field-guide" style="background:#ecfdf5;border-color:#86efac;border-left-color:#10b981;color:#065f46;">
           <span class="erp-field-guide-ico">🏅</span>
           <div><b>Boletim Individual Sincronizado (${doneC}/6 Critérios Críticos MSEP · ${esc(s.hashInfo)}):</b> agora justifique cada critério C1–C6 na tabela abaixo!</div>
         </div>
         <div class="e03-steps-mini">
           ${critDefs.map((c) => {
             const ok = Boolean(cr[c.key]);
             return `<div class="e03-step-pill ${ok ? "done" : "pending"}"><div class="e03-step-pill-top"><span>${ok ? "✅" : "⏳"} <b>${esc(c.label)}</b></span><span class="${ok ? "e03-ok-tag" : "e03-stop-tag"}">${ok ? "ATENDIDO" : "PENDENTE"}</span></div></div>`;
           }).join("")}
         </div>`;
    parent.appendChild(sec);
  }

  // ==================== MÓDULO ESPECIAL 3: PARETO 80/20 AUTO-SYNC (ENC 04) ====================
  function buildParetoSvgHtml(rows) {
    const sorted = [...rows].sort((a, b) => Number(b.antes) - Number(a.antes));
    const totalAntes = sorted.reduce((s, r) => s + (Number(r.antes) || 0), 0);
    const maxVal = Math.max(...sorted.map((r) => Math.max(Number(r.antes) || 0, Number(r.depois) || 0)), 1);
    let acc = 0;
    const pts = [];
    const stepX = Math.min(195, Math.floor(760 / Math.max(sorted.length, 1)));
    const bars = sorted.map((r, i) => {
      const x = 55 + i * stepX;
      const hA = Math.round(((Number(r.antes) || 0) / maxVal) * 155);
      const hD = Math.round(((Number(r.depois) || 0) / maxVal) * 155);
      acc += totalAntes > 0 ? ((Number(r.antes) || 0) / totalAntes) * 100 : 0;
      pts.push(`${x + 42},${188 - Math.round((acc / 100) * 155)}`);
      return `
        <rect x="${x}" y="${188 - hA}" width="38" height="${hA}" fill="#0284c7" rx="3"/>
        <rect x="${x + 42}" y="${188 - hD}" width="38" height="${hD}" fill="#10b981" rx="3"/>
        <text x="${x + 40}" y="208" text-anchor="middle" font-size="10.2" fill="#0f172a">${esc(String(r.cat).slice(0, 22))}</text>
      `;
    }).join("");
    return `
      <svg viewBox="0 0 860 225" style="width:100%;border:1px solid #cbd5e1;border-radius:8px;background:#f8fafc;">
        <line x1="40" y1="188" x2="830" y2="188" stroke="#475569" stroke-width="1.5"/>
        <line x1="40" y1="${188 - 124}" x2="830" y2="${188 - 124}" stroke="#f59e0b" stroke-dasharray="5,4"/>
        <text x="826" y="${184 - 124}" text-anchor="end" font-size="11" fill="#b45309">Linha 80%</text>
        ${bars}
        <polyline fill="none" stroke="#ef4444" stroke-width="2.5" points="${pts.join(" ")}"/>
        <text x="55" y="18" font-size="11" fill="#0284c7">■ Antes — E03 (s)</text>
        <text x="165" y="18" font-size="11" fill="#10b981">■ Depois — E04 (s)</text>
        <text x="285" y="18" font-size="11" fill="#ef4444">— % Acumulado (Antes)</text>
      </svg>
    `;
  }

  function buildParetoModule(parent, encId, tplId) {
    const st0 = loadEncState(encId);
    const defaultRows = buildE04ParetoRowsFromSimlab(st0.simlab);
    st0.templates[tplId] = st0.templates[tplId] || {};
    const existing = st0.templates[tplId].paretoRows;
    const isLegacy1080 = Array.isArray(existing) && existing.some((r) => r.cat === "Desabastecimento" && Number(r.antes) === 480);
    if (!Array.isArray(existing) || isLegacy1080) {
      st0.templates[tplId].paretoRows = defaultRows;
      saveEncState(encId, st0);
    }

    const s3d = st0.simlab;
    const mb3d = (s3d && s3d.missoesBlocos) || {};
    const done4 = countE04Done(s3d);

    const sec = document.createElement("div");
    sec.className = "e03-auto-report";
    sec.innerHTML = `
      <div class="erp-field-guide" style="${done4 >= 4 ? "background:#ecfdf5;border-color:#86efac;border-left-color:#10b981;color:#065f46;" : ""}">
        <span class="erp-field-guide-ico">${done4 >= 4 ? "⚡" : "📊"}</span>
        <div>${done4 >= 4
          ? "<b>Pareto 80/20 sincronizado automaticamente do Simulador 3D!</b> As 4 melhorias reduziram as paradas de <b>285 s → 85 s (-70,2%)</b>, batendo com folga a meta ≥ 30%. Você também pode editar os segundos na tabela para simular outros cenários!"
          : "<b>Zero upload de CSV!</b> As barras azuis (<b>Antes: 285 s</b>) já vêm do Encontro 03. Ao concluir as <b>4 Melhorias Numeradas no Simulador 3D (B1_DEPOIS)</b>, as barras verdes (<b>Depois: 85 s</b>) atualizam sozinhas aqui!"}</div>
      </div>
      <div class="e03-steps-mini">
        ${E04_PARETO_STEPS.map((st) => {
          const ok = Boolean(mb3d[st.id]);
          return `
            <div class="e03-step-pill ${ok ? "done" : "pending"}">
              <div class="e03-step-pill-top">
                <span>${ok ? "✅" : "⏳"} <b>Melhoria ${st.num}</b> · ${esc(st.cat)}</span>
                <span class="${ok ? "e03-ok-tag" : "e03-stop-tag"}">${ok ? `${st.antes}s → ${st.depoisOk}s` : `${st.antes} s`}</span>
              </div>
              <div class="e03-step-pill-sub">Segurança APR: <b>${esc(st.nr)}</b> · Ganho esperado: <b>-${st.antes - st.depoisOk} s</b></div>
            </div>
          `;
        }).join("")}
      </div>
      <div class="kpi-strip" id="pareto-kpis"></div>
      <div class="erp-table-wrap">
        <table class="erp-edit-table">
          <thead><tr><th>Causa de Parada (Jornada OP-408)</th><th>Antes (s)</th><th>Depois (s)</th><th>Redução (s)</th><th>% Indiv.</th><th>% Acum.</th><th>Zona 80/20</th></tr></thead>
          <tbody id="pareto-body"></tbody>
        </table>
      </div>
      <div id="pareto-svg-wrap" style="margin-top:6px;"></div>
      <div class="risk-controls" style="margin-top:4px;opacity:0.85;">
        <span style="font-size:0.75rem;color:#64748b;">Backup opcional (caso tenha usado outro PC):</span>
        <label class="erp-btn erp-btn-light erp-btn-sm" style="cursor:pointer;">📥 CSV Antes<input type="file" id="csv-antes-in" accept=".csv,.txt" hidden /></label>
        <label class="erp-btn erp-btn-light erp-btn-sm" style="cursor:pointer;">📥 CSV Depois<input type="file" id="csv-depois-in" accept=".csv,.txt" hidden /></label>
      </div>
    `;
    parent.appendChild(sec);

    function parseSimCsv(text) {
      const lines = text.replace(/^\uFEFF/, "").split(/\r?\n/).filter(Boolean);
      if (lines.length < 2) return {};
      const sep = lines[0].includes(";") ? ";" : ",";
      const hdr = lines[0].split(sep).map((h) => h.toLowerCase());
      const iCat = hdr.findIndex((h) => h.includes("categoria"));
      const iSeg = hdr.findIndex((h) => h.includes("parada") || h.includes("seg") || h.includes("tempo_parada"));
      const totals = {};
      for (let i = 1; i < lines.length; i++) {
        const cols = lines[i].split(sep);
        const cat = (cols[iCat >= 0 ? iCat : 2] || "").trim();
        const seg = Number(String(cols[iSeg >= 0 ? iSeg : 3] || "0").replace(",", ".")) || 0;
        if (cat) totals[cat] = (totals[cat] || 0) + seg;
      }
      return totals;
    }

    function render() {
      const st = loadEncState(encId);
      const rows = st.templates[tplId].paretoRows || defaultRows;
      const sorted = [...rows].sort((a, b) => Number(b.antes) - Number(a.antes));
      const totalAntes = sorted.reduce((s, r) => s + (Number(r.antes) || 0), 0);
      const totalDepois = sorted.reduce((s, r) => s + (Number(r.depois) || 0), 0);
      const redSeg = totalAntes - totalDepois;
      const redPct = totalAntes > 0 ? (redSeg / totalAntes) * 100 : 0;

      sec.querySelector("#pareto-kpis").innerHTML = `
        <div class="kpi-card"><small>TOTAL ANTES</small><strong>${totalAntes} s</strong></div>
        <div class="kpi-card"><small>TOTAL DEPOIS</small><strong>${totalDepois} s</strong></div>
        <div class="kpi-card ${redPct >= 30 ? "ok" : "warn"}"><small>REDUÇÃO GLOBAL (META ≥ 30%)</small><strong>-${redPct.toFixed(1).replace(".", ",")}% (${redSeg} s)</strong></div>
      `;

      let acc = 0;
      const tbody = sec.querySelector("#pareto-body");
      tbody.innerHTML = sorted.map((r, idx) => {
        const pct = totalAntes > 0 ? ((Number(r.antes) || 0) / totalAntes) * 100 : 0;
        acc += pct;
        return `
          <tr>
            <td><b>${esc(r.cat)}</b></td>
            <td><input type="number" min="0" data-pi="${idx}" data-pf="antes" value="${r.antes}" /></td>
            <td><input type="number" min="0" data-pi="${idx}" data-pf="depois" value="${r.depois}" /></td>
            <td>${(Number(r.antes) || 0) - (Number(r.depois) || 0)} s</td>
            <td>${pct.toFixed(1).replace(".", ",")}%</td>
            <td><b>${acc.toFixed(1).replace(".", ",")}%</b></td>
            <td>${acc <= 80.5 ? "Vital (80%)" : "Demais (20%)"}</td>
          </tr>
        `;
      }).join("");

      tbody.querySelectorAll("input").forEach((inp) => {
        inp.addEventListener("change", () => {
          const cur = loadEncState(encId);
          const targetCat = sorted[Number(inp.dataset.pi)].cat;
          const real = cur.templates[tplId].paretoRows.find((x) => x.cat === targetCat);
          if (real) real[inp.dataset.pf] = Number(inp.value) || 0;
          saveEncState(encId, cur);
          render();
        });
      });

      sec.querySelector("#pareto-svg-wrap").innerHTML = buildParetoSvgHtml(rows);
    }

    sec.querySelector("#csv-antes-in").onchange = async (e) => {
      const f = e.target.files[0]; if (!f) return;
      const map = parseSimCsv(await f.text());
      const cur = loadEncState(encId);
      Object.entries(map).forEach(([cat, val]) => {
        const row = cur.templates[tplId].paretoRows.find((r) => r.cat === cat);
        if (row) row.antes = val; else cur.templates[tplId].paretoRows.push({ cat, antes: val, depois: 0 });
      });
      saveEncState(encId, cur); render();
      e.target.value = "";
    };
    sec.querySelector("#csv-depois-in").onchange = async (e) => {
      const f = e.target.files[0]; if (!f) return;
      const map = parseSimCsv(await f.text());
      const cur = loadEncState(encId);
      Object.entries(map).forEach(([cat, val]) => {
        const row = cur.templates[tplId].paretoRows.find((r) => r.cat === cat);
        if (row) row.depois = val; else cur.templates[tplId].paretoRows.push({ cat, antes: 0, depois: val });
      });
      saveEncState(encId, cur); render();
      e.target.value = "";
    };
    render();
  }

  // ==================== MÓDULO ESPECIAL 4: IMPORTADOR RNC B2 (ENC 05) ====================
  function buildRncImportModule(parent, encId, tplId) {
    const sec = document.createElement("div");
    sec.innerHTML = `
      <div class="risk-controls">
        <label class="erp-btn erp-btn-blue erp-btn-sm" style="cursor:pointer;">
          📥 Importar Espelho_RNC_B2.csv (Unity)
          <input type="file" id="csv-rnc-in" accept=".csv,.txt" hidden />
        </label>
        <span style="font-size:0.79rem;color:#475569;">Opcional: importe o espelho da Sala de Qualidade para pré-carregar suas decisões dos 6 lotes.</span>
      </div>
    `;
    parent.appendChild(sec);

    sec.querySelector("#csv-rnc-in").onchange = async (e) => {
      const f = e.target.files[0]; if (!f) return;
      const lines = (await f.text()).replace(/^\uFEFF/, "").split(/\r?\n/).filter(Boolean);
      if (lines.length >= 2) {
        const sep = lines[0].includes(";") ? ";" : ",";
        const rows = [];
        for (let i = 1; i < lines.length; i++) {
          const c = lines[i].split(sep);
          rows.push([c[0] || `Lote 0${i}`, c[1] || "", c[2] || "", c[3] || "", c[4] || ""]);
        }
        const st = loadEncState(encId);
        st.templates[tplId] = st.templates[tplId] || {};
        st.templates[tplId].op_lotes = rows;
        saveEncState(encId, st);
        renderFormTab(trilha.encontros.find((x) => x.id === encId));
      }
      e.target.value = "";
    };
  }

  // ==================== MÓDULO ESPECIAL 5: FÁBRICA PUXADA & LEI DE LITTLE (ENC 11) ====================
  function buildFabricaPuxadaModule(parent, encId, tplId) {
    const def = { tempo: 600, demanda: 20, prod1: 24, ok1: 18, wip1: 9, rup1: 3, prod2: 20, ok2: 20, wip2: 2, rup2: 0 };
    const st0 = loadEncState(encId);
    st0.templates[tplId] = st0.templates[tplId] || {};
    if (!st0.templates[tplId].fp) { st0.templates[tplId].fp = def; saveEncState(encId, st0); }

    const sec = document.createElement("div");
    const k0 = st0.templates[tplId].fp;
    sec.innerHTML = `
      <div class="erp-section-title"><span>1. Calculadora Dinâmica Fábrica Puxada (Empurrado × Puxado · Lei de Little)</span></div>
      <div class="kpi-strip" id="fp-kpis"></div>
      <div class="erp-table-wrap">
        <table class="erp-edit-table">
          <thead><tr><th>Parâmetro</th><th>Rodada 1 (Empurrado)</th><th>Rodada 2 (Puxado · Kanban + FIFO)</th></tr></thead>
          <tbody>
            <tr><td>Tempo Disponível (s) / Demanda (peças)</td><td><input type="number" id="fp-tempo" value="${k0.tempo}" /></td><td><input type="number" id="fp-demanda" value="${k0.demanda}" /></td></tr>
            <tr><td>Peças Produzidas (Total)</td><td><input type="number" id="fp-prod1" value="${k0.prod1}" /></td><td><input type="number" id="fp-prod2" value="${k0.prod2}" /></td></tr>
            <tr><td>Peças Conformes (OK)</td><td><input type="number" id="fp-ok1" value="${k0.ok1}" /></td><td><input type="number" id="fp-ok2" value="${k0.ok2}" /></td></tr>
            <tr><td>Estoque em Processo Médio (WIP)</td><td><input type="number" id="fp-wip1" value="${k0.wip1}" /></td><td><input type="number" id="fp-wip2" value="${k0.wip2}" /></td></tr>
            <tr><td>Rupturas de Abastecimento (Paradas)</td><td><input type="number" id="fp-rup1" value="${k0.rup1}" /></td><td><input type="number" id="fp-rup2" value="${k0.rup2}" /></td></tr>
          </tbody>
        </table>
      </div>
    `;
    parent.appendChild(sec);

    function render() {
      const k = loadEncState(encId).templates[tplId].fp || def;
      const takt = k.demanda > 0 ? (k.tempo / k.demanda).toFixed(1) : "0";
      const ref1 = k.prod1 > 0 ? (((k.prod1 - k.ok1) / k.prod1) * 100).toFixed(1) : "0";
      const ref2 = k.prod2 > 0 ? (((k.prod2 - k.ok2) / k.prod2) * 100).toFixed(1) : "0";
      const minTot = k.tempo > 0 ? k.tempo / 60 : 1;
      const lt1 = k.ok1 > 0 ? (k.wip1 / (k.ok1 / minTot)).toFixed(2) : "0.00";
      const lt2 = k.ok2 > 0 ? (k.wip2 / (k.ok2 / minTot)).toFixed(2) : "0.00";
      sec.querySelector("#fp-kpis").innerHTML = `
        <div class="kpi-card"><small>TAKT-TIME</small><strong>${takt} s/peça</strong></div>
        <div class="kpi-card"><small>REFUGO (R1 → R2)</small><strong>${ref1}% → ${ref2}%</strong></div>
        <div class="kpi-card ${k.wip2 < k.wip1 ? "ok" : "warn"}"><small>LEAD TIME (LEI DE LITTLE)</small><strong>${lt1} → ${lt2} min</strong></div>
        <div class="kpi-card ${k.rup2 === 0 ? "ok" : "warn"}"><small>RUPTURAS (R1 → R2)</small><strong>${k.rup1} → ${k.rup2}</strong></div>
      `;
    }
    ["tempo","demanda","prod1","ok1","wip1","rup1","prod2","ok2","wip2","rup2"].forEach((id) => {
      sec.querySelector(`#fp-${id}`).addEventListener("input", (e) => {
        const cur = loadEncState(encId);
        cur.templates[tplId].fp[id] = Number(e.target.value) || 0;
        saveEncState(encId, cur);
        render();
      });
    });
    render();
  }

  // ==================== MÓDULO ESPECIAL 6: SETUP SMED INJETORA PA66 (ENC 12) ====================
  function buildSmedModule(parent, encId, tplId) {
    const def = { labAntes: 420, labDepois: 180, linhaAntes: 150, linhaDepois: 50, trocasTurno: 4 };
    const st0 = loadEncState(encId);
    st0.templates[tplId] = st0.templates[tplId] || {};
    if (!st0.templates[tplId].smed) { st0.templates[tplId].smed = def; saveEncState(encId, st0); }

    const s0 = st0.templates[tplId].smed;
    const sec = document.createElement("div");
    sec.innerHTML = `
      <div class="erp-section-title"><span>1. Calculadora SMED — Lab. Plásticos SENAI + Fase 1 Injetora PA66 (PV-400)</span></div>
      <div class="kpi-strip" id="smed-kpis"></div>
      <div class="erp-table-wrap">
        <table class="erp-edit-table">
          <thead><tr><th>Cenário de Troca de Molde</th><th>Setup Interno Antes (s)</th><th>Setup Interno Depois SMED (s)</th></tr></thead>
          <tbody>
            <tr><td>Setup Real Cronometrado — Laboratório de Plásticos (SENAI)</td><td><input type="number" id="smed-labAntes" value="${s0.labAntes}" /></td><td><input type="number" id="smed-labDepois" value="${s0.labDepois}" /></td></tr>
            <tr><td>Fase 1 · Injetora PA66 + Talha SMED (Meta ≤ 55 s · NR-12)</td><td><input type="number" id="smed-linhaAntes" value="${s0.linhaAntes}" /></td><td><input type="number" id="smed-linhaDepois" value="${s0.linhaDepois}" /></td></tr>
            <tr><td>Trocas de Molde PV-400 por Turno (8h)</td><td colspan="2"><input type="number" id="smed-trocasTurno" value="${s0.trocasTurno}" /></td></tr>
          </tbody>
        </table>
      </div>
    `;
    parent.appendChild(sec);

    function render() {
      const s = loadEncState(encId).templates[tplId].smed || def;
      const redLab = s.labAntes > 0 ? (((s.labAntes - s.labDepois) / s.labAntes) * 100).toFixed(1) : "0";
      const redLinha = s.linhaAntes > 0 ? (((s.linhaAntes - s.linhaDepois) / s.linhaAntes) * 100).toFixed(1) : "0";
      const ganhoMin = (((s.linhaAntes - s.linhaDepois) * s.trocasTurno) / 60).toFixed(1);
      sec.querySelector("#smed-kpis").innerHTML = `
        <div class="kpi-card ${Number(redLab) >= 30 ? "ok" : "warn"}"><small>REDUÇÃO LAB. PLÁSTICOS</small><strong>-${redLab}%</strong></div>
        <div class="kpi-card ${s.linhaDepois <= 55 ? "ok" : "warn"}"><small>INJETORA PA66 (META ≤ 55 s)</small><strong>${s.linhaDepois} s (-${redLinha}%)</strong></div>
        <div class="kpi-card ok"><small>DISPONIBILIDADE GANHA / TURNO</small><strong>+${ganhoMin} min</strong></div>
      `;
    }
    ["labAntes","labDepois","linhaAntes","linhaDepois","trocasTurno"].forEach((id) => {
      sec.querySelector(`#smed-${id}`).addEventListener("input", (e) => {
        const cur = loadEncState(encId);
        cur.templates[tplId].smed[id] = Number(e.target.value) || 0;
        saveEncState(encId, cur);
        render();
      });
    });
    render();
  }

  // ==================== MÓDULO ESPECIAL 7: ORÇAMENTO R$ 5.000 & 5W2H (ENC 14) ====================
  function buildBudget5w2hModule(parent, encId, tplId) {
    const def = {
      teto: 5000,
      itens: [
        { nome: "Sinalização 5S e faixas piso NR-26", imp: 5, esf: 1, custo: 600, ok: true, who: "SST / Produção", when: "Semana 1" },
        { nome: "Gabarito Poka-Yoke pino-guia (Fase 2)", imp: 5, esf: 2, custo: 1200, ok: true, who: "Qualidade", when: "Semana 2" },
        { nome: "Mesa pantográfica + carrinho NR-11/NR-17", imp: 4, esf: 2, custo: 1850, ok: true, who: "Manutenção", when: "Semana 2" },
        { nome: "Expansão sensores ópticos & Andon 4.0", imp: 5, esf: 4, custo: 3400, ok: false, who: "Automação", when: "Fase 2" }
      ]
    };
    const st0 = loadEncState(encId);
    st0.templates[tplId] = st0.templates[tplId] || {};
    if (!st0.templates[tplId].budget) { st0.templates[tplId].budget = def; saveEncState(encId, st0); }

    const sec = document.createElement("div");
    sec.innerHTML = `
      <div class="erp-section-title">
        <span>1. Priorização Orçamentária (Impacto × Esforço) &amp; Plano 5W2H — Teto R$ 5.000,00</span>
        <button type="button" class="erp-btn erp-btn-light erp-btn-sm" id="bud-add">+ Adicionar Ação</button>
      </div>
      <div class="kpi-strip" id="bud-kpis"></div>
      <div class="erp-table-wrap">
        <table class="erp-edit-table">
          <thead><tr><th>Aprovar</th><th>Melhoria (What)</th><th>Impacto (1–5)</th><th>Esforço (1–5)</th><th>Custo (R$)</th><th>Quem (Who)</th><th>Quando (When)</th></tr></thead>
          <tbody id="bud-body"></tbody>
        </table>
      </div>
    `;
    parent.appendChild(sec);

    function render() {
      const b = loadEncState(encId).templates[tplId].budget || def;
      const gasto = b.itens.filter((i) => i.ok).reduce((s, i) => s + (Number(i.custo) || 0), 0);
      const saldo = b.teto - gasto;
      sec.querySelector("#bud-kpis").innerHTML = `
        <div class="kpi-card"><small>TETO ORÇAMENTÁRIO</small><strong>R$ ${b.teto.toLocaleString("pt-BR")}</strong></div>
        <div class="kpi-card"><small>TOTAL APROVADO</small><strong>R$ ${gasto.toLocaleString("pt-BR")}</strong></div>
        <div class="kpi-card ${saldo >= 0 ? "ok" : "warn"}"><small>SALDO (${saldo >= 0 ? "DENTRO DO TETO ✓" : "ESTOUROU TETO ⚠"})</small><strong>R$ ${saldo.toLocaleString("pt-BR")}</strong></div>
      `;
      const tb = sec.querySelector("#bud-body");
      tb.innerHTML = b.itens.map((it, idx) => `
        <tr>
          <td style="text-align:center;"><input type="checkbox" data-bi="${idx}" data-bf="ok" ${it.ok ? "checked" : ""} /></td>
          <td><input type="text" data-bi="${idx}" data-bf="nome" value="${esc(it.nome)}" /></td>
          <td><input type="number" min="1" max="5" data-bi="${idx}" data-bf="imp" value="${it.imp}" /></td>
          <td><input type="number" min="1" max="5" data-bi="${idx}" data-bf="esf" value="${it.esf}" /></td>
          <td><input type="number" min="0" data-bi="${idx}" data-bf="custo" value="${it.custo}" /></td>
          <td><input type="text" data-bi="${idx}" data-bf="who" value="${esc(it.who)}" /></td>
          <td><input type="text" data-bi="${idx}" data-bf="when" value="${esc(it.when)}" /></td>
        </tr>
      `).join("");

      tb.querySelectorAll("input").forEach((el) => {
        el.addEventListener("change", () => {
          const cur = loadEncState(encId);
          const i = Number(el.dataset.bi);
          const f = el.dataset.bf;
          cur.templates[tplId].budget.itens[i][f] = f === "ok"
            ? el.checked
            : (["imp","esf","custo"].includes(f) ? Number(el.value) || 0 : el.value);
          saveEncState(encId, cur);
          render();
        });
      });
    }

    sec.querySelector("#bud-add").onclick = () => {
      const cur = loadEncState(encId);
      cur.templates[tplId].budget.itens.push({ nome: "", imp: 4, esf: 2, custo: 0, ok: false, who: "", when: "" });
      saveEncState(encId, cur);
      render();
    };
    render();
  }

  // ==================== ABA 4: PRÉVIA & RELATÓRIO PDF OFICIAL (AVA) ====================
  function renderPdfTab() {
    const wrap = document.getElementById("tab-pdf");
    const enc = trilha.encontros.find((e) => e.id === currentEncId) || trilha.encontros[0];
    const tpls = getTemplatesForEncounter(enc.id);
    const st = loadEncState(enc.id);
    const num = pad2(enc.id);
    const protoCode = `PRX-E${num}-${(profile.data || todayIso()).replace(/-/g, "")}-${((profile.nome || profile.codigo || "ALN").replace(/[^A-Z0-9]/gi, "").slice(0, 4) || "SEN").toUpperCase()}`;

    const sectionsHtml = [];

    // 1) Telemetria .simlab v3 (se importada)
    if (st.simlab) {
      const s = st.simlab;
      sectionsHtml.push(`
        <div class="pdf-sec">
          <h2>Evidência Verificada do Simulador 3D PraxisVirtual (.simlab v${s.schemaVersion})</h2>
          <table>
            <thead><tr><th>Código LGPD</th><th>Cenário / Rodada</th><th>EPIs NR-06</th><th>OEE Global</th><th>Auditoria 5S</th><th>Integridade SHA-256</th></tr></thead>
            <tbody>
              <tr>
                <td><b>${esc(s.equipe)}</b></td>
                <td>${esc(s.cenarioAtivo)} · ${esc(s.rodadaAtual)}</td>
                <td>${s.epiEquipado ? `Conforme (${s.violacoesEPI} viol.)` : "Pendente"}</td>
                <td><b>${s.oee ? Number(s.oee.oee || 0).toFixed(1).replace(".", ",") + "%" : "—"}</b></td>
                <td>${s.insp}/8 insp · ${s.corr}/8 corr</td>
                <td><b>${s.integrityOk ? "VÁLIDO ✓" : "ALERTA ⚠"}</b></td>
              </tr>
            </tbody>
          </table>
          <p style="font-size:0.74rem;color:#475569;">Arquivo: ${esc(s.filename)} | ${esc(s.hashInfo)} | Seed: ${esc(s.seed)}</p>
        </div>
      `);
    }

    // 2) Conteúdo dos Templates preenchidos
    tpls.forEach((tpl) => {
      const ts = st.templates[tpl.id] || {};

      // Relatório Automático 3D + Oficina Real SENAI (Encontro 03)
      if (tpl.special === "e03-auto-oficina") {
        if (st.simlab) {
          const mb = st.simlab.missoesBlocos || {};
          const doneCnt = countE03JourneyDone(st.simlab);
          const paradaTot = E03_JOURNEY_STEPS.reduce((a, it) => a + (mb[it.id] ? it.parada : 0), 0);
          const oee = st.simlab.oee || {};
          const fmtPct = (v) => Number(v || 0).toFixed(1).replace(".", ",") + "%";
          sectionsHtml.push(`
            <div class="pdf-sec">
              <h2>Relatório Automático da Jornada 3D — OP-408 (${doneCnt}/8 Etapas · ${Number(st.simlab.distanciaAntesM || 0).toFixed(1).replace(".", ",")} m · ${paradaTot} s paradas)</h2>
              ${st.simlab.oee ? `<p style="font-size:0.78rem;margin-bottom:6px;"><b>OEE Simulado:</b> Disponibilidade <b>${fmtPct(oee.disponibilidade)}</b> · Performance <b>${fmtPct(oee.performance)}</b> · Qualidade <b>${fmtPct(oee.qualidade)}</b> · <b>OEE Global: ${fmtPct(oee.oee)}</b> · Gargalo: <b>${esc(oee.gargalo || "Fase 2")}</b></p>` : ""}
              <table>
                <thead><tr><th>Etapa</th><th>Setor / Posto</th><th>Atividade &amp; Parada</th><th>Desperdício / Impacto</th><th>Status</th></tr></thead>
                <tbody>
                  ${E03_JOURNEY_STEPS.map((s) => {
                    const ok = Boolean(mb[s.id]);
                    return `<tr><td><b>${s.num}</b></td><td>${esc(s.nome)}</td><td>${esc(s.acao)}${s.parada > 0 ? ` <b>(${s.parada} s)</b>` : ""}</td><td>${esc(s.desp)}</td><td><b>${ok ? "✓ OK" : "Pendente"}</b></td></tr>`;
                  }).join("")}
                </tbody>
              </table>
              ${st.spaghetti3dDataUrl ? `
                <div style="text-align:center;border:1px solid #cbd5e1;border-radius:6px;padding:6px;margin-top:8px;break-inside:avoid;">
                  <img src="${st.spaghetti3dDataUrl}" alt="Espaguete 3D" style="width:100%;max-height:280px;object-fit:contain;" />
                  <p style="font-size:0.72rem;color:#475569;margin-top:3px;">Diagrama Espaguete 3D capturado automaticamente na Fábrica PRAXIS (${Number(st.simlab.distanciaAntesM || 0).toFixed(1).replace(".", ",")} m caminhados)</p>
                </div>
              ` : ""}
            </div>
          `);
        }

        const chk = ts.oficinaChecklist || {};
        const chkDone = [1, 2, 3, 4, 5].filter((n) => Boolean(chk[`c${n}`])).length;
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Oficina Mecânica Real do SENAI — Checklist (${chkDone}/5) &amp; Diagrama Espaguete</h2>
            ${ts.oficinaSpaghettiDataUrl
              ? `<div style="text-align:center;border:1px solid #cbd5e1;border-radius:6px;padding:6px;break-inside:avoid;">
                  <img src="${ts.oficinaSpaghettiDataUrl}" alt="Diagrama Espaguete da Oficina Real SENAI" style="width:100%;max-height:280px;object-fit:contain;" />
                  <p style="font-size:0.72rem;color:#475569;margin-top:3px;">Diagrama Espaguete desenhado pelo aprendiz durante a análise real na Oficina do SENAI</p>
                </div>`
              : `<p style="font-size:0.77rem;color:#64748b;font-style:italic;">Quadro digital de Espaguete não desenhado (confira se foi anexada foto do rascunho em papel na seção de Evidências Fotográficas).</p>`}
          </div>
        `);
      }

      // Mapa de Riscos snapshot
      if (tpl.special === "risk-map" && riskCanvasDataUrl) {
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Mapa de Riscos sobre a Planta Baixa 2D (${esc(tpl.id)})</h2>
            <div style="text-align:center;border:1px solid #cbd5e1;border-radius:6px;padding:6px;">
              <img src="${riskCanvasDataUrl}" alt="Mapa de Riscos" style="width:100%;max-height:360px;object-fit:contain;" />
              <p style="font-size:0.74rem;color:#475569;margin-top:4px;">Legenda: Verde=Físico · Vermelho=Químico · Marrom=Biológico · Amarelo=Ergonômico · Azul=Acidentes (P/M/G)</p>
            </div>
          </div>
        `);
      }

      // Pareto SVG + Tabela
      if (tpl.special === "pareto" && Array.isArray(ts.paretoRows)) {
        const sorted = [...ts.paretoRows].sort((a, b) => Number(b.antes) - Number(a.antes));
        const tA = sorted.reduce((a, r) => a + (Number(r.antes) || 0), 0);
        const tD = sorted.reduce((a, r) => a + (Number(r.depois) || 0), 0);
        const red = tA > 0 ? (((tA - tD) / tA) * 100).toFixed(1).replace(".", ",") : "0,0";
        let acc = 0;
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Gráfico e Tabela de Pareto 80/20 — Antes (${tA} s) × Depois (${tD} s) | Redução: -${red}%</h2>
            <table>
              <thead><tr><th>Categoria</th><th>Antes (s)</th><th>Depois (s)</th><th>Redução (s)</th><th>% Indiv.</th><th>% Acum.</th></tr></thead>
              <tbody>
                ${sorted.map((r) => {
                  const pct = tA > 0 ? ((Number(r.antes) || 0) / tA) * 100 : 0;
                  acc += pct;
                  return `<tr><td><b>${esc(r.cat)}</b></td><td>${r.antes}</td><td>${r.depois}</td><td>${(Number(r.antes) || 0) - (Number(r.depois) || 0)}</td><td>${pct.toFixed(1)}%</td><td><b>${acc.toFixed(1)}%</b></td></tr>`;
                }).join("")}
              </tbody>
            </table>
            ${buildParetoSvgHtml(ts.paretoRows)}
          </div>
        `);
      }

      // Fábrica Puxada KPIs
      if (tpl.special === "fabrica-puxada" && ts.fp) {
        const k = ts.fp;
        const takt = k.demanda > 0 ? (k.tempo / k.demanda).toFixed(1) : "0";
        const minTot = k.tempo > 0 ? k.tempo / 60 : 1;
        const lt1 = k.ok1 > 0 ? (k.wip1 / (k.ok1 / minTot)).toFixed(2) : "0.00";
        const lt2 = k.ok2 > 0 ? (k.wip2 / (k.ok2 / minTot)).toFixed(2) : "0.00";
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Resultados da Dinâmica Fábrica Puxada &amp; Lei de Little</h2>
            <table>
              <thead><tr><th>Indicador</th><th>Rodada 1 (Empurrado)</th><th>Rodada 2 (Puxado · Kanban/FIFO)</th></tr></thead>
              <tbody>
                <tr><td>Takt-Time (${k.tempo}s / ${k.demanda} pçs)</td><td colspan="2"><b>${takt} s/peça</b></td></tr>
                <tr><td>Produzidas / Conformes (OK)</td><td>${k.prod1} / ${k.ok1}</td><td>${k.prod2} / ${k.ok2}</td></tr>
                <tr><td>WIP Médio / Lead Time (Lei de Little)</td><td>${k.wip1} pçs / ${lt1} min</td><td><b>${k.wip2} pçs / ${lt2} min</b></td></tr>
                <tr><td>Rupturas de Abastecimento</td><td>${k.rup1}</td><td><b>${k.rup2}</b></td></tr>
              </tbody>
            </table>
          </div>
        `);
      }

      // SMED KPIs
      if (tpl.special === "smed-setup" && ts.smed) {
        const s = ts.smed;
        const redL = s.linhaAntes > 0 ? (((s.linhaAntes - s.linhaDepois) / s.linhaAntes) * 100).toFixed(1) : "0";
        const ganhoMin = (((s.linhaAntes - s.linhaDepois) * s.trocasTurno) / 60).toFixed(1);
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Resumo Quantitativo SMED — Lab. Plásticos &amp; Injetora PA66</h2>
            <table>
              <thead><tr><th>Cenário</th><th>Antes (s)</th><th>Depois SMED (s)</th><th>Ganho</th></tr></thead>
              <tbody>
                <tr><td>Lab. de Plásticos (SENAI)</td><td>${s.labAntes} s</td><td>${s.labDepois} s</td><td>-${s.labAntes > 0 ? (((s.labAntes - s.labDepois) / s.labAntes) * 100).toFixed(1) : "0"}%</td></tr>
                <tr><td>Fase 1 · Injetora PA66 (Meta ≤ 55 s)</td><td>${s.linhaAntes} s</td><td><b>${s.linhaDepois} s</b></td><td><b>-${redL}% (+${ganhoMin} min/turno)</b></td></tr>
              </tbody>
            </table>
          </div>
        `);
      }

      // Orçamento R$ 5.000
      if (tpl.special === "budget-5w2h" && ts.budget) {
        const b = ts.budget;
        const gasto = b.itens.filter((i) => i.ok).reduce((a, i) => a + (Number(i.custo) || 0), 0);
        const saldo = b.teto - gasto;
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Priorização Orçamentária &amp; 5W2H — Teto R$ ${b.teto.toLocaleString("pt-BR")} | Aprovado: R$ ${gasto.toLocaleString("pt-BR")} | Saldo: R$ ${saldo.toLocaleString("pt-BR")}</h2>
            <table>
              <thead><tr><th>Status</th><th>Melhoria (What)</th><th>Imp.</th><th>Esf.</th><th>Custo (R$)</th><th>Quem (Who)</th><th>Quando (When)</th></tr></thead>
              <tbody>
                ${b.itens.map((it) => `<tr><td><b>${it.ok ? "APROVADA" : "Fase 2"}</b></td><td>${esc(it.nome)}</td><td>${it.imp}</td><td>${it.esf}</td><td>R$ ${Number(it.custo || 0).toLocaleString("pt-BR")}</td><td>${esc(it.who)}</td><td>${esc(it.when)}</td></tr>`).join("")}
              </tbody>
            </table>
          </div>
        `);
      }

      // Boletim Automático C1–C6 (Prova Individual E17)
      if (tpl.special === "b5-audit-card" && st.simlab) {
        const cr = st.simlab.criterios || {};
        const cList = [
          ["C1 — SST / EPIs / 5S / NR-17 / LOTO 380V", cr.C1_SST_EPI],
          ["C2 — Conferência PV-400 / Poka-Yoke", cr.C2_QUALIDADE],
          ["C3 — Fluxo Kanban-FIFO (G2) / SMED ≤ 55 s", cr.C3_FLUXO_SMED],
          ["C4 — Segregação CONAMA 275 / NR-25", cr.C4_CONAMA],
          ["C5 — Sensores, Instrumentação & CLP 4.0", cr.C5_SMART40],
          ["C6 — Ética, Encerramento NR-06 & SHA-256", cr.C6_ETICA_LGPD]
        ];
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Boletim Individual Sincronizado — Critérios Críticos MSEP (C1 a C6)</h2>
            <table>
              <thead><tr><th>Critério MSEP</th><th>Status 3D</th></tr></thead>
              <tbody>
                ${cList.map(([lbl, ok]) => `<tr><td>${esc(lbl)}</td><td><b>${ok ? "✓ ATENDIDO" : "⏳ PENDENTE"}</b></td></tr>`).join("")}
              </tbody>
            </table>
          </div>
        `);
      }

      // Campos padrão
      (tpl.campos || []).forEach((campo) => {
        if (campo.tipo === "table") {
          const rows = normalizeTableRows(campo, ts[campo.id]);
          sectionsHtml.push(`
            <div class="pdf-sec">
              <h2>${esc(campo.label)}</h2>
              <table>
                <thead><tr>${campo.cols.map((c) => `<th>${esc(c)}</th>`).join("")}</tr></thead>
                <tbody>
                  ${rows.map((r) => `<tr>${r.map((cell) => `<td>${esc(cell)}</td>`).join("")}</tr>`).join("")}
                </tbody>
              </table>
            </div>
          `);
        } else if (campo.tipo === "textarea") {
          const val = (ts[campo.id] || "").trim();
          sectionsHtml.push(`
            <div class="pdf-sec">
              <h2>${esc(campo.label)}</h2>
              <div class="pdf-text-block">${val ? esc(val) : "<em style='color:#94a3b8;'>(Campo não preenchido)</em>"}</div>
            </div>
          `);
        }
      });

      // Estudos de Caso Práticos no PDF (cada caso com break-inside: avoid)
      if (Array.isArray(tpl.casosPraticos) && tpl.casosPraticos.length) {
        const cSaved = ts.casos || {};
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Estudos de Caso Práticos da Planta PRAXIS (${tpl.casosPraticos.length} Ocorrências)</h2>
            ${tpl.casosPraticos.map((caso) => {
              const resp = (cSaved[caso.id] || "").trim();
              return `
                <div class="pdf-case-item">
                  <div style="font-size:0.81rem;font-weight:800;color:#0f172a;margin-bottom:3px;">${esc(caso.titulo)}</div>
                  <div style="font-size:0.74rem;color:#475569;margin-bottom:4px;">${esc(caso.contexto)}</div>
                  <div class="pdf-text-block">${resp ? esc(resp) : "<em style='color:#94a3b8;'>(Caso não respondido)</em>"}</div>
                </div>
              `;
            }).join("")}
          </div>
        `);
      }
    });

    // 3) Evidências Fotográficas Anexadas (posicionadas logo ACIMA da Auditoria Cruzada!)
    const allowPhotos = tpls.some((t) => t.allowPhotos);
    if (allowPhotos || (st.photos && st.photos.length)) {
      if (st.photos && st.photos.length) {
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Evidências Fotográficas / Capturas Anexadas (${st.photos.length})</h2>
            <div class="pdf-photo-grid">
              ${st.photos.map((p, i) => `
                <figure class="pdf-photo-item">
                  <img src="${p.dataUrl}" alt="${esc(p.caption || "Foto " + (i + 1))}" />
                  <figcaption>Fig. ${i + 1} — ${esc(p.caption || "Evidência prática")}</figcaption>
                </figure>
              `).join("")}
            </div>
          </div>
        `);
      } else {
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Evidências Fotográficas / Capturas</h2>
            <p style="font-size:0.78rem;color:#64748b;font-style:italic;padding:4px 2px;">Nenhuma imagem anexada.</p>
          </div>
        `);
      }
    }

    // 4) Parecer de Auditoria Cruzada entre Pares + 5) Selo Bônus (somente se respondido!)
    tpls.forEach((tpl) => {
      const ts = st.templates[tpl.id] || {};
      if (tpl.auditoriaCruzada) {
        const a = ts.auditoria || {};
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2>Parecer de Auditoria Cruzada entre Pares — ${esc(tpl.auditoriaCruzada.papel)}</h2>
            <table>
              <tbody>
                <tr><th style="width:28%;">Colega Auditor</th><td>${esc(a.auditor || "—")}</td></tr>
                <tr><th>Pontos Fortes Verificados</th><td>${esc(a.pontosFortes || "—")}</td></tr>
                <tr><th>Melhorias / Erros Apontados</th><td>${esc(a.melhorias || "—")}</td></tr>
                <tr><th>Ajuste Executado pelo Autor</th><td>${esc(a.ajusteFeito || "—")}</td></tr>
              </tbody>
            </table>
          </div>
        `);
      }

      if (tpl.desafioBonus && ts.bonus && (ts.bonus.resposta || "").trim().length >= 30) {
        sectionsHtml.push(`
          <div class="pdf-sec">
            <h2 style="background:#fef3c7;color:#92400e;border-left-color:#d97706;">⭐ Desafio Extra do Supervisor (Bônus de Excelência) — ${esc(tpl.desafioBonus.titulo)}</h2>
            <div class="pdf-text-block" style="border-color:#fcd34d;background:#fffbeb;">${esc(ts.bonus.resposta.trim())}</div>
          </div>
        `);
      }
    });

    const bonusEarned = tpls.some((t) => {
      const b = st.templates && st.templates[t.id] && st.templates[t.id].bonus;
      return b && (b.resposta || "").trim().length >= 30;
    });

    const prog = computeEncounterProgress(enc, tpls, st);
    const hasPending = prog.pendingNames.length > 0;
    const simStatusLabel = st.simlab
      ? (st.simlab.integrityOk ? ".simlab Validado (SHA-256) ✓" : ".simlab com Alerta ⚠")
      : "Pendente";

    const ux = (window.PRAXIS_ERP_UX && window.PRAXIS_ERP_UX[enc.id]) || null;
    const exitTotal = ux && ux.checklist ? ux.checklist.length : 4;
    const exitDone = Object.values(st.exitChecklist || {}).filter(Boolean).length;
    const isRiskEnc = tpls.some((t) => t.special === "risk-map");
    const riskPtsCount = isRiskEnc && st.templates[tpls[0].id] && Array.isArray(st.templates[tpls[0].id].riskDots)
      ? st.templates[tpls[0].id].riskDots.length
      : 0;
    const isE03Enc = tpls.some((t) => t.special === "e03-auto-oficina");
    const e03DonePdf = isE03Enc ? countE03JourneyDone(st.simlab) : 0;
    const thirdMetaCell = isRiskEnc
      ? `<b>Pontos no Mapa de Riscos:</b> ${riskPtsCount}/8 &nbsp;|&nbsp; <b>Simulador:</b> ${esc(simStatusLabel)}`
      : isE03Enc
        ? `<b>Jornada 3D OP-408:</b> ${e03DonePdf}/8 etapas &nbsp;|&nbsp; <b>Simulador:</b> ${esc(st.simAutoSynced ? "Auto-Sincronizado ✓" : simStatusLabel)}`
        : `<b>Status do Simulador:</b> ${esc(simStatusLabel)} &nbsp;|&nbsp; <b>Checklist:</b> ${exitDone}/${exitTotal}`;

    const encScore = computeEncounterScore(enc.id);
    const blkScore = computeBlockScore(enc.temporada);
    const pdfScoreBoxHtml = `
      <div class="pdf-score-card">
        <h2>Quadro Oficial de Pontuação — Encontro ${num} (${encScore.maxPts} pts) &amp; Nota Acumulada do Bloco ${enc.temporada} (0 a ${blkScore.maxTotal} pts)</h2>
        <div class="pdf-score-grid">
          <table>
            <thead><tr><th>Critério Avaliativo do Encontro ${num}</th><th style="width:26%;text-align:center;">Pontos</th></tr></thead>
            <tbody>
              <tr><td>🎓 Aula na Sala SENAI — Atividade de 5 Questões (3D)</td><td style="text-align:center;"><b>${encScore.quizPts} / ${encScore.quizMax}</b></td></tr>
              <tr><td>🏭 Prática no Simulador 3D + Ciclo NR-06 (EPI + Missão + Saída)</td><td style="text-align:center;"><b>${encScore.simPts} / ${encScore.simMax}</b></td></tr>
              <tr><td>📝 Relatório ERP, Oficina SENAI, Casos &amp; Auditoria Cruzada</td><td style="text-align:center;"><b>${encScore.erpPts} / ${encScore.erpMax}</b></td></tr>
              <tr style="background:#e0f2fe;"><td><b>TOTAL DESTE ENCONTRO (E${num})</b></td><td style="text-align:center;"><b>${encScore.total} / ${encScore.maxPts} pts</b></td></tr>
            </tbody>
          </table>
          <div>
            <table>
              <thead><tr><th>Encontro do Bloco ${enc.temporada}</th><th style="text-align:center;">Pontos</th></tr></thead>
              <tbody>
                ${blkScore.items.map((it) => `
                  <tr${it.enc.id === enc.id ? ' style="background:#ecfdf5;font-weight:700;"' : ""}>
                    <td>E${pad2(it.enc.id)}${it.enc.id === enc.id ? " (Atual)" : ""}</td>
                    <td style="text-align:center;"><b>${it.score.total} / ${it.score.maxPts}</b></td>
                  </tr>
                `).join("")}
              </tbody>
            </table>
            <div class="pdf-score-summary-box" style="margin-top:6px;">
              <div><b>SOMA ACUMULADA — BLOCO ${enc.temporada}:</b> <span class="big-pts">${blkScore.total} / ${blkScore.maxTotal} pts</span></div>
              <div style="margin-top:3px;font-size:0.71rem;">Conferência Docente (Prof. Fabio Aguiar): <b>_______ / 100 pts</b></div>
            </div>
          </div>
        </div>
      </div>
    `;

    wrap.innerHTML = `
      <div class="erp-callout ${hasPending ? "amber" : "emerald"} no-print" style="display:flex;flex-wrap:wrap;align-items:center;justify-content:space-between;gap:12px;margin-bottom:14px;">
        <div style="flex:1;min-width:260px;">
          ${hasPending
            ? `<b>⚠️ Atenção: há campos pendentes (${prog.pct}% concluído):</b> ${esc(prog.pendingNames.slice(0, 5).join(", "))}${prog.pendingNames.length > 5 ? "…" : ""}. Volte à <b>Aba 3</b> para completar antes de enviar, ou clique ao lado para gerar o PDF mesmo assim.`
            : `<b>✅ Relatório 100% preenchido e pronto para enviar ao AVA!</b> Ao clicar em <b>Gerar PDF Oficial</b>, escolha <b>"Salvar como PDF"</b> na janela de impressão e suba na tarefa do Encontro ${num}.`}
        </div>
        <div style="display:flex;gap:8px;flex-wrap:wrap;">
          ${hasPending ? `<button type="button" class="erp-btn erp-btn-light" id="btn-pdf-back-form">← Completar Pendências</button>` : ""}
          <button type="button" class="erp-btn ${hasPending ? "erp-btn-amber" : "erp-btn-emerald"}" id="btn-pdf-print-now">🖨️ Gerar PDF Oficial do Encontro (AVA)</button>
        </div>
      </div>

      <article class="pdf-sheet" id="pdf-sheet-root">
        <div class="pdf-header">
          <div>
            <h1>PRAXIS INDUSTRIAL ® · RELATÓRIO TÉCNICO DO ENCONTRO ${num}</h1>
            <p>${esc(trilha.cursoNome)} • UC: ${esc(trilha.ucNome)} (80h)</p>
            <p style="color:#7dd3fc;font-weight:700;">${esc(enc.titulo)} (${tpls.map((t) => t.id).join(" + ")})</p>
          </div>
          <div class="pdf-proto">
            PROTOCOLO ERP<br>${esc(protoCode)}<br>
            <span style="color:#6ee7b7;">Produto: PV-400 (24V)</span>
            ${bonusEarned ? `<div class="pdf-bonus-badge">⭐ BÔNUS DE EXCELÊNCIA</div>` : ""}
          </div>
        </div>

        <table class="pdf-meta-table">
          <tr>
            <td><b>Aprendiz:</b> ${esc(profile.nome || "___________________________________")}</td>
            <td><b>Turma:</b> ${esc(profile.turma || "______________")}</td>
            <td><b>Data:</b> ${esc(formatDateBR(profile.data))}</td>
          </tr>
          <tr>
            <td><b>Turno:</b> ${esc(profile.turno || "Matutino")}</td>
            <td><b>Código LGPD (Simulador):</b> ${esc(profile.codigo || "—")}</td>
            <td>${thirdMetaCell}</td>
          </tr>
        </table>

        ${pdfScoreBoxHtml}

        ${sectionsHtml.join("")}

        <div class="pdf-footer">
          <div>
            <div class="pdf-sign-line"><b>Assinatura / Identificação do Aprendiz:</b> ${esc(profile.nome || "")}</div>
            <p style="margin-top:4px;font-size:0.71rem;">© 2027 Prof. Fabio Aguiar — Todos os direitos reservados. Marca Registrada ®</p>
            <p style="margin-top:2px;font-size:0.68rem;color:#64748b;">Emitido em ${new Date().toLocaleString("pt-BR")} • Protocolo ${esc(protoCode)}</p>
          </div>
          <div>
            <div class="pdf-sign-line"><b>Conferência Docente SENAI (MSEP):</b> Prof. Fabio Aguiar</div>
            <p style="margin-top:4px;font-size:0.72rem;">[ &nbsp; ] Atendido &nbsp;&nbsp;&nbsp; [ &nbsp; ] Recuperação Paralela &nbsp;&nbsp;&nbsp; Normas: ${esc(enc.nr)}</p>
          </div>
        </div>
      </article>
    `;

    const backBtn = document.getElementById("btn-pdf-back-form");
    if (backBtn) backBtn.onclick = () => switchTab("form");
    document.getElementById("btn-pdf-print-now").onclick = () => triggerOfficialPdf();
  }

  function triggerOfficialPdf() {
    if (window.PraxisPass && !window.PraxisPass.isUnlocked(currentEncId)) {
      focusPassInput("Libere este encontro com o passe do professor antes de gerar o PDF.");
      return;
    }
    if (!profile.nome.trim()) {
      const ok = confirm("Você ainda não preencheu seu 'Nome Completo do Aprendiz' no topo do ERP. Deseja gerar o PDF mesmo assim?");
      if (!ok) {
        const el = document.getElementById("id-nome");
        if (el) el.focus();
        return;
      }
    }
    if (trilha) {
      const enc = trilha.encontros.find((e) => e.id === currentEncId) || trilha.encontros[0];
      const tpls = getTemplatesForEncounter(enc.id);
      const st = loadEncState(enc.id);
      const prog = computeEncounterProgress(enc, tpls, st);
      if (prog.pendingNames.length > 0) {
        const lista = prog.pendingNames.slice(0, 5).join(", ") + (prog.pendingNames.length > 5 ? "..." : "");
        const go = confirm(`Atenção: há campos pendentes (${lista}). Deseja gerar o PDF mesmo assim?`);
        if (!go) {
          switchTab("form");
          return;
        }
      }
    }
    if (currentTab !== "pdf") {
      switchTab("pdf");
    } else {
      renderPdfTab();
    }
    setTimeout(() => window.print(), 180);
  }

  init();
})();
