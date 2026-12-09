import * as THREE from 'three';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import {
  createInitialSession, loadFromLocalStorage, saveToLocalStorage,
  evaluateCriteria, computeDowntimeSummary, triggerDownload
} from './dataEngine.js';
import {
  buildWarehouse, buildGate, buildConveyorLine, buildObstacle, buildAvatar, createInteractPad
} from './sceneBuilder.js';
import { buildPlantExpansion } from './plantExpansion.js';
import { createSpatialPhysics } from './core/spatialPhysics.js';
import { buildCampusSectors } from './core/sectorBuilder.js';
import { buildChefiaNPCs } from './core/npcManagers.js';
import { createJotaRadio } from './core/jotaRadio.js';
import { createHudEnhancer } from './core/hudEnhancer.js';
import { buildLineOperators } from './core/avatarFactory.js';
import { createAudioEngine } from './core/audioEngine.js';
import { createSimEngine } from './core/simEngine.js';
import { createAnalyticsDrawer } from './core/analyticsDrawer.js';
import { initScenarioMissions, syncScenarioMissionPads } from './scenarioMissions.js';
import { createIHMManager } from './ihmManager.js';

// Parâmetros vindos do Portal (ex.: ?enc=12&cenario=B4_KANBAN)
const urlParams = new URLSearchParams(window.location.search);
const launchContext = {
  enc: urlParams.get('enc') ? urlParams.get('enc').padStart(2, '0') : null,
  cenario: urlParams.get('cenario') || null,
  embedded: window.self !== window.top
};

const state = {
  mode2D: false,
  uiOpen: false,
  timeScale: 1,
  telemetryTimer: 0,
  launchContext,
  colliders: [],
  interactables: [],
  floorPads: [],
  triggerPads: {},
  gates: {},
  obstaclesMap: {},
  animRegistry: { lines: {}, epiMarker: null },
  spaghettiPoints: [],
  activeEventBannerTimer: 0
};

let cenario = null;
let plant = null;
let physics = null;
let npcControllers = [];
let lineOperators = [];
let jotaRadio = null;
let hudEnhancer = null;
let analyticsDrawer = null;
let simEngine = null;
const audioEngine = createAudioEngine();
let liveBoardTimer = 0;

const savedLocal = loadFromLocalStorage();
let session = savedLocal || createInitialSession();
let avatarObj = null;
let activeInteractable = null;

// HUD DOM
const hudSquad = document.getElementById('hud-squad');
const hudRound = document.getElementById('hud-round');
const hudClock = document.getElementById('hud-clock');
const hudDistance = document.getElementById('hud-distance');
const hudEpi = document.getElementById('hud-epi');
const hudObs = document.getElementById('hud-obs');
const hudOee = document.getElementById('hud-oee');
const hudFps = document.getElementById('hud-fps');
const btnToggle2D = document.getElementById('btn-toggle-2d');
const btnTurno = document.getElementById('btn-turno');
const btnJotaRadio = document.getElementById('btn-jota-radio');
const btnAnalytics = document.getElementById('btn-analytics');
const btnAudioToggle = document.getElementById('btn-audio-toggle');
const interactPrompt = document.getElementById('interact-prompt');
const interactLabel = document.getElementById('interact-label');
const eventToast = document.getElementById('event-toast');

document.title = launchContext.enc
  ? `PraxisVirtual Pro • ENC ${launchContext.enc}`
  : 'PraxisVirtual Pro • SENAI / MSEP';

const hudBrand = document.querySelector('#hud-top .brand');
if (hudBrand && (launchContext.enc || launchContext.cenario)) {
  const encTag = document.createElement('span');
  encTag.className = 'meta-tag';
  encTag.id = 'hud-enc';
  encTag.style.borderColor = 'rgba(34, 211, 238, 0.55)';
  encTag.style.color = '#22d3ee';
  const parts = [];
  if (launchContext.enc) parts.push(`ENC ${launchContext.enc}`);
  if (launchContext.cenario) parts.push(launchContext.cenario);
  encTag.textContent = parts.join(' · ');
  hudBrand.appendChild(encTag);
}

// Renderer PBR
const container = document.getElementById('viewport');
const renderer = new THREE.WebGLRenderer({ antialias: true, powerPreference: 'high-performance' });
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.06;
container.appendChild(renderer.domElement);

const scene = new THREE.Scene();
scene.background = new THREE.Color(0x1b2636);
scene.fog = new THREE.Fog(0x1b2636, 56, 128);

const pmremGenerator = new THREE.PMREMGenerator(renderer);
scene.environment = pmremGenerator.fromScene(new RoomEnvironment(), 0.04).texture;

const camera3D = new THREE.PerspectiveCamera(52, window.innerWidth / window.innerHeight, 0.1, 175);
camera3D.name = 'Avatar_Camera';

function createOrthoCamera() {
  const aspect = window.innerWidth / window.innerHeight;
  const viewH = 49;
  const viewW = Math.max(viewH * aspect, 72);
  const actualH = viewW / aspect;
  const cam = new THREE.OrthographicCamera(-viewW / 2, viewW / 2, actualH / 2, -actualH / 2, 0.5, 110);
  cam.position.set(0, 52, 0.5);
  cam.up.set(0, 0, -1);
  cam.lookAt(0, 0, 0.5);
  return cam;
}
let camera2D = createOrthoCamera();

// Colisões AABB 2D delegadas ao motor espacial modular (spatialPhysics.js)
function addCollider(id, x, z, width, depth, active = true) {
  if (physics) {
    const col = physics.addCollider(id, x, z, width, depth, active);
    state.colliders = physics.colliders;
    return col;
  }
  const col = { id, minX: x - width / 2, maxX: x + width / 2, minZ: z - depth / 2, maxZ: z + depth / 2, active };
  state.colliders.push(col);
  return col;
}

