import * as THREE from 'three';
import { RoomEnvironment } from 'three/addons/environments/RoomEnvironment.js';
import {
  createInitialSession, loadFromLocalStorage, saveToLocalStorage,
  evaluateCriteria, triggerDownload
} from './dataEngine.js';
import {
  buildWarehouse, buildGate, buildConveyorLine, buildObstacle, buildAvatar, createInteractPad
} from './sceneBuilder.js';
import { buildPlantExpansion } from './plantExpansion.js';
import { initScenarioMissions, syncScenarioMissionPads } from './scenarioMissions.js';
import { createIHMManager } from './ihmManager.js';

// Parâmetros vindos do Portal (ex.: ?enc=01&cenario=B1_DIAG)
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
const hudFps = document.getElementById('hud-fps');
const btnToggle2D = document.getElementById('btn-toggle-2d');
const btnTurno = document.getElementById('btn-turno');
const interactPrompt = document.getElementById('interact-prompt');
const interactLabel = document.getElementById('interact-label');
const eventToast = document.getElementById('event-toast');

// Atualiza título e badge de Encontro/Cenário no HUD quando aberto pelo Portal
document.title = launchContext.enc
  ? `PraxisVirtual • ENC ${launchContext.enc}`
  : 'PraxisVirtual • SENAI / MSEP';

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
const renderer = new THREE.WebGLRenderer({ antialias: true, preserveDrawingBuffer: true, powerPreference: 'high-performance' });
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.setPixelRatio(Math.min(window.devicePixelRatio, 2));
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFSoftShadowMap;
renderer.toneMapping = THREE.ACESFilmicToneMapping;
renderer.toneMappingExposure = 1.06;
container.appendChild(renderer.domElement);

const scene = new THREE.Scene();
scene.background = new THREE.Color(0x1b2636);
scene.fog = new THREE.Fog(0x1b2636, 38, 76);

const pmremGenerator = new THREE.PMREMGenerator(renderer);
scene.environment = pmremGenerator.fromScene(new RoomEnvironment(), 0.04).texture;

const camera3D = new THREE.PerspectiveCamera(52, window.innerWidth / window.innerHeight, 0.1, 130);
camera3D.name = 'Avatar_Camera';

function createOrthoCamera() {
  const aspect = window.innerWidth / window.innerHeight;
  const viewH = 36;
  const viewW = viewH * aspect;
  const cam = new THREE.OrthographicCamera(-viewW / 2, viewW / 2, viewH / 2, -viewH / 2, 0.5, 80);
  cam.position.set(0, 38, -4.5);
  cam.up.set(0, 0, -1);
  cam.lookAt(0, 0, -4.5);
  return cam;
}
let camera2D = createOrthoCamera();

// Colisões AABB 2D
function addCollider(id, x, z, width, depth, active = true) {
  const col = { id, minX: x - width / 2, maxX: x + width / 2, minZ: z - depth / 2, maxZ: z + depth / 2, active };
  state.colliders.push(col);
  return col;
}

