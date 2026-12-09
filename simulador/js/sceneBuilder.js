import * as THREE from 'three';
import { GLTFLoader } from 'three/addons/loaders/GLTFLoader.js';

const gltfLoader = new GLTFLoader();

function createFactoryFloorTexture(renderer) {
  const canvas = document.createElement('canvas');
  canvas.width = 2048;
  canvas.height = 1280; // 40m x 25m
  const ctx = canvas.getContext('2d');

  const grad = ctx.createLinearGradient(0, 0, canvas.width, canvas.height);
  grad.addColorStop(0, '#8793a1');
  grad.addColorStop(0.5, '#7c8896');
  grad.addColorStop(1, '#717d8c');
  ctx.fillStyle = grad;
  ctx.fillRect(0, 0, canvas.width, canvas.height);

  for (let i = 0; i < 32000; i++) {
    const x = Math.random() * canvas.width;
    const y = Math.random() * canvas.height;
    ctx.fillStyle = Math.random() > 0.5 ? 'rgba(255,255,255,0.03)' : 'rgba(15,23,42,0.04)';
    ctx.fillRect(x, y, 2, 2);
  }

  const pxX = canvas.width / 40;
  const pxZ = canvas.height / 25;
  const wx = (x) => (x + 20) * pxX;
  const wz = (z) => (z + 12.5) * pxZ;

  ctx.strokeStyle = 'rgba(30, 41, 59, 0.22)';
  ctx.lineWidth = 2;
  for (let m = 0; m <= 40; m += 2.5) {
    ctx.beginPath(); ctx.moveTo(m * pxX, 0); ctx.lineTo(m * pxX, canvas.height); ctx.stroke();
  }
  for (let m = 0; m <= 25; m += 2.5) {
    ctx.beginPath(); ctx.moveTo(0, m * pxZ); ctx.lineTo(canvas.width, m * pxZ); ctx.stroke();
  }

  ctx.fillStyle = '#687482';
  ctx.fillRect(wx(-19.6), wz(-5.2), 39.2 * pxX, 4.1 * pxZ);
  ctx.fillRect(wx(-19.6), wz(8.9), 39.2 * pxX, 3.0 * pxZ);

  ctx.fillRect(wx(-17.4), wz(-1.1), 2.1 * pxX, 10.0 * pxZ);
  ctx.fillRect(wx(-7.3), wz(-1.1), 3.1 * pxX, 10.0 * pxZ);
  ctx.fillRect(wx(4.2), wz(-1.1), 3.1 * pxX, 10.0 * pxZ);

  ctx.strokeStyle = '#facc15';
  ctx.lineWidth = 9;
  ctx.strokeRect(wx(-19.6), wz(-5.2), 39.2 * pxX, 4.1 * pxZ);
  ctx.strokeRect(wx(-19.6), wz(8.9), 39.2 * pxX, 3.0 * pxZ);

  ctx.lineWidth = 6;
  [[-17.4, -15.3], [-7.3, -4.2], [4.2, 7.3]].forEach(([x1, x2]) => {
    ctx.beginPath();
    ctx.moveTo(wx(x1), wz(-1.1)); ctx.lineTo(wx(x1), wz(8.9));
    ctx.moveTo(wx(x2), wz(-1.1)); ctx.lineTo(wx(x2), wz(8.9));
    ctx.stroke();
  });

  const drawZone = (x1, z1, w, h, fill, border, title, textOffsetZ = 1.2) => {
    ctx.fillStyle = fill;
    ctx.fillRect(wx(x1), wz(z1), w * pxX, h * pxZ);
    ctx.strokeStyle = border;
    ctx.lineWidth = 5;
    ctx.strokeRect(wx(x1), wz(z1), w * pxX, h * pxZ);
    ctx.fillStyle = 'rgba(248, 250, 252, 0.58)';
    ctx.font = 'bold 20px Segoe UI, sans-serif';
    ctx.textAlign = 'center';
    ctx.fillText(title, wx(x1 + w / 2), wz(z1 + h - textOffsetZ));
  };

  drawZone(-19.8, -12.3, 11.6, 6.6, 'rgba(14, 165, 233, 0.08)', '#38bdf8', 'VESTIÁRIO (EPIs B1)', 1.35);
  drawZone(-7.8, -12.3, 13.6, 6.6, 'rgba(99, 102, 241, 0.07)', '#818cf8', 'RECEBIMENTO, QUALIDADE & QUARENTENA (B2)', 1.35);
  drawZone(6.2, -12.3, 13.6, 6.6, 'rgba(34, 197, 94, 0.07)', '#4ade80', 'ALMOXARIFADO & SUPERMERCADO (B4)', 1.35);

  ctx.fillStyle = 'rgba(14, 165, 233, 0.24)';
  ctx.fillRect(wx(-19.7), wz(-10.35), 2.5 * pxX, 2.3 * pxZ);
  ctx.strokeStyle = '#38bdf8';
  ctx.lineWidth = 5;
  ctx.strokeRect(wx(-19.7), wz(-10.35), 2.5 * pxX, 2.3 * pxZ);

  drawZone(-15.1, -0.7, 7.6, 9.2, 'rgba(15, 23, 42, 0.08)', '#eab308', 'LINHA A', 0.6);
  drawZone(-3.9, -0.7, 7.8, 9.2, 'rgba(15, 23, 42, 0.08)', '#eab308', 'LINHA B (SMED)', 0.6);
  drawZone(7.6, -0.7, 7.8, 9.2, 'rgba(15, 23, 42, 0.08)', '#eab308', 'LINHA C', 0.6);

  ctx.fillStyle = '#b91c1c';
  ctx.fillRect(wx(-19.8), wz(1.1), 2.3 * pxX, 2.8 * pxZ);
  ctx.strokeStyle = '#facc15';
  ctx.lineWidth = 6;
  ctx.strokeRect(wx(-19.8), wz(1.1), 2.3 * pxX, 2.8 * pxZ);

  ctx.fillStyle = 'rgba(250, 204, 21, 0.35)';
  ctx.font = 'bold 19px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText('CORREDOR PRINCIPAL — 5S / NR-23 / MILK RUN', wx(0), wz(-3.0));

  const tex = new THREE.CanvasTexture(canvas);
  tex.colorSpace = THREE.SRGBColorSpace;
  tex.anisotropy = renderer.capabilities.getMaxAnisotropy();
  return tex;
}

// ============================================================
// MARCADOR DE PISO INTERATIVO [E] (ESTILO SIMULADOR INDUSTRIAL)
// ============================================================
const padTextureCache = {};

function getInteractPadTexture(stateKey) {
  if (padTextureCache[stateKey]) return padTextureCache[stateKey];

  const palette = {
    amber: { bg: 'rgba(245, 158, 11, 0.24)', ring: '#f59e0b', badgeBg: '#f59e0b', badgeFg: '#0f172a', sub: 'APERTE E' },
    cyan:  { bg: 'rgba(56, 189, 248, 0.24)', ring: '#38bdf8', badgeBg: '#38bdf8', badgeFg: '#0f172a', sub: 'APERTE E' },
    green: { bg: 'rgba(34, 197, 94, 0.18)',  ring: '#22c55e', badgeBg: '#22c55e', badgeFg: '#052e16', sub: 'OK ✓' }
  }[stateKey] || { bg: 'rgba(245, 158, 11, 0.24)', ring: '#f59e0b', badgeBg: '#f59e0b', badgeFg: '#0f172a', sub: 'APERTE E' };

  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.clearRect(0, 0, 256, 256);

  ctx.beginPath();
  ctx.arc(128, 128, 112, 0, Math.PI * 2);
  ctx.fillStyle = palette.bg;
  ctx.fill();

  ctx.beginPath();
  ctx.setLineDash([18, 10]);
  ctx.arc(128, 128, 112, 0, Math.PI * 2);
  ctx.strokeStyle = palette.ring;
  ctx.lineWidth = 10;
  ctx.stroke();

  ctx.setLineDash([]);
  ctx.beginPath();
  ctx.arc(128, 128, 84, 0, Math.PI * 2);
  ctx.strokeStyle = palette.ring;
  ctx.lineWidth = 4;
  ctx.stroke();

  const rx = 86, ry = 66, rw = 84, rh = 84, r = 14;
  ctx.fillStyle = palette.badgeBg;
  ctx.beginPath();
  ctx.moveTo(rx + r, ry);
  ctx.arcTo(rx + rw, ry, rx + rw, ry + rh, r);
  ctx.arcTo(rx + rw, ry + rh, rx, ry + rh, r);
  ctx.arcTo(rx, ry + rh, rx, ry, r);
  ctx.arcTo(rx, ry, rx + rw, ry, r);
  ctx.closePath();
  ctx.fill();

  ctx.fillStyle = palette.badgeFg;
  ctx.font = '900 58px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.textBaseline = 'middle';
  ctx.fillText(stateKey === 'green' ? '✓' : 'E', 128, 110);

  ctx.fillStyle = '#f8fafc';
  ctx.font = 'bold 24px Segoe UI, sans-serif';
  ctx.fillText(palette.sub, 128, 178);

  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  padTextureCache[stateKey] = tex;
  return tex;
}