let epiWarnCooldown = 0;
let gateWarnCooldown = 0;
function collidesAt(x, z, radius = 0.42) {
  if (!physics) return false;
  const hit = physics.checkCollision(x, z, radius);
  if (!hit.blocked) return false;

  if (hit.colliderId === 'Portao_Bloco1_EPI' && !session.epiEquipado && epiWarnCooldown <= 0) {
    epiWarnCooldown = 3.0;
    session.violacoesEPI++;
    evaluateCriteria(session, cenario);
    saveToLocalStorage(session);
    showToast('BLOQUEIO NR-6: Pise no círculo [E] da Central de EPIs no Vestiário antes de entrar na fábrica! (Registrado em C1)', 'danger');
  } else if ((hit.colliderId === 'Portao_Bloco2' || hit.colliderId === 'Portao_Bloco4') && gateWarnCooldown <= 0) {
    gateWarnCooldown = 3.0;
    showToast('Setor bloqueado neste cenário. Siga os círculos [E] ativos no Minimapa.', 'warn');
  }
  return true;
}

function showToast(msg, type = 'warn') {
  eventToast.textContent = msg;
  eventToast.className = `toast-${type}`;
  eventToast.classList.remove('hidden');
  state.activeEventBannerTimer = 5.0;
}

// Diagrama Espaguete 3D/2D
let spaghettiMesh = null;
const spaghettiMat = new THREE.MeshBasicMaterial({ color: 0x22d3ee, side: THREE.DoubleSide, transparent: true, opacity: 0.92 });

function updateSpaghettiGeometry() {
  const pts = state.spaghettiPoints;
  if (spaghettiMesh) {
    scene.remove(spaghettiMesh);
    spaghettiMesh.geometry.dispose();
    spaghettiMesh = null;
  }
  if (pts.length < 2) return;

  const halfW = 0.065;
  const vertices = [];
  const indices = [];

  for (let i = 0; i < pts.length; i++) {
    const curr = pts[i];
    const prev = pts[Math.max(0, i - 1)];
    const next = pts[Math.min(pts.length - 1, i + 1)];
    const tx = next.x - prev.x;
    const tz = next.z - prev.z;
    const len = Math.hypot(tx, tz) || 1;
    const nx = -tz / len;
    const nz = tx / len;

    vertices.push(curr.x + nx * halfW, 0.045, curr.z + nz * halfW);
    vertices.push(curr.x - nx * halfW, 0.045, curr.z - nz * halfW);

    if (i < pts.length - 1) {
      const base = i * 2;
      indices.push(base, base + 1, base + 2, base + 1, base + 3, base + 2);
    }
  }

  const geo = new THREE.BufferGeometry();
  geo.setAttribute('position', new THREE.Float32BufferAttribute(vertices, 3));
  geo.setIndex(indices);
  spaghettiMesh = new THREE.Mesh(geo, spaghettiMat);
  scene.add(spaghettiMesh);
}

function exportSpaghettiPNG() {
  const prev2D = state.mode2D;
  if (!prev2D) set2DMode(true);
  renderer.render(scene, camera2D);

  const out = document.createElement('canvas');
  out.width = renderer.domElement.width;
  out.height = renderer.domElement.height;
  const ctx2d = out.getContext('2d');
  ctx2d.drawImage(renderer.domElement, 0, 0);

  ctx2d.fillStyle = 'rgba(15, 23, 42, 0.88)';
  ctx2d.fillRect(16, 16, 680, 74);
  ctx2d.strokeStyle = '#22d3ee';
  ctx2d.lineWidth = 2;
  ctx2d.strokeRect(16, 16, 680, 74);
  ctx2d.fillStyle = '#f8fafc';
  ctx2d.font = 'bold 20px Segoe UI, sans-serif';
  ctx2d.fillText('DIAGRAMA ESPAGUETE — PraxisVirtual Pro (68m × 44m)', 30, 46);
  const dist = session.rodadaAtual === 'Antes' ? session.distanciaAntesM : session.distanciaDepoisM;
  const tagEnc = launchContext.enc ? `ENC ${launchContext.enc}` : 'Bloco1';
  ctx2d.fillStyle = '#38bdf8';
  ctx2d.font = '15px Segoe UI, sans-serif';
  ctx2d.fillText(`Equipe: ${session.equipe} | ${tagEnc} | Rodada: ${session.rodadaAtual} | Distância: ${dist.toFixed(1).replace('.', ',')} m`, 30, 74);

  out.toBlob((blob) => {
    triggerDownload(blob, `PraxisVirtual_Espaguete_${session.equipe}_${tagEnc}_${session.rodadaAtual}.png`);
  }, 'image/png');

  if (!prev2D) set2DMode(false);
}

