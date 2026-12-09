import * as THREE from 'three';
import { tryMountCustomGLB } from './assetLoader.js';
import { getIndustrialPbrKit } from './pbrMaterials.js';

// =========================================================================
// GERADORES DE TEXTURAS PBR PROCEDURAIS DE ALTA DEFINIÇÃO (CANVAS)
// =========================================================================
function makeWingSign(title, subtitle, accent = '#38bdf8', bg = '#0f172a') {
  const c = document.createElement('canvas');
  c.width = 1024; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = bg; ctx.fillRect(0, 0, 1024, 256);
  ctx.strokeStyle = accent; ctx.lineWidth = 12; ctx.strokeRect(8, 8, 1008, 240);
  ctx.fillStyle = accent; ctx.fillRect(22, 22, 980, 86);
  ctx.fillStyle = '#0f172a'; ctx.font = 'bold 38px Segoe UI, sans-serif';
  ctx.textAlign = 'center'; ctx.textBaseline = 'middle';
  ctx.fillText(title, 512, 65, 920);
  ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 28px Segoe UI, sans-serif';
  ctx.fillText(subtitle, 512, 178, 920);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeWingFloorTexture(zones) {
  const c = document.createElement('canvas');
  c.width = 1024; c.height = 1024;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#73808f'; ctx.fillRect(0, 0, 1024, 1024);

  // Juntas de dilatação do piso epóxi/concreto
  ctx.strokeStyle = 'rgba(15, 23, 42, 0.16)'; ctx.lineWidth = 2;
  for (let i = 0; i <= 1024; i += 64) {
    ctx.beginPath(); ctx.moveTo(i, 0); ctx.lineTo(i, 1024); ctx.stroke();
    ctx.beginPath(); ctx.moveTo(0, i); ctx.lineTo(1024, i); ctx.stroke();
  }
  ctx.strokeStyle = '#facc15'; ctx.lineWidth = 10; ctx.strokeRect(14, 14, 996, 996);

  const px = (n) => n * 1024;
  zones.forEach((z) => {
    ctx.fillStyle = z.fill;
    ctx.fillRect(px(z.x), px(z.y), px(z.w), px(z.h));
    ctx.strokeStyle = z.border; ctx.lineWidth = 6;
    ctx.strokeRect(px(z.x), px(z.y), px(z.w), px(z.h));
    ctx.fillStyle = 'rgba(248, 250, 252, 0.72)';
    ctx.font = 'bold 26px Segoe UI, sans-serif'; ctx.textAlign = 'center';
    ctx.fillText(z.label, px(z.x + z.w / 2), px(z.y + z.h - 0.05), px(z.w) - 24);
  });

  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeWallTexture() {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 512;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#cbd5e1'; ctx.fillRect(0, 0, 512, 340);
  for (let x = 0; x < 512; x += 24) {
    ctx.fillStyle = 'rgba(15, 23, 42, 0.1)'; ctx.fillRect(x, 0, 8, 340);
    ctx.fillStyle = 'rgba(255, 255, 255, 0.2)'; ctx.fillRect(x + 8, 0, 4, 340);
  }
  ctx.fillStyle = '#64748b'; ctx.fillRect(0, 340, 512, 172);
  ctx.fillStyle = '#facc15'; ctx.fillRect(0, 336, 512, 8);
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = THREE.RepeatWrapping; tex.repeat.set(6, 1);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeHazardStripeTex(repX = 4, repY = 1) {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#facc15'; ctx.fillRect(0, 0, 256, 256);
  ctx.fillStyle = '#111827';
  for (let i = -256; i < 512; i += 64) {
    ctx.beginPath();
    ctx.moveTo(i, 0); ctx.lineTo(i + 30, 0);
    ctx.lineTo(i - 226, 256); ctx.lineTo(i - 256, 256);
    ctx.closePath(); ctx.fill();
  }
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping;
  tex.repeat.set(repX, repY);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeTruckSideTex() {
  const c = document.createElement('canvas');
  c.width = 1024; c.height = 512;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#e2e8f0'; ctx.fillRect(0, 0, 1024, 512);
  // Chapas metálicas verticais com rebites
  for (let x = 0; x < 1024; x += 64) {
    ctx.fillStyle = 'rgba(15, 23, 42, 0.08)'; ctx.fillRect(x, 0, 4, 512);
    ctx.fillStyle = 'rgba(255, 255, 255, 0.4)'; ctx.fillRect(x + 4, 0, 3, 512);
  }
  // Faixas corporativas SENAI / Logística
  ctx.fillStyle = '#0f172a'; ctx.fillRect(0, 320, 1024, 96);
  ctx.fillStyle = '#0284c7'; ctx.fillRect(0, 290, 1024, 34);
  ctx.fillStyle = '#f59e0b'; ctx.fillRect(0, 416, 1024, 16);

  ctx.fillStyle = '#0f172a'; ctx.font = 'bold 64px Segoe UI, sans-serif'; ctx.textAlign = 'center';
  ctx.fillText('PRAXISVIRTUAL', 512, 155);
  ctx.fillStyle = '#0284c7'; ctx.font = 'bold 34px Segoe UI, sans-serif';
  ctx.fillText('LOGÍSTICA INTEGRADA · SENAI/SC', 512, 222);
  ctx.fillStyle = '#f8fafc'; ctx.font = 'bold 30px Segoe UI, sans-serif';
  ctx.fillText('FROTA PRÓPRIA · CARGA PALETIZADA FIFO', 512, 378);

  // Faixa refletiva CONTRAN inferior
  for (let x = 20; x < 1000; x += 64) {
    ctx.fillStyle = (x / 64) % 2 === 0 ? '#ef4444' : '#ffffff';
    ctx.fillRect(x, 466, 48, 22);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeDiamondPlateTex() {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#334155'; ctx.fillRect(0, 0, 256, 256);
  ctx.strokeStyle = '#64748b'; ctx.lineWidth = 3;
  for (let y = 16; y < 256; y += 32) {
    for (let x = 16; x < 256; x += 32) {
      ctx.beginPath(); ctx.moveTo(x - 8, y); ctx.lineTo(x + 8, y); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(x, y - 8); ctx.lineTo(x, y + 8); ctx.stroke();
    }
  }
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = tex.wrapT = THREE.RepeatWrapping; tex.repeat.set(3, 3);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeElectricalPanelTex() {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 512;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#64748b'; ctx.fillRect(0, 0, 512, 512);
  ctx.strokeStyle = '#1e293b'; ctx.lineWidth = 10; ctx.strokeRect(14, 14, 484, 484);
  ctx.strokeStyle = '#334155'; ctx.lineWidth = 4;
  ctx.beginPath(); ctx.moveTo(256, 14); ctx.lineTo(256, 498); ctx.stroke();

  // Triângulo de perigo alta tensão NR-10
  ctx.fillStyle = '#facc15';
  ctx.beginPath(); ctx.moveTo(135, 62); ctx.lineTo(205, 182); ctx.lineTo(65, 182); ctx.closePath(); ctx.fill();
  ctx.strokeStyle = '#0f172a'; ctx.lineWidth = 6; ctx.stroke();
  ctx.fillStyle = '#0f172a'; ctx.font = 'bold 54px Segoe UI'; ctx.textAlign = 'center';
  ctx.fillText('⚡', 135, 162);
  ctx.fillStyle = '#0f172a'; ctx.fillRect(42, 196, 186, 42);
  ctx.fillStyle = '#facc15'; ctx.font = 'bold 20px Segoe UI';
  ctx.fillText('PERIGO 380V NR-10', 135, 224);

  // Medidores digitais V / A / Hz
  [292, 368, 444].forEach((mx, i) => {
    ctx.fillStyle = '#020617'; ctx.fillRect(mx - 28, 72, 60, 42);
    ctx.strokeStyle = '#38bdf8'; ctx.lineWidth = 2; ctx.strokeRect(mx - 28, 72, 60, 42);
    ctx.fillStyle = '#22c55e'; ctx.font = 'bold 18px monospace';
    ctx.fillText(['380V', '42A', '60Hz'][i], mx + 2, 100);
  });

  // Sinaleiros e grelha de ventilação
  ['#22c55e', '#f59e0b', '#ef4444'].forEach((col, i) => {
    ctx.fillStyle = col; ctx.beginPath(); ctx.arc(310 + i * 56, 160, 14, 0, Math.PI * 2); ctx.fill();
  });
  for (let y = 340; y < 460; y += 16) {
    ctx.fillStyle = '#1e293b'; ctx.fillRect(54, y, 160, 7); ctx.fillRect(298, y, 160, 7);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeScadaScreenTex(title = 'SCADA SMART 4.0 · CLP', subtitle = 'OEE 87,4% · TAKT 42s · IoT') {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 320;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#020617'; ctx.fillRect(0, 0, 512, 320);
  ctx.fillStyle = '#0f172a'; ctx.fillRect(0, 0, 512, 46);
  ctx.fillStyle = '#38bdf8'; ctx.font = 'bold 20px Segoe UI'; ctx.textAlign = 'left';
  ctx.fillText(title, 18, 30);
  ctx.fillStyle = '#22c55e'; ctx.font = 'bold 15px monospace';
  ctx.fillText(subtitle, 18, 74);

  // Gráfico de barras OEE
  const bars = [0.68, 0.74, 0.82, 0.79, 0.88, 0.91, 0.87];
  bars.forEach((v, i) => {
    const h = v * 130;
    ctx.fillStyle = v > 0.84 ? '#22c55e' : '#38bdf8';
    ctx.fillRect(24 + i * 44, 245 - h, 28, h);
  });
  // Status sensores P1/P2/P3
  ['P1 INDUTIVO', 'P2 ÓPTICO', 'P3 CAPACITIVO'].forEach((lbl, i) => {
    ctx.fillStyle = '#1e293b'; ctx.fillRect(344, 96 + i * 54, 152, 40);
    ctx.fillStyle = '#22c55e'; ctx.beginPath(); ctx.arc(362, 116 + i * 54, 7, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#e2e8f0'; ctx.font = 'bold 13px Segoe UI';
    ctx.fillText(lbl, 378, 121 + i * 54);
  });
  ctx.strokeStyle = '#38bdf8'; ctx.lineWidth = 4; ctx.strokeRect(4, 4, 504, 312);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeConamaBinTex(nome, sub, bgHex) {
  const c = document.createElement('canvas');
  c.width = 256; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = bgHex; ctx.fillRect(0, 0, 256, 256);
  ctx.fillStyle = 'rgba(255,255,255,0.92)';
  ctx.fillRect(18, 22, 220, 212);
  ctx.fillStyle = bgHex; ctx.fillRect(24, 28, 208, 56);
  ctx.fillStyle = '#ffffff'; ctx.font = 'bold 28px Segoe UI'; ctx.textAlign = 'center';
  ctx.fillText(nome, 128, 66);
  ctx.fillStyle = '#0f172a'; ctx.font = 'bold 68px Segoe UI';
  ctx.fillText(nome === 'PERIGOSO' ? '☣' : '♻', 128, 162);
  ctx.font = 'bold 17px Segoe UI';
  ctx.fillText(sub, 128, 212);
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function makeShadowBoardTex() {
  const c = document.createElement('canvas');
  c.width = 512; c.height = 256;
  const ctx = c.getContext('2d');
  ctx.fillStyle = '#f8fafc'; ctx.fillRect(0, 0, 512, 256);
  ctx.strokeStyle = '#0f172a'; ctx.lineWidth = 10; ctx.strokeRect(6, 6, 500, 244);
  ctx.fillStyle = '#0284c7'; ctx.fillRect(12, 12, 488, 44);
  ctx.fillStyle = '#ffffff'; ctx.font = 'bold 22px Segoe UI'; ctx.textAlign = 'center';
  ctx.fillText('QUADRO SOMBRA 5S · KIT TROCA RÁPIDA SMED', 256, 42);
  // Silhuetas de ferramentas organizadas
  ctx.fillStyle = '#1e293b';
  for (let i = 0; i < 6; i++) {
    const x = 52 + i * 74;
    ctx.fillRect(x, 82, 14, 118);
    ctx.beginPath(); ctx.arc(x + 7, 82, 16, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#f8fafc'; ctx.beginPath(); ctx.arc(x + 7, 82, 6, 0, Math.PI * 2); ctx.fill();
    ctx.fillStyle = '#1e293b';
    ctx.font = 'bold 14px Segoe UI';
    ctx.fillText(['CH-10', 'CH-13', 'ALLEN', 'TORQ', 'PAQ', 'GAB'][i], x + 7, 224);
  }
  const tex = new THREE.CanvasTexture(c);
  tex.colorSpace = THREE.SRGBColorSpace;
  return tex;
}

function buildLoadedPallet(woodMat, cartonMat, labelMat, strapMat) {
  const g = new THREE.Group();
  for (const dz of [-0.46, 0, 0.46]) {
    const r = new THREE.Mesh(new THREE.BoxGeometry(1.18, 0.10, 0.10), woodMat);
    r.position.set(0, 0.05, dz); g.add(r);
  }
  for (let i = -2; i <= 2; i++) {
    const sl = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.03, 1.12), woodMat);
    sl.position.set(i * 0.24, 0.115, 0); sl.receiveShadow = true; g.add(sl);
  }
  const coords = [[-0.28, 0.36, -0.24], [0.28, 0.36, -0.24], [-0.28, 0.36, 0.24], [0.28, 0.36, 0.24],
                  [-0.26, 0.80, -0.18], [0.26, 0.80, 0.18]];
  coords.forEach(([bx, by, bz]) => {
    const box = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.42, 0.44), cartonMat);
    box.position.set(bx, by, bz); box.castShadow = true; g.add(box);
    const lbl = new THREE.Mesh(new THREE.BoxGeometry(0.18, 0.12, 0.01), labelMat);
    lbl.position.set(bx, by + 0.04, bz + 0.225); g.add(lbl);
  });
  const strap = new THREE.Mesh(new THREE.BoxGeometry(1.06, 0.04, 0.96), strapMat);
  strap.position.set(0, 0.52, 0); g.add(strap);
  return g;
}

/**
 * Constrói a Expansão Industrial Realista do Campus PraxisVirtual Pro (68m × 44m)
 * com suporte plug-and-play a modelos .glb customizados via plant.json -> modelosCustom.
 */
export function buildCampusSectors(scene, addCollider, animRegistry, customModels = {}) {
  const root = new THREE.Group();
  root.name = 'Campus_Expansion_68x44';

  const pbr = getIndustrialPbrKit();
  const steelDark = pbr.darkSteelMat;
  const steelMid = new THREE.MeshStandardMaterial({ color: 0x475569, roughness: 0.35, metalness: 0.72, bumpMap: pbr.brushedBump, bumpScale: 0.012 });
  const steelLight = pbr.galvanizedMat;
  const inoxMat = pbr.brushedSteelMat;
  const rubberMat = pbr.rubberMat;
  const wallMat = new THREE.MeshStandardMaterial({ map: makeWallTexture(), bumpMap: pbr.corrugatedBump, bumpScale: 0.028, roughness: 0.50, metalness: 0.38 });
  const yellowMat = new THREE.MeshStandardMaterial({ color: 0xeab308, roughness: 0.34, metalness: 0.32 });
  const orangeMat = new THREE.MeshStandardMaterial({ color: 0xea580c, roughness: 0.35, metalness: 0.4 });
  const blueMat = new THREE.MeshStandardMaterial({ color: 0x1d4ed8, roughness: 0.38, metalness: 0.45 });
  const greenMat = new THREE.MeshStandardMaterial({ color: 0x16a34a, roughness: 0.36 });
  const redMat = new THREE.MeshStandardMaterial({ color: 0xdc2626, roughness: 0.35 });
  const whiteMat = new THREE.MeshStandardMaterial({ color: 0xf1f5f9, roughness: 0.42 });
  const woodMat = pbr.woodPalletMat;
  const cartonMat = new THREE.MeshStandardMaterial({ color: 0xb68a58, roughness: 0.85 });
  const hazardMat = pbr.hazardMat;
  const diamondPlateMat = pbr.diamondPlateMat;
  const ledMat = new THREE.MeshStandardMaterial({ color: 0xffffff, emissive: 0xf8fafc, emissiveIntensity: 2.0 });

  // =========================================================================
  // 1. PISOS E PERÍMETRO EXTERNO (68m × 44m)
  // =========================================================================
  const westFloor = new THREE.Mesh(
    new THREE.PlaneGeometry(14, 35),
    new THREE.MeshStandardMaterial({
      map: makeWingFloorTexture([
        { x: 0.06, y: 0.04, w: 0.88, h: 0.43, fill: 'rgba(249,115,22,0.13)', border: '#f97316', label: 'S5A · MANUTENÇÃO & LOTO (NR-10/12)' },
        { x: 0.06, y: 0.51, w: 0.88, h: 0.44, fill: 'rgba(129,140,248,0.12)', border: '#818cf8', label: 'S5B · OFICINA POKA-YOKE & CNC' }
      ]),
      roughnessMap: pbr.concreteRough, bumpMap: pbr.concreteBump, bumpScale: 0.016,
      roughness: 0.56, metalness: 0.14
    })
  );
  westFloor.rotation.x = -Math.PI / 2; westFloor.position.set(-27, 0.002, 5.0); westFloor.receiveShadow = true;
  root.add(westFloor);

  const southFloor = new THREE.Mesh(
    new THREE.PlaneGeometry(40, 10),
    new THREE.MeshStandardMaterial({
      map: makeWingFloorTexture([
        { x: 0.03, y: 0.08, w: 0.45, h: 0.84, fill: 'rgba(250,204,21,0.11)', border: '#eab308', label: 'S4B · CÉLULA SMED & ERGONOMIA NR-11/17' },
        { x: 0.52, y: 0.08, w: 0.45, h: 0.84, fill: 'rgba(34,211,238,0.11)', border: '#22d3ee', label: 'S5C · LABORATÓRIO SMART 4.0 (CLP & ROBÓTICA)' }
      ]),
      roughnessMap: pbr.concreteRough, bumpMap: pbr.concreteBump, bumpScale: 0.016,
      roughness: 0.54, metalness: 0.15
    })
  );
  southFloor.rotation.x = -Math.PI / 2; southFloor.position.set(0, 0.002, 17.5); southFloor.receiveShadow = true;
  root.add(southFloor);

  const eastFloor = new THREE.Mesh(
    new THREE.PlaneGeometry(14, 35),
    new THREE.MeshStandardMaterial({
      map: makeWingFloorTexture([
        { x: 0.06, y: 0.04, w: 0.88, h: 0.48, fill: 'rgba(56,189,248,0.12)', border: '#38bdf8', label: 'S6A · DOCAS RECEBIMENTO & EXPEDIÇÃO' },
        { x: 0.06, y: 0.56, w: 0.88, h: 0.39, fill: 'rgba(16,185,129,0.14)', border: '#10b981', label: 'S6B · CENTRAL CONAMA 275 & REVERSA' }
      ]),
      roughnessMap: pbr.concreteRough, bumpMap: pbr.concreteBump, bumpScale: 0.016,
      roughness: 0.56, metalness: 0.14
    })
  );
  eastFloor.rotation.x = -Math.PI / 2; eastFloor.position.set(27, 0.002, 5.0); eastFloor.receiveShadow = true;
  root.add(eastFloor);

  const addOuterWall = (id, w, h, d, x, z, hide2D = false) => {
    const m = new THREE.Mesh(new THREE.BoxGeometry(w, h, d), wallMat);
    m.position.set(x, h / 2, z); m.receiveShadow = true; m.userData.hideIn2D = hide2D;
    root.add(m);
    addCollider(id, x, z, Math.max(w, 0.4), Math.max(d, 0.4));
  };
  addOuterWall('Parede_Oeste_Externa', 0.35, 7.6, 35.2, -34, 5.0);
  addOuterWall('Parede_Leste_Externa', 0.35, 7.6, 35.2, 34, 5.0);
  addOuterWall('Parede_Sul_Externa', 68.3, 7.6, 0.35, 0, 22.5, true);
  addOuterWall('Parede_Oeste_Norte', 14.2, 7.6, 0.35, -27, -12.5);
  addOuterWall('Parede_Leste_Norte', 14.2, 7.6, 0.35, 27, -12.5);

  // Pilares alinhados FORA das placas (nenhum pilar atravessando sinalização!)
  const pillarPositions = [
    [-33.6, -12], [-33.6, -1], [-33.6, 9], [-33.6, 22.1],
    [33.6, -12], [33.6, -1], [33.6, 9], [33.6, 22.1],
    [-23, 22.1], [-16.8, 22.1], [-3.8, 22.1], [3.2, 22.1], [17.2, 22.1], [23, 22.1]
  ];
  const dummy = new THREE.Object3D();
  const pillarInst = new THREE.InstancedMesh(new THREE.BoxGeometry(0.40, 7.6, 0.40), steelDark, pillarPositions.length);
  pillarPositions.forEach(([px, pz], idx) => {
    dummy.position.set(px, 3.8, pz); dummy.rotation.set(0, 0, 0); dummy.scale.set(1, 1, 1); dummy.updateMatrix();
    pillarInst.setMatrixAt(idx, dummy.matrix);
  });
  pillarInst.castShadow = true; root.add(pillarInst);

  const lampPositions = [[-27, -6], [-27, 4], [-27, 15], [27, -6], [27, 4], [27, 15], [-10.5, 17.5], [0, 17.5], [10.5, 17.5]];
  const lampInst = new THREE.InstancedMesh(new THREE.BoxGeometry(1.8, 0.08, 0.6), ledMat, lampPositions.length);
  lampPositions.forEach(([lx, lz], idx) => {
    dummy.position.set(lx, 7.0, lz); dummy.updateMatrix(); lampInst.setMatrixAt(idx, dummy.matrix);
  });
  lampInst.userData.hideIn2D = true; root.add(lampInst);

  // =========================================================================
  // 2. SETOR 5A — ALA OESTE NORTE: MANUTENÇÃO & PAINEL ELÉTRICO LOTO (NR-10/12)
  // =========================================================================
  const lotoGroup = new THREE.Group();
  lotoGroup.name = 'Setor_5A_Manutencao_LOTO';
  lotoGroup.position.set(-32.8, 0, -6.5);

  const panelFrontMat = new THREE.MeshStandardMaterial({ map: makeElectricalPanelTex(), roughness: 0.38, metalness: 0.45 });
  const cabMats = [panelFrontMat, steelMid, steelMid, steelMid, steelMid, steelMid];
  const panelCabinet = new THREE.Mesh(new THREE.BoxGeometry(0.85, 2.25, 2.6), cabMats);
  panelCabinet.position.set(0, 1.125, 0); panelCabinet.castShadow = true;
  lotoGroup.add(panelCabinet);

  // Tapete isolante NR-10 preto estriado no piso em frente ao painel
  const nr10Mat = new THREE.Mesh(new THREE.BoxGeometry(1.3, 0.02, 2.8), rubberMat);
  nr10Mat.position.set(1.25, 0.01, 0);
  lotoGroup.add(nr10Mat);

  // Seccionadora rotativa + trava + cadeado LOTO + etiqueta vermelha "NÃO OPERE"
  const lotoLever = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.34, 0.10), redMat);
  lotoLever.position.set(0.49, 1.32, -0.42);
  const lotoLampMat = new THREE.MeshStandardMaterial({ color: 0xef4444, emissive: 0xef4444, emissiveIntensity: 2.0 });
  const lotoLamp = new THREE.Mesh(new THREE.SphereGeometry(0.10, 14, 12), lotoLampMat);
  lotoLamp.position.set(0.46, 1.98, 0);
  const lotoLockGrp = new THREE.Group();
  const lotoPadlock = new THREE.Mesh(new THREE.BoxGeometry(0.11, 0.14, 0.08), yellowMat);
  const lotoTag = new THREE.Mesh(new THREE.BoxGeometry(0.02, 0.22, 0.13), redMat);
  lotoTag.position.set(0.04, -0.16, 0);
  lotoLockGrp.add(lotoPadlock, lotoTag);
  lotoLockGrp.position.set(0.54, 1.12, -0.42);
  lotoLockGrp.visible = false;
  lotoGroup.add(lotoLever, lotoLamp, lotoLockGrp);

  // Quadro LOTO de Parede ao lado do painel (com 5 cadeados)
  const lotoWallBoard = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.9, 1.1), yellowMat);
  lotoWallBoard.position.set(-0.92, 1.6, 2.1);
  lotoGroup.add(lotoWallBoard);
  for (let i = 0; i < 5; i++) {
    const lk = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.11, 0.07), i % 2 === 0 ? redMat : blueMat);
    lk.position.set(-0.85, 1.55, 1.7 + i * 0.2);
    lotoGroup.add(lk);
  }

  const lotoSign = new THREE.Mesh(
    new THREE.BoxGeometry(0.08, 0.72, 3.2),
    new THREE.MeshStandardMaterial({ map: makeWingSign('PAINEL ELÉTRICO 380V · LOTO (NR-10/12)', 'ENERGIA ZERO · BLOQUEIO & ETIQUETAGEM', '#f97316') })
  );
  lotoSign.position.set(-0.95, 3.1, 0);
  lotoGroup.add(lotoSign);

  // Compressor Industrial de Pistão detalhado (Z = -10.2)
  const comp = new THREE.Group();
  comp.position.set(0.3, 0, -3.6);
  const tank = new THREE.Mesh(new THREE.CylinderGeometry(0.44, 0.44, 1.9, 20), blueMat);
  tank.rotation.x = Math.PI / 2; tank.position.set(0, 0.62, 0); tank.castShadow = true;
  const motor = new THREE.Mesh(new THREE.CylinderGeometry(0.22, 0.22, 0.48, 16), steelDark);
  motor.rotation.x = Math.PI / 2; motor.position.set(0, 1.24, -0.45);
  const head = new THREE.Mesh(new THREE.BoxGeometry(0.34, 0.42, 0.36), steelLight);
  head.position.set(0, 1.28, 0.35);
  const gauge = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.09, 0.04, 14), whiteMat);
  gauge.rotation.z = Math.PI / 2; gauge.position.set(0.45, 0.92, 0.65);
  const airPipe = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 2.8, 10), blueMat);
  airPipe.position.set(-0.4, 2.1, -0.8);
  comp.add(tank, motor, head, gauge, airPipe);
  lotoGroup.add(comp);

  root.add(lotoGroup);
  addCollider('S5_Painel_LOTO', -32.8, -6.5, 1.2, 2.9);
  addCollider('S5_Compressor', -32.5, -10.1, 1.4, 2.3);

  // Bancada de Manutenção Mecânica + Armário Vermelho de Ferramentas (Norte Ala Oeste)
  const maintBench = new THREE.Group();
  maintBench.position.set(-25.6, 0, -10.7);
  const mTop = new THREE.Mesh(new THREE.BoxGeometry(2.6, 0.09, 1.0), woodMat);
  mTop.position.y = 0.92; mTop.castShadow = true;
  const mFrame = new THREE.Mesh(new THREE.BoxGeometry(2.5, 0.88, 0.9), steelDark);
  mFrame.position.y = 0.44;
  const vise = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.22, 0.32), blueMat);
  vise.position.set(-0.9, 1.06, 0.32);
  const toolChest = new THREE.Mesh(new THREE.BoxGeometry(0.95, 1.02, 0.62), redMat);
  toolChest.position.set(2.05, 0.56, 0); toolChest.castShadow = true;
  for (let d = 0; d < 4; d++) {
    const handle = new THREE.Mesh(new THREE.BoxGeometry(0.76, 0.04, 0.04), inoxMat);
    handle.position.set(2.05, 0.25 + d * 0.22, 0.33);
    maintBench.add(handle);
  }
  maintBench.add(mTop, mFrame, vise, toolChest);
  root.add(maintBench);
  addCollider('S5_Bancada_Manutencao', -24.8, -10.7, 4.4, 1.25);

  if (animRegistry) {
    animRegistry.lotoPanel = {
      setLocked(locked) {
        lotoLockGrp.visible = !!locked;
        lotoLever.rotation.x = locked ? 0.65 : 0;
        lotoLampMat.color.setHex(locked ? 0x22c55e : 0xef4444);
        lotoLampMat.emissive.setHex(locked ? 0x22c55e : 0xef4444);
      }
    };
  }

  // =========================================================================
  // 3. SETOR 5B — ALA OESTE SUL: OFICINA POKA-YOKE, CNC & METROLOGIA
  // =========================================================================
  const ofiGroup = new THREE.Group();
  ofiGroup.name = 'Setor_5B_Oficina_PokaYoke';
  ofiGroup.position.set(-28.0, 0, 14.8);

  // Centro de Usinagem CNC detalhado (com suporte a GLB customizado!)
  const cncSlot = new THREE.Group();
  cncSlot.position.set(-3.3, 0, 0);
  const cncFallback = new THREE.Group();
  const cncBase = new THREE.Mesh(new THREE.BoxGeometry(2.3, 0.45, 2.2), steelDark);
  cncBase.position.y = 0.225;
  const cncBody = new THREE.Mesh(new THREE.BoxGeometry(2.2, 1.75, 2.1), whiteMat);
  cncBody.position.y = 1.32; cncBody.castShadow = true;
  const cncAccent = new THREE.Mesh(new THREE.BoxGeometry(2.24, 0.28, 2.14), blueMat);
  cncAccent.position.y = 2.18;
  const cncWindow = new THREE.Mesh(
    new THREE.BoxGeometry(0.06, 0.96, 1.22),
    new THREE.MeshStandardMaterial({ color: 0x38bdf8, transparent: true, opacity: 0.35, roughness: 0.1 })
  );
  cncWindow.position.set(1.11, 1.42, -0.15);
  const cncConsole = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.62, 0.48), steelDark);
  cncConsole.position.set(1.22, 1.42, 0.78);
  const cncScr = new THREE.Mesh(
    new THREE.PlaneGeometry(0.36, 0.26),
    new THREE.MeshStandardMaterial({ map: makeScadaScreenTex('CNC-01 · PROTOTIPAGEM', 'G01 X42.0 Z-12.5 OK'), emissive: 0x0c4a6e, emissiveIntensity: 0.5 })
  );
  cncScr.rotation.y = Math.PI / 2; cncScr.position.set(1.39, 1.50, 0.78);
  const cncTower = new THREE.Mesh(new THREE.CylinderGeometry(0.05, 0.05, 0.42, 10), greenMat);
  cncTower.position.set(0.8, 2.52, 0.8);
  cncFallback.add(cncBase, cncBody, cncAccent, cncWindow, cncConsole, cncScr, cncTower);
  cncSlot.add(cncFallback);
  ofiGroup.add(cncSlot);
  tryMountCustomGLB(cncSlot, customModels.cnc, { targetHeight: 2.35, fallbackGroup: cncFallback });

  // Bancada de Metrologia com Desempeno de Granito + Bancada Prototipagem
  const granMat = new THREE.MeshStandardMaterial({ color: 0x0f172a, roughness: 0.15, metalness: 0.35 });
  const metroTop = new THREE.Mesh(new THREE.BoxGeometry(2.6, 0.08, 1.15), inoxMat);
  metroTop.position.set(0.4, 0.92, -2.5); metroTop.castShadow = true;
  const metroBase = new THREE.Mesh(new THREE.BoxGeometry(2.4, 0.88, 1.0), steelDark);
  metroBase.position.set(0.4, 0.44, -2.5);
  const granite = new THREE.Mesh(new THREE.BoxGeometry(0.9, 0.14, 0.65), granMat);
  granite.position.set(-0.2, 1.03, -2.5);
  const caliperCase = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.06, 0.22), blueMat);
  caliperCase.position.set(0.85, 0.99, -2.4);
  ofiGroup.add(metroTop, metroBase, granite, caliperCase);

  const protoTop = new THREE.Mesh(new THREE.BoxGeometry(2.6, 0.08, 1.15), woodMat);
  protoTop.position.set(0.4, 0.92, 2.4); protoTop.castShadow = true;
  const protoBase = new THREE.Mesh(new THREE.BoxGeometry(2.4, 0.88, 1.0), steelMid);
  protoBase.position.set(0.4, 0.44, 2.4);
  ofiGroup.add(protoTop, protoBase);

  const ofiSign = new THREE.Mesh(
    new THREE.BoxGeometry(0.08, 0.72, 4.2),
    new THREE.MeshStandardMaterial({ map: makeWingSign('OFICINA POKA-YOKE, CNC & METROLOGIA', 'USINAGEM · GRANITO · PROTEÇÃO NR-12', '#818cf8') })
  );
  ofiSign.position.set(-5.7, 3.25, 0);
  ofiGroup.add(ofiSign);

  root.add(ofiGroup);
  addCollider('S5_Maquina_CNC', -31.3, 14.8, 2.7, 2.4);
  addCollider('S5_Bancada_Metro', -27.6, 12.3, 2.8, 1.3);
  addCollider('S5_Bancada_Proto', -27.6, 17.2, 2.8, 1.3);

  // =========================================================================
  // 4. SETOR 4B — ALA SUL OESTE: CÉLULA ERGONÔMICA PANTOGRÁFICA (NR-11/17) & SMED
  // =========================================================================
  const ergoGroup = new THREE.Group();
  ergoGroup.name = 'Setor_4B_Celula_Ergo_SMED';
  ergoGroup.position.set(-10.5, 0, 19.2);

  // Tapete ergonômico antifadiga NR-17 no piso
  const antiFatigueMat = new THREE.Mesh(new THREE.BoxGeometry(3.5, 0.025, 1.25), rubberMat);
  antiFatigueMat.position.set(0, 0.012, -1.45);
  const antiBorder = new THREE.Mesh(new THREE.BoxGeometry(3.62, 0.015, 1.37), yellowMat);
  antiBorder.position.set(0, 0.008, -1.45);
  ergoGroup.add(antiBorder, antiFatigueMat);

  // Base inferior + Tesoura Pantográfica X real (reage ao slider de altura!)
  const basePlate = new THREE.Mesh(new THREE.BoxGeometry(2.9, 0.08, 1.12), steelDark);
  basePlate.position.y = 0.04;
  ergoGroup.add(basePlate);

  const scissorArms = [];
  [-1.05, 1.05].forEach((sx) => {
    const a1 = new THREE.Mesh(new THREE.BoxGeometry(0.08, 1.05, 0.08), yellowMat);
    const a2 = new THREE.Mesh(new THREE.BoxGeometry(0.08, 1.05, 0.08), yellowMat);
    a1.position.set(sx, 0.3, 0); a2.position.set(sx, 0.3, 0);
    ergoGroup.add(a1, a2);
    scissorArms.push({ a1, a2 });
  });

  // Tampo Inox Escovado + 3 caixas KLT + Botoneira Sobe/Desce
  const ergoPlatform = new THREE.Group();
  const ergoTop = new THREE.Mesh(new THREE.BoxGeometry(3.2, 0.09, 1.25), inoxMat);
  ergoTop.castShadow = true;
  const ergoRim = new THREE.Mesh(new THREE.BoxGeometry(3.26, 0.12, 1.30), steelDark);
  ergoRim.position.y = -0.02;
  const ergoBox1 = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.34, 0.46), blueMat);
  ergoBox1.position.set(-0.92, 0.21, 0);
  const ergoBox2 = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.34, 0.46), greenMat);
  ergoBox2.position.set(0.0, 0.21, 0);
  const ergoBox3 = new THREE.Mesh(new THREE.BoxGeometry(0.55, 0.34, 0.46), yellowMat);
  ergoBox3.position.set(0.92, 0.21, 0);
  ergoPlatform.add(ergoRim, ergoTop, ergoBox1, ergoBox2, ergoBox3);
  ergoPlatform.position.y = 0.30;
  ergoGroup.add(ergoPlatform);

  // Quadro Sombra 5S / SMED fixado na Parede Sul atrás da bancada
  const shadowBoard = new THREE.Mesh(
    new THREE.BoxGeometry(3.2, 1.45, 0.08),
    new THREE.MeshStandardMaterial({ map: makeShadowBoardTex(), roughness: 0.4 })
  );
  shadowBoard.rotation.y = Math.PI;
  shadowBoard.position.set(0, 1.72, 3.05);
  ergoGroup.add(shadowBoard);

  // Carrinho Auxiliar NR-11 com 4 rodízios reais e 2 bandejas (aparece ao configurar B3_ERGO)
  const ergoCart = new THREE.Group();
  ergoCart.position.set(2.75, 0, -0.1);
  const cBot = new THREE.Mesh(new THREE.BoxGeometry(1.15, 0.06, 0.72), yellowMat);
  cBot.position.y = 0.22;
  const cTop = new THREE.Mesh(new THREE.BoxGeometry(1.15, 0.06, 0.72), inoxMat);
  cTop.position.y = 0.78;
  for (const [cx, cz] of [[-0.5, -0.3], [0.5, -0.3], [-0.5, 0.3], [0.5, 0.3]]) {
    const wh = new THREE.Mesh(new THREE.CylinderGeometry(0.08, 0.08, 0.05, 12), rubberMat);
    wh.rotation.x = Math.PI / 2; wh.position.set(cx, 0.08, cz);
    const post = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.62, 0.04), steelDark);
    post.position.set(cx, 0.48, cz);
    ergoCart.add(wh, post);
  }
  const cHandle = new THREE.Mesh(new THREE.BoxGeometry(0.05, 0.36, 0.72), steelDark);
  cHandle.position.set(0.58, 0.96, 0);
  const cLoad = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.34, 0.46), blueMat);
  cLoad.position.set(-0.18, 0.98, 0);
  ergoCart.add(cBot, cTop, cHandle, cLoad);
  ergoCart.visible = false;
  ergoGroup.add(ergoCart);

  // Mini Flow Rack Lateral de Suprimento (preenche Ala Sul Oeste)
  const miniRack = new THREE.Group();
  miniRack.position.set(-4.2, 0, 0.2);
  for (const [rx, rz] of [[-0.9, -0.4], [0.9, -0.4], [-0.9, 0.4], [0.9, 0.4]]) {
    const up = new THREE.Mesh(new THREE.BoxGeometry(0.07, 2.0, 0.07), blueMat);
    up.position.set(rx, 1.0, rz); miniRack.add(up);
  }
  [0.55, 1.15, 1.72].forEach((ry) => {
    const sh = new THREE.Mesh(new THREE.BoxGeometry(1.85, 0.05, 0.85), orangeMat);
    sh.position.set(0, ry, 0); sh.rotation.x = 0.08;
    const k1 = new THREE.Mesh(new THREE.BoxGeometry(0.45, 0.24, 0.52), greenMat);
    k1.position.set(-0.48, ry + 0.16, 0);
    const k2 = new THREE.Mesh(new THREE.BoxGeometry(0.45, 0.24, 0.52), blueMat);
    k2.position.set(0.48, ry + 0.16, 0);
    miniRack.add(sh, k1, k2);
  });
  ergoGroup.add(miniRack);

  const ergoSign = new THREE.Mesh(
    new THREE.BoxGeometry(4.8, 0.82, 0.08),
    new THREE.MeshStandardMaterial({ map: makeWingSign('CÉLULA ERGONOMIA NR-11/17 & SMED', 'MESA PANTOGRÁFICA · QUADRO SOMBRA 5S · CARRINHO', '#eab308') })
  );
  ergoSign.rotation.y = Math.PI;
  ergoSign.position.set(0, 3.25, 3.08);
  ergoGroup.add(ergoSign);

  root.add(ergoGroup);
  addCollider('S4B_Bancada_Ergo', -10.5, 19.2, 3.5, 1.5);
  addCollider('S4B_MiniRack', -14.7, 19.4, 2.0, 1.1);

  if (animRegistry) {
    animRegistry.ergoCell = {
      applyConfig({ alturaCm = 30, temCarrinho = false }) {
        const yMeters = THREE.MathUtils.clamp(alturaCm / 100, 0.28, 1.02);
        ergoPlatform.position.y = yMeters;
        // Inclina os braços da tesoura pantográfica proporcionalmente à altura real!
        const angle = THREE.MathUtils.clamp(1.28 - yMeters * 0.92, 0.32, 1.18);
        scissorArms.forEach(({ a1, a2 }) => {
          a1.position.y = yMeters * 0.5;
          a2.position.y = yMeters * 0.5;
          a1.rotation.x = angle;
          a2.rotation.x = -angle;
        });
        ergoCart.visible = !!temCarrinho;
      }
    };
    animRegistry.ergoCell.applyConfig({ alturaCm: 30, temCarrinho: false });
  }

  // =========================================================================
  // 5. SETOR 5C — ALA SUL LESTE: LABORATÓRIO SMART 4.0 (CLP 19", SENSORES M18 & ROBÔ)
  // =========================================================================
  const smartGroup = new THREE.Group();
  smartGroup.name = 'Setor_5C_Lab_Smart40';
  smartGroup.position.set(9.5, 0, 19.2);

  // Rack Industrial CLP 19" com porta fumê transparente + módulos internos + IHM SCADA
  const clpRack = new THREE.Group();
  clpRack.position.set(-3.3, 0, 0);
  const rackShell = new THREE.Mesh(new THREE.BoxGeometry(1.05, 2.08, 0.92), steelDark);
  rackShell.position.y = 1.04; rackShell.castShadow = true;
  const rackGlass = new THREE.Mesh(
    new THREE.BoxGeometry(0.86, 1.05, 0.04),
    new THREE.MeshStandardMaterial({ color: 0x0ea5e9, transparent: true, opacity: 0.22, roughness: 0.1 })
  );
  rackGlass.position.set(0, 0.65, -0.47);
  // Módulos CLP sobre trilho DIN visíveis através do vidro
  for (let m = 0; m < 5; m++) {
    const mod = new THREE.Mesh(new THREE.BoxGeometry(0.13, 0.24, 0.12), steelLight);
    mod.position.set(-0.32 + m * 0.16, 0.85, -0.35);
    const led = new THREE.Mesh(new THREE.BoxGeometry(0.03, 0.03, 0.02), m % 2 === 0 ? greenMat : blueMat);
    led.position.set(-0.32 + m * 0.16, 0.92, -0.29);
    clpRack.add(mod, led);
  }
  const liveScadaCanvas = document.createElement('canvas');
  liveScadaCanvas.width = 512;
  liveScadaCanvas.height = 320;
  const liveScadaTex = new THREE.CanvasTexture(liveScadaCanvas);
  liveScadaTex.colorSpace = THREE.SRGBColorSpace;

  function drawLiveScada(snap = null, smartActive = false) {
    const ctx = liveScadaCanvas.getContext('2d');
    ctx.fillStyle = '#020617'; ctx.fillRect(0, 0, 512, 320);
    ctx.fillStyle = '#0f172a'; ctx.fillRect(0, 0, 512, 44);
    ctx.fillStyle = smartActive ? '#4ade80' : '#38bdf8';
    ctx.font = 'bold 19px Segoe UI'; ctx.textAlign = 'left';
    ctx.fillText(smartActive ? 'SCADA SMART 4.0 · CLP ON-LINE' : 'SCADA SMART 4.0 · INSTRUMENTAÇÃO', 16, 29);

    const oee = snap?.oee?.global ?? 0;
    const dPct = snap?.oee?.disponibilidade ?? 0;
    const pPct = snap?.oee?.performance ?? 0;
    const qPct = snap?.oee?.qualidade ?? 0;
    const press = snap?.instrumentacao?.pressaoBar ?? 6.2;
    const temp = snap?.instrumentacao?.temperaturaC ?? 44.5;
    const nivel = snap?.instrumentacao?.nivelPct ?? 78;
    const garg = snap?.gargalo || 'Linha_B';

    ctx.fillStyle = oee >= 75 ? '#22c55e' : (oee >= 55 ? '#f59e0b' : '#ef4444');
    ctx.font = 'bold 20px monospace';
    ctx.fillText(`OEE ${oee.toFixed(1)}%   D:${dPct.toFixed(0)}% P:${pPct.toFixed(0)}% Q:${qPct.toFixed(0)}%`, 16, 74);

    // Barras OEE + Variáveis de Instrumentação (ENC 15)
    const gauges = [
      { lbl: 'PRESSÃO', val: `${press.toFixed(1)} bar`, frac: Math.min(1, press / 10), col: '#38bdf8' },
      { lbl: 'TEMP.', val: `${temp.toFixed(0)} °C`, frac: Math.min(1, temp / 100), col: temp > 75 ? '#ef4444' : '#f59e0b' },
      { lbl: 'NÍVEL', val: `${nivel.toFixed(0)}%`, frac: Math.min(1, nivel / 100), col: '#22c55e' }
    ];
    gauges.forEach((g, idx) => {
      const y = 96 + idx * 52;
      ctx.fillStyle = '#1e293b'; ctx.fillRect(16, y, 276, 40);
      ctx.fillStyle = g.col; ctx.fillRect(16, y + 28, Math.round(276 * g.frac), 12);
      ctx.fillStyle = '#e2e8f0'; ctx.font = 'bold 13px Segoe UI';
      ctx.fillText(g.lbl, 24, y + 19);
      ctx.fillStyle = g.col; ctx.font = 'bold 15px monospace'; ctx.textAlign = 'right';
      ctx.fillText(g.val, 284, y + 19);
      ctx.textAlign = 'left';
    });

    // Status Sensores P1/P2/P3 + Gargalo
    ['P1 INDUTIVO', 'P2 ÓPTICO', 'P3 CAPACITIVO'].forEach((lbl, i) => {
      const y = 96 + i * 52;
      ctx.fillStyle = '#1e293b'; ctx.fillRect(306, y, 190, 40);
      ctx.fillStyle = smartActive ? '#22c55e' : '#f59e0b';
      ctx.beginPath(); ctx.arc(324, y + 20, 7, 0, Math.PI * 2); ctx.fill();
      ctx.fillStyle = '#e2e8f0'; ctx.font = 'bold 13px Segoe UI';
      ctx.fillText(lbl, 340, y + 25);
    });

    ctx.fillStyle = '#0f172a'; ctx.fillRect(16, 260, 480, 44);
    ctx.fillStyle = '#94a3b8'; ctx.font = 'bold 14px Segoe UI';
    ctx.fillText(`GARGALO: ${garg}  |  WIP: ${snap?.little?.wip ?? 0} pç  |  LEAD TIME: ${(snap?.little?.leadTimeMin ?? 0).toFixed(1)} min`, 26, 287);

    ctx.strokeStyle = temp > 75 ? '#ef4444' : (smartActive ? '#22c55e' : '#38bdf8');
    ctx.lineWidth = 4; ctx.strokeRect(4, 4, 504, 312);
    liveScadaTex.needsUpdate = true;
  }
  drawLiveScada(null, false);

  const hmiScreen = new THREE.Mesh(
    new THREE.PlaneGeometry(0.72, 0.44),
    new THREE.MeshStandardMaterial({ map: liveScadaTex, emissive: 0x0c4a6e, emissiveIntensity: 0.45 })
  );
  hmiScreen.rotation.y = Math.PI;
  hmiScreen.position.set(0, 1.56, -0.475);
  const eStopBase = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.14, 0.06), yellowMat);
  eStopBase.position.set(0.32, 1.18, -0.47);
  const eStopBtn = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 0.06, 14), redMat);
  eStopBtn.rotation.x = Math.PI / 2; eStopBtn.position.set(0.32, 1.18, -0.52);
  clpRack.add(rackShell, rackGlass, hmiScreen, eStopBase, eStopBtn);
  smartGroup.add(clpRack);

  // Bancada Didática de Automação 4.0 em Perfil de Alumínio + Mini-Esteira + Sensores M18 Reais
  const benchFrame = new THREE.Mesh(new THREE.BoxGeometry(4.2, 0.08, 1.25), inoxMat);
  benchFrame.position.y = 0.90; benchFrame.castShadow = true;
  for (const [bx, bz] of [[-2.0, -0.56], [2.0, -0.56], [-2.0, 0.56], [2.0, 0.56]]) {
    const leg = new THREE.Mesh(new THREE.BoxGeometry(0.07, 0.90, 0.07), steelLight);
    leg.position.set(bx, 0.45, bz); smartGroup.add(leg);
  }
  const miniBelt = new THREE.Mesh(new THREE.BoxGeometry(3.1, 0.08, 0.42), rubberMat);
  miniBelt.position.set(-0.35, 0.98, 0);
  const sampleSteel = new THREE.Mesh(new THREE.CylinderGeometry(0.09, 0.09, 0.14, 16), inoxMat);
  sampleSteel.position.set(-1.35, 1.09, 0);
  const sampleKlt = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.16, 0.24), blueMat);
  sampleKlt.position.set(-0.2, 1.10, 0);
  // Silo acrílico transparente com grânulos de polímero PA66 para Sensor Capacitivo
  const hopper = new THREE.Mesh(
    new THREE.CylinderGeometry(0.24, 0.14, 0.56, 18),
    new THREE.MeshStandardMaterial({ color: 0xe0f2fe, transparent: true, opacity: 0.42, roughness: 0.1 })
  );
  hopper.position.set(1.35, 1.25, 0);
  const pellets = new THREE.Mesh(new THREE.CylinderGeometry(0.19, 0.13, 0.28, 16), whiteMat);
  pellets.position.set(1.35, 1.12, 0);
  smartGroup.add(benchFrame, miniBelt, sampleSteel, sampleKlt, hopper, pellets);

  // 3 Sensores M18 modelados com suporte em L + corpo metálico roscado + anel LED reativo
  const sensorLedMats = [];
  [[-1.35, 0.34, 0xf59e0b], [-0.2, 0.34, 0x38bdf8], [1.05, 0.0, 0xa78bfa]].forEach(([sx, sz, colHex]) => {
    const bracket = new THREE.Mesh(new THREE.BoxGeometry(0.04, 0.34, 0.06), steelDark);
    bracket.position.set(sx, 1.12, sz);
    const body = new THREE.Mesh(new THREE.CylinderGeometry(0.025, 0.025, 0.16, 12), inoxMat);
    body.rotation.x = Math.PI / 2;
    body.position.set(sx, 1.24, sz - 0.06);
    const ledM = new THREE.MeshStandardMaterial({ color: colHex, emissive: colHex, emissiveIntensity: 2.0 });
    const ring = new THREE.Mesh(new THREE.CylinderGeometry(0.032, 0.032, 0.03, 12), ledM);
    ring.rotation.x = Math.PI / 2;
    ring.position.set(sx, 1.24, sz + 0.03);
    sensorLedMats.push(ledM);
    smartGroup.add(bracket, body, ring);
  });

  // Braço Robótico Didático 6-Eixos (suporte a GLB customizado!)
  const robotSlot = new THREE.Group();
  robotSlot.position.set(0.35, 0.94, 0.38);
  const robotFallback = new THREE.Group();
  const rPed = new THREE.Mesh(new THREE.CylinderGeometry(0.16, 0.19, 0.14, 16), steelDark);
  rPed.position.y = 0.07;
  const rArm1 = new THREE.Mesh(new THREE.BoxGeometry(0.10, 0.46, 0.10), yellowMat);
  rArm1.position.set(0, 0.34, -0.05); rArm1.rotation.x = -0.35;
  const rJoint = new THREE.Mesh(new THREE.SphereGeometry(0.08, 12, 12), steelDark);
  rJoint.position.set(0, 0.54, -0.14);
  const rArm2 = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.38, 0.08), yellowMat);
  rArm2.position.set(0, 0.56, -0.32); rArm2.rotation.x = -1.25;
  const rGrip = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.06, 0.10), inoxMat);
  rGrip.position.set(0, 0.48, -0.48);
  robotFallback.add(rPed, rArm1, rJoint, rArm2, rGrip);
  robotSlot.add(robotFallback);
  smartGroup.add(robotSlot);
  tryMountCustomGLB(robotSlot, customModels.roboSmart40, { targetHeight: 0.75, fallbackGroup: robotFallback });

  // Mesa de Supervisão SCADA adjacente (preenche Ala Sul Leste)
  const scadaDesk = new THREE.Group();
  scadaDesk.position.set(4.5, 0, 0.2);
  const sTop = new THREE.Mesh(new THREE.BoxGeometry(2.2, 0.07, 1.0), whiteMat);
  sTop.position.y = 0.78; sTop.castShadow = true;
  const sLegL = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.78, 0.92), steelDark); sLegL.position.set(-1.0, 0.39, 0);
  const sLegR = sLegL.clone(); sLegR.position.x = 1.0;
  [-0.5, 0.5].forEach((mx) => {
    const mon = new THREE.Mesh(new THREE.BoxGeometry(0.76, 0.44, 0.05), steelDark);
    mon.position.set(mx, 1.12, 0.12);
    const scr = new THREE.Mesh(
      new THREE.PlaneGeometry(0.70, 0.38),
      new THREE.MeshStandardMaterial({ map: liveScadaTex, emissive: 0x0c4a6e, emissiveIntensity: 0.45 })
    );
    scr.rotation.y = Math.PI; scr.position.set(mx, 1.12, 0.09);
    scadaDesk.add(mon, scr);
  });
  scadaDesk.add(sTop, sLegL, sLegR);
  smartGroup.add(scadaDesk);

  // Placa montada limpa na parede Sul (sem nenhum pilar atravessando!)
  const smartSign = new THREE.Mesh(
    new THREE.BoxGeometry(5.2, 0.82, 0.08),
    new THREE.MeshStandardMaterial({ map: makeWingSign('LABORATÓRIO SMART 4.0 · SENSORES & CLP', 'INDUTIVO · ÓPTICO · CAPACITIVO · SCADA IoT', '#22d3ee') })
  );
  smartSign.rotation.y = Math.PI;
  smartSign.position.set(0.4, 3.25, 3.08);
  smartGroup.add(smartSign);

  root.add(smartGroup);
  addCollider('S5C_Bancada_Smart40', 8.7, 19.2, 6.2, 1.5);
  addCollider('S5C_Mesa_SCADA', 14.0, 19.4, 2.4, 1.2);

  let smartLabActive = false;
  if (animRegistry) {
    animRegistry.smart40Lab = {
      setActive(ok) {
        smartLabActive = !!ok;
        sensorLedMats.forEach((m) => {
          m.color.setHex(ok ? 0x22c55e : 0xf59e0b);
          m.emissive.setHex(ok ? 0x22c55e : 0xf59e0b);
        });
      },
      updateTelemetry(snap) {
        drawLiveScada(snap, smartLabActive);
      },
      updateRobot(dt, elapsed) {
        const speed = smartLabActive ? 1.85 : 0.45;
        robotSlot.rotation.y = Math.sin(elapsed * speed) * (smartLabActive ? 0.85 : 0.25);
        rArm1.rotation.x = -0.35 + Math.sin(elapsed * speed * 1.4) * 0.22;
        rArm2.rotation.x = -1.25 + Math.cos(elapsed * speed * 1.4) * 0.25;
      }
    };
  }

  // =========================================================================
  // 6. SETOR 6A — ALA LESTE NORTE: DOCAS LOGÍSTICAS REALISTAS (PORTA + CAMINHÃO + EMPILHADEIRA)
  // =========================================================================
  const dockGroup = new THREE.Group();
  dockGroup.name = 'Setor_6A_Docas_Logisticas';

  // Portal de Doca 01 na Parede Leste (Dock Shelter de borracha + Porta Seccional + Semáforo)
  const dockPortal = new THREE.Group();
  dockPortal.position.set(33.72, 0, -6.8);
  const shelterTop = new THREE.Mesh(new THREE.BoxGeometry(0.45, 0.42, 3.45), rubberMat);
  shelterTop.position.set(0, 3.65, 0);
  for (const sz of [-1.58, 1.58]) {
    const pad = new THREE.Mesh(new THREE.BoxGeometry(0.42, 3.65, 0.34), rubberMat);
    pad.position.set(0, 1.82, sz);
    const bumper = new THREE.Mesh(new THREE.BoxGeometry(0.28, 0.55, 0.24), hazardMat);
    bumper.position.set(-0.22, 0.85, sz * 0.88);
    dockPortal.add(pad, bumper);
  }
  // Semáforo de Doca (Verde/Vermelho)
  const dockLightBox = new THREE.Mesh(new THREE.BoxGeometry(0.16, 0.44, 0.20), steelDark);
  dockLightBox.position.set(-0.18, 2.85, 2.05);
  const dockGreen = new THREE.Mesh(new THREE.SphereGeometry(0.06, 12, 12), new THREE.MeshStandardMaterial({ color: 0x22c55e, emissive: 0x22c55e, emissiveIntensity: 2.0 }));
  dockGreen.position.set(-0.26, 2.75, 2.05);
  const dockRed = new THREE.Mesh(new THREE.SphereGeometry(0.06, 12, 12), redMat);
  dockRed.position.set(-0.26, 2.95, 2.05);
  dockPortal.add(shelterTop, dockLightBox, dockGreen, dockRed);
  dockGroup.add(dockPortal);

  // Caminhão Baú 3D Detalhado (encostado na Doca 01, portas abertas com paletes internos!)
  const truckSlot = new THREE.Group();
  truckSlot.position.set(30.6, 0, -6.8);
  const truckFallback = new THREE.Group();
  const truckSideMat = new THREE.MeshStandardMaterial({ map: makeTruckSideTex(), roughness: 0.42, metalness: 0.3 });
  const cargoRoof = new THREE.Mesh(new THREE.BoxGeometry(5.0, 0.12, 2.58), inoxMat);
  cargoRoof.position.set(0.5, 3.38, 0);
  const cargoFloor = new THREE.Mesh(new THREE.BoxGeometry(5.0, 0.14, 2.54), woodMat);
  cargoFloor.position.set(0.5, 0.92, 0);
  const cargoLeft = new THREE.Mesh(new THREE.BoxGeometry(5.0, 2.42, 0.10), truckSideMat);
  cargoLeft.position.set(0.5, 2.16, -1.24); cargoLeft.castShadow = true;
  const cargoRight = new THREE.Mesh(new THREE.BoxGeometry(5.0, 2.42, 0.10), truckSideMat);
  cargoRight.position.set(0.5, 2.16, 1.24); cargoRight.castShadow = true;
  const cargoBackWall = new THREE.Mesh(new THREE.BoxGeometry(0.12, 2.42, 2.54), inoxMat);
  cargoBackWall.position.set(2.96, 2.16, 0);
  // Portas traseiras abertas presas às laterais + carga real de 2 paletes dentro do baú!
  const insidePal1 = buildLoadedPallet(woodMat, cartonMat, whiteMat, rubberMat);
  insidePal1.scale.setScalar(0.85); insidePal1.position.set(-0.3, 0.99, -0.52);
  const insidePal2 = buildLoadedPallet(woodMat, cartonMat, whiteMat, rubberMat);
  insidePal2.scale.setScalar(0.85); insidePal2.position.set(-0.3, 0.99, 0.52);
  // Chassi, tanque de combustível, para-choque CONTRAN e lanternas LED
  const chassis = new THREE.Mesh(new THREE.BoxGeometry(4.8, 0.24, 1.85), steelDark);
  chassis.position.set(0.4, 0.72, 0);
  const fuelTank = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.24, 1.2, 16), inoxMat);
  fuelTank.rotation.z = Math.PI / 2; fuelTank.position.set(1.2, 0.62, 1.02);
  const rearBumper = new THREE.Mesh(new THREE.BoxGeometry(0.14, 0.16, 2.42), hazardMat);
  rearBumper.position.set(-1.98, 0.56, 0);
  for (const lz of [-0.95, 0.95]) {
    const tail = new THREE.Mesh(new THREE.BoxGeometry(0.06, 0.14, 0.36), new THREE.MeshStandardMaterial({ color: 0xef4444, emissive: 0x991b1b, emissiveIntensity: 0.9 }));
    tail.position.set(-1.98, 0.82, lz);
    truckFallback.add(tail);
  }
  // Rodado duplo traseiro + dianteiro com pneu + aro metálico
  [[-1.15, -1.06], [-1.15, 1.06], [1.45, -1.06], [1.45, 1.06]].forEach(([wx, wz]) => {
    const tire = new THREE.Mesh(new THREE.CylinderGeometry(0.46, 0.46, 0.38, 20), rubberMat);
    tire.rotation.x = Math.PI / 2; tire.position.set(wx, 0.46, wz); tire.castShadow = true;
    const rim = new THREE.Mesh(new THREE.CylinderGeometry(0.24, 0.24, 0.40, 14), steelLight);
    rim.rotation.x = Math.PI / 2; rim.position.set(wx, 0.46, wz);
    truckFallback.add(tire, rim);
  });
  // Rampa Niveladora Hidráulica em aço xadrez antiderrapante + abas amarelas NR-12
  const rampPlate = new THREE.Mesh(new THREE.BoxGeometry(2.35, 0.12, 2.32), diamondPlateMat);
  rampPlate.position.set(-3.05, 0.46, 0); rampPlate.rotation.z = 0.38; rampPlate.receiveShadow = true;
  for (const rz of [-1.18, 1.18]) {
    const curb = new THREE.Mesh(new THREE.BoxGeometry(2.35, 0.22, 0.08), hazardMat);
    curb.position.set(-3.05, 0.52, rz); curb.rotation.z = 0.38;
    truckFallback.add(curb);
  }
  truckFallback.add(cargoRoof, cargoFloor, cargoLeft, cargoRight, cargoBackWall, insidePal1, insidePal2, chassis, fuelTank, rearBumper, rampPlate);
  truckSlot.add(truckFallback);
  dockGroup.add(truckSlot);
  tryMountCustomGLB(truckSlot, customModels.caminhao, { targetHeight: 3.45, fallbackGroup: truckFallback });
  addCollider('S6_Caminhao_Doca01', 29.8, -6.8, 6.8, 2.9);

  // Empilhadeira Industrial Contrabalançada Detalhada (4 rodas, contrapeso, banco, volante, palete!)
  const forkSlot = new THREE.Group();
  forkSlot.position.set(27.6, 0, 1.6);
  forkSlot.rotation.y = -Math.PI / 2;
  const forkFallback = new THREE.Group();
  const fChassis = new THREE.Mesh(new THREE.BoxGeometry(1.24, 0.54, 1.72), orangeMat);
  fChassis.position.set(0, 0.56, -0.05); fChassis.castShadow = true;
  const fCounterweight = new THREE.Mesh(new THREE.CylinderGeometry(0.62, 0.62, 0.72, 18, 1, false, Math.PI / 2, Math.PI), steelDark);
  fCounterweight.position.set(0, 0.65, -0.88); fCounterweight.castShadow = true;
  const fStripe = new THREE.Mesh(new THREE.BoxGeometry(1.26, 0.14, 0.36), hazardMat);
  fStripe.position.set(0, 0.42, -0.78);
  const fSeatBase = new THREE.Mesh(new THREE.BoxGeometry(0.48, 0.12, 0.46), rubberMat);
  fSeatBase.position.set(0, 0.94, -0.18);
  const fSeatBack = new THREE.Mesh(new THREE.BoxGeometry(0.46, 0.52, 0.10), rubberMat);
  fSeatBack.position.set(0, 1.22, -0.40);
  const fSteerCol = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.05, 0.56, 10), steelDark);
  fSteerCol.position.set(0, 1.12, 0.48); fSteerCol.rotation.x = -0.35;
  const fWheel = new THREE.Mesh(new THREE.TorusGeometry(0.16, 0.025, 8, 18), rubberMat);
  fWheel.position.set(0, 1.38, 0.38); fWheel.rotation.x = 1.2;
  // 4 Rodas reais com pneus grossos + aros
  [[-0.64, 0.56, 0.34], [0.64, 0.56, 0.34], [-0.58, -0.66, 0.26], [0.58, -0.66, 0.26]].forEach(([wx, wz, rad]) => {
    const t = new THREE.Mesh(new THREE.CylinderGeometry(rad, rad, 0.24, 18), rubberMat);
    t.rotation.z = Math.PI / 2; t.position.set(wx, rad, wz); t.castShadow = true;
    const r = new THREE.Mesh(new THREE.CylinderGeometry(rad * 0.55, rad * 0.55, 0.26, 12), yellowMat);
    r.rotation.z = Math.PI / 2; r.position.set(wx, rad, wz);
    forkFallback.add(t, r);
  });
  // Gaiola ROPS + faróis + giroflex
  const fRoof = new THREE.Mesh(new THREE.BoxGeometry(1.18, 0.08, 1.38), steelDark);
  fRoof.position.set(0, 2.15, -0.10);
  [[-0.54, -0.74], [0.54, -0.74], [-0.54, 0.52], [0.54, 0.52]].forEach(([px, pz]) => {
    const p = new THREE.Mesh(new THREE.BoxGeometry(0.06, 1.25, 0.06), steelDark);
    p.position.set(px, 1.52, pz); forkFallback.add(p);
  });
  const fBeacon = new THREE.Mesh(
    new THREE.CylinderGeometry(0.08, 0.09, 0.16, 14),
    new THREE.MeshStandardMaterial({ color: 0xf59e0b, emissive: 0xf59e0b, emissiveIntensity: 2.2 })
  );
  fBeacon.position.set(0, 2.26, -0.58);
  // Torre dupla + cilindro hidráulico + encosto + garfos + palete carregado!
  for (const mx of [-0.36, 0.36]) {
    const mast = new THREE.Mesh(new THREE.BoxGeometry(0.11, 2.68, 0.14), steelDark);
    mast.position.set(mx, 1.42, 0.96);
    const tine = new THREE.Mesh(new THREE.BoxGeometry(0.12, 0.05, 1.18), steelLight);
    tine.position.set(mx, 0.20, 1.62);
    forkFallback.add(mast, tine);
  }
  const hydCyl = new THREE.Mesh(new THREE.CylinderGeometry(0.06, 0.06, 2.1, 12), inoxMat);
  hydCyl.position.set(0, 1.15, 0.96);
  const backrest = new THREE.Mesh(new THREE.BoxGeometry(1.06, 0.72, 0.06), steelDark);
  backrest.position.set(0, 0.62, 1.06);
  const forkPallet = buildLoadedPallet(woodMat, cartonMat, whiteMat, rubberMat);
  forkPallet.scale.setScalar(0.82);
  forkPallet.position.set(0, 0.23, 1.64);
  forkFallback.add(fChassis, fCounterweight, fStripe, fSeatBase, fSeatBack, fSteerCol, fWheel, fRoof, fBeacon, hydCyl, backrest, forkPallet);
  forkSlot.add(forkFallback);
  dockGroup.add(forkSlot);
  tryMountCustomGLB(forkSlot, customModels.empilhadeira, { targetHeight: 2.35, fallbackGroup: forkFallback });
  addCollider('S6_Empilhadeira', 27.1, 1.6, 3.6, 1.6);

  // Preenchimento Industrial de S6A: Estante Porta-Paletes + Staging de Expedição + Mesa WMS + Guarda-Corpo
  const dockRack = new THREE.Group();
  dockRack.position.set(32.8, 0, 5.4);
  for (const [rx, rz] of [[-0.55, -2.4], [0.55, -2.4], [-0.55, 0], [0.55, 0], [-0.55, 2.4], [0.55, 2.4]]) {
    const col = new THREE.Mesh(new THREE.BoxGeometry(0.10, 4.2, 0.10), blueMat);
    col.position.set(rx, 2.1, rz); col.castShadow = true; dockRack.add(col);
  }
  [1.2, 2.6].forEach((ly) => {
    for (const bx of [-0.52, 0.52]) {
      const bm = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.12, 4.9), orangeMat);
      bm.position.set(bx, ly, 0); dockRack.add(bm);
    }
    [-1.2, 1.2].forEach((pz) => {
      const p = buildLoadedPallet(woodMat, cartonMat, whiteMat, rubberMat);
      p.scale.setScalar(0.84); p.position.set(0, ly + 0.06, pz); dockRack.add(p);
    });
  });
  dockGroup.add(dockRack);
  addCollider('S6_PortaPaletes', 32.8, 5.4, 1.4, 5.1);

  // Área de Staging (2 paletes prontos para embarque) + Mesa de Conferência WMS
  const stgPal1 = buildLoadedPallet(woodMat, cartonMat, whiteMat, rubberMat);
  stgPal1.position.set(24.5, 0, -10.5);
  const stgPal2 = buildLoadedPallet(woodMat, cartonMat, whiteMat, rubberMat);
  stgPal2.position.set(24.5, 0, -8.8);
  dockGroup.add(stgPal1, stgPal2);
  addCollider('S6_Staging_Paletes', 24.5, -9.65, 1.4, 3.1);

  const wmsDesk = new THREE.Group();
  wmsDesk.position.set(22.2, 0, -10.4);
  const wTop = new THREE.Mesh(new THREE.BoxGeometry(1.2, 0.07, 0.8), inoxMat); wTop.position.y = 1.05;
  const wCab = new THREE.Mesh(new THREE.BoxGeometry(1.1, 1.02, 0.72), steelDark); wCab.position.y = 0.51;
  const wMon = new THREE.Mesh(new THREE.BoxGeometry(0.56, 0.34, 0.05), steelDark); wMon.position.set(0, 1.32, -0.18);
  const wScr = new THREE.Mesh(new THREE.PlaneGeometry(0.50, 0.28), new THREE.MeshStandardMaterial({ map: makeScadaScreenTex('WMS DOCA 01', 'CARGA OP-2026-408'), emissive: 0x0c4a6e, emissiveIntensity: 0.5 }));
  wScr.position.set(0, 1.32, -0.15);
  wmsDesk.add(wTop, wCab, wMon, wScr);
  dockGroup.add(wmsDesk);
  addCollider('S6_Mesa_WMS', 22.2, -10.4, 1.4, 1.0);

  // Guarda-corpo amarelo NR-12 separando rota de empilhadeira
  const guardRail = new THREE.Group();
  guardRail.position.set(23.0, 0, 5.6);
  for (const gz of [-1.4, 0, 1.4]) {
    const post = new THREE.Mesh(new THREE.BoxGeometry(0.10, 1.05, 0.10), yellowMat);
    post.position.set(0, 0.525, gz); guardRail.add(post);
  }
  [0.45, 0.92].forEach((gy) => {
    const bar = new THREE.Mesh(new THREE.BoxGeometry(0.08, 0.08, 2.9), yellowMat);
    bar.position.set(0, gy, 0); guardRail.add(bar);
  });
  dockGroup.add(guardRail);
  addCollider('S6_GuardaCorpo', 23.0, 5.6, 0.35, 3.1);

  const dockSign = new THREE.Mesh(
    new THREE.BoxGeometry(0.08, 0.8, 4.6),
    new THREE.MeshStandardMaterial({ map: makeWingSign('DOCA 01 · RECEBIMENTO & EXPEDIÇÃO', 'NIVELADORA · EMPILHADEIRA · WMS FIFO', '#38bdf8') })
  );
  dockSign.position.set(33.7, 4.5, -6.8);
  dockGroup.add(dockSign);
  root.add(dockGroup);

  // =========================================================================
  // 7. SETOR 6B — ALA LESTE SUL: CENTRAL AMBIENTAL CONAMA 275 / NR-25 & REVERSA
  // =========================================================================
  const envGroup = new THREE.Group();
  envGroup.name = 'Setor_6B_Central_Ambiental';
  envGroup.position.set(32.2, 0, 14.5);

  const binSpecs = [
    { nome: 'PAPEL', sub: 'CONAMA AZUL', hex: '#2563eb' },
    { nome: 'PLÁSTICO', sub: 'CONAMA VERM.', hex: '#dc2626' },
    { nome: 'METAL', sub: 'CONAMA AMAR.', hex: '#ca8a04' },
    { nome: 'VIDRO', sub: 'CONAMA VERDE', hex: '#16a34a' },
    { nome: 'PERIGOSO', sub: 'NR-25 CLASSE I', hex: '#ea580c' }
  ];
  binSpecs.forEach((sp, i) => {
    const dz = -3.2 + i * 1.6;
    const baseMat = new THREE.MeshStandardMaterial({ color: sp.hex, roughness: 0.38 });
    const frontMat = new THREE.MeshStandardMaterial({ map: makeConamaBinTex(sp.nome, sp.sub, sp.hex), roughness: 0.35 });
    const mats = [baseMat, frontMat, baseMat, baseMat, baseMat, baseMat];
    const bin = new THREE.Mesh(new THREE.BoxGeometry(1.05, 1.12, 1.05), mats);
    bin.position.set(0, 0.64, dz); bin.castShadow = true;
    const lid = new THREE.Mesh(new THREE.BoxGeometry(1.12, 0.14, 1.12), steelDark);
    lid.position.set(0, 1.26, dz); lid.rotation.z = 0.08;
    for (const [wx, wz] of [[-0.4, -0.4], [0.4, -0.4], [-0.4, 0.4], [0.4, 0.4]]) {
      const wh = new THREE.Mesh(new THREE.CylinderGeometry(0.07, 0.07, 0.05, 10), rubberMat);
      wh.rotation.x = Math.PI / 2; wh.position.set(wx, 0.07, dz + wz); envGroup.add(wh);
    }
    envGroup.add(bin, lid);
  });

  // Bacia / Dique de Contenção Amarela com 2 Tambores de Óleo Classe I (Z = +19.8)
  const bund = new THREE.Group();
  bund.position.set(-0.6, 0, 5.3);
  const bundTray = new THREE.Mesh(new THREE.BoxGeometry(1.7, 0.24, 2.2), yellowMat);
  bundTray.position.y = 0.12;
  const bundGrate = new THREE.Mesh(new THREE.BoxGeometry(1.56, 0.04, 2.06), diamondPlateMat);
  bundGrate.position.y = 0.25;
  [-0.5, 0.5].forEach((dz, i) => {
    const drum = new THREE.Mesh(new THREE.CylinderGeometry(0.32, 0.32, 0.92, 18), i === 0 ? orangeMat : blueMat);
    drum.position.set(0, 0.72, dz); drum.castShadow = true;
    const band = new THREE.Mesh(new THREE.CylinderGeometry(0.33, 0.33, 0.14, 18), hazardMat);
    band.position.set(0, 0.72, dz);
    bund.add(drum, band);
  });
  bund.add(bundTray, bundGrate);
  envGroup.add(bund);

  // Chuveiro Lava-Olhos de Emergência NR-25 (verde segurança)
  const eyewash = new THREE.Group();
  eyewash.position.set(0.2, 0, -5.0);
  const ewPole = new THREE.Mesh(new THREE.CylinderGeometry(0.04, 0.04, 2.35, 12), greenMat); ewPole.position.y = 1.18;
  const ewBowl = new THREE.Mesh(new THREE.CylinderGeometry(0.20, 0.12, 0.12, 14), inoxMat); ewBowl.position.set(-0.24, 1.05, 0);
  const ewShower = new THREE.Mesh(new THREE.ConeGeometry(0.18, 0.22, 14), yellowMat); ewShower.position.set(-0.24, 2.18, 0);
  eyewash.add(ewPole, ewBowl, ewShower);
  envGroup.add(eyewash);

  // Gaiola Logística Reversa (caixas KLT empilhadas via InstancedMesh) + Balança Digital
  const kltInst = new THREE.InstancedMesh(new THREE.BoxGeometry(0.54, 0.30, 0.64), blueMat, 12);
  let kIdx = 0;
  for (let row = 0; row < 2; row++) {
    for (let col = 0; col < 2; col++) {
      for (let lvl = 0; lvl < 3; lvl++) {
        dummy.position.set(-6.0 + row * 0.62, 0.28 + lvl * 0.32, 4.6 + col * 0.74);
        dummy.updateMatrix(); kltInst.setMatrixAt(kIdx++, dummy.matrix);
      }
    }
  }
  kltInst.castShadow = true; envGroup.add(kltInst);
  const palRev = new THREE.Mesh(new THREE.BoxGeometry(1.5, 0.14, 1.7), woodMat);
  palRev.position.set(-5.7, 0.07, 5.0);
  const scaleBase = new THREE.Mesh(new THREE.BoxGeometry(1.1, 0.08, 1.1), diamondPlateMat);
  scaleBase.position.set(-4.6, 0.04, 2.2);
  const scalePost = new THREE.Mesh(new THREE.CylinderGeometry(0.03, 0.03, 1.1, 10), inoxMat);
  scalePost.position.set(-4.6, 0.58, 2.72);
  const scaleHead = new THREE.Mesh(new THREE.BoxGeometry(0.32, 0.18, 0.08), steelDark);
  scaleHead.position.set(-4.6, 1.15, 2.72);
  envGroup.add(palRev, scaleBase, scalePost, scaleHead);

  const envSign = new THREE.Mesh(
    new THREE.BoxGeometry(0.08, 0.8, 5.4),
    new THREE.MeshStandardMaterial({ map: makeWingSign('CENTRAL CONAMA 275 · NR-25 & REVERSA', 'DIQUE CLASSE I · LAVA-OLHOS · RETORNO KLT', '#10b981') })
  );
  envSign.position.set(1.5, 3.1, 0);
  envGroup.add(envSign);

  root.add(envGroup);
  addCollider('S6_Contentores_CONAMA', 32.2, 14.5, 1.4, 7.8);
  addCollider('S6_Dique_Classe1', 31.6, 19.8, 1.9, 2.4);
  addCollider('S6_Logistica_Reversa', 26.5, 19.5, 1.7, 1.9);

  scene.add(root);

  // =========================================================================
  // 8. REBOCADOR ELÉTRICO MILK RUN ANIMADO (ROTA S3 -> LINHAS A/B/C -> S3)
  // =========================================================================
  const milkRunGroup = new THREE.Group();
  milkRunGroup.name = 'MilkRun_Rebocador_3D';
  const mrChassis = new THREE.Mesh(new THREE.BoxGeometry(0.92, 0.42, 1.38), yellowMat);
  mrChassis.position.set(0, 0.34, 0.42); mrChassis.castShadow = true;
  const mrBumper = new THREE.Mesh(new THREE.BoxGeometry(0.96, 0.14, 0.14), hazardMat);
  mrBumper.position.set(0, 0.22, 1.12);
  const mrColumn = new THREE.Mesh(new THREE.BoxGeometry(0.68, 0.62, 0.24), steelDark);
  mrColumn.position.set(0, 0.78, 0.88);
  const mrBeacon = new THREE.Mesh(
    new THREE.CylinderGeometry(0.06, 0.07, 0.13, 12),
    new THREE.MeshStandardMaterial({ color: 0xf59e0b, emissive: 0xf59e0b, emissiveIntensity: 2.2 })
  );
  mrBeacon.position.set(0, 1.16, 0.88);
  // Carreta acoplada com 3 caixas KLT (Azul/Verde/Amarela) que aparecem conforme carga
  const mrTrailer = new THREE.Mesh(new THREE.BoxGeometry(0.96, 0.10, 1.42), steelDark);
  mrTrailer.position.set(0, 0.24, -1.06); mrTrailer.castShadow = true;
  const mrLink = new THREE.Mesh(new THREE.BoxGeometry(0.10, 0.08, 0.45), inoxMat);
  mrLink.position.set(0, 0.24, -0.26);
  const mrBins = [blueMat, greenMat, yellowMat].map((mat, idx) => {
    const b = new THREE.Mesh(new THREE.BoxGeometry(0.66, 0.32, 0.38), mat);
    b.position.set(0, 0.45, -1.52 + idx * 0.46);
    b.castShadow = true;
    milkRunGroup.add(b);
    return b;
  });
  for (const [wx, wz] of [[-0.46, 0.85], [0.46, 0.85], [-0.46, -0.05], [0.46, -0.05], [-0.46, -0.62], [0.46, -0.62], [-0.46, -1.52], [0.46, -1.52]]) {
    const wh = new THREE.Mesh(new THREE.CylinderGeometry(0.14, 0.14, 0.09, 12), rubberMat);
    wh.rotation.z = Math.PI / 2; wh.position.set(wx, 0.14, wz);
    milkRunGroup.add(wh);
  }
  milkRunGroup.add(mrChassis, mrBumper, mrColumn, mrBeacon, mrTrailer, mrLink);

  // Rota fechada segura pelos corredores amarelos: S3 Entrada -> Corredor Norte -> Sul -> Volta
  const mrWaypoints = [
    { x: 13.0, z: -3.2 },
    { x: -16.4, z: -3.2 },
    { x: -16.4, z: 10.6 },
    { x: 14.2, z: 10.6 },
    { x: 14.2, z: -3.2 }
  ];
  milkRunGroup.position.set(mrWaypoints[0].x, 0, mrWaypoints[0].z);
  scene.add(milkRunGroup);

  if (animRegistry) {
    let segIdx = 0;
    let segProg = 0;
    animRegistry.milkRun = {
      group: milkRunGroup,
      beacon: mrBeacon,
      bins: mrBins,
      getPosition: () => milkRunGroup.position,
      update(dt, elapsed, playerPos, paused = false, speedMult = 1.0) {
        mrBeacon.material.emissiveIntensity = 1.2 + Math.sin(elapsed * 8) * 1.1;
        if (paused) return;

        // Freia automaticamente por segurança NR-11 quando o aprendiz está à frente
        const distPlayer = playerPos
          ? Math.hypot(playerPos.x - milkRunGroup.position.x, playerPos.z - milkRunGroup.position.z)
          : 99;
        if (distPlayer < 2.2) return;

        const a = mrWaypoints[segIdx];
        const b = mrWaypoints[(segIdx + 1) % mrWaypoints.length];
        const distSeg = Math.hypot(b.x - a.x, b.z - a.z) || 1;
        const speed = 2.35 * speedMult * (distPlayer < 4.0 ? 0.45 : 1.0);
        segProg += (dt * speed) / distSeg;
        if (segProg >= 1) {
          segProg -= 1;
          segIdx = (segIdx + 1) % mrWaypoints.length;
        }
        const curA = mrWaypoints[segIdx];
        const curB = mrWaypoints[(segIdx + 1) % mrWaypoints.length];
        milkRunGroup.position.x = THREE.MathUtils.lerp(curA.x, curB.x, segProg);
        milkRunGroup.position.z = THREE.MathUtils.lerp(curA.z, curB.z, segProg);
        const wantYaw = Math.atan2(curB.x - curA.x, curB.z - curA.z);
        let diff = wantYaw - milkRunGroup.rotation.y;
        while (diff > Math.PI) diff -= Math.PI * 2;
        while (diff < -Math.PI) diff += Math.PI * 2;
        milkRunGroup.rotation.y += diff * Math.min(1, dt * 6);

        // Simula entrega de caixas ao longo do loop (recarrega ao passar por S3)
        mrBins[0].visible = segIdx !== 2;
        mrBins[1].visible = segIdx < 3;
        mrBins[2].visible = segIdx !== 3;
      }
    };

    animRegistry.forklift = {
      group: forkSlot,
      beacon: fBeacon,
      update(dt, elapsed) {
        fBeacon.material.emissiveIntensity = 1.3 + Math.sin(elapsed * 7) * 1.0;
        forkPallet.position.y = 0.23 + (Math.sin(elapsed * 0.9) * 0.5 + 0.5) * 0.42;
      }
    };
  }

  return root;
}