export function createInteractPad(scene, x, z, initialColor = 'amber') {
  const group = new THREE.Group();
  group.position.set(x, 0.032, z);

  const padMat = new THREE.MeshBasicMaterial({
    map: getInteractPadTexture(initialColor),
    transparent: true,
    depthWrite: false
  });
  const padMesh = new THREE.Mesh(new THREE.PlaneGeometry(1.22, 1.22), padMat);
  padMesh.rotation.x = -Math.PI / 2;
  group.add(padMesh);

  const colorHexMap = { amber: 0xf59e0b, cyan: 0x38bdf8, green: 0x22c55e };
  const pulseMat = new THREE.MeshBasicMaterial({
    color: colorHexMap[initialColor] || 0xf59e0b,
    transparent: true,
    opacity: 0.7,
    side: THREE.DoubleSide,
    depthWrite: false
  });
  const pulseRing = new THREE.Mesh(new THREE.RingGeometry(0.56, 0.65, 32), pulseMat);
  pulseRing.rotation.x = -Math.PI / 2;
  pulseRing.position.y = 0.004;
  group.add(pulseRing);

  scene.add(group);

  let currentColor = initialColor;
  return {
    group,
    padMesh,
    pulseRing,
    pulseMat,
    isFocused: false,
    setState(colorKey) {
      if (currentColor === colorKey) return;
      currentColor = colorKey;
      padMat.map = getInteractPadTexture(colorKey);
      padMat.needsUpdate = true;
      pulseMat.color.setHex(colorHexMap[colorKey] || 0xf59e0b);
    },
    setVisible(flag) {
      group.visible = flag;
    },
    update(elapsedTime) {
      if (!group.visible) return;
      const speed = this.isFocused ? 4.2 : 2.1;
      const wave = (Math.sin(elapsedTime * speed) + 1) * 0.5;
      const scale = this.isFocused ? 1.05 + wave * 0.25 : 0.98 + wave * 0.18;
      pulseRing.scale.set(scale, scale, 1);
      pulseMat.opacity = this.isFocused ? 0.5 + wave * 0.45 : 0.25 + wave * 0.45;
      padMesh.scale.setScalar(this.isFocused ? 1.12 : 1.0);
    }
  };
}