function exportCleanFloorplanPNG() {
  const prev2D = state.mode2D;
  const prevSpaghettiVis = spaghettiMesh ? spaghettiMesh.visible : false;
  if (spaghettiMesh) spaghettiMesh.visible = false;
  if (!prev2D) set2DMode(true);
  renderer.render(scene, camera2D);

  const out = document.createElement('canvas');
  out.width = renderer.domElement.width;
  out.height = renderer.domElement.height;
  const ctx2d = out.getContext('2d');
  ctx2d.drawImage(renderer.domElement, 0, 0);

  ctx2d.fillStyle = 'rgba(15, 23, 42, 0.90)';
  ctx2d.fillRect(16, 16, 700, 74);
  ctx2d.strokeStyle = '#10b981';
  ctx2d.lineWidth = 2;
  ctx2d.strokeRect(16, 16, 700, 74);
  ctx2d.fillStyle = '#f8fafc';
  ctx2d.font = 'bold 20px Segoe UI, sans-serif';
  ctx2d.fillText('PLANTA BAIXA 2D — PraxisVirtual Pro (Mapa de Riscos)', 30, 46);
  ctx2d.fillStyle = '#34d399';
  ctx2d.font = '15px Segoe UI, sans-serif';
  ctx2d.fillText(`Equipe: ${session.equipe} | Campus 68m × 44m (6 Setores) | SENAI/SC Joinville Norte`, 30, 74);

  out.toBlob((blob) => {
    triggerDownload(blob, `PraxisVirtual_Planta2D_${session.equipe}.png`);
  }, 'image/png');

  if (spaghettiMesh) spaghettiMesh.visible = prevSpaghettiVis;
  if (!prev2D) set2DMode(false);
}

function refreshAndon40Board() {
  const resumo = cenario ? computeDowntimeSummary(session, cenario) : { reducaoPct: 0 };
  const snap = simEngine?.getSnapshot?.() || null;
  if (snap) {
    session.oeeSnapshot = {
      oee: snap.oee.global,
      disponibilidade: snap.oee.disponibilidade,
      performance: snap.oee.performance,
      qualidade: snap.oee.qualidade,
      wipMedio: snap.little.wip,
      leadTimeMin: snap.little.leadTimeMin,
      gargalo: snap.gargalo,
      smedLinhaBSeg: snap.smedLinhaBSeg
    };
  }
  if (typeof state.animRegistry.updateAndon40 === 'function') {
    state.animRegistry.updateAndon40({
      lineA: state.animRegistry.lines?.Linha_A?.status || 'normal',
      lineB: state.animRegistry.lines?.Linha_B?.status || 'normal',
      lineC: state.animRegistry.lines?.Linha_C?.status || 'normal',
      desA: snap?.lines?.Linha_A?.state,
      desB: snap?.lines?.Linha_B?.state,
      desC: snap?.lines?.Linha_C?.state,
      bufA: snap?.lines?.Linha_A?.inputBuffer,
      bufC: snap?.lines?.Linha_C?.inputBuffer,
      smedSeg: snap?.smedLinhaBSeg ?? 150,
      oeeGlobal: snap?.oee?.global ?? 0,
      gargalo: snap?.gargalo || 'Linha_B',
      wip: snap?.little?.wip ?? 0,
      leadTimeMin: snap?.little?.leadTimeMin ?? 0,
      activeFailures: snap?.activeFailures?.length || 0,
      reducaoPct: resumo.reducaoPct || 0,
      smart40: !!session.missoesBlocos?.B5_SMART40
    });
  }
  if (snap && state.animRegistry.smart40Lab?.updateTelemetry) {
    state.animRegistry.smart40Lab.updateTelemetry(snap);
  }
  if (hudOee && snap) {
    hudOee.textContent = `${snap.oee.global.toFixed(1)}%`;
    hudOee.className = `value ${snap.oee.global >= 75 ? 'status-ok' : (snap.oee.global >= 55 ? 'status-warn' : 'status-danger')}`;
  }
}

function buildDeterministicSeed() {
  const base = cenario?.meta?.seed || 'B1_SEED_2027';
  const cen = launchContext.cenario || session.cenarioAtivo || 'B1_DIAG';
  return `${base}_${session.equipe || 'Squad_01'}_${cen}`;
}

const appContext = {
  state,
  audioEngine,
  get simEngine() { return simEngine; },
  get analyticsDrawer() { return analyticsDrawer; },
  get cenario() { return cenario; },
  get session() { return session; },
  syncUI,
  syncWorldFromSession,
  exportSpaghettiPNG,
  exportCleanFloorplanPNG,
  showToast,
  clearKeys,
  applyAvatarPreset(presetId) {
    session.avatarPreset = presetId || 'ana_fem';
    if (avatarObj?.applyPreset) avatarObj.applyPreset(session.avatarPreset);
    saveToLocalStorage(session);
  },
  resetFiredEvents() {
    firedEvents.clear();
    if (simEngine) {
      session.seed = buildDeterministicSeed();
      simEngine.reset(session.seed);
      simEngine.syncModifiers(session);
    }
  },
  resetSessionInMemory(freshSession) {
    session = freshSession;
    session.cenarioAtivo = launchContext.cenario || 'B1_DIAG';
    session.seed = buildDeterministicSeed();
    firedEvents.clear();
    if (simEngine) {
      simEngine.reset(session.seed);
      simEngine.syncModifiers(session);
    }
    if (avatarObj && cenario) {
      avatarObj.root.position.set(cenario.avatar.spawn.x, 0, cenario.avatar.spawn.z);
    }
    syncWorldFromSession();
  },
  applyLoadedSession(loadedSession, integrityOk) {
    session = loadedSession;
    session.autenticado = true;
    firedEvents.clear();
    if (session.avatarPreset && avatarObj?.applyPreset) {
      avatarObj.applyPreset(session.avatarPreset);
    }
    if (simEngine) {
      simEngine.reset(session.seed || buildDeterministicSeed());
      simEngine.syncModifiers(session);
    }
    saveToLocalStorage(session);
    syncWorldFromSession();
    showToast(
      integrityOk
        ? `Estado .simlab carregado com sucesso (${session.equipe}).`
        : `ALERTA: Arquivo .simlab com integridade SHA-256 comprometida (${session.equipe}).`,
      integrityOk ? 'ok' : 'danger'
    );
  }
};

const ihm = createIHMManager(appContext);

