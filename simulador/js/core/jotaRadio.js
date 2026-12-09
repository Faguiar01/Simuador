const JOTA_PROXY_URL = 'https://portal-ensino.vercel.app/api/jota';
const RADIO_HISTORY_KEY = 'praxisvirtual_jota_radio_hist_v1';
const VOICE_KEY = 'jota_voice_out_v1';
const FEMALE_NPCS = new Set(['NPC_Fernanda', 'NPC_Helena']);

const QUICK_CHIPS = {
  NPC_Fernanda: [
    'Quais EPIs têm CA válido e por que a NR-06 bloqueia o portão?',
    'Como evitar contaminação cruzada no CONAMA 275 / NR-25?',
    'Qual a ordem segura do bloqueio LOTO (NR-10/NR-12)?'
  ],
  NPC_Carlos: [
    'Como calibrar cartões Kanban e Milk Run sem ruptura?',
    'Quais etapas do setup de 150s da Linha B viram SMED Externo?',
    'Por que o Pareto do CSV direciona nossa prioridade no turno?'
  ],
  NPC_Helena: [
    'Como auditar OP-2026-408 × Desenho × Lote nos 6 recebimentos?',
    'Qual a diferença entre Poka-Yoke de Controle e aviso em cartaz?',
    'Como defender nossa melhoria dentro do teto orçamentário?'
  ],
  NPC_Roberto: [
    'Qual ajuste NR-11/NR-17 alivia a sobrecarga lombar na Linha B?',
    'Como passar o turno para o 2º Turno usando CNV sem culpar colegas?',
    'O que precisa constar no POP visual (NBR 9050) para o 2º Turno?'
  ]
};