function createCorrugatedWallTexture() {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 512;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#cbd5e1';
  ctx.fillRect(0, 0, 512, 320);
  for (let x = 0; x < 512; x += 16) {
    ctx.fillStyle = 'rgba(15, 23, 42, 0.12)';
    ctx.fillRect(x, 0, 5, 320);
    ctx.fillStyle = 'rgba(255, 255, 255, 0.25)';
    ctx.fillRect(x + 5, 0, 4, 320);
  }
  ctx.fillStyle = '#e2e8f0';
  ctx.fillRect(0, 320, 512, 72);
  ctx.fillStyle = '#64748b';
  ctx.fillRect(0, 392, 512, 120);
  ctx.fillStyle = '#475569';
  ctx.fillRect(0, 392, 512, 6);

  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.ClampToEdgeWrapping;
  tex.repeat.set(8, 1);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createWireMeshTexture() {
  const c = document.createElement('canvas');
  c.width = 128; c.height = 128;
  const ctx = c.getContext('2d');
  ctx.clearRect(0, 0, 128, 128);
  ctx.strokeStyle = '#1e293b';
  ctx.lineWidth = 4;
  for (let i = 0; i <= 128; i += 16) {
    ctx.beginPath(); ctx.moveTo(i, 0); ctx.lineTo(i, 128); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(0, i); ctx.lineTo(128, i); ctx.stroke();
  }
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(6, 4);
  return tex;
}

function createLockerFrontTexture() {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 512;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#1d4ed8';
  ctx.fillRect(0, 0, 256, 512);
  for (let col = 0; col < 2; col++) {
    const x = col * 128;
    ctx.strokeStyle = '#1e3a8a';
    ctx.lineWidth = 6;
    ctx.strokeRect(x + 6, 8, 116, 496);
    ctx.fillStyle = '#0f172a';
    for (let v = 0; v < 5; v++) {
      ctx.fillRect(x + 26, 36 + v * 12, 76, 5);
      ctx.fillRect(x + 26, 412 + v * 12, 76, 5);
    }
    ctx.fillStyle = '#cbd5e1';
    ctx.fillRect(x + 44, 118, 40, 18);
    ctx.fillStyle = '#0f172a';
    ctx.fillRect(x + 98, 228, 12, 42);
    ctx.fillStyle = '#94a3b8';
    ctx.fillRect(x + 101, 232, 6, 34);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createEpiSignTexture() {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 192;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#0f172a';
  ctx.fillRect(0, 0, 512, 192);
  ctx.strokeStyle = '#facc15';
  ctx.lineWidth = 10;
  ctx.strokeRect(6, 6, 500, 180);
  ctx.fillStyle = '#0284c7';
  ctx.fillRect(16, 16, 480, 56);
  ctx.fillStyle = '#ffffff';
  ctx.font = 'bold 30px Segoe UI, sans-serif';
  ctx.textAlign = 'center';
  ctx.fillText('CENTRAL DE EPIs — NR-6', 256, 54);
  ctx.fillStyle = '#facc15';
  ctx.font = 'bold 24px Segoe UI, sans-serif';
  ctx.fillText('CALÇADO · ÓCULOS · PROTETOR AURICULAR', 256, 114);
  ctx.fillStyle = '#38bdf8';
  ctx.font = 'bold 22px Segoe UI, sans-serif';
  ctx.fillText('PISE NO CÍRCULO [ E ] PARA EQUIPAR', 256, 158);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createCardboardTexture() {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#b08456';
  ctx.fillRect(0, 0, 256, 256);
  for (let i = 0; i < 3000; i++) {
    ctx.fillStyle = Math.random() > 0.5 ? 'rgba(255,255,255,0.04)' : 'rgba(60,30,10,0.06)';
    ctx.fillRect(Math.random() * 256, Math.random() * 256, 3, 2);
  }
  ctx.fillStyle = '#8b6239';
  ctx.fillRect(0, 114, 256, 28);
  ctx.fillStyle = '#f1f5f9';
  ctx.fillRect(18, 22, 76, 48);
  ctx.fillStyle = '#1e293b';
  for (let b = 0; b < 14; b++) ctx.fillRect(24 + b * 4.5, 48, (b % 2 ? 2 : 3), 16);
  ctx.strokeStyle = '#3f2a15';
  ctx.lineWidth = 4;
  ctx.strokeRect(4, 4, 248, 248);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createHazardTexture() {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#eab308';
  ctx.fillRect(0, 0, 256, 256);
  ctx.fillStyle = '#111827';
  for (let i = -256; i < 512; i += 64) {
    ctx.beginPath();
    ctx.moveTo(i, 0); ctx.lineTo(i + 32, 0);
    ctx.lineTo(i - 224, 256); ctx.lineTo(i - 256, 256);
    ctx.closePath(); ctx.fill();
  }
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(3, 1);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createBeltTexture() {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#171f2b';
  ctx.fillRect(0, 0, 256, 256);
  ctx.fillStyle = '#2c384a';
  for (let y = 0; y < 256; y += 24) ctx.fillRect(0, y, 256, 5);
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(1, 9);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function createBoardTexture(updated = false) {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = updated ? '#0f172a' : '#1e293b';
  ctx.fillRect(0, 0, 512, 256);
  ctx.strokeStyle = updated ? '#22c55e' : '#64748b';
  ctx.lineWidth = 8;
  ctx.strokeRect(8, 8, 496, 240);
  ctx.textAlign = 'center';
  if (!updated) {
    ctx.fillStyle = '#94a3b8';
    ctx.font = 'bold 26px Segoe UI, sans-serif';
    ctx.fillText('GESTÃO À VISTA — DESATUALIZADO', 256, 110);
    ctx.fillStyle = '#ef4444';
    ctx.font = '20px Segoe UI, sans-serif';
    ctx.fillText('FOLHA DE VERIFICAÇÃO AUSENTE', 256, 158);
  } else {
    ctx.fillStyle = '#38bdf8';
    ctx.font = 'bold 24px Segoe UI, sans-serif';
    ctx.fillText('GESTÃO À VISTA — PRAXISVIRTUAL (OK)', 256, 48);
    ctx.fillStyle = '#22c55e';
    ctx.fillRect(36, 78, 195, 134);
    ctx.fillStyle = '#052e16';
    ctx.font = 'bold 24px Segoe UI, sans-serif';
    ctx.fillText('5S ATIVO', 133, 140);
    ctx.font = '18px Segoe UI, sans-serif';
    ctx.fillText('Meta ≥ 30%', 133, 174);
    ctx.fillStyle = '#1e293b';
    ctx.fillRect(252, 78, 224, 134);
    ctx.fillStyle = '#f8fafc';
    ctx.font = '17px Segoe UI, sans-serif';
    ctx.fillText('Folha Verificação: OK', 364, 126);
    ctx.fillText('Turno 1 → 2 Padrão', 364, 164);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

const sharedCardboardTex = createCardboardTexture();
const sharedHazardTex = createHazardTexture();

export function buildWarehouse(scene, renderer, addCollider, animRegistry) {
  const hemi = new THREE.HemisphereLight(0xf8fafc, 0x334155, 0.9);
  scene.add(hemi);

  const mainLight = new THREE.DirectionalLight(0xfffbeb, 1.35);
  mainLight.position.set(16, 28, 16);
  mainLight.castShadow = true;
  mainLight.shadow.mapSize.set(2048, 2048);
  mainLight.shadow.camera.left = -38;
  mainLight.shadow.camera.right = 38;
  mainLight.shadow.camera.top = 28;
  mainLight.shadow.camera.bottom = -28;
  mainLight.shadow.bias = -0.0005;
  scene.add(mainLight);
  if (animRegistry) animRegistry.mainLight = mainLight;

  const fillLight = new THREE.DirectionalLight(0xcbd5e1, 0.45);
  fillLight.position.set(-16, 14, -10);
  scene.add(fillLight);

  const floorMat = new THREE.MeshStandardMaterial({
    map: createFactoryFloorTexture(renderer),
    roughness: 0.34,
    metalness: 0.16
  });
  const floor = new THREE.Mesh(new THREE.PlaneGeometry(40, 25), floorMat);
  floor.rotation.x = -Math.PI / 2;
  floor.receiveShadow = true;
  floor.name = 'Piso_Fabrica';
  scene.add(floor);

  const wallTexLong = createCorrugatedWallTexture();
  const wallTexShort = wallTexLong.clone();
  wallTexShort.repeat.set(5, 1);
  wallTexShort.needsUpdate = true;

  const wallMatLong = new THREE.MeshStandardMaterial({ map: wallTexLong, roughness: 0.52, metalness: 0.38 });
  const wallMatShort = new THREE.MeshStandardMaterial({ map: wallTexShort, roughness: 0.52, metalness: 0.38 });
  const steelDark = new THREE.MeshStandardMaterial({ color: 0x334155, roughness: 0.35, metalness: 0.78 });
  const yellowPostMat = new THREE.MeshStandardMaterial({ color: 0xeab308, roughness: 0.4, metalness: 0.35 });

  const makeWall = (w, h, d, x, y, z, mat, hide2D = false) => {
    const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), mat);
    m.position.set(x, y, z);
    m.receiveShadow = true;
    m.userData.hideIn2D = hide2D;
    scene.add(m);
  };

  // Parede Norte com vão para Porta Automática do Escritório
  makeWall(6.8, 7.6, 0.3, -16.6, 3.8, -12.5, wallMatLong);
  makeWall(30.8, 7.6, 0.3, 4.6, 3.8, -12.5, wallMatLong);
  makeWall(2.4, 5.0, 0.3, -12.0, 5.1, -12.5, wallMatLong);

  // Parede Oeste (X = -20) segmentada com 2 passagens largas para Ala Oeste (Manutenção LOTO e Oficina)
  makeWall(0.3, 7.6, 7.5, -20, 3.8, -8.75, wallMatShort);
  addCollider('Div_Oeste_Norte', -20, -8.75, 0.45, 7.5);
  makeWall(0.3, 3.8, 4.2, -20, 5.7, -2.9, wallMatShort, true); // Verga passagem W1
  makeWall(0.3, 7.6, 8.4, -20, 3.8, 3.4, wallMatShort);
  addCollider('Div_Oeste_Meio', -20, 3.4, 0.45, 8.4);
  makeWall(0.3, 3.8, 4.9, -20, 5.7, 10.05, wallMatShort, true); // Verga passagem W2

  // Parede Leste (X = +20) segmentada: fecha Sala B4 (Z:-12.5..-5.5) e abre 2 passagens largas para Ala Leste (Docas e Central Ambiental)
  makeWall(0.3, 7.6, 7.0, 20, 3.8, -9.0, wallMatShort);
  addCollider('Div_Leste_Norte', 20, -9.0, 0.45, 7.0);
  makeWall(0.3, 3.8, 4.7, 20, 5.7, -3.15, wallMatShort, true); // Verga passagem E1 (Corredor -> Docas)
  makeWall(0.3, 7.6, 8.4, 20, 3.8, 3.4, wallMatShort);
  addCollider('Div_Leste_Meio', 20, 3.4, 0.45, 8.4);
  makeWall(0.3, 3.8, 4.9, 20, 5.7, 10.05, wallMatShort, true); // Verga passagem E2 (Sul -> Central Ambiental)

  // A antiga Parede Sul (Z = 12.5) foi aberta para integrar a Extensão Sul (Célula SMED + Smart 4.0)

  const lampPanelMat = new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xf8fafc, emissiveIntensity: 2.2 });
  const lampHousingMat = new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.4, metalness: 0.7 });

  for (let x = -16; x <= 16; x += 8) {
    for (const z of [-12.15, 12.15]) {
      const col = new THREE.Mesh(new THREE.BoxGeometry(0.42, 7.6, 0.42), steelDark);
      col.position.set(x, 3.8, z); col.castShadow = true;
      scene.add(col);
      const foot = new THREE.Mesh(new THREE.BoxGeometry(0.62, 0.14, 0.62), steelDark);
      foot.position.set(x, 0.07, z);
      scene.add(foot);
    }
    const beam = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.45, 24.4), steelDark);
    beam.position.set(x, 7.25, 0);
    beam.userData.hideIn2D = true;
    scene.add(beam);

    for (const z of [-8.5, -1.0, 6.5]) {
      const fixture = new THREE.Group();
      fixture.position.set(x, 6.9, z);
      fixture.userData.hideIn2D = true;
      const body = new THREE.Mesh(new THREE.BoxGeometry(1.5, 0.12, 0.55), lampHousingMat);
      const glow = new THREE.Mesh(new THREE.BoxGeometry(1.38, 0.04, 0.45), lampPanelMat);
      glow.position.y = -0.06;
      fixture.add(body, glow);
      scene.add(fixture);
    }
  }

  for (const sideX of [-19.68, 19.68]) {
    for (const z of [-8, 0, 8]) {
      const p = new THREE.Mesh(new THREE.BoxGeometry(0.38, 7.6, 0.38), steelDark);
      p.position.set(sideX, 3.8, z); p.castShadow = true;
      scene.add(p);
    }
  }

  const wireMeshMat = new THREE.MeshStandardMaterial({
    map: createWireMeshTexture(), transparent: true, alphaTest: 0.25, side: THREE.DoubleSide, roughness: 0.45, metalness: 0.7
  });
  const buildFenceSegment = (x, z, w, d) => {
    const group = new THREE.Group();
    group.position.set(x, 0, z);
    const isHorizontal = w >= d;
    const len = isHorizontal ? w : d;
    const mesh = new THREE.Mesh(new THREE.BoxGeometry(w, 2.75, d), wireMeshMat);
    mesh.position.y = 1.48;
    group.add(mesh);
    const railGeo = isHorizontal ? new THREE.BoxGeometry(len, 0.08, 0.1) : new THREE.BoxGeometry(0.1, 0.08, len);
    const botRail = new THREE.Mesh(railGeo, steelDark); botRail.position.y = 0.12;
    const topRail = new THREE.Mesh(railGeo, steelDark); topRail.position.y = 2.86;
    group.add(botRail, topRail);
    const postGeo = new THREE.BoxGeometry(0.12, 2.92, 0.12);
    for (const end of [-len / 2 + 0.06, len / 2 - 0.06]) {
      const post = new THREE.Mesh(postGeo, yellowPostMat);
      post.position.set(isHorizontal ? end : 0, 1.46, isHorizontal ? 0 : end);
      post.castShadow = true;
      group.add(post);
    }
    scene.add(group);
    addCollider('Divisoria', x, z, Math.max(w, 0.25), Math.max(d, 0.25));
  };

  buildFenceSegment(-8.0, -9.0, 0.14, 7.0);
  buildFenceSegment(6.0, -9.0, 0.14, 7.0);
  buildFenceSegment(-17.85, -5.5, 4.3, 0.14);
  buildFenceSegment(-10.15, -5.5, 4.3, 0.14);
  buildFenceSegment(-5.35, -5.5, 5.3, 0.14);
  buildFenceSegment(3.35, -5.5, 5.3, 0.14);
  buildFenceSegment(8.65, -5.5, 5.3, 0.14);
  buildFenceSegment(17.35, -5.5, 5.3, 0.14);

  // VESTIÁRIO: ARMÁRIOS + ESTAÇÃO VISUAL DE EPIs NR-6
  const lockerBodyMat = new THREE.MeshStandardMaterial({ color: 0x1e40af, roughness: 0.38, metalness: 0.58 });
  const lockerFrontMat = new THREE.MeshStandardMaterial({ map: createLockerFrontTexture(), roughness: 0.36, metalness: 0.52 });
  const lockerMats = [lockerFrontMat, lockerBodyMat, lockerBodyMat, lockerBodyMat, lockerBodyMat, lockerBodyMat];

  [-11.65, -10.75, -7.65, -6.75].forEach((lz) => {
    const locker = new THREE.Mesh(new THREE.BoxGeometry(0.62, 2.05, 0.84), lockerMats);
    locker.position.set(-19.35, 1.025, lz);
    locker.castShadow = true; locker.receiveShadow = true;
    scene.add(locker);
  });

  const epiStation = new THREE.Group();
  epiStation.position.set(-19.15, 0, -9.2);

  const counterMat = new THREE.MeshStandardMaterial({ color: 0xe2e8f0, roughness: 0.35, metalness: 0.3 });
  const topShelf = new THREE.Mesh(new THREE.BoxGeometry(0.82, 0.08, 1.85), counterMat);
  topShelf.position.y = 0.92; topShelf.castShadow = true; topShelf.receiveShadow = true;
  epiStation.add(topShelf);
  const botShelf = new THREE.Mesh(new THREE.BoxGeometry(0.76, 0.06, 1.78), steelDark);
  botShelf.position.y = 0.25;
  epiStation.add(botShelf);
  for (const [lx, lz] of [[-0.34, -0.85], [0.34, -0.85], [-0.34, 0.85], [0.34, 0.85]]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.9, 0.06), steelDark);
    leg.position.set(lx, 0.45, lz);
    epiStation.add(leg);
  }

  const helmetMat = new THREE.MeshStandardMaterial({ color: 0xfacc15, roughness: 0.22, metalness: 0.1 });
  [-0.58, -0.22].forEach((hz) => {
    const dome = new THREE.Mesh(new THREE.SphereGeometry(0.145, 16, 12, 0, Math.PI * 2, 0, Math.PI * 0.55), helmetMat);
    dome.position.set(0.06, 0.96, hz); dome.castShadow = true;
    const brim = new THREE.Mesh(new THREE.CylinderGeometry(0.145, 0.165, 0.025, 16), helmetMat);
    brim.position.set(0.10, 0.97, hz);
    epiStation.add(dome, brim);
  });

  const vestMat = new THREE.MeshStandardMaterial({ color: 0xbef264, emissive: 0x3f6212, emissiveIntensity: 0.25, roughness: 0.4 });
  const foldedVest = new THREE.Mesh(new THREE.BoxGeometry(0.36, 0.08, 0.34), vestMat);
  foldedVest.position.set(0.05, 1.0, 0.16); foldedVest.castShadow = true;
  epiStation.add(foldedVest);
  const vestStripe = new THREE.Mesh(new THREE.BoxGeometry(0.37, 0.085, 0.06), new THREE.MeshStandardMaterial({ color: 0xe2e8f0, metalness: 0.4 }));
  vestStripe.position.set(0.05, 1.0, 0.16);
  epiStation.add(vestStripe);

  const earRed = new THREE.MeshStandardMaterial({ color: 0xef4444, roughness: 0.32 });
  const earBand = new THREE.Mesh(new THREE.TorusGeometry(0.11, 0.016, 8, 16, Math.PI), steelDark);
  earBand.position.set(0.08, 1.02, 0.54); earBand.rotation.x = Math.PI / 2;
  const cup1 = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 0.04, 12), earRed);
  cup1.position.set(-0.02, 1.01, 0.54); cup1.rotation.z = Math.PI / 2;
  const cup2 = cup1.clone(); cup2.position.set(0.18, 1.01, 0.54);
  epiStation.add(earBand, cup1, cup2);

  const glassesLens = new THREE.Mesh(
    new THREE.BoxGeometry(0.05, 0.055, 0.16),
    new THREE.MeshStandardMaterial({ color: 0xbae6fd, transparent: true, opacity: 0.72, roughness: 0.08, metalness: 0.2 })
  );
  glassesLens.position.set(0.24, 0.99, 0.74);
  epiStation.add(glassesLens);

  const bootMat = new THREE.MeshStandardMaterial({ color: 0x18181b, roughness: 0.45 });
  const toeMat = new THREE.MeshStandardMaterial({ color: 0xfacc15, roughness: 0.4 });
  [-0.22, 0.08].forEach((bz) => {
    const bootShaft = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.20, 0.13), bootMat);
    bootShaft.position.set(0.02, 0.38, bz); bootShaft.castShadow = true;
    const bootFoot = new THREE.Mesh(new THREE.BoxGeometry(0.26, 0.11, 0.13), bootMat);
    bootFoot.position.set(0.09, 0.33, bz);
    const steelToe = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.06, 0.132), toeMat);
    steelToe.position.set(0.20, 0.31, bz);
    epiStation.add(bootShaft, bootFoot, steelToe);
  });

  const signMesh = new THREE.Mesh(
    new THREE.BoxGeometry(0.06, 0.72, 1.92),
    new THREE.MeshStandardMaterial({ map: createEpiSignTexture(), emissive: 0x0c4a6e, emissiveIntensity: 0.35, roughness: 0.3 })
  );
  signMesh.position.set(-0.55, 2.02, 0);
  epiStation.add(signMesh);

  const epiMarkerMat = new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x38bdf8, emissiveIntensity: 1.8 });
  const epiMarker = new THREE.Mesh(new THREE.OctahedronGeometry(0.18, 0), epiMarkerMat);
  epiMarker.position.set(0.25, 2.45, 0);
  epiStation.add(epiMarker);
  if (animRegistry) animRegistry.epiMarker = epiMarker;

  scene.add(epiStation);
  addCollider('Armarios_Vestiario', -19.25, -9.2, 0.95, 5.8);

  const benchSeat = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.07, 2.8), new THREE.MeshStandardMaterial({ color: 0x92400e, roughness: 0.75 }));
  benchSeat.position.set(-8.85, 0.45, -9.2); benchSeat.castShadow = true;
  scene.add(benchSeat);
  for (const dz of [-1.1, 1.1]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.42, 0.08), steelDark);
    leg.position.set(-8.85, 0.21, -9.2 + dz);
    scene.add(leg);
  }
  addCollider('Banco_Vestiario', -8.85, -9.2, 0.55, 2.9);

  const kiosk = new THREE.Mesh(new THREE.BoxGeometry(0.86, 1.62, 0.42), steelDark);
  kiosk.position.set(-9.5, 0.81, -5.12); kiosk.castShadow = true;
  scene.add(kiosk);
  const screenMat = new THREE.MeshStandardMaterial({ color: 0x0ea5e9, emissive: 0x0284c7, emissiveIntensity: 0.9, roughness: 0.15 });
  const screen = new THREE.Mesh(new THREE.BoxGeometry(0.68, 0.46, 0.04), screenMat);
  screen.position.set(-9.5, 1.30, -4.90);
  scene.add(screen);
  addCollider('Totem_Turno', -9.5, -5.12, 0.92, 0.48);
}