function syncUI() {
  hudSquad.textContent = session.equipe;
  const prefixoBloco = launchContext.cenario ? launchContext.cenario.split('_')[0] : 'B1';
  hudRound.textContent = `${prefixoBloco} · ${session.rodadaAtual.toUpperCase()}`;
  const dist = session.rodadaAtual === 'Antes' ? session.distanciaAntesM : session.distanciaDepoisM;
  hudDistance.textContent = `${(dist || 0).toFixed(1).replace('.', ',')} m`;
  hudEpi.textContent = session.epiEquipado ? 'CONFORME' : 'PENDENTE';
  hudEpi.className = session.epiEquipado ? 'value status-ok' : 'value status-warn';
  const insp = Object.values(session.obstaculosInspecionados).filter(Boolean).length;
  const fix = Object.values(session.obstaculosCorrigidos).filter(Boolean).length;
  hudObs.textContent = session.rodadaAtual === 'Antes' ? `${insp}/8 INSP.` : `${fix}/8 CORR.`;

  const remaining = Math.max(0, (cenario?.meta.duracaoTurnoSeg || 600) - Math.floor(session.tempoDecorridoSeg));
  const mm = String(Math.floor(remaining / 60)).padStart(2, '0');
  const ss = String(remaining % 60).padStart(2, '0');
  hudClock.textContent = `${mm}:${ss}`;

  hudEnhancer?.updateMissionTracker();
  jotaRadio?.refreshTelemetry();
}

function syncWorldFromSession() {
  if (avatarObj) avatarObj.epiGroup.visible = !!session.epiEquipado;
  if (state.animRegistry.epiMarker) state.animRegistry.epiMarker.visible = !session.epiEquipado;

  if (state.triggerPads['Trigger_Vestiario']) {
    state.triggerPads['Trigger_Vestiario'].setState(session.epiEquipado ? 'green' : 'cyan');
  }

  if (launchContext.cenario) {
    session.cenarioAtivo = launchContext.cenario;
  }

  const cenKey = launchContext.cenario;
  const cenCfg = cenKey && cenario?.cenarios?.[cenKey];
  const allowedGates = cenCfg && Array.isArray(cenCfg.portoesLiberados)
    ? new Set(cenCfg.portoesLiberados)
    : null;

  Object.values(state.gates).forEach((g) => {
    const unlockedByScenario = !allowedGates || allowedGates.has(g.cfg.id) || (session.blocosLiberados || []).includes(g.cfg.bloco);
    const open = unlockedByScenario && !!session.epiEquipado;
    g.isOpen = open;
    g.collider.active = !open;
    g.beaconMat.color.setHex(open ? 0x22c55e : 0xef4444);
    g.beaconMat.emissive.setHex(open ? 0x22c55e : 0xef4444);
  });

  Object.values(state.obstaclesMap).forEach((o) => {
    const fixed = !!session.obstaculosCorrigidos[o.cfg.id];
    const insp = !!session.obstaculosInspecionados[o.cfg.id];
    o.problemGroup.visible = !fixed;
    o.fixedGroup.visible = fixed;
    o.collider.active = !fixed && o.hasSolidBlock;
    o.marker.visible = !fixed;
    o.markerMat.color.setHex(insp ? 0x38bdf8 : 0xf59e0b);
    o.markerMat.emissive.setHex(insp ? 0x38bdf8 : 0xf59e0b);

    if (o.floorPad) {
      if (fixed) o.floorPad.setState('green');
      else if (insp) o.floorPad.setState('cyan');
      else o.floorPad.setState('amber');
    }
  });

  // Sincronização reativa 3D dos novos equipamentos dos Blocos 2 a 5
  const mb = session.missoesBlocos || {};
  if (state.animRegistry.b2QuarantineExtra) {
    state.animRegistry.b2QuarantineExtra.visible = !!(mb.B2_CONF_OP || mb.B2_CONF_QUAR);
  }
  if (state.animRegistry.lotoPanel) {
    state.animRegistry.lotoPanel.setLocked(!!mb.B5_LOTO);
  }
  if (state.animRegistry.smart40Lab) {
    state.animRegistry.smart40Lab.setActive(!!mb.B5_SMART40);
  }
  if (state.animRegistry.ergoCell) {
    const ec = mb.B3_ERGO_CONFIG;
    state.animRegistry.ergoCell.applyConfig(
      ec
        ? { alturaCm: ec.alturaCm, temCarrinho: ec.transporte !== 'manual' }
        : { alturaCm: mb.B3_ERGO ? 88 : 28, temCarrinho: !!mb.B3_ERGO }
    );
  }
  if (simEngine) {
    simEngine.syncModifiers(session);
  }
  refreshAndon40Board();

  const fallbackPos = avatarObj
    ? { x: avatarObj.root.position.x, z: avatarObj.root.position.z }
    : { x: -12.0, z: -17.6 };
  state.spaghettiPoints = session.rodadaAtual === 'Antes'
    ? (session.spaghettiAntes?.length ? session.spaghettiAntes : [fallbackPos])
    : (session.spaghettiDepois?.length ? session.spaghettiDepois : [fallbackPos]);
  updateSpaghettiGeometry();
  syncScenarioMissionPads(session);
  syncUI();
}

// Controles
const keys = {};
function clearKeys() {
  Object.keys(keys).forEach((k) => { keys[k] = false; });
}
let dirtySave = false;
let autosaveAccum = 0;
function flushPendingSave() {
  if (dirtySave) {
    saveToLocalStorage(session);
    dirtySave = false;
    autosaveAccum = 0;
  }
}
window.addEventListener('blur', clearKeys);
window.addEventListener('pagehide', flushPendingSave);
window.addEventListener('beforeunload', flushPendingSave);

