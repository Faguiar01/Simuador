/* Motor Conversacional Completo — Mentor JOTA (SENAI/SC Joinville Norte) */
(function () {
  const JOTA_PROXY_URL = "https://portal-ensino.vercel.app/api/jota";
  const STORAGE_KEY_API = "jota_gemini_api_key_session_v2";
  const STORAGE_KEY_VOICE = "jota_voice_out_v1";
  const SIMLAB_KEYS = ["praxisvirtual_simlab_autosave", "nortemetais_simlab_v26_autosave"];

  let vozPreferida = null;

  function escapeHtml(value) {
    return String(value ?? "")
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function lerTelemetriaSimuladorLGPD() {
    for (const key of SIMLAB_KEYS) {
      try {
        const raw = localStorage.getItem(key);
        if (!raw) continue;
        const s = JSON.parse(raw);
        if (!s || typeof s !== "object") continue;
        const insp = Object.values(s.obstaculosInspecionados || {}).filter(Boolean).length;
        const corr = Object.values(s.obstaculosCorrigidos || {}).filter(Boolean).length;
        const missoesOk = Object.keys(s.missoesBlocos || {}).filter((k) => s.missoesBlocos[k] === true);
        const distAntes = Number(s.distanciaAntesM || 0).toFixed(1);
        const distDepois = Number(s.distanciaDepoisM || 0).toFixed(1);
        return `Squad=${s.equipe || "Squad"} | Rodada=${s.rodadaAtual || "Antes"} | EPIs=${s.epiEquipado ? "OK" : "PENDENTE"} | ViolacoesEPI=${s.violacoesEPI || 0} | 5S=${insp}/8 insp, ${corr}/8 corr | DistAntes=${distAntes}m, DistDepois=${distDepois}m | MissoesB2_B5=[${missoesOk.join(",") || "nenhuma"}]`;
      } catch (_) {}
    }
    return "";
  }

  function selecionarMelhorVoz() {
    if (!("speechSynthesis" in window)) return null;
    const vozes = window.speechSynthesis.getVoices() || [];
    const ptBR = vozes.filter((v) => /^pt[-_]BR/i.test(v.lang));
    if (!ptBR.length) return null;

    const pontuar = (v) => {
      const nome = (v.name || "").toLowerCase();
      let pts = 0;
      if (nome.includes("natural") || nome.includes("neural")) pts += 100;
      if (nome.includes("online")) pts += 50;
      if (nome.includes("google")) pts += 45;
      if (
        nome.includes("antonio") ||
        nome.includes("humberto") ||
        nome.includes("fabio") ||
        nome.includes("felipe") ||
        nome.includes("daniel")
      ) {
        pts += 25;
      }
      if (
        nome.includes("francisca") ||
        nome.includes("thalita") ||
        nome.includes("luciana")
      ) {
        pts += 15;
      }
      if (nome.includes("desktop") || nome.includes("maria")) pts -= 30;
      return pts;
    };

    ptBR.sort((a, b) => pontuar(b) - pontuar(a));
    vozPreferida = ptBR[0];
    return vozPreferida;
  }

  if ("speechSynthesis" in window) {
    selecionarMelhorVoz();
    window.speechSynthesis.onvoiceschanged = selecionarMelhorVoz;
  }

  function limparParaFala(texto) {
    return String(texto || "")
      .replace(/[*_`#>~]/g, "")
      .replace(/[\u{1F300}-\u{1FAFF}\u{2600}-\u{27BF}]/gu, "")
      .replace(/\bex\.:\s*/gi, "por exemplo, ")
      .replace(/\bNR-0?(\d+)/gi, "NR $1")
      .replace(/\s*•\s*/g, ", ")
      .replace(/\n+/g, ". ")
      .replace(/\s{2,}/g, " ")
      .trim();
  }

  function falarTexto(texto) {
    if (localStorage.getItem(STORAGE_KEY_VOICE) !== "1" || !("speechSynthesis" in window)) return;
    window.speechSynthesis.cancel();

    const limpo = limparParaFala(texto);
    if (!limpo) return;

    const voz = vozPreferida || selecionarMelhorVoz();
    const frases = limpo.match(/[^.!?]+[.!?]*/g) || [limpo];

    frases.forEach((trecho) => {
      const parte = trecho.trim();
      if (!parte) return;
      const utter = new SpeechSynthesisUtterance(parte);
      utter.lang = "pt-BR";
      if (voz) utter.voice = voz;
      utter.rate = 1.0;
      utter.pitch = 1.0;
      window.speechSynthesis.speak(utter);
    });
  }

  function lerConfigEncontro() {
    const configTag = document.getElementById("jota-config");
    let custom = {};
    if (configTag) {
      try {
        custom = JSON.parse(configTag.textContent);
      } catch (_) {}
    }

    const encCode = custom.encCode || document.querySelector(".enc-pill")?.textContent?.trim() || "ENC";
    const storageId =
      custom.storageId ||
      document.querySelector(".checklist")?.dataset?.storage ||
      encCode.toLowerCase().replace(/\s+/g, "_");
    const titulo = custom.titulo || document.querySelector(".hero-card h2")?.textContent?.trim() || document.title;
    const temporada = custom.temporada || document.querySelector(".badge.cyan")?.textContent?.trim() || "";
    const nrs = custom.nrs || document.querySelector(".badge.amber")?.textContent?.trim() || "";
    const objetivo =
      custom.objetivo ||
      document.querySelector(".objetivo-box")?.textContent?.replace(/Objetivo do Encontro/i, "").trim() ||
      "";
    const cenario = custom.cenario || document.querySelector(".card.cenario p")?.textContent?.trim() || "";
    const desafio = custom.desafio || document.querySelector(".card.desafio p")?.textContent?.trim() || "";
    const resultado = custom.resultado || document.querySelector(".card.resultado p")?.textContent?.trim() || "";
    const chefia = custom.chefia || "";
    const persona = custom.persona || "Mentor Técnico Socrático do SENAI Joinville Norte";
    const focoTecnico = custom.focoTecnico || "";
    const perguntasGuia = Array.isArray(custom.perguntasGuia) ? custom.perguntasGuia : [];
    const chips =
      Array.isArray(custom.chips) && custom.chips.length
        ? custom.chips
        : [
            { label: "Por onde começar?", prompt: "Por onde minha equipe deve começar este desafio?" },
            { label: "Atenção / NRs", prompt: "Quais pontos de atenção técnicos ou NRs não podemos esquecer aqui?" },
            { label: "Validar raciocínio", prompt: "Quero testar o raciocínio da minha equipe antes de fechar a entrega." }
          ];
    const criterios = Array.from(document.querySelectorAll(".checklist li span.crit-text, .checklist li label > span:last-child"))
      .map((s) => s.textContent.trim())
      .join("; ");

    return {
      encCode,
      storageId,
      titulo,
      temporada,
      nrs,
      objetivo,
      cenario,
      desafio,
      resultado,
      chefia,
      persona,
      focoTecnico,
      perguntasGuia,
      chips,
      criterios
    };
  }

  function isModoProfessor() {
    return new URLSearchParams(window.location.search).get("prof") === "1";
  }

  function montarSystemPromptLocal(ctx, telemetriaResumo) {
    return `Você é o MENTOR JOTA, copiloto pedagógico e industrial do SENAI/SC (Joinville Norte), alinhado à MSEP e NRs.
Persona: ${ctx.persona}${ctx.chefia ? ` | Chefia: ${ctx.chefia}` : ""}
Encontro: ${ctx.encCode} — ${ctx.titulo} (${ctx.temporada})
Normas: ${ctx.nrs}
Objetivo: ${ctx.objetivo}
Cenário: ${ctx.cenario}
Desafio: ${ctx.desafio}
Entrega: ${ctx.resultado}
Critérios: ${ctx.criterios}
${ctx.focoTecnico ? `Foco técnico: ${ctx.focoTecnico}` : ""}
${telemetriaResumo ? `Telemetria atual PraxisVirtual: ${telemetriaResumo}` : ""}
REGRAS: Nunca entregue respostas prontas; atue em modo socrático (1–2 perguntas objetivas, máx ~120 palavras); mantenha foco total na aula.`;
  }

  function criarInterface(ctx) {
    if (document.getElementById("jota-backdrop")) return;

    const backdrop = document.createElement("div");
    backdrop.className = "jota-backdrop";
    backdrop.id = "jota-backdrop";
    backdrop.setAttribute("role", "dialog");
    backdrop.setAttribute("aria-modal", "true");
    backdrop.setAttribute("aria-label", "Mentor JOTA");

    const chipsHtml = ctx.chips
      .map((c) => `<button type="button" class="jota-chip" data-q="${escapeHtml(c.prompt)}">${escapeHtml(c.label)}</button>`)
      .join("");

    const profBtnHtml = isModoProfessor()
      ? `<button type="button" class="jota-icon-btn" id="jota-key-toggle" title="Configurar chave reserva de sessão (Modo Professor)">🔑 API</button>`
      : "";

    const tituloHeader = ctx.chefia ? `Mentor JOTA • ${escapeHtml(ctx.chefia)}` : "Mentor JOTA";

    backdrop.innerHTML = `
      <div class="jota-drawer">
        <div class="jota-header">
          <div class="jota-header-info">
            <h4><span class="jota-status-dot" id="jota-dot"></span> ${tituloHeader}</h4>
            <p id="jota-sub-ctx">${escapeHtml(ctx.encCode)} • ${escapeHtml(ctx.titulo)}</p>
          </div>
          <div class="jota-header-actions">
            <button type="button" class="jota-icon-btn" id="jota-voice-toggle" title="Ativar/desativar leitura por voz">🔊 Voz</button>
            <button type="button" class="jota-icon-btn" id="jota-copy-log" title="Copiar diálogo da equipe">📋 Resumo</button>
            <button type="button" class="jota-icon-btn" id="jota-clear-log" title="Limpar conversa">🗑️</button>
            ${profBtnHtml}
            <button type="button" class="jota-icon-btn" id="jota-close" title="Fechar">✕</button>
          </div>
        </div>

        <div class="jota-subbar">
          <span id="jota-mode-label">IA Conectada • Modo Socrático</span>
          <div class="jota-timer">
            <span>⏱ Sprint:</span>
            <span id="jota-timer-display">20:00</span>
            <button type="button" class="jota-icon-btn" id="jota-timer-btn" style="padding:2px 7px;">Iniciar</button>
          </div>
        </div>

        <div class="jota-keybar" id="jota-keybar">
          <input type="password" id="jota-api-input" placeholder="Chave reserva desta sessão (apagada ao fechar a aba)" autocomplete="off" />
          <button type="button" class="jota-icon-btn active" id="jota-save-key">Salvar</button>
        </div>

        <div class="jota-messages" id="jota-messages" aria-live="polite" aria-relevant="additions"></div>

        <div class="jota-quick" id="jota-quick">${chipsHtml}</div>

        <form class="jota-footer" id="jota-form">
          <button type="button" class="jota-icon-btn" id="jota-mic-btn" title="Falar pelo microfone">🎤</button>
          <textarea id="jota-input" rows="1" placeholder="Apresente a hipótese ou dúvida da equipe..."></textarea>
          <button type="submit" class="jota-send" id="jota-send-btn">Enviar</button>
        </form>
      </div>
    `;

    document.body.appendChild(backdrop);
  }

  let indiceGuiaLocal = 0;
  function respostaSocraticaLocal(pergunta, ctx) {
    if (ctx.perguntasGuia.length > 0) {
      const texto = ctx.perguntasGuia[indiceGuiaLocal % ctx.perguntasGuia.length];
      indiceGuiaLocal++;
      return `${texto}\n\n(Dica: conectem a resposta com ${ctx.nrs || "as normas da aula"} antes de validar com o professor.)`;
    }
    const p = pergunta.toLowerCase();
    if (p.includes("nr") || p.includes("epi") || p.includes("epc") || p.includes("risco") || p.includes("seguran")) {
      return `Olhando para ${ctx.nrs || "a segurança do posto"}: qual condição do cenário gera exposição real ao operador e por que a proteção coletiva (EPC) deve ser avaliada antes do EPI?`;
    }
    return `Boa provocação. Para avançar em "${ctx.titulo}", qual evidência prática do cenário justifica a decisão atual da sua equipe?`;
  }

  async function consultarMentor(historico, ctx) {
    const telemetriaResumo = lerTelemetriaSimuladorLGPD();
    const contexto = {
      encCode: ctx.encCode,
      titulo: ctx.titulo,
      temporada: ctx.temporada,
      nrs: ctx.nrs,
      objetivo: ctx.objetivo,
      cenario: ctx.cenario,
      desafio: ctx.desafio,
      resultado: ctx.resultado,
      chefia: ctx.chefia,
      persona: ctx.persona,
      focoTecnico: ctx.focoTecnico,
      criterios: ctx.criterios,
      telemetriaResumo
    };

    const resp = await fetch(JOTA_PROXY_URL, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        historico: historico.slice(-12),
        contexto
      })
    });

    const data = await resp.json().catch(() => ({}));
    if (resp.ok && data?.resposta) {
      return { texto: data.resposta, online: true };
    }

    // Fallback opcional se o professor cadastrou chave reserva de sessão via ?prof=1
    const localKey = sessionStorage.getItem(STORAGE_KEY_API) || "";
    if (localKey) {
      const url = `https://generativelanguage.googleapis.com/v1beta/models/gemini-2.5-flash-lite:generateContent?key=${encodeURIComponent(localKey)}`;
      const contents = historico
        .slice(-12)
        .filter((m, idx) => !(idx === 0 && m.role !== "user"))
        .map((m) => ({
          role: m.role === "user" ? "user" : "model",
          parts: [{ text: m.text }]
        }));

      if (contents.length > 0) {
        const directResp = await fetch(url, {
          method: "POST",
          headers: { "Content-Type": "application/json" },
          body: JSON.stringify({
            systemInstruction: { parts: [{ text: montarSystemPromptLocal(ctx, telemetriaResumo) }] },
            contents,
            generationConfig: { temperature: 0.55, maxOutputTokens: 700 }
          })
        });
        if (directResp.ok) {
          const directData = await directResp.json();
          const texto = directData?.candidates?.[0]?.content?.parts?.[0]?.text?.trim();
          if (texto) return { texto, online: true };
        }
      }
    }

    throw new Error(data?.error || `HTTP ${resp.status}`);
  }

  document.addEventListener("DOMContentLoaded", () => {
    const btnJota = document.getElementById("btn-jota");
    if (!btnJota) return;

    const ctx = lerConfigEncontro();
    criarInterface(ctx);

    const chatStorageKey = `jota_chat_${ctx.storageId}`;
    const backdrop = document.getElementById("jota-backdrop");
    const messagesEl = document.getElementById("jota-messages");
    const form = document.getElementById("jota-form");
    const input = document.getElementById("jota-input");
    const sendBtn = document.getElementById("jota-send-btn");
    const keybar = document.getElementById("jota-keybar");
    const apiInput = document.getElementById("jota-api-input");
    const voiceBtn = document.getElementById("jota-voice-toggle");
    const dot = document.getElementById("jota-dot");
    const modeLabel = document.getElementById("jota-mode-label");

    let historico = [];
    try {
      historico = JSON.parse(localStorage.getItem(chatStorageKey) || "[]");
      if (!Array.isArray(historico)) historico = [];
    } catch {
      historico = [];
    }

    let isSending = false;

    if (apiInput) apiInput.value = sessionStorage.getItem(STORAGE_KEY_API) || "";
    if (localStorage.getItem(STORAGE_KEY_VOICE) === "1") {
      voiceBtn.classList.add("active");
    }

    function salvarHistorico() {
      try {
        localStorage.setItem(chatStorageKey, JSON.stringify(historico.slice(-24)));
      } catch (_) {}
    }

    function renderizarMensagem(role, text, falar = false) {
      const div = document.createElement("div");
      div.className = `jota-msg ${role}`;
      div.textContent = text;
      messagesEl.appendChild(div);
      messagesEl.scrollTop = messagesEl.scrollHeight;
      if (falar && role === "bot") falarTexto(text);
    }

    function iniciarSaudacao(falar) {
      const apresentacao = ctx.chefia ? `${ctx.chefia} (${ctx.persona})` : ctx.persona;
      const abertura = `Olá! Aqui é ${apresentacao}.\nEstamos no ${ctx.encCode} — ${ctx.titulo}.\n\nNão entrego respostas prontas, mas vou provocar o raciocínio técnico do Squad. Qual é a primeira hipótese ou evidência de vocês?`;
      historico = [{ role: "bot", text: abertura }];
      salvarHistorico();
      messagesEl.innerHTML = "";
      renderizarMensagem("bot", abertura, falar);
    }

    historico.forEach((m) => renderizarMensagem(m.role, m.text, false));

    function abrirJota(e) {
      e.preventDefault();
      backdrop.classList.add("open");
      if (historico.length === 0) {
        iniciarSaudacao(true);
      }
      setTimeout(() => input.focus(), 120);
    }

    function fecharJota() {
      backdrop.classList.remove("open");
      if ("speechSynthesis" in window) window.speechSynthesis.cancel();
      btnJota.focus();
    }

    btnJota.addEventListener("click", abrirJota);
    document.getElementById("jota-close").addEventListener("click", fecharJota);
    backdrop.addEventListener("click", (e) => {
      if (e.target === backdrop) fecharJota();
    });
    document.addEventListener("keydown", (e) => {
      if (e.key === "Escape" && backdrop.classList.contains("open")) fecharJota();
    });

    document.getElementById("jota-clear-log").addEventListener("click", () => {
      if ("speechSynthesis" in window) window.speechSynthesis.cancel();
      localStorage.removeItem(chatStorageKey);
      iniciarSaudacao(false);
    });

    const keyToggle = document.getElementById("jota-key-toggle");
    if (keyToggle) {
      keyToggle.addEventListener("click", () => keybar.classList.toggle("open"));
    }

    const saveKeyBtn = document.getElementById("jota-save-key");
    if (saveKeyBtn) {
      saveKeyBtn.addEventListener("click", () => {
        const val = apiInput.value.trim();
        if (val) sessionStorage.setItem(STORAGE_KEY_API, val);
        else sessionStorage.removeItem(STORAGE_KEY_API);
        keybar.classList.remove("open");
      });
    }

    voiceBtn.addEventListener("click", () => {
      const ativo = localStorage.getItem(STORAGE_KEY_VOICE) === "1";
      localStorage.setItem(STORAGE_KEY_VOICE, ativo ? "0" : "1");
      voiceBtn.classList.toggle("active", !ativo);
      if (ativo && "speechSynthesis" in window) window.speechSynthesis.cancel();
    });

    document.getElementById("jota-copy-log").addEventListener("click", () => {
      const resumo = historico
        .map((m) => `${m.role === "user" ? "EQUIPE" : "MENTOR JOTA"}: ${m.text}`)
        .join("\n\n");
      navigator.clipboard.writeText(`REGISTRO ${ctx.encCode} — ${ctx.titulo}\n\n${resumo}`).then(() => {
        const btn = document.getElementById("jota-copy-log");
        btn.textContent = "✓ Copiado";
        setTimeout(() => {
          btn.textContent = "📋 Resumo";
        }, 2000);
      });
    });

    let segundos = 20 * 60;
    let timerId = null;
    const timerDisplay = document.getElementById("jota-timer-display");
    const timerBtn = document.getElementById("jota-timer-btn");

    function atualizarTimer() {
      const min = String(Math.floor(segundos / 60)).padStart(2, "0");
      const seg = String(segundos % 60).padStart(2, "0");
      timerDisplay.textContent = `${min}:${seg}`;
    }

    timerBtn.addEventListener("click", () => {
      if (timerId) {
        clearInterval(timerId);
        timerId = null;
        timerBtn.textContent = "Retomar";
      } else {
        if (segundos === 0) {
          segundos = 20 * 60;
          atualizarTimer();
        }
        timerBtn.textContent = "Pausar";
        timerId = setInterval(() => {
          if (segundos > 0) {
            segundos--;
            atualizarTimer();
          } else {
            clearInterval(timerId);
            timerId = null;
            timerBtn.textContent = "Reiniciar";
            falarTexto("Tempo do sprint encerrado! Preparem a entrega da equipe.");
          }
        }, 1000);
      }
    });

    function setSendingState(flag) {
      isSending = flag;
      if (sendBtn) sendBtn.disabled = flag;
      document.querySelectorAll(".jota-chip").forEach((ch) => {
        ch.disabled = flag;
      });
    }

    document.querySelectorAll(".jota-chip").forEach((chip) => {
      chip.addEventListener("click", () => enviarMensagem(chip.dataset.q));
    });

    async function enviarMensagem(texto) {
      if (isSending) return;
      const limpo = (texto || "").trim();
      if (!limpo) return;

      setSendingState(true);
      historico.push({ role: "user", text: limpo });
      salvarHistorico();
      renderizarMensagem("user", limpo, false);
      input.value = "";

      const typing = document.createElement("div");
      typing.className = "jota-msg bot";
      typing.textContent = "JOTA analisando o raciocínio da equipe...";
      messagesEl.appendChild(typing);
      messagesEl.scrollTop = messagesEl.scrollHeight;

      try {
        const res = await consultarMentor(historico, ctx);
        typing.remove();
        dot.classList.remove("offline");
        modeLabel.textContent = "IA Conectada • Modo Socrático";
        historico.push({ role: "bot", text: res.texto });
        salvarHistorico();
        renderizarMensagem("bot", res.texto, true);
      } catch (err) {
        console.warn("[Mentor JOTA] Contingência ativada:", err);
        typing.remove();
        dot.classList.add("offline");
        modeLabel.textContent = `Contingência (${err.message})`;
        const fallback = respostaSocraticaLocal(limpo, ctx);
        historico.push({ role: "bot", text: fallback });
        salvarHistorico();
        renderizarMensagem("bot", fallback, true);
      } finally {
        setSendingState(false);
        input.focus();
      }
    }

    form.addEventListener("submit", (e) => {
      e.preventDefault();
      enviarMensagem(input.value);
    });

    input.addEventListener("keydown", (e) => {
      if (e.key === "Enter" && !e.shiftKey) {
        e.preventDefault();
        enviarMensagem(input.value);
      }
    });

    const micBtn = document.getElementById("jota-mic-btn");
    const SpeechRec = window.SpeechRecognition || window.webkitSpeechRecognition;
    if (SpeechRec && micBtn) {
      const rec = new SpeechRec();
      rec.lang = "pt-BR";
      rec.interimResults = false;
      let isRecording = false;

      micBtn.addEventListener("click", () => {
        if (isRecording) {
          try { rec.stop(); } catch (_) {}
          return;
        }
        try {
          isRecording = true;
          micBtn.classList.add("recording");
          rec.start();
        } catch (_) {
          isRecording = false;
          micBtn.classList.remove("recording");
        }
      });
      rec.onresult = (ev) => {
        const fala = ev.results[0]?.[0]?.transcript || "";
        if (fala) enviarMensagem(fala);
      };
      rec.onend = () => {
        isRecording = false;
        micBtn.classList.remove("recording");
      };
      rec.onerror = () => {
        isRecording = false;
        micBtn.classList.remove("recording");
      };
    } else if (micBtn) {
      micBtn.style.display = "none";
    }
  });
})();
