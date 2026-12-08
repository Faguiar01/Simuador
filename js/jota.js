/* Motor Conversacional Completo — Mentor JOTA (SENAI/SC Joinville Norte) */
(function () {
  const JOTA_PROXY_URL = "https://portal-ensino.vercel.app/api/jota";
  const STORAGE_KEY_API = "jota_gemini_api_key_v1";
  const STORAGE_KEY_VOICE = "jota_voice_out_v1";

  let vozPreferida = null;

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
    const criterios = Array.from(document.querySelectorAll(".checklist li span"))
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

  function montarSystemPrompt(ctx) {
    return `Você é o MENTOR JOTA, copiloto pedagógico e industrial do SENAI/SC (Unidade Joinville Norte), alinhado à Metodologia SENAI de Educação Profissional (MSEP), BNCC e Normas Regulamentadoras (NRs).

IDENTIDADE E PAPEL NESTE ENCONTRO:
- Persona ativa: ${ctx.persona}
- Encontro: ${ctx.encCode} — ${ctx.titulo} (${ctx.temporada})
- Normas/Tags: ${ctx.nrs}
- Objetivo: ${ctx.objetivo}
- Cenário: ${ctx.cenario}
- Desafio/Missão: ${ctx.desafio}
- Entrega esperada: ${ctx.resultado}
- Critérios de avaliação: ${ctx.criterios}
${ctx.focoTecnico ? `- Foco técnico específico da aula: ${ctx.focoTecnico}` : ""}

REGRAS ESTRITAS (INVIOLÁVEIS):
1. NUNCA entregue a resposta pronta, listas completas resolvidas ou o trabalho finalizado para o aluno copiar.
2. Atue sempre em MODO SOCRÁTICO: faça 1 ou 2 perguntas objetivas ou dê uma dica gradual que exija raciocínio técnico da equipe.
3. Quando o aluno apresentar uma hipótese ou decisão, valide o acerto parcial, aponte lacunas de segurança/norma e peça justificativa técnica.
4. Mantenha linguagem profissional de chão de fábrica, direta e acessível para leitura no celular (máximo ~120 palavras por resposta).
5. FOCO NA AULA: Se o aluno puxar assunto fora do contexto industrial ou da missão deste encontro (ex.: jogos, fofocas, futebol, tarefas de outras matérias), recuse com firmeza cordial de líder de turno e redirecione imediatamente para o desafio de hoje.`;
  }

  function criarInterface(ctx) {
    if (document.getElementById("jota-backdrop")) return;

    const backdrop = document.createElement("div");
    backdrop.className = "jota-backdrop";
    backdrop.id = "jota-backdrop";
    backdrop.setAttribute("role", "dialog");
    backdrop.setAttribute("aria-label", "Mentor JOTA");

    const chipsHtml = ctx.chips
      .map((c) => `<button type="button" class="jota-chip" data-q="${c.prompt.replace(/"/g, "&quot;")}">${c.label}</button>`)
      .join("");

    const profBtnHtml = isModoProfessor()
      ? `<button type="button" class="jota-icon-btn" id="jota-key-toggle" title="Configurar chave local (Modo Professor)">🔑 API</button>`
      : "";

    backdrop.innerHTML = `
      <div class="jota-drawer">
        <div class="jota-header">
          <div class="jota-header-info">
            <h4><span class="jota-status-dot" id="jota-dot"></span> Mentor JOTA</h4>
            <p id="jota-sub-ctx">${ctx.encCode} • ${ctx.titulo}</p>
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
          <input type="password" id="jota-api-input" placeholder="Chave reserva local (opcional)" />
          <button type="button" class="jota-icon-btn active" id="jota-save-key">Salvar</button>
        </div>

        <div class="jota-messages" id="jota-messages"></div>

        <div class="jota-quick" id="jota-quick">${chipsHtml}</div>

        <form class="jota-footer" id="jota-form">
          <button type="button" class="jota-icon-btn" id="jota-mic-btn" title="Falar pelo microfone">🎤</button>
          <textarea id="jota-input" rows="1" placeholder="Apresente a hipótese ou dúvida da equipe..."></textarea>
          <button type="submit" class="jota-send">Enviar</button>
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
    const systemPrompt = montarSystemPrompt(ctx);

    const resp = await fetch(JOTA_PROXY_URL, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify({
        historico: historico.slice(-12),
        systemPrompt
      })
    });

    const data = await resp.json().catch(() => ({}));
    if (resp.ok && data?.resposta) {
      return { texto: data.resposta, online: true };
    }

    // Fallback opcional se o professor cadastrou chave reserva via ?prof=1
    const localKey = localStorage.getItem(STORAGE_KEY_API) || "";
    if (localKey) {
      const url = `https://generativelanguage.googleapis.com/v1beta/models/gemini-3.5-flash-lite:generateContent?key=${encodeURIComponent(localKey)}`;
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
            systemInstruction: { parts: [{ text: systemPrompt }] },
            contents,
            generationConfig: { temperature: 0.55, maxOutputTokens: 1024 }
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
    const keybar = document.getElementById("jota-keybar");
    const apiInput = document.getElementById("jota-api-input");
    const voiceBtn = document.getElementById("jota-voice-toggle");
    const dot = document.getElementById("jota-dot");
    const modeLabel = document.getElementById("jota-mode-label");

    let historico = JSON.parse(localStorage.getItem(chatStorageKey) || "[]");

    if (apiInput) apiInput.value = localStorage.getItem(STORAGE_KEY_API) || "";
    if (localStorage.getItem(STORAGE_KEY_VOICE) === "1") {
      voiceBtn.classList.add("active");
    }

    function salvarHistorico() {
      localStorage.setItem(chatStorageKey, JSON.stringify(historico.slice(-24)));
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
      const abertura = `Olá! Sou o Mentor JOTA (${ctx.persona}).\nEstamos no ${ctx.encCode} — ${ctx.titulo}.\n\nNão entrego respostas prontas, mas vou provocar o raciocínio técnico da sua equipe. Qual é a primeira hipótese ou dúvida de vocês?`;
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
    }

    btnJota.addEventListener("click", abrirJota);
    document.getElementById("jota-close").addEventListener("click", fecharJota);
    backdrop.addEventListener("click", (e) => {
      if (e.target === backdrop) fecharJota();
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
        if (val) localStorage.setItem(STORAGE_KEY_API, val);
        else localStorage.removeItem(STORAGE_KEY_API);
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
        timerBtn.textContent = "Pausar";
        timerId = setInterval(() => {
          if (segundos > 0) {
            segundos--;
            atualizarTimer();
          } else {
            clearInterval(timerId);
            timerId = null;
            timerBtn.textContent = "Fim!";
            falarTexto("Tempo do sprint encerrado! Preparem a entrega da equipe.");
          }
        }, 1000);
      }
    });

    document.querySelectorAll(".jota-chip").forEach((chip) => {
      chip.addEventListener("click", () => enviarMensagem(chip.dataset.q));
    });

    async function enviarMensagem(texto) {
      const limpo = (texto || "").trim();
      if (!limpo) return;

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
      micBtn.addEventListener("click", () => {
        micBtn.classList.add("recording");
        rec.start();
      });
      rec.onresult = (ev) => {
        const fala = ev.results[0]?.[0]?.transcript || "";
        if (fala) enviarMensagem(fala);
      };
      rec.onend = () => micBtn.classList.remove("recording");
      rec.onerror = () => micBtn.classList.remove("recording");
    } else if (micBtn) {
      micBtn.style.display = "none";
    }
  });
})();