let camYaw = 3.02;
let camPitch = 0.25;
let camDist = 3.9;
let isDragging = false;
let prevMouse = { x: 0, y: 0 };

function updateCamera3D() {
  if (!avatarObj) return;
  const p = avatarObj.root.position;
  const horiz = camDist * Math.cos(camPitch);
  const vert = camDist * Math.sin(camPitch);
  const inOffice = p.z < -12.3;
  const dims = plant?.meta?.dimensoes || { minX: -34, maxX: 34, minZ: -21.5, maxZ: 22.5 };

  const minX = inOffice ? -19.2 : dims.minX + 0.8;
  const maxX = inOffice ? -6.5 : dims.maxX - 0.8;
  const minZ = inOffice ? -20.9 : -11.9;
  const maxZ = inOffice ? -12.6 : dims.maxZ - 0.8;

  const camX = THREE.MathUtils.clamp(p.x + horiz * Math.sin(camYaw), minX, maxX);
  const camY = THREE.MathUtils.clamp(p.y + 1.52 + vert, 0.6, inOffice ? 3.3 : 7.0);
  const camZ = THREE.MathUtils.clamp(p.z + horiz * Math.cos(camYaw), minZ, maxZ);
  camera3D.position.set(camX, camY, camZ);
  camera3D.lookAt(p.x, p.y + 1.38, p.z);
}

function set2DMode(flag) {
  state.mode2D = flag;
  btnToggle2D.classList.toggle('active', state.mode2D);
  btnToggle2D.textContent = state.mode2D ? 'Voltar 3D' : 'Modo 2D';
  scene.traverse((obj) => {
    if (obj.userData.hideIn2D) obj.visible = !state.mode2D;
  });
}

btnToggle2D.addEventListener('click', () => set2DMode(!state.mode2D));
btnTurno.addEventListener('click', () => ihm.openTurnoPanel());
btnJotaRadio?.addEventListener('click', () => {
  if (analyticsDrawer?.isOpen()) analyticsDrawer.close();
  if (jotaRadio?.isOpen()) jotaRadio.close();
  else jotaRadio?.open();
});
btnAnalytics?.addEventListener('click', () => {
  if (jotaRadio?.isOpen()) jotaRadio.close();
  if (analyticsDrawer?.isOpen()) analyticsDrawer.close();
  else analyticsDrawer?.open();
});

function syncAudioBtnLabel() {
  if (!btnAudioToggle) return;
  const muted = audioEngine.isMuted();
  btnAudioToggle.textContent = muted ? '🔇 Mudo' : '🔊 Som';
  btnAudioToggle.title = muted ? 'Ativar áudio espacial 3D da fábrica' : 'Silenciar áudio espacial 3D da fábrica';
}
syncAudioBtnLabel();
btnAudioToggle?.addEventListener('click', () => {
  audioEngine.setMuted(!audioEngine.isMuted());
  syncAudioBtnLabel();
});
window.addEventListener('pointerdown', () => audioEngine.unlock(), { once: true });

window.addEventListener('keydown', (e) => {
  audioEngine.unlock();
  if (e.ctrlKey && e.shiftKey && e.code === 'KeyP') {
    e.preventDefault();
    if (jotaRadio?.isOpen()) jotaRadio.close();
    if (analyticsDrawer?.isOpen()) analyticsDrawer.close();
    ihm.openTeacherPanel();
    return;
  }
  const tag = (document.activeElement?.tagName || '').toUpperCase();
  const typing = tag === 'INPUT' || tag === 'TEXTAREA' || tag === 'SELECT';
  if (e.code === 'Escape') {
    if (analyticsDrawer?.isOpen()) { analyticsDrawer.close(); return; }
    if (jotaRadio?.isOpen()) { jotaRadio.close(); return; }
    if (state.uiOpen) { ihm.close(); return; }
  }
  if (state.uiOpen || typing) return;
  keys[e.code] = true;
  if (e.code === 'KeyM') set2DMode(!state.mode2D);
  if (e.code === 'KeyJ') jotaRadio?.open();
  if (e.code === 'KeyO') analyticsDrawer?.open();
  if (e.code === 'KeyE' && activeInteractable) activeInteractable.onInteract();
});
window.addEventListener('keyup', (e) => { keys[e.code] = false; });

renderer.domElement.addEventListener('mousedown', (e) => {
  if (state.uiOpen || state.mode2D) return;
  isDragging = true;
  prevMouse = { x: e.clientX, y: e.clientY };
});
window.addEventListener('mouseup', () => { isDragging = false; });
window.addEventListener('mousemove', (e) => {
  if (!isDragging || state.uiOpen || state.mode2D) return;
  camYaw -= (e.clientX - prevMouse.x) * 0.0065;
  camPitch = THREE.MathUtils.clamp(camPitch + (e.clientY - prevMouse.y) * 0.005, 0.08, 1.05);
  prevMouse = { x: e.clientX, y: e.clientY };
});

// Arrastar dedo no canvas para girar câmera em tablets/mobile
let touchDragging = false;
let prevTouch = { x: 0, y: 0 };
renderer.domElement.addEventListener('touchstart', (e) => {
  if (state.uiOpen || state.mode2D || e.touches.length !== 1) return;
  touchDragging = true;
  prevTouch = { x: e.touches[0].clientX, y: e.touches[0].clientY };
}, { passive: true });
renderer.domElement.addEventListener('touchmove', (e) => {
  if (!touchDragging || state.uiOpen || state.mode2D || e.touches.length !== 1) return;
  const tx = e.touches[0].clientX;
  const ty = e.touches[0].clientY;
  camYaw -= (tx - prevTouch.x) * 0.007;
  camPitch = THREE.MathUtils.clamp(camPitch + (ty - prevTouch.y) * 0.005, 0.08, 1.05);
  prevTouch = { x: tx, y: ty };
}, { passive: true });
renderer.domElement.addEventListener('touchend', () => { touchDragging = false; }, { passive: true });