export function buildGate(scene, cfg, addCollider, gatesMap) {
  const group = new THREE.Group();
  group.name = cfg.id;
  group.position.set(cfg.x, 0, cfg.z);

  const hazardMat = new THREE.MeshStandardMaterial({ map: sharedHazardTex, roughness: 0.42, metalness: 0.35 });
  const frameMat = new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.4, metalness: 0.75 });
  const meshMat = new THREE.MeshStandardMaterial({
    map: createWireMeshTexture(), transparent: true, alphaTest: 0.25, side: THREE.DoubleSide, roughness: 0.45, metalness: 0.7
  });

  const panel = new THREE.Group();
  const botBar = new THREE.Mesh(new THREE.BoxGeometry(cfg.largura, 0.42, 0.14), hazardMat);
  botBar.position.y = 0.25;
  const topBar = new THREE.Mesh(new THREE.BoxGeometry(cfg.largura, 0.22, 0.14), hazardMat);
  topBar.position.y = 2.48;
  const grid = new THREE.Mesh(new THREE.BoxGeometry(cfg.largura - 0.16, 1.96, 0.05), meshMat);
  grid.position.y = 1.42;
  for (const sx of [-cfg.largura / 2 + 0.08, cfg.largura / 2 - 0.08]) {
    const stile = new THREE.Mesh(new THREE.BoxGeometry(0.16, 2.55, 0.14), hazardMat);
    stile.position.set(sx, 1.3, 0);
    panel.add(stile);
  }
  panel.add(botBar, topBar, grid);
  group.add(panel);

  const header = new THREE.Mesh(new THREE.BoxGeometry(cfg.largura + 0.2, 0.16, 0.22), frameMat);
  header.position.y = 2.75;
  group.add(header);

  const beaconMat = new THREE.MeshStandardMaterial({
    color: cfg.bloqueado ? 0xef4444 : 0x22c55e,
    emissive: cfg.bloqueado ? 0xef4444 : 0x22c55e,
    emissiveIntensity: 1.8
  });
  const beacon = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.24, 16), beaconMat);
  beacon.position.set(0, 2.95, 0);
  group.add(beacon);

  scene.add(group);
  const collider = addCollider(cfg.id, cfg.x, cfg.z, cfg.largura, 0.35, cfg.bloqueado);

  gatesMap[cfg.id] = {
    cfg, group, panel, beaconMat, collider,
    closedX: 0, openX: cfg.largura - 0.15, isOpen: !cfg.bloqueado
  };
}

