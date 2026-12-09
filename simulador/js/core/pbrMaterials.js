import * as THREE from 'three';

let cachedKit = null;

function makeNoiseCanvas(size, drawFn) {
  const c = document.createElement('canvas');
  c.width = size;
  c.height = size;
  const ctx = c.getContext('2d');
  drawFn(ctx, size);
  const tex = new THREE.CanvasTexture(c);
  tex.wrapS = THREE.RepeatWrapping;
  tex.wrapT = THREE.RepeatWrapping;
  return tex;
}

/**
 * Gera um kit completo de mapas PBR procedurais (Color, Roughness e Bump)
 * 100% gratuito e sem peso de download externo, reutilizado em toda a planta 68m x 44m.
 */
export function getIndustrialPbrKit(renderer) {
  if (cachedKit) return cachedKit;
  const maxAniso = renderer?.capabilities?.getMaxAnisotropy?.() || 4;

  // 1. Mapa de rugosidade + relevo de piso epóxi industrial (juntas + microgranulação + marcas de rodízios)
  const concreteRough = makeNoiseCanvas(512, (ctx, s) => {
    ctx.fillStyle = '#9e9e9e'; // ~0.62 roughness base
    ctx.fillRect(0, 0, s, s);
    for (let i = 0; i < 6500; i++) {
      const x = (i * 73) % s;
      const y = (i * 197 + ((i >> 4) * 31)) % s;
      const v = 132 + ((i * 17) % 58);
      ctx.fillStyle = `rgb(${v},${v},${v})`;
      ctx.fillRect(x, y, 2, 2);
    }
    // Faixas polidas de tráfego (menor rugosidade = mais brilho especular)
    ctx.fillStyle = 'rgba(72,72,72,0.22)';
    ctx.fillRect(0, s * 0.24, s, 24);
    ctx.fillRect(0, s * 0.68, s, 24);
    // Juntas de dilatação foscas
    ctx.strokeStyle = '#dcdcdc';
    ctx.lineWidth = 3;
    for (let p = 0; p <= s; p += 128) {
      ctx.beginPath(); ctx.moveTo(p, 0); ctx.lineTo(p, s); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(0, p); ctx.lineTo(s, p); ctx.stroke();
    }
  });
  concreteRough.repeat.set(8, 5);
  concreteRough.anisotropy = maxAniso;

  const concreteBump = makeNoiseCanvas(512, (ctx, s) => {
    ctx.fillStyle = '#808080';
    ctx.fillRect(0, 0, s, s);
    for (let i = 0; i < 5000; i++) {
      const x = (i * 53) % s;
      const y = (i * 131 + ((i >> 3) * 19)) % s;
      const v = 110 + ((i * 23) % 36);
      ctx.fillStyle = `rgb(${v},${v},${v})`;
      ctx.fillRect(x, y, 2, 2);
    }
    ctx.strokeStyle = '#383838';
    ctx.lineWidth = 3;
    for (let p = 0; p <= s; p += 128) {
      ctx.beginPath(); ctx.moveTo(p, 0); ctx.lineTo(p, s); ctx.stroke();
      ctx.beginPath(); ctx.moveTo(0, p); ctx.lineTo(s, p); ctx.stroke();
    }
  });
  concreteBump.repeat.set(8, 5);

  // 2. Aço escovado (esteiras, mesas, painéis, racks)
  const brushedBump = makeNoiseCanvas(256, (ctx, s) => {
    ctx.fillStyle = '#808080';
    ctx.fillRect(0, 0, s, s);
    for (let y = 0; y < s; y++) {
      const v = 112 + ((y * 37 + (y % 5) * 13) % 34);
      ctx.fillStyle = `rgb(${v},${v},${v})`;
      ctx.fillRect(0, y, s, 1);
    }
  });
  brushedBump.repeat.set(2, 2);

  const brushedSteelMat = new THREE.MeshStandardMaterial({
    color: 0xcbd5e1,
    roughness: 0.32,
    metalness: 0.78,
    bumpMap: brushedBump,
    bumpScale: 0.015
  });

  const darkSteelMat = new THREE.MeshStandardMaterial({
    color: 0x1e293b,
    roughness: 0.38,
    metalness: 0.74,
    bumpMap: brushedBump,
    bumpScale: 0.012
  });

  const galvanizedMat = new THREE.MeshStandardMaterial({
    color: 0x94a3b8,
    roughness: 0.42,
    metalness: 0.68,
    bumpMap: brushedBump,
    bumpScale: 0.018
  });

  // 3. Parede corrugada metálica (bump para chapas trapezoidais)
  const corrugatedBump = makeNoiseCanvas(256, (ctx, s) => {
    for (let x = 0; x < s; x++) {
      const wave = Math.sin((x / 24) * Math.PI * 2) * 0.5 + 0.5;
      const v = Math.round(70 + wave * 150);
      ctx.fillStyle = `rgb(${v},${v},${v})`;
      ctx.fillRect(x, 0, 1, s);
    }
  });
  corrugatedBump.repeat.set(12, 1);

  // 4. Chapa xadrez antiderrapante (rampa da doca / plataforma LOTO)
  const diamondColor = makeNoiseCanvas(256, (ctx, s) => {
    ctx.fillStyle = '#64748b';
    ctx.fillRect(0, 0, s, s);
    ctx.fillStyle = '#94a3b8';
    for (let y = 8; y < s; y += 32) {
      for (let x = 8; x < s; x += 32) {
        ctx.save();
        ctx.translate(x, y);
        ctx.rotate(((x + y) / 32) % 2 === 0 ? Math.PI / 4 : -Math.PI / 4);
        ctx.fillRect(-7, -2.5, 14, 5);
        ctx.restore();
      }
    }
  });
  diamondColor.colorSpace = THREE.SRGBColorSpace;
  diamondColor.repeat.set(3, 3);

  const diamondPlateMat = new THREE.MeshStandardMaterial({
    map: diamondColor,
    bumpMap: diamondColor,
    bumpScale: 0.035,
    roughness: 0.36,
    metalness: 0.72
  });

  // 5. Madeira PBR realista para paletes PBR/EUR
  const woodColor = makeNoiseCanvas(256, (ctx, s) => {
    ctx.fillStyle = '#b08250';
    ctx.fillRect(0, 0, s, s);
    for (let y = 0; y < s; y += 2) {
      const shade = Math.sin(y * 0.17) * 14 + ((y * 19) % 16) - 8;
      ctx.fillStyle = `rgb(${Math.round(176 + shade)},${Math.round(130 + shade * 0.8)},${Math.round(80 + shade * 0.5)})`;
      ctx.fillRect(0, y, s, 2);
    }
    ctx.strokeStyle = 'rgba(62,39,20,0.45)';
    ctx.lineWidth = 3;
    for (let y = 64; y < s; y += 64) {
      ctx.beginPath(); ctx.moveTo(0, y); ctx.lineTo(s, y); ctx.stroke();
    }
  });
  woodColor.colorSpace = THREE.SRGBColorSpace;

  const woodPalletMat = new THREE.MeshStandardMaterial({
    map: woodColor,
    bumpMap: woodColor,
    bumpScale: 0.024,
    roughness: 0.82,
    metalness: 0.04
  });

  // 6. Mancha de óleo molhada (reflexo especular escuro realista)
  const wetOilMat = new THREE.MeshStandardMaterial({
    color: 0x0b1220,
    emissive: 0x09101f,
    emissiveIntensity: 0.15,
    roughness: 0.07,
    metalness: 0.45,
    transparent: true,
    opacity: 0.92
  });

  // 7. Vidro/Policarbonato translúcido de claraboia e cabines
  const skylightGlassMat = new THREE.MeshStandardMaterial({
    color: 0xe0f2fe,
    emissive: 0xbae6fd,
    emissiveIntensity: 0.52,
    roughness: 0.18,
    metalness: 0.1,
    transparent: true,
    opacity: 0.74,
    side: THREE.DoubleSide
  });

  const cabinetGlassMat = new THREE.MeshStandardMaterial({
    color: 0x93c5fd,
    roughness: 0.08,
    metalness: 0.15,
    transparent: true,
    opacity: 0.32
  });

  // 8. Borracha / Pneu industrial
  const rubberMat = new THREE.MeshStandardMaterial({
    color: 0x111827,
    roughness: 0.88,
    metalness: 0.06,
    bumpMap: concreteBump,
    bumpScale: 0.015
  });

  // 9. Faixa zebrada de segurança NR-26
  const hazardTex = makeNoiseCanvas(256, (ctx, s) => {
    ctx.fillStyle = '#facc15';
    ctx.fillRect(0, 0, s, s);
    ctx.fillStyle = '#111827';
    for (let i = -s; i < s * 2; i += 48) {
      ctx.beginPath();
      ctx.moveTo(i, 0); ctx.lineTo(i + 24, 0);
      ctx.lineTo(i - s + 24, s); ctx.lineTo(i - s, s);
      ctx.closePath(); ctx.fill();
    }
  });
  hazardTex.colorSpace = THREE.SRGBColorSpace;
  hazardTex.repeat.set(3, 1);

  const hazardMat = new THREE.MeshStandardMaterial({
    map: hazardTex,
    roughness: 0.55,
    metalness: 0.1
  });

  cachedKit = {
    concreteRough,
    concreteBump,
    corrugatedBump,
    brushedBump,
    brushedSteelMat,
    darkSteelMat,
    galvanizedMat,
    diamondPlateMat,
    woodPalletMat,
    wetOilMat,
    skylightGlassMat,
    cabinetGlassMat,
    rubberMat,
    hazardMat
  };
  return cachedKit;
}