renderer.domElement.addEventListener('wheel', (e) => {
  if (state.uiOpen || state.mode2D) return;
  camDist = THREE.MathUtils.clamp(camDist + e.deltaY * 0.004, 2.2, 10.5);
});
window.addEventListener('resize', () => {
  camera3D.aspect = window.innerWidth / window.innerHeight;
  camera3D.updateProjectionMatrix();
  camera2D = createOrthoCamera();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

const firedEvents = new Set();
function updateShiftSimulation(dt) {
  if (!simEngine) return;
  const activeRun = session.rodadaStatus === 'em_andamento';
  // Mesmo antes do aluno dar Play, a planta roda em ritmo ambiente suave (sem avançar o relógio do turno)
  simEngine.step(dt * (activeRun ? state.timeScale : 0.35));

  const snap = simEngine.getSnapshot();
  Object.entries(snap.lines).forEach(([lineId, desLine]) => {
    const lineObj = state.animRegistry.lines[lineId];
    if (!lineObj) return;
    lineObj.status = desLine.status;
    lineObj.desState = desLine.state;
    lineObj.inputBuffer = desLine.inputBuffer;
    lineObj.scrapCount = desLine.scrapCount;
    lineObj.setStatus(desLine.status);
    if (lineObj.setBufferVisual) {
      lineObj.setBufferVisual(desLine.inputBuffer, desLine.bufferCap, desLine.scrapCount);
    }
  });

  if (!activeRun) return;
  session.tempoDecorridoSeg += dt * state.timeScale;

  if (session.tempoDecorridoSeg >= cenario.meta.duracaoTurnoSeg) {
    session.rodadaStatus = 'concluida';
    refreshAndon40Board();
    saveToLocalStorage(session);
    audioEngine.playSuccessChime();
    showToast(`Turno (${session.rodadaAtual}) concluído! OEE final: ${snap.oee.global.toFixed(1)}%. Abra Turno/CSV ou OEE para exportar evidências.`, 'ok');
    ihm.openTurnoPanel();
  }
  syncUI();
}

async function init() {
  const [respCen, respPlant] = await Promise.all([
    fetch('cenario.json'),
    fetch('plant.json')
  ]);
  cenario = await respCen.json();
  plant = await respPlant.json();

  physics = createSpatialPhysics(plant.walkableZones);
  state.colliders = physics.colliders;

  buildWarehouse(scene, renderer, addCollider, state.animRegistry);
  buildPlantExpansion(scene, addCollider, state.animRegistry);
  buildCampusSectors(scene, addCollider, state.animRegistry, plant.modelosCustom || {});

  cenario.portoes.forEach((g) => buildGate(scene, g, addCollider, state.gates));
  cenario.linhas.forEach((l) => buildConveyorLine(scene, l, addCollider, state.animRegistry));
  cenario.obstaculos.forEach((o) => {
    const built = buildObstacle(scene, o, addCollider);
    state.obstaclesMap[o.id] = built;
    if (built.floorPad) state.floorPads.push(built.floorPad);
    state.interactables.push({
      id: o.id, label: `Inspecionar ${o.id} (${o.norma})`,
      x: built.interactX, z: built.interactZ, raio: 1.65,
      pad: built.floorPad,
      onInteract: () => ihm.openObstacleIHM(built)
    });
  });

  avatarObj = buildAvatar(scene, cenario.avatar, session.avatarPreset || 'ana_fem');
  lineOperators = buildLineOperators(scene);

  session.seed = session.seed || buildDeterministicSeed();
  simEngine = createSimEngine({
    seed: session.seed,
    onEvent(ev) {
      if (!session.autenticado) return;
      if (ev.categoria === 'Resolvido') {
        audioEngine.playSuccessChime();
        showToast(`[CCO] ${ev.descricao}`, 'ok');
      } else {
        const sev = ev.categoria === 'Setup_Lento' ? 'warn' : 'danger';
        audioEngine.playAndonAlarm(sev);
        showToast(`[${ev.linha}] ${ev.categoria}: ${ev.descricao}`, sev);
      }
      refreshAndon40Board();
    }
  });
  simEngine.syncModifiers(session);

  analyticsDrawer = createAnalyticsDrawer({
    getSimEngine: () => simEngine,
    getSession: () => session,
    onOpenChange: (open) => {
      state.uiOpen = open;
      clearKeys();
      if (open) interactPrompt.classList.add('hidden');
    }
  });

  cenario.triggers.forEach((tr) => {
    const padX = tr.acao === 'vestiario_nr6' ? -17.95 : tr.x;
    const padZ = tr.acao === 'vestiario_nr6' ? -9.2 : tr.z + 0.45;
    const pad = createInteractPad(scene, padX, padZ, 'cyan');
    state.floorPads.push(pad);
    state.triggerPads[tr.id] = pad;

    state.interactables.push({
      id: tr.id,
      label: tr.acao === 'vestiario_nr6' ? 'Equipar EPIs — Central NR-6' : tr.label,
      x: padX, z: padZ, raio: 1.75,
      pad,
      onInteract: () => tr.acao === 'vestiario_nr6' ? ihm.openVestiarioIHM() : ihm.openTurnoPanel()
    });
  });

  jotaRadio = createJotaRadio({
    getSession: () => session,
    getCenario: () => cenario,
    getSimSnapshot: () => simEngine?.getSnapshot?.() || null,
    launchContext,
    npcs: plant.npcs || [],
    onOpenChange: (open) => {
      state.uiOpen = open;
      clearKeys();
      if (open) interactPrompt.classList.add('hidden');
    }
  });

  npcControllers = buildChefiaNPCs(
    scene,
    plant.npcs || [],
    addCollider,
    createInteractPad,
    state,
    (npc) => jotaRadio.open(npc)
  );

  initScenarioMissions({
    scene, state, launchContext, ihm, audioEngine,
    getSimEngine: () => simEngine,
    getSession: () => session,
    getCenario: () => cenario,
    exportSpaghettiPNG,
    showToast,
    onMissionUpdated: () => syncWorldFromSession()
  });

  hudEnhancer = createHudEnhancer({
    plant,
    cenario,
    launchContext,
    state,
    renderer,
    keys,
    getSession: () => session,
    getAvatar: () => avatarObj,
    getActiveInteractable: () => activeInteractable,
    toggle2D: () => set2DMode(!state.mode2D)
  });

  syncWorldFromSession();
  updateCamera3D();

  if (savedLocal && session.autenticado) {
    ihm.openResumeChoiceModal();
  } else {
    ihm.openLoginModal();
  }

  if (launchContext.cenario && !launchContext.cenario.startsWith('B1_')) {
    setTimeout(() => {
      showToast(
        `PraxisVirtual Pro [ENC ${launchContext.enc || '--'} · ${launchContext.cenario}]: Campus 68m×44m ativo — acompanhe o Minimapa e as missões [E]!`,
        'ok'
      );
    }, 800);
  }

  animate();
}

const clock = new THREE.Clock();
let fpsFrames = 0;
let fpsAccum = 0;

function animate() {
  requestAnimationFrame(animate);
  const dt = Math.min(clock.getDelta(), 0.05);
  const elapsed = clock.elapsedTime;

  if (epiWarnCooldown > 0) epiWarnCooldown -= dt;
  if (gateWarnCooldown > 0) gateWarnCooldown -= dt;
  if (state.activeEventBannerTimer > 0) {
    state.activeEventBannerTimer -= dt;
    if (state.activeEventBannerTimer <= 0) eventToast.classList.add('hidden');
  }

  if (dirtySave) {
    autosaveAccum += dt;
    if (autosaveAccum >= 3.0) flushPendingSave();
  }

  fpsFrames++; fpsAccum += dt;
  if (fpsAccum >= 0.5) {
    hudFps.textContent = `${Math.round(fpsFrames / fpsAccum)} FPS`;
    fpsFrames = 0; fpsAccum = 0;
  }

  Object.values(state.gates).forEach((g) => {
    const targetX = g.isOpen ? g.openX : g.closedX;
    g.panel.position.x = THREE.MathUtils.lerp(g.panel.position.x, targetX, Math.min(1, dt * 6));
  });

  const od = state.animRegistry.officeDoor;
  if (od && avatarObj) {
    const distDoor = Math.hypot(avatarObj.root.position.x - od.doorX, avatarObj.root.position.z - od.doorZ);
    const open = distDoor < 3.4;
    od.leftLeaf.position.x = THREE.MathUtils.lerp(od.leftLeaf.position.x, open ? -1.65 : -0.60, Math.min(1, dt * 6));
    od.rightLeaf.position.x = THREE.MathUtils.lerp(od.rightLeaf.position.x, open ? 1.65 : 0.60, Math.min(1, dt * 6));
    if (od.sensorLedMat) {
      od.sensorLedMat.color.setHex(open ? 0x22c55e : 0x38bdf8);
      od.sensorLedMat.emissive.setHex(open ? 0x22c55e : 0x38bdf8);
    }
  }

  if (state.animRegistry.epiMarker && state.animRegistry.epiMarker.visible) {
    state.animRegistry.epiMarker.rotation.y += dt * 2.5;
  }

  Object.values(state.obstaclesMap).forEach((o) => {
    if (o.marker.visible) o.marker.rotation.y += dt * 2.2;
  });

  state.floorPads.forEach((pad) => pad.update(elapsed));
  const playerPos = avatarObj ? avatarObj.root.position : null;
  npcControllers.forEach((npc) => npc.update(dt, elapsed, playerPos));
  lineOperators.forEach((op) => {
    const st = state.animRegistry.lines[op.lineId]?.status || 'normal';
    op.update(dt, elapsed, st);
  });

  const liveSnap = simEngine?.getSnapshot?.() || null;
  state.animRegistry.milkRun?.update(
    dt,
    elapsed,
    playerPos,
    !!liveSnap?.milkRunPaused,
    session.missoesBlocos?.B4_KANBAN ? 1.25 : 0.92
  );
  state.animRegistry.forklift?.update(dt, elapsed);
  state.animRegistry.smart40Lab?.updateRobot(dt, elapsed);

  // Atualiza painéis 3D Andon/SCADA + Analytics Drawer a cada 1s (sem custo por frame)
  liveBoardTimer += dt;
  if (liveBoardTimer >= 1.0) {
    liveBoardTimer = 0;
    refreshAndon40Board();
    analyticsDrawer?.refresh();
  }

  audioEngine.update(
    dt,
    playerPos,
    state.animRegistry.lines,
    !!session.missoesBlocos?.B5_LOTO,
    state.animRegistry.milkRun?.getPosition?.() || null
  );

  // Animação física das esteiras guiada pelo motor DES (buffers, starvation e peças NOK!)
  Object.values(state.animRegistry.lines).forEach((ln) => {
    const speed = ln.status === 'normal' ? 0.84 : (ln.status === 'alerta' ? 0.24 : 0);
    if (speed > 0) {
      if (ln.beltTex) {
        const tileMeters = (ln.beltLengthM || 8.38) / 9;
        ln.beltTex.offset.y = (ln.beltTex.offset.y + (dt * speed) / tileMeters) % 1;
      }
      const span = ln.maxZ - ln.minZ;
      const starved = ln.desState === 'STARVED';
      ln.parts.forEach((part, pIdx) => {
        part.position.z += dt * speed;
        if (part.position.z > ln.maxZ) {
          part.position.z -= span;
          // Marca visualmente uma peça NOK na esteira se houver taxa de refugo ativa
          const hasScrap = (ln.scrapCount || 0) > 0 && pIdx === 0 && !session.missoesBlocos?.B2_POKAYOKE;
          if (part.userData.nokBadge) part.userData.nokBadge.visible = hasScrap;
        }
        const insideBelt = part.position.z > (ln.minZ + 0.18) && part.position.z < (ln.maxZ - 0.18);
        const hasSupply = !starved || part.position.z > 0;
        part.visible = insideBelt && hasSupply;
      });
    }
  });

  if (session.autenticado) updateShiftSimulation(dt);

  if (avatarObj && !state.uiOpen) {
    if (avatarObj.mixer) avatarObj.mixer.update(dt);

    let moveZ = 0, moveX = 0;
    if (keys['KeyW'] || keys['ArrowUp']) moveZ += 1;
    if (keys['KeyS'] || keys['ArrowDown']) moveZ -= 1;
    if (keys['KeyA'] || keys['ArrowLeft']) moveX -= 1;
    if (keys['KeyD'] || keys['ArrowRight']) moveX += 1;

    const isMoving = (moveX !== 0 || moveZ !== 0);
    avatarObj.setMoving(isMoving);

    if (isMoving) {
      let dx, dz;
      if (state.mode2D) {
        dx = moveX; dz = -moveZ;
      } else {
        dx = -Math.sin(camYaw) * moveZ + Math.cos(camYaw) * moveX;
        dz = -Math.cos(camYaw) * moveZ - Math.sin(camYaw) * moveX;
      }
      const len = Math.hypot(dx, dz);
      dx /= len; dz /= len;

      const sp = cenario.avatar.velocidade;
      const nx = avatarObj.root.position.x + dx * sp * dt;
      const nz = avatarObj.root.position.z + dz * sp * dt;
      if (!collidesAt(nx, avatarObj.root.position.z)) avatarObj.root.position.x = nx;
      if (!collidesAt(avatarObj.root.position.x, nz)) avatarObj.root.position.z = nz;

      const targetAngle = Math.atan2(dx, dz);
      let diff = targetAngle - avatarObj.visual.rotation.y;
      while (diff > Math.PI) diff -= Math.PI * 2;
      while (diff < -Math.PI) diff += Math.PI * 2;
      avatarObj.visual.rotation.y += diff * Math.min(1, dt * 12);

      if (!avatarObj.usingGLB && avatarObj.leftLeg) {
        avatarObj.walkCycle += dt * 9.5;
        const swing = Math.sin(avatarObj.walkCycle) * 0.52;
        avatarObj.leftLeg.rotation.x = swing;
        avatarObj.rightLeg.rotation.x = -swing;
        avatarObj.leftArm.rotation.x = -swing * 0.65;
        avatarObj.rightArm.rotation.x = swing * 0.65;
      }
    } else if (!avatarObj.usingGLB && avatarObj.leftLeg) {
      avatarObj.leftLeg.rotation.x = THREE.MathUtils.lerp(avatarObj.leftLeg.rotation.x, 0, dt * 10);
      avatarObj.rightLeg.rotation.x = THREE.MathUtils.lerp(avatarObj.rightLeg.rotation.x, 0, dt * 10);
      avatarObj.leftArm.rotation.x = THREE.MathUtils.lerp(avatarObj.leftArm.rotation.x, 0, dt * 10);
      avatarObj.rightArm.rotation.x = THREE.MathUtils.lerp(avatarObj.rightArm.rotation.x, 0, dt * 10);
    }

    state.telemetryTimer += dt;
    if (state.telemetryTimer >= 0.5) {
      state.telemetryTimer = 0;
      const pos = avatarObj.root.position;
      const last = state.spaghettiPoints[state.spaghettiPoints.length - 1];
      const step = last ? Math.hypot(pos.x - last.x, pos.z - last.z) : 0;
      if (step >= 0.25) {
        state.spaghettiPoints.push({ x: Number(pos.x.toFixed(2)), z: Number(pos.z.toFixed(2)) });
        if (session.rodadaAtual === 'Antes') {
          session.distanciaAntesM += step;
          session.spaghettiAntes = state.spaghettiPoints;
        } else {
          session.distanciaDepoisM += step;
          session.spaghettiDepois = state.spaghettiPoints;
        }
        dirtySave = true;
        updateSpaghettiGeometry();
        syncUI();
      }
    }

    activeInteractable = null;
    let bestDist = Infinity;
    for (const item of state.interactables) {
      if (item.pad) item.pad.isFocused = false;
      const dist = Math.hypot(avatarObj.root.position.x - item.x, avatarObj.root.position.z - item.z);
      if (dist <= item.raio && dist < bestDist) {
        bestDist = dist;
        activeInteractable = item;
      }
    }
    if (activeInteractable) {
      if (activeInteractable.pad) activeInteractable.pad.isFocused = true;
      interactLabel.textContent = activeInteractable.label;
      interactPrompt.classList.remove('hidden');
    } else {
      interactPrompt.classList.add('hidden');
    }

    updateCamera3D();
  }

  hudEnhancer?.updateMinimap(elapsed);
  renderer.render(scene, state.mode2D ? camera2D : camera3D);
}

init();
