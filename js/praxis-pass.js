/* ==========================================================================
   PRAXIS PASS — Motor de Passes Dinâmicos por Encontro, Data e Turno (SENAI/SC)
   Zero servidor / Zero banco de dados (SHA-256 puro em JS — funciona em HTTPS,
   HTTP local e file://). Armazena liberações apenas em sessionStorage (limpa ao
   fechar a aba ou trocar de aluno no laboratório).
   ========================================================================== */
(function (global) {
  "use strict";

  const SALT = "PRAXIS-SENAI-SC-JOINVILLE-AIAP-2027-V1";
  // PIN Docente padrão: SENAI2027 (armazenado apenas como hash SHA-256 com salt)
  const TEACHER_PIN_HASH = "7cd9b63ba28b6ffb352b8f180b58971a4c2637ff487471914f42676c08e23c20";
  const ALPHABET = "23456789ABCDEFGHJKMNPQRSTUVWXYZ"; // 31 caracteres sem ambiguidade (0/O/1/I/L removidos)
  const SESSION_KEY = "praxis_pass_session_v1";

  // ==================== SHA-256 PURO (FIPS 180-4, SÍNCRONO) ====================
  function sha256Hex(ascii) {
    function rightRotate(value, amount) {
      return (value >>> amount) | (value << (32 - amount));
    }
    const maxWord = Math.pow(2, 32);
    let result = "";
    const words = [];

    // UTF-8 encode
    const utf8 = unescape(encodeURIComponent(String(ascii)));
    const asciiBitLength = utf8.length * 8;

    const hash = [];
    const k = [];
    let primeCounter = 0;
    const isComposite = {};
    for (let candidate = 2; primeCounter < 64; candidate++) {
      if (!isComposite[candidate]) {
        for (let i = 0; i < 313; i += candidate) isComposite[i] = candidate;
        hash[primeCounter] = (Math.pow(candidate, 0.5) * maxWord) | 0;
        k[primeCounter++] = (Math.pow(candidate, 1 / 3) * maxWord) | 0;
      }
    }

    let padded = utf8 + "\x80";
    while ((padded.length % 64) - 56) padded += "\x00";
    for (let i = 0; i < padded.length; i++) {
      const j = padded.charCodeAt(i);
      words[i >> 2] |= j << (((3 - i) % 4) * 8);
    }
    words[words.length] = (asciiBitLength / maxWord) | 0;
    words[words.length] = asciiBitLength;

    for (let j = 0; j < words.length; ) {
      const w = words.slice(j, (j += 16));
      const oldHash = hash.slice(0);
      for (let i = 0; i < 64; i++) {
        const w15 = w[i - 15];
        const w2 = w[i - 2];
        const a = hash[0];
        const e = hash[4];
        const temp1 =
          hash[7] +
          (rightRotate(e, 6) ^ rightRotate(e, 11) ^ rightRotate(e, 25)) +
          ((e & hash[5]) ^ (~e & hash[6])) +
          k[i] +
          (w[i] =
            i < 16
              ? w[i]
              : (w[i - 16] +
                  (rightRotate(w15, 7) ^ rightRotate(w15, 18) ^ (w15 >>> 3)) +
                  w[i - 7] +
                  (rightRotate(w2, 17) ^ rightRotate(w2, 19) ^ (w2 >>> 10))) |
                0);
        const temp2 =
          (rightRotate(a, 2) ^ rightRotate(a, 13) ^ rightRotate(a, 22)) +
          ((a & hash[1]) ^ (a & hash[2]) ^ (hash[1] & hash[2]));

        hash[7] = hash[6];
        hash[6] = hash[5];
        hash[5] = hash[4];
        hash[4] = (hash[3] + temp1) | 0;
        hash[3] = hash[2];
        hash[2] = hash[1];
        hash[1] = hash[0];
        hash[0] = (temp1 + temp2) | 0;
      }
      for (let i = 0; i < 8; i++) hash[i] = (hash[i] + oldHash[i]) | 0;
    }

    for (let i = 0; i < 8; i++) {
      for (let j = 3; j + 1; j--) {
        const b = (hash[i] >> (j * 8)) & 255;
        result += (b < 16 ? "0" : "") + b.toString(16);
      }
    }
    return result;
  }

  function hexToCode(hex, len) {
    let out = "";
    for (let i = 0; i < len; i++) {
      const byteVal = parseInt(hex.slice(i * 4, i * 4 + 4), 16);
      out += ALPHABET[byteVal % ALPHABET.length];
    }
    return out;
  }

  // ==================== DATAS LOCAIS (NUNCA UTC!) ====================
  function pad2(n) {
    return String(Number(n) || 0).padStart(2, "0");
  }

  function getLocalDateIso(dateObj) {
    const d = dateObj || new Date();
    return `${d.getFullYear()}-${pad2(d.getMonth() + 1)}-${pad2(d.getDate())}`;
  }

  function addDaysIso(isoDate, deltaDays) {
    const parts = String(isoDate || getLocalDateIso()).split("-").map(Number);
    const d = new Date(parts[0], (parts[1] || 1) - 1, (parts[2] || 1) + deltaDays);
    return getLocalDateIso(d);
  }

  function formatDateBR(iso) {
    if (!iso || !iso.includes("-")) return iso || "";
    const [y, m, d] = iso.split("-");
    return `${d}/${m}/${y}`;
  }

  function getCurrentShiftCode(nowObj) {
    const d = nowObj || new Date();
    const mins = d.getHours() * 60 + d.getMinutes();
    if (mins < 12 * 60 + 30) return "M";
    if (mins < 18 * 60) return "T";
    return "N";
  }

  function isShiftAllowedNow(shiftCode, nowObj) {
    const d = nowObj || new Date();
    const mins = d.getHours() * 60 + d.getMinutes();
    if (shiftCode === "M") return mins >= 6 * 60 && mins <= 14 * 60; // 06:00 - 14:00
    if (shiftCode === "T") return mins >= 12 * 60 && mins <= 19 * 60 + 30; // 12:00 - 19:30
    if (shiftCode === "N") return mins >= 17 * 60 + 30 && mins <= 23 * 60 + 59; // 17:30 - 23:59
    return true;
  }

  function shiftLabel(shiftCode) {
    if (shiftCode === "M") return "Matutino (06h–14h)";
    if (shiftCode === "T") return "Vespertino (12h–19h30)";
    if (shiftCode === "N") return "Noturno (17h30–23h59)";
    return "Dia Inteiro";
  }

  // ==================== GERAÇÃO DE PASSES ====================
  /**
   * mode: "day" (E01-XXXX), "M" (E01M-XXXX), "T" (E01T-XXXX), "N" (E01N-XXXX), "7d" (R01-XXXX), "teacher" (PROF-XXXX)
   */
  function generatePass(encId, dateIso, mode) {
    const date = dateIso || getLocalDateIso();
    const m = mode || "day";
    if (m === "teacher") {
      const hex = sha256Hex(`${SALT}|TEACHER_DAY|${date}`);
      return `PROF-${hexToCode(hex, 4)}`;
    }
    const e2 = pad2(encId);
    if (m === "7d") {
      const hex = sha256Hex(`${SALT}|REC7D|${e2}|${date}`);
      return `R${e2}-${hexToCode(hex, 4)}`;
    }
    if (m === "M" || m === "T" || m === "N") {
      const hex = sha256Hex(`${SALT}|SHIFT|${e2}|${date}|${m}`);
      return `E${e2}${m}-${hexToCode(hex, 4)}`;
    }
    const hex = sha256Hex(`${SALT}|DAY|${e2}|${date}`);
    return `E${e2}-${hexToCode(hex, 4)}`;
  }

  function normalizeInput(raw) {
    return String(raw || "")
      .trim()
      .toUpperCase()
      .replace(/\s+/g, "");
  }

  function verifyTeacherPin(pin) {
    const clean = String(pin || "").trim().toUpperCase();
    if (!clean) return false;
    const h = sha256Hex(`${SALT}|PIN|${clean}`);
    return h === TEACHER_PIN_HASH;
  }

  // ==================== VALIDAÇÃO DE PASSES ====================
  /**
   * Valida um código digitado pelo aluno/professor.
   * Retorna: { ok, encId (1..20 ou 0 se docente), allUnlocked, mode, canonical, label, error }
   */
  function validatePass(rawCode, expectedEncId, nowObj) {
    const clean = normalizeInput(rawCode);
    if (!clean) {
      return { ok: false, error: "Digite o passe fornecido pelo professor." };
    }

    const today = getLocalDateIso(nowObj);

    // 0. PIN Docente direto (permite ao professor destravar qualquer tela sem sair dela)
    if (verifyTeacherPin(clean)) {
      const tPass = generatePass(0, today, "teacher");
      return {
        ok: true,
        encId: expectedEncId || 1,
        allUnlocked: true,
        mode: "teacher",
        canonical: tPass,
        label: "Acesso Docente (Todos os Encontros)"
      };
    }

    // 1. Passe Docente Diário: PROF-XXXX ou PROFXXXX
    const mProf = clean.match(/^PROF-?([A-Z0-9]{4})$/);
    if (mProf) {
      const expected = generatePass(0, today, "teacher");
      const canonical = `PROF-${mProf[1]}`;
      if (canonical === expected) {
        return {
          ok: true,
          encId: expectedEncId || 1,
          allUnlocked: true,
          mode: "teacher",
          canonical,
          label: `Passe Docente (${formatDateBR(today)})`
        };
      }
      return { ok: false, error: "Passe Docente inválido ou expirado para a data de hoje." };
    }

    // 2. Passe de Recuperação 7 Dias: R01-XXXX ou R01XXXX
    const mRec = clean.match(/^R(\d{2})-?([A-Z0-9]{4})$/);
    if (mRec) {
      const encId = parseInt(mRec[1], 10);
      if (encId < 1 || encId > 20) {
        return { ok: false, error: "Número de encontro inválido no passe." };
      }
      const canonical = `R${mRec[1]}-${mRec[2]}`;
      for (let d = 0; d < 7; d++) {
        const refDate = addDaysIso(today, -d);
        if (generatePass(encId, refDate, "7d") === canonical) {
          const expires = addDaysIso(refDate, 6);
          return {
            ok: true,
            encId,
            allUnlocked: false,
            mode: "7d",
            canonical,
            label: `Passe 7 Dias • ENC ${mRec[1]} (válido até ${formatDateBR(expires)})`
          };
        }
      }
      return {
        ok: false,
        error: `Passe de recuperação do Encontro ${mRec[1]} inválido ou expirado (validade de 7 dias).`
      };
    }

    // 3. Passe por Turno: E01M-XXXX, E01T-XXXX, E01N-XXXX
    const mShift = clean.match(/^E(\d{2})([MTN])-?([A-Z0-9]{4})$/);
    if (mShift) {
      const encId = parseInt(mShift[1], 10);
      const shift = mShift[2];
      if (encId < 1 || encId > 20) {
        return { ok: false, error: "Número de encontro inválido no passe." };
      }
      const canonical = `E${mShift[1]}${shift}-${mShift[3]}`;
      if (generatePass(encId, today, shift) === canonical) {
        if (!isShiftAllowedNow(shift, nowObj)) {
          return {
            ok: false,
            error: `Este passe é exclusivo do turno ${shiftLabel(shift)}. Solicite o passe do seu turno atual ao professor.`
          };
        }
        return {
          ok: true,
          encId,
          allUnlocked: false,
          mode: shift,
          canonical,
          label: `Passe ${shiftLabel(shift)} • ENC ${mShift[1]} (${formatDateBR(today)})`
        };
      }
      return {
        ok: false,
        error: `Passe do Encontro ${mShift[1]} (${shiftLabel(shift)}) inválido ou vencido para hoje (${formatDateBR(today)}).`
      };
    }

    // 4. Passe Diário (dia inteiro): E01-XXXX ou E01XXXX
    const mDay = clean.match(/^E(\d{2})-?([A-Z0-9]{4})$/);
    if (mDay) {
      const encId = parseInt(mDay[1], 10);
      if (encId < 1 || encId > 20) {
        return { ok: false, error: "Número de encontro inválido no passe." };
      }
      const canonical = `E${mDay[1]}-${mDay[2]}`;
      if (generatePass(encId, today, "day") === canonical) {
        return {
          ok: true,
          encId,
          allUnlocked: false,
          mode: "day",
          canonical,
          label: `Passe do Dia • ENC ${mDay[1]} (${formatDateBR(today)})`
        };
      }
      return {
        ok: false,
        error: `Passe do Encontro ${mDay[1]} inválido ou expirado para hoje (${formatDateBR(today)}). Confira o código no quadro com o professor.`
      };
    }

    return {
      ok: false,
      error: "Formato de passe não reconhecido. Use o código passado pelo professor (ex.: E01-K7M4, E01M-K7M4 ou R01-K7M4)."
    };
  }

  // ==================== SESSÃO (sessionStorage — LIMPA POR ABA / NOVO ALUNO) ====================
  function loadSession() {
    try {
      const raw = sessionStorage.getItem(SESSION_KEY);
      if (!raw) return { teacherPass: null, unlocked: {} };
      const parsed = JSON.parse(raw);
      return {
        teacherPass: parsed.teacherPass || null,
        unlocked: parsed.unlocked && typeof parsed.unlocked === "object" ? parsed.unlocked : {}
      };
    } catch (_) {
      return { teacherPass: null, unlocked: {} };
    }
  }

  function saveSession(sess) {
    try {
      sessionStorage.setItem(SESSION_KEY, JSON.stringify(sess));
    } catch (_) {}
  }

  function clearSession() {
    try {
      sessionStorage.removeItem(SESSION_KEY);
    } catch (_) {}
  }

  function recordUnlock(validationResult) {
    if (!validationResult || !validationResult.ok) return;
    const sess = loadSession();
    if (validationResult.allUnlocked) {
      sess.teacherPass = validationResult.canonical;
    } else if (validationResult.encId >= 1 && validationResult.encId <= 20) {
      sess.unlocked[String(validationResult.encId)] = validationResult.canonical;
    }
    saveSession(sess);
  }

  /**
   * Verifica se o encontro já está liberado nesta sessão (revalidando data/turno!).
   * Se houver ?passe=... na URL, valida e grava automaticamente na sessão!
   */
  function consumeUrlPass(expectedEncId) {
    try {
      const params = new URLSearchParams(window.location.search);
      const urlPass = params.get("passe");
      if (!urlPass) return null;
      const res = validatePass(urlPass, expectedEncId);
      if (res.ok) {
        recordUnlock(res);
        // Remove ?passe= da barra de endereços para evitar cópia acidental / manter URL limpa
        params.delete("passe");
        const cleanQuery = params.toString();
        const newUrl = window.location.pathname + (cleanQuery ? "?" + cleanQuery : "") + window.location.hash;
        window.history.replaceState({}, "", newUrl);
      }
      return res;
    } catch (_) {
      return null;
    }
  }

  function getActivePassFor(encId) {
    const sess = loadSession();
    if (sess.teacherPass) {
      const tRes = validatePass(sess.teacherPass, encId);
      if (tRes.ok) return tRes;
      sess.teacherPass = null;
      saveSession(sess);
    }
    const stored = sess.unlocked[String(Number(encId))];
    if (stored) {
      const res = validatePass(stored, encId);
      if (res.ok && res.encId === Number(encId)) return res;
      delete sess.unlocked[String(Number(encId))];
      saveSession(sess);
    }
    return null;
  }

  function isUnlocked(encId) {
    return Boolean(getActivePassFor(encId));
  }

  function isTeacherSession() {
    const sess = loadSession();
    if (!sess.teacherPass) return false;
    return validatePass(sess.teacherPass, 1).ok;
  }

  function appendPassToUrl(url, encId) {
    const active = getActivePassFor(encId);
    if (!active || !active.canonical) return url;
    try {
      const sep = url.includes("?") ? "&" : "?";
      return `${url}${sep}passe=${encodeURIComponent(active.canonical)}`;
    } catch (_) {
      return url;
    }
  }

  // ==================== OVERLAY STANDALONE (PÁGINAS DO ALUNO) ====================
  function guardStudentPage(encId, encTitle, baseToRoot) {
    const root = baseToRoot || "../../../";
    consumeUrlPass(encId);

    function rewriteUnlockedLinks() {
      const active = getActivePassFor(encId);
      if (!active) return;
      document.querySelectorAll("a[href]").forEach((a) => {
        const href = a.getAttribute("href") || "";
        if (href.includes("erp.html") || href.includes("simulador-unity/") || href.includes("simulador/")) {
          if (!href.includes("passe=")) {
            a.setAttribute("href", appendPassToUrl(href, encId));
          }
        }
      });
    }

    if (isUnlocked(encId)) {
      document.documentElement.classList.remove("praxis-locked");
      rewriteUnlockedLinks();
      return;
    }

    document.documentElement.classList.add("praxis-locked");
    const mainEl = document.querySelector("main");
    if (mainEl) mainEl.style.display = "none";

    const style = document.createElement("style");
    style.textContent = `
      .prx-gate-overlay {
        min-height: calc(100vh - 90px);
        display: flex; align-items: center; justify-content: center;
        padding: 28px 16px;
      }
      .prx-gate-card {
        width: min(500px, 95vw);
        background: #0f1c30;
        border: 1px solid rgba(56, 189, 248, 0.35);
        border-radius: 18px;
        padding: 28px 26px;
        color: #f1f5f9;
        box-shadow: 0 24px 60px rgba(0, 0, 0, 0.55);
        font-family: "Segoe UI", system-ui, sans-serif;
      }
      .prx-gate-badge {
        display: inline-block; background: rgba(245, 158, 11, 0.16);
        border: 1px solid rgba(245, 158, 11, 0.45); color: #fcd34d;
        font-size: 0.75rem; font-weight: 800; padding: 4px 10px;
        border-radius: 999px; margin-bottom: 12px;
      }
      .prx-gate-card h2 { font-size: 1.25rem; margin: 0 0 8px; color: #fff; }
      .prx-gate-card p { font-size: 0.88rem; color: #94a3b8; line-height: 1.5; margin: 0 0 18px; }
      .prx-gate-form { display: flex; gap: 8px; flex-wrap: wrap; }
      .prx-gate-input {
        flex: 1; min-width: 190px; padding: 12px 14px;
        border-radius: 10px; border: 1px solid rgba(148, 163, 184, 0.35);
        background: #07111f; color: #fff; font-size: 1.05rem;
        font-weight: 800; letter-spacing: 0.1em; text-transform: uppercase;
      }
      .prx-gate-input:focus { outline: none; border-color: #38bdf8; box-shadow: 0 0 0 3px rgba(56,189,248,0.2); }
      .prx-gate-btn {
        padding: 12px 18px; border-radius: 10px; border: none;
        background: linear-gradient(135deg, #0ea5e9, #0284c7); color: #fff;
        font-weight: 800; font-size: 0.9rem; cursor: pointer;
      }
      .prx-gate-btn:hover { filter: brightness(1.08); }
      .prx-gate-err {
        margin-top: 12px; padding: 10px 12px; border-radius: 9px;
        background: rgba(220, 38, 38, 0.18); border: 1px solid rgba(248, 113, 113, 0.45);
        color: #fecaca; font-size: 0.82rem; display: none;
      }
      .prx-gate-foot {
        margin-top: 18px; padding-top: 14px; border-top: 1px solid rgba(148,163,184,0.16);
        display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap;
        font-size: 0.78rem; color: #94a3b8;
      }
      .prx-gate-foot a { color: #38bdf8; text-decoration: none; font-weight: 700; }
    `;
    document.head.appendChild(style);

    const wrap = document.createElement("div");
    wrap.className = "prx-gate-overlay";
    const e2 = pad2(encId);
    wrap.innerHTML = `
      <div class="prx-gate-card">
        <span class="prx-gate-badge">🔒 ACESSO CONTROLADO · ENCONTRO ${e2}</span>
        <h2>Encontro ${e2} — ${encTitle || "Acesso da Aula"}</h2>
        <p>Solicite ao professor o <b>Passe da Aula de Hoje</b> (ex.: <code>E${e2}-XXXX</code>) ou passe de recuperação de 7 dias (<code>R${e2}-XXXX</code>). Ao liberar aqui, o PRAXIS ERP e o Simulador 3D também abrirão automaticamente liberados.</p>
        <form class="prx-gate-form" id="prx-gate-form" autocomplete="off">
          <input class="prx-gate-input" id="prx-gate-input" type="text" placeholder="Ex.: E${e2}-K7M4" maxlength="16" required autofocus />
          <button class="prx-gate-btn" type="submit">🔓 Liberar</button>
        </form>
        <div class="prx-gate-err" id="prx-gate-err"></div>
        <div class="prx-gate-foot">
          <span>Laboratório rotativo: a liberação vale apenas nesta aba.</span>
          <a href="${root}erp.html?enc=${e2}">Ir para o PRAXIS ERP &rarr;</a>
        </div>
      </div>
    `;
    if (mainEl && mainEl.parentNode) {
      mainEl.parentNode.insertBefore(wrap, mainEl);
    } else {
      document.body.appendChild(wrap);
    }

    const form = wrap.querySelector("#prx-gate-form");
    const input = wrap.querySelector("#prx-gate-input");
    const err = wrap.querySelector("#prx-gate-err");

    form.addEventListener("submit", (ev) => {
      ev.preventDefault();
      const res = validatePass(input.value, encId);
      if (!res.ok) {
        err.textContent = res.error;
        err.style.display = "block";
        input.focus();
        return;
      }
      if (!res.allUnlocked && res.encId !== Number(encId)) {
        err.textContent = `Este passe é do Encontro ${pad2(res.encId)}, mas você está na página do Encontro ${e2}.`;
        err.style.display = "block";
        return;
      }
      recordUnlock(res);
      wrap.remove();
      if (mainEl) mainEl.style.display = "";
      document.documentElement.classList.remove("praxis-locked");
      rewriteUnlockedLinks();
    });
  }

  // ==================== GUARDA DOCENTE UNIFICADA (PORTAL DO PROFESSOR) ====================
  function guardTeacherPage(options) {
    const opts = options || {};
    const root = opts.base || "";

    function wireTeacherControls() {
      // Atualiza qualquer link de "Abrir ERP como Professor" com o passe docente do dia
      const profPass = generatePass(0, getLocalDateIso(), "teacher");
      document.querySelectorAll("[data-prof-erp]").forEach((a) => {
        const baseHref = a.getAttribute("data-prof-erp") || `${root}erp.html`;
        const sep = baseHref.includes("?") ? "&" : "?";
        a.setAttribute("href", `${baseHref}${sep}passe=${encodeURIComponent(profPass)}`);
      });
      const logoutBtn = document.getElementById("btn-teacher-logout");
      if (logoutBtn) {
        logoutBtn.style.display = "inline-flex";
        logoutBtn.onclick = () => {
          clearSession();
          window.location.href = `${root}index.html`;
        };
      }
    }

    if (isTeacherSession()) {
      wireTeacherControls();
      return true;
    }

    const mainEl = document.querySelector("main");
    const bcEl = document.getElementById("breadcrumb");
    if (mainEl) mainEl.style.display = "none";
    if (bcEl) bcEl.style.display = "none";

    const style = document.createElement("style");
    style.textContent = `
      .prx-tgate-wrap {
        min-height: calc(100vh - 96px);
        display: flex; align-items: center; justify-content: center;
        padding: 28px 16px;
      }
      .prx-tgate-card {
        width: min(460px, 95vw);
        background: var(--bg-surface, #0f172a);
        border: 1px solid rgba(245, 158, 11, 0.45);
        border-radius: 18px;
        padding: 28px 26px;
        color: var(--text-main, #f1f5f9);
        box-shadow: 0 24px 60px rgba(0, 0, 0, 0.55);
      }
      .prx-tgate-card h2 { font-size: 1.24rem; margin: 10px 0 8px; }
      .prx-tgate-card p { font-size: 0.87rem; color: var(--text-muted, #94a3b8); line-height: 1.5; margin-bottom: 18px; }
      .prx-tgate-in {
        width: 100%; padding: 12px 14px; border-radius: 10px;
        border: 1px solid rgba(148, 163, 184, 0.35);
        background: var(--bg-elevated, #07111f); color: var(--text-main, #fff);
        font-size: 0.98rem; font-weight: 700; margin-bottom: 12px;
      }
      .prx-tgate-in:focus { outline: none; border-color: #38bdf8; box-shadow: 0 0 0 3px rgba(56,189,248,0.2); }
      .prx-tgate-err {
        display: none; margin-top: 10px; padding: 9px 12px; border-radius: 9px;
        background: rgba(220, 38, 38, 0.18); border: 1px solid rgba(248, 113, 113, 0.45);
        color: #fecaca; font-size: 0.82rem; font-weight: 600;
      }
      .prx-tgate-foot {
        margin-top: 18px; padding-top: 14px; border-top: 1px solid rgba(148, 163, 184, 0.18);
        font-size: 0.8rem; color: var(--text-muted, #94a3b8);
        display: flex; justify-content: space-between; align-items: center; gap: 10px; flex-wrap: wrap;
      }
      .prx-tgate-foot a { color: #38bdf8; font-weight: 700; text-decoration: none; }
    `;
    document.head.appendChild(style);

    const wrap = document.createElement("div");
    wrap.className = "prx-tgate-wrap";
    wrap.innerHTML = `
      <div class="prx-tgate-card">
        <span class="badge amber">🔐 ÁREA RESTRITA AO PROFESSOR</span>
        <h2>Portal Docente SENAI/SC</h2>
        <p>Digite o <b>PIN Docente</b> uma única vez nesta sessão para acessar Cursos, Trilha de Encontros, Passes da Aula, Auditoria <code>.simlab</code> e Kit de Templates AVA.</p>
        <form id="prx-tgate-form" autocomplete="off">
          <input class="prx-tgate-in" id="prx-tgate-in" type="password" placeholder="Digite o PIN Docente" required autofocus />
          <button class="btn btn-emerald" type="submit" style="width:100%;justify-content:center;padding:12px;">🔓 Liberar Portal Docente</button>
        </form>
        <div class="prx-tgate-err" id="prx-tgate-err">PIN Docente incorreto. Tente novamente.</div>
        <div class="prx-tgate-foot">
          <span>É aprendiz?</span>
          <a href="${root}erp.html">🎓 Ir para o PRAXIS ERP (Aluno) &rarr;</a>
        </div>
      </div>
    `;

    if (mainEl && mainEl.parentNode) {
      mainEl.parentNode.insertBefore(wrap, mainEl);
    } else {
      document.body.appendChild(wrap);
    }

    const form = wrap.querySelector("#prx-tgate-form");
    const inp = wrap.querySelector("#prx-tgate-in");
    const err = wrap.querySelector("#prx-tgate-err");

    form.addEventListener("submit", (ev) => {
      ev.preventDefault();
      if (verifyTeacherPin(inp.value)) {
        const res = validatePass(inp.value, 1);
        recordUnlock(res);
        wrap.remove();
        if (mainEl) mainEl.style.display = "";
        if (bcEl) bcEl.style.display = "";
        wireTeacherControls();
        if (typeof opts.onUnlock === "function") opts.onUnlock();
      } else {
        err.style.display = "block";
        inp.select();
      }
    });
    return false;
  }

  global.PraxisPass = {
    sha256Hex,
    pad2,
    getLocalDateIso,
    addDaysIso,
    formatDateBR,
    getCurrentShiftCode,
    shiftLabel,
    generatePass,
    verifyTeacherPin,
    validatePass,
    recordUnlock,
    consumeUrlPass,
    getActivePassFor,
    isUnlocked,
    isTeacherSession,
    clearSession,
    appendPassToUrl,
    guardStudentPage,
    guardTeacherPage
  };
})(window);