export function buildConveyorLine(scene, cfg, addCollider, animRegistry) {
  const group = new THREE.Group();
  group.name = cfg.id;
  group.position.set(cfg.x, 0, cfg.z);

  const alumMat = new THREE.MeshStandardMaterial({ color: 0x94a3b8, roughness: 0.30, metalness: 0.85 });
  const steelDark = new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.40, metalness: 0.78 });
  const drawerBlue = new THREE.MeshStandardMaterial({ color: 0x1d4ed8, roughness: 0.38, metalness: 0.55 });
  const benchMat = new THREE.MeshStandardMaterial({ color: 0xcbd5e1, roughness: 0.42, metalness: 0.28 });
  const beltTex = createBeltTexture();
  const beltMat = new THREE.MeshStandardMaterial({ map: beltTex, roughness: 0.82, metalness: 0.08 });

  const makeTier = (hex, active) => new THREE.MeshStandardMaterial({
    color: hex, emissive: hex, emissiveIntensity: active ? 2.2 : 0.08, roughness: 0.22, metalness: 0.1
  });
  const andonGreen = makeTier(0x22c55e, true);
  const andonAmber = makeTier(0xf59e0b, false);
  const andonRed = makeTier(0xef4444, false);

  const setStatus = (status) => {
    andonGreen.emissiveIntensity = status === 'normal' ? 2.2 : 0.08;
    andonAmber.emissiveIntensity = status === 'alerta' ? 2.6 : 0.08;
    andonRed.emissiveIntensity = status === 'parada' ? 2.8 : 0.08;
  };

  if (cfg.glbUrl) {
    gltfLoader.load(
      cfg.glbUrl,
      (gltf) => {
        gltf.scene.traverse((n) => { if (n.isMesh) { n.castShadow = true; n.receiveShadow = true; } });
        group.add(gltf.scene);
      },
      undefined,
      (err) => console.warn(`[PraxisVirtual] Falha ao carregar modelo da linha ${cfg.id}:`, err)
    );
  } else {
    for (const sx of [-0.72, 0.72]) {
      const rail = new THREE.Mesh(new THREE.BoxGeometry(0.1, 0.24, cfg.comprimento), alumMat);
      rail.position.set(sx, 0.90, 0); rail.castShadow = true; rail.receiveShadow = true;
      group.add(rail);
      const guard = new THREE.Mesh(new THREE.BoxGeometry(0.03, 0.08, cfg.comprimento - 0.2), steelDark);
      guard.position.set(sx > 0 ? sx - 0.04 : sx + 0.04, 1.07, 0);
      group.add(guard);
    }

    const belt = new THREE.Mesh(new THREE.BoxGeometry(1.32, 0.07, cfg.comprimento - 0.22), beltMat);
    belt.position.y = 0.98; belt.receiveShadow = true;
    group.add(belt);

    for (const ez of [-cfg.comprimento / 2 + 0.1, cfg.comprimento / 2 - 0.1]) {
      const roller = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.08, 1.34, 16), alumMat);
      roller.rotation.z = Math.PI / 2; roller.position.set(0, 0.94, ez);
      group.add(roller);
    }

    for (let z = -cfg.comprimento / 2 + 0.55; z <= cfg.comprimento / 2 - 0.4; z += 2.45) {
      for (const sx of [-0.68, 0.68]) {
        const leg = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.88, 0.08), alumMat);
        leg.position.set(sx, 0.44, z); leg.castShadow = true;
        group.add(leg);
        const pad = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.08, 0.04, 10), steelDark);
        pad.position.set(sx, 0.02, z);
        group.add(pad);
      }
      const cross = new THREE.Mesh(new THREE.BoxGeometry(1.36, 0.06, 0.06), alumMat);
      cross.position.set(0, 0.26, z);
      group.add(cross);
    }

    const benchTop = new THREE.Mesh(new THREE.BoxGeometry(0.88, 0.07, 2.4), benchMat);
    benchTop.position.set(1.24, 0.92, 0.4); benchTop.castShadow = true; benchTop.receiveShadow = true;
    group.add(benchTop);
    const drawers = new THREE.Mesh(new THREE.BoxGeometry(0.68, 0.78, 0.65), drawerBlue);
    drawers.position.set(1.24, 0.44, 1.15); drawers.castShadow = true;
    group.add(drawers);

    for (const dz of [-0.65, 1.45]) {
      for (const dx of [0.88, 1.6]) {
        const leg = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.88, 0.06), alumMat);
        leg.position.set(dx, 0.44, dz); group.add(leg);
      }
      const upright = new THREE.Mesh(new THREE.BoxGeometry(0.06, 1.15, 0.06), alumMat);
      upright.position.set(1.6, 1.5, dz); group.add(upright);
    }
    const shelf = new THREE.Mesh(new THREE.BoxGeometry(0.38, 0.05, 2.15), alumMat);
    shelf.position.set(1.44, 1.85, 0.4); group.add(shelf);
    const klt = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.18, 0.42), drawerBlue);
    klt.position.set(1.2, 1.04, -0.35); klt.castShadow = true; group.add(klt);
    const monitor = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.36, 0.56), steelDark);
    monitor.position.set(1.52, 1.42, 0.8); group.add(monitor);

    const pole = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 1.85, 12), alumMat);
    pole.position.set(0.86, 1.82, -cfg.comprimento / 2 + 0.45); group.add(pole);

    const tGreen = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.075, 0.16, 14), andonGreen);
    const tAmber = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.075, 0.16, 14), andonAmber);
    const tRed = new THREE.Mesh(new THREE.CylinderGeometry(0.075, 0.075, 0.16, 14), andonRed);
    tGreen.position.set(0.86, 2.75, -cfg.comprimento / 2 + 0.45);
    tAmber.position.set(0.86, 2.93, -cfg.comprimento / 2 + 0.45);
    tRed.position.set(0.86, 3.11, -cfg.comprimento / 2 + 0.45);
    group.add(tGreen, tAmber, tRed);

    // Cabines Industriais de Entrada (Alimentador) e Saída (Inspeção/Transferência) com cortina de PVC
    // Garantem fluxo contínuo sem peças surgindo ou sumindo no ar
    const hoodDarkMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.42, metalness: 0.72 });
    const safetyYellowMat = new THREE.MeshStandardMaterial({ color: 0xeab308, roughness: 0.35, metalness: 0.3 });
    const curtainMat = new THREE.MeshStandardMaterial({ color: 0x0b1220, transparent: true, opacity: 0.86, roughness: 0.5, side: THREE.DoubleSide });
    const scannerGlowMat = new THREE.MeshStandardMaterial({ color: 0x38bdf8, emissive: 0x0284c7, emissiveIntensity: 1.6 });

    const buildEndHood = (zPos, isExit) => {
      const hood = new THREE.Group();
      hood.position.set(0, 0, zPos);
      const body = new THREE.Mesh(new THREE.BoxGeometry(1.56, 0.88, 0.78), hoodDarkMat);
      body.position.set(0, 1.38, 0);
      body.castShadow = true;
      const topTrim = new THREE.Mesh(new THREE.BoxGeometry(1.60, 0.08, 0.82), isExit ? drawerBlue : safetyYellowMat);
      topTrim.position.set(0, 1.84, 0);
      const baseCab = new THREE.Mesh(new THREE.BoxGeometry(1.52, 0.94, 0.74), steelDark);
      baseCab.position.set(0, 0.47, 0);
      baseCab.castShadow = true;
      // Cortina de tiras PVC na face voltada para a esteira
      const curtain = new THREE.Mesh(new THREE.PlaneGeometry(1.24, 0.56), curtainMat);
      curtain.position.set(0, 1.30, isExit ? -0.40 : 0.40);
      const ledBar = new THREE.Mesh(new THREE.BoxGeometry(1.12, 0.04, 0.04), isExit ? scannerGlowMat : safetyYellowMat);
      ledBar.position.set(0, 1.66, isExit ? -0.40 : 0.40);
      hood.add(baseCab, body, topTrim, curtain, ledBar);
      return hood;
    };
    group.add(buildEndHood(-cfg.comprimento / 2 + 0.28, false));
    group.add(buildEndHood(cfg.comprimento / 2 - 0.28, true));

    // Pórtico central de visão / inspeção automática sobre a esteira
    const archGroup = new THREE.Group();
    for (const ax of [-0.74, 0.74]) {
      const post = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.86, 0.10), alumMat);
      post.position.set(ax, 1.42, 0);
      archGroup.add(post);
    }
    const crossBar = new THREE.Mesh(new THREE.BoxGeometry(1.56, 0.10, 0.14), steelDark);
    crossBar.position.set(0, 1.84, 0);
    const camBox = new THREE.Mesh(new THREE.BoxGeometry(0.24, 0.14, 0.18), hoodDarkMat);
    camBox.position.set(0, 1.74, 0);
    const camLens = new THREE.Mesh(new THREE.CylinderGeometry(0.045, 0.045, 0.04, 14), scannerGlowMat);
    camLens.position.set(0, 1.66, 0);
    archGroup.add(crossBar, camBox, camLens);
    group.add(archGroup);

    const housingMat = new THREE.MeshStandardMaterial({ color: 0x334155, roughness: 0.32, metalness: 0.82 });
    const copperMat = new THREE.MeshStandardMaterial({ color: 0xd97706, roughness: 0.26, metalness: 0.88 });
    const parts = [];
    const minZ = -cfg.comprimento / 2 + 0.22;
    const maxZ = cfg.comprimento / 2 - 0.22;
    const spanZ = maxZ - minZ;
    const partCount = 5;
    for (let i = 0; i < partCount; i++) {
      const unit = new THREE.Group();
      const base = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.16, 0.38), housingMat);
      base.castShadow = true;
      const coil = new THREE.Mesh(new THREE.CylinderGeometry(0.11, 0.11, 0.24, 14), copperMat);
      coil.rotation.z = Math.PI / 2; coil.position.y = 0.14;
      unit.add(base, coil);
      unit.position.set(0, 1.10, minZ + (i + 0.5) * (spanZ / partCount));
      group.add(unit);
      parts.push(unit);
    }

    animRegistry.lines[cfg.id] = {
      beltTex, parts,
      minZ, maxZ,
      beltLengthM: cfg.comprimento - 0.22,
      setStatus, status: 'normal'
    };
  }

  scene.add(group);
  addCollider(cfg.id, cfg.x + 0.32, cfg.z, cfg.largura + 0.35, cfg.comprimento);
}

