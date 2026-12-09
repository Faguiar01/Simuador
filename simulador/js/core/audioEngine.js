/**
 * Motor de Áudio Espacial 3D Procedural (Web Audio API — 100% gratuito, zero arquivos .mp3)
 * Gera paisagem sonora industrial realista com atenuação por distância do avatar:
 * - Esteiras A/B/C (zumbido contínuo proporcional ao número de linhas operando)
 * - Painel Elétrico LOTO 380V (zumbido 60Hz que silencia no bloqueio NR-10/NR-12)
 * - Carrinho Milk Run (bip suave de aproximação)
 * - Sirene Andon em paradas/crise e efeitos táteis (EPI, QR e-Kanban, pneumático, disjuntor).
 */

const MUTE_KEY = 'praxisvirtual_audio_muted_v1';

export function createAudioEngine() {
  let ctx = null;
  let masterGain = null;
  let beltGain = null;
  let lotoGain = null;
  let unlocked = false;
  let muted = localStorage.getItem(MUTE_KEY) === '1';
  let alarmCooldown = 0;
  let chimeCooldown = 0;

  function ensureContext() {
    if (unlocked || muted) return;
    const AudioCtx = window.AudioContext || window.webkitAudioContext;
    if (!AudioCtx) return;

    try {
      ctx = new AudioCtx();
      masterGain = ctx.createGain();
      masterGain.gain.value = muted ? 0 : 0.45;
      masterGain.connect(ctx.destination);

      // 1. Paisagem de esteiras industriais (ruído filtrado + motor 88Hz suave)
      const bufSize = ctx.sampleRate * 2;
      const noiseBuf = ctx.createBuffer(1, bufSize, ctx.sampleRate);
      const out = noiseBuf.getChannelData(0);
      let lastOut = 0;
      for (let i = 0; i < bufSize; i++) {
        const white = Math.random() * 2 - 1;
        out[i] = (lastOut + 0.04 * white) / 1.04;
        lastOut = out[i];
      }
      const noiseSrc = ctx.createBufferSource();
      noiseSrc.buffer = noiseBuf;
      noiseSrc.loop = true;

      const beltFilter = ctx.createBiquadFilter();
      beltFilter.type = 'bandpass';
      beltFilter.frequency.value = 185;
      beltFilter.Q.value = 0.85;

      const motorOsc = ctx.createOscillator();
      motorOsc.type = 'triangle';
      motorOsc.frequency.value = 88;
      const motorSubGain = ctx.createGain();
      motorSubGain.gain.value = 0.14;

      beltGain = ctx.createGain();
      beltGain.gain.value = 0.001;

      noiseSrc.connect(beltFilter);
      beltFilter.connect(beltGain);
      motorOsc.connect(motorSubGain);
      motorSubGain.connect(beltGain);
      beltGain.connect(masterGain);

      noiseSrc.start();
      motorOsc.start();

      // 2. Zumbido elétrico 60Hz / 120Hz do Painel LOTO 380V (Ala Oeste)
      const lotoOsc1 = ctx.createOscillator();
      lotoOsc1.type = 'sawtooth';
      lotoOsc1.frequency.value = 60;
      const lotoOsc2 = ctx.createOscillator();
      lotoOsc2.type = 'sine';
      lotoOsc2.frequency.value = 120;
      const lotoFilter = ctx.createBiquadFilter();
      lotoFilter.type = 'lowpass';
      lotoFilter.frequency.value = 240;

      lotoGain = ctx.createGain();
      lotoGain.gain.value = 0.0001;

      lotoOsc1.connect(lotoFilter);
      lotoOsc2.connect(lotoFilter);
      lotoFilter.connect(lotoGain);
      lotoGain.connect(masterGain);

      lotoOsc1.start();
      lotoOsc2.start();

      unlocked = true;
    } catch (err) {
      console.warn('[PraxisVirtual] Web Audio indisponível:', err);
    }
  }

  function unlock() {
    if (!unlocked && !muted) ensureContext();
    if (ctx && ctx.state === 'suspended') {
      ctx.resume().catch(() => {});
    }
  }

  function setMuted(flag) {
    muted = Boolean(flag);
    localStorage.setItem(MUTE_KEY, muted ? '1' : '0');
    if (!muted) unlock();
    if (masterGain && ctx) {
      masterGain.gain.setTargetAtTime(muted ? 0 : 0.45, ctx.currentTime, 0.06);
    }
    return muted;
  }

  function tone(freq, dur, type = 'sine', vol = 0.16, delay = 0) {
    if (muted) return;
    unlock();
    if (!ctx || !masterGain) return;
    const now = ctx.currentTime + delay;
    const osc = ctx.createOscillator();
    const g = ctx.createGain();
    osc.type = type;
    osc.frequency.setValueAtTime(freq, now);
    g.gain.setValueAtTime(0.0001, now);
    g.gain.exponentialRampToValueAtTime(vol, now + 0.015);
    g.gain.exponentialRampToValueAtTime(0.0001, now + dur);
    osc.connect(g);
    g.connect(masterGain);
    osc.start(now);
    osc.stop(now + dur + 0.02);
  }

  function playEpiClick() {
    tone(520, 0.09, 'triangle', 0.14, 0);
    tone(780, 0.14, 'sine', 0.16, 0.08);
  }

  function playScanBeep() {
    tone(1860, 0.06, 'square', 0.08, 0);
    tone(2380, 0.09, 'square', 0.08, 0.07);
  }

  function playSuccessChime() {
    tone(523.25, 0.14, 'triangle', 0.14, 0);
    tone(659.25, 0.14, 'triangle', 0.14, 0.11);
    tone(783.99, 0.24, 'triangle', 0.16, 0.22);
  }

  function playLotoBreaker(locked = true) {
    tone(locked ? 140 : 210, 0.14, 'sawtooth', 0.20, 0);
    tone(locked ? 95 : 290, 0.18, 'square', 0.14, 0.10);
    if (locked) tone(980, 0.07, 'triangle', 0.12, 0.22); // clique metálico do cadeado
  }

  function playPneumaticHiss() {
    if (muted) return;
    unlock();
    if (!ctx || !masterGain) return;
    const dur = 0.24;
    const len = Math.floor(ctx.sampleRate * dur);
    const buf = ctx.createBuffer(1, len, ctx.sampleRate);
    const data = buf.getChannelData(0);
    for (let i = 0; i < len; i++) data[i] = (Math.random() * 2 - 1) * (1 - i / len);
    const src = ctx.createBufferSource();
    src.buffer = buf;
    const hp = ctx.createBiquadFilter();
    hp.type = 'highpass';
    hp.frequency.value = 1800;
    const g = ctx.createGain();
    g.gain.value = 0.14;
    src.connect(hp); hp.connect(g); g.connect(masterGain);
    src.start();
  }

  function playAndonAlarm(severity = 'danger') {
    if (muted || alarmCooldown > 0) return;
    alarmCooldown = severity === 'danger' ? 1.8 : 2.5;
    if (severity === 'danger') {
      tone(880, 0.16, 'sawtooth', 0.11, 0);
      tone(660, 0.18, 'sawtooth', 0.11, 0.18);
      tone(880, 0.16, 'sawtooth', 0.11, 0.38);
    } else {
      tone(620, 0.14, 'triangle', 0.09, 0);
      tone(520, 0.16, 'triangle', 0.08, 0.18);
    }
  }

  function playMilkRunChime() {
    if (muted || chimeCooldown > 0) return;
    chimeCooldown = 4.2;
    tone(1046, 0.09, 'sine', 0.07, 0);
    tone(1318, 0.11, 'sine', 0.07, 0.12);
  }

  function update(dt, playerPos, linesState = {}, lotoLocked = false, milkRunPos = null) {
    if (alarmCooldown > 0) alarmCooldown -= dt;
    if (chimeCooldown > 0) chimeCooldown -= dt;
    if (!unlocked || muted || !ctx || !playerPos) return;

    // 1. Atenuação espacial das esteiras A (-11.5,3.5), B (0,3.5), C (11.5,3.5)
    const centers = [
      { id: 'Linha_A', x: -11.5, z: 3.5 },
      { id: 'Linha_B', x: 0.0, z: 3.5 },
      { id: 'Linha_C', x: 11.5, z: 3.5 }
    ];
    let beltEnergy = 0;
    centers.forEach((c) => {
      const st = linesState[c.id]?.status || 'normal';
      const mult = st === 'normal' ? 1.0 : (st === 'alerta' ? 0.35 : 0.0);
      const d = Math.hypot(playerPos.x - c.x, playerPos.z - c.z);
      const att = Math.max(0, 1 - d / 26);
      beltEnergy += att * att * mult;
    });
    const targetBelt = Math.min(0.24, 0.015 + beltEnergy * 0.14);
    beltGain.gain.setTargetAtTime(targetBelt, ctx.currentTime, 0.15);

    // 2. Atenuação do Painel LOTO 380V (-29.8, -6.5)
    const distLoto = Math.hypot(playerPos.x - (-29.8), playerPos.z - (-6.5));
    const targetLoto = lotoLocked ? 0.0001 : Math.max(0.0001, (1 - distLoto / 13) * 0.075);
    lotoGain.gain.setTargetAtTime(targetLoto, ctx.currentTime, 0.12);

    // 3. Bip suave de aproximação do Milk Run
    if (milkRunPos) {
      const dMr = Math.hypot(playerPos.x - milkRunPos.x, playerPos.z - milkRunPos.z);
      if (dMr < 4.5) playMilkRunChime();
    }
  }

  return {
    unlock,
    setMuted,
    isMuted: () => muted,
    update,
    playEpiClick,
    playScanBeep,
    playSuccessChime,
    playLotoBreaker,
    playPneumaticHiss,
    playAndonAlarm,
    playMilkRunChime
  };
}