let epiWarnCooldown = 0;
function collidesAt(x, z, radius = 0.42) {
  if (x - radius < -19.6 || x + radius > 19.6 || z + radius > 12.1 || z - radius < -21.1) return true;
  if (z < -12.3 && x + radius > -6.3) return true;
  for (const c of state.colliders) {
    if (!c.active) continue;
    if (x + radius > c.minX && x - radius < c.maxX && z + radius > c.minZ && z - radius < c.maxZ) {
      if (c.id === 'Portao_Bloco1_EPI' && !session.epiEquipado && epiWarnCooldown <= 0) {
        epiWarnCooldown = 3.0;
        session.violacoesEPI++;
        evaluateCriteria(session, cenario);
        saveToLocalStorage(session);
        showToast('BLOQUEIO NR-6: Pise no círculo [E] da Central de EPIs no Vestiário antes de entrar na fábrica! (Registrado em C1)', 'danger');
      }
      return true;
    }
  }
  return false;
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
  ctx2d.fillRect(16, 16, 660, 74);
  ctx2d.strokeStyle = '#22d3ee';
  ctx2d.lineWidth = 2;
  ctx2d.strokeRect(16, 16, 660, 74);
  ctx2d.fillStyle = '#f8fafc';
  ctx2d.font = 'bold 20px Segoe UI, sans-serif';
  ctx2d.fillText('DIAGRAMA ESPAGUETE — PraxisVirtual (Planta Industrial)', 30, 46);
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

const appContext = {
  state,
  get cenario() { return cenario; },
  get session() { return session; },
  syncUI,
  syncWorldFromSession,
  exportSpaghettiPNG,
  resetSessionInMemory(freshSession) {
    session = freshSession;
    if (avatarObj && cenario) {
      avatarObj.root.position.set(cenario.avatar.spawn.x, 0, cenario.avatar.spawn.z);
    }
    syncWorldFromSession();
  },
  applyLoadedSession(loadedSession, integrityOk) {
    session = loadedSession;
    session.autenticado = true;
    saveToLocalStorage(session);
    syncWorldFromSession();
    showToast(
      integrityOk
        ? `Estado .simlab carregado com sucesso (${session.equipe}).`
        : `Estado .simlab carregado (${session.equipe}).`,
      'ok'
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
}

function syncWorldFromSession() {
  if (avatarObj) avatarObj.epiGroup.visible = !!session.epiEquipado;
  if (state.animRegistry.epiMarker) state.animRegistry.epiMarker.visible = !session.epiEquipado;

  if (state.triggerPads['Trigger_Vestiario']) {
    state.triggerPads['Trigger_Vestiario'].setState(session.epiEquipado ? 'green' : 'cyan');
  }

  Object.values(state.gates).forEach((g) => {
    const open = !!session.epiEquipado;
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
    if (fixed) o.collider.active = false;
    o.marker.visible = !fixed;
    o.markerMat.color.setHex(insp ? 0x38bdf8 : 0xf59e0b);
    o.markerMat.emissive.setHex(insp ? 0x38bdf8 : 0xf59e0b);

    if (o.floorPad) {
      if (fixed) o.floorPad.setState('green');
      else if (insp) o.floorPad.setState('cyan');
      else o.floorPad.setState('amber');
    }
  });

  state.spaghettiPoints = session.rodadaAtual === 'Antes'
    ? (session.spaghettiAntes.length ? session.spaghettiAntes : [{ x: avatarObj.root.position.x, z: avatarObj.root.position.z }])
    : (session.spaghettiDepois.length ? session.spaghettiDepois : [{ x: avatarObj.root.position.x, z: avatarObj.root.position.z }]);
  updateSpaghettiGeometry();
  syncScenarioMissionPads(session);
  syncUI();
}

// Controles
const keys = {};
let camYaw = 3.02;
let camPitch = 0.25;
let camDist = 3.8;
let isDragging = false;
let prevMouse = { x: 0, y: 0 };

function updateCamera3D() {
  if (!avatarObj) return;
  const p = avatarObj.root.position;
  const horiz = camDist * Math.cos(camPitch);
  const vert = camDist * Math.sin(camPitch);
  const inOffice = p.z < -12.3;
  const camX = THREE.MathUtils.clamp(p.x + horiz * Math.sin(camYaw), -19.2, inOffice ? -6.5 : 19.2);
  const camY = THREE.MathUtils.clamp(p.y + 1.52 + vert, 0.6, inOffice ? 3.3 : 6.8);
  const camZ = THREE.MathUtils.clamp(p.z + horiz * Math.cos(camYaw), inOffice ? -20.9 : -11.9, 11.8);
  camera3D.position.set(camX, camY, camZ);
  camera3D.lookAt(p.x, p.y + 1.38, p.z);
}

function set2DMode(flag) {
  state.mode2D = flag;
  btnToggle2D.classList.toggle('active', state.mode2D);
  btnToggle2D.textContent = state.mode2D ? 'Voltar para Visão 3D' : 'Modo 2D (Planta Baixa)';
  scene.traverse((obj) => {
    if (obj.userData.hideIn2D) obj.visible = !state.mode2D;
  });
}

btnToggle2D.addEventListener('click', () => set2DMode(!state.mode2D));
btnTurno.addEventListener('click', () => ihm.openTurnoPanel());

window.addEventListener('keydown', (e) => {
  if (e.ctrlKey && e.shiftKey && e.code === 'KeyP') {
    e.preventDefault();
    ihm.openTeacherPanel();
    return;
  }
  keys[e.code] = true;
  if (e.code === 'KeyM' && !state.uiOpen) set2DMode(!state.mode2D);
  if (e.code === 'Escape' && state.uiOpen) ihm.close();
  if (e.code === 'KeyE' && !state.uiOpen && activeInteractable) activeInteractable.onInteract();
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
renderer.domElement.addEventListener('wheel', (e) => {
  if (state.uiOpen || state.mode2D) return;
  camDist = THREE.MathUtils.clamp(camDist + e.deltaY * 0.004, 2.2, 9.0);
});
window.addEventListener('resize', () => {
  camera3D.aspect = window.innerWidth / window.innerHeight;
  camera3D.updateProjectionMatrix();
  camera2D = createOrthoCamera();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

const firedEvents = new Set();
function updateShiftSimulation(dt) {
  if (session.rodadaStatus !== 'em_andamento') return;
  session.tempoDecorridoSeg += dt * state.timeScale;

  for (const ev of cenario.paradasAntes) {
    const key = `${session.rodadaAtual}_${ev.id}`;
    if (!firedEvents.has(key) && session.tempoDecorridoSeg >= ev.tempoDisparo) {
      firedEvents.add(key);
      const lineObj = state.animRegistry.lines[ev.linha];
      if (lineObj) {
        const st = ev.categoria === 'Setup_Lento' ? 'alerta' : 'parada';
        lineObj.status = st;
        lineObj.setStatus(st);
        setTimeout(() => {
          lineObj.status = 'normal';
          lineObj.setStatus('normal');
        }, 5500);
      }
      showToast(`[${ev.linha}] ${ev.categoria}: ${ev.descricao}`, ev.categoria === 'Setup_Lento' ? 'warn' : 'danger');
    }
  }

  if (session.tempoDecorridoSeg >= cenario.meta.duracaoTurnoSeg) {
    session.rodadaStatus = 'concluida';
    saveToLocalStorage(session);
    showToast(`Turno (${session.rodadaAtual}) concluído! Abra o Painel de Turno para exportar o CSV e .simlab.`, 'ok');
    ihm.openTurnoPanel();
  }
  syncUI();
}

async function init() {
  const resp = await fetch('cenario.json');
  cenario = await resp.json();

  buildWarehouse(scene, renderer, addCollider, state.animRegistry);
  buildPlantExpansion(scene, addCollider, state.animRegistry);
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

  avatarObj = buildAvatar(scene, cenario.avatar);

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

  initScenarioMissions({
    scene, state, launchContext, ihm,
    getSession: () => session,
    getCenario: () => cenario,
    exportSpaghettiPNG,
    showToast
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
        `PraxisVirtual [ENC ${launchContext.enc || '--'} · ${launchContext.cenario}]: Planta Expandida v3.0 ativa — siga os círculos [E] do cenário.`,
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
  if (state.activeEventBannerTimer > 0) {
    state.activeEventBannerTimer -= dt;
    if (state.activeEventBannerTimer <= 0) eventToast.classList.add('hidden');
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

  Object.values(state.gates).forEach((g) => {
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
    const targetX = g.isOpen ? g.openX : g.closedX;
    g.panel.position.x = THREE.MathUtils.lerp(g.panel.position.x, targetX, Math.min(1, dt * 6));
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

      if (!avatarObj.usingGLB) {
        avatarObj.walkCycle += dt * 9.5;
        const swing = Math.sin(avatarObj.walkCycle) * 0.52;
        avatarObj.leftLeg.rotation.x = swing;
        avatarObj.rightLeg.rotation.x = -swing;
        avatarObj.leftArm.rotation.x = -swing * 0.65;
        avatarObj.rightArm.rotation.x = swing * 0.65;
      }
    } else if (!avatarObj.usingGLB) {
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
      const step = Math.hypot(pos.x - last.x, pos.z - last.z);
      if (step >= 0.05) {
        state.spaghettiPoints.push({ x: Number(pos.x.toFixed(2)), z: Number(pos.z.toFixed(2)) });
        if (session.rodadaAtual === 'Antes') {
          session.distanciaAntesM += step;
          session.spaghettiAntes = state.spaghettiPoints;
        } else {
          session.distanciaDepoisM += step;
          session.spaghettiDepois = state.spaghettiPoints;
        }
        saveToLocalStorage(session);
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

  renderer.render(scene, state.mode2D ? camera2D : camera3D);
}

init();