function createDetailedPallet() {
  const g = new THREE.Group();
  const wood = new THREE.MeshStandardMaterial({ color: 0x9a6b39, roughness: 0.88 });
  for (const dz of [-0.52, 0, 0.52]) {
    const runner = new THREE.Mesh(new THREE.BoxGeometry(1.15, 0.10, 0.11), wood);
    runner.position.set(0, 0.05, dz); runner.castShadow = true; g.add(runner);
  }
  for (let i = -2; i <= 2; i++) {
    const slat = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.035, 1.22), wood);
    slat.position.set(i * 0.23, 0.12, 0); slat.castShadow = true; slat.receiveShadow = true; g.add(slat);
  }
  return g;
}

export function buildObstacle(scene, cfg, addCollider) {
  const group = new THREE.Group();
  group.name = cfg.id;
  group.position.set(cfg.x, 0, cfg.z);

  const problemGroup = new THREE.Group();
  const fixedGroup = new THREE.Group();
  fixedGroup.visible = false;

  const cartonMat = new THREE.MeshStandardMaterial({ map: sharedCardboardTex, roughness: 0.88 });
  const redMat = new THREE.MeshStandardMaterial({ color: 0xdc2626, roughness: 0.32, metalness: 0.42 });
  const steelMat = new THREE.MeshStandardMaterial({ color: 0x64748b, roughness: 0.32, metalness: 0.80 });
  const blueMat = new THREE.MeshStandardMaterial({ color: 0x0284c7, roughness: 0.38, metalness: 0.45 });

  const markerMat = new THREE.MeshStandardMaterial({ color: 0xf59e0b, emissive: 0xf59e0b, emissiveIntensity: 1.6 });
  const marker = new THREE.Mesh(new THREE.OctahedronGeometry(0.16, 0), markerMat);
  marker.position.set(0, 2.05, 0);
  group.add(marker);

  const padOffsets = {
    hidrante: [1.55, 0],
    caixas_corredor: [0, 1.35],
    oleo_piso: [0, 1.35],
    descarte_irregular: [0, 1.35],
    carrinho_travado: [-1.45, 0],
    ferramenta_solta: [-1.25, 0],
    fio_exposto: [0, -1.25],
    quadro_gestao: [0, 1.15]
  };
  const [ox, oz] = padOffsets[cfg.tipoVisual] || [0, 1.25];
  const floorPad = createInteractPad(scene, cfg.x + ox, cfg.z + oz, 'amber');

  if (cfg.tipoVisual === 'hidrante') {
    const cab = new THREE.Mesh(new THREE.BoxGeometry(0.32, 1.06, 0.78), redMat);
    cab.position.set(-0.92, 1.42, 0); cab.castShadow = true; group.add(cab);
    const glass = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.66, 0.48), new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.1, metalness: 0.4 }));
    glass.position.set(-0.75, 1.44, 0); group.add(glass);
    const pipe = new THREE.Mesh(new THREE.CylinderGeometry(0.055, 0.055, 5.2, 12), redMat);
    pipe.position.set(-0.96, 4.4, -0.22); group.add(pipe);

    const pallet = createDetailedPallet();
    pallet.position.set(0.18, 0, 0); problemGroup.add(pallet);
    [[0.18, 0.40, -0.28, 0.05], [0.16, 0.40, 0.30, -0.06], [0.22, 0.88, -0.18, 0.12], [-0.12, 0.78, 0.28, -0.1]].forEach(([x, y, z, ry]) => {
      const b = new THREE.Mesh(new THREE.BoxGeometry(0.54, 0.46, 0.50), cartonMat);
      b.position.set(x, y, z); b.rotation.y = ry; b.castShadow = true; b.receiveShadow = true; problemGroup.add(b);
    });
  } else if (cfg.tipoVisual === 'caixas_corredor') {
    const pallet = createDetailedPallet();
    pallet.scale.set(0.95, 1, 0.85); problemGroup.add(pallet);
    [[-0.28, 0.38, -0.18, 0.12], [0.28, 0.38, 0.14, -0.1], [0.02, 0.84, -0.04, 0.08]].forEach(([x, y, z, ry]) => {
      const b = new THREE.Mesh(new THREE.BoxGeometry(0.52, 0.46, 0.48), cartonMat);
      b.position.set(x, y, z); b.rotation.y = ry; b.castShadow = true; problemGroup.add(b);
    });
  } else if (cfg.tipoVisual === 'oleo_piso') {
    const oilMat = new THREE.MeshStandardMaterial({ color: 0x090d16, roughness: 0.05, metalness: 0.92 });
    const puddle = new THREE.Mesh(new THREE.CylinderGeometry(0.88, 0.94, 0.015, 24), oilMat);
    puddle.position.y = 0.015; puddle.scale.set(1.25, 1, 0.85); problemGroup.add(puddle);
    const cone = new THREE.Mesh(new THREE.ConeGeometry(0.20, 0.65, 14), new THREE.MeshStandardMaterial({ color: 0xfacc15, roughness: 0.38 }));
    cone.position.y = 0.325; cone.castShadow = true; fixedGroup.add(cone);
  } else if (cfg.tipoVisual === 'descarte_irregular') {
    const drum = new THREE.Mesh(new THREE.CylinderGeometry(0.36, 0.36, 0.92, 18), steelMat);
    drum.position.y = 0.46; drum.castShadow = true; problemGroup.add(drum);
    const s1 = new THREE.Mesh(new THREE.BoxGeometry(0.42, 0.26, 0.32), cartonMat);
    s1.position.set(0.06, 1.0, 0); s1.rotation.z = 0.32; problemGroup.add(s1);
    const s2 = new THREE.Mesh(new THREE.BoxGeometry(0.30, 0.22, 0.26), redMat);
    s2.position.set(-0.34, 0.12, 0.34); problemGroup.add(s2);
    [[-0.46, 0x2563eb], [0, 0xdc2626], [0.46, 0xeab308]].forEach(([dx, col]) => {
      const bin = new THREE.Mesh(new THREE.BoxGeometry(0.38, 0.76, 0.38), new THREE.MeshStandardMaterial({ color: col, roughness: 0.38 }));
      bin.position.set(dx, 0.38, 0); bin.castShadow = true; fixedGroup.add(bin);
    });
  } else if (cfg.tipoVisual === 'carrinho_travado') {
    const deck = new THREE.Mesh(new THREE.BoxGeometry(1.32, 0.1, 0.78), blueMat);
    deck.position.y = 0.28; deck.rotation.z = 0.06; deck.castShadow = true; problemGroup.add(deck);
    const wheelMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.8 });
    [[-0.5, -0.3], [-0.5, 0.3], [0.5, -0.3], [0.5, 0.3]].forEach(([wx, wz]) => {
      const w = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.09, 0.05, 12), wheelMat);
      w.rotation.x = Math.PI / 2; w.position.set(wx, 0.1, wz); problemGroup.add(w);
    });
    const handle = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.86, 0.74), steelMat);
    handle.position.set(-0.63, 0.72, 0); problemGroup.add(handle);
    const load = new THREE.Mesh(new THREE.BoxGeometry(0.72, 0.50, 0.56), cartonMat);
    load.position.set(0.12, 0.58, 0); load.rotation.z = 0.06; load.castShadow = true; problemGroup.add(load);
  } else if (cfg.tipoVisual === 'ferramenta_solta') {
    const table = new THREE.Mesh(new THREE.BoxGeometry(0.9, 0.08, 1.8), steelMat);
    table.position.y = 0.88; table.castShadow = true; group.add(table);
    for (const [lx, lz] of [[-0.38, -0.8], [0.38, -0.8], [-0.38, 0.8], [0.38, 0.8]]) {
      const leg = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.86, 0.06), steelMat);
      leg.position.set(lx, 0.43, lz); group.add(leg);
    }
    for (let i = 0; i < 6; i++) {
      const tool = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.035, 0.065),
        new THREE.MeshStandardMaterial({ color: i % 2 ? 0xe2e8f0 : 0xdc2626, metalness: 0.85, roughness: 0.22 }));
      tool.position.set((i % 3 - 1) * 0.22, 0.94, -0.55 + i * 0.22);
      tool.rotation.y = i * 0.7; problemGroup.add(tool);
    }
    const tray = new THREE.Mesh(new THREE.BoxGeometry(0.58, 0.08, 1.25), blueMat);
    tray.position.y = 0.96; fixedGroup.add(tray);
  } else if (cfg.tipoVisual === 'fio_exposto') {
    const wire = new THREE.Mesh(new THREE.CylinderGeometry(0.035, 0.035, 4.6, 10), new THREE.MeshStandardMaterial({ color: 0xf97316, roughness: 0.45 }));
    wire.rotation.z = Math.PI / 2; wire.position.set(0, 0.04, 0); problemGroup.add(wire);
    const ramp = new THREE.Mesh(new THREE.BoxGeometry(4.6, 0.09, 0.36), new THREE.MeshStandardMaterial({ map: sharedHazardTex, roughness: 0.55 }));
    ramp.position.set(0, 0.045, 0); fixedGroup.add(ramp);
  } else if (cfg.tipoVisual === 'quadro_gestao') {
    const stand = new THREE.Mesh(new THREE.BoxGeometry(1.75, 1.15, 0.08), new THREE.MeshStandardMaterial({ map: createBoardTexture(false), roughness: 0.4 }));
    stand.position.set(0, 1.55, 0); problemGroup.add(stand);
    const standOk = new THREE.Mesh(new THREE.BoxGeometry(1.75, 1.15, 0.08), new THREE.MeshStandardMaterial({ map: createBoardTexture(true), roughness: 0.35 }));
    standOk.position.set(0, 1.55, 0); fixedGroup.add(standOk);
    for (const dx of [-0.78, 0.78]) {
      const leg = new THREE.Mesh(new THREE.BoxGeometry(0.07, 2.15, 0.07), steelMat);
      leg.position.set(dx, 1.075, 0); group.add(leg);
    }
  }

  group.add(problemGroup, fixedGroup);
  scene.add(group);

  const hasSolidBlock = !['oleo_piso', 'fio_exposto', 'quadro_gestao'].includes(cfg.tipoVisual);
  const collider = addCollider(cfg.id, cfg.x, cfg.z, cfg.colLargura, cfg.colProfundidade, hasSolidBlock);

  return {
    cfg, group, problemGroup, fixedGroup, marker, markerMat, collider, hasSolidBlock,
    floorPad, interactX: cfg.x + ox, interactZ: cfg.z + oz
  };
}

