function escapeHtml(val) {
  return String(val ?? '')
    .replace(/&/g, '&amp;')
    .replace(/</g, '&lt;')
    .replace(/>/g, '&gt;')
    .replace(/"/g, '&quot;')
    .replace(/'/g, '&#39;');
}

/**
 * Gerencia melhorias de HUD da Planta Expandida 68m × 44m:
 * - Minimapa 2D ao vivo (6 setores, jogador, NPCs Chefias e círculos [E])
 * - Rastreador Contextual de Missão (Mission Tracker recolhível)
 * - Seletor de Qualidade Gráfica (Alto / Econômico para notebooks de escola)
 * - Controles Touch automáticos para tablets/celulares
 */
export function createHudEnhancer({
  plant,
  cenario,
  launchContext,
  state,
  renderer,
  keys,
  getSession,
  getAvatar,
  getActiveInteractable,
  toggle2D
}) {
  const minimapCanvas = document.getElementById('minimap-canvas');
  const minimapBox = document.getElementById('minimap-box');
  const minimapSectorEl = document.getElementById('minimap-sector');
  const trackerBox = document.getElementById('mission-tracker');
  const trackerTitleEl = document.getElementById('tracker-title');
  const trackerListEl = document.getElementById('tracker-list');
  const trackerToggleBtn = document.getElementById('tracker-toggle');
  const qualityBtn = document.getElementById('btn-quality');
  const touchRoot = document.getElementById('touch-controls');

  const mmCtx = minimapCanvas ? minimapCanvas.getContext('2d') : null;
  const dims = plant?.meta?.dimensoes || { minX: -34, maxX: 34, minZ: -21.5, maxZ: 22.5 };
  const spanX = dims.maxX - dims.minX;
  const spanZ = dims.maxZ - dims.minZ;

  // Clique no minimapa alterna Modo 2D completo
  if (minimapBox && typeof toggle2D === 'function') {
    minimapBox.addEventListener('click', () => toggle2D());
  }

  // Botão recolher/expandir Mission Tracker
  if (trackerToggleBtn && trackerBox) {
    trackerToggleBtn.addEventListener('click', () => {
      const collapsed = trackerBox.classList.toggle('collapsed');
      trackerToggleBtn.textContent = collapsed ? '+' : '−';
    });
  }

  // Qualidade Gráfica (Alto x Econômico)
  let ecoMode = false;
  function applyQuality(isEco) {
    ecoMode = !!isEco;
    renderer.setPixelRatio(ecoMode ? 1 : Math.min(window.devicePixelRatio || 1, 2));
    renderer.shadowMap.enabled = !ecoMode;
    if (state.animRegistry?.mainLight) {
      state.animRegistry.mainLight.castShadow = !ecoMode;
    }
    renderer.shadowMap.needsUpdate = true;
    if (qualityBtn) {
      qualityBtn.textContent = ecoMode ? '⚡ Econômico' : '✨ Alto';
      qualityBtn.title = ecoMode
        ? 'Modo Econômico ativo (sombras off, 1x DPI) — clique para Alto'
        : 'Modo Alto ativo (sombras PBR) — clique para Econômico em notebooks antigos';
    }
  }
  if (qualityBtn) {
    qualityBtn.addEventListener('click', () => applyQuality(!ecoMode));
  }

  // Controles Touch automáticos em dispositivos com ponteiro grosso (tablet/celular)
  const isTouchDevice = (window.matchMedia && window.matchMedia('(pointer: coarse)').matches) ||
    ('ontouchstart' in window && window.innerWidth <= 1180);
  if (touchRoot && isTouchDevice) {
    touchRoot.classList.remove('hidden');
    const bindHold = (btnId, code) => {
      const el = document.getElementById(btnId);
      if (!el) return;
      const start = (e) => { e.preventDefault(); keys[code] = true; };
      const end = (e) => { e.preventDefault(); keys[code] = false; };
      el.addEventListener('touchstart', start, { passive: false });
      el.addEventListener('touchend', end, { passive: false });
      el.addEventListener('touchcancel', end, { passive: false });
      el.addEventListener('mousedown', start);
      el.addEventListener('mouseup', end);
      el.addEventListener('mouseleave', end);
    };
    bindHold('touch-up', 'KeyW');
    bindHold('touch-down', 'KeyS');
    bindHold('touch-left', 'KeyA');
    bindHold('touch-right', 'KeyD');

    const touchAct = document.getElementById('touch-interact');
    if (touchAct) {
      const fire = (e) => {
        e.preventDefault();
        const act = getActiveInteractable?.();
        if (act && !state.uiOpen) act.onInteract();
      };
      touchAct.addEventListener('touchstart', fire, { passive: false });
      touchAct.addEventListener('click', fire);
    }
  }

  function resolveObjectiveChecks(cen, session) {
    const mb = session.missoesBlocos || {};
    const insp = Object.values(session.obstaculosInspecionados || {}).filter(Boolean).length;
    const corr = Object.values(session.obstaculosCorrigidos || {}).filter(Boolean).length;

    switch (cen) {
      case 'B1_DIAG': return [!!session.epiEquipado, (session.distanciaAntesM || 0) >= 15, false];
      case 'B1_5S': return [!!session.epiEquipado, insp >= 8, insp >= 8];
      case 'B1_ANTES': return [session.rodadaStatus !== 'nao_iniciada', insp >= 8, (session.distanciaAntesM || 0) >= 20];
      case 'B1_DEPOIS': return [session.rodadaAtual === 'Depois', corr >= 4, corr >= 6];
      case 'B2_CONF': return [!!session.epiEquipado, !!mb.B2_CONF_OP, !!mb.B2_CONF_QUAR];
      case 'B2_POKAYOKE': return [!!session.epiEquipado, !!mb.B2_POKAYOKE, !!mb.B2_POKAYOKE];
      case 'B3_ERGO': return [!!session.epiEquipado, !!mb.B3_ERGO, !!mb.B3_ERGO];
      case 'B4_KANBAN': return [!!session.epiEquipado, !!mb.B4_KANBAN, !!mb.B4_KANBAN];
      case 'B4_SMED': return [!!session.epiEquipado, !!mb.B4_MILKRUN_SMED, !!mb.B4_MILKRUN_SMED];
      case 'B4_RESIDUOS': return [!!session.epiEquipado, !!mb.B4_RESIDUOS, !!mb.B4_RESIDUOS];
      case 'B5_SMART40': return [!!session.epiEquipado, !!mb.B5_SMART40, !!mb.B5_SMART40];
      case 'B5_CRISE': return [!!mb.B5_CRISE_INICIADA, !!(mb.B5_SMART40 && mb.B4_KANBAN && mb.B5_LOTO), !!mb.B5_CRISE];
      case 'B5_AUDIT': return [!!session.autenticado, !!(mb.B5_LOTO && mb.B5_SMART40 && mb.B4_KANBAN && mb.B2_CONF_OP), !!mb.B5_AUDIT_SCORE];
      default: return [!!session.epiEquipado, insp >= 4, corr >= 4];
    }
  }

  function updateMissionTracker() {
    if (!trackerListEl || !trackerTitleEl) return;
    const cen = launchContext.cenario || getSession().cenarioAtivo || 'B1_DIAG';
    const cenCfg = cenario?.cenarios?.[cen];
    const objetivos = plant?.objetivosCenario?.[cen] || [];
    const checks = resolveObjectiveChecks(cen, getSession());

    trackerTitleEl.textContent = cenCfg?.titulo || `Missão ${cen}`;
    trackerListEl.innerHTML = objetivos.map((txt, idx) => {
      const done = !!checks[idx];
      return `<li class="${done ? 'done' : ''}"><span>${done ? '✓' : '○'}</span> ${escapeHtml(txt)}</li>`;
    }).join('');
  }

  function findCurrentSectorName(x, z) {
    if (!plant?.sectors) return 'Planta PraxisVirtual';
    for (const sec of plant.sectors) {
      const b = sec.bounds;
      if (x >= b.minX && x <= b.maxX && z >= b.minZ && z <= b.maxZ) {
        return sec.nome;
      }
    }
    return 'Corredor Fabril';
  }

  let frameCounter = 0;
  function updateMinimap(elapsed) {
    if (!mmCtx || !minimapCanvas) return;
    frameCounter++;
    if (frameCounter % 2 !== 0) return; // 30Hz para economizar CPU mantendo fluidez

    const w = minimapCanvas.width;
    const h = minimapCanvas.height;
    const padPx = 8;
    const mapX = (wx) => padPx + ((wx - dims.minX) / spanX) * (w - padPx * 2);
    const mapZ = (wz) => padPx + ((wz - dims.minZ) / spanZ) * (h - padPx * 2);

    mmCtx.fillStyle = '#09111f';
    mmCtx.fillRect(0, 0, w, h);

    // 6 Setores
    (plant?.sectors || []).forEach((sec) => {
      const x1 = mapX(sec.bounds.minX);
      const y1 = mapZ(sec.bounds.minZ);
      const x2 = mapX(sec.bounds.maxX);
      const y2 = mapZ(sec.bounds.maxZ);
      mmCtx.fillStyle = `${sec.cor}22`;
      mmCtx.fillRect(x1, y1, x2 - x1, y2 - y1);
      mmCtx.strokeStyle = `${sec.cor}88`;
      mmCtx.lineWidth = 1;
      mmCtx.strokeRect(x1, y1, x2 - x1, y2 - y1);

      mmCtx.fillStyle = '#cbd5e1';
      mmCtx.font = 'bold 8px Segoe UI, sans-serif';
      mmCtx.fillText(sec.id.split('_')[0], x1 + 3, y1 + 10);
    });

    // Linhas A, B e C
    (cenario?.linhas || []).forEach((ln) => {
      const lx = mapX(ln.x - ln.largura / 2);
      const lz = mapZ(ln.z - ln.comprimento / 2);
      const lw = Math.max(4, (ln.largura / spanX) * (w - padPx * 2));
      const lh = Math.max(10, (ln.comprimento / spanZ) * (h - padPx * 2));
      const reg = state.animRegistry?.lines?.[ln.id];
      mmCtx.fillStyle = reg?.status === 'parada' ? '#ef4444' : (reg?.status === 'alerta' ? '#f59e0b' : '#475569');
      mmCtx.fillRect(lx, lz, lw, lh);
    });

    // Pontos interativos [E] e NPCs
    const pulse = 0.5 + 0.5 * Math.sin(elapsed * 4.5);
    state.interactables.forEach((it) => {
      const ix = mapX(it.x);
      const iz = mapZ(it.z);
      if (it.kind === 'npc') {
        mmCtx.fillStyle = '#a855f7';
        mmCtx.beginPath();
        mmCtx.arc(ix, iz, 3.2, 0, Math.PI * 2);
        mmCtx.fill();
      } else {
        const isMission = it.id.startsWith('Mission_') || it.id === 'Trigger_Vestiario';
        mmCtx.fillStyle = isMission ? '#22d3ee' : '#f59e0b';
        mmCtx.beginPath();
        mmCtx.arc(ix, iz, isMission ? 2.6 + pulse * 1.1 : 1.9, 0, Math.PI * 2);
        mmCtx.fill();
      }
    });

    // Rebocador Milk Run animado no Minimapa
    const mrPos = state.animRegistry?.milkRun?.getPosition?.();
    if (mrPos) {
      mmCtx.fillStyle = '#facc15';
      mmCtx.fillRect(mapX(mrPos.x) - 3, mapZ(mrPos.z) - 2, 6, 4);
    }

    // Avatar do jogador + seta de direção
    const avatar = getAvatar?.();
    if (avatar) {
      const px = avatar.root.position.x;
      const pz = avatar.root.position.z;
      const mx = mapX(px);
      const mz = mapZ(pz);
      const ang = avatar.visual.rotation.y;

      mmCtx.fillStyle = '#22c55e';
      mmCtx.beginPath();
      mmCtx.arc(mx, mz, 4.2, 0, Math.PI * 2);
      mmCtx.fill();
      mmCtx.strokeStyle = '#ffffff';
      mmCtx.lineWidth = 1.5;
      mmCtx.beginPath();
      mmCtx.moveTo(mx, mz);
      mmCtx.lineTo(mx + Math.sin(ang) * 9, mz + Math.cos(ang) * 9);
      mmCtx.stroke();

      if (minimapSectorEl) {
        minimapSectorEl.textContent = findCurrentSectorName(px, pz);
      }
    }
  }

  updateMissionTracker();

  return {
    updateMissionTracker,
    updateMinimap,
    applyQuality
  };
}