function escapeHtml(val) {
  return String(val ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

function pickVoice(isFemale) {
  if (!('speechSynthesis' in window)) return null;
  const voices = (window.speechSynthesis.getVoices() || []).filter((v) => /^pt[-_]BR/i.test(v.lang));
  if (!voices.length) return null;
  const femaleRe = /francisca|thalita|luciana|maria|vit[oó]ria|female|feminin|leila|raquel/i;
  const maleRe = /antonio|antônio|humberto|fabio|felipe|daniel|donato|male|masculin|julio/i;
  const score = (v) => {
    const n = v.name.toLowerCase();
    let p = 0;
    if (/natural|neural|online/.test(n)) p += 60;
    if (n.includes('google')) p += 30;
    if (isFemale ? femaleRe.test(n) : maleRe.test(n)) p += 100;
    if (isFemale ? maleRe.test(n) : femaleRe.test(n)) p -= 100;
    return p;
  };
  return [...voices].sort((a, b) => score(b) - score(a))[0];
}

function cleanForSpeech(text) {
  return String(text || '')
    .replace(/[*_`#>~\[\]|]/g, ' ')
    .replace(/[\u{1F300}-\u{1FAFF}\u{2600}-\u{27BF}]/gu, '')
    .replace(/\bNR-0?(\d+)/gi, 'NR $1')
    .replace(/\s{2,}/g, ' ')
    .trim();
}

function buildOfflineSocraticReply(npc, userText, session) {
  const t = String(userText || '').toLowerCase();
  const epiAviso = session?.epiEquipado
    ? 'Vi que os EPIs NR-06 de vocês já estão validados.'
    : 'Reparei que vocês ainda não concluíram a inspeção de EPIs no Vestiário — passem pela bancada da NR-06 antes de entrar no galpão.';

  if (npc.id === 'NPC_Fernanda') {
    if (t.includes('loto') || t.includes('nr-10') || t.includes('nr-12')) {
      return `Aqui é a Fernanda, da Segurança do Trabalho. No bloqueio LOTO da NR-10 e NR-12, pense na ordem de energia zero: antes de travar a seccionadora com cadeado, o que precisa acontecer com a carga das linhas? E depois do cadeado, qual teste confirma ausência de tensão?`;
    }
    if (t.includes('conama') || t.includes('res') || t.includes('óleo') || t.includes('oleo')) {
      return `Fernanda na escuta! Uma embalagem plástica contaminada com óleo industrial pode ir para o coletor vermelho de recicláveis? Pense na NR-25 Classe 1 e também no destino correto das caixas KLT retornáveis.`;
    }
    return `Fernanda na escuta! ${epiAviso} Ao inspecionar o setor, qual risco imediato de NR-06, NR-23 ou NR-25 vocês identificaram e qual barreira técnica elimina a causa na fonte?`;
  }
  if (npc.id === 'NPC_Carlos') {
    if (t.includes('smed') || t.includes('setup') || t.includes('150')) {
      return `Carlos da Produção falando! No setup de 150 segundos da Linha B, separe o que exige máquina parada do que já pode ser preparado ao lado da linha com ela rodando. Quais etapas vocês converteriam primeiro para setup externo?`;
    }
    if (t.includes('kanban') || t.includes('milk') || t.includes('fifo')) {
      return `Carlos na escuta! Se colocarmos poucos cartões Kanban com um ciclo longo de Milk Run, o que acontece na Linha B? E se colocarmos cartões demais, o que acontece com o estoque em processo? Simule 8 horas no painel da Sala B4 e observe o Andon!`;
    }
    return `Carlos na escuta! ${epiAviso} Olhando as paradas das Linhas A, B e C, qual gargalo mais consome segundos do turno e qual indicador numérico do CSV comprova a melhoria da sua equipe?`;
  }
  if (npc.id === 'NPC_Helena') {
    if (t.includes('poka') || t.includes('escape') || t.includes('cartaz')) {
      return `Helena de Qualidade falando! Um cartaz pedindo atenção impede fisicamente uma peça invertida de entrar no gabarito? Compare um aviso administrativo com um Poka-Yoke de controle e rode o lote-teste de 10 peças.`;
    }
    if (t.includes('lote') || t.includes('op') || t.includes('rnc')) {
      return `Helena na escuta! Na OP 2026-408, confira quatro itens em cada lote: revisão do desenho, medida da rosca M6, material correto e etiqueta de rastreabilidade. O que acontece se um lote sem etiqueta entrar na linha?`;
    }
    return `Helena da Qualidade na escuta! Qual evidência objetiva — lote, medida no desenho técnico ou curva 80/20 do Pareto — sustenta a decisão da equipe neste setor?`;
  }
  return `Roberto do 2º Turno falando! Quando eu assumo a planta depois de vocês, preciso de ergonomia dentro da zona neutra na NR-17, transporte sem sobrecarga na NR-11 e passagem de turno clara sem acusações. Qual melhoria prática vocês deixam pronta para a minha equipe?`;
}

export function createJotaRadio({ getSession, getCenario, getSimSnapshot, launchContext, npcs = [], onOpenChange }) {
  const overlay = document.getElementById('jota-radio-overlay');
  const tabsEl = document.getElementById('jota-radio-tabs');
  const telemetryEl = document.getElementById('jota-radio-telemetry');
  const messagesEl = document.getElementById('jota-radio-messages');
  const chipsEl = document.getElementById('jota-radio-chips');
  const inputEl = document.getElementById('jota-radio-input');
  const sendBtn = document.getElementById('jota-radio-send');
  const micBtn = document.getElementById('jota-radio-mic');
  const closeBtn = document.getElementById('jota-radio-close');
  const headerTitle = document.getElementById('jota-radio-title');
  const voiceBtn = document.getElementById('jota-radio-voice');

  let activeNpc = npcs[0] || {
    id: 'NPC_Carlos',
    nome: 'Carlos',
    cargo: 'Supervisor de Produção',
    chefia: 'Carlos (Supervisor de Produção)',
    setor: 'S4 / Corredor Principal',
    saudacao: 'Rádio de turno ativo. Qual é o status da operação?'
  };
  let isOpen = false;
  let sending = false;

  // Áudio ligado por padrão na 1ª visita (salva preferência do aluno/docente)
  const storedVoice = localStorage.getItem(VOICE_KEY);
  let voiceOn = storedVoice === null ? true : storedVoice === '1';

  function renderVoiceBtn() {
    if (!voiceBtn) return;
    voiceBtn.textContent = voiceOn ? '🔊 Voz: ON' : '🔇 Voz: OFF';
    voiceBtn.classList.toggle('active', voiceOn);
  }

  function speak(text, npc, force = false) {
    if ((!voiceOn && !force) || !('speechSynthesis' in window)) return;
    window.speechSynthesis.cancel();
    const clean = cleanForSpeech(text);
    if (!clean) return;
    const female = FEMALE_NPCS.has(npc.id);
    const voice = pickVoice(female);
    const pitchMap = { NPC_Fernanda: 1.08, NPC_Helena: 1.15, NPC_Carlos: 0.92, NPC_Roberto: 0.82 };
    (clean.match(/[^.!?]+[.!?]*/g) || [clean]).forEach((part) => {
      const trimmed = part.trim();
      if (!trimmed) return;
      const u = new SpeechSynthesisUtterance(trimmed);
      u.lang = 'pt-BR';
      if (voice) u.voice = voice;
      u.rate = 1.02;
      u.pitch = pitchMap[npc.id] || 1;
      window.speechSynthesis.speak(u);
    });
  }

  if ('speechSynthesis' in window) {
    window.speechSynthesis.getVoices();
    window.speechSynthesis.onvoiceschanged = () => {};
  }

  voiceBtn?.addEventListener('click', () => {
    voiceOn = !voiceOn;
    localStorage.setItem(VOICE_KEY, voiceOn ? '1' : '0');
    renderVoiceBtn();
    if (voiceOn) {
      const last = [...getHistory(activeNpc.id)].reverse().find((m) => m.role === 'model');
      if (last) speak(last.text, activeNpc, true);
    } else if ('speechSynthesis' in window) {
      window.speechSynthesis.cancel();
    }
  });
  renderVoiceBtn();

  // Microfone (fala para texto em pt-BR quando o navegador suportar)
  const SpeechRec = window.SpeechRecognition || window.webkitSpeechRecognition;
  let recognition = null;
  let listening = false;
  if (micBtn) {
    if (!SpeechRec) {
      micBtn.style.display = 'none';
    } else {
      micBtn.addEventListener('click', () => {
        if (listening && recognition) {
          recognition.stop();
          return;
        }
        recognition = new SpeechRec();
        recognition.lang = 'pt-BR';
        recognition.interimResults = false;
        listening = true;
        micBtn.textContent = '⏹';
        micBtn.classList.add('active');
        recognition.onresult = (ev) => {
          const transcript = ev.results?.[0]?.[0]?.transcript || '';
          if (transcript && inputEl) {
            inputEl.value = transcript;
            sendMessage();
          }
        };
        recognition.onend = () => {
          listening = false;
          micBtn.textContent = '🎤';
          micBtn.classList.remove('active');
        };
        recognition.onerror = () => {
          listening = false;
          micBtn.textContent = '🎤';
          micBtn.classList.remove('active');
        };
        recognition.start();
      });
    }
  }

  let historyMap = {};
  try {
    historyMap = JSON.parse(sessionStorage.getItem(RADIO_HISTORY_KEY) || '{}') || {};
  } catch (_) {
    historyMap = {};
  }

  function saveHistory() {
    try {
      sessionStorage.setItem(RADIO_HISTORY_KEY, JSON.stringify(historyMap));
    } catch (_) {}
  }

  function getHistory(npcId) {
    if (!Array.isArray(historyMap[npcId])) {
      const npc = npcs.find((n) => n.id === npcId) || activeNpc;
      historyMap[npcId] = [{ role: 'model', text: npc.saudacao }];
    }
    return historyMap[npcId];
  }

  function buildTelemetrySummary() {
    const s = getSession();
    const snap = getSimSnapshot?.() || null;
    const insp = Object.values(s.obstaculosInspecionados || {}).filter(Boolean).length;
    const corr = Object.values(s.obstaculosCorrigidos || {}).filter(Boolean).length;
    const doneKeys = Object.keys(s.missoesBlocos || {}).filter((k) => s.missoesBlocos[k] === true);
    const desTxt = snap
      ? ` | OEE=${snap.oee.global.toFixed(1)}% (Garg=${snap.gargalo}, WIP=${snap.little.wip}, SetupB=${snap.smedLinhaBSeg}s${snap.activeFailures.length ? `, CRISE=${snap.activeFailures.join('+')}` : ''})`
      : '';
    return `Squad=${s.equipe} | Cenário=${launchContext.cenario || s.cenarioAtivo || 'B1_DIAG'} | EPIs=${s.epiEquipado ? 'OK' : 'PEND'} | 5S=${insp}/8 insp, ${corr}/8 corr${desTxt} | Missões=[${doneKeys.join(',') || 'nenhuma'}]`;
  }

  function renderTabs() {
    if (!tabsEl) return;
    tabsEl.innerHTML = npcs.map((n) => `
      <button type="button" class="radio-tab ${n.id === activeNpc.id ? 'active' : ''}" data-npc="${escapeHtml(n.id)}">
        <span class="radio-dot" style="background:${escapeHtml(n.corUniforme || '#38bdf8')};"></span>
        <span>${escapeHtml(n.nome)}</span>
      </button>
    `).join('');
    tabsEl.querySelectorAll('.radio-tab').forEach((btn) => {
      btn.onclick = () => {
        const found = npcs.find((n) => n.id === btn.dataset.npc);
        if (found) selectNpc(found);
      };
    });
  }

  function renderChips() {
    if (!chipsEl) return;
    const list = QUICK_CHIPS[activeNpc.id] || [];
    chipsEl.innerHTML = list.map((q) => `
      <button type="button" class="radio-chip">${escapeHtml(q)}</button>
    `).join('');
    chipsEl.querySelectorAll('.radio-chip').forEach((btn) => {
      btn.onclick = () => {
        inputEl.value = btn.textContent;
        sendMessage();
      };
    });
  }

  function renderMessages() {
    if (!messagesEl) return;
    const list = getHistory(activeNpc.id);
    messagesEl.innerHTML = list.map((m, idx) => `
      <div class="radio-msg ${m.role === 'user' ? 'user' : 'bot'}">
        <div class="radio-msg-head">
          <span class="radio-msg-author">${m.role === 'user' ? escapeHtml(getSession().equipe) : escapeHtml(activeNpc.nome + ' · ' + activeNpc.cargo)}</span>
          ${m.role !== 'user' ? `<button type="button" class="radio-play-btn" data-msg-idx="${idx}" title="Ouvir esta fala">🔊 Ouvir</button>` : ''}
        </div>
        <div class="radio-msg-text">${escapeHtml(m.text).replace(/\n/g, '<br/>')}</div>
      </div>
    `).join('');
    messagesEl.querySelectorAll('.radio-play-btn').forEach((btn) => {
      btn.onclick = () => {
        const msg = list[Number(btn.dataset.msgIdx)];
        if (msg) speak(msg.text, activeNpc, true);
      };
    });
    messagesEl.scrollTop = messagesEl.scrollHeight;
  }

  function selectNpc(npc) {
    activeNpc = npc;
    if (headerTitle) {
      headerTitle.textContent = `📻 Rádio JOTA — ${npc.nome} (${npc.cargo})`;
    }
    if (telemetryEl) {
      telemetryEl.textContent = `Setor: ${npc.setor} · ${buildTelemetrySummary()}`;
    }
    renderTabs();
    renderChips();
    renderMessages();
  }

  async function sendMessage() {
    if (sending) return;
    const text = (inputEl?.value || '').trim();
    if (!text) return;

    const hist = getHistory(activeNpc.id);
    hist.push({ role: 'user', text });
    inputEl.value = '';
    sending = true;
    sendBtn.disabled = true;
    renderMessages();

    const loadingDiv = document.createElement('div');
    loadingDiv.className = 'radio-msg bot';
    loadingDiv.innerHTML = `<div class="radio-msg-author">${escapeHtml(activeNpc.nome)}</div><div class="radio-msg-text">Sintonizando rádio da planta...</div>`;
    messagesEl.appendChild(loadingDiv);
    messagesEl.scrollTop = messagesEl.scrollHeight;

    const cenKey = launchContext.cenario || getSession().cenarioAtivo || 'B1_DIAG';
    const cenInfo = getCenario()?.cenarios?.[cenKey];
    const telemetry = buildTelemetrySummary();

    let replyText = '';
    try {
      const controller = new AbortController();
      const timeoutId = setTimeout(() => controller.abort(), 14000);
      const resp = await fetch(JOTA_PROXY_URL, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        signal: controller.signal,
        body: JSON.stringify({
          historico: hist.slice(-10).map((m) => ({
            role: m.role === 'user' ? 'user' : 'model',
            parts: [{ text: m.text }]
          })),
          contexto: {
            persona: `${activeNpc.chefia} no Rádio Interno do Simulador 3D PraxisVirtual`,
            chefia: activeNpc.chefia,
            encCode: launchContext.enc ? `ENC ${launchContext.enc}` : cenKey,
            titulo: cenInfo?.titulo || 'Operação Industrial PraxisVirtual',
            nrs: 'NR-06, NR-10, NR-11, NR-12, NR-17, NR-23, NR-25, CONAMA 275',
            focoTecnico: `Interação direta no chão de fábrica no setor ${activeNpc.setor}. Responda no personagem da chefia, sem entregar respostas prontas.`,
            telemetriaResumo: telemetry
          }
        })
      });
      clearTimeout(timeoutId);
      const data = await resp.json();
      if (resp.ok && data?.ok && data.resposta) {
        replyText = data.resposta;
      } else {
        replyText = buildOfflineSocraticReply(activeNpc, text, getSession());
      }
    } catch (_) {
      replyText = buildOfflineSocraticReply(activeNpc, text, getSession());
    }

    hist.push({ role: 'model', text: replyText });
    saveHistory();
    sending = false;
    sendBtn.disabled = false;
    if (telemetryEl) telemetryEl.textContent = `Setor: ${activeNpc.setor} · ${buildTelemetrySummary()}`;
    renderMessages();
    speak(replyText, activeNpc);
  }

  function open(npcOrId) {
    if (npcOrId) {
      const found = typeof npcOrId === 'string'
        ? npcs.find((n) => n.id === npcOrId)
        : npcOrId;
      if (found) activeNpc = found;
    }
    isOpen = true;
    overlay?.classList.remove('hidden');
    selectNpc(activeNpc);
    const h = getHistory(activeNpc.id);
    if (h.length >= 1) speak(h[h.length - 1].text, activeNpc);
    onOpenChange?.(true);
    setTimeout(() => inputEl?.focus(), 60);
  }

  function close() {
    if (!isOpen) return;
    isOpen = false;
    if ('speechSynthesis' in window) window.speechSynthesis.cancel();
    if (listening && recognition) recognition.stop();
    overlay?.classList.add('hidden');
    onOpenChange?.(false);
  }

  closeBtn?.addEventListener('click', close);
  sendBtn?.addEventListener('click', sendMessage);
  inputEl?.addEventListener('keydown', (e) => {
    if (e.key === 'Enter' && !e.shiftKey) {
      e.preventDefault();
      sendMessage();
    }
  });

  return {
    open,
    close,
    isOpen: () => isOpen,
    refreshTelemetry() {
      if (isOpen && telemetryEl) {
        telemetryEl.textContent = `Setor: ${activeNpc.setor} · ${buildTelemetrySummary()}`;
      }
    }
  };
}