export function buildAvatar(scene, cfg) {
  const root = new THREE.Group();
  root.name = cfg.id;
  root.position.set(cfg.spawn.x, 0, cfg.spawn.z);

  const visual = new THREE.Group();
  visual.name = 'Avatar_Visual';

  const skinMat = new THREE.MeshStandardMaterial({ color: 0xd9a06c, roughness: 0.62 });
  const hairMat = new THREE.MeshStandardMaterial({ color: 0x1c1917, roughness: 0.85 });
  const uniformMat = new THREE.MeshStandardMaterial({ color: 0x172554, roughness: 0.72 });
  const pantsMat = new THREE.MeshStandardMaterial({ color: 0x0f1b42, roughness: 0.78 });
  const bootMat = new THREE.MeshStandardMaterial({ color: 0x18181b, roughness: 0.45 });
  const vestMat = new THREE.MeshStandardMaterial({
    color: 0xa3e635, emissive: 0x365314, emissiveIntensity: 0.14, roughness: 0.68, side: THREE.DoubleSide
  });
  const reflMat = new THREE.MeshStandardMaterial({
    color: 0xe2e8f0, emissive: 0x94a3b8, emissiveIntensity: 0.35, roughness: 0.25, metalness: 0.45, side: THREE.DoubleSide
  });
  const helmetMat = new THREE.MeshStandardMaterial({ color: 0xfacc15, roughness: 0.24, metalness: 0.12 });

  const procedural = new THREE.Group();

  const makeLeg = (x) => {
    const pivot = new THREE.Group();
    pivot.position.set(x, 0.88, 0);
    const thigh = new THREE.Mesh(new THREE.CapsuleGeometry(0.088, 0.56, 6, 12), pantsMat);
    thigh.position.y = -0.38; thigh.castShadow = true; pivot.add(thigh);
    const stripe = new THREE.Mesh(new THREE.CylinderGeometry(0.084, 0.082, 0.055, 12), reflMat);
    stripe.position.y = -0.62; pivot.add(stripe);
    const boot = new THREE.Mesh(new THREE.BoxGeometry(0.145, 0.13, 0.27), bootMat);
    boot.position.set(0, -0.81, 0.045); boot.castShadow = true; pivot.add(boot);
    return pivot;
  };
  const leftLeg = makeLeg(-0.125);
  const rightLeg = makeLeg(0.125);
  procedural.add(leftLeg, rightLeg);

  const pelvis = new THREE.Mesh(new THREE.BoxGeometry(0.39, 0.18, 0.22), pantsMat);
  pelvis.position.y = 0.89; pelvis.castShadow = true; procedural.add(pelvis);

  const torso = new THREE.Mesh(new THREE.CapsuleGeometry(0.20, 0.30, 6, 14), uniformMat);
  torso.scale.set(1.12, 1.0, 0.68); torso.position.y = 1.22; torso.castShadow = true; procedural.add(torso);

  const neck = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.068, 0.12, 12), skinMat);
  neck.position.y = 1.54; procedural.add(neck);

  const head = new THREE.Mesh(new THREE.SphereGeometry(0.135, 18, 16), skinMat);
  head.scale.set(0.92, 1.05, 0.96); head.position.y = 1.66; head.castShadow = true; procedural.add(head);

  const hair = new THREE.Mesh(new THREE.SphereGeometry(0.138, 16, 12, 0, Math.PI * 2, 0, Math.PI * 0.56), hairMat);
  hair.position.set(0, 1.68, -0.015); procedural.add(hair);

  const makeArm = (x) => {
    const pivot = new THREE.Group();
    pivot.position.set(x, 1.41, 0);
    const arm = new THREE.Mesh(new THREE.CapsuleGeometry(0.062, 0.44, 6, 12), uniformMat);
    arm.position.y = -0.26; arm.castShadow = true; pivot.add(arm);
    const hand = new THREE.Mesh(new THREE.SphereGeometry(0.052, 10, 10), skinMat);
    hand.position.y = -0.56; pivot.add(hand);
    return pivot;
  };
  const leftArm = makeArm(-0.275);
  const rightArm = makeArm(0.275);
  procedural.add(leftArm, rightArm);

  // ============================================================
  // EPIs NR-6 SEPARADOS POR OSSO (TRONCO + CABEÇA) PARA GLB
  // ============================================================
  const torsoEpi = new THREE.Group();
  torsoEpi.name = 'EPI_Tronco';
  const headEpi = new THREE.Group();
  headEpi.name = 'EPI_Cabeca';

  const vestTrimMat = new THREE.MeshStandardMaterial({ color: 0x1e293b, roughness: 0.75, side: THREE.DoubleSide });

  // Colete anatômico com folga traseira/dianteira calibrada para malha Mixamo (sem vazamento nas costas)
  const vestShell = new THREE.Mesh(new THREE.CylinderGeometry(0.214, 0.194, 0.36, 30, 1, true), vestMat);
  vestShell.scale.set(1.04, 1.0, 0.88);
  vestShell.position.set(0, 1.14, 0.002);
  vestShell.castShadow = true;
  torsoEpi.add(vestShell);

  // Acabamento de gola/borda superior e inferior para visual profissional
  [
    { y: 1.32, r: 0.215 },
    { y: 0.96, r: 0.195 }
  ].forEach(({ y, r }) => {
    const trim = new THREE.Mesh(new THREE.CylinderGeometry(r, r, 0.014, 30, 1, true), vestTrimMat);
    trim.scale.set(1.04, 1.0, 0.88);
    trim.position.set(0, y, 0.002);
    torsoEpi.add(trim);
  });

  // Faixas refletivas horizontais (360° com folga externa de +4mm)
  [
    { y: 1.04, rTop: 0.204, rBot: 0.201 },
    { y: 1.18, rTop: 0.212, rBot: 0.209 }
  ].forEach(({ y, rTop, rBot }) => {
    const band = new THREE.Mesh(new THREE.CylinderGeometry(rTop, rBot, 0.032, 30, 1, true), reflMat);
    band.scale.set(1.04, 1.0, 0.88);
    band.position.set(0, y, 0.002);
    torsoEpi.add(band);
  });

  // Faixas refletivas verticais (frente e costas) e fecho zíper central
  [
    { start: 0.36, len: 0.15, mat: reflMat },
    { start: -0.51, len: 0.15, mat: reflMat },
    { start: Math.PI + 0.36, len: 0.15, mat: reflMat },
    { start: Math.PI - 0.51, len: 0.15, mat: reflMat },
    { start: -0.04, len: 0.08, mat: vestTrimMat }
  ].forEach(({ start, len, mat }) => {
    const strip = new THREE.Mesh(new THREE.CylinderGeometry(0.219, 0.199, 0.354, 10, 1, true, start, len), mat);
    strip.scale.set(1.04, 1.0, 0.88);
    strip.position.set(0, 1.14, 0.002);
    torsoEpi.add(strip);
  });

   // Capacete industrial oval com folga para cabelo + nervura curva integrada
  const helmet = new THREE.Mesh(
    new THREE.SphereGeometry(0.122, 22, 16, 0, Math.PI * 2, 0, Math.PI * 0.56),
    helmetMat
  );
  helmet.scale.set(1.02, 0.96, 1.16);
  helmet.position.set(0, 1.665, 0.006);
  helmet.castShadow = true;
  headEpi.add(helmet);

  const helmetRidge = new THREE.Mesh(new THREE.TorusGeometry(0.122, 0.011, 8, 20, Math.PI * 0.72), helmetMat);
  helmetRidge.rotation.set(0, Math.PI / 2, Math.PI * 0.14);
  helmetRidge.scale.set(1.16, 0.96, 1.0);
  helmetRidge.position.set(0, 1.665, 0.006);
  headEpi.add(helmetRidge);

  const helmetVisor = new THREE.Mesh(
    new THREE.CylinderGeometry(0.118, 0.132, 0.014, 22, 1, false, -Math.PI * 0.36, Math.PI * 0.72),
    helmetMat
  );
  helmetVisor.scale.set(1.02, 1.0, 1.24);
  helmetVisor.position.set(0, 1.662, 0.038);
  headEpi.add(helmetVisor);

  // Protetor auricular encostado às orelhas
  const earMat = new THREE.MeshStandardMaterial({ color: 0xef4444, roughness: 0.35 });
  const earPadMat = new THREE.MeshStandardMaterial({ color: 0x18181b, roughness: 0.7 });
  const earArch = new THREE.Mesh(new THREE.TorusGeometry(0.104, 0.006, 8, 20, Math.PI), earPadMat);
  earArch.position.set(0, 1.595, 0.002);
  headEpi.add(earArch);
  for (const ex of [-0.102, 0.102]) {
    const muff = new THREE.Mesh(new THREE.CylinderGeometry(0.028, 0.032, 0.022, 14), earMat);
    muff.rotation.z = Math.PI / 2;
    muff.scale.set(1.22, 1.0, 0.92);
    muff.position.set(ex, 1.595, 0.002);
    headEpi.add(muff);
    const cushion = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, 0.01, 14), earPadMat);
    cushion.rotation.z = Math.PI / 2;
    cushion.scale.set(1.22, 1.0, 0.92);
    cushion.position.set(ex * 0.90, 1.595, 0.002);
    headEpi.add(cushion);
  }

  // Óculos de proteção NR-6 avançados à frente dos olhos + armação superior
  const glassesMat = new THREE.MeshStandardMaterial({
    color: 0xbae6fd, transparent: true, opacity: 0.36, roughness: 0.08, metalness: 0.25, side: THREE.DoubleSide
  });
  const glassesVisor = new THREE.Mesh(
    new THREE.CylinderGeometry(0.088, 0.088, 0.036, 22, 1, true, -1.0, 2.0),
    glassesMat
  );
  glassesVisor.position.set(0, 1.612, 0.044);
  headEpi.add(glassesVisor);

  const glassesFrame = new THREE.Mesh(
    new THREE.CylinderGeometry(0.089, 0.089, 0.007, 22, 1, true, -1.02, 2.04),
    earPadMat
  );
  glassesFrame.position.set(0, 1.629, 0.044);
  headEpi.add(glassesFrame);

  for (const gx of [-0.078, 0.078]) {
    const temple = new THREE.Mesh(new THREE.BoxGeometry(0.007, 0.007, 0.088), earPadMat);
    temple.position.set(gx, 1.618, 0.046);
    headEpi.add(temple);
  }

  torsoEpi.visible = false;
  headEpi.visible = false;

  // Controlador unificado compatível com avatarApi.epiGroup.visible
  const epiGroup = new THREE.Group();
  const epiParts = [torsoEpi, headEpi];
  let _epiVisible = false;
  Object.defineProperty(epiGroup, 'visible', {
    get() { return _epiVisible; },
    set(v) {
      _epiVisible = Boolean(v);
      epiParts.forEach((p) => { p.visible = _epiVisible; });
    }
  });

  visual.add(procedural, torsoEpi, headEpi);
  root.add(visual);
  scene.add(root);

  const avatarApi = {
    root, visual, leftLeg, rightLeg, leftArm, rightArm, epiGroup,
    walkCycle: 0, usingGLB: false, mixer: null, actions: {}, currentAction: null,
    setMoving(isMoving) {
      if (!this.usingGLB || !this.mixer) return;
      const target = isMoving ? (this.actions.walk || this.actions.idle) : (this.actions.idle || this.actions.walk);
      if (target && target !== this.currentAction) {
        if (this.currentAction) this.currentAction.fadeOut(0.18);
        target.reset().fadeIn(0.18).play();
        this.currentAction = target;
      }
    }
  };

  if (cfg.glbUrl) {
    gltfLoader.load(cfg.glbUrl, (gltf) => {
      const model = gltf.scene;
      let headBone = null;
      let spine1Bone = null;
      let spine2Bone = null;
      let spineBone = null;

      model.traverse((n) => {
        if (n.isMesh) {
          n.castShadow = true;
          n.receiveShadow = false;
        }
        if (n.isBone) {
          const bn = n.name.toLowerCase();
          if (!headBone && /head(?!.*end)/.test(bn)) headBone = n;
          if (!spine1Bone && /spine1/.test(bn)) spine1Bone = n;
          if (!spine2Bone && /spine2/.test(bn)) spine2Bone = n;
          if (!spineBone && /spine(?!\d)/.test(bn)) spineBone = n;
        }
      });

      const box = new THREE.Box3().setFromObject(model);
      const size = box.getSize(new THREE.Vector3());
      if (size.y > 0.01) {
        const scale = 1.75 / size.y;
        model.scale.setScalar(scale);
        model.position.y = -box.min.y * scale;
      }
      procedural.visible = false;
      visual.add(model);
      avatarApi.usingGLB = true;

      // Acopla cabeça e tronco aos ossos do esqueleto Mixamo ainda em T-Pose
      root.updateMatrixWorld(true);
      const torsoBone = spine1Bone || spine2Bone || spineBone;
      if (headBone) headBone.attach(headEpi);
      if (torsoBone) torsoBone.attach(torsoEpi);
      headEpi.visible = avatarApi.epiGroup.visible;
      torsoEpi.visible = avatarApi.epiGroup.visible;

      const validClips = (gltf.animations || []).filter((c) => c.tracks && c.tracks.length > 0 && c.duration > 0);
      if (validClips.length > 0) {
        const mixer = new THREE.AnimationMixer(model);
        avatarApi.mixer = mixer;
        validClips.forEach((clip) => {
          const name = clip.name.toLowerCase();
          if (name.includes('walk') || name.includes('run')) avatarApi.actions.walk = mixer.clipAction(clip);
          if (name.includes('idle') || name.includes('stand')) avatarApi.actions.idle = mixer.clipAction(clip);
        });
        if (!avatarApi.actions.walk) avatarApi.actions.walk = mixer.clipAction(validClips[validClips.length - 1]);
        if (!avatarApi.actions.idle) {
          if (validClips.length > 1) {
            avatarApi.actions.idle = mixer.clipAction(validClips[0]);
          } else {
            const idleClip = validClips[0].clone();
            idleClip.name = 'Idle_Pose';
            const idleAct = mixer.clipAction(idleClip);
            idleAct.timeScale = 0;
            avatarApi.actions.idle = idleAct;
          }
        }
        avatarApi.currentAction = avatarApi.actions.idle;
        avatarApi.currentAction.play();
      }
    }, undefined, (err) => {
      console.warn('[PraxisVirtual] Falha ao carregar avatar GLB; mantendo fallback procedural:', err);
    });
  }

  return avatarApi;
}